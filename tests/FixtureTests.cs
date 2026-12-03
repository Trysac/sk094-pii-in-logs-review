using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using Xunit;

namespace Trysac.PiiInLogsReview.Tests;

/// <summary>Fixture driven tests: inert samples under tests/fixtures, copied to a temp folder with their real names.</summary>
public sealed class FixtureTests
{
    private static string Here([System.Runtime.CompilerServices.CallerFilePath] string here = "") => Path.GetDirectoryName(here)!;

    private static DirectoryInfo CopyFixtures()
    {
        var target = Directory.CreateTempSubdirectory("pii-fixtures-");
        var source = Path.Combine(AppContext.BaseDirectory, "fixtures");
        foreach (var file in Directory.EnumerateFiles(source, "*.txt", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(source, file);
            var dest = Path.Combine(target.FullName, rel[..^".txt".Length]);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(file, dest);
        }
        return target;
    }

    [Fact]
    public void EveryRuleFixtureWorksThroughTheCli()
    {
        var dir = CopyFixtures();
        try
        {
            foreach (var rule in Scanner.RuleIds)
            {
                using var pos = new StringWriter(CultureInfo.InvariantCulture);
                using var neg = new StringWriter(CultureInfo.InvariantCulture);
                using var err = new StringWriter(CultureInfo.InvariantCulture);
                var posCode = Cli.Run(["scan", Path.Combine(dir.FullName, rule, "positive.cs")], pos, err);
                var negCode = Cli.Run(["scan", Path.Combine(dir.FullName, rule, "negative.cs")], neg, err);
                Assert.Equal(1, posCode);
                Assert.Contains("\"rule\":\"" + rule + "\"", pos.ToString(), StringComparison.Ordinal);
                Assert.DoesNotContain("\"rule\":\"" + rule + "\"", neg.ToString(), StringComparison.Ordinal);
            }
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public void LiteScriptsMatchTheFixturesForR01AndR03()
    {
        var dir = CopyFixtures();
        try
        {
            var script = Path.Combine(Here(), "..", "skill", "pii-in-logs-review", "scripts", "scan.sh");
            foreach (var rule in new[] { "SK094-R01", "SK094-R03" })
            {
                var pos = RunSh(script, Path.Combine(dir.FullName, rule, "positive.cs"));
                var neg = RunSh(script, Path.Combine(dir.FullName, rule, "negative.cs"));
                if (pos is null || neg is null)
                {
                    return;
                }
                Assert.Equal(1, pos.Value.Code);
                Assert.Contains(rule, pos.Value.Out, StringComparison.Ordinal);
                Assert.Equal(0, neg.Value.Code);
                Assert.Equal(string.Empty, neg.Value.Out);
            }
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public void ScannerHandlesMaskedHelpersNullConditionalAndBlockComments()
    {
        Assert.Equal(["SK094-R01"], Scanner.ScanSource("a.cs", "_logger.LogInformation(\"{Email} {Phone}\", GetMaskedEmail(email), phone);").Select(f => f.Rule).ToArray());
        Assert.Empty(Scanner.ScanSource("a.cs", "_logger.LogInformation(\"{Email}\", GetMaskedEmail(email));"));
        Assert.Single(Scanner.ScanSource("a.cs", "logger?.LogInformation(\"{Email}\", email);"));
        Assert.Single(Scanner.ScanSource("a.cs", "if (x) logger.LogInformation(\"a\"); logger.LogInformation(\"{Email}\", email);"));
        Assert.Empty(Scanner.ScanSource("a.cs", "/* _logger.LogInformation(\"{Email}\", email); */"));
        Assert.Empty(Scanner.ScanSource("a.cs", "/*\n_logger.LogInformation(\"{Email}\", email);\n*/"));
    }

    private static (int Code, string Out)? RunSh(string script, string path)
    {
        var info = new ProcessStartInfo("sh") { RedirectStandardOutput = true, RedirectStandardError = true };
        info.ArgumentList.Add(script);
        info.ArgumentList.Add(path);
        try
        {
            using var process = Process.Start(info);
            if (process is null)
            {
                return null;
            }
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return (process.ExitCode, output);
        }
        catch (Win32Exception)
        {
            return null;
        }
    }
}

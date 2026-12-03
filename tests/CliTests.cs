using System.Globalization;
using System.Text.Json;
using Xunit;

namespace Trysac.PiiInLogsReview.Tests;

/// <summary>End-to-end tests of the command line logic (inert samples, never executed).</summary>
public sealed class CliTests
{
    private const string Empty = "{\"count\":0,\"findings\":[]}\n";

    private static readonly (string Rule, string Source)[] Positives =
    [
        ("SK094-R01", "_logger.LogInformation(\"{Email}\", email);"),
        ("SK094-R02", "_logger.LogInformation(\"User {@user}\", user);"),
        ("SK094-R03", "_logger.LogInformation(\"Auth {Header}\", request.Headers[\"Authorization\"]);"),
        ("SK094-R04", "_logger.LogInformation(\"Body {Body}\", body);"),
        ("SK094-R05", "_logger.LogError(ex, \"Failed {Request}\", request);"),
        ("SK094-R06", "_logger.LogDebug(\"Phone {Phone}\", phone);"),
    ];

    private static readonly string[] Negatives =
    [
        "_logger.LogInformation(\"Processed {OpaqueId}\", opaqueId);",
        "_logger.LogInformation(\"User {UserId}\", userId);",
        "_logger.LogInformation(\"Agent {Agent}\", request.Headers[\"User-Agent\"]);",
        "_logger.LogInformation(\"Done {Count}\", count);",
        "_logger.LogError(ex, \"Failed {OrderId}\", orderId);",
        "_logger.LogDebug(\"Count {Count}\", count);",
    ];

    private static (int Code, string Out, string Err) Run(params string[] args)
    {
        using var o = new StringWriter(CultureInfo.InvariantCulture);
        using var e = new StringWriter(CultureInfo.InvariantCulture);
        var code = Cli.Run(args, o, e);
        return (code, o.ToString(), e.ToString());
    }

    private static (int Code, string Out, string Err) RunScan(string dir, string flags)
    {
        var args = new List<string> { "scan", dir };
        if (flags.Length > 0)
        {
            args.AddRange(flags.Split(' '));
        }
        return Run(args.ToArray());
    }

    private static void WithDir(Dictionary<string, string> files, Action<string> body)
    {
        var dir = Directory.CreateTempSubdirectory("pii-review-");
        try
        {
            foreach (var (name, text) in files)
            {
                var full = Path.Combine(dir.FullName, name);
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllText(full, text);
            }
            body(dir.FullName);
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public void EveryRuleHasPositiveAndNegativeEndToEnd()
    {
        foreach (var (rule, source) in Positives)
        {
            WithDir(new Dictionary<string, string> { ["p.cs"] = source }, dir =>
            {
                var r = RunScan(dir, "--format json");
                Assert.Equal(1, r.Code);
                Assert.Contains("\"rule\":\"" + rule + "\"", r.Out, StringComparison.Ordinal);
            });
        }
        foreach (var source in Negatives)
        {
            WithDir(new Dictionary<string, string> { ["n.cs"] = source }, dir =>
            {
                var r = RunScan(dir, "");
                Assert.Equal(0, r.Code);
                Assert.Equal(Empty, r.Out);
            });
        }
    }

    [Fact]
    public void NeverPrintsTheDetectedValue()
    {
        var values = new[] { "alice@example.com", "hunter2-secret", "12345678Z" };
        foreach (var value in values)
        {
            var source = "var email = \"" + value + "\";\n_logger.LogInformation(\"{Email}\", email);\n";
            WithDir(new Dictionary<string, string> { ["Svc.cs"] = source }, dir =>
            {
                var json = RunScan(dir, "--format json");
                var md = RunScan(dir, "--format md");
                Assert.Equal(1, json.Code);
                Assert.DoesNotContain(value, json.Out + json.Err + md.Out + md.Err, StringComparison.Ordinal);
                Assert.Contains("\"line\":2", json.Out, StringComparison.Ordinal);
                Assert.Contains("| Svc.cs | 2 | SK094-R01 |", md.Out, StringComparison.Ordinal);
                using var doc = JsonDocument.Parse(json.Out);
                Assert.Equal(1, doc.RootElement.GetProperty("count").GetInt32());
            });
        }
    }

    [Fact]
    public void ProjectWithoutLoggingExitsZero()
    {
        WithDir(new Dictionary<string, string> { ["A.cs"] = "public class A { }" }, dir =>
        {
            var r = RunScan(dir, "--format md");
            Assert.Equal(0, r.Code);
            Assert.Equal("# PII in logs review\n\nNo findings.\n", r.Out);
        });
    }

    [Fact]
    public void OutputIsByteIdenticalAcrossRuns()
    {
        var files = new Dictionary<string, string>
        {
            ["b.cs"] = "_logger.LogInformation(\"{Email}\", email);",
            ["a/x.cs"] = "_logger.LogInformation(\"{Body}\", body);",
            ["a.cs"] = "_logger.LogDebug(\"{Phone}\", phone);",
        };
        WithDir(files, dir =>
        {
            var first = RunScan(dir, "--format json");
            var second = RunScan(dir, "--format json");
            Assert.Equal(first.Out, second.Out);
            Assert.True(first.Out.IndexOf("a.cs", StringComparison.Ordinal) < first.Out.IndexOf("a/x.cs", StringComparison.Ordinal));
            Assert.True(first.Out.IndexOf("a/x.cs", StringComparison.Ordinal) < first.Out.IndexOf("b.cs", StringComparison.Ordinal));
        });
    }

    [Fact]
    public void SkipsBuildFoldersAndScansSingleFiles()
    {
        var leak = "_logger.LogInformation(\"{Email}\", email);";
        WithDir(new Dictionary<string, string> { ["bin/x.cs"] = leak, ["obj/y.cs"] = leak, ["ok.cs"] = leak }, dir =>
        {
            var r = RunScan(dir, "");
            Assert.Contains("\"count\":1", r.Out, StringComparison.Ordinal);
            var single = Run("scan", Path.Combine(dir, "ok.cs"), "--format", "md");
            Assert.Equal(1, single.Code);
            Assert.Contains("| ok.cs |", single.Out, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void FormatFlagMayComeFirst()
    {
        WithDir(new Dictionary<string, string> { ["a.cs"] = "var a = 1;" }, dir =>
        {
            Assert.Equal(0, Run("scan", "--format", "md", dir).Code);
        });
    }

    [Fact]
    public void UsageErrorsExitTwo()
    {
        WithDir(new Dictionary<string, string> { ["a.cs"] = "var a = 1;" }, dir =>
        {
            var bad = new[]
            {
                Array.Empty<string>(),
                ["scan"],
                ["check", dir],
                ["scan", dir, "--format"],
                ["scan", dir, "--format", "xml"],
                ["scan", dir, "extra"],
                ["scan", dir, "--other"],
                ["scan", "--format", "md", "--format", "md"],
            };
            foreach (var args in bad)
            {
                var r = Run(args);
                Assert.Equal(2, r.Code);
                Assert.Contains("pii-log-review scan", r.Err, StringComparison.Ordinal);
                Assert.Equal(string.Empty, r.Out);
            }
        });
    }

    [Fact]
    public void MissingPathAndOversizedFileExitTwo()
    {
        var missing = Run("scan", Path.Combine(Path.GetTempPath(), "pii-review-does-not-exist"));
        Assert.Equal(2, missing.Code);
        Assert.Contains("path_not_found", missing.Err, StringComparison.Ordinal);
        WithDir(new Dictionary<string, string> { ["big.cs"] = new string('a', Scanner.MaxFileBytes + 1) }, dir =>
        {
            var r = RunScan(dir, "");
            Assert.Equal(2, r.Code);
            Assert.Contains("file_too_large", r.Err, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ReportEscapesAndNullChecks()
    {
        var finding = new Finding("a|b.cs", 1, "SK094-R01", "m");
        Assert.Contains("a\\|b.cs", Report.ToMarkdown([finding]), StringComparison.Ordinal);
        Assert.Throws<ArgumentNullException>(() => Report.ToJson(null!));
        Assert.Throws<ArgumentNullException>(() => Report.ToMarkdown(null!));
        using var w = new StringWriter(CultureInfo.InvariantCulture);
        Assert.Throws<ArgumentNullException>(() => Cli.Run(null!, w, w));
        Assert.Throws<ArgumentNullException>(() => Cli.Run([], null!, w));
        Assert.Throws<ArgumentNullException>(() => Cli.Run([], w, null!));
        Assert.StartsWith("usage: pii-log-review scan", Cli.Usage, StringComparison.Ordinal);
    }
}

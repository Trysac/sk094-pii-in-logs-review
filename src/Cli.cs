namespace Trysac.PiiInLogsReview;

/// <summary>Logic of the <c>pii-log-review</c> command line: <c>scan &lt;path&gt; [--format json|md]</c>. It reads no environment variables and uses no network.</summary>
public static class Cli
{
    /// <summary>The usage line printed on a usage error.</summary>
    public const string Usage = "usage: pii-log-review scan <path> [--format json|md]";

    /// <summary>Runs the command.</summary>
    /// <param name="args">The arguments, without the program name.</param>
    /// <param name="stdout">Receives the report.</param>
    /// <param name="stderr">Receives usage and error messages.</param>
    /// <returns>0 without findings, 1 with findings, 2 on a usage or input error.</returns>
    public static int Run(IReadOnlyList<string> args, TextWriter stdout, TextWriter stderr)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(stdout);
        ArgumentNullException.ThrowIfNull(stderr);
        if (args.Count < 2 || args[0] != "scan")
        {
            return UsageError(stderr);
        }
        string? path = null;
        var format = "json";
        for (var i = 1; i < args.Count; i++)
        {
            var arg = args[i];
            if (arg == "--format")
            {
                i++;
                if (i >= args.Count)
                {
                    return UsageError(stderr);
                }
                format = args[i];
            }
            else if (arg.StartsWith('-') || path is not null)
            {
                return UsageError(stderr);
            }
            else
            {
                path = arg;
            }
        }
        if (path is null || (format != "json" && format != "md"))
        {
            return UsageError(stderr);
        }
        IReadOnlyList<Finding> findings;
        try
        {
            findings = Scanner.ScanPath(path);
        }
        catch (PiiReviewException ex)
        {
            stderr.Write("error [" + ex.Code + "]: " + ex.Message + "\n");
            return 2;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            stderr.Write("error [io_error]: the path could not be read\n");
            return 2;
        }
        stdout.Write(format == "json" ? Report.ToJson(findings) : Report.ToMarkdown(findings));
        return findings.Count == 0 ? 0 : 1;
    }

    private static int UsageError(TextWriter stderr)
    {
        stderr.Write(Usage + "\n");
        return 2;
    }
}

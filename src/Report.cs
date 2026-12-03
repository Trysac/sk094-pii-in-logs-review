using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Trysac.PiiInLogsReview;

/// <summary>Renders findings as JSON or Markdown. Output is deterministic and never carries detected values.</summary>
public static class Report
{
    /// <summary>Renders findings as JSON (one finding per line, LF line endings).</summary>
    /// <param name="findings">The findings, already sorted.</param>
    /// <returns>The JSON text ending with a newline.</returns>
    public static string ToJson(IReadOnlyList<Finding> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);
        if (findings.Count == 0)
        {
            return "{\"count\":0,\"findings\":[]}\n";
        }
        var sb = new StringBuilder();
        sb.Append("{\"count\":").Append(findings.Count.ToString(CultureInfo.InvariantCulture)).Append(",\"findings\":[\n");
        for (var i = 0; i < findings.Count; i++)
        {
            var f = findings[i];
            sb.Append("{\"file\":").Append(Quote(f.File))
                .Append(",\"line\":").Append(f.Line.ToString(CultureInfo.InvariantCulture))
                .Append(",\"rule\":").Append(Quote(f.Rule))
                .Append(",\"message\":").Append(Quote(f.Message))
                .Append('}')
                .Append(i < findings.Count - 1 ? ",\n" : "\n");
        }
        return sb.Append("]}\n").ToString();
    }

    /// <summary>Renders findings as a Markdown report.</summary>
    /// <param name="findings">The findings, already sorted.</param>
    /// <returns>The Markdown text ending with a newline.</returns>
    public static string ToMarkdown(IReadOnlyList<Finding> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);
        var sb = new StringBuilder("# PII in logs review\n\n");
        if (findings.Count == 0)
        {
            return sb.Append("No findings.\n").ToString();
        }
        sb.Append("| File | Line | Rule | Message |\n|---|---|---|---|\n");
        foreach (var f in findings)
        {
            sb.Append("| ").Append(Cell(f.File)).Append(" | ")
                .Append(f.Line.ToString(CultureInfo.InvariantCulture)).Append(" | ")
                .Append(f.Rule).Append(" | ").Append(Cell(f.Message)).Append(" |\n");
        }
        return sb.ToString();
    }

    private static string Quote(string value)
    {
        return JsonSerializer.Serialize(value);
    }

    private static string Cell(string value)
    {
        return value.Replace("|", "\\|", StringComparison.Ordinal);
    }
}

namespace Trysac.PiiInLogsReview;

/// <summary>One finding: a location and a rule. It never carries the detected value.</summary>
/// <param name="File">The file path relative to the scanned root, with forward slashes.</param>
/// <param name="Line">The 1-based line of the log call.</param>
/// <param name="Rule">The rule id, for example <c>SK094-R01</c>.</param>
/// <param name="Message">The fixed description of the rule.</param>
public sealed record Finding(string File, int Line, string Rule, string Message);

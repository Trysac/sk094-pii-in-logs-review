using System.Text;
using System.Text.RegularExpressions;

namespace Trysac.PiiInLogsReview;

/// <summary>Heuristic static scanner for personal data and secrets in C# logging code. It never executes the code it reads.</summary>
public static class Scanner
{
    /// <summary>Largest source file, in characters or bytes, the scanner accepts.</summary>
    public const int MaxFileBytes = 1_048_576;

    /// <summary>Largest number of files one scan accepts.</summary>
    public const int MaxFiles = 10_000;

    private const int MaxStatementLines = 10;
    private const int MaxStatementChars = 4000;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);

    private static readonly Regex LogCall = Build(@"(?<!\w)\w*log\w*\s*\??\s*\.\s*(?<method>(?:Log|Trace|Debug|Information|Info|Warning|Warn|Error|Critical|Fatal|Verbose)\w*)\s*\(", true);
    private static readonly Regex BlockComment = Build(@"/\*[\s\S]*?\*/", false);
    private static readonly Regex Literal = Build(@"\$?@?\x22(?:[^\x22\\]|\\.|\x22\x22)*\x22", false);
    private static readonly Regex Placeholder = Build(@"\{([^{}]+)\}", false);
    private static readonly Regex Ident = Build(@"[A-Za-z_][A-Za-z0-9_]*", false);
    private static readonly Regex Word = Build(@"[A-Z]+(?![a-z])|[A-Z]?[a-z]+|\d+", false);
    private static readonly Regex HeaderIndex = Build(@"\[\s*\x22(?:proxy-authorization|authorization|set-cookie|cookie)\x22\s*\]", true);
    private static readonly Regex HeadersWhole = Build(@"\bHeaders\b(?!\s*\[)", false);
    private static readonly Regex Mask = Build(@"\w*(?:mask|redact|sanitize|scrub|hash|anonymi[sz]e)\w*\s*\(", true);
    private static readonly Regex Entity = Build(@"\b(?:user|customer|person|account|employee|patient|entity|model|dto|request|order)\.ToString\s*\(\s*\)", true);
    private static readonly Regex Serialize = Build(@"\b(?:JsonSerializer\.Serialize|JsonConvert\.SerializeObject)\s*\(", false);
    private static readonly Regex DataMember = Build(@"\.Data\b", false);
    private static readonly Regex Guard = Build(@"IsDevelopment|IsEnabled|#if\s+DEBUG|IsDebug|Debugger\.IsAttached", true);

    private static readonly HashSet<string> PersonalWords = new(StringComparer.Ordinal)
    {
        "email", "mail", "dni", "phone", "mobile", "ssn", "passport", "iban", "card",
        "password", "passwd", "pwd", "secret", "token", "birthdate",
    };

    private static readonly HashSet<string> AuthWords = new(StringComparer.Ordinal) { "authorization", "cookie", "cookies" };
    private static readonly HashSet<string> BodyWords = new(StringComparer.Ordinal) { "body", "payload" };
    private static readonly HashSet<string> BodyIdents = new(StringComparer.Ordinal) { "readtoend", "readasstringasync" };

    private static readonly HashSet<string> InputIdents = new(StringComparer.Ordinal)
    {
        "request", "input", "payload", "model", "dto", "command", "args", "parameters", "body", "data",
    };

    private static readonly Dictionary<string, string> Messages = new(StringComparer.Ordinal)
    {
        ["SK094-R01"] = "personal data or secret named value passed to a log call",
        ["SK094-R02"] = "whole object logged",
        ["SK094-R03"] = "Authorization header or cookie logged",
        ["SK094-R04"] = "request or response body logged without a filter",
        ["SK094-R05"] = "exception logged together with input data",
        ["SK094-R06"] = "debug-level log of personal data without an environment guard",
    };

    /// <summary>Gets the rule ids in stable order.</summary>
    public static IReadOnlyList<string> RuleIds { get; } = ["SK094-R01", "SK094-R02", "SK094-R03", "SK094-R04", "SK094-R05", "SK094-R06"];

    /// <summary>Returns the fixed description of a rule.</summary>
    /// <param name="rule">A rule id from <see cref="RuleIds"/>.</param>
    /// <returns>The description.</returns>
    /// <exception cref="PiiReviewException">The rule id is unknown (code <c>unknown_rule</c>).</exception>
    public static string Describe(string rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        if (!Messages.TryGetValue(rule, out var message))
        {
            throw new PiiReviewException("unknown_rule", "unknown rule id");
        }
        return message;
    }

    /// <summary>Scans one C# source text.</summary>
    /// <param name="file">The name reported in findings.</param>
    /// <param name="source">The source text, at most <see cref="MaxFileBytes"/> characters.</param>
    /// <returns>The findings sorted by file, line and rule.</returns>
    /// <exception cref="PiiReviewException">The source is too large or matching timed out.</exception>
    public static IReadOnlyList<Finding> ScanSource(string file, string source)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(source);
        if (source.Length > MaxFileBytes)
        {
            throw new PiiReviewException("source_too_large", "source exceeds the size limit");
        }
        var found = new List<Finding>();
        try
        {
            var plain = BlockComment.Replace(source, c => new string(c.Value.Select(ch => ch is '\n' or '\r' ? ch : ' ').ToArray()));
            var lines = plain.Split('\n');
            for (var k = 0; k < lines.Length; k++)
            {
                lines[k] = lines[k].TrimEnd('\r');
            }
            for (var i = 0; i < lines.Length; i++)
            {
                ScanLine(file, lines, i, found);
            }
        }
        catch (RegexMatchTimeoutException)
        {
            throw new PiiReviewException("scan_timeout", "pattern matching exceeded its time limit");
        }
        found.Sort(Compare);
        return found;
    }

    /// <summary>Scans a <c>.cs</c> file or every <c>.cs</c> file below a directory (skipping bin, obj, .git, node_modules).</summary>
    /// <param name="path">A file or directory path.</param>
    /// <returns>The findings sorted by file, line and rule.</returns>
    /// <exception cref="PiiReviewException">The path does not exist or a limit is exceeded.</exception>
    public static IReadOnlyList<Finding> ScanPath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var findings = new List<Finding>();
        if (File.Exists(path))
        {
            ScanFile(path, Path.GetFileName(path), findings);
        }
        else if (Directory.Exists(path))
        {
            var root = Path.GetFullPath(path);
            var rels = new List<string>();
            foreach (var full in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(root, full).Replace('\\', '/');
                if (IsSkipped(rel))
                {
                    continue;
                }
                rels.Add(rel);
                if (rels.Count > MaxFiles)
                {
                    throw new PiiReviewException("too_many_files", "too many files to scan");
                }
            }
            rels.Sort(StringComparer.Ordinal);
            foreach (var rel in rels)
            {
                ScanFile(Path.Combine(root, rel), rel, findings);
            }
        }
        else
        {
            throw new PiiReviewException("path_not_found", "path does not exist");
        }
        findings.Sort(Compare);
        return findings;
    }

    private static Regex Build(string pattern, bool ignoreCase)
    {
        var options = RegexOptions.CultureInvariant | (ignoreCase ? RegexOptions.IgnoreCase : RegexOptions.None);
        return new Regex(pattern, options, Timeout);
    }

    private static int Compare(Finding a, Finding b)
    {
        var byFile = string.CompareOrdinal(a.File, b.File);
        if (byFile != 0)
        {
            return byFile;
        }
        var byLine = a.Line.CompareTo(b.Line);
        return byLine != 0 ? byLine : string.CompareOrdinal(a.Rule, b.Rule);
    }

    private static bool IsSkipped(string rel)
    {
        var parts = rel.Split('/');
        for (var i = 0; i < parts.Length - 1; i++)
        {
            if (parts[i] is "bin" or "obj" or ".git" or "node_modules")
            {
                return true;
            }
        }
        return false;
    }

    private static void ScanFile(string full, string display, List<Finding> sink)
    {
        if (new FileInfo(full).Length > MaxFileBytes)
        {
            throw new PiiReviewException("file_too_large", "a source file exceeds the size limit");
        }
        sink.AddRange(ScanSource(display, File.ReadAllText(full)));
    }

    private static void ScanLine(string file, string[] lines, int i, List<Finding> found)
    {
        var line = lines[i];
        if (line.TrimStart().StartsWith("//", StringComparison.Ordinal))
        {
            return;
        }
        var matches = LogCall.Matches(line);
        if (matches.Count == 0)
        {
            return;
        }
        var rules = new SortedSet<string>(StringComparer.Ordinal);
        for (var k = 0; k < matches.Count; k++)
        {
            var m = matches[k];
            var last = k == matches.Count - 1;
            var end = last ? line.Length : matches[k + 1].Index;
            var tail = line[(m.Index + m.Length)..end];
            var sb = new StringBuilder(tail);
            var current = tail;
            var j = i;
            while (last && current.IndexOf(';') < 0 && j + 1 < lines.Length && j - i < MaxStatementLines)
            {
                j++;
                current = lines[j];
                sb.Append('\n').Append(current);
            }
            var args = sb.Length > MaxStatementChars ? sb.ToString(0, MaxStatementChars) : sb.ToString();
            var prefix = string.Join('\n', lines[Math.Max(0, i - 3)..i]) + "\n" + line[..m.Index];
            rules.UnionWith(Analyze(args, m.Groups["method"].Value, Guard.IsMatch(prefix)));
        }
        foreach (var rule in rules)
        {
            found.Add(new Finding(file, i + 1, rule, Describe(rule)));
        }
    }

    private static string StripMasked(string text, out bool any)
    {
        any = false;
        var sb = new StringBuilder();
        var pos = 0;
        while (true)
        {
            var m = Mask.Match(text, pos);
            if (!m.Success)
            {
                sb.Append(text, pos, text.Length - pos);
                return sb.ToString();
            }
            sb.Append(text, pos, m.Index - pos).Append(' ');
            var depth = 1;
            var k = m.Index + m.Length;
            while (k < text.Length && depth > 0)
            {
                if (text[k] == '(')
                {
                    depth++;
                }
                else if (text[k] == ')')
                {
                    depth--;
                }
                k++;
            }
            pos = k;
            any = true;
        }
    }

    private static List<string> Analyze(string args, string method, bool guarded)
    {
        var placeholders = new StringBuilder();
        var destructured = false;
        var code = Literal.Replace(args, lit =>
        {
            foreach (System.Text.RegularExpressions.Match p in Placeholder.Matches(lit.Value))
            {
                var inner = p.Groups[1].Value.TrimStart();
                destructured |= inner.StartsWith('@') || inner.StartsWith('$');
                placeholders.Append(StripMasked(inner, out _)).Append(' ');
            }
            return " ";
        });
        var strippedCode = StripMasked(code, out var maskedCode);
        var all = placeholders.ToString() + " " + strippedCode;
        var idents = new HashSet<string>(StringComparer.Ordinal);
        var words = new HashSet<string>(StringComparer.Ordinal);
        AddFacts(all, idents, words);
        var codeIdents = new HashSet<string>(StringComparer.Ordinal);
        var codeWords = new HashSet<string>(StringComparer.Ordinal);
        AddFacts(strippedCode, codeIdents, codeWords);
        var valueWords = maskedCode ? codeWords : words;
        var personal = valueWords.Overlaps(PersonalWords);
        var rules = new List<string>();
        if (personal)
        {
            rules.Add("SK094-R01");
        }
        if (destructured || Entity.IsMatch(code) || Serialize.IsMatch(code))
        {
            rules.Add("SK094-R02");
        }
        if (HeaderIndex.IsMatch(args) || words.Overlaps(AuthWords) || HeadersWhole.IsMatch(all))
        {
            rules.Add("SK094-R03");
        }
        if (valueWords.Overlaps(BodyWords) || idents.Overlaps(BodyIdents))
        {
            rules.Add("SK094-R04");
        }
        if (codeIdents.Any(IsException) && (idents.Overlaps(InputIdents) || DataMember.IsMatch(code)))
        {
            rules.Add("SK094-R05");
        }
        var debug = method.Contains("Debug", StringComparison.OrdinalIgnoreCase) || args.Contains("LogLevel.Debug", StringComparison.Ordinal);
        if (personal && debug && !guarded)
        {
            rules.Add("SK094-R06");
        }
        return rules;
    }

    private static bool IsException(string ident)
    {
        return ident is "ex" or "e" or "exception" or "err" || ident.EndsWith("exception", StringComparison.Ordinal);
    }

    private static void AddFacts(string text, HashSet<string> idents, HashSet<string> words)
    {
        foreach (System.Text.RegularExpressions.Match m in Ident.Matches(text))
        {
            var name = m.Value;
            idents.Add(name.ToLowerInvariant());
            var parts = new List<string>();
            foreach (System.Text.RegularExpressions.Match w in Word.Matches(name))
            {
                parts.Add(w.Value.ToLowerInvariant());
            }
            if (!parts.Contains("cancellation"))
            {
                words.UnionWith(parts);
            }
        }
    }
}

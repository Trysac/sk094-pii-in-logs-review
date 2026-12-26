# pii-in-logs-review

Static reviewer for C# logging code. It finds personal data and secrets that leak into logs through interpolated values, whole-object logging, Authorization headers and cookies, request or response bodies, and exceptions logged together with input data. It reads source text only: it never reads real logs, never runs the code it reads, uses no network and reads no environment variables. Findings report only file, line and rule, never the matched value.

## Install

The NuGet package is not published yet. Reference the library from a checkout:

```
git clone https://github.com/Trysac/sk094-pii-in-logs-review.git
dotnet add <your-project>.csproj reference sk094-pii-in-logs-review/src/Library.csproj
```

The package targets net10.0 and has no dependencies outside the base class library. The `pii-log-review scan <path> [--format json|md]` logic is the public method `Cli.Run(args, stdout, stderr)`; the `cli/` console host passes its arguments and returns the exit code. From a checkout, run `dotnet run --project cli -- scan <path> [--format json|md]`; `dotnet publish cli -c Release` produces the `pii-log-review` executable. A lite skill that runs without building anything is in `skill/pii-in-logs-review/`.

## Use it in an agent

To use it in an agent, copy the folder `skill/pii-in-logs-review/` to where it looks for skills (Claude Code: `~/.claude/skills/`), start a new session and ask for the task ("Check whether we log personal data.") or call `/pii-in-logs-review`.

## Usage

```csharp
using Trysac.PiiInLogsReview;

var findings = Scanner.ScanSource("Svc.cs", "_logger.LogInformation(\"{Email}\", email);");
Console.Write(Report.ToJson(findings));
```

Output:

```json
{"count":1,"findings":[
{"file":"Svc.cs","line":1,"rule":"SK094-R01","message":"personal data or secret named value passed to a log call"}
]}
```

## Public API

- `Scanner.ScanSource(string file, string source)`: scans one C# source text; returns `IReadOnlyList<Finding>` sorted by file, line and rule.
- `Scanner.ScanPath(string path)`: scans one `.cs` file or every `.cs` file below a directory, skipping `bin`, `obj`, `.git` and `node_modules`.
- `Scanner.RuleIds` and `Scanner.Describe(string rule)`: the rule ids SK094-R01 to SK094-R06 and their fixed descriptions.
- `Report.ToJson(findings)` and `Report.ToMarkdown(findings)`: deterministic renderers; both end with a newline.
- `Cli.Run(IReadOnlyList<string> args, TextWriter stdout, TextWriter stderr)` and `Cli.Usage`: command line logic, returns 0, 1 or 2.
- `Finding(string File, int Line, string Rule, string Message)`: one finding; it never carries the detected value.
- `Text.Normalize(string input)`: trims and lower-cases text.

Errors:

- `PiiReviewException` with a stable `Code`: `source_too_large`, `file_too_large`, `too_many_files`, `path_not_found`, `scan_timeout`, `unknown_rule`.
- `BlankInputException` (an `ArgumentException`) from `Text.Normalize` when nothing is left after trimming.
- `ArgumentNullException` for every null argument.
- In `Cli.Run`, I/O failures are written as `io_error` and return 2.

Limits: 1,048,576 characters per source file, 10,000 files per scan, 1 second per regular expression match, and 10 lines or 4,000 characters per logging statement. Only `.cs` files are read.

Options: `--format json` (default) or `--format md`. Any other flag is a usage error.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | No findings |
| 1 | Findings |
| 2 | Usage error or unreadable input |

## Why not a runtime redactor

The u039-redacting-logger and u009-pii-redactor projects mask values at run time. This tool is a static review of source code: it finds the logging calls that would leak data, before they run.

The scanner is heuristic: expect false positives and false negatives, and review each finding. Security notes are in [docs/SECURITY.md](docs/SECURITY.md).
# Architecture

## Purpose

`Trysac.PiiInLogsReview` is a small, dependency-free .NET library. It reviews C# logging code for personal data and secrets that leak into logs: interpolated values, whole-object logging, headers, request bodies and exceptions. It reports file, line and rule, never the matched value.

## Shape

```text
caller code --> namespace Trysac.PiiInLogsReview (src/)
                    |
                    +-- Scanner: regex-based, line and statement heuristics
                    +-- Report: JSON and Markdown renderers
                    +-- Cli: argument parsing and exit codes
                    +-- Text: text helpers
                    +-- Finding (record), PiiReviewException, BlankInputException
```

- **Public API**: every `public` type and member of the assembly.
- **Errors**: `PiiReviewException` carries a stable `Code`; `BlankInputException` is an `ArgumentException`; null arguments throw `ArgumentNullException`. The library itself does not exit the process; `Cli.Run` returns the exit code.
- **Side effects**: `Scanner.ScanPath` and `Cli.Run` read files from disk. Nothing else performs I/O. The library reads no environment variables and uses no network.
- **Analysis**: the scanner never executes the code it reads. Block comments are blanked and line comments skipped before matching. Matching uses regular expressions with a one-second timeout.

## Quality contract

The unit, property and fixture tests live in `tests/`; see [TESTING.md](TESTING.md).

## Decisions

No architecture decision records are included in this repository yet.
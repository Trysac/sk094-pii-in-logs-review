# Security notes

## Threat model

`Trysac.PiiInLogsReview` is a library that reads C# source text. It never executes that code, uses no network and reads no environment variables.

Defended:

- **Leaking detected values**: findings and reports contain only file, line, rule and a fixed message. The matched value is never written to stdout or stderr.
- **Code execution from analysed files**: source text is only matched with regular expressions; nothing is compiled or run.
- **Denial of service by input**: a source file above 1,048,576 characters is rejected; a scan above 10,000 files is rejected; each regular expression match has a one-second timeout, reported as `scan_timeout`; a logging statement is examined over at most 10 lines or 4,000 characters.
- **Unsafe paths**: only `.cs` files are read, and `bin`, `obj`, `.git` and `node_modules` folders are skipped.
- **Non-deterministic output**: findings are sorted by file, line and rule, and reports use ordinal ordering.
- **Supply chain**: the library has no run-time dependencies; test packages are pinned to exact versions and recorded in `packages.lock.json`.

Not defended:

- **False negatives**: the scanner is heuristic and line or statement based. Values named without a personal-data word, data passed through helpers it cannot see, and logging calls with unusual names can be missed.
- **False positives**: names such as `Mailbox` or masked helpers can be flagged or skipped incorrectly. Review every finding.
- **Data outside logging calls**: values written with `Console.WriteLine`, `Debug.WriteLine` or other sinks are not reviewed except where they match the rules.
- **Real logs**: the tool never inspects runtime output.
- **Malicious source designed to evade the regular expressions**: the rules are not a parser; a determined author can hide a leak.
- **Compromised host or caller**: the library trusts its caller and the file system it is given.

To report a vulnerability, see the repository issue tracker.
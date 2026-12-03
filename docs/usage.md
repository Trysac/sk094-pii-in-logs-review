# Usage

```
pii-log-review scan <path> [--format json|md]
```

`Cli.Run(args, stdout, stderr)` implements this command in the library.

- `<path>`: a `.cs` file or a directory. Directories are scanned recursively; `bin`, `obj`, `.git` and `node_modules` are skipped.
- `--format json` (default) prints `{"count":N,"findings":[...]}` with one finding per line (`file`, `line`, `rule`, `message`).
- `--format md` prints a Markdown table.

Findings are sorted by file (ordinal), line and rule, so output is byte-identical across runs. The tool reads no environment variables, uses no network and never prints a detected value.

Limits: 1,048,576 characters per file, 10,000 files per scan; over a limit the scan fails with exit 2.

## Exit codes

- `0` no findings
- `1` findings
- `2` usage error, missing path or limit exceeded

Errors are `PiiReviewException` with a stable `Code` (`path_not_found`, `file_too_large`, `source_too_large`, `too_many_files`, `scan_timeout`, `unknown_rule`).

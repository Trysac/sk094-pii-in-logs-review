---
name: pii-in-logs-review
description: "Review C# logging code for personal data and secrets leaking into logs: interpolated values, whole-object logging, headers and exceptions. Never prints the matched value, only file, line and rule. Use when auditing C# logging for personal data or secrets."
metadata:
  version: "1.0.0"
---

# pii-in-logs-review (lite)

## When to use

- "Check whether we log personal data", "log audit", privacy audit preparation.
- Code such as `_logger.LogInformation($"...{user}")`, Serilog `{@Request}`, logging of `Authorization`, request bodies or exceptions with data.

Defensive use on your own code only.

## When NOT to use

- Logging code in languages other than C#: the rules target C#.
- Secrets in infrastructure files: use iac-secrets-review.
- A full privacy assessment: use dpia-privacy-by-design.
- Already shipped logs in a log store: the review reads code; purge stored data with your logging platform.
- Personal data in LLM traces: review span attributes with genai-otel-instrumentation.

## Agent flow

1. Find the logging framework (ILogger, Serilog, NLog).
2. Run `sh scripts/scan.sh <path>`; it covers rules R01 (personal data names) and R03 (Authorization or cookie).
3. Review each finding by variable and property name; never copy the value into the report.
4. Propose masking, exclusion lists or a log DTO.
5. Add tests that fail if the leak returns.
6. Deliver the report using `references/checklist.md`.

## Output

One line per finding: `file:line: RULE message`. Exit 0 no findings, 1 findings, 2 usage error. The scripts need only POSIX sh, grep-style awk and no build.

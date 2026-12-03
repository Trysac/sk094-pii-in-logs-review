# Project record

## Objective

Review C# logging code for personal data and secrets that leak into logs: interpolated values, whole-object logging, headers, request bodies and exceptions. Report only file, line and rule, never the matched value. The tool reads source code, not real logs.

## Scope

- In scope: a deterministic static review of `.cs` files, with JSON and Markdown reports and exit codes 0, 1 and 2; the rules SK094-R01 to SK094-R06; a lite skill with POSIX sh and awk scripts for SK094-R01 and SK094-R03 that runs without building the CLI.
- Out of scope: reading production logs; redacting or rewriting existing data; legal or regulatory compliance. Dependencies or I/O beyond the current design need an accepted decision record.

## Timeline

| Date | Event |
|---|---|
| 2026 | Repository created from the factory utility template. |

## Effort metrics

Measured values only; a value that has not been measured stays "pending measurement".

| Metric | Value |
|---|---|
| Tokens (input / output) | 1329598 / 101452 |
| Hours (human) | pending measurement |
| Cost (USD) | 1.2267 |

## Factory run sk094 (measured from API usage)

| Date (UTC) | Phase | Model | Batch | Input | Output | Cache write | Cache read | Cost (USD) |
|---|---|---|---|---|---|---|---|---|
| 2026-12-03 | generation | claude-sonnet-5-5 | yes | 4534 | 58888 | 6009 | 0 | 0.3110 |
| 2026-12-03 | fix-1 | claude-sonnet-5-5 | no | 12 | 1059 | 10592 | 107857 | 0.0864 |
| 2026-12-03 | fix-2 | claude-sonnet-5-5 | no | 16 | 2036 | 12017 | 143351 | 0.1071 |
| 2026-12-03 | audit | claude-sonnet-5-5 | no | 18 | 6949 | 42757 | 207822 | 0.1972 |
| 2026-12-03 | fix-3 | claude-sonnet-5-5 | no | 34 | 23188 | 59829 | 786644 | 0.4602 |
| 2026-12-03 | threat-model | claude-sonnet-5-5 | no | 6 | 979 | 17178 | 43424 | 0.0571 |
| 2026-12-03 | docs | claude-haiku-5-5 | no | 35880 | 8353 | 0 | 0 | 0.0078 |

Total: $1.2267. Prices: Anthropic list prices. Providers serve the current version of each model id, so the date tells which version answered; versions, launch stages and price sources per line are in the factory's model register (docs/MODELS.md).

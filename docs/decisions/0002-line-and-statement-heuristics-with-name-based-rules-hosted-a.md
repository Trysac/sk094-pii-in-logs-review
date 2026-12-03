# Line and statement heuristics with name-based rules, hosted as a library CLI

Status: accepted (generated, pending human review)

## Context

The reviewer must flag personal data and secrets in C# logging code without running it, without network or environment access, and without ever printing the matched value. The template allows no new project files and no dependencies, so a Roslyn-based analysis and a separate executable project are unavailable.

## Decision

Implement the scanner with the standard library only: a regex finds a logging call, the statement up to the next semicolon is analysed, string literals are reduced to their placeholders, and identifiers are split into camel-case words that are matched against fixed word sets. Findings carry only file, line, rule and a fixed message, and are sorted ordinally. The command line logic is the public Cli.Run so any console host can expose it.

## Consequences

Output is deterministic and values cannot leak because they are never copied into results. The approach is heuristic: it cannot follow data flow, flags names such as TokenCount, and misses leaks in renamed variables. Hosting a console executable needs a separate project added by a human.

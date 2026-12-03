# Rules

All rules are line and statement heuristics over `*.cs` files. A statement starts at a logging call (ILogger, Serilog, NLog style) and ends at the next semicolon (at most 10 lines).

## SK094-R01

**What:** a variable or placeholder named like personal data or a secret (email, dni, phone, ssn, passport, iban, card, password, secret, token, birth date) in a log call.
**Why:** these values then live in log storage.
**Fix:** log an opaque id, or mask the value before logging.
**Caveat:** names only; `{TokenCount}` is flagged, a masking call (Mask, Redact, Sanitize, Scrub, Hash) suppresses the finding.

## SK094-R02

**What:** a whole object is logged: `{@user}` or `{$user}` placeholders, `ToString()` of an entity, JSON serialization inside the call.
**Why:** every property, including personal ones, ends in the log.
**Fix:** log selected properties or a log DTO, or configure destructuring policies.
**Caveat:** any destructured object is flagged, even a harmless one.

## SK094-R03

**What:** an Authorization header or cookie is logged, or the whole `Headers` collection.
**Why:** it carries credentials and session tokens.
**Fix:** log an allow-list of headers.
**Caveat:** a plain mention of the word in a message is not flagged; a variable named after it is.

## SK094-R04

**What:** a request or response body or payload is logged without a masking or filtering call.
**Why:** bodies hold arbitrary personal data.
**Fix:** log size and content type, or a filtered copy.
**Caveat:** names only.

## SK094-R05

**What:** an exception is logged together with input data (request, input, payload, model, dto, command, `.Data`).
**Why:** the input is copied into the log with the stack trace.
**Fix:** log the exception and opaque ids only.
**Caveat:** a variable named `e` or `ex` is treated as an exception.

## SK094-R06

**What:** a Debug-level call (or `LogLevel.Debug`) that also triggers R01, with no environment guard (IsDevelopment, IsEnabled, `#if DEBUG`) in the three preceding lines.
**Why:** Debug often reaches production by configuration.
**Fix:** guard by environment or remove the personal data.
**Caveat:** guards farther away are not seen.

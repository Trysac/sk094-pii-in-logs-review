# Lite heuristic review of C# logging calls: R01 and R03. Data only patterns, never executed.
# Usage: awk -v file=name -f scan.awk input.cs
# Comments are dropped, string literals are dropped except their {placeholders}, a call
# continues over the following lines until a semicolon, masked and cancellation names are ignored.
function clean(s,   i, c, d, out, instr, inbrace, keep) {
    out = ""
    keep = 0
    instr = 0
    inbrace = 0
    for (i = 1; i <= length(s); i++) {
        c = substr(s, i, 1)
        d = substr(s, i + 1, 1)
        if (inblock) {
            if (c == "*" && d == "/") { inblock = 0; i++ }
            continue
        }
        if (instr) {
            if (c == "\\") { i++; continue }
            if (c == "\"") { instr = 0; out = out " "; continue }
            if (keep) { out = out c; continue }
            if (c == "{") { inbrace = 1 }
            else if (c == "}") { inbrace = 0; out = out " " }
            else if (inbrace) { out = out c }
            continue
        }
        if (c == "\"") { instr = 1; keep = (out ~ /\[[ \t]*$/); continue }
        if (c == "/" && d == "/") { break }
        if (c == "/" && d == "*") { inblock = 1; i++; continue }
        out = out c
    }
    return out
}
function analyze(text, n,   low) {
    low = tolower(text)
    gsub(/[a-z0-9_]*(mask|redact|sanitize|scrub|hash)[a-z0-9_]*[ \t]*\([^()]*\)/, " ", low)
    gsub(/cancellation[a-z0-9_]*/, " ", low)
    if (low ~ /(email|dni|phone|mobile|ssn|passport|iban|password|passwd|secret|token)/) {
        print file ":" n ": SK094-R01 personal data or secret named value in a log call"
    }
    if (low ~ /authorization|cookie/) {
        print file ":" n ": SK094-R03 Authorization header or cookie in a log call"
    }
}
{
    cl = clean($0)
    if (pending == "") {
        low = tolower(cl)
        if (match(low, /log[a-z0-9_]*[ \t]*[?]?[ \t]*\.[ \t]*(log|trace|debug|information|info|warn|error|critical|fatal|verbose)[a-z]*[ \t]*\(/) == 0) { next }
        pending = substr(cl, RSTART)
        startn = NR
        count = 0
    } else {
        pending = pending " " cl
        count++
    }
    if (index(pending, ";") > 0 || count >= 10) {
        analyze(pending, startn)
        pending = ""
    }
}
END {
    if (pending != "") { analyze(pending, startn) }
}

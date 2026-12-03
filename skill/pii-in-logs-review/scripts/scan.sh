#!/bin/sh
# Lite review of C# logging code (R01, R03). Prints file:line: RULE message, never the matched value.
# Exit 0 no findings, 1 findings, 2 usage error.
if [ "$#" -ne 1 ]; then
    echo "usage: scan.sh <path>" >&2
    exit 2
fi
if [ ! -e "$1" ]; then
    echo "error: path not found" >&2
    exit 2
fi
dir=$(dirname "$0")
out=$(find "$1" -type f -name '*.cs' ! -path '*/bin/*' ! -path '*/obj/*' | sort | while read -r file; do
    awk -v file="$file" -f "$dir/scan.awk" "$file"
done)
if [ -n "$out" ]; then
    printf '%s\n' "$out"
    exit 1
fi
exit 0

#!/usr/bin/env bash
# Converts seating plan files of version 1.2 and earlier (Dutch file format) to the current file
# format, e.g. exports someone shared before they updated. The app converts its own saved data
# automatically; this is for loose files.
#
#   scripts/convert-files.sh [--app <program>] [options] <file or folder>...
#
#   --app <program>     the program to use; without it the script looks for the installed app,
#                       then for a download in this folder, then it runs from source with uv
#   --output <folder>   put the converted files in this folder
#   --in-place          replace the files themselves; originals are kept as <file>.bak
#
# The work is done by `orchestra-seating-plan --convert`; --help shows all details.
set -euo pipefail

repo=$(cd "$(dirname "$0")/.." && pwd)
fail() { echo "Error: $*" >&2; exit 2; }

app=""
if [[ "${1:-}" == --app ]]; then
    [[ $# -ge 2 ]] || fail "--app needs a program"
    app=$2
    shift 2
    [[ -f "$app" && -x "$app" ]] || fail "'$app' is not an executable program"
    [[ "$app" == */* ]] || app=./$app
else
    for candidate in "$(command -v orchestra-seating-plan || true)" "$HOME/.local/bin/orchestra-seating-plan" \
        "/Applications/Orchestra Seating Plan.app/Contents/MacOS/OrchestraSeatingPlan" \
        "$PWD"/OrchestraSeatingPlan-*-linux-*; do
        if [[ -f "$candidate" && -x "$candidate" ]]; then
            app=$candidate
            break
        fi
    done
fi

[[ -z "$app" ]] || exec "$app" --convert "$@"
command -v uv >/dev/null || fail "the app was not found; install it (see INSTALL.md) or use --app <program>"
exec uv run --quiet --no-dev --project "$repo" orchestra-seating-plan --convert "$@"

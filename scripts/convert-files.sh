#!/usr/bin/env bash
# Converts seating plan files of version 1.2 and earlier (Dutch file format) to the file
# format of version 1.3 and later, e.g. exports someone shared before they updated.
# The app converts its own saved data automatically; this is for loose files.
#
#   scripts/convert-files.sh [--app <program>] [options] <file or folder>...
#
#   --app <program>     the OrkestStoelenplan program to use; without it the script looks
#                       for the installed app, then for a build in this repository
#   --output <folder>   put the converted files in this folder
#   --in-place          replace the files themselves; originals are kept as <file>.bak
#
# Without options "plan.json" becomes "plan-converted.json" and a folder "data" becomes
# "data-converted/". The work is done by `OrkestStoelenplan --convert`; run
# `scripts/convert-files.sh --help` for all details.

set -euo pipefail

repo=$(cd "$(dirname "$0")/.." && pwd)

fail() { echo "Error: $*" >&2; exit 2; }

app=""
args=()
while [[ $# -gt 0 ]]; do
    case "$1" in
        --app) [[ $# -ge 2 ]] || fail "--app needs a program"; app=$2; shift 2 ;;
        --app=*) app=${1#--app=}; shift ;;
        *) args+=("$1"); shift ;;
    esac
done

# Programs that might be the app: installed (scripts/install-linux.sh), on the PATH, a
# downloaded release in the current folder, or a build in this repository (newest first).
candidates() {
    local name
    for name in orkest-stoelenplan OrkestStoelenplan; do
        command -v "$name" 2>/dev/null || true
    done
    echo "$HOME/.local/bin/orkest-stoelenplan"
    ls -t "$PWD"/OrkestStoelenplan "$PWD"/OrkestStoelenplan-*-{linux,osx}-* \
        "$repo"/publish/*/OrkestStoelenplan \
        "$repo"/src/OrchestraSeating.Desktop/bin/*/net*/OrkestStoelenplan 2>/dev/null || true
}

# Whether a program knows --convert (version 1.3 and later). Asked without a display, so an
# older version that does not know the option cannot open its window.
supports_convert() {
    local output
    output=$(env -u DISPLAY -u WAYLAND_DISPLAY timeout 20 "$1" --convert --help </dev/null 2>/dev/null) || true
    [[ "$output" == *"--convert [options]"* ]]
}

if [[ -n "$app" ]]; then
    [[ -f "$app" && -x "$app" ]] || fail "'$app' is not an executable program"
    supports_convert "$app" || fail "'$app' cannot convert files; use version 1.3 or later"
    exec "$app" --convert "${args[@]}"
fi

declare -A seen=()
while read -r candidate; do
    [[ -n "$candidate" && -f "$candidate" && -x "$candidate" ]] || continue
    real=$(realpath "$candidate")
    [[ -z "${seen[$real]:-}" ]] || continue
    seen[$real]=1
    if supports_convert "$candidate"; then
        exec "$candidate" --convert "${args[@]}"
    fi
    echo "Skipping $candidate: this version cannot convert files (it is older than 1.3)." >&2
done < <(candidates)

# No suitable program found: run from source if the .NET SDK is there.
if command -v dotnet >/dev/null && [[ -d "$repo/src/OrchestraSeating.Desktop" ]]; then
    echo "Running the converter from source (this takes a moment)..." >&2
    exec dotnet run --project "$repo/src/OrchestraSeating.Desktop" -v quiet -- --convert "${args[@]}"
fi

fail "no OrkestStoelenplan of version 1.3 or later found. Install or update the app (scripts/install-linux.sh), or give the downloaded program with --app <program>."

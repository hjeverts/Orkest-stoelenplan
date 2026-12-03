#!/usr/bin/env bash
# Makes the screenshots of the main window in every language (docs/screenshots/), and the
# seating plan and member list PDFs to look at, without opening a window: the tests render
# the app off-screen exactly as it appears (Skia, Inter font), with a demo orchestra of
# invented names.
#
#   scripts/screenshots.sh [folder]     default folder: docs/screenshots
#
# Only the PNGs belong in the repository; the PDFs are for checking by eye.
set -euo pipefail

cd "$(dirname "$0")/.."
folder="$(realpath -m "${1:-docs/screenshots}")"
mkdir -p "$folder"

ORKEST_SCREENSHOTS="$folder" dotnet test tests/OrchestraSeating.Tests -nologo -v quiet \
    --filter "FullyQualifiedName~TextFitTests.Main_window_texts_fit|FullyQualifiedName~PdfTests"

echo "Screenshots and PDFs in $folder:"
ls -1 "$folder"

#!/usr/bin/env bash
# Installs Orkest stoelenplan for the current user on Linux, with a menu item and icon,
# so the app starts from the app launcher or with `orkest-stoelenplan`.
#
#   scripts/install-linux.sh                 build (needs the dotnet SDK 10) and install
#   scripts/install-linux.sh <file>          install a ready-made program file, e.g. a
#                                            downloaded OrkestStoelenplan-<version>-linux-x64
#   scripts/install-linux.sh --uninstall     remove the installation again
#
#   --scale=<factor>    let the app scale itself, e.g. --scale=1.5 with fractional scaling
#                       under Hyprland with force_zero_scaling (see README)
#   --language=<code>   name the menu item in one language only: en, nl or de. Without it
#                       the menu item follows the language of the desktop ("Orchestra
#                       Seating Plan", "Orkest stoelenplan", "Orchester-Sitzplan").
#
# No root needed: everything goes into ~/.local. Saved arrangements
# (~/.local/share/Orkest.Stoelenplan/) are never touched, not even when uninstalling.
# Running it again updates the installation.

set -euo pipefail

cd "$(dirname "$0")/.."

ID=orkest-stoelenplan                # program name, name of the .desktop file and the icon
WM_CLASS=OrkestStoelenplan           # window class of the app (= AssemblyName), for task bars
PROJECT=src/OrchestraSeating.Desktop
ASSETS=$PROJECT/Assets

DATA=${XDG_DATA_HOME:-$HOME/.local/share}
BIN_DIR=$HOME/.local/bin
PROGRAM=$BIN_DIR/$ID
DESKTOP=$DATA/applications/$ID.desktop
ICON_SVG=$DATA/icons/hicolor/scalable/apps/$ID.svg
ICON_PNG=$DATA/icons/hicolor/256x256/apps/$ID.png

fail() { echo "Error: $*" >&2; exit 1; }
step() { echo "==> $*"; }

# Menu item texts per language. English is the default; a new language only needs a line in
# each table (see docs/adding-a-language.md).
declare -A MENU_NAME=(
    [en]="Orchestra Seating Plan"
    [nl]="Orkest stoelenplan"
    [de]="Orchester-Sitzplan"
)
declare -A MENU_COMMENT=(
    [en]="Make a seating plan for the orchestra"
    [nl]="Stoelenplan voor het orkest maken"
    [de]="Sitzplan für das Orchester erstellen"
)
# Search words, in all languages together, so the app is found whatever the desktop language.
KEYWORDS="orchestra;band;seating;seating plan;orkest;stoelen;stoelenplan;opstelling;Orchester;Sitzplan;Sitzordnung;"

refresh_caches() {
    command -v update-desktop-database >/dev/null && update-desktop-database -q "$DATA/applications" || true
    command -v gtk-update-icon-cache >/dev/null && gtk-update-icon-cache -q -t "$DATA/icons/hicolor" 2>/dev/null || true
}

source_file=""
uninstall=false
scale=""
language=""
for arg in "$@"; do
    case "$arg" in
        # --verwijder and --schaal are the option names before version 1.3.
        --uninstall|--verwijder) uninstall=true ;;
        --scale=*|--schaal=*)
            scale=${arg#*=}
            [[ "$scale" =~ ^[0-9]+([.][0-9]+)?$ ]] || fail "the scale must be a number, e.g. 1.5" ;;
        --language=*)
            language=${arg#*=}
            [[ -n "${MENU_NAME[$language]:-}" ]] \
                || fail "unknown language '$language'; choose one of: ${!MENU_NAME[*]}" ;;
        -h|--help) sed -n '2,18p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
        -*) fail "unknown option $arg" ;;
        *) [[ -z "$source_file" ]] || fail "too many arguments"; source_file=$arg ;;
    esac
done

# --- Uninstall --------------------------------------------------------------------

if $uninstall; then
    step "Uninstalling"
    rm -fv "$PROGRAM" "$DESKTOP" "$ICON_SVG" "$ICON_PNG"
    refresh_caches
    echo "Done. Your arrangements in $DATA/Orkest.Stoelenplan/ have been kept."
    exit 0
fi

# --- Find or build the program ----------------------------------------------------

if [[ -n "$source_file" ]]; then
    [[ -f "$source_file" ]] || fail "file '$source_file' not found"
else
    case "$(uname -m)" in
        x86_64) rid=linux-x64 ;;
        aarch64|arm64) rid=linux-arm64 ;;
        *) fail "processor $(uname -m) is not supported" ;;
    esac
    command -v dotnet >/dev/null || fail "dotnet (SDK 10) is not installed; install it, or give a downloaded program file"
    step "Building for $rid"
    dotnet publish "$PROJECT" -c Release -r "$rid" \
        --self-contained true -p:PublishSingleFile=true \
        -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true \
        -p:DebugType=none -o "publish/$rid" -v quiet -nologo
    source_file=publish/$rid/OrkestStoelenplan
fi

# --- Install ----------------------------------------------------------------------

step "Installing in ~/.local"
install -Dm755 "$source_file" "$PROGRAM"
install -Dm644 "$ASSETS/icon.svg" "$ICON_SVG"
install -Dm644 "$ASSETS/icon.png" "$ICON_PNG"
mkdir -p "$(dirname "$DESKTOP")"
{
    echo "[Desktop Entry]"
    echo "Type=Application"
    if [[ -n "$language" ]]; then
        echo "Name=${MENU_NAME[$language]}"
        echo "Comment=${MENU_COMMENT[$language]}"
    else
        # Name= is the English default; Name[nl]= etc. are picked by the desktop's language.
        echo "Name=${MENU_NAME[en]}"
        echo "Comment=${MENU_COMMENT[en]}"
        for code in $(printf '%s\n' "${!MENU_NAME[@]}" | sort); do
            [[ $code == en ]] && continue
            echo "Name[$code]=${MENU_NAME[$code]}"
            echo "Comment[$code]=${MENU_COMMENT[$code]}"
        done
    fi
    echo "Exec=${scale:+env AVALONIA_GLOBAL_SCALE_FACTOR=$scale }\"$PROGRAM\""
    echo "Icon=$ID"
    echo "Terminal=false"
    echo "Categories=Office;"
    echo "Keywords=$KEYWORDS"
    echo "StartupWMClass=$WM_CLASS"
} > "$DESKTOP"
refresh_caches

echo "  program:    $PROGRAM"
echo "  menu item:  $DESKTOP"
echo "  icon:       $ICON_SVG"
case ":$PATH:" in
    *":$BIN_DIR:"*) ;;
    *) echo "Note: $BIN_DIR is not in your PATH; starting from the launcher still works." ;;
esac
# The name the menu shows now: the chosen language, else the desktop's, else English.
if [[ -z "$language" ]]; then
    language=${LC_ALL:-${LC_MESSAGES:-${LANG:-en}}}
    language=${language%%[_.@]*}
    [[ -n "${MENU_NAME[$language]:-}" ]] || language=en
fi
echo "Done. Start the app from your app launcher (\"${MENU_NAME[$language]}\") or with: $ID"

#!/usr/bin/env bash
# Installs Orchestra Seating Plan for the current user on Linux, with a menu item and icon.
#
#   scripts/install-linux.sh <file>        install a downloaded OrchestraSeatingPlan-<version>-linux-x64
#   scripts/install-linux.sh               build the app from this source code (needs uv) and install it
#   scripts/install-linux.sh --menu-only   only the menu item, for an app installed with pipx or uv
#   scripts/install-linux.sh --uninstall   remove the installation again
#
#   --scale=<factor>    make everything in the app larger, e.g. --scale=1.25
#   --language=<code>   the menu item in one language: en, nl or de. Without it, it follows the
#                       language of the desktop.
#
# No root needed: everything goes into ~/.local. An installation of version 1.x by this script is
# replaced. Your seating plans are never touched. Running it again updates the installation.
set -euo pipefail

root=$(cd "$(dirname "$0")/.." && pwd)

ID=orchestra-seating-plan     # program, .desktop file and icon
OLD_ID=orkest-stoelenplan     # the same in version 1.x
DATA=${XDG_DATA_HOME:-$HOME/.local/share}
BIN_DIR=$HOME/.local/bin
PROGRAM=$BIN_DIR/$ID
DESKTOP=$DATA/applications/$ID.desktop
ICONS=$DATA/icons/hicolor

fail() { echo "Error: $*" >&2; exit 1; }
step() { echo "==> $*"; }

# What the menu item says about the app; the name is the same in every language. A new language
# only needs a line here (see docs/adding-a-language.md).
declare -A MENU_COMMENT=(
    [en]="Make a seating plan for the orchestra"
    [nl]="Stoelenplan voor het orkest maken"
    [de]="Sitzplan für das Orchester erstellen"
)
# Search words, in all languages together, so the app is found whatever the desktop language.
KEYWORDS="orchestra;band;seating;seating plan;orkest;stoelen;stoelenplan;opstelling;Orchester;Sitzplan;Sitzordnung;"

refresh_caches() {
    if command -v update-desktop-database >/dev/null; then
        update-desktop-database -q "$DATA/applications" || true
    fi
    if command -v gtk-update-icon-cache >/dev/null; then
        gtk-update-icon-cache -q -t "$ICONS" 2>/dev/null || true
    fi
}

# The menu item and icons of one version of the app.
remove_menu() { rm -fv "$DATA/applications/$1.desktop" "$ICONS/scalable/apps/$1.svg" "$ICONS/256x256/apps/$1.png"; }

source_file=""
uninstall=false
menu_only=false
scale=""
language=""
for arg in "$@"; do
    case "$arg" in
        --uninstall) uninstall=true ;;
        --menu-only) menu_only=true ;;
        --scale=*)
            scale=${arg#*=}
            [[ "$scale" =~ ^[0-9]+([.][0-9]+)?$ ]] || fail "the scale must be a number, e.g. 1.25" ;;
        --language=*)
            language=${arg#*=}
            [[ -n "$language" && -n "${MENU_COMMENT[$language]:-}" ]] ||
                fail "unknown language '$language'; choose one of: ${!MENU_COMMENT[*]}" ;;
        -h|--help) sed -n '2,/^set /p' "$0" | sed '$d; s/^# \{0,1\}//'; exit 0 ;;
        -*) fail "unknown option $arg" ;;
        *) [[ -z "$source_file" ]] || fail "too many arguments"; source_file=$arg ;;
    esac
done
[[ -z "$source_file" ]] || ! $menu_only || fail "use either a program file or --menu-only"

# pipx and uv put a link in ~/.local/bin; that is theirs to change.
by_other_tool=false
if [[ -L "$PROGRAM" ]]; then by_other_tool=true; fi

# --- Uninstall --------------------------------------------------------------------

if $uninstall; then
    step "Uninstalling"
    remove_menu "$ID"
    remove_menu "$OLD_ID"
    rm -fv "$BIN_DIR/$OLD_ID"
    if $by_other_tool; then
        echo "The app itself was installed with pipx or uv. Remove it with:"
        echo "  pipx uninstall $ID    or    uv tool uninstall $ID"
    else
        rm -fv "$PROGRAM"
    fi
    refresh_caches
    echo "Done. Your seating plans in $DATA/$ID/ have been kept."
    exit 0
fi

# --- Find or build the program ----------------------------------------------------

if $menu_only; then
    [[ -x "$PROGRAM" ]] || fail "$PROGRAM does not exist; install the app with pipx or uv first"
else
    ! $by_other_tool || fail "the app is already installed with pipx or uv; use --menu-only, or uninstall that one first"
    if [[ -n "$source_file" ]]; then
        [[ -f "$source_file" ]] || fail "file '$source_file' not found"
    else
        command -v uv >/dev/null ||
            fail "uv is not installed (https://docs.astral.sh/uv/); install it, or give a downloaded program file"
        step "Building"
        (cd "$root" && uv run --no-dev --group build packaging/build.py)
        source_file=$root/dist/OrchestraSeatingPlan
    fi
fi

# --- Install ----------------------------------------------------------------------

step "Installing in ~/.local"
$menu_only || install -Dm755 "$source_file" "$PROGRAM"
install -Dm644 "$root/packaging/icon.svg" "$ICONS/scalable/apps/$ID.svg"
install -Dm644 "$root/src/orchestra_seating/assets/icon.png" "$ICONS/256x256/apps/$ID.png"
mkdir -p "$(dirname "$DESKTOP")"
{
    echo "[Desktop Entry]"
    echo "Type=Application"
    echo "Name=Orchestra Seating Plan"
    # Comment= is for every language without its own line; the desktop picks Comment[nl]= etc.
    echo "Comment=${MENU_COMMENT[${language:-en}]}"
    if [[ -z "$language" ]]; then
        for code in $(printf '%s\n' "${!MENU_COMMENT[@]}" | sort); do
            [[ $code == en ]] || echo "Comment[$code]=${MENU_COMMENT[$code]}"
        done
    fi
    echo "Exec=${scale:+env QT_SCALE_FACTOR=$scale }\"$PROGRAM\""
    echo "Icon=$ID"
    echo "Terminal=false"
    echo "Categories=Office;"
    echo "Keywords=$KEYWORDS"
    echo "StartupWMClass=OrchestraSeatingPlan"  # the window class under X11; Wayland uses the file name
} > "$DESKTOP"

if [[ -e "$BIN_DIR/$OLD_ID" || -e "$DATA/applications/$OLD_ID.desktop" ]]; then
    step "Removing version 1.x (your seating plans are kept)"
    rm -fv "$BIN_DIR/$OLD_ID"
    remove_menu "$OLD_ID"
fi
refresh_caches

echo "  program:    $PROGRAM"
echo "  menu item:  $DESKTOP"
case ":$PATH:" in
    *":$BIN_DIR:"*) ;;
    *) echo "Note: $BIN_DIR is not in your PATH; starting from the menu still works." ;;
esac
echo "Done. Start \"Orchestra Seating Plan\" from the menu, or with: $ID"

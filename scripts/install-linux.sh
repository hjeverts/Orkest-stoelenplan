#!/usr/bin/env bash
# Installeert Orkest stoelenplan voor de huidige gebruiker op Linux, met een menu-item
# en icoon, zodat de app vanuit de app-launcher of met `orkest-stoelenplan` start.
#
#   scripts/install-linux.sh                 bouwen (dotnet SDK 10 nodig) en installeren
#   scripts/install-linux.sh <bestand>       een kant-en-klaar bestand installeren, bv. een
#                                            gedownloade OrkestStoelenplan-<versie>-linux-x64
#   scripts/install-linux.sh --verwijder     de installatie weer verwijderen
#
#   --schaal=<factor>   laat de app zelf schalen, bv. --schaal=1.5 bij fractionele schaling
#                       onder Hyprland met force_zero_scaling (zie README)
#
# Er is geen root nodig: alles komt in ~/.local. Opgeslagen opstellingen
# (~/.local/share/Orkest.Stoelenplan/) worden nooit aangeraakt, ook niet bij verwijderen.
# Opnieuw uitvoeren werkt de installatie bij.

set -euo pipefail

cd "$(dirname "$0")/.."

ID=orkest-stoelenplan                # programmanaam, naam van het .desktop-bestand en icoon
WM_CLASS=OrkestStoelenplan           # vensterklasse van de app (= AssemblyName), voor taakbalken
PROJECT=src/Orkest.Stoelenplan.Desktop
ASSETS=$PROJECT/Assets

DATA=${XDG_DATA_HOME:-$HOME/.local/share}
BIN_DIR=$HOME/.local/bin
PROGRAMMA=$BIN_DIR/$ID
DESKTOP=$DATA/applications/$ID.desktop
ICOON_SVG=$DATA/icons/hicolor/scalable/apps/$ID.svg
ICOON_PNG=$DATA/icons/hicolor/256x256/apps/$ID.png

fout() { echo "Fout: $*" >&2; exit 1; }
stap() { echo "==> $*"; }

ververs_caches() {
    command -v update-desktop-database >/dev/null && update-desktop-database -q "$DATA/applications" || true
    command -v gtk-update-icon-cache >/dev/null && gtk-update-icon-cache -q -t "$DATA/icons/hicolor" 2>/dev/null || true
}

bron=""
verwijder=false
schaal=""
for arg in "$@"; do
    case "$arg" in
        --verwijder) verwijder=true ;;
        --schaal=*)
            schaal=${arg#--schaal=}
            [[ "$schaal" =~ ^[0-9]+([.][0-9]+)?$ ]] || fout "schaal moet een getal zijn, bv. 1.5" ;;
        -h|--help) sed -n '2,15p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
        -*) fout "onbekende optie $arg" ;;
        *) [[ -z "$bron" ]] || fout "te veel argumenten"; bron=$arg ;;
    esac
done

# --- Verwijderen ------------------------------------------------------------------

if $verwijder; then
    stap "Verwijderen"
    rm -fv "$PROGRAMMA" "$DESKTOP" "$ICOON_SVG" "$ICOON_PNG"
    ververs_caches
    echo "Klaar. Je opstellingen in $DATA/Orkest.Stoelenplan/ zijn bewaard gebleven."
    exit 0
fi

# --- Programma bepalen of bouwen --------------------------------------------------

if [[ -n "$bron" ]]; then
    [[ -f "$bron" ]] || fout "bestand '$bron' niet gevonden"
else
    case "$(uname -m)" in
        x86_64) rid=linux-x64 ;;
        aarch64|arm64) rid=linux-arm64 ;;
        *) fout "processor $(uname -m) wordt niet ondersteund" ;;
    esac
    command -v dotnet >/dev/null || fout "dotnet (SDK 10) is niet geïnstalleerd; installeer die, of geef een gedownload programmabestand op"
    stap "Bouwen voor $rid"
    dotnet publish "$PROJECT" -c Release -r "$rid" \
        --self-contained true -p:PublishSingleFile=true \
        -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true \
        -p:DebugType=none -o "publish/$rid" -v quiet -nologo
    bron=publish/$rid/OrkestStoelenplan
fi

# --- Installeren ------------------------------------------------------------------

stap "Installeren in ~/.local"
install -Dm755 "$bron" "$PROGRAMMA"
install -Dm644 "$ASSETS/icon.svg" "$ICOON_SVG"
install -Dm644 "$ASSETS/icon.png" "$ICOON_PNG"
mkdir -p "$(dirname "$DESKTOP")"
cat > "$DESKTOP" <<EOF
[Desktop Entry]
Type=Application
Name=Orkest stoelenplan
Comment=Stoelenplan voor het orkest maken
Exec=${schaal:+env AVALONIA_GLOBAL_SCALE_FACTOR=$schaal }"$PROGRAMMA"
Icon=$ID
Terminal=false
Categories=Office;
Keywords=orkest;stoelen;stoelenplan;opstelling;
StartupWMClass=$WM_CLASS
EOF
ververs_caches

echo "  programma:  $PROGRAMMA"
echo "  menu-item:  $DESKTOP"
echo "  icoon:      $ICOON_SVG"
case ":$PATH:" in
    *":$BIN_DIR:"*) ;;
    *) echo "Let op: $BIN_DIR staat niet in je PATH; starten via de launcher werkt wel." ;;
esac
echo "Klaar. Start de app via je app-launcher (zoek op \"orkest\") of met: $ID"

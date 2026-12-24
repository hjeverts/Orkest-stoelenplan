# Orchestra Seating Plan

*Nederlands · [English](README.en.md)*

Desktop-app (tot en met versie 1.3: "Orkest stoelenplan") om een stoelenplan voor het orkest te
maken: musici invoeren, ze naar een
stoel slepen en de opstelling opslaan per concert. De app is er in het Nederlands, Engels en
Duits.

![Het hoofdvenster met een symfonieorkest](docs/screenshots/main-window.nl.png)

- **Standaardopstellingen** voor vijf soorten orkest, als startpunt om verder aan te
  passen:

  | Orkest          | Opstelling                                                                 |
  |-----------------|----------------------------------------------------------------------------|
  | Symfonieorkest  | Strijkers in halve cirkels rond de dirigent, hout in het midden, koper en slagwerk achterin |
  | Harmonieorkest  | Klarinetten links in drie rijen, hobo's in het midden en fluiten rechts in twee rijen (piccolo en 1e fluit vooraan, 2e fluit erachter); op de 3e rij basklarinetten en fagotten in het midden en de saxofoons rechts (alt vooraan); euphoniums en baritons rechts daarachter, hoorns links vóór de trompetten; achterste blazersrij: trompetten vanuit het midden naar links, trombones, tuba's en baritonsax vanuit het midden naar rechts; slagwerk daarachter |
  | Fanfareorkest   | Bugels vooraan links, saxofoons vooraan rechts, baritons/euphoniums, trompetten en trombones daarachter, bassen en slagwerk achterin |
  | Brassband       | Britse "hoefijzer"-opstelling: solocornetten links vooraan, bugel en althoorns in het midden, euphoniums rechts vooraan; daarachter repiano/2e/3e cornetten, baritons en trombones |
  | Bigband         | Drie rijen (saxofoons, trombones, trompetten) met de leadstemmen in één lijn, ritmesectie links |

- **Instrumenten**: ruim 40 standaardinstrumenten uit al deze orkestsoorten (strijkers,
  houtblazers, saxofoons, koper, slagwerk, ritmesectie, harp en zang), elk met een eigen
  kleur. Via **Instrumenten beheren…** voeg je eigen instrumenten toe (naam, afkorting,
  groep en kleur) of verwijder je ze weer.
- **Musici** voeg je toe met naam en instrument. Sleep een naam uit de lijst naar een
  stoel om iemand te plaatsen. Wie al zit, wordt in de lijst lichter weergegeven.
  Dubbelklik op een naam (of rechtsklik → **Wijzigen…**) om de naam of het instrument
  aan te passen; wie al op een stoel zit, blijft daar zitten.
- **Stoelen** kun je met de muis verslepen, toevoegen (per instrument, met optioneel een
  partij zoals "1", "2" of "Solo") en via de rechtermuisknop leegmaken of verwijderen.
  Een nieuwe stoel komt bij de stoelen van hetzelfde instrument (en dezelfde partij, als
  je die opgeeft), bij voorkeur in dezelfde rij er direct naast. De stoelen in die rij
  schuiven daarvoor zo nodig een stukje op; past het daar echt niet, dan komt hij in de
  rij ervoor of erachter. Is er nog geen stoel voor dat instrument, dan komt hij bij
  dezelfde instrumentgroep (bv. de houtblazers).
- **Automatisch indelen** zet iedereen die nog niet zit op een vrije stoel van het eigen
  instrument: eerst de hoogste partij (Solo, 1, Rep, 2, …), en daarbinnen van voor
  (dichtbij de dirigent) naar achter.
- **Stoelen uitlijnen** maakt de tussenruimte netter zonder de opstelling om te gooien:
  stoelen die samen een rij vormen (een boog rond de dirigent, of een rechte rij) komen
  op één lijn met gelijke afstanden; de buitenste stoelen en de volgorde blijven gelijk.
  Losse stoelen blijven staan, tenzij ze over een andere stoel heen liggen.
- **↶ Ongedaan maken** (of Ctrl+Z) draait de laatste actie terug, tot maximaal 10 acties
  terug: musici toevoegen, wijzigen en verwijderen, stoelen toevoegen en verwijderen,
  iemand plaatsen, een stoel leegmaken
  of verslepen, een standaardopstelling, en een opstelling openen of importeren.
  **Automatisch indelen** en **Stoelen uitlijnen** tellen elk als één actie. De tooltip
  van de knop laat zien wat er ongedaan gemaakt wordt.
- Opstellingen worden op naam opgeslagen, bijvoorbeeld "Najaarsconcert 2026". Eigen
  instrumenten die in een opstelling gebruikt worden, worden erin meegeslagen, zodat
  de opstelling ook op een andere computer te openen is.
- Gebouwd met [Avalonia UI](https://avaloniaui.net/) (.NET), draait op Linux en Windows
  (en macOS).

## Opbouw

```
OrchestraSeating.slnx
└─ src/
   ├─ OrchestraSeating.Shared   → modellen (Instrument, Musician, Chair, Arrangement),
   │                              standaardinstrumenten en -opstellingen,
   │                              opslag-interface en JSON-bestandsopslag
   ├─ OrchestraSeating.Desktop  → Avalonia-app (MVVM met CommunityToolkit.Mvvm)
   └─ OrchestraSeating.Api      → optionele ASP.NET Core API om opstellingen centraal te bewaren
tests/
   └─ OrchestraSeating.Tests    → xUnit-tests (zie hieronder)
```

De code en het commentaar zijn in het Engels. De app heet vanaf versie 2.0 "Orchestra Seating
Plan"; de .NET-versie (1.3) houdt de naam "Orkest stoelenplan" (programmabestand
`OrkestStoelenplan`).

De desktop-app praat alleen met `IArrangementStore`. Standaard is dat
`JsonFileStore` (lokale bestanden), en met een backend is het `ApiStore` (HTTP).
Beide gebruiken dezelfde modellen en hetzelfde JSON-formaat uit het Shared-project.

### Vertalingen

Alle teksten van de app staan in `src/OrchestraSeating.Desktop/Localization/`:
`Strings.resx` is Engels (de basis, met bij elke tekst een toelichting voor vertalers),
`Strings.nl.resx` Nederlands en `Strings.de.resx` Duits. Een tekst die in een vertaling
ontbreekt, verschijnt in het Engels.

**Een taal toevoegen:** kopieer `Strings.resx` (met de toelichtingen) naar
`Strings.<taalcode>.resx` (bv. `Strings.fr.resx`), vertaal de `<value>`-teksten en bouw de app.
De taal staat dan vanzelf in de taalkeuze; de lijst met talen wordt bij het bouwen uit de
aanwezige `.resx`-bestanden gemaakt. Laat `{0}`, `{1}`, … staan: daar komen namen en getallen.
De stappen, waar je op moet letten en wat de tests controleren staan in
[docs/adding-a-language.md](docs/adding-a-language.md) (Engels, zodat ook vertalers die geen
Nederlands lezen het kunnen volgen).

De tests draai je met:

```bash
dotnet test
```

Ze controleren onder meer:

- het bestandsformaat: oude bestanden omzetten, de gegevensmap overzetten en `--convert`;
- de opstellingen: elke standaardopstelling, **Stoelen uitlijnen** en een nieuwe stoel bij
  zijn sectie houden alle stoelen op het podium en zonder overlap;
- de bediening: musici wijzigen, stoelen toevoegen, automatisch indelen, ongedaan maken,
  opslaan en openen, exporteren en importeren;
- de talen: de vertaalbestanden kloppen met de code en met elkaar, en wisselen van taal werkt
  direct in het open venster;
- de schermen: elk venster wordt in elke taal echt opgebouwd (zonder het op het scherm te
  tonen) en nergens valt tekst weg; beide PDF's worden in elke taal gemaakt.

`scripts/screenshots.sh` maakt op dezelfde manier schermafbeeldingen van het hoofdvenster in
elke taal in `docs/screenshots/`, met een verzonnen demo-orkest, plus de PDF's om na te kijken.

## Vereisten

- [.NET SDK 10](https://dotnet.microsoft.com/download) (of nieuwer) om te bouwen.
- Op Linux: een grafische sessie (X11 of Wayland via XWayland) om de app te draaien.

## Bouwen en draaien

```bash
dotnet build
dotnet run --project src/OrchestraSeating.Desktop
```

Gegevens worden lokaal bewaard in `~/.local/share/Orkest.Stoelenplan/` (op Windows in
`%LOCALAPPDATA%\Orkest.Stoelenplan\`):

- `arrangements/` – één JSON-bestand per opstelling;
- `instruments.json` – de eigen instrumenten (de standaardinstrumenten zitten in de app zelf);
- `settings.json` – instellingen van deze computer (de gekozen taal).

### Python-versie (2.0, in ontwikkeling)

De app wordt overgezet naar Python met PyQt6. Tot die versie alles kan, is de .NET-app
hierboven de versie om te gebruiken. Met [uv](https://docs.astral.sh/uv/) (dat zo nodig ook
Python ophaalt) draai je de Python-versie en de tests ervan zo:

```bash
uv run orchestra-seating-plan
uv run pytest
```

Musici wijzigen, instrumenten beheren en de PDF's werken nog niet. De app bewaart
zijn gegevens in `~/.local/share/orchestra-seating-plan/` (op Windows in
`%LOCALAPPDATA%\orchestra-seating-plan\`). Bij de eerste start kopieert hij je gegevens van versie
1.3 daarheen. De oude map blijft ongewijzigd; wat je daarna in de ene versie opslaat, zie je niet
in de andere.

De teksten staan in het Engels in `src/orchestra_seating/texts.py`; de vertalingen zijn
gettext-bestanden (`locale/nl.po`, `locale/de.po`), te bewerken met bijvoorbeeld
[Poedit](https://poedit.net/). Na een wijziging in `texts.py` werkt
`scripts/update-translations.sh` ze bij. Zolang de .NET-app er nog is, moet een tekstwijziging ook
in de `.resx`-bestanden; een test controleert dat.

### Bestandsformaat en oudere versies

Elk bestand dat de app schrijft (opgeslagen opstelling, export, eigen instrumenten) is JSON
met Engelse veldnamen en begint met een versienummer van het bestandsformaat:

```json
{
  "formatVersion": 2,
  "name": "Concert voorjaar",
  "musicians": [ { "id": "…", "name": "Anna de Vries", "instrumentId": "clarinet" } ],
  "chairs": [ { "id": "…", "instrumentId": "clarinet", "part": "1", "x": 413, "y": 607, "musicianId": "…" } ],
  "customInstruments": []
}
```

Bij het inlezen kijkt de app eerst naar dat nummer en zet oudere bestanden stap voor stap om
naar het huidige formaat (1 → 2 → …). Zo blijft een bestand van elke oudere versie altijd te
openen of te importeren, ook na latere wijzigingen van het formaat. Bestanden van versie 1.2
en eerder (formaat 1: Nederlandse veldnamen, nog zonder versienummer) worden herkend aan hun
velden. Een bestand van een *nieuwere* versie weigert de app met de melding dat je de app moet
bijwerken. Versie 1.2 en eerder kunnen bestanden van 1.3 niet lezen.

**Je eigen gegevens** worden bij de eerste start van versie 1.3 automatisch omgezet: eerst gaat
een kopie van de oude bestanden naar `backup-1.2/` in dezelfde map, daarna komen ze in
`arrangements/` en `instruments.json`. Een bestand dat niet gelezen kan worden, blijft alleen
in de reservekopie staan; de statusbalk meldt dat.

**Geïmporteerde bestanden** van een oudere versie worden bij het importeren omgezet.

**Losse bestanden omzetten**, bijvoorbeeld een map met oude exports, kan zonder de app te openen:

```bash
OrkestStoelenplan --convert "Concert oud.json"     # → "Concert oud-converted.json"
OrkestStoelenplan --convert exports/                # → exports-converted/
OrkestStoelenplan --convert --in-place exports/     # bestanden zelf vervangen, origineel als .bak
OrkestStoelenplan --convert --output nieuw/ a.json  # resultaat in de map nieuw/
```

Bestanden die al in het nieuwe formaat zijn, worden ongewijzigd gekopieerd (of met
`--in-place` overgeslagen); kapotte bestanden worden gemeld. De exitcode is 0 als alles goed
ging, 1 als een bestand niet omgezet kon worden en 2 bij verkeerde argumenten.

Hetzelfde kan met de scripts, die zelf het programma zoeken (geïnstalleerd, gedownload in de
huidige map of `Downloads`, of gebouwd in deze repository) en een versie ouder dan 1.3 overslaan:

```bash
scripts/convert-files.sh exports/                       # Linux en macOS
scripts/convert-files.sh --app ./OrkestStoelenplan-1.3.0-linux-x64 exports/
```

```powershell
.\scripts\convert-files.ps1 exports\                      # Windows
.\scripts\convert-files.ps1 -App .\OrkestStoelenplan-1.3.0-win-x64.exe -InPlace exports\
```

Op Windows is `OrkestStoelenplan.exe` een venster-programma: de opdrachtprompt wacht er niet
op. Gebruik daarom het PowerShell-script, of `start /wait OrkestStoelenplan.exe --convert …`.

### Taal

De app is er in het Nederlands, Engels en Duits. Bij de eerste start kiest de app de taal van
het systeem (anders Engels); rechts in de werkbalk kies je een andere taal. Die gaat meteen
in, zonder opnieuw te starten, en wordt onthouden in `settings.json` in de gegevensmap.

Ook de namen en afkortingen van de standaardinstrumenten volgen de taal (Viool/Vl, Violin/Vn,
Violine/Vl). Eigen instrumenten houden de naam en afkorting die je ze zelf gegeven hebt.
Opstellingen bewaren alleen een vaste instrumentcode, dus een opstelling die in het Nederlands
gemaakt is, opent in een Engelse of Duitse app met de namen in die taal.

### Opstellingen delen

Met **Exporteren…** bewaar je de opstelling die op het scherm staat als `.json`-bestand,
bijvoorbeeld om te mailen. De ontvanger kiest **Importeren…**; de opstelling komt dan in
de lijst met opgeslagen opstellingen en wordt meteen geopend. Eigen instrumenten die in
de opstelling gebruikt worden, reizen mee. Bestaat er al een opstelling met dezelfde naam,
dan vraagt de app of die overschreven moet worden of dat de import een nieuwe naam krijgt
(bv. "Concert (2)").

Met **PDF…** bewaar je het stoelenplan zoals het op het scherm staat als PDF (A4 liggend,
met de naam van de opstelling als titel), om te printen of naar de musici te sturen.
Met **Ledenlijst…** bewaar je een genummerde lijst van alle musici (instrument, stem en naam)
als PDF (A4 staand, in een monospace lettertype), gesorteerd op instrument, stem en naam. De
stem is de partij van de stoel waar iemand op zit; wie nog niet geplaatst is, heeft geen stem.

Onder Linux heeft het bestandsvenster `xdg-desktop-portal` (met een backend voor je
desktop, bv. `xdg-desktop-portal-hyprland` of `-gtk`) of GTK 3 nodig.

## Uitleveren per platform

De app wordt uitgeleverd als **één zelfstandig uitvoerbaar bestand** (self-contained,
single-file): op de doelmachine is geen .NET nodig. Je kunt voor elk platform vanaf
elk platform bouwen, dus bijvoorbeeld op Linux ook de Windows- en macOS-versie maken.

Het commando is steeds hetzelfde, alleen de *runtime identifier* (`-r`) verschilt:

```bash
dotnet publish src/OrchestraSeating.Desktop -c Release -r <rid> \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true \
  -p:DebugType=none \
  -o publish/<rid>
```

| Platform                                                  | `<rid>`       | Resultaat                                 |
|-----------------------------------------------------------|---------------|-------------------------------------------|
| Windows x64                                               | `win-x64`     | `publish/win-x64/OrkestStoelenplan.exe`   |
| Linux x64 (CachyOS, Arch, Debian, Ubuntu, openSUSE, Fedora) | `linux-x64` | `publish/linux-x64/OrkestStoelenplan`     |
| macOS met Apple Silicon (M1 en nieuwer)                   | `osx-arm64`   | `publish/osx-arm64/OrkestStoelenplan`     |
| macOS met Intel-processor                                 | `osx-x64`     | `publish/osx-x64/OrkestStoelenplan`       |

Het resultaat is ongeveer 50 MB. De map `publish/` staat in `.gitignore`.

Alles in één keer bouwen (bash):

```bash
for rid in win-x64 linux-x64 osx-arm64 osx-x64; do
  dotnet publish src/OrchestraSeating.Desktop -c Release -r "$rid" \
    --self-contained true -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true \
    -p:DebugType=none -o "publish/$rid"
done
```

Bouw je op Windows in PowerShell, zet het commando dan op één regel (of vervang de
`\` aan het einde van de regels door een backtick `` ` ``).

### .NET SDK installeren (alleen nodig om te bouwen)

| Systeem           | Installeren                                                                |
|-------------------|----------------------------------------------------------------------------|
| CachyOS / Arch    | `sudo pacman -S dotnet-sdk`                                                |
| Fedora            | `sudo dnf install dotnet-sdk-10.0`                                         |
| Ubuntu            | `sudo apt install dotnet-sdk-10.0`                                         |
| Debian / openSUSE | Via het install-script hieronder (of de pakketbron van Microsoft)          |
| macOS             | Installer van [dotnet.microsoft.com](https://dotnet.microsoft.com/download) of `brew install --cask dotnet-sdk` |
| Windows           | Installer van [dotnet.microsoft.com](https://dotnet.microsoft.com/download) of `winget install Microsoft.DotNet.SDK.10` |

Werkt dat niet (bijvoorbeeld omdat je distributie nog geen .NET 10 heeft), dan werkt
het install-script van Microsoft op elke Linux-distributie en op macOS, zonder root:

```bash
curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 10.0
export PATH="$HOME/.dotnet:$PATH"   # ook in ~/.bashrc of ~/.zshrc zetten
```

### Een download controleren

Bij elke release staat `SHA256SUMS`, met de SHA-256-controlegetallen van de bestanden. Zet dat
bestand in dezelfde map als je download en controleer zo dat de download compleet en ongewijzigd is:

```bash
sha256sum -c SHA256SUMS --ignore-missing       # Linux
shasum -a 256 -c SHA256SUMS --ignore-missing   # macOS
```

```powershell
Get-FileHash .\OrkestStoelenplan-1.3.0-win-x64.exe   # Windows: vergelijk met de regel in SHA256SUMS
```

### Windows

Kopieer `OrkestStoelenplan.exe` naar de doelcomputer en start hem met een dubbelklik.
Omdat het bestand niet digitaal ondertekend is, kan Windows SmartScreen de eerste keer
waarschuwen: kies **Meer informatie → Toch uitvoeren**.

### Linux

Hetzelfde `linux-x64`-bestand werkt op alle genoemde distributies. Na kopiëren
(bijv. via een USB-stick of download) moet het soms opnieuw uitvoerbaar gemaakt worden:

```bash
chmod +x OrkestStoelenplan
./OrkestStoelenplan
```

De app heeft een paar gangbare systeembibliotheken nodig (ICU, fontconfig, X11). Op een
installatie met een desktopomgeving zijn die er vrijwel altijd al; ontbreekt er toch
iets, dan:

| Distributie      | Commando                                                              |
|------------------|-----------------------------------------------------------------------|
| CachyOS / Arch   | `sudo pacman -S --needed icu fontconfig libx11 libice libsm`          |
| Debian / Ubuntu  | `sudo apt install libicu-dev libfontconfig1 libx11-6 libice6 libsm6`  |
| Fedora           | `sudo dnf install libicu fontconfig libX11 libICE libSM`              |
| openSUSE         | `sudo zypper install libicu-devel fontconfig libX11-6 libICE6 libSM6` |

Onder Wayland (standaard op o.a. Fedora, Ubuntu en openSUSE met GNOME of KDE) draait de
app via XWayland; dat is op die systemen standaard aanwezig.

#### Installeren met menu-item en icoon

`scripts/install-linux.sh` installeert de app voor de huidige gebruiker (zonder root):
het programma als `~/.local/bin/orkest-stoelenplan`, een menu-item en het icoon. Daarna
vinden app-launchers (rofi, wofi, fuzzel, walker, het startmenu van KDE/GNOME/XFCE) de app,
en start `orkest-stoelenplan` hem vanuit de terminal.

Het menu-item volgt de taal van je desktop: "Orkest stoelenplan", "Orchestra Seating Plan" of
"Orchester-Sitzplan" (Engels voor andere talen). Met `--language=nl`, `en` of `de` krijgt het
één vaste naam. Zoeken op "orkest", "orchestra" of "Orchester" vindt de app in elke taal.

```bash
scripts/install-linux.sh                                       # bouwen en installeren (.NET SDK nodig)
scripts/install-linux.sh OrkestStoelenplan-1.3.0-linux-x64     # een gedownloade release installeren
scripts/install-linux.sh --scale=1.5                           # met eigen schaalfactor (zie Hyprland hieronder)
scripts/install-linux.sh --language=nl                         # menu-item altijd "Orkest stoelenplan"
scripts/install-linux.sh --uninstall                           # weer verwijderen
```

Opnieuw uitvoeren werkt de installatie bij. Je opstellingen in
`~/.local/share/Orkest.Stoelenplan/` blijven altijd staan, ook bij `--uninstall`.

### macOS

Kies `osx-arm64` voor Macs met een M-chip (Apple-menu → **Over deze Mac** toont
"Chip Apple M…") en `osx-x64` voor oudere Macs met een Intel-processor.

Het resultaat is een los uitvoerbaar bestand, nog geen `.app`-bundel. Omdat het niet
door Apple ondertekend is, blokkeert Gatekeeper het na downloaden. Zo start je het:

```bash
chmod +x OrkestStoelenplan
xattr -d com.apple.quarantine OrkestStoelenplan   # Gatekeeper-blokkade opheffen
./OrkestStoelenplan
```

Verpak het bestand voor het overzetten liefst als `.tar.gz` of `.zip` die op de Mac
zelf wordt uitgepakt; dan blijft het uitvoerbaar.

### Snelste lokale build (CachyOS met Hyprland)

Voor eigen gebruik op de machine waar je ook bouwt, kun je de opstarttijd verder
verkorten:

- **ReadyToRun** (`PublishReadyToRun=true`) compileert de code vooraf naar machinecode,
  zodat er bij het opstarten nauwelijks JIT-werk is. Code die vaak draait wordt
  tijdens gebruik nog steeds geoptimaliseerd voor jouw CPU (AVX2/AVX-512 waar
  beschikbaar), vergelijkbaar met de x86-64-v3/v4-pakketten van CachyOS.
- **Geen compressie**: het bestand wordt groter (ca. 125 MB), maar hoeft bij het
  starten niet eerst uitgepakt te worden.

```bash
dotnet publish src/OrchestraSeating.Desktop -c Release -r linux-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:PublishReadyToRun=true \
  -p:DebugType=none \
  -o publish/linux-x64-lokaal

scripts/install-linux.sh publish/linux-x64-lokaal/OrkestStoelenplan
```

Draai je CachyOS op ARM, gebruik dan `-r linux-arm64`.

**Hyprland** is een Wayland-compositor; Avalonia draait daarbinnen via **XWayland**.

1. Zorg dat XWayland geïnstalleerd is (meestal al het geval):

   ```bash
   pacman -Q xorg-xwayland || sudo pacman -S xorg-xwayland
   ```

2. Hyprland zet het venster standaard in een tegel, terwijl de app minimaal 900×600
   nodig heeft. Laat hem liever zwevend openen via `~/.config/hypr/hyprland.conf`. De
   venstertitel is in elke taal "Orkest stoelenplan":

   ```ini
   windowrulev2 = float, title:^(Orkest stoelenplan)$
   windowrulev2 = size 1400 850, title:^(Orkest stoelenplan)$
   ```

   (Nieuwere Hyprland-versies gebruiken een aangepaste `windowrule`-syntax; zie de
   [Hyprland-wiki](https://wiki.hypr.land/Configuring/Window-Rules/) als deze regels
   een foutmelding geven.)

3. Gebruik je fractionele schaling (bijv. `1.5` in je `monitor=`-regel), dan kunnen
   XWayland-apps wazig ogen. Laat XWayland dan onschaald renderen en laat de app zelf
   schalen:

   ```ini
   xwayland {
       force_zero_scaling = true
   }
   ```

   En installeer de app met de bijbehorende schaalfactor; het menu-item start hem dan
   met `AVALONIA_GLOBAL_SCALE_FACTOR=1.5`:

   ```bash
   scripts/install-linux.sh --scale=1.5
   ```

   Zonder fractionele schaling is `force_zero_scaling` en `--scale` niet nodig.

Onder **XFCE** (X11) zijn geen extra stappen nodig.

### Een release maken

`scripts/release.sh` bouwt voor alle platforms en publiceert een release op GitHub.
Er is een .NET SDK 10 voor nodig, en de [GitHub CLI](https://cli.github.com/) (`gh`,
ingelogd met `gh auth login`):

```bash
scripts/release.sh 1.3.0 notes.md   # met eigen release-tekst uit notes.md
scripts/release.sh 1.3.0            # GitHub maakt zelf een lijst van de wijzigingen
scripts/release.sh 1.3.0 --dry-run  # alleen bouwen en inpakken, niets publiceren
```

Het script controleert eerst of de werkmap schoon is, of je op `main` zit en of de tag
nog niet bestaat. Daarna draait het de tests, zet het de versie in het project (met een
commit), bouwt het voor `win-x64`, `linux-x64`, `osx-arm64` en `osx-x64`, controleert het
dat elke versie alle vertalingen bevat en pakt het de bestanden in `publish/release/`. Windows en Linux worden losse bestanden, macOS een `.tar.gz`, zodat het
bestand uitvoerbaar blijft. Daarbij komt `SHA256SUMS` met de controlegetallen van alle bestanden. Na je bevestiging (of meteen met `-y`) pusht het `main` en
maakt het de release `v<versie>` aan, met de bestanden erbij.

## Met de API

Start de API (luistert standaard op `http://localhost:5731`, instelbaar via `Urls` in
`appsettings.json`):

```bash
dotnet run --project src/OrchestraSeating.Api
```

En start de desktop-app met de omgevingsvariabele `ORKEST_STOELENPLAN_API_URL`:

```bash
ORKEST_STOELENPLAN_API_URL=http://localhost:5731 dotnet run --project src/OrchestraSeating.Desktop
```

De API bewaart opstellingen en eigen instrumenten in `src/OrchestraSeating.Api/data/`
(instelbaar via `Storage:Folder`), in dezelfde indeling als lokaal. Endpoints:

| Methode | Pad                    | Wat                                 |
|---------|------------------------|-------------------------------------|
| GET     | `/arrangements`        | Namen van alle opgeslagen opstellingen |
| GET     | `/arrangements/{name}` | Eén opstelling (404 als die niet bestaat) |
| PUT     | `/arrangements/{name}` | Opstelling opslaan of overschrijven |
| GET     | `/instruments`         | Eigen instrumenten                  |
| PUT     | `/instruments`         | Eigen instrumenten vervangen        |

Gegevens van versie 1.2 en eerder in de datamap zet de API bij het starten om, net als de app
(met een reservekopie in `backup-1.2/`). Sinds versie 1.3 zijn de paden Engels; een app van
versie 1.2 kan niet met deze API praten.

> **Let op:** de API heeft nog geen authenticatie. Draai hem alleen lokaal of op een
> vertrouwd netwerk zolang dat niet is toegevoegd.

## Privacy

Opstellingen bevatten namen van leden. De map `data/` staat daarom in `.gitignore`,
zodat opgeslagen opstellingen van de API niet per ongeluk in git terechtkomen.

## Licentie

Copyright © 2026 Hans Everts

Orchestra Seating Plan is vrije software: je mag het gebruiken, verspreiden en aanpassen onder de
voorwaarden van de GNU General Public License, versie 3 of (naar keuze) een latere versie
(`GPL-3.0-or-later`). Er is geen enkele garantie. De volledige tekst staat in [LICENSE](LICENSE).

De versies tot en met 1.3 zijn uitgebracht onder de MIT-licentie en blijven dat.

De gebruikte software van anderen en de licenties daarvan staan in
[THIRD-PARTY.md](THIRD-PARTY.md).

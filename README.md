# Orchestra Seating Plan

*Nederlands · [English](README.en.md)*

Desktop-app (tot en met versie 1.3: "Orkest stoelenplan") om een stoelenplan voor het orkest te
maken: musici invoeren, ze naar een stoel slepen en de opstelling opslaan per concert. De app is
er in het Nederlands, Engels en Duits.

**Installeren:** zie [INSTALL.md](INSTALL.md).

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
- Gebouwd met Python en [PyQt6](https://www.riverbankcomputing.com/software/pyqt/); draait op
  Linux, Windows en macOS.

## Taal

De app is er in het Nederlands, Engels en Duits. Bij de eerste start kiest de app de taal van
het systeem (anders Engels); rechts in de werkbalk kies je een andere taal. Die gaat meteen
in, zonder opnieuw te starten, en wordt onthouden in `settings.json` in de gegevensmap.

Ook de namen en afkortingen van de standaardinstrumenten volgen de taal (Viool/Vl, Violin/Vn,
Violine/Vl). Eigen instrumenten houden de naam en afkorting die je ze zelf gegeven hebt.
Opstellingen bewaren alleen een vaste instrumentcode, dus een opstelling die in het Nederlands
gemaakt is, opent in een Engelse of Duitse app met de namen in die taal.

## Opstellingen delen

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

## Nieuwe versies

De eerste keer vraagt de app of hij één keer per dag op GitHub mag kijken of er een nieuwe versie
is. Zo ja, dan verschijnt er een balk met **Downloaden…**, **Later** en **Deze versie overslaan**. De
app vervangt zichzelf niet: **Downloaden…** opent de pagina met de nieuwe versie. Met **Updates…**
rechtsonder zet je dit aan of uit, of controleer je het meteen.

## Waar je gegevens staan

| Systeem | Map |
|---------|-----|
| Linux   | `~/.local/share/orchestra-seating-plan/` |
| Windows | `%LOCALAPPDATA%\orchestra-seating-plan\` |
| macOS   | `~/Library/Application Support/orchestra-seating-plan/` |

- `arrangements/` – één JSON-bestand per opstelling;
- `instruments.json` – de eigen instrumenten (de standaardinstrumenten zitten in de app zelf);
- `settings.json` – instellingen van deze computer (de gekozen taal en die voor nieuwe versies).

Bij de eerste start kopieert versie 2.0 je gegevens van versie 1.3 of eerder (map
`Orkest.Stoelenplan`) hierheen. De oude map blijft ongewijzigd staan; wat je daarna in de ene
versie opslaat, zie je niet in de andere.

## Bestandsformaat en oudere versies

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
bijwerken. Versie 1.2 en eerder kunnen de bestanden van nu niet lezen; versie 1.3 kan dat wel.

**Je eigen gegevens** van versie 1.2 en eerder worden bij de eerste start automatisch omgezet: eerst gaat
een kopie van de oude bestanden naar `backup-1.2/` in dezelfde map, daarna komen ze in
`arrangements/` en `instruments.json`. Een bestand dat niet gelezen kan worden, blijft alleen
in de reservekopie staan; de statusbalk meldt dat.

**Geïmporteerde bestanden** van een oudere versie worden bij het importeren omgezet.

**Losse bestanden omzetten**, bijvoorbeeld een map met oude exports, kan zonder de app te openen:

```bash
orchestra-seating-plan --convert "Concert oud.json"      # → "Concert oud-converted.json"
orchestra-seating-plan --convert exports/                # → exports-converted/
orchestra-seating-plan --convert --in-place exports/     # bestanden zelf vervangen, origineel als .bak
orchestra-seating-plan --convert --output nieuw/ a.json  # resultaat in de map nieuw/
```

Met een los gedownload programma gebruik je de naam daarvan in plaats van
`orchestra-seating-plan`. Bestanden die al in het nieuwe formaat zijn, worden ongewijzigd
gekopieerd (of met `--in-place` overgeslagen); kapotte bestanden worden gemeld. De exitcode is 0
als alles goed ging, 1 als een bestand niet omgezet kon worden en 2 bij verkeerde argumenten.

`scripts/convert-files.sh` (Linux en macOS) en `scripts/convert-files.ps1` (Windows) doen hetzelfde
en zoeken zelf het programma. Op Windows wacht de opdrachtprompt niet tot de app klaar is; het
PowerShell-script doet dat wel.

## Meewerken aan de code

Met [uv](https://docs.astral.sh/uv/), dat zo nodig ook Python ophaalt, start je de app en de tests
vanuit de broncode:

```bash
uv run orchestra-seating-plan
uv run pytest
```

| Map | Wat |
|-----|-----|
| `src/orchestra_seating/core/` | modellen, standaardinstrumenten en -opstellingen, plaatsen en uitlijnen |
| `src/orchestra_seating/storage/` | bestanden lezen, schrijven en omzetten |
| `src/orchestra_seating/ui/` | vensters en PDF's |
| `src/orchestra_seating/session.py` | alle acties van de app, met ongedaan maken |
| `src/orchestra_seating/locale/` | vertalingen (gettext) |
| `packaging/` | de programmabestanden bouwen met PyInstaller |
| `tests/` | de tests; ze openen geen venster op het scherm |

De code en het commentaar zijn in het Engels. De teksten van de app staan in
`src/orchestra_seating/texts.py`; na een wijziging daarin werkt `scripts/update-translations.sh` de
vertaalbestanden bij. Een taal toevoegen kan zonder te programmeren: zie
[docs/adding-a-language.md](docs/adding-a-language.md) (Engels). `uv run scripts/screenshots.py`
maakt de schermafbeeldingen opnieuw, met een verzonnen orkest.

**Zelf een programmabestand bouwen** voor het systeem waar je op werkt; het resultaat komt in
`dist/release/`:

```bash
uv run --no-dev --group build packaging/build.py
```

**Een release maken.** GitHub Actions test en bouwt de app voor elk systeem bij een pull request
en bij een versietag.

1. Zet in een pull request de versie, bv. `uv version 2.1.0` (een testversie: `2.1.0b1`).
2. Voer na het samenvoegen op `main` `scripts/release.sh` uit. Dat controleert alles en zet de tag.
3. GitHub maakt een conceptrelease met de downloads en `SHA256SUMS`. Lees die na en publiceer hem.

## Privacy

Opstellingen bevatten namen van leden. Ze staan alleen op je eigen computer; de app verstuurt ze
nooit.

De app gebruikt het internet alleen om te kijken of er een nieuwe versie is, en alleen als je dat
goedvindt. GitHub ziet dan, zoals elke website, je IP-adres.

## Licentie

Copyright © 2026 Hans Everts

Orchestra Seating Plan is vrije software: je mag het gebruiken, verspreiden en aanpassen onder de
voorwaarden van de GNU General Public License, versie 3 of (naar keuze) een latere versie
(`GPL-3.0-or-later`). Er is geen enkele garantie. De volledige tekst staat in [LICENSE](LICENSE).

De versies tot en met 1.3 zijn uitgebracht onder de MIT-licentie en blijven dat.

De gebruikte software van anderen en de licenties daarvan staan in
[THIRD-PARTY.md](THIRD-PARTY.md).

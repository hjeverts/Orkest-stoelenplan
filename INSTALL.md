# Installeren

*Nederlands · [English](INSTALL.en.md)*

De eenvoudigste manier is een download. Je hebt er verder niets bij nodig, ook geen Python.

| Systeem | Bestand op de [pagina met releases](https://github.com/hjeverts/orchestra-seating-plan/releases) |
|---------|---------|
| [Windows](#windows) | `OrchestraSeatingPlan-<versie>-windows-x64.exe` |
| [Linux](#linux) (Intel/AMD) | `OrchestraSeatingPlan-<versie>-linux-x64` |
| [macOS](#macos) met een Apple-chip (M1 en nieuwer) | `OrchestraSeatingPlan-<versie>-macos-arm64.zip` |
| [macOS](#macos) met een Intel-processor | `OrchestraSeatingPlan-<versie>-macos-x64.zip` |

Wil je liever vanuit de broncode installeren, zie dan [pipx of uv](#vanuit-de-broncode-met-pipx-of-uv).

> **Gebruikte je versie 1.3 of eerder ("Orkest stoelenplan")?** Bij de eerste start kopieert de app
> je opstellingen, eigen instrumenten en taalkeuze. De oude gegevens blijven staan. Een testversie
> heeft `b` in het versienummer, zoals `2.0.0b1`.

## Windows

1. Download het `.exe`-bestand en zet het op een vaste plek, bijvoorbeeld in `Documenten`.
2. Dubbelklik erop. Het bestand is niet digitaal ondertekend, dus Windows kan de eerste keer
   waarschuwen: kies **Meer informatie → Toch uitvoeren**.
3. Handig: klik met rechts op het bestand en maak een snelkoppeling of maak het vast aan Start.

**Bijwerken:** vervang het bestand door het nieuwe. **Verwijderen:** gooi het bestand weg.

## Linux

Het bestand werkt op distributies vanaf ongeveer 2022 (glibc 2.35 of nieuwer), zowel onder Wayland
als onder X11.

### Met menu-item en icoon

```bash
git clone https://github.com/hjeverts/orchestra-seating-plan.git
cd orchestra-seating-plan
scripts/install-linux.sh ~/Downloads/OrchestraSeatingPlan-<versie>-linux-x64
```

Dit installeert de app voor jou alleen, zonder root. Daarna staat "Orchestra Seating Plan" in het
menu en start `orchestra-seating-plan` hem in de terminal. Versie 1.x wordt vervangen als je die
ook met dit script had geïnstalleerd.

| Opdracht | Wat |
|----------|-----|
| `scripts/install-linux.sh <bestand>` | installeren of bijwerken met een download |
| `scripts/install-linux.sh` | zelf bouwen vanuit de broncode en installeren; hiervoor is [uv](https://docs.astral.sh/uv/) nodig |
| `scripts/install-linux.sh --uninstall` | verwijderen |
| `--scale=1.25` erbij | alles in de app groter |
| `--language=nl` erbij | omschrijving in het menu altijd in het Nederlands (of `en`, `de`) |

### Zonder installeren

```bash
chmod +x OrchestraSeatingPlan-<versie>-linux-x64
./OrchestraSeatingPlan-<versie>-linux-x64
```

### Als de app niet start

Start hem in een terminal om de melding te zien. Ontbreekt er een bibliotheek, dan is dat meestal
een van deze:

| Distributie | Opdracht |
|-------------|----------|
| Arch / CachyOS | `sudo pacman -S --needed libglvnd wayland libxcb fontconfig` |
| Debian / Ubuntu | `sudo apt install libegl1 libgl1 libwayland-client0 libwayland-cursor0 libxcb1 libfontconfig1` |
| Fedora | `sudo dnf install libglvnd-egl libglvnd-glx libwayland-client libwayland-cursor libxcb fontconfig` |

### Hyprland

De app draait rechtstreeks op Wayland; XWayland is niet nodig. Hyprland zet het venster in een
tegel. De app heeft minstens 900×600 nodig, dus soms is een zwevend venster prettiger. Gebruik in
een vensterregel de klasse `orchestra-seating-plan`; hoe je zo'n regel schrijft, verschilt per
versie en staat in de [Hyprland-wiki](https://wiki.hypr.land/Configuring/Window-Rules/). Had je
voor versie 1.3 een regel met de titel "Orkest stoelenplan", dan werkt die niet meer.

## macOS

Je hebt macOS 14 of nieuwer nodig. Welke chip je Mac heeft, zie je in het Apple-menu onder
**Over deze Mac**.

1. Download het `.zip`-bestand, dubbelklik erop en sleep **Orchestra Seating Plan** naar
   **Programma's**.
2. Open de app. Hij is niet door Apple goedgekeurd, dus macOS houdt hem de eerste keer tegen.
3. Ga naar **Systeeminstellingen → Privacy en beveiliging** en kies onderaan **Open toch**.

Stap 3 kan ook in de Terminal:

```bash
xattr -dr com.apple.quarantine "/Applications/Orchestra Seating Plan.app"
```

**Bijwerken:** vervang de app in **Programma's**. **Verwijderen:** gooi hem in de prullenmand.

## Vanuit de broncode met pipx of uv

Zo installeer je de nieuwste code, die nog niet als release is uitgebracht. Je hebt `git` nodig.

Met [uv](https://docs.astral.sh/uv/), dat zelf de juiste Python ophaalt:

```bash
uv tool install git+https://github.com/hjeverts/orchestra-seating-plan
```

Of met [pipx](https://pipx.pypa.io/), als je Python 3.13 of nieuwer hebt (`python3 --version`):

```bash
pipx install git+https://github.com/hjeverts/orchestra-seating-plan
```

Start de app daarna met `orchestra-seating-plan`. Op Linux voeg je een menu-item toe door de
broncode te downloaden met `git clone` (zie boven) en dan `scripts/install-linux.sh --menu-only`
uit te voeren.

| | uv | pipx |
|-|----|------|
| Bijwerken | `uv tool upgrade --reinstall orchestra-seating-plan` | `pipx install --force git+https://github.com/hjeverts/orchestra-seating-plan` |
| Verwijderen | `uv tool uninstall orchestra-seating-plan` | `pipx uninstall orchestra-seating-plan` |

## Een download controleren

Bij elke release staat `SHA256SUMS`. Zet dat bestand in dezelfde map als je download en controleer zo
of de download compleet en ongewijzigd is:

```bash
sha256sum -c SHA256SUMS --ignore-missing       # Linux
shasum -a 256 -c SHA256SUMS --ignore-missing   # macOS
```

```powershell
Get-FileHash .\OrchestraSeatingPlan-<versie>-windows-x64.exe   # Windows: vergelijk met SHA256SUMS
```

## Je gegevens

Bijwerken en verwijderen raken je opstellingen niet. Waar ze staan, lees je in de
[README](README.md#waar-je-gegevens-staan). Wil je ze ook weg hebben, verwijder dan die map.

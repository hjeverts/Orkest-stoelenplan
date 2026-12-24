# Orchestra Seating Plan

*[Nederlands](README.md) · English*

A desktop app for making a seating plan for an orchestra or band (called "Orkest stoelenplan" up
to version 1.3). Enter the musicians, drag
them onto a chair, and save the arrangement for each concert. The app is available in English,
Dutch and German.

![The main window with a symphony orchestra](docs/screenshots/main-window.en.png)

- **Standard arrangements** for five kinds of orchestra, as a starting point to adapt:

  | Orchestra          | Arrangement                                                              |
  |--------------------|--------------------------------------------------------------------------|
  | Symphony orchestra | Strings in semicircles around the conductor, woodwinds in the middle, brass and percussion at the back |
  | Concert band       | Clarinets on the left in three rows, oboes in the middle and flutes on the right in two rows (piccolo and 1st flute in front, 2nd flute behind them). In the 3rd row, bass clarinets and bassoons in the middle and the saxophones on the right (altos in front). Euphoniums and baritones on the right behind them, horns on the left in front of the trumpets. In the back row of wind players, trumpets from the middle to the left, and trombones, tubas and baritone sax from the middle to the right. Percussion behind them |
  | Fanfare band       | Flugelhorns at the front left, saxophones at the front right; baritones/euphoniums, trumpets and trombones behind them; basses and percussion at the back |
  | Brass band         | British "horseshoe" layout. Solo cornets at the front left, flugelhorn and tenor horns in the middle, euphoniums at the front right. Behind them the repiano/2nd/3rd cornets, baritones and trombones |
  | Big band           | Three rows (saxophones, trombones, trumpets) with the lead players in one line, rhythm section on the left |

- **Instruments**: more than 40 standard instruments from all these kinds of orchestra
  (strings, woodwinds, saxophones, brass, percussion, rhythm section, harp and vocals), each
  with its own colour. With **Manage instruments…** you add your own instruments (name,
  abbreviation, group and colour) or remove them again.
- **Musicians** are added with a name and an instrument. To seat someone, drag a name from
  the list onto a chair. Musicians who are already seated are shown lighter in the list.
  Double-click a name (or right-click → **Edit…**) to change the name or the instrument; a
  musician who is already seated stays on their chair.
- **Chairs** can be dragged with the mouse. You can add them per instrument, with an optional
  part such as "1", "2" or "Solo". With the right mouse button you can empty or remove them.
  A new chair goes with the chairs of the same instrument (and the same part, if you give
  one), preferably in the same row, right next to them. If needed, the chairs in that row move
  over a little to make room. If it really doesn't fit there, it goes in the row in front or
  behind. If there is no chair for that instrument yet, it goes with the same instrument group
  (e.g. the woodwinds).
- **Seat automatically** puts everyone who isn't seated yet on a free chair for their
  instrument. The highest part goes first (Solo, 1, Rep, 2, …), and within a part from front
  (near the conductor) to back.
- **Align chairs** tidies up the spacing without changing the arrangement. Chairs that form a
  row (an arc around the conductor, or a straight row) are put on one line with equal spacing;
  the outer chairs and the order stay the same. Chairs on their own stay where they are,
  unless they overlap another chair.
- **↶ Undo** (or Ctrl+Z) undoes the last action, up to 10 actions back. That includes
  adding, editing and removing musicians, adding and removing chairs, seating someone,
  emptying or moving a chair, choosing a standard arrangement, and opening or importing an
  arrangement. **Seat automatically** and **Align chairs** each count as one action. The
  tooltip of the button shows what will be undone.
- Arrangements are saved by name, for example "Autumn concert 2026". Custom instruments used
  in an arrangement are saved with it, so the arrangement also opens on another computer.
- Built with [Avalonia UI](https://avaloniaui.net/) (.NET); runs on Linux and Windows (and
  macOS).

## Structure

```
OrchestraSeating.slnx
└─ src/
   ├─ OrchestraSeating.Shared   → models (Instrument, Musician, Chair, Arrangement),
   │                              standard instruments and arrangements,
   │                              storage interface and JSON file storage
   ├─ OrchestraSeating.Desktop  → Avalonia app (MVVM with CommunityToolkit.Mvvm)
   └─ OrchestraSeating.Api      → optional ASP.NET Core API to keep arrangements in one place
tests/
   └─ OrchestraSeating.Tests    → xUnit tests (see below)
```

The code and comments are in English. From version 2.0 the app is called "Orchestra
Seating Plan"; the .NET version (1.3) keeps the name "Orkest stoelenplan" (the program file is
`OrkestStoelenplan`).

The desktop app only talks to `IArrangementStore`. By default that is `JsonFileStore`
(local files); with a backend it is `ApiStore` (HTTP). Both use the same models and the same
JSON format from the Shared project.

### Translations

All texts of the app are in `src/OrchestraSeating.Desktop/Localization/`. `Strings.resx` is
English (the base, with a note for translators on most texts), `Strings.nl.resx` is Dutch and
`Strings.de.resx` is German. A text that a translation doesn't have appears in English.

**Adding a language:** copy `Strings.resx` to `Strings.<language code>.resx` (e.g.
`Strings.fr.resx`), translate the `<value>` texts and build the app. The language then shows
up in the language selector by itself: the list of languages is made from the `.resx` files
when the app is built. Keep `{0}`, `{1}`, …: names and numbers go there. The steps, what to
watch for and what the tests check are in [docs/adding-a-language.md](docs/adding-a-language.md).

Run the tests with:

```bash
dotnet test
```

Among other things, they check:

- the file format: converting old files, moving the data folder over, and `--convert`;
- the arrangements: every standard arrangement, **Align chairs**, and a new chair next to its
  section keep all chairs on the stage, without overlap;
- the controls: editing musicians, adding chairs, seating automatically, undo, saving and
  opening, exporting and importing;
- the languages: the translation files match the code and each other, and switching the
  language works right away in the open window;
- the windows: every window is really built in every language (without showing it on the
  screen), and no text is cut off; both PDFs are made in every language.

In the same way, `scripts/screenshots.sh` makes screenshots of the main window in every
language in `docs/screenshots/`, with a made-up orchestra, plus the PDFs to look at.

## Requirements

- [.NET SDK 10](https://dotnet.microsoft.com/download) (or newer) to build.
- On Linux: a graphical session (X11, or Wayland through XWayland) to run the app.

## Building and running

```bash
dotnet build
dotnet run --project src/OrchestraSeating.Desktop
```

Data is kept locally in `~/.local/share/Orkest.Stoelenplan/` (on Windows in
`%LOCALAPPDATA%\Orkest.Stoelenplan\`):

- `arrangements/` – one JSON file per arrangement;
- `instruments.json` – the custom instruments (the standard instruments are built into the app);
- `settings.json` – settings for this computer (the chosen language).

### Python version (2.0, in development)

The app is being moved to Python with PyQt6. Until that version can do everything, the .NET
app above is the one to use. With [uv](https://docs.astral.sh/uv/) (which also fetches Python
if needed) you run the Python version and its tests like this:

```bash
uv run orchestra-seating-plan
uv run pytest
```

Editing musicians, managing instruments and the PDFs do not work yet. The app keeps its data
in `~/.local/share/orchestra-seating-plan/` (on Windows in
`%LOCALAPPDATA%\orchestra-seating-plan\`). At the first start it copies your data of version 1.3 to
that folder. The old folder is left unchanged; what you save in one version after that does not
show up in the other.

The texts are in English in `src/orchestra_seating/texts.py`; the translations are gettext files
(`locale/nl.po`, `locale/de.po`), which you can edit with e.g. [Poedit](https://poedit.net/). After
a change in `texts.py`, `scripts/update-translations.sh` brings them up to date. As long as the .NET
app exists, a changed text also has to go into the `.resx` files; a test checks that.

### File format and older versions

Every file the app writes (saved arrangement, export, custom instruments) is JSON with English
field names, and starts with a version number of the file format:

```json
{
  "formatVersion": 2,
  "name": "Spring concert",
  "musicians": [ { "id": "…", "name": "Anna de Vries", "instrumentId": "clarinet" } ],
  "chairs": [ { "id": "…", "instrumentId": "clarinet", "part": "1", "x": 413, "y": 607, "musicianId": "…" } ],
  "customInstruments": []
}
```

When reading a file, the app first looks at that number and converts older files step by step
to the current format (1 → 2 → …). So a file from any older version can always be opened or
imported, also after later changes to the format. Files from version 1.2 and earlier (format
1: Dutch field names, no version number yet) are recognised by their fields. The app refuses a
file from a *newer* version, with a message that you need to update the app. Version 1.2 and
earlier can't read files from 1.3.

**Your own data** is converted automatically the first time version 1.3 starts. First a copy
of the old files goes to `backup-1.2/` in the same folder; then they are moved to
`arrangements/` and `instruments.json`. A file that can't be read stays only in the backup;
the status bar says so.

**Imported files** from an older version are converted when you import them.

**Converting separate files**, such as a folder of old exports, works without opening the app:

```bash
OrkestStoelenplan --convert "Old concert.json"      # → "Old concert-converted.json"
OrkestStoelenplan --convert exports/                # → exports-converted/
OrkestStoelenplan --convert --in-place exports/     # replace the files, original kept as .bak
OrkestStoelenplan --convert --output new/ a.json    # result in the folder new/
```

Files already in the new format are copied unchanged (or skipped with `--in-place`); broken
files are reported. The exit code is 0 if everything went well, 1 if a file couldn't be
converted, and 2 for wrong arguments.

The scripts do the same. They find the program themselves (installed, downloaded to the
current folder or `Downloads`, or built in this repository), and skip a version older than
1.3:

```bash
scripts/convert-files.sh exports/                       # Linux and macOS
scripts/convert-files.sh --app ./OrkestStoelenplan-1.3.0-linux-x64 exports/
```

```powershell
.\scripts\convert-files.ps1 exports\                      # Windows
.\scripts\convert-files.ps1 -App .\OrkestStoelenplan-1.3.0-win-x64.exe -InPlace exports\
```

On Windows, `OrkestStoelenplan.exe` is a window program, so the command prompt doesn't wait
for it. Use the PowerShell script, or `start /wait OrkestStoelenplan.exe --convert …`.

### Language

The app is available in Dutch, English and German. The first time it starts, the app picks the
language of the system (English if it doesn't have that language). You choose another
language at the right of the toolbar. It takes effect right away, without restarting, and is
remembered in `settings.json` in the data folder.

The names and abbreviations of the standard instruments follow the language too (Violin/Vn,
Viool/Vl, Violine/Vl). Custom instruments keep the name and abbreviation you gave them.
Arrangements only store a fixed instrument code, so an arrangement made in Dutch opens in an
English or German app with the names in that language.

### Sharing arrangements

**Export…** saves the arrangement on the screen as a `.json` file, for example to send by
email. The person who receives it chooses **Import…**; the arrangement is then added to the
list of saved arrangements and opened right away. Custom instruments used in the arrangement
travel with it. If there is already an arrangement with the same name, the app asks whether
to overwrite it or to save the import under a new name (e.g. "Concert (2)").

**PDF…** saves the seating plan as it is on the screen as a PDF (A4 landscape, with the name
of the arrangement as title), to print or send to the musicians. **Member list…** saves a
numbered list of all musicians (instrument, part and name) as a PDF (A4 portrait, in a
monospace font), sorted by instrument, part and name. The part is the part of the chair a
musician is seated on; musicians who aren't seated yet have no part.

On Linux the file dialog needs `xdg-desktop-portal` (with a backend for your desktop, e.g.
`xdg-desktop-portal-hyprland` or `-gtk`) or GTK 3.

## Releasing per platform

The app is delivered as **one self-contained executable file** (self-contained, single-file):
the target computer doesn't need .NET. You can build for every platform from every platform,
so on Linux you can also make the Windows and macOS versions.

The command is always the same; only the *runtime identifier* (`-r`) differs:

```bash
dotnet publish src/OrchestraSeating.Desktop -c Release -r <rid> \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true \
  -p:DebugType=none \
  -o publish/<rid>
```

| Platform                                                    | `<rid>`     | Result                                  |
|-------------------------------------------------------------|-------------|-----------------------------------------|
| Windows x64                                                 | `win-x64`   | `publish/win-x64/OrkestStoelenplan.exe` |
| Linux x64 (CachyOS, Arch, Debian, Ubuntu, openSUSE, Fedora) | `linux-x64` | `publish/linux-x64/OrkestStoelenplan`   |
| macOS with Apple silicon (M1 and newer)                     | `osx-arm64` | `publish/osx-arm64/OrkestStoelenplan`   |
| macOS with an Intel processor                               | `osx-x64`   | `publish/osx-x64/OrkestStoelenplan`     |

The result is about 50 MB. The `publish/` folder is in `.gitignore`.

Building everything at once (bash):

```bash
for rid in win-x64 linux-x64 osx-arm64 osx-x64; do
  dotnet publish src/OrchestraSeating.Desktop -c Release -r "$rid" \
    --self-contained true -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true \
    -p:DebugType=none -o "publish/$rid"
done
```

If you build on Windows in PowerShell, put the command on one line (or replace the `\` at the
end of the lines with a backtick `` ` ``).

### Installing the .NET SDK (only needed to build)

| System            | Install                                                                    |
|-------------------|----------------------------------------------------------------------------|
| CachyOS / Arch    | `sudo pacman -S dotnet-sdk`                                                |
| Fedora            | `sudo dnf install dotnet-sdk-10.0`                                         |
| Ubuntu            | `sudo apt install dotnet-sdk-10.0`                                         |
| Debian / openSUSE | With the install script below (or Microsoft's package repository)          |
| macOS             | Installer from [dotnet.microsoft.com](https://dotnet.microsoft.com/download) or `brew install --cask dotnet-sdk` |
| Windows           | Installer from [dotnet.microsoft.com](https://dotnet.microsoft.com/download) or `winget install Microsoft.DotNet.SDK.10` |

If that doesn't work (for example because your distribution doesn't have .NET 10 yet),
Microsoft's install script works on every Linux distribution and on macOS, without root:

```bash
curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 10.0
export PATH="$HOME/.dotnet:$PATH"   # also put this in ~/.bashrc or ~/.zshrc
```

### Checking a download

Every release has a `SHA256SUMS` file with the SHA-256 checksums of the files. Put it in the same
folder as your download, and check that the download is complete and unchanged:

```bash
sha256sum -c SHA256SUMS --ignore-missing       # Linux
shasum -a 256 -c SHA256SUMS --ignore-missing   # macOS
```

```powershell
Get-FileHash .\OrkestStoelenplan-1.3.0-win-x64.exe   # Windows: compare with the line in SHA256SUMS
```

### Windows

Copy `OrkestStoelenplan.exe` to the target computer and start it with a double-click. Because
the file isn't digitally signed, Windows SmartScreen may warn you the first time: choose
**More info → Run anyway**.

### Linux

The same `linux-x64` file works on all the distributions listed. After copying (e.g. from a
USB stick or a download), you may need to make it executable again:

```bash
chmod +x OrkestStoelenplan
./OrkestStoelenplan
```

The app needs a few common system libraries (ICU, fontconfig, X11). An installation with a
desktop environment almost always has them already. If something is missing anyway:

| Distribution     | Command                                                               |
|------------------|-----------------------------------------------------------------------|
| CachyOS / Arch   | `sudo pacman -S --needed icu fontconfig libx11 libice libsm`          |
| Debian / Ubuntu  | `sudo apt install libicu-dev libfontconfig1 libx11-6 libice6 libsm6`  |
| Fedora           | `sudo dnf install libicu fontconfig libX11 libICE libSM`              |
| openSUSE         | `sudo zypper install libicu-devel fontconfig libX11-6 libICE6 libSM6` |

Under Wayland (the default on Fedora, Ubuntu and openSUSE with GNOME or KDE, among others) the
app runs through XWayland, which those systems have by default.

#### Installing with a menu item and icon

`scripts/install-linux.sh` installs the app for the current user (without root): the program
as `~/.local/bin/orkest-stoelenplan`, a menu item and the icon. App launchers (rofi, wofi,
fuzzel, walker, the KDE/GNOME/XFCE start menu) then find the app, and `orkest-stoelenplan`
starts it from the terminal.

The menu item follows the language of your desktop: "Orchestra Seating Plan", "Orkest
stoelenplan" or "Orchester-Sitzplan" (English for other languages). With `--language=en`,
`nl` or `de` it gets one fixed name. Searching for "orchestra", "orkest" or "Orchester" finds
the app in any language.

```bash
scripts/install-linux.sh                                       # build and install (needs the .NET SDK)
scripts/install-linux.sh OrkestStoelenplan-1.3.0-linux-x64     # install a downloaded release
scripts/install-linux.sh --scale=1.5                           # with a scale factor of your own (see Hyprland below)
scripts/install-linux.sh --language=en                         # menu item always "Orchestra Seating Plan"
scripts/install-linux.sh --uninstall                           # remove it again
```

Running it again updates the installation. Your arrangements in
`~/.local/share/Orkest.Stoelenplan/` are always kept, also with `--uninstall`.

### macOS

Choose `osx-arm64` for Macs with an M chip (Apple menu → **About This Mac** shows
"Chip Apple M…") and `osx-x64` for older Macs with an Intel processor.

The result is a single executable file, not an `.app` bundle yet. Because it isn't signed by
Apple, Gatekeeper blocks it after downloading. This is how you start it:

```bash
chmod +x OrkestStoelenplan
xattr -d com.apple.quarantine OrkestStoelenplan   # lift the Gatekeeper block
./OrkestStoelenplan
```

To move the file to the Mac, preferably pack it as a `.tar.gz` or `.zip` and unpack it on the
Mac itself; then it stays executable.

### Fastest local build (CachyOS with Hyprland)

For your own use on the machine you build on, you can make the app start even faster:

- **ReadyToRun** (`PublishReadyToRun=true`) compiles the code to machine code in advance, so
  there is hardly any JIT work at startup. Code that runs often is still optimised for your
  CPU while you use it (AVX2/AVX-512 where available), similar to the x86-64-v3/v4 packages
  of CachyOS.
- **No compression**: the file gets bigger (about 125 MB), but doesn't need to be unpacked
  first at startup.

```bash
dotnet publish src/OrchestraSeating.Desktop -c Release -r linux-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:PublishReadyToRun=true \
  -p:DebugType=none \
  -o publish/linux-x64-local

scripts/install-linux.sh publish/linux-x64-local/OrkestStoelenplan
```

If you run CachyOS on ARM, use `-r linux-arm64`.

**Hyprland** is a Wayland compositor; Avalonia runs inside it through **XWayland**.

1. Make sure XWayland is installed (it usually is):

   ```bash
   pacman -Q xorg-xwayland || sudo pacman -S xorg-xwayland
   ```

2. By default Hyprland tiles the window, while the app needs at least 900×600. Better let it
   open floating, with `~/.config/hypr/hyprland.conf`. The window title is "Orkest
   stoelenplan" in every language:

   ```ini
   windowrulev2 = float, title:^(Orkest stoelenplan)$
   windowrulev2 = size 1400 850, title:^(Orkest stoelenplan)$
   ```

   (Newer Hyprland versions use a changed `windowrule` syntax; see the
   [Hyprland wiki](https://wiki.hypr.land/Configuring/Window-Rules/) if these rules give an
   error.)

3. If you use fractional scaling (e.g. `1.5` in your `monitor=` line), XWayland apps can look
   blurry. Then let XWayland render unscaled and let the app scale itself:

   ```ini
   xwayland {
       force_zero_scaling = true
   }
   ```

   And install the app with the matching scale factor; the menu item then starts it with
   `AVALONIA_GLOBAL_SCALE_FACTOR=1.5`:

   ```bash
   scripts/install-linux.sh --scale=1.5
   ```

   Without fractional scaling, you don't need `force_zero_scaling` or `--scale`.

Under **XFCE** (X11) no extra steps are needed.

### Making a release

`scripts/release.sh` builds for all platforms and publishes a release on GitHub. It needs a
.NET SDK 10 and the [GitHub CLI](https://cli.github.com/) (`gh`, logged in with
`gh auth login`):

```bash
scripts/release.sh 1.3.0 notes.md   # with your own release text from notes.md
scripts/release.sh 1.3.0            # GitHub makes a list of the changes itself
scripts/release.sh 1.3.0 --dry-run  # only build and package, publish nothing
```

The script first checks that the working tree is clean, that you are on `main` and that the
tag doesn't exist yet. Then it runs the tests, sets the version in the project (with a
commit), builds for `win-x64`, `linux-x64`, `osx-arm64` and `osx-x64`, checks that every build
contains every translation, and packages the files in `publish/release/`. Windows and Linux
become single files, macOS a `.tar.gz`, so the file stays executable. A `SHA256SUMS` file with
the checksums of all files comes with them. After you confirm (or
right away with `-y`), it pushes `main` and creates the release `v<version>`, with the files
attached.

## With the API

Start the API (it listens on `http://localhost:5731` by default; set `Urls` in
`appsettings.json` to change that):

```bash
dotnet run --project src/OrchestraSeating.Api
```

And start the desktop app with the environment variable `ORKEST_STOELENPLAN_API_URL`:

```bash
ORKEST_STOELENPLAN_API_URL=http://localhost:5731 dotnet run --project src/OrchestraSeating.Desktop
```

The API keeps arrangements and custom instruments in `src/OrchestraSeating.Api/data/`
(set `Storage:Folder` to change that), in the same layout as locally. Endpoints:

| Method | Path                   | What                                       |
|--------|------------------------|--------------------------------------------|
| GET    | `/arrangements`        | Names of all saved arrangements            |
| GET    | `/arrangements/{name}` | One arrangement (404 if it doesn't exist)  |
| PUT    | `/arrangements/{name}` | Save or overwrite an arrangement           |
| GET    | `/instruments`         | Custom instruments                         |
| PUT    | `/instruments`         | Replace the custom instruments             |

When it starts, the API converts data from version 1.2 and earlier in its data folder, just
like the app (with a backup in `backup-1.2/`). Since version 1.3 the paths are in English; an
app of version 1.2 can't talk to this API.

> **Note:** the API has no authentication yet. Until that is added, only run it locally or on
> a trusted network.

## Privacy

Arrangements contain the names of members. That is why the `data/` folder is in `.gitignore`,
so arrangements saved by the API don't end up in git by accident.

## Licence

Copyright © 2026 Hans Everts

Orchestra Seating Plan is free software: you can use, redistribute and modify it under the terms of
the GNU General Public License, version 3 or (at your option) any later version
(`GPL-3.0-or-later`). It comes without any warranty. See [LICENSE](LICENSE) for the full text.

Versions up to and including 1.3 were released under the MIT licence and remain so.

The third-party software used and its licences are listed in
[THIRD-PARTY.md](THIRD-PARTY.md).

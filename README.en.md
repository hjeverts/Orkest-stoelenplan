# Orchestra Seating Plan

*[Nederlands](README.md) · English*

A desktop app for making a seating plan for an orchestra or band (called "Orkest stoelenplan" up
to version 1.3). Enter the musicians, drag them onto a chair, and save the arrangement for each
concert. The app is available in English, Dutch and German.

**Installing:** see [INSTALL.en.md](INSTALL.en.md).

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
- Built with Python and [PyQt6](https://www.riverbankcomputing.com/software/pyqt/); runs on Linux,
  Windows and macOS.

## Language

The app is available in Dutch, English and German. The first time it starts, the app picks the
language of the system (English if it doesn't have that language). You choose another
language at the right of the toolbar. It takes effect right away, without restarting, and is
remembered in `settings.json` in the data folder.

The names and abbreviations of the standard instruments follow the language too (Violin/Vn,
Viool/Vl, Violine/Vl). Custom instruments keep the name and abbreviation you gave them.
Arrangements only store a fixed instrument code, so an arrangement made in Dutch opens in an
English or German app with the names in that language.

## Sharing arrangements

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

## New versions

The first time, the app asks whether it may look on GitHub for a new version once a day. If there is
one, a bar appears with **Download…**, **Later** and **Skip this version**. The app doesn't replace
itself: **Download…** opens the page with the new version. With **Updates…** at the bottom right you
switch this on or off, or check right away.

## Where your data is

| System  | Folder |
|---------|--------|
| Linux   | `~/.local/share/orchestra-seating-plan/` |
| Windows | `%LOCALAPPDATA%\orchestra-seating-plan\` |
| macOS   | `~/Library/Application Support/orchestra-seating-plan/` |

- `arrangements/` – one JSON file per arrangement;
- `instruments.json` – the custom instruments (the standard instruments are built into the app);
- `settings.json` – settings for this computer (the chosen language, and those for new versions).

At the first start, version 2.0 copies your data of version 1.3 or earlier (folder
`Orkest.Stoelenplan`) to this folder. The old folder is left unchanged; what you save in one
version after that does not show up in the other.

## File format and older versions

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
earlier can't read today's files; version 1.3 can.

**Your own data** from version 1.2 and earlier is converted automatically at the first start. First a copy
of the old files goes to `backup-1.2/` in the same folder; then they are moved to
`arrangements/` and `instruments.json`. A file that can't be read stays only in the backup;
the status bar says so.

**Imported files** from an older version are converted when you import them.

**Converting separate files**, such as a folder of old exports, works without opening the app:

```bash
orchestra-seating-plan --convert "Old concert.json"      # → "Old concert-converted.json"
orchestra-seating-plan --convert exports/                # → exports-converted/
orchestra-seating-plan --convert --in-place exports/     # replace the files, original kept as .bak
orchestra-seating-plan --convert --output new/ a.json    # result in the folder new/
```

With a downloaded program, use its file name instead of `orchestra-seating-plan`. Files already in
the new format are copied unchanged (or skipped with `--in-place`); broken files are reported. The
exit code is 0 if everything went well, 1 if a file couldn't be converted, and 2 for wrong
arguments.

`scripts/convert-files.sh` (Linux and macOS) and `scripts/convert-files.ps1` (Windows) do the same
and find the program themselves. On Windows the command prompt doesn't wait for the app to finish;
the PowerShell script does.

## Working on the code

With [uv](https://docs.astral.sh/uv/), which also fetches Python if needed, you run the app and the
tests from the source code:

```bash
uv run orchestra-seating-plan
uv run pytest
```

| Folder | What |
|--------|------|
| `src/orchestra_seating/core/` | models, standard instruments and arrangements, placing and aligning |
| `src/orchestra_seating/storage/` | reading, writing and converting files |
| `src/orchestra_seating/ui/` | windows and PDFs |
| `src/orchestra_seating/session.py` | everything the app can do, with undo |
| `src/orchestra_seating/locale/` | translations (gettext) |
| `packaging/` | building the program files with PyInstaller |
| `tests/` | the tests; they open no window on the screen |

The texts of the app are in `src/orchestra_seating/texts.py`; after a change there,
`scripts/update-translations.sh` brings the translation files up to date. Adding a language takes
no programming: see [docs/adding-a-language.md](docs/adding-a-language.md).
`uv run scripts/screenshots.py` makes the screenshots again, with a made-up orchestra.

**Building a program file yourself**, for the system you work on; the result is in `dist/release/`:

```bash
uv run --no-dev --group build packaging/build.py
```

**Making a release.** GitHub Actions tests and builds the app for every system, for a pull request
and for a version tag.

1. Set the version in a pull request, e.g. `uv version 2.1.0` (a test version: `2.1.0b1`).
2. After merging, run `scripts/release.sh` on `main`. It checks everything and sets the tag.
3. GitHub makes a draft release with the downloads and `SHA256SUMS`. Read it through and publish it.

## Privacy

Arrangements contain the names of members. They are only on your own computer; the app never sends
them anywhere.

The app uses the internet only to look for a new version, and only if you agree to that. GitHub then
sees your IP address, as every website does.

## Licence

Copyright © 2026 Hans Everts

Orchestra Seating Plan is free software: you can use, redistribute and modify it under the terms of
the GNU General Public License, version 3 or (at your option) any later version
(`GPL-3.0-or-later`). It comes without any warranty. See [LICENSE](LICENSE) for the full text.

Versions up to and including 1.3 were released under the MIT licence and remain so.

The third-party software used and its licences are listed in
[THIRD-PARTY.md](THIRD-PARTY.md).

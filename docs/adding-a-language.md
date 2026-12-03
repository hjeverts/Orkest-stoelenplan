# Adding a language

Orkest stoelenplan is available in English, Dutch and German. Adding another language takes
one translation file plus two lines for the Linux menu item. You don't need to change any code:
the language list in the app is made from the translation files when the app is built.

The steps below use French (`fr`) as the example.

## 1. Make the translation file

All texts are in `src/OrchestraSeating.Desktop/Localization/`:

| File               | Language                                                    |
|--------------------|-------------------------------------------------------------|
| `Strings.resx`     | English: the base, with a note for translators on most texts |
| `Strings.nl.resx`  | Dutch                                                       |
| `Strings.de.resx`  | German                                                      |

Copy the English file, because it has the translator notes:

```bash
cp src/OrchestraSeating.Desktop/Localization/Strings.resx \
   src/OrchestraSeating.Desktop/Localization/Strings.fr.resx
```

The file name holds the language code: a two-letter [ISO 639-1] code such as `fr`, `es` or
`da`. Use a region code only when it matters, for example `pt-BR`.

[ISO 639-1]: https://en.wikipedia.org/wiki/List_of_ISO_639-1_codes

## 2. Translate

Every text looks like this:

```xml
<data name="Chair_ToolTipEmpty" xml:space="preserve">
  <value>{0} – empty</value>
  <comment>Tooltip of an empty chair; {0} = instrument (and part)</comment>
</data>
```

Translate only the `<value>`. Leave the `name` alone. The `<comment>` tells you where the text
appears; you can delete it from your copy, or leave it in.

Things to watch:

- **Placeholders.** `{0}`, `{1}`, … are replaced with names and numbers. In the example
  above, `{0}` becomes e.g. "Clarinet 2". Keep every placeholder of the English text. You can
  move them around in the sentence.
- **`Language_Changed`** is shown after someone picks your language, in your language, e.g.
  `La langue est maintenant le français.`
- **`DateFormat`** is the .NET date format for the date in the PDFs, e.g. `d MMMM yyyy`. The
  month name comes out in your language by itself.
- **Instruments.** `Instrument_<id>` is the name of a standard instrument, and
  `Instrument_<id>_Abbreviation` is what is shown on the chair. An abbreviation can be at most
  5 characters long. Use the names that players in your country use. Custom instruments keep
  the name the user gave them.
- **Orchestra types** (`OrchestraType_…`) are the usual names of these kinds of orchestra in
  your country. For example, the Dutch "harmonieorkest" is a "concert band" in English and a
  "Blasorchester" in German.
- **Length.** Windows have a fixed width. Keep button and label texts about as short as the
  English ones. The tests show you any text that does not fit (step 3).
- **Missing texts** appear in English. That is fine while you work, but a finished language
  should have them all.

The language selector shows the language in its own name ("Français"), taken from .NET. You
don't need to translate that.

## 3. Build and test

```bash
dotnet build
dotnet test
```

The tests check your file for:

- keys that the English file does not have (often a typo in a `name`);
- placeholders that differ from the English text, and texts that are empty;
- abbreviations longer than 5 characters, and a date format that does not work;
- every window, in every language and with every orchestra type, built for real and checked
  for text that is cut off;
- the seating plan and member list PDFs, made in every language.

If a text is cut off, the test says which text in which window. Shorten it, or tell the
maintainer if it can't be shortened.

To add your language to the check that no text is missing, put its code in
`CompleteLanguages` in `tests/OrchestraSeating.Tests/TranslationFileTests.cs`.

## 4. Look at it

```bash
dotnet run --project src/OrchestraSeating.Desktop
```

Pick your language at the right of the toolbar. It takes effect right away. Open every window
and look for texts that are odd in context. Also open the PDFs: **PDF…** and **Member list…**.

`scripts/screenshots.sh` saves the main window in every language, with a made-up orchestra, to
`docs/screenshots/`, along with the PDFs.

## 5. The Linux menu item

`scripts/install-linux.sh` names the menu item in the language of the desktop. Add your
language to the two tables at the top of the script:

```bash
declare -A MENU_NAME=(
    ...
    [fr]="Plan de placement de l'orchestre"
)
declare -A MENU_COMMENT=(
    ...
    [fr]="Faire un plan de placement pour l'orchestre"
)
```

You can also add a few search words in your language to `KEYWORDS`.

## 6. Done

- Mention the language in the "Language" section of `README.en.md` and in "Taal" in `README.md`.
- `scripts/release.sh` checks by itself that every program file it builds contains every
  translation.

Send it in as a pull request, or send the `.resx` file to the maintainer.

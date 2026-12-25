# Adding a language

Orchestra Seating Plan is available in English, Dutch and German. Another language takes one
translation file. You don't need to change any code: the app finds its languages from the files.

The steps below use French (`fr`) as the example. You need [uv](https://docs.astral.sh/uv/) and a
copy of the source code. If you only want to translate: ask the maintainer for the `.po` file, and
do step 2.

## 1. Make the translation file

```bash
scripts/update-translations.sh fr
```

This makes `src/orchestra_seating/locale/fr.po`. The name holds the language code: a two-letter
[ISO 639-1] code such as `fr`, `es` or `da`. Use a region code only when it matters, for example
`pt-BR`.

[ISO 639-1]: https://en.wikipedia.org/wiki/List_of_ISO_639-1_codes

## 2. Translate

The easiest way is a program for `.po` files, such as [Poedit](https://poedit.net/). A text editor
works too. Every text looks like this; you fill in `msgstr`:

```po
#. Placeholder of the list of saved arrangements
msgid "Saved arrangement…"
msgstr "Disposition enregistrée…"
```

The lines with `#.` tell you where a text appears. Things to watch:

- **Placeholders.** `{0}`, `{1}`, … are replaced with names and numbers. Keep every placeholder of
  the English text. You can move them around in the sentence.
- **Plurals.** Texts with a number have a `msgstr[0]`, `msgstr[1]`, … for each form your language
  has.
- **The language message** ("The language is now English.") is shown after someone picks your
  language. Name your own language in it.
- **"English" with the context "this language"** is the name in the language selector: fill in your
  own language, in that language ("Français").
- **The date format** is for the date in the PDFs, e.g. `d MMMM yyyy`. The month name comes out in
  your language by itself.
- **Instruments.** Use the names that players in your country use. The abbreviation is shown on the
  chair and can be at most 5 characters long.
- **Orchestra types** are the usual names of these kinds of orchestra in your country. For example,
  the Dutch "harmonieorkest" is a "concert band" in English and a "Blasorchester" in German.
- **Length.** Keep button and label texts about as short as the English ones.
- **Missing texts** appear in English, and so do texts marked `fuzzy`: those are guesses that
  someone still has to check. A finished language has neither.

## 3. Look at it

```bash
uv run orchestra-seating-plan
```

Pick your language at the right of the toolbar. It takes effect right away. Open every window and
look for texts that are odd in context. Then make a picture of the main window and both PDFs in every
language, with a made-up orchestra, in a folder of your choice:

```bash
uv run scripts/screenshots.py /tmp/pictures
```

## 4. Test it

Add your language code to these lists, so the tests also check that no text is missing or cut off:

- `COMPLETE_LANGUAGES` in `tests/test_translations.py`;
- `LANGUAGES` in `tests/test_main_window.py`, and the list `["en", "nl", "de"]` in
  `tests/test_dialogs.py`.

```bash
uv run pytest
```

If a text doesn't fit, the test says which one. Shorten it, or tell the maintainer if it can't be
shortened.

## 5. Finish

- Add the description of the menu item to `MENU_COMMENT` in `scripts/install-linux.sh`, and perhaps
  a few search words to `KEYWORDS`.
- Mention the language in the "Language" section of `README.en.md` and in "Taal" in `README.md`.
- Run `uv run scripts/screenshots.py` for the picture in `docs/screenshots/`.

Send it in as a pull request, or send the `.po` file to the maintainer.

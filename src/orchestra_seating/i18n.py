# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The texts of the app in the chosen language, with gettext.

The English texts are in ``texts.py``; ``locale/<language>.po`` holds the translations, compiled to
``.mo`` files when the package is built (see ``hatch_build.py``). A text without a translation is
shown in English. The languages are found from the files, so a new language only takes a new file.

``tr(texts.SAVE)`` gives the text in the language of that moment. After ``set_language`` the
screens have to ask for their texts again.
"""

import gettext
from dataclasses import dataclass
from pathlib import Path

#: The language of the texts in the code, used when nothing else fits.
BASE_LANGUAGE = "en"

_LOCALE_FOLDER = Path(__file__).parent / "locale"


@dataclass(frozen=True)
class Text:
    """An English text that can be translated; ``tr`` gives the translation."""

    text: str
    #: Tells apart texts that are the same in English, but not in every language.
    context: str | None = None
    #: The text for more than one, if it depends on a number.
    plural: str | None = None


# These mark the texts for the translators' files (see scripts/update-translations.sh).


def T(text: str) -> Text:  # noqa: N802
    return Text(text)


def TC(context: str, text: str) -> Text:  # noqa: N802
    """A text with a context."""
    return Text(text, context=context)


def TN(singular: str, plural: str) -> Text:  # noqa: N802
    """A text that depends on a number."""
    return Text(singular, plural=plural)


@dataclass(frozen=True)
class Language:
    code: str
    #: The name in the language itself: "Deutsch", "Nederlands", …
    name: str


_language = BASE_LANGUAGE
_catalog = gettext.NullTranslations()


def tr(message: Text, *args: object, count: int | None = None) -> str:
    """The text in the chosen language, with ``args`` filled in for {0}, {1}, …

    ``count`` is the number that decides between singular and plural.
    """
    if message.plural is not None:
        if count is None:
            raise ValueError(f'"{message.text}" depends on a number; give count.')
        text = _catalog.ngettext(message.text, message.plural, count)
    elif message.context is not None:
        text = _catalog.pgettext(message.context, message.text)
    else:
        text = _catalog.gettext(message.text)
    return text.format(*args) if args else text


def current_language() -> str:
    return _language


def set_language(code: str) -> None:
    """Switches to this language, or to English if the app does not have it."""
    global _language, _catalog
    _language = find_language(code) or BASE_LANGUAGE
    _catalog = _load(_language)


def languages() -> list[Language]:
    """All languages, sorted by their own name."""
    from .texts import LANGUAGE_NAME

    found = [Language(BASE_LANGUAGE, LANGUAGE_NAME.text)]
    for code in _codes():
        name = _load(code).pgettext(LANGUAGE_NAME.context, LANGUAGE_NAME.text)
        # Not translated yet: the code is clearer than "English".
        found.append(Language(code, code if name == LANGUAGE_NAME.text else name))
    return sorted(found, key=lambda language: language.name.casefold())


def find_language(code: str | None) -> str | None:
    """The available language for a code like "de", "de-AT", "nl_BE" or "NL", if there is one."""
    wanted = (code or "").strip().replace("_", "-").lower()
    available = {c.lower(): c for c in (BASE_LANGUAGE, *_codes())}
    return available.get(wanted) or available.get(wanted.split("-")[0])


def start_language(saved: str | None, system: str) -> str:
    """The saved choice if the app has it, otherwise the language of the system, otherwise English."""
    return find_language(saved) or find_language(system) or BASE_LANGUAGE


def _codes() -> list[str]:
    return sorted(file.stem for file in _LOCALE_FOLDER.glob("*.mo"))


def _load(code: str) -> gettext.NullTranslations:
    file = _LOCALE_FOLDER / f"{code}.mo"
    if code == BASE_LANGUAGE or not file.is_file():
        return gettext.NullTranslations()
    with file.open("rb") as stream:
        return gettext.GNUTranslations(stream)

# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Checks the translation files (locale/*.po) against the texts in the code."""

import re
from pathlib import Path

import pytest
from babel.messages.extract import extract_from_file
from babel.messages.pofile import read_po
from PyQt6.QtCore import QDate, QLocale

from orchestra_seating import i18n, texts
from orchestra_seating.core.instruments import STANDARD_INSTRUMENTS, InstrumentGroup
from orchestra_seating.core.standard_arrangements import OrchestraType
from orchestra_seating.i18n import Text, tr

#: Languages that ship complete; other languages may leave texts out (they are shown in English).
COMPLETE_LANGUAGES = {"nl", "de"}

LOCALE = Path(i18n.__file__).parent / "locale"
PO_FILES = sorted(LOCALE.glob("*.po"))

each_language = pytest.mark.parametrize("po", PO_FILES, ids=lambda po: po.stem)


def read(path):
    with path.open("rb") as file:
        return read_po(file, abort_invalid=True)


def messages(path):
    return [m for m in read(path) if m.id]


def forms(value):
    return list(value) if isinstance(value, tuple | list) else [value]


def all_texts():
    for value in vars(texts).values():
        if isinstance(value, Text):
            yield value
        elif isinstance(value, dict):
            yield from (text for text in value.values() if isinstance(text, Text))


def test_translator_files_are_up_to_date():
    """If this fails: run scripts/update-translations.sh."""
    keywords = {"T": (1,), "TC": ((1, "c"), 2), "TN": (1, 2)}
    in_code = {
        (context, tuple(forms(message)))
        for _, message, _, context in extract_from_file("python", texts.__file__, keywords=keywords)
    }
    assert in_code == {(t.context, (t.text, t.plural) if t.plural else (t.text,)) for t in all_texts()}
    for path in [LOCALE / "messages.pot", *PO_FILES]:
        assert {(m.context, tuple(forms(m.id))) for m in messages(path)} == in_code, path.name


@each_language
def test_compiled_files_are_up_to_date(po):
    """If this fails: run the tests with "uv run pytest", which compiles them, or do "uv sync"."""
    i18n.set_language(po.stem)
    assert i18n.current_language() == po.stem
    for m in messages(po):
        if m.string and not m.fuzzy and not m.pluralizable:
            assert tr(Text(m.id, m.context)) == m.string


@each_language
def test_translations_use_the_same_placeholders(po):
    def placeholders(text):
        return set(re.findall(r"\{\d+\}", text))

    for m in messages(po):
        for form in filter(None, forms(m.string)):
            # A singular may leave out the number ("1 chair").
            allowed = [placeholders(text) for text in forms(m.id)]
            assert placeholders(form) in allowed, form


@each_language
def test_complete_languages_have_every_text(po):
    if po.stem not in COMPLETE_LANGUAGES:
        pytest.skip("may still be unfinished")
    assert [m.id for m in messages(po) if m.fuzzy or not all(s.strip() for s in forms(m.string))] == []


def test_every_kind_of_thing_has_a_text():
    ids = {i.id for i in STANDARD_INSTRUMENTS}
    assert texts.INSTRUMENT_NAMES.keys() == texts.INSTRUMENT_ABBREVIATIONS.keys() == ids
    assert texts.INSTRUMENT_GROUPS.keys() == set(InstrumentGroup)
    assert texts.NEXT_TO_GROUP.keys() == set(InstrumentGroup) - {InstrumentGroup.OTHER}
    assert texts.ORCHESTRA_TYPES.keys() == texts.ORCHESTRA_TYPES_IN_SENTENCE.keys() == set(OrchestraType)


def test_english_instrument_texts_match_the_standard_instruments():
    for instrument in STANDARD_INSTRUMENTS:
        assert tr(texts.INSTRUMENT_NAMES[instrument.id]) == instrument.name
        assert tr(texts.INSTRUMENT_ABBREVIATIONS[instrument.id]) == instrument.abbreviation


@pytest.mark.parametrize("language", ["en", *(po.stem for po in PO_FILES)])
def test_abbreviations_fit_on_a_chair_and_dates_work(language):
    i18n.set_language(language)
    for text in texts.INSTRUMENT_ABBREVIATIONS.values():
        assert len(tr(text)) <= 5, tr(text)
    date = QLocale(language).toString(QDate(2026, 12, 2), tr(texts.DATE_FORMAT))
    assert "2" in date and "2026" in date

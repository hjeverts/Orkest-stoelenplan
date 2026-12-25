# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
import shutil

import pytest

from orchestra_seating import i18n, texts
from orchestra_seating.i18n import Language, tr


def test_languages_are_shown_in_their_own_name():
    languages = i18n.languages()
    assert {Language("de", "Deutsch"), Language("en", "English"), Language("nl", "Nederlands")} <= set(languages)
    names = [language.name.casefold() for language in languages]
    assert names == sorted(names)


def test_switching_the_language():
    assert tr(texts.TOOLBAR_SAVE) == "Save"
    i18n.set_language("nl")
    assert (i18n.current_language(), tr(texts.TOOLBAR_SAVE)) == ("nl", "Opslaan")
    i18n.set_language("de-AT")
    assert (i18n.current_language(), tr(texts.TOOLBAR_SAVE)) == ("de", "Speichern")
    i18n.set_language("ja")
    assert (i18n.current_language(), tr(texts.TOOLBAR_SAVE)) == ("en", "Save")


def test_filling_in_names():
    assert tr(texts.SAVE_DONE, "Kerst {0}") == "Arrangement “Kerst {0}” saved."


def test_context_tells_an_instrument_from_its_abbreviation():
    i18n.set_language("nl")
    assert tr(texts.INSTRUMENT_NAMES["violin"]) == "Viool"
    assert tr(texts.INSTRUMENT_ABBREVIATIONS["violin"]) == "Vl"


@pytest.mark.parametrize(
    ("language", "one", "more"),
    [
        ("en", "Chair for A added next to B; 1 chair moved over", "Chair for A added next to B; 3 chairs moved over"),
        ("nl", "Stoel voor A toegevoegd bij B; 1 stoel is", "Stoel voor A toegevoegd bij B; 3 stoelen zijn"),
        ("de", "Stuhl für A bei B hinzugefügt; 1 Stuhl wurde", "Stuhl für A bei B hinzugefügt; 3 Stühle wurden"),
    ],
)
def test_singular_and_plural(language, one, more):
    i18n.set_language(language)
    text = texts.ADD_CHAIR_DONE_NEXT_TO_SHIFTED
    assert tr(text, "A", "B", 1, count=1).startswith(one)
    assert tr(text, "A", "B", 3, count=3).startswith(more)
    with pytest.raises(ValueError, match="count"):
        tr(text, "A", "B", 3)


@pytest.mark.parametrize(
    ("saved", "system", "expected"),
    [
        ("de", "nl_NL", "de"),  # the saved choice wins
        (None, "nl_NL", "nl"),  # otherwise the system language
        (None, "de-AT", "de"),  # also for a regional variant
        (None, "nl_BE", "nl"),
        (None, "ja_JP", "en"),  # a language the app does not have: English
        ("xx", "de_DE", "de"),  # a saved language that no longer exists
        (None, "C", "en"),
        (None, "", "en"),
        ("NL", "", "nl"),
    ],
)
def test_start_language(saved, system, expected):
    assert i18n.start_language(saved, system) == expected


def test_unfinished_and_regional_languages(tmp_path, monkeypatch):
    from babel.messages.catalog import Catalog
    from babel.messages.mofile import write_mo

    shutil.copy(i18n._LOCALE_FOLDER / "nl.mo", tmp_path)
    catalog = Catalog(locale="pt_BR")
    catalog.add("Save", "Salvar")
    with (tmp_path / "pt-BR.mo").open("wb") as file:
        write_mo(file, catalog)
    monkeypatch.setattr(i18n, "_LOCALE_FOLDER", tmp_path)

    assert Language("pt-BR", "pt-BR") in i18n.languages()
    i18n.set_language("pt_BR")
    assert tr(texts.TOOLBAR_SAVE) == "Salvar"
    # Not translated: shown in English.
    assert tr(texts.TOOLBAR_OPEN) == "Open"

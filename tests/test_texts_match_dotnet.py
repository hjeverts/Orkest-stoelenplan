# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The texts are the same as in the .NET app, as long as both exist.

Change a text in both places: here in texts.py and the .po files, there in Strings*.resx. This
test goes away together with the .NET app.
"""

import re
import xml.etree.ElementTree as ET
from pathlib import Path

import pytest

from orchestra_seating import i18n, texts
from orchestra_seating.core.instruments import InstrumentGroup
from orchestra_seating.core.standard_arrangements import OrchestraType
from orchestra_seating.i18n import tr

RESX = Path(__file__).parents[1] / "src/OrchestraSeating.Desktop/Localization"


def snake(name):
    return re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", name).upper()


def our_text(key):
    """The text in this app for a key of the .NET app."""
    shifted = texts.ADD_CHAIR_DONE_NEXT_TO_SHIFTED
    if key == "AddChair_DoneNextToShiftedOne":
        return tr(shifted, count=1)
    if key == "AddChair_DoneNextToShifted":
        return tr(shifted, count=2)
    if hasattr(texts, snake(key)):
        return tr(getattr(texts, snake(key)))

    kind, _, name = key.partition("_")
    if kind == "Instrument":
        id_ = name.removesuffix("_Abbreviation")
        return tr((texts.INSTRUMENT_NAMES if id_ == name else texts.INSTRUMENT_ABBREVIATIONS)[id_])
    if kind == "OrchestraType":
        type_ = name.removesuffix("_InSentence")
        return tr((texts.ORCHESTRA_TYPES if type_ == name else texts.ORCHESTRA_TYPES_IN_SENTENCE)[OrchestraType(type_)])
    table = {"InstrumentGroup": texts.INSTRUMENT_GROUPS, "NextTo": texts.NEXT_TO_GROUP}[kind]
    return tr(table[InstrumentGroup[snake(name)]])


@pytest.mark.parametrize(("language", "file"), [("en", "Strings"), ("nl", "Strings.nl"), ("de", "Strings.de")])
def test_nothing_was_lost(language, file):
    i18n.set_language(language)
    root = ET.parse(RESX / f"{file}.resx").getroot()
    # Only the name of the app has changed.
    theirs = {
        d.get("name"): d.findtext("value").replace("Orkest stoelenplan", "Orchestra Seating Plan")
        for d in root.iter("data")
    }
    assert len(theirs) == 231
    assert {key: our_text(key) for key in theirs} == theirs

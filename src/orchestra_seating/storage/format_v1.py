# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""File format 1, written by version 1.2 and earlier.

Dutch field names, Dutch instrument ids and group names, custom instrument ids starting with
"eigen-", and no version number. ``to_version_2`` turns such JSON into format 2 JSON; it works on
the JSON itself and does not depend on the current model classes, so it stays correct when the
format changes again later.
"""

from collections.abc import Callable
from typing import Any

#: Folder and file name of the data in format 1.
ARRANGEMENTS_FOLDER = "opstellingen"
INSTRUMENTS_FILE = "instrumenten.json"

_CUSTOM_ID_PREFIX = "eigen-"
_CUSTOM_ID_PREFIX_V2 = "custom-"

#: Instrument ids of format 1 and their ids in format 2.
_INSTRUMENT_IDS = {
    "viool": "violin",
    "altviool": "viola",
    "cello": "cello",
    "contrabas": "double-bass",
    "piccolo": "piccolo",
    "fluit": "flute",
    "hobo": "oboe",
    "engelse-hoorn": "cor-anglais",
    "es-klarinet": "eb-clarinet",
    "klarinet": "clarinet",
    "altklarinet": "alto-clarinet",
    "basklarinet": "bass-clarinet",
    "fagot": "bassoon",
    "contrafagot": "contrabassoon",
    "sopraansaxofoon": "soprano-saxophone",
    "altsaxofoon": "alto-saxophone",
    "tenorsaxofoon": "tenor-saxophone",
    "baritonsaxofoon": "baritone-saxophone",
    "sopraancornet": "soprano-cornet",
    "cornet": "cornet",
    "trompet": "trumpet",
    "bugel": "flugelhorn",
    "althoorn": "tenor-horn",
    "hoorn": "horn",
    "bariton": "baritone",
    "euphonium": "euphonium",
    "trombone": "trombone",
    "bastrombone": "bass-trombone",
    "es-bas": "eb-bass",
    "bes-bas": "bb-bass",
    "tuba": "tuba",
    "pauken": "timpani",
    "slagwerk": "percussion",
    "mallets": "mallets",
    "drumstel": "drum-kit",
    "piano": "piano",
    "gitaar": "guitar",
    "basgitaar": "bass-guitar",
    "harp": "harp",
    "zang": "vocals",
}

#: Group names of format 1 (in order, also for groups stored as a number) and in format 2.
_GROUPS = (
    ("strijkers", "strings"),
    ("houtblazers", "woodwinds"),
    ("saxofoons", "saxophones"),
    ("koper", "brass"),
    ("slagwerk", "percussion"),
    ("ritmesectie", "rhythmSection"),
    ("overig", "other"),
)


def looks_like_arrangement(obj: dict[str, Any]) -> bool:
    """An object with at least one of the fields of a format 1 arrangement."""
    return not obj.keys().isdisjoint(("naam", "musici", "stoelen", "eigenInstrumenten"))


def to_version_2(root: Any) -> dict[str, Any]:
    """Format 1 → format 2: an arrangement object, or the bare list of custom instruments.

    Raises ValueError if the contents are neither.
    """
    if isinstance(root, list):
        return {"formatVersion": 2, "instruments": _convert_list(root, _instrument)}
    if not isinstance(root, dict):
        raise ValueError("Expected an arrangement or a list of instruments.")
    name = root.get("naam")
    return {
        "formatVersion": 2,
        "name": "" if name is None else name,
        "musicians": _convert_list(root.get("musici"), _musician),
        "chairs": _convert_list(root.get("stoelen"), _chair),
        "customInstruments": _convert_list(root.get("eigenInstrumenten"), _instrument),
    }


def _musician(m: dict[str, Any]) -> dict[str, Any]:
    return _fields(id=m.get("id"), name=m.get("naam"), instrumentId=_instrument_id(m.get("instrumentId")))


def _chair(c: dict[str, Any]) -> dict[str, Any]:
    return _fields(
        id=c.get("id"),
        instrumentId=_instrument_id(c.get("instrumentId")),
        part=c.get("partij"),
        x=c.get("x"),
        y=c.get("y"),
        musicianId=c.get("musicusId"),
    )


def _instrument(i: dict[str, Any]) -> dict[str, Any]:
    return _fields(
        id=_instrument_id(i.get("id")),
        name=i.get("naam"),
        abbreviation=i.get("afkorting"),
        group=_group(i.get("groep")),
        color=i.get("kleur"),
    )


def _instrument_id(value: Any) -> Any:
    """The format 2 id for an instrument id of format 1. Unknown ids stay as they are."""
    if not isinstance(value, str):
        return value
    if value in _INSTRUMENT_IDS:
        return _INSTRUMENT_IDS[value]
    if value.startswith(_CUSTOM_ID_PREFIX):
        return _CUSTOM_ID_PREFIX_V2 + value.removeprefix(_CUSTOM_ID_PREFIX)
    return value


def _group(value: Any) -> str | None:
    """The format 2 group; an unknown group becomes "other" rather than making the file unreadable."""
    if value is None:
        return None
    if isinstance(value, str):
        return dict(_GROUPS).get(value.lower(), "other")
    if type(value) is int and 0 <= value < len(_GROUPS):
        return _GROUPS[value][1]
    return "other"


def _convert_list(value: Any, convert: Callable[[dict[str, Any]], dict[str, Any]]) -> list[dict[str, Any]]:
    """A list of objects converted one by one; missing means an empty list."""
    if value is None:
        return []
    if not isinstance(value, list):
        raise ValueError("Expected a list.")
    if not all(isinstance(item, dict) for item in value):
        raise ValueError("Expected an object in a list.")
    return [convert(item) for item in value]


def _fields(**fields: Any) -> dict[str, Any]:
    """An object with the given fields, leaving out the ones that were missing."""
    return {name: value for name, value in fields.items() if value is not None}

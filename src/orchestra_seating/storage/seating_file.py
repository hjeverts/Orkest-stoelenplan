# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Reads and writes seating plan files.

Every file the app writes starts with its ``formatVersion``; reading looks at that number first
and brings older files up to the current format one step at a time, so a file of any older
version can always be read.

- format 1 (up to app version 1.2): Dutch field names and instrument ids, no version number;
- format 2 (from app version 1.3): English, with ``formatVersion``.

To change the format: raise ``CURRENT_VERSION``, add a step to ``_UPGRADES`` that turns the JSON
of the previous version into the new one, and add a test with a file written by the previous
version.
"""

import json
import math
from collections.abc import Callable
from dataclasses import dataclass
from enum import Enum, auto
from pathlib import Path
from typing import Any
from uuid import UUID, uuid4

from ..core.arrangement import Arrangement, Chair, Musician
from ..core.instruments import Instrument, InstrumentGroup
from . import format_v1

CURRENT_VERSION = 2

#: ``_UPGRADES[n]`` turns the JSON of format n into the JSON of format n + 1. Each step only
#: knows those two formats, never the current model classes.
_UPGRADES: dict[int, Callable[[Any], dict[str, Any]]] = {1: format_v1.to_version_2}


class SeatingFileError(Exception):
    """The file is not JSON, or JSON that is not a seating plan."""


class NewerFormatError(SeatingFileError):
    """Written by a newer version of the app, with a file format this version does not know."""


class FileKind(Enum):
    #: One arrangement: a saved or exported seating plan.
    ARRANGEMENT = auto()
    #: The list of custom instruments (``instruments.json``).
    INSTRUMENTS = auto()


@dataclass(frozen=True)
class FileContents:
    """A file's contents after reading, converted to the current format if needed."""

    data: Arrangement | list[Instrument]
    #: The file format the file was in; lower than CURRENT_VERSION means it was converted.
    version: int

    @property
    def kind(self) -> FileKind:
        return FileKind.ARRANGEMENT if isinstance(self.data, Arrangement) else FileKind.INSTRUMENTS

    @property
    def was_converted(self) -> bool:
        return self.version < CURRENT_VERSION


# --- Reading ------------------------------------------------------------------------


def read(text: str) -> FileContents:
    """Reads the text of a file of any known version; raises SeatingFileError if that fails."""
    try:
        root = json.loads(text, parse_constant=_refuse_constant)
    except (ValueError, RecursionError) as ex:
        raise SeatingFileError("The file is not valid JSON.") from ex

    version = _version_of(root)
    if version > CURRENT_VERSION:
        raise NewerFormatError(
            f"The file has format version {version}; this version of the app reads up to version {CURRENT_VERSION}."
        )
    try:
        for step in range(version, CURRENT_VERSION):
            root = _UPGRADES[step](root)
        return FileContents(_read_current(root), version)
    except ValueError as ex:
        raise SeatingFileError(f"The file is not a valid seating plan: {ex}") from ex


def read_arrangement(text: str) -> Arrangement:
    """Reads an arrangement; any other kind of file counts as invalid."""
    data = read(text).data
    if not isinstance(data, Arrangement):
        raise _not_a_seating_plan()
    return data


def read_instruments(text: str) -> list[Instrument]:
    """Reads a list of custom instruments; any other kind of file counts as invalid."""
    data = read(text).data
    if isinstance(data, Arrangement):
        raise _not_a_seating_plan()
    return data


def read_text(path: Path) -> str:
    """The text of a file, with or without a byte order mark."""
    return path.read_text(encoding="utf-8-sig", errors="replace")


def _refuse_constant(name: str) -> None:
    raise ValueError(f"{name} is not valid JSON.")


def _not_a_seating_plan() -> SeatingFileError:
    return SeatingFileError("The file is not a seating plan.")


def _version_of(root: Any) -> int:
    """The format version: ``formatVersion``, or 1 for files from before there was a number."""
    # Format 1 stored the custom instruments as a bare list.
    if isinstance(root, list):
        return 1
    if isinstance(root, dict):
        version = root.get("formatVersion")
        if type(version) is int and version >= 2:
            return version
        if version is None and format_v1.looks_like_arrangement(root):
            return 1
    raise _not_a_seating_plan()


def _read_current(obj: dict[str, Any]) -> Arrangement | list[Instrument]:
    """Reads JSON in the current format; raises ValueError for fields of the wrong type."""
    if "instruments" in obj and "chairs" not in obj and "musicians" not in obj:
        return [_read_instrument(i) for i in _objects(obj, "instruments")]
    return Arrangement(
        name=_text(obj, "name"),
        musicians=[_read_musician(m) for m in _objects(obj, "musicians")],
        chairs=[_read_chair(c) for c in _objects(obj, "chairs")],
        custom_instruments=[_read_instrument(i) for i in _objects(obj, "customInstruments")],
    )


def _read_musician(obj: dict[str, Any]) -> Musician:
    return Musician(id=_uuid(obj, "id") or uuid4(), name=_text(obj, "name"), instrument_id=_text(obj, "instrumentId"))


def _read_chair(obj: dict[str, Any]) -> Chair:
    return Chair(
        id=_uuid(obj, "id") or uuid4(),
        instrument_id=_text(obj, "instrumentId"),
        part=_text(obj, "part"),
        x=_number(obj, "x"),
        y=_number(obj, "y"),
        musician_id=_uuid(obj, "musicianId"),
    )


def _read_instrument(obj: dict[str, Any]) -> Instrument:
    default = Instrument()
    return Instrument(
        id=_text(obj, "id"),
        name=_text(obj, "name"),
        abbreviation=_text(obj, "abbreviation"),
        group=InstrumentGroup(_text(obj, "group", default.group.value)),
        color=_text(obj, "color", default.color),
    )


# A missing field, or null, gives the default; anything of the wrong type makes the file invalid.


def _text(obj: dict[str, Any], key: str, default: str = "") -> str:
    value = obj.get(key)
    if value is None:
        return default
    if not isinstance(value, str):
        raise ValueError(f'"{key}" should be text.')
    return value


def _number(obj: dict[str, Any], key: str) -> float:
    value = obj.get(key)
    if value is None:
        return 0.0
    if isinstance(value, bool) or not isinstance(value, int | float):
        raise ValueError(f'"{key}" should be a number.')
    try:
        number = float(value)
    except OverflowError:
        number = math.inf
    if not math.isfinite(number):
        raise ValueError(f'"{key}" is too large.')
    return number


def _uuid(obj: dict[str, Any], key: str) -> UUID | None:
    text = _text(obj, key)
    if key not in obj or obj[key] is None:
        return None
    try:
        return UUID(text)
    except ValueError:
        raise ValueError(f'"{key}" is not a valid id.') from None


def _objects(obj: dict[str, Any], key: str) -> list[dict[str, Any]]:
    value = obj.get(key)
    if value is None:
        return []
    if not isinstance(value, list) or not all(isinstance(item, dict) for item in value):
        raise ValueError(f'"{key}" should be a list of objects.')
    return value


# --- Writing ------------------------------------------------------------------------


def write(data: Arrangement | list[Instrument]) -> str:
    """The text of a file in the current format."""
    root: dict[str, Any] = {"formatVersion": CURRENT_VERSION}
    if isinstance(data, Arrangement):
        root["name"] = data.name
        root["musicians"] = [
            {"id": str(m.id), "name": m.name, "instrumentId": m.instrument_id} for m in data.musicians
        ]
        root["chairs"] = [
            {
                "id": str(c.id),
                "instrumentId": c.instrument_id,
                "part": c.part,
                "x": _plain(c.x),
                "y": _plain(c.y),
                "musicianId": str(c.musician_id) if c.musician_id else None,
            }
            for c in data.chairs
        ]
        root["customInstruments"] = [_write_instrument(i) for i in data.custom_instruments]
    else:
        root["instruments"] = [_write_instrument(i) for i in data]
    return json.dumps(root, ensure_ascii=False, indent=2, allow_nan=False)


def write_text(path: Path, text: str) -> None:
    """Writes to a temporary file first, so a crash halfway does not leave half a file behind."""
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_name(path.name + ".tmp")
    temporary.write_bytes(text.encode("utf-8", errors="replace"))
    temporary.replace(path)


def _write_instrument(i: Instrument) -> dict[str, Any]:
    return {"id": i.id, "name": i.name, "abbreviation": i.abbreviation, "group": i.group.value, "color": i.color}


def _plain(number: float) -> float:
    """Whole numbers without decimals: 413 instead of 413.0."""
    return int(number) if number == int(number) else number

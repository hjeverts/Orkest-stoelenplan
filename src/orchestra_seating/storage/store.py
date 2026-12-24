# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The place where arrangements (by name) and custom instruments are kept."""

import os
import unicodedata
from pathlib import Path
from typing import Protocol

from ..core.arrangement import Arrangement
from ..core.instruments import Instrument
from . import ARRANGEMENTS_FOLDER, INSTRUMENTS_FILE, migration, seating_file

# On Linux and macOS only these cannot be in a file name; Windows allows fewer characters.
_INVALID_CHARACTERS = set("/\\\0")
if os.name == "nt":
    _INVALID_CHARACTERS |= set('<>:"|?*') | {chr(code) for code in range(32)}


class InvalidArrangementNameError(ValueError):
    """An arrangement name that cannot be used as a file name."""

    def __init__(self, name: str) -> None:
        super().__init__(f'Invalid name for an arrangement: "{name}".')
        self.name = name


class ArrangementStore(Protocol):
    """What the app needs from a store; besides local files this could be a server later."""

    def names(self) -> list[str]: ...

    def load(self, name: str) -> Arrangement | None: ...

    def save(self, arrangement: Arrangement) -> None: ...

    def custom_instruments(self) -> list[Instrument]:
        """The instruments users added themselves (not the standard instruments)."""
        ...

    def save_custom_instruments(self, instruments: list[Instrument]) -> None: ...


class JsonFileStore:
    """Stores every arrangement as ``arrangements/<name>.json`` and the custom instruments in
    ``instruments.json``, both in ``base_folder``.

    Data of an older version is converted by ``migrate``; files in an older format that end up in
    the folder anyway are converted while reading.
    """

    def __init__(self, base_folder: Path) -> None:
        self.base_folder = base_folder
        self._arrangements = base_folder / ARRANGEMENTS_FOLDER
        self._instruments = base_folder / INSTRUMENTS_FILE

    def migrate(self) -> migration.MigrationReport:
        """Converts data of version 1.2 and earlier in this folder."""
        return migration.migrate(self.base_folder)

    def names(self) -> list[str]:
        files = self._arrangements.glob("*.json")
        return sorted((file.stem for file in files if file.is_file()), key=_sort_key)

    def load(self, name: str) -> Arrangement | None:
        path = self._path_for(name)
        return seating_file.read_arrangement(seating_file.read_text(path)) if path.is_file() else None

    def save(self, arrangement: Arrangement) -> None:
        seating_file.write_text(self._path_for(arrangement.name), seating_file.write(arrangement))

    def custom_instruments(self) -> list[Instrument]:
        if not self._instruments.is_file():
            return []
        return seating_file.read_instruments(seating_file.read_text(self._instruments))

    def save_custom_instruments(self, instruments: list[Instrument]) -> None:
        seating_file.write_text(self._instruments, seating_file.write(instruments))

    def _path_for(self, name: str) -> Path:
        """The file for an arrangement; a name that could point outside the folder is refused."""
        name = name.strip()
        if not name or name.startswith(".") or not _INVALID_CHARACTERS.isdisjoint(name):
            raise InvalidArrangementNameError(name)
        return self._arrangements / f"{name}.json"


def _sort_key(name: str) -> tuple[str, str]:
    """Alphabetical, whatever the case, with accented letters next to the plain ones."""
    letters = unicodedata.normalize("NFKD", name)
    return "".join(c for c in letters if not unicodedata.combining(c)).casefold(), name

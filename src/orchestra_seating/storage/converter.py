# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Converts seating plan files of an older version to the current file format.

These are saved arrangements, exports and the custom instruments list; used by ``--convert``.
"""

import os
import shutil
from dataclasses import dataclass
from enum import Enum, auto
from pathlib import Path

from . import seating_file

BACKUP_EXTENSION = ".bak"
CONVERTED_SUFFIX = "-converted"


class ConversionStatus(Enum):
    #: Converted to the current format.
    CONVERTED = auto()
    #: Already in the current format; copied unchanged, or left alone when converting in place.
    ALREADY_CURRENT = auto()
    #: Could not be converted (see the message).
    FAILED = auto()


@dataclass(frozen=True)
class ConversionResult:
    status: ConversionStatus
    #: The file written, if any.
    output: Path | None = None
    message: str = ""


def plan(path: str | Path, in_place: bool = False, output_folder: Path | None = None) -> list[tuple[Path, Path]]:
    """The files to convert for one argument, each with the file to write.

    That is the file itself, or all ``*.json`` files in a folder and its subfolders. A file
    "plan.json" goes to "plan-converted.json" and a folder "data" to "data-converted/", unless
    ``in_place`` is set or everything goes into ``output_folder``. Raises FileNotFoundError.
    """
    path = Path(os.path.abspath(path))
    if path.is_file():
        if in_place:
            return [(path, path)]
        if output_folder:
            return [(path, output_folder / path.name)]
        return [(path, path.with_name(path.stem + CONVERTED_SUFFIX + path.suffix))]
    if not path.is_dir():
        raise FileNotFoundError(f"'{path}' does not exist.")

    if in_place:
        target = path
    elif output_folder:
        target = output_folder / path.name
    else:
        target = path.with_name(path.name + CONVERTED_SUFFIX)
    files = sorted(file for file in path.rglob("*.json") if file.is_file())
    return [(file, target / file.relative_to(path)) for file in files]


def convert(source: Path, output: Path) -> ConversionResult:
    """Converts one file; if ``output`` is the file itself, the original is kept as "<file>.bak"."""
    try:
        return _convert(source, output)
    except (seating_file.SeatingFileError, OSError) as ex:
        return ConversionResult(ConversionStatus.FAILED, message=str(ex))


def _convert(source: Path, output: Path) -> ConversionResult:
    contents = seating_file.read(seating_file.read_text(source))
    in_place = source == output
    if not contents.was_converted:
        if in_place:
            return ConversionResult(ConversionStatus.ALREADY_CURRENT)
        # Copied unchanged, so a converted folder is complete.
        output.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source, output)
        return ConversionResult(ConversionStatus.ALREADY_CURRENT, output)

    if in_place:
        shutil.copy2(source, source.with_name(source.name + BACKUP_EXTENSION))
    seating_file.write_text(output, seating_file.write(contents.data))
    return ConversionResult(ConversionStatus.CONVERTED, output)

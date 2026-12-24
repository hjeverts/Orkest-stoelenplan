# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Converts the data folder of version 1.2 and earlier to the current layout and format.

That data (``opstellingen/`` and ``instrumenten.json``, file format 1) is first copied to
``backup-1.2/``; only then is it converted and removed. If the conversion is interrupted, the
originals are still there and the next start tries again (with a fresh backup).
"""

import shutil
from dataclasses import dataclass, field
from itertools import count
from pathlib import Path

from . import ARRANGEMENTS_FOLDER, INSTRUMENTS_FILE, format_v1, seating_file

BACKUP_FOLDER = "backup-1.2"


@dataclass
class MigrationReport:
    #: Where the original files were copied to; None if there was nothing to convert.
    backup_folder: Path | None = None
    #: Number of arrangements converted.
    converted: int = 0
    #: Names of files that could not be read; they are only in the backup now.
    failed: list[str] = field(default_factory=list)

    @property
    def migrated(self) -> bool:
        return self.backup_folder is not None


def migrate(base_folder: Path) -> MigrationReport:
    old_arrangements = base_folder / format_v1.ARRANGEMENTS_FOLDER
    old_instruments = base_folder / format_v1.INSTRUMENTS_FILE
    if not old_arrangements.is_dir() and not old_instruments.is_file():
        return MigrationReport()

    # 1. Backup of everything, before anything changes.
    backup = _free_folder(base_folder / BACKUP_FOLDER)
    backup.mkdir(parents=True)
    if old_arrangements.is_dir():
        shutil.copytree(old_arrangements, backup / old_arrangements.name)
    if old_instruments.is_file():
        shutil.copy2(old_instruments, backup)
    report = MigrationReport(backup)

    # 2. Custom instruments, merged with any that are already in the new file.
    if old_instruments.is_file():
        new_instruments = base_folder / INSTRUMENTS_FILE
        try:
            instruments = seating_file.read_instruments(seating_file.read_text(old_instruments))
            if new_instruments.is_file():
                existing = seating_file.read_instruments(seating_file.read_text(new_instruments))
                known = {i.id for i in existing}
                instruments = existing + [i for i in instruments if i.id not in known]
            seating_file.write_text(new_instruments, seating_file.write(instruments))
        except seating_file.SeatingFileError:
            report.failed.append(old_instruments.name)

    # 3. Arrangements, keeping their file names (the name in the list comes from the file name).
    if old_arrangements.is_dir():
        for file in sorted(old_arrangements.glob("*.json")):
            if not file.is_file():
                continue
            try:
                arrangement = seating_file.read_arrangement(seating_file.read_text(file))
            except seating_file.SeatingFileError:
                report.failed.append(file.name)
                continue
            seating_file.write_text(
                base_folder / ARRANGEMENTS_FOLDER / file.name, seating_file.write(arrangement)
            )
            report.converted += 1

    # 4. Only now remove the originals; they are in the backup.
    if old_arrangements.is_dir():
        shutil.rmtree(old_arrangements)
    old_instruments.unlink(missing_ok=True)
    return report


def _free_folder(folder: Path) -> Path:
    """``folder`` itself if it does not exist yet, otherwise "folder-2", "folder-3", …"""
    if not folder.exists():
        return folder
    numbered = (folder.with_name(f"{folder.name}-{number}") for number in count(2))
    return next(candidate for candidate in numbered if not candidate.exists())

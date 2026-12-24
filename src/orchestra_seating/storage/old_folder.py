# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Takes over the data of version 1.x, when the app was called "Orkest stoelenplan"."""

import shutil
import tempfile
from pathlib import Path

FOLDER_NAME = "orchestra-seating-plan"
OLD_FOLDER_NAME = "Orkest.Stoelenplan"


def find_data_folder(location: Path) -> Path:
    """The data folder in ``location``; the first time, the data of version 1.x is copied to it.

    The old folder stays as it is, so version 1.x keeps working with its own data. If copying
    fails (e.g. a full disk), the old folder is used and the next start tries again: starting with
    an empty folder would look as if all arrangements were gone.
    """
    new, old = location / FOLDER_NAME, location / OLD_FOLDER_NAME
    if new.exists() or not old.is_dir():
        return new
    temporary = None
    try:
        # Under another name first, so a copy that was cut short is never taken for a whole one.
        temporary = Path(tempfile.mkdtemp(prefix=f".{FOLDER_NAME}-", dir=location))
        shutil.copytree(old, temporary, dirs_exist_ok=True)
        temporary.rename(new)
    except OSError:
        if temporary:
            shutil.rmtree(temporary, ignore_errors=True)
        # Perhaps the app was started twice, and the other one was first.
        return new if new.exists() else old
    return new

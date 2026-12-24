# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
import os
import shutil
from pathlib import Path

import pytest

from orchestra_seating import i18n
from orchestra_seating.app import set_up
from orchestra_seating.session import Session
from orchestra_seating.storage.store import JsonFileStore

# Build the windows without showing them on the screen. Set QT_QPA_PLATFORM to see them.
os.environ.setdefault("QT_QPA_PLATFORM", "offscreen")

FIXTURES = Path(__file__).parent / "fixtures"


@pytest.fixture
def fixtures() -> Path:
    """Files as written by every version of the file format."""
    return FIXTURES


@pytest.fixture
def old_data(tmp_path: Path) -> Path:
    """A fresh data folder of version 1.2, in file format 1."""
    folder = tmp_path / "data"
    shutil.copytree(FIXTURES / "format1", folder)
    return folder


@pytest.fixture(autouse=True)
def _english():
    """Every test starts in English and leaves no other language behind."""
    i18n.set_language("en")
    yield
    i18n.set_language("en")


@pytest.fixture
def store(tmp_path: Path) -> JsonFileStore:
    return JsonFileStore(tmp_path / "store")


@pytest.fixture
def session(qapp, store: JsonFileStore) -> Session:
    set_up(qapp)
    return Session(store)

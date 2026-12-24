# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The data of version 1.x, in the folder with the old name, is copied once."""

import shutil

import pytest

from orchestra_seating.storage.old_folder import FOLDER_NAME, OLD_FOLDER_NAME, find_data_folder


def contents(folder):
    return {p.relative_to(folder): p.read_bytes() for p in folder.rglob("*") if p.is_file()}


@pytest.fixture
def old(tmp_path, fixtures):
    folder = tmp_path / OLD_FOLDER_NAME
    shutil.copytree(fixtures / "format1", folder)
    (folder / "settings.json").write_text('{"language": "de"}')
    return folder


def test_without_old_data_the_new_folder_is_used(tmp_path):
    assert find_data_folder(tmp_path) == tmp_path / FOLDER_NAME
    assert list(tmp_path.iterdir()) == []


def test_old_data_is_copied_once_and_stays_where_it_was(tmp_path, old):
    before = contents(old)
    new = find_data_folder(tmp_path)
    assert new == tmp_path / FOLDER_NAME
    assert contents(new) == contents(old) == before
    assert {p.name for p in tmp_path.iterdir()} == {FOLDER_NAME, OLD_FOLDER_NAME}

    (new / "settings.json").write_text('{"language": "nl"}')
    assert find_data_folder(tmp_path) == new
    assert (new / "settings.json").read_text() == '{"language": "nl"}'


def test_when_copying_fails_the_old_folder_is_used(tmp_path, old, monkeypatch):
    def full_disk(source, target, **kwargs):
        (target / "settings.json").write_text("{")
        raise OSError("No space left on device")

    before = contents(old)
    with monkeypatch.context() as patch:
        patch.setattr(shutil, "copytree", full_disk)
        assert find_data_folder(tmp_path) == old
    assert list(tmp_path.iterdir()) == [old], "no half copy is left behind"
    assert contents(old) == before
    assert find_data_folder(tmp_path) == tmp_path / FOLDER_NAME

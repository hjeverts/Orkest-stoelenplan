# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
import pytest

from orchestra_seating.settings import Settings


def test_saves_and_loads(tmp_path):
    path = tmp_path / "new" / "settings.json"
    assert Settings.load(path) == Settings(language=None)
    Settings("de").save(path)
    assert Settings.load(path) == Settings("de")


@pytest.mark.parametrize("content", ["", "{", "[]", "{}", '{"language": 5}', '{"language": null}'])
def test_unreadable_settings_give_the_defaults(tmp_path, content):
    path = tmp_path / "settings.json"
    path.write_text(content)
    assert Settings.load(path) == Settings()


def test_failing_to_save_is_ignored(tmp_path):
    (tmp_path / "file").write_text("")
    Settings("de").save(tmp_path / "file" / "settings.json")

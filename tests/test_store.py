# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
import pytest

from orchestra_seating.core.arrangement import Arrangement
from orchestra_seating.core.instruments import Instrument, InstrumentGroup
from orchestra_seating.storage.migration import migrate
from orchestra_seating.storage.store import InvalidArrangementNameError, JsonFileStore


def test_saves_and_loads(tmp_path):
    store = JsonFileStore(tmp_path / "new")
    assert (store.names(), store.load("Concert"), store.custom_instruments()) == ([], None, [])

    arrangement = Arrangement(name=" Concert ")
    store.save(arrangement)
    store.save_custom_instruments([Instrument("custom-1", "Kazoo")])

    assert store.names() == ["Concert"]
    assert store.load("Concert") == arrangement
    assert store.custom_instruments() == [Instrument("custom-1", "Kazoo")]
    assert sorted(p.name for p in tmp_path.rglob("*") if p.is_file()) == ["Concert.json", "instruments.json"]


def test_names_are_sorted_as_people_expect(tmp_path):
    store = JsonFileStore(tmp_path)
    for name in ["Zomer", "eind", "Étude", "Advent", "etude 2"]:
        store.save(Arrangement(name=name))
    assert store.names() == ["Advent", "eind", "Étude", "etude 2", "Zomer"]


@pytest.mark.parametrize("name", ["", "  ", "../buiten", "a/b", "a\\b", ".hidden", "nul\0"])
def test_invalid_names_are_refused(tmp_path, name):
    store = JsonFileStore(tmp_path)
    with pytest.raises(InvalidArrangementNameError) as error:
        store.save(Arrangement(name=name))
    assert error.value.name == name.strip()
    with pytest.raises(InvalidArrangementNameError):
        store.load(name)
    assert list(tmp_path.iterdir()) == []


# --- Data of version 1.2 and earlier ---


def test_converts_a_format1_data_folder_after_making_a_backup(old_data):
    originals = {p.relative_to(old_data): p.read_bytes() for p in old_data.rglob("*.json")}
    store = JsonFileStore(old_data)

    report = store.migrate()

    assert (report.migrated, report.converted, report.failed) == (True, 2, [])
    assert report.backup_folder == old_data / "backup-1.2"
    # The backup holds the untouched originals; the old layout is gone.
    backup = report.backup_folder
    assert {p.relative_to(backup): p.read_bytes() for p in backup.rglob("*.json")} == originals
    assert sorted(p.name for p in old_data.iterdir()) == ["arrangements", "backup-1.2", "instruments.json"]

    # The store finds everything in the new layout.
    assert store.names() == ["Alle instrumenten", "Harmonie Zoë"]
    assert len(store.load("Harmonie Zoë").musicians) == 3
    assert '"formatVersion": 2' in (old_data / "arrangements/Harmonie Zoë.json").read_text("utf-8")
    assert [i.id for i in store.custom_instruments()] == ["custom-0a1b2c3d4e5f", "custom-ffeeddccbbaa"]


def test_second_start_does_nothing(old_data):
    migrate(old_data)
    assert not migrate(old_data).migrated
    assert not (old_data / "backup-1.2-2").exists()


def test_empty_or_new_folder_needs_nothing(tmp_path):
    assert not migrate(tmp_path).migrated
    assert not migrate(tmp_path / "does-not-exist").migrated


def test_unreadable_files_are_reported_and_kept_in_the_backup(old_data):
    (old_data / "opstellingen/Kapot.json").write_text("{ dit is geen json")
    (old_data / "instrumenten.json").write_text("{}")

    report = migrate(old_data)

    assert (report.converted, report.failed) == (2, ["instrumenten.json", "Kapot.json"])
    assert (old_data / "backup-1.2/opstellingen/Kapot.json").exists()
    assert (old_data / "backup-1.2/instrumenten.json").exists()
    assert not (old_data / "arrangements/Kapot.json").exists()


def test_originals_stay_when_converting_is_interrupted(old_data, monkeypatch):
    def disk_full(*_):
        raise OSError("disk full")

    before = sorted(p.name for p in (old_data / "opstellingen").iterdir())
    with monkeypatch.context() as patch:
        patch.setattr("orchestra_seating.storage.seating_file.write_text", disk_full)
        with pytest.raises(OSError, match="disk full"):
            migrate(old_data)

    assert sorted(p.name for p in (old_data / "opstellingen").iterdir()) == before
    report = migrate(old_data)
    assert (report.converted, report.backup_folder.name) == (2, "backup-1.2-2")


def test_existing_backup_is_never_overwritten(old_data):
    (old_data / "backup-1.2").mkdir()
    (old_data / "backup-1.2/keep.txt").write_text("earlier backup")

    assert migrate(old_data).backup_folder == old_data / "backup-1.2-2"
    assert (old_data / "backup-1.2/keep.txt").read_text() == "earlier backup"


def test_merges_old_custom_instruments_with_new_ones(old_data):
    store = JsonFileStore(old_data)
    store.save_custom_instruments([Instrument("custom-new", "Blokfluit", group=InstrumentGroup.WOODWINDS)])
    store.migrate()
    assert [i.id for i in store.custom_instruments()] == ["custom-new", "custom-0a1b2c3d4e5f", "custom-ffeeddccbbaa"]


def test_reads_a_format1_file_that_ends_up_in_the_new_folder(old_data):
    (old_data / "arrangements").mkdir()
    (old_data / "opstellingen/Harmonie Zoë.json").rename(old_data / "arrangements/Oud.json")
    assert JsonFileStore(old_data).load("Oud").musicians[0].instrument_id == "clarinet"

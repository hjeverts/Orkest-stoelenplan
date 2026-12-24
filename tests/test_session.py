# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""What the app does with musicians and chairs, without a window."""

import json

import pytest

from orchestra_seating import i18n
from orchestra_seating.core.arrangement import Arrangement, Chair, Musician
from orchestra_seating.core.instruments import Instrument, InstrumentGroup
from orchestra_seating.core.standard_arrangements import OrchestraType
from orchestra_seating.session import MAX_UNDO, Session
from orchestra_seating.storage import seating_file
from orchestra_seating.storage.store import JsonFileStore


def add(session, name, instrument):
    session.add_musician(name, instrument)
    return next(m.id for m in session.musicians if m.name == name.strip())


def chairs_for(session, instrument):
    return [c for c in session.chairs if c.instrument_id == instrument]


def state(session):
    return seating_file.write(session._current())


def test_starts_with_a_symphony_orchestra(session):
    assert (session.name, len(session.chairs), session.musicians) == ("New arrangement", 68, [])
    assert session.summary() == "0 of 0 musicians seated · 0 of 68 chairs occupied"
    assert not session.can_undo


def test_musicians_are_sorted_by_instrument_and_name(session):
    for name, instrument in [("Zoë", "violin"), ("bram", "cello"), ("Émile", "violin"), ("anna", "violin")]:
        add(session, name, instrument)
    session.add_musician("   ", "violin")
    assert [m.name for m in session.musicians] == ["anna", "Émile", "Zoë", "bram"]


def test_editing_a_musician_keeps_the_chair_and_can_be_undone(session):
    jan, chair = add(session, "Jan Jansen", "trumpet"), chairs_for(session, "trumpet")[0]
    session.seat(jan, chair.id)

    session.edit_musician(jan, "  Jan de Vries ", "trumpet")
    assert session.musician(jan).name == "Jan de Vries"
    assert session.chair(chair.id).musician_id == jan
    assert session.message == "“Jan Jansen” is now called “Jan de Vries”."

    session.edit_musician(jan, "Jan de Vries", "trombone")
    assert session.message.startswith("Note: Jan de Vries (Trombone) is on a chair for Trumpet")

    session.undo()
    assert session.musician(jan).instrument_id == "trumpet"
    session.undo()
    assert session.musician(jan).name == "Jan Jansen"
    assert session.chair(chair.id).musician_id == jan


def test_editing_without_a_change_or_with_an_empty_name_does_nothing(session):
    anna = add(session, "Anna", "flute")
    tooltip = session.undo_tooltip()
    session.edit_musician(anna, "Anna", "flute")
    session.edit_musician(anna, "   ", "oboe")
    assert (session.musician(anna).name, session.musician(anna).instrument_id) == ("Anna", "flute")
    assert session.undo_tooltip() == tooltip


def test_seating_moves_a_musician_and_frees_the_chair_of_someone_else(session):
    anna, bram = add(session, "Anna", "violin"), add(session, "Bram", "cello")
    first, second = chairs_for(session, "violin")[:2]
    session.seat(anna, first.id)
    session.seat(anna, second.id)
    assert (first.musician_id, second.musician_id) == (None, anna)

    session.seat(bram, second.id)
    assert second.musician_id == bram
    assert session.seated_ids() == {bram}
    assert session.message == "Note: Bram (Cello) is now on a chair for Violin."


def test_seating_automatically_uses_a_free_chair_of_the_own_instrument(session):
    session.standard_arrangement(OrchestraType.BIG_BAND)
    for number in range(1, 6):
        add(session, f"Trumpeter {number}", "trumpet")
    harpist = add(session, "Harpist", "harp")

    session.seat_automatically()

    # The first in the list gets the highest part.
    seats = {c.part: session.musician(c.musician_id).name for c in chairs_for(session, "trumpet")}
    assert seats == {"1": "Trumpeter 1", "2": "Trumpeter 2", "3": "Trumpeter 3", "4": "Trumpeter 4"}
    assert harpist not in session.seated_ids()
    assert session.message == "No free chair for their own instrument for: Trumpeter 5, Harpist."
    session.undo()
    assert session.seated_ids() == set()

    # Nobody gets a chair: nothing to undo.
    session = Session(session._store)
    session.seat_automatically()
    assert (session.can_undo, session.message) == (False, "Everyone has been seated.")


def test_repiano_comes_between_first_and_second(session):
    session.chairs = [Chair(instrument_id="cornet", part=p) for p in ("?", "3", "2", "Rep", "1", "Solo")]
    for number in range(6):
        add(session, f"Cornet {number}", "cornet")
    session.seat_automatically()
    order = sorted(session.chairs, key=lambda c: session.musician(c.musician_id).name)
    assert [c.part for c in order] == ["Solo", "1", "Rep", "2", "3", "?"]


def test_new_chair_joins_its_section_and_undo_puts_everything_back(session):
    session.standard_arrangement(OrchestraType.BIG_BAND)
    rosa, trumpet = add(session, "Rosa", "trumpet"), chairs_for(session, "trumpet")[0].id
    session.seat(rosa, trumpet)
    row = chairs_for(session, "alto-saxophone")[0].y
    before = {c.id: (c.x, c.y) for c in session.chairs}

    session.add_chair("alto-saxophone", "")

    assert len(session.chairs) == len(before) + 1
    assert session.chairs[-1].y == row
    assert all(c.y == row for c in session.chairs if c.id in before and before[c.id] != (c.x, c.y))
    assert session.chair(trumpet).musician_id == rosa
    assert session.message.startswith("Chair for Alto saxophone added next to the other chairs for Alto saxophone")

    session.undo()
    assert {c.id: (c.x, c.y) for c in session.chairs} == before


def test_message_tells_which_chairs_a_new_one_joined(session):
    session.add_chair("violin", " 2 ")
    assert "Violin (2) added next to the other chairs for Violin (2)" in session.message
    session.add_chair("alto-clarinet", "")
    assert "Alto clarinet added next to the woodwinds" in session.message
    session.add_chair("vocals", "")
    assert session.message == "Chair for Vocals added; drag it to the right place."


def test_moving_emptying_and_removing_a_chair(session):
    anna, chair = add(session, "Anna", "violin"), chairs_for(session, "violin")[0].id
    session.seat(anna, chair)
    start = state(session)

    x, y = session.chair(chair).x, session.chair(chair).y
    actions = len(session._history)
    session.move_chair(chair, x, y)
    assert len(session._history) == actions, "a click is not an action"

    session.move_chair(chair, x + 5, y - 5)
    session.clear_chair(chair)
    assert session.undo_tooltip() == "Undo: empty chair (Anna) (Ctrl+Z)"
    session.remove_chair(chair)
    assert len(session.chairs) == 67
    for _ in range(3):
        session.undo()
    assert state(session) == start


def test_removing_a_musician_empties_the_chair(session):
    anna, chair = add(session, "Anna", "violin"), chairs_for(session, "violin")[0]
    session.seat(anna, chair.id)
    session.remove_musician(anna)
    assert (session.musicians, chair.musician_id) == ([], None)
    session.undo()
    assert session.seated_ids() == {anna}


def test_only_the_last_actions_can_be_undone(session):
    for number in range(MAX_UNDO + 3):
        add(session, f"Musician {number:02}", "violin")
    while session.can_undo:
        session.undo()
    assert len(session.musicians) == 3
    assert session.undo_tooltip() == "There is nothing to undo"


def test_member_list_is_sorted_by_instrument_part_and_name(session):
    session.chairs = [Chair(instrument_id="violin", part=p) for p in ("10", "2")]
    for name, instrument in [("Zoë", "violin"), ("Bram", "cello"), ("Anna", "violin"), ("Carla", "violin")]:
        add(session, name, instrument)
    ids = {m.name: m.id for m in session.musicians}
    session.seat(ids["Anna"], session.chairs[0].id)
    session.seat(ids["Zoë"], session.chairs[1].id)
    assert [tuple(e) for e in session.member_list()] == [
        ("Carla", "Violin", ""),
        ("Zoë", "Violin", "2"),
        ("Anna", "Violin", "10"),
        ("Bram", "Cello", ""),
    ]


# --- Saving, opening, exporting and importing ---


def test_saved_arrangement_opens_again(session, store, qapp):
    session.name = " Spring concert "
    anna = add(session, "Anna", "cello")
    session.seat(anna, chairs_for(session, "cello")[0].id)
    session.save()
    assert (session.saved, session.selected_saved) == (["Spring concert"], "Spring concert")

    other = Session(store)
    other.load(store.migrate)
    other.open("Spring concert")
    assert state(other) == state(session)
    assert other.message == "Arrangement “Spring concert” opened."
    other.undo()
    assert (other.name, other.musicians) == ("New arrangement", [])


def test_problems_with_saving_and_opening_are_explained(session, store, tmp_path):
    session.name = "a/b"
    session.save()
    assert session.message == "Saving failed: “a/b” cannot be used as the name of an arrangement."
    session.open("gone")
    assert session.message == "Arrangement “gone” does not exist (any more)."
    session.name = "ok"
    session.save()
    (store.base_folder / "arrangements/ok.json").write_text('{"formatVersion": 9}')
    session.open("ok")
    assert "newer version" in session.message
    assert not session.can_undo

    (tmp_path / "file").write_text("")
    blocked = Session(JsonFileStore(tmp_path / "file"))
    blocked.save()
    assert blocked.message.startswith("Saving failed: ")


def test_exported_file_has_no_translated_names_and_imports_in_another_language(session, tmp_path):
    i18n.set_language("de")
    session.name = "Herbstkonzert"
    session.catalog.add(Instrument("custom-bagpipe", "Dudelsack", "Dds"))
    session.catalog.add(Instrument("custom-unused", "Kazoo", "Kz"))
    add(session, "Lena", "violin")
    add(session, "Ewan", "custom-bagpipe")
    file = tmp_path / "Herbstkonzert.json"
    session.export(file)
    text = file.read_text("utf-8")
    assert '"violin"' in text and "Violine" not in text
    assert "Dudelsack" in text and "Kazoo" not in text

    i18n.set_language("nl")
    store = JsonFileStore(tmp_path / "other")
    other = Session(store)
    other.import_arrangement(other.read_import(file))
    names = {e.name: e.instrument for e in other.member_list()}
    assert names == {"Lena": "Viool", "Ewan": "Dudelsack"}
    assert [i.id for i in store.custom_instruments()] == ["custom-bagpipe"]
    assert other.saved == ["Herbstkonzert"]


@pytest.mark.parametrize(
    ("content", "message"),
    [
        ('{"hello": 1}', "“notes.json” is not a valid seating plan file."),
        ('{"formatVersion": 2, "name": "x"}', "“notes.json” does not contain an arrangement."),
        ('{"formatVersion": 2, "instruments": []}', "“notes.json” does not contain an arrangement."),
        ('{"formatVersion": 3}', "“notes.json” was made with a newer version of Orchestra Seating Plan;"),
    ],
)
def test_importing_something_else_says_so(session, tmp_path, content, message):
    (tmp_path / "notes.json").write_text(content)
    assert session.read_import(tmp_path / "notes.json") is None
    assert session.message.startswith(message)
    assert session.read_import(tmp_path / "missing.json") is None
    assert session.message.startswith("Importing failed: ")


def test_import_without_a_name_uses_the_file_name(session, tmp_path):
    file = tmp_path / "Kerst.json"
    file.write_text(json.dumps({"formatVersion": 2, "chairs": [{"instrumentId": "violin"}]}))
    assert session.read_import(file).name == "Kerst"


def test_free_name(session):
    session.saved = ["Kerst", "kerst (2)"]
    assert session.name_exists(" KERST ")
    assert session.free_name("Kerst") == "Kerst (3)"


def test_odd_ids_in_a_file_do_no_harm(session, store):
    """Two chairs with the same id, and a chair for a musician who is not there."""
    double, other = Chair(instrument_id="violin"), Musician(name="Anna", instrument_id="violin")
    chairs = [double, Chair(id=double.id, instrument_id="viola", musician_id=double.id, part=" 1 ")]
    store.save(Arrangement("Odd", [other, Musician(id=other.id, name="Bram", instrument_id="theremin")], chairs))
    session.open("Odd")
    assert len({c.id for c in session.chairs}) == len({m.id for m in session.musicians}) == 2
    assert (session.chairs[1].musician_id, session.chairs[1].part) == (None, "1")
    assert session.catalog.name("theremin") == "Unknown (theremin)"


def test_loading_reports_a_migration_and_problems(qapp, old_data):
    store = JsonFileStore(old_data)
    session = Session(store)
    session.load(store.migrate)
    assert session.saved == ["Alle instrumenten", "Harmonie Zoë"]
    assert session.message.startswith("Your saved data has been converted")
    assert session.catalog.name("custom-0a1b2c3d4e5f") == "Ukelele"

    (old_data / "instruments.json").write_text("{")
    session = Session(store)
    session.load(store.migrate)
    assert session.message == "Could not load the saved data: the file is not a valid seating plan."


# --- Languages ---


def test_language_switch_keeps_an_own_name_and_translates_the_rest(session):
    anna = add(session, "Anna", "clarinet")
    session.catalog.add(Instrument("custom-1", "Doedelzak", "Dz"))
    i18n.set_language("nl")
    session.language_changed()
    assert session.name == "Nieuwe opstelling"
    assert session.undo_tooltip() == "Maak ongedaan: Anna toevoegen (Ctrl+Z)"
    assert session.catalog.name(session.musician(anna).instrument_id) == "Klarinet"
    assert (session.catalog.name("custom-1"), session.catalog.abbreviation("custom-1")) == ("Doedelzak", "Dz")

    session.name = "Voorjaarsconcert"
    i18n.set_language("de")
    session.language_changed()
    assert session.name == "Voorjaarsconcert"
    assert session.message == "Die Sprache ist jetzt Deutsch."
    session.undo()
    assert session.message == "Rückgängig gemacht: Anna hinzufügen."


def test_custom_instruments_come_at_the_end_of_their_group(session):
    catalog = session.catalog
    catalog.add(Instrument("custom-1", "Baroque violin", group=InstrumentGroup.STRINGS))
    catalog.add(Instrument("custom-1", "Twice"))
    ids = [i.id for i in catalog.all]
    assert ids[ids.index("double-bass") + 1] == "custom-1"
    assert catalog.name("custom-1") == "Baroque violin"
    catalog.remove("violin")
    catalog.remove("custom-1")
    assert catalog.custom == [] and catalog.exists("violin")

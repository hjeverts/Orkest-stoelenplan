# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
import json

import pytest

from orchestra_seating.core.arrangement import Arrangement, Chair
from orchestra_seating.core.instruments import STANDARD_INSTRUMENTS, InstrumentGroup
from orchestra_seating.storage import seating_file
from orchestra_seating.storage.seating_file import FileKind, NewerFormatError, SeatingFileError

HARMONIE = "format1/opstellingen/Harmonie Zoë.json"


def text(path):
    return path.read_bytes().decode("utf-8")


def test_reads_a_format1_arrangement(fixtures):
    contents = seating_file.read(text(fixtures / HARMONIE))

    assert (contents.kind, contents.version, contents.was_converted) == (FileKind.ARRANGEMENT, 1, True)
    arrangement = contents.data
    assert arrangement.name == "Harmonie Zoë"
    assert [(m.name, m.instrument_id) for m in arrangement.musicians] == [
        ("Anna de Vries", "clarinet"),
        ("Zoë Bakker", "trumpet"),
        ("Piet Jansen", "custom-0a1b2c3d4e5f"),
    ]

    # Seated musicians stay on their chair, with the instrument id converted.
    [chair] = [c for c in arrangement.chairs if c.musician_id == arrangement.musicians[0].id]
    assert (chair.instrument_id, chair.part) == ("clarinet", "1")
    assert sum(c.musician_id is not None for c in arrangement.chairs) == 3

    [ukelele] = arrangement.custom_instruments
    assert (ukelele.id, ukelele.name, ukelele.abbreviation) == ("custom-0a1b2c3d4e5f", "Ukelele", "Uke")
    assert (ukelele.group, ukelele.color) == (InstrumentGroup.RHYTHM_SECTION, "#E0D4F7")


def test_converts_every_standard_instrument_id_of_format1(fixtures):
    arrangement = seating_file.read_arrangement(text(fixtures / "format1/opstellingen/Alle instrumenten.json"))
    assert [c.instrument_id for c in arrangement.chairs] == [i.id for i in STANDARD_INSTRUMENTS]


def test_reads_a_format1_instrument_list(fixtures):
    contents = seating_file.read(text(fixtures / "format1/instrumenten.json"))
    assert (contents.kind, contents.version) == (FileKind.INSTRUMENTS, 1)
    assert [(i.id, i.group) for i in contents.data] == [
        ("custom-0a1b2c3d4e5f", InstrumentGroup.RHYTHM_SECTION),
        ("custom-ffeeddccbbaa", InstrumentGroup.WOODWINDS),
    ]


# Files of every format version ever written must stay readable. fixtures/format<n>/ holds files
# as version n wrote them; when the format changes, add a folder for the new version (and keep
# the old ones).


@pytest.mark.parametrize("version", range(1, seating_file.CURRENT_VERSION + 1))
def test_every_fixture_file_reads_with_its_own_version(fixtures, version):
    files = list((fixtures / f"format{version}").rglob("*.json"))
    assert files, f"Add files written in format {version}."
    for file in files:
        assert seating_file.read(text(file)).version == version


@pytest.mark.parametrize(
    ("old", "new"),
    [
        (HARMONIE, "format2/arrangements/Harmonie Zoë.json"),
        ("format1/opstellingen/Alle instrumenten.json", "format2/arrangements/Alle instrumenten.json"),
        ("format1/instrumenten.json", "format2/instruments.json"),
    ],
)
def test_format1_converts_to_exactly_the_format2_files(fixtures, old, new):
    assert seating_file.write(seating_file.read(text(fixtures / old)).data) == text(fixtures / new)


def test_files_of_the_current_version_are_written_unchanged(fixtures):
    """The format 2 files were written by the .NET app; this app writes them byte for byte the same."""
    for file in (fixtures / "format2").rglob("*.json"):
        assert seating_file.write(seating_file.read(text(file)).data) == text(file)


def test_positions_keep_their_decimals():
    written = seating_file.write(Arrangement(chairs=[Chair(x=413.0, y=607.25)]))
    assert '"x": 413,' in written
    assert '"y": 607.25,' in written
    [chair] = seating_file.read_arrangement(written).chairs
    assert (chair.x, chair.y) == (413.0, 607.25)


def test_empty_fields_get_their_default():
    """The .NET app kept a null here, and could then stop working on it."""
    content = '{ "formatVersion": 2, "name": null, "chairs": null }'
    assert seating_file.read_arrangement(content) == Arrangement()


def test_newer_format_is_refused_as_too_new():
    with pytest.raises(NewerFormatError):
        seating_file.read('{ "formatVersion": 3, "name": "x" }')


@pytest.mark.parametrize(
    "content",
    [
        "",
        "not json",
        "42",
        "null",
        "[" * 100_000,
        '{ "something": "else" }',
        '{ "formatVersion": "two" }',
        '{ "formatVersion": true }',
        '{ "naam": 5 }',
        '{ "musici": {} }',
        '{ "stoelen": [1] }',
        "[1]",
        '{ "formatVersion": 2, "chairs": [ { "x": "far" } ] }',
        '{ "formatVersion": 2, "chairs": [ { "x": NaN } ] }',
        '{ "formatVersion": 2, "chairs": [ { "x": 1e999 } ] }',
        '{ "formatVersion": 2, "chairs": [ { "id": "no-id" } ] }',
        '{ "formatVersion": 2, "chairs": [ { "id": "" } ] }',
        '{ "formatVersion": 2, "instruments": [ { "group": "kazoos" } ] }',
    ],
)
def test_other_content_is_invalid(content):
    with pytest.raises(SeatingFileError) as error:
        seating_file.read(content)
    assert not isinstance(error.value, NewerFormatError)


def test_arrangement_and_instrument_list_are_not_mixed_up(fixtures):
    with pytest.raises(SeatingFileError):
        seating_file.read_arrangement(text(fixtures / "format2/instruments.json"))
    with pytest.raises(SeatingFileError):
        seating_file.read_instruments(text(fixtures / HARMONIE))


def test_unknown_group_and_unknown_instrument_survive_format1():
    old = {
        "naam": "Test",
        "stoelen": [{"instrumentId": "theremin", "x": 1, "y": 2}],
        "eigenInstrumenten": [{"id": "eigen-abc", "naam": "X", "groep": "Onbekend"}],
    }
    arrangement = seating_file.read_arrangement(json.dumps(old))
    assert arrangement.chairs[0].instrument_id == "theremin"
    [custom] = arrangement.custom_instruments
    assert (custom.id, custom.group) == ("custom-abc", InstrumentGroup.OTHER)

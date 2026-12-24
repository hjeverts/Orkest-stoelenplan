# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""This app gives the same results as version 1.3, the .NET app.

The files in fixtures/reference/ were made with the .NET app (ReferenceTests.cs) and stay as they
are when that app is gone: they show what users of version 1.3 are used to.
"""

import json
from pathlib import Path

import pytest

from orchestra_seating.core import standard_arrangements
from orchestra_seating.core.alignment import align
from orchestra_seating.core.placement import find_place
from orchestra_seating.core.standard_arrangements import OrchestraType
from orchestra_seating.storage import seating_file


def cases(file, name="name"):
    path = Path(__file__).parent / "fixtures/reference" / file
    return pytest.mark.parametrize(
        "case", [pytest.param(case, id=case[name]) for case in json.loads(path.read_text("utf-8"))]
    )


def points(items):
    return [tuple(item) for item in items]


@cases("standard-arrangements.json", name="orchestra")
def test_standard_arrangements(case):
    chairs = standard_arrangements.create(OrchestraType(case["orchestra"]))
    assert [[c.instrument_id, c.part, c.x, c.y] for c in chairs] == case["chairs"]


@cases("layout.json")
def test_aligning(case):
    assert align(points(case["chairs"])) == points(case["aligned"])


@cases("layout.json")
def test_placing_a_new_chair(case):
    place = find_place(points(case["chairs"]), case["neighbours"])
    assert place.new_chair == tuple(case["newChair"])
    assert place.chairs == points(case["chairsAfterPlacing"])
    assert place.shifted_count == case["shiftedCount"]


@cases("conversion.json")
def test_reading_and_converting_files(case):
    try:
        result = json.loads(seating_file.write(seating_file.read(case["file"]).data))
    except seating_file.NewerFormatError:
        assert case.get("error") == "TooNew"
    except seating_file.SeatingFileError:
        assert case.get("error") == "Invalid"
    else:
        assert result == case.get("written")

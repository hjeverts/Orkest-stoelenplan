# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The standard arrangements, aligning chairs and placing a new chair: chairs never overlap."""

from itertools import combinations

import pytest

from orchestra_seating.core import standard_arrangements
from orchestra_seating.core.alignment import align
from orchestra_seating.core.geometry import CHAIR_DIAMETER, STAGE_HEIGHT, STAGE_WIDTH, distance
from orchestra_seating.core.instruments import STANDARD_INSTRUMENTS, is_standard
from orchestra_seating.core.placement import find_place
from orchestra_seating.core.standard_arrangements import OrchestraType

every_orchestra = pytest.mark.parametrize("orchestra", OrchestraType, ids=lambda o: o.value)


def assert_valid(chairs, minimum=CHAIR_DIAMETER - 0.5):
    """On the stage and without overlap."""
    edge = CHAIR_DIAMETER / 2
    for x, y in chairs:
        assert edge <= x <= STAGE_WIDTH - edge and edge <= y <= STAGE_HEIGHT - edge, f"({x}, {y}) is off the stage"
    for a, b in combinations(chairs, 2):
        assert distance(a, b) >= minimum, f"{a} and {b} overlap"


def positions(chairs):
    return [(c.x, c.y) for c in chairs]


def test_instrument_ids_are_unique():
    assert len({i.id for i in STANDARD_INSTRUMENTS}) == len(STANDARD_INSTRUMENTS) == 40


@every_orchestra
def test_standard_arrangement_is_valid(orchestra):
    chairs = standard_arrangements.create(orchestra)
    assert chairs
    assert len({c.id for c in chairs}) == len(chairs)
    assert all(is_standard(c.instrument_id) for c in chairs)
    assert_valid(positions(chairs))


@every_orchestra
def test_aligning_keeps_chairs_apart_and_is_stable(orchestra):
    chairs = positions(standard_arrangements.create(orchestra))
    aligned = align(chairs)
    assert len(aligned) == len(chairs)
    assert_valid(aligned)
    # Aligning again changes nothing worth seeing (rounding to whole pixels aside).
    for (x, y), (x2, y2) in zip(aligned, align(aligned), strict=True):
        assert abs(x - x2) <= 1.5 and abs(y - y2) <= 1.5


@every_orchestra
def test_new_chair_next_to_its_section_fits(orchestra):
    chairs = standard_arrangements.create(orchestra)
    for instrument in {c.instrument_id for c in chairs}:
        neighbours = [i for i, c in enumerate(chairs) if c.instrument_id == instrument]
        place = find_place(positions(chairs), neighbours)
        assert len(place.chairs) == len(chairs)
        assert_valid([*place.chairs, place.new_chair])


def test_nothing_to_align():
    assert align([]) == []
    assert align([(100.4, 200.6)]) == [(100.0, 201.0)]


def test_chairs_on_top_of_each_other_are_separated():
    assert_valid(align([(300.0, 300.0)] * 3))


def test_chairs_exactly_on_the_conductor_do_not_crash():
    assert len(align([(600.0, 640.0)] * 2)) == 2


def test_first_chair_goes_to_the_middle():
    assert find_place([], []).new_chair == (600.0, 350.0)


def test_place_next_to_a_chair_on_the_conductor():
    place = find_place([(600.0, 640.0)], [0])
    assert_valid([*place.chairs, place.new_chair])


def test_full_stage_still_gives_a_place():
    full = [(float(x), float(y)) for x in range(30, 1200, 60) for y in range(30, 700, 60)]
    assert find_place(full, [0]).new_chair == full[0]

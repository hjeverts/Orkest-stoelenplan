# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Tidies up the spacing between chairs without rearranging the setup.

Chairs that stand close together on (roughly) the same arc around the conductor form a row; that
row is put on a single arc with equal spacing, keeping the outer chairs and the order as they
were. Straight rows (e.g. a big band) are handled the same way, but horizontally. Loose chairs
stay where they are, unless they overlap another chair.
"""

import math
from collections.abc import Callable, Sequence
from statistics import median
from typing import NamedTuple

from .geometry import (
    CHAIR_DIAMETER,
    STAGE_HEIGHT,
    STAGE_WIDTH,
    Point,
    angle,
    clamp,
    distance,
    on_arc,
    radius,
    rounded,
)

#: Chairs closer together than this belong to the same row.
_NEIGHBOUR_DISTANCE = CHAIR_DIAMETER * 1.9

#: How far chairs in one row may deviate from the arc (or straight line).
_ROW_TOLERANCE = 25

#: Smallest distance between two chairs in a row, centre to centre.
_MIN_SPACING = CHAIR_DIAMETER + 6

#: Loose chairs are pushed until they are at least this far from every other chair.
_LOOSE_DISTANCE = CHAIR_DIAMETER + 2


class Row(NamedTuple):
    #: Indexes of the chairs in the row, in ascending order.
    chairs: list[int]
    straight: bool


def align(chairs: Sequence[Point]) -> list[Point]:
    """Returns the new position for each chair (in the same order)."""
    positions = list(chairs)
    in_row: set[int] = set()
    for row in find_rows(chairs):
        if row.straight:
            _align_straight(chairs, positions, row.chairs)
        else:
            _align_arc(chairs, positions, row.chairs)
        in_row.update(row.chairs)

    _push_loose_chairs(positions, in_row)
    return [rounded(p) for p in positions]


def find_rows(chairs: Sequence[Point]) -> list[Row]:
    """Finds arcs (same distance to the conductor) and straight rows (same height).

    At the sides of an arc layout, chairs from different arcs are also at the same height; so per
    chair the largest row wins, and with equal size the arc.
    """
    arcs = _find_connected(chairs, lambda a, b: abs(radius(a) - radius(b)) < _ROW_TOLERANCE)
    lines = _find_connected(chairs, lambda a, b: abs(a[1] - b[1]) < _ROW_TOLERANCE)
    candidates = [Row(chairs, False) for chairs in arcs] + [Row(chairs, True) for chairs in lines]
    candidates.sort(key=lambda row: (-len(row.chairs), row.straight))

    taken: set[int] = set()
    chosen = []
    for row in candidates:
        if taken.isdisjoint(row.chairs):
            chosen.append(row)
            taken.update(row.chairs)
    return chosen


def _find_connected(chairs: Sequence[Point], in_line: Callable[[Point, Point], bool]) -> list[list[int]]:
    """Groups of two or more chairs linked through neighbours (close together and in line)."""
    parent = list(range(len(chairs)))

    def root(i: int) -> int:
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i

    for i, a in enumerate(chairs):
        for j in range(i + 1, len(chairs)):
            b = chairs[j]
            if distance(a, b) < _NEIGHBOUR_DISTANCE and in_line(a, b):
                parent[root(i)] = root(j)

    groups: dict[int, list[int]] = {}
    for i in range(len(chairs)):
        groups.setdefault(root(i), []).append(i)
    return [group for group in groups.values() if len(group) >= 2]


def _align_arc(chairs: Sequence[Point], positions: list[Point], row: list[int]) -> None:
    order = sorted(row, key=lambda i: angle(chairs[i]))
    row_radius = median(radius(chairs[i]) for i in row)
    start, end = angle(chairs[order[0]]), angle(chairs[order[-1]])

    # Too tight? Then widen the row around its middle, but not past the conductor.
    needed = _MIN_SPACING / row_radius * (len(order) - 1) if row_radius else math.inf
    if end - start < needed:
        start, end = _widen(start, end, needed, 0, math.pi)

    step = (end - start) / (len(order) - 1)
    for k, i in enumerate(order):
        positions[i] = _on_stage(on_arc(row_radius, start + k * step))


def _align_straight(chairs: Sequence[Point], positions: list[Point], row: list[int]) -> None:
    order = sorted(row, key=lambda i: chairs[i][0])
    y = median(chairs[i][1] for i in row)
    start, end = chairs[order[0]][0], chairs[order[-1]][0]

    needed = _MIN_SPACING * (len(order) - 1)
    if end - start < needed:
        start, end = _widen(start, end, needed, CHAIR_DIAMETER / 2, STAGE_WIDTH - CHAIR_DIAMETER / 2)

    step = (end - start) / (len(order) - 1)
    for k, i in enumerate(order):
        positions[i] = _on_stage((start + k * step, y))


def _widen(start: float, end: float, needed: float, low: float, high: float) -> tuple[float, float]:
    """Makes [start, end] ``needed`` wide around its middle, within [low, high]."""
    needed = min(needed, high - low)
    middle = clamp((start + end) / 2, low + needed / 2, high - needed / 2)
    return middle - needed / 2, middle + needed / 2


def _push_loose_chairs(positions: list[Point], in_row: set[int]) -> None:
    """Pushes loose chairs that overlap another chair a little out of the way."""
    loose = [i for i in range(len(positions)) if i not in in_row]
    for _ in range(50):
        moved = False
        for i in loose:
            for j in range(len(positions)):
                if i == j:
                    continue
                (x, y), (other_x, other_y) = positions[i], positions[j]
                apart = distance(positions[i], positions[j])
                if apart >= _LOOSE_DISTANCE:
                    continue

                # Away from the other chair; if they are exactly on top of each other, to the right.
                dx, dy = ((x - other_x) / apart, (y - other_y) / apart) if apart > 0.01 else (1.0, 0.0)
                # Two loose chairs each move half the way; otherwise only the loose one moves.
                push = (_LOOSE_DISTANCE - apart) * (1.0 if j in in_row else 0.5)
                positions[i] = _on_stage((x + dx * push, y + dy * push))
                moved = True
        if not moved:
            return


def _on_stage(p: Point) -> Point:
    edge = CHAIR_DIAMETER / 2
    return clamp(p[0], edge, STAGE_WIDTH - edge), clamp(p[1], edge, STAGE_HEIGHT - edge)

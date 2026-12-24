# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The stage and the calculations on it. Rows of chairs are arcs around the conductor."""

import math
from collections.abc import Iterable

type Point = tuple[float, float]

STAGE_WIDTH = 1200.0
STAGE_HEIGHT = 700.0

#: Position of the conductor: bottom centre of the stage; the audience sits "below" the plan.
CONDUCTOR: Point = (STAGE_WIDTH / 2, STAGE_HEIGHT - 60)

#: Diameter of a chair on the stage.
CHAIR_DIAMETER = 60.0


def distance(a: Point, b: Point) -> float:
    dx, dy = a[0] - b[0], a[1] - b[1]
    return math.sqrt(dx * dx + dy * dy)


def radius(p: Point) -> float:
    """Distance to the conductor."""
    return distance(p, CONDUCTOR)


def angle(p: Point) -> float:
    """Angle from the conductor in radians: 0 = right, π/2 = straight ahead, π = left."""
    return math.atan2(CONDUCTOR[1] - p[1], p[0] - CONDUCTOR[0])


def on_arc(arc_radius: float, arc_angle: float) -> Point:
    """The point at this distance and angle from the conductor."""
    return (
        CONDUCTOR[0] + arc_radius * math.cos(arc_angle),
        CONDUCTOR[1] - arc_radius * math.sin(arc_angle),
    )


def rounded(p: Point) -> Point:
    """The point in whole pixels (halves go to the even number)."""
    return (float(round(p[0])), float(round(p[1])))


def clamp(value: float, low: float, high: float) -> float:
    return max(low, min(value, high))


def mean(values: Iterable[float]) -> float:
    items = list(values)
    return sum(items) / len(items)

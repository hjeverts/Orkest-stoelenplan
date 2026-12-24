# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""A seating arrangement: which musicians take part and where the chairs are."""

from dataclasses import dataclass, field
from uuid import UUID, uuid4

from .instruments import Instrument


@dataclass
class Musician:
    id: UUID = field(default_factory=uuid4)
    name: str = ""
    instrument_id: str = ""


@dataclass
class Chair:
    """One chair on the stage; ``x`` and ``y`` are its centre in stage coordinates (see geometry)."""

    id: UUID = field(default_factory=uuid4)
    instrument_id: str = ""
    #: Optional part, e.g. "1", "2", "Solo" or "Rep"; empty if it does not matter.
    part: str = ""
    x: float = 0.0
    y: float = 0.0
    #: The musician sitting on this chair, or None if the chair is still empty.
    musician_id: UUID | None = None


@dataclass
class Arrangement:
    name: str = ""
    musicians: list[Musician] = field(default_factory=list)
    chairs: list[Chair] = field(default_factory=list)
    #: Custom (non-standard) instruments used in this arrangement. This keeps an arrangement
    #: usable on another computer that does not know those instruments yet.
    custom_instruments: list[Instrument] = field(default_factory=list)

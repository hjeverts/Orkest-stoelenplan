# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Instruments, and the standard ones found in the orchestras the app knows."""

from dataclasses import dataclass
from enum import Enum

#: Start of the id of every instrument a user adds.
CUSTOM_ID_PREFIX = "custom-"


class InstrumentGroup(Enum):
    """Instrument groups, in the order they appear in pickers; the values are used in files."""

    STRINGS = "strings"
    WOODWINDS = "woodwinds"
    SAXOPHONES = "saxophones"
    BRASS = "brass"
    PERCUSSION = "percussion"
    RHYTHM_SECTION = "rhythmSection"
    OTHER = "other"


@dataclass
class Instrument:
    """An instrument that chairs and musicians belong to."""

    #: Fixed key that chairs and musicians use to refer to the instrument.
    id: str = ""
    name: str = ""
    #: Short label that fits on a chair in the plan, e.g. "Cl" or "A.sax".
    abbreviation: str = ""
    group: InstrumentGroup = InstrumentGroup.OTHER
    #: Chair background colour as a hex code; light enough for black text.
    color: str = "#DDDDDD"


_STRINGS = InstrumentGroup.STRINGS
_WOODWINDS = InstrumentGroup.WOODWINDS
_SAXOPHONES = InstrumentGroup.SAXOPHONES
_BRASS = InstrumentGroup.BRASS
_PERCUSSION = InstrumentGroup.PERCUSSION
_RHYTHM = InstrumentGroup.RHYTHM_SECTION
_OTHER = InstrumentGroup.OTHER

#: All instruments found in a symphony orchestra, concert band, fanfare band, brass band or big
#: band. The ids are stored in arrangements, so do not change them lightly. Names and
#: abbreviations are English; the app shows them in the chosen language.
STANDARD_INSTRUMENTS: tuple[Instrument, ...] = (
    Instrument("violin", "Violin", "Vn", _STRINGS, "#F4A6A6"),
    Instrument("viola", "Viola", "Va", _STRINGS, "#F3D9A4"),
    Instrument("cello", "Cello", "Vc", _STRINGS, "#D9B8E8"),
    Instrument("double-bass", "Double bass", "Db", _STRINGS, "#C3B1E1"),
    Instrument("piccolo", "Piccolo", "Picc", _WOODWINDS, "#D4EDD4"),
    Instrument("flute", "Flute", "Fl", _WOODWINDS, "#BFE3C0"),
    Instrument("oboe", "Oboe", "Ob", _WOODWINDS, "#A8D8B0"),
    Instrument("cor-anglais", "Cor anglais", "CA", _WOODWINDS, "#93CFA0"),
    Instrument("eb-clarinet", "Eb clarinet", "Eb cl", _WOODWINDS, "#B8E6DC"),
    Instrument("clarinet", "Clarinet", "Cl", _WOODWINDS, "#9FD3C7"),
    Instrument("alto-clarinet", "Alto clarinet", "A.cl", _WOODWINDS, "#8CCBBE"),
    Instrument("bass-clarinet", "Bass clarinet", "B.cl", _WOODWINDS, "#7FC3B4"),
    Instrument("bassoon", "Bassoon", "Bsn", _WOODWINDS, "#B5D99C"),
    Instrument("contrabassoon", "Contrabassoon", "Cbsn", _WOODWINDS, "#A3CF86"),
    Instrument("soprano-saxophone", "Soprano saxophone", "S.sax", _SAXOPHONES, "#CFE0F7"),
    Instrument("alto-saxophone", "Alto saxophone", "A.sax", _SAXOPHONES, "#B7D0F2"),
    Instrument("tenor-saxophone", "Tenor saxophone", "T.sax", _SAXOPHONES, "#A0C0EC"),
    Instrument("baritone-saxophone", "Baritone saxophone", "B.sax", _SAXOPHONES, "#8DB2E6"),
    Instrument("soprano-cornet", "Soprano cornet (Eb)", "Sop", _BRASS, "#FFF2B3"),
    Instrument("cornet", "Cornet", "Cnt", _BRASS, "#FFE38A"),
    Instrument("trumpet", "Trumpet", "Tpt", _BRASS, "#FFD166"),
    Instrument("flugelhorn", "Flugelhorn", "Flg", _BRASS, "#FFDC7A"),
    Instrument("tenor-horn", "Tenor horn (Eb)", "T.hn", _BRASS, "#F9D8A8"),
    Instrument("horn", "Horn", "Hn", _BRASS, "#F7C98B"),
    Instrument("baritone", "Baritone", "Bar", _BRASS, "#F4B97A"),
    Instrument("euphonium", "Euphonium", "Euph", _BRASS, "#F0A868"),
    Instrument("trombone", "Trombone", "Tbn", _BRASS, "#FFC078"),
    Instrument("bass-trombone", "Bass trombone", "B.tbn", _BRASS, "#F5AE63"),
    Instrument("eb-bass", "Eb bass", "Eb b", _BRASS, "#E8B48A"),
    Instrument("bb-bass", "Bb bass", "Bb b", _BRASS, "#DDA276"),
    Instrument("tuba", "Tuba", "Tba", _BRASS, "#F5B971"),
    Instrument("timpani", "Timpani", "Timp", _PERCUSSION, "#D5D9E0"),
    Instrument("percussion", "Percussion", "Perc", _PERCUSSION, "#C9CED6"),
    Instrument("mallets", "Mallets (xylophone, marimba, …)", "Mal", _PERCUSSION, "#B9C0CB"),
    Instrument("drum-kit", "Drum kit", "Dr", _RHYTHM, "#AEB6C3"),
    Instrument("piano", "Piano / keyboards", "Pno", _RHYTHM, "#B8C4E0"),
    Instrument("guitar", "Guitar", "Gtr", _RHYTHM, "#E6C8B0"),
    Instrument("bass-guitar", "Bass guitar", "B.gtr", _RHYTHM, "#D8B49A"),
    Instrument("harp", "Harp", "Hp", _OTHER, "#A9CCE8"),
    Instrument("vocals", "Vocals", "Voc", _OTHER, "#F2C6DE"),
)

_STANDARD_IDS = frozenset(i.id for i in STANDARD_INSTRUMENTS)


def is_standard(instrument_id: str) -> bool:
    return instrument_id in _STANDARD_IDS

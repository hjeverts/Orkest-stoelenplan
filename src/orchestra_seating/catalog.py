# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""All instruments that can be chosen in the app, with their names in the chosen language."""

from .core.instruments import STANDARD_INSTRUMENTS, Instrument, InstrumentGroup, is_standard
from .i18n import tr
from .texts import INSTRUMENT_ABBREVIATIONS, INSTRUMENT_NAMES, INSTRUMENT_UNKNOWN

_GROUP_ORDER = {group: position for position, group in enumerate(InstrumentGroup)}


class InstrumentCatalog:
    """The standard instruments plus the custom ones, sorted by group.

    Standard instruments are shown in the chosen language; custom instruments keep the name the
    user gave them.
    """

    def __init__(self) -> None:
        self._instruments = list(STANDARD_INSTRUMENTS)

    @property
    def all(self) -> list[Instrument]:
        return list(self._instruments)

    @property
    def custom(self) -> list[Instrument]:
        return [i for i in self._instruments if not is_standard(i.id)]

    def exists(self, instrument_id: str) -> bool:
        return any(i.id == instrument_id for i in self._instruments)

    def find(self, instrument_id: str) -> Instrument:
        """The instrument; one that this computer does not know gets a grey stand-in."""
        for instrument in self._instruments:
            if instrument.id == instrument_id:
                return instrument
        return Instrument(instrument_id, abbreviation="?")

    def name(self, instrument_id: str) -> str:
        if instrument_id in INSTRUMENT_NAMES:
            return tr(INSTRUMENT_NAMES[instrument_id])
        if self.exists(instrument_id):
            return self.find(instrument_id).name
        return tr(INSTRUMENT_UNKNOWN, instrument_id)

    def abbreviation(self, instrument_id: str) -> str:
        if instrument_id in INSTRUMENT_ABBREVIATIONS:
            return tr(INSTRUMENT_ABBREVIATIONS[instrument_id])
        return self.find(instrument_id).abbreviation

    def sort_order(self, instrument_id: str) -> int:
        """Position in the catalog, to sort musicians in instrument order; unknown ones come last."""
        ids = [i.id for i in self._instruments]
        return ids.index(instrument_id) if instrument_id in ids else len(ids)

    def add(self, instrument: Instrument) -> None:
        """Adds a custom instrument at the end of its group."""
        if not self.exists(instrument.id):
            self._instruments.append(instrument)
            self._instruments.sort(key=lambda i: _GROUP_ORDER[i.group])

    def remove(self, instrument_id: str) -> None:
        """Removes a custom instrument; the standard ones always stay."""
        self._instruments = [i for i in self._instruments if i.id != instrument_id or is_standard(i.id)]

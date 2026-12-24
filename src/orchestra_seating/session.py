# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The arrangement being worked on, and everything the user can do with it, without any window.

The windows show what is in here and call its methods. Every action that changes the arrangement
can be undone.
"""

from collections import deque
from collections.abc import Callable, Sequence
from copy import deepcopy
from functools import cmp_to_key
from pathlib import Path
from typing import NamedTuple
from uuid import UUID, uuid4

from PyQt6.QtCore import QCollator, QLocale, QObject, Qt, pyqtSignal

from . import texts
from .catalog import InstrumentCatalog
from .core import standard_arrangements
from .core.alignment import align
from .core.arrangement import Arrangement, Chair, Musician
from .core.geometry import CONDUCTOR, distance
from .core.instruments import CUSTOM_ID_PREFIX, Instrument, InstrumentGroup
from .core.placement import find_place
from .core.standard_arrangements import OrchestraType
from .i18n import Text, current_language, tr
from .storage import seating_file
from .storage.migration import MigrationReport
from .storage.seating_file import NewerFormatError, SeatingFileError
from .storage.store import ArrangementStore, InvalidArrangementNameError

#: How many actions "Undo" can take back.
MAX_UNDO = 10


class MemberListEntry(NamedTuple):
    """One line in the member list: a musician with their instrument and part."""

    name: str
    instrument: str
    part: str


class _Remembered(NamedTuple):
    #: Gives the name of the action, so it follows a language switch.
    action: Callable[[], str]
    #: The arrangement as it was before the action.
    state: Arrangement


class Session(QObject):
    #: The name, musicians, chairs or undo history changed.
    changed = pyqtSignal()
    #: The list of saved arrangements, or the chosen one in it, changed.
    saved_changed = pyqtSignal()
    #: Instruments were added or removed.
    instruments_changed = pyqtSignal()
    #: There is a new message for the status bar.
    message_changed = pyqtSignal(str)

    def __init__(self, store: ArrangementStore) -> None:
        super().__init__()
        self._store = store
        self._history: deque[_Remembered] = deque(maxlen=MAX_UNDO)
        self._default_name = tr(texts.MAIN_DEFAULT_NAME)
        self.catalog = InstrumentCatalog()
        self.name = self._default_name
        self.musicians: list[Musician] = []
        self.chairs = standard_arrangements.create(OrchestraType.SYMPHONY_ORCHESTRA)
        self.saved: list[str] = []
        self.selected_saved: str | None = None
        self.message = tr(texts.MAIN_WELCOME)

    def load(self, migrate: Callable[[], MigrationReport] | None = None) -> None:
        """Loads the saved data; ``migrate`` first converts data of an older version."""
        report = MigrationReport()
        try:
            if migrate:
                report = migrate()
            for instrument in self._store.custom_instruments():
                self.catalog.add(instrument)
            self._refresh_saved()
        except (OSError, SeatingFileError) as ex:
            self._say(texts.MAIN_LOAD_FAILED, _describe(ex))
        self.instruments_changed.emit()
        self.changed.emit()

        if report.failed:
            self._say(texts.MIGRATION_PARTLY, ", ".join(report.failed), report.backup_folder)
        elif report.migrated:
            self._say(texts.MIGRATION_DONE, report.backup_folder)

    def language_changed(self) -> None:
        """After a language switch: texts that were put together before get the new language."""
        # An arrangement that still has the default name gets the one of the new language.
        default = tr(texts.MAIN_DEFAULT_NAME)
        if self.name == self._default_name:
            self.name = default
        self._default_name = default
        self.changed.emit()
        self._say(texts.LANGUAGE_CHANGED)

    # --- What is there -------------------------------------------------------------

    def musician(self, musician_id: UUID | None) -> Musician | None:
        return next((m for m in self.musicians if m.id == musician_id), None)

    def chair(self, chair_id: UUID) -> Chair:
        return next(c for c in self.chairs if c.id == chair_id)

    def seated_ids(self) -> set[UUID]:
        return {c.musician_id for c in self.chairs if c.musician_id}

    def is_in_use(self, instrument_id: str) -> bool:
        return any(item.instrument_id == instrument_id for item in (*self.chairs, *self.musicians))

    def chair_label(self, chair: Chair) -> str:
        """The small text at the top of the chair, e.g. "Kl 2" or "Cor Solo"."""
        return f"{self.catalog.abbreviation(chair.instrument_id)} {chair.part}".strip()

    def chair_tooltip(self, chair: Chair) -> str:
        description = self._describe_chair(chair.instrument_id, chair.part)
        musician = self.musician(chair.musician_id)
        return f"{musician.name} – {description}" if musician else tr(texts.CHAIR_TOOL_TIP_EMPTY, description)

    def summary(self) -> str:
        occupied = sum(c.musician_id is not None for c in self.chairs)
        return tr(texts.MAIN_SUMMARY, len(self.seated_ids()), len(self.musicians), occupied, len(self.chairs))

    def member_list(self) -> list[MemberListEntry]:
        """All musicians, sorted by instrument, part and name.

        The part is the part of the chair the musician sits on (empty if they are not seated).
        """
        parts = {c.musician_id: c.part for c in self.chairs if c.musician_id}
        name_key, part_key = _collation(), _collation(numeric=True)
        ordered = sorted(
            self.musicians,
            key=lambda m: (
                self.catalog.sort_order(m.instrument_id),
                part_key(parts.get(m.id, "")),
                name_key(m.name),
            ),
        )
        return [MemberListEntry(m.name, self.catalog.name(m.instrument_id), parts.get(m.id, "")) for m in ordered]

    def _describe_chair(self, instrument_id: str, part: str) -> str:
        name = self.catalog.name(instrument_id)
        return f"{name} ({part})" if part else name

    # --- Musicians -----------------------------------------------------------------

    def add_musician(self, name: str, instrument_id: str) -> None:
        name = name.strip()
        if not name:
            return
        self._remember(texts.ACTION_ADD_MUSICIAN, name)
        self.musicians.append(Musician(name=name, instrument_id=instrument_id))
        self._sort_musicians()
        self.changed.emit()

    def edit_musician(self, musician_id: UUID, name: str, instrument_id: str) -> None:
        """Changes the name and/or instrument; a musician who has a chair stays there."""
        name = name.strip()
        musician = self.musician(musician_id)
        if not musician or not name or (name, instrument_id) == (musician.name, musician.instrument_id):
            return

        old_name = musician.name
        self._remember(texts.ACTION_EDIT_MUSICIAN, old_name)
        musician.name, musician.instrument_id = name, instrument_id
        self._sort_musicians()
        self.changed.emit()

        chair = next((c for c in self.chairs if c.musician_id == musician_id), None)
        instrument = self.catalog.name(instrument_id)
        if chair and chair.instrument_id != instrument_id:
            self._say(texts.EDIT_MUSICIAN_WRONG_INSTRUMENT, name, instrument, self.catalog.name(chair.instrument_id))
        elif name != old_name:
            self._say(texts.EDIT_MUSICIAN_RENAMED, old_name, name)
        else:
            self._say(texts.EDIT_MUSICIAN_NEW_INSTRUMENT, name, instrument)

    def remove_musician(self, musician_id: UUID) -> None:
        musician = self.musician(musician_id)
        if not musician:
            return
        self._remember(texts.ACTION_REMOVE_MUSICIAN, musician.name)
        self._empty_chairs_of(musician_id)
        self.musicians.remove(musician)
        self.changed.emit()

    def seat(self, musician_id: UUID, chair_id: UUID) -> None:
        """Puts a musician on a chair.

        If the musician already had a chair, that one becomes free; someone who was on the new
        chair is "not seated" again.
        """
        musician, chair = self.musician(musician_id), self.chair(chair_id)
        if not musician or chair.musician_id == musician_id:
            return
        self._remember(texts.ACTION_SEAT, musician.name)
        self._empty_chairs_of(musician_id)
        chair.musician_id = musician_id
        self.changed.emit()
        if musician.instrument_id != chair.instrument_id:
            own, other = self.catalog.name(musician.instrument_id), self.catalog.name(chair.instrument_id)
            self._say(texts.SEAT_WRONG_INSTRUMENT, musician.name, own, other)

    def seat_automatically(self) -> None:
        """Seats everyone without a chair on an empty chair for their own instrument.

        In the order of the musician list: highest part first (Solo, 1, Rep, 2, …) and within a
        part from the front (near the conductor) to the back.
        """
        before = self._snapshot()
        free = sorted(
            (c for c in self.chairs if c.musician_id is None),
            key=lambda c: (_part_rank(c.part), distance((c.x, c.y), CONDUCTOR)),
        )
        seated = self.seated_ids()
        no_chair = []
        for musician in self.musicians:
            if musician.id in seated:
                continue
            chair = next((c for c in free if c.instrument_id == musician.instrument_id), None)
            if chair is None:
                no_chair.append(musician.name)
                continue
            chair.musician_id = musician.id
            free.remove(chair)

        if self.seated_ids() != seated:
            self._remember(texts.ACTION_AUTO_SEAT, state=before)
        self.changed.emit()
        if no_chair:
            self._say(texts.AUTO_SEAT_NO_CHAIR, ", ".join(no_chair))
        else:
            self._say(texts.AUTO_SEAT_DONE)

    def _empty_chairs_of(self, musician_id: UUID) -> None:
        for chair in self.chairs:
            if chair.musician_id == musician_id:
                chair.musician_id = None

    def _sort_musicians(self) -> None:
        """By instrument and then name."""
        name_key = _collation()
        self.musicians.sort(key=lambda m: (self.catalog.sort_order(m.instrument_id), name_key(m.name)))

    # --- Chairs ----------------------------------------------------------------------

    def add_chair(self, instrument_id: str, part: str) -> None:
        """Puts a new chair next to the chairs it belongs with, in the same row if possible.

        The chairs in that row shift a little to make room when needed.
        """
        part = part.strip()
        neighbours, next_to = self._choose_neighbours(instrument_id, part)
        place = find_place([(c.x, c.y) for c in self.chairs], neighbours)

        self._remember(texts.ACTION_ADD_CHAIR)
        self._place_chairs(place.chairs)
        x, y = place.new_chair
        self.chairs.append(Chair(instrument_id=instrument_id, part=part, x=x, y=y))
        self.changed.emit()

        description, shifted = self._describe_chair(instrument_id, part), place.shifted_count
        if not neighbours:
            self._say(texts.ADD_CHAIR_DONE, description)
        elif not shifted:
            self._say(texts.ADD_CHAIR_DONE_NEXT_TO, description, next_to)
        else:
            self._say(texts.ADD_CHAIR_DONE_NEXT_TO_SHIFTED, description, next_to, shifted, count=shifted)

    def _choose_neighbours(self, instrument_id: str, part: str) -> tuple[list[int], str]:
        """The chairs a new chair belongs with, and a description of them for the status bar.

        That is the same part of the same instrument, otherwise the same instrument, otherwise
        the same instrument group.
        """
        name = self.catalog.name(instrument_id)
        same_instrument = [i for i, c in enumerate(self.chairs) if c.instrument_id == instrument_id]
        same_part = [i for i in same_instrument if self.chairs[i].part.casefold() == part.casefold()]
        if part and same_part:
            return same_part, tr(texts.NEXT_TO_SAME_PART, name, part)
        if same_instrument:
            return same_instrument, tr(texts.NEXT_TO_SAME_INSTRUMENT, name)

        # "Other" is a collection of unrelated instruments, not a section to sit next to.
        group = self.catalog.find(instrument_id).group
        if group is not InstrumentGroup.OTHER:
            same_group = [i for i, c in enumerate(self.chairs) if self.catalog.find(c.instrument_id).group is group]
            if same_group:
                return same_group, tr(texts.NEXT_TO_GROUP[group])
        return [], ""

    def move_chair(self, chair_id: UUID, x: float, y: float) -> None:
        chair = self.chair(chair_id)
        # Only an actual move counts as an action for "Undo", not a click.
        if (chair.x, chair.y) != (x, y):
            self._remember(texts.ACTION_MOVE_CHAIR)
            chair.x, chair.y = x, y
            self.changed.emit()

    def clear_chair(self, chair_id: UUID) -> None:
        chair = self.chair(chair_id)
        musician = self.musician(chair.musician_id)
        if musician:
            self._remember(texts.ACTION_CLEAR_CHAIR, musician.name)
            chair.musician_id = None
            self.changed.emit()

    def remove_chair(self, chair_id: UUID) -> None:
        self._remember(texts.ACTION_REMOVE_CHAIR)
        self.chairs.remove(self.chair(chair_id))
        self.changed.emit()

    def standard_arrangement(self, orchestra: OrchestraType) -> None:
        self._remember(texts.ACTION_STANDARD_ARRANGEMENT)
        self.chairs = standard_arrangements.create(orchestra)
        self.changed.emit()
        self._say(texts.STANDARD_ARRANGEMENT_DONE, tr(texts.ORCHESTRA_TYPES_IN_SENTENCE[orchestra]))

    def align_chairs(self) -> None:
        """Puts rows on one arc (or straight line) with equal spacing, in the same order."""
        self._remember(texts.ACTION_ALIGN_CHAIRS)
        self._place_chairs(align([(c.x, c.y) for c in self.chairs]))
        self.changed.emit()
        self._say(texts.ALIGN_CHAIRS_DONE)

    def _place_chairs(self, positions: Sequence[tuple[float, float]]) -> None:
        for chair, (x, y) in zip(self.chairs, positions, strict=True):
            chair.x, chair.y = x, y

    # --- Instruments -------------------------------------------------------------------

    def instrument_exists(self, name: str) -> bool:
        return name.casefold() in (self.catalog.name(i.id).casefold() for i in self.catalog.all)

    def add_instrument(self, name: str, abbreviation: str, group: InstrumentGroup, color: str) -> str:
        """Adds a custom instrument and saves it; returns a message for the user."""
        name, abbreviation = name.strip(), abbreviation.strip()
        id_ = CUSTOM_ID_PREFIX + uuid4().hex[:12]
        self.catalog.add(Instrument(id_, name, abbreviation or name[:4], group, color))
        return self._save_instruments(tr(texts.MANAGE_INSTRUMENTS_ADDED, name))

    def remove_instrument(self, instrument_id: str) -> str:
        """Removes a custom instrument that is not used here; returns a message for the user."""
        name = self.catalog.name(instrument_id)
        if self.is_in_use(instrument_id):
            return tr(texts.MANAGE_INSTRUMENTS_IN_USE, name)
        self.catalog.remove(instrument_id)
        return self._save_instruments(tr(texts.MANAGE_INSTRUMENTS_REMOVED, name))

    def _save_instruments(self, done: str) -> str:
        self.instruments_changed.emit()
        try:
            self._store.save_custom_instruments(self.catalog.custom)
        except OSError as ex:
            return tr(texts.MANAGE_INSTRUMENTS_SAVE_FAILED, _describe(ex))
        return done

    # --- Saving and opening ------------------------------------------------------------

    def save(self) -> None:
        arrangement = self._current()
        try:
            self._store.save(arrangement)
            self._refresh_saved(arrangement.name)
        except (OSError, SeatingFileError, InvalidArrangementNameError) as ex:
            self._say(texts.SAVE_FAILED, _describe(ex))
        else:
            self._say(texts.SAVE_DONE, arrangement.name)

    def open(self, name: str) -> None:
        try:
            arrangement = self._store.load(name)
            if arrangement is None:
                self._say(texts.OPEN_NOT_FOUND, name)
                return
            self._remember(texts.ACTION_OPEN, arrangement.name)
            self._show_with_instruments(arrangement)
        except (OSError, SeatingFileError, InvalidArrangementNameError) as ex:
            self._say(texts.OPEN_FAILED, _describe(ex))
        else:
            self._say(texts.OPEN_DONE, arrangement.name)

    def export(self, path: Path) -> None:
        """Writes the arrangement to a file of the user's choice."""
        try:
            path.write_text(seating_file.write(self._current()), encoding="utf-8", newline="\n")
        except OSError as ex:
            self._say(texts.EXPORT_FAILED, _describe(ex))
        else:
            self._say(texts.EXPORT_DONE, path.name)

    def save_pdf(self, path: Path, content: bytes, done: Text) -> None:
        try:
            path.write_bytes(content)
        except OSError as ex:
            self._say(texts.PDF_FAILED, _describe(ex))
        else:
            self._say(done, path.name)

    def read_import(self, path: Path) -> Arrangement | None:
        """Reads an exported arrangement, also one of an older version.

        Without a name in the file, the file name is used. If the file is unusable the result is
        None, with a message in the status bar.
        """
        try:
            arrangement = seating_file.read(seating_file.read_text(path)).data
        except NewerFormatError:
            self._say(texts.IMPORT_TOO_NEW, path.name)
        except SeatingFileError:
            self._say(texts.IMPORT_INVALID, path.name)
        except OSError as ex:
            self._say(texts.IMPORT_FAILED, _describe(ex))
        else:
            if isinstance(arrangement, Arrangement) and (arrangement.chairs or arrangement.musicians):
                arrangement.name = arrangement.name.strip() or path.stem
                return arrangement
            self._say(texts.IMPORT_NO_ARRANGEMENT, path.name)
        return None

    def import_arrangement(self, arrangement: Arrangement) -> None:
        """Saves an imported arrangement in the user's list and shows it."""
        try:
            self._store.save(arrangement)
            self._remember(texts.ACTION_IMPORT, arrangement.name)
            self._show_with_instruments(arrangement)
            self._refresh_saved(arrangement.name)
        except (OSError, SeatingFileError, InvalidArrangementNameError) as ex:
            self._say(texts.IMPORT_FAILED, _describe(ex))
        else:
            self._say(texts.IMPORT_DONE, arrangement.name)

    def name_exists(self, name: str) -> bool:
        return name.strip().casefold() in (saved.casefold() for saved in self.saved)

    def free_name(self, name: str) -> str:
        """First free variant of a name: "Name (2)", "Name (3)", …"""
        number = 2
        while self.name_exists(f"{name} ({number})"):
            number += 1
        return f"{name} ({number})"

    def _refresh_saved(self, selected: str | None = None) -> None:
        self.saved = self._store.names()
        self.selected_saved = selected
        self.saved_changed.emit()

    def _current(self) -> Arrangement:
        """The arrangement as shown on screen, including the custom instruments it uses."""
        return Arrangement(
            self.name.strip(),
            self.musicians,
            self.chairs,
            self._used_instruments(),
        )

    def _used_instruments(self) -> list[Instrument]:
        """The custom instruments used in this arrangement."""
        return [i for i in self.catalog.custom if self.is_in_use(i.id)]

    def _show_with_instruments(self, arrangement: Arrangement) -> None:
        """Shows an arrangement and adopts custom instruments from it that are not known yet."""
        unknown = [i for i in arrangement.custom_instruments if not self.catalog.exists(i.id)]
        for instrument in unknown:
            self.catalog.add(instrument)
        if unknown:
            self.instruments_changed.emit()
        self._show(arrangement)
        if unknown:
            self._store.save_custom_instruments(self.catalog.custom)

    def _show(self, arrangement: Arrangement) -> None:
        """Replaces everything on screen (name, musicians and chairs)."""
        self.name = arrangement.name
        self.musicians = _with_unique_ids(arrangement.musicians)
        self.chairs = _with_unique_ids(arrangement.chairs)
        known = {m.id for m in self.musicians}
        for chair in self.chairs:
            chair.part = chair.part.strip()
            if chair.musician_id not in known:
                chair.musician_id = None
        self._sort_musicians()
        self.changed.emit()

    # --- Undo ----------------------------------------------------------------------------

    @property
    def can_undo(self) -> bool:
        return bool(self._history)

    def undo_tooltip(self) -> str:
        return tr(texts.UNDO_TOOL_TIP, self._history[-1].action()) if self._history else tr(texts.UNDO_NOTHING)

    def undo(self) -> None:
        if self._history:
            action, state = self._history.pop()
            try:
                self._show_with_instruments(state)
            except OSError as ex:
                self._say(texts.MANAGE_INSTRUMENTS_SAVE_FAILED, _describe(ex))
            else:
                self._say(texts.UNDO_DONE, action())

    def _remember(self, action: Text, *args: object, state: Arrangement | None = None) -> None:
        """Keeps the state from before an action, so "Undo" can go back to it."""
        self._history.append(_Remembered(lambda: tr(action, *args), state or self._snapshot()))

    def _snapshot(self) -> Arrangement:
        # With the custom instruments, because one can be removed before the user chooses "Undo".
        return deepcopy(Arrangement(self.name, self.musicians, self.chairs, self._used_instruments()))

    def _say(self, message: Text, *args: object, count: int | None = None) -> None:
        self.message = tr(message, *args, count=count)
        self.message_changed.emit(self.message)


def _describe(ex: Exception) -> str:
    """A readable explanation of an error for the status bar."""
    if isinstance(ex, InvalidArrangementNameError):
        return tr(texts.ERROR_INVALID_NAME, ex.name)
    if isinstance(ex, NewerFormatError):
        return tr(texts.ERROR_FILE_TOO_NEW)
    if isinstance(ex, SeatingFileError):
        return tr(texts.ERROR_FILE_INVALID)
    return str(ex)


def _part_rank(part: str) -> float:
    """Order in which parts are filled; unknown parts come last.

    "Rep" (repiano, brass band) falls between the 1st and 2nd cornets.
    """
    named = {"": 0, "solo": 0, "rep": 1.5, "repiano": 1.5}
    if part.casefold() in named:
        return named[part.casefold()]
    try:
        return int(part)
    except ValueError:
        return 100


def _collation(numeric: bool = False) -> Callable[[str], object]:
    """A sort key for the alphabetical order of the chosen language, whatever the case.

    With ``numeric`` numbers are in numeric order: "2" before "10".
    """
    collator = QCollator(QLocale(current_language()))
    collator.setCaseSensitivity(Qt.CaseSensitivity.CaseInsensitive)
    collator.setNumericMode(numeric)
    return cmp_to_key(collator.compare)


def _with_unique_ids[T: (Musician, Chair)](items: list[T]) -> list[T]:
    """The same items; one with an id that was already used (a file edited by hand) gets a new id."""
    seen: set[UUID] = set()
    for item in items:
        if item.id in seen:
            item.id = uuid4()
        seen.add(item.id)
    return items

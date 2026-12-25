# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The main window: toolbar, musicians and chairs on the left, the stage, and the status bar."""

from collections.abc import Callable
from pathlib import Path
from uuid import UUID

from PyQt6.QtCore import Qt
from PyQt6.QtGui import QFont, QKeySequence, QShortcut
from PyQt6.QtWidgets import (
    QComboBox,
    QFileDialog,
    QFrame,
    QHBoxLayout,
    QLabel,
    QMessageBox,
    QPushButton,
    QVBoxLayout,
    QWidget,
)

from .. import i18n, texts
from ..core.standard_arrangements import OrchestraType
from ..i18n import Text, tr
from ..session import Session
from ..settings import Settings
from ..updates import Updates
from . import pdf, style
from .edit_musician import EditMusicianDialog
from .manage_instruments import ManageInstrumentsDialog
from .musician_list import MusicianList
from .stage import StageView
from .updates import UpdateBar, UpdatesDialog
from .widgets import ElidedLabel, FlowLayout, LineEdit, line, plain_tooltip


class MainWindow(QWidget):
    def __init__(
        self,
        session: Session,
        choose_language: Callable[[str], None] = i18n.set_language,
        updates: Updates | None = None,
    ) -> None:
        """``choose_language`` switches the language of the app when the user picks one."""
        super().__init__()
        self._session = session
        self._choose_language = choose_language
        self._updates = updates or Updates(Settings())
        #: What to do again after a language switch.
        self._texts: list[Callable[[], None]] = []

        # The product name, the same in every language.
        self.setWindowTitle("Orchestra Seating Plan")
        self.setWindowIcon(style.icon())
        self.setMinimumSize(900, 600)
        self.resize(1400, 850)

        self.stage = StageView(session)
        stage_area = QVBoxLayout()
        stage_area.setContentsMargins(12, 12, 12, 12)
        stage_area.addWidget(self.stage)

        middle = QHBoxLayout()
        middle.setSpacing(0)
        middle.addWidget(self._side_panel())
        middle.addWidget(line(QFrame.Shape.VLine))
        middle.addLayout(stage_area, 1)

        layout = QVBoxLayout(self)
        layout.setContentsMargins(0, 0, 0, 0)
        layout.setSpacing(0)
        layout.addWidget(self._toolbar())
        layout.addWidget(line(QFrame.Shape.HLine))
        self.update_bar = UpdateBar(self._updates)
        self._texts.append(self.update_bar.refresh)
        layout.addWidget(self.update_bar)
        layout.addLayout(middle, 1)
        layout.addWidget(line(QFrame.Shape.HLine))
        layout.addWidget(self._status_bar())

        QShortcut(QKeySequence(QKeySequence.StandardKey.Undo), self, session.undo)

        session.changed.connect(self._show_arrangement)
        session.saved_changed.connect(self._show_saved)
        session.instruments_changed.connect(self._show_instruments)
        session.message_changed.connect(self.message.setText)
        self._show_arrangement()
        self._show_saved()
        self._show_instruments()
        self.musician_name.setFocus()

    # --- Building the window -----------------------------------------------------------

    def _translate(self, setter: Callable[[str], object], text: Text) -> None:
        """Sets a text now, and again after a language switch."""

        def apply() -> None:
            setter(tr(text))

        apply()
        self._texts.append(apply)

    def _button(self, text: Text, action: Callable[[], object], tooltip: Text | None = None) -> QPushButton:
        button = QPushButton()
        button.setAutoDefault(False)
        self._translate(button.setText, text)
        if tooltip:
            self._translate(button.setToolTip, tooltip)
        button.clicked.connect(lambda: action())
        return button

    def _toolbar(self) -> QWidget:
        session = self._session
        bar = QWidget()
        flow = FlowLayout(bar)
        flow.setContentsMargins(12, 8, 12, 8)

        name_label = QLabel()
        self._translate(name_label.setText, texts.TOOLBAR_NAME)
        flow.add(name_label)
        self.arrangement_name = LineEdit()
        self.arrangement_name.setFixedWidth(220)
        self.arrangement_name.textEdited.connect(self._rename)
        flow.add(self.arrangement_name)
        self.save_button = self._button(texts.TOOLBAR_SAVE, session.save)
        flow.add(self.save_button)

        self.saved = QComboBox()
        self.saved.setFixedWidth(220)
        self._translate(self.saved.setPlaceholderText, texts.TOOLBAR_SAVED_PLACEHOLDER)
        self.saved.currentIndexChanged.connect(lambda index: self.open_button.setEnabled(index >= 0))
        self.open_button = self._button(texts.TOOLBAR_OPEN, lambda: session.open(self.saved.currentText()))
        flow.add(self.saved, gap=20)
        flow.add(self.open_button)

        flow.add(self._button(texts.TOOLBAR_EXPORT, self._export, texts.TOOLBAR_EXPORT_TIP), gap=20)
        flow.add(self._button(texts.TOOLBAR_IMPORT, self._import, texts.TOOLBAR_IMPORT_TIP))
        flow.add(self._button(texts.TOOLBAR_PDF, self._save_seating_plan, texts.TOOLBAR_PDF_TIP))
        flow.add(self._button(texts.TOOLBAR_MEMBER_LIST, self._save_member_list, texts.TOOLBAR_MEMBER_LIST_TIP))

        self.orchestra_type = QComboBox()
        for orchestra in OrchestraType:
            self.orchestra_type.addItem("", orchestra)
        self._texts.append(self._show_orchestra_types)
        self._show_orchestra_types()
        self._translate(self.orchestra_type.setToolTip, texts.TOOLBAR_ORCHESTRA_TYPE_TIP)
        flow.add(self.orchestra_type, gap=20)
        flow.add(
            self._button(
                texts.TOOLBAR_STANDARD_ARRANGEMENT,
                lambda: session.standard_arrangement(self.orchestra_type.currentData()),
            )
        )

        self.undo_button = self._button(texts.TOOLBAR_UNDO, session.undo)
        flow.add(self.undo_button, gap=20)

        flow.add(self._button(texts.TOOLBAR_AUTO_SEAT, session.seat_automatically), gap=20)
        flow.add(self._button(texts.TOOLBAR_ALIGN_CHAIRS, session.align_chairs, texts.TOOLBAR_ALIGN_CHAIRS_TIP))
        flow.add(self._button(texts.TOOLBAR_MANAGE_INSTRUMENTS, self._manage_instruments))

        self.language = QComboBox()
        for language in i18n.languages():
            self.language.addItem(language.name, language.code)
        self.language.setCurrentIndex(self.language.findData(i18n.current_language()))
        self.language.activated.connect(lambda: self.switch_language(self.language.currentData()))
        self._translate(self.language.setToolTip, texts.TOOLBAR_LANGUAGE_TIP)
        flow.add(self.language, gap=20)
        return bar

    def _side_panel(self) -> QWidget:
        panel = QWidget()
        panel.setFixedWidth(280)
        layout = QVBoxLayout(panel)
        layout.setContentsMargins(12, 12, 12, 12)
        layout.setSpacing(6)

        layout.addWidget(self._heading(texts.MUSICIANS_TITLE))
        self.musician_name = LineEdit()
        self._translate(self.musician_name.setPlaceholderText, texts.MUSICIANS_NAME_WATERMARK)
        self.musician_name.textChanged.connect(lambda name: self.add_musician_button.setEnabled(bool(name.strip())))
        self.musician_name.returnPressed.connect(self._add_musician)
        layout.addWidget(self.musician_name)
        self.musician_instrument = self._instrument_picker()
        layout.addWidget(self.musician_instrument)
        self.add_musician_button = self._button(texts.MUSICIANS_ADD, self._add_musician)
        self.add_musician_button.setEnabled(False)
        layout.addWidget(self.add_musician_button)
        layout.addWidget(self._help(texts.MUSICIANS_HELP))

        self.musicians = MusicianList(self._session)
        self.musicians.edit_requested.connect(self._edit_musician)
        layout.addWidget(self.musicians, 1)

        layout.addSpacing(6)
        layout.addWidget(self._heading(texts.CHAIRS_TITLE))
        self.chair_instrument = self._instrument_picker()
        layout.addWidget(self.chair_instrument)
        self.chair_part = LineEdit()
        self._translate(self.chair_part.setPlaceholderText, texts.CHAIRS_PART_WATERMARK)
        self.chair_part.returnPressed.connect(self._add_chair)
        layout.addWidget(self.chair_part)
        self.add_chair_button = self._button(texts.CHAIRS_ADD, self._add_chair)
        layout.addWidget(self.add_chair_button)
        layout.addWidget(self._help(texts.CHAIRS_HELP))
        return panel

    def _heading(self, text: Text) -> QLabel:
        label = QLabel()
        label.setFont(style.font(16, QFont.Weight.DemiBold))
        self._translate(label.setText, text)
        return label

    def _help(self, text: Text) -> QLabel:
        label = QLabel()
        label.setFont(style.font(12))
        label.setWordWrap(True)
        self._translate(label.setText, text)
        return label

    def _instrument_picker(self) -> QComboBox:
        picker = QComboBox()
        picker.setMaxVisibleItems(15)
        # As wide as the panel, not as wide as the longest name.
        picker.setSizeAdjustPolicy(QComboBox.SizeAdjustPolicy.AdjustToMinimumContentsLengthWithIcon)
        picker.setMinimumContentsLength(10)
        return picker

    def _status_bar(self) -> QWidget:
        bar = QWidget()
        layout = QHBoxLayout(bar)
        layout.setContentsMargins(12, 6, 12, 6)
        layout.setSpacing(20)
        self.message = ElidedLabel()
        self.message.setText(self._session.message)
        layout.addWidget(self.message, 1)
        self.summary = QLabel()
        layout.addWidget(self.summary)
        layout.addWidget(self._button(texts.UPDATES_BUTTON, self._show_updates))
        return bar

    # --- Showing the session -------------------------------------------------------------

    def _show_arrangement(self) -> None:
        if self.arrangement_name.text() != self._session.name:
            self.arrangement_name.setText(self._session.name)
        self.undo_button.setEnabled(self._session.can_undo)
        self.undo_button.setToolTip(plain_tooltip(self._session.undo_tooltip()))
        self.summary.setText(self._session.summary())

    def _show_saved(self) -> None:
        self.saved.clear()
        self.saved.addItems(self._session.saved)
        selected = self._session.selected_saved
        self.saved.setCurrentIndex(self._session.saved.index(selected) if selected in self._session.saved else -1)
        self.open_button.setEnabled(self.saved.currentIndex() >= 0)

    def _show_instruments(self) -> None:
        for picker in (self.musician_instrument, self.chair_instrument):
            chosen = picker.currentData()
            picker.clear()
            for instrument in self._session.catalog.all:
                picker.addItem(self._session.catalog.name(instrument.id), instrument.id)
            picker.setCurrentIndex(max(0, picker.findData(chosen)))

    def _show_orchestra_types(self) -> None:
        for index in range(self.orchestra_type.count()):
            orchestra = self.orchestra_type.itemData(index)
            self.orchestra_type.setItemText(index, tr(texts.ORCHESTRA_TYPES[orchestra]))

    def switch_language(self, code: str) -> None:
        if code == i18n.current_language():
            return
        self._choose_language(code)
        self.language.setCurrentIndex(self.language.findData(i18n.current_language()))
        for apply in self._texts:
            apply()
        self.stage.retranslate()
        self._show_instruments()
        self._session.language_changed()

    # --- What the user does -----------------------------------------------------------------

    def _rename(self, name: str) -> None:
        self._session.name = name

    def _add_musician(self) -> None:
        if self.musician_name.text().strip():
            self._session.add_musician(self.musician_name.text(), self.musician_instrument.currentData())
            # Not clear(): that can be undone, and then Ctrl+Z would bring back the name.
            self.musician_name.setText("")

    def _add_chair(self) -> None:
        self._session.add_chair(self.chair_instrument.currentData(), self.chair_part.text())

    def _edit_musician(self, musician_id: UUID) -> None:
        musician = self._session.musician(musician_id)
        if not musician:
            return
        dialog = EditMusicianDialog(self, musician, self._session.catalog)
        if dialog.exec():
            self._session.edit_musician(musician_id, dialog.name.text(), dialog.instrument.currentData())
        dialog.deleteLater()

    def _manage_instruments(self) -> None:
        dialog = ManageInstrumentsDialog(self, self._session)
        dialog.exec()
        dialog.deleteLater()

    def _show_updates(self) -> None:
        dialog = UpdatesDialog(self, self._updates)
        dialog.exec()
        dialog.deleteLater()

    def _export(self) -> None:
        path = self._ask_path(texts.EXPORT_TITLE, texts.FILE_SEATING_PLAN_TYPE, self._session.name, "json")
        if path:
            self._session.export(path)

    def _save_seating_plan(self) -> None:
        name = self._session.name.strip()
        path = self._ask_path(texts.EXPORT_PDF_TITLE, texts.FILE_PDF_TYPE, name, "pdf")
        if path:
            content = pdf.seating_plan(self.stage.scene(), name, self._session.summary())
            self._session.save_pdf(path, content, texts.EXPORT_PDF_DONE)

    def _save_member_list(self) -> None:
        name = self._session.name.strip()
        file_name = tr(texts.MEMBER_LIST_TITLE, name)
        path = self._ask_path(texts.MEMBER_LIST_DIALOG_TITLE, texts.FILE_PDF_TYPE, file_name, "pdf")
        if path:
            content = pdf.member_list(self._session.member_list(), name)
            self._session.save_pdf(path, content, texts.MEMBER_LIST_DONE)

    def _ask_path(self, title: Text, file_type: Text, name: str, extension: str) -> Path | None:
        """Where to save a file; None if the user cancels."""
        dialog = QFileDialog(self, tr(title))
        dialog.setAcceptMode(QFileDialog.AcceptMode.AcceptSave)
        dialog.setNameFilter(f"{tr(file_type)} (*.{extension})")
        dialog.setDefaultSuffix(extension)
        dialog.selectFile(suggested_file_name(name, f".{extension}"))
        return Path(dialog.selectedFiles()[0]) if dialog.exec() else None

    def _import(self) -> None:
        filters = f"{tr(texts.FILE_SEATING_PLAN_TYPE)} (*.json);;(*)"
        file, _ = QFileDialog.getOpenFileName(self, tr(texts.IMPORT_TITLE), "", filters)
        if file:
            self.import_file(Path(file))

    def import_file(self, path: Path) -> None:
        arrangement = self._session.read_import(path)
        if arrangement is None:
            return
        if self._session.name_exists(arrangement.name):
            name = self._ask_name(arrangement.name)
            if name is None:
                return
            arrangement.name = name
        self._session.import_arrangement(arrangement)

    def _ask_name(self, name: str) -> str | None:
        """Overwrite the arrangement with this name, or use another name? None to cancel."""
        free_name = self._session.free_name(name)
        box = QMessageBox(self)
        box.setIcon(QMessageBox.Icon.Question)
        box.setWindowTitle(tr(texts.NAME_EXISTS_TITLE))
        box.setTextFormat(Qt.TextFormat.PlainText)
        box.setText(tr(texts.NAME_EXISTS_QUESTION, name, free_name))
        # In a button "&" marks a shortcut key; "&&" is a real "&".
        label = tr(texts.NAME_EXISTS_SAVE_AS, free_name).replace("&", "&&")
        save_as = box.addButton(label, QMessageBox.ButtonRole.AcceptRole)
        overwrite = box.addButton(tr(texts.NAME_EXISTS_OVERWRITE), QMessageBox.ButtonRole.DestructiveRole)
        cancel = box.addButton(tr(texts.COMMON_CANCEL), QMessageBox.ButtonRole.RejectRole)
        box.setDefaultButton(save_as)
        box.setEscapeButton(cancel)
        box.exec()
        return {save_as: free_name, overwrite: name}.get(box.clickedButton())


def suggested_file_name(name: str, extension: str) -> str:
    """A file name for an arrangement, without characters that Windows does not allow."""
    return "".join("-" if c in '<>:"/\\|?*' else c for c in name.strip()) + extension

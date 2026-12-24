# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The window to change the name and instrument of a musician."""

from PyQt6.QtWidgets import QComboBox, QDialog, QDialogButtonBox, QLabel, QVBoxLayout, QWidget

from .. import texts
from ..catalog import InstrumentCatalog
from ..core.arrangement import Musician
from ..i18n import tr
from .widgets import LineEdit


class EditMusicianDialog(QDialog):
    def __init__(self, parent: QWidget | None, musician: Musician, catalog: InstrumentCatalog) -> None:
        super().__init__(parent)
        self.setWindowTitle(tr(texts.EDIT_MUSICIAN_TITLE))
        self.name = LineEdit(musician.name)
        self.name.selectAll()
        self.instrument = QComboBox()
        self.instrument.setMaxVisibleItems(15)
        for instrument in catalog.all:
            self.instrument.addItem(catalog.name(instrument.id), instrument.id)
        # -1 for an instrument this computer does not know: then one has to be chosen first.
        self.instrument.setCurrentIndex(self.instrument.findData(musician.instrument_id))

        buttons = QDialogButtonBox()
        self.save_button = buttons.addButton(tr(texts.COMMON_SAVE), QDialogButtonBox.ButtonRole.AcceptRole)
        self.save_button.setDefault(True)
        buttons.addButton(tr(texts.COMMON_CANCEL), QDialogButtonBox.ButtonRole.RejectRole).setAutoDefault(False)
        buttons.accepted.connect(self.accept)
        buttons.rejected.connect(self.reject)

        layout = QVBoxLayout(self)
        layout.setContentsMargins(16, 16, 16, 16)
        layout.addWidget(QLabel(tr(texts.COMMON_NAME)))
        layout.addWidget(self.name)
        layout.addSpacing(6)
        layout.addWidget(QLabel(tr(texts.COMMON_INSTRUMENT)))
        layout.addWidget(self.instrument)
        layout.addSpacing(10)
        layout.addWidget(buttons)
        self.setFixedSize(380, self.sizeHint().height())

        self.name.textChanged.connect(self._update_save_button)
        self.instrument.currentIndexChanged.connect(self._update_save_button)
        self._update_save_button()

    def _update_save_button(self) -> None:
        self.save_button.setEnabled(bool(self.name.text().strip()) and self.instrument.currentIndex() >= 0)

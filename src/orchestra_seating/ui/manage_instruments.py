# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The window to add custom instruments or remove them. Changes are saved at once."""

from PyQt6.QtCore import QRectF, QSize, Qt
from PyQt6.QtGui import QColor, QFont, QIcon, QPainter, QPen, QPixmap
from PyQt6.QtWidgets import (
    QComboBox,
    QDialog,
    QFrame,
    QGridLayout,
    QHBoxLayout,
    QLabel,
    QPushButton,
    QScrollArea,
    QVBoxLayout,
    QWidget,
)

from .. import texts
from ..core.instruments import InstrumentGroup, is_standard
from ..i18n import tr
from ..session import Session
from . import style
from .widgets import ElidedLabel, LineEdit

#: Colours to choose from for a custom instrument; light enough for black text.
PALETTE = (
    *("#F4A6A6", "#F7C3A1", "#FFE08A", "#D9EBA0", "#A8D8B0", "#9FD3C7"),
    *("#A9CCE8", "#B7C4F2", "#D2B8EE", "#F2C6DE", "#E6C8B0", "#C9CED6"),
)


class ManageInstrumentsDialog(QDialog):
    def __init__(self, parent: QWidget | None, session: Session) -> None:
        super().__init__(parent)
        self._session = session
        self.setWindowTitle(tr(texts.MANAGE_INSTRUMENTS_TITLE))
        self.setMinimumSize(520, 400)
        self.resize(640, 680)

        self.name = LineEdit()
        self.name.setPlaceholderText(tr(texts.MANAGE_INSTRUMENTS_NAME_WATERMARK))
        self.abbreviation = LineEdit()
        self.abbreviation.setPlaceholderText(tr(texts.MANAGE_INSTRUMENTS_ABBREVIATION_WATERMARK))
        self.abbreviation.setMaxLength(6)
        self.group = QComboBox()
        self.group.setToolTip(tr(texts.MANAGE_INSTRUMENTS_GROUP_TIP))
        for group in InstrumentGroup:
            self.group.addItem(tr(texts.INSTRUMENT_GROUPS[group]), group)
        self.group.setCurrentIndex(self.group.findData(InstrumentGroup.OTHER))
        self.color = QComboBox()
        self.color.setToolTip(tr(texts.MANAGE_INSTRUMENTS_COLOR_TIP))
        self.color.setIconSize(QSize(60, 18))
        self.color.setMaxVisibleItems(len(PALETTE))
        for color in PALETTE:
            self.color.addItem(QIcon(self._swatch(color, 60, radius=3)), "", color)

        self.add_button = QPushButton(tr(texts.MANAGE_INSTRUMENTS_ADD))
        self.add_button.setDefault(True)
        self.add_button.setEnabled(False)
        self.add_button.clicked.connect(self._add)
        self.name.textChanged.connect(lambda name: self.add_button.setEnabled(bool(name.strip())))

        entry = QGridLayout()
        entry.setSpacing(8)
        entry.setColumnStretch(0, 1)
        entry.addWidget(self.name, 0, 0)
        entry.addWidget(self.abbreviation, 0, 1)
        entry.addWidget(self.group, 1, 0)
        entry.addWidget(self.color, 1, 1)
        entry.addWidget(self.add_button, 2, 0, 1, 2)
        self.abbreviation.setFixedWidth(130)
        self.color.setFixedWidth(130)

        self.list = QScrollArea()
        self.list.setWidgetResizable(True)
        self.list.setFrameShape(QFrame.Shape.NoFrame)
        self.list.setHorizontalScrollBarPolicy(Qt.ScrollBarPolicy.ScrollBarAlwaysOff)

        self.message = QLabel(tr(texts.MANAGE_INSTRUMENTS_INTRO))
        self.message.setTextFormat(Qt.TextFormat.PlainText)
        self.message.setWordWrap(True)
        close = QPushButton(tr(texts.COMMON_CLOSE))
        close.setAutoDefault(False)
        close.clicked.connect(self.accept)
        bottom = QHBoxLayout()
        bottom.setSpacing(12)
        bottom.addWidget(self.message, 1)
        bottom.addWidget(close)

        layout = QVBoxLayout(self)
        layout.setContentsMargins(16, 16, 16, 16)
        layout.setSpacing(8)
        layout.addWidget(self._heading(tr(texts.MANAGE_INSTRUMENTS_NEW)))
        layout.addLayout(entry)
        layout.addSpacing(8)
        layout.addWidget(self._heading(tr(texts.MANAGE_INSTRUMENTS_ALL)))
        layout.addWidget(self.list, 1)
        layout.addLayout(bottom)
        self._show_instruments()

    def _heading(self, text: str) -> QLabel:
        label = QLabel(text)
        label.setFont(style.font(16, QFont.Weight.DemiBold))
        return label

    def _swatch(self, color: str, width: int, radius: float) -> QPixmap:
        """A small area in a colour, with a thin edge."""
        ratio = self.devicePixelRatioF()
        pixmap = QPixmap(QSize(int(width * ratio), int(18 * ratio)))
        pixmap.setDevicePixelRatio(ratio)
        pixmap.fill(Qt.GlobalColor.transparent)
        painter = QPainter(pixmap)
        painter.setRenderHint(QPainter.RenderHint.Antialiasing)
        painter.setPen(QPen(QColor(0, 0, 0, 0x55), 1))
        painter.setBrush(style.instrument_color(color))
        painter.drawRoundedRect(QRectF(0.5, 0.5, width - 1, 17), radius, radius)
        painter.end()
        return pixmap

    def _show_instruments(self) -> None:
        catalog = self._session.catalog
        rows = QWidget()
        grid = QGridLayout(rows)
        grid.setContentsMargins(0, 0, 8, 0)
        grid.setHorizontalSpacing(12)
        grid.setVerticalSpacing(4)
        grid.setColumnStretch(1, 1)
        for row, instrument in enumerate(catalog.all):
            color, name = QLabel(), ElidedLabel()
            color.setPixmap(self._swatch(instrument.color, 18, radius=9))
            name.setText(catalog.name(instrument.id))
            abbreviation = QLabel(catalog.abbreviation(instrument.id))
            abbreviation.setTextFormat(Qt.TextFormat.PlainText)
            grid.addWidget(color, row, 0)
            grid.addWidget(name, row, 1)
            grid.addWidget(abbreviation, row, 2)
            grid.addWidget(QLabel(tr(texts.INSTRUMENT_GROUPS[instrument.group])), row, 3)
            if is_standard(instrument.id):
                last = QLabel(tr(texts.MANAGE_INSTRUMENTS_STANDARD))
                last.setEnabled(False)
            else:
                last = QPushButton(tr(texts.COMMON_REMOVE))
                last.setObjectName(instrument.id)
                last.setAutoDefault(False)
                last.clicked.connect(lambda _, id_=instrument.id: self._remove(id_))
            last.setFont(style.font(12))
            grid.addWidget(last, row, 4)

        position = self.list.verticalScrollBar().value()
        # Not deleted at once: this can be the answer to a click on a button in the old list.
        old = self.list.takeWidget()
        if old:
            old.hide()
            old.deleteLater()
        self.list.setWidget(rows)
        self.list.verticalScrollBar().setValue(position)

    def _add(self) -> None:
        name = self.name.text().strip()
        if self._session.instrument_exists(name):
            self.message.setText(tr(texts.MANAGE_INSTRUMENTS_EXISTS, name))
            return
        message = self._session.add_instrument(
            name, self.abbreviation.text(), self.group.currentData(), self.color.currentData()
        )
        self._show_instruments()
        self.message.setText(message)
        self.name.setText("")
        self.abbreviation.setText("")
        # The next one gets another colour, unless the user chooses one.
        self.color.setCurrentIndex((self.color.currentIndex() + 1) % self.color.count())
        self.name.setFocus()

    def _remove(self, instrument_id: str) -> None:
        message = self._session.remove_instrument(instrument_id)
        self._show_instruments()
        self.message.setText(message)

# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The list of musicians, to drag them onto a chair."""

from uuid import UUID

from PyQt6.QtCore import QMimeData, QRect, QSize, Qt, pyqtSignal
from PyQt6.QtGui import QColor, QDrag, QFontMetrics, QPainter, QPixmap
from PyQt6.QtWidgets import (
    QAbstractItemView,
    QListWidget,
    QListWidgetItem,
    QMenu,
    QStyledItemDelegate,
    QStyleOptionViewItem,
)

from .. import texts
from ..i18n import tr
from ..session import Session
from . import style
from .stage import MUSICIAN_MIME_TYPE
from .widgets import plain_tooltip

_ID = Qt.ItemDataRole.UserRole
_INSTRUMENT = Qt.ItemDataRole.UserRole + 1
_COLOR = Qt.ItemDataRole.UserRole + 2
_SEATED = Qt.ItemDataRole.UserRole + 3

_ROW_HEIGHT = 29


class _MusicianDelegate(QStyledItemDelegate):
    """Draws a musician as a bar in the colour of the instrument; lighter if they have a chair."""

    def sizeHint(self, option: QStyleOptionViewItem, index) -> QSize:
        return QSize(100, _ROW_HEIGHT)

    def paint(self, painter: QPainter, option: QStyleOptionViewItem, index) -> None:
        painter.save()
        painter.setRenderHint(QPainter.RenderHint.Antialiasing)
        painter.setOpacity(0.45 if index.data(_SEATED) else 1)
        bar = option.rect.adjusted(0, 1, 0, -1)
        painter.setPen(Qt.PenStyle.NoPen)
        painter.setBrush(QColor("white"))
        painter.drawRoundedRect(bar, 4, 4)
        painter.setBrush(index.data(_COLOR))
        painter.drawRoundedRect(bar, 4, 4)

        inside = bar.adjusted(8, 0, -8, 0)
        middle = Qt.AlignmentFlag.AlignVCenter
        painter.setFont(style.font(11))
        painter.setPen(QColor("#333333"))
        instrument = painter.fontMetrics().elidedText(
            index.data(_INSTRUMENT), Qt.TextElideMode.ElideRight, inside.width() // 2
        )
        painter.drawText(inside, middle | Qt.AlignmentFlag.AlignRight, instrument)

        room = inside.width() - painter.fontMetrics().horizontalAdvance(instrument) - 8
        painter.setFont(style.font(14))
        painter.setPen(QColor("black"))
        name = painter.fontMetrics().elidedText(index.data(), Qt.TextElideMode.ElideRight, room)
        painter.drawText(QRect(inside.topLeft(), QSize(room, inside.height())), middle, name)
        painter.restore()


class MusicianList(QListWidget):
    #: The user wants to change this musician (the id).
    edit_requested = pyqtSignal(object)

    def __init__(self, session: Session) -> None:
        super().__init__()
        self._session = session
        self.setItemDelegate(_MusicianDelegate(self))
        self.setSelectionMode(QAbstractItemView.SelectionMode.SingleSelection)
        self.setVerticalScrollMode(QAbstractItemView.ScrollMode.ScrollPerPixel)
        self.setHorizontalScrollBarPolicy(Qt.ScrollBarPolicy.ScrollBarAlwaysOff)
        self.setDragEnabled(True)
        self.setFrameShape(QListWidget.Shape.NoFrame)
        self.viewport().setAutoFillBackground(False)
        self.viewport().setCursor(Qt.CursorShape.PointingHandCursor)
        self.setMinimumHeight(2 * _ROW_HEIGHT)
        self.itemDoubleClicked.connect(lambda item: self.edit_requested.emit(item.data(_ID)))
        session.changed.connect(self.show_musicians)
        self.show_musicians()

    def show_musicians(self) -> None:
        """Makes the list match the arrangement, without losing the place in the list."""
        musicians, seated = self._session.musicians, self._session.seated_ids()
        while self.count() > len(musicians):
            self.takeItem(self.count() - 1)
        while self.count() < len(musicians):
            self.addItem(QListWidgetItem())
        for row, musician in enumerate(musicians):
            item, catalog = self.item(row), self._session.catalog
            instrument = catalog.name(musician.instrument_id)
            item.setText(musician.name)
            item.setToolTip(plain_tooltip(f"{musician.name} – {instrument}"))
            item.setData(_ID, musician.id)
            item.setData(_INSTRUMENT, instrument)
            item.setData(_COLOR, style.instrument_color(catalog.find(musician.instrument_id).color))
            item.setData(_SEATED, musician.id in seated)

    def contextMenuEvent(self, event) -> None:
        item = self.itemAt(event.pos())
        if item:
            menu = self.musician_menu(item.data(_ID))
            menu.exec(event.globalPos())
            menu.deleteLater()

    def musician_menu(self, musician_id: UUID) -> QMenu:
        menu = QMenu(self)
        edit = menu.addAction(tr(texts.MUSICIANS_EDIT), lambda: self.edit_requested.emit(musician_id))
        # The window for this comes in the next step of the move to Python.
        edit.setEnabled(False)
        menu.addAction(tr(texts.COMMON_REMOVE), lambda: self._session.remove_musician(musician_id))
        return menu

    def mime_data(self, row: int) -> QMimeData:
        data = QMimeData()
        data.setData(MUSICIAN_MIME_TYPE, self.item(row).data(_ID).bytes)
        return data

    def startDrag(self, supported_actions) -> None:
        item = self.currentItem()
        if not item:
            return
        drag = QDrag(self)
        drag.setMimeData(self.mime_data(self.row(item)))
        drag.setPixmap(self._drag_picture(item))
        # Copy, not move: after a move Qt would remove the musician from the list.
        drag.exec(Qt.DropAction.CopyAction)

    def _drag_picture(self, item: QListWidgetItem) -> QPixmap:
        """The name on the colour of the instrument, next to the mouse pointer."""
        font = style.font(14)
        width = min(QFontMetrics(font).horizontalAdvance(item.text()) + 18, 240)
        ratio = self.devicePixelRatioF()
        picture = QPixmap(QSize(int(width * ratio), int(_ROW_HEIGHT * ratio)))
        picture.setDevicePixelRatio(ratio)
        picture.fill(Qt.GlobalColor.transparent)
        painter = QPainter(picture)
        painter.setRenderHint(QPainter.RenderHint.Antialiasing)
        painter.setPen(Qt.PenStyle.NoPen)
        painter.setBrush(item.data(_COLOR))
        area = QRect(0, 0, width, _ROW_HEIGHT)
        painter.drawRoundedRect(area, 4, 4)
        painter.setPen(QColor("black"))
        painter.setFont(font)
        text = painter.fontMetrics().elidedText(item.text(), Qt.TextElideMode.ElideRight, width - 16)
        painter.drawText(area.adjusted(8, 0, -8, 0), Qt.AlignmentFlag.AlignVCenter, text)
        painter.end()
        return picture

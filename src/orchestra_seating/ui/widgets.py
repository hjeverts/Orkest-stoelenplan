# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Small general building blocks for the windows."""

from html import escape

from PyQt6.QtCore import QEvent, QPoint, QRect, QSize, Qt
from PyQt6.QtGui import QKeySequence, QPainter
from PyQt6.QtWidgets import QFrame, QLabel, QLayout, QLayoutItem, QLineEdit, QSizePolicy, QWidget


def plain_tooltip(text: str) -> str:
    """The text for a tooltip, also if it looks like HTML (names come from files of others)."""
    return f"<span>{escape(text)}</span>" if Qt.mightBeRichText(text) else text


def line(shape: QFrame.Shape) -> QFrame:
    """A thin line between two parts of a window."""
    frame = QFrame()
    frame.setFrameShape(shape)
    frame.setFrameShadow(QFrame.Shadow.Sunken)
    return frame


class LineEdit(QLineEdit):
    """A text field that only takes Ctrl+Z for itself if there is typing to undo."""

    def event(self, event: QEvent) -> bool:
        if (
            event.type() == QEvent.Type.ShortcutOverride
            and event.matches(QKeySequence.StandardKey.Undo)
            and not self.isUndoAvailable()
        ):
            event.ignore()
            return False
        return super().event(event)


class ElidedLabel(QLabel):
    """One line of text, shortened with "…" if there is no room; the tooltip has all of it."""

    def __init__(self) -> None:
        super().__init__()
        self.setTextFormat(Qt.TextFormat.PlainText)
        self.setSizePolicy(QSizePolicy.Policy.Ignored, QSizePolicy.Policy.Preferred)

    def setText(self, text: str) -> None:
        super().setText(text)
        self.setToolTip(plain_tooltip(text))

    def paintEvent(self, event) -> None:
        painter = QPainter(self)
        text = self.fontMetrics().elidedText(self.text(), Qt.TextElideMode.ElideRight, self.width())
        painter.drawText(self.rect(), Qt.AlignmentFlag.AlignVCenter | Qt.AlignmentFlag.AlignLeft, text)


class FlowLayout(QLayout):
    """Puts widgets next to each other, and continues on the next line when a line is full."""

    def __init__(self, parent: QWidget, line_spacing: int = 6) -> None:
        super().__init__(parent)
        self._items: list[tuple[QLayoutItem, int]] = []
        self._next_gap = 0
        self._line_spacing = line_spacing

    def add(self, widget: QWidget, gap: int = 6) -> None:
        """Adds a widget with ``gap`` pixels between it and the previous one."""
        self._next_gap = gap
        self.addWidget(widget)

    def addItem(self, item: QLayoutItem) -> None:
        self._items.append((item, self._next_gap))

    def count(self) -> int:
        return len(self._items)

    def itemAt(self, index: int) -> QLayoutItem | None:
        return self._items[index][0] if 0 <= index < len(self._items) else None

    def takeAt(self, index: int) -> QLayoutItem | None:
        return self._items.pop(index)[0] if 0 <= index < len(self._items) else None

    def expandingDirections(self) -> Qt.Orientation:
        return Qt.Orientation(0)

    def hasHeightForWidth(self) -> bool:
        return True

    def heightForWidth(self, width: int) -> int:
        return self._arrange(QRect(0, 0, width, 0), move=False)

    def setGeometry(self, rect: QRect) -> None:
        super().setGeometry(rect)
        self._arrange(rect, move=True)

    def sizeHint(self) -> QSize:
        return self.minimumSize()

    def minimumSize(self) -> QSize:
        size = QSize()
        for item, _ in self._items:
            size = size.expandedTo(item.minimumSize())
        margins = self.contentsMargins()
        return size + QSize(margins.left() + margins.right(), margins.top() + margins.bottom())

    def _arrange(self, rect: QRect, move: bool) -> int:
        """Places the items within ``rect`` (if ``move``) and returns the height they need."""
        margins = self.contentsMargins()
        area = rect.marginsRemoved(margins)
        lines: list[list[tuple[QLayoutItem, int]]] = [[]]
        x = area.x()
        for item, gap in self._items:
            left = x + gap if lines[-1] else area.x()
            if lines[-1] and left + item.sizeHint().width() > area.x() + area.width():
                lines.append([])
                left = area.x()
            lines[-1].append((item, left))
            x = left + item.sizeHint().width()

        y = area.y()
        for items in filter(None, lines):
            height = max(item.sizeHint().height() for item, _ in items)
            if move:
                for item, left in items:
                    size = item.sizeHint()
                    item.setGeometry(QRect(QPoint(left, y + (height - size.height()) // 2), size))
            y += height + self._line_spacing
        return y - self._line_spacing - rect.y() + margins.bottom()

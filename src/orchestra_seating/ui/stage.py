# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The stage with the chairs. Chairs can be dragged, and musicians can be dropped on them."""

from uuid import UUID

from PyQt6.QtCore import QPointF, QRectF, Qt
from PyQt6.QtGui import QBrush, QColor, QFont, QFontMetricsF, QPainter, QPen, QTextLayout, QTextOption
from PyQt6.QtWidgets import QFrame, QGraphicsItem, QGraphicsScene, QGraphicsView, QMenu

from .. import texts
from ..core.arrangement import Chair
from ..core.geometry import CHAIR_DIAMETER, CONDUCTOR, STAGE_HEIGHT, STAGE_WIDTH, clamp
from ..i18n import tr
from ..session import Session
from . import style
from .widgets import plain_tooltip

#: The kind of data that is dragged from the musician list: the id of the musician.
MUSICIAN_MIME_TYPE = "application/x-orchestra-seating-musician"

_RADIUS = CHAIR_DIAMETER / 2
_CIRCLE = QRectF(-_RADIUS, -_RADIUS, CHAIR_DIAMETER, CHAIR_DIAMETER)

#: Room for text on a chair, left and right of its centre.
TEXT_WIDTH = CHAIR_DIAMETER - 8


def label_font() -> QFont:
    return style.font(10)


def name_font() -> QFont:
    return style.font(11, QFont.Weight.DemiBold)


def conductor_font() -> QFont:
    return style.font(11)


def wrap_name(name: str, font: QFont, width: float, max_lines: int = 2) -> list[str]:
    """The name in at most ``max_lines`` lines, the last one shortened with "…" if needed."""
    layout = QTextLayout(name, font)
    option = QTextOption(Qt.AlignmentFlag.AlignLeft)
    option.setWrapMode(QTextOption.WrapMode.WrapAtWordBoundaryOrAnywhere)
    layout.setTextOption(option)
    layout.beginLayout()
    lines: list[str] = []
    # Positions in a QTextLayout count UTF-16 units.
    units = name.encode("utf-16-le", errors="surrogatepass")
    while (line := layout.createLine()).isValid():
        line.setLineWidth(width)
        start, length = line.textStart(), line.textLength()
        if len(lines) == max_lines - 1:
            rest = units[2 * start :].decode("utf-16-le", errors="replace").strip()
            lines.append(QFontMetricsF(font).elidedText(rest, Qt.TextElideMode.ElideRight, width))
            break
        lines.append(units[2 * start : 2 * (start + length)].decode("utf-16-le", errors="replace").strip())
    layout.endLayout()
    return lines


class ChairItem(QGraphicsItem):
    """A chair on the stage; its position is the centre of the chair."""

    def __init__(self, session: Session, chair_id: UUID) -> None:
        super().__init__()
        self.chair_id = chair_id
        self._session = session
        self._grabbed_at: QPointF | None = None
        self._color = QColor()
        self._label = ""
        self._name_lines: list[str] = []
        self.setCursor(Qt.CursorShape.SizeAllCursor)

    def show_chair(self, chair: Chair) -> None:
        """Takes over what there is to see of the chair."""
        musician = self._session.musician(chair.musician_id)
        self._color = style.instrument_color(self._session.catalog.find(chair.instrument_id).color)
        self._label = self._session.chair_label(chair)
        self._name_lines = wrap_name(musician.name, name_font(), TEXT_WIDTH) if musician else []
        self.setToolTip(plain_tooltip(self._session.chair_tooltip(chair)))
        self.setPos(chair.x, chair.y)
        self.update()

    def boundingRect(self) -> QRectF:
        return _CIRCLE.adjusted(-1, -1, 1, 1)

    def contains(self, point: QPointF) -> bool:
        return point.x() ** 2 + point.y() ** 2 <= _RADIUS**2

    def paint(self, painter: QPainter, option, widget=None) -> None:
        painter.setPen(QPen(QColor(0, 0, 0, 0x55), 1))
        painter.setBrush(QBrush(self._color))
        painter.drawEllipse(_CIRCLE.adjusted(0.5, 0.5, -0.5, -0.5))

        rows = [(self._label, label_font(), QColor("#555555"))]
        rows += [(text, name_font(), QColor("black")) for text in self._name_lines]
        # An empty chair keeps its label where it is when someone sits down with a short name.
        heights = [QFontMetricsF(font).height() for _, font, _ in rows]
        if len(rows) == 1:
            heights.append(QFontMetricsF(name_font()).height())
        y = -sum(heights) / 2
        for (text, font, color), height in zip(rows, heights, strict=False):
            painter.setFont(font)
            painter.setPen(color)
            area = QRectF(-_RADIUS, y, CHAIR_DIAMETER, height)
            painter.drawText(area, Qt.AlignmentFlag.AlignCenter | Qt.TextFlag.TextDontClip, text)
            y += height

    # --- Dragging ---

    def mousePressEvent(self, event) -> None:
        if event.button() == Qt.MouseButton.LeftButton:
            self._grabbed_at = event.scenePos() - self.pos()
            self.setZValue(1)
        else:
            event.ignore()

    def mouseMoveEvent(self, event) -> None:
        if self._grabbed_at is not None:
            target = event.scenePos() - self._grabbed_at
            self.setPos(
                clamp(target.x(), _RADIUS, STAGE_WIDTH - _RADIUS),
                clamp(target.y(), _RADIUS, STAGE_HEIGHT - _RADIUS),
            )

    def mouseReleaseEvent(self, event) -> None:
        if event.button() == Qt.MouseButton.LeftButton and self._grabbed_at is not None:
            self._grabbed_at = None
            self.setZValue(0)
            self._session.move_chair(self.chair_id, self.x(), self.y())


class StageView(QGraphicsView):
    """Shows the whole stage, as large as fits in the window."""

    def __init__(self, session: Session) -> None:
        super().__init__()
        self._session = session
        self._chairs: dict[UUID, ChairItem] = {}
        self.setScene(QGraphicsScene(0, 0, STAGE_WIDTH, STAGE_HEIGHT, self))
        self.setFrameShape(QFrame.Shape.NoFrame)
        self.setBackgroundBrush(QBrush(Qt.BrushStyle.NoBrush))
        self.viewport().setAutoFillBackground(False)
        self.setHorizontalScrollBarPolicy(Qt.ScrollBarPolicy.ScrollBarAlwaysOff)
        self.setVerticalScrollBarPolicy(Qt.ScrollBarPolicy.ScrollBarAlwaysOff)
        self.setRenderHints(QPainter.RenderHint.Antialiasing | QPainter.RenderHint.TextAntialiasing)
        self.setAcceptDrops(True)
        self.setMinimumSize(300, 175)

        self.scene().addRect(self.scene().sceneRect(), QPen(Qt.PenStyle.NoPen), QColor("#F4EFE6")).setZValue(-2)
        x, y = CONDUCTOR
        circle = self.scene().addEllipse(_CIRCLE.translated(x, y), QPen(Qt.PenStyle.NoPen), QColor("#3A3A3A"))
        circle.setZValue(-1)
        self._conductor = self.scene().addSimpleText("", conductor_font())
        self._conductor.setBrush(QColor("white"))
        self._audience = self.scene().addSimpleText("", style.font(12))
        self._audience.setBrush(QColor("#8A8070"))
        for item in (self._conductor, self._audience):
            item.setZValue(-1)

        self.retranslate()
        session.changed.connect(self.show_chairs)
        self.show_chairs()

    def retranslate(self) -> None:
        self._conductor.setText(tr(texts.STAGE_CONDUCTOR))
        self._audience.setText(tr(texts.STAGE_AUDIENCE))
        for item, centre_y in ((self._conductor, CONDUCTOR[1]), (self._audience, 684)):
            size = item.boundingRect()
            item.setPos(CONDUCTOR[0] - size.width() / 2, centre_y - size.height() / 2)

    def show_chairs(self) -> None:
        """Makes the stage match the arrangement; chairs that stay keep their item."""
        current = {chair.id for chair in self._session.chairs}
        for chair_id in self._chairs.keys() - current:
            self.scene().removeItem(self._chairs.pop(chair_id))
        for chair in self._session.chairs:
            item = self._chairs.get(chair.id)
            if item is None:
                item = self._chairs[chair.id] = ChairItem(self._session, chair.id)
                self.scene().addItem(item)
            item.show_chair(chair)

    def chair_item(self, chair_id: UUID) -> ChairItem:
        return self._chairs[chair_id]

    def _chair_at(self, position) -> ChairItem | None:
        """The chair at a position in the view, if there is one."""
        point = self.mapToScene(position)
        found = self.scene().items(point)
        return next((i for i in found if isinstance(i, ChairItem) and i.contains(i.mapFromScene(point))), None)

    def resizeEvent(self, event) -> None:
        super().resizeEvent(event)
        self.fitInView(self.sceneRect(), Qt.AspectRatioMode.KeepAspectRatio)

    def wheelEvent(self, event) -> None:
        event.ignore()  # the stage always fits; there is nothing to scroll

    # --- The context menu of a chair ---

    def contextMenuEvent(self, event) -> None:
        item = self._chair_at(event.pos())
        if item:
            menu = self.chair_menu(item.chair_id)
            menu.exec(event.globalPos())
            menu.deleteLater()

    def chair_menu(self, chair_id: UUID) -> QMenu:
        menu = QMenu(self)
        clear = menu.addAction(tr(texts.CHAIR_CLEAR), lambda: self._session.clear_chair(chair_id))
        clear.setEnabled(self._session.chair(chair_id).musician_id is not None)
        menu.addAction(tr(texts.CHAIR_REMOVE), lambda: self._session.remove_chair(chair_id))
        return menu

    # --- Dropping a musician on a chair ---

    def dragEnterEvent(self, event) -> None:
        event.setAccepted(event.mimeData().hasFormat(MUSICIAN_MIME_TYPE))

    def dragMoveEvent(self, event) -> None:
        possible = event.mimeData().hasFormat(MUSICIAN_MIME_TYPE) and self._chair_at(event.position().toPoint())
        event.setAccepted(bool(possible))

    def dragLeaveEvent(self, event) -> None:
        event.accept()

    def dropEvent(self, event) -> None:
        item = self._chair_at(event.position().toPoint())
        if item and event.mimeData().hasFormat(MUSICIAN_MIME_TYPE):
            musician_id = UUID(bytes=event.mimeData().data(MUSICIAN_MIME_TYPE).data())
            self._session.seat(musician_id, item.chair_id)
            event.acceptProposedAction()

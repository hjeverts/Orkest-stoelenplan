# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The seating plan and the member list as a PDF, with sharp text at every size."""

from collections.abc import Sequence

from PyQt6.QtCore import QBuffer, QDate, QIODevice, QLocale, QMarginsF, QPointF, QRectF, Qt
from PyQt6.QtGui import (
    QColor,
    QFont,
    QFontDatabase,
    QFontInfo,
    QFontMetricsF,
    QPageLayout,
    QPageSize,
    QPainter,
    QPdfWriter,
    QPen,
)
from PyQt6.QtWidgets import QGraphicsScene

from .. import texts
from ..i18n import current_language, tr
from ..session import MemberListEntry
from . import style

# A4, in points (1/72 inch). All sizes below are in points too.
_LONG, _SHORT = 842, 595

_GREY = QColor("#666666")

# The first of these that is on this computer is used for the member list.
_MONOSPACE_FONTS = ("DejaVu Sans Mono", "Liberation Mono", "Noto Sans Mono", "Consolas", "Menlo", "Courier New")


class _Pdf:
    """A PDF being written in memory; ``painter`` draws in points from the top left corner."""

    def __init__(self, title: str, orientation: QPageLayout.Orientation) -> None:
        self._buffer = QBuffer()
        self._buffer.open(QIODevice.OpenModeFlag.WriteOnly)
        self._writer = QPdfWriter(self._buffer)
        self._writer.setTitle(title)
        self._writer.setCreator("Orchestra Seating Plan")
        self._writer.setPageSize(QPageSize(QPageSize.PageSizeId.A4))
        self._writer.setPageOrientation(orientation)
        self._writer.setPageMargins(QMarginsF(0, 0, 0, 0))
        self._writer.setResolution(1200)
        self.painter = QPainter(self._writer)
        self.painter.scale(1200 / 72, 1200 / 72)

    def new_page(self) -> None:
        self._writer.newPage()

    def text(self, x: float, baseline: float, text: str, font: QFont, color: QColor, width: float) -> None:
        """One line of text, shortened with "…" if it is wider than ``width``."""
        self.painter.setFont(font)
        self.painter.setPen(color)
        metrics = QFontMetricsF(font)
        # elidedText can be a little stricter than the width measured for the same text.
        if metrics.horizontalAdvance(text) > width:
            text = metrics.elidedText(text, Qt.TextElideMode.ElideRight, width)
        self.painter.drawText(QPointF(x, baseline), text)

    def finish(self) -> bytes:
        self.painter.end()
        return self._buffer.data().data()


def _today() -> str:
    return QLocale(current_language()).toString(QDate.currentDate(), tr(texts.DATE_FORMAT))


def seating_plan(scene: QGraphicsScene, title: str, caption: str) -> bytes:
    """The stage as shown on screen, on an A4 page (landscape)."""
    margin, title_size, footer_size = 36, 20, 10
    black = QColor("black")
    pdf = _Pdf(title, QPageLayout.Orientation.Landscape)
    width = _LONG - 2 * margin
    pdf.text(margin, margin + title_size, title, style.font(title_size, QFont.Weight.DemiBold), black, width)

    # As large as possible, centred, between the title and the footer.
    top = margin + title_size + 14
    area = QRectF(margin, top, width, _SHORT - margin - footer_size - 10 - top)
    stage = scene.sceneRect()
    size = stage.size().scaled(area.size(), Qt.AspectRatioMode.KeepAspectRatio)
    target = QRectF(QPointF(area.center().x() - size.width() / 2, top), size)
    scene.render(pdf.painter, target, stage)

    footer = f"{caption} · {_today()}"
    pdf.text(margin, _SHORT - margin, footer, style.font(footer_size), QColor("#555555"), width)
    return pdf.finish()


def member_list(entries: Sequence[MemberListEntry], arrangement_name: str) -> bytes:
    """All musicians with number, instrument, part and name, on A4 pages (portrait)."""
    margin, title_size, text_size, footer_size = 50, 18, 10, 9
    line_height, gap = text_size * 1.4, 12
    width = _SHORT - 2 * margin
    black = QColor("black")
    title = tr(texts.MEMBER_LIST_TITLE, arrangement_name).strip()
    text_font, footer_font = _monospace(text_size), _monospace(footer_size)
    header_font, title_font = _monospace(text_size, bold=True), _monospace(title_size, bold=True)

    # Each column as wide as its longest text, but the instrument and part leave room for the name.
    header = ("#", tr(texts.COMMON_INSTRUMENT), tr(texts.MEMBER_LIST_PART), tr(texts.COMMON_NAME))
    rows = [(str(number), e.instrument, e.part, e.name) for number, e in enumerate(entries, 1)]
    text_metrics, header_metrics = QFontMetricsF(text_font), QFontMetricsF(header_font)
    widths = [
        min(
            limit,
            max([header_metrics.horizontalAdvance(header[i])] + [text_metrics.horizontalAdvance(r[i]) for r in rows]),
        )
        for i, limit in enumerate((40, 125, 80))
    ]
    lefts = [margin]
    for column in widths:
        lefts.append(lefts[-1] + column + gap)
    widths.append(margin + width - lefts[-1])

    table_top = margin + title_size + 24
    table_bottom = _LONG - margin - footer_size - 12
    lines_per_page = int((table_bottom - table_top) / line_height) - 1
    pages = max(1, -(-len(rows) // lines_per_page))

    pdf = _Pdf(title, QPageLayout.Orientation.Portrait)
    for page in range(pages):
        if page:
            pdf.new_page()
        pdf.text(margin, margin + title_size, title, title_font, black, width)
        y = table_top
        for left, column, text in zip(lefts, widths, header, strict=True):
            pdf.text(left, y, text, header_font, black, column + 1)
        pdf.painter.setPen(QPen(QColor("#BBBBBB"), 0.5))
        pdf.painter.drawLine(QPointF(margin, y + 5), QPointF(margin + width, y + 5))

        y += 4
        first = page * lines_per_page
        for index, row in enumerate(rows[first : first + lines_per_page], first):
            y += line_height
            if index % 2:
                # A light background on every other line, so a line is easy to follow.
                stripe = QRectF(margin - 4, y - text_size - 2, width + 8, line_height)
                pdf.painter.fillRect(stripe, QColor("#F0F0F0"))
            number_left = lefts[0] + widths[0] - text_metrics.horizontalAdvance(row[0])
            pdf.text(number_left, y, row[0], text_font, black, widths[0] + 1)
            for left, column, text in zip(lefts[1:], widths[1:], row[1:], strict=True):
                pdf.text(left, y, text, text_font, black, column + 1)
        if not rows:
            pdf.text(margin, y + line_height, tr(texts.MEMBER_LIST_EMPTY), text_font, _GREY, width)

        bottom = _LONG - margin
        page_text = tr(texts.MEMBER_LIST_PAGE, page + 1, pages)
        page_width = QFontMetricsF(footer_font).horizontalAdvance(page_text)
        footer = tr(texts.MEMBER_LIST_FOOTER, len(rows), _today())
        pdf.text(margin, bottom, footer, footer_font, _GREY, width - page_width - gap)
        pdf.text(margin + width - page_width, bottom, page_text, footer_font, _GREY, page_width + 1)
    return pdf.finish()


def _monospace(size: int, bold: bool = False) -> QFont:
    available = QFontDatabase.families()
    name = next((f for f in _MONOSPACE_FONTS if f in available and QFontInfo(QFont(f)).fixedPitch()), None)
    font = QFont(name) if name else QFontDatabase.systemFont(QFontDatabase.SystemFont.FixedFont)
    font.setPixelSize(size)
    font.setBold(bold)
    font.setHintingPreference(QFont.HintingPreference.PreferNoHinting)
    return font

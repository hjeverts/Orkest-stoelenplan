# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Fonts and colours."""

from pathlib import Path

from PyQt6.QtGui import QColor, QFont, QFontDatabase, QIcon

ASSETS = Path(__file__).parents[1] / "assets"

FONT_FAMILY = "Inter"


def load_fonts() -> None:
    """Makes the font that comes with the app available, so it looks the same everywhere."""
    for file in sorted(ASSETS.glob("*.ttf")):
        QFontDatabase.addApplicationFont(str(file))


def font(size: int, weight: QFont.Weight = QFont.Weight.Normal) -> QFont:
    """The font of the app; the size is in pixels."""
    result = QFont(FONT_FAMILY)
    result.setPixelSize(size)
    result.setWeight(weight)
    # The stage is drawn at every size; without hinting the text keeps its width.
    result.setHintingPreference(QFont.HintingPreference.PreferNoHinting)
    # Inter replaces characters depending on their neighbours, such as "-" between digits. That makes
    # copying and searching in a PDF go wrong, and "->" in a name would become an arrow.
    result.setFeature(QFont.Tag("calt"), 0)
    return result


def icon() -> QIcon:
    return QIcon(str(ASSETS / "icon.png"))


def instrument_color(value: str) -> QColor:
    """The colour of an instrument; an unusable value becomes grey."""
    color = QColor.fromString(value)
    return color if color.isValid() else QColor("#DDDDDD")

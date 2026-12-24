# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Starts the app: ``orkest-stoelenplan`` or ``python -m orchestra_seating``."""

import sys

from PyQt6.QtWidgets import QApplication

from orchestra_seating import __version__
from orchestra_seating.main_window import MainWindow


def main() -> int:
    app = QApplication(sys.argv)
    app.setApplicationName("OrkestStoelenplan")
    app.setApplicationVersion(__version__)
    # The Wayland app id and X11 window class; the same as in the .desktop file.
    app.setDesktopFileName("orkest-stoelenplan")

    window = MainWindow()
    window.show()
    return app.exec()


if __name__ == "__main__":
    sys.exit(main())

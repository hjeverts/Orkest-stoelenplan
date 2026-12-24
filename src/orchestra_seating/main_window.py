# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The main window; still empty, the stage and the panels follow."""

from PyQt6.QtWidgets import QMainWindow


class MainWindow(QMainWindow):
    def __init__(self) -> None:
        super().__init__()
        # The product name, the same in every language.
        self.setWindowTitle("Orkest stoelenplan")
        self.setMinimumSize(900, 600)
        self.resize(1400, 850)

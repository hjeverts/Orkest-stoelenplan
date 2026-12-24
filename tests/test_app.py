# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
import subprocess
import sys

from orchestra_seating import __version__
from orchestra_seating.main_window import MainWindow


def test_main_window_opens(qtbot):
    window = MainWindow()
    qtbot.addWidget(window)
    with qtbot.waitExposed(window):
        window.show()

    assert window.windowTitle() == "Orkest stoelenplan"
    assert (window.minimumWidth(), window.minimumHeight()) == (900, 600)


def test_app_starts_and_stops():
    """The real entry point, in its own process because an app can only have one QApplication."""
    code = (
        "import sys\n"
        "from PyQt6.QtCore import QTimer\n"
        "from orchestra_seating import __main__, main_window\n"
        "class Window(main_window.MainWindow):\n"
        "    def showEvent(self, event):\n"
        "        super().showEvent(event)\n"
        "        QTimer.singleShot(0, self.close)\n"
        "main_window.MainWindow = Window\n"
        "sys.exit(__main__.main())\n"
    )
    result = subprocess.run([sys.executable, "-c", code], capture_output=True, text=True, timeout=30)
    assert result.returncode == 0, result.stderr


def test_version_is_the_project_version():
    assert __version__.startswith("2.")

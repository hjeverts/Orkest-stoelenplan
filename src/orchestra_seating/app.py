# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Starts the app: settings, language, data and the main window."""

import sys
from pathlib import Path

from PyQt6.QtCore import QLibraryInfo, QLocale, QStandardPaths, QTimer, QTranslator
from PyQt6.QtWidgets import QApplication

from . import __version__, i18n
from .session import Session
from .settings import FILE_NAME, Settings
from .storage.old_folder import find_data_folder
from .storage.store import JsonFileStore
from .ui import style
from .ui.main_window import MainWindow
from .updates import Updates


def data_folder() -> Path:
    """Local data and settings; the first time, the data of version 1.x is copied to it."""
    location = QStandardPaths.writableLocation(QStandardPaths.StandardLocation.GenericDataLocation)
    return find_data_folder(Path(location))


def set_up(app: QApplication) -> None:
    """What the windows need from the application."""
    style.load_fonts()
    app.setFont(style.font(14))
    app.setWindowIcon(style.icon())


class LanguageSwitcher:
    """Switches the language of the app, including the texts of Qt itself (e.g. file dialogs)."""

    def __init__(self, app: QApplication) -> None:
        self._app = app
        self._translator = QTranslator(app)

    def switch(self, code: str) -> None:
        i18n.set_language(code)
        self._app.removeTranslator(self._translator)
        folder = QLibraryInfo.path(QLibraryInfo.LibraryPath.TranslationsPath)
        if self._translator.load(QLocale(i18n.current_language()), "qtbase", "_", folder):
            self._app.installTranslator(self._translator)


def run(folder: Path | None = None) -> int:
    """Runs the app until the window is closed; ``folder`` is where the data is."""
    app = QApplication(sys.argv)
    app.setApplicationName("OrchestraSeatingPlan")
    app.setApplicationVersion(__version__)
    # The Wayland app id: the name of the .desktop file. The X11 window class is the name above.
    app.setDesktopFileName("orchestra-seating-plan")
    set_up(app)

    folder = folder or data_folder()
    settings_path = folder / FILE_NAME
    settings = Settings.load(settings_path)
    switcher = LanguageSwitcher(app)
    switcher.switch(i18n.start_language(settings.language, QLocale.system().name()))

    def choose_language(code: str) -> None:
        switcher.switch(code)
        settings.language = code
        settings.save(settings_path)

    store = JsonFileStore(folder)
    session = Session(store)
    updates = Updates(settings, lambda: settings.save(settings_path))
    window = MainWindow(session, choose_language, updates)
    window.show()
    # Data of version 1.2 and earlier is converted first, once the window is there.
    QTimer.singleShot(0, lambda: session.load(store.migrate))
    QTimer.singleShot(0, updates.start)
    return app.exec()

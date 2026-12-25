# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Looking for a new version, with a web server on this computer in the place of GitHub."""

import threading
from datetime import date
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

import pytest
from PyQt6.QtGui import QDesktopServices
from PyQt6.QtWidgets import QApplication, QLabel, QPushButton

from orchestra_seating import i18n
from orchestra_seating.settings import Settings
from orchestra_seating.ui.main_window import MainWindow
from orchestra_seating.ui.updates import UpdatesDialog
from orchestra_seating.updates import Updates, UpdateState, is_newer, version_from_address

TODAY = date.today().isoformat()


@pytest.fixture
def server():
    """Sends …/latest on to the release in ``latest``, like GitHub does."""

    class Handler(BaseHTTPRequestHandler):
        def do_HEAD(self):
            self.server.requests.append(self.path)
            if self.path == "/releases/latest" and self.server.latest:
                self.send_response(302)
                self.send_header("Location", f"/releases/tag/{self.server.latest}")
            else:
                self.send_response(200 if self.path.startswith("/releases/tag/") else 404)
            self.end_headers()

        def log_message(self, *args):
            pass

    server = ThreadingHTTPServer(("127.0.0.1", 0), Handler)
    server.latest, server.requests = "v2.2.0", []
    threading.Thread(target=server.serve_forever, args=(0.01,), daemon=True).start()
    yield server
    server.shutdown()
    server.server_close()


@pytest.fixture
def make(qapp, server):
    def make(**settings):
        settings = Settings(**settings)
        saved = []
        updates = Updates(
            settings,
            lambda: saved.append(settings.last_update_check),
            current="2.1.0",
            address=f"http://127.0.0.1:{server.server_port}/releases/latest",
        )
        updates.settings, updates.saved = settings, saved
        return updates

    return make


def wait(qtbot, updates, state):
    qtbot.waitUntil(lambda: updates.state is state, timeout=5000)


@pytest.mark.parametrize(
    ("new", "old", "newer"),
    [
        ("2.1.0", "2.0.0", True),
        ("2.10.0", "2.9.1", True),
        ("2.1.0", "2.1.0b1", True),
        ("2.1.0", "2.1.0.dev0", True),
        ("2.1.0rc1", "2.1.0b2", True),
        ("2.1", "2.1.0", False),
        ("2.0.0", "2.1.0b1", False),
        ("2.0.0", "2.0.0", False),
        ("nonsense", "2.0.0", False),
    ],
)
def test_comparing_versions(new, old, newer):
    assert is_newer(new, old) == newer


def test_version_from_address():
    start = "https://github.com/hjeverts/orchestra-seating-plan/releases"
    assert version_from_address(f"{start}/tag/v2.1.0") == "2.1.0"
    for other in ("", "/latest", "/tag/2.1.0", "/tag/vnext", "/tag/v2.1.0/x"):
        assert version_from_address(start + other) is None


def test_nothing_is_sent_before_the_user_agrees(make, server, qtbot):
    updates = make()
    updates.start()
    assert (updates.ask, updates.state, server.requests) == (True, UpdateState.UNKNOWN, [])
    updates.set_automatic(False)
    updates.start()
    qtbot.wait(50)
    assert (updates.ask, updates.settings.check_updates, server.requests) == (False, False, [])


def test_checking_once_a_day(make, server, qtbot):
    updates = make(check_updates=True, last_update_check="2026-01-01")
    updates.start()
    wait(qtbot, updates, UpdateState.NEWER)
    assert (updates.latest, updates.announce, updates.saved) == ("2.2.0", True, [TODAY])
    assert server.requests == ["/releases/latest", "/releases/tag/v2.2.0"]

    again = make(check_updates=True, last_update_check=TODAY)
    again.start()
    qtbot.wait(50)
    assert (again.state, len(server.requests)) == (UpdateState.UNKNOWN, 2)


@pytest.mark.parametrize("latest", ["v2.1.0", "v2.0.0"])
def test_no_newer_version(make, server, qtbot, latest):
    server.latest = latest
    updates = make(check_updates=True)
    updates.start()
    wait(qtbot, updates, UpdateState.LATEST)
    assert not updates.announce


@pytest.mark.parametrize("latest", [None, "vnext"])
def test_an_unusable_answer_is_a_failure_and_tried_again_next_time(make, server, qtbot, latest):
    server.latest = latest
    updates = make(check_updates=True)
    updates.start()
    wait(qtbot, updates, UpdateState.FAILED)
    assert (updates.announce, updates.saved) == (False, [])


def test_without_a_connection(make, server, qtbot):
    updates = make(check_updates=True)
    updates._address = "http://127.0.0.1:1/releases/latest"
    updates.start()
    wait(qtbot, updates, UpdateState.FAILED)
    assert updates.saved == []


def test_skipping_a_version(make, server, qtbot):
    updates = make(check_updates=True)
    updates.start()
    wait(qtbot, updates, UpdateState.NEWER)
    updates.skip()
    assert (updates.announce, updates.settings.skipped_version) == (False, "2.2.0")
    server.latest = "v2.3.0"
    updates.check()
    wait(qtbot, updates, UpdateState.NEWER)
    assert updates.announce


def visible_buttons(widget):
    return [b.text() for b in widget.findChildren(QPushButton) if b.isVisible()]


def test_bar_in_the_main_window(make, session, qtbot, monkeypatch):
    updates = make()
    window = MainWindow(session, updates=updates)
    qtbot.addWidget(window)
    window.show()
    assert not window.update_bar.isVisible()
    updates.start()
    assert window.update_bar.text.text().startswith("May the app look for a new version")
    assert visible_buttons(window.update_bar) == ["Yes", "No"]
    window.update_bar.yes.click()
    wait(qtbot, updates, UpdateState.NEWER)
    assert window.update_bar.text.text() == "Version 2.2.0 is available. You have version 2.1.0."
    assert visible_buttons(window.update_bar) == ["Download…", "Later", "Skip this version"]
    window.switch_language("nl")
    assert window.update_bar.text.text() == "Versie 2.2.0 is beschikbaar. Je hebt versie 2.1.0."

    opened = []
    monkeypatch.setattr(QDesktopServices, "openUrl", lambda url: opened.append(url.toString()))
    window.update_bar.download.click()
    assert opened == [updates._address]
    window.update_bar.later.click()
    assert not window.update_bar.isVisible()


def test_window_with_the_settings(make, server, qtbot):
    updates = make(check_updates=False)
    dialog = UpdatesDialog(None, updates)
    qtbot.addWidget(dialog)
    dialog.show()
    assert not dialog.automatic.isChecked()
    dialog.check.click()
    assert (dialog.message.text(), dialog.check.isEnabled()) == ("Checking…", False)
    wait(qtbot, updates, UpdateState.NEWER)
    assert dialog.message.text().startswith("Version 2.2.0 is available.")
    assert dialog.download.isVisible() and dialog.check.isEnabled()
    dialog.automatic.click()
    assert updates.settings.check_updates is True
    server.latest = None
    dialog.check.click()
    wait(qtbot, updates, UpdateState.FAILED)
    assert dialog.message.text() == "Checking failed. Is there an internet connection?"


@pytest.mark.parametrize("language", ["en", "nl", "de"])
def test_texts_fit(make, session, qtbot, language):
    i18n.set_language(language)
    updates = make()
    window = MainWindow(session, updates=updates)
    window.resize(900, 600)
    dialog = UpdatesDialog(None, updates)
    for widget in (window, dialog):
        qtbot.addWidget(widget)
        widget.show()

    def check_fit():
        QApplication.processEvents()
        for widget in (window.update_bar, dialog):
            for part in widget.findChildren((QPushButton, QLabel)):
                if part.isVisible():
                    needed = part.heightForWidth(part.width()) if part.hasHeightForWidth() else part.sizeHint().height()
                    assert part.height() >= needed, part.text()
                    assert part.width() >= part.minimumSizeHint().width(), part.text()
        assert (window.width(), window.height()) == (900, 600)

    updates.start()
    check_fit()
    updates.set_automatic(True)
    updates.latest = "2.10.10"
    for state in UpdateState:
        updates._set_state(state)
        check_fit()

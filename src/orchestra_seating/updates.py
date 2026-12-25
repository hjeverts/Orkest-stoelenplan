# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Looks on GitHub for a newer version of the app, if the user agreed to that.

The app only tells that there is one and opens the download page; it does not replace itself. The
only thing GitHub gets to know is that someone asked for the latest version.
"""

import re
from collections.abc import Callable
from datetime import date
from enum import Enum, auto

from PyQt6.QtCore import QObject, QUrl, pyqtSignal
from PyQt6.QtGui import QDesktopServices

from . import __version__
from .settings import Settings

#: GitHub sends this address on to the latest release that is not a test version (…/releases/tag/v2.0.0).
LATEST_RELEASE = "https://github.com/hjeverts/orchestra-seating-plan/releases/latest"

_VERSION = re.compile(r"(\d{1,6}(?:\.\d{1,6}){1,3})(?:\.?(dev|a|b|rc)(\d{1,6}))?")
_STAGES = ("dev", "a", "b", "rc", None)


class UpdateState(Enum):
    UNKNOWN = auto()
    CHECKING = auto()
    LATEST = auto()
    NEWER = auto()
    FAILED = auto()


def _sort_key(version: str) -> tuple | None:
    match = _VERSION.fullmatch(version)
    if not match:
        return None
    numbers = [int(n) for n in match[1].split(".")]
    return (*numbers, *[0] * (4 - len(numbers)), _STAGES.index(match[2]), int(match[3] or 0))


def is_newer(version: str, than: str) -> bool:
    new, old = _sort_key(version), _sort_key(than)
    return new is not None and old is not None and new > old


def version_from_address(address: str) -> str | None:
    """The version in …/releases/tag/v2.0.0; None if it is another address."""
    match = re.search(r"/releases/tag/v([^/?#]+)$", address)
    return match[1] if match and _sort_key(match[1]) else None


class Updates(QObject):
    #: Something to show has changed.
    changed = pyqtSignal()

    def __init__(
        self,
        settings: Settings,
        save: Callable[[], None] = lambda: None,
        current: str = __version__,
        address: str = LATEST_RELEASE,
    ) -> None:
        super().__init__()
        self._settings = settings
        self._save = save
        self._address = address
        self._network = None
        self._closed = False
        self.current = current
        self.latest: str | None = None
        self.state = UpdateState.UNKNOWN
        #: Whether to ask the user if the app may look for updates by itself.
        self.ask = False

    @property
    def automatic(self) -> bool:
        return self._settings.check_updates is True

    @property
    def announce(self) -> bool:
        """Whether to tell about a new version in the main window."""
        return self.state is UpdateState.NEWER and not self._closed and self.latest != self._settings.skipped_version

    def start(self) -> None:
        """When the app starts: ask for permission the first time, later check at most once a day."""
        if self._settings.check_updates is None:
            self.ask = True
            self.changed.emit()
        elif self.automatic and self._settings.last_update_check != date.today().isoformat():
            self.check()

    def set_automatic(self, automatic: bool) -> None:
        self.ask = False
        self._settings.check_updates = automatic
        self._save()
        self.changed.emit()

    def check(self) -> None:
        if self.state is UpdateState.CHECKING:
            return
        self._set_state(UpdateState.CHECKING)
        try:
            # Only loaded when needed: without the network part the rest of the app must still work.
            from PyQt6.QtNetwork import QNetworkAccessManager, QNetworkRequest
        except ImportError:
            self._set_state(UpdateState.FAILED)
            return
        if self._network is None:
            self._network = QNetworkAccessManager(self)
        request = QNetworkRequest(QUrl(self._address))
        request.setHeader(QNetworkRequest.KnownHeaders.UserAgentHeader, "OrchestraSeatingPlan")
        request.setTransferTimeout(15_000)
        # Only where the address leads to; the page itself is not needed.
        reply = self._network.head(request)
        reply.finished.connect(lambda: self._finished(reply))

    def _finished(self, reply) -> None:
        ok = reply.error() == reply.NetworkError.NoError
        latest = version_from_address(reply.url().toString()) if ok else None
        reply.deleteLater()
        if latest is None:
            self._set_state(UpdateState.FAILED)
            return
        self.latest = latest
        self._closed = False
        self._settings.last_update_check = date.today().isoformat()
        self._save()
        self._set_state(UpdateState.NEWER if is_newer(latest, self.current) else UpdateState.LATEST)

    def _set_state(self, state: UpdateState) -> None:
        self.state = state
        self.changed.emit()

    def close(self) -> None:
        """Not now: tell about it again another day."""
        self._closed = True
        self.changed.emit()

    def skip(self) -> None:
        """Do not tell about this version any more."""
        self._settings.skipped_version = self.latest
        self._save()
        self.changed.emit()

    def download(self) -> None:
        QDesktopServices.openUrl(QUrl(self._address))

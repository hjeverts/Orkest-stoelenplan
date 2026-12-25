# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""What the user sees of updates: a bar in the main window, and a small window with the settings."""

from collections.abc import Callable

from PyQt6.QtCore import Qt
from PyQt6.QtGui import QFont
from PyQt6.QtWidgets import QCheckBox, QDialog, QHBoxLayout, QLabel, QPushButton, QSizePolicy, QVBoxLayout, QWidget

from .. import texts
from ..i18n import Text, tr
from ..updates import Updates, UpdateState
from . import style


class UpdateBar(QWidget):
    """Asks whether the app may look for updates, or tells about a new version; hidden otherwise."""

    def __init__(self, updates: Updates) -> None:
        super().__init__()
        self._updates = updates
        self.setObjectName("updateBar")
        self.setAttribute(Qt.WidgetAttribute.WA_StyledBackground)
        self.setStyleSheet("#updateBar { background: #FFF3C4; } #updateBar QLabel { color: #222222; }")
        self.text = QLabel()
        self.text.setTextFormat(Qt.TextFormat.PlainText)
        self.text.setWordWrap(True)
        self.yes = self._button(lambda: self._answer(True))
        self.no = self._button(lambda: self._answer(False))
        self.download = self._button(updates.download)
        self.later = self._button(updates.close)
        self.skip = self._button(updates.skip)
        layout = QHBoxLayout(self)
        layout.setContentsMargins(12, 6, 12, 6)
        layout.addWidget(self.text, 1)
        for button in (self.yes, self.no, self.download, self.later, self.skip):
            layout.addWidget(button)
        updates.changed.connect(self.refresh)
        self.refresh()

    def _button(self, action: Callable[[], object]) -> QPushButton:
        button = QPushButton()
        button.setAutoDefault(False)
        button.clicked.connect(lambda: action())
        return button

    def _answer(self, automatic: bool) -> None:
        self._updates.set_automatic(automatic)
        if automatic:
            self._updates.check()

    def refresh(self) -> None:
        """Shows what there is to tell, in the current language."""
        ask, announce = self._updates.ask, self._updates.announce
        labels: tuple[tuple[QPushButton, Text], ...] = (
            (self.yes, texts.UPDATES_YES),
            (self.no, texts.UPDATES_NO),
            (self.download, texts.UPDATES_DOWNLOAD),
            (self.later, texts.UPDATES_LATER),
            (self.skip, texts.UPDATES_SKIP),
        )
        for button, label in labels:
            button.setText(tr(label))
            button.setVisible(ask if button in (self.yes, self.no) else announce and not ask)
        if ask:
            self.text.setText(tr(texts.UPDATES_QUESTION))
        elif announce:
            self.text.setText(tr(texts.UPDATES_AVAILABLE, self._updates.latest, self._updates.current))
        self.setVisible(ask or announce)


class UpdatesDialog(QDialog):
    def __init__(self, parent: QWidget | None, updates: Updates) -> None:
        super().__init__(parent)
        self._updates = updates
        self.setWindowTitle(tr(texts.UPDATES_TITLE))
        self.setMinimumWidth(460)

        version = QLabel(tr(texts.UPDATES_CURRENT, updates.current))
        version.setFont(style.font(16, QFont.Weight.DemiBold))
        self.automatic = QCheckBox(tr(texts.UPDATES_AUTOMATIC))
        self.automatic.setChecked(updates.automatic)
        self.automatic.toggled.connect(updates.set_automatic)
        privacy = QLabel(tr(texts.UPDATES_PRIVACY))
        privacy.setFont(style.font(12))
        self.message = QLabel()
        for label in (privacy, self.message):
            label.setTextFormat(Qt.TextFormat.PlainText)
            label.setWordWrap(True)
        # Room for two lines, so the window does not change when the answer comes.
        self.message.setMinimumHeight(2 * self.message.fontMetrics().lineSpacing())
        self.message.setAlignment(Qt.AlignmentFlag.AlignTop)
        self.message.setSizePolicy(QSizePolicy.Policy.Preferred, QSizePolicy.Policy.MinimumExpanding)

        self.check = QPushButton(tr(texts.UPDATES_CHECK))
        self.check.setDefault(True)
        self.check.clicked.connect(lambda: updates.check())
        self.download = QPushButton(tr(texts.UPDATES_DOWNLOAD))
        self.download.clicked.connect(lambda: updates.download())
        close = QPushButton(tr(texts.COMMON_CLOSE))
        close.clicked.connect(self.reject)
        buttons = QHBoxLayout()
        buttons.addWidget(self.check)
        buttons.addWidget(self.download)
        buttons.addStretch(1)
        buttons.addWidget(close)

        layout = QVBoxLayout(self)
        layout.setContentsMargins(16, 16, 16, 16)
        layout.setSpacing(10)
        layout.addWidget(version)
        layout.addWidget(self.automatic)
        layout.addWidget(privacy)
        layout.addWidget(self.message)
        layout.addLayout(buttons)
        updates.changed.connect(self._refresh)
        self._refresh()

    def _refresh(self) -> None:
        state = self._updates.state
        self.check.setEnabled(state is not UpdateState.CHECKING)
        self.download.setVisible(state is UpdateState.NEWER)
        if state is UpdateState.NEWER:
            message = tr(texts.UPDATES_AVAILABLE, self._updates.latest, self._updates.current)
        elif state is UpdateState.UNKNOWN:
            message = ""
        else:
            message = tr(
                {
                    UpdateState.CHECKING: texts.UPDATES_CHECKING,
                    UpdateState.LATEST: texts.UPDATES_NONE,
                    UpdateState.FAILED: texts.UPDATES_FAILED,
                }[state]
            )
        self.message.setText(message)

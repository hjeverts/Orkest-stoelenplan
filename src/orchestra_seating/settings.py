# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Personal settings of this computer, in ``settings.json`` in the data folder."""

import json
from dataclasses import dataclass
from pathlib import Path

FILE_NAME = "settings.json"


@dataclass
class Settings:
    #: The chosen language ("en", "nl", …); None until the user picks one, so the system language is used.
    language: str | None = None

    @classmethod
    def load(cls, path: Path) -> "Settings":
        """Reads the settings; missing or unreadable settings give the defaults."""
        try:
            language = json.loads(path.read_text(encoding="utf-8-sig"))["language"]
        except (OSError, ValueError, KeyError, TypeError):
            return cls()
        return cls(language if isinstance(language, str) else None)

    def save(self, path: Path) -> None:
        """Saves the settings; a failure is not worth bothering the user about, so it is ignored."""
        try:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(json.dumps({"language": self.language}, indent=2), encoding="utf-8")
        except OSError:
            pass

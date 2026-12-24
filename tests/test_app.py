# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
import shutil
import subprocess
import sys
from pathlib import Path

from orchestra_seating import __version__
from orchestra_seating.app import data_folder


def test_app_starts_and_stops(tmp_path):
    """The real app, in its own process because there can only be one QApplication."""
    (tmp_path / "settings.json").write_text('{"language": "de"}')
    shutil.copytree(Path(__file__).parent / "fixtures/format1", tmp_path, dirs_exist_ok=True)
    code = (
        "import sys\n"
        "from pathlib import Path\n"
        "from PyQt6.QtCore import QTimer\n"
        "from orchestra_seating import app\n"
        "class Window(app.MainWindow):\n"
        "    def showEvent(self, event):\n"
        "        super().showEvent(event)\n"
        "        QTimer.singleShot(200, self.finish)\n"
        "    def finish(self):\n"
        "        print(self.saved.count(), self.save_button.text(), self.message.text())\n"
        "        self.close()\n"
        "app.MainWindow = Window\n"
        "sys.exit(app.run(Path(sys.argv[1])))\n"
    )
    result = subprocess.run(
        [sys.executable, "-X", "utf8", "-c", code, str(tmp_path)],
        capture_output=True,
        encoding="utf-8",
        timeout=30,
    )
    assert result.returncode == 0, result.stderr
    # In the language of the settings, with the data of version 1.2 converted.
    assert result.stdout.startswith("2 Speichern Deine gespeicherten Daten"), result.stdout
    assert (tmp_path / "backup-1.2").is_dir()


def test_data_folder_is_the_one_of_version_1():
    assert data_folder().name == "Orkest.Stoelenplan"


def test_version_is_the_project_version():
    assert __version__.startswith("2.")

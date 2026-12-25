# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Makes the screenshots in docs/screenshots/, in every language, with an orchestra of invented names.

    uv run scripts/screenshots.py              the pictures for the READMEs
    uv run scripts/screenshots.py <folder>     in another folder, with both PDFs to look at

No window appears on the screen, and your own data is not used.
"""

import os
import sys
import tempfile
from pathlib import Path

os.environ["QT_QPA_PLATFORM"] = "offscreen"
os.environ["QT_SCALE_FACTOR"] = "1"

from PyQt6.QtWidgets import QApplication

from orchestra_seating import i18n
from orchestra_seating.app import LanguageSwitcher, set_up
from orchestra_seating.session import Session
from orchestra_seating.storage.store import JsonFileStore
from orchestra_seating.ui import pdf
from orchestra_seating.ui.main_window import MainWindow

MUSICIANS = [
    *(("Anna de Wit", "violin"), ("Bram Kuipers", "violin"), ("Chloé Martin", "violin")),
    *(("Daan Visser", "violin"), ("Eva Jansen", "violin"), ("Femke Bos", "violin")),
    *(("Greta Hofmann", "viola"), ("Hugo Smit", "viola"), ("Iris Mulder", "cello"), ("Jonas Weber", "cello")),
    *(("Karin Peters", "double-bass"), ("Lars Dekker", "flute"), ("Mila Brouwer", "oboe")),
    *(("Noah Schulz", "clarinet"), ("Olivia Meijer", "bassoon"), ("Pieter Vos", "horn")),
    *(("Quinten Bakker", "horn"), ("Rosa Klein", "trumpet"), ("Sem de Jong", "trombone")),
    ("Tess Hendriks", "timpani"),
]


def main() -> None:
    folder = Path(sys.argv[1]) if len(sys.argv) > 1 else None
    pictures = folder or Path(__file__).parents[1] / "docs/screenshots"
    pictures.mkdir(parents=True, exist_ok=True)
    app = QApplication(sys.argv[:1])
    set_up(app)
    switcher = LanguageSwitcher(app)
    for language in i18n.languages():
        switcher.switch(language.code)
        with tempfile.TemporaryDirectory() as data:
            session = Session(JsonFileStore(Path(data)))
            welcome = session.message
            for name, instrument in MUSICIANS:
                session.add_musician(name, instrument)
            session.seat_automatically()
            # Someone without a chair, to show the difference in the list.
            session.add_musician("Uma Fischer", "alto-saxophone")
            session.message = welcome  # not "musician added"
            window = MainWindow(session)
            window.resize(1400, 850)
            window.show()
            app.processEvents()
            picture = pictures / f"main-window.{language.code}.png"
            if not window.grab().save(str(picture)):
                sys.exit(f"Could not write {picture}")
            print(picture)
            if folder:
                plan = pdf.seating_plan(window.stage.scene(), session.name, session.summary())
                (folder / f"seating-plan.{language.code}.pdf").write_bytes(plan)
                members = pdf.member_list(session.member_list(), session.name)
                (folder / f"member-list.{language.code}.pdf").write_bytes(members)
            window.close()


if __name__ == "__main__":
    main()

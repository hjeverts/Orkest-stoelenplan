# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The windows to edit a musician and to manage the instruments, and the PDF buttons."""

import pytest
from PyQt6.QtCore import Qt
from PyQt6.QtTest import QTest
from PyQt6.QtWidgets import QApplication, QComboBox, QLabel, QPushButton

from orchestra_seating import i18n
from orchestra_seating.core.arrangement import Musician
from orchestra_seating.core.instruments import InstrumentGroup
from orchestra_seating.storage.store import JsonFileStore
from orchestra_seating.ui.edit_musician import EditMusicianDialog
from orchestra_seating.ui.main_window import MainWindow, suggested_file_name
from orchestra_seating.ui.manage_instruments import ManageInstrumentsDialog
from orchestra_seating.ui.widgets import ElidedLabel


@pytest.fixture
def window(qtbot, session):
    window = MainWindow(session)
    qtbot.addWidget(window)
    window.show()
    return window


@pytest.fixture
def manage(qtbot, session):
    dialog = ManageInstrumentsDialog(None, session)
    qtbot.addWidget(dialog)
    dialog.show()
    return dialog


def button(parent, text):
    return next(b for b in parent.findChildren(QPushButton) if b.text() == text)


# --- Editing a musician ---


def test_double_click_edits_a_musician(window, session, monkeypatch):
    session.add_musician("Anna", "violin")

    def fill_in(dialog):
        assert (dialog.name.text(), dialog.instrument.currentText()) == ("Anna", "Violin")
        dialog.name.setText("  Anna de Wit ")
        dialog.instrument.setCurrentIndex(dialog.instrument.findData("harp"))
        dialog.save_button.click()
        return dialog.result()

    monkeypatch.setattr(EditMusicianDialog, "exec", fill_in)
    position = window.musicians.visualItemRect(window.musicians.item(0)).center()
    QTest.mouseClick(window.musicians.viewport(), Qt.MouseButton.LeftButton, pos=position)
    QTest.mouseDClick(window.musicians.viewport(), Qt.MouseButton.LeftButton, pos=position)
    assert [(m.name, m.instrument_id) for m in session.musicians] == [("Anna de Wit", "harp")]
    assert window.musicians.item(0).text() == "Anna de Wit"

    monkeypatch.setattr(EditMusicianDialog, "exec", lambda dialog: 0)
    window.musicians.musician_menu(session.musicians[0].id).actions()[0].trigger()
    assert session.musicians[0].name == "Anna de Wit"


def test_a_musician_needs_a_name_and_a_known_instrument(qtbot, session):
    dialog = EditMusicianDialog(None, Musician(name="Anna", instrument_id="theremin"), session.catalog)
    qtbot.addWidget(dialog)
    assert not dialog.save_button.isEnabled()
    dialog.instrument.setCurrentIndex(0)
    assert dialog.save_button.isEnabled()
    dialog.name.setText("  ")
    assert not dialog.save_button.isEnabled()


# --- Managing instruments ---


def test_adding_and_removing_an_instrument(window, manage, session, store):
    first_color = manage.color.currentData()
    assert not manage.add_button.isEnabled()
    QTest.keyClicks(manage.name, "Ukulele")
    manage.group.setCurrentIndex(manage.group.findData(InstrumentGroup.STRINGS))
    QTest.keyClick(manage.name, Qt.Key.Key_Return)

    [ukulele] = session.catalog.custom
    assert (ukulele.name, ukulele.abbreviation, ukulele.group) == ("Ukulele", "Ukul", InstrumentGroup.STRINGS)
    assert ukulele.color == first_color != manage.color.currentData()
    assert manage.message.text() == "“Ukulele” added."
    assert (manage.name.text(), manage.isVisible()) == ("", True)
    assert store.custom_instruments() == [ukulele]
    assert window.chair_instrument.findData(ukulele.id) >= 0

    session.add_chair(ukulele.id, "")
    manage.findChild(QPushButton, ukulele.id).click()
    assert manage.message.text() == "“Ukulele” is still used by a chair or musician in this arrangement."
    session.remove_chair(session.chairs[-1].id)
    manage.findChild(QPushButton, ukulele.id).click()
    QApplication.processEvents()
    assert manage.message.text() == "“Ukulele” removed."
    assert store.custom_instruments() == session.catalog.custom == []
    assert window.chair_instrument.findData(ukulele.id) == -1

    # Undo brings back the chair, and with it the instrument.
    session.undo()
    assert session.catalog.name(session.chairs[-1].instrument_id) == "Ukulele"
    assert store.custom_instruments() == [ukulele]


def test_an_instrument_that_exists_is_not_added_again(manage, session):
    i18n.set_language("nl")
    manage.name.setText(" viool ")
    manage.abbreviation.setText("V")
    manage.add_button.click()
    assert manage.message.text() == 'Er bestaat al een instrument "viool".'
    assert (session.catalog.custom, manage.name.text()) == ([], " viool ")


def test_failure_to_save_the_instruments_is_shown(manage, session, tmp_path):
    (tmp_path / "file").write_text("")
    session._store = JsonFileStore(tmp_path / "file")
    manage.name.setText("Ukulele")
    manage.add_button.click()
    assert manage.message.text().startswith("Saving the instruments failed: ")


@pytest.mark.parametrize("language", ["en", "nl", "de"])
def test_texts_fit(qtbot, session, language):
    i18n.set_language(language)
    session.add_instrument("A custom instrument with a very long name " * 3, "WWWWWW", InstrumentGroup.OTHER, "#A9CCE8")
    manage = ManageInstrumentsDialog(None, session)
    edit = EditMusicianDialog(None, Musician(name="Anna", instrument_id="mallets"), session.catalog)
    for dialog in (manage, edit):
        qtbot.addWidget(dialog)
        dialog.resize(dialog.minimumSize())
        dialog.show()
        QApplication.processEvents()
        cut_off = [
            w.text() if not isinstance(w, QComboBox) else w.currentText()
            for w in dialog.findChildren((QPushButton, QLabel, QComboBox))
            if not isinstance(w, ElidedLabel)
            and w is not edit.instrument
            and (w.width() < w.minimumSizeHint().width() or w.height() < w.minimumSizeHint().height())
        ]
        assert cut_off == []
    assert manage.list.widget().width() <= manage.list.viewport().width()


# --- The PDF buttons ---


@pytest.mark.parametrize(
    ("label", "suggestion", "message"),
    [
        ("PDF…", "Spring 1-2.pdf", "Seating plan saved as PDF “out.pdf”."),
        ("Member list…", "Member list Spring 1-2.pdf", "Member list saved as PDF “out.pdf”."),
    ],
)
def test_saving_a_pdf(window, session, tmp_path, monkeypatch, label, suggestion, message):
    session.name = "Spring 1/2 "
    asked = []

    def answer(title, file_type, name, extension):
        asked.append(suggested_file_name(name, f".{extension}"))
        return target

    monkeypatch.setattr(window, "_ask_path", answer)
    target = tmp_path / "out.pdf"
    button(window, label).click()
    assert asked == [suggestion]
    assert target.read_bytes().startswith(b"%PDF-")
    assert window.message.text() == message

    target = tmp_path / "missing" / "out.pdf"
    button(window, label).click()
    assert window.message.text().startswith("Creating the PDF failed: ")

    target = None
    button(window, label).click()

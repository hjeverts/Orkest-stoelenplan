# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""The main window, used as a user would: with the mouse and the keyboard."""

import pytest
from PyQt6.QtCore import QPoint, QPointF, Qt
from PyQt6.QtGui import QDragEnterEvent, QDragMoveEvent, QDropEvent, QFontMetricsF
from PyQt6.QtTest import QTest
from PyQt6.QtWidgets import QApplication, QComboBox, QLabel, QMessageBox, QPushButton

from orchestra_seating.core.arrangement import Arrangement, Chair
from orchestra_seating.core.standard_arrangements import OrchestraType
from orchestra_seating.storage import seating_file
from orchestra_seating.ui import stage
from orchestra_seating.ui.main_window import MainWindow, suggested_file_name
from orchestra_seating.ui.stage import TEXT_WIDTH, wrap_name
from orchestra_seating.ui.widgets import ElidedLabel

LANGUAGES = ["en", "nl", "de"]
LEFT = Qt.MouseButton.LeftButton


@pytest.fixture
def window(qtbot, session):
    window = MainWindow(session)
    qtbot.addWidget(window)
    with qtbot.waitExposed(window):
        window.show()
    window.activateWindow()
    return window


def position(window, chair):
    """Where a chair is in the view of the stage."""
    return window.stage.mapFromScene(QPointF(chair.x, chair.y))


def drag(window, start, end):
    viewport = window.stage.viewport()
    QTest.mousePress(viewport, LEFT, pos=start)
    QTest.mouseMove(viewport, (start + end) / 2)
    QTest.mouseMove(viewport, end)
    QTest.mouseRelease(viewport, LEFT, pos=end)


def test_adding_a_musician_with_the_keyboard_and_undo(window, session):
    assert not window.add_musician_button.isEnabled()
    QTest.keyClicks(window.musician_name, "Anna")
    assert window.add_musician_button.isEnabled()
    QTest.keyClick(window.musician_name, Qt.Key.Key_Return)
    assert [m.name for m in session.musicians] == ["Anna"]
    assert (window.musicians.count(), window.musician_name.text()) == (1, "")
    assert window.summary.text() == "0 of 1 musicians seated · 0 of 68 chairs occupied"

    # The cursor is still in the name field, but there is no typing to undo there.
    QTest.keyClick(window.musician_name, Qt.Key.Key_Z, Qt.KeyboardModifier.ControlModifier)
    assert (session.musicians, window.musicians.count()) == ([], 0)
    assert not window.undo_button.isEnabled()

    # With typing to undo, Ctrl+Z is for the field.
    session.add_musician("Bram", "violin")
    QTest.keyClicks(window.musician_name, "C")
    QTest.keyClick(window.musician_name, Qt.Key.Key_Z, Qt.KeyboardModifier.ControlModifier)
    assert (window.musician_name.text(), len(session.musicians)) == ("", 1)


def test_dragging_a_chair(window, session):
    chair = session.chairs[0]
    start, x, y = position(window, chair), chair.x, chair.y
    # Grab it next to its centre: the chair must not jump to the mouse.
    drag(window, start + QPoint(8, 8), start + QPoint(-32, -22))
    scale = window.stage.transform().m11()
    assert (chair.x, chair.y) == pytest.approx((x - 40 / scale, y - 30 / scale), abs=1.5)
    assert session.undo_tooltip() == "Undo: move chair (Ctrl+Z)"
    session.undo()
    assert (session.chairs[0].x, session.chairs[0].y) == (x, y)
    assert window.stage.chair_item(chair.id).pos() == QPointF(x, y)


def test_a_chair_stays_on_the_stage_and_a_click_does_nothing(window, session):
    chair = session.chairs[0]
    QTest.mouseClick(window.stage.viewport(), LEFT, pos=position(window, chair))
    assert not session.can_undo
    drag(window, position(window, chair), QPoint(-500, -500))
    assert (chair.x, chair.y) == (30, 30)


def drop(window, row, target):
    data = window.musicians.mime_data(row)
    viewport, action, none = window.stage.viewport(), Qt.DropAction.CopyAction, Qt.KeyboardModifier.NoModifier
    QApplication.sendEvent(viewport, QDragEnterEvent(target, action, data, LEFT, none))
    move = QDragMoveEvent(target, action, data, LEFT, none)
    QApplication.sendEvent(viewport, move)
    if move.isAccepted():
        QApplication.sendEvent(viewport, QDropEvent(QPointF(target), action, data, LEFT, none))
    return move.isAccepted()


def test_dropping_a_musician_on_a_chair(window, session):
    session.add_musician("Anna", "violin")
    chair = session.chairs[0]
    assert not drop(window, 0, QPoint(3, 3)), "not next to a chair"
    assert session.seated_ids() == set()
    assert drop(window, 0, position(window, chair))
    assert chair.musician_id == session.musicians[0].id
    assert window.stage.chair_item(chair.id).toolTip() == "Anna – Violin (1)"
    assert window.summary.text() == "1 of 1 musicians seated · 1 of 68 chairs occupied"


def test_picture_while_dragging_a_musician(window, session):
    session.add_musician("Anna with a very long name that does not fit at all", "violin")
    assert window.musicians._drag_picture(window.musicians.item(0)).deviceIndependentSize().width() == 240


def test_context_menus(window, session):
    session.add_musician("Anna", "violin")
    chair, anna = session.chairs[0].id, session.musicians[0].id
    clear, remove = window.stage.chair_menu(chair).actions()
    assert (clear.text(), clear.isEnabled(), remove.text()) == ("Empty chair", False, "Remove chair")

    session.seat(anna, chair)
    window.stage.chair_menu(chair).actions()[0].trigger()
    assert session.seated_ids() == set()
    window.stage.chair_menu(chair).actions()[1].trigger()
    assert len(session.chairs) == len(window.stage._chairs) == 67
    edit, remove = window.musicians.musician_menu(anna).actions()
    assert (edit.text(), remove.text()) == ("Edit…", "Remove")
    remove.trigger()
    assert session.musicians == []


def test_saving_and_opening(window, session):
    assert not window.open_button.isEnabled()
    window.arrangement_name.clear()
    QTest.keyClicks(window.arrangement_name, "Kerst & Co")
    window.save_button.click()
    assert (window.saved.currentText(), window.open_button.isEnabled()) == ("Kerst & Co", True)
    session.remove_chair(session.chairs[0].id)
    window.open_button.click()
    assert len(session.chairs) == 68
    assert window.message.text() == "Arrangement “Kerst & Co” opened."


def test_standard_arrangement(window, session):
    window.orchestra_type.setCurrentIndex(window.orchestra_type.findData(OrchestraType.BIG_BAND))
    next(b for b in window.findChildren(QPushButton) if b.text() == "Standard arrangement").click()
    assert len(session.chairs) == len(window.stage._chairs) == 18


def test_adding_a_chair(window, session):
    window.chair_instrument.setCurrentIndex(window.chair_instrument.findData("harp"))
    QTest.keyClicks(window.chair_part, "2")
    window.add_chair_button.click()
    assert (session.chairs[-1].instrument_id, session.chairs[-1].part) == ("harp", "2")


@pytest.mark.parametrize(
    ("answer", "saved"),
    [("Overwrite", ["Kerst"]), ("Save as “Kerst (2)”", ["Kerst", "Kerst (2)"]), ("Cancel", ["Kerst"])],
)
def test_importing_an_arrangement_with_a_name_that_exists(window, session, tmp_path, monkeypatch, answer, saved):
    file = tmp_path / "import.json"
    file.write_text(seating_file.write(Arrangement("Kerst", chairs=[Chair(instrument_id="harp")])), "utf-8")
    window.import_file(file)
    assert (session.saved, len(session.chairs)) == (["Kerst"], 1)
    session.standard_arrangement(OrchestraType.BIG_BAND)

    def click(box):
        next(b for b in box.buttons() if b.text() == answer).click()
        return 0

    monkeypatch.setattr(QMessageBox, "exec", click)
    window.import_file(file)
    assert session.saved == saved
    assert len(session.chairs) == (18 if answer == "Cancel" else 1)


def test_switching_the_language_updates_the_open_window_at_once(window, session):
    session.add_musician("Anna", "trumpet")
    window.chair_instrument.setCurrentIndex(window.chair_instrument.findData("harp"))
    window.switch_language("nl")
    assert window.save_button.text() == "Opslaan"
    assert window.arrangement_name.text() == "Nieuwe opstelling"
    assert window.orchestra_type.currentText() == "Symfonieorkest"
    assert window.summary.text() == "0 van 1 musici geplaatst · 0 van 68 stoelen bezet"
    assert window.message.text() == "De taal is nu Nederlands."
    assert window.language.currentText() == "Nederlands"
    assert (window.chair_instrument.currentText(), window.chair_instrument.currentData()) == ("Harp", "harp")
    assert window.musicians.item(0).toolTip() == "Anna – Trompet"
    assert window.stage.chair_item(session.chairs[0].id).toolTip() == "Viool (1) – leeg"


def test_names_that_look_like_html_are_shown_as_they_are(window, session):
    session.add_musician("<b>Anna</b>", "violin")
    assert window.musicians.item(0).toolTip() == "<span>&lt;b&gt;Anna&lt;/b&gt; – Violin</span>"


@pytest.mark.parametrize("language", LANGUAGES)
@pytest.mark.parametrize("size", [(1400, 850), (900, 600)])
def test_texts_fit(window, session, language, size):
    window.switch_language(language)
    window.resize(*size)
    session.add_musician("Anna", "violin")
    QApplication.processEvents()
    assert (window.width(), window.height()) == size

    cut_off = []
    for widget in window.findChildren((QPushButton, QLabel, QComboBox)):
        if isinstance(widget, ElidedLabel) or not widget.isVisible():
            continue
        if isinstance(widget, QLabel) and widget.wordWrap():
            fits = widget.height() >= widget.heightForWidth(widget.width())
        elif widget in (window.saved, window.musician_instrument, window.chair_instrument):
            continue  # a fixed width; the list that opens shows the whole text
        else:
            fits = widget.width() >= widget.sizeHint().width() and widget.height() >= widget.sizeHint().height()
        inside = window.rect().contains(widget.mapTo(window, widget.rect().bottomRight()))
        if not (fits and inside):
            cut_off.append(widget.toolTip() or getattr(widget, "text", widget.objectName)())
    assert cut_off == []
    assert window.stage.width() > 500 and window.musicians.height() >= 58


@pytest.mark.parametrize("language", LANGUAGES)
@pytest.mark.parametrize("orchestra", OrchestraType, ids=lambda o: o.value)
def test_texts_on_the_stage_fit(window, session, language, orchestra):
    window.switch_language(language)
    session.standard_arrangement(orchestra)
    metrics = QFontMetricsF(stage.label_font())
    labels = {session.chair_label(chair) for chair in session.chairs}
    assert [label for label in labels if metrics.horizontalAdvance(label) > TEXT_WIDTH] == []
    assert window.stage._conductor.boundingRect().width() <= 58


def test_long_names_are_shortened(session):
    font = stage.name_font()
    assert wrap_name("Anna de Wit", font, TEXT_WIDTH) == ["Anna de", "Wit"]
    metrics = QFontMetricsF(font)
    for name in [
        "Wolfeschlegelsteinhausen Jan-Willem",
        "🎻🎻🎻🎻🎻🎻🎻🎻🎻🎻🎻🎻 X",
        "Jan Peter van der Berg-de Vries",
    ]:
        lines = wrap_name(name, font, TEXT_WIDTH)
        assert len(lines) == 2 and lines[-1].endswith("…")
        assert all(metrics.horizontalAdvance(text) <= TEXT_WIDTH + 1 for text in lines)
        assert "\ufffd" not in "".join(lines)


def test_suggested_file_name():
    assert suggested_file_name(" Kerst 12/25: finale ", ".json") == "Kerst 12-25- finale.json"

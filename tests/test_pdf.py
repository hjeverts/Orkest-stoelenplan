# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Both PDFs, read back with another PDF library."""

import re
from io import BytesIO

import pytest
from pypdf import PdfReader
from PyQt6.QtCore import QDate, QLocale

from orchestra_seating import i18n
from orchestra_seating.session import MemberListEntry
from orchestra_seating.ui import pdf
from orchestra_seating.ui.stage import StageView


def read(content):
    """The title, and per page the size and text."""
    reader = PdfReader(BytesIO(content))
    pages = [
        ((round(page.mediabox.width), round(page.mediabox.height)), " ".join(page.extract_text().split()))
        for page in reader.pages
    ]
    return reader.metadata.title, pages


@pytest.mark.parametrize(
    ("language", "conductor", "date"),
    [("en", "Conductor", "d MMMM yyyy"), ("nl", "Dirigent", "d-M-yyyy"), ("de", "Dirigent", "d.M.yyyy")],
)
def test_seating_plan(session, language, conductor, date):
    i18n.set_language(language)
    session.add_musician("Zoë Müller", "violin")
    session.seat_automatically()
    stage = StageView(session)
    title, pages = read(pdf.seating_plan(stage.scene(), "Kerst & Co", session.summary()))
    assert title == "Kerst & Co"
    [(size, text)] = pages
    assert size == (842, 595)
    # Real text, not a picture.
    for part in ("Kerst & Co", "Zoë", "Müller", conductor, session.summary()):
        assert part in text
    assert QLocale(language).toString(QDate.currentDate(), date) in text


def test_member_list_over_several_pages(session):
    entries = [MemberListEntry(f"Musician {n:03}", "Violin", str(n % 3)) for n in range(1, 121)]
    title, pages = read(pdf.member_list(entries, "Spring"))
    assert title == "Member list Spring"
    assert [size for size, _ in pages] == [(595, 842)] * 3
    text = " ".join(t for _, t in pages)
    assert all(f"{n} Violin {n % 3} Musician {n:03}" in text for n in range(1, 121))
    assert "Page 3 of 3" in pages[2][1]
    assert text.count("120 musicians") == 3


def test_long_texts_in_the_member_list_are_shortened(session):
    entries = [MemberListEntry("Name " * 40, "Instrument " * 10, "Part " * 10)]
    _, [(_, text)] = read(pdf.member_list(entries, "Spring " * 30))
    for start in ("Member list Spring", "Instrument Instrument", "Part Part", "Name Name"):
        assert re.search(f"{start}[^…]*…", text), text
    assert "Page 1 of 1" in text


def test_empty_member_list(session):
    _, [(_, text)] = read(pdf.member_list([], ""))
    assert "No musicians have been added yet." in text

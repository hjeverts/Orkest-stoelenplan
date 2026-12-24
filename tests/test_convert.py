# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
import subprocess
import sys

import pytest

from orchestra_seating import convert_command
from orchestra_seating.core.arrangement import Arrangement
from orchestra_seating.storage import seating_file


@pytest.fixture(autouse=True)
def _current_folder(tmp_path, monkeypatch):
    monkeypatch.chdir(tmp_path)


def version(path):
    return seating_file.read(seating_file.read_text(path)).version


def test_converts_a_folder_into_a_converted_copy(old_data, tmp_path, capsys):
    originals = {p: p.read_bytes() for p in old_data.rglob("*.json")}

    assert convert_command.run(["data"]) == 0

    converted = tmp_path / "data-converted"
    assert version(converted / "opstellingen/Harmonie Zoë.json") == 2
    assert version(converted / "instrumenten.json") == 2
    assert {p: p.read_bytes() for p in old_data.rglob("*.json")} == originals
    output = capsys.readouterr().out
    assert "3 converted, 0 already up to date, 0 failed." in output
    assert "Harmonie Zoë.json -> data-converted" in output


def test_converts_in_place_keeping_a_backup(old_data, capsys):
    file = old_data / "opstellingen/Harmonie Zoë.json"
    original = file.read_bytes()

    assert convert_command.run(["--in-place", str(file)]) == 0

    assert version(file) == 2
    assert file.with_name(file.name + ".bak").read_bytes() == original
    assert "extension .bak" in capsys.readouterr().out


def test_single_file_goes_next_to_the_original_or_into_the_output_folder(old_data, tmp_path):
    assert convert_command.run(["data/instrumenten.json"]) == 0
    assert version(old_data / "instrumenten-converted.json") == 2
    assert convert_command.run(["--output", "out", "data/instrumenten.json"]) == 0
    assert version(tmp_path / "out/instrumenten.json") == 2


def test_current_files_are_skipped_in_place_and_copied_otherwise(tmp_path, capsys):
    content = seating_file.write(Arrangement(name="Nieuw"))
    (tmp_path / "nieuw.json").write_text(content, "utf-8")

    assert convert_command.run(["--in-place", "nieuw.json"]) == 0
    assert [p.name for p in tmp_path.iterdir()] == ["nieuw.json"]

    assert convert_command.run(["--output", "out", "nieuw.json"]) == 0
    assert (tmp_path / "out/nieuw.json").read_text("utf-8") == content
    assert "(copied)" in capsys.readouterr().out


def test_broken_and_missing_files_fail_without_writing_anything(tmp_path, capsys):
    (tmp_path / "kapot.json").write_text("{")

    assert convert_command.run(["--in-place", "kapot.json", "bestaat-niet"]) == 1

    assert [p.name for p in tmp_path.iterdir()] == ["kapot.json"]
    assert (tmp_path / "kapot.json").read_text() == "{"
    captured = capsys.readouterr()
    assert "FAILED      kapot.json: The file is not valid JSON." in captured.out
    assert "does not exist" in captured.err


@pytest.mark.parametrize(
    "args", [[], ["--output"], ["--unknown", "a.json"], ["--in-place", "--output", "out", "a.json"]]
)
def test_wrong_arguments(args, capsys):
    assert convert_command.run(args) == 2
    assert "Error: " in capsys.readouterr().err


def test_convert_runs_from_the_program_without_loading_qt():
    code = (
        "import sys\n"
        "from orchestra_seating.__main__ import main\n"
        "result = main()\n"
        "sys.exit('Qt was loaded' if any(m.startswith('PyQt6') for m in sys.modules) else result)\n"
    )
    result = subprocess.run(
        [sys.executable, "-c", code, "--convert", "--help"], capture_output=True, text=True, timeout=30
    )
    assert result.returncode == 0, result.stderr
    # scripts/convert-files.sh and .ps1 look for this text.
    assert "--convert [options]" in result.stdout

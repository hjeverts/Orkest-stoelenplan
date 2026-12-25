# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Starts the program made by build.py and checks that it really works on this system.

    uv run --no-dev --group build packaging/check_build.py [picture.png]

It puts data of version 1.2 in the data folder of the current user, so on an ordinary computer it
only runs with XDG_DATA_HOME set to an empty folder (Linux). It is meant for GitHub Actions.
"""

import json
import os
import shutil
import subprocess
import sys
import tempfile
import time
from pathlib import Path

ROOT = Path(__file__).parents[1]
FIXTURES = ROOT / "tests/fixtures/format1"
PROGRAM = {
    "win32": ROOT / "dist/OrchestraSeatingPlan.exe",
    "darwin": ROOT / "dist/Orchestra Seating Plan.app/Contents/MacOS/OrchestraSeatingPlan",
}.get(sys.platform, ROOT / "dist/OrchestraSeatingPlan")


def data_location() -> Path:
    if sys.platform == "win32":
        return Path(os.environ["LOCALAPPDATA"])
    if sys.platform == "darwin":
        return Path.home() / "Library/Application Support"
    return Path(os.environ.get("XDG_DATA_HOME") or Path.home() / ".local/share")


def check_window(picture: str | None) -> None:
    """The window opens, and the data of an older version is taken over."""
    if "GITHUB_ACTIONS" not in os.environ and "XDG_DATA_HOME" not in os.environ:
        sys.exit("Set XDG_DATA_HOME to an empty folder first; this would use your own data.")
    old, new = data_location() / "Orkest.Stoelenplan", data_location() / "orchestra-seating-plan"
    for folder in (old, new):
        if folder.exists():
            sys.exit(f"{folder} already exists; not touching it.")
    try:
        shutil.copytree(FIXTURES, old)
        (old / "settings.json").write_text('{"checkUpdates": true}')
        start = time.monotonic()
        process = subprocess.Popen([PROGRAM])
        # The conversion runs when the window is there.
        while not (new / "arrangements").is_dir():
            if process.poll() is not None:
                sys.exit(f"The program stopped with exit code {process.returncode}.")
            if time.monotonic() - start > 90:
                process.kill()
                sys.exit("The program did not convert the data within 90 seconds.")
            time.sleep(0.05)
        print(f"Window and data after {time.monotonic() - start:.1f} s")
        # Looking for updates needs the network part of Qt and a secure connection.
        while not json.loads((new / "settings.json").read_text("utf-8")).get("lastUpdateCheck"):
            if time.monotonic() - start > 90:
                process.kill()
                sys.exit("The program could not ask GitHub for the latest version.")
            time.sleep(0.2)
        print("Checking for updates works")
        time.sleep(3)
        if picture:
            from PIL import ImageGrab

            ImageGrab.grab().save(picture)
        if process.poll() is not None:
            sys.exit(f"The program stopped by itself with exit code {process.returncode}.")
        stop(process)
        assert len(list((new / "arrangements").iterdir())) == 2
    finally:
        for folder in (old, new):
            shutil.rmtree(folder, ignore_errors=True)


def stop(process: subprocess.Popen) -> None:
    """Stops the program; on Windows the one file is two processes."""
    if sys.platform == "win32":
        subprocess.run(["taskkill", "/F", "/T", "/PID", str(process.pid)], check=True, capture_output=True)
    else:
        process.terminate()
    process.wait(30)


def check_convert() -> None:
    with tempfile.TemporaryDirectory() as folder:
        source = Path(folder) / "old"
        shutil.copytree(FIXTURES, source)
        result = subprocess.run([PROGRAM, "--convert", source], capture_output=True, encoding="utf-8", timeout=60)
        assert result.returncode == 0, result
        assert "Harmonie Zoë.json" in result.stdout, result
        assert "3 converted, 0 already up to date, 0 failed." in result.stdout, result
        assert (Path(folder) / "old-converted").is_dir()
    result = subprocess.run([PROGRAM, "--convert"], capture_output=True, encoding="utf-8", timeout=60)
    assert result.returncode == 2 and "give at least one file" in result.stderr, result
    print("--convert works")


def check_convert_script() -> None:
    """scripts/convert-files.ps1, with a space in the name of a folder."""
    with tempfile.TemporaryDirectory(prefix="old files ") as folder:
        source = Path(folder) / "old"
        shutil.copytree(FIXTURES, source)
        script = ROOT / "scripts/convert-files.ps1"
        command = ["powershell", "-ExecutionPolicy", "Bypass", "-File", script, "-App", PROGRAM, "-Output"]
        subprocess.run([*command, Path(folder) / "new", source], check=True, timeout=60)
        assert len(list((Path(folder) / "new").rglob("*.json"))) == 3
    print("convert-files.ps1 works")


def check_windows_console() -> None:
    """Without redirection the text of --convert appears in the command prompt it was typed in."""
    import ctypes

    kernel32 = ctypes.WinDLL("kernel32", use_last_error=True)
    kernel32.GetStdHandle.restype = ctypes.c_void_p
    kernel32.CreateFileW.restype = ctypes.c_void_p
    kernel32.FreeConsole()
    assert kernel32.AllocConsole()
    subprocess.run([PROGRAM, "--convert", "--help"], check=True, timeout=60)
    read_write, share, open_existing = 0xC0000000, 3, 3
    screen = kernel32.CreateFileW("CONOUT$", read_write, share, None, open_existing, 0, None)
    text = ctypes.create_unicode_buffer(20000)
    count = ctypes.c_ulong()
    origin = ctypes.c_ulong(0)
    assert kernel32.ReadConsoleOutputCharacterW(ctypes.c_void_p(screen), text, 19999, origin, ctypes.byref(count))
    kernel32.FreeConsole()
    if "Usage: orchestra-seating-plan --convert" not in text.value:
        sys.exit(f"Nothing in the command prompt: {text.value.strip()[:500]!r}")
    print("--convert shows its text in the command prompt")


if __name__ == "__main__":
    check_convert()
    if sys.platform == "win32":
        check_convert_script()
        check_windows_console()
    check_window(sys.argv[1] if len(sys.argv) > 1 else None)

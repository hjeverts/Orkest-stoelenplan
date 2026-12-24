# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Makes the program for the system this runs on, as one file in dist/release/.

    uv run --no-dev --group build packaging/build.py

PyInstaller cannot build for another system; GitHub Actions does that for every release (see
.github/workflows/build.yml).
"""

import platform
import shutil
import subprocess
import sys
from importlib.metadata import version
from pathlib import Path

ROOT = Path(__file__).parents[1]
NAME = "OrchestraSeatingPlan"


def main() -> None:
    subprocess.run(
        [
            *(sys.executable, "-m", "PyInstaller", "--noconfirm", "--clean", "--log-level=WARN"),
            *("--distpath", ROOT / "dist", "--workpath", ROOT / "build"),
            ROOT / "packaging/orchestra-seating-plan.spec",
        ],
        cwd=ROOT / "packaging",
        check=True,
    )
    system = {"win32": "windows", "darwin": "macos"}.get(sys.platform, "linux")
    machine = {"amd64": "x64", "x86_64": "x64", "aarch64": "arm64"}.get(platform.machine().lower(), platform.machine())
    release = ROOT / "dist/release"
    release.mkdir(exist_ok=True)
    target = release / f"{NAME}-{version('orchestra-seating-plan')}-{system}-{machine}"
    if system == "macos":
        target = target.with_name(target.name + ".zip")
        # Not zipfile: that would lose the links and the signature inside the app.
        app = ROOT / "dist/Orchestra Seating Plan.app"
        subprocess.run(["ditto", "-c", "-k", "--keepParent", app, target], check=True)
    else:
        suffix = ".exe" if system == "windows" else ""
        target = target.with_name(target.name + suffix)
        shutil.copy2(ROOT / "dist" / (NAME + suffix), target)
    print(f"{target.relative_to(ROOT)}: {target.stat().st_size / 1e6:.0f} MB")


if __name__ == "__main__":
    main()

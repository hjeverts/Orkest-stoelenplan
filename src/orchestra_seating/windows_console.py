# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Text output on Windows, where a program with a window is not connected to the command prompt."""

import sys
from io import TextIOWrapper

_ATTACH_PARENT_PROCESS = -1


def connect() -> None:
    """Makes ``print`` work: to a file or program if redirected, else in the command prompt."""
    if sys.platform == "win32":
        sys.stdout = _usable(sys.stdout)
        sys.stderr = _usable(sys.stderr)


def _usable(stream: TextIOWrapper | None) -> TextIOWrapper | None:
    import ctypes

    if stream is not None:
        # Redirected. The old Windows encodings do not have every letter that is in a name.
        stream.reconfigure(encoding="utf-8")
        return stream
    # Fails if there is no command prompt, or if it was already connected.
    ctypes.WinDLL("kernel32").AttachConsole(_ATTACH_PARENT_PROCESS)
    try:
        return open("CONOUT$", "w", encoding="utf-8", buffering=1)
    except OSError:
        return None  # started without a command prompt: there is nowhere to show text

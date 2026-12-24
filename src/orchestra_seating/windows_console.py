# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Text output on Windows, where a program with a window starts without any."""

import sys
from io import TextIOWrapper

_STD_OUTPUT, _STD_ERROR = -11, -12
_FILE_TYPE_DISK, _FILE_TYPE_PIPE = 1, 3
_ATTACH_PARENT_PROCESS = -1


def connect() -> None:
    """Makes ``print`` work: to a file or program if redirected, else in the command prompt."""
    if sys.platform == "win32":
        sys.stdout = sys.stdout or _open(_STD_OUTPUT)
        sys.stderr = sys.stderr or _open(_STD_ERROR)


def _open(which: int) -> TextIOWrapper | None:
    import ctypes
    import msvcrt
    import os

    kernel32 = ctypes.WinDLL("kernel32")
    kernel32.GetStdHandle.restype = ctypes.c_void_p
    kernel32.GetFileType.argtypes = [ctypes.c_void_p]
    handle = kernel32.GetStdHandle(which)
    try:
        if handle and kernel32.GetFileType(handle) in (_FILE_TYPE_DISK, _FILE_TYPE_PIPE):
            descriptor = msvcrt.open_osfhandle(handle, os.O_WRONLY)
            return open(descriptor, "w", encoding="utf-8", errors="replace", buffering=1)
        # Fails if there is no command prompt, or if it was already connected.
        kernel32.AttachConsole(_ATTACH_PARENT_PROCESS)
        return open("CONOUT$", "w", encoding="utf-8", errors="replace", buffering=1)
    except OSError:
        return None  # started without a command prompt: there is nowhere to show text

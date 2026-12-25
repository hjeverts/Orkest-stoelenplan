# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Text output on Windows, where a program with a window is not connected to the command prompt."""

import os
import sys
from io import TextIOWrapper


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
    # The packaged program is started by its own first process, so the command prompt can be a few
    # processes up. Attaching fails for a process without one, or if it was already done.
    kernel32 = ctypes.WinDLL("kernel32")
    for process_id in _ancestors()[:4]:
        if kernel32.AttachConsole(process_id):
            break
    try:
        return open("CONOUT$", "w", encoding="utf-8", buffering=1)
    except OSError:
        return None  # started without a command prompt: there is nowhere to show text


def _ancestors() -> list[int]:
    """The ids of the process that started this one, the one that started that, and so on."""
    import ctypes
    from ctypes import wintypes

    class ProcessEntry(ctypes.Structure):
        _fields_ = [
            ("dwSize", wintypes.DWORD),
            ("cntUsage", wintypes.DWORD),
            ("th32ProcessID", wintypes.DWORD),
            ("th32DefaultHeapID", ctypes.c_size_t),
            ("th32ModuleID", wintypes.DWORD),
            ("cntThreads", wintypes.DWORD),
            ("th32ParentProcessID", wintypes.DWORD),
            ("pcPriClassBase", wintypes.LONG),
            ("dwFlags", wintypes.DWORD),
            ("szExeFile", wintypes.WCHAR * 260),
        ]

    kernel32 = ctypes.WinDLL("kernel32")
    kernel32.CreateToolhelp32Snapshot.restype = wintypes.HANDLE
    kernel32.Process32FirstW.argtypes = kernel32.Process32NextW.argtypes = [
        wintypes.HANDLE,
        ctypes.POINTER(ProcessEntry),
    ]
    kernel32.CloseHandle.argtypes = [wintypes.HANDLE]
    all_processes = 2
    snapshot = kernel32.CreateToolhelp32Snapshot(all_processes, 0)
    entry = ProcessEntry(dwSize=ctypes.sizeof(ProcessEntry))
    parents = {}
    more = kernel32.Process32FirstW(snapshot, ctypes.byref(entry))
    while more:
        parents[entry.th32ProcessID] = entry.th32ParentProcessID
        more = kernel32.Process32NextW(snapshot, ctypes.byref(entry))
    kernel32.CloseHandle(snapshot)

    result: list[int] = []
    process_id = parents.get(os.getpid())
    while process_id and process_id not in result:
        result.append(process_id)
        process_id = parents.get(process_id)
    return result

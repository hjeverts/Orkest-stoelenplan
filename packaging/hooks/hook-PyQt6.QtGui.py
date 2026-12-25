# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Which Qt plugins go into the packaged program; replaces the hook of PyInstaller itself.

Plugins that are left out here are not searched for the libraries they need either. The GTK plugin
alone would add dozens of those. File dialogs of the desktop still work, through the portal.
"""

from pathlib import PurePath

from PyInstaller.utils.hooks.qt import add_qt6_dependencies

# Per folder the plugins that stay; every plugin in a folder that is not here stays too.
_KEEP = {
    "platforms": {"qwindows", "qcocoa", "qoffscreen", "qwayland", "qwayland-generic", "qxcb"},
    "platformthemes": {"qxdgdesktopportal"},
    "imageformats": {"qsvg"},
    # For touch panels without a desktop, and for 3D graphics; the app draws without OpenGL.
    "generic": set(),
    "egldeviceintegrations": set(),
    "xcbglintegrations": set(),
    "wayland-graphics-integration-client": set(),
}


def _stays(path: str) -> bool:
    file = PurePath(path)
    return file.stem.removeprefix("lib") in _KEEP.get(file.parent.name, {file.stem.removeprefix("lib")})


hiddenimports, binaries, datas = add_qt6_dependencies(__file__)
binaries = [(source, target) for source, target in binaries if _stays(source)]

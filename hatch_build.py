# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Compiles the translations (locale/*.po) to the .mo files the app reads, for every build."""

from pathlib import Path

from babel.messages.mofile import write_mo
from babel.messages.pofile import read_po
from hatchling.builders.hooks.plugin.interface import BuildHookInterface


class CustomBuildHook(BuildHookInterface):
    def initialize(self, version, build_data):
        locale = Path(self.root, "src", "orchestra_seating", "locale")
        for old in locale.glob("*.mo"):
            old.unlink()
        for po in locale.glob("*.po"):
            with po.open("rb") as source:
                catalog = read_po(source, locale=po.stem.replace("-", "_"), abort_invalid=True)
            with po.with_suffix(".mo").open("wb") as target:
                write_mo(target, catalog)

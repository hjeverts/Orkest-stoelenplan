# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""``orchestra-seating-plan --convert``: converts files of an older version without opening the app.

For example exports that were shared before version 1.3.
"""

import os
import sys
from collections import Counter
from pathlib import Path

from . import windows_console
from .storage import converter
from .storage.converter import ConversionResult, ConversionStatus

NAME = "--convert"

_USAGE = """\
Converts seating plan files of version 1.2 and earlier to the current file format.

Usage: orchestra-seating-plan --convert [options] <file or folder>...

  <file or folder>   a .json file (saved arrangement, export or instrument list),
                     or a folder: all .json files in it and its subfolders

Options:
  --output <folder>  put the converted files in this folder
  --in-place         replace the files themselves; the originals are kept as <file>.bak
  -h, --help         show this help

Without options, "plan.json" is written to "plan-converted.json" and a folder
"data" to "data-converted/". Files already in the current format are copied unchanged
(or left alone with --in-place). The app converts its own saved data automatically.

Exit code: 0 when all files are fine, 1 when a file could not be converted, 2 for
wrong arguments."""


def run(args: list[str]) -> int:
    windows_console.connect()
    paths: list[str] = []
    in_place = False
    output_folder: Path | None = None
    remaining = iter(args)
    for arg in remaining:
        if arg in ("-h", "--help"):
            print(_USAGE)
            return 0
        if arg == "--in-place":
            in_place = True
        elif arg == "--output":
            folder = next(remaining, None)
            if folder is None:
                return _usage_error("--output needs a folder.")
            output_folder = Path(os.path.abspath(folder))
        elif arg.startswith("-") and len(arg) > 1:
            return _usage_error(f"unknown option {arg}.")
        else:
            paths.append(arg)

    if not paths:
        return _usage_error("give at least one file or folder.")
    if in_place and output_folder:
        return _usage_error("use either --in-place or --output, not both.")

    counts: Counter[ConversionStatus] = Counter()
    for path in paths:
        try:
            files = converter.plan(path, in_place, output_folder)
        except FileNotFoundError as ex:
            print(f"Error: {ex}", file=sys.stderr)
            counts[ConversionStatus.FAILED] += 1
            continue
        if not files:
            print(f"No .json files in {path}")
        for source, output in files:
            result = converter.convert(source, output)
            counts[result.status] += 1
            print(_describe(source, result))

    converted = counts[ConversionStatus.CONVERTED]
    failed = counts[ConversionStatus.FAILED]
    print()
    print(f"{converted} converted, {counts[ConversionStatus.ALREADY_CURRENT]} already up to date, {failed} failed.")
    if in_place and converted:
        print(f"The original files are kept next to them with the extension {converter.BACKUP_EXTENSION}.")
    return 1 if failed else 0


def _describe(source: Path, result: ConversionResult) -> str:
    if result.status is ConversionStatus.FAILED:
        return f"FAILED      {_relative(source)}: {result.message}"
    if result.output is None:
        return f"up to date  {_relative(source)}"
    if result.status is ConversionStatus.CONVERTED:
        return f"converted   {_relative(source)} -> {_relative(result.output)}"
    return f"up to date  {_relative(source)} -> {_relative(result.output)} (copied)"


def _usage_error(message: str) -> int:
    print(f"Error: {message}", file=sys.stderr)
    print(f"Run 'orchestra-seating-plan {NAME} --help' for help.", file=sys.stderr)
    return 2


def _relative(path: Path) -> str:
    """The path as seen from the current folder, if it is in there."""
    cwd = Path.cwd()
    return str(path.relative_to(cwd) if path.is_relative_to(cwd) else path)

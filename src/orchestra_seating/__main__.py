# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Starts the app: ``orchestra-seating-plan`` or ``python -m orchestra_seating``."""

import sys

from orchestra_seating import convert_command


def main() -> int:
    if sys.argv[1:2] == [convert_command.NAME]:
        return convert_command.run(sys.argv[2:])
    # Imported here, because --convert must also work without a display (or Qt at all).
    from orchestra_seating import app

    return app.run()


if __name__ == "__main__":
    sys.exit(main())

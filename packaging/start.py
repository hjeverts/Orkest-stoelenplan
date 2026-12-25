# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""Where the packaged program starts."""

import os
import sys

from orchestra_seating.__main__ import main

if sys.platform == "linux" and getattr(sys, "frozen", False):
    # The libraries in the program are for the app only, not for the browser it opens.
    original = os.environ.pop("LD_LIBRARY_PATH_ORIG", None)
    if original is None:
        os.environ.pop("LD_LIBRARY_PATH", None)
    else:
        os.environ["LD_LIBRARY_PATH"] = original

sys.exit(main())

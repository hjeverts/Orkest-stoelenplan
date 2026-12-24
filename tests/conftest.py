# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
import os

# Build the windows without showing them on the screen. Set QT_QPA_PLATFORM to see them.
os.environ.setdefault("QT_QPA_PLATFORM", "offscreen")

# Installing

*[Nederlands](INSTALL.md) · English*

The easiest way is a download. You need nothing else, not even Python.

| System | File on the [releases page](https://github.com/hjeverts/orchestra-seating-plan/releases) |
|--------|------|
| [Windows](#windows) | `OrchestraSeatingPlan-<version>-windows-x64.exe` |
| [Linux](#linux) (Intel/AMD) | `OrchestraSeatingPlan-<version>-linux-x64` |
| [macOS](#macos) with an Apple chip (M1 and newer) | `OrchestraSeatingPlan-<version>-macos-arm64.zip` |
| [macOS](#macos) with an Intel processor | `OrchestraSeatingPlan-<version>-macos-x64.zip` |

To install from the source code instead, see [pipx or uv](#from-the-source-code-with-pipx-or-uv).

> **Did you use version 1.3 or earlier ("Orkest stoelenplan")?** At the first start the app copies
> your arrangements, custom instruments and language. The old data stays where it is. A test version
> has a `b` in its version number, such as `2.0.0b1`.

## Windows

1. Download the `.exe` file and put it in a permanent place, such as `Documents`.
2. Double-click it. The file isn't digitally signed, so Windows may warn you the first time: choose
   **More info → Run anyway**.
3. Handy: right-click the file to make a shortcut or pin it to Start.

**Updating:** replace the file with the new one. **Removing:** delete the file.

## Linux

The file works on distributions from about 2022 on (glibc 2.35 or newer), under both Wayland and
X11.

### With a menu item and icon

```bash
git clone https://github.com/hjeverts/orchestra-seating-plan.git
cd orchestra-seating-plan
scripts/install-linux.sh ~/Downloads/OrchestraSeatingPlan-<version>-linux-x64
```

This installs the app for you only, without root. "Orchestra Seating Plan" is then in the menu, and
`orchestra-seating-plan` starts it in the terminal. Version 1.x is replaced if you installed that
with this script too.

| Command | What |
|---------|------|
| `scripts/install-linux.sh <file>` | install or update with a download |
| `scripts/install-linux.sh` | build from the source code and install; needs [uv](https://docs.astral.sh/uv/) |
| `scripts/install-linux.sh --uninstall` | remove |
| add `--scale=1.25` | everything in the app larger |
| add `--language=en` | description in the menu always in English (or `nl`, `de`) |

### Without installing

```bash
chmod +x OrchestraSeatingPlan-<version>-linux-x64
./OrchestraSeatingPlan-<version>-linux-x64
```

### If the app doesn't start

Start it in a terminal to see the message. If a library is missing, it is usually one of these:

| Distribution | Command |
|--------------|---------|
| Arch / CachyOS | `sudo pacman -S --needed libglvnd wayland libxcb fontconfig` |
| Debian / Ubuntu | `sudo apt install libegl1 libgl1 libwayland-client0 libwayland-cursor0 libxcb1 libfontconfig1` |
| Fedora | `sudo dnf install libglvnd-egl libglvnd-glx libwayland-client libwayland-cursor libxcb fontconfig` |

### Hyprland

The app runs directly on Wayland; XWayland isn't needed. Hyprland tiles the window. The app needs at
least 900×600, so a floating window is sometimes nicer. Use the class `orchestra-seating-plan` in a
window rule; how to write one differs per version and is in the
[Hyprland wiki](https://wiki.hypr.land/Configuring/Window-Rules/). A rule for version 1.3 with the
title "Orkest stoelenplan" no longer works.

## macOS

You need macOS 14 or newer. The Apple menu shows which chip your Mac has, under **About This Mac**.

1. Download the `.zip` file, double-click it and drag **Orchestra Seating Plan** to
   **Applications**.
2. Open the app. It isn't approved by Apple, so macOS stops it the first time.
3. Go to **System Settings → Privacy & Security** and choose **Open Anyway** at the bottom.

You can also do step 3 in the Terminal:

```bash
xattr -dr com.apple.quarantine "/Applications/Orchestra Seating Plan.app"
```

**Updating:** replace the app in **Applications**. **Removing:** move it to the Trash.

## From the source code with pipx or uv

This installs the newest code, which has not been released yet. You need `git`.

With [uv](https://docs.astral.sh/uv/), which fetches the right Python itself:

```bash
uv tool install git+https://github.com/hjeverts/orchestra-seating-plan
```

Or with [pipx](https://pipx.pypa.io/), if you have Python 3.13 or newer (`python3 --version`):

```bash
pipx install git+https://github.com/hjeverts/orchestra-seating-plan
```

Then start the app with `orchestra-seating-plan`. On Linux, add a menu item by getting the source
code with `git clone` (see above) and running `scripts/install-linux.sh --menu-only`.

| | uv | pipx |
|-|----|------|
| Update | `uv tool upgrade --reinstall orchestra-seating-plan` | `pipx install --force git+https://github.com/hjeverts/orchestra-seating-plan` |
| Remove | `uv tool uninstall orchestra-seating-plan` | `pipx uninstall orchestra-seating-plan` |

## Checking a download

Every release has a `SHA256SUMS` file. Put it in the same folder as your download, and check that the
download is complete and unchanged:

```bash
sha256sum -c SHA256SUMS --ignore-missing       # Linux
shasum -a 256 -c SHA256SUMS --ignore-missing   # macOS
```

```powershell
Get-FileHash .\OrchestraSeatingPlan-<version>-windows-x64.exe   # Windows: compare with SHA256SUMS
```

## Your data

Updating and removing don't touch your arrangements. The [README](README.en.md#where-your-data-is)
says where they are. To remove them too, delete that folder.

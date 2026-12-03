# Changelog

All notable changes are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [1.3.0] - 2026-12-03

### Added
- Update check. When the settings window opens, HDL asks GitHub for the latest release and, if it is newer, shows a bar at the top with **Update** and **What's new**. **Update** downloads the release zip, checks it against the published SHA-256 and the version it announces, replaces `HDL.exe` and reopens the window. Settings and the **Start with Windows** choice are kept; a failed update leaves HDL unchanged.
- **Check for updates** switch under **Behavior**, saved as `checkForUpdates` in `config.json` (on by default).

### Notes
- The check never runs at logon and sends nothing but the request itself. It reads where `github.com/…/releases/latest` redirects, so it is not subject to the GitHub API's hourly limit.
- Versions before 1.3.0 have no update check: install this one by hand once.

## [1.2.0] - 2026-12-03

### Changed
- Redesigned settings window, in the style of the Windows 11 Settings app. A status card at the top says what HDL would do right now and why, with **Test now** next to it. Displays are rows with their connection, resolution and a **Primary** tag; a disconnected display has its own **Forget** link. Each rule shows its explanation under it instead of in a tooltip. The other options are aligned in a **Behavior** card. **Save** is the accent button, and **Uninstall…** sits apart from it.
- The warning about Hydra's own autostart is a bar at the top of the window, with its fix next to it.
- Light and dark themes cover every control, including the drop-down, the number field and the switch, which were light Windows controls in dark mode.
- The window opens tall enough for its content and scrolls when the screen is smaller.
- The install screen uses the same style.

### Removed
- The **Refresh** button. The display list already refreshes when a display is connected or turned on.

### Fixed
- Cut-off columns in the display list, and a white strip in its header in dark mode.

## [1.1.1] - 2026-12-03

### Changed
- The release zip holds its files inside an `HDL-x.y.z-win-x64` folder, so "Extract here" keeps them together.

## [1.1.0] - 2026-12-03

### Changed
- Run from outside the install folder, `HDL.exe` shows only an install screen. The settings window opens from the installed copy. Running a newer `HDL.exe` over an installed one offers **Update**, which keeps the settings and the Start with Windows choice.

### Removed
- Running without installing. The autostart always points to the installed copy.

## [1.0.1] - 2026-12-03

### Changed
- New dark-mode icon: a 3D TV in perspective with "HDL" on the screen. The artwork lives in `art/icon.png`; `tools/make_icon.py` builds `icon.ico` from it.

## [1.0.0] - 2026-12-03

### Added
- Display detection with the Windows CCD API (name, EDID hardware ID, connector, primary, resolution).
- Three rules: primary display is checked, any checked display is active, only checked displays are active.
- Logon flow with polling for late TVs, stable-reading confirmation and configurable timeout.
- Hydra launch in Big Picture with focus handling (foreground-lock fallback and retry), or hidden / minimized / not at all on the monitor.
- Hydra lookup through the saved path, the `hydralauncher://` handler, uninstall entries and the default folder.
- Detection, backup and restore of Hydra's own autostart entry.
- Settings window (English / Portuguese, light / dark) with live preview and "Test now".
- Portable install / uninstall without admin rights.
- CLI: `--startup`, `--dry-run`, `--list-displays`, `--force`.
- Log with rotation; CI build, tests and release on tags.

[1.3.0]: https://github.com/Enzf4/HydraDisplayLauncher/releases/tag/v1.3.0
[1.2.0]: https://github.com/Enzf4/HydraDisplayLauncher/releases/tag/v1.2.0
[1.1.1]: https://github.com/Enzf4/HydraDisplayLauncher/releases/tag/v1.1.1
[1.1.0]: https://github.com/Enzf4/HydraDisplayLauncher/releases/tag/v1.1.0
[1.0.1]: https://github.com/Enzf4/HydraDisplayLauncher/releases/tag/v1.0.1
[1.0.0]: https://github.com/Enzf4/HydraDisplayLauncher/releases/tag/v1.0.0

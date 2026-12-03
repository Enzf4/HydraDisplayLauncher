# Changelog

All notable changes are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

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

[1.0.1]: https://github.com/Enzf4/HydraDisplayLauncher/releases/tag/v1.0.1
[1.0.0]: https://github.com/Enzf4/HydraDisplayLauncher/releases/tag/v1.0.0

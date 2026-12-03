<p align="center">
  <img src="docs/icon.png" width="160" alt="Hydra Display Launcher">
</p>

<h1 align="center">Hydra Display Launcher</h1>

<p align="center">
  <em>Big Picture on the TV. Tray on the monitor.</em>
</p>

<p align="center">
  <a href="https://github.com/Enzf4/HydraDisplayLauncher/actions/workflows/build.yml"><img src="https://img.shields.io/github/actions/workflow/status/Enzf4/HydraDisplayLauncher/build.yml?style=flat-square&label=build" alt="Build"></a>
  <a href="https://github.com/Enzf4/HydraDisplayLauncher/releases/latest"><img src="https://img.shields.io/github/v/release/Enzf4/HydraDisplayLauncher?sort=semver&style=flat-square&color=111111&label=release" alt="Release"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-111111?style=flat-square" alt="Windows 10 | 11">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-111111?style=flat-square" alt="MIT license"></a>
</p>

<p align="center">
  <sub><a href="README.pt-BR.md">Português (Brasil)</a></sub>
</p>

<p align="center">
  <img src="docs/screenshot.png" width="716" alt="Hydra Display Launcher settings window">
</p>

---

A PC connected to both a TV and a monitor needs different things at logon. On the TV, [Hydra Launcher](https://github.com/hydralauncher/hydra) should open in Big Picture, in front, ready for the controller. On the monitor, it should stay in the tray. Hydra's own "start with Windows" option cannot tell the two apart.

HDL runs once at logon, reads which displays are active, launches Hydra in the matching mode and exits. One executable of about 240 KB. No admin rights, no runtime to install, no background process. The settings window is in English and Portuguese (Brasil), with light and dark themes.

Independent project. Not affiliated with or endorsed by the Hydra Launcher team.

## Features

### Detection

- Identifies displays by their EDID hardware ID, not by port or display number.
- Waits for HDMI TVs that appear seconds after logon, up to a configurable limit.
- Three [rules](#rules) for setups where the TV and the monitor are on at the same time.
- Tells two identical displays apart by the port they use.

### Launch

- Big Picture opens in front, past Windows' focus-stealing protection, and is brought back once if another app takes the focus.
- On the monitor, Hydra starts in the tray, minimized, or not at all.
- An already open Hydra is switched to Big Picture on the TV and left alone on the monitor.
- Detects Hydra's own autostart, which would conflict, and turns it off in one click.

### Settings window

- Shows what Hydra would open if Windows started now, and updates as settings change.
- **Test now** runs the logon flow on demand.
- Remembers displays that are off, so the TV does not need to be on to change its settings.
- Light and dark themes that follow Windows. English and Portuguese (Brasil).

### Install and updates

- Per-user install. No admin rights, no runtime, no background process.
- Updates in one click from the settings window, checked against the published SHA-256.
- Never touches the network at logon.
- **Uninstall** removes every file and registry value HDL created.

## How it works

1. Windows runs `HDL.exe --startup` from `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
2. HDL reads the active displays every second through the Windows CCD API (`QueryDisplayConfig`). HDMI TVs often appear a few seconds after logon, so it waits up to 12 s.
3. Two equal readings in a row that satisfy the [rule](#rules) mean Big Picture. No match before the timeout means Desktop.
4. **Big Picture:** `Hydra.exe --big-picture`. The window is brought to the front past Windows' focus-stealing protection, and again 3 s later in case another app (Discord, Steam) took the focus. If Hydra is already open, that window switches to Big Picture.
5. **Desktop:** Hydra starts in the tray, minimized, or not at all. If Hydra is already open, it is left alone.
6. HDL writes one line to the log and exits.

Displays are identified by their EDID hardware ID (e.g. `GSM5B7F`), which does not change when the cable moves to another port. Details in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Install

Requires Windows 10 (1903 or later) or Windows 11, which already include .NET Framework 4.8, and Hydra Launcher.

1. Download `HDL-x.y.z-win-x64.zip` from the [latest release](https://github.com/Enzf4/HydraDisplayLauncher/releases/latest).
2. Extract it and run `HDL.exe` from the `HDL-x.y.z-win-x64` folder. SmartScreen warns because the executable is not code-signed: **More info → Run anyway**. Every release is built from this repository by GitHub Actions and published with its SHA-256.
3. Click **Install**. HDL copies itself to `%LOCALAPPDATA%\Programs\HydraDisplayLauncher\`, adds a Start Menu shortcut, enables **Start with Windows** and opens the settings window. The downloaded files can be deleted afterwards.
4. Under **Displays**, check the TV. If it is off, turn it on while the window is open: the list refreshes, and the TV is remembered from then on.
5. If HDL reports that Hydra starts by itself, click **Disable Hydra autostart**. In Hydra's settings, turn off both starting with the system and starting in Big Picture. HDL makes both decisions now.
6. Click **Save**.

Run from anywhere else, `HDL.exe` only shows the install screen. The settings open from the installed copy, through the Start Menu shortcut. **Test now** runs the logon flow immediately; **Open log** shows what was decided.

To verify the download:

```powershell
(Get-FileHash .\HDL-x.y.z-win-x64.zip -Algorithm SHA256).Hash
```

The result must match the `.sha256` file published with the release.

**Update:** when a new version is out, the settings window shows it at the top. **Update** downloads it from the release, checks it against the published SHA-256, replaces `HDL.exe` and reopens the window. Settings and the **Start with Windows** choice are kept. The check runs only when the settings window opens, never at logon, and can be turned off under **Behavior → Check for updates**. Versions before 1.3.0 do not check: update them by hand, by running the new `HDL.exe` and clicking **Update**.

**Uninstall:** open HDL and click **Uninstall**. Everything in the table below is removed, and HDL offers to restore Hydra's own autostart.

| What | Where |
|---|---|
| Program | `%LOCALAPPDATA%\Programs\HydraDisplayLauncher\HDL.exe` |
| Settings | `%APPDATA%\HydraDisplayLauncher\config.json` |
| Log | `%LOCALAPPDATA%\HydraDisplayLauncher\hdl.log` |
| Autostart | Value `HydraDisplayLauncher` in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` |
| Shortcut | Start Menu → *Hydra Display Launcher* |

## Rules

The rule matters when the TV and the monitor can be on at the same time.

| Rule | Big Picture when | Use it for |
|---|---|---|
| **When a checked TV is the primary display** (default) | the display Windows chose as primary is checked | TV and monitor both connected; the primary decides |
| **Whenever a checked TV is on** | any checked display is on | TV alone, or mirrored |
| **Only when every active display is checked** | every active display is checked | Strictest: no Big Picture when the TV is a second screen |

On the monitor, Hydra opens:

| Option | Hydra closed | Hydra already open |
|---|---|---|
| **In the tray (hidden)** (default) | `Hydra.exe --hidden` | left alone |
| **Minimized to the taskbar** | started and minimized | left alone |
| **Don't open it** | nothing | left alone |

## Command line

| Command | What it does | Exit code |
|---|---|---|
| `HDL.exe` | Opens the settings window | — |
| `HDL.exe --startup` | The logon flow, as called by the Run entry | `0` ok · `2` no config · `3` Hydra not found · `4` Hydra failed to start |
| `HDL.exe --dry-run` | Full detection, including the wait. Prints the decision, launches nothing | `0` |
| `HDL.exe --list-displays` | Prints the active displays as JSON | `0` |
| `HDL.exe --force bigpicture\|desktop` | Skips detection. Useful for a desktop shortcut | same as `--startup` |

HDL is a windowed application. From a terminal, pipe its output so the shell waits for it:

```bat
HDL.exe --list-displays | more
```
```powershell
.\HDL.exe --dry-run | Out-String
```

## Configuration

Everything is editable in the window. Advanced values live in `%APPDATA%\HydraDisplayLauncher\config.json`:

```json
{
  "version": 1,
  "hydraPath": "C:\\Users\\you\\AppData\\Local\\Programs\\Hydra\\Hydra.exe",
  "rule": "PrimaryIsBigPicture",
  "desktopMode": "tray",
  "timing": {
    "initialDelayMs": 0,
    "pollIntervalMs": 1000,
    "detectTimeoutMs": 12000,
    "stableReadings": 2,
    "focusTimeoutMs": 15000,
    "focusRetry": true,
    "fastDesktop": false
  },
  "displays": [
    { "hardwareId": "GSM5B7F", "friendlyName": "LG TV SSCR2", "bigPicture": true },
    { "hardwareId": "DEL41F2", "friendlyName": "DELL U2422H", "bigPicture": false }
  ],
  "logLevel": "info",
  "checkForUpdates": true
}
```

| Key | Default | Range | Meaning |
|---|---|---|---|
| `initialDelayMs` | 0 | 0–30000 | Wait before the first reading |
| `pollIntervalMs` | 1000 | 250–5000 | Time between readings |
| `detectTimeoutMs` | 12000 | 0–60000 | No TV by then means Desktop |
| `stableReadings` | 2 | 1–5 | Equal readings in a row required for Big Picture. Filters a TV that flickers on for a moment |
| `focusTimeoutMs` | 15000 | 1000–60000 | How long to wait for Hydra's window |
| `focusRetry` | true | | Bring Big Picture to the front again after 3 s |
| `fastDesktop` | false | | Decide Desktop immediately when no display is HDMI. Off by default because HDMI monitors exist |
| `logLevel` | info | debug · info · warn · error | `debug` logs every display reading |
| `checkForUpdates` | true | | Ask GitHub for a newer version when the settings window opens |

Unknown keys are ignored. Out-of-range values are clamped. An unreadable file is moved to `config.bad.json` and replaced with defaults.

## Troubleshooting

The log records one line per boot with the decision and the reason:

```
2026-12-03T08:01:12.345-03:00 INFO  decision=BigPicture reason="primary = LG TV SSCR2 (GSM5B7F), checked for Big Picture" waited=3120ms
```

| Symptom | Cause and fix |
|---|---|
| **Install** or **Update** fails with "could not copy HDL" | The installed copy is open. Close it and try again. |
| On the monitor, Hydra opens as a normal window | Hydra's own autostart is still on, so Hydra was already open when HDL ran. Use **Disable Hydra autostart** and turn the option off in Hydra. The log shows a `WARN`. |
| On the monitor, Hydra opens in Big Picture | Hydra's "start in Big Picture" option is on. Turn it off. |
| On the TV, HDL chose Desktop | The TV came up after the timeout. Check `waited=` in the log and raise **Wait for the TV** or `initialDelayMs`. |
| Big Picture opens behind other windows | Check `focus=` in the log. Keep `focusRetry` on, or delay the startup app that takes the focus. |
| Two identical displays | They share a hardware ID, so HDL tells them apart by port. Check them again after changing cables. |
| **Update** fails | GitHub could not be reached, or the download did not match the published checksum. HDL is left unchanged. Answer **Yes** to open the release page and update by hand. |
| `exit=3` in the log | Hydra was not found. Select `Hydra.exe` with **Change…**. Always required for portable Hydra. |

## Building

Requires the [.NET SDK 8+](https://dotnet.microsoft.com/download). The project targets .NET Framework 4.8; the reference assemblies come from NuGet, so it also compiles on Linux and macOS.

```bash
dotnet build -c Release    # src/HDL/bin/Release/net48/HDL.exe
dotnet test                # unit tests, run on Windows
```

```
src/HDL/
├─ Program.cs     argument parsing and routing
├─ Core/          detection, rules, startup flow, Hydra launch and focus, config, log
├─ Native/        P/Invoke: CCD display API, user32
└─ UI/            settings window (WinForms, built in code)
tests/HDL.Tests/  xUnit: rules, timing loop, locator, registry, config, struct layout
docs/             architecture, manual hardware test plan, images
```

Pushing a `vX.Y.Z` tag makes [GitHub Actions](.github/workflows/build.yml) build, test and publish `HDL-X.Y.Z-win-x64.zip` with its SHA-256.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Bug reports should include the log and the output of `--list-displays`.

## License

[MIT](LICENSE). Hydra Launcher is a separate project by its own authors.

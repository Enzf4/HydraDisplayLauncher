<div align="center">

<img src="docs/icon.png" width="112" alt="Hydra Display Launcher icon" />

# Hydra Display Launcher

**Opens [Hydra Launcher](https://github.com/hydralauncher/hydra) in Big Picture when your PC boots on the TV — and quietly in the tray when it boots on the monitor.**

[![build](https://github.com/Enzf4/HydraDisplayLauncher/actions/workflows/build.yml/badge.svg)](https://github.com/Enzf4/HydraDisplayLauncher/actions/workflows/build.yml)
[![release](https://img.shields.io/github/v/release/Enzf4/HydraDisplayLauncher?sort=semver)](https://github.com/Enzf4/HydraDisplayLauncher/releases/latest)
[![license: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?logo=windows)

🇧🇷 [Leia em português](README.pt-BR.md)

</div>

> [!NOTE]
> Independent community project. **Not affiliated with, or endorsed by, the Hydra Launcher team.**

---

## Why

If your gaming PC is plugged into both a TV and a monitor, you want different things at logon:

| The PC boots on… | HDL does |
|---|---|
| 📺 **The TV** (or any display you mark) | Opens Hydra **in Big Picture, focused**, ready for the controller |
| 🖥️ **The monitor** | Opens Hydra **in the tray** (or minimized, or not at all) — no Big Picture |

Hydra's own "start with Windows" option can't tell the two apart. HDL can.

## Features

- **One tiny `.exe`** (~100 KB). No installer required, no runtime to install, nothing running in the background: it runs at logon, decides, launches Hydra and exits.
- **No admin rights.** Everything lives in `HKCU` and your user folders.
- **Waits for the TV.** HDMI TVs often appear a few seconds after logon; HDL polls for up to 12 s (configurable) before deciding.
- **Reliable focus.** Works around Windows' focus-stealing protection so Big Picture actually ends up in front, and tries again if Discord/Steam grab the focus.
- **Three rules** for setups with both screens on at once (see [Rules](#rules)).
- **Remembers displays** — mark the TV while you are on the monitor, if HDL has seen it once.
- **English and Português (Brasil)**, light and dark theme.

## Requirements

- Windows 10 (1903 or newer) or Windows 11 — .NET Framework 4.8 is already part of them.
- [Hydra Launcher](https://github.com/hydralauncher/hydra) installed.

## Quick start

1. Download `HDL-x.y.z-win-x64.zip` from the [latest release](https://github.com/Enzf4/HydraDisplayLauncher/releases/latest) and extract `HDL.exe`.
2. Run `HDL.exe`. (Windows SmartScreen may warn about an unknown publisher: **More info → Run anyway**. The exe is built by GitHub Actions from this repository; the release has a SHA-256 checksum.)
3. In **Connected displays**, check your TV.  
   Not connected right now? Plug it in once — HDL remembers every display it sees.
4. If the yellow warning **"Hydra is set to start by itself"** shows up, click **Disable Hydra autostart**. Then, in Hydra's settings, turn off the options to start Hydra with the system and to start in Big Picture.
5. Click **Install** (copies HDL to `%LOCALAPPDATA%\Programs` and turns on *Start with Windows*), then **Save**.

That's it. The line **"Right now it would be: …"** shows, live, what HDL would do with the current displays, and **Test now** runs it for real.

## Rules

| Rule | Big Picture when… | Good for |
|---|---|---|
| **Primary display is checked** *(default)* | the display Windows chose as **primary** is checked | TV and monitor both connected; whichever is primary wins |
| **Any checked display is active** | **any** checked display is on | TV used alone, or mirrored |
| **Only checked displays are active** | **every** active display is checked | Strictest: avoids Big Picture when the TV is just a second screen |

## On the monitor

| Option | Hydra closed | Hydra already open |
|---|---|---|
| **In the tray (hidden)** *(default)* | `Hydra.exe --hidden` | left alone |
| **Minimized to the taskbar** | starts Hydra and minimizes its window | left alone |
| **Don't open it** | nothing | left alone |

On the TV, HDL always runs `Hydra.exe --big-picture`; if Hydra is already open, it switches that window to Big Picture.

## How it works

```mermaid
flowchart TD
    A[Windows logon] --> B["HKCU\…\Run: HDL.exe --startup"]
    B --> C[Load config.json]
    C --> D{Read active displays<br/>every 1 s}
    D -->|rule says TV,<br/>2 readings in a row| E[Big Picture]
    D -->|12 s without TV| F[Desktop]
    E --> G["Hydra.exe --big-picture<br/>+ bring window to front"]
    F --> H{Hydra already open?}
    H -->|no| I["Hydra.exe --hidden<br/>(or minimized / nothing)"]
    H -->|yes| J[leave it alone]
    G & I & J --> K[Write log and exit]
```

Displays are read with the Windows CCD API (`QueryDisplayConfig`) and identified by their EDID hardware ID (e.g. `GSM5B7F`), which doesn't change when you switch HDMI ports. Details in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Command line

| Command | What it does | Exit code |
|---|---|---|
| `HDL.exe` | Opens the settings window | — |
| `HDL.exe --startup` | The logon flow (what the Run entry calls) | `0` ok · `2` no config · `3` Hydra not found · `4` failed to start Hydra |
| `HDL.exe --dry-run` | Full detection (with waiting), prints the decision, launches nothing | `0` |
| `HDL.exe --list-displays` | Prints the active displays as JSON | `0` |
| `HDL.exe --force bigpicture\|desktop` | Skips detection — handy for a desktop shortcut | like `--startup` |

HDL is a windowed app, so from a terminal pipe its output to make the shell wait for it:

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
  "logLevel": "info"
}
```

| Key | Default | Range | Meaning |
|---|---|---|---|
| `initialDelayMs` | 0 | 0–30000 | Wait before the first reading |
| `pollIntervalMs` | 1000 | 250–5000 | Time between readings |
| `detectTimeoutMs` | 12000 | 0–60000 | No TV by then → Desktop |
| `stableReadings` | 2 | 1–5 | Equal readings in a row needed for Big Picture (ignores a TV that flickers on for a moment) |
| `focusTimeoutMs` | 15000 | 1000–60000 | How long to wait for Hydra's window |
| `focusRetry` | true | | Bring Big Picture to the front again after 3 s |
| `fastDesktop` | false | | Decide Desktop immediately when no display is HDMI (off by default because HDMI monitors exist) |
| `logLevel` | info | debug · info · warn · error | `debug` logs every display reading |

Unknown keys are ignored, out-of-range values are clamped, and an unreadable file is moved to `config.bad.json` and replaced with defaults.

## Troubleshooting

The log is at `%LOCALAPPDATA%\HydraDisplayLauncher\hdl.log` (**Open log** button). One line per boot tells you what was decided and why:

```
2026-12-03T08:01:12.345-03:00 INFO  decision=BigPicture reason="primary = LG TV SSCR2 (GSM5B7F), checked for Big Picture" waited=3120ms
```

| Symptom | Fix |
|---|---|
| On the monitor, Hydra opens in a normal window | Hydra's own autostart is still on, so Hydra was already open when HDL ran. Use **Disable Hydra autostart** and turn the option off inside Hydra. The log shows a `WARN` about it. |
| On the monitor, Hydra opens in Big Picture | Turn off Hydra's own "start in Big Picture" option. |
| On the TV, HDL chose Desktop | The TV woke up too late: raise **Wait for the TV** (or `initialDelayMs`). Check `waited=` in the log. |
| Big Picture opens behind other windows | Look for `focus=` in the log. Keep `focusRetry` on; startup apps that steal focus can be delayed in their own settings. |
| Two identical monitors/TVs | They share a hardware ID, so HDL tells them apart by port. Re-check them after changing cables. |
| `exit=3` in the log | HDL can't find Hydra: choose `Hydra.exe` with **Browse…** (always needed for the portable version of Hydra). |

## Uninstall

Open HDL → **Uninstall**. It removes the Run entry, the Start Menu shortcut, settings, log and the installed copy, and offers to turn Hydra's own autostart back on as it was.

## Building from source

Requires the [.NET SDK 8+](https://dotnet.microsoft.com/download) (the project targets .NET Framework 4.8; the reference assemblies come from NuGet at build time, so it even compiles on Linux/macOS).

```bash
dotnet build -c Release          # → src/HDL/bin/Release/net48/HDL.exe
dotnet test                      # unit tests (run on Windows)
```

```
src/HDL/
├─ Program.cs                 argument parsing and routing
├─ Core/                      detection, rules, startup flow, Hydra launch/focus, config, log
├─ Native/                    P/Invoke: CCD display API, user32
└─ UI/                        settings window (WinForms, built in code)
tests/HDL.Tests/              xUnit: rules, timing loop, locator, registry, config, struct layout
docs/                         architecture and the manual hardware test plan
```

Releases are built by [GitHub Actions](.github/workflows/build.yml): pushing a `vX.Y.Z` tag builds, tests and publishes `HDL-X.Y.Z-win-x64.zip` with its SHA-256.

## Roadmap

- **v2:** react when the display changes with the PC already on (hot-plug).
- Other launchers (Steam Big Picture, Playnite) — the architecture already allows it.
- `winget` package.

## Contributing

Issues and pull requests are welcome — see [CONTRIBUTING.md](CONTRIBUTING.md). Bug reports are much easier to solve with the log and the output of `--list-displays`.

## License

[MIT](LICENSE). Hydra Launcher is a separate project by its own authors.

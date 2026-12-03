# Manual test plan (real hardware)

Unit tests cover rules, timing, config, registry and lookup logic. What they cannot cover — real displays, HDMI timing, Hydra's behavior and window focus — is checked by hand before each release.

**Setup:** a PC with a TV (HDMI) and a monitor, Hydra installed, HDL installed with the TV checked, Hydra's autostart disabled. Set `"logLevel": "debug"` while testing. After each boot, open the log and record `decision`, `waited`, `action` and `focus`.

## Boot scenarios

| # | Scenario | Expected |
|---|---|---|
| B1 | Boot with only the TV on | Big Picture in front; `decision=BigPicture`, `focus=ok` or `fallback` |
| B2 | Boot with only the monitor on | Hydra only in the tray; `action=StartHidden` |
| B3 | Both on, TV primary (rule *Primary*) | Big Picture |
| B4 | Both on, monitor primary (rule *Primary*) | Tray |
| B5 | Both on, TV as 2nd screen, rule *Any* | Big Picture |
| B6 | Both on, rule *Only* | Tray (reason names the monitor) |
| B7 | Mirrored TV + monitor, rule *Primary* | Big Picture |
| B8 | TV in standby at power-on, woken by the controller/CEC within ~10 s | Big Picture; `waited` ≈ time the TV took |
| B9 | TV takes longer than *Wait for the TV* | Tray (expected); raising the wait fixes it |
| B10 | TV boot with Discord/Steam starting at logon | Big Picture ends up in front (check `focusRetry=` lines) |
| B11 | Monitor boot, mode *Minimized to the taskbar* | Hydra on the taskbar, minimized, not focused |
| B12 | Monitor boot, mode *Don't open it* | Hydra not running |

**M5 acceptance:** B1 succeeds with Big Picture in front in at least 9 of 10 boots.

## Hydra already running

| # | Scenario | Expected |
|---|---|---|
| R1 | Hydra open on the desktop, run `HDL.exe --force bigpicture` | The open window switches to Big Picture and comes to the front |
| R2 | Hydra open, run `HDL.exe --force desktop` | Nothing changes (`action=None`) |
| R3 | Hydra's own autostart left on, boot on the monitor | HDL logs a `WARN` about the conflict |

## Settings window

| # | Check |
|---|---|
| U1 | The list shows every connected display with connector, resolution and ★ on the primary |
| U2 | Unplugging/plugging a display refreshes the list by itself; disconnected ones turn grey |
| U3 | Checking/unchecking updates "Right now it would be" immediately |
| U4 | **Disable Hydra autostart** removes the `Hydra` Run value and stores it in `config.json` → `backup` |
| U5 | **Test now** does what the preview says |
| U6 | `HDL.exe` run from Downloads shows only the install screen. **Install** → `%LOCALAPPDATA%\Programs\HydraDisplayLauncher\HDL.exe`, Start Menu shortcut, Run value pointing there, settings window opens from the installed copy; survives a reboot. Running it again from Downloads offers **Update** and keeps the settings and a disabled Start with Windows |
| U7 | **Uninstall** removes Run value, shortcut, `%APPDATA%\HydraDisplayLauncher`, `%LOCALAPPDATA%\HydraDisplayLauncher` and the install folder; optional restore of Hydra's autostart works |
| U8 | Windows in dark mode → dark window; Portuguese Windows → texts in Portuguese |
| U9 | 150 % and 200 % scaling: nothing clipped |

## Command line

| # | Check |
|---|---|
| C1 | `HDL.exe --list-displays \| more` prints valid JSON |
| C2 | `HDL.exe --dry-run \| more` waits, prints the decision, opens nothing |
| C3 | `HDL.exe --startup` without a config → exit code 2 and an `ERROR` line |
| C4 | Hydra path invalid and not discoverable → exit code 3 |
| C5 | A garbled `config.json` becomes `config.bad.json` and defaults are recreated |

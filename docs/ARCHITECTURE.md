# Architecture

HDL is one WinForms executable that either shows a window (no arguments) or runs headless (`--startup`, `--dry-run`, `--list-displays`, `--force`). At logon it runs, decides, launches Hydra and exits — there is no resident process.

```
Program.Main(args)
  ├─ (no args)         → UI/ConfigForm when running from the install folder, UI/InstallForm otherwise
  ├─ --startup         → Core/StartupRunner
  ├─ --dry-run         → Core/StartupRunner (launches nothing, echoes the log)
  ├─ --list-displays   → Core/DisplayDetector → JSON
  └─ --force X         → Core/StartupRunner without detection
```

| Component | Responsibility |
|---|---|
| `DisplayDetector` | `QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS)` + `DisplayConfigGetDeviceInfo(GET_TARGET_NAME)` → name, hardware ID, connector, primary, resolution |
| `RuleEngine` | Pure function: active displays + config → `Decision { Mode, Reason }` |
| `StartupRunner` | Logon flow; the polling loop `WaitForDecision` |
| `HydraLocator` | Finds `Hydra.exe` (saved path → `hydralauncher://` handler → uninstall entries → default folder) |
| `HydraLauncher` | Decision table, starts Hydra, focus / minimize |
| `WindowFocus` | Finds Hydra's top-level window and brings it to the front |
| `StartupRegistrar` | `HKCU\…\Run` for HDL, and detection/backup of Hydra's own autostart |
| `Installer` | Copy to `%LOCALAPPDATA%\Programs`, Start Menu shortcut, uninstall. The settings window exists only in the installed copy, so the Run entry always points there |
| `Updater` | Settings window only. Reads where `github.com/…/releases/latest` redirects (no API rate limit), downloads `HDL-x.y.z-win-x64.zip`, checks the published SHA-256 and the exe's assembly version, renames the running exe to `HDL.exe.old` and copies the new one in place. The next start deletes `HDL.exe.old` |
| `ConfigStore` / `Log` | `%APPDATA%\HydraDisplayLauncher\config.json`, `%LOCALAPPDATA%\HydraDisplayLauncher\hdl.log` |

System dependencies used by the logic that matters are behind small interfaces (`IDisplaySource`, `IClock`, `IRegistry`), so the tests run without real displays, time or registry.

## What HDL relies on in Hydra

Checked against `hydralauncher/hydra` (`main`, December 2026):

| Behavior | Consequence for HDL |
|---|---|
| `--big-picture` opens the window directly in Big Picture | Used on the TV |
| `--hidden` creates only the tray icon | Used on the monitor (`tray`) |
| Single instance; a second `--big-picture` is forwarded and opens Big Picture | Works even if Hydra is already open |
| A second `--hidden` is **ignored**: the window is restored and focused | On the monitor, a running Hydra is left alone; Hydra's own autostart must be off |
| "Start in Big Picture" preference applies to every window opening | Must be off, or `taskbar` mode also opens in Big Picture |
| Autostart is the `Hydra` value in `HKCU\…\Run` | HDL detects it, backs it up and can remove it (only on click) |

## Display identity

The key is the **hardware ID** taken from the device path (`\\?\DISPLAY#GSM5B7F#…` → `GSM5B7F`, i.e. EDID manufacturer + product code). It is stable across boots and HDMI ports. When two saved displays share it (identical monitors), the full device path breaks the tie; that path includes the port, so the UI warns that changing cables may require re-checking.

The primary display is the one whose source mode is at desktop position (0,0). Mirrored targets share a source, so all of them count as primary.

## Detection loop

```
wait initialDelayMs
loop every pollIntervalMs:
    decision = RuleEngine(active displays)
    BigPicture → stable++ ; return when stable ≥ stableReadings (or at the deadline)
    Desktop    → stable = 0 ; return when elapsed ≥ detectTimeoutMs
```

A Big Picture reading at the deadline still wins, because that is exactly the "TV just woke up" case.

## Focus routine (Big Picture)

1. `AllowSetForegroundWindow(ASFW_ANY)` before starting Hydra. HDL was started by Explorer at logon, so it usually has foreground rights to pass on.
2. Wait (≤ `focusTimeoutMs`) for a visible, unowned, uncloaked window of any `Hydra.exe` process; a full-screen one is taken at once, otherwise the largest after 5 s.
3. `SetForegroundWindow`. If Windows refuses: `AttachThreadInput` to the foreground thread + a no-op Alt key press + `BringWindowToTop` + `SetForegroundWindow`.
4. With `focusRetry`, check again after 3 s, since other startup apps often steal the focus.

The result is logged as `focus=ok|fallback|failed`.

## Design decisions

| Decision | Why |
|---|---|
| .NET Framework 4.8 | Ships with Windows 10 1903+ and 11: a ~240 KB exe with nothing to install. .NET 8 self-contained is 60 MB+; Native AOT has no WinForms |
| No NuGet at runtime | `DataContractJsonSerializer` from the BCL; the only package is the build-time reference assemblies |
| Run key, not Task Scheduler or a service | A service runs in session 0 and cannot show windows; a scheduled task is harder to set up without admin |
| UI built in code, no `.Designer.cs` | Readable diffs, no designer dependency |
| Owner-drawn controls in `UI/Controls` | `ListView`, `ComboBox` and `NumericUpDown` keep light parts in dark mode. The custom controls read `Theme.Current` and scale with `Theme.S`, so the forms use `AutoScaleMode.None` |
| Texts in `Strings.cs`, not `.resx` | `.resx` translations ship as a satellite folder (`pt-BR\HDL.resources.dll`), breaking the single-file download |
| System DPI awareness | Per-Monitor V2 in WinForms on .NET Framework needs an `HDL.exe.config` next to the exe |

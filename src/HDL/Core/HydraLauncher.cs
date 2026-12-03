using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using HDL.Native;

namespace HDL.Core
{
    internal enum LaunchAction { None, StartBigPicture, StartHidden, StartMinimized }

    /// <summary>Starts Hydra with the right arguments for the decision and handles focus/minimize.</summary>
    internal static class HydraLauncher
    {
        /// <summary>
        /// The decision table. Hydra is single-instance: a second "Hydra.exe --big-picture" is forwarded to
        /// the running one and opens Big Picture there, but a second "--hidden" would restore and focus the
        /// window — so in Desktop mode a running Hydra is left alone.
        /// </summary>
        public static LaunchAction Plan(Mode mode, DesktopMode desktopMode, bool hydraRunning)
        {
            if (mode == Mode.BigPicture) return LaunchAction.StartBigPicture;
            if (hydraRunning) return LaunchAction.None;
            switch (desktopMode)
            {
                case DesktopMode.Tray: return LaunchAction.StartHidden;
                case DesktopMode.Taskbar: return LaunchAction.StartMinimized;
                default: return LaunchAction.None;
            }
        }

        public static string Arguments(LaunchAction action)
        {
            switch (action)
            {
                case LaunchAction.StartBigPicture: return "--big-picture";
                case LaunchAction.StartHidden: return "--hidden";
                default: return "";
            }
        }

        public static int Execute(string hydraPath, Mode mode, AppConfig config)
        {
            if (string.IsNullOrEmpty(hydraPath)) return StartupRunner.ExitHydraNotFound;

            bool running = IsRunning(hydraPath);
            var action = Plan(mode, config.DesktopMode, running);
            Log.Info($"action={action} hydraRunning={running} desktopMode={config.DesktopModeName}");
            if (action == LaunchAction.None) return StartupRunner.ExitOk;

            if (action == LaunchAction.StartBigPicture)
                User32.AllowSetForegroundWindow(User32.ASFW_ANY);

            var args = Arguments(action);
            try
            {
                Process.Start(new ProcessStartInfo(hydraPath, args)
                {
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(hydraPath) ?? "",
                })?.Dispose();
                Log.Info($"started \"{hydraPath}\" {args}".TrimEnd());
            }
            catch (Exception ex)
            {
                Log.Error($"failed to start Hydra: {ex.Message}");
                return StartupRunner.ExitLaunchFailed;
            }

            var t = config.Timing;
            if (action == LaunchAction.StartBigPicture) FocusBigPicture(hydraPath, t);
            else if (action == LaunchAction.StartMinimized) Minimize(hydraPath, t);
            return StartupRunner.ExitOk;
        }

        private static void FocusBigPicture(string hydraPath, TimingConfig t)
        {
            var hwnd = WindowFocus.WaitForWindow(() => HydraPids(hydraPath), t.FocusTimeoutMs, preferFullscreen: true);
            if (hwnd == IntPtr.Zero)
            {
                Log.Warn($"focus=failed (no Hydra window after {t.FocusTimeoutMs}ms)");
                return;
            }
            Log.Info("focus=" + WindowFocus.BringToFront(hwnd));

            if (!t.FocusRetry) return;
            // Other startup apps (Discord, Steam…) often grab the focus a moment later.
            Thread.Sleep(3000);
            var current = WindowFocus.FindBest(HydraPids(hydraPath), out _);
            if (current == IntPtr.Zero) current = hwnd;
            if (User32.GetForegroundWindow() != current)
                Log.Info("focusRetry=" + WindowFocus.BringToFront(current));
        }

        private static void Minimize(string hydraPath, TimingConfig t)
        {
            var hwnd = WindowFocus.WaitForWindow(() => HydraPids(hydraPath), t.FocusTimeoutMs, preferFullscreen: false);
            if (hwnd == IntPtr.Zero)
            {
                Log.Warn("minimize=failed (no Hydra window)");
                return;
            }
            // Electron can show the window again once it finishes loading: keep it minimized for a while.
            for (int i = 0; i < 16; i++)
            {
                if (!User32.IsIconic(hwnd)) User32.ShowWindow(hwnd, User32.SW_SHOWMINNOACTIVE);
                Thread.Sleep(250);
            }
            Log.Info("minimize=ok");
        }

        public static bool IsRunning(string hydraPath) => HydraPids(hydraPath).Count > 0;

        /// <summary>PIDs of processes running this exact Hydra.exe (Electron runs several).</summary>
        public static HashSet<int> HydraPids(string hydraPath)
        {
            var pids = new HashSet<int>();
            var name = Path.GetFileNameWithoutExtension(hydraPath);
            foreach (var p in Process.GetProcessesByName(name))
            {
                using (p)
                {
                    string file = null;
                    try { file = p.MainModule?.FileName; }
                    catch { /* no access: assume it is ours */ }
                    if (file == null || AppPaths.SamePath(file, hydraPath)) pids.Add(p.Id);
                }
            }
            return pids;
        }
    }
}

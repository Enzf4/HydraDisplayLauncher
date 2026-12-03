using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using HDL.Native;

namespace HDL.Core
{
    /// <summary>Finds Hydra's top-level window and brings it to the front despite the foreground lock.</summary>
    internal static class WindowFocus
    {
        private const int PollMs = 250;
        private const int SettleMs = 5000;

        /// <summary>
        /// Waits for a visible window of the given processes. With <paramref name="preferFullscreen"/>,
        /// returns as soon as a full-screen window appears (Big Picture), or the largest window once one
        /// has been visible for a few seconds without going full screen.
        /// </summary>
        public static IntPtr WaitForWindow(Func<ICollection<int>> pids, int timeoutMs, bool preferFullscreen)
        {
            var sw = Stopwatch.StartNew();
            long firstSeen = -1;
            var best = IntPtr.Zero;

            while (true)
            {
                var found = FindBest(pids(), out bool fullscreen);
                if (found != IntPtr.Zero)
                {
                    best = found;
                    if (!preferFullscreen || fullscreen) return found;
                    if (firstSeen < 0) firstSeen = sw.ElapsedMilliseconds;
                    else if (sw.ElapsedMilliseconds - firstSeen >= SettleMs) return found;
                }
                if (sw.ElapsedMilliseconds >= timeoutMs) return best;
                Thread.Sleep(PollMs);
            }
        }

        /// <summary>Largest visible, unowned, uncloaked top-level window of the processes; full-screen ones first.</summary>
        public static IntPtr FindBest(ICollection<int> pids, out bool fullscreen)
        {
            var best = IntPtr.Zero;
            long bestArea = 0;
            bool bestFull = false;

            if (pids.Count > 0)
            {
                User32.EnumWindows((hwnd, _) =>
                {
                    User32.GetWindowThreadProcessId(hwnd, out uint pid);
                    if (!pids.Contains((int)pid) || !User32.IsWindowVisible(hwnd)) return true;
                    if (User32.GetWindow(hwnd, User32.GW_OWNER) != IntPtr.Zero) return true;
                    if (User32.DwmGetWindowAttribute(hwnd, User32.DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return true;
                    if (!User32.GetWindowRect(hwnd, out var r) || r.Width < 100 || r.Height < 100) return true;

                    bool full = IsFullscreen(hwnd, r);
                    long area = (long)r.Width * r.Height;
                    if ((full && !bestFull) || (full == bestFull && area > bestArea))
                    {
                        best = hwnd;
                        bestArea = area;
                        bestFull = full;
                    }
                    return true;
                }, IntPtr.Zero);
            }

            fullscreen = bestFull;
            return best;
        }

        private static bool IsFullscreen(IntPtr hwnd, User32.RECT r)
        {
            var mi = new User32.MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(User32.MONITORINFO)) };
            var mon = User32.MonitorFromWindow(hwnd, User32.MONITOR_DEFAULTTONEAREST);
            if (mon == IntPtr.Zero || !User32.GetMonitorInfo(mon, ref mi)) return false;
            var m = mi.rcMonitor;
            return r.Left <= m.Left && r.Top <= m.Top && r.Right >= m.Right && r.Bottom >= m.Bottom;
        }

        /// <returns>"ok", "fallback" (needed the thread-input trick) or "failed".</returns>
        public static string BringToFront(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return "failed";
            if (User32.IsIconic(hwnd)) User32.ShowWindow(hwnd, User32.SW_RESTORE);
            if (User32.GetForegroundWindow() == hwnd) return "ok";
            if (User32.SetForegroundWindow(hwnd) && User32.GetForegroundWindow() == hwnd) return "ok";

            // Fallback: join the input queue of the current foreground thread, which lifts the lock,
            // and send a no-op Alt press so Windows treats us as the source of the last input.
            var fg = User32.GetForegroundWindow();
            uint fgThread = User32.GetWindowThreadProcessId(fg, out _);
            uint me = User32.GetCurrentThreadId();
            bool attached = fgThread != 0 && fgThread != me && User32.AttachThreadInput(me, fgThread, true);
            try
            {
                User32.keybd_event(User32.VK_MENU, 0, 0, UIntPtr.Zero);
                User32.keybd_event(User32.VK_MENU, 0, User32.KEYEVENTF_KEYUP, UIntPtr.Zero);
                User32.BringWindowToTop(hwnd);
                User32.SetForegroundWindow(hwnd);
            }
            finally
            {
                if (attached) User32.AttachThreadInput(me, fgThread, false);
            }
            return User32.GetForegroundWindow() == hwnd ? "fallback" : "failed";
        }
    }
}

using System.Collections.Generic;
using HDL.Core;

namespace HDL.UI
{
    /// <summary>Texts the settings window shows, kept apart from the controls so they can be tested.</summary>
    internal static class Presenter
    {
        /// <summary>The two lines of the status card: a lead-in and the outcome.</summary>
        public static (string Kicker, string Value) Status(Mode mode, DesktopMode desktop)
        {
            if (mode == Mode.BigPicture) return (Strings.StatusWouldOpen, Strings.StatusBigPicture);
            switch (desktop)
            {
                case DesktopMode.Tray: return (Strings.StatusWouldOpen, Strings.StatusTray);
                case DesktopMode.Taskbar: return (Strings.StatusWouldOpen, Strings.StatusTaskbar);
                default: return (Strings.StatusWouldNot, Strings.StatusClosed);
            }
        }

        /// <summary>"HDMI · 2560 × 1440 · connected", or "HDMI · not connected".</summary>
        public static string DisplayMeta(string connector, int width, int height, bool connected)
        {
            var parts = new List<string> { Strings.Connector(connector) };
            if (connected && width > 0 && height > 0) parts.Add($"{width} × {height}");
            parts.Add(connected ? Strings.StatusConnected : Strings.StatusDisconnected);
            return string.Join(" · ", parts);
        }
    }
}

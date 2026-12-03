using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using HDL.Native;
using Microsoft.Win32;

namespace HDL.UI
{
    /// <summary>
    /// Light/dark palette that follows the Windows "app mode" setting, plus the fonts and the DPI
    /// scale the owner-drawn controls use. Colors follow the Windows 11 Settings app.
    /// </summary>
    internal sealed class Theme
    {
        private static Theme _current;

        /// <summary>The theme detected once, when the first window opens.</summary>
        public static Theme Current => _current ?? (_current = Detect());

        public bool Dark { get; private set; }

        // Surfaces
        public Color Back { get; private set; }
        public Color Card { get; private set; }
        public Color CardBorder { get; private set; }
        public Color Divider { get; private set; }
        public Color Footer { get; private set; }
        public Color FooterBorder { get; private set; }

        // Text
        public Color Fore { get; private set; }
        public Color Muted { get; private set; }
        public Color Link { get; private set; }
        public Color Danger { get; private set; }
        public Color Warn { get; private set; }

        // Accent and inputs
        public Color Accent { get; private set; }
        public Color AccentHover { get; private set; }
        public Color OnAccent { get; private set; }
        public Color Control { get; private set; }
        public Color ControlHover { get; private set; }
        public Color ControlPressed { get; private set; }
        public Color ControlBorder { get; private set; }
        public Color Glyph { get; private set; }
        public Color Pill { get; private set; }
        public Color PillFore { get; private set; }

        // Status card and info bar
        public Color GoodBack { get; private set; }
        public Color GoodBorder { get; private set; }
        public Color GoodFore { get; private set; }
        public Color GoodIcon { get; private set; }
        public Color OnGoodIcon { get; private set; }
        public Color NeutralIcon { get; private set; }
        public Color OnNeutralIcon { get; private set; }
        public Color WarnBack { get; private set; }
        public Color WarnBorder { get; private set; }
        public Color WarnFore { get; private set; }
        public Color WarnIcon { get; private set; }
        public Color InfoBack { get; private set; }
        public Color InfoBorder { get; private set; }

        /// <summary>Scale of the system DPI over 96. HDL is system-DPI aware, so one value is enough.</summary>
        public float Scale { get; private set; } = 1f;

        public ThemeFonts Fonts { get; private set; }

        /// <summary>Scales a size given in pixels at 96 DPI.</summary>
        public int S(int px) => (int)Math.Round(px * Scale);

        public Padding S(int left, int top, int right, int bottom) => new Padding(S(left), S(top), S(right), S(bottom));

        private static Theme Detect()
        {
            bool dark = false;
            try
            {
                var v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                dark = v is int i && i == 0;
            }
            catch { /* older Windows: light */ }

            var theme = dark ? DarkPalette() : LightPalette();
            try
            {
                using (var g = Graphics.FromHwnd(IntPtr.Zero))
                    theme.Scale = g.DpiX / 96f;
            }
            catch { theme.Scale = 1f; }
            theme.Fonts = new ThemeFonts();
            return theme;
        }

        private static Color Hex(int rgb) => Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);

        private static Theme DarkPalette() => new Theme
        {
            Dark = true,
            Back = Hex(0x202020),
            Card = Hex(0x2B2B2B),
            CardBorder = Hex(0x1C1C1C),
            Divider = Hex(0x1C1C1C),
            Footer = Hex(0x1C1C1C),
            FooterBorder = Hex(0x141414),
            Fore = Hex(0xFFFFFF),
            Muted = Hex(0xB4B4B4),
            Link = Hex(0xC8C8C8),
            Danger = Hex(0xFF99A4),
            Warn = Hex(0xFCB900),
            Accent = Hex(0x4CC2FF),
            AccentHover = Hex(0x48B2EA),
            OnAccent = Hex(0x000000),
            Control = Hex(0x2D2D2D),
            ControlHover = Hex(0x323232),
            ControlPressed = Hex(0x272727),
            ControlBorder = Hex(0x3D3D3D),
            Glyph = Hex(0x9A9A9A),
            Pill = Hex(0x3A3A3A),
            PillFore = Hex(0xE0E0E0),
            GoodBack = Hex(0x1F3322),
            GoodBorder = Hex(0x2C4A2F),
            GoodFore = Hex(0x8FE080),
            GoodIcon = Hex(0x6CCB5F),
            OnGoodIcon = Hex(0x102010),
            NeutralIcon = Hex(0x3A3A3A),
            OnNeutralIcon = Hex(0xE0E0E0),
            WarnBack = Hex(0x433519),
            WarnBorder = Hex(0x5A4719),
            WarnFore = Hex(0xFFFFFF),
            WarnIcon = Hex(0xFCE100),
            InfoBack = Hex(0x1A2A36),
            InfoBorder = Hex(0x26425A),
        };

        private static Theme LightPalette() => new Theme
        {
            Back = Hex(0xF3F3F3),
            Card = Hex(0xFBFBFB),
            CardBorder = Hex(0xE5E5E5),
            Divider = Hex(0xECECEC),
            Footer = Hex(0xEBEBEB),
            FooterBorder = Hex(0xE0E0E0),
            Fore = Hex(0x1A1A1A),
            Muted = Hex(0x5F5F5F),
            Link = Hex(0x444444),
            Danger = Hex(0xB3261E),
            Warn = Hex(0x9D5D00),
            Accent = Hex(0x005FB8),
            AccentHover = Hex(0x196EBF),
            OnAccent = Hex(0xFFFFFF),
            Control = Hex(0xFFFFFF),
            ControlHover = Hex(0xF6F6F6),
            ControlPressed = Hex(0xF0F0F0),
            ControlBorder = Hex(0xD6D6D6),
            Glyph = Hex(0x8A8A8A),
            Pill = Hex(0xEBEBEB),
            PillFore = Hex(0x333333),
            GoodBack = Hex(0xDFF6DD),
            GoodBorder = Hex(0xC3E6C1),
            GoodFore = Hex(0x0E700E),
            GoodIcon = Hex(0x0F7B0F),
            OnGoodIcon = Hex(0xFFFFFF),
            NeutralIcon = Hex(0xE6E6E6),
            OnNeutralIcon = Hex(0x444444),
            WarnBack = Hex(0xFFF4CE),
            WarnBorder = Hex(0xF0DC9C),
            WarnFore = Hex(0x3B2A00),
            WarnIcon = Hex(0x9D5D00),
            InfoBack = Hex(0xEAF3FB),
            InfoBorder = Hex(0xC7DFF3),
        };

        /// <summary>Colors the form. Owner-drawn controls read the theme themselves.</summary>
        public void Apply(Form form)
        {
            form.BackColor = Back;
            form.ForeColor = Fore;
        }

        public void ApplyTitleBar(IWin32Window window)
        {
            if (!Dark) return;
            try
            {
                int on = 1;
                // 20 on Windows 10 20H1+ and 11; 19 on earlier Windows 10 builds.
                if (User32.DwmSetWindowAttribute(window.Handle, User32.DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, sizeof(int)) != 0)
                    User32.DwmSetWindowAttribute(window.Handle, 19, ref on, sizeof(int));
            }
            catch { /* no DWM: default title bar */ }
        }

        /// <summary>Dark scrollbars on a scrollable control.</summary>
        public void ApplyScrollbars(Control control)
        {
            if (!Dark) return;
            try { SetWindowTheme(control.Handle, "DarkMode_Explorer", null); }
            catch { /* no uxtheme: default scrollbars */ }
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string appName, string idList);
    }

    /// <summary>The type ramp: sizes in points, so Windows scales them with the DPI.</summary>
    internal sealed class ThemeFonts
    {
        public Font Body { get; }
        public Font Strong { get; }
        public Font Small { get; }
        public Font Section { get; }
        public Font Hero { get; }

        public ThemeFonts()
        {
            var family = SystemFonts.MessageBoxFont.FontFamily;
            // Segoe UI ships a separate Semibold family; elsewhere fall back to bold.
            var semibold = FontFamily.Families.FirstOrDefault(f => f.Name == "Segoe UI Semibold");
            Font Semi(float size) => semibold != null ? new Font(semibold, size) : new Font(family, size, FontStyle.Bold);

            Body = new Font(family, 10f);
            Small = new Font(family, 9f);
            Strong = Semi(10f);
            Section = Semi(10.5f);
            Hero = Semi(15f);
        }
    }
}

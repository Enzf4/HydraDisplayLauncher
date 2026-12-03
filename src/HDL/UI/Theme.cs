using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using HDL.Native;
using Microsoft.Win32;

namespace HDL.UI
{
    /// <summary>Light/dark palette that follows the Windows "app mode" setting.</summary>
    internal sealed class Theme
    {
        public bool Dark { get; private set; }
        public Color Back { get; private set; }
        public Color Surface { get; private set; }
        public Color Fore { get; private set; }
        public Color Muted { get; private set; }
        public Color Border { get; private set; }
        public Color Warn { get; private set; }
        public Color Good { get; private set; }

        public static Theme Detect()
        {
            bool dark = false;
            try
            {
                var v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                dark = v is int i && i == 0;
            }
            catch { /* older Windows: light */ }

            return dark
                ? new Theme
                {
                    Dark = true,
                    Back = Color.FromArgb(32, 32, 32),
                    Surface = Color.FromArgb(45, 45, 45),
                    Fore = Color.FromArgb(240, 240, 240),
                    Muted = Color.FromArgb(160, 160, 160),
                    Border = Color.FromArgb(80, 80, 80),
                    Warn = Color.FromArgb(252, 185, 0),
                    Good = Color.FromArgb(108, 203, 95),
                }
                : new Theme
                {
                    Back = SystemColors.Control,
                    Surface = SystemColors.Window,
                    Fore = SystemColors.ControlText,
                    Muted = SystemColors.GrayText,
                    Border = SystemColors.ControlDark,
                    Warn = Color.FromArgb(157, 93, 0),
                    Good = Color.FromArgb(16, 124, 16),
                };
        }

        /// <summary>Colors the form. Labels, checkboxes and panels inherit the form's colors on their own.</summary>
        public void Apply(Form form)
        {
            if (!Dark) return;
            form.BackColor = Back;
            form.ForeColor = Fore;
            ApplyTo(form.Controls);
        }

        private void ApplyTo(Control.ControlCollection controls)
        {
            foreach (Control c in controls)
            {
                switch (c)
                {
                    case Button b:
                        b.FlatStyle = FlatStyle.Flat;
                        b.FlatAppearance.BorderColor = Border;
                        b.BackColor = Surface;
                        b.ForeColor = Fore;
                        break;
                    case ComboBox cb:
                        cb.FlatStyle = FlatStyle.Flat;
                        cb.BackColor = Surface;
                        cb.ForeColor = Fore;
                        break;
                    case TextBoxBase _:
                    case NumericUpDown _:
                    case ListView _:
                        c.BackColor = Surface;
                        c.ForeColor = Fore;
                        break;
                }
                if (c.HasChildren) ApplyTo(c.Controls);
            }
        }

        public void ApplyTitleBar(IWin32Window window)
        {
            if (!Dark) return;
            int on = 1;
            // 20 on Windows 10 20H1+ and 11; 19 on earlier Windows 10 builds.
            if (User32.DwmSetWindowAttribute(window.Handle, User32.DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, sizeof(int)) != 0)
                User32.DwmSetWindowAttribute(window.Handle, 19, ref on, sizeof(int));
        }

        public void ApplyScrollbars(Control control)
        {
            if (Dark) SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(System.IntPtr hwnd, string appName, string idList);
    }
}

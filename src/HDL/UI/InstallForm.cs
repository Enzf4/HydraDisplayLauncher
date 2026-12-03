using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using HDL.Core;
using HDL.UI.Controls;

namespace HDL.UI
{
    /// <summary>
    /// Shown when HDL runs from anywhere but its install folder (e.g. Downloads). It only installs:
    /// the settings window opens from the installed copy, so the autostart never points to a file
    /// that may be moved or deleted.
    /// </summary>
    internal sealed class InstallForm : Form
    {
        private readonly Theme _theme = Theme.Current;
        private readonly bool _update = File.Exists(AppPaths.InstalledExe);
        private FluentButton _install;

        public InstallForm()
        {
            BuildLayout();
            _theme.Apply(this);
        }

        private void BuildLayout()
        {
            SuspendLayout();
            var t = _theme;
            // Sizes are scaled by hand (Theme.S) and fonts are in points, so WinForms must not scale again.
            AutoScaleMode = AutoScaleMode.None;
            Font = t.Fonts.Body;
            Text = Strings.AppTitle + " " + Program.Version;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { /* default icon */ }
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            var root = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Padding = t.S(24, 22, 24, 18), BackColor = Color.Transparent };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var picture = new PictureBox { Size = new Size(t.S(48), t.S(48)), SizeMode = PictureBoxSizeMode.Zoom, Margin = t.S(0, 2, 18, 0), BackColor = Color.Transparent };
            try { picture.Image = new Icon(Icon, t.S(48), t.S(48)).ToBitmap(); } catch { /* no image */ }
            root.Controls.Add(picture, 0, 0);
            root.SetRowSpan(picture, 3);

            var title = new Label { Text = Strings.AppTitle, AutoSize = true, Margin = t.S(0, 0, 0, 8), Font = t.Fonts.Hero, ForeColor = t.Fore };
            root.Controls.Add(title, 1, 0);

            root.Controls.Add(Lbl(Strings.InstallIntro, t.Fore, t.Fonts.Body), 1, 1);
            var where = Lbl(string.Format(_update ? Strings.InstallUpdateNote : Strings.InstallNote, AppPaths.InstallDir), t.Muted, t.Fonts.Small);
            root.Controls.Add(where, 1, 2);

            var buttons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                Dock = DockStyle.Fill,
                WrapContents = false,
                Margin = t.S(0, 18, 0, 0),
                BackColor = Color.Transparent,
            };
            var cancel = new FluentButton(Strings.Cancel, ButtonKind.Standard, (s, e) => Close()) { Margin = new Padding(t.S(8), 0, 0, 0) };
            _install = new FluentButton(_update ? Strings.Update : Strings.Install, ButtonKind.Accent, (s, e) => DoInstall()) { Margin = new Padding(t.S(8), 0, 0, 0) };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(_install);
            root.Controls.Add(buttons, 0, 3);
            root.SetColumnSpan(buttons, 2);

            Controls.Add(root);
            AcceptButton = _install;
            CancelButton = cancel;
            ResumeLayout(false);
            PerformLayout();
        }

        private Label Lbl(string text, Color color, Font font)
            => new Label { Text = text, AutoSize = true, MaximumSize = new Size(_theme.S(400), 0), Margin = _theme.S(0, 0, 0, 10), ForeColor = color, Font = font };

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _theme.ApplyTitleBar(this);
        }

        private void DoInstall()
        {
            _install.Enabled = false;
            UseWaitCursor = true;
            try
            {
                var exe = Installer.Install();
                // The installed copy opens the settings window; this one (in Downloads) is no longer needed.
                Process.Start(exe)?.Dispose();
                Close();
            }
            catch (IOException ex)
            {
                Log.Error("install: " + ex);
                MessageBox.Show(this, Strings.InstallInUse + "\n\n" + ex.Message, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                Log.Error("install: " + ex);
                MessageBox.Show(this, Strings.ErrorPrefix + "\n\n" + ex.Message, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                UseWaitCursor = false;
                if (!IsDisposed) _install.Enabled = true;
            }
        }
    }
}

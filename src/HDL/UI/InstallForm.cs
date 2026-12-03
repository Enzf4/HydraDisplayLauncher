using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using HDL.Core;

namespace HDL.UI
{
    /// <summary>
    /// Shown when HDL runs from anywhere but its install folder (e.g. Downloads). It only installs:
    /// the settings window opens from the installed copy, so the autostart never points to a file
    /// that may be moved or deleted.
    /// </summary>
    internal sealed class InstallForm : Form
    {
        private readonly Theme _theme = Theme.Detect();
        private readonly bool _update = File.Exists(AppPaths.InstalledExe);
        private Button _install;

        public InstallForm()
        {
            BuildLayout();
            _theme.Apply(this);
        }

        private void BuildLayout()
        {
            SuspendLayout();
            Font = SystemFonts.MessageBoxFont;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = Strings.AppTitle + " " + Program.Version;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { /* default icon */ }
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            var root = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Padding = new Padding(20, 18, 20, 14) };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var picture = new PictureBox { Size = new Size(48, 48), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 2, 16, 0) };
            try { picture.Image = new Icon(Icon, 48, 48).ToBitmap(); } catch { /* no image */ }
            root.Controls.Add(picture, 0, 0);
            root.SetRowSpan(picture, 3);

            var title = new Label { Text = Strings.AppTitle, AutoSize = true, Margin = new Padding(0, 0, 0, 6) };
            title.Font = new Font(Font.FontFamily, Font.Size * 1.5f, FontStyle.Bold);
            root.Controls.Add(title, 1, 0);

            root.Controls.Add(Lbl(Strings.InstallIntro), 1, 1);
            var where = Lbl(string.Format(_update ? Strings.InstallUpdateNote : Strings.InstallNote, AppPaths.InstallDir));
            where.ForeColor = _theme.Muted;
            root.Controls.Add(where, 1, 2);

            var buttons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                Dock = DockStyle.Fill,
                WrapContents = false,
                Margin = new Padding(0, 16, 0, 0),
            };
            var cancel = Btn(Strings.Cancel, (s, e) => Close());
            _install = Btn(_update ? Strings.Update : Strings.Install, (s, e) => DoInstall());
            _install.Font = new Font(Font, FontStyle.Bold);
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

        private static Label Lbl(string text)
            => new Label { Text = text, AutoSize = true, MaximumSize = new Size(380, 0), Margin = new Padding(0, 0, 0, 8) };

        private static Button Btn(string text, EventHandler click)
        {
            var b = new Button { Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(12, 3, 12, 3), Margin = new Padding(8, 0, 0, 0) };
            b.Click += click;
            return b;
        }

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

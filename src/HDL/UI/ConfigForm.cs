using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using HDL.Core;
using HDL.Native;

namespace HDL.UI
{
    /// <summary>The single settings window. Built in code (no designer file) to keep it easy to read.</summary>
    internal sealed class ConfigForm : Form
    {
        private readonly ConfigStore _store = new ConfigStore(AppPaths.ConfigFile);
        private readonly StartupRegistrar _registrar = new StartupRegistrar(new WindowsRegistry());
        private readonly IDisplaySource _detector = new DisplayDetector();
        private readonly Theme _theme = Theme.Detect();
        private readonly ToolTip _tips = new ToolTip { AutoPopDelay = 15000 };
        private readonly System.Windows.Forms.Timer _displayChangeTimer = new System.Windows.Forms.Timer { Interval = 600 };

        private AppConfig _config;
        private IList<DisplayInfo> _active = new List<DisplayInfo>();
        private bool _loading;
        private bool _dirty;

        private ListView _list;
        private Button _forget, _disableHydra, _test, _install, _save;
        private RadioButton _rulePrimary, _ruleAny, _ruleOnly;
        private ComboBox _desktopMode;
        private NumericUpDown _wait;
        private TextBox _hydraPath;
        private Label _identicalHint, _conflictLabel, _startupHint, _preview, _status;
        private FlowLayoutPanel _conflictPanel;
        private CheckBox _startup;
        private Font _regularFont, _boldFont;

        public ConfigForm()
        {
            var status = _store.Load(out _config);
            Log.Init(AppPaths.LogFile, Log.ParseLevel(_config.LogLevel));

            BuildLayout();
            _theme.Apply(this);
            LoadIntoControls(firstRun: status != LoadStatus.Ok);

            _displayChangeTimer.Tick += (s, e) =>
            {
                _displayChangeTimer.Stop();
                RefreshDisplays();
            };
            Activated += (s, e) => UpdateHydraAutostartWarning();
        }

        // ───────────────────────────── layout ─────────────────────────────

        private void BuildLayout()
        {
            SuspendLayout();
            Font = SystemFonts.MessageBoxFont;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = Strings.AppTitle + " " + Program.Version;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { /* default icon */ }
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(620, 660);
            MinimumSize = new Size(560, 600);

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(14, 10, 14, 10) };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            // Displays
            var header = Row(2);
            header.Controls.Add(Lbl(Strings.DisplaysHeader, bold: true), 0, 0);
            header.Controls.Add(Btn(Strings.Refresh, (s, e) => RefreshDisplays()), 1, 0);
            Add(root, header);

            _list = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                CheckBoxes = true,
                FullRowSelect = true,
                MultiSelect = false,
                HideSelection = false,
                ShowItemToolTips = true,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                Margin = new Padding(0, 4, 0, 4),
            };
            _list.Columns.Add(Strings.ColDisplay, 210);
            _list.Columns.Add(Strings.ColConnector, 90);
            _list.Columns.Add(Strings.ColResolution, 130);
            _list.Columns.Add(Strings.ColStatus, 120);
            _list.ItemChecked += OnItemChecked;
            _list.SelectedIndexChanged += (s, e) => _forget.Enabled = SelectedDisconnected() != null;
            if (_theme.Dark) EnableDarkHeader(_list);
            Add(root, _list, SizeType.Percent, 100);

            var hintRow = Row(2);
            hintRow.Controls.Add(Lbl(Strings.DisplaysHint, muted: true, wrap: 470), 0, 0);
            _forget = Btn(Strings.Forget, (s, e) => ForgetSelected());
            _forget.Enabled = false;
            hintRow.Controls.Add(_forget, 1, 0);
            Add(root, hintRow);

            _identicalHint = Lbl("ⓘ " + Strings.IdenticalDisplays, muted: true, wrap: 580);
            _identicalHint.Visible = false;
            Add(root, _identicalHint);

            // Rule
            var rule = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 0) };
            rule.Controls.Add(Lbl(Strings.RuleGroup, bold: true));
            _rulePrimary = Radio(Strings.RulePrimary, Strings.RulePrimaryTip);
            _ruleAny = Radio(Strings.RuleAny, Strings.RuleAnyTip);
            _ruleOnly = Radio(Strings.RuleOnly, Strings.RuleOnlyTip);
            rule.Controls.AddRange(new Control[] { _rulePrimary, _ruleAny, _ruleOnly });
            Add(root, rule);

            // Options
            var options = Row(3);
            options.Margin = new Padding(0, 6, 0, 0);
            _desktopMode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
            _desktopMode.Items.AddRange(new object[] { Strings.DesktopTray, Strings.DesktopTaskbar, Strings.DesktopNone });
            _desktopMode.SelectedIndexChanged += (s, e) => OnChanged();
            _wait = new NumericUpDown { Minimum = 0, Maximum = 60, Width = 60, TextAlign = HorizontalAlignment.Right };
            _wait.ValueChanged += (s, e) => OnChanged();
            options.Controls.Add(Lbl(Strings.DesktopModeLabel), 0, 0);
            options.Controls.Add(_desktopMode, 1, 0);
            options.Controls.Add(Lbl(Strings.WaitLabel), 0, 1);
            options.Controls.Add(_wait, 1, 1);
            options.Controls.Add(Lbl(Strings.Seconds), 2, 1);
            Add(root, options);

            // Hydra path
            var hydra = Row(3, fillColumn: 1);
            hydra.Margin = new Padding(0, 6, 0, 0);
            _hydraPath = new TextBox { ReadOnly = true, Dock = DockStyle.Fill, TabStop = false };
            hydra.Controls.Add(Lbl(Strings.HydraLabel), 0, 0);
            hydra.Controls.Add(_hydraPath, 1, 0);
            hydra.Controls.Add(Btn(Strings.Browse, (s, e) => BrowseHydra()), 2, 0);
            Add(root, hydra);

            // Hydra autostart conflict
            _conflictPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 0) };
            _conflictLabel = Lbl(Strings.HydraAutostartWarning, wrap: 580);
            _conflictLabel.ForeColor = _theme.Warn;
            _disableHydra = Btn(Strings.DisableHydraAutostart, (s, e) => DisableHydraAutostart());
            _conflictPanel.Controls.Add(_conflictLabel);
            _conflictPanel.Controls.Add(_disableHydra);
            Add(root, _conflictPanel);

            Add(root, Lbl(Strings.HydraTip, muted: true, wrap: 580));

            // Start with Windows
            var startup = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 0) };
            _startup = new CheckBox { Text = Strings.StartWithWindows, AutoSize = true };
            _startup.CheckedChanged += (s, e) => OnChanged();
            _startupHint = Lbl("", muted: true, wrap: 580);
            startup.Controls.Add(_startup);
            startup.Controls.Add(_startupHint);
            Add(root, startup);

            // Live preview
            var preview = Row(2);
            preview.Margin = new Padding(0, 10, 0, 0);
            _preview = Lbl("", bold: true, wrap: 450);
            _test = Btn(Strings.TestNow, (s, e) => TestNow());
            preview.Controls.Add(_preview, 0, 0);
            preview.Controls.Add(_test, 1, 0);
            Add(root, preview);

            // Bottom bar
            var bottom = Row(5, fillColumn: 1);
            bottom.Margin = new Padding(0, 12, 0, 0);
            _status = Lbl("", muted: true);
            _install = Btn(Strings.Install, (s, e) => DoInstall());
            _save = Btn(Strings.Save, (s, e) => Save());
            bottom.Controls.Add(Btn(Strings.OpenLog, (s, e) => OpenLog()), 0, 0);
            bottom.Controls.Add(_status, 1, 0);
            bottom.Controls.Add(_install, 2, 0);
            bottom.Controls.Add(Btn(Strings.Uninstall, (s, e) => DoUninstall()), 3, 0);
            bottom.Controls.Add(_save, 4, 0);
            Add(root, bottom);

            Controls.Add(root);
            AcceptButton = _save;
            ResumeLayout(false);
            PerformLayout();
        }

        private static TableLayoutPanel Row(int columns, int fillColumn = 0)
        {
            var t = new TableLayoutPanel { ColumnCount = columns, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0) };
            for (int i = 0; i < columns; i++)
                t.ColumnStyles.Add(i == fillColumn ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.AutoSize));
            return t;
        }

        private static void Add(TableLayoutPanel root, Control c, SizeType size = SizeType.AutoSize, float height = 0)
        {
            root.RowStyles.Add(new RowStyle(size, height));
            root.Controls.Add(c, 0, root.RowCount++);
        }

        private Label Lbl(string text, bool bold = false, bool muted = false, int wrap = 0)
        {
            var l = new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 4, 8, 4) };
            if (bold) l.Font = new Font(Font, FontStyle.Bold);
            if (muted) l.ForeColor = _theme.Muted;
            if (wrap > 0) l.MaximumSize = new Size(wrap, 0);
            return l;
        }

        private static Button Btn(string text, EventHandler click)
        {
            var b = new Button { Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(8, 2, 8, 2), Anchor = AnchorStyles.Right };
            b.Click += click;
            return b;
        }

        private RadioButton Radio(string text, string tip)
        {
            var r = new RadioButton { Text = text, AutoSize = true, Margin = new Padding(12, 2, 0, 2) };
            r.CheckedChanged += (s, e) => { if (r.Checked) OnChanged(); };
            _tips.SetToolTip(r, tip);
            return r;
        }

        /// <summary>The native list header cannot be recolored, so in dark mode the list is drawn here.</summary>
        private void EnableDarkHeader(ListView list)
        {
            list.OwnerDraw = true;
            list.DrawColumnHeader += (s, e) =>
            {
                using (var back = new SolidBrush(_theme.Back))
                using (var border = new Pen(_theme.Border))
                {
                    e.Graphics.FillRectangle(back, e.Bounds);
                    e.Graphics.DrawLine(border, e.Bounds.Right - 1, e.Bounds.Top + 4, e.Bounds.Right - 1, e.Bounds.Bottom - 4);
                    e.Graphics.DrawLine(border, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                }
                var r = e.Bounds;
                r.Inflate(-6, 0);
                TextRenderer.DrawText(e.Graphics, e.Header.Text, list.Font, r, _theme.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            };
            list.DrawItem += (s, e) => { /* drawn per sub-item below */ };
            list.DrawSubItem += (s, e) =>
            {
                var bounds = e.Bounds;
                if (e.ColumnIndex == 0) bounds.Width = list.Columns[0].Width; // sub-item 0 reports the whole row
                bool selected = e.Item.Selected;
                using (var back = new SolidBrush(selected ? SystemColors.Highlight : _theme.Surface))
                    e.Graphics.FillRectangle(back, bounds);

                if (e.ColumnIndex == 0)
                {
                    var state = e.Item.Checked ? CheckBoxState.CheckedNormal : CheckBoxState.UncheckedNormal;
                    var glyph = CheckBoxRenderer.GetGlyphSize(e.Graphics, state);
                    CheckBoxRenderer.DrawCheckBox(e.Graphics, new Point(bounds.Left + 4, bounds.Top + (bounds.Height - glyph.Height) / 2), state);
                    bounds = new Rectangle(bounds.Left + glyph.Width + 8, bounds.Top, bounds.Width - glyph.Width - 8, bounds.Height);
                }
                else
                {
                    bounds.Inflate(-6, 0);
                }
                var color = selected ? SystemColors.HighlightText : e.Item.ForeColor;
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, list.Font, bounds, color, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _theme.ApplyTitleBar(this);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _theme.ApplyScrollbars(_list);
            // Column widths are in pixels and are not scaled with the form.
            float scale = DeviceDpi / 96f;
            foreach (ColumnHeader c in _list.Columns) c.Width = (int)(c.Width * scale);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == User32.WM_DISPLAYCHANGE)
            {
                // Several messages arrive while the topology settles: refresh once it is quiet.
                _displayChangeTimer.Stop();
                _displayChangeTimer.Start();
            }
        }

        // ───────────────────────────── state ─────────────────────────────

        private void LoadIntoControls(bool firstRun)
        {
            _loading = true;
            _rulePrimary.Checked = _config.Rule == Rule.PrimaryIsBigPicture;
            _ruleAny.Checked = _config.Rule == Rule.AnyBigPictureActive;
            _ruleOnly.Checked = _config.Rule == Rule.OnlyBigPictureActive;
            _desktopMode.SelectedIndex = (int)_config.DesktopMode;
            _wait.Value = Math.Min(60, (int)Math.Round(_config.Timing.DetectTimeoutMs / 1000.0));

            var located = new HydraLocator(new WindowsRegistry()).Locate(_config.HydraPath);
            if (located != null) _config.HydraPath = located;
            ShowHydraPath();

            var entry = _registrar.GetHdlEntry();
            _startup.Checked = entry != null || firstRun;
            _install.Visible = !AppPaths.IsRunningInstalled;
            _loading = false;

            RefreshDisplays();
            UpdateHydraAutostartWarning();
            UpdateStartupHint();
            SetDirty(firstRun);
        }

        /// <summary>Copies the controls into the working config.</summary>
        private void ReadControls()
        {
            _config.Rule = _ruleAny.Checked ? Rule.AnyBigPictureActive : _ruleOnly.Checked ? Rule.OnlyBigPictureActive : Rule.PrimaryIsBigPicture;
            _config.DesktopMode = (DesktopMode)Math.Max(0, _desktopMode.SelectedIndex);
            _config.Timing.DetectTimeoutMs = (int)_wait.Value * 1000;
        }

        private void OnChanged()
        {
            if (_loading) return;
            ReadControls();
            SetDirty(true);
            UpdatePreview();
        }

        private void SetDirty(bool dirty)
        {
            _dirty = dirty;
            _regularFont = _regularFont ?? _save.Font;
            _boldFont = _boldFont ?? new Font(_regularFont, FontStyle.Bold);
            _save.Font = dirty ? _boldFont : _regularFont;
            if (dirty) _status.Text = "";
        }

        private void RefreshDisplays()
        {
            try { _active = _detector.GetActive(); }
            catch (Exception ex)
            {
                Log.Warn("display query failed: " + ex.Message);
                _active = new List<DisplayInfo>();
            }

            // Remember every display ever seen, so it can be checked while it is disconnected.
            var now = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");
            foreach (var d in _active)
            {
                bool twin = _active.Count(x => x.HardwareId == d.HardwareId) > 1;
                var saved = RuleEngine.FindSaved(_config.Displays, d);
                if (saved == null || (twin && !string.Equals(saved.DevicePath, d.DevicePath, StringComparison.OrdinalIgnoreCase)))
                {
                    _config.Displays.Add(SavedDisplay.From(d));
                    continue;
                }
                saved.FriendlyName = d.FriendlyName;
                saved.Connector = d.Connector;
                saved.LastSeen = now;
                if (string.IsNullOrEmpty(saved.DevicePath)) saved.DevicePath = d.DevicePath;
            }

            _identicalHint.Visible = _active.GroupBy(d => d.HardwareId).Any(g => g.Count() > 1);
            PopulateList();
        }

        private void PopulateList()
        {
            _loading = true;
            _list.BeginUpdate();
            _list.Items.Clear();

            var shown = new HashSet<SavedDisplay>();
            foreach (var d in _active.OrderByDescending(x => x.IsPrimary))
            {
                var saved = RuleEngine.FindSaved(_config.Displays, d);
                if (saved == null || !shown.Add(saved)) continue;
                AddItem(saved, d.FriendlyName, Strings.Connector(d.Connector), d.Resolution, d.IsPrimary ? Strings.StatusPrimary : "", connected: true);
            }
            foreach (var saved in _config.Displays.Where(s => !shown.Contains(s)))
                AddItem(saved, saved.FriendlyName ?? saved.HardwareId, Strings.Connector(saved.Connector), "", Strings.StatusDisconnected, connected: false);

            _list.EndUpdate();
            _loading = false;
            _forget.Enabled = SelectedDisconnected() != null;
            UpdatePreview();
        }

        private void AddItem(SavedDisplay saved, string name, string connector, string resolution, string status, bool connected)
        {
            var item = new ListViewItem(new[] { name, connector, resolution, status })
            {
                Tag = saved,
                Checked = saved.BigPicture,
                ToolTipText = saved.HardwareId,
                UseItemStyleForSubItems = true,
            };
            if (!connected) item.ForeColor = _theme.Muted;
            _list.Items.Add(item);
        }

        private void OnItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (_loading || !(e.Item.Tag is SavedDisplay saved)) return;
            saved.BigPicture = e.Item.Checked;
            SetDirty(true);
            UpdatePreview();
        }

        private SavedDisplay SelectedDisconnected()
        {
            if (_list.SelectedItems.Count == 0) return null;
            var item = _list.SelectedItems[0];
            return item.SubItems[3].Text == Strings.StatusDisconnected ? item.Tag as SavedDisplay : null;
        }

        private void ForgetSelected()
        {
            var saved = SelectedDisconnected();
            if (saved == null) return;
            _config.Displays.Remove(saved);
            SetDirty(true);
            PopulateList();
        }

        private void UpdatePreview()
        {
            var d = RuleEngine.Decide(_active, _config);
            bool bp = d.Mode == Mode.BigPicture;
            _preview.Text = $"{Strings.PreviewPrefix} {(bp ? Strings.ModeBigPicture : Strings.ModeDesktop)} — {d.Reason}";
            _preview.ForeColor = bp ? _theme.Good : _theme.Fore;
        }

        private void ShowHydraPath()
            => _hydraPath.Text = string.IsNullOrEmpty(_config.HydraPath) || !File.Exists(_config.HydraPath) ? Strings.HydraNotFound : _config.HydraPath;

        private void UpdateHydraAutostartWarning()
        {
            RunEntry entry = null;
            try { entry = _registrar.FindHydraAutostart(); }
            catch (Exception ex) { Log.Warn("reading Run key: " + ex.Message); }
            _conflictPanel.Visible = entry != null && entry.Enabled;
        }

        private void UpdateStartupHint()
        {
            var entry = _registrar.GetHdlEntry();
            if (!AppPaths.IsRunningInstalled && !File.Exists(AppPaths.InstalledExe))
                _startupHint.Text = Strings.NotInstalled;
            else if (entry != null && !entry.Enabled)
                _startupHint.Text = Strings.DisabledInTaskManager;
            else
                _startupHint.Text = "";
            _startupHint.Visible = _startupHint.Text.Length > 0;
        }

        /// <summary>The installed copy wins, so running a second copy from Downloads never steals the autostart.</summary>
        private static string StartupTarget => File.Exists(AppPaths.InstalledExe) ? AppPaths.InstalledExe : AppPaths.CurrentExe;

        // ───────────────────────────── actions ─────────────────────────────

        private bool Save()
        {
            try
            {
                ReadControls();
                _store.Save(_config);
                if (_startup.Checked) _registrar.RegisterHdl(StartupTarget);
                else _registrar.UnregisterHdl();
                Log.Info($"settings saved (startup={_startup.Checked}, marked={string.Join(", ", _config.Displays.Where(d => d.BigPicture).Select(d => d.HardwareId))})");

                SetDirty(false);
                _status.Text = Strings.Saved;
                UpdateStartupHint();
                return true;
            }
            catch (Exception ex)
            {
                ShowError(ex);
                return false;
            }
        }

        private void BrowseHydra()
        {
            using (var dlg = new OpenFileDialog { Filter = Strings.ExeFilter, Title = Strings.HydraLabel })
            {
                if (!string.IsNullOrEmpty(_config.HydraPath) && File.Exists(_config.HydraPath))
                    dlg.InitialDirectory = Path.GetDirectoryName(_config.HydraPath);
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                _config.HydraPath = dlg.FileName;
                ShowHydraPath();
                SetDirty(true);
            }
        }

        private void DisableHydraAutostart()
        {
            try
            {
                // Persist the backup right away, without saving other unsaved edits.
                _store.Load(out var onDisk);
                if (_registrar.DisableHydraAutostart(onDisk))
                {
                    _store.Save(onDisk);
                    _config.Backup.HydraRunName = onDisk.Backup.HydraRunName;
                    _config.Backup.HydraRunValue = onDisk.Backup.HydraRunValue;
                    Log.Info($"disabled Hydra autostart (backup: {onDisk.Backup.HydraRunName} = {onDisk.Backup.HydraRunValue})");
                }
                UpdateHydraAutostartWarning();
                MessageBox.Show(this, Strings.HydraAutostartDisabled, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void TestNow()
        {
            ReadControls();
            if (string.IsNullOrEmpty(_config.HydraPath) || !File.Exists(_config.HydraPath))
            {
                MessageBox.Show(this, Strings.ChooseHydraFirst, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var decision = RuleEngine.Decide(_active, _config);
            var config = _config.Clone();
            Log.Info($"test: decision={decision.Mode} reason=\"{decision.Reason}\"");
            _test.Enabled = false;
            _test.Text = Strings.Testing;

            ThreadPool.QueueUserWorkItem(_ =>
            {
                int code;
                try { code = HydraLauncher.Execute(config.HydraPath, decision.Mode, config); }
                catch (Exception ex) { Log.Error("test failed: " + ex); code = -1; }
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke((Action)(() =>
                {
                    _test.Enabled = true;
                    _test.Text = Strings.TestNow;
                    _status.Text = code == 0 ? "✓ " + (decision.Mode == Mode.BigPicture ? Strings.ModeBigPicture : Strings.ModeDesktop) : "exit " + code;
                }));
            });
        }

        private void OpenLog()
        {
            if (!File.Exists(AppPaths.LogFile))
            {
                MessageBox.Show(this, Strings.NoLogYet, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Process.Start(new ProcessStartInfo(AppPaths.LogFile) { UseShellExecute = true })?.Dispose();
        }

        private void DoInstall()
        {
            try
            {
                var exe = Installer.Install();
                _startup.Checked = true;
                if (!Save()) return;
                MessageBox.Show(this, string.Format(Strings.Installed, exe), Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                if (!AppPaths.IsRunningInstalled)
                {
                    Process.Start(exe)?.Dispose();
                    Close();
                }
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void DoUninstall()
        {
            if (MessageBox.Show(this, Strings.ConfirmUninstall, Strings.AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            bool restore = !string.IsNullOrEmpty(_config.Backup.HydraRunValue)
                && MessageBox.Show(this, Strings.AskRestoreHydra, Strings.AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
            try
            {
                Installer.Uninstall(_config, restore);
                _dirty = false;
                MessageBox.Show(this, Strings.Uninstalled, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_dirty)
            {
                var answer = MessageBox.Show(this, Strings.AskSave, Strings.AppTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (answer == DialogResult.Cancel || (answer == DialogResult.Yes && !Save()))
                    e.Cancel = true;
            }
            base.OnFormClosing(e);
        }

        private void ShowError(Exception ex)
        {
            Log.Error(ex.ToString());
            MessageBox.Show(this, Strings.ErrorPrefix + "\n\n" + ex.Message, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

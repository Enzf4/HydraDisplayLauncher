using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using HDL.Core;
using HDL.Native;
using HDL.UI.Controls;

namespace HDL.UI
{
    /// <summary>
    /// The settings window, opened from the installed copy only (see <see cref="InstallForm"/>).
    /// Built in code (no designer file) to keep it easy to read.
    /// </summary>
    internal sealed class ConfigForm : Form
    {
        private readonly ConfigStore _store = new ConfigStore(AppPaths.ConfigFile);
        private readonly StartupRegistrar _registrar = new StartupRegistrar(new WindowsRegistry());
        private readonly IDisplaySource _detector = new DisplayDetector();
        private readonly Theme _theme = Theme.Current;
        private readonly ToolTip _tips = new ToolTip { AutoPopDelay = 15000 };
        private readonly System.Windows.Forms.Timer _displayChangeTimer = new System.Windows.Forms.Timer { Interval = 600 };

        private AppConfig _config;
        private IList<DisplayInfo> _active = new List<DisplayInfo>();
        private bool _loading;
        private bool _dirty;

        private Panel _scroll;
        private VStack _stack;
        private InfoBar _conflict;
        private StatusCard _statusCard;
        private Card _displays;
        private Note _identicalHint;
        private OptionRow _rulePrimary, _ruleAny, _ruleOnly;
        private ChoicePicker _desktopMode;
        private NumberStepper _wait;
        private ToggleSwitch _startup, _checkUpdates;
        private SettingRow _startupRow, _hydraRow;
        private InfoBar _updateBar;
        private FluentButton _updateButton;
        private FluentButton _test, _save;
        private Label _status;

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
            Shown += (s, e) => CheckForUpdates();
        }

        // ───────────────────────────── layout ─────────────────────────────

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
            MaximizeBox = false;
            var work = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(t.S(660), work.Width - t.S(40)), Math.Min(t.S(900), work.Height - t.S(60)));
            MinimumSize = new Size(t.S(540), t.S(420));

            // Footer: secondary actions left, save state and Save right.
            var footer = new FooterPanel { Dock = DockStyle.Bottom, Height = t.S(57), Padding = t.S(14, 12, 20, 12) };
            var footerRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, BackColor = Color.Transparent, Margin = Padding.Empty };
            footerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var openLog = new FluentButton(Strings.OpenLog, ButtonKind.Link, (s, e) => OpenLog());
            var uninstall = new FluentButton(Strings.Uninstall, ButtonKind.DangerLink, (s, e) => DoUninstall()) { Margin = new Padding(t.S(8), 0, 0, 0) };
            _status = new Label { AutoSize = true, Anchor = AnchorStyles.Right, ForeColor = t.Muted, Font = t.Fonts.Small, Margin = new Padding(0, 0, t.S(12), 0), BackColor = Color.Transparent };
            _save = new FluentButton(Strings.Save, ButtonKind.Accent, (s, e) => Save());
            footerRow.Controls.Add(openLog, 0, 0);
            footerRow.Controls.Add(uninstall, 1, 0);
            footerRow.Controls.Add(_status, 3, 0);
            footerRow.Controls.Add(_save, 4, 0);
            footer.Controls.Add(footerRow);

            _scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = t.Back };
            _stack = new VStack { Dock = DockStyle.Top, Padding = t.S(20, 16, 20, 16) };

            // Hydra autostart conflict
            _conflict = new InfoBar(InfoBarKind.Warning, Strings.HydraAutostartTitle, Strings.HydraAutostartText,
                new FluentButton(Strings.DisableHydraAutostart, ButtonKind.Standard, (s, e) => DisableHydraAutostart()))
            { Margin = t.S(0, 0, 0, 12), Visible = false };

            // What would happen now
            _test = new FluentButton(Strings.TestNow, ButtonKind.Standard, (s, e) => TestNow());
            _statusCard = new StatusCard(_test) { Margin = t.S(0, 0, 0, 6) };

            // Displays
            var displaysHeader = new SectionHeader(Strings.DisplaysHeader, Strings.DisplaysHint) { Margin = t.S(0, 14, 0, 8) };
            _displays = new Card();
            _identicalHint = new Note("ⓘ " + Strings.IdenticalDisplays) { Margin = t.S(0, 8, 0, 0), Visible = false };

            // Rule
            var ruleHeader = new SectionHeader(Strings.RuleGroup) { Margin = t.S(0, 20, 0, 8) };
            var rules = new Card();
            _rulePrimary = Option(Strings.RulePrimary, Strings.RulePrimaryTip);
            _ruleAny = Option(Strings.RuleAny, Strings.RuleAnyTip);
            _ruleOnly = Option(Strings.RuleOnly, Strings.RuleOnlyTip);
            rules.Controls.AddRange(new Control[] { _rulePrimary, _ruleAny, _ruleOnly });

            // Behavior
            var behaviorHeader = new SectionHeader(Strings.BehaviorHeader) { Margin = t.S(0, 20, 0, 8) };
            var behavior = new Card();
            _desktopMode = new ChoicePicker(t.S(230));
            _desktopMode.SetItems(Strings.DesktopTray, Strings.DesktopTaskbar, Strings.DesktopNone);
            _desktopMode.SelectedIndexChanged += (s, e) => OnChanged();
            _wait = new NumberStepper { Minimum = 0, Maximum = 60, Unit = Strings.Seconds, AccessibleName = Strings.WaitLabel };
            _wait.ValueChanged += (s, e) => OnChanged();
            _startup = new ToggleSwitch { AccessibleName = Strings.StartWithWindows };
            _startup.CheckedChanged += (s, e) => OnChanged();
            _desktopMode.AccessibleName = Strings.DesktopModeLabel;
            _startupRow = new SettingRow(Strings.StartWithWindows, Strings.StartupHint, _startup);
            _checkUpdates = new ToggleSwitch { AccessibleName = Strings.CheckUpdatesLabel };
            _checkUpdates.CheckedChanged += (s, e) => OnChanged();
            _hydraRow = new SettingRow(Strings.HydraLabel, "", new FluentButton(Strings.Browse, ButtonKind.Standard, (s, e) => BrowseHydra())) { PathEllipsis = true };
            behavior.Controls.AddRange(new Control[]
            {
                new SettingRow(Strings.DesktopModeLabel, Strings.DesktopModeHint, _desktopMode),
                new SettingRow(Strings.WaitLabel, Strings.WaitHint, _wait),
                _startupRow,
                new SettingRow(Strings.CheckUpdatesLabel, Strings.CheckUpdatesHint, _checkUpdates),
                _hydraRow,
            });
            var hydraTip = new Note(Strings.HydraTip) { Margin = t.S(0, 8, 0, 0) };

            _stack.Controls.AddRange(new Control[]
            {
                _conflict, _statusCard,
                displaysHeader, _displays, _identicalHint,
                ruleHeader, rules,
                behaviorHeader, behavior, hydraTip,
            });
            _scroll.Controls.Add(_stack);

            Controls.Add(_scroll);
            Controls.Add(footer);
            AcceptButton = _save;
            ResumeLayout(false);
            PerformLayout();
        }

        private OptionRow Option(string title, string description)
        {
            var r = new OptionRow(title, description);
            r.CheckedChanged += (s, e) => { if (r.Checked) OnChanged(); };
            return r;
        }

        /// <summary>Bottom bar: a slightly different surface with a line on top.</summary>
        private sealed class FooterPanel : Panel
        {
            public FooterPanel()
            {
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                BackColor = Theme.Current.Footer;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                using (var pen = new Pen(Theme.Current.FooterBorder))
                    e.Graphics.DrawLine(pen, 0, 0, Width, 0);
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _theme.ApplyTitleBar(this);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _theme.ApplyScrollbars(_scroll);
            FitHeightToContent();
            CenterToScreen();
        }

        /// <summary>Tall enough for everything, as long as it fits the screen; past that, it scrolls.</summary>
        private void FitHeightToContent(bool growOnly = false)
        {
            _stack.PerformLayout();
            int footer = ClientSize.Height - _scroll.Height;
            int wanted = _stack.HeightForWidth(_scroll.ClientSize.Width) + footer;
            var work = Screen.FromControl(this).WorkingArea;
            int max = work.Bottom - Top - (Height - ClientSize.Height) - _theme.S(20);
            if (!growOnly) max = work.Height - (Height - ClientSize.Height) - _theme.S(40);
            int height = Math.Max(MinimumSize.Height - (Height - ClientSize.Height), Math.Min(wanted, max));
            if (growOnly && height <= ClientSize.Height) return;
            ClientSize = new Size(ClientSize.Width, height);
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
            _checkUpdates.Checked = _config.CheckForUpdates;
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
            _config.Timing.DetectTimeoutMs = _wait.Value * 1000;
            _config.CheckForUpdates = _checkUpdates.Checked;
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
            if (dirty) _status.Text = Strings.Unsaved;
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
            PopulateDisplays();
        }

        private void PopulateDisplays()
        {
            _loading = true;
            _displays.SuspendLayout();
            var old = _displays.Controls.Cast<Control>().ToList();
            _displays.Controls.Clear();
            foreach (var c in old) c.Dispose();

            var shown = new HashSet<SavedDisplay>();
            foreach (var d in _active.OrderByDescending(x => x.IsPrimary))
            {
                var saved = RuleEngine.FindSaved(_config.Displays, d);
                if (saved == null || !shown.Add(saved)) continue;
                AddDisplay(saved, d.FriendlyName, Presenter.DisplayMeta(d.Connector, d.Width, d.Height, connected: true), d.IsPrimary, connected: true);
            }
            foreach (var saved in _config.Displays.Where(s => !shown.Contains(s)).ToList())
                AddDisplay(saved, saved.FriendlyName ?? saved.HardwareId, Presenter.DisplayMeta(saved.Connector, 0, 0, connected: false), primary: false, connected: false);

            if (_displays.Controls.Count == 0)
                _displays.Controls.Add(new Note(Strings.NoDisplays) { Padding = _theme.S(16, 14, 16, 14) });

            _displays.ResumeLayout();
            _displays.PerformLayout();
            _loading = false;
            UpdatePreview();
        }

        private void AddDisplay(SavedDisplay saved, string name, string meta, bool primary, bool connected)
        {
            var row = new DisplayRow(name, meta, primary ? Strings.StatusPrimary : null, dimmed: !connected, forgetText: connected ? null : Strings.Forget)
            {
                Tag = saved,
                Checked = saved.BigPicture,
            };
            row.CheckedChanged += (s, e) =>
            {
                if (_loading) return;
                saved.BigPicture = row.Checked;
                SetDirty(true);
                UpdatePreview();
            };
            row.ForgetClicked += (s, e) => Forget(saved);
            _tips.SetToolTip(row, saved.HardwareId);
            if (row.ForgetButton != null) _tips.SetToolTip(row.ForgetButton, Strings.ForgetTip);
            _displays.Controls.Add(row);
        }

        private void Forget(SavedDisplay saved)
        {
            _config.Displays.Remove(saved);
            SetDirty(true);
            // The row being removed holds the focus; hand it to the list before it goes.
            BeginInvoke((Action)(() =>
            {
                PopulateDisplays();
                var first = _displays.Controls.OfType<DisplayRow>().FirstOrDefault();
                (first ?? (Control)_save).Focus();
            }));
        }

        private void UpdatePreview()
        {
            var d = RuleEngine.Decide(_active, _config);
            var (kicker, value) = Presenter.Status(d.Mode, _config.DesktopMode);
            _statusCard.SetStatus(kicker, value, d.Reason, positive: d.Mode == Mode.BigPicture);
            _tips.SetToolTip(_statusCard, d.Reason);
        }

        private void ShowHydraPath()
        {
            bool found = !string.IsNullOrEmpty(_config.HydraPath) && File.Exists(_config.HydraPath);
            _hydraRow.Description = found ? _config.HydraPath : Strings.HydraNotFound;
            _hydraRow.PathEllipsis = found;
            _hydraRow.DescriptionColor = found ? _theme.Muted : _theme.Warn;
            _tips.SetToolTip(_hydraRow, found ? _config.HydraPath : null);
        }

        private void UpdateHydraAutostartWarning()
        {
            RunEntry entry = null;
            try { entry = _registrar.FindHydraAutostart(); }
            catch (Exception ex) { Log.Warn("reading Run key: " + ex.Message); }
            _conflict.Visible = entry != null && entry.Enabled;
        }

        private void UpdateStartupHint()
        {
            var entry = _registrar.GetHdlEntry();
            bool disabled = entry != null && !entry.Enabled;
            _startupRow.Description = disabled ? Strings.DisabledInTaskManager : Strings.StartupHint;
            _startupRow.DescriptionColor = disabled ? _theme.Warn : _theme.Muted;
        }

        // ───────────────────────────── actions ─────────────────────────────

        private bool Save()
        {
            try
            {
                ReadControls();
                _store.Save(_config);
                if (_startup.Checked) _registrar.RegisterHdl(AppPaths.InstalledExe);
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
                    _status.Text = code == 0
                        ? string.Format(Strings.TestDone, decision.Mode == Mode.BigPicture ? Strings.ModeBigPicture : Strings.ModeDesktop)
                        : string.Format(Strings.TestFailed, code);
                }));
            });
        }

        /// <summary>Asks GitHub in the background; shows the update bar only when a newer version exists.</summary>
        private async void CheckForUpdates()
        {
            if (!_config.CheckForUpdates) return;
            var current = Updater.ParseVersion(Program.Version);
            var latest = await Task.Run(() => Updater.CheckLatest());
            if (IsDisposed || latest == null || !Updater.IsNewer(latest.Version, current)) return;
            ShowUpdateBar(latest, current);
        }

        private void ShowUpdateBar(ReleaseInfo release, Version current)
        {
            _updateButton = new FluentButton(Strings.Update, ButtonKind.Accent, (s, e) => UpdateNow(release));
            var whatsNew = new FluentButton(Strings.WhatsNew, ButtonKind.Link, (s, e) => OpenUrl(release.PageUrl));
            _updateBar = new InfoBar(InfoBarKind.Info,
                string.Format(Strings.UpdateAvailableTitle, release.Version.ToString(3)),
                string.Format(Strings.UpdateAvailableText, current?.ToString(3) ?? Program.Version),
                _updateButton, whatsNew)
            { Margin = _theme.S(0, 0, 0, 12) };
            _stack.Controls.Add(_updateBar);
            _stack.Controls.SetChildIndex(_updateBar, 0);
            // Make room for the bar without moving the window, if the screen allows it.
            if (WindowState == FormWindowState.Normal) FitHeightToContent(growOnly: true);
            else _stack.PerformLayout();
            _scroll.AutoScrollPosition = Point.Empty;
        }

        /// <summary>Downloads and verifies the release, swaps the installed exe and reopens from it.</summary>
        private async void UpdateNow(ReleaseInfo release)
        {
            if (_dirty)
            {
                var answer = MessageBox.Show(this, Strings.AskSaveBeforeUpdate, Strings.AppTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (answer == DialogResult.Cancel || (answer == DialogResult.Yes && !Save())) return;
            }

            _updateButton.Enabled = false;
            _updateButton.Text = Strings.Updating;
            UseWaitCursor = true;
            Log.Info($"update: {Program.Version} -> {release.Version.ToString(3)}");
            try
            {
                var exe = await Task.Run(() => Updater.Download(release));
                try { Updater.Swap(AppPaths.InstalledExe, exe); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    throw new UpdateException(Strings.UpdateErrReplace, ex);
                }
                Log.Info($"update: installed {release.Version.ToString(3)}, restarting");
                _dirty = false; // saved or discarded above
                Process.Start(new ProcessStartInfo(AppPaths.InstalledExe) { UseShellExecute = false })?.Dispose();
                Close();
            }
            catch (Exception ex)
            {
                // UpdateException carries a message for the user; anything else is unexpected but must not crash the window.
                Log.Error("update failed: " + ex.Message + (ex.InnerException != null ? " (" + ex.InnerException.Message + ")" : ""));
                UseWaitCursor = false;
                _updateButton.Text = Strings.Update;
                _updateButton.Enabled = true;
                if (MessageBox.Show(this, string.Format(Strings.UpdateFailed, ex.Message), Strings.AppTitle,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    OpenUrl(release.PageUrl);
            }
        }

        private static void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose(); }
            catch (Exception ex) { Log.Warn("open url: " + ex.Message); }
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

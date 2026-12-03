using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HDL.UI.Controls
{
    /// <summary>Section title with an optional muted subtitle on the same line.</summary>
    internal sealed class SectionHeader : ThemedControl
    {
        private readonly string _title, _subtitle;

        public SectionHeader(string title, string subtitle = null)
        {
            _title = title;
            _subtitle = subtitle;
            AccessibleRole = AccessibleRole.StaticText;
            AccessibleName = title;
        }

        public override int HeightForWidth(int width) => Draw.LineHeight(T.Fonts.Section);

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int titleW = Draw.TextWidth(_title, T.Fonts.Section);
            int x = T.S(2);
            Draw.Text(g, _title, T.Fonts.Section, new Rectangle(x, 0, Math.Min(titleW + 2, Width - x), Height), T.Fore);
            if (string.IsNullOrEmpty(_subtitle)) return;
            // Put the subtitle on the title's baseline.
            int smallH = Draw.LineHeight(T.Fonts.Small);
            int top = (int)Math.Round(Draw.Ascent(T.Fonts.Section) - Draw.Ascent(T.Fonts.Small) + (Height - Draw.LineHeight(T.Fonts.Section)) / 2f);
            int sx = x + titleW + T.S(10);
            Draw.Text(g, _subtitle, T.Fonts.Small, new Rectangle(sx, top, Math.Max(0, Width - sx), smallH), T.Muted);
        }
    }

    /// <summary>Wrapped secondary text.</summary>
    internal sealed class Note : ThemedControl
    {
        public Color TextColor { get; set; } = T.Muted;

        public Note(string text)
        {
            Text = text;
            Font = T.Fonts.Small;
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Relayout(); }

        /// <summary>Space around the text; the default lines it up with the section titles.</summary>
        public new Padding Padding { get; set; } = new Padding(T.S(2), 0, T.S(2), 0);

        public override int HeightForWidth(int width) => Draw.WrappedHeight(Text, Font, width - Padding.Horizontal) + Padding.Vertical;

        protected override void OnPaint(PaintEventArgs e)
            => Draw.Wrapped(e.Graphics, Text, Font, new Rectangle(Padding.Left, Padding.Top, Width - Padding.Horizontal, Height - Padding.Vertical), TextColor);
    }

    /// <summary>One display: check box, screen icon, name, details, and a "Primary" tag or a Forget link.</summary>
    internal sealed class DisplayRow : ThemedControl
    {
        private readonly FluentButton _forget;
        private bool _checked;

        public string Title { get; }
        public string Meta { get; }
        public string Pill { get; }
        public bool Dimmed { get; }

        public event EventHandler CheckedChanged;
        public event EventHandler ForgetClicked;

        public DisplayRow(string title, string meta, string pill, bool dimmed, string forgetText = null)
        {
            Title = title;
            Meta = meta;
            Pill = pill;
            Dimmed = dimmed;
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.CheckButton;
            AccessibleName = title;
            AccessibleDescription = meta;

            if (forgetText != null)
            {
                _forget = new FluentButton(forgetText, ButtonKind.Link, (s, e) => ForgetClicked?.Invoke(this, EventArgs.Empty));
                Controls.Add(_forget);
            }
        }

        public FluentButton ForgetButton => _forget;

        public bool Checked
        {
            get => _checked;
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                CheckedChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private int Pad => T.S(16);

        public override int HeightForWidth(int width)
            => T.S(11) * 2 + Draw.LineHeight(T.Fonts.Strong) + T.S(2) + Draw.LineHeight(T.Fonts.Small);

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (_forget != null)
                _forget.Location = new Point(Width - Pad + T.S(8) - _forget.Width, (Height - _forget.Height) / 2);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left) Checked = !Checked;
        }

        protected override void OnMouseDown(MouseEventArgs e) { Focus(); base.OnMouseDown(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space) { Checked = !Checked; e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int x = Pad, check = T.S(18);
            Draw.CheckGlyph(g, new Rectangle(x, (Height - check) / 2, check, check), _checked);
            x += check + T.S(14);

            int iconW = T.S(28), iconH = T.S(22);
            Draw.Monitor(g, new Rectangle(x, (Height - iconH) / 2, iconW, iconH), Dimmed ? T.Glyph : T.Fore);
            x += iconW + T.S(14);

            int right = Width - Pad;
            if (_forget != null) right = _forget.Left - T.S(8);
            else if (!string.IsNullOrEmpty(Pill))
            {
                int pw = Draw.TextWidth(Pill, T.Fonts.Small) + T.S(16), ph = T.S(22);
                var pill = new Rectangle(right - pw, (Height - ph) / 2, pw, ph);
                Draw.Box(g, pill, ph / 2f, T.Pill, Color.Transparent);
                TextRenderer.DrawText(g, Pill, T.Fonts.Small, pill, T.PillFore,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                right = pill.Left - T.S(8);
            }

            int nameH = Draw.LineHeight(T.Fonts.Strong), metaH = Draw.LineHeight(T.Fonts.Small);
            int top = (Height - nameH - T.S(2) - metaH) / 2;
            Draw.Text(g, Title, T.Fonts.Strong, new Rectangle(x, top, right - x, nameH), Dimmed ? T.Muted : T.Fore);
            Draw.Text(g, Meta, T.Fonts.Small, new Rectangle(x, top + nameH + T.S(2), right - x, metaH), T.Muted);

            if (Focused && ShowFocusCues) Draw.Focus(g, Rectangle.Inflate(ClientRectangle, -T.S(3), -T.S(3)), T.S(4));
        }
    }

    /// <summary>Radio button with a title and a description line, as one large click target.</summary>
    internal sealed class OptionRow : RadioButton, IHeightForWidth
    {
        private static Theme T => Theme.Current;

        public string Description { get; }

        public OptionRow(string title, string description)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            AutoSize = false;
            Font = T.Fonts.Body;
            ForeColor = T.Fore;
            Text = title;
            Description = description;
            AccessibleDescription = description;
            Cursor = Cursors.Hand;
            Margin = Padding.Empty;
        }

        private int TextLeft => T.S(16) + T.S(18) + T.S(14);

        public int HeightForWidth(int width)
            => T.S(10) * 2 + Draw.LineHeight(T.Fonts.Body) + T.S(2) + Draw.WrappedHeight(Description, T.Fonts.Small, width - TextLeft - T.S(16));

        public override Size GetPreferredSize(Size proposedSize)
            => new Size(proposedSize.Width, HeightForWidth(proposedSize.Width > 0 ? proposedSize.Width : Width));

        protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            var g = e.Graphics;
            int top = T.S(10), titleH = Draw.LineHeight(T.Fonts.Body), glyph = T.S(18);
            Draw.RadioGlyph(g, new Rectangle(T.S(16), top + (titleH - glyph) / 2, glyph, glyph), Checked);
            int x = TextLeft, w = Width - x - T.S(16);
            Draw.Text(g, Text, T.Fonts.Body, new Rectangle(x, top, w, titleH), T.Fore);
            Draw.Wrapped(g, Description, T.Fonts.Small, new Rectangle(x, top + titleH + T.S(2), w, Height - top - titleH), T.Muted);
            if (Focused && ShowFocusCues) Draw.Focus(g, Rectangle.Inflate(ClientRectangle, -T.S(3), -T.S(3)), T.S(4));
        }
    }

    /// <summary>A setting: title and description on the left, its control on the right.</summary>
    internal sealed class SettingRow : ThemedControl
    {
        private string _description;
        private Color _descriptionColor = T.Muted;

        public string Title { get; }
        public Control Editor { get; }

        /// <summary>Shorten the description in the middle, for file paths.</summary>
        public bool PathEllipsis { get; set; }

        public SettingRow(string title, string description, Control editor)
        {
            Title = title;
            _description = description;
            Editor = editor;
            Controls.Add(editor);
            AccessibleName = title;
        }

        public string Description
        {
            get => _description;
            set { if (_description != value) { _description = value; Relayout(); } }
        }

        public Color DescriptionColor
        {
            get => _descriptionColor;
            set { _descriptionColor = value; Invalidate(); }
        }

        private int Pad => T.S(16);

        private int TextWidth(int width) => width - Pad * 2 - Editor.Width - T.S(16);

        private int DescriptionHeight(int width)
            => PathEllipsis ? Draw.LineHeight(T.Fonts.Small) : Draw.WrappedHeight(_description, T.Fonts.Small, TextWidth(width));

        public override int HeightForWidth(int width)
        {
            int text = Draw.LineHeight(T.Fonts.Body) + (string.IsNullOrEmpty(_description) ? 0 : T.S(2) + DescriptionHeight(width));
            return Math.Max(text, Editor.Height) + T.S(11) * 2;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (Editor == null) return; // the base constructor lays out before the editor exists
            Editor.Location = new Point(Width - Pad - Editor.Width, (Height - Editor.Height) / 2);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int titleH = Draw.LineHeight(T.Fonts.Body);
            int descH = string.IsNullOrEmpty(_description) ? 0 : T.S(2) + DescriptionHeight(Width);
            int top = (Height - titleH - descH) / 2, w = TextWidth(Width);
            Draw.Text(g, Title, T.Fonts.Body, new Rectangle(Pad, top, w, titleH), T.Fore);
            if (descH == 0) return;
            var r = new Rectangle(Pad, top + titleH + T.S(2), w, descH - T.S(2));
            if (PathEllipsis) Draw.Text(g, _description, T.Fonts.Small, r, _descriptionColor, TextFormatFlags.PathEllipsis);
            else Draw.Wrapped(g, _description, T.Fonts.Small, r, _descriptionColor);
        }
    }

    /// <summary>What HDL would do right now: big outcome line, the reason, and the Test button.</summary>
    internal sealed class StatusCard : ThemedControl
    {
        private string _kicker = "", _value = "", _detail = "";
        private bool _positive;

        public FluentButton Action { get; }

        public StatusCard(FluentButton action)
        {
            Action = action;
            Controls.Add(action);
            AccessibleRole = AccessibleRole.StaticText;
        }

        public void SetStatus(string kicker, string value, string detail, bool positive)
        {
            _kicker = kicker ?? "";
            _value = value ?? "";
            _detail = detail ?? "";
            _positive = positive;
            AccessibleName = $"{_kicker} {_value}. {_detail}";
            Invalidate();
        }

        public string Detail => _detail;

        private int Pad => T.S(16);
        private int Icon => T.S(40);

        public override int HeightForWidth(int width)
        {
            int text = Draw.LineHeight(T.Fonts.Small) * 2 + Draw.LineHeight(T.Fonts.Hero) + T.S(2);
            return Math.Max(text, Icon) + T.S(14) * 2;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (Action == null) return; // the base constructor lays out before the button exists
            Action.Location = new Point(Width - Pad - Action.Width, (Height - Action.Height) / 2);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Draw.Box(g, ClientRectangle, T.S(6), _positive ? T.GoodBack : T.Card, _positive ? T.GoodBorder : T.CardBorder);

            var icon = new Rectangle(Pad, (Height - Icon) / 2, Icon, Icon);
            var old = g.SmoothingMode;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(_positive ? T.GoodIcon : T.NeutralIcon)) g.FillEllipse(b, icon);
            g.SmoothingMode = old;
            if (_positive) Draw.Tick(g, Rectangle.Inflate(icon, -T.S(9), -T.S(9)), T.OnGoodIcon, Math.Max(2f, T.Scale * 2.4f));
            else Draw.Monitor(g, new Rectangle(icon.X + T.S(10), icon.Y + T.S(11), T.S(20), T.S(17)), T.OnNeutralIcon);

            int x = icon.Right + T.S(14), right = Action.Left - T.S(12), w = right - x;
            int smallH = Draw.LineHeight(T.Fonts.Small), heroH = Draw.LineHeight(T.Fonts.Hero);
            int top = (Height - smallH * 2 - heroH - T.S(2)) / 2;
            Draw.Text(g, _kicker, T.Fonts.Small, new Rectangle(x, top, w, smallH), T.Muted);
            Draw.Text(g, _value, T.Fonts.Hero, new Rectangle(x, top + smallH, w, heroH), _positive ? T.GoodFore : T.Fore);
            Draw.Text(g, _detail, T.Fonts.Small, new Rectangle(x, top + smallH + heroH + T.S(2), w, smallH), T.Muted);
        }
    }

    internal enum InfoBarKind { Warning, Info }

    /// <summary>Bar with a bold first line, a second line and its actions on the right (the first one rightmost).</summary>
    internal sealed class InfoBar : ThemedControl
    {
        private readonly InfoBarKind _kind;
        private readonly string _title, _text;
        private readonly FluentButton[] _actions;

        public InfoBar(InfoBarKind kind, string title, string text, params FluentButton[] actions)
        {
            _kind = kind;
            _title = title;
            _text = text;
            _actions = actions;
            foreach (var a in actions) Controls.Add(a);
            AccessibleRole = kind == InfoBarKind.Warning ? AccessibleRole.Alert : AccessibleRole.StaticText;
            AccessibleName = title + " " + text;
        }

        private int Pad => T.S(14);
        private int Gap => T.S(8);
        private int TextLeft => Pad + T.S(18) + T.S(12);
        private int ActionsWidth => _actions == null ? 0 : _actions.Sum(a => a.Width) + Gap * Math.Max(0, _actions.Length - 1);
        private int ActionsHeight => _actions == null || _actions.Length == 0 ? 0 : _actions.Max(a => a.Height);

        private int TextWidth(int width) => width - TextLeft - ActionsWidth - Pad - T.S(12);

        public override int HeightForWidth(int width)
        {
            int text = Draw.WrappedHeight(_title, T.Fonts.Strong, TextWidth(width)) + Draw.WrappedHeight(_text, T.Fonts.Small, TextWidth(width));
            return Math.Max(text, ActionsHeight) + T.S(10) * 2;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (_actions == null) return; // the base constructor lays out before the buttons exist
            int x = Width - Pad;
            foreach (var a in _actions)
            {
                x -= a.Width;
                a.Location = new Point(x, (Height - a.Height) / 2);
                x -= Gap;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            bool warn = _kind == InfoBarKind.Warning;
            Draw.Box(g, ClientRectangle, T.S(6), warn ? T.WarnBack : T.InfoBack, warn ? T.WarnBorder : T.InfoBorder);
            int icon = T.S(18);
            var iconBox = new Rectangle(Pad, (Height - icon) / 2, icon, icon);
            if (warn) Draw.Warning(g, iconBox, T.WarnIcon, T.Dark ? Color.Black : Color.White);
            else Draw.Download(g, iconBox, T.Accent, T.OnAccent);

            var fore = warn ? T.WarnFore : T.Fore;
            int w = TextWidth(Width);
            int titleH = Draw.WrappedHeight(_title, T.Fonts.Strong, w), textH = Draw.WrappedHeight(_text, T.Fonts.Small, w);
            int top = (Height - titleH - textH) / 2;
            Draw.Wrapped(g, _title, T.Fonts.Strong, new Rectangle(TextLeft, top, w, titleH), fore);
            Draw.Wrapped(g, _text, T.Fonts.Small, new Rectangle(TextLeft, top + titleH, w, textH), warn ? fore : T.Muted);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HDL.UI.Controls
{
    /// <summary>
    /// Drop-down choice drawn like the other buttons, with a themed menu. Replaces ComboBox, whose
    /// arrow button cannot be recolored in dark mode. Up/Down change the choice without opening it.
    /// </summary>
    internal sealed class ChoicePicker : FluentButton
    {
        private readonly List<string> _items = new List<string>();
        private readonly ContextMenuStrip _menu = new ContextMenuStrip { ShowImageMargin = false, ShowCheckMargin = true };
        private int _selected = -1;

        public event EventHandler SelectedIndexChanged;

        public ChoicePicker(int width) : base("")
        {
            AutoSizeLocked = true;
            Size = new Size(width, T.S(32));
            _menu.Renderer = new MenuRenderer();
            _menu.Font = T.Fonts.Body;
            _menu.BackColor = T.Dark ? Color.FromArgb(44, 44, 44) : Color.FromArgb(249, 249, 249);
            _menu.ForeColor = T.Fore;
            AccessibleRole = AccessibleRole.ComboBox;
        }

        public void SetItems(params string[] items)
        {
            _items.Clear();
            _items.AddRange(items);
            _menu.Items.Clear();
            for (int i = 0; i < items.Length; i++)
            {
                int index = i;
                var item = new ToolStripMenuItem(items[i]) { ForeColor = T.Fore, Padding = new Padding(0, T.S(4), 0, T.S(4)) };
                item.Click += (s, e) => SelectedIndex = index;
                _menu.Items.Add(item);
            }
        }

        public int SelectedIndex
        {
            get => _selected;
            set
            {
                if (value < -1 || value >= _items.Count || value == _selected) return;
                _selected = value;
                Text = value >= 0 ? _items[value] : "";
                AccessibleDescription = Text;
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            for (int i = 0; i < _menu.Items.Count; i++)
                ((ToolStripMenuItem)_menu.Items[i]).Checked = i == _selected;
            _menu.MinimumSize = new Size(Width, 0);
            _menu.Show(this, new Point(0, Height + T.S(2)));
        }

        protected override bool IsInputKey(Keys keyData)
            => keyData == Keys.Up || keyData == Keys.Down || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down && _selected < _items.Count - 1) { SelectedIndex = _selected + 1; e.Handled = true; }
            else if (e.KeyCode == Keys.Up && _selected > 0) { SelectedIndex = _selected - 1; e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override int ExtraWidth => T.S(20);

        protected override void PaintContent(Graphics g, Rectangle r, Color text)
        {
            int chevron = T.S(10);
            var textBox = new Rectangle(r.Left + T.S(11), r.Top, r.Width - T.S(11) - chevron - T.S(22), r.Height);
            Draw.Text(g, Text, Font, textBox, text);

            float cx = r.Right - T.S(16), cy = r.Top + r.Height / 2f;
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(T.Muted, Math.Max(1.2f, T.Scale * 1.2f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLines(pen, new[] { new PointF(cx - chevron / 2f, cy - chevron / 4f), new PointF(cx, cy + chevron / 4f), new PointF(cx + chevron / 2f, cy - chevron / 4f) });
            g.SmoothingMode = old;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _menu.Dispose();
            base.Dispose(disposing);
        }

        private sealed class MenuRenderer : ToolStripProfessionalRenderer
        {
            public MenuRenderer() : base(new MenuColors()) { RoundedEdges = false; }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = Theme.Current.Fore;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                var r = e.ImageRectangle;
                int size = Math.Min(r.Width, r.Height);
                Draw.Tick(e.Graphics, new Rectangle(r.X + (r.Width - size) / 2, r.Y + (r.Height - size) / 2, size, size),
                    Theme.Current.Accent, Math.Max(1.5f, Theme.Current.Scale * 1.6f));
            }
        }

        private sealed class MenuColors : ProfessionalColorTable
        {
            private static Theme T => Theme.Current;
            private static Color Back => T.Dark ? Color.FromArgb(44, 44, 44) : Color.FromArgb(249, 249, 249);
            private static Color Hover => T.Dark ? Color.FromArgb(61, 61, 61) : Color.FromArgb(234, 234, 234);

            public override Color ToolStripDropDownBackground => Back;
            public override Color ImageMarginGradientBegin => Back;
            public override Color ImageMarginGradientMiddle => Back;
            public override Color ImageMarginGradientEnd => Back;
            public override Color MenuBorder => T.ControlBorder;
            public override Color MenuItemBorder => Hover;
            public override Color MenuItemSelected => Hover;
            public override Color MenuItemSelectedGradientBegin => Hover;
            public override Color MenuItemSelectedGradientEnd => Hover;
            public override Color CheckBackground => Back;
            public override Color CheckSelectedBackground => Hover;
            public override Color CheckPressedBackground => Hover;
        }
    }

    /// <summary>Whole-number field with − and + buttons. Arrow keys and the mouse wheel also change it.</summary>
    internal sealed class NumberStepper : ThemedControl
    {
        private readonly Timer _repeat = new Timer();
        private int _value, _step, _hoverZone;

        public int Minimum { get; set; }
        public int Maximum { get; set; } = 100;
        private string _unit = "";

        public string Unit
        {
            get => _unit;
            set { _unit = value ?? ""; Size = GetPreferredSize(Size.Empty); Invalidate(); }
        }

        public event EventHandler ValueChanged;

        public NumberStepper()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            AccessibleRole = AccessibleRole.SpinButton;
            _repeat.Tick += (s, e) =>
            {
                _repeat.Interval = 60;
                Value += _step;
            };
        }

        public int Value
        {
            get => _value;
            set
            {
                int v = Math.Max(Minimum, Math.Min(Maximum, value));
                if (v == _value) return;
                _value = v;
                AccessibleDescription = v + " " + Unit;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private int BoxWidth => T.S(112);
        private int ButtonWidth => T.S(32);

        public override int HeightForWidth(int width) => T.S(32);

        public override Size GetPreferredSize(Size proposedSize)
            => new Size(BoxWidth + T.S(8) + Draw.TextWidth(Unit, T.Fonts.Small), T.S(32));

        private Rectangle Box => new Rectangle(0, 0, BoxWidth, Height);

        /// <summary>-1 over the minus button, +1 over the plus button, 0 elsewhere.</summary>
        private int ZoneAt(Point p)
        {
            if (!Box.Contains(p)) return 0;
            if (p.X < ButtonWidth) return -1;
            if (p.X >= BoxWidth - ButtonWidth) return 1;
            return 0;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            int zone = ZoneAt(e.Location);
            if (e.Button != MouseButtons.Left || zone == 0) return;
            _step = zone;
            Value += zone;
            _repeat.Interval = 400;
            _repeat.Start();
        }

        protected override void OnMouseUp(MouseEventArgs e) { _repeat.Stop(); base.OnMouseUp(e); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int zone = ZoneAt(e.Location);
            if (zone != _hoverZone) { _hoverZone = zone; Invalidate(); }
            Cursor = zone != 0 ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { _hoverZone = 0; _repeat.Stop(); Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (Focused) Value += Math.Sign(e.Delta);
        }

        protected override bool IsInputKey(Keys keyData)
            => keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Up: case Keys.Right: case Keys.Add: case Keys.Oemplus: Value++; e.Handled = true; break;
                case Keys.Down: case Keys.Left: case Keys.Subtract: case Keys.OemMinus: Value--; e.Handled = true; break;
                case Keys.PageUp: Value += 5; e.Handled = true; break;
                case Keys.PageDown: Value -= 5; e.Handled = true; break;
                case Keys.Home: Value = Minimum; e.Handled = true; break;
                case Keys.End: Value = Maximum; e.Handled = true; break;
            }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); _repeat.Stop(); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var box = Box;
            Draw.Box(g, box, T.S(4), T.Control, T.ControlBorder);

            int bw = ButtonWidth;
            var minus = new Rectangle(box.Left + 1, box.Top + 1, bw - 1, box.Height - 2);
            var plus = new Rectangle(box.Right - bw, box.Top + 1, bw - 1, box.Height - 2);
            if (_hoverZone == -1) Draw.Box(g, Rectangle.Inflate(minus, -T.S(3), -T.S(3)), T.S(3), T.ControlHover, Color.Transparent);
            if (_hoverZone == 1) Draw.Box(g, Rectangle.Inflate(plus, -T.S(3), -T.S(3)), T.S(3), T.ControlHover, Color.Transparent);

            Sign(g, minus, plus: false, enabled: _value > Minimum);
            Sign(g, plus, plus: true, enabled: _value < Maximum);

            TextRenderer.DrawText(g, _value.ToString(), T.Fonts.Body, new Rectangle(minus.Right, 0, plus.Left - minus.Right, Height), T.Fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

            if (!string.IsNullOrEmpty(Unit))
                Draw.Text(g, Unit, T.Fonts.Small, new Rectangle(box.Right + T.S(8), 0, Width - box.Right - T.S(8), Height), T.Muted);

            if (Focused && ShowFocusCues) Draw.Focus(g, box, T.S(4));
        }

        private void Sign(Graphics g, Rectangle r, bool plus, bool enabled)
        {
            float cx = r.Left + r.Width / 2f, cy = r.Top + r.Height / 2f, half = T.S(5);
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(enabled ? T.Fore : T.Glyph, Math.Max(1.2f, T.Scale * 1.3f)))
            {
                g.DrawLine(pen, cx - half, cy, cx + half, cy);
                if (plus) g.DrawLine(pen, cx, cy - half, cx, cy + half);
            }
            g.SmoothingMode = old;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _repeat.Dispose();
            base.Dispose(disposing);
        }
    }
}

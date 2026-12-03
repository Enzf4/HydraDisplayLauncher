using System;
using System.Drawing;
using System.Windows.Forms;
using HDL.Core;

namespace HDL.UI.Controls
{
    internal enum ButtonKind { Standard, Accent, Link, DangerLink }

    /// <summary>
    /// Owner-drawn push button: standard, accent (the main action) or text link. Still a
    /// <see cref="Button"/>, so AcceptButton, keyboard and accessibility work as usual.
    /// </summary>
    internal class FluentButton : Button
    {
        protected static Theme T => Theme.Current;

        private bool _hover, _pressed;

        public ButtonKind Kind { get; }

        public FluentButton(string text, ButtonKind kind = ButtonKind.Standard, EventHandler click = null)
        {
            Kind = kind;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent;
            UseVisualStyleBackColor = false;
            Font = kind == ButtonKind.Accent ? T.Fonts.Strong : T.Fonts.Body;
            Margin = Padding.Empty;
            Cursor = kind == ButtonKind.Link || kind == ButtonKind.DangerLink ? Cursors.Hand : Cursors.Default;
            Text = text;
            if (click != null) Click += click;
            Size = GetPreferredSize(Size.Empty);
        }

        protected bool IsLink => Kind == ButtonKind.Link || Kind == ButtonKind.DangerLink;

        public override Size GetPreferredSize(Size proposedSize)
        {
            int pad = IsLink ? T.S(8) : T.S(16);
            int w = Draw.TextWidth(Text, Font) + pad * 2 + ExtraWidth;
            return new Size(Math.Max(w, IsLink ? 0 : T.S(84)), T.S(32));
        }

        /// <summary>Room a subclass draws next to the text (e.g. a chevron).</summary>
        protected virtual int ExtraWidth => 0;

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            if (!AutoSizeLocked) Size = GetPreferredSize(Size.Empty);
            Invalidate();
        }

        /// <summary>When true, the width is set by the layout and text changes keep it.</summary>
        public bool AutoSizeLocked { get; set; }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            // Let the card or window behind show through the rounded corners.
            base.OnPaintBackground(e);
            var g = e.Graphics;
            var r = ClientRectangle;
            Color text;

            switch (Kind)
            {
                case ButtonKind.Accent:
                    Draw.Box(g, r, T.S(4), !Enabled ? T.Glyph : _pressed ? T.Accent : _hover ? T.AccentHover : T.Accent, Color.Transparent);
                    text = T.OnAccent;
                    break;
                case ButtonKind.Standard:
                    Draw.Box(g, r, T.S(4), _pressed ? T.ControlPressed : _hover ? T.ControlHover : T.Control, T.ControlBorder);
                    text = Enabled ? T.Fore : T.Muted;
                    break;
                default:
                    if (_hover || _pressed) Draw.Box(g, r, T.S(4), _pressed ? T.ControlPressed : T.ControlHover, Color.Transparent);
                    text = !Enabled ? T.Muted : Kind == ButtonKind.DangerLink ? T.Danger : T.Link;
                    break;
            }

            PaintContent(g, r, text);
            if (Focused && ShowFocusCues) Draw.Focus(g, r, T.S(4));
        }

        protected virtual void PaintContent(Graphics g, Rectangle r, Color text)
            => TextRenderer.DrawText(g, Text, Font, r, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    /// <summary>On/off switch with its state written next to it, for settings that apply on Save.</summary>
    internal sealed class ToggleSwitch : CheckBox
    {
        private static Theme T => Theme.Current;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = T.Fonts.Body;
            ForeColor = T.Fore;
            AutoSize = false;
            Margin = Padding.Empty;
            Cursor = Cursors.Hand;
            Size = GetPreferredSize(Size.Empty);
        }

        private string StateText => Checked ? Strings.On : Strings.Off;

        public override Size GetPreferredSize(Size proposedSize)
        {
            int text = Math.Max(Draw.TextWidth(Strings.On, Font), Draw.TextWidth(Strings.Off, Font));
            return new Size(text + T.S(12) + T.S(40) + T.S(4), T.S(32));
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            var g = e.Graphics;
            int trackW = T.S(40), trackH = T.S(20);
            var track = new Rectangle(Width - trackW - T.S(2), (Height - trackH) / 2, trackW, trackH);
            var textBox = new Rectangle(0, 0, track.Left - T.S(10), Height);
            TextRenderer.DrawText(g, StateText, Font, textBox, Enabled ? T.Fore : T.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            float radius = trackH / 2f;
            int knob = Checked ? T.S(12) : T.S(10);
            if (Checked)
            {
                Draw.Box(g, track, radius, T.Accent, Color.Transparent);
                Knob(g, new Rectangle(track.Right - T.S(4) - knob, track.Top + (trackH - knob) / 2, knob, knob), T.OnAccent);
            }
            else
            {
                Draw.Box(g, track, radius, T.Dark ? Color.Transparent : T.Control, T.Glyph);
                Knob(g, new Rectangle(track.Left + T.S(5), track.Top + (trackH - knob) / 2, knob, knob), T.Muted);
            }
            if (Focused && ShowFocusCues)
            {
                var f = track;
                f.Inflate(T.S(3), T.S(3));
                Draw.Focus(g, f, f.Height / 2f);
            }
        }

        private static void Knob(Graphics g, Rectangle r, Color color)
        {
            var old = g.SmoothingMode;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(color)) g.FillEllipse(b, r);
            g.SmoothingMode = old;
        }
    }
}

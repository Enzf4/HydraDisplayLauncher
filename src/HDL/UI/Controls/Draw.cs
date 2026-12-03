using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HDL.UI.Controls
{
    /// <summary>Drawing helpers shared by the owner-drawn controls.</summary>
    internal static class Draw
    {
        public static GraphicsPath Rounded(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>Fills a rounded rectangle with a 1 px border, both antialiased.</summary>
        public static void Box(Graphics g, Rectangle bounds, float radius, Color fill, Color border)
        {
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1f, bounds.Height - 1f);
            using (var path = Rounded(r, radius))
            {
                if (fill.A > 0)
                    using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                if (border.A > 0)
                    using (var p = new Pen(border)) g.DrawPath(p, path);
            }
            g.SmoothingMode = old;
        }

        /// <summary>Accent outline drawn around a control that has keyboard focus.</summary>
        public static void Focus(Graphics g, Rectangle bounds, float radius)
        {
            var t = Theme.Current;
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float w = Math.Max(1.5f, t.Scale * 1.5f);
            var r = new RectangleF(bounds.X + w / 2, bounds.Y + w / 2, bounds.Width - w, bounds.Height - w);
            using (var path = Rounded(r, radius))
            using (var pen = new Pen(t.Fore, w))
                g.DrawPath(pen, path);
            g.SmoothingMode = old;
        }

        /// <summary>Check box glyph: accent square with a tick, or an outlined square.</summary>
        public static void CheckGlyph(Graphics g, Rectangle box, bool on, bool enabled = true)
        {
            var t = Theme.Current;
            float radius = t.S(4);
            if (on)
            {
                Box(g, box, radius, enabled ? t.Accent : t.Glyph, Color.Transparent);
                Tick(g, box, t.OnAccent, Math.Max(1.6f, t.Scale * 1.8f));
            }
            else
            {
                Box(g, box, radius, t.Dark ? Color.Transparent : t.Control, t.Glyph);
            }
        }

        public static void RadioGlyph(Graphics g, Rectangle box, bool on)
        {
            var t = Theme.Current;
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(box.X + 0.5f, box.Y + 0.5f, box.Width - 1f, box.Height - 1f);
            if (on)
            {
                using (var b = new SolidBrush(t.Accent)) g.FillEllipse(b, r);
                float inner = box.Width * 0.44f;
                using (var b = new SolidBrush(t.OnAccent))
                    g.FillEllipse(b, box.X + (box.Width - inner) / 2f, box.Y + (box.Height - inner) / 2f, inner, inner);
            }
            else
            {
                if (!t.Dark) using (var b = new SolidBrush(t.Control)) g.FillEllipse(b, r);
                using (var p = new Pen(t.Glyph)) g.DrawEllipse(p, r);
            }
            g.SmoothingMode = old;
        }

        /// <summary>A tick mark centered in <paramref name="box"/>.</summary>
        public static void Tick(Graphics g, Rectangle box, Color color, float width)
        {
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = box.X, y = box.Y, w = box.Width, h = box.Height;
            using (var pen = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[]
                {
                    new PointF(x + w * 0.24f, y + h * 0.52f),
                    new PointF(x + w * 0.43f, y + h * 0.70f),
                    new PointF(x + w * 0.77f, y + h * 0.32f),
                });
            g.SmoothingMode = old;
        }

        /// <summary>Outline of a screen on a stand, sized to <paramref name="box"/>.</summary>
        public static void Monitor(Graphics g, Rectangle box, Color color)
        {
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = Theme.Current.Scale;
            float w = box.Width, h = box.Height;
            float screenH = h * 0.72f;
            using (var pen = new Pen(color, Math.Max(1.3f, 1.5f * s)))
            {
                using (var path = Rounded(new RectangleF(box.X + 1, box.Y + 1, w - 2, screenH), 2 * s))
                    g.DrawPath(pen, path);
                float cx = box.X + w / 2f;
                g.DrawLine(pen, cx, box.Y + 1 + screenH, cx, box.Bottom - 1);
                g.DrawLine(pen, cx - w * 0.2f, box.Bottom - 1, cx + w * 0.2f, box.Bottom - 1);
            }
            g.SmoothingMode = old;
        }

        /// <summary>Warning triangle with an exclamation mark.</summary>
        public static void Warning(Graphics g, Rectangle box, Color fill, Color mark)
        {
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = box.X, y = box.Y, w = box.Width, h = box.Height;
            using (var path = new GraphicsPath())
            {
                path.AddPolygon(new[] { new PointF(x + w / 2f, y), new PointF(x + w, y + h), new PointF(x, y + h) });
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
            }
            float pw = Math.Max(1.5f, w / 10f);
            using (var pen = new Pen(mark, pw) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(pen, x + w / 2f, y + h * 0.38f, x + w / 2f, y + h * 0.66f);
                g.DrawLine(pen, x + w / 2f, y + h * 0.82f, x + w / 2f, y + h * 0.84f);
            }
            g.SmoothingMode = old;
        }

        /// <summary>Accent circle with a down arrow: "an update is ready".</summary>
        public static void Download(Graphics g, Rectangle box, Color fill, Color mark)
        {
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(fill)) g.FillEllipse(b, box.X, box.Y, box.Width, box.Height);
            float cx = box.X + box.Width / 2f, w = box.Width, top = box.Y + w * 0.26f, bottom = box.Y + w * 0.70f;
            using (var pen = new Pen(mark, Math.Max(1.4f, w / 11f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                g.DrawLine(pen, cx, top, cx, bottom);
                g.DrawLines(pen, new[] { new PointF(cx - w * 0.2f, bottom - w * 0.2f), new PointF(cx, bottom), new PointF(cx + w * 0.2f, bottom - w * 0.2f) });
            }
            g.SmoothingMode = old;
        }

        /// <summary>Single-line text, vertically centered, with an ellipsis when it does not fit.</summary>
        public static void Text(Graphics g, string text, Font font, Rectangle bounds, Color color, TextFormatFlags extra = TextFormatFlags.Default)
        {
            var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            flags |= (extra & TextFormatFlags.PathEllipsis) != 0 ? TextFormatFlags.PathEllipsis : TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(g, text ?? "", font, bounds, color, flags);
        }

        /// <summary>Distance in pixels from the top of a line to its baseline.</summary>
        public static float Ascent(Font font)
        {
            var f = font.FontFamily;
            return font.SizeInPoints * Theme.Current.Scale * 96f / 72f * f.GetCellAscent(font.Style) / f.GetEmHeight(font.Style);
        }

        /// <summary>Wrapped text from the top of <paramref name="bounds"/>.</summary>
        public static void Wrapped(Graphics g, string text, Font font, Rectangle bounds, Color color)
            => TextRenderer.DrawText(g, text ?? "", font, bounds, color,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

        public static int LineHeight(Font font) => TextRenderer.MeasureText("Ag", font, Size.Empty, TextFormatFlags.NoPadding).Height;

        public static int TextWidth(string text, Font font)
            => string.IsNullOrEmpty(text) ? 0 : TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;

        /// <summary>Height of wrapped text at a given width.</summary>
        public static int WrappedHeight(string text, Font font, int width)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            return TextRenderer.MeasureText(text, font, new Size(Math.Max(1, width), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Height;
        }
    }
}

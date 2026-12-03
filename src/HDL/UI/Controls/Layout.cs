using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HDL.UI.Controls
{
    /// <summary>A control whose height follows from the width it is given (wrapped text, stacked rows).</summary>
    internal interface IHeightForWidth
    {
        int HeightForWidth(int width);
    }

    /// <summary>
    /// Base for the owner-drawn controls: transparent background (the card or window behind shows
    /// through), double-buffered painting, and a height computed from the width.
    /// </summary>
    internal abstract class ThemedControl : Control, IHeightForWidth
    {
        protected static Theme T => Theme.Current;

        protected ThemedControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            // Only the interactive rows opt back in to keyboard focus.
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            BackColor = Color.Transparent;
            ForeColor = T.Fore;
            Font = T.Fonts.Body;
        }

        public abstract int HeightForWidth(int width);

        public override Size GetPreferredSize(Size proposedSize)
            => new Size(proposedSize.Width, HeightForWidth(proposedSize.Width > 0 ? proposedSize.Width : Width));

        /// <summary>Asks the containers above to lay out again, after a change that alters the height.</summary>
        protected void Relayout()
        {
            Invalidate();
            Parent?.PerformLayout();
        }

        internal static int HeightOf(Control c, int width)
            => c is IHeightForWidth h ? h.HeightForWidth(width) : c.Height;
    }

    /// <summary>Lays its children out top to bottom at full width; spacing comes from each child's Margin.</summary>
    internal sealed class VStack : Control, IHeightForWidth
    {
        public VStack()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            BackColor = Theme.Current.Back;
        }

        public int HeightForWidth(int width)
        {
            int y = Padding.Top;
            foreach (Control c in Controls)
            {
                if (!c.Visible) continue;
                int w = width - Padding.Horizontal - c.Margin.Horizontal;
                y += c.Margin.Top + ThemedControl.HeightOf(c, w) + c.Margin.Bottom;
            }
            return y + Padding.Bottom;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            int y = Padding.Top;
            foreach (Control c in Controls)
            {
                if (!c.Visible) continue;
                int w = Width - Padding.Horizontal - c.Margin.Horizontal;
                int h = ThemedControl.HeightOf(c, w);
                c.SetBounds(Padding.Left + c.Margin.Left, y + c.Margin.Top, w, h);
                y += c.Margin.Top + h + c.Margin.Bottom;
            }
            int height = y + Padding.Bottom;
            if (Height != height) Height = height;
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            e.Control.VisibleChanged += ChildVisibleChanged;
        }

        protected override void OnControlRemoved(ControlEventArgs e)
        {
            base.OnControlRemoved(e);
            e.Control.VisibleChanged -= ChildVisibleChanged;
        }

        private void ChildVisibleChanged(object sender, EventArgs e) => PerformLayout();
    }

    /// <summary>Rounded surface that stacks rows at full width with a divider between them.</summary>
    internal class Card : ThemedControl
    {
        public Color Fill { get; set; } = T.Card;
        public Color Border { get; set; } = T.CardBorder;

        public Card()
        {
            Margin = Padding.Empty;
        }

        public override int HeightForWidth(int width)
            => Controls.Cast<Control>().Where(c => c.Visible).Sum(c => HeightOf(c, width));

        protected override void OnLayout(LayoutEventArgs e)
        {
            int y = 0;
            foreach (Control c in Controls)
            {
                if (!c.Visible) continue;
                int h = HeightOf(c, Width);
                c.SetBounds(0, y, Width, h);
                y += h;
            }
            if (Height != y)
            {
                Height = y;
                Parent?.PerformLayout();
            }
            Invalidate();
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            e.Control.VisibleChanged += ChildVisibleChanged;
        }

        protected override void OnControlRemoved(ControlEventArgs e)
        {
            base.OnControlRemoved(e);
            e.Control.VisibleChanged -= ChildVisibleChanged;
        }

        private void ChildVisibleChanged(object sender, EventArgs e) => PerformLayout();

        protected override void OnPaint(PaintEventArgs e)
        {
            Draw.Box(e.Graphics, ClientRectangle, T.S(6), Fill, Border);
            bool first = true;
            using (var pen = new Pen(T.Divider))
            {
                foreach (Control c in Controls)
                {
                    if (!c.Visible) continue;
                    if (!first) e.Graphics.DrawLine(pen, 1, c.Top, Width - 2, c.Top);
                    first = false;
                }
            }
        }
    }
}

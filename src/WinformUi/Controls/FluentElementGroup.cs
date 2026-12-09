using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Order a <see cref="FluentElementGroup"/> fills its cells in.</summary>
    public enum FluentElementGroupDirection
    {
        /// <summary>Cells fill left to right, wrapping into new rows.</summary>
        LeftToRight,

        /// <summary>Cells fill top to bottom, wrapping into new columns.</summary>
        TopToBottom
    }

    /// <summary>
    /// Layout panel that gives every child the same cell, sized either explicitly or from the
    /// largest child, and wraps when the surface runs out (the reference ElementGroup).
    /// </summary>
    [ToolboxItem(true)]
    public class FluentElementGroup : Panel
    {
        private ThemeSubscription _themeSubscription;
        private int _cellWidth;
        private int _cellHeight;
        private int _gap = 6;
        private int _maxRows;
        private int _maxColumns;
        private FluentElementGroupDirection _direction = FluentElementGroupDirection.LeftToRight;

        public FluentElementGroup()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(320, 160);
            Padding = new Padding(6);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_themeSubscription == null)
            {
                _themeSubscription = new ThemeSubscription(this, () => Invalidate());
            }

            PerformLayout();
            Invalidate();
        }

        /// <summary>Cell width; 0 takes the widest child's preferred width.</summary>
        [DefaultValue(0)]
        [Category("Layout")]
        [RefreshProperties(RefreshProperties.Repaint)]
        public int CellWidth
        {
            get { return _cellWidth; }
            set { _cellWidth = Math.Max(0, value); PerformLayout(); }
        }

        /// <summary>Cell height; 0 takes the tallest child's preferred height.</summary>
        [DefaultValue(0)]
        [Category("Layout")]
        [RefreshProperties(RefreshProperties.Repaint)]
        public int CellHeight
        {
            get { return _cellHeight; }
            set { _cellHeight = Math.Max(0, value); PerformLayout(); }
        }

        /// <summary>Space left between neighbouring cells.</summary>
        [DefaultValue(6)]
        [Category("Layout")]
        public int Gap
        {
            get { return _gap; }
            set { _gap = Math.Max(0, value); PerformLayout(); }
        }

        /// <summary>Highest number of rows used; 0 lets the panel wrap freely.</summary>
        [DefaultValue(0)]
        [Category("Layout")]
        public int MaxRows
        {
            get { return _maxRows; }
            set { _maxRows = Math.Max(0, value); PerformLayout(); }
        }

        /// <summary>Highest number of columns used; 0 lets the panel wrap freely.</summary>
        [DefaultValue(0)]
        [Category("Layout")]
        public int MaxColumns
        {
            get { return _maxColumns; }
            set { _maxColumns = Math.Max(0, value); PerformLayout(); }
        }

        [DefaultValue(FluentElementGroupDirection.LeftToRight)]
        [Category("Layout")]
        public FluentElementGroupDirection Direction
        {
            get { return _direction; }
            set { _direction = value; PerformLayout(); }
        }

        private int EffectiveCellWidth(Control[] children)
        {
            if (_cellWidth > 0)
            {
                return _cellWidth;
            }

            int widest = 24;
            foreach (Control child in children)
            {
                Size preferred = child.GetPreferredSize(new Size(int.MaxValue, int.MaxValue));
                int value = preferred.Width > 0 ? preferred.Width : child.Width;
                widest = Math.Max(widest, value);
            }

            return widest;
        }

        private int EffectiveCellHeight(Control[] children)
        {
            if (_cellHeight > 0)
            {
                return _cellHeight;
            }

            int tallest = 24;
            foreach (Control child in children)
            {
                Size preferred = child.GetPreferredSize(new Size(int.MaxValue, int.MaxValue));
                int value = preferred.Height > 0 ? preferred.Height : child.Height;
                tallest = Math.Max(tallest, value);
            }

            return tallest;
        }

        private static int Ceil(int count, int perLine)
        {
            return (count + perLine - 1) / perLine;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            Control[] children = new Control[Controls.Count];
            Controls.CopyTo(children, 0);
            if (children.Length == 0)
            {
                return;
            }

            int cellWidth = EffectiveCellWidth(children);
            int cellHeight = EffectiveCellHeight(children);
            int gap = Gap;
            int areaWidth = Math.Max(0, Width - Padding.Horizontal);
            int areaHeight = Math.Max(0, Height - Padding.Vertical);
            int autoColumns = Math.Max(1, areaWidth / (cellWidth + gap));
            int autoRows = Math.Max(1, areaHeight / (cellHeight + gap));

            int rows;
            int columns;
            if (_direction == FluentElementGroupDirection.LeftToRight)
            {
                columns = Math.Max(1, _maxColumns > 0 ? Math.Min(_maxColumns, children.Length) : Math.Min(autoColumns, children.Length));
                int needed = Ceil(children.Length, columns);
                rows = Math.Max(1, _maxRows > 0 ? Math.Min(_maxRows, needed) : needed);
            }
            else
            {
                rows = Math.Max(1, _maxRows > 0 ? Math.Min(_maxRows, children.Length) : Math.Min(autoRows, children.Length));
                columns = Math.Max(1, _maxColumns > 0 ? Math.Min(_maxColumns, Ceil(children.Length, rows)) : Ceil(children.Length, rows));
            }

            for (int i = 0; i < children.Length; i++)
            {
                int row = _direction == FluentElementGroupDirection.LeftToRight ? i / columns : i % rows;
                int column = _direction == FluentElementGroupDirection.LeftToRight ? i % columns : i / rows;
                bool fits = row < rows && column < columns;
                children[i].Visible = fits;
                if (!fits)
                {
                    continue;
                }

                int x = Padding.Left + column * (cellWidth + gap);
                int y = Padding.Top + row * (cellHeight + gap);
                children[i].Bounds = new Rectangle(x, y, cellWidth, cellHeight);
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _themeSubscription?.Dispose();
                _themeSubscription = null;
            }

            base.Dispose(disposing);
        }
    }
}

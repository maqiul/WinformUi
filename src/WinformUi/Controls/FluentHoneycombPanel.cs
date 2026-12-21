using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Which way a <see cref="FluentHoneycombPanel"/> staggers its cells.</summary>
    public enum FluentHoneycombOrientation
    {
        /// <summary>Columns of flat-topped cells, every second column dropped by half a cell.</summary>
        Horizontal,

        /// <summary>Rows of pointy-topped cells, every second row pushed in by half a cell.</summary>
        Vertical
    }

    /// <summary>
    /// Layout panel that packs its children into a honeycomb: the cells interlock the way a wax comb
    /// does, which a plain grid cannot manage. With
    /// <see cref="ClipChildren"/> on, square controls are cut to the hexagon of their cell and the
    /// comb reads as one surface.
    /// </summary>
    [ToolboxItem(true)]
    public class FluentHoneycombPanel : Panel
    {
        /// <summary>A layout host is a pane, so its children are reached without the shell being read as content.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.Pane);
        }

        private const double FlatRatio = 0.866d;

        private readonly Dictionary<Control, Size> _clipped = new Dictionary<Control, Size>();
        private readonly Dictionary<Control, Region> _regions = new Dictionary<Control, Region>();
        private readonly ChildSizes _sizes = new ChildSizes();
        private ThemeSubscription _themeSubscription;
        private int _columns;
        private int _rows;
        private Size _cellSize = Size.Empty;
        private int _gap = 4;
        private FluentHoneycombOrientation _orientation = FluentHoneycombOrientation.Horizontal;
        private bool _clipChildren;
        private Size _extent;

        public FluentHoneycombPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            Size = new Size(360, 260);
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

        /// <summary>Cells across the panel; 0 fits as many as the width allows.</summary>
        [DefaultValue(0)]
        [Category("Layout")]
        [Description("Cells across the panel; 0 fits as many as the width allows.")]
        public int Columns
        {
            get { return _columns; }
            set
            {
                _columns = Math.Max(0, value);
                PerformLayout();
            }
        }

        /// <summary>Cells down the panel; 0 fits as many as the height allows.</summary>
        [DefaultValue(0)]
        [Category("Layout")]
        [Description("Cells down the panel; 0 fits as many as the height allows.")]
        public int Rows
        {
            get { return _rows; }
            set
            {
                _rows = Math.Max(0, value);
                PerformLayout();
            }
        }

        /// <summary>
        /// Cell size; empty takes the largest child. Only the shape of the hexagon is fixed by the
        /// orientation, so a mismatched pair simply stretches the cell.
        /// </summary>
        [DefaultValue(typeof(Size), "")]
        [Category("Layout")]
        [Description("Cell size; empty takes the largest child.")]
        public Size CellSize
        {
            get { return _cellSize; }
            set
            {
                _cellSize = new Size(Math.Max(0, value.Width), Math.Max(0, value.Height));
                PerformLayout();
            }
        }

        /// <summary>Space kept between neighbouring cells.</summary>
        [DefaultValue(4)]
        [Category("Layout")]
        [Description("Space kept between neighbouring cells.")]
        public int Gap
        {
            get { return _gap; }
            set
            {
                _gap = Math.Max(0, value);
                PerformLayout();
            }
        }

        [DefaultValue(FluentHoneycombOrientation.Horizontal)]
        [Category("Layout")]
        [Description("Which way the comb staggers its cells.")]
        public FluentHoneycombOrientation Orientation
        {
            get { return _orientation; }
            set
            {
                _orientation = value;

                // The clip cache is keyed on the cell size, and a cell of the same size takes a
                // different hexagon once the comb turns, so the cached cuts have to be forgotten.
                _clipped.Clear();
                PerformLayout();
            }
        }

        /// <summary>
        /// Cuts every child to the hexagon of its cell. Off leaves the children rectangular.
        /// </summary>
        [DefaultValue(false)]
        [Category("Fluent")]
        [Description("Cuts every child to the hexagon of its cell.")]
        public bool ClipChildren
        {
            get { return _clipChildren; }
            set
            {
                _clipChildren = value;
                PerformLayout();
            }
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            // Recorded before the child joins the collection: adding it can already run a layout pass,
            // and that pass stretches the child, which would then be remembered as its designed size.
            _sizes.Track(e.Control);
            base.OnControlAdded(e);
            PerformLayout();
        }

        protected override void OnControlRemoved(ControlEventArgs e)
        {
            _sizes.Untrack(e.Control);
            if (_clipped.Remove(e.Control))
            {
                // The pruning pass only walks the children still here, so a departing child would
                // otherwise keep the hexagon it was handed and re-clip whatever hosts it next.
                Hand(e.Control, null);
            }

            base.OnControlRemoved(e);
            PerformLayout();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int count = Controls.Count;
            if (count == 0)
            {
                SetExtent(Size.Empty);
                return;
            }

            _sizes.Prune();
            _sizes.Adopt(this);
            _sizes.Begin();
            try
            {
                Arrange(count);
            }
            finally
            {
                _sizes.End();
            }
        }

        private void Arrange(int count)
        {
            int cellWidth;
            int cellHeight;
            MeasureCells(count, out cellWidth, out cellHeight);
            bool horizontal = _orientation == FluentHoneycombOrientation.Horizontal;

            // The comb interlocks along one axis and stacks plainly along the other.
            int xStep = horizontal ? (int)Math.Round(cellWidth * 0.75d) + _gap : cellWidth + _gap;
            int yStep = horizontal ? cellHeight + _gap : (int)Math.Round(cellHeight * 0.75d) + _gap;
            Size area = ClientSize;
            int spanX = Math.Max(1, area.Width - Padding.Horizontal);
            int spanY = Math.Max(1, area.Height - Padding.Vertical);
            int autoColumns = Math.Max(1, (spanX - cellWidth) / xStep + 1);
            int autoRows = Math.Max(1, (spanY - cellHeight) / yStep + 1);
            int columns = _columns > 0 ? Math.Min(_columns, count) : autoColumns;
            int rows = _rows > 0 ? Math.Min(_rows, Ceil(count, columns)) : autoRows;
            if (_rows > 0 && _columns == 0)
            {
                rows = _rows;
                columns = Math.Max(1, Ceil(count, rows));
            }
            else if (horizontal && _columns > 0 && _rows == 0)
            {
                // The horizontal comb fills a column before starting the next one, so the requested
                // column count only reaches the placement through the column height.
                rows = Ceil(count, columns);
            }

            int right = 0;
            int bottom = 0;
            for (int i = 0; i < count; i++)
            {
                // Fill along the interlocking axis so a column (or row) of the comb stays together.
                // Past the requested tracks the comb simply keeps growing and the scroll extent covers it.
                int column = horizontal ? i / rows : i % columns;
                int row = horizontal ? i % rows : i / columns;
                int stagger = horizontal ? (column % 2) * yStep / 2 : (row % 2) * xStep / 2;
                var cell = new Rectangle(
                    Padding.Left + column * xStep + (horizontal ? 0 : stagger),
                    Padding.Top + row * yStep + (horizontal ? stagger : 0),
                    cellWidth,
                    cellHeight);
                Control child = Controls[i];
                child.Bounds = cell;
                ApplyClip(child, cell, horizontal);
                right = Math.Max(right, cell.Right);
                bottom = Math.Max(bottom, cell.Bottom);
            }

            PruneClipped();
            SetExtent(new Size(right + Padding.Right, bottom + Padding.Bottom));
        }

        private void SetExtent(Size extent)
        {
            if (extent == _extent)
            {
                return;
            }

            _extent = extent;
            if (AutoScroll)
            {
                AutoScrollMinSize = extent;
            }
        }

        private void MeasureCells(int count, out int cellWidth, out int cellHeight)
        {
            bool horizontal = _orientation == FluentHoneycombOrientation.Horizontal;
            int longSide = horizontal ? CellLong(_cellSize.Width, _cellSize.Height, FlatRatio)
                : CellLong(_cellSize.Height, _cellSize.Width, 1d / FlatRatio);
            if (longSide > 0)
            {
                cellWidth = horizontal ? longSide : (int)Math.Round(longSide * FlatRatio);
                cellHeight = horizontal ? (int)Math.Round(longSide * FlatRatio) : longSide;
                return;
            }

            int widest = 24;
            int tallest = 24;
            for (int i = 0; i < count; i++)
            {
                Control child = Controls[i];
                Size preferred = _sizes.Preferred(child);
                widest = Math.Max(widest, Math.Max(1, preferred.Width));
                tallest = Math.Max(tallest, Math.Max(1, preferred.Height));
            }

            cellWidth = widest;
            cellHeight = tallest;
        }

        /// <summary>The explicit long axis if given, else the one implied by the short axis.</summary>
        private static int CellLong(int longAxis, int shortAxis, double ratio)
        {
            if (longAxis > 0)
            {
                return longAxis;
            }

            return shortAxis > 0 ? (int)Math.Round(shortAxis / ratio) : 0;
        }

        private static int Ceil(int count, int perTrack)
        {
            return (count + perTrack - 1) / perTrack;
        }

        /// <summary>
        /// Traces the hexagon of a cell and, when clipping is on, hands it to the child window. The
        /// region is built around the child's own origin, so only the cell size matters to it.
        /// </summary>
        private void ApplyClip(Control child, Rectangle cell, bool horizontal)
        {
            Size applied;
            bool known = _clipped.TryGetValue(child, out applied);
            if (!_clipChildren)
            {
                if (known)
                {
                    _clipped.Remove(child);
                    Hand(child, null);
                }

                return;
            }

            if (known && applied == cell.Size)
            {
                return;
            }

            _clipped[child] = cell.Size;
            int width = Math.Max(1, cell.Width);
            int height = Math.Max(1, cell.Height);
            var local = new Rectangle(0, 0, width, height);
            Point[] corners = horizontal
                ? new[]
                {
                    new Point(local.X + width / 4, local.Y),
                    new Point(local.Right - width / 4, local.Y),
                    new Point(local.Right, local.Y + height / 2),
                    new Point(local.Right - width / 4, local.Bottom),
                    new Point(local.X + width / 4, local.Bottom),
                    new Point(local.X, local.Y + height / 2)
                }
                : new[]
                {
                    new Point(local.X + width / 2, local.Y),
                    new Point(local.Right, local.Y + height / 4),
                    new Point(local.Right, local.Bottom - height / 4),
                    new Point(local.X + width / 2, local.Bottom),
                    new Point(local.X, local.Bottom - height / 4),
                    new Point(local.X, local.Y + height / 4)
                };

            using (var path = new GraphicsPath())
            {
                path.AddPolygon(corners);
                Hand(child, new Region(path));
            }
        }

        /// <summary>
        /// Applies a region to a child and releases the hexagon this panel handed it earlier. The child
        /// keeps ownership of the region it is given, so it must not be disposed while still applied.
        /// </summary>
        private void Hand(Control child, Region next)
        {
            Region previous;
            if (_regions.TryGetValue(child, out previous))
            {
                _regions.Remove(child);
            }

            child.Region = next;
            if (!ReferenceEquals(previous, next))
            {
                previous?.Dispose();
            }
        }

        private void PruneClipped()
        {
            if (_clipped.Count == 0)
            {
                return;
            }

            var stale = new List<Control>();
            foreach (KeyValuePair<Control, Size> entry in _clipped)
            {
                if (entry.Key.IsDisposed || entry.Key.Parent != this)
                {
                    stale.Add(entry.Key);
                }
            }

            foreach (Control child in stale)
            {
                _clipped.Remove(child);
                Region region;
                if (_regions.TryGetValue(child, out region))
                {
                    _regions.Remove(child);
                    if (!child.IsDisposed)
                    {
                        child.Region = null;
                    }

                    region.Dispose();
                }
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
                _clipped.Clear();
                foreach (Region region in _regions.Values)
                {
                    region.Dispose();
                }

                _regions.Clear();
                _sizes.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

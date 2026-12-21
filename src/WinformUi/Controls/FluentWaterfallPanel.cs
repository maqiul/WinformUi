using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Which way a <see cref="FluentWaterfallPanel"/> grows.</summary>
    public enum FluentWaterfallOrientation
    {
        /// <summary>Fixed columns, each item dropping into the shortest one.</summary>
        Vertical,

        /// <summary>Fixed rows, each item joining the shortest one.</summary>
        Horizontal
    }

    /// <summary>
    /// Masonry panel: items keep their own height and always land in the shortest track, so a feed of
    /// mixed-size cards packs without holes. The panel reports the
    /// packed extent as its own minimum scroll size, so host it with AutoScroll on.
    /// </summary>
    [ToolboxItem(true)]
    public class FluentWaterfallPanel : Panel
    {
        /// <summary>A layout host is a pane, so its children are reached without the shell being read as content.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.Pane);
        }

        private ThemeSubscription _themeSubscription;
        private int _columns = 2;
        private int _gap = 6;
        private FluentWaterfallOrientation _orientation = FluentWaterfallOrientation.Vertical;
        private Size _extent;

        public FluentWaterfallPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            Size = new Size(420, 320);
            AutoScroll = true;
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

        /// <summary>Number of tracks packed in parallel.</summary>
        [DefaultValue(2)]
        [Category("Layout")]
        [Description("Number of tracks packed in parallel.")]
        public int Columns
        {
            get { return _columns; }
            set
            {
                _columns = Math.Max(1, value);
                PerformLayout();
            }
        }

        /// <summary>Space kept between neighbouring items and tracks.</summary>
        [DefaultValue(6)]
        [Category("Layout")]
        [Description("Space kept between neighbouring items and tracks.")]
        public int Gap
        {
            get { return _gap; }
            set
            {
                _gap = Math.Max(0, value);
                PerformLayout();
            }
        }

        [DefaultValue(FluentWaterfallOrientation.Vertical)]
        [Category("Layout")]
        [Description("Whether items pack into columns or into rows.")]
        public FluentWaterfallOrientation Orientation
        {
            get { return _orientation; }
            set
            {
                _orientation = value;
                PerformLayout();
            }
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int count = Controls.Count;
            if (count == 0)
            {
                // An emptied panel has to give its scroll extent back, or the bars stay sized for
                // children that are gone.
                SetExtent(Size.Empty);
                return;
            }

            bool vertical = _orientation == FluentWaterfallOrientation.Vertical;
            Size area = ClientSize;
            int span = Math.Max(1, (vertical ? area.Width : area.Height)
                - (vertical ? Padding.Horizontal : Padding.Vertical));
            int track = Math.Max(1, (span - _gap * (_columns - 1)) / _columns);
            int[] lengths = new int[_columns];
            int crossFar = 0;
            for (int i = 0; i < count; i++)
            {
                Control child = Controls[i];
                int shortest = Shortest(lengths);
                int along = MeasureAlong(child, track, vertical);
                int offset = lengths[shortest];
                int x = Padding.Left + (vertical ? shortest * (track + _gap) : offset);
                int y = Padding.Top + (vertical ? offset : shortest * (track + _gap));
                int across = MeasureAcross(child, track, vertical);
                var bounds = vertical
                    ? new Rectangle(x, y, across, along)
                    : new Rectangle(x, y, along, across);
                if (child.AutoSize)
                {
                    // Squeezing an auto-sizing card into the track only fights its own measurement.
                    child.Location = new Point(x, y);
                }
                else
                {
                    child.Bounds = bounds;
                }

                lengths[shortest] = offset + along + _gap;
                crossFar = Math.Max(crossFar, vertical ? bounds.Right : bounds.Bottom);
            }

            int far = 0;
            foreach (int length in lengths)
            {
                far = Math.Max(far, length);
            }

            Size extent = vertical
                ? new Size(crossFar + Padding.Right, far - _gap + Padding.Vertical)
                : new Size(far - _gap + Padding.Horizontal, crossFar + Padding.Bottom);
            SetExtent(extent);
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

        /// <summary>The track that has consumed the least space so far, which is where the next item goes.</summary>
        private static int Shortest(int[] lengths)
        {
            int best = 0;
            for (int i = 1; i < lengths.Length; i++)
            {
                if (lengths[i] < lengths[best])
                {
                    best = i;
                }
            }

            return best;
        }

        /// <summary>
        /// How far an item reaches across its track. A fixed item is stretched to the track; an
        /// auto-sizing one keeps its own measurement so it is never squeezed below what it reports.
        /// </summary>
        private static int MeasureAcross(Control child, int track, bool vertical)
        {
            if (!child.AutoSize)
            {
                return track;
            }

            Size preferred = child.GetPreferredSize(Size.Empty);
            return Math.Max(1, vertical ? preferred.Width : preferred.Height);
        }

        /// <summary>
        /// How far an item reaches along its track. An auto-sizing child is measured inside the track
        /// thickness so wrapping text gives a realistic extent; a fixed child simply reports its size.
        /// </summary>
        private static int MeasureAlong(Control child, int thickness, bool vertical)
        {
            if (child.AutoSize)
            {
                Size proposal = vertical ? new Size(thickness, int.MaxValue) : new Size(int.MaxValue, thickness);
                Size preferred = child.GetPreferredSize(proposal);
                int value = vertical ? preferred.Height : preferred.Width;
                return Math.Max(1, value);
            }

            return Math.Max(1, vertical ? child.Height : child.Width);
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

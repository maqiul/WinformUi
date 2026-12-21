using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Main axis of a <see cref="FluentFlexPanel"/>.</summary>
    public enum FluentFlexDirection
    {
        /// <summary>Items run left to right.</summary>
        Row,

        /// <summary>Items run top to bottom.</summary>
        Column,

        /// <summary>Items run right to left.</summary>
        RowReverse,

        /// <summary>Items run bottom to top.</summary>
        ColumnReverse
    }

    /// <summary>How a <see cref="FluentFlexPanel"/> distributes the free space along its main axis.</summary>
    public enum FluentFlexJustify
    {
        /// <summary>Items sit at the start, the leftover space stays at the end.</summary>
        Start,

        /// <summary>Items sit in the middle with the leftover space split in front and behind.</summary>
        Center,

        /// <summary>Items sit at the end, the leftover space stays at the start.</summary>
        End,

        /// <summary>Leftover space goes between the items, none at the ends.</summary>
        SpaceBetween,

        /// <summary>Leftover space surrounds every item, half of it at each end.</summary>
        SpaceAround,

        /// <summary>Leftover space is split into equal gaps, including both ends.</summary>
        SpaceEvenly
    }

    /// <summary>How a <see cref="FluentFlexPanel"/> places items across its lines.</summary>
    public enum FluentFlexAlign
    {
        /// <summary>Items sit at the start of the line.</summary>
        Start,

        /// <summary>Items sit in the middle of the line.</summary>
        Center,

        /// <summary>Items sit at the end of the line.</summary>
        End,

        /// <summary>Items grow to the full thickness of their line.</summary>
        Stretch
    }

    /// <summary>
    /// Flexbox panel: children flow along one axis, wrap into lines and get their leftover space
    /// distributed by rules rather than by coordinates. It is the panel to
    /// reach for a toolbar, a chip row or a card header where the content, not the designer, decides
    /// the widths.
    /// </summary>
    [ToolboxItem(true)]
    public class FluentFlexPanel : Panel
    {
        /// <summary>A layout host is a pane, so its children are reached without the shell being read as content.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.Pane);
        }

        private ThemeSubscription _themeSubscription;
        private readonly ChildSizes _sizes = new ChildSizes();
        private FluentFlexDirection _direction = FluentFlexDirection.Row;
        private FluentFlexJustify _justifyContent = FluentFlexJustify.Start;
        private FluentFlexAlign _alignItems = FluentFlexAlign.Stretch;
        private bool _wrap;
        private int _spacing = 6;
        private Size _extent;

        public FluentFlexPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            Size = new Size(420, 120);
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

        [DefaultValue(FluentFlexDirection.Row)]
        [Category("Layout")]
        [Description("Main axis the children flow along.")]
        public FluentFlexDirection Direction
        {
            get { return _direction; }
            set
            {
                _direction = value;
                PerformLayout();
            }
        }

        /// <summary>Whether a second line starts when the main axis runs out.</summary>
        [DefaultValue(false)]
        [Category("Layout")]
        [Description("Whether a second line starts when the main axis runs out.")]
        public bool Wrap
        {
            get { return _wrap; }
            set
            {
                _wrap = value;
                PerformLayout();
            }
        }

        [DefaultValue(FluentFlexJustify.Start)]
        [Category("Layout")]
        [Description("How the leftover space is shared along the main axis.")]
        public FluentFlexJustify JustifyContent
        {
            get { return _justifyContent; }
            set
            {
                _justifyContent = value;
                PerformLayout();
            }
        }

        [DefaultValue(FluentFlexAlign.Stretch)]
        [Category("Layout")]
        [Description("How children sit across their line.")]
        public FluentFlexAlign AlignItems
        {
            get { return _alignItems; }
            set
            {
                _alignItems = value;
                PerformLayout();
            }
        }

        /// <summary>Space kept between items and between wrapped lines.</summary>
        [DefaultValue(6)]
        [Category("Layout")]
        [Description("Space kept between items and between wrapped lines.")]
        public int Spacing
        {
            get { return _spacing; }
            set
            {
                _spacing = Math.Max(0, value);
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
            base.OnControlRemoved(e);
            PerformLayout();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int count = Controls.Count;
            if (count == 0)
            {
                // An emptied panel has to give its extent back, or the bars keep the size of the
                // children that are gone.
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
            bool horizontal = _direction == FluentFlexDirection.Row || _direction == FluentFlexDirection.RowReverse;
            Size area = ClientSize;
            int mainPadding = horizontal ? Padding.Horizontal : Padding.Vertical;
            int crossPadding = horizontal ? Padding.Vertical : Padding.Horizontal;
            int mainAvailable = Math.Max(1, (horizontal ? area.Width : area.Height) - mainPadding);
            int crossAvailable = Math.Max(1, (horizontal ? area.Height : area.Width) - crossPadding);

            int[] main = new int[count];
            int[] cross = new int[count];
            for (int i = 0; i < count; i++)
            {
                Control child = Controls[i];
                Size preferred = _sizes.Preferred(child);
                main[i] = Math.Max(1, horizontal ? preferred.Width : preferred.Height);
                cross[i] = Math.Max(1, horizontal ? preferred.Height : preferred.Width);
            }

            var lines = BuildLines(main, mainAvailable);
            int share = Math.Max(0, crossAvailable - _spacing * (lines.Count - 1)) / Math.Max(1, lines.Count);
            int crossUsed = 0;
            int mainFar = 0;
            foreach (List<int> line in lines)
            {
                int thickness = 0;
                foreach (int index in line)
                {
                    thickness = Math.Max(thickness, cross[index]);
                }

                int lineThickness = _alignItems == FluentFlexAlign.Stretch
                    ? Math.Max(thickness, share)
                    : thickness;
                Place(line, main, cross, mainAvailable, lineThickness, crossUsed, ref mainFar);
                crossUsed += lineThickness + _spacing;
            }

            int totalCross = Math.Max(0, crossUsed - _spacing);
            Size extent = horizontal
                ? new Size(mainFar + Padding.Horizontal, totalCross + Padding.Vertical)
                : new Size(totalCross + Padding.Horizontal, mainFar + Padding.Vertical);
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

        /// <summary>Groups the items into lines, honouring Wrap and the available main size.</summary>
        private List<List<int>> BuildLines(int[] main, int available)
        {
            var lines = new List<List<int>>();
            var current = new List<int>();
            int used = 0;
            for (int i = 0; i < main.Length; i++)
            {
                int added = current.Count == 0 ? main[i] : main[i] + _spacing;
                if (_wrap && current.Count > 0 && used + added > available)
                {
                    lines.Add(current);
                    current = new List<int>();
                    used = 0;
                    added = main[i];
                }

                current.Add(i);
                used += added;
            }

            if (current.Count > 0)
            {
                lines.Add(current);
            }

            return lines;
        }

        /// <summary>Writes the bounds of one line, mirrored when the direction runs backwards.</summary>
        private void Place(List<int> line, int[] main, int[] cross, int available, int thickness,
            int crossUsed, ref int mainFar)
        {
            bool horizontal = _direction == FluentFlexDirection.Row || _direction == FluentFlexDirection.RowReverse;
            bool reversed = _direction == FluentFlexDirection.RowReverse || _direction == FluentFlexDirection.ColumnReverse;
            int content = 0;
            foreach (int index in line)
            {
                content += main[index];
            }

            int gaps = Math.Max(0, line.Count - 1);
            content += _spacing * gaps;
            int extra = Math.Max(0, available - content);
            int lead;
            int stride;
            switch (_justifyContent)
            {
                case FluentFlexJustify.Center:
                    lead = extra / 2;
                    stride = _spacing;
                    break;
                case FluentFlexJustify.End:
                    lead = extra;
                    stride = _spacing;
                    break;
                case FluentFlexJustify.SpaceBetween:
                    lead = 0;
                    stride = _spacing + (gaps > 0 ? extra / gaps : 0);
                    break;
                case FluentFlexJustify.SpaceAround:
                    lead = gaps > 0 ? extra / (line.Count * 2) : extra / 2;
                    stride = _spacing + (gaps > 0 ? extra / line.Count : 0);
                    break;
                case FluentFlexJustify.SpaceEvenly:
                    lead = extra / (line.Count + 1);
                    stride = _spacing + (line.Count > 0 ? extra / (line.Count + 1) : 0);
                    break;
                default:
                    lead = 0;
                    stride = _spacing;
                    break;
            }

            int mainPad = horizontal ? Padding.Left : Padding.Top;
            int crossPad = horizontal ? Padding.Top : Padding.Left;
            // A reversed line mirrors inside the content box rather than the client box: anchoring on
            // the client edge pushes the leading items to negative coordinates no scroll can reach.
            int mirrorEdge = horizontal ? ClientSize.Width - Padding.Right : ClientSize.Height - Padding.Bottom;
            int mirrorSpan = Math.Max(mirrorEdge - mainPad, lead + content);
            int cursor = mainPad + lead;
            int far = lead;
            foreach (int index in line)
            {
                int along = main[index];
                int across = _alignItems == FluentFlexAlign.Stretch ? thickness : cross[index];
                int crossOffset = crossUsed;
                if (_alignItems == FluentFlexAlign.Center)
                {
                    crossOffset += (thickness - across) / 2;
                }
                else if (_alignItems == FluentFlexAlign.End)
                {
                    crossOffset += thickness - across;
                }

                int first = cursor;
                if (reversed)
                {
                    // Mirrored: the item that comes first in the collection sits furthest along.
                    first = mainPad + mirrorSpan - (cursor - mainPad) - along;
                }

                int second = crossOffset + crossPad;
                Control item = Controls[index];
                if (item.AutoSize)
                {
                    // An auto-sizing child keeps the size it measured; forcing the line thickness on it
                    // only makes the control resize itself back on the next layout pass.
                    item.Location = horizontal ? new Point(first, second) : new Point(second, first);
                }
                else
                {
                    item.Bounds = horizontal
                        ? new Rectangle(first, second, along, across)
                        : new Rectangle(second, first, across, along);
                }

                far = Math.Max(far, cursor - mainPad + along);
                cursor += along + stride;
            }

            mainFar = Math.Max(mainFar, far);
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
                _sizes.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

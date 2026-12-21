using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Where one edge of a child belongs inside a <see cref="FluentRelativePanel"/>. Start means the
    /// left or top side of the anchor, end the right or bottom side, on the axis being solved.
    /// </summary>
    public enum FluentRelativeAnchor
    {
        /// <summary>Unconstrained: the edge follows the other edge, or the child's own size.</summary>
        None = 0,

        /// <summary>The panel's near edge: its left side horizontally, top side vertically.</summary>
        PanelStart = 1,

        /// <summary>The panel's far edge: its right side horizontally, bottom side vertically.</summary>
        PanelEnd = 2,

        /// <summary>The referenced sibling's left or top edge.</summary>
        TargetStart = 3,

        /// <summary>The referenced sibling's right or bottom edge.</summary>
        TargetEnd = 4,

        /// <summary>The middle of the referenced sibling, or of the panel when there is none.</summary>
        Center = 5
    }

    /// <summary>
    /// One child's edges inside a <see cref="FluentRelativePanel"/>. Pin one edge and the child keeps
    /// its own size; pin both edges of an axis and it stretches across the gap; pin an edge to a
    /// sibling and it travels with that sibling on every resize. The shortcut methods
    /// (<see cref="RightOf"/>, <see cref="BetweenVertical"/> and friends) cover the usual relationships.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class FluentRelativePlacement
    {
        private readonly Action _changed;
        private Control _target;
        private Control _leftTarget;
        private Control _rightTarget;
        private Control _topTarget;
        private Control _bottomTarget;
        private FluentRelativeAnchor _left = FluentRelativeAnchor.PanelStart;
        private FluentRelativeAnchor _right = FluentRelativeAnchor.None;
        private FluentRelativeAnchor _top = FluentRelativeAnchor.PanelStart;
        private FluentRelativeAnchor _bottom = FluentRelativeAnchor.None;

        internal FluentRelativePlacement(Action changed)
        {
            _changed = changed;
        }

        /// <summary>The sibling every target anchor points at unless an edge overrides it.</summary>
        [DefaultValue(null)]
        [Category("Layout")]
        [Description("The sibling this child is measured against.")]
        [TypeConverter(typeof(ReferenceConverter))]
        [RefreshProperties(RefreshProperties.All)]
        public Control Target
        {
            get { return _target; }
            set
            {
                if (!ReferenceEquals(_target, value))
                {
                    _target = value;
                    Touch();
                }
            }
        }

        [DefaultValue(FluentRelativeAnchor.PanelStart)]
        [Category("Layout")]
        [Description("Which edge or sibling the child's left edge is pinned to.")]
        public FluentRelativeAnchor Left
        {
            get { return _left; }
            set
            {
                _left = value;
                Touch();
            }
        }

        [DefaultValue(FluentRelativeAnchor.None)]
        [Category("Layout")]
        [Description("Which edge or sibling the child's right edge is pinned to.")]
        public FluentRelativeAnchor Right
        {
            get { return _right; }
            set
            {
                _right = value;
                Touch();
            }
        }

        [DefaultValue(FluentRelativeAnchor.PanelStart)]
        [Category("Layout")]
        [Description("Which edge or sibling the child's top edge is pinned to.")]
        public FluentRelativeAnchor Top
        {
            get { return _top; }
            set
            {
                _top = value;
                Touch();
            }
        }

        [DefaultValue(FluentRelativeAnchor.None)]
        [Category("Layout")]
        [Description("Which edge or sibling the child's bottom edge is pinned to.")]
        public FluentRelativeAnchor Bottom
        {
            get { return _bottom; }
            set
            {
                _bottom = value;
                Touch();
            }
        }

        /// <summary>Per-edge siblings, for a child pinned between two others.</summary>
        [Browsable(false)]
        [DefaultValue(null)]
        public Control LeftTarget
        {
            get { return _leftTarget; }
            set
            {
                _leftTarget = value;
                Touch();
            }
        }

        [Browsable(false)]
        [DefaultValue(null)]
        public Control RightTarget
        {
            get { return _rightTarget; }
            set
            {
                _rightTarget = value;
                Touch();
            }
        }

        [Browsable(false)]
        [DefaultValue(null)]
        public Control TopTarget
        {
            get { return _topTarget; }
            set
            {
                _topTarget = value;
                Touch();
            }
        }

        [Browsable(false)]
        [DefaultValue(null)]
        public Control BottomTarget
        {
            get { return _bottomTarget; }
            set
            {
                _bottomTarget = value;
                Touch();
            }
        }

        /// <summary>Whether the child is stretched across the axis instead of keeping its own size.</summary>
        [Browsable(false)]
        public bool StretchesHorizontally
        {
            get { return Stretches(_left, _right); }
        }

        [Browsable(false)]
        public bool StretchesVertically
        {
            get { return Stretches(_top, _bottom); }
        }

        /// <summary>Sits to the right of <paramref name="neighbor"/>.</summary>
        public FluentRelativePlacement RightOf(Control neighbor)
        {
            Target = neighbor;
            Left = FluentRelativeAnchor.TargetEnd;
            Right = FluentRelativeAnchor.None;
            return this;
        }

        /// <summary>Sits to the left of <paramref name="neighbor"/>.</summary>
        public FluentRelativePlacement LeftOf(Control neighbor)
        {
            Target = neighbor;
            Right = FluentRelativeAnchor.TargetStart;
            Left = FluentRelativeAnchor.None;
            return this;
        }

        /// <summary>Sits below <paramref name="neighbor"/>.</summary>
        public FluentRelativePlacement Below(Control neighbor)
        {
            Target = neighbor;
            Top = FluentRelativeAnchor.TargetEnd;
            Bottom = FluentRelativeAnchor.None;
            return this;
        }

        /// <summary>Sits above <paramref name="neighbor"/>.</summary>
        public FluentRelativePlacement Above(Control neighbor)
        {
            Target = neighbor;
            Bottom = FluentRelativeAnchor.TargetStart;
            Top = FluentRelativeAnchor.None;
            return this;
        }

        /// <summary>Shares its left edge with <paramref name="neighbor"/>.</summary>
        public FluentRelativePlacement AlignLeftWith(Control neighbor)
        {
            Target = neighbor;
            Left = FluentRelativeAnchor.TargetStart;
            return this;
        }

        /// <summary>Shares its top edge with <paramref name="neighbor"/>.</summary>
        public FluentRelativePlacement AlignTopWith(Control neighbor)
        {
            Target = neighbor;
            Top = FluentRelativeAnchor.TargetStart;
            return this;
        }

        /// <summary>Shares its right edge with <paramref name="neighbor"/>.</summary>
        public FluentRelativePlacement AlignRightWith(Control neighbor)
        {
            Target = neighbor;
            Right = FluentRelativeAnchor.TargetEnd;
            Left = FluentRelativeAnchor.None;
            return this;
        }

        /// <summary>Shares its bottom edge with <paramref name="neighbor"/>.</summary>
        public FluentRelativePlacement AlignBottomWith(Control neighbor)
        {
            Target = neighbor;
            Bottom = FluentRelativeAnchor.TargetEnd;
            Top = FluentRelativeAnchor.None;
            return this;
        }

        /// <summary>Centres itself on <paramref name="neighbor"/>, or on the panel without one.</summary>
        public FluentRelativePlacement CenterOn(Control neighbor)
        {
            Target = neighbor;
            Left = FluentRelativeAnchor.Center;
            Right = FluentRelativeAnchor.None;
            Top = FluentRelativeAnchor.Center;
            Bottom = FluentRelativeAnchor.None;
            return this;
        }

        /// <summary>Pinned to the panel's right edge, the width left to the child.</summary>
        public FluentRelativePlacement PinRight()
        {
            Left = FluentRelativeAnchor.None;
            Right = FluentRelativeAnchor.PanelEnd;
            return this;
        }

        /// <summary>Pinned to the panel's bottom edge, the height left to the child.</summary>
        public FluentRelativePlacement PinBottom()
        {
            Top = FluentRelativeAnchor.None;
            Bottom = FluentRelativeAnchor.PanelEnd;
            return this;
        }

        /// <summary>Stretched from the panel's left edge to its right edge.</summary>
        public FluentRelativePlacement DockWidth()
        {
            Left = FluentRelativeAnchor.PanelStart;
            Right = FluentRelativeAnchor.PanelEnd;
            return this;
        }

        /// <summary>Stretched from the panel's top edge to its bottom edge.</summary>
        public FluentRelativePlacement DockHeight()
        {
            Top = FluentRelativeAnchor.PanelStart;
            Bottom = FluentRelativeAnchor.PanelEnd;
            return this;
        }

        /// <summary>Fills the panel in both axes.</summary>
        public FluentRelativePlacement Fill()
        {
            DockWidth();
            DockHeight();
            return this;
        }

        /// <summary>Stretched from the far edge of <paramref name="start"/> to the panel's far edge.</summary>
        public FluentRelativePlacement FillsFrom(Control start)
        {
            Target = start;
            Left = FluentRelativeAnchor.TargetEnd;
            Right = FluentRelativeAnchor.PanelEnd;
            return this;
        }

        /// <summary>Spans horizontally from one sibling to another.</summary>
        public FluentRelativePlacement BetweenHorizontal(Control start, Control end)
        {
            LeftTarget = start;
            Left = FluentRelativeAnchor.TargetEnd;
            RightTarget = end;
            Right = FluentRelativeAnchor.TargetStart;
            return this;
        }

        /// <summary>Spans vertically from one sibling to another.</summary>
        public FluentRelativePlacement BetweenVertical(Control above, Control below)
        {
            TopTarget = above;
            Top = FluentRelativeAnchor.TargetEnd;
            BottomTarget = below;
            Bottom = FluentRelativeAnchor.TargetStart;
            return this;
        }

        /// <summary>The sibling an edge is measured against, the primary target being the fallback.</summary>
        internal Control ResolveTarget(bool horizontal, bool startEdge, FluentRelativeAnchor anchor)
        {
            if (anchor != FluentRelativeAnchor.TargetStart && anchor != FluentRelativeAnchor.TargetEnd
                && anchor != FluentRelativeAnchor.Center)
            {
                return null;
            }

            Control edge = EdgeTarget(horizontal, startEdge);
            return edge ?? _target;
        }

        private Control EdgeTarget(bool horizontal, bool startEdge)
        {
            if (horizontal)
            {
                return startEdge ? _leftTarget : _rightTarget;
            }

            return startEdge ? _topTarget : _bottomTarget;
        }

        private static bool Stretches(FluentRelativeAnchor start, FluentRelativeAnchor end)
        {
            return start != FluentRelativeAnchor.None && end != FluentRelativeAnchor.None
                && start != FluentRelativeAnchor.Center && end != FluentRelativeAnchor.Center;
        }

        private void Touch()
        {
            if (_changed != null)
            {
                _changed();
            }
        }

        public override string ToString()
        {
            return "left " + _left + ", right " + _right + ", top " + _top + ", bottom " + _bottom;
        }
    }

    /// <summary>
    /// Layout panel where each child states where its edges belong instead of a coordinate pair: against
    /// the panel, against a sibling, or filling the gap between the two.
    /// It is what a form row, a toolbar with a stretching search box, or a card with a header, body and
    /// pinned footer wants without recomputing positions on every resize.
    /// </summary>
    [ToolboxItem(true)]
    public class FluentRelativePanel : Panel
    {
        /// <summary>A layout host is a pane, so its children are reached without the shell being read as content.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.Pane);
        }

        private const int Unset = int.MinValue;

        private readonly Dictionary<Control, FluentRelativePlacement> _placements =
            new Dictionary<Control, FluentRelativePlacement>();
        private readonly ChildSizes _sizes = new ChildSizes();
        private ThemeSubscription _themeSubscription;

        public FluentRelativePanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            Size = new Size(420, 240);
            Padding = new Padding(8);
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

        /// <summary>The constraints of a child, created with the panel defaults on first use.</summary>
        public FluentRelativePlacement GetPlacement(Control child)
        {
            if (child == null)
            {
                throw new ArgumentNullException("child");
            }

            FluentRelativePlacement placement;
            if (!_placements.TryGetValue(child, out placement))
            {
                placement = new FluentRelativePlacement(OnPlacementsChanged);
                _placements[child] = placement;
            }

            return placement;
        }

        /// <summary>Replaces the constraints of a child; null restores the defaults.</summary>
        public void SetPlacement(Control child, FluentRelativePlacement placement)
        {
            if (child == null)
            {
                throw new ArgumentNullException("child");
            }

            if (placement == null)
            {
                _placements.Remove(child);
            }
            else
            {
                _placements[child] = placement;
            }

            PerformLayout();
        }

        /// <summary>Forget a child's constraints, for code that re-parents without disposing.</summary>
        public void ClearPlacement(Control child)
        {
            if (child != null && _placements.Remove(child))
            {
                PerformLayout();
            }
        }

        private void OnPlacementsChanged()
        {
            PerformLayout();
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
            _placements.Remove(e.Control);
            base.OnControlRemoved(e);
            PerformLayout();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int count = Controls.Count;
            if (count == 0)
            {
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
            var rects = new Dictionary<Control, Rectangle>();
            var pending = new List<Control>();
            for (int i = 0; i < count; i++)
            {
                Queue(Controls[i], rects, pending);
            }

            // A child that leans on a sibling has to wait for that sibling to be placed.
            for (int pass = 0; pass < count && pending.Count > 0; pass++)
            {
                var waiting = new List<Control>();
                foreach (Control child in pending)
                {
                    Queue(child, rects, waiting);
                }

                if (waiting.Count == pending.Count)
                {
                    break;
                }

                pending = waiting;
            }

            foreach (Control child in pending)
            {
                // Either a cycle or a sibling that never got placed: park it at the origin.
                Size preferred = Preferred(child);
                child.Bounds = new Rectangle(Padding.Left, Padding.Top, preferred.Width, preferred.Height);
            }
        }

        /// <summary>Places the child once every sibling it references is already placed.</summary>
        private void Queue(Control child, Dictionary<Control, Rectangle> rects, List<Control> pending)
        {
            Rectangle solved;
            if (TrySolve(child, rects, out solved))
            {
                rects[child] = solved;
                child.Bounds = solved;
                return;
            }

            pending.Add(child);
        }

        private bool TrySolve(Control child, Dictionary<Control, Rectangle> rects, out Rectangle bounds)
        {
            bounds = Rectangle.Empty;
            FluentRelativePlacement placement;
            if (!_placements.TryGetValue(child, out placement))
            {
                placement = new FluentRelativePlacement(null);
            }

            if (Waits(placement, true, rects, child) || Waits(placement, false, rects, child))
            {
                return false;
            }

            Size preferred = Preferred(child);
            int x;
            int width;
            Solve(placement, true, rects, child, preferred.Width, out x, out width);

            int y;
            int height;
            Solve(placement, false, rects, child, preferred.Height, out y, out height);

            bounds = new Rectangle(x, y, width, height);
            return true;
        }

        /// <summary>Whether an axis still names a sibling that has not been placed.</summary>
        private static bool Waits(FluentRelativePlacement placement, bool horizontal,
            Dictionary<Control, Rectangle> rects, Control self)
        {
            return Waits(placement, horizontal, true, Edge(placement, horizontal, true), rects, self)
                || Waits(placement, horizontal, false, Edge(placement, horizontal, false), rects, self);
        }

        private static bool Waits(FluentRelativePlacement placement, bool horizontal, bool startEdge,
            FluentRelativeAnchor anchor, Dictionary<Control, Rectangle> rects, Control self)
        {
            Control reference = placement.ResolveTarget(horizontal, startEdge, anchor);
            if (reference == null || ReferenceEquals(reference, self))
            {
                return false;
            }

            return !rects.ContainsKey(reference);
        }

        private static FluentRelativeAnchor Edge(FluentRelativePlacement placement, bool horizontal, bool startEdge)
        {
            if (horizontal)
            {
                return startEdge ? placement.Left : placement.Right;
            }

            return startEdge ? placement.Top : placement.Bottom;
        }

        /// <summary>
        /// Solves one axis. The start edge reads a coordinate that the child reaches outward from by its
        /// own margin; two real anchors stretch the child between them, one anchor leaves it at its
        /// preferred size, and a centred anchor keeps the preferred size and ignores the other edge.
        /// </summary>
        private void Solve(FluentRelativePlacement placement, bool horizontal,
            Dictionary<Control, Rectangle> rects, Control child, int preferred, out int start, out int size)
        {
            int panelStart = horizontal ? Padding.Left : Padding.Top;
            int panelEnd = horizontal ? ClientSize.Width - Padding.Right : ClientSize.Height - Padding.Bottom;
            FluentRelativeAnchor startAnchor = Edge(placement, horizontal, true);
            FluentRelativeAnchor endAnchor = Edge(placement, horizontal, false);
            int before = EdgeValue(startAnchor, horizontal, true, placement, rects, child, panelStart, panelEnd, preferred);
            int after = EdgeValue(endAnchor, horizontal, false, placement, rects, child, panelStart, panelEnd, preferred);
            bool hasBefore = before != Unset;
            bool hasAfter = after != Unset;

            if (startAnchor == FluentRelativeAnchor.Center)
            {
                start = before;
                size = preferred;
            }
            else if (endAnchor == FluentRelativeAnchor.Center)
            {
                start = after - preferred;
                size = preferred;
            }
            else if (hasBefore && hasAfter)
            {
                start = before;
                size = Math.Max(1, after - before);
            }
            else if (hasBefore)
            {
                start = before;
                size = preferred;
            }
            else if (hasAfter)
            {
                start = after - preferred;
                size = preferred;
            }
            else
            {
                start = panelStart + (horizontal ? child.Margin.Left : child.Margin.Top);
                size = preferred;
            }
        }

        /// <summary>The coordinate an edge wants, or <see cref="Unset"/> when the edge is unconstrained.</summary>
        private int EdgeValue(FluentRelativeAnchor anchor, bool horizontal, bool startEdge,
            FluentRelativePlacement placement, Dictionary<Control, Rectangle> rects, Control child,
            int panelStart, int panelEnd, int preferred)
        {
            int margin = horizontal
                ? startEdge ? child.Margin.Left : child.Margin.Right
                : startEdge ? child.Margin.Top : child.Margin.Bottom;

            switch (anchor)
            {
                case FluentRelativeAnchor.PanelStart:
                    return Reach(panelStart, startEdge, margin);
                case FluentRelativeAnchor.PanelEnd:
                    return Reach(panelEnd, startEdge, margin);
                case FluentRelativeAnchor.TargetStart:
                case FluentRelativeAnchor.TargetEnd:
                {
                    Rectangle box;
                    if (!TryBox(placement, horizontal, startEdge, anchor, rects, out box))
                    {
                        return Unset;
                    }

                    int coordinate = horizontal
                        ? anchor == FluentRelativeAnchor.TargetStart ? box.Left : box.Right
                        : anchor == FluentRelativeAnchor.TargetStart ? box.Top : box.Bottom;
                    return Reach(coordinate, startEdge, margin);
                }
                case FluentRelativeAnchor.Center:
                {
                    Rectangle box;
                    int middle;
                    if (!TryBox(placement, horizontal, startEdge, anchor, rects, out box))
                    {
                        middle = (panelStart + panelEnd) / 2;
                    }
                    else
                    {
                        middle = horizontal ? box.Left + box.Width / 2 : box.Top + box.Height / 2;
                    }

                    return startEdge ? middle - preferred / 2 : middle + preferred / 2;
                }
                default:
                    return Unset;
            }
        }

        /// <summary>Steps a coordinate outward from the anchor by the child's own margin.</summary>
        private static int Reach(int coordinate, bool startEdge, int margin)
        {
            return startEdge ? coordinate + margin : coordinate - margin;
        }

        private static bool TryBox(FluentRelativePlacement placement, bool horizontal, bool startEdge,
            FluentRelativeAnchor anchor, Dictionary<Control, Rectangle> rects, out Rectangle box)
        {
            box = Rectangle.Empty;
            Control reference = placement.ResolveTarget(horizontal, startEdge, anchor);
            if (reference == null)
            {
                return false;
            }

            return rects.TryGetValue(reference, out box);
        }

        private Size Preferred(Control child)
        {
            return _sizes.Preferred(child);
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
                _placements.Clear();
                _sizes.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

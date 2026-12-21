using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>A single page inside a <see cref="FluentTabView"/>.</summary>
    [ToolboxItem(false)]
    public class FluentTabViewPage : Panel
    {
        /// <summary>Reports as one tab page.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.PageTab);
        }

        private SymbolRegular _icon = SymbolRegular.Empty;
        private bool _isClosable = true;

        public FluentTabViewPage()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = "Tab";
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            TabView?.LayoutTabs();
            TabView?.Invalidate();
        }

        [Category("Appearance")]
        [DefaultValue(SymbolRegular.Empty)]
        [Description("Symbol drawn before the tab caption.")]
        public SymbolRegular Icon
        {
            get { return _icon; }
            set
            {
                _icon = value;
                TabView?.Invalidate();
            }
        }

        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Whether the tab offers its own close button.")]
        public bool IsClosable
        {
            get { return _isClosable; }
            set
            {
                _isClosable = value;
                TabView?.LayoutTabs();
                TabView?.Invalidate();
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal FluentTabView TabView
        {
            get { return Parent as FluentTabView; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x02000000; // WS_CLIPCHILDREN
                return cp;
            }
        }
    }

    /// <summary>Cancel-aware event args for adding a tab.</summary>
    public class TabViewTabAddingEventArgs : CancelEventArgs
    {
        public TabViewTabAddingEventArgs(FluentTabViewPage page)
        {
            Page = page;
        }

        [Description("The page that is about to get a tab.")]
        public FluentTabViewPage Page { get; internal set; }
    }

    /// <summary>Cancel-aware event args for closing a tab.</summary>
    public class TabViewTabClosingEventArgs : CancelEventArgs
    {
        public TabViewTabClosingEventArgs(FluentTabViewPage page)
        {
            Page = page;
        }

        [Description("The page whose tab is being closed.")]
        public FluentTabViewPage Page { get; internal set; }
    }

    /// <summary>
    /// The pages of a <see cref="FluentTabView"/>. Every mutation goes through the tab view,
    /// so a page added here becomes a child of the control and a page removed stops being one.
    /// </summary>
    public class FluentTabViewPageCollection : Collection<FluentTabViewPage>, IList
    {
        private readonly FluentTabView _owner;
        private int _rawDepth;

        internal FluentTabViewPageCollection(FluentTabView owner)
        {
            _owner = owner;
        }

        protected override void InsertItem(int index, FluentTabViewPage item)
        {
            if (_rawDepth > 0)
            {
                base.InsertItem(index, item);
                return;
            }

            _owner.AttachPage(index, item);
        }

        protected override void RemoveItem(int index)
        {
            if (_rawDepth > 0)
            {
                base.RemoveItem(index);
                return;
            }

            _owner.DetachPage(index);
        }

        protected override void SetItem(int index, FluentTabViewPage item)
        {
            if (ReferenceEquals(this[index], item))
            {
                return;
            }

            _owner.DetachPage(index);
            _owner.AttachPage(index, item);
        }

        protected override void ClearItems()
        {
            for (int i = Count - 1; i >= 0; i--)
            {
                _owner.DetachPage(i);
            }
        }

        /// <summary>Reorders without detaching: the page stays a child the whole time.</summary>
        internal void Move(int from, int to)
        {
            if (from == to)
            {
                return;
            }

            FluentTabViewPage page = base[from];
            RemoveRaw(from);
            InsertRaw(to, page);
        }

        // Collection<T> has no storage-only hook: base.Insert still dispatches through the virtual
        // InsertItem, so the owner's own edits are bracketed by this counter to reach the list
        // without re-entering AttachPage.
        internal void InsertRaw(int index, FluentTabViewPage page)
        {
            _rawDepth++;
            try
            {
                base.Insert(index, page);
            }
            finally
            {
                _rawDepth--;
            }
        }

        internal void RemoveRaw(int index)
        {
            _rawDepth++;
            try
            {
                base.RemoveAt(index);
            }
            finally
            {
                _rawDepth--;
            }
        }

        internal FluentTabViewPage PageAt(int index)
        {
            return base[index];
        }

        private FluentTabViewPage Cast(object value)
        {
            var page = value as FluentTabViewPage;
            if (page == null)
            {
                throw new ArgumentException("A tab entry has to be a FluentTabViewPage.", "value");
            }

            return page;
        }

        // Collection<T> implements the non-generic IList explicitly and non-virtually, and the
        // designer's collection editor drives the list through exactly that interface. Without
        // re-implementing it here, an editor-inserted page would land in the list but never be
        // parented to the control, so it would show up as a tab with no content.
        int IList.Add(object value)
        {
            return _owner.AttachPage(Count, Cast(value));
        }

        void IList.Clear()
        {
            Clear();
        }

        bool IList.Contains(object value)
        {
            return value is FluentTabViewPage && Contains((FluentTabViewPage)value);
        }

        void ICollection.CopyTo(Array array, int index)
        {
            ((Collection<FluentTabViewPage>)this).CopyTo((FluentTabViewPage[])array, index);
        }

        int IList.IndexOf(object value)
        {
            return value is FluentTabViewPage ? IndexOf((FluentTabViewPage)value) : -1;
        }

        void IList.Insert(int index, object value)
        {
            _owner.AttachPage(index, Cast(value));
        }

        bool IList.IsFixedSize
        {
            get { return false; }
        }

        bool IList.IsReadOnly
        {
            get { return false; }
        }

        object IList.this[int index]
        {
            get { return PageAt(index); }
            set { this[index] = Cast(value); }
        }

        void IList.Remove(object value)
        {
            if (value is FluentTabViewPage)
            {
                Remove((FluentTabViewPage)value);
            }
        }

        void IList.RemoveAt(int index)
        {
            RemoveAt(index);
        }

        int ICollection.Count
        {
            get { return Count; }
        }

        bool ICollection.IsSynchronized
        {
            get { return false; }
        }

        object ICollection.SyncRoot
        {
            get { return this; }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            // Casting to IEnumerable would land back on this method: re-implementing the
            // interface redirects the whole interface map to the most-derived implementation.
            return ((Collection<FluentTabViewPage>)this).GetEnumerator();
        }
    }

    /// <summary>
    /// Fluent browser-style tab view: closable tabs with hover-revealed buttons,
    /// an optional add button, drag-to-reorder, wrapping tab rows and themed content
    /// borders. Pages host real controls like a TabControl.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SelectedIndexChanged")]
    public class FluentTabView : FluentControlBase
    {
        /// <summary>Reports as a tab strip.</summary>
        protected override AccessibleRole DefaultAccessibleRole => AccessibleRole.PageTabList;

        private const int MaximumCachedBrushes = 64;

        private readonly FluentTabViewPageCollection _pages;
        private readonly List<Rectangle> _tabRects = new List<Rectangle>();
        private readonly List<Rectangle> _closeRects = new List<Rectangle>();
        private int _selected = -1;
        private bool _canReorderTabs = true;
        private bool _canAddTabs = true;
        private bool _addHovered;
        private bool _addPressed;
        private Rectangle _addRect;
        private int _hoveredTab = -1;
        private int _pressedTab = -1;
        private bool _reorderArmed;
        private bool _reordering;
        private Point _dragStart;
        private Rectangle _stripBounds;
        private int _tabHeight = 36;

        // A strip edit re-runs layout, so the scratch surface for text metrics is held for the control.
        private Bitmap _measureCanvas;
        private Graphics _measureGraphics;
        private readonly StringFormat _tabFormat = new StringFormat(StringFormatFlags.NoWrap)
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter
        };
        private readonly Dictionary<int, SolidBrush> _brushes = new Dictionary<int, SolidBrush>();
        private Pen _dividerPen;

        public FluentTabView()
        {
            Size = new Size(400, 240);
            SetStyle(ControlStyles.ContainerControl, true);
            _pages = new FluentTabViewPageCollection(this);
        }

        /// <summary>
        /// The tab pages. Adding a page parents it to the control; removing one detaches it.
        /// <see cref="CloseTab"/> is the removing path that still honors the cancelable
        /// <see cref="TabClosing"/> event.
        /// </summary>
        [Category("Appearance")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Description("The pages, one tab each; adding a page parents it to the control.")]
        public FluentTabViewPageCollection Pages => _pages;

        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Whether dragging a tab moves it along the strip.")]
        public bool CanReorderTabs
        {
            get { return _canReorderTabs; }
            set { _canReorderTabs = value; }
        }

        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Whether the strip offers the add button.")]
        public bool CanAddTabs
        {
            get { return _canAddTabs; }
            set
            {
                _canAddTabs = value;
                LayoutTabs();
                Invalidate();
            }
        }

        [Category("Appearance")]
        [DefaultValue(36)]
        [Description("Height of the tab row, in device pixels, with a 24 pixel floor.")]
        public int TabHeight
        {
            get { return _tabHeight; }
            set
            {
                _tabHeight = Math.Max(24, value);
                LayoutTabs();
                Invalidate();
            }
        }

        [Category("Behavior")]
        [DefaultValue(-1)]
        [Description("Position of the selected tab; -1 selects none.")]
        public int SelectedIndex
        {
            get { return _selected; }
            set
            {
                int clamped = value < -1 || value >= _pages.Count ? -1 : value;
                if (_selected == clamped)
                {
                    return;
                }

                _selected = clamped;
                ShowSelectedPage();
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentTabViewPage SelectedPage
        {
            get { return _selected >= 0 && _selected < _pages.Count ? _pages[_selected] : null; }
            set { SelectedIndex = value == null ? -1 : _pages.IndexOf(value); }
        }

        public event EventHandler SelectedIndexChanged;
        public event EventHandler<TabViewTabAddingEventArgs> TabAdding;
        public event EventHandler<TabViewTabClosingEventArgs> TabClosing;

        protected virtual void OnTabAdding(TabViewTabAddingEventArgs e)
        {
            TabAdding?.Invoke(this, e);
        }

        protected virtual void OnTabClosing(TabViewTabClosingEventArgs e)
        {
            TabClosing?.Invoke(this, e);
        }

        /// <summary>
        /// Adds a tab. With no page, a default one is created; TabAdding can cancel
        /// the operation or replace/supply the page. The added tab becomes selected.
        /// </summary>
        public FluentTabViewPage AddTab(FluentTabViewPage page = null, string title = null)
        {
            var e = new TabViewTabAddingEventArgs(page);
            OnTabAdding(e);
            if (e.Cancel)
            {
                return null;
            }

            FluentTabViewPage target = e.Page;
            if (target == null)
            {
                target = new FluentTabViewPage { Text = title ?? "Tab " + (_pages.Count + 1) };
                e.Page = target;
            }

            AddPage(target, title);
            SelectedIndex = _pages.Count - 1;
            return target;
        }

        /// <summary>Registers a page with the strip without going through TabAdding.</summary>
        public void AddPage(FluentTabViewPage page, string title = null)
        {
            if (page == null || _pages.Contains(page))
            {
                return;
            }

            if (title != null)
            {
                page.Text = title;
            }

            _pages.Add(page);
        }

        /// <summary>The one path that puts a page into the list and onto the control.</summary>
        internal int AttachPage(int index, FluentTabViewPage page)
        {
            if (page == null)
            {
                throw new ArgumentNullException("page");
            }

            if (index < 0 || index > _pages.Count)
            {
                throw new ArgumentOutOfRangeException("index");
            }

            int existing = _pages.IndexOf(page);
            if (existing >= 0)
            {
                return existing;
            }

            _pages.InsertRaw(index, page);
            page.Visible = false;
            Controls.Add(page);
            LayoutTabs();
            if (_selected < 0)
            {
                SelectedIndex = 0;
            }

            Invalidate();
            return index;
        }

        /// <summary>The one path that takes a page out of the list and off the control.</summary>
        internal void DetachPage(int index)
        {
            FluentTabViewPage page = _pages.PageAt(index);
            FluentTabViewPage before = SelectedPage;
            _pages.RemoveRaw(index);
            Controls.Remove(page);
            if (_selected == index)
            {
                // Assigning the field rather than the property: the neighbouring page can land on
                // the very index the closing held, and the property reads that as no change at all,
                // which would leave the body showing a page that was just taken out.
                _selected = _pages.Count == 0 ? -1 : Math.Min(index, _pages.Count - 1);
                ShowSelectedPage();
                Invalidate();
                if (!ReferenceEquals(before, SelectedPage))
                {
                    SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
                }
            }
            else if (_selected > index)
            {
                _selected--;
            }

            LayoutTabs();
            Invalidate();
        }

        /// <summary>Removes a tab from the strip; raises TabClosing and honors Cancel.</summary>
        public bool CloseTab(FluentTabViewPage page)
        {
            if (page == null || !_pages.Contains(page))
            {
                return false;
            }

            var e = new TabViewTabClosingEventArgs(page);
            OnTabClosing(e);
            if (e.Cancel)
            {
                return false;
            }

            _pages.Remove(page);
            return true;
        }

        internal void LayoutTabs()
        {
            _tabRects.Clear();
            _closeRects.Clear();
            if (!IsHandleCreated)
            {
                return;
            }

            int rowHeight = Scale(TabHeight);
            int x = Scale(4);
            int y = Scale(4);
            int rightReserve = CanAddTabs ? Scale(36) + Scale(4) : Scale(4);
            int maxRight = Width - rightReserve;

            Graphics mg = MeasureSurface();
            Font font = FluentTypography.Body;
            for (int i = 0; i < _pages.Count; i++)
            {
                FluentTabViewPage page = _pages[i];
                Size text = Size.Round(mg.MeasureString(page.Text ?? string.Empty, font));
                int width = Scale(12);
                if (page.Icon != SymbolRegular.Empty)
                {
                    width += Scale(16) + Scale(4);
                }

                width += Math.Max(Scale(48), text.Width) + Scale(4);
                if (page.IsClosable)
                {
                    width += Scale(24);
                }

                if (x > Scale(4) && x + width > maxRight)
                {
                    x = Scale(4);
                    y += rowHeight;
                }

                _tabRects.Add(new Rectangle(x, y, width, rowHeight - Scale(2)));
                int closeLeft = x + width - Scale(24);
                _closeRects.Add(new Rectangle(closeLeft, y + (rowHeight - Scale(2) - Scale(20)) / 2, Scale(20), Scale(20)));
                x += width + Scale(1);
            }

            int stripBottom = _pages.Count == 0 ? y : y + rowHeight;
            _stripBounds = new Rectangle(0, 0, Width, stripBottom);
            _addRect = CanAddTabs
                ? new Rectangle(Width - Scale(36) - Scale(4), Scale(4), Scale(36), Scale(36))
                : Rectangle.Empty;

            LayoutPages(stripBottom);
        }

        private Graphics MeasureSurface()
        {
            if (_measureGraphics == null)
            {
                _measureCanvas = new Bitmap(1, 1);
                _measureGraphics = Graphics.FromImage(_measureCanvas);
                FluentGraphics.SetupGraphics(_measureGraphics);
            }

            return _measureGraphics;
        }

        private SolidBrush BrushFor(Color color)
        {
            int key = color.ToArgb();
            SolidBrush brush;
            if (_brushes.TryGetValue(key, out brush))
            {
                return brush;
            }

            brush = new SolidBrush(color);
            _brushes[key] = brush;
            return brush;
        }

        private Pen CachedPen(ref Pen slot, Color color, float width)
        {
            if (slot != null && slot.Color.ToArgb() == color.ToArgb() && slot.Width == width)
            {
                return slot;
            }

            Pen previous = slot;
            slot = new Pen(color, width);
            if (previous != null)
            {
                previous.Dispose();
            }

            return slot;
        }

        private void ClearBrushes()
        {
            foreach (SolidBrush cached in _brushes.Values)
            {
                cached.Dispose();
            }

            _brushes.Clear();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ClearBrushes();
                _tabFormat.Dispose();
                _dividerPen?.Dispose();
                _measureGraphics?.Dispose();
                _measureGraphics = null;
                _measureCanvas?.Dispose();
                _measureCanvas = null;
            }

            base.Dispose(disposing);
        }

        private void LayoutPages(int stripBottom)
        {
            var content = new Rectangle(Scale(1), stripBottom + Scale(1),
                Math.Max(0, Width - Scale(2)), Math.Max(0, Height - stripBottom - Scale(3)));
            foreach (FluentTabViewPage page in _pages)
            {
                if (page.Visible)
                {
                    page.Bounds = content;
                }
            }
        }

        private void ShowSelectedPage()
        {
            for (int i = 0; i < _pages.Count; i++)
            {
                _pages[i].Visible = i == _selected;
                if (i == _selected)
                {
                    LayoutPages(_stripBounds.Bottom);
                }
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutTabs();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            LayoutTabs();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            LayoutTabs();
            ShowSelectedPage();
            ApplyTabTheme();
        }

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            ApplyTabTheme();
        }

        private void ApplyTabTheme()
        {
            foreach (FluentTabViewPage page in _pages)
            {
                page.BackColor = Color.Transparent;
            }

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ControlHelper.PaintFullBackground(this, g);
            FluentGraphics.SetupGraphics(g);

            // Retiring the table between paints keeps a churning palette bounded without disposing a live brush.
            if (_brushes.Count > MaximumCachedBrushes)
            {
                ClearBrushes();
            }

            // Unselected tabs first, then the selected one so its border overlaps neighbors.
            for (int i = 0; i < _tabRects.Count; i++)
            {
                if (i != _selected)
                {
                    PaintTab(g, i, false);
                }
            }

            if (_selected >= 0 && _selected < _tabRects.Count)
            {
                PaintTab(g, _selected, true);
            }

            if (CanAddTabs)
            {
                PaintAddButton(g);
            }

            // Content border: 1px hairline with bottom corners rounded.
            var bounds = new RectangleF(_stripBounds.Right - _stripBounds.Width + 0.5f, _stripBounds.Bottom + 0.5f,
                Width - 1f, Height - _stripBounds.Bottom - 1f);
            using (var path = RoundedContentPath(bounds))
            {
                g.DrawPath(CachedPen(ref _dividerPen, Palette.DividerStrokeDefault, 1f), path);
            }
        }

        private System.Drawing.Drawing2D.GraphicsPath RoundedContentPath(RectangleF bounds)
        {
            float radius = FluentGraphics.ControlCornerRadius;
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.StartFigure();
            path.AddLine(bounds.X, bounds.Y, bounds.Right, bounds.Y);
            path.AddArc(bounds.Right - radius * 2, bounds.Bottom - radius * 2, radius * 2, radius * 2, 0, 90);
            path.AddLine(bounds.X + radius, bounds.Bottom, bounds.X, bounds.Bottom);
            path.AddArc(bounds.X, bounds.Bottom - radius * 2, radius * 2, radius * 2, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void PaintTab(Graphics g, int index, bool selected)
        {
            if (index >= _pages.Count)
            {
                return;
            }

            FluentTabViewPage page = _pages[index];
            Rectangle rect = _tabRects[index];
            var bounds = new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1f, rect.Height);
            float radius = Scale(8);

            Color fill;
            Color textColor;
            if (selected)
            {
                fill = ControlHelper.BlendOverParent(this, Palette.ControlFillDefault);
                textColor = Palette.TextFillPrimary;
            }
            else
            {
                bool hovered = index == _hoveredTab;
                fill = hovered ? ControlHelper.BlendOverParent(this, Palette.SubtleFillSecondary) : Color.Transparent;
                textColor = index == _pressedTab ? Palette.TextFillSecondary : Palette.TextFillPrimary;
            }

            using (var path = TopRoundedPath(bounds, radius))
            {
                if (fill.A > 0 && fill != Color.Transparent)
                {
                    g.FillPath(BrushFor(fill), path);
                }

                if (selected)
                {
                    g.DrawPath(CachedPen(ref _dividerPen, Palette.DividerStrokeDefault, 1f), path);
                    g.FillRectangle(BrushFor(Palette.SystemAccentColorPrimary),
                        bounds.X + radius, bounds.Y - 0.5f, bounds.Width - radius * 2, Scale(2));
                }
            }

            float x = rect.X + Scale(6);
            if (page.Icon != SymbolRegular.Empty)
            {
                FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)page.Icon), FluentTypography.IconRegular(9f),
                    selected ? textColor : Palette.TextFillSecondary,
                    new RectangleF(x, rect.Y + (rect.Height - Scale(16)) / 2f, Scale(16), Scale(16)));
                x += Scale(16) + Scale(4);
            }

            var textRect = new RectangleF(x, rect.Y, rect.Right - (page.IsClosable ? Scale(24) : Scale(6)) - x, rect.Height);
            FluentGraphics.DrawText(g, page.Text, FluentTypography.Body,
                Enabled ? textColor : Palette.TextFillDisabled, textRect, _tabFormat);

            if (page.IsClosable)
            {
                bool hot = index == _hoveredTab || index == _pressedTab;
                Rectangle close = _closeRects[index];
                if (hot)
                {
                    var box = new RectangleF(close.X, close.Y, close.Width, close.Height);
                    Color buttonFill = index == _pressedTab
                        ? ControlHelper.BlendOverParent(this, Palette.SubtleFillTertiary)
                        : ControlHelper.BlendOverParent(this, Palette.SubtleFillSecondary);
                    FluentGraphics.FillRoundedRect(g, BrushFor(buttonFill), box, Scale(4));
                }

                FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph(0xE711), FluentTypography.Icon(8f),
                    hot ? Palette.TextFillPrimary : Palette.TextFillSecondary,
                    new RectangleF(close.X, close.Y, close.Width, close.Height));
            }
        }

        private System.Drawing.Drawing2D.GraphicsPath TopRoundedPath(RectangleF bounds, float radius)
        {
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.StartFigure();
            path.AddArc(bounds.X, bounds.Y, radius * 2, radius * 2, 180, 90);
            path.AddArc(bounds.Right - radius * 2, bounds.Y, radius * 2, radius * 2, 270, 90);
            path.AddLine(bounds.Right, bounds.Bottom + 1, bounds.X, bounds.Bottom + 1);
            path.CloseFigure();
            return path;
        }

        private void PaintAddButton(Graphics g)
        {
            if (_addRect.Width == 0)
            {
                return;
            }

            var bounds = new RectangleF(_addRect.X, _addRect.Y, _addRect.Width, _addRect.Height);
            if (_addHovered || _addPressed)
            {
                Color fill = _addPressed
                    ? ControlHelper.BlendOverParent(this, Palette.SubtleFillTertiary)
                    : ControlHelper.BlendOverParent(this, Palette.SubtleFillSecondary);
                FluentGraphics.FillRoundedRect(g, BrushFor(fill), bounds, Scale(4));
            }

            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph(0xE710), FluentTypography.IconRegular(12f),
                Palette.TextFillPrimary, bounds);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int tab = HitTestTab(e.Location);
            bool add = CanAddTabs && _addRect.Contains(e.Location);
            if (tab != _hoveredTab || add != _addHovered)
            {
                _hoveredTab = tab;
                _addHovered = add;
                Invalidate();
            }

            if (_reorderArmed && !_reordering && _pressedTab >= 0 &&
                Math.Abs(e.X - _dragStart.X) + Math.Abs(e.Y - _dragStart.Y) > SystemInformation.DragSize.Width)
            {
                _reordering = true;
            }

            if (_reordering && CanReorderTabs && tab >= 0 && tab != _pressedTab && tab < _pages.Count)
            {
                MoveTab(_pressedTab, tab);
                _pressedTab = tab;
            }
        }

        private void MoveTab(int from, int to)
        {
            FluentTabViewPage selectedPage = SelectedPage;
            _pages.Move(from, to);
            _selected = _pages.IndexOf(selectedPage);
            LayoutTabs();
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (CanAddTabs && _addRect.Contains(e.Location))
            {
                Capture = true;
                _addPressed = true;
                Invalidate();
                return;
            }

            int tab = HitTestTab(e.Location);
            if (tab < 0)
            {
                return;
            }

            if (_pages[tab].IsClosable && _closeRects[tab].Contains(e.Location))
            {
                CloseTab(_pages[tab]);
                return;
            }

            // Reordering drags the tab outside the strip, and a release made anywhere else still has
            // to clear the pressed state.
            Capture = true;
            _pressedTab = tab;
            _reorderArmed = CanReorderTabs;
            _dragStart = e.Location;
            SelectedIndex = tab;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_addPressed)
            {
                _addPressed = false;
                if (_addRect.Contains(e.Location))
                {
                    AddTab();
                }

                Invalidate();
            }

            _pressedTab = -1;
            _reorderArmed = false;
            _reordering = false;
            Capture = false;
            Invalidate();
        }

        /// <summary>
        /// A capture taken away mid-drag never delivers the release, so the pressed tab and an
        /// unfinished reorder are cleared here instead.
        /// </summary>
        protected override void OnCaptureLost()
        {
            if (_pressedTab < 0 && !_addPressed && !_reordering)
            {
                return;
            }

            _pressedTab = -1;
            _addPressed = false;
            _reorderArmed = false;
            _reordering = false;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoveredTab = -1;
            _addHovered = false;
            Invalidate();
        }

        private int HitTestTab(Point pt)
        {
            for (int i = 0; i < _tabRects.Count; i++)
            {
                if (_tabRects[i].Contains(pt))
                {
                    return i;
                }
            }

            return -1;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right)
            {
                return true;
            }

            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left && _selected > 0)
            {
                SelectedIndex = _selected - 1;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Right && _selected < _pages.Count - 1)
            {
                SelectedIndex = _selected + 1;
                e.Handled = true;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Node state of a <see cref="FluentTimelineItem"/>, which decides how the dot is colored.</summary>
    public enum FluentTimelineState
    {
        /// <summary>A plain event: a grey dot.</summary>
        Default,

        /// <summary>The step in progress: an accent dot wearing a halo.</summary>
        Current,

        /// <summary>A finished step: a green dot.</summary>
        Done,

        /// <summary>A rejected or failed step: a red dot.</summary>
        Failed
    }

    /// <summary>Whether an item draws the connector below itself, or leaves that to the timeline.</summary>
    public enum FluentConnectorMode
    {
        /// <summary>Follow the <see cref="FluentTimeline.ShowConnector"/> of the owning timeline.</summary>
        Inherit,

        /// <summary>Always draw the connector, whatever the timeline says.</summary>
        Show,

        /// <summary>Never draw the connector.</summary>
        Hide
    }

    /// <summary>
    /// One entry of a <see cref="FluentTimeline"/>: a state node on the spine, then a timestamp,
    /// a header, a description, and an optional band the owner can paint into.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class FluentTimelineItem
    {
        private const int MinNodeSize = 6;

        private string _header = string.Empty;
        private string _label = string.Empty;
        private string _description = string.Empty;
        private string _tag = string.Empty;
        private FluentTimelineState _state = FluentTimelineState.Default;
        private SymbolRegular _icon = SymbolRegular.Empty;
        private int _nodeSize;
        private float _columnGap = float.NaN;
        private FluentConnectorMode _connector = FluentConnectorMode.Inherit;
        private int _contentHeight;
        private object _tagObject;

        internal FluentTimelineItem()
        {
        }

        /// <summary>Creates an entry with its header, optionally with a timestamp above it.</summary>
        public FluentTimelineItem(string header)
        {
            _header = header ?? string.Empty;
        }

        /// <summary>Creates an entry with a timestamp and a header.</summary>
        public FluentTimelineItem(string label, string header)
        {
            _label = label ?? string.Empty;
            _header = header ?? string.Empty;
        }

        /// <summary>Creates a fully described entry.</summary>
        public FluentTimelineItem(string label, string header, string description)
        {
            _label = label ?? string.Empty;
            _header = header ?? string.Empty;
            _description = description ?? string.Empty;
        }

        internal FluentTimeline Owner;

        /// <summary>Main line of the entry, for example <c>Manager approved</c>.</summary>
        [DefaultValue("")]
        [Category("Data")]
        [Description("Main line of the entry.")]
        public string Header
        {
            get { return _header; }
            set { Set(ref _header, value ?? string.Empty); }
        }

        /// <summary>Small timestamp or stage tag drawn above the header; empty hides the line.</summary>
        [DefaultValue("")]
        [Category("Data")]
        [Description("Timestamp or stage tag above the header.")]
        public string Label
        {
            get { return _label; }
            set { Set(ref _label, value ?? string.Empty); }
        }

        /// <summary>Body text under the header, wrapped; empty hides the line.</summary>
        [DefaultValue("")]
        [Category("Data")]
        [Description("Body text under the header.")]
        public string Description
        {
            get { return _description; }
            set { Set(ref _description, value ?? string.Empty); }
        }

        /// <summary>State of the node, which decides its color.</summary>
        [DefaultValue(FluentTimelineState.Default)]
        [Category("Fluent")]
        [Description("Node state: default, current, done or failed.")]
        public FluentTimelineState State
        {
            get { return _state; }
            set { Set(ref _state, value); }
        }

        /// <summary>Glyph drawn inside the node; <see cref="SymbolRegular.Empty"/> leaves the dot plain.</summary>
        [DefaultValue(SymbolRegular.Empty)]
        [Category("Fluent")]
        [Description("Glyph inside the node.")]
        public SymbolRegular Icon
        {
            get { return _icon; }
            set { Set(ref _icon, value); }
        }

        /// <summary>
        /// Node diameter in DIP for this entry; 0 follows the timeline, anything else is clamped into
        /// [<see cref="MinNodeSize"/>, <see cref="FluentTimeline.MaxNodeSize"/>].
        /// </summary>
        [DefaultValue(0)]
        [Category("Fluent")]
        [Description("Node diameter in DIP; 0 follows the timeline.")]
        public int NodeSize
        {
            get { return _nodeSize; }
            set
            {
                int size = value <= 0 ? 0 : Math.Min(value, FluentTimeline.MaxNodeSize);
                if (size > 0)
                {
                    size = Math.Max(MinNodeSize, size);
                }

                Set(ref _nodeSize, size);
            }
        }

        /// <summary>
        /// Gap between the node column and the text column for this entry in DIP; NaN follows the
        /// timeline, a number is clamped into [0, <see cref="FluentTimeline.MaxColumnGap"/>].
        /// </summary>
        [Browsable(false)]
        [Description("Gap between node and text columns; NaN follows the timeline.")]
        public float ColumnGap
        {
            get { return _columnGap; }
            set
            {
                float gap = float.IsNaN(value)
                    ? float.NaN
                    : Math.Min(Math.Max(value, 0f), FluentTimeline.MaxColumnGap);
                if (Math.Abs(gap - _columnGap) > 0.001f && !(float.IsNaN(gap) && float.IsNaN(_columnGap)))
                {
                    _columnGap = gap;
                    Refresh();
                }
            }
        }

        /// <summary>Whether this entry draws the connector below it, or inherits the timeline switch.</summary>
        [DefaultValue(FluentConnectorMode.Inherit)]
        [Category("Fluent")]
        [Description("Draw, hide, or inherit the connector below this entry.")]
        public FluentConnectorMode Connector
        {
            get { return _connector; }
            set { Set(ref _connector, value); }
        }

        /// <summary>
        /// Height in DIP reserved under the description for the owner to paint into, raised through
        /// <see cref="FluentTimeline.ItemPainting"/>. Zero leaves the band out.
        /// </summary>
        [DefaultValue(0)]
        [Category("Fluent")]
        [Description("Height of the custom band under the description, painted through ItemPainting.")]
        public int ContentHeight
        {
            get { return _contentHeight; }
            set
            {
                int height = Math.Max(0, Math.Min(value, FluentTimeline.MaxContentHeight));
                Set(ref _contentHeight, height);
            }
        }

        /// <summary>Application data carried with the entry.</summary>
        [DefaultValue(null)]
        [Category("Data")]
        [Description("Application data carried with the entry.")]
        public object Tag
        {
            get { return _tagObject; }
            set { _tagObject = value; }
        }

        /// <summary>Text handle of the entry, for hosts that key their own data off a string.</summary>
        [DefaultValue("")]
        [Category("Data")]
        [Description("Text handle of the entry.")]
        public string Text
        {
            get { return _tag; }
            set { _tag = value ?? string.Empty; }
        }

        private void Set<T>(ref T field, T value)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return;
            }

            field = value;
            Refresh();
        }

        private void Refresh()
        {
            if (Owner != null && !Owner.IsDisposed)
            {
                ownerDirty = true;
                Owner.Invalidate();
            }
        }

        private bool ownerDirty;

        internal bool ConsumeDirty()
        {
            bool dirty = ownerDirty;
            ownerDirty = false;
            return dirty;
        }

        internal int NodeSizeOr(int fallback)
        {
            return _nodeSize > 0 ? _nodeSize : fallback;
        }

        internal float ColumnGapOr(float fallback)
        {
            return float.IsNaN(_columnGap) ? fallback : _columnGap;
        }

        internal bool ConnectorOr(bool fallback)
        {
            return _connector == FluentConnectorMode.Inherit ? fallback : _connector == FluentConnectorMode.Show;
        }
    }

    /// <summary>
    /// Entries of a <see cref="FluentTimeline"/>. Mutating the list repaints the owner, and an entry
    /// handed to the list also repaints it whenever one of its own properties changes.
    /// </summary>
    public sealed class FluentTimelineItemCollection : Collection<FluentTimelineItem>
    {
        private readonly FluentTimeline _owner;

        internal FluentTimelineItemCollection(FluentTimeline owner)
        {
            _owner = owner;
        }

        /// <summary>Appends an entry built from a timestamp, a header and a description.</summary>
        public FluentTimelineItem Add(string label, string header, string description)
        {
            var item = new FluentTimelineItem(label, header, description);
            Add(item);
            return item;
        }

        protected override void InsertItem(int index, FluentTimelineItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            if (item.Owner != null && item.Owner != _owner)
            {
                throw new ArgumentException("A timeline entry belongs to another timeline.", "item");
            }

            base.InsertItem(index, item);
            item.Owner = _owner;
            _owner.ItemsChanged();
        }

        protected override void SetItem(int index, FluentTimelineItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            if (item.Owner != null && item.Owner != _owner)
            {
                throw new ArgumentException("A timeline entry belongs to another timeline.", "item");
            }

            FluentTimelineItem previous = this[index];
            base.SetItem(index, item);
            item.Owner = _owner;
            if (previous != null)
            {
                previous.Owner = null;
            }

            _owner.ItemsChanged();
        }

        protected override void RemoveItem(int index)
        {
            FluentTimelineItem item = this[index];
            base.RemoveItem(index);
            if (item != null)
            {
                item.Owner = null;
            }

            _owner.ItemsChanged();
        }

        protected override void ClearItems()
        {
            foreach (FluentTimelineItem item in this)
            {
                item.Owner = null;
            }

            base.ClearItems();
            _owner.ItemsChanged();
        }
    }

    /// <summary>Carries the band a host paints into for one <see cref="FluentTimelineItem"/>.</summary>
    public sealed class FluentTimelineItemPaintEventArgs : PaintEventArgs
    {
        internal FluentTimelineItemPaintEventArgs(Graphics g, Rectangle clip, FluentTimelineItem item, Rectangle bounds)
            : base(g, clip)
        {
            Item = item;
            ContentBounds = bounds;
        }

        /// <summary>The entry whose band is being painted.</summary>
        [Description("The entry whose band is being painted.")]
        public FluentTimelineItem Item { get; private set; }

        /// <summary>Where the custom band sits, in timeline coordinates.</summary>
        [Description("Where the custom band sits, in timeline coordinates.")]
        public Rectangle ContentBounds { get; private set; }
    }

    /// <summary>
    /// Vertical timeline: the few events of an approval chain, an audit log or a shipment, in order.
    /// <para>
    /// The spine is cut per entry rather than drawn once: every entry carries its own stretch from
    /// below its node down to its bottom edge, so neighbours join without a seam, and the gap between
    /// entries is space the line still runs through. The last entry stops the line on its own, and
    /// <see cref="ShowConnector"/> switches the whole spine off.
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Items")]
    [DefaultEvent("ItemClick")]
    [Description("Vertical timeline: events with a state node on a shared spine.")]
    public class FluentTimeline : FluentControlBase
    {
        /// <summary>Entries in order form a list, which is also what clicking one implies.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.List; }
        }

        /// <summary>Largest node diameter, in DIP.</summary>
        public const int MaxNodeSize = 64;

        /// <summary>Largest gap between the node column and the text column, in DIP.</summary>
        public const float MaxColumnGap = 512f;

        /// <summary>Largest gap between two entries, in DIP.</summary>
        public const int MaxItemGap = 512;

        /// <summary>Largest custom band per entry, in DIP.</summary>
        public const int MaxContentHeight = 4096;

        private const int DefaultNodeSize = 14;
        private const float DefaultColumnGap = 12f;
        private const int DefaultItemGap = 16;
        private const int ConnectorWidth = 2;
        private const int ConnectorTopGap = 2;
        private const int CurrentRingWidth = 3;
        private const int DescriptionTopGap = 2;
        private const int ContentTopGap = 6;
        private const int PreferredHeight = 240;
        private const byte DisabledAlpha = 115;

        private readonly FluentTimelineItemCollection _items;
        private readonly List<Entry> _entries = new List<Entry>();
        private int _nodeSize = DefaultNodeSize;
        private float _columnGap = DefaultColumnGap;
        private int _itemGap = DefaultItemGap;
        private bool _showConnector = true;
        private bool _autoHeight;
        private int _hoveredIndex = -1;
        private int _cachedWidth = -1;
        private int _totalHeight;
        private bool _layoutDirty = true;

        /// <summary>Raised when the pointer presses an entry.</summary>
        public event EventHandler<FluentTimelineItemEventArgs> ItemClick;

        /// <summary>Raised for the custom band of an entry, when it has one.</summary>
        public event EventHandler<FluentTimelineItemPaintEventArgs> ItemPainting;

        public FluentTimeline()
        {
            _items = new FluentTimelineItemCollection(this);
            Size = new Size(420, PreferredHeight);
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
        }

        /// <summary>The entries, in order, top to bottom.</summary>
        [Category("Data")]
        [Description("The entries of the timeline, in order.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public FluentTimelineItemCollection Items
        {
            get { return _items; }
        }

        /// <summary>Default node diameter in DIP; an entry may override it. Clamped into [6, <see cref="MaxNodeSize"/>].</summary>
        [DefaultValue(DefaultNodeSize)]
        [Category("Fluent")]
        [Description("Node diameter in DIP.")]
        public int NodeSize
        {
            get { return _nodeSize; }
            set
            {
                int size = Math.Max(6, Math.Min(value, MaxNodeSize));
                if (_nodeSize == size)
                {
                    return;
                }

                _nodeSize = size;
                MarkDirty();
                Invalidate();
            }
        }

        /// <summary>Default gap between the node column and the text column in DIP; an entry may override it.</summary>
        [DefaultValue(DefaultColumnGap)]
        [Category("Fluent")]
        [Description("Gap between the node column and the text column in DIP.")]
        public float ColumnGap
        {
            get { return _columnGap; }
            set
            {
                _columnGap = float.IsNaN(value) ? DefaultColumnGap : Math.Min(Math.Max(value, 0f), MaxColumnGap);
                MarkDirty();
                Invalidate();
            }
        }

        /// <summary>Space left under each entry, in DIP. The spine runs straight through it.</summary>
        [DefaultValue(DefaultItemGap)]
        [Category("Fluent")]
        [Description("Space under each entry in DIP; the connector crosses it.")]
        public int ItemGap
        {
            get { return _itemGap; }
            set
            {
                _itemGap = Math.Max(0, Math.Min(value, MaxItemGap));
                MarkDirty();
                Invalidate();
            }
        }

        /// <summary>Draws the spine through the entries; off leaves each entry with only its node.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Draw the vertical connector.")]
        public bool ShowConnector
        {
            get { return _showConnector; }
            set
            {
                if (_showConnector == value)
                {
                    return;
                }

                _showConnector = value;
                // The per-entry flag is part of the cached layout, so an unchanged text still needs a
                // rebuild or the repaint reuses the old decision.
                MarkDirty();
                Invalidate();
            }
        }

        /// <summary>Grows the control to the height its entries need. Off by default, so a clipped list stays clipped.</summary>
        [DefaultValue(false)]
        [Category("Layout")]
        [Description("Grow the control to the height the entries need.")]
        public bool AutoHeight
        {
            get { return _autoHeight; }
            set
            {
                if (_autoHeight == value)
                {
                    return;
                }

                _autoHeight = value;
                MarkDirty();
                Invalidate();
            }
        }

        /// <summary>Entry under the pointer, or -1; set while the mouse is over the control.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int HoveredIndex
        {
            get { return _hoveredIndex; }
        }

        /// <summary>Height in pixels the entries would need at the current width.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int RequiredHeight
        {
            get
            {
                EnsureLayout(Width);
                return _totalHeight;
            }
        }

        /// <summary>Entry at a point in client coordinates, or null.</summary>
        public FluentTimelineItem ItemAt(Point point)
        {
            EnsureLayout(Width);
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                if (point.Y >= entry.Top && point.Y < entry.Bottom)
                {
                    return _items[i];
                }
            }

            return null;
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int width = proposedSize.Width > 0 ? proposedSize.Width : 420;
            EnsureLayout(width);
            return new Size(width, _totalHeight);
        }

        internal void ItemsChanged()
        {
            MarkDirty();
            Invalidate();
        }

        private void MarkDirty()
        {
            _layoutDirty = true;
            Grow();
        }

        /// <summary>
        /// Raises the box to the height the entries need while <see cref="AutoHeight"/> is on. The list
        /// is measured from the width and the text alone, so a box handed a height of zero still grows;
        /// waiting for a paint frame would never work, because an empty box has nothing to paint.
        /// </summary>
        private bool Grow()
        {
            if (!_autoHeight || Width <= 0 || _items.Count == 0)
            {
                return false;
            }

            EnsureLayout(Width);
            if (_totalHeight <= Height)
            {
                return false;
            }

            Height = _totalHeight;
            return true;
        }

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            MarkDirty();
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            MarkDirty();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            MarkDirty();
            Invalidate();
        }

        protected override void OnPaddingChanged(EventArgs e)
        {
            base.OnPaddingChanged(e);
            MarkDirty();
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            EnsureLayout(Width);
            int index = -1;
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                if (e.Y >= entry.Top && e.Y < entry.Bottom)
                {
                    index = i;
                    break;
                }
            }

            if (index != _hoveredIndex)
            {
                _hoveredIndex = index;
                // Nothing in the entry changes colour under the pointer, but an entry is clickable,
                // so the hover state is spent on the cursor instead of a repaint that draws the same frame.
                Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoveredIndex != -1)
            {
                _hoveredIndex = -1;
                Cursor = Cursors.Default;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            FluentTimelineItem item = ItemAt(e.Location);
            if (item != null)
            {
                EventHandler<FluentTimelineItemEventArgs> handler = ItemClick;
                if (handler != null)
                {
                    handler(this, new FluentTimelineItemEventArgs(item, _items.IndexOf(item)));
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            if (_items.Count == 0 || Width <= 0)
            {
                return;
            }

            if (Grow() || Height <= 0)
            {
                // Growing re-enters paint through ResizeRedraw; stop here so the next frame
                // draws the whole list inside the box it now has.
                return;
            }

            EnsureLayout(Width);

            float scale = DpiScale;
            FluentPalette palette = Palette;
            Color spine = ControlHelper.BlendOverParent(this, palette.DividerStrokeDefault);

            for (int i = 0; i < _items.Count; i++)
            {
                FluentTimelineItem item = _items[i];
                Entry entry = _entries[i];
                if (entry.Connector)
                {
                    int top = entry.NodeTop + entry.Node + (int)Math.Round(ConnectorTopGap * scale);
                    if (entry.Bottom > top)
                    {
                        using (var pen = new Pen(spine, Math.Max(1f, ConnectorWidth * scale)))
                        {
                            g.DrawLine(pen, entry.NodeLeft + entry.Node / 2, top,
                                entry.NodeLeft + entry.Node / 2, entry.Bottom);
                        }
                    }
                }

                PaintNode(g, palette, item, entry);
                PaintText(g, palette, item, entry, scale);

                if (item.ContentHeight > 0)
                {
                    EventHandler<FluentTimelineItemPaintEventArgs> handler = ItemPainting;
                    if (handler != null)
                    {
                        var content = new Rectangle(entry.TextLeft, entry.ContentTop, entry.TextWidth,
                            Math.Max(0, entry.ContentBottom - entry.ContentTop));
                        var band = new Rectangle(0, entry.Top, Width, entry.Bottom - entry.Top);
                        handler(this, new FluentTimelineItemPaintEventArgs(g, band, item, content));
                    }
                }
            }
        }

        private void PaintNode(Graphics g, FluentPalette palette, FluentTimelineItem item, Entry entry)
        {
            int node = entry.Node;
            var bounds = new RectangleF(entry.NodeLeft, entry.NodeTop, node, node);
            Color fill;
            Color glyph;
            Color ring = Color.Empty;
            float ringWidth = CurrentRingWidth;
            switch (item.State)
            {
                case FluentTimelineState.Done:
                    fill = palette.SystemFillSuccess;
                    glyph = palette.TextOnAccentPrimary;
                    break;
                case FluentTimelineState.Failed:
                    fill = palette.SystemFillCritical;
                    glyph = palette.TextOnAccentPrimary;
                    break;
                case FluentTimelineState.Current:
                    fill = palette.AccentFillDefault;
                    glyph = palette.TextOnAccentPrimary;
                    ring = palette.AccentFillSecondary;
                    break;
                default:
                    // A pending entry has no colour of its own, and the tertiary fill is a translucent
                    // near-white, so on a card it vanishes: the alt fill carries the tone and a stroke
                    // keeps the disc readable on any surface.
                    fill = palette.ControlAltFillQuarternary;
                    glyph = palette.TextFillSecondary;
                    ring = palette.ControlStrokeSecondary;
                    ringWidth = 1f;
                    break;
            }

            fill = ControlHelper.BlendOverParent(this, fill);
            using (var brush = new SolidBrush(Fade(fill)))
            {
                g.FillEllipse(brush, bounds);
            }

            if (!ring.IsEmpty)
            {
                float width = Math.Max(1f, ringWidth * DpiScale);
                var ringBounds = RectangleF.Inflate(bounds, -width / 2f, -width / 2f);
                using (var pen = new Pen(Fade(ControlHelper.BlendOverParent(this, ring)), width))
                {
                    g.DrawEllipse(pen, ringBounds);
                }
            }

            if (item.Icon != SymbolRegular.Empty)
            {
                // The glyph font is in points, the node in pixels: size it off the box it has to fit.
                Font font = FluentTypography.IconRegular(node / Math.Max(0.5f, DpiScale) * 0.55f);
                FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)item.Icon), font, Fade(glyph), bounds);
            }
        }

        private void PaintText(Graphics g, FluentPalette palette, FluentTimelineItem item, Entry entry, float scale)
        {
            int top = entry.Top;
            if (item.Label.Length > 0)
            {
                DrawWrapped(g, item.Label, FluentTypography.Caption, Fade(palette.TextFillTertiary),
                    entry.TextLeft, top, entry.TextWidth, entry.LabelHeight);
                top += entry.LabelHeight;
            }

            if (item.Header.Length > 0)
            {
                DrawWrapped(g, item.Header, HeaderFont(),
                    Fade(Enabled ? palette.TextFillPrimary : palette.TextFillDisabled),
                    entry.TextLeft, top, entry.TextWidth, entry.HeaderHeight);
                top += entry.HeaderHeight;
            }

            if (item.Description.Length > 0)
            {
                top += (int)Math.Round(DescriptionTopGap * scale);
                DrawWrapped(g, item.Description, FluentTypography.Body, Fade(palette.TextFillSecondary),
                    entry.TextLeft, top, entry.TextWidth, entry.DescriptionHeight);
            }
        }

        private static void DrawWrapped(Graphics g, string text, Font font, Color color,
            int left, int top, int width, int height)
        {
            using (var format = new StringFormat
            {
                LineAlignment = StringAlignment.Near,
                Alignment = StringAlignment.Near
            })
            {
                FluentGraphics.DrawText(g, text, font, color, new RectangleF(left, top, width, height), format);
            }
        }

        /// <summary>18 DIP semibold, from the cached font table rather than a font made per paint.</summary>
        private static Font HeaderFont()
        {
            return FluentTypography.Get("TimelineHeader", 13.5f, FontStyle.Bold);
        }

        private Color Fade(Color color)
        {
            if (Enabled || color.A < 255)
            {
                return color;
            }

            return AccentColor.Blend(Color.FromArgb(DisabledAlpha, color), ControlHelper.GetEffectiveBackground(this));
        }

        private static int MeasureHeight(string text, Font font, int width)
        {
            if (string.IsNullOrEmpty(text) || width <= 0)
            {
                return 0;
            }

            return TextRenderer.MeasureText(text, font, new Size(width, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        }

        /// <summary>Rebuilds the entry boxes only when a measurement input actually changed.</summary>
        private void EnsureLayout(int width)
        {
            bool stale = _layoutDirty || width != _cachedWidth || _entries.Count != _items.Count;
            if (!stale)
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    if (_items[i].ConsumeDirty())
                    {
                        stale = true;
                        break;
                    }
                }
            }

            if (!stale)
            {
                return;
            }

            BuildLayout(width);
            _layoutDirty = false;
            _cachedWidth = width;
        }

        private void BuildLayout(int width)
        {
            float scale = DpiScale;
            _entries.Clear();
            int padLeft = (int)Math.Round(Padding.Left * scale);
            int padTop = (int)Math.Round(Padding.Top * scale);
            int padRight = (int)Math.Round(Padding.Right * scale);
            int top = padTop;

            for (int i = 0; i < _items.Count; i++)
            {
                FluentTimelineItem item = _items[i];
                var entry = new Entry();
                entry.Node = Math.Max(1, (int)Math.Round(item.NodeSizeOr(_nodeSize) * scale));
                entry.NodeLeft = padLeft;
                entry.NodeTop = top;
                entry.Top = top;
                entry.TextLeft = padLeft + entry.Node + (int)Math.Round(item.ColumnGapOr(_columnGap) * scale);
                entry.TextWidth = Math.Max(1, width - entry.TextLeft - padRight);

                entry.LabelHeight = MeasureHeight(item.Label, FluentTypography.Caption, entry.TextWidth);
                entry.HeaderHeight = MeasureHeight(item.Header, HeaderFont(), entry.TextWidth);
                entry.DescriptionHeight = MeasureHeight(item.Description, FluentTypography.Body, entry.TextWidth);
                top += entry.LabelHeight + entry.HeaderHeight + entry.DescriptionHeight;
                if (item.Description.Length > 0)
                {
                    top += (int)Math.Round(DescriptionTopGap * scale);
                }

                if (item.ContentHeight > 0)
                {
                    top += (int)Math.Round(ContentTopGap * scale);
                    entry.ContentTop = top;
                    top += (int)Math.Round(item.ContentHeight * scale);
                }

                entry.ContentBottom = top;
                entry.Connector = i != _items.Count - 1 && item.ConnectorOr(_showConnector);
                top += (int)Math.Round(_itemGap * scale);
                entry.Bottom = top;
                _entries.Add(entry);
            }

            _totalHeight = top + (int)Math.Round(Padding.Bottom * scale);
        }

        private sealed class Entry
        {
            public int Top;
            public int Bottom;
            public int Node;
            public int NodeLeft;
            public int NodeTop;
            public int TextLeft;
            public int TextWidth;
            public int LabelHeight;
            public int HeaderHeight;
            public int DescriptionHeight;
            public int ContentTop;
            public int ContentBottom;
            public bool Connector;
        }
    }

    /// <summary>Names the entry a <see cref="FluentTimeline"/> event refers to.</summary>
    public sealed class FluentTimelineItemEventArgs : EventArgs
    {
        internal FluentTimelineItemEventArgs(FluentTimelineItem item, int index)
        {
            Item = item;
            Index = index;
        }

        /// <summary>The entry involved.</summary>
        [Description("The entry involved.")]
        public FluentTimelineItem Item { get; private set; }

        /// <summary>Its position in the timeline.</summary>
        [Description("Its position in the timeline.")]
        public int Index { get; private set; }
    }
}

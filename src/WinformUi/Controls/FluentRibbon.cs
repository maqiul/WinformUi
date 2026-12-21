using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>How a <see cref="FluentRibbonItem"/> is drawn inside its group.</summary>
    public enum FluentRibbonItemKind
    {
        /// <summary>Ordinary push command.</summary>
        Button,

        /// <summary>Command that stays latched, drawn with the selected fill while checked.</summary>
        Toggle,

        /// <summary>Thin divider consuming no caption width.</summary>
        Separator
    }

    /// <summary>Payload of <see cref="FluentRibbon.ItemClicked"/>.</summary>
    public class FluentRibbonItemEventArgs : EventArgs
    {
        public FluentRibbonItemEventArgs(FluentRibbonItem item)
        {
            Item = item;
        }

        /// <summary>The item the user activated.</summary>
        [Description("The item the user activated.")]
        public FluentRibbonItem Item { get; private set; }
    }

    /// <summary>
    /// One command on a ribbon panel. Large items carry the icon above the caption, small items sit in a
    /// stacked column with the icon in front of it. The item is a plain object rather than a control, so the
    /// panel stays one surface no matter how many commands it holds.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class FluentRibbonItem
    {
        private string _text = string.Empty;
        private Image _image;
        private bool _large = true;
        private bool _enabled = true;
        private bool _checked;
        private string _description = string.Empty;
        private FluentRibbonItemKind _kind = FluentRibbonItemKind.Button;
        private object _tag;

        internal FluentRibbonItem()
        {
        }

        internal FluentRibbonItem(string text, Image image, bool large)
        {
            _text = text ?? string.Empty;
            _image = image;
            _large = large;
        }

        internal FluentRibbonGroup OwnerGroup;

        /// <summary>Caption drawn under or beside the icon.</summary>
        [DefaultValue("")]
        [Category("Appearance")]
        [Localizable(true)]
        [Description("Caption drawn under or beside the icon.")]
        public string Text
        {
            get { return _text; }
            set { _text = value ?? string.Empty; Notify(); }
        }

        /// <summary>Glyph drawn above or before the caption.</summary>
        [DefaultValue(null)]
        [Category("Appearance")]
        [RefreshProperties(RefreshProperties.Repaint)]
        [Localizable(false)]
        [Description("Glyph drawn above or before the caption.")]
        public Image Image
        {
            get { return _image; }
            set { _image = value; Notify(); }
        }

        /// <summary>Whether the item takes the tall tile or a row in the stacked column.</summary>
        [DefaultValue(true)]
        [Category("Layout")]
        [Description("Whether the item takes the tall tile or a row in the stacked column.")]
        public bool Large
        {
            get { return _large; }
            set { _large = value; Notify(); }
        }

        /// <summary>Whether the item is a plain command, a latched toggle or a divider.</summary>
        [DefaultValue(FluentRibbonItemKind.Button)]
        [Category("Behavior")]
        [Description("Whether the item is a plain command, a latched toggle or a divider.")]
        public FluentRibbonItemKind Kind
        {
            get { return _kind; }
            set { _kind = value; Notify(); }
        }

        /// <summary>Greys the item out and ignores its clicks.</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Greys the item out and ignores its clicks.")]
        public bool Enabled
        {
            get { return _enabled; }
            set { _enabled = value; Notify(); }
        }

        /// <summary>Latched state, meaningful for <see cref="FluentRibbonItemKind.Toggle"/>.</summary>
        [DefaultValue(false)]
        [Category("Behavior")]
        [Description("Latched state, meaningful for FluentRibbonItemKind.Toggle.")]
        public bool Checked
        {
            get { return _checked; }
            set { _checked = value; Notify(); }
        }

        /// <summary>Text the ribbon can show while the item is hovered.</summary>
        [DefaultValue("")]
        [Category("Appearance")]
        [Localizable(true)]
        [Description("Text the ribbon can show while the item is hovered.")]
        public string Description
        {
            get { return _description; }
            set { _description = value ?? string.Empty; }
        }

        /// <summary>Free-form payload.</summary>
        [DefaultValue(null)]
        [Category("Data")]
        [Localizable(false)]
        [Description("Free-form payload.")]
        public object Tag
        {
            get { return _tag; }
            set { _tag = value; }
        }

        /// <summary>Raised when the item is activated.</summary>
        [Category("Behavior")]
        public event EventHandler Click;

        /// <summary>Raises <see cref="Click"/>.</summary>
        protected internal virtual void OnClick(EventArgs e)
        {
            EventHandler handler = Click;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        private void Notify()
        {
            FluentRibbonGroup group = OwnerGroup;
            if (group != null)
            {
                group.Notify();
            }
        }
    }

    /// <summary>Editable item list of a <see cref="FluentRibbonGroup"/>.</summary>
    public class FluentRibbonItemCollection : CollectionBase
    {
        private readonly FluentRibbonGroup _owner;

        internal FluentRibbonItemCollection(FluentRibbonGroup owner)
        {
            _owner = owner;
        }

        public FluentRibbonItem this[int index]
        {
            get { return (FluentRibbonItem)List[index]; }
        }

        public int Add(FluentRibbonItem item)
        {
            item.OwnerGroup = _owner;
            return List.Add(item);
        }

        /// <summary>Appends a large tile command.</summary>
        public FluentRibbonItem Add(string text, Image image)
        {
            var item = new FluentRibbonItem(text, image, true);
            return (FluentRibbonItem)this[this.Add(item)];
        }

        /// <summary>Appends a stacked row command.</summary>
        public FluentRibbonItem AddSmall(string text, Image image)
        {
            var item = new FluentRibbonItem(text, image, false);
            return (FluentRibbonItem)this[this.Add(item)];
        }

        /// <summary>Appends a divider.</summary>
        public FluentRibbonItem AddSeparator()
        {
            var item = new FluentRibbonItem(string.Empty, null, false);
            item.Kind = FluentRibbonItemKind.Separator;
            return (FluentRibbonItem)this[this.Add(item)];
        }

        public void Insert(int index, FluentRibbonItem item)
        {
            item.OwnerGroup = _owner;
            List.Insert(index, item);
        }

        public void Remove(FluentRibbonItem item)
        {
            List.Remove(item);
        }

        public bool Contains(FluentRibbonItem item)
        {
            return List.Contains(item);
        }

        public int IndexOf(FluentRibbonItem item)
        {
            return List.IndexOf(item);
        }

        protected override void OnSetComplete(int index, object oldValue, object newValue)
        {
            Bind();
        }

        protected override void OnInsertComplete(int index, object value)
        {
            Bind();
        }

        protected override void OnRemoveComplete(int index, object value)
        {
            Bind();
        }

        protected override void OnClearComplete()
        {
            Bind();
        }

        private void Bind()
        {
            foreach (FluentRibbonItem item in List)
            {
                item.OwnerGroup = _owner;
            }

            _owner.Notify();
        }
    }

    /// <summary>
    /// A titled block of commands, separated from its neighbours by a hairline, the way a ribbon
    /// groups them.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class FluentRibbonGroup
    {
        private readonly FluentRibbonItemCollection _items;
        private string _title = string.Empty;
        private bool _visible = true;

        internal FluentRibbonGroup()
        {
            _items = new FluentRibbonItemCollection(this);
        }

        internal FluentRibbonGroup(string title)
            : this()
        {
            _title = title ?? string.Empty;
        }

        internal FluentRibbon OwnerRibbon;

        /// <summary>Caption drawn under the block.</summary>
        [DefaultValue("")]
        [Category("Appearance")]
        [Localizable(true)]
        [Description("Caption drawn under the block.")]
        public string Title
        {
            get { return _title; }
            set { _title = value ?? string.Empty; Notify(); }
        }

        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Whether the block is offered on its page.")]
        public bool Visible
        {
            get { return _visible; }
            set { _visible = value; Notify(); }
        }

        /// <summary>The commands in this block.</summary>
        [Category("Fluent")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Description("The commands in this block.")]
        public FluentRibbonItemCollection Items
        {
            get { return _items; }
        }

        internal void Notify()
        {
            FluentRibbon ribbon = OwnerRibbon;
            if (ribbon != null)
            {
                ribbon.OnItemsChanged();
            }
        }
    }

    /// <summary>Editable group list of a <see cref="FluentRibbonTab"/>.</summary>
    public class FluentRibbonGroupCollection : CollectionBase
    {
        private readonly FluentRibbonTab _owner;

        internal FluentRibbonGroupCollection(FluentRibbonTab owner)
        {
            _owner = owner;
        }

        public FluentRibbonGroup this[int index]
        {
            get { return (FluentRibbonGroup)List[index]; }
        }

        public int Add(FluentRibbonGroup group)
        {
            group.OwnerRibbon = _owner.OwnerRibbon;
            return List.Add(group);
        }

        /// <summary>Appends a titled block and returns it.</summary>
        public FluentRibbonGroup Add(string title)
        {
            var group = new FluentRibbonGroup(title);
            return this[this.Add(group)];
        }

        public void Insert(int index, FluentRibbonGroup group)
        {
            group.OwnerRibbon = _owner.OwnerRibbon;
            List.Insert(index, group);
        }

        public void Remove(FluentRibbonGroup group)
        {
            List.Remove(group);
        }

        public int IndexOf(FluentRibbonGroup group)
        {
            return List.IndexOf(group);
        }

        protected override void OnSetComplete(int index, object oldValue, object newValue)
        {
            Bind();
        }

        protected override void OnInsertComplete(int index, object value)
        {
            Bind();
        }

        protected override void OnRemoveComplete(int index, object value)
        {
            Bind();
        }

        protected override void OnClearComplete()
        {
            Bind();
        }

        private void Bind()
        {
            foreach (FluentRibbonGroup group in List)
            {
                group.OwnerRibbon = _owner.OwnerRibbon;
                foreach (FluentRibbonItem item in group.Items)
                {
                    item.OwnerGroup = group;
                }
            }

            _owner.Notify();
        }
    }

    /// <summary>A page of the ribbon: one header and the groups it reveals.</summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class FluentRibbonTab
    {
        private readonly FluentRibbonGroupCollection _groups;
        private string _text = string.Empty;
        private Image _image;
        private bool _visible = true;
        private bool _selected;

        internal FluentRibbonTab()
        {
            _groups = new FluentRibbonGroupCollection(this);
        }

        internal FluentRibbonTab(string text)
            : this()
        {
            _text = text ?? string.Empty;
        }

        internal FluentRibbon OwnerRibbon;

        /// <summary>Header caption.</summary>
        [DefaultValue("")]
        [Category("Appearance")]
        [Localizable(true)]
        [Description("Caption drawn on the tab header.")]
        public string Text
        {
            get { return _text; }
            set { _text = value ?? string.Empty; Notify(); }
        }

        /// <summary>Optional icon drawn before the caption.</summary>
        [DefaultValue(null)]
        [Category("Appearance")]
        [Localizable(false)]
        [Description("Optional icon drawn before the caption.")]
        public Image Image
        {
            get { return _image; }
            set { _image = value; Notify(); }
        }

        /// <summary>Whether the header is offered.</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Whether the header is offered.")]
        public bool Visible
        {
            get { return _visible; }
            set { _visible = value; Notify(); }
        }

        /// <summary>Whether this tab is the one being shown.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsSelected
        {
            get { return _selected; }
            internal set { _selected = value; }
        }

        /// <summary>The groups laid out on this page.</summary>
        [Category("Fluent")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Description("The groups laid out on this page.")]
        public FluentRibbonGroupCollection Groups
        {
            get { return _groups; }
        }

        /// <summary>Appends a group and returns it.</summary>
        public FluentRibbonGroup AddGroup(string title)
        {
            return _groups.Add(title);
        }

        internal void Notify()
        {
            FluentRibbon ribbon = OwnerRibbon;
            if (ribbon != null)
            {
                ribbon.OnItemsChanged();
            }
        }
    }

    /// <summary>Editable tab list of a <see cref="FluentRibbon"/>.</summary>
    public class FluentRibbonTabCollection : CollectionBase
    {
        private readonly FluentRibbon _owner;

        internal FluentRibbonTabCollection(FluentRibbon owner)
        {
            _owner = owner;
        }

        public FluentRibbonTab this[int index]
        {
            get { return (FluentRibbonTab)List[index]; }
        }

        public int Add(FluentRibbonTab tab)
        {
            Bind(tab);
            return List.Add(tab);
        }

        /// <summary>Appends a tab and returns it.</summary>
        public FluentRibbonTab Add(string text)
        {
            var tab = new FluentRibbonTab(text);
            return this[this.Add(tab)];
        }

        public void Insert(int index, FluentRibbonTab tab)
        {
            Bind(tab);
            List.Insert(index, tab);
        }

        public void Remove(FluentRibbonTab tab)
        {
            List.Remove(tab);
        }

        public int IndexOf(FluentRibbonTab tab)
        {
            return List.IndexOf(tab);
        }

        protected override void OnSetComplete(int index, object oldValue, object newValue)
        {
            foreach (FluentRibbonTab tab in List)
            {
                Bind(tab);
            }

            _owner.OnItemsChanged();
        }

        protected override void OnInsertComplete(int index, object value)
        {
            _owner.OnItemsChanged();
        }

        protected override void OnRemoveComplete(int index, object value)
        {
            _owner.OnItemsChanged();
        }

        protected override void OnClearComplete()
        {
            _owner.OnItemsChanged();
        }

        private void Bind(FluentRibbonTab tab)
        {
            tab.OwnerRibbon = _owner;
            foreach (FluentRibbonGroup group in tab.Groups)
            {
                group.OwnerRibbon = _owner;
                foreach (FluentRibbonItem item in group.Items)
                {
                    item.OwnerGroup = group;
                }
            }
        }
    }

    /// <summary>
    /// Tabbed command strip: a row of headers over a panel of grouped commands, the shape of a
    /// ribbon. Everything is drawn by the control, so a hundred commands cost one window and one paint.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("ItemClicked")]
    [DefaultProperty("Tabs")]
    public class FluentRibbon : FluentControlBase
    {
        /// <summary>The row of headers selects the command panel below it.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.PageTabList; }
        }

        private const int TabStripHeight = 32;
        private const int TitleHeight = 18;
        private const int GroupPadding = 8;
        private const int LargeTileWidth = 54;
        private const int SmallRowHeight = 26;
        private const int SmallIcon = 16;
        private const int LargeIcon = 30;
        private const int ChevronWidth = 20;
        private const int SmallRows = 3;

        private readonly List<Rectangle> _tabRects = new List<Rectangle>();
        private readonly List<FluentRibbonTab> _tabsShown = new List<FluentRibbonTab>();
        private readonly List<Rectangle> _itemRects = new List<Rectangle>();
        private readonly List<FluentRibbonItem> _itemsShown = new List<FluentRibbonItem>();
        private readonly FluentRibbonTabCollection _tabs;
        private string _statusText = string.Empty;
        private int _panelHeight = 92;
        private int _selectedIndex = -1;
        private int _hoverTab = -1;
        private int _hoverItem = -1;
        private int _pressedItem = -1;
        private int _scroll;
        private bool _showScrollButtons = true;
        private Rectangle _leftChevron = Rectangle.Empty;
        private Rectangle _rightChevron = Rectangle.Empty;
        private ToolTip _tip;

        /// <summary>Raised when the shown tab changes.</summary>
        public event EventHandler SelectedTabChanged;

        /// <summary>Raised when a command is activated.</summary>
        public event EventHandler<FluentRibbonItemEventArgs> ItemClicked;

        public FluentRibbon()
        {
            _tabs = new FluentRibbonTabCollection(this);
            Size = new Size(720, TabStripHeight + _panelHeight);
            MinimumSize = new Size(160, 40);
            Cursor = Cursors.Default;
        }

        /// <summary>The tabs offered by the strip.</summary>
        [Category("Fluent")]
        [Description("The tabs offered by the strip.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public FluentRibbonTabCollection Tabs
        {
            get { return _tabs; }
        }

        /// <summary>Index of the shown tab among the visible tabs; -1 when the ribbon is empty. Hidden tabs are skipped, so this is not the position within <see cref="Tabs"/>.</summary>
        [DefaultValue(-1)]
        [Category("Behavior")]
        [Description("Index of the shown tab among the visible tabs; -1 when the ribbon is empty.")]
        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                SyncSelectedFlags();
                int clamped = Math.Max(-1, value);
                int shown = _tabsShown.Count;
                if (clamped >= shown)
                {
                    clamped = shown - 1;
                }

                if (clamped != _selectedIndex && clamped >= 0 && clamped < shown)
                {
                    _selectedIndex = clamped;
                    _scroll = 0;
                    FlagSelected();
                    Invalidate();
                    RaiseSelected();
                }
            }
        }

        /// <summary>Whether the panel scrolls sideways when its groups do not fit.</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Whether the panel scrolls sideways when its groups do not fit.")]
        public bool ShowScrollButtons
        {
            get { return _showScrollButtons; }
            set
            {
                _showScrollButtons = value;
                if (!value)
                {
                    // The chevrons and the wheel are the only ways back: leaving the panel scrolled with
                    // them hidden parks the leading groups where nothing can reach them.
                    _scroll = 0;
                }

                Invalidate();
            }
        }

        /// <summary>
        /// Pixel height of the command panel below the headers. The panel never grows past the space
        /// the control actually has, so a taller control simply leaves its own surface below it.
        /// </summary>
        [DefaultValue(92)]
        [Category("Fluent")]
        [Description("Pixel height of the command panel below the headers.")]
        public int CommandHeight
        {
            get { return _panelHeight; }
            set
            {
                _panelHeight = Math.Max(40, value);
                Invalidate();
            }
        }

        /// <summary>Caption of the optional status strip along the bottom edge.</summary>
        [DefaultValue("")]
        [Category("Appearance")]
        [Localizable(true)]
        [Description("Caption of the optional status strip along the bottom edge.")]
        public string StatusText
        {
            get { return _statusText; }
            set
            {
                _statusText = value ?? string.Empty;
                Invalidate();
            }
        }

        /// <summary>The shown tab, or null when the ribbon is empty.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentRibbonTab SelectedTab
        {
            get
            {
                return _selectedIndex >= 0 && _selectedIndex < _tabsShown.Count ? _tabsShown[_selectedIndex] : null;
            }
        }

        internal void OnItemsChanged()
        {
            FluentRibbonTab before = SelectedTab;
            SyncSelectedFlags();
            Invalidate();
            if (!ReferenceEquals(before, SelectedTab))
            {
                // Hiding the shown tab moves the strip to another one; the host has to hear about
                // the switch that the collection change made for it.
                RaiseSelected();
            }
        }

        /// <summary>Moves to the next visible tab, wrapping at the ends.</summary>
        public void SelectNext(int step)
        {
            if (_tabsShown.Count == 0)
            {
                return;
            }

            int at = _selectedIndex < 0 ? 0 : ((_selectedIndex + step) % _tabsShown.Count + _tabsShown.Count) % _tabsShown.Count;
            SelectedIndex = at;
        }

        /// <summary>Shows a tab that belongs to this ribbon and is not hidden.</summary>
        public void SelectTab(FluentRibbonTab tab)
        {
            SelectedIndex = _tabsShown.IndexOf(tab);
        }

        /// <summary>Rebuilds the visible-tab cache and keeps the selection pointing at the same tab.</summary>
        private void SyncSelectedFlags()
        {
            FluentRibbonTab keep = SelectedTab;
            _tabsShown.Clear();
            foreach (FluentRibbonTab tab in _tabs)
            {
                if (tab.Visible)
                {
                    _tabsShown.Add(tab);
                }
            }

            int index = keep == null ? -1 : _tabsShown.IndexOf(keep);
            if (index < 0)
            {
                index = _selectedIndex >= 0 && _selectedIndex < _tabsShown.Count ? _selectedIndex : 0;
            }

            _selectedIndex = _tabsShown.Count == 0 ? -1 : index;
            FlagSelected();
        }

        private void FlagSelected()
        {
            foreach (FluentRibbonTab tab in _tabs)
            {
                tab.IsSelected = false;
            }

            if (_selectedIndex >= 0 && _selectedIndex < _tabsShown.Count)
            {
                _tabsShown[_selectedIndex].IsSelected = true;
            }
        }

        private void RaiseSelected()
        {
            EventHandler handler = SelectedTabChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled)
            {
                return;
            }

            Focus();
            int tab = TabAt(e.Location);
            if (tab >= 0)
            {
                SelectedIndex = tab;
                return;
            }

            if (_showScrollButtons && _leftChevron.Contains(e.Location))
            {
                Scroll(-1);
                return;
            }

            if (_showScrollButtons && _rightChevron.Contains(e.Location))
            {
                Scroll(1);
                return;
            }

            _pressedItem = ItemAt(e.Location);
            if (_pressedItem >= 0)
            {
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int index = ItemAt(e.Location);
            if (index >= 0 && index == _pressedItem)
            {
                Activate(_itemsShown[index]);
            }

            if (_pressedItem != -1)
            {
                _pressedItem = -1;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int item = ItemAt(e.Location);
            int tab = TabAt(e.Location);
            if (item != _hoverItem || tab != _hoverTab)
            {
                _hoverItem = item;
                _hoverTab = tab;
                ShowTip(item);
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverItem != -1 || _hoverTab != -1)
            {
                _hoverItem = -1;
                _hoverTab = -1;
                ShowTip(-1);
                Invalidate();
            }
        }

        /// <summary>
        /// Shows the hovered command's <see cref="FluentRibbonItem.Description"/> in a tooltip. Only
        /// called when the hover target actually changes, so moving inside one item does not restart
        /// the delay.
        /// </summary>
        private void ShowTip(int index)
        {
            string text = index >= 0 && index < _itemsShown.Count && index < _itemRects.Count
                ? _itemsShown[index].Description
                : null;
            if (string.IsNullOrEmpty(text))
            {
                if (_tip != null)
                {
                    _tip.Hide(this);
                }

                return;
            }

            if (_tip == null)
            {
                _tip = new ToolTip();
                _tip.IsBalloon = false;
                _tip.InitialDelay = 400;
                _tip.ReshowDelay = 120;
                _tip.AutoPopDelay = 8000;
            }

            Rectangle rect = _itemRects[index];
            _tip.Show(text, this, new Point(rect.Left, Math.Min(Height - 4, rect.Bottom + 2)), 4000);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _tip != null)
            {
                _tip.Dispose();
                _tip = null;
            }

            base.Dispose(disposing);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_showScrollButtons)
            {
                Scroll(e.Delta < 0 ? 1 : -1);
            }
        }

        private void Activate(FluentRibbonItem item)
        {
            if (!item.Enabled || item.Kind == FluentRibbonItemKind.Separator)
            {
                return;
            }

            if (item.Kind == FluentRibbonItemKind.Toggle)
            {
                item.Checked = !item.Checked;
            }

            item.OnClick(EventArgs.Empty);
            EventHandler<FluentRibbonItemEventArgs> handler = ItemClicked;
            if (handler != null)
            {
                handler(this, new FluentRibbonItemEventArgs(item));
            }
        }

        private int TabAt(Point point)
        {
            for (int i = 0; i < _tabRects.Count; i++)
            {
                if (_tabRects[i].Contains(point))
                {
                    return i;
                }
            }

            return -1;
        }

        private int ItemAt(Point point)
        {
            for (int i = 0; i < _itemRects.Count; i++)
            {
                if (_itemRects[i].Contains(point))
                {
                    return i;
                }
            }

            return -1;
        }

        private void Scroll(int direction)
        {
            int viewport = Math.Max(1, Width - Padding.Horizontal);
            int last = Math.Max(0, ContentWidth() - viewport);
            int next = Math.Max(0, Math.Min(last, _scroll + direction * Math.Max(Scale(120), viewport / 2)));
            if (next != _scroll)
            {
                _scroll = next;
                Invalidate();
            }
        }

        private int ContentWidth()
        {
            int width = Padding.Horizontal;
            foreach (FluentRibbonGroup group in Groups())
            {
                width += MeasureGroup(group).Width + Scale(GroupPadding * 2) + Scale(1);
            }

            return width;
        }

        private IEnumerable<FluentRibbonGroup> Groups()
        {
            FluentRibbonTab tab = SelectedTab;
            if (tab == null)
            {
                yield break;
            }

            foreach (FluentRibbonGroup group in tab.Groups)
            {
                if (group.Visible)
                {
                    yield return group;
                }
            }
        }

        /// <summary>Width the group needs: its large tiles plus the columns of stacked rows.</summary>
        private Size MeasureGroup(FluentRibbonGroup group)
        {
            int large = 0;
            int rows = 0;
            int smallWidth = 0;
            foreach (FluentRibbonItem item in group.Items)
            {
                if (item.Kind == FluentRibbonItemKind.Separator)
                {
                    large += Scale(8);
                }
                else if (item.Large)
                {
                    large += Math.Max(Scale(LargeTileWidth), TextWidth(item.Text, false) + Scale(10));
                }
                else
                {
                    smallWidth = Math.Max(smallWidth, TextWidth(item.Text, false) + Scale(SmallIcon + 24));
                    rows++;
                }
            }

            int columns = (rows + SmallRows - 1) / SmallRows;
            int stacked = columns == 0 ? 0 : columns * smallWidth + (columns - 1) * Scale(2);
            return new Size(large + stacked, Scale(_panelHeight - TitleHeight));
        }

        private static int TextWidth(string text, bool strong)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            return TextRenderer.MeasureText(text, strong ? FluentTypography.BodyStrong : FluentTypography.Body).Width;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            PaintTabs(g);
            PaintPanel(g);
        }

        private void PaintTabs(Graphics g)
        {
            _tabRects.Clear();
            int strip = Scale(TabStripHeight);
            FluentPalette palette = Palette;
            int x = Padding.Left;
            for (int i = 0; i < _tabsShown.Count; i++)
            {
                FluentRibbonTab tab = _tabsShown[i];
                int icon = tab.Image == null ? 0 : Scale(18) + Scale(6);
                int width = Math.Max(Scale(44), TextWidth(tab.Text, tab.IsSelected) + icon + Scale(24));
                var bounds = new Rectangle(x, 0, width, strip);
                _tabRects.Add(bounds);
                if (tab.IsSelected || i == _hoverTab)
                {
                    using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this,
                        tab.IsSelected ? palette.SubtleFillSecondary : palette.SubtleFillTertiary)))
                    {
                        FluentGraphics.FillRoundedRect(g, brush, FluentGraphics.Deflate(bounds, 2),
                            ScaleF(FluentGraphics.ControlCornerRadius));
                    }
                }

                int textLeft = bounds.Left + (tab.Image == null ? 0 : Scale(24));
                if (tab.Image != null)
                {
                    var image = new Rectangle(bounds.Left + Scale(8), bounds.Top + (bounds.Height - Scale(18)) / 2,
                        Scale(18), Scale(18));
                    g.DrawImage(tab.Image, image);
                }

                using (var brush = new SolidBrush(tab.IsSelected ? palette.AccentFillDefault : palette.TextFillPrimary))
                using (var format = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisCharacter,
                    FormatFlags = StringFormatFlags.NoWrap
                })
                {
                    var cell = new RectangleF(textLeft, bounds.Top, bounds.Width - (textLeft - bounds.Left), bounds.Height);
                    g.DrawString(tab.Text, tab.IsSelected ? FluentTypography.BodyStrong : FluentTypography.Body,
                        brush, cell, format);
                }

                if (tab.IsSelected)
                {
                    var marker = new RectangleF(bounds.Left + Scale(8), strip - ScaleF(3f),
                        bounds.Width - Scale(16), ScaleF(3f));
                    using (var brush = new SolidBrush(palette.AccentFillDefault))
                    {
                        FluentGraphics.FillRoundedRect(g, brush, marker, ScaleF(1.5f));
                    }
                }

                x += width;
            }

            using (var pen = new Pen(palette.ControlStrokeTertiary))
            {
                g.DrawLine(pen, 0, strip - 1, Width, strip - 1);
            }
        }

        private void PaintPanel(Graphics g)
        {
            _itemRects.Clear();
            _itemsShown.Clear();
            FluentPalette palette = Palette;
            int top = Scale(TabStripHeight);
            int status = string.IsNullOrEmpty(_statusText) ? 0 : Scale(20);
            int height = Math.Min(Height - top - status, Scale(_panelHeight));
            if (height < Scale(24))
            {
                return;
            }

            var body = new Rectangle(0, top, Width, height);
            using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, palette.LayerFillDefault)))
            {
                g.FillRectangle(brush, body);
            }

            GraphicsState state = g.Save();
            g.SetClip(body);
            int x = Padding.Left - _scroll;
            bool first = true;
            foreach (FluentRibbonGroup group in Groups())
            {
                Size size = MeasureGroup(group);
                if (!first)
                {
                    using (var pen = new Pen(palette.ControlStrokeTertiary))
                    {
                        g.DrawLine(pen, x, top + Scale(6), x, body.Bottom - Scale(TitleHeight));
                    }
                }

                x += Scale(GroupPadding);
                PaintGroup(g, group, x, top, size.Width, height);
                x += size.Width + Scale(GroupPadding);
                first = false;
            }

            int content = x + _scroll;
            g.Restore(state);
            PaintScrollButtons(g, body, content);
            PaintStatus(g, status);
        }

        private void PaintGroup(Graphics g, FluentRibbonGroup group, int left, int top, int width, int height)
        {
            FluentPalette palette = Palette;
            int titleTop = top + height - Scale(TitleHeight);
            int areaHeight = height - Scale(TitleHeight) - Scale(4);
            int smallWidth = 0;
            foreach (FluentRibbonItem item in group.Items)
            {
                if (!item.Large && item.Kind != FluentRibbonItemKind.Separator)
                {
                    smallWidth = Math.Max(smallWidth, TextWidth(item.Text, false) + Scale(SmallIcon + 24));
                }
            }

            int rowHeight = Math.Max(Scale(SmallRowHeight), (areaHeight - Scale(2)) / SmallRows);
            int x = left;
            int column = 0;
            foreach (FluentRibbonItem item in group.Items)
            {
                if (item.Kind == FluentRibbonItemKind.Separator)
                {
                    using (var pen = new Pen(palette.ControlStrokeTertiary))
                    {
                        g.DrawLine(pen, x + Scale(3), top + Scale(8), x + Scale(3), top + areaHeight - Scale(8));
                    }

                    x += Scale(8);
                    continue;
                }

                if (item.Large)
                {
                    int tile = Math.Max(Scale(LargeTileWidth), TextWidth(item.Text, false) + Scale(10));
                    PaintTile(g, item, new Rectangle(x, top + Scale(2), tile, areaHeight - Scale(2)));
                    x += tile;
                    continue;
                }

                int row = column % SmallRows;
                if (row == 0 && column > 0)
                {
                    x += smallWidth + Scale(2);
                }

                PaintRow(g, item, new Rectangle(x, top + Scale(2) + row * rowHeight, smallWidth, rowHeight));
                column++;
            }

            if (!string.IsNullOrEmpty(group.Title))
            {
                using (var brush = new SolidBrush(palette.TextFillSecondary))
                using (var format = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisCharacter,
                    FormatFlags = StringFormatFlags.NoWrap
                })
                {
                    g.DrawString(group.Title, FluentTypography.Caption, brush,
                        new RectangleF(left, titleTop, width, Scale(TitleHeight)), format);
                }
            }
        }

        private void PaintTile(Graphics g, FluentRibbonItem item, Rectangle bounds)
        {
            _itemRects.Add(bounds);
            _itemsShown.Add(item);
            int index = _itemsShown.Count - 1;
            PaintSurface(g, bounds, index, item);
            FluentPalette palette = Palette;
            int iconSide = Scale(LargeIcon);
            int textHeight = Scale(16);
            int total = iconSide + textHeight + Scale(2);
            int top = bounds.Top + Math.Max(0, (bounds.Height - total) / 2);
            var icon = new Rectangle(bounds.Left + (bounds.Width - iconSide) / 2, top, iconSide, iconSide);
            Color ink = ItemColor(item);
            if (item.Image != null)
            {
                g.DrawImage(item.Image, icon);
            }
            else
            {
                using (var pen = new Pen(ink, ScaleF(1.4f)))
                {
                    FluentGraphics.DrawRoundedRect(g, pen, FluentGraphics.Deflate(icon, 5), ScaleF(4f));
                }
            }

            using (var brush = new SolidBrush(ink))
            using (var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Near,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.LineLimit
            })
            {
                g.DrawString(item.Text, FluentTypography.Caption, brush,
                    new RectangleF(bounds.Left + Scale(2), top + iconSide + Scale(2), bounds.Width - Scale(4), textHeight),
                    format);
            }
        }

        private void PaintRow(Graphics g, FluentRibbonItem item, Rectangle bounds)
        {
            _itemRects.Add(bounds);
            _itemsShown.Add(item);
            int index = _itemsShown.Count - 1;
            PaintSurface(g, bounds, index, item);
            FluentPalette palette = Palette;
            int iconSide = Scale(SmallIcon);
            var icon = new Rectangle(bounds.Left + Scale(6), bounds.Top + (bounds.Height - iconSide) / 2,
                iconSide, iconSide);
            Color ink = ItemColor(item);
            if (item.Image != null)
            {
                g.DrawImage(item.Image, icon);
            }
            else
            {
                using (var brush = new SolidBrush(ink))
                {
                    var dot = new RectangleF(icon.Left + ScaleF(3f), icon.Top + ScaleF(3f),
                        ScaleF(iconSide - 6f), ScaleF(iconSide - 6f));
                    FluentGraphics.FillRoundedRect(g, brush, dot, ScaleF(3f));
                }
            }

            using (var brush = new SolidBrush(ink))
            using (var format = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            })
            {
                g.DrawString(item.Text, FluentTypography.Body, brush,
                    new RectangleF(icon.Right + Scale(6), bounds.Top,
                        Math.Max(0, bounds.Right - icon.Right - Scale(12)), bounds.Height), format);
            }

            if (item.Kind == FluentRibbonItemKind.Toggle && item.Checked)
            {
                using (var pen = new Pen(palette.AccentFillDefault, ScaleF(1f)))
                {
                    FluentGraphics.DrawRoundedRect(g, pen, FluentGraphics.Deflate(bounds, 1),
                        ScaleF(FluentGraphics.ControlCornerRadius));
                }
            }
        }

        private Color ItemColor(FluentRibbonItem item)
        {
            FluentPalette palette = Palette;
            if (!Enabled || !item.Enabled)
            {
                return palette.TextFillDisabled;
            }

            return palette.TextFillPrimary;
        }

        /// <summary>Hover, press and latched fills; an idle plain command draws nothing.</summary>
        private void PaintSurface(Graphics g, Rectangle bounds, int index, FluentRibbonItem item)
        {
            FluentPalette palette = Palette;
            Color fill;
            if (!Enabled || !item.Enabled)
            {
                fill = palette.ControlFillDisabled;
            }
            else if (index == _pressedItem)
            {
                fill = palette.ControlFillTertiary;
            }
            else if (index == _hoverItem)
            {
                fill = palette.ControlFillSecondary;
            }
            else if (item.Kind == FluentRibbonItemKind.Toggle && item.Checked)
            {
                fill = palette.AccentFillSecondary;
            }
            else
            {
                return;
            }

            using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, fill)))
            {
                FluentGraphics.FillRoundedRect(g, brush, FluentGraphics.Deflate(bounds, 1),
                    ScaleF(FluentGraphics.ControlCornerRadius));
            }
        }

        private void PaintScrollButtons(Graphics g, Rectangle body, int contentWidth)
        {
            _leftChevron = Rectangle.Empty;
            _rightChevron = Rectangle.Empty;
            if (!_showScrollButtons || contentWidth <= body.Width)
            {
                return;
            }

            int side = Scale(ChevronWidth);
            int top = body.Top + (body.Height - side) / 2;
            _leftChevron = new Rectangle(body.Right - side * 2 - Scale(6), top, side, side);
            _rightChevron = new Rectangle(body.Right - side - Scale(4), top, side, side);
            PaintChevron(g, _leftChevron, SymbolRegular.ChevronLeft24, _scroll > 0);
            PaintChevron(g, _rightChevron, SymbolRegular.ChevronRight24, _scroll + body.Width < contentWidth);
        }

        private void PaintChevron(Graphics g, Rectangle bounds, SymbolRegular icon, bool enabled)
        {
            FluentPalette palette = Palette;
            using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, palette.ControlFillDefault)))
            {
                FluentGraphics.FillRoundedRect(g, brush, bounds, ScaleF(FluentGraphics.ControlCornerRadius));
            }

            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)icon), FluentTypography.IconRegular(8f),
                enabled ? palette.TextFillPrimary : palette.TextFillDisabled, bounds);
        }

        private void PaintStatus(Graphics g, int status)
        {
            if (status == 0)
            {
                return;
            }

            FluentPalette palette = Palette;
            var strip = new Rectangle(0, Height - status, Width, status);
            using (var pen = new Pen(palette.ControlStrokeTertiary))
            {
                g.DrawLine(pen, strip.Left, strip.Top, strip.Right, strip.Top);
            }

            using (var brush = new SolidBrush(palette.TextFillSecondary))
            using (var format = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            })
            {
                g.DrawString(_statusText, FluentTypography.Caption, brush,
                    new RectangleF(strip.Left + Scale(8), strip.Top, strip.Width - Scale(16), strip.Height), format);
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Home:
                case Keys.End:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            switch (e.KeyCode)
            {
                case Keys.Left:
                    SelectNext(-1);
                    e.Handled = true;
                    break;
                case Keys.Right:
                    SelectNext(1);
                    e.Handled = true;
                    break;
                case Keys.Home:
                    SelectedIndex = 0;
                    e.Handled = true;
                    break;
                case Keys.End:
                    SelectedIndex = int.MaxValue;
                    e.Handled = true;
                    break;
            }
        }
    }
}

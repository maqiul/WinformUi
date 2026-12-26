using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Borderless rounded popup host used by ComboBox / AutoSuggestBox / pickers.
    /// Closes on deactivation or Escape, has the Fluent flyout surface treatment.
    /// </summary>
    public class FluentPopupForm : Form
    {
        private const int WM_MOUSEACTIVATE = 0x0021;
        private const int MA_NOACTIVATE = 3;
        private ThemeSubscription _themeSubscription;
        private Color _surface = Color.Empty;
        private Region _roundedRegion;
        private bool _showBorder = true;
        private bool _showShadow = true;

        public FluentPopupForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = ApplicationThemeManager.Palette.AcrylicBackgroundFillDefault;
            _surface = BackColor;
            Font = FluentTypography.Body;
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.Dpi;
        }

        /// <summary>When true the popup keeps focus on its owner (used for suggestion lists while typing).</summary>
        [DefaultValue(false)]
        [Description("When true the popup keeps focus on its owner (used for suggestion lists while typing).")]
        public bool NoActivate { get; set; }

        /// <summary>Draws the 1px rounded surface stroke around the popup.</summary>
        [DefaultValue(true)]
        [Description("Draws the 1px rounded surface stroke around the popup.")]
        public bool ShowBorder
        {
            get { return _showBorder; }
            set
            {
                if (_showBorder == value)
                {
                    return;
                }

                _showBorder = value;
                Invalidate();
            }
        }

        /// <summary>Adds the system drop shadow; changing it recreates the window handle because the style is fixed at creation.</summary>
        [DefaultValue(true)]
        [Description("Adds the system drop shadow; changing it recreates the window handle because the style is fixed at creation.")]
        public bool ShowShadow
        {
            get { return _showShadow; }
            set
            {
                if (_showShadow == value)
                {
                    return;
                }

                _showShadow = value;
                if (IsHandleCreated)
                {
                    RecreateHandle();
                    ApplyRoundedRegion();
                }
            }
        }

        /// <summary>
        /// A popup that is meant to leave the caret where it is has to appear without taking it.
        /// WM_MOUSEACTIVATE only answers the clicks that arrive afterwards; the show itself would
        /// move the focus away from the owner and close a list the caller was typing into.
        /// </summary>
        protected override bool ShowWithoutActivation
        {
            get { return NoActivate; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_themeSubscription == null)
            {
                _themeSubscription = new ThemeSubscription(this, OnThemeChanged);
            }
        }

        /// <summary>Follows the palette unless the host repainted the surface itself.</summary>
        private void OnThemeChanged()
        {
            Color next = ApplicationThemeManager.Palette.AcrylicBackgroundFillDefault;
            if (_surface.Equals(BackColor))
            {
                BackColor = next;
            }

            _surface = next;
            Invalidate();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                if (_showShadow)
                {
                    cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                }

                return cp;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Rectangle work = Screen.FromRectangle(Bounds).WorkingArea;
            int x = Math.Max(work.Left, Math.Min(Left, work.Right - Width));
            int y = Math.Max(work.Top, Math.Min(Top, work.Bottom - Height));
            if (x != Left || y != Top)
            {
                Location = new Point(x, y);
            }

            ApplyRoundedRegion();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (IsHandleCreated)
            {
                ApplyRoundedRegion();
            }
        }

        private void ApplyRoundedRegion()
        {
            RegionOwner.Apply(this, ref _roundedRegion, new RectangleF(0, 0, Width, Height), FluentGraphics.PopupCornerRadius);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                RegionOwner.Release(ref _roundedRegion);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            base.OnPaint(e);
            FluentGraphics.SetupGraphics(e.Graphics);
            if (_showBorder)
            {
                using (var pen = new Pen(ApplicationThemeManager.Palette.SurfaceStrokeDefault, 1f))
                {
                    FluentGraphics.DrawRoundedRect(e.Graphics, pen, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), FluentGraphics.PopupCornerRadius);
                }
            }
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (!NoActivate)
            {
                Close();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                Close();
                e.Handled = true;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (NoActivate && m.Msg == WM_MOUSEACTIVATE)
            {
                m.Result = (IntPtr)MA_NOACTIVATE;
                return;
            }

            base.WndProc(ref m);
        }

        /// <summary>Positions the popup below (or above) the anchor, keeping it on screen.</summary>
        public void ShowBelow(Control anchor, int popupHeight, int popupWidth = 0)
        {
            Bounds = PlacePopup(anchor, popupHeight, popupWidth);
            Show(anchor.FindForm());
        }

        /// <summary>
        /// Where the popup goes: under the anchor unless the work area has no room there, and inside
        /// the work area either way. Flipping above is no good on a short screen, and a list wider
        /// than the monitor cannot be reached at either end, so both get held to the work area.
        /// </summary>
        private Rectangle PlacePopup(Control anchor, int popupHeight, int popupWidth)
        {
            Rectangle work = Screen.FromControl(anchor).WorkingArea;
            Point below = anchor.PointToScreen(new Point(0, anchor.Height));
            Point above = anchor.PointToScreen(new Point(0, -popupHeight));
            int height = Math.Min(Math.Max(popupHeight, 1), work.Height);
            int width = popupWidth > 0 ? popupWidth : Math.Max(anchor.Width, 120);
            width = Math.Min(width, work.Width);
            Point location = below.Y + height <= work.Bottom ? below : above;

            location.Y = Math.Min(location.Y, work.Bottom - height);
            location.X = Math.Min(location.X, work.Right - width);
            location.Y = Math.Max(location.Y, work.Top);
            location.X = Math.Max(location.X, work.Left);
            return new Rectangle(location, new Size(width, height));
        }
    }

    /// <summary>
    /// Owner-drawn Fluent list used inside popups: 32px items, subtle hover fill,
    /// accent selection pill.
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentListControlDesigner))]
    public class FluentDropDownList : FluentControlBase
    {
        /// <summary>Reports as a list whose rows an assistive reader can walk.</summary>
        protected override AccessibleRole DefaultAccessibleRole => AccessibleRole.List;

        private IList _items = new List<object>();
        private readonly ListBinding _binding;
        private int _selectedIndex = -1;
        private int _hoverIndex = -1;
        private int _scrollOffset;
        private bool _userScrolled;
        private Func<object, string> _textSelector;

        public event EventHandler ItemClicked;
        public event EventHandler SelectedIndexChanged;

        public FluentDropDownList()
        {
            TabStop = true;
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;

            _binding = new ListBinding(this);
            _items = _binding.CreateUnboundList();
            _binding.ListChanged += OnBindingListChanged;
            _binding.PositionChanged += (s, e) => SelectedIndex = _binding.Position;
        }

        /// <summary>
        /// Keeps the designer from writing item code into a control whose list comes from
        /// <see cref="DataSource"/>: reloading the form would otherwise add those items on top of the bound ones.
        /// </summary>
        public bool ShouldSerializeItems()
        {
            return DataSource == null && Items.Count > 0;
        }

        [Category("Data")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Localizable(true)]
        [Editor("System.Windows.Forms.Design.ListControlStringCollectionEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor")]
        [Description("The rows listed while no DataSource is bound.")]
        public IList Items
        {
            get { return _items; }
            set
            {
                if (_binding.DataSource != null)
                {
                    throw new InvalidOperationException("Items collection cannot be modified when the DataSource property is set.");
                }

                _binding.UnboundItems = value ?? _binding.CreateUnboundList();
                _items = _binding.UnboundItems;
                _scrollOffset = 0;
                Invalidate();
            }
        }

        /// <summary>Bindable list source (IList, IListSource, BindingSource, DataTable, DataSet…).</summary>
        [Category("Data")]
        [DefaultValue(null)]
        [RefreshProperties(RefreshProperties.Repaint)]
        [AttributeProvider(typeof(IListSource))]
        [TypeConverter(typeof(WinformUi.Design.DataSourceReferenceConverter))]
        [Description("Bindable list source (IList, IListSource, BindingSource, DataTable, DataSet...).")]
        public object DataSource
        {
            get { return _binding.DataSource; }
            set
            {
                if (!Equals(_binding.DataSource, value))
                {
                    _binding.DataSource = value;
                    _binding.Rebind();
                }
            }
        }

        /// <summary>Member of a DataSet/ITypedList source to bind (e.g. a table name).</summary>
        [Category("Data")]
        [DefaultValue("")]
        [RefreshProperties(RefreshProperties.Repaint)]
        [Description("Member of a DataSet/ITypedList source to bind (e.g. a table name).")]
        public string DataMember
        {
            get { return _binding.DataMember; }
            set
            {
                if (_binding.DataMember != value)
                {
                    _binding.DataMember = value ?? string.Empty;
                    _binding.Rebind();
                }
            }
        }

        /// <summary>Property of the items used as display text.</summary>
        [Category("Data")]
        [DefaultValue("")]
        [Description("Property of the items used as display text.")]
        public string DisplayMember
        {
            get { return _binding.DisplayMember; }
            set
            {
                _binding.DisplayMember = value ?? string.Empty;
                Invalidate();
            }
        }

        /// <summary>Property of the items used as <see cref="SelectedValue"/>.</summary>
        [Category("Data")]
        [DefaultValue("")]
        [Description("Property of the items used as SelectedValue.")]
        public string ValueMember
        {
            get { return _binding.ValueMember; }
            set { _binding.ValueMember = value ?? string.Empty; }
        }

        /// <summary>Value of the selected item's <see cref="ValueMember"/> (the item itself when unset).</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object SelectedValue
        {
            get { return _binding.GetItemValue(SelectedItem); }
            set
            {
                if (value == null)
                {
                    SelectedIndex = -1;
                    return;
                }

                for (int i = 0; i < _items.Count; i++)
                {
                    if (Equals(_binding.GetItemValue(_items[i]), value))
                    {
                        SelectedIndex = i;
                        return;
                    }
                }

                // Nothing carries that value: clear the selection rather than leave the caller reading
                // an item they never asked for.
                SelectedIndex = -1;
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<object, string> TextSelector
        {
            get { return _textSelector; }
            set { _textSelector = value; Invalidate(); }
        }

        [DefaultValue(-1)]
        [Browsable(false)]
        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (_selectedIndex != value)
                {
                    _selectedIndex = value;
                    _userScrolled = false;
                    EnsureVisibleIfSized(value);
                    OnSelectedIndexChanged(EventArgs.Empty);
                    Invalidate();
                }

                _binding.SetPosition(value);
            }
        }

        [Browsable(false)]
        public object SelectedItem
        {
            get { return _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null; }
        }

        protected virtual void OnItemClicked(EventArgs e)
        {
            ItemClicked?.Invoke(this, e);
        }

        protected virtual void OnSelectedIndexChanged(EventArgs e)
        {
            SelectedIndexChanged?.Invoke(this, e);
        }

        [Description("Height of one row, in device pixels.")]
        public int ItemHeight => Scale(32);

        private string GetItemText(object item)
        {
            if (_textSelector != null)
            {
                return _textSelector(item);
            }

            return _binding.GetItemText(item);
        }

        /// <summary>
        /// Re-reads the item list after an edit this control cannot observe — a change through
        /// the indexer, or a mutation of a list assigned to <see cref="Items" /> — reconciling
        /// selection and repaint with the current contents.
        /// </summary>
        public void RefreshItems()
        {
            OnBindingListChanged(this, EventArgs.Empty);
        }

        private void OnBindingListChanged(object sender, EventArgs e)
        {
            IList current = _binding.CurrentItems;
            if (!ReferenceEquals(current, _items))
            {
                _items = current;
                _scrollOffset = 0;
            }

            if (_binding.DataSource != null)
            {
                SelectedIndex = _binding.Position;
            }
            else if (_selectedIndex >= _items.Count)
            {
                // Through the property, so the host sees the selection it lost when the
                // bound list shrank under it.
                SelectedIndex = -1;
            }

            Invalidate();
        }

        private void EnsureVisibleIfSized(int index)
        {
            // Before layout the Height is the control default (< one row); scrolling
            // with it would push every item above the selection out of view.
            if (index >= 0 && Height >= ItemHeight)
            {
                EnsureVisible(index);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (!_userScrolled)
            {
                _scrollOffset = 0;
                EnsureVisibleIfSized(_selectedIndex);
            }
        }

        private void EnsureVisible(int index)
        {
            if (index < 0)
            {
                return;
            }

            int top = index * ItemHeight;
            if (top < _scrollOffset)
            {
                _scrollOffset = top;
            }
            else if (top + ItemHeight > _scrollOffset + Height)
            {
                _scrollOffset = top + ItemHeight - Height;
            }
        }

        private int IndexAt(Point point)
        {
            int index = (point.Y + _scrollOffset) / ItemHeight;
            return index >= 0 && index < _items.Count ? index : -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = IndexAt(e.Location);
            if (_hoverIndex != index)
            {
                _hoverIndex = index;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                int index = IndexAt(e.Location);
                if (index >= 0)
                {
                    SelectedIndex = index;
                    OnItemClicked(EventArgs.Empty);
                }
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _userScrolled = true;
            int maxOffset = Math.Max(0, _items.Count * ItemHeight - Height);
            _scrollOffset = Math.Max(0, Math.Min(maxOffset, _scrollOffset - e.Delta / 2));
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Up:
                case Keys.Down:
                case Keys.Home:
                case Keys.End:
                case Keys.Enter:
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
                case Keys.Down:
                    if (_selectedIndex < _items.Count - 1) SelectedIndex++;
                    e.Handled = true;
                    break;
                case Keys.Up:
                    if (_selectedIndex > 0) SelectedIndex--;
                    e.Handled = true;
                    break;
                case Keys.Home:
                    if (_items.Count > 0) SelectedIndex = 0;
                    e.Handled = true;
                    break;
                case Keys.End:
                    if (_items.Count > 0) SelectedIndex = _items.Count - 1;
                    e.Handled = true;
                    break;
                case Keys.Enter:
                    if (_selectedIndex >= 0) OnItemClicked(EventArgs.Empty);
                    e.Handled = true;
                    break;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);

            FluentPalette p = Palette;
            Color background = p.AcrylicBackgroundFillDefault;
            using (var brush = new SolidBrush(background))
            {
                g.FillRectangle(brush, ClientRectangle);
            }

            int first = _scrollOffset / ItemHeight;
            int last = Math.Min(_items.Count - 1, (_scrollOffset + Height) / ItemHeight);

            for (int i = first; i <= last; i++)
            {
                float y = i * ItemHeight - _scrollOffset;
                var itemRect = new RectangleF(4, y + 2, Width - 8, ItemHeight - 4);

                bool selected = i == _selectedIndex;
                bool hovered = i == _hoverIndex;

                Color fill = selected || hovered
                    ? AccentColor.Blend(p.SubtleFillSecondary, background)
                    : Color.Transparent;

                if (fill.A > 0)
                {
                    using (var brush = new SolidBrush(fill))
                    {
                        FluentGraphics.FillRoundedRect(g, brush, itemRect, FluentGraphics.ControlCornerRadius);
                    }
                }

                if (selected)
                {
                    using (var brush = new SolidBrush(p.SystemAccentColorPrimary))
                    {
                        FluentGraphics.FillRoundedRect(g, brush, new RectangleF(itemRect.X + 2, itemRect.Y + (itemRect.Height - 16) / 2f, 3, 16), 1.5f);
                    }
                }

                string text = GetItemText(_items[i]);
                using (var format = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
                {
                    FluentGraphics.DrawText(g, text, Font, p.TextFillPrimary, new RectangleF(itemRect.X + 12, itemRect.Y, itemRect.Width - 16, itemRect.Height), format);
                }
            }
        }
    }
}
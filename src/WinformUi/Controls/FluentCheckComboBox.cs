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
    /// Multi-selection combo box: a Fluent shell with a chevron that opens a checkable list. Checked items are summarised inside the shell and the
    /// drop-down stays open while ticking boxes. Supports the same data binding as the list controls.
    /// </summary>
    [ToolboxItem(true)]
    [Designer(typeof(WinformUi.Design.FluentListControlDesigner))]
    [DefaultEvent("CheckedItemsChanged")]
    [DefaultProperty("CheckedItems")]
    public class FluentCheckComboBox : Control, IFluentAccessibleState
    {
        /// <summary>Reports as a combo box that drops down a list.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.ComboBox);
        }

        AccessibleStates IFluentAccessibleState.AccessibleStateExtras
        {
            get { return _droppedDown ? AccessibleStates.Expanded : AccessibleStates.Collapsed; }
        }
        private readonly List<object> _checked = new List<object>();
        private readonly ListBinding _binding;
        private IList _items = new List<object>();
        private Func<object, string> _textSelector;
        private FluentPopupForm _popup;
        private FluentCheckedListBox _list;
        private bool _hovered;
        private bool _droppedDown;
        private string _separator = ", ";
        private string _placeholderText = string.Empty;
        private int _maxDropDownHeight = 320;
        private int _maxSelectedItemsDisplay;
        private bool _keepDropDownOpen = true;
        private ThemeSubscription _themeSubscription;

        public event EventHandler CheckedItemsChanged;
        public event EventHandler DropDownOpened;
        public event EventHandler DropDownClosed;

        protected override void OnPaintBackground(PaintEventArgs e) => ControlHelper.PaintFullBackground(this, e.Graphics);

        public FluentCheckComboBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Font = FluentTypography.Body;
            Size = new Size(240, 32);
            Cursor = Cursors.Hand;
            TabStop = true;

            _binding = new ListBinding(this);
            _items = _binding.CreateUnboundList();
            _binding.ListChanged += OnBindingListChanged;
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
        [Description("The checkable items shown while no DataSource is bound.")]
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
                bool dropped = PruneChecked();
                SyncList();
                if (dropped)
                {
                    OnCheckedItemsChanged(EventArgs.Empty);
                }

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

        [Category("Data")]
        [DefaultValue("")]
        [RefreshProperties(RefreshProperties.Repaint)]
        [Description("Member of a bound DataSet or ITypedList source to take the items from.")]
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

        [Category("Data")]
        [DefaultValue("")]
        [Description("Property of the items used as display text.")]
        public string DisplayMember
        {
            get { return _binding.DisplayMember; }
            set
            {
                _binding.DisplayMember = value ?? string.Empty;
                SyncList();
                Invalidate();
            }
        }

        [Category("Data")]
        [DefaultValue("")]
        [Description("Property of the items used as SelectedValue.")]
        public string ValueMember
        {
            get { return _binding.ValueMember; }
            set { _binding.ValueMember = value ?? string.Empty; }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<object, string> TextSelector
        {
            get { return _textSelector; }
            set { _textSelector = value; SyncList(); Invalidate(); }
        }

        /// <summary>Text between checked items inside the shell.</summary>
        [DefaultValue(", ")]
        [Category("Fluent")]
        [Localizable(true)]
        [Description("Text between checked items inside the shell.")]
        public string Separator
        {
            get { return _separator; }
            set
            {
                _separator = value ?? string.Empty;
                Invalidate();
            }
        }

        /// <summary>Text shown while nothing is checked.</summary>
        [DefaultValue("")]
        [Category("Fluent")]
        [Localizable(true)]
        [Description("Text shown while nothing is checked.")]
        public string PlaceholderText
        {
            get { return _placeholderText; }
            set { _placeholderText = value ?? string.Empty; Invalidate(); }
        }

        /// <summary>Pixel cap for the drop-down; the list scrolls beyond it.</summary>
        [DefaultValue(320)]
        [Category("Fluent")]
        [Description("Pixel cap for the drop-down; the list scrolls beyond it.")]
        public int MaxDropDownHeight
        {
            get { return _maxDropDownHeight; }
            set { _maxDropDownHeight = Math.Max(32, value); }
        }

        /// <summary>How many checked items are named in the shell before the summary collapses to "+N"; 0 lists all.</summary>
        [DefaultValue(0)]
        [Category("Fluent")]
        [Description("How many checked items are named in the shell before the summary collapses; 0 lists all.")]
        public int MaxSelectedItemsDisplay
        {
            get { return _maxSelectedItemsDisplay; }
            set { _maxSelectedItemsDisplay = Math.Max(0, value); Invalidate(); }
        }

        /// <summary>Whether the drop-down closes after an item is ticked.</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Whether the drop-down closes after an item is ticked.")]
        public bool KeepDropDownOpen
        {
            get { return _keepDropDownOpen; }
            set { _keepDropDownOpen = value; }
        }

        [Browsable(false)]
        public bool DroppedDown => _droppedDown;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IList CheckedItems
        {
            get
            {
                var result = new List<object>();
                foreach (int index in SortedChecked())
                {
                    if (index < _items.Count)
                    {
                        result.Add(_items[index]);
                    }
                }

                return result;
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IList CheckedValues
        {
            get
            {
                var result = new List<object>();
                foreach (int index in SortedChecked())
                {
                    if (index < _items.Count)
                    {
                        result.Add(_binding.GetItemValue(_items[index]));
                    }
                }

                return result;
            }
        }

        [Browsable(false)]
        public IEnumerable<int> CheckedIndices => SortedChecked();

        protected FluentPalette Palette => ApplicationThemeManager.Palette;

        public bool GetItemChecked(int index)
        {
            return index >= 0 && index < _items.Count && _checked.Contains(_items[index]);
        }

        public void SetItemChecked(int index, bool value)
        {
            if (index < 0 || index >= _items.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            bool current = GetItemChecked(index);
            if (current == value)
            {
                return;
            }

            if (value)
            {
                _checked.Add(_items[index]);
            }
            else
            {
                _checked.Remove(_items[index]);
            }

            SyncList();
            OnCheckedItemsChanged(EventArgs.Empty);
            Invalidate();
        }

        public void SelectAll()
        {
            SetAll(true);
        }

        public void ClearSelection()
        {
            SetAll(false);
        }

        /// <summary>The shell text: checked items joined with <see cref="Separator"/>, or the placeholder.</summary>
        [Description("The shell text: checked items joined with Separator, or the placeholder.")]
        public string SummaryText
        {
            get
            {
                List<int> indices = SortedChecked();
                if (indices.Count == 0)
                {
                    return string.Empty;
                }

                var parts = new List<string>();
                int shown = _maxSelectedItemsDisplay > 0 ? Math.Min(_maxSelectedItemsDisplay, indices.Count) : indices.Count;
                for (int i = 0; i < shown; i++)
                {
                    parts.Add(GetItemText(_items[indices[i]]));
                }

                if (indices.Count > shown)
                {
                    parts.Add("+" + (indices.Count - shown));
                }

                return string.Join(_separator, parts.ToArray());
            }
        }

        protected virtual void OnCheckedItemsChanged(EventArgs e)
        {
            CheckedItemsChanged?.Invoke(this, e);
        }

        private void SetAll(bool value)
        {
            if (value)
            {
                var added = new List<object>();
                for (int i = 0; i < _items.Count; i++)
                {
                    if (!_checked.Contains(_items[i]))
                    {
                        added.Add(_items[i]);
                    }
                }

                if (added.Count == 0)
                {
                    return;
                }

                foreach (object item in added)
                {
                    _checked.Add(item);
                }
            }
            else
            {
                if (_checked.Count == 0)
                {
                    return;
                }

                _checked.Clear();
            }

            // A set already in the requested state has nothing to report, and a host that redraws
            // its own summary on this event would be told about a change that did not happen.
            SyncList();
            OnCheckedItemsChanged(EventArgs.Empty);
            Invalidate();
        }

        private List<int> SortedChecked()
        {
            var indices = new List<int>();
            for (int i = 0; i < _items.Count; i++)
            {
                if (_checked.Contains(_items[i]))
                {
                    indices.Add(i);
                }
            }

            return indices;
        }

        /// <summary>
        /// Drops checked objects that are no longer offered, so state cannot leak across lists.
        /// Reports whether anything went, which is a change the host has to hear about.
        /// </summary>
        private bool PruneChecked()
        {
            var stale = new List<object>();
            foreach (object item in _checked)
            {
                if (!_items.Contains(item))
                {
                    stale.Add(item);
                }
            }

            foreach (object item in stale)
            {
                _checked.Remove(item);
            }

            return stale.Count > 0;
        }

        private string GetItemText(object item)
        {
            return _textSelector != null ? _textSelector(item) : _binding.GetItemText(item);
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
            // Checks follow the items themselves, so an insert or a removal in the middle leaves the
            // remaining selections on the entries they belong to.
            _items = _binding.CurrentItems;
            bool dropped = PruneChecked();
            SyncList();
            if (dropped)
            {
                OnCheckedItemsChanged(EventArgs.Empty);
            }

            Invalidate();
        }

        private void SyncList()
        {
            if (_list == null || _list.IsDisposed)
            {
                return;
            }

            _list.Items = _items;
            for (int i = 0; i < _items.Count; i++)
            {
                _list.SetItemChecked(i, GetItemChecked(i));
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            // The subscription releases itself when the control is disposed, but a fresh one on
            // every handle creation would stack up on the theme event whenever the handle is rebuilt.
            if (_themeSubscription == null)
            {
                _themeSubscription = new ThemeSubscription(this, () => Invalidate());
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                if (!Focused)
                {
                    Focus();
                }

                if (_droppedDown)
                {
                    CloseDropDown();
                }
                else
                {
                    OpenDropDown();
                }
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Up:
                case Keys.Down:
                case Keys.Enter:
                case Keys.Space:
                case Keys.F4:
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
                case Keys.F4:
                case Keys.Space:
                case Keys.Enter:
                    if (_droppedDown) CloseDropDown();
                    else OpenDropDown();
                    e.Handled = true;
                    break;
                case Keys.Escape:
                    if (_droppedDown) CloseDropDown();
                    e.Handled = true;
                    break;
            }
        }

        public void OpenDropDown()
        {
            if (_droppedDown || !Enabled || _items.Count == 0)
            {
                return;
            }

            _popup = new FluentPopupForm();
            _list = new FluentCheckedListBox
            {
                TextSelector = _textSelector ?? (_binding.DisplayMember.Length > 0 ? (Func<object, string>)_binding.GetItemText : null),
                Dock = DockStyle.Fill
            };
            _list.Items = _items;
            for (int i = 0; i < _items.Count; i++)
            {
                _list.SetItemChecked(i, GetItemChecked(i));
            }

            _list.ItemCheck += (s, args) =>
            {
                if (args.Index < 0 || args.Index >= _items.Count)
                {
                    return;
                }

                bool value = args.NewValue != CheckState.Unchecked;
                if (value == GetItemChecked(args.Index))
                {
                    return;
                }

                if (value)
                {
                    _checked.Add(_items[args.Index]);
                }
                else
                {
                    _checked.Remove(_items[args.Index]);
                }

                OnCheckedItemsChanged(EventArgs.Empty);
                Invalidate();

                if (!_keepDropDownOpen)
                {
                    CloseDropDown();
                }
            };

            _popup.FormClosed += (s, e) =>
            {
                _droppedDown = false;
                _popup = null;
                _list = null;
                DropDownClosed?.Invoke(this, EventArgs.Empty);
                Invalidate();
            };

            var padding = new Padding(4);
            _popup.Padding = padding;
            _popup.Controls.Add(_list);

            int height = Math.Min(_items.Count * _list.ItemHeight + 8, _maxDropDownHeight);
            _droppedDown = true;
            _popup.ShowBelow(this, height);
            _list.Focus();
            DropDownOpened?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        public void CloseDropDown()
        {
            if (_popup != null)
            {
                _popup.Close();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);

            Color fill;
            if (!Enabled)
            {
                fill = ControlHelper.BlendOverParent(this, Palette.ControlFillDisabled);
            }
            else if (_hovered || _droppedDown)
            {
                fill = ControlHelper.BlendOverParent(this, Palette.ControlFillSecondary);
            }
            else
            {
                fill = ControlHelper.BlendOverParent(this, Palette.ControlFillDefault);
            }

            var bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (var brush = new SolidBrush(fill))
            {
                FluentGraphics.FillRoundedRect(g, brush, bounds, FluentGraphics.ControlCornerRadius);
            }

            FluentGraphics.DrawElevationBorder(g, bounds, FluentGraphics.ControlCornerRadius, Palette);

            if (Focused && Enabled)
            {
                using (var brush = new SolidBrush(Palette.SystemAccentColorPrimary))
                using (var path = FluentGraphics.RoundedRect(bounds, FluentGraphics.ControlCornerRadius))
                {
                    g.SetClip(path);
                    g.FillRectangle(brush, bounds.X, bounds.Bottom - 2f, bounds.Width, 2f);
                    g.ResetClip();
                }
            }

            string text = SummaryText;
            bool placeholder = text.Length == 0;
            Color textColor = placeholder
                ? (Enabled ? Palette.TextPlaceholder : Palette.TextFillDisabled)
                : Enabled ? Palette.TextFillPrimary : Palette.TextFillDisabled;

            using (var format = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                FluentGraphics.DrawText(g, placeholder ? _placeholderText : text, Font, textColor, new RectangleF(12, 0, Width - 44, Height), format);
            }

            Color chevronColor = Enabled ? Palette.TextFillSecondary : Palette.TextFillDisabled;
            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph(0xE70D), FluentTypography.Icon(9f), chevronColor, new RectangleF(Width - 28, (Height - 16) / 2f, 16, 16));

            if (Focused && ShowFocusCues && !_droppedDown)
            {
                FluentGraphics.DrawFocusVisual(g, new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f), FluentGraphics.ControlCornerRadius, Palette);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                CloseDropDown();
                _themeSubscription?.Dispose();
                _themeSubscription = null;
            }

            base.Dispose(disposing);
        }
    }
}

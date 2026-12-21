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
    /// <summary>
    /// Fluent items control: 32px rows, subtle hover,
    /// accent selection pill, single or multiple selection, wheel scrolling.
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentListControlDesigner))]
    public class FluentListBox : FluentControlBase
    {
        /// <summary>Reports as a list whose rows an assistive reader can walk.</summary>
        protected override AccessibleRole DefaultAccessibleRole => AccessibleRole.List;

        private IList _items = new List<object>();
        private readonly ListBinding _binding;
        private readonly HashSet<int> _selectedIndices = new HashSet<int>();
        private int _selectedIndex = -1;
        private int _hoverIndex = -1;
        private int _scrollOffset;
        private Func<object, string> _textSelector;
        private bool _multiSelect;

        public event EventHandler SelectedIndexChanged;
        public event EventHandler ItemClicked;

        public FluentListBox()
        {
            Size = new Size(220, 160);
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
        public virtual IList Items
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
                _selectedIndices.Clear();

                // Through the property: a swapped list drops a selection the host is still reading.
                SelectedIndex = -1;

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

        [DefaultValue(false)]
        [Category("Fluent")]
        [Description("Whether several rows can be selected at once.")]
        public bool MultiSelect
        {
            get { return _multiSelect; }
            set
            {
                _multiSelect = value;
                if (!value && _selectedIndices.Count > 1)
                {
                    _selectedIndices.Clear();
                    if (_selectedIndex >= 0)
                    {
                        _selectedIndices.Add(_selectedIndex);
                    }

                    Invalidate();
                }
            }
        }

        [DefaultValue(-1)]
        [Browsable(false)]
        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                // A row the list does not have cannot be scrolled to or painted, and the caller
                // would be left reading a selection no row answers to, so it counts as none.
                int index = value < -1 || value >= _items.Count ? -1 : value;
                if (_selectedIndex != index)
                {
                    _selectedIndex = index;
                    _selectedIndices.Clear();
                    if (index >= 0)
                    {
                        _selectedIndices.Add(index);
                        EnsureVisible(index);
                    }

                    OnSelectedIndexChanged(EventArgs.Empty);
                    Invalidate();
                }

                _binding.SetPosition(index);
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object SelectedItem
        {
            get { return _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null; }
            set { SelectedIndex = value == null ? -1 : _items.IndexOf(value); }
        }

        /// <summary>
        /// The rows the caller holds selected. A snapshot, so walking it while the selection moves
        /// underneath cannot invalidate the enumerator.
        /// </summary>
        [Browsable(false)]
        public IEnumerable<int> SelectedIndices => new List<int>(_selectedIndices);

        protected virtual void OnSelectedIndexChanged(EventArgs e)
        {
            SelectedIndexChanged?.Invoke(this, e);
        }

        protected virtual void OnItemClicked(EventArgs e)
        {
            ItemClicked?.Invoke(this, e);
        }

        [Description("Height of one row, in device pixels.")]
        public virtual int ItemHeight => Scale(32);

        /// <summary>Height of any fixed header area above the scrollable rows.</summary>
        protected virtual int RowsTop => 0;

        protected int ScrollOffset
        {
            get { return _scrollOffset; }
            set { _scrollOffset = value; }
        }

        protected string GetItemText(object item)
        {
            return _textSelector != null ? _textSelector(item) : _binding.GetItemText(item);
        }

        /// <summary>
        /// Re-reads the item list after an edit this control cannot observe — a change through
        /// the indexer, or a mutation of a list assigned to <see cref="Items" /> — reconciling
        /// selection, scroll and repaint with the current contents.
        /// </summary>
        public void RefreshItems()
        {
            OnBindingListChanged(this, EventArgs.Empty);
        }

        protected virtual void OnBindingListChanged(object sender, EventArgs e)
        {
            IList current = _binding.CurrentItems;
            bool listSwapped = !ReferenceEquals(current, _items);
            _items = current;

            if (_binding.DataSource != null)
            {
                if (listSwapped)
                {
                    _selectedIndices.Clear();
                    _scrollOffset = 0;
                    // Through the property: swapping the source can drop a selection the host is
                    // still reading.
                    SelectedIndex = -1;
                }

                SelectedIndex = _binding.Position;
            }
            else if (listSwapped)
            {
                _selectedIndices.Clear();
                _scrollOffset = 0;
                SelectedIndex = -1;
            }
            else
            {
                _selectedIndices.RemoveWhere(i => i >= _items.Count);
                if (_selectedIndex >= _items.Count)
                {
                    // Through the property, so the host hears about a selection the collection
                    // change removed from under it.
                    SelectedIndex = -1;
                }
            }

            ClampScroll();
            Invalidate();
        }

        /// <summary>Keeps the viewport inside a list that shrank or a box that grew.</summary>
        private void ClampScroll()
        {
            int content = _items.Count * ItemHeight;
            int viewport = Height - RowsTop;
            int max = Math.Max(0, content - viewport);
            if (_scrollOffset > max)
            {
                _scrollOffset = max;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ClampScroll();
            Invalidate();
        }

        private void EnsureVisible(int index)
        {
            if (index < 0) return;
            int viewport = Height - RowsTop;
            int top = index * ItemHeight;
            if (top < _scrollOffset) _scrollOffset = top;
            else if (top + ItemHeight > _scrollOffset + viewport) _scrollOffset = top + ItemHeight - viewport;
        }

        protected virtual int IndexAt(Point point)
        {
            if (point.Y < RowsTop) return -1;
            int index = (point.Y - RowsTop + _scrollOffset) / ItemHeight;
            return index >= 0 && index < _items.Count ? index : -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = IndexAt(e.Location);
            if (_hoverIndex != index)
            {
                int previous = _hoverIndex;
                _hoverIndex = index;
                InvalidateHover(previous);
                InvalidateHover(index);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            int previous = _hoverIndex;
            _hoverIndex = -1;
            InvalidateHover(previous);
        }

        /// <summary>
        /// Hover only touches one row's pill, so the repaint stops at that row instead of walking
        /// every visible row on each mouse message.
        /// </summary>
        private void InvalidateHover(int index)
        {
            if (index < 0 || index >= _items.Count)
            {
                return;
            }

            int row = ItemHeight;
            int top = RowsTop + index * row - _scrollOffset;
            if (top >= Height)
            {
                return;
            }

            if (top < 0)
            {
                top = 0;
            }

            Invalidate(new Rectangle(0, top, Width, Math.Min(row, Height - top)));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            int index = IndexAt(e.Location);
            if (index < 0) return;

            if (_multiSelect && (ModifierKeys & Keys.Control) == Keys.Control)
            {
                if (!_selectedIndices.Add(index))
                {
                    _selectedIndices.Remove(index);
                }

                // The anchor has to name a row the selection still holds: leaving it on a row the
                // click just deselected makes SelectedItem report something SelectedIndices lacks.
                SetAnchor(_selectedIndices.Contains(index) ? index : NearestSelected(index));
            }
            else
            {
                _selectedIndices.Clear();
                _selectedIndices.Add(index);
                SelectedIndex = index;
            }

            OnItemClicked(EventArgs.Empty);
            Invalidate();
        }

        /// <summary>
        /// Moves the anchor without touching the multi selection the caller just built, which is what
        /// the <see cref="SelectedIndex" /> setter would do to it.
        /// </summary>
        private void SetAnchor(int index)
        {
            if (_selectedIndex != index)
            {
                _selectedIndex = index;
                if (index >= 0)
                {
                    EnsureVisible(index);
                }
            }

            _binding.SetPosition(index);
        }

        private int NearestSelected(int around)
        {
            int best = -1;
            int bestDistance = int.MaxValue;
            foreach (int candidate in _selectedIndices)
            {
                int distance = Math.Abs(candidate - around);
                if (distance < bestDistance || (distance == bestDistance && candidate < best))
                {
                    bestDistance = distance;
                    best = candidate;
                }
            }

            return best;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int maxOffset = Math.Max(0, _items.Count * ItemHeight - (Height - RowsTop));
            _scrollOffset = Math.Max(0, Math.Min(maxOffset, _scrollOffset - e.Delta / 2));

            // The rows moved under a pointer that did not, so the highlight follows the rows.
            _hoverIndex = IndexAt(e.Location);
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
            }
        }

        // The focus ring is painted from Focused, and nothing repaints on its own when the caret
        // arrives through Tab, so the ring used to appear only after an unrelated redraw.
        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            PaintRows(g, Height - RowsTop);
        }

        /// <summary>Paints the scrollable row area with the given viewport height.</summary>
        protected void PaintRows(Graphics g, int viewportHeight, float originY = 0f)
        {
            FluentPalette p = Palette;
            Color background = ControlHelper.GetEffectiveBackground(this);

            int first = _scrollOffset / ItemHeight;
            int last = Math.Min(_items.Count - 1, (_scrollOffset + viewportHeight) / ItemHeight);

            for (int i = first; i <= last; i++)
            {
                float y = i * ItemHeight - _scrollOffset;
                var rect = new RectangleF(2, y + originY + 2, Width - 4, ItemHeight - 4);

                bool selected = _selectedIndices.Contains(i);
                bool hovered = i == _hoverIndex;

                if (selected || hovered)
                {
                    Color fill = AccentColor.Blend(p.SubtleFillSecondary, background);
                    using (var brush = new SolidBrush(fill))
                    {
                        FluentGraphics.FillRoundedRect(g, brush, rect, FluentGraphics.ControlCornerRadius);
                    }
                }

                if (selected)
                {
                    using (var brush = new SolidBrush(p.SystemAccentColorPrimary))
                    {
                        FluentGraphics.FillRoundedRect(g, brush, new RectangleF(rect.X + 2, rect.Y + (rect.Height - 16) / 2f, 3, 16), 1.5f);
                    }
                }

                PaintItem(g, i, rect);
            }

            if (Focused && ShowFocusCues && _selectedIndex >= 0)
            {
                float y = _selectedIndex * ItemHeight - _scrollOffset;
                if (y >= -ItemHeight && y < viewportHeight)
                {
                    var rect = new RectangleF(2, y + originY + 2, Width - 4, ItemHeight - 4);
                    FluentGraphics.DrawFocusVisual(g, rect, FluentGraphics.ControlCornerRadius, p);
                }
            }
        }

        /// <summary>Paints one row; override for custom item layouts.</summary>
        protected virtual void PaintItem(Graphics g, int index, RectangleF rect)
        {
            using (var format = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                FluentGraphics.DrawText(g, GetItemText(_items[index]), Font, Palette.TextFillPrimary, new RectangleF(rect.X + 12, rect.Y, rect.Width - 16, rect.Height), format);
            }
        }
    }

    /// <summary>Column headers of a <see cref="FluentListView"/>; every edit repaints the header row.</summary>
    public sealed class FluentListViewColumnCollection : Collection<string>
    {
        private readonly FluentListView _owner;
        private int _batch;

        internal FluentListViewColumnCollection(FluentListView owner)
        {
            _owner = owner;
        }

        /// <summary>Appends several headers and repaints once.</summary>
        public void AddRange(IEnumerable<string> columns)
        {
            if (columns == null)
            {
                return;
            }

            _batch++;
            try
            {
                foreach (string column in columns)
                {
                    Add(column);
                }
            }
            finally
            {
                _batch--;
            }

            _owner.Invalidate();
        }

        protected override void InsertItem(int index, string item)
        {
            base.InsertItem(index, item);
            Repaint();
        }

        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            Repaint();
        }

        protected override void SetItem(int index, string item)
        {
            base.SetItem(index, item);
            Repaint();
        }

        protected override void ClearItems()
        {
            base.ClearItems();
            Repaint();
        }

        /// <summary>Rows added in a batch paint once at the end of the batch, not once per row.</summary>
        private void Repaint()
        {
            if (_batch == 0)
            {
                _owner.Invalidate();
            }
        }
    }

    /// <summary>
    /// Fluent list view: list mode identical to ListBox,
    /// details mode renders simple text columns under a header row.
    /// </summary>
    public class FluentListView : FluentListBox
    {
        /// <summary>Reports as a table of rows and columns.</summary>
        protected override AccessibleRole DefaultAccessibleRole => AccessibleRole.Table;

        private readonly FluentListViewColumnCollection _columns;
        private Func<object, string[]> _subItemSelector;
        private bool _detailsView;

        public FluentListView()
        {
            _columns = new FluentListViewColumnCollection(this);
        }

        /// <summary>Header captions, one per column; filling it in at run time repaints the view.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentListViewColumnCollection Columns => _columns;

        /// <summary>Extracts column cells for details view.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<object, string[]> SubItemSelector
        {
            get { return _subItemSelector; }
            set { _subItemSelector = value; Invalidate(); }
        }

        [DefaultValue(false)]
        [Category("Fluent")]
        [Description("Whether items are drawn as detail rows under the column header.")]
        public bool DetailsView
        {
            get { return _detailsView; }
            set { _detailsView = value; Invalidate(); }
        }

        [Description("Height of one row; a detail view uses shorter rows.")]
        public override int ItemHeight => _detailsView ? Scale(30) : base.ItemHeight;

        private bool HasHeader => _detailsView && _columns.Count > 0;

        protected override int RowsTop => HasHeader ? Scale(30) : 0;

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            if (!HasHeader)
            {
                base.OnPaint(e);
                return;
            }

            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            FluentPalette p = Palette;

            float[] widths = ColumnWidths();
            float x = 4;
            using (var format = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                for (int c = 0; c < _columns.Count; c++)
                {
                    FluentGraphics.DrawText(g, _columns[c], FluentTypography.Caption, p.TextFillSecondary, new RectangleF(x + 8, 0, widths[c] - 8, RowsTop), format);
                    x += widths[c];
                }
            }

            using (var pen = new Pen(ControlHelper.BlendOverParent(this, p.DividerStrokeDefault), 1f))
            {
                g.DrawLine(pen, 0, RowsTop - 1, Width, RowsTop - 1);
            }

            var state = g.Save();
            // GDI text ignores GDI+ world transforms, so rows are offset explicitly
            // instead of translating the graphics.
            g.SetClip(new Rectangle(0, RowsTop, Width, Height - RowsTop));
            PaintRows(g, Height - RowsTop, RowsTop);
            g.Restore(state);
        }

        private float[] ColumnWidths()
        {
            var widths = new float[_columns.Count];
            float each = (Width - 8) / _columns.Count;
            for (int i = 0; i < widths.Length; i++)
            {
                widths[i] = each;
            }

            return widths;
        }

        protected override void PaintItem(Graphics g, int index, RectangleF rect)
        {
            if (!HasHeader || _subItemSelector == null)
            {
                base.PaintItem(g, index, rect);
                return;
            }

            string[] cells = _subItemSelector(Items[index]) ?? new string[0];
            float[] widths = ColumnWidths();
            float x = rect.X;
            using (var format = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                for (int c = 0; c < _columns.Count; c++)
                {
                    string text = c < cells.Length ? cells[c] : string.Empty;
                    FluentGraphics.DrawText(g, text, Font, Palette.TextFillPrimary, new RectangleF(x + 10, rect.Y, widths[c] - 12, rect.Height), format);
                    x += widths[c];
                }
            }
        }
    }
}
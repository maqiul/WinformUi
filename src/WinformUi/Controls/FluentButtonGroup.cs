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
    /// <summary>How a <see cref="FluentButtonGroup"/> resolves clicks.</summary>
    public enum FluentButtonGroupSelectionMode
    {
        /// <summary>Exactly one segment is selected; clicking the selected segment keeps it selected.</summary>
        Single,
        /// <summary>Any number of segments can be active; clicking toggles.</summary>
        Multiple
    }

    /// <summary>
    /// Segmented button group: several mutually exclusive (or toggleable) commands
    /// painted as one Fluent shell with a single shared outline.
    /// Supports the same data binding as the list controls.
    /// </summary>
    [ToolboxItem(true)]
    [Designer(typeof(WinformUi.Design.FluentListControlDesigner))]
    [DefaultEvent("SelectedIndexChanged")]
    [DefaultProperty("SelectedIndex")]
    public class FluentButtonGroup : FluentControlBase
    {
        /// <summary>The segments are commands sharing one shell, so the group is announced as a group rather than an unlabelled pane.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.Grouping; }
        }

        private const int ShellPadding = 3;
        private const int SegmentGap = 1;
        private const int MinimumSegmentWidth = 56;
        private const int SegmentHorizontalMargin = 14;

        private readonly List<Rectangle> _segments = new List<Rectangle>();
        private readonly ListBinding _binding;
        private readonly HashSet<int> _active = new HashSet<int>();
        private IList _items = new List<object>();
        private Func<object, string> _textSelector;
        private int _selectedIndex = -1;
        private int _hoverIndex = -1;
        private int _pressedSegment = -1;
        private FluentButtonGroupSelectionMode _selectionMode = FluentButtonGroupSelectionMode.Single;
        private ControlAppearance _appearance = ControlAppearance.Primary;
        private float _cornerRadius = FluentGraphics.ControlCornerRadius;

        public event EventHandler SelectedIndexChanged;
        public event EventHandler ItemClicked;

        public FluentButtonGroup()
        {
            Size = new Size(240, 34);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;

            _binding = new ListBinding(this);
            _items = _binding.CreateUnboundList();
            _binding.ListChanged += OnBindingListChanged;
        }

        [Category("Data")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Localizable(true)]
        [Editor("System.Windows.Forms.Design.ListControlStringCollectionEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor")]
        [Description("The segments shown while no DataSource is bound.")]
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
                ResetSelection();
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
        [Description("Property of the items used as the segment caption.")]
        public string DisplayMember
        {
            get { return _binding.DisplayMember; }
            set
            {
                _binding.DisplayMember = value ?? string.Empty;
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
                // a button they never asked for.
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

        /// <summary>Fill used by the active segment; <see cref="ControlAppearance.Secondary"/> paints a neutral pill.</summary>
        [DefaultValue(ControlAppearance.Primary)]
        [Category("Fluent")]
        [Description("Fill used by the active segment; ControlAppearance.Secondary paints a neutral pill.")]
        public ControlAppearance Appearance
        {
            get { return _appearance; }
            set { _appearance = value; Invalidate(); }
        }

        [DefaultValue(FluentButtonGroupSelectionMode.Single)]
        [Category("Behavior")]
        [Description("Whether one segment or any number of them can stay active.")]
        public FluentButtonGroupSelectionMode SelectionMode
        {
            get { return _selectionMode; }
            set
            {
                if (_selectionMode != value)
                {
                    _selectionMode = value;
                    ResetSelection();
                    Invalidate();
                }
            }
        }

        [DefaultValue(FluentGraphics.ControlCornerRadius)]
        [Category("Fluent")]
        [Description("Roundness of the shared shell, in device-independent pixels.")]
        public float CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = Math.Max(0f, value); Invalidate(); }
        }

        [DefaultValue(-1)]
        [Browsable(false)]
        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int clamped = value < -1 ? -1 : (value >= _items.Count ? _items.Count - 1 : value);
                if (_selectedIndex != clamped)
                {
                    _selectedIndex = clamped;
                    _active.Clear();
                    if (clamped >= 0)
                    {
                        _active.Add(clamped);
                    }

                    OnSelectedIndexChanged(EventArgs.Empty);
                    Invalidate();
                }
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object SelectedItem
        {
            get { return _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null; }
            set { SelectedIndex = value == null ? -1 : _items.IndexOf(value); }
        }

        /// <summary>Active segments; a single-item set in <see cref="FluentButtonGroupSelectionMode.Single"/> mode.
        /// A snapshot, so a caller that keeps it cannot watch the set move underneath it.</summary>
        [Browsable(false)]
        public IEnumerable<int> ActiveIndices => new List<int>(_active);

        protected virtual void OnSelectedIndexChanged(EventArgs e)
        {
            SelectedIndexChanged?.Invoke(this, e);
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IList ActiveItems
        {
            get
            {
                var result = new List<object>();
                foreach (int index in SortedActive())
                {
                    if (index < _items.Count)
                    {
                        result.Add(_items[index]);
                    }
                }

                return result;
            }
        }

        public bool GetItemActive(int index)
        {
            return index >= 0 && _active.Contains(index);
        }

        public void SetItemActive(int index, bool value)
        {
            if (index < 0 || index >= _items.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            if (_selectionMode == FluentButtonGroupSelectionMode.Single)
            {
                SelectedIndex = value ? index : -1;
                return;
            }

            bool changed = value ? _active.Add(index) : _active.Remove(index);
            if (!changed)
            {
                return;
            }

            // The focus segment follows whichever segment was last switched on, so SelectedIndex
            // always names an active segment in Multiple mode, or -1 once none are left.
            int focus = value
                ? index
                : _active.Contains(_selectedIndex) ? _selectedIndex : (_active.Count > 0 ? MinActive() : -1);
            if (focus != _selectedIndex)
            {
                _selectedIndex = focus;
                OnSelectedIndexChanged(EventArgs.Empty);
            }

            Invalidate();
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int width = ShellPadding * 2;
            foreach (Rectangle segment in LayoutSegments(Math.Max(1, _items.Count * MinimumSegmentWidth)))
            {
                width += segment.Width + SegmentGap;
            }

            return new Size(Math.Max(MinimumSegmentWidth + ShellPadding * 2, width), Math.Max(30, Font.Height + 16));
        }

        private void ResetSelection()
        {
            _active.Clear();
            _hoverIndex = -1;

            // Through the property: a swapped or shrinking list drops a selection the host is still reading.
            SelectedIndex = -1;
        }

        private int MinActive()
        {
            int min = int.MaxValue;
            foreach (int index in _active)
            {
                min = Math.Min(min, index);
            }

            return min == int.MaxValue ? -1 : min;
        }

        private List<int> SortedActive()
        {
            var indices = new List<int>(_active);
            indices.Sort();
            return indices;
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
            bool swapped = !ReferenceEquals(_binding.CurrentItems, _items);
            _items = _binding.CurrentItems;
            if (swapped)
            {
                ResetSelection();
            }
            else
            {
                _active.RemoveWhere(i => i >= _items.Count);
                if (_selectedIndex >= _items.Count)
                {
                    // Through the property: a shrinking item list drops a selection the host is still reading.
                    SelectedIndex = -1;
                }
            }

            // Segment geometry follows the item list: a click that lands before the next paint
            // otherwise resolves against rectangles for items that are gone.
            Relayout();
            Invalidate();
        }

        private string GetItemText(int index)
        {
            object item = _items[index];
            if (_textSelector != null)
            {
                return _textSelector(item);
            }

            return _binding.GetItemText(item);
        }

        /// <summary>Content-driven segment rectangles, stretched to fill the given width.</summary>
        private List<Rectangle> LayoutSegments(int width)
        {
            var result = new List<Rectangle>();
            int count = _items.Count;
            if (count == 0)
            {
                return result;
            }

            var natural = new int[count];
            int total = 0;
            for (int i = 0; i < count; i++)
            {
                int text = TextRenderer.MeasureText(GetItemText(i), Font).Width;
                natural[i] = Math.Max(MinimumSegmentWidth, text + SegmentHorizontalMargin * 2);
                total += natural[i] + SegmentGap;
            }

            total += ShellPadding * 2 - SegmentGap;
            var sizes = new int[count];
            if (total <= width)
            {
                int extra = width - total;
                int used = 0;
                for (int i = 0; i < count; i++)
                {
                    sizes[i] = count == i + 1
                        ? natural[i] + extra - used
                        : natural[i] + (int)Math.Round(extra * (natural[i] / (double)Math.Max(1, total - ShellPadding * 2)));
                    used += sizes[i] - natural[i];
                }
            }
            else
            {
                int each = Math.Max(1, (width - ShellPadding * 2 - SegmentGap * (count - 1)) / count);
                for (int i = 0; i < count; i++)
                {
                    sizes[i] = each;
                }
            }

            int x = ShellPadding;
            int height = Math.Max(1, Height - ShellPadding * 2);
            for (int i = 0; i < count; i++)
            {
                result.Add(new Rectangle(x, ShellPadding, sizes[i], height));
                x += sizes[i] + SegmentGap;
            }

            return result;
        }

        private void Relayout()
        {
            _segments.Clear();
            _segments.AddRange(LayoutSegments(Width));
        }

        private int HitTest(Point point)
        {
            if (_segments.Count == 0)
            {
                Relayout();
            }

            for (int i = 0; i < _segments.Count; i++)
            {
                if (_segments[i].Contains(point))
                {
                    return i;
                }
            }

            return -1;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Relayout();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = HitTest(e.Location);
            if (_hoverIndex != index)
            {
                _hoverIndex = index;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverIndex != -1)
            {
                _hoverIndex = -1;
                Invalidate();
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Enter:
                case Keys.Space:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int count = _items.Count;
            if (count == 0)
            {
                return;
            }

            switch (e.KeyCode)
            {
                case Keys.Left:
                    SelectedIndex = Math.Max(0, _selectedIndex < 0 ? count - 1 : _selectedIndex - 1);
                    e.Handled = true;
                    break;
                case Keys.Right:
                    SelectedIndex = _selectedIndex >= count - 1 ? 0 : _selectedIndex + 1;
                    e.Handled = true;
                    break;
                case Keys.Enter:
                case Keys.Space:
                    if (_selectedIndex >= 0)
                    {
                        SetItemActive(_selectedIndex, !_active.Contains(_selectedIndex));
                        ItemClicked?.Invoke(this, EventArgs.Empty);
                    }

                    e.Handled = true;
                    break;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            Relayout();

            var shell = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, Palette.ControlAltFillSecondary)))
            {
                FluentGraphics.FillRoundedRect(g, brush, shell, _cornerRadius);
            }

            using (var pen = new Pen(ControlHelper.BlendOverParent(this, Palette.CardStrokeDefaultSolid), 1f))
            {
                FluentGraphics.DrawRoundedRect(g, pen, shell, _cornerRadius);
            }

            bool accent = _appearance == ControlAppearance.Primary;
            for (int i = 0; i < _segments.Count; i++)
            {
                RectangleF rect = _segments[i];
                bool active = _active.Contains(i);
                bool hovered = i == _hoverIndex && Enabled;
                var inner = FluentGraphics.Deflate(rect, 1f);

                if (active)
                {
                    Color fill = accent
                        ? (IsPressed && _pressedSegment == i ? Palette.AccentFillTertiary : Palette.AccentFillDefault)
                        : ControlHelper.BlendOverParent(this, hovered ? Palette.SubtleFillTertiary : Palette.SubtleFillSecondary);
                    using (var brush = new SolidBrush(fill))
                    {
                        FluentGraphics.FillRoundedRect(g, brush, inner, Math.Max(0f, _cornerRadius - 1f));
                    }
                }
                else if (hovered)
                {
                    using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, Palette.SubtleFillSecondary)))
                    {
                        FluentGraphics.FillRoundedRect(g, brush, inner, Math.Max(0f, _cornerRadius - 1f));
                    }
                }

                Color fore;
                if (!Enabled)
                {
                    fore = active && accent ? Palette.TextOnAccentDisabled : Palette.TextFillDisabled;
                }
                else if (active && accent)
                {
                    fore = Palette.TextOnAccentPrimary;
                }
                else
                {
                    fore = active ? Palette.TextFillPrimary : Palette.TextFillSecondary;
                }

                using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
                {
                    FluentGraphics.DrawText(g, GetItemText(i), Font, fore, rect, format);
                }
            }

            if (Focused && ShowFocusCues)
            {
                FluentGraphics.DrawFocusVisual(g, FluentGraphics.Deflate(shell, 1f), _cornerRadius, Palette);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _pressedSegment = e.Button == MouseButtons.Left ? HitTest(e.Location) : -1;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _pressedSegment = -1;
            base.OnMouseUp(e);
            Invalidate();

            if (e.Button != MouseButtons.Left || !Enabled)
            {
                return;
            }

            int index = HitTest(e.Location);
            if (index < 0)
            {
                return;
            }

            if (_selectionMode == FluentButtonGroupSelectionMode.Multiple)
            {
                SetItemActive(index, !_active.Contains(index));
            }
            else
            {
                SelectedIndex = index;
            }

            ItemClicked?.Invoke(this, EventArgs.Empty);
        }
    }
}

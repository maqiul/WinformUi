using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>How a <see cref="FluentPropertyGrid"/> orders its rows.</summary>
    public enum FluentPropertyGridSortMode
    {
        /// <summary>Grouped under collapsible category headers.</summary>
        Categorized,

        /// <summary>One flat list ordered by display name.</summary>
        Alphabetical
    }

    /// <summary>Payload of <see cref="FluentPropertyGrid.PropertyChanged"/>.</summary>
    public class FluentPropertyGridValueChangedEventArgs : EventArgs
    {
        public FluentPropertyGridValueChangedEventArgs(string propertyName, object oldValue, object newValue)
        {
            PropertyName = propertyName;
            OldValue = oldValue;
            NewValue = newValue;
        }

        /// <summary>Name of the property that was written.</summary>
        [Description("Name of the property that was written.")]
        public string PropertyName { get; private set; }

        [Description("Value the row held before the edit.")]
        public object OldValue { get; private set; }

        [Description("Value the edit wrote.")]
        public object NewValue { get; private set; }
    }

    /// <summary>
    /// Reflective editor for a plain object: category headers, a name/value table and a description strip,
    /// the way a property inspector exposes an object's settings. A single embedded editor is hosted
    /// over the value cell while a row is being written, so the grid stays owner-drawn the rest of the time.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PropertyChanged")]
    [DefaultProperty("SelectedObject")]
    public class FluentPropertyGrid : FluentControlBase, IFluentAccessibleState
    {
        /// <summary>Rows and columns of editor cells make a table.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.Table; }
        }

        AccessibleStates IFluentAccessibleState.AccessibleStateExtras
        {
            get { return _isReadOnly ? AccessibleStates.ReadOnly : AccessibleStates.None; }
        }

        private const int ToolbarHeight = 26;
        private const int HeaderRowHeight = 24;
        private const int PropertyRowHeight = 23;
        private const int HelpHeight = 44;
        private const int ScrollBarWidth = 11;
        private const int MinimumLabelWidth = 70;

        private readonly List<Row> _rows = new List<Row>();
        private readonly List<Rectangle> _rowBounds = new List<Rectangle>();
        private readonly HashSet<string> _collapsed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // The category the keyboard last folded away: collapsing drops the selection with it, and
        // without this anchor the right arrow would have nothing left to open again.
        private string _lastCollapsed;
        private object _target;
        private FluentPropertyGridSortMode _sortMode = FluentPropertyGridSortMode.Categorized;
        private bool _showToolbar = true;
        private bool _showHelp = true;
        private bool _isReadOnly;
        private int _splitterPercent = 42;
        private int _offset;
        private int _contentHeight;
        private int _selected = -1;
        private int _hovered = -1;
        private Control _editor;
        private PropertyDescriptor _editing;
        private Rectangle _categorizedButton = Rectangle.Empty;
        private Rectangle _alphabeticalButton = Rectangle.Empty;
        private Rectangle _refreshButton = Rectangle.Empty;
        private Rectangle _thumb = Rectangle.Empty;
        private bool _draggingThumb;
        private int _dragAnchor;

        /// <summary>Raised after a property has been written successfully.</summary>
        public event EventHandler<FluentPropertyGridValueChangedEventArgs> PropertyChanged;

        public FluentPropertyGrid()
        {
            Size = new Size(300, 420);
            Cursor = Cursors.Default;
        }

        /// <summary>The instance whose public properties are listed.</summary>
        [DefaultValue(null)]
        [Category("Data")]
        [RefreshProperties(RefreshProperties.Repaint)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object SelectedObject
        {
            get { return _target; }
            set
            {
                if (ReferenceEquals(_target, value))
                {
                    return;
                }

                EndEdit(false);
                _target = value;
                _selected = -1;
                Rebuild();
                Invalidate();
            }
        }

        /// <summary>Whether rows are grouped by category or listed by name.</summary>
        [DefaultValue(FluentPropertyGridSortMode.Categorized)]
        [Category("Behavior")]
        [Description("Whether rows are grouped by category or listed by name.")]
        public FluentPropertyGridSortMode SortMode
        {
            get { return _sortMode; }
            set
            {
                _sortMode = value;
                Rebuild();
                Invalidate();
            }
        }

        /// <summary>Paints the strip that switches grouping and reloads the values.</summary>
        [DefaultValue(true)]
        [Category("Appearance")]
        [Description("Paints the strip that switches grouping and reloads the values.")]
        public bool ShowToolbar
        {
            get { return _showToolbar; }
            set { _showToolbar = value; ClampOffset(); LayoutRows(); Invalidate(); }
        }

        /// <summary>Paints the description of the selected property along the bottom edge.</summary>
        [DefaultValue(true)]
        [Category("Appearance")]
        [Description("Paints the description of the selected property along the bottom edge.")]
        public bool ShowHelp
        {
            get { return _showHelp; }
            set { _showHelp = value; ClampOffset(); LayoutRows(); Invalidate(); }
        }

        /// <summary>Blocks editing for every row, on top of each property's own read-only state.</summary>
        [DefaultValue(false)]
        [Category("Behavior")]
        [Description("Blocks editing for every row, on top of each property's own read-only state.")]
        public bool IsReadOnly
        {
            get { return _isReadOnly; }
            set { _isReadOnly = value; Invalidate(); }
        }

        /// <summary>Share of the width taken by the property names, 20 to 80 percent.</summary>
        [DefaultValue(42)]
        [Category("Fluent")]
        [Description("Share of the width taken by the property names, 20 to 80 percent.")]
        public int SplitterPercent
        {
            get { return _splitterPercent; }
            set
            {
                _splitterPercent = Math.Max(20, Math.Min(80, value));
                EndEdit(true);
                Invalidate();
            }
        }

        /// <summary>Number of visible rows, headers included.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int RowCount
        {
            get { return _rows.Count; }
        }

        /// <summary>Name of the selected property, empty when no property row is selected.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SelectedProperty
        {
            get
            {
                Row row = RowAt(_selected);
                return row == null || row.Descriptor == null ? string.Empty : row.Descriptor.DisplayName;
            }
        }

        /// <summary>Re-reads the values from the object, keeping grouping and selection.</summary>
        public void Reload()
        {
            EndEdit(true);
            Rebuild();
            Invalidate();
        }

        /// <summary>Expands every collapsed category.</summary>
        public void ExpandAll()
        {
            _collapsed.Clear();
            Rebuild();
            Invalidate();
        }

        /// <summary>Collapses every category.</summary>
        public void CollapseAll()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].Descriptor == null)
                {
                    _collapsed.Add(_rows[i].Title);
                }
            }

            Rebuild();
            Invalidate();
        }

        /// <summary>Selects a property by display or member name and scrolls it into view.
        /// A property folded away inside a collapsed category is opened rather than reported missing.
        /// </summary>
        public bool SelectProperty(string name)
        {
            int index = IndexOfRow(name);
            if (index < 0)
            {
                string owner = OwningCategory(name);
                if (owner == null || !_collapsed.Remove(owner))
                {
                    return false;
                }

                Rebuild();
                index = IndexOfRow(name);
            }

            if (index < 0)
            {
                return false;
            }

            _selected = index;
            EnsureVisible(index);
            Invalidate();
            return true;
        }

        private int IndexOfRow(string name)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                if (Matches(_rows[i].Descriptor, name))
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool Matches(PropertyDescriptor descriptor, string name)
        {
            return descriptor != null && (string.Equals(descriptor.DisplayName, name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(descriptor.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        private string OwningCategory(string name)
        {
            if (_target == null || _sortMode != FluentPropertyGridSortMode.Categorized)
            {
                return null;
            }

            foreach (PropertyDescriptor descriptor in TypeDescriptor.GetProperties(_target))
            {
                if (Matches(descriptor, name))
                {
                    return descriptor.Category;
                }
            }

            return null;
        }

        private Row RowAt(int index)
        {
            return index >= 0 && index < _rows.Count ? _rows[index] : null;
        }

        /// <summary>Rebuilds the row table from the object's properties.</summary>
        private void Rebuild()
        {
            EndEdit(false);
            int previous = _selected;
            PropertyDescriptor previousDescriptor = previous >= 0 && previous < _rows.Count
                ? _rows[previous].Descriptor
                : null;
            _rows.Clear();
            if (_target != null)
            {
                PropertyDescriptorCollection properties = TypeDescriptor.GetProperties(_target);
                var visible = new List<PropertyDescriptor>();
                foreach (PropertyDescriptor descriptor in properties)
                {
                    if (descriptor.IsBrowsable)
                    {
                        visible.Add(descriptor);
                    }
                }

                if (_sortMode == FluentPropertyGridSortMode.Alphabetical)
                {
                    visible.Sort(delegate(PropertyDescriptor a, PropertyDescriptor b)
                    {
                        return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
                    });

                    foreach (PropertyDescriptor descriptor in visible)
                    {
                        _rows.Add(new Row(null, descriptor, PropertyRowHeight));
                    }
                }
                else
                {
                    var categories = new SortedList<string, List<PropertyDescriptor>>(StringComparer.OrdinalIgnoreCase);
                    foreach (PropertyDescriptor descriptor in visible)
                    {
                        List<PropertyDescriptor> bucket;
                        if (!categories.TryGetValue(descriptor.Category, out bucket))
                        {
                            bucket = new List<PropertyDescriptor>();
                            categories[descriptor.Category] = bucket;
                        }

                        bucket.Add(descriptor);
                    }

                    foreach (KeyValuePair<string, List<PropertyDescriptor>> pair in categories)
                    {
                        pair.Value.Sort(delegate(PropertyDescriptor a, PropertyDescriptor b)
                        {
                            return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
                        });

                        _rows.Add(new Row(pair.Key, null, HeaderRowHeight));
                        if (!_collapsed.Contains(pair.Key))
                        {
                            foreach (PropertyDescriptor descriptor in pair.Value)
                            {
                                _rows.Add(new Row(pair.Key, descriptor, PropertyRowHeight));
                            }
                        }
                    }
                }
            }

            _contentHeight = 0;
            _rowBounds.Clear();
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].Top = _contentHeight;
                _contentHeight += Scale(_rows[i].Height);
                _rowBounds.Add(Rectangle.Empty);
            }

            if (previousDescriptor != null)
            {
                // Collapsing a category or changing the sort order shifts the row table, so the
                // selection follows the property rather than the row number it used to sit on.
                _selected = -1;
                for (int i = 0; i < _rows.Count; i++)
                {
                    if (ReferenceEquals(_rows[i].Descriptor, previousDescriptor))
                    {
                        _selected = i;
                        break;
                    }
                }
            }
            else if (previous >= 0)
            {
                // The row number only means anything if the row sitting there now is still a
                // property; a header that moved out of the way must not hand the caller a property
                // nobody ever picked.
                _selected = previous < _rows.Count && _rows[previous].Descriptor != null ? previous : -1;
            }

            ClampOffset();
            LayoutRows();
        }

        /// <summary>Places every row in viewport coordinates, so the painter and the hit tests read the same numbers.</summary>
        private void LayoutRows()
        {
            Rectangle area = GridArea();
            for (int i = 0; i < _rowBounds.Count; i++)
            {
                _rowBounds[i] = new Rectangle(area.Left, area.Top + _rows[i].Top - _offset,
                    area.Width, Scale(_rows[i].Height));
            }
        }

        private void ClampOffset()
        {
            int last = Math.Max(0, _contentHeight - Viewport().Height);
            _offset = Math.Max(0, Math.Min(last, _offset));
            LayoutRows();
        }

        private Rectangle GridArea()
        {
            int top = _showToolbar ? Scale(ToolbarHeight) : 0;
            int bottom = _showHelp ? Scale(HelpHeight) : 0;
            return new Rectangle(0, top, Width, Math.Max(0, Height - top - bottom));
        }

        private Rectangle Viewport()
        {
            Rectangle area = GridArea();
            return new Rectangle(area.Left, area.Top, Math.Max(0, area.Width - Scale(ScrollBarWidth)), area.Height);
        }

        private int LabelWidth()
        {
            return Math.Max(Scale(MinimumLabelWidth), GridArea().Width * _splitterPercent / 100);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            EndEdit(true);
            ClampOffset();
            LayoutRows();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            if (_showToolbar)
            {
                PaintToolbar(g);
            }

            Rectangle area = GridArea();
            if (area.Height < 1)
            {
                return;
            }

            GraphicsState state = g.Save();
            g.SetClip(area);
            LayoutRows();
            for (int i = 0; i < _rows.Count; i++)
            {
                Rectangle bounds = _rowBounds[i];
                if (bounds.Bottom < area.Top || bounds.Top > area.Bottom)
                {
                    continue;
                }

                if (_rows[i].Descriptor == null)
                {
                    PaintHeader(g, _rows[i], bounds);
                }
                else
                {
                    PaintProperty(g, _rows[i], bounds, i);
                }
            }

            g.Restore(state);
            PaintScrollBar(g, area);

            if (_showHelp)
            {
                PaintHelp(g);
            }
        }

        private void PaintToolbar(Graphics g)
        {
            FluentPalette palette = Palette;
            var band = new Rectangle(0, 0, Width, Scale(ToolbarHeight));
            using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, palette.ControlAltFillSecondary)))
            {
                g.FillRectangle(brush, band);
            }

            int side = band.Height - Scale(6);
            int left = Scale(6);
            _categorizedButton = new Rectangle(left, Scale(3), side, side);
            _alphabeticalButton = new Rectangle(left + side + Scale(2), Scale(3), side, side);
            _refreshButton = new Rectangle(left + (side + Scale(2)) * 2, Scale(3), side, side);
            PaintToolButton(g, _categorizedButton, SymbolRegular.AppsListDetail24,
                _sortMode == FluentPropertyGridSortMode.Categorized);
            PaintToolButton(g, _alphabeticalButton, SymbolRegular.TextSortAscending24,
                _sortMode == FluentPropertyGridSortMode.Alphabetical);
            PaintToolButton(g, _refreshButton, SymbolRegular.ArrowClockwise24, false);
            using (var pen = new Pen(palette.ControlStrokeTertiary))
            {
                g.DrawLine(pen, 0, band.Bottom - 1, Width, band.Bottom - 1);
            }
        }

        private void PaintToolButton(Graphics g, Rectangle bounds, SymbolRegular icon, bool active)
        {
            FluentPalette palette = Palette;
            if (active)
            {
                using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, palette.SubtleFillSecondary)))
                {
                    FluentGraphics.FillRoundedRect(g, brush, FluentGraphics.Deflate(bounds, 1),
                        FluentGraphics.ControlCornerRadius);
                }
            }

            Color glyph = active ? palette.AccentFillDefault : palette.TextFillSecondary;
            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)icon), FluentTypography.IconRegular(8f), glyph, bounds);
        }

        private void PaintHeader(Graphics g, Row row, Rectangle bounds)
        {
            FluentPalette palette = Palette;
            using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, palette.ControlAltFillQuarternary)))
            {
                g.FillRectangle(brush, bounds);
            }

            bool open = !_collapsed.Contains(row.Title);
            var chevron = new Rectangle(bounds.Left + Scale(4), bounds.Top, Scale(HeaderRowHeight), bounds.Height);
            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)(open ? SymbolRegular.ChevronDown24 : SymbolRegular.ChevronRight24)),
                FluentTypography.IconRegular(7f), palette.TextFillSecondary, chevron);
            using (var brush = new SolidBrush(palette.TextFillPrimary))
            using (var format = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap
            })
            {
                var text = new RectangleF(chevron.Right, bounds.Top, bounds.Width - chevron.Width, bounds.Height);
                g.DrawString(row.Title, FluentTypography.BodyStrong, brush, text, format);
            }
        }

        private void PaintProperty(Graphics g, Row row, Rectangle bounds, int index)
        {
            FluentPalette palette = Palette;
            int label = LabelWidth();
            bool selected = index == _selected;
            if (selected)
            {
                using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, palette.SubtleFillSecondary)))
                {
                    g.FillRectangle(brush, bounds);
                }

                using (var pen = new Pen(palette.AccentFillDefault, ScaleF(2f)))
                {
                    g.DrawLine(pen, bounds.Left + 1, bounds.Top + 1, bounds.Left + 1, bounds.Bottom - 2);
                }
            }
            else if (index == _hovered)
            {
                using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, palette.SubtleFillTertiary)))
                {
                    g.FillRectangle(brush, bounds);
                }
            }

            PropertyDescriptor descriptor = row.Descriptor;
            bool changed = NonDefault(descriptor);
            Color name = descriptor.IsReadOnly || _isReadOnly ? palette.TextFillSecondary : palette.TextFillPrimary;
            using (var brush = new SolidBrush(name))
            using (var format = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            })
            {
                var cell = new RectangleF(bounds.Left + Scale(16), bounds.Top, label - Scale(20), bounds.Height);
                g.DrawString(descriptor.DisplayName, changed ? FluentTypography.BodyStrong : FluentTypography.Body, brush, cell, format);
            }

            using (var pen = new Pen(palette.ControlStrokeTertiary))
            {
                g.DrawLine(pen, label, bounds.Top, label, bounds.Bottom);
            }

            if (ReferenceEquals(_editing, descriptor))
            {
                return;
            }

            Color value = Enabled && !descriptor.IsReadOnly && !_isReadOnly
                ? palette.TextFillPrimary
                : palette.TextFillDisabled;
            using (var brush = new SolidBrush(value))
            using (var format = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            })
            {
                var cell = new RectangleF(label + Scale(6), bounds.Top,
                    Math.Max(0, bounds.Width - label - Scale(10)), bounds.Height);
                g.DrawString(ValueText(descriptor), FluentTypography.Body, brush, cell, format);
            }
        }

        private void PaintScrollBar(Graphics g, Rectangle area)
        {
            _thumb = Rectangle.Empty;
            if (area.Height < 1 || _contentHeight <= area.Height)
            {
                return;
            }

            FluentPalette palette = Palette;
            int track = area.Height;
            int height = Math.Max(Scale(28), (int)Math.Round((double)track * track / _contentHeight));
            int range = Math.Max(1, track - height);
            int top = area.Top + (int)Math.Round((double)_offset / Math.Max(1, _contentHeight - track) * range);
            _thumb = new Rectangle(area.Right - Scale(ScrollBarWidth) + Scale(2), top,
                Scale(ScrollBarWidth) - Scale(4), height);
            Color color = _draggingThumb ? palette.ControlStrongFillDefault : palette.ControlStrokeTertiary;
            using (var brush = new SolidBrush(color))
            {
                FluentGraphics.FillRoundedRect(g, brush, _thumb, ScaleF(3f));
            }
        }

        private void PaintHelp(Graphics g)
        {
            FluentPalette palette = Palette;
            var band = new Rectangle(0, Height - Scale(HelpHeight), Width, Scale(HelpHeight));
            using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, palette.ControlAltFillSecondary)))
            {
                g.FillRectangle(brush, band);
            }

            using (var pen = new Pen(palette.ControlStrokeTertiary))
            {
                g.DrawLine(pen, band.Left, band.Top, band.Right, band.Top);
            }

            Row row = RowAt(_selected);
            int pad = Scale(8);
            if (row == null || row.Descriptor == null)
            {
                return;
            }

            PropertyDescriptor descriptor = row.Descriptor;
            string title = descriptor.DisplayName;
            if (!string.IsNullOrEmpty(descriptor.Category) && _sortMode != FluentPropertyGridSortMode.Alphabetical)
            {
                title = descriptor.Category + " | " + descriptor.DisplayName;
            }

            var text = new RectangleF(band.Left + pad, band.Top + Scale(4), band.Width - pad * 2, band.Height - Scale(8));
            using (var brush = new SolidBrush(palette.AccentFillDefault))
            using (var format = new StringFormat
            {
                LineAlignment = StringAlignment.Near,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            })
            {
                g.DrawString(title, FluentTypography.BodyStrong, brush, text, format);
            }

            string description = descriptor.Description;
            if (!string.IsNullOrEmpty(description))
            {
                var body = new RectangleF(text.Left, text.Top + Scale(16), text.Width, text.Height - Scale(16));
                using (var brush = new SolidBrush(palette.TextFillSecondary))
                using (var format = new StringFormat
                {
                    LineAlignment = StringAlignment.Near,
                    Trimming = StringTrimming.EllipsisCharacter,
                    FormatFlags = StringFormatFlags.NoWrap
                })
                {
                    g.DrawString(description, FluentTypography.Caption, brush, body, format);
                }
            }
        }

        private bool NonDefault(PropertyDescriptor descriptor)
        {
            try
            {
                return descriptor.ShouldSerializeValue(_target);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private string ValueText(PropertyDescriptor descriptor)
        {
            object value;
            try
            {
                value = descriptor.GetValue(_target);
            }
            catch (Exception)
            {
                return "{not available}";
            }

            if (value == null)
            {
                return "(null)";
            }

            if (descriptor.PropertyType.IsArray)
            {
                var items = value as Array;
                return items == null ? value.ToString() : items.Length + " item(s)";
            }

            try
            {
                string text = descriptor.Converter.ConvertToInvariantString(value);
                return string.IsNullOrEmpty(text) ? value.ToString() : text;
            }
            catch (Exception)
            {
                return value.ToString();
            }
        }

        private int RowIndexAt(Point location)
        {
            Rectangle area = GridArea();
            if (!area.Contains(location))
            {
                return -1;
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rowBounds[i].Contains(location))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Scrolls the shortest distance that leaves the row inside the viewport.</summary>
        private void EnsureVisible(int index)
        {
            if (index < 0 || index >= _rows.Count)
            {
                return;
            }

            Rectangle area = GridArea();
            int height = area.Height;
            int rowTop = _rows[index].Top;
            int rowBottom = rowTop + Scale(_rows[index].Height);
            if (rowTop < _offset)
            {
                _offset = rowTop;
            }
            else if (rowBottom > _offset + height)
            {
                _offset = rowBottom - height;
            }

            ClampOffset();
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            Focus();
            if (_showToolbar && e.Location.Y < Scale(ToolbarHeight))
            {
                if (_categorizedButton.Contains(e.Location))
                {
                    SortMode = FluentPropertyGridSortMode.Categorized;
                }
                else if (_alphabeticalButton.Contains(e.Location))
                {
                    SortMode = FluentPropertyGridSortMode.Alphabetical;
                }
                else if (_refreshButton.Contains(e.Location))
                {
                    Reload();
                }

                return;
            }

            if (_thumb.Contains(e.Location))
            {
                // A thumb pulled out of the grid still has to track and has to see its own release.
                Capture = true;
                _draggingThumb = true;
                _dragAnchor = e.Y - _thumb.Top;
                return;
            }

            Rectangle area = GridArea();
            if (area.Contains(e.Location) && e.X > Viewport().Right)
            {
                PageTowards(e.Location.Y > _thumb.Bottom ? 1 : -1);
                return;
            }

            int index = RowIndexAt(e.Location);
            if (index < 0)
            {
                EndEdit(true);
                return;
            }

            Row row = _rows[index];
            if (row.Descriptor == null)
            {
                Toggle(row.Title);
                return;
            }

            _selected = index;
            if (e.X > LabelWidth())
            {
                BeginEdit(index);
            }
            else if (row.Descriptor.PropertyType == typeof(bool) && CanEdit(row.Descriptor))
            {
                ToggleBool(row.Descriptor);
            }

            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_draggingThumb && _thumb.Height > 0)
            {
                Rectangle area = GridArea();
                int track = Math.Max(1, area.Height - _thumb.Height);
                double ratio = (double)(e.Y - _dragAnchor - area.Top) / track;
                _offset = (int)Math.Round(ratio * Math.Max(1, _contentHeight - area.Height));
                ClampOffset();
                Invalidate();
                return;
            }

            int index = RowIndexAt(e.Location);
            if (index != _hovered)
            {
                _hovered = index;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            EndThumbDrag();
        }

        protected override void OnCaptureLost()
        {
            EndThumbDrag();
        }

        private void EndThumbDrag()
        {
            if (!_draggingThumb)
            {
                return;
            }

            _draggingThumb = false;
            Capture = false;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hovered >= 0)
            {
                _hovered = -1;
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            PageTowards(e.Delta < 0 ? 1 : -1);
        }

        private void PageTowards(int direction)
        {
            if (_contentHeight <= GridArea().Height)
            {
                return;
            }

            _offset += direction * Scale(PropertyRowHeight) * 3;
            ClampOffset();
            EndEdit(true);
            Invalidate();
        }

        private void Toggle(string category)
        {
            if (_collapsed.Contains(category))
            {
                _collapsed.Remove(category);
            }
            else
            {
                _collapsed.Add(category);
            }

            Rebuild();
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Up:
                case Keys.Down:
                case Keys.Left:
                case Keys.Right:
                case Keys.Enter:
                case Keys.Escape:
                case Keys.Space:
                case Keys.F2:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_editor != null)
            {
                return;
            }

            switch (e.KeyCode)
            {
                case Keys.Up:
                    Step(-1);
                    e.Handled = true;
                    break;
                case Keys.Down:
                    Step(1);
                    e.Handled = true;
                    break;
                case Keys.Left:
                    if (_sortMode == FluentPropertyGridSortMode.Categorized)
                    {
                        CollapseSelected();
                    }

                    e.Handled = true;
                    break;
                case Keys.Right:
                    if (_sortMode == FluentPropertyGridSortMode.Categorized)
                    {
                        ExpandSelected();
                    }

                    e.Handled = true;
                    break;
                case Keys.Enter:
                case Keys.F2:
                    if (_selected >= 0 && _rows[_selected].Descriptor != null)
                    {
                        BeginEdit(_selected);
                    }

                    e.Handled = true;
                    break;
                case Keys.Space:
                    ToggleSelected();
                    e.Handled = true;
                    break;
                case Keys.Escape:
                    EndEdit(false);
                    e.Handled = true;
                    break;
            }
        }

        private void Step(int delta)
        {
            if (_rows.Count == 0)
            {
                return;
            }

            // Category headers are not properties, so the arrows walk over them instead of
            // stopping on one and looking dead.
            int next = _selected;
            for (;;)
            {
                next += delta;
                if (next < 0 || next >= _rows.Count)
                {
                    return;
                }

                if (_rows[next].Descriptor != null)
                {
                    break;
                }
            }

            _selected = next;
            EnsureVisible(_selected);
            Invalidate();
        }

        private void CollapseSelected()
        {
            Row row = RowAt(_selected);
            if (row != null && row.Descriptor != null)
            {
                _collapsed.Add(row.Title);
                _lastCollapsed = row.Title;
                Rebuild();
                Invalidate();
            }
        }

        private void ExpandSelected()
        {
            // A property row names its own category and a header row is its title, so the arrow
            // opens whichever branch the focus sits in; with nothing left selected it falls back to
            // the branch the keyboard last closed.
            Row row = RowAt(_selected);
            string category = row != null ? row.Title : _lastCollapsed;
            if (category != null && _collapsed.Contains(category))
            {
                _collapsed.Remove(category);
                _lastCollapsed = null;
                Rebuild();
                Invalidate();
            }
        }

        private void ToggleSelected()
        {
            Row row = RowAt(_selected);
            if (row == null)
            {
                return;
            }

            if (row.Descriptor == null)
            {
                Toggle(row.Title);
                return;
            }

            if (row.Descriptor.PropertyType == typeof(bool) && CanEdit(row.Descriptor))
            {
                ToggleBool(row.Descriptor);
                Invalidate();
            }
        }

        private bool CanEdit(PropertyDescriptor descriptor)
        {
            return !_isReadOnly && !descriptor.IsReadOnly;
        }

        /// <summary>Hosts the editor that matches the property type over its value cell.</summary>
        private void BeginEdit(int index)
        {
            Row row = RowAt(index);
            if (row == null || row.Descriptor == null || _isReadOnly || row.Descriptor.IsReadOnly)
            {
                return;
            }

            EndEdit(true);
            PropertyDescriptor descriptor = row.Descriptor;
            Control editor = CreateEditor(descriptor);
            if (editor == null)
            {
                return;
            }

            Rectangle area = GridArea();
            int label = LabelWidth();
            var bounds = new Rectangle(label + 1, _rowBounds[index].Top + 1,
                Math.Max(Scale(40), area.Right - Scale(ScrollBarWidth) - label - 3),
                Math.Max(Scale(18), _rowBounds[index].Height - 2));
            _editing = descriptor;
            _editor = editor;
            editor.Bounds = bounds;
            Controls.Add(editor);
            editor.BringToFront();
            LoadEditor(editor, descriptor);
            editor.Focus();
            Invalidate();
        }

        private Control CreateEditor(PropertyDescriptor descriptor)
        {
            Type type = descriptor.PropertyType;
            if (type == typeof(bool))
            {
                return new FluentCheckBox { Text = string.Empty, TabStop = false };
            }

            if (type.IsEnum)
            {
                var combo = new FluentComboBox { TabStop = false };
                foreach (string name in Enum.GetNames(type))
                {
                    combo.Items.Add(name);
                }

                return combo;
            }

            if (IsNumeric(type))
            {
                return new FluentNumberBox { TabStop = false };
            }

            if (descriptor.Converter.CanConvertFrom(typeof(string)))
            {
                var box = new FluentTextBox { TabStop = false };
                box.KeyDown += OnEditorKeyDown;
                box.Leave += OnEditorLostFocus;
                return box;
            }

            return null;
        }

        private static bool IsNumeric(Type type)
        {
            return type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte)
                || type == typeof(uint) || type == typeof(ulong) || type == typeof(ushort) || type == typeof(sbyte)
                || type == typeof(double) || type == typeof(float) || type == typeof(decimal);
        }

        /// <summary>
        /// Fills the editor with the current value. The change events are attached afterwards, otherwise
        /// loading the value reads as an edit and closes the editor before it can be used.
        /// </summary>
        private void LoadEditor(Control editor, PropertyDescriptor descriptor)
        {
            object value;
            try
            {
                value = descriptor.GetValue(_target);
            }
            catch (Exception)
            {
                value = null;
            }

            var check = editor as FluentCheckBox;
            if (check != null)
            {
                check.Checked = value is bool && (bool)value;
                check.CheckedChanged += OnEditorCommit;
                check.Leave += OnEditorLostFocus;
                return;
            }

            var combo = editor as FluentComboBox;
            if (combo != null)
            {
                if (value != null)
                {
                    combo.SelectedIndex = Array.IndexOf(Enum.GetNames(value.GetType()), value.ToString());
                }

                combo.SelectedIndexChanged += OnEditorCommit;
                combo.Leave += OnEditorLostFocus;
                return;
            }

            var number = editor as FluentNumberBox;
            if (number != null)
            {
                number.Value = value == null ? 0d : Convert.ToDouble(value, CultureInfo.InvariantCulture);
                number.KeyDown += OnEditorKeyDown;
                number.Leave += OnEditorLostFocus;
                number.SelectAll();
                return;
            }

            var box = editor as FluentTextBox;
            if (box != null)
            {
                try
                {
                    box.Text = value == null ? string.Empty : descriptor.Converter.ConvertToString(value);
                }
                catch (Exception)
                {
                    box.Text = value == null ? string.Empty : value.ToString();
                }

                box.SelectAll();
            }
        }

        /// <summary>Writes the editor's content back, keeping the previous value when it does not parse.</summary>
        private void CommitEditor(Control editor, PropertyDescriptor descriptor)
        {
            if (descriptor == null || editor == null)
            {
                return;
            }

            object next;
            var check = editor as FluentCheckBox;
            if (check != null)
            {
                next = check.Checked;
            }
            else
            {
                var combo = editor as FluentComboBox;
                if (combo != null)
                {
                    if (combo.SelectedIndex < 0)
                    {
                        return;
                    }

                    next = Enum.Parse(descriptor.PropertyType, Convert.ToString(combo.Items[combo.SelectedIndex], CultureInfo.InvariantCulture));
                }
                else
                {
                    var number = editor as FluentNumberBox;
                    if (number != null)
                    {
                        try
                        {
                            next = ConvertTo(number.Value, descriptor.PropertyType);
                        }
                        catch (Exception)
                        {
                            InvalidEdit();
                            return;
                        }
                    }
                    else
                    {
                        var box = editor as FluentTextBox;
                        if (box == null)
                        {
                            return;
                        }

                        try
                        {
                            next = descriptor.Converter.ConvertFromInvariantString(box.Text);
                        }
                        catch (Exception)
                        {
                            InvalidEdit();
                            return;
                        }
                    }
                }
            }

            Write(descriptor, next);
        }

        private static object ConvertTo(double value, Type target)
        {
            return Convert.ChangeType(value, target, CultureInfo.InvariantCulture);
        }

        private void InvalidEdit()
        {
            Control editor = _editor;
            var box = editor as FluentTextBox;
            if (box != null)
            {
                box.SelectAll();
                return;
            }

            var number = editor as FluentNumberBox;
            if (number != null)
            {
                number.SelectAll();
            }
        }

        /// <summary>Flips a bool property from a label click or the space bar. A getter that throws
        /// must not take the mouse handler down with it, so the read is guarded like ValueText's.</summary>
        private void ToggleBool(PropertyDescriptor descriptor)
        {
            bool current;
            try
            {
                object raw = descriptor.GetValue(_target);
                current = raw is bool && (bool)raw;
            }
            catch (Exception)
            {
                return;
            }

            Write(descriptor, !current);
        }

        private void Write(PropertyDescriptor descriptor, object value)
        {
            object previous;
            try
            {
                previous = descriptor.GetValue(_target);
                if (Equals(previous, value))
                {
                    // Ending an edit is not a change: writing anyway runs the setter and raises
                    // PropertyChanged on every blur, so "apply on change" handlers fire constantly.
                    Invalidate();
                    return;
                }

                descriptor.SetValue(_target, value);
            }
            catch (Exception)
            {
                return;
            }

            Invalidate();
            EventHandler<FluentPropertyGridValueChangedEventArgs> handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new FluentPropertyGridValueChangedEventArgs(descriptor.DisplayName, previous, value));
            }
        }

        private void OnEditorKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                EndEdit(true);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                EndEdit(false);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void OnEditorLostFocus(object sender, EventArgs e)
        {
            var combo = sender as FluentComboBox;
            if (combo != null && combo.DroppedDown)
            {
                // The choice list lives in its own popup window, so focus leaves the box while the
                // user is still picking. Closing here would dispose the editor mid-selection.
                return;
            }

            EndEdit(true);
        }

        /// <summary>
        /// Closes the editor after a one-shot control such as the enum list. Disposing inside the control's
        /// own event would tear the window down while it is still raising, so the commit is posted instead.
        /// </summary>
        private void OnEditorCommit(object sender, EventArgs e)
        {
            Control editor = _editor;
            if (editor == null || !editor.IsHandleCreated)
            {
                EndEdit(true);
                return;
            }

            editor.BeginInvoke(new Action(delegate
            {
                if (ReferenceEquals(_editor, editor))
                {
                    EndEdit(true);
                }
            }));
        }

        private void EndEdit(bool commit)
        {
            if (_editor == null)
            {
                _editing = null;
                return;
            }

            Control dying = _editor;
            PropertyDescriptor descriptor = _editing;
            _editor = null;
            _editing = null;
            if (commit)
            {
                CommitEditor(dying, descriptor);
            }

            dying.KeyDown -= OnEditorKeyDown;
            dying.Leave -= OnEditorLostFocus;
            var check = dying as FluentCheckBox;
            if (check != null)
            {
                check.CheckedChanged -= OnEditorCommit;
            }

            var combo = dying as FluentComboBox;
            if (combo != null)
            {
                combo.SelectedIndexChanged -= OnEditorCommit;
            }

            if (dying.Parent != null)
            {
                dying.Parent.Controls.Remove(dying);
            }

            dying.Dispose();
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                EndEdit(false);
            }

            base.Dispose(disposing);
        }

        /// <summary>One painted line of the grid: a category header or a property.</summary>
        private sealed class Row
        {
            public Row(string title, PropertyDescriptor descriptor, int height)
            {
                Title = title;
                Descriptor = descriptor;
                Height = height;
            }

            public string Title { get; private set; }

            public PropertyDescriptor Descriptor { get; private set; }

            public int Height { get; private set; }

            public int Top { get; set; }
        }
    }
}

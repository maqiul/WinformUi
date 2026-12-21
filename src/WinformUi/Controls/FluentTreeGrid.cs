using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>A column definition for <see cref="FluentTreeGrid"/>.</summary>
    public class FluentTreeGridColumn
    {
        private string _title = string.Empty;
        private int _width;
        private HorizontalAlignment _textAlign = HorizontalAlignment.Left;

        internal FluentTreeGrid Owner;

        public FluentTreeGridColumn()
        {
        }

        public FluentTreeGridColumn(string title, int width = 0)
        {
            _title = title ?? string.Empty;
            _width = width;
        }

        /// <summary>Header text drawn in the column band.</summary>
        [DefaultValue("")]
        [Category("Appearance")]
        [Description("Header text drawn above the column.")]
        public string Title
        {
            get { return _title; }
            set
            {
                _title = value ?? string.Empty;
                Refresh();
            }
        }

        /// <summary>Column width in DIP; 0 shares the remaining width with other fill columns.</summary>
        [DefaultValue(0)]
        [Category("Appearance")]
        [Description("Column width in DIP. 0 shares the remaining width with the other fill columns.")]
        public int Width
        {
            get { return _width; }
            set
            {
                _width = value;
                Refresh();
            }
        }

        /// <summary>Horizontal alignment of the header and its cells.</summary>
        [DefaultValue(HorizontalAlignment.Left)]
        [Category("Appearance")]
        [Description("Aligns the header and the cells of this column.")]
        public HorizontalAlignment TextAlign
        {
            get { return _textAlign; }
            set
            {
                _textAlign = value;
                Refresh();
            }
        }

        /// <summary>The grid lays columns out while it paints, so a changed column only needs a repaint.</summary>
        private void Refresh()
        {
            if (Owner != null && !Owner.IsDisposed)
            {
                Owner.Invalidate();
            }
        }
    }

    /// <summary>Child nodes of a <see cref="FluentTreeGridNode"/>, and the root list of the grid.</summary>
    public sealed class FluentTreeNodeCollection : Collection<FluentTreeGridNode>
    {
        private readonly FluentTreeGridNode _owner;

        internal FluentTreeNodeCollection(FluentTreeGridNode owner)
        {
            _owner = owner;
        }

        /// <summary>Adds several nodes and re-flattens once.</summary>
        public void AddRange(IEnumerable<FluentTreeGridNode> nodes)
        {
            if (nodes == null)
            {
                return;
            }

            _owner.BeginBatch();
            try
            {
                foreach (FluentTreeGridNode node in nodes)
                {
                    Add(node);
                }
            }
            finally
            {
                _owner.EndBatch();
            }
        }

        protected override void InsertItem(int index, FluentTreeGridNode item)
        {
            Guard(item);
            base.InsertItem(index, item);
            _owner.Adopt(item);
            _owner.RowsChanged();
        }

        protected override void RemoveItem(int index)
        {
            FluentTreeGridNode item = this[index];
            base.RemoveItem(index);
            _owner.Orphan(item);
            _owner.RowsChanged();
        }

        protected override void SetItem(int index, FluentTreeGridNode item)
        {
            Guard(item);
            FluentTreeGridNode previous = this[index];
            base.SetItem(index, item);
            _owner.Orphan(previous);
            _owner.Adopt(item);
            _owner.RowsChanged();
        }

        /// <summary>
        /// Refuses a node that already wraps the one it is being added to: the flatten walk follows
        /// children, so a cycle would take the process down with it.
        /// </summary>
        private void Guard(FluentTreeGridNode item)
        {
            if (item != null && (ReferenceEquals(item, _owner) || item.Holds(_owner)))
            {
                throw new ArgumentException("A node cannot be placed inside itself.", "item");
            }
        }

        protected override void ClearItems()
        {
            foreach (FluentTreeGridNode node in this)
            {
                _owner.Orphan(node);
            }

            base.ClearItems();
            _owner.RowsChanged();
        }
    }

    /// <summary>Column declarations of a <see cref="FluentTreeGrid"/>.</summary>
    public sealed class FluentTreeGridColumnCollection : Collection<FluentTreeGridColumn>
    {
        private readonly FluentTreeGrid _owner;

        internal FluentTreeGridColumnCollection(FluentTreeGrid owner)
        {
            _owner = owner;
        }

        protected override void InsertItem(int index, FluentTreeGridColumn item)
        {
            base.InsertItem(index, item);
            if (item != null)
            {
                item.Owner = _owner;
            }

            _owner.ColumnsChanged();
        }

        protected override void RemoveItem(int index)
        {
            FluentTreeGridColumn item = this[index];
            base.RemoveItem(index);
            if (item != null)
            {
                item.Owner = null;
            }

            _owner.ColumnsChanged();
        }

        protected override void SetItem(int index, FluentTreeGridColumn item)
        {
            FluentTreeGridColumn previous = this[index];
            base.SetItem(index, item);
            if (previous != null)
            {
                previous.Owner = null;
            }

            if (item != null)
            {
                item.Owner = _owner;
            }

            _owner.ColumnsChanged();
        }

        protected override void ClearItems()
        {
            foreach (FluentTreeGridColumn item in this)
            {
                if (item != null)
                {
                    item.Owner = null;
                }
            }

            base.ClearItems();
            _owner.ColumnsChanged();
        }
    }

    /// <summary>Cell texts of a <see cref="FluentTreeGridNode"/>; editing one repaints the grid.</summary>
    public sealed class FluentTreeGridCellCollection : Collection<string>
    {
        private readonly FluentTreeGridNode _owner;

        internal FluentTreeGridCellCollection(FluentTreeGridNode owner)
        {
            _owner = owner;
        }

        /// <summary>Appends several cells and repaints once.</summary>
        public void AddRange(IEnumerable<string> cells)
        {
            if (cells == null)
            {
                return;
            }

            foreach (string cell in cells)
            {
                Add(cell);
            }
        }

        protected override void InsertItem(int index, string item)
        {
            base.InsertItem(index, item);
            _owner.Repaint();
        }

        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            _owner.Repaint();
        }

        protected override void SetItem(int index, string item)
        {
            base.SetItem(index, item);
            _owner.Repaint();
        }

        protected override void ClearItems()
        {
            base.ClearItems();
            _owner.Repaint();
        }
    }

    /// <summary>A row node for <see cref="FluentTreeGrid"/>.</summary>
    public class FluentTreeGridNode
    {
        private readonly FluentTreeNodeCollection _nodes;
        private readonly FluentTreeGridCellCollection _cells;
        private bool _isExpanded;
        private int _batch;
        internal FluentTreeGrid Owner;

        public FluentTreeGridNode()
        {
            _nodes = new FluentTreeNodeCollection(this);
            _cells = new FluentTreeGridCellCollection(this);
        }

        public FluentTreeGridNode(string text, params FluentTreeGridNode[] children)
            : this()
        {
            Text = text ?? string.Empty;
            if (children == null)
            {
                return;
            }

            foreach (FluentTreeGridNode child in children)
            {
                _nodes.Add(child);
            }
        }

        [DefaultValue("")]
        [Description("Value drawn in the first column of the row.")]
        public string Text { get; set; } = string.Empty;

        [DefaultValue(SymbolRegular.Empty)]
        [Description("Glyph drawn before the row value.")]
        public SymbolRegular Icon { get; set; } = SymbolRegular.Empty;

        [Description("Application data carried with the node.")]
        public object Tag { get; set; }

        /// <summary>Cell values for columns after the first; column 0 falls back to Text.</summary>
        [Description("Cell values for columns after the first; column 0 falls back to Text.")]
        public FluentTreeGridCellCollection Cells => _cells;

        [DefaultValue(false)]
        [Description("Whether the node shows the children under it.")]
        public bool IsExpanded
        {
            get { return _isExpanded; }
            set
            {
                if (_isExpanded != value)
                {
                    _isExpanded = value;
                    RowsChanged();
                }
            }
        }

        /// <summary>Child nodes; adding or removing one re-flattens the grid that owns this node.</summary>
        [Description("Child nodes; adding or removing one re-flattens the grid that owns this node.")]
        public FluentTreeNodeCollection Nodes => _nodes;

        internal FluentTreeGridNode Parent;

        /// <summary>Whether the given node sits somewhere below this one.</summary>
        internal bool Holds(FluentTreeGridNode node)
        {
            foreach (FluentTreeGridNode child in _nodes)
            {
                if (ReferenceEquals(child, node) || child.Holds(node))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Hands a subtree to the grid owning this node, so its edits reach the rows.</summary>
        internal void Adopt(FluentTreeGridNode child)
        {
            if (child == null)
            {
                return;
            }

            child.Owner = Owner;
            foreach (FluentTreeGridNode grand in child.Nodes)
            {
                Adopt(grand);
            }
        }

        /// <summary>Detaches a subtree, so edits to a node that left the grid stop repainting it.</summary>
        internal void Orphan(FluentTreeGridNode child)
        {
            if (child == null)
            {
                return;
            }

            child.Owner = null;
            foreach (FluentTreeGridNode grand in child.Nodes)
            {
                Orphan(grand);
            }
        }

        internal void RowsChanged()
        {
            if (_batch == 0)
            {
                Owner?.Rebuild();
            }
        }

        /// <summary>Suppresses the re-flatten while a batch of nodes is being added.</summary>
        internal void BeginBatch()
        {
            _batch++;
        }

        internal void EndBatch()
        {
            if (_batch > 0)
            {
                _batch--;
            }

            if (_batch == 0)
            {
                Owner?.Rebuild();
            }
        }

        /// <summary>A cell value changed without touching the tree shape, so a repaint is enough.</summary>
        internal void Repaint()
        {
            Owner?.Invalidate();
        }
    }

    /// <summary>
    /// Tree-shaped data grid: a header row over multi-column rows that expand and
    /// collapse like a tree view, with whole-row selection, chevrons, wheel scrolling
    /// and tree keyboard navigation. Columns are declared once in the
    /// header and every row keeps that layout at any tree depth.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SelectedNodeChanged")]
    public class FluentTreeGrid : FluentControlBase
    {
        /// <summary>Reports as a collapsible tree outline.</summary>
        protected override AccessibleRole DefaultAccessibleRole => AccessibleRole.Outline;

        // An empty node owns the root list: adoption and repainting then run through the same
        // collection the nested nodes use, at any depth.
        private readonly FluentTreeGridNode _root = new FluentTreeGridNode();
        private readonly FluentTreeGridColumnCollection _columns;
        private readonly List<FluentTreeGridNode> _visibleRows = new List<FluentTreeGridNode>();
        private readonly Dictionary<FluentTreeGridNode, int> _depths = new Dictionary<FluentTreeGridNode, int>();
        private FluentTreeGridNode _selected;
        private int _hoveredRow = -1;
        private int _scrollOffset;

        private const int BaseRowHeight = 30;
        private const int BaseHeaderHeight = 36;
        private const int BaseIndent = 18;

        public FluentTreeGrid()
        {
            _columns = new FluentTreeGridColumnCollection(this);
            _root.Owner = this;
            Size = new Size(480, 240);
        }

        [Category("Appearance")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Description("The columns, ordered left to right.")]
        public FluentTreeGridColumnCollection Columns => _columns;

        [Category("Data")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Description("The top-level nodes the rows are flattened from.")]
        public FluentTreeNodeCollection RootNodes => _root.Nodes;

        internal void ColumnsChanged()
        {
            Invalidate();
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentTreeGridNode SelectedNode
        {
            get { return _selected; }
            set
            {
                if (ReferenceEquals(_selected, value))
                {
                    return;
                }

                _selected = value;
                if (_selected != null)
                {
                    EnsureVisible(_selected);
                }

                Invalidate();
                SelectedNodeChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public event EventHandler SelectedNodeChanged;
        public event EventHandler NodeExpandedChanged;

        protected virtual void OnNodeExpandedChanged()
        {
            NodeExpandedChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Re-flattens the visible rows after changing nodes or expansion state.</summary>
        public void Rebuild()
        {
            _visibleRows.Clear();
            _depths.Clear();
            foreach (FluentTreeGridNode root in _root.Nodes)
            {
                root.Parent = null;
                AppendVisible(root, 0);
            }

            // Only a row that left the collection stops being a selection: a row hidden because its
            // parent folded up is still a row the caller selected.
            if (_selected != null && _selected.Owner != this)
            {
                _selected = null;
                SelectedNodeChanged?.Invoke(this, EventArgs.Empty);
            }

            Invalidate();
        }

        private void AppendVisible(FluentTreeGridNode node, int depth)
        {
            _visibleRows.Add(node);
            _depths[node] = depth;
            if (!node.IsExpanded || node.Nodes.Count == 0)
            {
                return;
            }

            foreach (FluentTreeGridNode child in node.Nodes)
            {
                child.Parent = node;
                AppendVisible(child, depth + 1);
            }
        }

        private void EnsureVisible(FluentTreeGridNode node)
        {
            int index = _visibleRows.IndexOf(node);
            if (index < 0)
            {
                return;
            }

            int rowHeight = Scale(BaseRowHeight);
            int top = Scale(BaseHeaderHeight) + index * rowHeight - _scrollOffset;
            if (top < Scale(BaseHeaderHeight))
            {
                _scrollOffset = Scale(BaseHeaderHeight) + index * rowHeight - Scale(BaseHeaderHeight);
            }
            else if (top + rowHeight > Height)
            {
                // Absolute terms again: the viewport-relative top already had the offset taken out of
                // it, so re-adding it under-scrolls by exactly what is already scrolled.
                _scrollOffset = Scale(BaseHeaderHeight) + index * rowHeight + rowHeight - Height;
            }

            ClampScroll();
        }

        private void ClampScroll()
        {
            int content = Scale(BaseHeaderHeight) + _visibleRows.Count * Scale(BaseRowHeight);
            _scrollOffset = Math.Max(0, Math.Min(_scrollOffset, Math.Max(0, content - Height)));
        }

        private int[] ColumnEdges()
        {
            int[] widths = new int[_columns.Count];
            int fixedTotal = 0;
            int fillCount = 0;
            for (int i = 0; i < _columns.Count; i++)
            {
                int w = Scale(_columns[i].Width);
                if (w <= 0)
                {
                    fillCount++;
                }
                else
                {
                    widths[i] = w;
                    fixedTotal += w;
                }
            }

            int remaining = Math.Max(0, Width - fixedTotal);
            int fillWidth = fillCount > 0 ? remaining / fillCount : 0;
            var edges = new int[_columns.Count + 1];
            for (int i = 0; i < _columns.Count; i++)
            {
                edges[i + 1] = edges[i] + (widths[i] > 0 ? widths[i] : fillWidth);
            }

            return edges;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ControlHelper.PaintFullBackground(this, g);
            FluentGraphics.SetupGraphics(g);
            if (_visibleRows.Count == 0 && _root.Nodes.Count > 0)
            {
                Rebuild();
            }

            ClampScroll();
            FluentPalette p = Palette;
            int headerHeight = Scale(BaseHeaderHeight);
            int rowHeight = Scale(BaseRowHeight);
            int[] edges = ColumnEdges();

            // Rows first; the opaque header band is painted on top afterwards,
            // so scrolled content slides under it (GDI text ignores GDI+ clipping).
            int first = Math.Max(0, _scrollOffset / Math.Max(1, rowHeight));
            int last = Math.Min(_visibleRows.Count - 1, first + Height / Math.Max(1, rowHeight) + 1);
            for (int r = first; r <= last; r++)
            {
                FluentTreeGridNode node = _visibleRows[r];
                float y = headerHeight + r * rowHeight - _scrollOffset;
                var rowRect = new RectangleF(0, y, Width, rowHeight);

                bool selectedRow = ReferenceEquals(node, _selected);
                if (selectedRow)
                {
                    using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, p.AccentFillSecondary)))
                    {
                        g.FillRectangle(brush, rowRect);
                    }

                    using (var brush = new SolidBrush(p.SystemAccentColorPrimary))
                    {
                        g.FillRectangle(brush, 0, y + 4, Scale(3), rowHeight - 8);
                    }
                }
                else if (r == _hoveredRow)
                {
                    using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, p.SubtleFillSecondary)))
                    {
                        g.FillRectangle(brush, rowRect);
                    }
                }

                int depth = _depths[node];
                float chevronX = Scale(6) + depth * Scale(BaseIndent);
                bool hasChildren = node.Nodes.Count > 0;
                if (hasChildren)
                {
                    int chevron = node.IsExpanded ? 0xE70D : 0xE76C;
                    FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph(chevron), FluentTypography.Icon(7f),
                        p.TextFillSecondary, new RectangleF(chevronX, y + (rowHeight - Scale(14)) / 2f, Scale(14), Scale(14)));
                }

                float textX = chevronX + (hasChildren ? Scale(16) : Scale(2));
                if (node.Icon != SymbolRegular.Empty)
                {
                    FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)node.Icon), FluentTypography.IconRegular(9f),
                        p.TextFillSecondary, new RectangleF(textX, y + (rowHeight - Scale(16)) / 2f, Scale(16), Scale(16)));
                    textX += Scale(18);
                }

                using (var format = new StringFormat(StringFormatFlags.NoWrap))
                {
                    format.LineAlignment = StringAlignment.Center;
                    format.Trimming = StringTrimming.EllipsisCharacter;
                    if (_columns.Count == 0)
                    {
                        var full = new RectangleF(textX, y, Width - textX - Scale(8), rowHeight);
                        FluentGraphics.DrawText(g, node.Text, Font,
                            Enabled ? p.TextFillPrimary : p.TextFillDisabled, full, format);
                    }

                    for (int c = 0; c < _columns.Count; c++)
                    {
                        format.Alignment = AlignOf(_columns[c].TextAlign);
                        string value = c == 0 ? node.Text :
                            (node.Cells.Count > c - 1 ? node.Cells[c - 1] : string.Empty);
                        float left = c == 0 ? textX : edges[c] + Scale(8);
                        float right = edges[Math.Min(1, edges.Length - 1)];
                        if (c > 0)
                        {
                            right = edges[c + 1];
                        }

                        var rect = new RectangleF(left, y, Math.Max(0, right - left - Scale(8)), rowHeight);
                        FluentGraphics.DrawText(g, value, Font,
                            Enabled ? p.TextFillPrimary : p.TextFillDisabled, rect, format);
                    }
                }

                using (var pen = new Pen(p.DividerStrokeDefault, 1f))
                {
                    float lineY = y + rowHeight - 1;
                    if (r < _visibleRows.Count - 1)
                    {
                        g.DrawLine(pen, 0, lineY, Width, lineY);
                    }
                }
            }

            g.ResetClip();

            // Header band, painted last so it covers scrolled rows.
            using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, p.ControlFillSecondary)))
            {
                g.FillRectangle(brush, 0, 0, Width, headerHeight);
            }

            using (var format = new StringFormat(StringFormatFlags.NoWrap))
            {
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                for (int i = 0; i < _columns.Count; i++)
                {
                    format.Alignment = AlignOf(_columns[i].TextAlign);
                    var rect = new RectangleF(edges[i] + Scale(8), 0, edges[i + 1] - edges[i] - Scale(16), headerHeight);
                    FluentGraphics.DrawText(g, _columns[i].Title, FluentTypography.Caption, p.TextFillSecondary, rect, format);
                }
            }

            using (var pen = new Pen(p.DividerStrokeDefault, 1f))
            {
                g.DrawLine(pen, 0, headerHeight - 1, Width, headerHeight - 1);
            }

            // Vertical column separators below the header.
            using (var pen = new Pen(p.DividerStrokeDefault, 1f))
            {
                for (int i = 1; i < _columns.Count; i++)
                {
                    g.DrawLine(pen, edges[i], headerHeight, edges[i], Height);
                }
            }
        }

        private static StringAlignment AlignOf(HorizontalAlignment align)
        {
            switch (align)
            {
                case HorizontalAlignment.Center: return StringAlignment.Center;
                case HorizontalAlignment.Right: return StringAlignment.Far;
                default: return StringAlignment.Near;
            }
        }

        private int RowAt(Point pt)
        {
            int headerHeight = Scale(BaseHeaderHeight);
            int rowHeight = Scale(BaseRowHeight);
            if (pt.Y < headerHeight)
            {
                return -1;
            }

            int index = (pt.Y + _scrollOffset - headerHeight) / Math.Max(1, rowHeight);
            return index >= 0 && index < _visibleRows.Count ? index : -1;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int row = RowAt(e.Location);
            if (row < 0)
            {
                return;
            }

            FluentTreeGridNode node = _visibleRows[row];
            int depth = _depths[node];
            int chevronX = Scale(6) + depth * Scale(BaseIndent);
            var chevronRect = new RectangleF(chevronX, 0, Scale(18), Height);
            if (node.Nodes.Count > 0 && chevronRect.Contains(e.Location))
            {
                node.IsExpanded = !node.IsExpanded;
                OnNodeExpandedChanged();
                return;
            }

            SelectedNode = node;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int row = RowAt(e.Location);
            if (row != _hoveredRow)
            {
                _hoveredRow = row;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoveredRow = -1;
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int rowHeight = Scale(BaseRowHeight);
            _scrollOffset += e.Delta > 0 ? -rowHeight : rowHeight;
            ClampScroll();

            // The rows moved under a pointer that did not, so the highlight follows the rows.
            _hoveredRow = RowAt(e.Location);
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Up:
                case Keys.Down:
                case Keys.Left:
                case Keys.Right:
                case Keys.Home:
                case Keys.End:
                    return true;
            }

            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int index = _selected == null ? -1 : _visibleRows.IndexOf(_selected);
            switch (e.KeyCode)
            {
                case Keys.Down:
                    index = Math.Min(_visibleRows.Count - 1, index + 1);
                    break;
                case Keys.Up:
                    index = Math.Max(0, index - 1);
                    break;
                case Keys.Home:
                    index = 0;
                    break;
                case Keys.End:
                    index = Math.Max(0, _visibleRows.Count - 1);
                    break;
                case Keys.Right:
                    if (_selected != null && _selected.Nodes.Count > 0 && !_selected.IsExpanded)
                    {
                        _selected.IsExpanded = true;
                        OnNodeExpandedChanged();
                    }

                    return;
                case Keys.Left:
                    if (_selected != null && _selected.IsExpanded)
                    {
                        _selected.IsExpanded = false;
                        OnNodeExpandedChanged();
                    }

                    return;
                default:
                    return;
            }

            if (index >= 0 && index < _visibleRows.Count)
            {
                SelectedNode = _visibleRows[index];
                e.Handled = true;
            }
        }
    }
}

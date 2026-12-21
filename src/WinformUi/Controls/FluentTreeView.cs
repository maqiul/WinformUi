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
    /// <summary>A node in <see cref="FluentTreeView"/>.</summary>
    public class FluentTreeNode
    {
        private readonly FluentTreeViewNodeCollection _nodes;
        private string _text;
        private SymbolRegular _icon;
        private bool _isExpanded;
        private int _batch;

        internal FluentTreeView Owner;

        public FluentTreeNode()
        {
            _nodes = new FluentTreeViewNodeCollection(this);
        }

        public FluentTreeNode(string text)
            : this()
        {
            Text = text;
        }

        public FluentTreeNode(string text, params FluentTreeNode[] children)
            : this()
        {
            Text = text;
            if (children == null)
            {
                return;
            }

            foreach (FluentTreeNode child in children)
            {
                _nodes.Add(child);
            }
        }

        /// <summary>Row label; editing it repaints the tree that owns this node.</summary>
        [Description("Row label; editing it repaints the tree that owns this node.")]
        public string Text
        {
            get { return _text; }
            set
            {
                if (_text != value)
                {
                    _text = value;
                    VisualChanged();
                }
            }
        }

        /// <summary>Row glyph; editing it repaints the tree that owns this node.</summary>
        [Description("Row glyph; editing it repaints the tree that owns this node.")]
        public SymbolRegular Icon
        {
            get { return _icon; }
            set
            {
                if (_icon != value)
                {
                    _icon = value;
                    VisualChanged();
                }
            }
        }

        [Description("Application data carried with the node.")]
        public object Tag { get; set; }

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

        /// <summary>Child nodes; adding or removing one re-flattens the tree that owns this node.</summary>
        [Description("Child nodes; adding or removing one re-flattens the tree that owns this node.")]
        public FluentTreeViewNodeCollection Nodes => _nodes;

        /// <summary>Whether the given node sits somewhere below this one.</summary>
        internal bool Holds(FluentTreeNode node)
        {
            foreach (FluentTreeNode child in _nodes)
            {
                if (ReferenceEquals(child, node) || child.Holds(node))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Hands a subtree to the tree owning this node, so its edits reach the rows.</summary>
        internal void Adopt(FluentTreeNode child)
        {
            if (child == null)
            {
                return;
            }

            child.Owner = Owner;
            foreach (FluentTreeNode grand in child.Nodes)
            {
                Adopt(grand);
            }
        }

        /// <summary>Detaches a subtree, so edits to a node that left the tree stop repainting it.</summary>
        internal void Orphan(FluentTreeNode child)
        {
            if (child == null)
            {
                return;
            }

            child.Owner = null;
            foreach (FluentTreeNode grand in child.Nodes)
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

        private void VisualChanged()
        {
            Owner?.Invalidate();
        }
    }

    /// <summary>Child nodes of a <see cref="FluentTreeNode"/>, and the root list of the tree.</summary>
    public sealed class FluentTreeViewNodeCollection : Collection<FluentTreeNode>
    {
        private readonly FluentTreeNode _owner;

        internal FluentTreeViewNodeCollection(FluentTreeNode owner)
        {
            _owner = owner;
        }

        /// <summary>Adds several nodes and re-flattens once.</summary>
        public void AddRange(IEnumerable<FluentTreeNode> nodes)
        {
            if (nodes == null)
            {
                return;
            }

            _owner.BeginBatch();
            try
            {
                foreach (FluentTreeNode node in nodes)
                {
                    Add(node);
                }
            }
            finally
            {
                _owner.EndBatch();
            }
        }

        protected override void InsertItem(int index, FluentTreeNode item)
        {
            Guard(item);
            base.InsertItem(index, item);
            _owner.Adopt(item);
            _owner.RowsChanged();
        }

        protected override void RemoveItem(int index)
        {
            FluentTreeNode item = this[index];
            base.RemoveItem(index);
            _owner.Orphan(item);
            _owner.RowsChanged();
        }

        protected override void SetItem(int index, FluentTreeNode item)
        {
            Guard(item);
            FluentTreeNode previous = this[index];
            base.SetItem(index, item);
            _owner.Orphan(previous);
            _owner.Adopt(item);
            _owner.RowsChanged();
        }

        /// <summary>
        /// Refuses a node that already wraps the one it is being added to: the flatten walk follows
        /// children, so a cycle would take the process down with it.
        /// </summary>
        private void Guard(FluentTreeNode item)
        {
            if (item != null && (ReferenceEquals(item, _owner) || item.Holds(_owner)))
            {
                throw new ArgumentException("A node cannot be placed inside itself.", "item");
            }
        }

        protected override void ClearItems()
        {
            foreach (FluentTreeNode node in this)
            {
                _owner.Orphan(node);
            }

            base.ClearItems();
            _owner.RowsChanged();
        }
    }

    /// <summary>
    /// Fluent tree view: indent + chevron expansion,
    /// subtle hover and accent selection pill.
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    public class FluentTreeView : FluentControlBase
    {
        private int RowHeight => Scale(30);
        private int Indent => Scale(18);

        /// <summary>Tree rows report as an outline so assistive tools read the nesting.</summary>
        protected override AccessibleRole DefaultAccessibleRole => AccessibleRole.Outline;

        // An empty node owns the root list: adoption and repainting then run through the same
        // collection the nested nodes use, at any depth.
        private readonly FluentTreeNode _root = new FluentTreeNode();
        private readonly List<KeyValuePair<FluentTreeNode, int>> _visible = new List<KeyValuePair<FluentTreeNode, int>>();
        private FluentTreeNode _selectedNode;
        private int _hoverIndex = -1;
        private int _scrollOffset;
        private readonly StringFormat _rowFormat = new StringFormat
        {
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap,
            Trimming = StringTrimming.EllipsisCharacter
        };
        private SolidBrush _pillBrush;
        private SolidBrush _barBrush;
        private readonly Font _chevronFont = FluentTypography.Icon(7f);
        private readonly Font _nodeIconFont = FluentTypography.IconRegular(11f);

        public event EventHandler SelectedNodeChanged;
        public event EventHandler NodeExpandedChanged;

        public FluentTreeView()
        {
            _root.Owner = this;
            Size = new Size(240, 200);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentTreeViewNodeCollection RootNodes => _root.Nodes;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentTreeNode SelectedNode
        {
            get { return _selectedNode; }
            set
            {
                if (_selectedNode != value)
                {
                    _selectedNode = value;
                    OnSelectedNodeChanged(EventArgs.Empty);
                    Invalidate();
                }
            }
        }

        protected virtual void OnSelectedNodeChanged(EventArgs e)
        {
            SelectedNodeChanged?.Invoke(this, e);
        }

        protected virtual void OnNodeExpandedChanged(EventArgs e)
        {
            NodeExpandedChanged?.Invoke(this, e);
        }

        public void Rebuild()
        {
            _visible.Clear();
            foreach (var node in _root.Nodes)
            {
                Flatten(node, 0);
            }

            // Only a node that left the tree stops being a selection. A node that is merely hidden
            // because its parent folded up is still there, and the selection has to be waiting for
            // the branch when it opens again.
            if (_selectedNode != null && _selectedNode.Owner != this)
            {
                _selectedNode = null;
                OnSelectedNodeChanged(EventArgs.Empty);
            }

            ClampScroll();
            Invalidate();
        }

        /// <summary>Keeps the viewport inside a tree that collapsed under it.</summary>
        private void ClampScroll()
        {
            int max = Math.Max(0, _visible.Count * RowHeight - Height);
            if (_scrollOffset > max)
            {
                _scrollOffset = max;
            }
        }

        /// <summary>Scrolls the least amount that brings a row fully into view.</summary>
        private void EnsureVisible(int index)
        {
            if (index < 0 || index >= _visible.Count)
            {
                return;
            }

            int top = index * RowHeight;
            if (top < _scrollOffset)
            {
                _scrollOffset = top;
            }
            else if (top + RowHeight > _scrollOffset + Height)
            {
                _scrollOffset = top + RowHeight - Height;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ClampScroll();
            Invalidate();
        }

        private void Flatten(FluentTreeNode node, int depth)
        {
            _visible.Add(new KeyValuePair<FluentTreeNode, int>(node, depth));
            if (node.IsExpanded)
            {
                foreach (var child in node.Nodes)
                {
                    Flatten(child, depth + 1);
                }
            }
        }

        private int RowIndexAt(int y)
        {
            int index = (y + _scrollOffset) / RowHeight;
            return index < 0 || index >= _visible.Count ? -1 : index;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = RowIndexAt(e.Y);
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
        /// every visible node on each mouse message.
        /// </summary>
        private void InvalidateHover(int index)
        {
            if (index < 0 || index >= _visible.Count)
            {
                return;
            }

            int row = RowHeight;
            int top = index * row - _scrollOffset;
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

            int index = (e.Y + _scrollOffset) / RowHeight;
            if (index < 0 || index >= _visible.Count) return;

            var entry = _visible[index];
            float chevronX = 4 + entry.Value * Indent;
            if (entry.Key.Nodes.Count > 0 && e.X >= chevronX && e.X <= chevronX + 18)
            {
                // IsExpanded re-flattens on its own; calling Rebuild here would do it twice.
                entry.Key.IsExpanded = !entry.Key.IsExpanded;
                OnNodeExpandedChanged(EventArgs.Empty);
                return;
            }

            SelectedNode = entry.Key;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int maxOffset = Math.Max(0, _visible.Count * RowHeight - Height);
            _scrollOffset = Math.Max(0, Math.Min(maxOffset, _scrollOffset - e.Delta / 2));

            // The rows moved under a pointer that did not move, so the highlight follows the rows.
            _hoverIndex = RowIndexAt(e.Y);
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
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int index = _selectedNode == null ? -1 : _visible.FindIndex(kv => kv.Key == _selectedNode);

            switch (e.KeyCode)
            {
                case Keys.Down:
                    if (index < _visible.Count - 1)
                    {
                        SelectedNode = _visible[index + 1].Key;
                        EnsureVisible(index + 1);
                    }

                    e.Handled = true;
                    break;
                case Keys.Up:
                    if (index > 0)
                    {
                        SelectedNode = _visible[index - 1].Key;
                        EnsureVisible(index - 1);
                    }

                    e.Handled = true;
                    break;
                case Keys.Right:
                    if (_selectedNode != null && _selectedNode.Nodes.Count > 0 && !_selectedNode.IsExpanded)
                    {
                        _selectedNode.IsExpanded = true;
                        OnNodeExpandedChanged(EventArgs.Empty);
                    }

                    e.Handled = true;
                    break;
                case Keys.Left:
                    if (_selectedNode != null && _selectedNode.IsExpanded)
                    {
                        _selectedNode.IsExpanded = false;
                        OnNodeExpandedChanged(EventArgs.Empty);
                    }

                    e.Handled = true;
                    break;
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            _hoverIndex = -1;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            if (_visible.Count == 0 && _root.Nodes.Count > 0)
            {
                Rebuild();
            }

            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            FluentPalette p = Palette;
            Color background = ControlHelper.GetEffectiveBackground(this);

            int first = _scrollOffset / RowHeight;
            int last = Math.Min(_visible.Count - 1, (_scrollOffset + Height) / RowHeight);

            for (int i = first; i <= last; i++)
            {
                var entry = _visible[i];
                FluentTreeNode node = entry.Key;
                float y = i * RowHeight - _scrollOffset;
                var rect = new RectangleF(2, y + 2, Width - 4, RowHeight - 4);

                bool selected = node == _selectedNode;
                bool hovered = i == _hoverIndex;

                if (selected || hovered)
                {
                    FluentGraphics.FillRoundedRect(g, CachedBrush(ref _pillBrush, AccentColor.Blend(p.SubtleFillSecondary, background)),
                        rect, FluentGraphics.ControlCornerRadius);
                }

                if (selected)
                {
                    FluentGraphics.FillRoundedRect(g, CachedBrush(ref _barBrush, p.SystemAccentColorPrimary),
                        new RectangleF(rect.X + 2, rect.Y + (rect.Height - 14) / 2f, 3, 14), 1.5f);
                }

                float x = 4 + entry.Value * Indent;

                if (node.Nodes.Count > 0)
                {
                    int chevron = node.IsExpanded ? 0xE70D : 0xE76C;
                    FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph(chevron), _chevronFont, p.TextFillSecondary, new RectangleF(x, y + (RowHeight - 14) / 2f, 14, 14));
                }

                x += 18;

                if (node.Icon != SymbolRegular.Empty)
                {
                    FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)node.Icon), _nodeIconFont, p.TextFillSecondary, new RectangleF(x, y + (RowHeight - 16) / 2f, 16, 16));
                    x += 22;
                }

                FluentGraphics.DrawText(g, node.Text ?? string.Empty, Font, p.TextFillPrimary,
                    new RectangleF(x, y, Width - x - 6, RowHeight), _rowFormat);
            }

            // The arrow keys move a selection that was otherwise only marked by a pill and a bar, so
            // a keyboard user could not see where they were. Same ring the list box draws.
            if (Focused && ShowFocusCues && _selectedNode != null)
            {
                int selected = _visible.FindIndex(entry => ReferenceEquals(entry.Key, _selectedNode));
                if (selected >= 0)
                {
                    float y = selected * RowHeight - _scrollOffset;
                    if (y >= -RowHeight && y < Height)
                    {
                        FluentGraphics.DrawFocusVisual(g, new RectangleF(2, y + 2, Width - 4, RowHeight - 4), FluentGraphics.ControlCornerRadius, p);
                    }
                }
            }
        }

        private SolidBrush CachedBrush(ref SolidBrush slot, Color color)
        {
            // Keying the slot on its color refits it on the next paint, so no theme hook is needed.
            if (slot != null && slot.Color.ToArgb() == color.ToArgb())
            {
                return slot;
            }

            SolidBrush previous = slot;
            slot = new SolidBrush(color);
            if (previous != null)
            {
                previous.Dispose();
            }

            return slot;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _rowFormat.Dispose();
                _pillBrush?.Dispose();
                _barBrush?.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Cover gallery: the tiles wrap into rows of equal size, each with its caption underneath, the way
    /// a shelf of media cases lays out a library. The focused tile gets the accent frame; the strip
    /// scrolls with the wheel whenever the rows no longer fit.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SelectedIndexChanged")]
    [DefaultProperty("SelectedIndex")]
    public class FluentCoverView : FluentControlBase, IFluentCoverOwner
    {
        /// <summary>Reports as a list whose rows an assistive reader can walk.</summary>
        protected override AccessibleRole DefaultAccessibleRole => AccessibleRole.List;

        private const int CaptionHeight = 34;
        private const int ScrollBarWidth = 6;

        private readonly FluentCoverItemCollection _items;
        private readonly List<Rectangle> _tiles = new List<Rectangle>();
        private int _selectedIndex = -1;
        private int _hoverIndex = -1;
        private int _scrollOffset;
        private int _contentHeight;
        private int _viewportHeight;
        private Size _itemSize = new Size(140, 116);
        private int _gap = 8;
        private int _columns;
        private bool _showDescription = true;

        /// <summary>Raised when the focused tile changes.</summary>
        public event EventHandler SelectedIndexChanged;

        /// <summary>Raised when a tile is clicked; the clicked tile is already focused.</summary>
        public event EventHandler ItemClicked;

        public FluentCoverView()
        {
            _items = new FluentCoverItemCollection(this);
            Size = new Size(480, 320);
        }

        /// <summary>The tiles, in order.</summary>
        [Category("Data")]
        [Description("The tiles, in order.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public FluentCoverItemCollection Items
        {
            get { return _items; }
        }

        /// <summary>Tile in the accent frame.</summary>
        [Category("Behavior")]
        [DefaultValue(-1)]
        [Description("Tile in the accent frame.")]
        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int target = ClampIndex(value);
                if (target == _selectedIndex)
                {
                    return;
                }

                _selectedIndex = target;
                EnsureVisible(target);
                Invalidate();
                RaiseSelected();
            }
        }

        /// <summary>Size of one tile, caption included.</summary>
        [Category("Layout")]
        [DefaultValue(typeof(Size), "140, 116")]
        [Description("Size of one tile, caption included.")]
        public Size ItemSize
        {
            get { return _itemSize; }
            set
            {
                _itemSize = new Size(Math.Max(24, value.Width), Math.Max(24, value.Height));
                Invalidate();
            }
        }

        /// <summary>Space between tiles, in both directions.</summary>
        [Category("Layout")]
        [DefaultValue(8)]
        [Description("Space between tiles, in both directions.")]
        public int Gap
        {
            get { return _gap; }
            set
            {
                _gap = Math.Max(0, value);
                Invalidate();
            }
        }

        /// <summary>Tiles per row; 0 fits as many as the width allows.</summary>
        [Category("Layout")]
        [DefaultValue(0)]
        [Description("Tiles per row; 0 fits as many as the width allows.")]
        public int Columns
        {
            get { return _columns; }
            set
            {
                _columns = Math.Max(0, value);
                Invalidate();
            }
        }

        /// <summary>Whether the second line of a tile is drawn under its label.</summary>
        [DefaultValue(true)]
        [Category("Appearance")]
        [Description("Whether the second line of a tile is drawn under its label.")]
        public bool ShowDescription
        {
            get { return _showDescription; }
            set
            {
                _showDescription = value;
                Invalidate();
            }
        }

        /// <summary>Number of tiles.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int ItemCount
        {
            get { return _items.Count; }
        }

        /// <summary>Focused tile, or null when the gallery is empty.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentCoverItem SelectedItem
        {
            get { return _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null; }
        }

        /// <summary>Rows the tiles need at the current width.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int RowCount
        {
            get
            {
                int columns = ColumnCount();
                return columns <= 0 || _items.Count == 0 ? 0 : (_items.Count + columns - 1) / columns;
            }
        }

        private int ColumnCount()
        {
            if (_columns > 0)
            {
                return _columns;
            }

            int unit = Scale(_itemSize.Width) + Scale(_gap);
            int available = Math.Max(1, ClientSize.Width - Padding.Horizontal);
            return Math.Max(1, (available + Scale(_gap)) / unit);
        }

        /// <summary>Lays the rows out, recording where each tile lands.</summary>
        private void Arrange()
        {
            _tiles.Clear();
            int columns = ColumnCount();
            int width = Scale(_itemSize.Width);
            int height = Scale(_itemSize.Height);
            int gap = Scale(_gap);
            int left = Padding.Left;
            int top = Padding.Top;
            for (int i = 0; i < _items.Count; i++)
            {
                int row = i / columns;
                int column = i % columns;
                _tiles.Add(new Rectangle(left + column * (width + gap), top + row * (height + gap), width, height));
            }

            int rows = RowCount;
            _contentHeight = rows == 0 ? 0 : rows * height + (rows - 1) * gap;
            _viewportHeight = Math.Max(1, ClientSize.Height - Padding.Vertical);
            int limit = Math.Max(0, _contentHeight - _viewportHeight);
            _scrollOffset = Math.Max(0, Math.Min(_scrollOffset, limit));
        }

        private int ClampIndex(int value)
                {
                    if (_items.Count == 0 || value < 0)
                    {
                        return -1;
                    }
        
                    return Math.Min(value, _items.Count - 1);
                }

        void IFluentCoverOwner.CoverItemsChanged()
        {
            if (_selectedIndex >= _items.Count)
            {
                _selectedIndex = _items.Count - 1;
                RaiseSelected();
            }
            else if (_selectedIndex < 0 && _items.Count > 0)
            {
                _selectedIndex = 0;
                RaiseSelected();
            }

            Invalidate();
        }

        private void RaiseSelected()
        {
            EventHandler handler = SelectedIndexChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void EnsureVisible(int index)
        {
            Arrange();
            if (index < 0 || index >= _tiles.Count)
            {
                return;
            }

            Rectangle tile = _tiles[index];
            int viewTop = _scrollOffset;
            int viewBottom = viewTop + _viewportHeight;
            if (tile.Top < viewTop)
            {
                _scrollOffset = tile.Top;
            }
            else if (tile.Bottom > viewBottom)
            {
                _scrollOffset = tile.Bottom - _viewportHeight;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            Arrange();
            for (int i = 0; i < _tiles.Count; i++)
            {
                Rectangle placed = _tiles[i];
                var visible = new Rectangle(placed.Left, placed.Top - _scrollOffset, placed.Width, placed.Height);
                if (visible.Bottom < 0 || visible.Top > Height)
                {
                    continue;
                }

                PaintTile(g, _items[i], visible, i);
            }

            PaintScrollBar(g);

            if (ShowFocusCues && Focused && _selectedIndex >= 0 && _selectedIndex < _tiles.Count)
            {
                Rectangle placed = _tiles[_selectedIndex];
                var visible = new Rectangle(placed.Left, placed.Top - _scrollOffset, placed.Width, placed.Height);
                FluentGraphics.DrawFocusVisual(g, new RectangleF(visible.X + 1, visible.Y + 1,
                    visible.Width - 2, visible.Height - 2), FluentGraphics.ControlCornerRadius, Palette);
            }
        }

        private void PaintTile(Graphics g, FluentCoverItem item, Rectangle bounds, int index)
        {
            bool selected = index == _selectedIndex;
            bool hovered = index == _hoverIndex && Enabled;
            int caption = Scale(CaptionHeight);
            var face = new Rectangle(bounds.Left, bounds.Top, bounds.Width, Math.Max(1, bounds.Height - caption));
            Color back = ControlHelper.BlendOverParent(this,
                hovered ? Palette.ControlAltFillQuarternary : Palette.ControlAltFillSecondary);
            using (var brush = new SolidBrush(back))
            {
                FluentGraphics.FillRoundedRect(g, brush, bounds, ScaleF(FluentGraphics.ControlCornerRadius));
            }

            if (item.Image != null)
            {
                DrawCovered(g, item.Image, face);
            }

            PaintCaption(g, item, face.Bottom, bounds);

            Color stroke = selected
                ? Palette.AccentFillDefault
                : hovered ? Palette.ControlStrokeDefault : Color.Transparent;
            if (stroke.A != 0)
            {
                using (var pen = new Pen(stroke, ScaleF(selected ? 2f : 1f)))
                {
                    FluentGraphics.DrawRoundedRect(g, pen, new RectangleF(bounds.X + 1, bounds.Y + 1,
                        bounds.Width - 2, bounds.Height - 2), ScaleF(FluentGraphics.ControlCornerRadius));
                }
            }
        }

        private void PaintCaption(Graphics g, FluentCoverItem item, int top, Rectangle bounds)
        {
            int left = bounds.Left + Scale(4);
            int width = Math.Max(10, bounds.Right - left - Scale(4));
            Color label = Enabled ? Palette.TextFillPrimary : Palette.TextFillDisabled;
            Color detail = Enabled ? Palette.TextFillSecondary : Palette.TextFillDisabled;
            using (var format = new StringFormat
            {
                FormatFlags = StringFormatFlags.NoWrap,
                LineAlignment = StringAlignment.Near,
                Trimming = StringTrimming.EllipsisCharacter
            })
            {
                if (item.Label.Length > 0)
                {
                    FluentGraphics.DrawText(g, item.Label, FluentTypography.BodyStrong, label,
                        new RectangleF(left, top + Scale(3), width, Scale(16)), format);
                }

                if (_showDescription && item.Description.Length > 0)
                {
                    FluentGraphics.DrawText(g, item.Description, FluentTypography.Caption, detail,
                        new RectangleF(left, top + Scale(19), width, Scale(14)), format);
                }
            }
        }

        /// <summary>Fills the face with the image, cropping what overflows so the proportion holds.</summary>
        private void DrawCovered(Graphics g, Image image, Rectangle bounds)
        {
            double scaleX = (double)bounds.Width / Math.Max(1, image.Width);
            double scaleY = (double)bounds.Height / Math.Max(1, image.Height);
            double scale = Math.Max(scaleX, scaleY);
            int width = Math.Max(1, (int)Math.Round(image.Width * scale));
            int height = Math.Max(1, (int)Math.Round(image.Height * scale));
            var source = new Rectangle(bounds.Left + (bounds.Width - width) / 2,
                bounds.Top + (bounds.Height - height) / 2, width, height);

            GraphicsState state = g.Save();
            try
            {
                g.SetClip(bounds, CombineMode.Replace);
                g.DrawImage(image, source);
            }
            finally
            {
                g.Restore(state);
            }
        }

        private void PaintScrollBar(Graphics g)
        {
            if (_contentHeight <= _viewportHeight)
            {
                return;
            }

            int width = Scale(ScrollBarWidth);
            int track = _viewportHeight;
            int thumb = Math.Max(Scale(28), (int)Math.Round((double)track * _viewportHeight / _contentHeight));
            int range = Math.Max(1, _contentHeight - _viewportHeight);
            int top = Padding.Top + (int)Math.Round((double)_scrollOffset / range * Math.Max(0, track - thumb));
            var bounds = new Rectangle(Width - width - Scale(2), top, width, thumb);
            using (var brush = new SolidBrush(Palette.ControlStrongFillDefault))
            {
                FluentGraphics.FillRoundedRect(g, brush, bounds, width / 2f);
            }
        }

        private int HitTest(Point location)
        {
            for (int i = 0; i < _tiles.Count; i++)
            {
                Rectangle placed = _tiles[i];
                var visible = new Rectangle(placed.Left, placed.Top - _scrollOffset, placed.Width, placed.Height);
                if (visible.Contains(location))
                {
                    return i;
                }
            }

            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Arrange();
            int hit = HitTest(e.Location);
            Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
            if (hit != _hoverIndex)
            {
                _hoverIndex = hit;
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

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            Arrange();
            int hit = HitTest(e.Location);
            if (hit < 0)
            {
                return;
            }

            if (hit != _selectedIndex)
            {
                SelectedIndex = hit;
            }

            EventHandler handler = ItemClicked;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Arrange();
            int step = Scale(_itemSize.Height) + Scale(_gap);
            // A trackpad sends deltas below one notch; integer division would drop them entirely.
            int notches = e.Delta / 120;
            if (notches == 0)
            {
                notches = e.Delta > 0 ? 1 : -1;
            }

            _scrollOffset = Math.Max(0, Math.Min(Math.Max(0, _contentHeight - _viewportHeight),
                _scrollOffset - notches * step));
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int columns = ColumnCount();
            if (e.KeyCode == Keys.Left)
            {
                StepBy(-1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Right)
            {
                StepBy(1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up)
            {
                StepBy(-columns);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Down)
            {
                StepBy(columns);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Home && _items.Count > 0)
            {
                SelectedIndex = 0;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.End && _items.Count > 0)
            {
                SelectedIndex = _items.Count - 1;
                e.Handled = true;
            }
        }

        private void StepBy(int delta)
        {
            if (_items.Count == 0)
            {
                return;
            }

            int start = _selectedIndex < 0 ? 0 : _selectedIndex;
            int target = Math.Max(0, Math.Min(_items.Count - 1, start + delta));
            if (target != _selectedIndex)
            {
                SelectedIndex = target;
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Up:
                case Keys.Down:
                case Keys.Home:
                case Keys.End:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }
    }
}

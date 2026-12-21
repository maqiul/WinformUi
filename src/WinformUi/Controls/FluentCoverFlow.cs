using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
    /// One tile of a <see cref="FluentCoverFlow"/> or <see cref="FluentCoverView"/>.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class FluentCoverItem
    {
        private Image _image;
        private string _label = string.Empty;
        private string _description = string.Empty;
        private object _tag;

        internal Control Owner;

        public FluentCoverItem()
        {
        }

        public FluentCoverItem(Image image, string label)
        {
            _image = image;
            _label = label ?? string.Empty;
        }

        public FluentCoverItem(Image image, string label, string description)
        {
            _image = image;
            _label = label ?? string.Empty;
            _description = description ?? string.Empty;
        }

        /// <summary>Face of the tile; null leaves it a plain panel.</summary>
        [DefaultValue(null)]
        [RefreshProperties(RefreshProperties.Repaint)]
        [Localizable(false)]
        [Category("Data")]
        [Description("Face of the tile; null leaves it a plain panel.")]
        public Image Image
        {
            get { return _image; }
            set { _image = value; Refresh(); }
        }

        /// <summary>Line drawn under the tile.</summary>
        [DefaultValue("")]
        [Localizable(true)]
        [Category("Data")]
        [Description("Line drawn under the tile.")]
        public string Label
        {
            get { return _label; }
            set { _label = value ?? string.Empty; Refresh(); }
        }

        /// <summary>Second line, used by the cover view.</summary>
        [DefaultValue("")]
        [Localizable(true)]
        [Category("Data")]
        [Description("Second line, used by the cover view.")]
        public string Description
        {
            get { return _description; }
            set { _description = value ?? string.Empty; Refresh(); }
        }

        /// <summary>Application data carried with the tile.</summary>
        [DefaultValue(null)]
        [Category("Data")]
        [Description("Application data carried with the tile.")]
        public object Tag
        {
            get { return _tag; }
            set { _tag = value; }
        }

        public override string ToString()
        {
            return _label;
        }

        /// <summary>The host draws its tiles straight from these objects, so an edit has to reach it.</summary>
        private void Refresh()
        {
            Control host = Owner;
            if (host != null && !host.IsDisposed)
            {
                host.Invalidate();
            }
        }
    }

    /// <summary>Cover tiles of a <see cref="FluentCoverFlow"/> or <see cref="FluentCoverView"/>.</summary>
    public sealed class FluentCoverItemCollection : Collection<FluentCoverItem>
    {
        private readonly Control _owner;

        internal FluentCoverItemCollection(Control owner)
        {
            _owner = owner;
        }

        /// <summary>Adds a tile from a face and a label.</summary>
        public int Add(Image image, string label)
        {
            var item = new FluentCoverItem(image, label);
            Add(item);
            return Count - 1;
        }

        protected override void InsertItem(int index, FluentCoverItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            base.InsertItem(index, item);
            item.Owner = _owner;
            Changed();
        }

        protected override void SetItem(int index, FluentCoverItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            FluentCoverItem previous = this[index];
            base.SetItem(index, item);
            if (previous != null)
            {
                previous.Owner = null;
            }

            item.Owner = _owner;
            Changed();
        }

        protected override void RemoveItem(int index)
        {
            FluentCoverItem previous = this[index];
            base.RemoveItem(index);
            if (previous != null)
            {
                previous.Owner = null;
            }

            Changed();
        }

        protected override void ClearItems()
        {
            foreach (FluentCoverItem item in this)
            {
                item.Owner = null;
            }

            base.ClearItems();
            Changed();
        }

        private void Changed()
        {
            _owner.Invalidate();
            IFluentCoverOwner target = _owner as IFluentCoverOwner;
            if (target != null)
            {
                target.CoverItemsChanged();
            }
        }
    }

    /// <summary>Implemented by controls that own a <see cref="FluentCoverItemCollection"/>.</summary>
    internal interface IFluentCoverOwner
    {
        void CoverItemsChanged();
    }

    /// <summary>
    /// Cover flow: tiles in a horizontal strip where the focused tile sits full size in the middle and
    /// its neighbours shrink and lean away so the selection reads as the centre of the strip. Move
    /// the selection with the arrows, the wheel, a click on a neighbour, or by dragging the strip.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SelectedIndexChanged")]
    [DefaultProperty("SelectedIndex")]
    public class FluentCoverFlow : FluentControlBase, IFluentCoverOwner
    {
        /// <summary>Reports as a list whose rows an assistive reader can walk.</summary>
        protected override AccessibleRole DefaultAccessibleRole => AccessibleRole.List;

        private const int TickInterval = 15;
        private const int MinimumNeighbourScale = 40;
        private const int MaximumPerspective = 100;

        private readonly FluentCoverItemCollection _items;
        private readonly Timer _animTimer = new Timer();

        private int _selectedIndex = -1;
        private float _offset;
        private DateTime _started;
        private float _from;
        private Size _itemSize = new Size(150, 112);
        private int _overlap = 55;
        private int _neighbourScale = 72;
        private int _perspective = 40;
        private bool _showLabels = true;
        private int _dragStartX;
        private float _dragStartOffset;
        private bool _dragging;

        /// <summary>Raised when the focused tile changes.</summary>
        public event EventHandler SelectedIndexChanged;

        /// <summary>Raised when a tile is clicked; the clicked tile is already focused.</summary>
        public event EventHandler ItemClicked;

        public FluentCoverFlow()
        {
            _items = new FluentCoverItemCollection(this);
            Size = new Size(520, 220);
            _animTimer.Interval = TickInterval;
            _animTimer.Tick += OnAnimTick;
        }

        /// <summary>The tiles, in order.</summary>
        [Category("Data")]
        [Description("The tiles, in order.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public FluentCoverItemCollection Items
        {
            get { return _items; }
        }

        /// <summary>Tile in the middle of the strip.</summary>
        [Category("Behavior")]
        [DefaultValue(-1)]
        [Description("Tile in the middle of the strip.")]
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
                AnimateTo(target);
                RaiseSelected();
            }
        }

        /// <summary>Size of the focused tile; neighbours are scaled from it.</summary>
        [Category("Layout")]
        [DefaultValue(typeof(Size), "150, 112")]
        [Description("Size of the focused tile; neighbours are scaled from it.")]
        public Size ItemSize
        {
            get { return _itemSize; }
            set
            {
                _itemSize = new Size(Math.Max(8, value.Width), Math.Max(8, value.Height));
                Invalidate();
            }
        }

        /// <summary>Distance a neighbour advances toward the middle, as a share of the tile width.</summary>
        [Category("Layout")]
        [DefaultValue(55)]
        [Description("Distance a neighbour advances toward the middle, as a percentage of the tile width.")]
        public int Overlap
        {
            get { return _overlap; }
            set
            {
                _overlap = Math.Max(6, Math.Min(100, value));
                Invalidate();
            }
        }

        /// <summary>Size of the immediate neighbour as a share of the focused tile.</summary>
        [Category("Layout")]
        [DefaultValue(72)]
        [Description("Size of the immediate neighbour as a percentage of the focused tile.")]
        public int NeighbourScale
        {
            get { return _neighbourScale; }
            set
            {
                _neighbourScale = Math.Max(MinimumNeighbourScale, Math.Min(100, value));
                Invalidate();
            }
        }

        /// <summary>How far the neighbours lean away, as a share of their height.</summary>
        [Category("Appearance")]
        [DefaultValue(40)]
        [Description("How far the neighbours lean away, as a percentage of their height.")]
        public int Perspective
        {
            get { return _perspective; }
            set
            {
                _perspective = Math.Max(0, Math.Min(MaximumPerspective, value));
                Invalidate();
            }
        }

        [DefaultValue(true)]
        [Category("Appearance")]
        [Description("Whether the caption line under each tile is drawn.")]
        public bool ShowLabels
        {
            get { return _showLabels; }
            set
            {
                _showLabels = value;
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

        /// <summary>Focused tile, or null when the strip is empty.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentCoverItem SelectedItem
        {
            get { return _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null; }
        }

        /// <summary>Focuses the next tile.</summary>
        public void SelectNext()
        {
            Step(1);
        }

        /// <summary>Focuses the previous tile.</summary>
        public void SelectPrevious()
        {
            Step(-1);
        }

        private void Step(int delta)
        {
            int count = _items.Count;
            if (count == 0)
            {
                return;
            }

            int target = _selectedIndex < 0
                ? delta > 0 ? 0 : count - 1
                : Math.Max(0, Math.Min(count - 1, _selectedIndex + delta));
            if (target != _selectedIndex)
            {
                SelectedIndex = target;
            }
        }

        private void AnimateTo(int target)
        {
            if (target < 0)
            {
                _offset = 0f;
                _animTimer.Stop();
                Invalidate();
                return;
            }

            _from = _offset;
            if (Math.Abs(_from - target) < 0.001f)
            {
                _offset = target;
                Invalidate();
                return;
            }

            _started = DateTime.UtcNow;
            _animTimer.Start();
            Invalidate();
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            double elapsed = (DateTime.UtcNow - _started).TotalMilliseconds;
            double t = elapsed / 260d;
            if (t >= 1d)
            {
                t = 1d;
                _animTimer.Stop();
            }

            double eased = 1d - Math.Pow(1d - t, 3d);
            _offset = (float)(_from + (_selectedIndex - _from) * eased);
            Invalidate();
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
                _offset = Math.Max(0, _selectedIndex);
                _animTimer.Stop();
                RaiseSelected();
            }
            else if (_selectedIndex < 0 && _items.Count > 0)
            {
                _selectedIndex = 0;
                _offset = 0;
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

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            if (_items.Count == 0)
            {
                return;
            }

            // Draw from the outside in so the focused tile ends up on top of the strip.
            int centre = (int)Math.Round(_offset);
            for (int rank = MaxVisibleRank; rank >= 1; rank--)
            {
                PaintTile(g, centre - rank);
                PaintTile(g, centre + rank);
            }

            PaintTile(g, centre);
        }

        private void PaintTile(Graphics g, int index)
        {
            if (index < 0 || index >= _items.Count)
            {
                return;
            }

            int width = Scale(_itemSize.Width);
            int height = Scale(_itemSize.Height);
            FluentCoverItem item = _items[index];
            float distance = index - _offset;
            float away = Math.Abs(distance);
            float scale = (float)Math.Pow(_neighbourScale / 100f, away);
            int tileWidth = Math.Max(1, (int)Math.Round(width * scale));
            int tileHeight = Math.Max(1, (int)Math.Round(height * scale));
            int step = Math.Max(1, (int)Math.Round(width * (_overlap / 100f) * scale));
            int centreX = Width / 2 + (int)Math.Round(step * distance);
            var bounds = new Rectangle(centreX - tileWidth / 2, (ClientHeight() - tileHeight) / 2, tileWidth, tileHeight);

            int alpha = (int)Math.Round(255f / (1f + away * 0.9f));
            bool focused = away < 0.5f;
            PaintFace(g, item, bounds, scale, distance, alpha, focused);
            if (_showLabels && item.Label.Length > 0)
            {
                PaintLabel(g, item.Label, bounds, alpha, focused, step);
            }
        }

        private int ClientHeight()
        {
            int reserved = _showLabels ? Scale(22) : 0;
            return Math.Max(1, Height - reserved);
        }

        /// <summary>
        /// Draws one face. GDI+ only transforms affinely, so the lean is a vertical shear of the tile
        /// whose far edge is also pulled in; that reads as depth without a projective warp.
        /// </summary>
        private void PaintFace(Graphics g, FluentCoverItem item, Rectangle bounds, float scale,
            float distance, int alpha, bool focused)
        {
            GraphicsState state = g.Save();
            try
            {
                float shear = (_perspective / 100f) * (bounds.Height / 2f) * (focused ? 0f : (distance > 0 ? -0.5f : 0.5f)) * scale;
                if (!focused)
                {
                    var matrix = new Matrix(1f, 0f, shear / Math.Max(1, bounds.Height), 1f, 0f, 0f);
                    g.MultiplyTransform(matrix);
                    matrix.Dispose();
                }

                Color back = ControlHelper.BlendOverParent(this, Palette.ControlAltFillSecondary);
                using (var brush = new SolidBrush(back))
                {
                    FluentGraphics.FillRoundedRect(g, brush, bounds, ScaleF(FluentGraphics.ControlCornerRadius));
                }

                if (item.Image != null)
                {
                    Rectangle face = bounds;
                    if (focused)
                    {
                        face.Inflate(-Scale(2), -Scale(2));
                    }

                    DrawCovered(g, item.Image, face, alpha);
                }

                if (focused)
                {
                    using (var pen = new Pen(Palette.AccentFillDefault, ScaleF(2f)))
                    {
                        FluentGraphics.DrawRoundedRect(g, pen, new RectangleF(bounds.X + 1, bounds.Y + 1,
                            bounds.Width - 2, bounds.Height - 2), ScaleF(FluentGraphics.ControlCornerRadius));
                    }
                }
                else
                {
                    using (var pen = new Pen(Color.FromArgb(alpha / 3, 0, 0, 0), 1f))
                    {
                        FluentGraphics.DrawRoundedRect(g, pen, new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f,
                            bounds.Width - 1, bounds.Height - 1), ScaleF(FluentGraphics.ControlCornerRadius));
                    }
                }
            }
            finally
            {
                g.Restore(state);
            }
        }

        /// <summary>Fills the tile with the image, cropping what overflows so the proportion holds.</summary>
        private void DrawCovered(Graphics g, Image image, Rectangle bounds, int alpha)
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
                if (alpha >= 255)
                {
                    g.DrawImage(image, source);
                    return;
                }

                using (var attributes = new ImageAttributes())
                {
                    var matrix = new ColorMatrix { Matrix33 = Math.Max(0f, Math.Min(1f, alpha / 255f)) };
                    attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                    g.DrawImage(image, source, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
                }
            }
            finally
            {
                g.Restore(state);
            }
        }

        private void PaintLabel(Graphics g, string text, Rectangle bounds, int alpha, bool focused, int step)
        {
            Color color = focused
                ? Color.FromArgb(alpha, Palette.TextFillPrimary)
                : Color.FromArgb(Math.Max(0, alpha - 60), Palette.TextFillSecondary);
            Font font = focused ? FluentTypography.BodyStrong : FluentTypography.Body;

            // Each label owns the distance to its neighbour, so a steep overlap ellipsizes the
            // side captions instead of letting them print on top of each other.
            int allowed = Math.Max(Scale(28), step);
            var layout = new RectangleF(bounds.Left + (bounds.Width - allowed) / 2f, bounds.Bottom + Scale(4),
                allowed, Scale(18));
            using (var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Near,
                FormatFlags = StringFormatFlags.NoWrap,
                Trimming = StringTrimming.EllipsisCharacter
            })
            {
                FluentGraphics.DrawText(g, text, font, color, layout, format);
            }
        }

        /// <summary>How far from the focused tile the strip reaches; further tiles are not drawn.</summary>
        private const int MaxVisibleRank = 5;

        /// <summary>Tile under a point, or -1 when the point is on empty strip.</summary>
        private int HitTest(Point location)
        {
            int width = Scale(_itemSize.Width);
            int height = Scale(_itemSize.Height);
            int centre = (int)Math.Round(_offset);

            // Tiles nest into their neighbours, so a point can lie in several at once and the answer
            // has to follow the order the strip is painted: nearest on top. Walking the items by
            // index instead answers with the tile furthest back, and even with one beyond the range
            // the control ever draws.
            for (int rank = 0; rank <= MaxVisibleRank; rank++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (rank == 0 && side < 0)
                    {
                        continue;
                    }

                    int index = centre + rank * side;
                    if (index >= 0 && index < _items.Count && TileHits(index, location, width, height))
                    {
                        return index;
                    }
                }
            }

            return -1;
        }

        private bool TileHits(int index, Point location, int width, int height)
        {
            float distance = index - _offset;
            float away = Math.Abs(distance);
            float scale = (float)Math.Pow(_neighbourScale / 100f, away);

            // The step shrinks with the tile, exactly as the painted strip lays it out; a
            // fixed step here would hit-test against a strip the control never draws.
            int step = Math.Max(1, (int)Math.Round(width * (_overlap / 100f) * scale));
            int tileWidth = Math.Max(1, (int)Math.Round(width * scale));
            int tileHeight = Math.Max(1, (int)Math.Round(height * scale));
            int centreX = Width / 2 + (int)Math.Round(step * distance);
            var bounds = new Rectangle(centreX - tileWidth / 2, (ClientHeight() - tileHeight) / 2, tileWidth, tileHeight);
            return bounds.Contains(location);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || _items.Count == 0)
            {
                return;
            }

            _dragStartX = e.X;
            _dragStartOffset = _offset;
            _dragging = false;

            // A strip is meant to be flung past the panel edge, so the drag has to keep receiving
            // messages and, above all, its own release.
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!IsPressed)
            {
                return;
            }

            int width = Scale(_itemSize.Width);
            int step = Math.Max(1, (int)Math.Round(width * (_overlap / 100f)));
            int moved = e.X - _dragStartX;
            if (!_dragging && Math.Abs(moved) > Scale(6))
            {
                _dragging = true;
                _animTimer.Stop();
            }

            if (!_dragging)
            {
                return;
            }

            float target = _dragStartOffset - (float)moved / step;
            _offset = Math.Max(0f, Math.Min(Math.Max(0, _items.Count - 1), target));
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (EndStripDrag())
            {
                return;
            }

            int hit = HitTest(e.Location);
            if (hit >= 0)
            {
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
        }

        protected override void OnCaptureLost()
        {
            EndStripDrag();
        }

        /// <summary>Settles a strip drag onto the nearest tile; false when nothing was dragged.</summary>
        private bool EndStripDrag()
        {
            if (!_dragging)
            {
                return false;
            }

            _dragging = false;
            Capture = false;
            int snapped = (int)Math.Round(_offset);
            snapped = Math.Max(0, Math.Min(_items.Count - 1, snapped));
            if (snapped == _selectedIndex)
            {
                AnimateTo(snapped);
            }
            else
            {
                SelectedIndex = snapped;
            }

            return true;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Step(e.Delta < 0 ? 1 : -1);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left)
            {
                SelectPrevious();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Right)
            {
                SelectNext();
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

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Left || keyData == Keys.Right || keyData == Keys.Home || keyData == Keys.End
                || base.IsInputKey(keyData);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Cursor = Cursors.Default;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animTimer.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

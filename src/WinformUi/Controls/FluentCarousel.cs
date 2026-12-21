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
    /// <summary>How a <see cref="FluentCarousel"/> moves from one slide to the next.</summary>
    public enum FluentCarouselTransition
    {
        /// <summary>The next slide pushes the current one out along the strip.</summary>
        Slide,

        /// <summary>The slides cross-fade in place.</summary>
        Fade,

        /// <summary>The change is immediate.</summary>
        None
    }

    /// <summary>How a slide image fills its frame.</summary>
    public enum FluentCarouselImageFit
    {
        /// <summary>Fills the frame and crops what overflows, keeping the proportion.</summary>
        Zoom,

        /// <summary>Fits inside the frame, keeping the proportion and letterboxing the rest.</summary>
        Fit,

        /// <summary>Stretches to the frame.</summary>
        Stretch,

        /// <summary>Drawn at its own size in the middle of the frame.</summary>
        Center
    }

    /// <summary>
    /// One slide of a <see cref="FluentCarousel"/>: an image with an optional caption drawn over it.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class FluentCarouselItem
    {
        private Image _image;
        private string _title = string.Empty;
        private string _description = string.Empty;
        private object _tag;

        internal Control Owner;

        public FluentCarouselItem()
        {
        }

        public FluentCarouselItem(Image image, string title)
        {
            _image = image;
            _title = title ?? string.Empty;
        }

        public FluentCarouselItem(Image image, string title, string description)
        {
            _image = image;
            _title = title ?? string.Empty;
            _description = description ?? string.Empty;
        }

        /// <summary>Picture of the slide; null leaves the frame empty.</summary>
        [DefaultValue(null)]
        [RefreshProperties(RefreshProperties.Repaint)]
        [Localizable(false)]
        [Category("Data")]
        [Description("Picture of the slide; null leaves the frame empty.")]
        public Image Image
        {
            get { return _image; }
            set { _image = value; Refresh(); }
        }

        /// <summary>Head line drawn over the image.</summary>
        [DefaultValue("")]
        [Category("Data")]
        [Localizable(true)]
        [Description("Head line drawn over the image.")]
        public string Title
        {
            get { return _title; }
            set { _title = value ?? string.Empty; Refresh(); }
        }

        /// <summary>Second, quieter line under the title.</summary>
        [DefaultValue("")]
        [Category("Data")]
        [Localizable(true)]
        [Description("Second, quieter line under the title.")]
        public string Description
        {
            get { return _description; }
            set { _description = value ?? string.Empty; Refresh(); }
        }

        /// <summary>Application data carried with the slide.</summary>
        [DefaultValue(null)]
        [Category("Data")]
        [Description("Application data carried with the slide.")]
        public object Tag
        {
            get { return _tag; }
            set { _tag = value; }
        }

        public override string ToString()
        {
            return _title;
        }

        /// <summary>The carousel draws its slides straight from these objects, so an edit has to reach it.</summary>
        private void Refresh()
        {
            Control host = Owner;
            if (host != null && !host.IsDisposed)
            {
                host.Invalidate();
            }
        }
    }

    /// <summary>Slides of a <see cref="FluentCarousel"/>.</summary>
    public sealed class FluentCarouselItemCollection : Collection<FluentCarouselItem>
    {
        private readonly Control _owner;

        internal FluentCarouselItemCollection(Control owner)
        {
            _owner = owner;
        }

        /// <summary>Adds a slide from an image and its caption.</summary>
        public int Add(Image image, string title)
        {
            var item = new FluentCarouselItem(image, title);
            Add(item);
            return Count - 1;
        }

        protected override void InsertItem(int index, FluentCarouselItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            base.InsertItem(index, item);
            item.Owner = _owner;
            _owner.Invalidate();
            Notify();
        }

        protected override void SetItem(int index, FluentCarouselItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            FluentCarouselItem previous = this[index];
            base.SetItem(index, item);
            if (previous != null)
            {
                previous.Owner = null;
            }

            item.Owner = _owner;
            _owner.Invalidate();
            Notify();
        }

        protected override void RemoveItem(int index)
        {
            FluentCarouselItem previous = this[index];
            base.RemoveItem(index);
            if (previous != null)
            {
                previous.Owner = null;
            }

            _owner.Invalidate();
            Notify();
        }

        protected override void ClearItems()
        {
            foreach (FluentCarouselItem item in this)
            {
                item.Owner = null;
            }

            base.ClearItems();
            _owner.Invalidate();
            Notify();
        }

        /// <summary>Lets the carousel drop a selection that the change made invalid.</summary>
        private void Notify()
        {
            FluentCarousel carousel = _owner as FluentCarousel;
            if (carousel != null)
            {
                carousel.ItemsChanged();
            }
        }
    }

    /// <summary>
    /// Slide show: one picture at a time with dots to jump between them and arrows to step. Captions are drawn over the image, so a banner
    /// strip needs no child controls at all.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SelectedIndexChanged")]
    [DefaultProperty("SelectedIndex")]
    public class FluentCarousel : FluentControlBase
    {
        /// <summary>Reports as a list whose rows an assistive reader can walk.</summary>
        protected override AccessibleRole DefaultAccessibleRole => AccessibleRole.List;

        private const int TickInterval = 15;
        private const int ArrowSize = 32;
        private const int DotSize = 7;
        private const int DotGap = 6;
        private const int CaptionBand = 62;

        private readonly FluentCarouselItemCollection _items;
        private readonly Timer _autoTimer = new Timer();
        private readonly Timer _animTimer = new Timer();

        private int _selectedIndex = -1;
        private int _previousIndex = -1;
        private int _direction = 1;
        private double _progress = 1d;
        private DateTime _started;
        private bool _animating;
        private bool _hoverArrowPrevious;
        private bool _hoverArrowNext;
        private int _hoverDot = -1;
        private int _interval = 4000;
        private int _transitionDuration = 350;
        private bool _autoScroll = true;
        private bool _pauseOnHover = true;
        private bool _showIndicators = true;
        private bool _showArrows = true;
        private bool _showCaptions = true;
        private FluentCarouselTransition _transition = FluentCarouselTransition.Slide;
        private FluentCarouselImageFit _imageFit = FluentCarouselImageFit.Zoom;

        /// <summary>Raised when the visible slide changes.</summary>
        public event EventHandler SelectedIndexChanged;

        /// <summary>Raised when the body of a slide is clicked; the arguments carry the click point in client coordinates.</summary>
        public event EventHandler<MouseEventArgs> ItemClicked;

        public FluentCarousel()
        {
            _items = new FluentCarouselItemCollection(this);
            Size = new Size(560, 260);
            Cursor = Cursors.Default;
            _autoTimer.Interval = _interval;
            _autoTimer.Tick += OnAutoTick;
            _animTimer.Interval = TickInterval;
            _animTimer.Tick += OnAnimTick;
            UpdateAutoTimer();
        }

        /// <summary>The slides, in order.</summary>
        [Category("Data")]
        [Description("The slides, in order.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public FluentCarouselItemCollection Items
        {
            get { return _items; }
        }

        /// <summary>Slide being shown; -1 while the carousel is empty. A value past the last slide
        /// clamps to it, and setting the index jumps without animation.</summary>
        [Category("Behavior")]
        [DefaultValue(-1)]
        [Description("Slide being shown; -1 while the carousel is empty.")]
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

                _direction = target > _selectedIndex ? 1 : -1;
                _previousIndex = _selectedIndex;
                _selectedIndex = target;
                _animating = false;
                _progress = 1d;
                _animTimer.Stop();
                Invalidate();
                RaiseSelected();
            }
        }

        /// <summary>Milliseconds a slide stays up before the next one starts.</summary>
        [Category("Behavior")]
        [DefaultValue(4000)]
        [Description("Milliseconds a slide stays up before the next one starts.")]
        public int Interval
        {
            get { return _interval; }
            set
            {
                _interval = Math.Max(200, value);
                UpdateAutoTimer();
            }
        }

        /// <summary>Milliseconds the slide change takes; 0 makes it instant.</summary>
        [Category("Behavior")]
        [DefaultValue(350)]
        [Description("Milliseconds the slide change takes; 0 makes it instant.")]
        public int TransitionDuration
        {
            get { return _transitionDuration; }
            set { _transitionDuration = Math.Max(0, value); }
        }

        [DefaultValue(FluentCarouselTransition.Slide)]
        [Category("Appearance")]
        [Description("How a slide change is animated.")]
        public FluentCarouselTransition Transition
        {
            get { return _transition; }
            set
            {
                _transition = value;
                Invalidate();
            }
        }

        [DefaultValue(FluentCarouselImageFit.Zoom)]
        [Category("Appearance")]
        [Description("How a slide image fills its frame.")]
        public FluentCarouselImageFit ImageFit
        {
            get { return _imageFit; }
            set
            {
                _imageFit = value;
                Invalidate();
            }
        }

        /// <summary>Whether the slides advance on their own.</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Whether the slides advance on their own.")]
        public bool AutoScroll
        {
            get { return _autoScroll; }
            set
            {
                _autoScroll = value;
                UpdateAutoTimer();
            }
        }

        /// <summary>Whether the timer waits while the pointer is over the slides.</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Whether the timer waits while the pointer is over the slides.")]
        public bool PauseOnHover
        {
            get { return _pauseOnHover; }
            set
            {
                _pauseOnHover = value;
                UpdateAutoTimer();
            }
        }

        [DefaultValue(true)]
        [Category("Appearance")]
        [Description("Whether the dot row marking the slides is drawn.")]
        public bool ShowIndicators
        {
            get { return _showIndicators; }
            set
            {
                _showIndicators = value;
                Invalidate();
            }
        }

        [DefaultValue(true)]
        [Category("Appearance")]
        [Description("Whether the previous and next arrows are drawn.")]
        public bool ShowArrows
        {
            get { return _showArrows; }
            set
            {
                _showArrows = value;
                Invalidate();
            }
        }

        /// <summary>Whether the title and description of a slide are drawn over its image.</summary>
        [DefaultValue(true)]
        [Category("Appearance")]
        [Description("Whether the title and description of a slide are drawn over its image.")]
        public bool ShowCaptions
        {
            get { return _showCaptions; }
            set
            {
                _showCaptions = value;
                Invalidate();
            }
        }

        /// <summary>Number of slides.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int ItemCount
        {
            get { return _items.Count; }
        }

        /// <summary>Whether the carousel is between two slides.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsAnimating
        {
            get { return _animating; }
        }

        /// <summary>Shows the next slide, wrapping around.</summary>
        public void Next()
        {
            Advance(1);
        }

        /// <summary>Shows the previous slide, wrapping around.</summary>
        public void Previous()
        {
            Advance(-1);
        }

        /// <summary>Called by the collection: keeps the selection inside the new range.</summary>
        private int ClampIndex(int value)
                {
                    if (_items.Count == 0 || value < 0)
                    {
                        return -1;
                    }
        
                    return Math.Min(value, _items.Count - 1);
                }

        internal void ItemsChanged()
        {
            if (_selectedIndex >= _items.Count)
            {
                _selectedIndex = _items.Count - 1;
                _previousIndex = -1;
                _animating = false;
                _progress = 1d;
                _animTimer.Stop();
                RaiseSelected();
            }
            else if (_selectedIndex < 0 && _items.Count > 0)
            {
                _selectedIndex = 0;
                RaiseSelected();
            }

            UpdateAutoTimer();
            Invalidate();
        }

        private void Advance(int step)
        {
            int count = _items.Count;
            if (count == 0)
            {
                return;
            }

            int target = _selectedIndex < 0
                ? step > 0 ? 0 : count - 1
                : ((_selectedIndex + step) % count + count) % count;
            if (target == _selectedIndex)
            {
                return;
            }

            _direction = step;
            Show(target);
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            double elapsed = (DateTime.UtcNow - _started).TotalMilliseconds;
            double t = _transitionDuration <= 0 ? 1d : elapsed / _transitionDuration;
            if (t >= 1d)
            {
                t = 1d;
                _animTimer.Stop();
                _animating = false;

                // The auto timer was parked for the duration of the changeover, so it is the
                // animation's end that restarts it; otherwise the show stops after one slide.
                UpdateAutoTimer();
            }

            // Cubic ease-out: the slide leaves briskly and settles.
            _progress = 1d - Math.Pow(1d - t, 3d);
            Invalidate();
        }

        private void OnAutoTick(object sender, EventArgs e)
        {
            Next();
        }

        private void UpdateAutoTimer()
        {
            _autoTimer.Stop();
            if (_autoScroll && _items.Count > 1 && Enabled && Visible && IsHandleCreated
                && !(_pauseOnHover && (IsHovered || _animating)))
            {
                _autoTimer.Interval = _interval;
                _autoTimer.Start();
            }
        }

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            UpdateAutoTimer();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverArrowPrevious = false;
            _hoverArrowNext = false;
            _hoverDot = -1;
            UpdateAutoTimer();
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool previous = _hoverArrowPrevious;
            bool next = _hoverArrowNext;
            int dot = _hoverDot;
            Rectangle left = ArrowBounds(true);
            Rectangle right = ArrowBounds(false);
            _hoverArrowPrevious = ShowArrows && left.Contains(e.Location);
            _hoverArrowNext = ShowArrows && right.Contains(e.Location);
            _hoverDot = ShowIndicators ? DotAt(e.Location) : -1;
            Cursor = _hoverArrowPrevious || _hoverArrowNext || _hoverDot >= 0 ? Cursors.Hand : Cursors.Default;
            if (previous != _hoverArrowPrevious || next != _hoverArrowNext || dot != _hoverDot)
            {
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

            // Where the arrows would sit is the caller's slide when the arrows are switched off, so
            // an unguarded hit test turns a click on the picture into a page turn.
            if (_showArrows && ArrowBounds(true).Contains(e.Location))
            {
                Previous();
                return;
            }

            if (_showArrows && ArrowBounds(false).Contains(e.Location))
            {
                Next();
                return;
            }

            int dot = ShowIndicators ? DotAt(e.Location) : -1;
            if (dot >= 0)
            {
                if (dot != _selectedIndex)
                {
                    _direction = dot > _selectedIndex ? 1 : -1;
                    SelectIndex(dot);
                }

                return;
            }

            EventHandler<MouseEventArgs> handler = ItemClicked;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left)
            {
                Previous();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Right)
            {
                Next();
                e.Handled = true;
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            UpdateAutoTimer();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // AutoScroll set in the designer runs before this control has a handle, and a Timer
            // cannot be armed without one; without this pass the show sits still until some other
            // property changes.
            UpdateAutoTimer();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateAutoTimer();
        }

        private void SelectIndex(int index)
        {
            int count = _items.Count;
            if (index < 0 || index >= count || index == _selectedIndex)
            {
                return;
            }

            Show(index);
        }

        /// <summary>Makes a slide current, animating the change unless the transition is off.</summary>
        private void Show(int index)
        {
            _previousIndex = _selectedIndex;
            _selectedIndex = index;
            if (_transition == FluentCarouselTransition.None || _transitionDuration == 0)
            {
                _animating = false;
                _progress = 1d;
                _animTimer.Stop();
                Invalidate();
                RaiseSelected();
                return;
            }

            _animating = true;
            _progress = 0d;
            _started = DateTime.UtcNow;
            _animTimer.Start();
            Invalidate();
            RaiseSelected();
        }

        private void RaiseSelected()
        {
            EventHandler handler = SelectedIndexChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }

            UpdateAutoTimer();
        }

        private Rectangle ArrowBounds(bool previous)
        {
            int size = Scale(ArrowSize);
            int margin = Scale(10);
            int y = (Height - size) / 2;
            return previous
                ? new Rectangle(margin, y, size, size)
                : new Rectangle(Width - margin - size, y, size, size);
        }

        /// <summary>The dot under a point, or -1 when the point is on the strip itself.</summary>
        private int DotAt(Point location)
        {
            List<Rectangle> dots = DotBounds();
            for (int i = 0; i < dots.Count; i++)
            {
                Rectangle hit = dots[i];
                int grow = Scale(4);
                hit.Inflate(grow, grow);
                if (hit.Contains(location))
                {
                    return i;
                }
            }

            return -1;
        }

        private List<Rectangle> DotBounds()
        {
            var rects = new List<Rectangle>();
            int count = _items.Count;
            if (!_showIndicators || count == 0)
            {
                return rects;
            }

            int size = Scale(DotSize);
            int gap = Scale(DotGap);
            int width = count * size + (count - 1) * gap;
            int x = (Width - width) / 2;
            int y = Height - size - Scale(12);
            for (int i = 0; i < count; i++)
            {
                rects.Add(new Rectangle(x + i * (size + gap), y, size, size));
            }

            return rects;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            Rectangle frame = new Rectangle(0, 0, Width, Height);
            if (frame.Width <= 1 || frame.Height <= 1)
            {
                return;
            }

            PaintSlide(g, frame, _selectedIndex, _animating ? _progress : 1d, true);
            if (_animating && _previousIndex >= 0 && _previousIndex < _items.Count)
            {
                PaintSlide(g, frame, _previousIndex, _progress, false);
            }

            PaintCaptions(g, frame);
            PaintIndicators(g);
            PaintArrows(g);

            if (ShowFocusCues && Focused)
            {
                FluentGraphics.DrawFocusVisual(g, new RectangleF(1, 1, Width - 2, Height - 2),
                    FluentGraphics.ControlCornerRadius, Palette);
            }
        }

        private void PaintSlide(Graphics g, Rectangle frame, int index, double progress, bool incoming)
        {
            if (index < 0 || index >= _items.Count)
            {
                return;
            }

            FluentCarouselItem item = _items[index];
            bool fade = _transition == FluentCarouselTransition.Fade;
            double alpha = fade ? (incoming ? progress : 1d - progress) : 1d;
            int shift = _transition == FluentCarouselTransition.Slide
                ? (int)Math.Round(-frame.Width * _direction * (incoming ? progress - 1d : progress))
                : 0;
            var bounds = new Rectangle(frame.Left + shift, frame.Top, frame.Width, frame.Height);
            if (bounds.Right <= 0 || bounds.Left >= Width)
            {
                return;
            }

            if (item.Image == null)
            {
                using (var brush = new SolidBrush(Palette.ControlAltFillSecondary))
                {
                    g.FillRectangle(brush, bounds);
                }

                return;
            }

            GraphicsState state = g.Save();
            try
            {
                g.SetClip(new Rectangle(0, 0, Width, Height), System.Drawing.Drawing2D.CombineMode.Replace);
                DrawFitted(g, item.Image, bounds, (float)alpha);
            }
            finally
            {
                g.Restore(state);
            }
        }

        private void DrawFitted(Graphics g, Image image, Rectangle bounds, float alpha)
        {
            Rectangle target = FitBounds(image, bounds);
            if (alpha >= 0.999f)
            {
                g.DrawImage(image, target);
                return;
            }

            using (var attributes = new ImageAttributes())
            {
                var matrix = new ColorMatrix { Matrix33 = Math.Max(0f, Math.Min(1f, alpha)) };
                attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                g.DrawImage(image, target, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
            }
        }

        /// <summary>Where an image lands inside a frame under the current fit rule.</summary>
        private Rectangle FitBounds(Image image, Rectangle frame)
        {
            if (_imageFit == FluentCarouselImageFit.Stretch)
            {
                return frame;
            }

            if (_imageFit == FluentCarouselImageFit.Center)
            {
                return new Rectangle(frame.Left + (frame.Width - image.Width) / 2,
                    frame.Top + (frame.Height - image.Height) / 2, image.Width, image.Height);
            }

            double scaleX = (double)frame.Width / Math.Max(1, image.Width);
            double scaleY = (double)frame.Height / Math.Max(1, image.Height);
            double scale = _imageFit == FluentCarouselImageFit.Zoom
                ? Math.Max(scaleX, scaleY)
                : Math.Min(scaleX, scaleY);
            int width = Math.Max(1, (int)Math.Round(image.Width * scale));
            int height = Math.Max(1, (int)Math.Round(image.Height * scale));
            return new Rectangle(frame.Left + (frame.Width - width) / 2,
                frame.Top + (frame.Height - height) / 2, width, height);
        }

        private void PaintCaptions(Graphics g, Rectangle frame)
        {
            if (!_showCaptions || _selectedIndex < 0 || _selectedIndex >= _items.Count)
            {
                return;
            }

            FluentCarouselItem item = _items[_selectedIndex];
            if (item.Title.Length == 0 && item.Description.Length == 0)
            {
                return;
            }

            int band = Scale(CaptionBand);
            int fade = _animating ? (int)Math.Round(255 * _progress) : 255;
            var area = new Rectangle(frame.Left, frame.Bottom - band, frame.Width, band);
            using (var gradient = new LinearGradientBrush(area,
                Color.FromArgb(0, 0, 0, 0),
                Color.FromArgb((int)(fade * 0.82f), 0, 0, 0), 90f))
            {
                g.FillRectangle(gradient, area);
            }

            int left = Scale(16);
            int textWidth = Math.Max(10, frame.Width - left * 2);
            int top = area.Top + Scale(10);
            Color strong = Color.FromArgb(fade, 255, 255, 255);
            Color soft = Color.FromArgb((int)(fade * 0.85f), 255, 255, 255);
            using (var format = new StringFormat { FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Near })
            {
                if (item.Title.Length > 0)
                {
                    FluentGraphics.DrawText(g, item.Title, FluentTypography.Subtitle, strong,
                        new RectangleF(left, top, textWidth, Scale(24)), format);
                }

                if (item.Description.Length > 0)
                {
                    FluentGraphics.DrawText(g, item.Description, FluentTypography.Body, soft,
                        new RectangleF(left, top + Scale(26), textWidth, Scale(18)), format);
                }
            }
        }

        private void PaintIndicators(Graphics g)
        {
            List<Rectangle> dots = DotBounds();
            for (int i = 0; i < dots.Count; i++)
            {
                bool selected = i == _selectedIndex;
                Color fill = selected
                    ? Palette.TextOnAccentPrimary
                    : i == _hoverDot ? Palette.ControlOnImageFillSecondary : Palette.ControlOnImageFillDefault;
                using (var brush = new SolidBrush(fill))
                {
                    g.FillEllipse(brush, dots[i]);
                }
            }
        }

        private void PaintArrows(Graphics g)
        {
            if (!_showArrows)
            {
                return;
            }

            PaintArrow(g, ArrowBounds(true), SymbolRegular.ChevronLeft24, _hoverArrowPrevious);
            PaintArrow(g, ArrowBounds(false), SymbolRegular.ChevronRight24, _hoverArrowNext);
        }

        private void PaintArrow(Graphics g, Rectangle bounds, SymbolRegular icon, bool hovered)
        {
            Color fill = hovered ? Palette.ControlOnImageFillTertiary : Palette.ControlOnImageFillDefault;
            using (var brush = new SolidBrush(fill))
            {
                FluentGraphics.FillRoundedRect(g, brush, bounds, ScaleF(FluentGraphics.ControlCornerRadius));
            }

            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)icon), FluentTypography.IconRegular(11f),
                Enabled ? Palette.TextFillPrimary : Palette.TextFillDisabled, bounds);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _autoTimer.Dispose();
                _animTimer.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Edge a <see cref="FluentDrawer"/> slides out from.</summary>
    public enum FluentDrawerPlacement
    {
        /// <summary>Slides in from the left edge.</summary>
        Left,

        /// <summary>Slides in from the right edge.</summary>
        Right,

        /// <summary>Slides in from the top edge.</summary>
        Top,

        /// <summary>Slides in from the bottom edge.</summary>
        Bottom
    }

    /// <summary>
    /// Sliding side panel: lays over its container from one edge, optionally dimming the
    /// content behind it with a click-away scrim.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("Opened")]
    public class FluentDrawer : Panel
    {
        /// <summary>Reports as a layout region rather than an unlabelled client area.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.Pane);
        }

        private const int TickInterval = 15;

        private readonly Timer _timer = new Timer();
        private ThemeSubscription _themeSubscription;
        private FluentDrawerScrim _scrim;
        private Control _subscribedParent;
        private DateTime _started;
        private float _along;
        private bool _isOpen;
        private bool _opening;
        private bool _animating;
        private FluentDrawerPlacement _placement = FluentDrawerPlacement.Left;
        private int _panelWidth = 280;
        private int _duration = 240;
        private bool _showScrim = true;
        private double _scrimOpacity = 0.55;
        private bool _closeOnScrimClick = true;
        private bool _closeOnEscape = true;

        /// <summary>Raised before the panel starts sliding in; cancel to keep it closed.</summary>
        [Category("Behavior")]
        [Description("Raised before the panel starts sliding in; cancel to keep it closed.")]
        public event CancelEventHandler Opening;

        /// <summary>Raised before the panel starts sliding out; cancel to keep it open.</summary>
        [Category("Behavior")]
        [Description("Raised before the panel starts sliding out; cancel to keep it open.")]
        public event CancelEventHandler Closing;

        [Category("Behavior")]
        [Description("Raised once the panel is fully open.")]
        public event EventHandler Opened;

        [Category("Behavior")]
        [Description("Raised once the panel is fully closed.")]
        public event EventHandler Closed;

        public FluentDrawer()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(280, 320);
            Visible = false;
            TabStop = false;
            _timer.Interval = TickInterval;
            _timer.Tick += OnTick;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_themeSubscription == null)
            {
                _themeSubscription = new ThemeSubscription(this, () => Invalidate());
            }

            ApplyBounds(_isOpen ? 1f : 0f);
        }

        /// <summary>Which edge the panel slides out from.</summary>
        [DefaultValue(FluentDrawerPlacement.Left)]
        [Category("Fluent")]
        [Description("Which edge the panel slides out from.")]
        public FluentDrawerPlacement Placement
        {
            get { return _placement; }
            set
            {
                _placement = value;
                ApplyBounds(_isOpen ? 1f : 0f);
            }
        }

        /// <summary>Thickness of the panel measured from its edge, in device pixels.</summary>
        [DefaultValue(280)]
        [Category("Fluent")]
        [Description("Thickness of the panel measured from its edge, in device pixels.")]
        public int PanelWidth
        {
            get { return _panelWidth; }
            set
            {
                _panelWidth = Math.Max(24, value);
                ApplyBounds(_isOpen ? 1f : 0f);
            }
        }

        /// <summary>Slide length in milliseconds; 0 snaps open and closed.</summary>
        [DefaultValue(240)]
        [Category("Fluent")]
        [Description("Slide length in milliseconds; 0 snaps open and closed.")]
        public int Duration
        {
            get { return _duration; }
            set { _duration = Math.Max(0, value); }
        }

        /// <summary>Dims the content behind the panel and closes on a click there.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Dims the content behind the panel and closes on a click there.")]
        public bool ShowScrim
        {
            get { return _showScrim; }
            set
            {
                _showScrim = value;
                if (!_showScrim && _scrim != null)
                {
                    RemoveScrim();
                }
            }
        }

        /// <summary>How strongly the scrim darkens the content behind, 0 to 1.</summary>
        [DefaultValue(0.55d)]
        [Category("Fluent")]
        [Description("How strongly the scrim darkens the content behind, 0 to 1.")]
        public double ScrimOpacity
        {
            get { return _scrimOpacity; }
            set
            {
                _scrimOpacity = Math.Max(0d, Math.Min(1d, value));
                if (_scrim != null)
                {
                    _scrim.SetAlpha(ScrimAlpha(1f));
                }
            }
        }

        /// <summary>A click on the scrim closes the panel.</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("A click on the scrim closes the panel.")]
        public bool CloseOnScrimClick
        {
            get { return _closeOnScrimClick; }
            set { _closeOnScrimClick = value; }
        }

        /// <summary>Escape closes the panel while it holds the focus chain.</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Escape closes the panel while it holds the focus chain.")]
        public bool CloseOnEscape
        {
            get { return _closeOnEscape; }
            set { _closeOnEscape = value; }
        }

        /// <summary>Whether the panel is fully open.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsOpen
        {
            get { return _isOpen; }
        }

        /// <summary>Whether a slide is currently running.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsAnimating
        {
            get { return _animating; }
        }

        /// <summary>Slides the panel in over its container.</summary>
        public void Open()
        {
            if (Parent == null || (_opening && (_isOpen || _animating)))
            {
                return;
            }

            var cancel = new CancelEventArgs();
            CancelEventHandler handler = Opening;
            if (handler != null)
            {
                handler(this, cancel);
            }

            if (cancel.Cancel)
            {
                return;
            }

            bool resuming = _animating;
            _opening = true;
            Visible = true;
            if (resuming)
            {
                // A slide already running owns the scrim snapshot; taking another would dim twice.
                if (_scrim == null)
                {
                    CreateScrim();
                }
                else
                {
                    _scrim.SetAlpha(ScrimAlpha(_along));
                }
            }
            else
            {
                CreateScrim();
                ApplyBounds(0f);
            }

            Parent.Controls.SetChildIndex(this, 0);
            if (_scrim != null)
            {
                Parent.Controls.SetChildIndex(_scrim, 1);
            }

            Start(resuming ? _along : 0f);
        }

        /// <summary>Slides the panel back out of view.</summary>
        public void Close()
        {
            if (!_isOpen && (!_animating || !_opening))
            {
                return;
            }

            if (_isOpen)
            {
                var cancel = new CancelEventArgs();
                CancelEventHandler handler = Closing;
                if (handler != null)
                {
                    handler(this, cancel);
                }

                if (cancel.Cancel)
                {
                    return;
                }
            }

            _opening = false;
            Start(_along);
        }

        /// <summary>Opens when closed, closes when open.</summary>
        public void Toggle()
        {
            if (_isOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        private void Start(float from)
        {
            if (_duration == 0)
            {
                _animating = false;
                _timer.Stop();
                ApplyBounds(_opening ? 1f : 0f);
                if (_scrim != null)
                {
                    _scrim.SetAlpha(ScrimAlpha(_opening ? 1f : 0f));
                }

                Finish();
                return;
            }

            _animating = true;
            _started = DateTime.UtcNow.AddMilliseconds(-Spent(from));
            _timer.Start();
        }

        /// <summary>Milliseconds of the eased slide already spent when the panel sits at <paramref name="from"/>.</summary>
        private double Spent(float from)
        {
            double progress = _opening ? from : 1d - from;
            progress = Math.Max(0d, Math.Min(1d, progress));
            return _duration * (1d - Math.Pow(1d - progress, 1d / 3d));
        }

        private void OnTick(object sender, EventArgs e)
        {
            double elapsed = (DateTime.UtcNow - _started).TotalMilliseconds;
            double t = _duration <= 0 ? 1d : elapsed / _duration;
            if (t > 1d)
            {
                t = 1d;
            }

            // Cubic ease-out: the panel leaves quickly and settles.
            float progress = (float)(1d - Math.Pow(1d - t, 3d));
            float along = _opening ? progress : 1f - progress;
            ApplyBounds(along);
            if (_scrim != null)
            {
                _scrim.SetAlpha(ScrimAlpha(along));
            }

            if (t < 1d)
            {
                return;
            }

            _timer.Stop();
            _animating = false;
            Finish();
        }

        private void Finish()
        {
            _isOpen = _opening;
            if (!_isOpen)
            {
                Visible = false;
                RemoveScrim();
            }

            if (_isOpen)
            {
                EventHandler handler = Opened;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
            else
            {
                EventHandler handler = Closed;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
        }

        private int ScrimAlpha(float along)
        {
            return (int)Math.Round(_scrimOpacity * 255d * along);
        }

        private void ApplyBounds(float along)
        {
            _along = along;
            if (Parent == null)
            {
                return;
            }

            Size area = Parent.ClientSize;
            int thickness = Math.Max(24, _panelWidth);
            int x;
            int y;
            int width;
            int height;
            switch (_placement)
            {
                case FluentDrawerPlacement.Right:
                    width = thickness;
                    height = area.Height;
                    x = area.Width - (int)Math.Round(thickness * along);
                    y = 0;
                    break;
                case FluentDrawerPlacement.Top:
                    width = area.Width;
                    height = thickness;
                    x = 0;
                    y = -(int)Math.Round(thickness * (1f - along));
                    break;
                case FluentDrawerPlacement.Bottom:
                    width = area.Width;
                    height = thickness;
                    x = 0;
                    y = area.Height - (int)Math.Round(thickness * along);
                    break;
                default:
                    width = thickness;
                    height = area.Height;
                    x = -(int)Math.Round(thickness * (1f - along));
                    y = 0;
                    break;
            }

            Bounds = new Rectangle(x, y, width, height);
            if (_scrim != null)
            {
                _scrim.Bounds = new Rectangle(0, 0, area.Width, area.Height);
            }
        }

        private void CreateScrim()
        {
            if (!_showScrim || Parent == null)
            {
                return;
            }

            RemoveScrim();
            _scrim = new FluentDrawerScrim();
            _scrim.Click += OnScrimClicked;
            Parent.Controls.Add(_scrim);
            _scrim.CaptureFrom(Parent);
            _scrim.SetAlpha(0);
        }

        private void RemoveScrim()
        {
            if (_scrim == null)
            {
                return;
            }

            FluentDrawerScrim dying = _scrim;
            _scrim = null;
            dying.Click -= OnScrimClicked;
            if (dying.Parent != null)
            {
                dying.Parent.Controls.Remove(dying);
            }

            dying.Dispose();
        }

        private void OnScrimClicked(object sender, EventArgs e)
        {
            if (_closeOnScrimClick && _isOpen)
            {
                Close();
            }
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            if (_subscribedParent != null)
            {
                _subscribedParent.SizeChanged -= OnParentSizeChanged;
            }

            _subscribedParent = Parent;
            if (_subscribedParent != null)
            {
                _subscribedParent.SizeChanged += OnParentSizeChanged;
            }

            ApplyBounds(_isOpen ? 1f : 0f);
        }

        private void OnParentSizeChanged(object sender, EventArgs e)
        {
            // A resize in the middle of a slide keeps the panel where the animation left it;
            // jumping to an end position for one frame reads as a flicker.
            float along = _animating ? _along : (_isOpen ? 1f : 0f);
            ApplyBounds(along);
            if (_scrim != null)
            {
                _scrim.CaptureFrom(Parent);
                _scrim.SetAlpha(ScrimAlpha(along));
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_closeOnEscape && _isOpen && keyData == Keys.Escape)
            {
                Close();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            Color surface = ControlHelper.BlendOverParent(this, Palette.LayerFillDefault);
            using (var brush = new SolidBrush(surface))
            {
                g.FillRectangle(brush, 0, 0, Width, Height);
            }

            PaintInnerEdge(g);
        }

        /// <summary>Draws the stroke and shadow facing the content the panel covers.</summary>
        private void PaintInnerEdge(Graphics g)
        {
            Color stroke = ControlHelper.BlendOverParent(this, Palette.SurfaceStrokeFlyout);
            using (var pen = new Pen(stroke, 1f))
            {
                switch (_placement)
                {
                    case FluentDrawerPlacement.Right:
                        g.DrawLine(pen, 0, 0, 0, Height);
                        break;
                    case FluentDrawerPlacement.Top:
                        g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
                        break;
                    case FluentDrawerPlacement.Bottom:
                        g.DrawLine(pen, 0, 0, Width, 0);
                        break;
                    default:
                        g.DrawLine(pen, Width - 1, 0, Width - 1, Height);
                        break;
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Tick -= OnTick;
                _timer.Dispose();
                if (_subscribedParent != null)
                {
                    _subscribedParent.SizeChanged -= OnParentSizeChanged;
                }

                RemoveScrim();
                _themeSubscription?.Dispose();
                _themeSubscription = null;
            }

            base.Dispose(disposing);
        }

        private FluentPalette Palette
        {
            get { return ApplicationThemeManager.Palette; }
        }
    }

    /// <summary>
    /// Dim layer behind a drawer. GDI has no per-window alpha, so the scrim paints a snapshot of
    /// the container with a black wash on top: the content reads as darkened, not hidden.
    /// </summary>
    internal sealed class FluentDrawerScrim : Control
    {
        private Image _snapshot;
        private int _alpha;

        public FluentDrawerScrim()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false;
        }

        public void CaptureFrom(Control target)
        {
            Rectangle area = target.ClientRectangle;
            if (area.Width < 1 || area.Height < 1)
            {
                return;
            }

            var bmp = new Bitmap(area.Width, area.Height);
            try
            {
                target.DrawToBitmap(bmp, area);
            }
            catch (Exception)
            {
                bmp.Dispose();
                return;
            }

            Image previous = _snapshot;
            _snapshot = bmp;
            if (previous != null)
            {
                previous.Dispose();
            }
        }

        public void SetAlpha(int alpha)
        {
            _alpha = Math.Max(0, Math.Min(255, alpha));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (_snapshot != null)
            {
                g.DrawImage(_snapshot, new Rectangle(0, 0, Width, Height),
                    new Rectangle(0, 0, _snapshot.Width, _snapshot.Height), GraphicsUnit.Pixel);
            }
            else
            {
                Color back = ControlHelper.GetEffectiveBackground(this);
                using (var brush = new SolidBrush(back))
                {
                    g.FillRectangle(brush, 0, 0, Width, Height);
                }
            }

            if (_alpha > 0)
            {
                using (var brush = new SolidBrush(Color.FromArgb(_alpha, 0, 0, 0)))
                {
                    g.FillRectangle(brush, 0, 0, Width, Height);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _snapshot != null)
            {
                _snapshot.Dispose();
                _snapshot = null;
            }

            base.Dispose(disposing);
        }
    }
}

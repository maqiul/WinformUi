using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Animation a <see cref="FluentTransitioningContentControl"/> plays when its page changes.</summary>
    public enum FluentContentTransition
    {
        /// <summary>Swap without animation.</summary>
        None,

        /// <summary>The outgoing page dissolves directly into the incoming one.</summary>
        Fade,

        /// <summary>Pages travel left: the old one exits to the left, the new one enters from the right.</summary>
        SlideLeft,

        /// <summary>Pages travel right: the old one exits to the right, the new one enters from the left.</summary>
        SlideRight,

        /// <summary>Pages travel up: the old one exits at the top, the new one enters from the bottom.</summary>
        SlideUp,

        /// <summary>Pages travel down: the old one exits at the bottom, the new one enters from the top.</summary>
        SlideDown
    }

    /// <summary>
    /// Single-page content host that animates the changeover between pages, either by sliding the
    /// two live controls or by fading through the surface.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Content")]
    public class FluentTransitioningContentControl : Panel
    {
        /// <summary>The shell only swaps content, so it is announced as a pane above that content.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.Pane);
        }

        private const int TickInterval = 15;

        private readonly Timer _timer = new Timer();
        private ThemeSubscription _themeSubscription;
        private FluentTransitionOverlay _overlay;
        private Control _current;
        private Control _outgoing;
        private DateTime _started;
        private int _duration = 260;
        private FluentContentTransition _transition = FluentContentTransition.Fade;
        private bool _transitioning;

        [Category("Behavior")]
        [Description("Raised when a page changeover starts.")]
        public event EventHandler TransitionStarted;

        [Category("Behavior")]
        [Description("Raised when a page changeover has played out.")]
        public event EventHandler TransitionCompleted;

        public FluentTransitioningContentControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(420, 300);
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
        }

        /// <summary>Animation played when the page changes.</summary>
        [DefaultValue(FluentContentTransition.Fade)]
        [Category("Fluent")]
        [Description("Animation played when the page changes.")]
        public FluentContentTransition Transition
        {
            get { return _transition; }
            set { _transition = value; }
        }

        /// <summary>Changeover length in milliseconds; 0 swaps instantly.</summary>
        [DefaultValue(260)]
        [Category("Fluent")]
        [Description("Changeover length in milliseconds; 0 swaps instantly.")]
        public int Duration
        {
            get { return _duration; }
            set { _duration = Math.Max(0, value); }
        }

        /// <summary>Active page. Assigning it plays the configured transition.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Control Content
        {
            get { return _current; }
            set { Show(value); }
        }

        /// <summary>Whether a changeover is running.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsTransitioning
        {
            get { return _transitioning; }
        }

        /// <summary>Swaps to the given page, animating unless the transition is disabled.</summary>
        public void Show(Control page)
        {
            if (ReferenceEquals(page, _current))
            {
                return;
            }

            if (_transitioning)
            {
                CompleteNow();
            }

            if (page == null)
            {
                Detach(_current);
                _current = null;
                Invalidate();
                return;
            }

            if (!IsHandleCreated || _duration == 0 || _transition == FluentContentTransition.None)
            {
                Detach(_current);
                _current = page;
                Attach(page);
                Raise(TransitionCompleted);
                return;
            }

            _outgoing = _current;
            _current = page;
            bool animated = _transition == FluentContentTransition.Fade ? StartFade(page) : StartSlide(page);
            if (!animated)
            {
                Detach(_outgoing);
                _outgoing = null;
                Attach(page);
                Raise(TransitionCompleted);
                return;
            }

            _started = DateTime.UtcNow;
            _transitioning = true;
            _timer.Start();
            Raise(TransitionStarted);
        }

        /// <summary>Returns false when a snapshot failed and the swap has to be plain.</summary>
        private bool StartFade(Control page)
        {
            Image before = Snapshot(_outgoing);
            Attach(page);
            ForcePaint(page);
            Image after = Snapshot(page);
            if (before == null || after == null)
            {
                DisposeImage(before);
                DisposeImage(after);
                return false;
            }

            _overlay = new FluentTransitionOverlay(before, after) { Dock = DockStyle.Fill };
            Controls.Add(_overlay);
            Controls.SetChildIndex(_overlay, 0);
            if (_outgoing != null)
            {
                _outgoing.Visible = false;
            }

            return true;
        }

        private bool StartSlide(Control page)
        {
            if (_outgoing != null)
            {
                _outgoing.Dock = DockStyle.None;
                _outgoing.Bounds = new Rectangle(Point.Empty, ClientSize);
            }

            Attach(page);
            page.Dock = DockStyle.None;
            Size area = ClientSize;
            int x = (int)Math.Round(area.Width * Offset(_transition, true));
            int y = (int)Math.Round(area.Height * Offset(_transition, false));
            page.Bounds = new Rectangle(x, y, area.Width, area.Height);
            return true;
        }

        private void OnTick(object sender, EventArgs e)
        {
            double elapsed = (DateTime.UtcNow - _started).TotalMilliseconds;
            double t = _duration <= 0 ? 1d : elapsed / _duration;
            if (t > 1d)
            {
                t = 1d;
            }

            // Cubic ease-out, the same curve the rest of the suite animates with.
            float progress = (float)(1d - Math.Pow(1d - t, 3d));
            if (_transition == FluentContentTransition.Fade)
            {
                StepFade(progress);
            }
            else
            {
                StepSlide(progress);
            }

            if (t < 1d)
            {
                return;
            }

            _timer.Stop();
            CompleteNow();
        }

        private void StepFade(float progress)
        {
            if (_overlay != null)
            {
                _overlay.SetProgress(progress);
            }
        }

        private void StepSlide(float progress)
        {
            Size area = ClientSize;
            int spanX = (int)Math.Round(area.Width * Offset(_transition, true));
            int spanY = (int)Math.Round(area.Height * Offset(_transition, false));
            int x = (int)Math.Round(spanX * (1f - progress));
            int y = (int)Math.Round(spanY * (1f - progress));
            if (_current != null)
            {
                _current.Bounds = new Rectangle(x, y, area.Width, area.Height);
            }

            if (_outgoing != null)
            {
                // The outgoing page starts where the incoming one is heading and travels the same
                // span the other way; negating the incoming offset would park it off-screen at the
                // start and slide it in underneath the new page.
                _outgoing.Bounds = new Rectangle(x - spanX, y - spanY, area.Width, area.Height);
            }
        }

        /// <summary>Where the incoming page starts, as a multiple of the surface size.</summary>
        private static float Offset(FluentContentTransition transition, bool horizontal)
        {
            if (horizontal)
            {
                if (transition == FluentContentTransition.SlideLeft)
                {
                    return 1f;
                }

                return transition == FluentContentTransition.SlideRight ? -1f : 0f;
            }

            if (transition == FluentContentTransition.SlideUp)
            {
                return 1f;
            }

            return transition == FluentContentTransition.SlideDown ? -1f : 0f;
        }

        private void CompleteNow()
        {
            _timer.Stop();
            if (_overlay != null)
            {
                FluentTransitionOverlay dying = _overlay;
                _overlay = null;
                Controls.Remove(dying);
                dying.Dispose();
            }

            Detach(_outgoing);
            _outgoing = null;
            if (_current != null)
            {
                _current.Visible = true;
                _current.Dock = DockStyle.Fill;
                _current.BringToFront();
            }

            if (_transitioning)
            {
                _transitioning = false;
                Raise(TransitionCompleted);
            }
        }

        private void Attach(Control page)
        {
            if (page == null)
            {
                return;
            }

            if (!ReferenceEquals(page.Parent, this))
            {
                if (page.Parent != null)
                {
                    page.Parent.Controls.Remove(page);
                }

                Controls.Add(page);
            }

            page.Dock = DockStyle.Fill;
            page.Visible = true;
            page.BringToFront();
            Invalidate();
        }

        private void Detach(Control page)
        {
            if (page == null)
            {
                return;
            }

            page.Visible = false;
            if (ReferenceEquals(page.Parent, this))
            {
                Controls.Remove(page);
            }
        }

        /// <summary>The snapshot has to be taken from a painted surface, so force the paint now.</summary>
        private static void ForcePaint(Control page)
        {
            if (!page.IsHandleCreated)
            {
                page.CreateControl();
            }

            page.Update();
        }

        private Image Snapshot(Control page)
        {
            if (page == null || page.IsDisposed || page.Width < 1 || page.Height < 1)
            {
                return null;
            }

            var bmp = new Bitmap(page.Width, page.Height);
            try
            {
                page.DrawToBitmap(bmp, new Rectangle(Point.Empty, bmp.Size));
            }
            catch (Exception)
            {
                bmp.Dispose();
                return null;
            }

            return bmp;
        }

        private static void DisposeImage(Image image)
        {
            if (image != null)
            {
                image.Dispose();
            }
        }

        private void Raise(EventHandler handler)
        {
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            Color surface = ControlHelper.BlendOverParent(this, Palette.ControlFillDefault);
            using (var brush = new SolidBrush(surface))
            {
                g.FillRectangle(brush, 0, 0, Width, Height);
            }

            FluentGraphics.DrawElevationBorder(g, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f),
                FluentGraphics.ControlCornerRadius, Palette);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_transitioning)
            {
                CompleteNow();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Tick -= OnTick;
                _timer.Dispose();
                if (_overlay != null)
                {
                    _overlay.Dispose();
                    _overlay = null;
                }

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
    /// Paint layer used by the fade. Child windows cannot composite with each other, so the overlay
    /// draws both page snapshots itself and dissolves the outgoing one into the incoming one with an
    /// alpha-scaled color matrix.
    /// </summary>
    internal sealed class FluentTransitionOverlay : Control
    {
        private readonly Image _opening;
        private readonly Image _incoming;
        private double _progress;

        public FluentTransitionOverlay(Image opening, Image incoming)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false;
            _opening = opening;
            _incoming = incoming;
        }

        /// <summary>Dissolve position: 0 shows the outgoing page, 1 the incoming page.</summary>
        public double Progress
        {
            get { return _progress; }
        }

        public void SetProgress(double progress)
        {
            _progress = Math.Max(0d, Math.Min(1d, progress));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            var area = new Rectangle(0, 0, Width, Height);

            if (_progress > 0.001d && _incoming != null)
            {
                g.DrawImage(_incoming, area, new Rectangle(0, 0, _incoming.Width, _incoming.Height), GraphicsUnit.Pixel);
            }

            if (_progress < 0.999d && _opening != null)
            {
                float alpha = (float)(1d - _progress);
                var matrix = new ColorMatrix { Matrix33 = alpha };
                using (var attributes = new ImageAttributes())
                {
                    attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                    g.DrawImage(_opening, area, 0, 0, _opening.Width, _opening.Height, GraphicsUnit.Pixel, attributes);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeImage(_opening);
                DisposeImage(_incoming);
            }

            base.Dispose(disposing);
        }

        private static void DisposeImage(Image image)
        {
            if (image != null)
            {
                image.Dispose();
            }
        }
    }
}

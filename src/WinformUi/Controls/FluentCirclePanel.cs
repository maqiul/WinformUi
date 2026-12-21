using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Layout panel that sets its children around the circumference of a circle. Useful for dial pads, tool rings and avatars around a hub:
    /// every child keeps its own size and the panel only decides where on the ring it sits.
    /// </summary>
    [ToolboxItem(true)]
    public class FluentCirclePanel : Panel
    {
        /// <summary>A layout host is a pane, so its children are reached without the shell being read as content.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.Pane);
        }

        private ThemeSubscription _themeSubscription;
        private readonly ChildSizes _sizes = new ChildSizes();
        private int _radius;
        private float _startAngle = -90f;
        private float _angleStep;
        private Size _itemSize = Size.Empty;

        public FluentCirclePanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            Size = new Size(260, 260);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_themeSubscription == null)
            {
                _themeSubscription = new ThemeSubscription(this, () => Invalidate());
            }

            PerformLayout();
            Invalidate();
        }

        /// <summary>Ring radius in device pixels; 0 fits the ring into the panel.</summary>
        [DefaultValue(0)]
        [Category("Layout")]
        [Description("Ring radius in device pixels; 0 fits the ring into the panel.")]
        public int Radius
        {
            get { return _radius; }
            set
            {
                _radius = Math.Max(0, value);
                PerformLayout();
            }
        }

        /// <summary>Angle of the first child in degrees, measured clockwise from the right edge.</summary>
        [DefaultValue(-90f)]
        [Category("Layout")]
        [Description("Angle of the first child in degrees, measured clockwise from the right edge.")]
        public float StartAngle
        {
            get { return _startAngle; }
            set
            {
                _startAngle = value;
                PerformLayout();
            }
        }

        /// <summary>Angle between neighbours in degrees; 0 spreads the children evenly over the ring.</summary>
        [DefaultValue(0f)]
        [Category("Layout")]
        [Description("Angle between neighbours in degrees; 0 spreads the children evenly over the ring.")]
        public float AngleStep
        {
            get { return _angleStep; }
            set
            {
                _angleStep = Math.Max(0f, value);
                PerformLayout();
            }
        }

        /// <summary>Size forced on every child; empty lets each child keep its own preferred size.</summary>
        [DefaultValue(typeof(Size), "")]
        [Category("Layout")]
        [Description("Size forced on every child; empty lets each child keep its own preferred size.")]
        public Size ItemSize
        {
            get { return _itemSize; }
            set
            {
                _itemSize = new Size(Math.Max(0, value.Width), Math.Max(0, value.Height));
                PerformLayout();
            }
        }

        /// <summary>Centre of the ring in client coordinates.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Point Center
        {
            get
            {
                return new Point(Padding.Left + Math.Max(0, ClientSize.Width - Padding.Horizontal) / 2,
                    Padding.Top + Math.Max(0, ClientSize.Height - Padding.Vertical) / 2);
            }
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            // Recorded before the child joins the collection: adding it can already run a layout pass,
            // and that pass stretches the child, which would then be remembered as its designed size.
            _sizes.Track(e.Control);
            base.OnControlAdded(e);
            PerformLayout();
        }

        protected override void OnControlRemoved(ControlEventArgs e)
        {
            _sizes.Untrack(e.Control);
            base.OnControlRemoved(e);
            PerformLayout();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int count = Controls.Count;
            if (count == 0)
            {
                return;
            }

            _sizes.Prune();
            _sizes.Adopt(this);
            Size area = ClientSize;
            int widest = 1;
            int tallest = 1;
            Size[] sizes = new Size[count];
            for (int i = 0; i < count; i++)
            {
                sizes[i] = Measure(Controls[i]);
                widest = Math.Max(widest, sizes[i].Width);
                tallest = Math.Max(tallest, sizes[i].Height);
            }

            Point center = Center;
            int radius = _radius;
            if (radius <= 0)
            {
                radius = Math.Max(1, Math.Min(area.Width, area.Height) / 2 - Math.Max(widest, tallest) / 2);
            }

            float step = _angleStep > 0f
                ? _angleStep
                : count > 1 ? 360f / count : 0f;
            bool forced = _itemSize.Width > 0 && _itemSize.Height > 0;
            _sizes.Begin();
            try
            {
                for (int i = 0; i < count; i++)
                {
                    double angle = (_startAngle + step * i) * Math.PI / 180d;
                    int x = center.X + (int)Math.Round(radius * Math.Cos(angle)) - sizes[i].Width / 2;
                    int y = center.Y + (int)Math.Round(radius * Math.Sin(angle)) - sizes[i].Height / 2;
                    Control child = Controls[i];
                    if (forced || !child.AutoSize)
                    {
                        child.Bounds = new Rectangle(x, y, sizes[i].Width, sizes[i].Height);
                    }
                    else
                    {
                        // An auto-sizing child is centred on its ring position at the size it chose.
                        child.Location = new Point(x, y);
                    }
                }
            }
            finally
            {
                _sizes.End();
            }
        }

        /// <summary>Child size on the ring: the forced item size, else the size the child arrived with.</summary>
        private Size Measure(Control child)
        {
            if (_itemSize.Width > 0 && _itemSize.Height > 0)
            {
                return _itemSize;
            }

            return _sizes.Preferred(child);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _themeSubscription?.Dispose();
                _themeSubscription = null;
                _sizes.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

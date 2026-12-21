using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Interop;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>The silhouette a <see cref="FluentSkeleton"/> placeholder draws.</summary>
    public enum FluentSkeletonShape
    {
        /// <summary>An avatar disc beside a few text bars, for a list row or a paragraph.</summary>
        Lines,
        /// <summary>One rounded rectangle, for a card or a picture.</summary>
        Block,
        /// <summary>A plain disc, for an avatar or an icon slot.</summary>
        Circle
    }

    /// <summary>
    /// Skeleton placeholder: draws the grey outline of the area a control will occupy and sweeps a
    /// highlight across it, so the layout reads as "content is coming here" instead of a spinner.
    /// <para>
    /// The sweep is a timer over <see cref="ShimmerPhase"/> and runs only while the control is
    /// visible with <see cref="Animate"/> on, so a hidden or finished skeleton costs no repaints.
    /// The band is mapped to the whole control box, so several skeletons side by side show one wave
    /// crossing them rather than each flickering on its own.
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Shape")]
    [Description("Skeleton placeholder: grey silhouette with a sweeping highlight.")]
    public class FluentSkeleton : FluentControlBase
    {
        /// <summary>A placeholder says nothing until the real content arrives, so it stays a graphic.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.Graphic; }
        }

        /// <summary>Seconds one highlight sweep takes.</summary>
        public const double ShimmerSeconds = 1.6;

        /// <summary>Upper bound of <see cref="Lines"/>.</summary>
        public const int MaxLines = 64;

        /// <summary>Upper bound of the size properties, in DIP.</summary>
        public const double MaxLength = 512;

        private const double DefaultRowHeight = 14d;
        private const double DefaultRowGap = 10d;
        private const double DefaultCornerRadius = 4d;
        private const double DefaultAvatarSize = 40d;
        private const double PreferredLinesWidth = 240d;
        private const double PreferredBlockSize = 120d;
        private const byte MaxHighlightAlpha = 90;

        // A soft gradient sweep gains nothing at frame rate, so it ticks slower than the slide
        // animation; on a page of skeletons this keeps the repaint cost of the whole group modest.
        private const int ShimmerInterval = 20;

        private readonly Timer _shimmer = new Timer();
        private DateTime _started = DateTime.UtcNow;
        private bool _animating;
        private bool _animate = true;
        private FluentSkeletonShape _shape = FluentSkeletonShape.Lines;
        private int _lines = 3;
        private double _rowHeight = DefaultRowHeight;
        private double _rowGap = DefaultRowGap;
        private double _cornerRadius = DefaultCornerRadius;
        private bool _showAvatar = true;
        private double _avatarSize = DefaultAvatarSize;

        /// <summary>Creates a skeleton placeholder showing an avatar and three rows.</summary>
        public FluentSkeleton()
        {
            TabStop = false;
            Size = new Size((int)PreferredLinesWidth, 64);
            _shimmer.Interval = ShimmerInterval;
            _shimmer.Tick += OnShimmerTick;
            SyncShimmer();
        }

        /// <summary>The silhouette drawn, by default an avatar beside rows of text.</summary>
        [DefaultValue(FluentSkeletonShape.Lines)]
        [Category("Fluent")]
        [Description("Skeleton silhouette: lines, block or circle.")]
        public FluentSkeletonShape Shape
        {
            get { return _shape; }
            set
            {
                if (_shape == value)
                {
                    return;
                }

                _shape = value;
                Invalidate();
            }
        }

        /// <summary>Rows drawn by the <see cref="FluentSkeletonShape.Lines"/> silhouette, clamped into [1, <see cref="MaxLines"/>].</summary>
        [DefaultValue(3)]
        [Category("Fluent")]
        [Description("Number of rows for the lines silhouette.")]
        public int Lines
        {
            get { return _lines; }
            set
            {
                _lines = Math.Max(1, Math.Min(value, MaxLines));
                Invalidate();
            }
        }

        /// <summary>Thickness of one row, in DIP, clamped into [4, <see cref="MaxLength"/>].</summary>
        [DefaultValue(DefaultRowHeight)]
        [Category("Fluent")]
        [Description("Thickness of one row in DIP.")]
        public double RowHeight
        {
            get { return _rowHeight; }
            set
            {
                _rowHeight = SizeBetween(value, 4d, DefaultRowHeight);
                Invalidate();
            }
        }

        /// <summary>Gap between rows, in DIP, clamped into [0, <see cref="MaxLength"/>]. It is also the avatar-to-text gutter.</summary>
        [DefaultValue(DefaultRowGap)]
        [Category("Fluent")]
        [Description("Gap between rows in DIP.")]
        public double RowGap
        {
            get { return _rowGap; }
            set
            {
                _rowGap = SizeBetween(value, 0d, DefaultRowGap);
                Invalidate();
            }
        }

        /// <summary>Corner radius of the rows and the block, in DIP, clamped into [0, <see cref="MaxLength"/>].</summary>
        [DefaultValue(DefaultCornerRadius)]
        [Category("Fluent")]
        [Description("Corner radius of the rows and the block in DIP.")]
        public double CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                _cornerRadius = SizeBetween(value, 0d, DefaultCornerRadius);
                Invalidate();
            }
        }

        /// <summary>Whether the lines silhouette draws the avatar disc at the left.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Whether the lines silhouette draws an avatar disc.")]
        public bool ShowAvatar
        {
            get { return _showAvatar; }
            set
            {
                if (_showAvatar == value)
                {
                    return;
                }

                _showAvatar = value;
                Invalidate();
            }
        }

        /// <summary>Diameter of the avatar disc in DIP, clamped into [8, <see cref="MaxLength"/>].</summary>
        [DefaultValue(DefaultAvatarSize)]
        [Category("Fluent")]
        [Description("Diameter of the avatar disc in DIP.")]
        public double AvatarSize
        {
            get { return _avatarSize; }
            set
            {
                _avatarSize = SizeBetween(value, 8d, DefaultAvatarSize);
                Invalidate();
            }
        }

        /// <summary>Whether the highlight sweeps; off leaves a static silhouette.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Whether the highlight sweeps.")]
        public bool Animate
        {
            get { return _animate; }
            set
            {
                if (_animate == value)
                {
                    return;
                }

                _animate = value;
                SyncShimmer();
                Invalidate();
            }
        }

        /// <summary>
        /// Where the highlight sits, 0 just off the left edge to 1 just off the right. Read-only: the
        /// sweep owns it, and it is 0 while the timer is parked so a static skeleton paints no band.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double ShimmerPhase
        {
            get
            {
                if (!_animating)
                {
                    return 0d;
                }

                double elapsed = (DateTime.UtcNow - _started).TotalSeconds;
                double phase = elapsed / ShimmerSeconds;
                phase -= Math.Floor(phase);
                return phase;
            }
        }

        /// <summary>Width the silhouette wants; the height is left to the row stack.</summary>
        public override Size GetPreferredSize(Size proposedSize)
        {
            if (_shape == FluentSkeletonShape.Lines)
            {
                return new Size((int)Math.Round(PreferredLinesWidth * DpiScale), (int)Math.Round(LinesExtent() * DpiScale));
            }

            int block = (int)Math.Round(PreferredBlockSize * DpiScale);
            return new Size(block, block);
        }

        /// <summary>The height the row stack needs, at least the avatar disc.</summary>
        private double LinesExtent()
        {
            int rows = RowCount();
            double stack = rows * _rowHeight + (rows - 1) * _rowGap;
            return _showAvatar ? Math.Max(stack, _avatarSize) : stack;
        }

        private int RowCount()
        {
            return Math.Max(1, Math.Min(_lines, MaxLines));
        }

        /// <summary>NaN falls back to the property default, infinity and out-of-range values clamp to a bound.</summary>
        private static double SizeBetween(double value, double floor, double fallback)
        {
            if (double.IsNaN(value))
            {
                return fallback;
            }

            if (value < floor)
            {
                return floor;
            }

            return value > MaxLength ? MaxLength : value;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            SyncShimmer();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            SyncShimmer();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            FluentPalette palette = Palette;
            float width = Width;
            float height = Height;
            if (width <= 0f || height <= 0f)
            {
                return;
            }

            // SubtleFill* is nearly transparent and SubtleFillDisabled is alpha-0 white, so a
            // skeleton on a light card would vanish; the ControlAlt ramp stays visible over both themes.
            Color fill = Enabled ? palette.ControlAltFillQuarternary : palette.ControlAltFillTertiary;
            using (var silhouette = new SolidBrush(ControlHelper.BlendOverParent(this, fill)))
            {
                DrawSilhouette(g, silhouette, width, height);
            }

            if (!_animating)
            {
                return;
            }

            using (var band = BuildBand(palette, width))
            {
                DrawSilhouette(g, band, width, height);
            }
        }

        /// <summary>Every shape drawn with the given brush: the silhouette and the highlight share one path.</summary>
        private void DrawSilhouette(Graphics g, Brush brush, float width, float height)
        {
            if (_shape == FluentSkeletonShape.Block)
            {
                FluentGraphics.FillRoundedRect(g, brush, new RectangleF(0f, 0f, width, height), ScaleF((float)_cornerRadius));
                return;
            }

            if (_shape == FluentSkeletonShape.Circle)
            {
                float diameter = Math.Min(width, height);
                g.FillEllipse(brush, (width - diameter) / 2f, (height - diameter) / 2f, diameter, diameter);
                return;
            }

            DrawLines(g, brush, width, height);
        }

        private void DrawLines(Graphics g, Brush brush, float width, float height)
        {
            int rows = RowCount();
            float rowHeight = ScaleF((float)_rowHeight);
            float rowGap = ScaleF((float)_rowGap);
            float left = 0f;
            if (_showAvatar)
            {
                float diameter = Math.Min(ScaleF((float)_avatarSize), height);
                g.FillEllipse(brush, 0f, (height - diameter) / 2f, diameter, diameter);
                left = diameter + (rowGap > 0f ? rowGap : ScaleF(4f));
            }

            float track = Math.Max(1f, width - left);
            float total = rows * rowHeight + (rows - 1) * rowGap;
            float top = Math.Max(0f, (height - total) / 2f);
            float radius = Math.Min(ScaleF((float)_cornerRadius), rowHeight / 2f);
            for (int i = 0; i < rows; i++)
            {
                // The last row runs short so the block reads as a paragraph that has not finished.
                float rowWidth = i == rows - 1 && rows > 1 ? track * 2f / 3f : track;
                FluentGraphics.FillRoundedRect(g, brush,
                    new RectangleF(left, top + i * (rowHeight + rowGap), Math.Max(1f, rowWidth), rowHeight), radius);
            }
        }

        /// <summary>
        /// The sweeping band, mapped across the whole control box so neighbouring skeletons show the
        /// same wave. The peak never exceeds <see cref="MaxHighlightAlpha"/> whatever the theme token says.
        /// </summary>
        private LinearGradientBrush BuildBand(FluentPalette palette, float width)
        {
            Color tint = palette.TextFillSecondary;
            Color clear = Color.FromArgb(0, tint.R, tint.G, tint.B);
            Color peak = Color.FromArgb((byte)Math.Min((int)tint.A, (int)MaxHighlightAlpha), tint.R, tint.G, tint.B);

            var box = new RectangleF(0f, 0f, Math.Max(1f, width), Math.Max(1f, Height));
            var brush = new LinearGradientBrush(OpaqueBox(box), clear, clear, 0f);
            brush.InterpolationColors = new ColorBlend
            {
                Colors = new[] { clear, clear, peak, clear, clear },
                Positions = new[] { 0f, (float)Offset(-0.35), (float)Offset(0d), (float)Offset(0.35), 1f }
            };

            return brush;
        }

        /// <summary>A stop position relative to the wave peak, clamped into the box.</summary>
        private double Offset(double fromCenter)
        {
            return Between(-0.5 + ShimmerPhase * 2 + fromCenter);
        }

        private static double Between(double value)
        {
            return value < 0d ? 0 : (value > 1d ? 1 : value);
        }

        /// <summary>A GDI+ gradient needs a non-degenerate box even on a one-pixel placeholder.</summary>
        private static Rectangle OpaqueBox(RectangleF value)
        {
            return new Rectangle((int)Math.Round(value.X), (int)Math.Round(value.Y),
                Math.Max(1, (int)Math.Round(value.Width)), Math.Max(1, (int)Math.Round(value.Height)));
        }

        private void OnShimmerTick(object sender, EventArgs e)
        {
            Invalidate();
        }

        /// <summary>The sweep runs only while the control is on screen with animation actually available.</summary>
        private void SyncShimmer()
        {
            bool wanted = _animate && Visible && IsHandleCreated && NativeMethods.ClientAreaAnimation;
            if (wanted == _animating)
            {
                return;
            }

            _animating = wanted;
            if (wanted)
            {
                _started = DateTime.UtcNow;
                _shimmer.Start();
            }
            else
            {
                _shimmer.Stop();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _shimmer.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

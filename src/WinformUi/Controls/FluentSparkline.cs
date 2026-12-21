using System;
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Reflection;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>How a <see cref="FluentSparkline"/> plots its numbers.</summary>
    public enum FluentSparklineKind
    {
        /// <summary>A single polyline: the least space, reads the direction.</summary>
        Line,

        /// <summary>The polyline filled down to the baseline: reads the magnitude.</summary>
        Area,

        /// <summary>One bar per point: reads a discrete comparison.</summary>
        Column
    }

    /// <summary>
    /// Sparkline: a run of numbers drawn as a line, an area or columns, small enough to sit inside a
    /// grid cell or the corner of a card, where it answers one question - where is this series heading.
    /// <para>
    /// Numbers come from <see cref="ItemsSource"/>: put plain numeric values in it, or objects together
    /// with a <see cref="ValuePath"/> that points at the numeric member. An entry that yields no finite
    /// number is skipped on its own, so one bad row never tears the line. The vertical axis follows the
    /// data unless <see cref="Minimum"/> and <see cref="Maximum"/> pin it, which is what makes several
    /// sparklines in one column comparable.
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("ItemsSource")]
    [Description("Sparkline: line, area or column, for the trend inside a cell or a card.")]
    public class FluentSparkline : FluentControlBase
    {
        /// <summary>Reports as a data graphic.</summary>
        protected override AccessibleRole DefaultAccessibleRole => AccessibleRole.Chart;

        /// <summary>Highest point count a single paint will read; later entries are ignored.</summary>
        public const int MaxPointCount = 4096;

        /// <summary>Upper bound of <see cref="StrokeThickness"/>, in DIP.</summary>
        public const float MaxStrokeThickness = 24f;

        /// <summary>Lower bound of <see cref="StrokeThickness"/>, in DIP.</summary>
        public const float MinStrokeThickness = 0.5f;

        /// <summary>Upper bound of <see cref="ColumnGap"/>, in DIP.</summary>
        public const float MaxColumnGap = 64f;

        /// <summary>Upper bound of <see cref="CornerRadius"/>, in DIP.</summary>
        public const float MaxCornerRadius = 16f;

        private const float DefaultStrokeThickness = 2f;
        private const float DefaultColumnGap = 2f;
        private const float DefaultCornerRadius = 1.5f;
        private const int PreferredWidth = 160;
        private const int PreferredHeight = 40;
        private const byte AreaFillAlpha = 46;
        private const float DotRadiusRatio = 1.6f;

        private FluentSparklineKind _kind = FluentSparklineKind.Line;
        private IEnumerable _itemsSource;
        private INotifyCollectionChanged _hookedSource;
        private string _valuePath = string.Empty;
        private double _minimum = double.NaN;
        private double _maximum = double.NaN;
        private Color _strokeColor = Color.Empty;
        private Color _fillColor = Color.Empty;
        private bool _autoTrendColor;
        private float _strokeThickness = DefaultStrokeThickness;
        private float _columnGap = DefaultColumnGap;
        private float _cornerRadius = DefaultCornerRadius;
        private bool _highlightLast = true;
        private double[] _cachedValues;

        /// <summary>Creates an empty sparkline; hand it an <see cref="ItemsSource"/> to plot.</summary>
        public FluentSparkline()
        {
            Size = new Size(PreferredWidth, PreferredHeight);
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
        }

        /// <summary>Which of the three plots is drawn; the line is the default.</summary>
        [DefaultValue(FluentSparklineKind.Line)]
        [Category("Fluent")]
        [Description("How the series is drawn: line, area or column.")]
        public FluentSparklineKind Kind
        {
            get { return _kind; }
            set
            {
                if (_kind == value)
                {
                    return;
                }

                _kind = value;
                Invalidate();
            }
        }

        /// <summary>
        /// The series. Plain numeric entries are read directly; anything else needs a
        /// <see cref="ValuePath"/>. Replacing the collection repaints, and an
        /// <see cref="INotifyCollectionChanged"/> source is followed while it stays assigned.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("The numbers to plot, or the objects a ValuePath reads them from.")]
        public IEnumerable ItemsSource
        {
            get { return _itemsSource; }
            set
            {
                if (ReferenceEquals(_itemsSource, value))
                {
                    return;
                }

                UnhookSource();
                _itemsSource = value;
                HookSource();
                _cachedValues = null;
                Invalidate();
            }
        }

        /// <summary>
        /// Dotted property path read off every entry (for example <c>Metrics.Load</c>). Left empty, the
        /// entry itself has to be the number.
        /// </summary>
        [DefaultValue("")]
        [Category("Data")]
        [Description("Dotted path to the numeric member of each entry; empty reads the entry itself.")]
        public string ValuePath
        {
            get { return _valuePath; }
            set
            {
                string text = value ?? string.Empty;
                if (_valuePath == text)
                {
                    return;
                }

                _valuePath = text;
                _cachedValues = null;
                Invalidate();
            }
        }

        /// <summary>Lower axis bound. Left as <see cref="double.NaN"/> (the default) the data sets it.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("Lower axis bound; NaN lets the data decide.")]
        public double Minimum
        {
            get { return _minimum; }
            set
            {
                double bound = IsFinite(value) ? value : double.NaN;
                if (bound.Equals(_minimum))
                {
                    return;
                }

                _minimum = bound;
                Invalidate();
            }
        }

        /// <summary>Upper axis bound. Left as <see cref="double.NaN"/> (the default) the data sets it.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("Upper axis bound; NaN lets the data decide.")]
        public double Maximum
        {
            get { return _maximum; }
            set
            {
                double bound = IsFinite(value) ? value : double.NaN;
                if (bound.Equals(_maximum))
                {
                    return;
                }

                _maximum = bound;
                Invalidate();
            }
        }

        /// <summary>
        /// Line color and column fill. <see cref="Color.Empty"/> (the default) takes the trend color,
        /// which is the accent unless <see cref="AutoTrendColor"/> is on.
        /// </summary>
        [DefaultValue(typeof(Color), "")]
        [Category("Fluent")]
        [Description("Line and column color; Empty takes the accent or the trend color.")]
        public Color StrokeColor
        {
            get { return _strokeColor; }
            set
            {
                if (_strokeColor == value)
                {
                    return;
                }

                _strokeColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Fill of the area plot. <see cref="Color.Empty"/> (the default) washes the line color down to
        /// 18 percent opacity.
        /// </summary>
        [DefaultValue(typeof(Color), "")]
        [Category("Fluent")]
        [Description("Area fill; Empty washes the line color out.")]
        public Color FillColor
        {
            get { return _fillColor; }
            set
            {
                if (_fillColor == value)
                {
                    return;
                }

                _fillColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Colors by the first-to-last delta instead of by the accent: rising goes green, falling red,
        /// flat keeps the accent. Handy for a status column.
        /// </summary>
        [DefaultValue(false)]
        [Category("Fluent")]
        [Description("Color the plot by whether the series rose or fell.")]
        public bool AutoTrendColor
        {
            get { return _autoTrendColor; }
            set
            {
                if (_autoTrendColor == value)
                {
                    return;
                }

                _autoTrendColor = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Line width in DIP, clamped into [<see cref="MinStrokeThickness"/>, <see cref="MaxStrokeThickness"/>];
        /// a NaN restores the 2 DIP default. The column plot ignores it except for the padding it costs.
        /// </summary>
        [DefaultValue(2f)]
        [Category("Fluent")]
        [Description("Line width in DIP.")]
        public float StrokeThickness
        {
            get { return _strokeThickness; }
            set
            {
                float width = float.IsNaN(value)
                    ? DefaultStrokeThickness
                    : Math.Min(Math.Max(value, MinStrokeThickness), MaxStrokeThickness);
                if (Math.Abs(width - _strokeThickness) < 0.001f)
                {
                    return;
                }

                _strokeThickness = width;
                Invalidate();
            }
        }

        /// <summary>Gap between columns in DIP, clamped into [0, <see cref="MaxColumnGap"/>].</summary>
        [DefaultValue(2f)]
        [Category("Fluent")]
        [Description("Gap between columns in DIP.")]
        public float ColumnGap
        {
            get { return _columnGap; }
            set
            {
                _columnGap = Between(value, 0f, MaxColumnGap, DefaultColumnGap);
                Invalidate();
            }
        }

        /// <summary>Rounded corner of a column, clamped into [0, <see cref="MaxCornerRadius"/>].</summary>
        [DefaultValue(1.5f)]
        [Category("Fluent")]
        [Description("Rounded corner radius of a column.")]
        public float CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                _cornerRadius = Between(value, 0f, MaxCornerRadius, DefaultCornerRadius);
                Invalidate();
            }
        }

        /// <summary>Draws an emphasized dot on the last point, which is where "now" is.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Mark the last point with a dot.")]
        public bool HighlightLast
        {
            get { return _highlightLast; }
            set
            {
                if (_highlightLast == value)
                {
                    return;
                }

                _highlightLast = value;
                Invalidate();
            }
        }

        /// <summary>Number of points the plot actually drew; entries without a finite value are not counted.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int PointCount
        {
            get { return CachedValues().Length; }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(PreferredWidth, PreferredHeight);
        }

        private void HookSource()
        {
            _hookedSource = _itemsSource as INotifyCollectionChanged;
            if (_hookedSource != null)
            {
                _hookedSource.CollectionChanged += OnSourceChanged;
            }
        }

        private void UnhookSource()
        {
            if (_hookedSource != null)
            {
                _hookedSource.CollectionChanged -= OnSourceChanged;
                _hookedSource = null;
            }
        }

        private void OnSourceChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            _cachedValues = null;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                UnhookSource();
            }

            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            if (Width <= 0 || Height <= 0)
            {
                return;
            }

            double[] values = CachedValues();
            if (values.Length == 0)
            {
                return;
            }

            double scale = DpiScale;
            double min;
            double max;
            ResolveBounds(values, out min, out max);

            FluentPalette palette = Palette;
            Color stroke = _strokeColor.IsEmpty ? TrendBrush(palette, values) : _strokeColor;
            float thickness = (float)(Math.Max(MinStrokeThickness, _strokeThickness) * scale);
            // The last-point dot is centred on the point itself, so the margin has to cover its whole
            // radius; half a thickness leaves the ring bitten off at the box edge.
            float inset = _highlightLast ? thickness * DotRadiusRatio : thickness / 2f;
            var plot = new RectangleF(inset, inset,
                Math.Max(1f, Width - inset * 2f), Math.Max(1f, Height - inset * 2f));

            if (_kind == FluentSparklineKind.Column)
            {
                PaintColumns(g, stroke, values, min, max, plot, scale);
                return;
            }

            var points = MapPoints(values, min, max, plot);
            if (_kind == FluentSparklineKind.Area)
            {
                Color wash = _fillColor.IsEmpty
                    ? ControlHelper.BlendOverParent(this, Color.FromArgb(AreaFillAlpha, stroke))
                    : ControlHelper.BlendOverParent(this, _fillColor);
                using (var brush = new SolidBrush(wash))
                using (var path = BuildArea(points, plot))
                {
                    g.FillPath(brush, path);
                }
            }

            using (var pen = new Pen(ControlHelper.BlendOverParent(this, stroke), thickness)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            })
            using (var path = BuildLine(points))
            {
                g.DrawPath(pen, path);
            }

            if (_highlightLast)
            {
                PointF last = points[points.Length - 1];
                float radius = thickness * DotRadiusRatio;
                using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, stroke)))
                {
                    g.FillEllipse(brush, last.X - radius, last.Y - radius, radius * 2f, radius * 2f);
                }
            }
        }

        /// <summary>
        /// Reads the source at most once per data change: the walk resolves the value path through
        /// reflection, which a repainting sparkline would otherwise pay for on every frame.
        /// </summary>
        private double[] CachedValues()
        {
            double[] values = _cachedValues;
            if (values == null)
            {
                values = ReadValues();
                _cachedValues = values;
            }

            return values;
        }

        /// <summary>Collapses the source into finite numbers; an entry that fails to read is skipped.</summary>
        private double[] ReadValues()
        {
            IEnumerable source = _itemsSource;
            if (source == null)
            {
                return new double[0];
            }

            bool byPath = !string.IsNullOrEmpty(_valuePath);
            var values = new System.Collections.Generic.List<double>();
            foreach (object item in source)
            {
                object raw = byPath ? ReadPath(item, _valuePath) : item;
                double value;
                if (!TryToDouble(raw, out value))
                {
                    continue;
                }

                values.Add(value);
                if (values.Count >= MaxPointCount)
                {
                    break;
                }
            }

            return values.ToArray();
        }

        private static bool TryToDouble(object raw, out double value)
        {
            value = 0d;
            if (raw == null)
            {
                return false;
            }

            if (raw is double)
            {
                value = (double)raw;
                return IsFinite(value);
            }

            if (raw is string)
            {
                return double.TryParse((string)raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                    && IsFinite(value);
            }

            try
            {
                value = Convert.ToDouble(raw, CultureInfo.InvariantCulture);
            }
            catch (InvalidCastException)
            {
                return false;
            }
            catch (FormatException)
            {
                return false;
            }
            catch (OverflowException)
            {
                return false;
            }

            return IsFinite(value);
        }

        /// <summary>Walks a dotted property path; a missing member or a thrown getter gives null.</summary>
        private static object ReadPath(object target, string path)
        {
            object current = target;
            string[] parts = path.Split('.');
            for (int i = 0; i < parts.Length && current != null; i++)
            {
                string name = parts[i].Trim();
                if (name.Length == 0)
                {
                    return null;
                }

                PropertyInfo property = current.GetType().GetProperty(name,
                    BindingFlags.Public | BindingFlags.Instance);
                if (property == null || !property.CanRead)
                {
                    return null;
                }

                try
                {
                    current = property.GetValue(current, null);
                }
                catch (TargetInvocationException)
                {
                    return null;
                }
            }

            return current;
        }

        /// <summary>Picks the axis bounds: explicit values win, the rest comes from the data.</summary>
        private void ResolveBounds(double[] values, out double min, out double max)
        {
            double low = values[0];
            double high = values[0];
            for (int i = 1; i < values.Length; i++)
            {
                if (values[i] < low)
                {
                    low = values[i];
                }

                if (values[i] > high)
                {
                    high = values[i];
                }
            }

            if (!double.IsNaN(_minimum))
            {
                low = _minimum;
            }

            if (!double.IsNaN(_maximum))
            {
                high = _maximum;
            }

            if (high <= low)
            {
                // A flat series, or bounds handed over the wrong way round, still has to be drawable:
                // open one grid of room around the middle line rather than divide by zero.
                double center = (high + low) / 2d;
                double room = center == 0d ? 1d : Math.Abs(center);
                min = center - room;
                max = center + room;
                return;
            }

            min = low;
            max = high;
        }

        private static PointF[] MapPoints(double[] values, double min, double max, RectangleF plot)
        {
            var points = new PointF[values.Length];
            double span = max - min;
            double step = values.Length > 1 ? plot.Width / (values.Length - 1) : 0;
            for (int i = 0; i < values.Length; i++)
            {
                float x = values.Length > 1
                    ? (float)(plot.Left + i * step)
                    : plot.Left + plot.Width / 2f;
                float y = (float)(plot.Bottom - (values[i] - min) / span * plot.Height);
                points[i] = new PointF(x, y);
            }

            return points;
        }

        private static GraphicsPath BuildLine(PointF[] points)
        {
            var path = new GraphicsPath();
            if (points.Length == 1)
            {
                path.AddLine(points[0], points[0]);
                return path;
            }

            path.AddLines(points);
            return path;
        }

        /// <summary>Closes the polyline down to the bottom of the plot; only columns care about the zero line.</summary>
        private static GraphicsPath BuildArea(PointF[] points, RectangleF plot)
        {
            var path = new GraphicsPath();
            if (points.Length == 1)
            {
                path.AddRectangle(new RectangleF(points[0].X, points[0].Y, 1f, Math.Max(1f, plot.Bottom - points[0].Y)));
                return path;
            }

            var outline = new PointF[points.Length + 2];
            outline[0] = new PointF(points[0].X, plot.Bottom);
            Array.Copy(points, 0, outline, 1, points.Length);
            outline[outline.Length - 1] = new PointF(points[points.Length - 1].X, plot.Bottom);
            path.AddPolygon(outline);
            return path;
        }

        private void PaintColumns(Graphics g, Color stroke, double[] values, double min, double max,
            RectangleF plot, double scale)
        {
            float gap = Math.Max(0f, _columnGap) * (float)scale;
            float bar = Math.Max(1f, (plot.Width - gap * (values.Length - 1)) / values.Length);
            double span = max - min;
            double top = (0d - min) / span;
            if (double.IsNaN(top) || double.IsInfinity(top))
            {
                top = 0d;
            }

            float baseline = (float)(plot.Bottom - Math.Min(1d, Math.Max(0d, top)) * plot.Height);
            float radius = Math.Min(_cornerRadius * (float)scale, bar / 2f);
            using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, stroke)))
            {
                for (int i = 0; i < values.Length; i++)
                {
                    float x = plot.Left + i * (bar + gap);
                    float y = (float)(plot.Bottom - (values[i] - min) / span * plot.Height);
                    var bounds = new RectangleF(x, Math.Min(y, baseline), bar,
                        Math.Max(1f, Math.Abs(baseline - y)));
                    FluentGraphics.FillRoundedRect(g, brush, bounds, radius);
                }
            }
        }

        private Color TrendBrush(FluentPalette palette, double[] values)
        {
            if (!_autoTrendColor)
            {
                return palette.SystemAccentColorPrimary;
            }

            double head = values[0];
            double tail = values[values.Length - 1];
            if (tail > head)
            {
                return palette.SystemFillSuccess;
            }

            return tail < head ? palette.SystemFillCritical : palette.SystemAccentColorPrimary;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static float Between(float value, float floor, float ceiling, float fallback)
        {
            if (float.IsNaN(value))
            {
                return fallback;
            }

            if (value < floor)
            {
                return floor;
            }

            return value > ceiling ? ceiling : value;
        }
    }
}

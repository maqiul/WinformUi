using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Drawing.Drawing2D;
using System.Globalization;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Scatter and bubble chart: numeric x and y axes, optional third value mapped to symbol radius
    /// through a square-root scale, per-series symbols and linear or moving-average trend overlays.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PointClicked")]
    [DefaultProperty("Series")]
    [Description("Scatter and bubble chart with optional fitted trend line and shared zoom window.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentChartControlDesigner))]
    public class FluentScatterChart : FluentChartZoomBase
    {
        private const float PlainPointRadius = 4f;
        private readonly FluentChartSeriesCollection _series = new FluentChartSeriesCollection();
        private string _sizeValuePath = string.Empty;
        private double _minBubbleRadius = 3d;
        private double _maxBubbleRadius = 24d;
        private FluentChartSymbolKind _symbolKind = FluentChartSymbolKind.Circle;
        private byte _pointOpacity = 200;
        private bool _showTrendLine;
        private FluentChartTrendLineMode _trendLineMode = FluentChartTrendLineMode.Linear;

        /// <summary>Creates an empty scatter chart.</summary>
        public FluentScatterChart()
        {
            _series.Changed += OnSeriesChanged;
        }

        /// <summary>The series to plot; the top-level ItemsSource shorthand is used only while this is empty.</summary>
        [Category("Data")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Description("The series to plot; the top-level ItemsSource shorthand is used only while this is empty.")]
        [Editor(typeof(WinformUi.Design.FluentChartSeriesCollectionEditor), typeof(UITypeEditor))]
        public FluentChartSeriesCollection Series
        {
            get { return _series; }
        }

        /// <summary>Dotted path to the numeric bubble size of each entry; empty draws plain points.</summary>
        [Category("Data")]
        [DefaultValue("")]
        [Description("Dotted path to the numeric bubble size of each entry; empty draws plain points.")]
        public string SizeValuePath
        {
            get { return _sizeValuePath; }
            set
            {
                string wanted = value ?? string.Empty;
                if (_sizeValuePath == wanted)
                {
                    return;
                }

                _sizeValuePath = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Radius in DIP of the smallest bubble, 1..64.</summary>
        [Category("Fluent")]
        [DefaultValue(3d)]
        [Description("Radius in DIP of the smallest bubble, 1..64.")]
        public double MinBubbleRadius
        {
            get { return _minBubbleRadius; }
            set
            {
                double wanted = ChartMath.Coerce(value, 3d, 1d, 64d);
                if (Math.Abs(_minBubbleRadius - wanted) < 1e-12)
                {
                    return;
                }

                _minBubbleRadius = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Radius in DIP of the largest bubble, 1..128.</summary>
        [Category("Fluent")]
        [DefaultValue(24d)]
        [Description("Radius in DIP of the largest bubble, 1..128.")]
        public double MaxBubbleRadius
        {
            get { return _maxBubbleRadius; }
            set
            {
                double wanted = ChartMath.Coerce(value, 24d, 1d, 128d);
                if (Math.Abs(_maxBubbleRadius - wanted) < 1e-12)
                {
                    return;
                }

                _maxBubbleRadius = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Symbol points are drawn with; a series may override it.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartSymbolKind.Circle)]
        [Description("Symbol points are drawn with; a series may override it.")]
        public FluentChartSymbolKind SymbolKind
        {
            get { return _symbolKind; }
            set
            {
                if (_symbolKind == value)
                {
                    return;
                }

                _symbolKind = value;
                InvalidateChart();
            }
        }

        /// <summary>Alpha of every point, 0..255; dense clouds let the surface show through.</summary>
        [Category("Fluent")]
        [DefaultValue((byte)200)]
        [Description("Alpha of every point, 0..255; dense clouds let the surface show through.")]
        public byte PointOpacity
        {
            get { return _pointOpacity; }
            set
            {
                if (_pointOpacity == value)
                {
                    return;
                }

                _pointOpacity = value;
                InvalidateChart();
            }
        }

        /// <summary>Draws a trend overlay over every visible series.</summary>
        [Category("Fluent")]
        [DefaultValue(false)]
        [Description("Draws a trend overlay over every visible series.")]
        public bool ShowTrendLine
        {
            get { return _showTrendLine; }
            set
            {
                if (_showTrendLine == value)
                {
                    return;
                }

                _showTrendLine = value;
                InvalidateChart();
            }
        }

        /// <summary>How the trend overlay is fitted: least squares line or moving average.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartTrendLineMode.Linear)]
        [Description("How the trend overlay is fitted: least squares line or moving average.")]
        public FluentChartTrendLineMode TrendLineMode
        {
            get { return _trendLineMode; }
            set
            {
                if (_trendLineMode == value)
                {
                    return;
                }

                _trendLineMode = value;
                InvalidateChart();
            }
        }

        private void OnSeriesChanged(object sender, EventArgs e)
        {
            InvalidateChart();
        }

        internal override int LegendItemCountDefault
        {
            get
            {
                if (_series.Count > 0)
                {
                    return Math.Min(_series.Count, FluentChartLimits.MaxSeries);
                }

                return HasTopLevelData ? 1 : 0;
            }
        }

        private List<FluentChartSeries> DefinedSeries()
        {
            var list = new List<FluentChartSeries>();
            if (_series.Count > 0)
            {
                for (int i = 0; i < _series.Count && i < FluentChartLimits.MaxSeries; i++)
                {
                    list.Add(_series[i]);
                }
            }
            else if (HasTopLevelData)
            {
                list.Add(new FluentChartSeries
                {
                    ItemsSource = ItemsSource,
                    ValuePath = ValuePath,
                    LabelPath = LabelPath,
                    XValuePath = XValuePath
                });
            }

            return list;
        }

        private string SeriesName(FluentChartSeries src, int index)
        {
            if (src != null && !string.IsNullOrEmpty(src.Name))
            {
                return src.Name;
            }

            return Localized("系列 ", "Series ") + (index + 1).ToString(CultureInfo.CurrentCulture);
        }

        // ---------------------------------------------------------------- layout

        private sealed class ScatterData
        {
            public FluentChartSeries Source;
            public int Index;
            public string Name;
            public Color Color;
            public bool Visible;
            public FluentChartSymbolKind Symbol;
            public double[] X;
            public double[] Y;
            public double[] Size;
            public float[] Radius;
            public string[] Labels;
            public int Count;
        }

        private sealed class ScatterLayout : ChartLayout
        {
            public ChartFrame Frame;
            public int SlotStart;
            public int SlotEnd;
            public int FullCount;
            public double XMin;
            public double XMax;
            public double XStep;
            public double YStep;
            public bool Bubble;
            public List<ScatterData> Series = new List<ScatterData>();
        }

        private static bool IsPointValid(ScatterData sd, int k)
        {
            return k >= 0 && k < sd.Count
                && ChartMath.IsFinite(sd.X[k]) && ChartMath.IsFinite(sd.Y[k]) && ChartMath.IsFinite(sd.Size[k]);
        }

        private ScatterData ReadSeries(FluentChartSeries src, int index)
        {
            string valuePath = src != null ? (src.ValuePath ?? string.Empty) : string.Empty;
            string xPath = src != null ? (src.XValuePath ?? string.Empty) : string.Empty;
            string labelPath = src != null ? (src.LabelPath ?? string.Empty) : string.Empty;
            var xs = new List<double>();
            var ys = new List<double>();
            var sizes = new List<double>();
            var labels = new List<string>();
            if (src != null && src.ItemsSource != null)
            {
                foreach (object item in src.ItemsSource)
                {
                    object rawY = valuePath.Length > 0 ? ChartData.ReadPath(item, valuePath) : item;
                    double y;
                    if (!ChartData.TryToDouble(rawY, out y))
                    {
                        y = double.NaN;
                    }

                    double x = xs.Count;
                    if (xPath.Length > 0 && !ChartData.TryToDouble(ChartData.ReadPath(item, xPath), out x))
                    {
                        x = double.NaN;
                    }

                    double size = 1d;
                    if (_sizeValuePath.Length > 0 && !ChartData.TryToDouble(ChartData.ReadPath(item, _sizeValuePath), out size))
                    {
                        size = double.NaN;
                    }

                    xs.Add(x);
                    ys.Add(y);
                    sizes.Add(size);
                    labels.Add(labelPath.Length > 0 ? ChartData.ToLabel(ChartData.ReadPath(item, labelPath)) : null);
                    if (xs.Count >= FluentChartLimits.MaxPointCount)
                    {
                        break;
                    }
                }
            }

            string name = SeriesName(src, index);
            Color color = src != null && !src.Color.IsEmpty ? src.Color : SeriesColor(index);
            bool visible = src == null || src.Visible;
            return new ScatterData
            {
                Source = src,
                Index = index,
                Name = name,
                Color = color,
                Visible = visible,
                Symbol = src != null && src.SymbolKind.HasValue ? src.SymbolKind.Value : _symbolKind,
                X = xs.ToArray(),
                Y = ys.ToArray(),
                Size = sizes.ToArray(),
                Radius = new float[xs.Count],
                Labels = labels.ToArray(),
                Count = xs.Count
            };
        }

        internal override ChartLayout BuildLayout(Graphics g, float width, float height, float scale)
        {
            var l = new ScatterLayout { Width = width, Height = height, Scale = scale };
            BuildSeries(l);
            LayoutChrome(g, l, scale);
            l.Plot = l.Content;

            int full = 0;
            bool anyVisible = false;
            foreach (ScatterData sd in l.Series)
            {
                if (!sd.Visible)
                {
                    continue;
                }

                anyVisible = true;
                if (sd.Count > full)
                {
                    full = sd.Count;
                }
            }

            if (!anyVisible || full <= 0)
            {
                l.Empty = true;
                return l;
            }

            l.FullCount = full;
            int start = (int)Math.Floor(ZoomLo * full + 1e-9);
            int end = (int)Math.Ceiling(ZoomHi * full - 1e-9) - 1;
            start = ChartMath.CoerceInt(start, 0, full - 1);
            end = ChartMath.CoerceInt(end, start, full - 1);
            l.SlotStart = start;
            l.SlotEnd = end;

            l.Bubble = _sizeValuePath.Length > 0;
            double xMin = double.PositiveInfinity;
            double xMax = double.NegativeInfinity;
            double yMin = double.PositiveInfinity;
            double yMax = double.NegativeInfinity;
            double sMin = double.PositiveInfinity;
            double sMax = double.NegativeInfinity;
            bool any = false;
            foreach (ScatterData sd in l.Series)
            {
                if (!sd.Visible)
                {
                    continue;
                }

                for (int k = start; k <= end; k++)
                {
                    if (!IsPointValid(sd, k))
                    {
                        continue;
                    }

                    any = true;
                    double x = sd.X[k];
                    double y = sd.Y[k];
                    if (x < xMin)
                    {
                        xMin = x;
                    }

                    if (x > xMax)
                    {
                        xMax = x;
                    }

                    if (y < yMin)
                    {
                        yMin = y;
                    }

                    if (y > yMax)
                    {
                        yMax = y;
                    }

                    if (l.Bubble)
                    {
                        double root = Math.Sqrt(Math.Max(0d, sd.Size[k]));
                        if (root < sMin)
                        {
                            sMin = root;
                        }

                        if (root > sMax)
                        {
                            sMax = root;
                        }
                    }
                }
            }

            if (!any)
            {
                l.Empty = true;
                return l;
            }

            ChartNice xNice = ChartMath.Nice(xMin, xMax, 5);
            if (xNice.Max - xNice.Min < 1e-12)
            {
                xNice.Max = xNice.Min + 1d;
            }

            ChartNice yNice = ChartMath.NiceAxis(yMin, yMax, LeftAxisMin, LeftAxisMax, false);
            l.XMin = xNice.Min;
            l.XMax = xNice.Max;
            l.XStep = xNice.Step;
            l.YStep = yNice.Step;
            ChartFrame f = ChartCart.BuildFrame(
                g,
                l.Content,
                scale,
                0,
                0,
                new string[0],
                true,
                xNice.Min,
                xNice.Max,
                xNice.Step,
                xNice.Ticks,
                false,
                yNice,
                yNice,
                (v, step) => FormatTick(v, step),
                XAxisTitle,
                YAxisTitle,
                0f);
            l.Frame = f;
            l.Plot = f.Plot;
            if (ChartCart.TooSmall(f, scale))
            {
                l.TooSmall = true;
            }

            double minR = _minBubbleRadius;
            double maxR = Math.Max(_minBubbleRadius, _maxBubbleRadius);
            bool sameSize = l.Bubble && sMax - sMin < 1e-12;
            foreach (ScatterData sd in l.Series)
            {
                float[] radii = new float[sd.Count];
                for (int k = 0; k < sd.Count; k++)
                {
                    if (!l.Bubble)
                    {
                        radii[k] = PlainPointRadius;
                    }
                    else if (!ChartMath.IsFinite(sd.Size[k]))
                    {
                        radii[k] = 0f;
                    }
                    else if (sameSize)
                    {
                        radii[k] = (float)((minR + maxR) / 2d);
                    }
                    else
                    {
                        double root = Math.Sqrt(Math.Max(0d, sd.Size[k]));
                        double t = ChartMath.Clamp((root - sMin) / (sMax - sMin), 0d, 1d);
                        radii[k] = (float)(minR + t * (maxR - minR));
                    }
                }

                sd.Radius = radii;
            }

            return l;
        }

        private void BuildSeries(ScatterLayout l)
        {
            List<FluentChartSeries> defined = DefinedSeries();
            foreach (FluentChartSeries src in defined)
            {
                int index = l.Series.Count;
                ScatterData sd = ReadSeries(src, index);
                l.Series.Add(sd);
                l.LegendItems.Add(new ChartLegendItem
                {
                    Text = sd.Name,
                    Color = sd.Color,
                    Visible = sd.Visible,
                    Interactive = _series.Count > 0,
                    Index = index
                });
            }
        }

        // ---------------------------------------------------------------- paint

        internal override void PaintChart(Graphics g, ChartLayout layout, float progress)
        {
            var l = (ScatterLayout)layout;
            FluentPalette p = Palette;
            Color surface = EffectiveSurface();
            float s = l.Scale;
            float t = ChartMath.ClampF(progress, 0f, 1f);
            ChartFrame f = l.Frame;
            ChartCart.PaintFrame(g, f, p, s, true, true, (v, step) => FormatTick(v, step), XAxisTitle, YAxisTitle);
            if (t <= 0f)
            {
                return;
            }

            GraphicsState state = g.Save();
            g.SetClip(f.Plot, CombineMode.Intersect);
            try
            {
                if (_showTrendLine)
                {
                    foreach (ScatterData sd in l.Series)
                    {
                        if (sd.Visible)
                        {
                            PaintTrendLine(g, l, sd, surface, s);
                        }
                    }
                }

                int alpha = (int)Math.Round(_pointOpacity * ChartMath.Clamp(t, 0d, 1d));
                if (alpha > 0)
                {
                    foreach (ScatterData sd in l.Series)
                    {
                        if (!sd.Visible)
                        {
                            continue;
                        }

                        Color blended = AccentColor.Blend(sd.Color, surface);
                        Color fill = Color.FromArgb(alpha, blended.R, blended.G, blended.B);
                        for (int k = l.SlotStart; k <= l.SlotEnd; k++)
                        {
                            if (!IsPointValid(sd, k))
                            {
                                continue;
                            }

                            float r = sd.Radius[k] * s * t;
                            if (r <= 0.05f)
                            {
                                continue;
                            }

                            float px = f.ValueX(sd.X[k]);
                            float py = f.MapY(sd.Y[k], false);
                            ChartDraw.FillSymbol(g, sd.Symbol, px, py, r, fill);
                        }
                    }
                }

                if (t >= 0.999f)
                {
                    PaintHover(g, l, p, s);
                }
            }
            finally
            {
                g.Restore(state);
            }
        }

        private void PaintTrendLine(Graphics g, ScatterLayout l, ScatterData sd, Color surface, float s)
        {
            var xs = new List<double>();
            var ys = new List<double>();
            for (int k = l.SlotStart; k <= l.SlotEnd; k++)
            {
                if (IsPointValid(sd, k))
                {
                    xs.Add(sd.X[k]);
                    ys.Add(sd.Y[k]);
                }
            }

            int n = xs.Count;
            if (n < 2)
            {
                return;
            }

            ChartFrame f = l.Frame;
            Color blended = AccentColor.Blend(sd.Color, surface);
            using (var pen = new Pen(Color.FromArgb(200, blended.R, blended.G, blended.B), 1.5f * s))
            {
                if (_trendLineMode == FluentChartTrendLineMode.Linear)
                {
                    double slope;
                    double intercept;
                    if (!ChartMath.LinearRegression(xs.ToArray(), ys.ToArray(), out slope, out intercept))
                    {
                        return;
                    }

                    double x0 = xs[0];
                    double x1 = xs[n - 1];
                    pen.DashStyle = DashStyle.Dash;
                    g.DrawLine(pen, f.ValueX(x0), f.MapY(slope * x0 + intercept, false), f.ValueX(x1), f.MapY(slope * x1 + intercept, false));
                }
                else
                {
                    double[] ox;
                    double[] oy;
                    ChartMath.MovingAverage(xs.ToArray(), ys.ToArray(), out ox, out oy);
                    if (ox.Length < 2)
                    {
                        return;
                    }

                    var pts = new PointF[ox.Length];
                    for (int i = 0; i < ox.Length; i++)
                    {
                        pts[i] = new PointF(f.ValueX(ox[i]), f.MapY(oy[i], false));
                    }

                    g.DrawLines(pen, pts);
                }
            }
        }

        private void PaintHover(Graphics g, ScatterLayout l, FluentPalette p, float s)
        {
            if (!ShowHoverVisual)
            {
                return;
            }

            ChartHit hit = ActiveHit;
            if (hit == null || hit.IsEmpty || hit.SeriesIndex < 0 || hit.PointIndex < 0)
            {
                return;
            }

            ScatterData sd = FindSeries(l, hit.SeriesIndex);
            int k = hit.PointIndex;
            if (sd == null || !sd.Visible || !IsPointValid(sd, k) || k < l.SlotStart || k > l.SlotEnd)
            {
                return;
            }

            ChartFrame f = l.Frame;
            float px = f.ValueX(sd.X[k]);
            float py = f.MapY(sd.Y[k], false);
            float r = sd.Radius[k] * s + 2.5f * s;
            ChartDraw.DrawSymbol(g, sd.Symbol, px, py, r, p.TextFillPrimary, 1.5f * s);
        }

        private static ScatterData FindSeries(ScatterLayout l, int index)
        {
            for (int i = 0; i < l.Series.Count; i++)
            {
                if (l.Series[i].Index == index)
                {
                    return l.Series[i];
                }
            }

            return null;
        }

        // ---------------------------------------------------------------- hit, tooltip, summary

        internal override ChartHit HitTestCore(PointF point, ChartLayout layout)
        {
            var l = layout as ScatterLayout;
            if (l == null || l.Frame == null)
            {
                return new ChartHit();
            }

            ChartFrame f = l.Frame;
            float s = l.Scale;
            for (int i = l.Series.Count - 1; i >= 0; i--)
            {
                ScatterData sd = l.Series[i];
                if (!sd.Visible)
                {
                    continue;
                }

                for (int k = l.SlotEnd; k >= l.SlotStart; k--)
                {
                    if (!IsPointValid(sd, k))
                    {
                        continue;
                    }

                    float px = f.ValueX(sd.X[k]);
                    float py = f.MapY(sd.Y[k], false);
                    float r = (sd.Radius[k] + 3f) * s;
                    float dx = point.X - px;
                    float dy = point.Y - py;
                    if (dx * dx + dy * dy <= r * r)
                    {
                        return new ChartHit { SeriesIndex = sd.Index, PointIndex = k, SlotIndex = k };
                    }
                }
            }

            return new ChartHit();
        }

        internal override int SelectionSlotCount(ChartLayout layout)
        {
            var l = layout as ScatterLayout;
            return l == null ? 0 : Math.Max(0, l.SlotEnd - l.SlotStart + 1);
        }

        internal override ChartHit HitForSlot(ChartLayout layout, int slot)
        {
            var l = layout as ScatterLayout;
            if (l == null)
            {
                return new ChartHit();
            }

            int index = l.SlotStart + slot;
            if (index < l.SlotStart || index > l.SlotEnd)
            {
                return new ChartHit();
            }

            foreach (ScatterData sd in l.Series)
            {
                if (sd.Visible && IsPointValid(sd, index))
                {
                    return new ChartHit { SeriesIndex = sd.Index, PointIndex = index, SlotIndex = index };
                }
            }

            return new ChartHit();
        }

        private string PointLabel(ScatterLayout l, ScatterData sd, int k)
        {
            if (sd.Labels != null && k < sd.Labels.Length && !string.IsNullOrEmpty(sd.Labels[k]))
            {
                return sd.Labels[k];
            }

            return FormatTick(sd.X[k], l.XStep);
        }

        internal override FluentChartPointEventArgs DescribeHit(ChartHit hit, ChartLayout layout)
        {
            FluentChartPointEventArgs args = base.DescribeHit(hit, layout);
            var l = layout as ScatterLayout;
            if (l == null || hit == null || hit.PointIndex < 0)
            {
                return args;
            }

            int k = hit.PointIndex;
            ScatterData sd = FindSeries(l, hit.SeriesIndex);
            if (sd != null && IsPointValid(sd, k))
            {
                args.SeriesName = sd.Name;
                args.X = sd.X[k];
                args.Y = sd.Y[k];
                args.Label = PointLabel(l, sd, k);
            }

            return args;
        }

        internal override List<ChartToolTipLine> BuildToolTip(ChartHit hit, ChartLayout layout)
        {
            var l = layout as ScatterLayout;
            if (l == null || hit == null || hit.PointIndex < 0)
            {
                return null;
            }

            int k = hit.PointIndex;
            ScatterData sd = FindSeries(l, hit.SeriesIndex);
            if (sd == null || !IsPointValid(sd, k))
            {
                return null;
            }

            Color surface = EffectiveSurface();
            var lines = new List<ChartToolTipLine>();
            lines.Add(new ChartToolTipLine(PointLabel(l, sd, k), true));
            lines.Add(new ChartToolTipLine(AccentColor.Blend(sd.Color, surface), sd.Name));
            lines.Add(new ChartToolTipLine(Localized("x = ", "x = ") + FormatTick(sd.X[k], l.XStep)));
            lines.Add(new ChartToolTipLine(Localized("y = ", "y = ") + FormatTick(sd.Y[k], l.YStep)));
            if (l.Bubble)
            {
                lines.Add(new ChartToolTipLine(Localized("尺寸 = ", "size = ") + CompactNumber(sd.Size[k])));
            }

            return lines;
        }

        internal override void ToggleLegendItem(int index, ChartLayout layout)
        {
            if (_series.Count > 0)
            {
                ToggleSeriesLegend(_series, index);
            }
        }

        /// <summary>One-line spoken summary: series and point counts with the largest and smallest y.</summary>
        public override string GetAccessibleSummary()
        {
            List<FluentChartSeries> defined = DefinedSeries();
            int visible = 0;
            int points = 0;
            double maxValue = double.NaN;
            double minValue = double.NaN;
            string maxLabel = string.Empty;
            string minLabel = string.Empty;
            for (int i = 0; i < defined.Count; i++)
            {
                ScatterData sd = ReadSeries(defined[i], i);
                if (!sd.Visible)
                {
                    continue;
                }

                visible++;
                for (int k = 0; k < sd.Count; k++)
                {
                    if (!IsPointValid(sd, k))
                    {
                        continue;
                    }

                    points++;
                    string label = sd.Labels != null && k < sd.Labels.Length && !string.IsNullOrEmpty(sd.Labels[k])
                        ? sd.Labels[k]
                        : CompactNumber(sd.X[k]);
                    double v = sd.Y[k];
                    if (double.IsNaN(maxValue) || v > maxValue)
                    {
                        maxValue = v;
                        maxLabel = label;
                    }

                    if (double.IsNaN(minValue) || v < minValue)
                    {
                        minValue = v;
                        minLabel = label;
                    }
                }
            }

            return SummarizeSeries(visible, points, maxLabel, maxValue, minLabel, minValue);
        }

        private sealed class DemoItem
        {
            public string Label { get; set; }

            public double X { get; set; }

            public double Y { get; set; }

            public double Size { get; set; }
        }

        internal void ApplyDemoData()
        {
            double[][] xs =
            {
                new double[] { 12, 18, 24, 31, 37, 43, 49, 56, 62, 68, 75, 82 },
                new double[] { 15, 22, 28, 35, 41, 47, 53, 60, 66, 72, 79, 86 }
            };
            double[][] ys =
            {
                new double[] { 14, 21, 19, 30, 27, 38, 35, 48, 44, 56, 61, 58 },
                new double[] { 9, 16, 24, 20, 33, 29, 41, 37, 50, 46, 58, 54 }
            };
            double[][] sizes =
            {
                new double[] { 20, 45, 30, 70, 55, 90, 62, 110, 84, 130, 150, 120 },
                new double[] { 12, 36, 52, 28, 66, 48, 96, 58, 118, 76, 140, 104 }
            };
            string[] names = IsChineseUi ? new[] { "门店 A", "门店 B" } : new[] { "Store A", "Store B" };
            string[] labelPrefix = IsChineseUi ? new[] { "样本 " } : new[] { "Sample " };
            _series.Clear();
            for (int sIdx = 0; sIdx < xs.Length; sIdx++)
            {
                var items = new List<DemoItem>();
                for (int i = 0; i < xs[sIdx].Length; i++)
                {
                    items.Add(new DemoItem
                    {
                        Label = labelPrefix[0] + (sIdx + 1).ToString(CultureInfo.CurrentCulture) + "-" + (i + 1).ToString(CultureInfo.CurrentCulture),
                        X = xs[sIdx][i],
                        Y = ys[sIdx][i],
                        Size = sizes[sIdx][i]
                    });
                }

                _series.Add(new FluentChartSeries
                {
                    Name = names[sIdx],
                    ItemsSource = items,
                    ValuePath = "Y",
                    XValuePath = "X",
                    LabelPath = "Label"
                });
            }

            SizeValuePath = "Size";
            RefreshData();
        }
    }
}

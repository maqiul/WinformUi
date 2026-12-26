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
    /// Radar chart: polygon or circle grid, per-indicator ranges that may share one scale,
    /// filled areas, markers and per-series legend toggling.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PointClicked")]
    [DefaultProperty("Series")]
    [Description("Radar chart over indicators with polygon or circle grid and area fills.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentChartControlDesigner))]
    public class FluentRadarChart : FluentChartBase
    {
        private readonly FluentChartRadarIndicatorCollection _indicators = new FluentChartRadarIndicatorCollection();
        private readonly FluentChartSeriesCollection _series = new FluentChartSeriesCollection();
        private bool _sharedScale = true;
        private FluentChartRadarShape _shape = FluentChartRadarShape.Polygon;
        private int _gridLevels = 5;
        private bool _showAreaFill = true;
        private byte _areaOpacity = 60;
        private bool _showMarker = true;
        private double _markerRadius = 3d;
        private readonly HashSet<int> _hiddenTop = new HashSet<int>();

        /// <summary>Creates the radar chart and listens for indicator and series collection changes.</summary>
        public FluentRadarChart()
        {
            _indicators.Changed += OnIndicatorsChanged;
            _series.Changed += OnSeriesChanged;
        }

        /// <summary>Named axes; an empty collection takes its indicators from the top-level labels.</summary>
        [Editor(typeof(WinformUi.Design.FluentChartRadarIndicatorCollectionEditor), typeof(UITypeEditor))]
        [Category("Data")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Description("Named axes; an empty collection takes its indicators from the top-level labels.")]
        public FluentChartRadarIndicatorCollection Indicators
        {
            get { return _indicators; }
        }

        /// <summary>The series to plot; the top-level ItemsSource shorthand is used only while this is empty.</summary>
        [Category("Data")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Editor(typeof(WinformUi.Design.FluentChartSeriesCollectionEditor), typeof(UITypeEditor))]
        [Description("The series to plot; the top-level ItemsSource shorthand is used only while this is empty.")]
        public FluentChartSeriesCollection Series
        {
            get { return _series; }
        }

        /// <summary>When true every indicator shares one low/high pair so shapes compare directly.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("When true every indicator shares one low/high pair so shapes compare directly.")]
        public bool SharedScale
        {
            get { return _sharedScale; }
            set
            {
                if (_sharedScale == value)
                {
                    return;
                }

                _sharedScale = value;
                InvalidateChart();
            }
        }

        /// <summary>Outline of the grid rings.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartRadarShape.Polygon)]
        [Description("Outline of the grid rings.")]
        public FluentChartRadarShape Shape
        {
            get { return _shape; }
            set
            {
                if (_shape == value)
                {
                    return;
                }

                _shape = value;
                InvalidateChart();
            }
        }

        /// <summary>Number of concentric grid rings, 2..12.</summary>
        [Category("Fluent")]
        [DefaultValue(5)]
        [Description("Number of concentric grid rings, 2..12.")]
        public int GridLevels
        {
            get { return _gridLevels; }
            set
            {
                int wanted = ChartMath.CoerceInt(value, 2, 12);
                if (_gridLevels == wanted)
                {
                    return;
                }

                _gridLevels = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Fills the polygon of each visible series.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Fills the polygon of each visible series.")]
        public bool ShowAreaFill
        {
            get { return _showAreaFill; }
            set
            {
                if (_showAreaFill == value)
                {
                    return;
                }

                _showAreaFill = value;
                InvalidateChart();
            }
        }

        /// <summary>Alpha of the area fill, 0..255.</summary>
        [Category("Fluent")]
        [DefaultValue((byte)60)]
        [Description("Alpha of the area fill, 0..255.")]
        public byte AreaOpacity
        {
            get { return _areaOpacity; }
            set
            {
                if (_areaOpacity == value)
                {
                    return;
                }

                _areaOpacity = value;
                InvalidateChart();
            }
        }

        /// <summary>Draws a marker at every vertex.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draws a marker at every vertex.")]
        public bool ShowMarker
        {
            get { return _showMarker; }
            set
            {
                if (_showMarker == value)
                {
                    return;
                }

                _showMarker = value;
                InvalidateChart();
            }
        }

        /// <summary>Marker radius in DIP, 1..12.</summary>
        [Category("Fluent")]
        [DefaultValue(3d)]
        [Description("Marker radius in DIP, 1..12.")]
        public double MarkerRadius
        {
            get { return _markerRadius; }
            set
            {
                double wanted = ChartMath.Coerce(value, 3d, 1d, 12d);
                if (Math.Abs(_markerRadius - wanted) < 1e-12)
                {
                    return;
                }

                _markerRadius = wanted;
                InvalidateChart();
            }
        }

        internal override int LegendItemCountDefault
        {
            get { return Math.Min(FluentChartLimits.MaxSeries, _series.Count > 0 ? _series.Count : 1); }
        }

        private void OnIndicatorsChanged(object sender, EventArgs e)
        {
            InvalidateChart();
        }

        private void OnSeriesChanged(object sender, EventArgs e)
        {
            InvalidateChart();
        }

        // ---------------------------------------------------------------- data

        private sealed class RadarSeriesData
        {
            public int Index;
            public string Name;
            public Color Color;
            public bool Visible;
            public double[] Values;
            public bool TopLevel;
        }

        private sealed class RadarLayout : ChartLayout
        {
            public string[] Names;
            public double[] Lo;
            public double[] Hi;
            public int AxisCount;
            public PointF Center;
            public float Radius;
            public RadarSeriesData[] Series;
            public double[] AxisCos;
            public double[] AxisSin;
        }

        private List<RadarSeriesData> BuildSeries(int axisCount, out string[] names)
        {
            var list = new List<RadarSeriesData>();
            names = new string[axisCount];
            if (_series.Count > 0)
            {
                int limit = Math.Min(FluentChartLimits.MaxSeries, _series.Count);
                for (int i = 0; i < limit; i++)
                {
                    FluentChartSeries src = _series[i];
                    if (src == null)
                    {
                        continue;
                    }

                    SeriesPoints pts = ChartData.ReadSeries(src, Math.Max(1, axisCount));
                    var values = new double[axisCount];
                    for (int k = 0; k < axisCount; k++)
                    {
                        values[k] = k < pts.Count ? pts.Values[k] : double.NaN;
                    }

                    list.Add(new RadarSeriesData
                    {
                        Index = i,
                        Name = string.IsNullOrEmpty(src.Name) ? Localized("系列 ", "Series ") + (i + 1).ToString(CultureInfo.CurrentCulture) : src.Name,
                        Color = !src.Color.IsEmpty ? src.Color : SeriesColor(i),
                        Visible = src.Visible,
                        Values = values
                    });
                }
            }
            else if (HasTopLevelData)
            {
                SeriesPoints pts = ReadTopSeries(Math.Max(1, axisCount));
                var values = new double[axisCount];
                for (int k = 0; k < axisCount; k++)
                {
                    values[k] = k < pts.Count ? pts.Values[k] : double.NaN;
                }

                list.Add(new RadarSeriesData
                {
                    Index = 0,
                    Name = Localized("系列 1", "Series 1"),
                    Color = SeriesColor(0),
                    Visible = !_hiddenTop.Contains(0),
                    Values = values,
                    TopLevel = true
                });
                if (pts.Labels != null)
                {
                    for (int k = 0; k < axisCount && k < pts.Labels.Length; k++)
                    {
                        if (!string.IsNullOrEmpty(pts.Labels[k]))
                        {
                            names[k] = pts.Labels[k];
                        }
                    }
                }
            }

            return list;
        }

        private int IndicatorCount()
        {
            if (_indicators.Count > 0)
            {
                return _indicators.Count;
            }

            if (HasTopLevelData)
            {
                return ReadTopSeries(FluentChartLimits.MaxCategoryCount).Count;
            }

            int max = 0;
            int limit = Math.Min(FluentChartLimits.MaxSeries, _series.Count);
            for (int i = 0; i < limit; i++)
            {
                FluentChartSeries src = _series[i];
                if (src == null)
                {
                    continue;
                }

                SeriesPoints pts = ChartData.ReadSeries(src, FluentChartLimits.MaxCategoryCount);
                if (pts.Count > max)
                {
                    max = pts.Count;
                }
            }

            return max;
        }

        // ---------------------------------------------------------------- layout

        internal override ChartLayout BuildLayout(Graphics g, float width, float height, float scale)
        {
            var l = new RadarLayout { Width = width, Height = height, Scale = scale };
            int n = IndicatorCount();
            List<RadarSeriesData> series = BuildSeries(n, out string[] names);
            for (int k = 0; k < n; k++)
            {
                string name = null;
                if (_indicators.Count > k && _indicators[k] != null && !string.IsNullOrEmpty(_indicators[k].Name))
                {
                    name = _indicators[k].Name;
                }
                else if (!string.IsNullOrEmpty(names[k]))
                {
                    name = names[k];
                }

                l.Names = l.Names ?? new string[n];
                l.Names[k] = string.IsNullOrEmpty(name) ? Localized("指标 ", "Indicator ") + (k + 1).ToString(CultureInfo.CurrentCulture) : name;
            }

            l.Series = series.ToArray();
            int legendCount = 0;
            for (int i = 0; i < l.Series.Length; i++)
            {
                RadarSeriesData sd = l.Series[i];
                if (sd.TopLevel)
                {
                    sd.Visible = !_hiddenTop.Contains(i);
                }

                l.LegendItems.Add(new ChartLegendItem
                {
                    Text = sd.Name,
                    Color = sd.Color,
                    Visible = sd.Visible,
                    Interactive = true,
                    Index = i
                });
                legendCount++;
            }

            LayoutChrome(g, l, scale);
            l.Plot = l.Content;
            float minSide = FluentChartLimits.SquareMinSize * scale;
            if (l.Content.Width < minSide || l.Content.Height < minSide)
            {
                l.TooSmall = true;
                return l;
            }

            bool anyVisible = false;
            for (int i = 0; i < l.Series.Length; i++)
            {
                if (l.Series[i].Visible)
                {
                    anyVisible = true;
                    break;
                }
            }

            if (n <= 0 || !anyVisible)
            {
                l.Empty = true;
                return l;
            }

            l.AxisCount = n;
            l.Lo = new double[n];
            l.Hi = new double[n];
            for (int k = 0; k < n; k++)
            {
                FluentChartRadarIndicator ind = k < _indicators.Count ? _indicators[k] : null;
                double lo = ind != null && ChartMath.IsFinite(ind.Minimum) ? ind.Minimum : double.PositiveInfinity;
                double hi = ind != null && ChartMath.IsFinite(ind.Maximum) ? ind.Maximum : double.NegativeInfinity;
                for (int i = 0; i < l.Series.Length; i++)
                {
                    RadarSeriesData sd = l.Series[i];
                    if (!sd.Visible)
                    {
                        continue;
                    }

                    double v = sd.Values[k];
                    if (!ChartMath.IsFinite(v))
                    {
                        continue;
                    }

                    if (!(ind != null && ChartMath.IsFinite(ind.Minimum)) && v < lo)
                    {
                        lo = v;
                    }

                    if (!(ind != null && ChartMath.IsFinite(ind.Maximum)) && v > hi)
                    {
                        hi = v;
                    }
                }

                if (double.IsInfinity(lo) || double.IsInfinity(hi))
                {
                    lo = 0d;
                    hi = 1d;
                }

                l.Lo[k] = lo;
                l.Hi[k] = hi;
            }

            if (_sharedScale)
            {
                double lo = double.PositiveInfinity;
                double hi = double.NegativeInfinity;
                for (int k = 0; k < n; k++)
                {
                    if (l.Lo[k] < lo)
                    {
                        lo = l.Lo[k];
                    }

                    if (l.Hi[k] > hi)
                    {
                        hi = l.Hi[k];
                    }
                }

                // Expand only the shared span; padding single-value axes apart here would move the common scale.
                if (hi - lo <= 1e-12)
                {
                    double baseValue = lo;
                    lo = baseValue - 0.5d;
                    hi = baseValue + 0.5d;
                    if (Math.Abs(baseValue) < 1e-12)
                    {
                        lo = 0d;
                        hi = 1d;
                    }
                }

                for (int k = 0; k < n; k++)
                {
                    l.Lo[k] = lo;
                    l.Hi[k] = hi;
                }
            }
            else
            {
                for (int k = 0; k < n; k++)
                {
                    if (l.Hi[k] - l.Lo[k] <= 1e-12)
                    {
                        double baseValue = l.Lo[k];
                        l.Lo[k] = baseValue - 0.5d;
                        l.Hi[k] = baseValue + 0.5d;
                        if (Math.Abs(baseValue) < 1e-12)
                        {
                            l.Lo[k] = 0d;
                            l.Hi[k] = 1d;
                        }
                    }
                }
            }

            float side = Math.Min(l.Content.Width, l.Content.Height);
            float labelPad = Math.Min(side * 0.2f, 34f * scale);
            l.Radius = Math.Max(1f, side / 2f - labelPad);
            l.Center = new PointF(l.Content.X + l.Content.Width / 2f, l.Content.Y + l.Content.Height / 2f);
            l.AxisCos = new double[n];
            l.AxisSin = new double[n];
            for (int k = 0; k < n; k++)
            {
                double angle = (-90d + k * 360d / n) * Math.PI / 180d;
                l.AxisCos[k] = Math.Cos(angle);
                l.AxisSin[k] = Math.Sin(angle);
            }

            return l;
        }

        private static float UnitValue(RadarLayout l, int axis, double value)
        {
            double span = l.Hi[axis] - l.Lo[axis];
            if (span <= 1e-12)
            {
                return 0.5f;
            }

            double u = (value - l.Lo[axis]) / span;
            return (float)Math.Max(0d, Math.Min(1d, u));
        }

        // ---------------------------------------------------------------- paint

        internal override void PaintChart(Graphics g, ChartLayout layout, float progress)
        {
            var l = (RadarLayout)layout;
            FluentPalette p = Palette;
            Color surface = EffectiveSurface();
            float s = l.Scale;
            float t = ChartMath.ClampF(progress, 0f, 1f);
            int n = l.AxisCount;

            using (Pen grid = ChartDraw.GridPen(p.ChartGridLine, 1f, s))
            {
                for (int level = 1; level <= _gridLevels; level++)
                {
                    float r = l.Radius * level / _gridLevels;
                    if (_shape == FluentChartRadarShape.Circle)
                    {
                        g.DrawEllipse(grid, l.Center.X - r, l.Center.Y - r, r * 2f, r * 2f);
                    }
                    else
                    {
                        var pts = new PointF[n];
                        for (int k = 0; k < n; k++)
                        {
                            pts[k] = new PointF(l.Center.X + (float)l.AxisCos[k] * r, l.Center.Y + (float)l.AxisSin[k] * r);
                        }

                        if (n >= 2)
                        {
                            g.DrawPolygon(grid, pts);
                        }
                    }
                }
            }

            using (var spoke = new Pen(p.ChartGridLine, 1f))
            {
                for (int k = 0; k < n; k++)
                {
                    g.DrawLine(spoke, l.Center.X, l.Center.Y,
                        l.Center.X + (float)l.AxisCos[k] * l.Radius, l.Center.Y + (float)l.AxisSin[k] * l.Radius);
                }
            }

            Font font = FluentTypography.Caption;
            for (int k = 0; k < n; k++)
            {
                string name = l.Names[k];
                Size sz = Measure(g, name, font);
                float ax = l.Center.X + (float)l.AxisCos[k] * (l.Radius + 8f * s);
                float ay = l.Center.Y + (float)l.AxisSin[k] * (l.Radius + 8f * s);
                float tx;
                if (l.AxisCos[k] > 0.3d)
                {
                    tx = ax;
                }
                else if (l.AxisCos[k] < -0.3d)
                {
                    tx = ax - sz.Width;
                }
                else
                {
                    tx = ax - sz.Width / 2f;
                }

                float ty = l.AxisSin[k] > 0.3d ? ay : (l.AxisSin[k] < -0.3d ? ay - sz.Height : ay - sz.Height / 2f);
                tx = Math.Max(0f, Math.Min(l.Width - sz.Width, tx));
                ty = Math.Max(0f, Math.Min(l.Height - sz.Height, ty));
                FluentGraphics.DrawText(g, name, font, p.ChartAxisText, new Point((int)Math.Round(tx), (int)Math.Round(ty)));
            }

            if (t <= 0f)
            {
                return;
            }

            ChartHit active = ActiveHit;
            float markerRadius = (float)_markerRadius * s;
            for (int i = 0; i < l.Series.Length; i++)
            {
                RadarSeriesData sd = l.Series[i];
                if (!sd.Visible)
                {
                    continue;
                }

                var pts = new PointF[n];
                var valid = new bool[n];
                int validCount = 0;
                for (int k = 0; k < n; k++)
                {
                    double v = sd.Values[k];
                    if (!ChartMath.IsFinite(v))
                    {
                        pts[k] = new PointF(l.Center.X, l.Center.Y);
                        continue;
                    }

                    valid[k] = true;
                    validCount++;
                    float r = l.Radius * UnitValue(l, k, v) * t;
                    pts[k] = new PointF(l.Center.X + (float)l.AxisCos[k] * r, l.Center.Y + (float)l.AxisSin[k] * r);
                }

                if (validCount == 0)
                {
                    continue;
                }

                Color color = AccentColor.Blend(sd.Color, surface);
                if (_showAreaFill && validCount >= 3)
                {
                    using (var path = new GraphicsPath())
                    {
                        bool started = false;
                        for (int k = 0; k < n; k++)
                        {
                            if (!valid[k])
                            {
                                started = false;
                                continue;
                            }

                            if (!started)
                            {
                                path.StartFigure();
                                started = true;
                            }
                            else
                            {
                                path.AddLine(pts[k - 1], pts[k]);
                            }
                        }

                        for (int k = 0; k < n; k++)
                        {
                            if (!valid[k])
                            {
                                continue;
                            }

                            int next = (k + 1) % n;
                            if (valid[next])
                            {
                                path.AddLine(pts[k], pts[next]);
                            }
                        }

                        path.CloseFigure();
                        using (var brush = new SolidBrush(Color.FromArgb(_areaOpacity, color.R, color.G, color.B)))
                        {
                            g.FillPath(brush, path);
                        }
                    }
                }

                using (var pen = new Pen(color, Math.Max(1f, 1.75f * s)))
                {
                    pen.LineJoin = LineJoin.Round;
                    bool open = false;
                    for (int k = 0; k < n; k++)
                    {
                        int next = (k + 1) % n;
                        if (!valid[k] || !valid[next])
                        {
                            open = false;
                            continue;
                        }

                        g.DrawLine(pen, pts[k], pts[next]);
                        open = true;
                    }

                    if (!open && validCount == 1)
                    {
                        // single valid vertex: only the marker shows
                    }
                }

                if (_showMarker)
                {
                    for (int k = 0; k < n; k++)
                    {
                        if (!valid[k])
                        {
                            continue;
                        }

                        float r = markerRadius * Math.Min(1f, t + 0.15f);
                        ChartDraw.FillSymbol(g, FluentChartSymbolKind.Circle, pts[k].X, pts[k].Y, r, color);
                    }
                }

                if (ShowHoverVisual && active != null && !active.IsEmpty && active.SeriesIndex == sd.Index && active.PointIndex >= 0 && active.PointIndex < n && t >= 0.999f)
                {
                    PointF hp = pts[active.PointIndex];
                    using (var pen = new Pen(p.TextFillPrimary, Math.Max(1f, 1.5f * s)))
                    {
                        g.DrawEllipse(pen, hp.X - markerRadius - 2.5f * s, hp.Y - markerRadius - 2.5f * s, (markerRadius + 2.5f * s) * 2f, (markerRadius + 2.5f * s) * 2f);
                    }
                }
            }
        }

        // ---------------------------------------------------------------- hit, tooltip, summary

        internal override ChartHit HitTestCore(PointF point, ChartLayout layout)
        {
            var l = layout as RadarLayout;
            if (l == null || l.Series == null || l.AxisCount <= 0)
            {
                return new ChartHit();
            }

            float s = l.Scale;
            float reach = (float)_markerRadius * s + 6f * s;
            ChartHit best = new ChartHit();
            float bestDist = float.MaxValue;
            int n = l.AxisCount;
            for (int i = 0; i < l.Series.Length; i++)
            {
                RadarSeriesData sd = l.Series[i];
                if (!sd.Visible)
                {
                    continue;
                }

                for (int k = 0; k < n; k++)
                {
                    double v = sd.Values[k];
                    if (!ChartMath.IsFinite(v))
                    {
                        continue;
                    }

                    float r = l.Radius * UnitValue(l, k, v);
                    float vx = l.Center.X + (float)l.AxisCos[k] * r;
                    float vy = l.Center.Y + (float)l.AxisSin[k] * r;
                    float dx = point.X - vx;
                    float dy = point.Y - vy;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist <= reach && dist < bestDist)
                    {
                        bestDist = dist;
                        best = new ChartHit { SeriesIndex = sd.Index, PointIndex = k, SlotIndex = k };
                    }
                }
            }

            return best;
        }

        internal override int SelectionSlotCount(ChartLayout layout)
        {
            var l = layout as RadarLayout;
            return l == null ? 0 : l.AxisCount;
        }

        internal override ChartHit HitForSlot(ChartLayout layout, int slot)
        {
            var l = layout as RadarLayout;
            if (l == null || l.Series == null || slot < 0 || slot >= l.AxisCount)
            {
                return new ChartHit();
            }

            for (int i = 0; i < l.Series.Length; i++)
            {
                RadarSeriesData sd = l.Series[i];
                if (sd.Visible && ChartMath.IsFinite(sd.Values[slot]))
                {
                    return new ChartHit { SeriesIndex = sd.Index, PointIndex = slot, SlotIndex = slot };
                }
            }

            return new ChartHit();
        }

        internal override void ToggleLegendItem(int index, ChartLayout layout)
        {
            var l = layout as RadarLayout;
            if (l == null || l.Series == null || index < 0 || index >= l.Series.Length)
            {
                return;
            }

            RadarSeriesData sd = l.Series[index];
            if (sd.TopLevel)
            {
                if (!_hiddenTop.Remove(index))
                {
                    _hiddenTop.Add(index);
                }

                RaiseSeriesVisibility(index, sd.Name, !_hiddenTop.Contains(index));
                return;
            }

            if (index < _series.Count)
            {
                ToggleSeriesLegend(_series, index);
            }
        }

        private RadarSeriesData SeriesAt(RadarLayout l, int index)
        {
            if (l == null || l.Series == null)
            {
                return null;
            }

            for (int i = 0; i < l.Series.Length; i++)
            {
                if (l.Series[i].Index == index)
                {
                    return l.Series[i];
                }
            }

            return null;
        }

        internal override FluentChartPointEventArgs DescribeHit(ChartHit hit, ChartLayout layout)
        {
            FluentChartPointEventArgs args = base.DescribeHit(hit, layout);
            var l = layout as RadarLayout;
            RadarSeriesData sd = l != null && hit != null ? SeriesAt(l, hit.SeriesIndex) : null;
            if (sd == null || hit.PointIndex < 0 || hit.PointIndex >= l.AxisCount)
            {
                return args;
            }

            args.SeriesName = sd.Name;
            args.X = hit.PointIndex;
            args.Y = sd.Values[hit.PointIndex];
            args.Label = l.Names[hit.PointIndex];
            return args;
        }

        internal override List<ChartToolTipLine> BuildToolTip(ChartHit hit, ChartLayout layout)
        {
            var l = layout as RadarLayout;
            if (l == null || hit == null || hit.PointIndex < 0 || hit.PointIndex >= l.AxisCount)
            {
                return null;
            }

            var lines = new List<ChartToolTipLine>();
            lines.Add(new ChartToolTipLine(l.Names[hit.PointIndex], true));
            Color surface = EffectiveSurface();
            for (int i = 0; i < l.Series.Length; i++)
            {
                RadarSeriesData sd = l.Series[i];
                if (!sd.Visible)
                {
                    continue;
                }

                double v = sd.Values[hit.PointIndex];
                if (!ChartMath.IsFinite(v))
                {
                    continue;
                }

                lines.Add(new ChartToolTipLine(AccentColor.Blend(sd.Color, surface), sd.Name + " = " + CompactNumber(v)));
            }

            return lines;
        }

        /// <summary>One-line spoken summary: visible series and vertices with the highest and lowest visible value.</summary>
        public override string GetAccessibleSummary()
        {
            int n = IndicatorCount();
            List<RadarSeriesData> series = BuildSeries(n, out string[] names);
            int visibleCount = 0;
            int points = 0;
            double maxValue = double.NaN;
            double minValue = double.NaN;
            string maxLabel = string.Empty;
            string minLabel = string.Empty;
            for (int i = 0; i < series.Count; i++)
            {
                RadarSeriesData sd = series[i];
                bool visible = sd.TopLevel ? !_hiddenTop.Contains(i) : sd.Visible;
                if (!visible)
                {
                    continue;
                }

                visibleCount++;
                for (int k = 0; k < n; k++)
                {
                    double v = sd.Values[k];
                    if (!ChartMath.IsFinite(v))
                    {
                        continue;
                    }

                    points++;
                    string axis = _indicators.Count > k && _indicators[k] != null && !string.IsNullOrEmpty(_indicators[k].Name)
                        ? _indicators[k].Name
                        : (!string.IsNullOrEmpty(names[k]) ? names[k] : Localized("指标 ", "Indicator ") + (k + 1).ToString(CultureInfo.CurrentCulture));
                    if (double.IsNaN(maxValue) || v > maxValue)
                    {
                        maxValue = v;
                        maxLabel = axis;
                    }

                    if (double.IsNaN(minValue) || v < minValue)
                    {
                        minValue = v;
                        minLabel = axis;
                    }
                }
            }

            return SummarizeSeries(visibleCount, points, maxLabel, maxValue, minLabel, minValue);
        }

        internal void ApplyDemoData()
        {
            _indicators.Clear();
            string[] axes = IsChineseUi
                ? new[] { "性能", "易用", "稳定", "功能", "价格" }
                : new[] { "Speed", "Ease", "Stability", "Features", "Price" };
            for (int i = 0; i < axes.Length; i++)
            {
                _indicators.Add(new FluentChartRadarIndicator(axes[i]));
            }

            _series.Clear();
            _series.Add(new FluentChartSeries
            {
                Name = Localized("产品 A", "Product A"),
                ItemsSource = new[] { 86d, 72d, 90d, 78d, 64d }
            });
            _series.Add(new FluentChartSeries
            {
                Name = Localized("产品 B", "Product B"),
                ItemsSource = new[] { 70d, 88d, 76d, 92d, 80d }
            });
            RefreshData();
        }
    }
}

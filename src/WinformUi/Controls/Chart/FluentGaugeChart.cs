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
    /// Gauge with a 240-degree dial: coloured axis-band stops, split lines, axis labels,
    /// needle or progress-arc pointer, nested dials through RadiusRatio and a centre readout.
    /// An empty Indicators collection draws the dial skeleton.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PointClicked")]
    [DefaultProperty("Indicators")]
    [Description("Radial gauge chart with one or more dials, colour stops and needle or arc pointers.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentChartControlDesigner))]
    public class FluentGaugeChart : FluentChartBase
    {
        private readonly FluentGaugeIndicatorCollection _indicators = new FluentGaugeIndicatorCollection();
        private readonly FluentGaugeStopCollection _colorStops = new FluentGaugeStopCollection();
        private double _startAngle = -210d;
        private double _endAngle = 30d;
        private FluentChartPointerType _pointerType = FluentChartPointerType.Needle;
        private int _splitCount = 10;
        private bool _showTicks = true;
        private bool _showSplitLines = true;
        private bool _showAxisLabel = true;
        private double _axisBandRatio = 0.16d;
        private double _axisBandInnerRatio = 0.75d;
        private bool _showValueText = true;
        private string _valueTextFormat = "{}";

        /// <summary>Creates the gauge chart and listens for indicator and stop collection changes.</summary>
        public FluentGaugeChart()
        {
            _indicators.Changed += OnCollectionChanged;
            _colorStops.Changed += OnCollectionChanged;
        }

        /// <summary>Dials drawn by the gauge; an empty collection draws the skeleton only.</summary>
        [Editor(typeof(WinformUi.Design.FluentChartGaugeIndicatorCollectionEditor), typeof(UITypeEditor))]
        [Category("Data")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Description("Dials drawn by the gauge; an empty collection draws the skeleton only.")]
        public FluentGaugeIndicatorCollection Indicators
        {
            get { return _indicators; }
        }

        /// <summary>Angle of the minimum value in degrees; -210 matches the 240-degree default dial.</summary>
        [Category("Fluent")]
        [DefaultValue(-210d)]
        [Description("Angle of the minimum value in degrees; -210 matches the 240-degree default dial.")]
        public double StartAngle
        {
            get { return _startAngle; }
            set
            {
                double wanted = ChartMath.Coerce(value, -210d, -360d, 359d);
                if (wanted > _endAngle - 1d)
                {
                    wanted = Math.Max(-360d, _endAngle - 1d);
                }

                if (Math.Abs(_startAngle - wanted) < 1e-12)
                {
                    return;
                }

                _startAngle = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Angle of the maximum value in degrees; must stay at least one degree past StartAngle.</summary>
        [Category("Fluent")]
        [DefaultValue(30d)]
        [Description("Angle of the maximum value in degrees; must stay at least one degree past StartAngle.")]
        public double EndAngle
        {
            get { return _endAngle; }
            set
            {
                double wanted = ChartMath.Coerce(value, 30d, -359d, 360d);
                if (wanted < _startAngle + 1d)
                {
                    wanted = Math.Min(360d, _startAngle + 1d);
                }

                if (Math.Abs(_endAngle - wanted) < 1e-12)
                {
                    return;
                }

                _endAngle = wanted;
                InvalidateChart();
            }
        }

        /// <summary>How the value is pointed at: needle, progress arc over the band, or nothing.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartPointerType.Needle)]
        [Description("How the value is pointed at: needle, progress arc over the band, or nothing.")]
        public FluentChartPointerType PointerType
        {
            get { return _pointerType; }
            set
            {
                if (_pointerType == value)
                {
                    return;
                }

                _pointerType = value;
                InvalidateChart();
            }
        }

        /// <summary>Target number of scale divisions, 2..60; the axis picks nice steps around it.</summary>
        [Category("Fluent")]
        [DefaultValue(10)]
        [Description("Target number of scale divisions, 2..60; the axis picks nice steps around it.")]
        public int SplitCount
        {
            get { return _splitCount; }
            set
            {
                int wanted = value < 2 ? 2 : (value > 60 ? 60 : value);
                if (_splitCount == wanted)
                {
                    return;
                }

                _splitCount = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Draws the minor ticks between split lines.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draws the minor ticks between split lines.")]
        public bool ShowTicks
        {
            get { return _showTicks; }
            set
            {
                if (_showTicks == value)
                {
                    return;
                }

                _showTicks = value;
                InvalidateChart();
            }
        }

        /// <summary>Draws radial split lines across the axis band.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draws radial split lines across the axis band.")]
        public bool ShowSplitLines
        {
            get { return _showSplitLines; }
            set
            {
                if (_showSplitLines == value)
                {
                    return;
                }

                _showSplitLines = value;
                InvalidateChart();
            }
        }

        /// <summary>Draws the numbers outside the axis band.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draws the numbers outside the axis band.")]
        public bool ShowAxisLabel
        {
            get { return _showAxisLabel; }
            set
            {
                if (_showAxisLabel == value)
                {
                    return;
                }

                _showAxisLabel = value;
                InvalidateChart();
            }
        }

        /// <summary>Thickness of the axis band as a fraction of the dial radius, 0.02..0.5.</summary>
        [Category("Fluent")]
        [DefaultValue(0.16d)]
        [Description("Thickness of the axis band as a fraction of the dial radius, 0.02..0.5.")]
        public double AxisBandRatio
        {
            get { return _axisBandRatio; }
            set
            {
                double wanted = ChartMath.Coerce(value, 0.16d, 0.02d, 0.5d);
                if (Math.Abs(_axisBandRatio - wanted) < 1e-12)
                {
                    return;
                }

                _axisBandRatio = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Inner edge of the axis band as a fraction of the dial radius, 0..0.98.</summary>
        [Category("Fluent")]
        [DefaultValue(0.75d)]
        [Description("Inner edge of the axis band as a fraction of the dial radius, 0..0.98.")]
        public double AxisBandInnerRatio
        {
            get { return _axisBandInnerRatio; }
            set
            {
                double wanted = ChartMath.Coerce(value, 0.75d, 0d, 0.98d);
                if (Math.Abs(_axisBandInnerRatio - wanted) < 1e-12)
                {
                    return;
                }

                _axisBandInnerRatio = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Draws the numeric readout in the centre of the dial.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draws the numeric readout in the centre of the dial.")]
        public bool ShowValueText
        {
            get { return _showValueText; }
            set
            {
                if (_showValueText == value)
                {
                    return;
                }

                _showValueText = value;
                InvalidateChart();
            }
        }

        /// <summary>String format template applied to the centre readout; <c>{}</c> is replaced by the number.</summary>
        [Category("Fluent")]
        [DefaultValue("{}")]
        [Description("String format template applied to the centre readout; {} is replaced by the number.")]
        public string ValueTextFormat
        {
            get { return _valueTextFormat; }
            set
            {
                string wanted = value ?? "{}";
                if (_valueTextFormat == wanted)
                {
                    return;
                }

                _valueTextFormat = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Colour stops along the axis band; offsets are sorted ascending before use.</summary>
        [Category("Fluent")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Editor(typeof(WinformUi.Design.FluentChartGaugeStopCollectionEditor), typeof(UITypeEditor))]
        [Description("Colour stops along the axis band; offsets are sorted ascending before use.")]
        public FluentGaugeStopCollection ColorStops
        {
            get { return _colorStops; }
        }

        internal override int LegendItemCountDefault
        {
            get { return 0; }
        }

        private void OnCollectionChanged(object sender, EventArgs e)
        {
            InvalidateChart();
        }

        // ---------------------------------------------------------------- layout

        private sealed class GaugeDial
        {
            public string Name;
            public double Min;
            public double Max;
            public double Value;
            public float Fraction;
            public float Angle;
            public float Radius;
            public Color Color;
            public double Step;
            public double[] Ticks;
            public bool HasValue;
        }

        private sealed class GaugeLayout : ChartLayout
        {
            public GaugeDial[] Dials;
            public PointF Center;
            public float BaseRadius;
            public float BandInner;
            public float BandOuter;
            public float StartAngle;
            public float EndAngle;
            public FluentGaugeStop[] Stops;
        }

        private static double DialMin(FluentGaugeIndicator ind)
        {
            double min = ind != null && ChartMath.IsFinite(ind.Minimum) ? ind.Minimum : 0d;
            return min;
        }

        private static double DialMax(FluentGaugeIndicator ind, double min)
        {
            double max = ind != null && ChartMath.IsFinite(ind.Maximum) ? ind.Maximum : 100d;
            if (max <= min)
            {
                max = min + Math.Max(1d, Math.Abs(min));
            }

            return max;
        }

        private List<FluentGaugeStop> ReadStops()
        {
            var list = new List<FluentGaugeStop>();
            for (int i = 0; i < _colorStops.Count; i++)
            {
                FluentGaugeStop stop = _colorStops[i];
                if (stop == null)
                {
                    continue;
                }

                list.Add(new FluentGaugeStop(ChartMath.Coerce(stop.Offset, 0d, 0d, 1d), stop.Color));
            }

            // stable insertion sort keeps equal offsets in declaration order
            for (int i = 1; i < list.Count; i++)
            {
                FluentGaugeStop current = list[i];
                int j = i - 1;
                while (j >= 0 && list[j].Offset > current.Offset)
                {
                    list[j + 1] = list[j];
                    j--;
                }

                list[j + 1] = current;
            }

            return list;
        }

        internal override ChartLayout BuildLayout(Graphics g, float width, float height, float scale)
        {
            var l = new GaugeLayout { Width = width, Height = height, Scale = scale };
            LayoutChrome(g, l, scale);
            l.Plot = l.Content;
            float minSide = FluentChartLimits.SquareMinSize * scale;
            if (l.Content.Width < minSide || l.Content.Height < minSide)
            {
                l.TooSmall = true;
                return l;
            }

            l.Center = new PointF(l.Content.X + l.Content.Width / 2f, l.Content.Y + l.Content.Height / 2f);
            l.BaseRadius = Math.Max(1f, Math.Min(l.Content.Width, l.Content.Height) / 2f - 16f * scale);
            l.StartAngle = (float)_startAngle;
            l.EndAngle = (float)_endAngle;
            l.Stops = ReadStops().ToArray();

            var dials = new List<GaugeDial>();
            int limit = Math.Min(FluentChartLimits.MaxSeries, _indicators.Count);
            for (int i = 0; i < limit; i++)
            {
                FluentGaugeIndicator ind = _indicators[i];
                double min = DialMin(ind);
                double max = DialMax(ind, min);
                double value = ind != null && ChartMath.IsFinite(ind.Value) ? ind.Value : double.NaN;
                double ratio = ind != null ? ChartMath.Coerce(ind.RadiusRatio, 1d, 0.2d, 1d) : 1d;
                float fraction = ChartMath.IsFinite(value) ? (float)Math.Max(0d, Math.Min(1d, (value - min) / (max - min))) : 0f;
                float radius = l.BaseRadius * (float)ratio;
                ChartNice nice = ChartMath.Nice(min, max, _splitCount);
                dials.Add(new GaugeDial
                {
                    Name = ind != null && !string.IsNullOrEmpty(ind.Name) ? ind.Name : Localized("读数 ", "Dial ") + (i + 1).ToString(CultureInfo.CurrentCulture),
                    Min = min,
                    Max = max,
                    Value = value,
                    Fraction = fraction,
                    Angle = l.StartAngle + (l.EndAngle - l.StartAngle) * fraction,
                    Radius = radius,
                    Color = ind != null && !ind.Color.IsEmpty ? ind.Color : SeriesColor(i),
                    Step = nice.Step,
                    Ticks = nice.Ticks,
                    HasValue = ChartMath.IsFinite(value)
                });
            }

            l.Dials = dials.ToArray();
            if (l.Dials.Length == 0)
            {
                l.BandInner = l.BaseRadius * (float)_axisBandInnerRatio;
                l.BandOuter = Math.Min(l.BaseRadius, l.BandInner + l.BaseRadius * (float)_axisBandRatio);
                var skeleton = new GaugeDial
                {
                    Name = Localized("表盘", "Dial"),
                    Min = 0d,
                    Max = 100d,
                    Value = double.NaN,
                    Fraction = 0f,
                    Angle = l.StartAngle,
                    Radius = l.BaseRadius,
                    Color = SeriesColor(0),
                    Step = 20d,
                    Ticks = ChartMath.Nice(0d, 100d, _splitCount).Ticks,
                    HasValue = false
                };
                l.Dials = new[] { skeleton };
            }

            GaugeDial primary = l.Dials[0];
            l.BandInner = primary.Radius * (float)_axisBandInnerRatio;
            float thickness = primary.Radius * (float)_axisBandRatio;
            if (l.BandInner + thickness > primary.Radius)
            {
                l.BandInner = Math.Max(0f, primary.Radius - thickness);
            }

            l.BandOuter = Math.Min(primary.Radius, l.BandInner + thickness);
            return l;
        }

        // ---------------------------------------------------------------- paint

        private static PointF Polar(PointF center, float radius, float angle)
        {
            double rad = angle * Math.PI / 180d;
            return new PointF(center.X + (float)Math.Cos(rad) * radius, center.Y + (float)Math.Sin(rad) * radius);
        }

        internal override void PaintChart(Graphics g, ChartLayout layout, float progress)
        {
            var l = (GaugeLayout)layout;
            FluentPalette p = Palette;
            Color surface = EffectiveSurface();
            float s = l.Scale;
            float t = ChartMath.ClampF(progress, 0f, 1f);
            float span = l.EndAngle - l.StartAngle;

            int labelDial = 0;
            for (int d = 1; d < l.Dials.Length; d++)
            {
                if (l.Dials[d].Radius > l.Dials[labelDial].Radius)
                {
                    labelDial = d;
                }
            }

            for (int d = 0; d < l.Dials.Length; d++)
            {
                GaugeDial dial = l.Dials[d];
                float inner = dial.Radius * (float)_axisBandInnerRatio;
                float thickness = dial.Radius * (float)_axisBandRatio;
                if (inner + thickness > dial.Radius)
                {
                    inner = Math.Max(0f, dial.Radius - thickness);
                }

                float outer = Math.Min(dial.Radius, inner + thickness);
                PaintBand(g, l, dial, inner, outer, surface, p, s);
                float tickOuter = inner + thickness * 0.34f;
                PaintScale(g, l, dial, inner, outer, tickOuter, p, s, d == labelDial);

                if (t <= 0f)
                {
                    continue;
                }

                float valueAngle = l.StartAngle + (dial.Angle - l.StartAngle) * t;
                Color color = AccentColor.Blend(dial.Color, surface);
                if (_pointerType == FluentChartPointerType.Needle)
                {
                    PaintNeedle(g, l, dial, inner, outer, valueAngle, color, p, s);
                }
                else if (_pointerType == FluentChartPointerType.Arc)
                {
                    float sweep = valueAngle - l.StartAngle;
                    if (Math.Abs(sweep) > 0.01f)
                    {
                        using (GraphicsPath path = ChartDraw.SectorPath(l.Center.X, l.Center.Y, outer, inner, l.StartAngle, sweep))
                        {
                            using (var brush = new SolidBrush(color))
                            {
                                g.FillPath(brush, path);
                            }
                        }
                    }

                    if (t >= 0.999f)
                    {
                        PointF hub = Polar(l.Center, (inner + outer) / 2f, valueAngle);
                        ChartDraw.FillSymbol(g, FluentChartSymbolKind.Circle, hub.X, hub.Y, Math.Max(2f * s, thickness * 0.18f), surface);
                    }
                }
            }

            if (t >= 0.999f && _showValueText)
            {
                PaintValueText(g, l, p, s);
            }
        }

        private void PaintBand(Graphics g, GaugeLayout l, GaugeDial dial, float inner, float outer, Color surface, FluentPalette p, float s)
        {
            float span = l.EndAngle - l.StartAngle;
            FluentGaugeStop[] stops = l.Stops;
            if (stops == null || stops.Length == 0)
            {
                Color neutral = AccentColor.Blend(p.ChartGridLine, surface);
                using (GraphicsPath band = ChartDraw.SectorPath(l.Center.X, l.Center.Y, outer, inner, l.StartAngle, span))
                using (var brush = new SolidBrush(neutral))
                {
                    g.FillPath(brush, band);
                }

                return;
            }

            float cursor = 0f;
            for (int i = 0; i < stops.Length; i++)
            {
                float from = (float)stops[i].Offset;
                float to = i + 1 < stops.Length ? (float)stops[i + 1].Offset : 1f;
                if (to <= from)
                {
                    continue;
                }

                Color color = stops[i].Color.IsEmpty ? p.ChartGridLine : AccentColor.Blend(stops[i].Color, surface);
                using (GraphicsPath seg = ChartDraw.SectorPath(l.Center.X, l.Center.Y, outer, inner, l.StartAngle + span * from, span * (to - from)))
                using (var brush = new SolidBrush(color))
                {
                    g.FillPath(brush, seg);
                }

                cursor = to;
            }

            if (cursor < 1f)
            {
                Color color = stops[stops.Length - 1].Color.IsEmpty ? p.ChartGridLine : AccentColor.Blend(stops[stops.Length - 1].Color, surface);
                using (GraphicsPath seg = ChartDraw.SectorPath(l.Center.X, l.Center.Y, outer, inner, l.StartAngle + span * cursor, span * (1f - cursor)))
                using (var brush = new SolidBrush(color))
                {
                    g.FillPath(brush, seg);
                }
            }
        }

        private void PaintScale(Graphics g, GaugeLayout l, GaugeDial dial, float inner, float outer, float tickOuter, FluentPalette p, float s, bool drawLabels)
        {
            double min = dial.Min;
            double max = dial.Max;
            double[] ticks = dial.Ticks;
            if (ticks == null || ticks.Length == 0)
            {
                return;
            }

            Color lineColor = p.ChartAxisText;
            using (var splitPen = new Pen(lineColor, Math.Max(1f, 1f * s)))
            using (var tickPen = new Pen(lineColor, Math.Max(1f, 1f * s)))
            {
                if (_showSplitLines)
                {
                    DrawSplit(g, l, dial, inner, outer, l.StartAngle, splitPen);
                    DrawSplit(g, l, dial, inner, outer, l.EndAngle, splitPen);
                }

                for (int i = 0; i < ticks.Length; i++)
                {
                    double v = ticks[i];
                    if (v < min - 1e-9d || v > max + 1e-9d)
                    {
                        continue;
                    }

                    float f = (float)((v - min) / (max - min));
                    float angle = l.StartAngle + (l.EndAngle - l.StartAngle) * f;
                    if (_showSplitLines && Math.Abs(angle - l.StartAngle) > 0.01f && Math.Abs(angle - l.EndAngle) > 0.01f)
                    {
                        DrawSplit(g, l, dial, inner, outer, angle, splitPen);
                    }

                    if (_showTicks && i + 1 < ticks.Length)
                    {
                        double next = ticks[i + 1];
                        if (next <= max + 1e-9d)
                        {
                            for (int k = 1; k < 5; k++)
                            {
                                double mv = v + (next - v) * k / 5d;
                                float mf = (float)((mv - min) / (max - min));
                                float ma = l.StartAngle + (l.EndAngle - l.StartAngle) * mf;
                                PointF a = Polar(l.Center, inner + (tickOuter - inner) * 0.55f, ma);
                                PointF b = Polar(l.Center, tickOuter, ma);
                                g.DrawLine(tickPen, a, b);
                            }
                        }
                    }
                }
            }

            if (!_showAxisLabel || !drawLabels)
            {
                return;
            }

            Font font = FluentTypography.Caption;
            var labels = new List<KeyValuePair<float, string>>();
            float maxLabelW = 0f;
            for (int i = 0; i < ticks.Length; i++)
            {
                double v = ticks[i];
                if (v < min - 1e-9d || v > max + 1e-9d)
                {
                    continue;
                }

                float f = (float)((v - min) / (max - min));
                float angle = l.StartAngle + (l.EndAngle - l.StartAngle) * f;
                string text = ChartMath.FormatValue(v, dial.Step, "{}");
                Size sz = Measure(g, text, font);
                if (sz.Width > maxLabelW)
                {
                    maxLabelW = sz.Width;
                }

                labels.Add(new KeyValuePair<float, string>(angle, text));
            }

            if (labels.Count == 0)
            {
                return;
            }

            float labelRadius = outer + 6f * s + Measure(g, "0", font).Height / 2f;
            float arcStep = (float)(Math.Abs(l.EndAngle - l.StartAngle) * Math.PI / 180d / Math.Max(1, ticks.Length - 1) * labelRadius);
            int stride = arcStep > 1f ? Math.Max(1, (int)Math.Ceiling((maxLabelW + 4f * s) / arcStep)) : 1;
            for (int i = 0; i < labels.Count; i++)
            {
                float angle = labels[i].Key;
                bool isEnd = i == 0 || i == labels.Count - 1;
                if (stride > 1 && !isEnd && i % stride != 0)
                {
                    continue;
                }

                string text = labels[i].Value;
                Size sz = Measure(g, text, font);
                PointF pos = Polar(l.Center, labelRadius, angle);
                float tx = pos.X - sz.Width / 2f;
                float ty = pos.Y - sz.Height / 2f;
                tx = Math.Max(0f, Math.Min(l.Width - sz.Width, tx));
                ty = Math.Max(0f, Math.Min(l.Height - sz.Height, ty));
                FluentGraphics.DrawText(g, text, font, p.ChartAxisText, new Point((int)Math.Round(tx), (int)Math.Round(ty)));
            }
        }

        private void DrawSplit(Graphics g, GaugeLayout l, GaugeDial dial, float inner, float outer, float angle, Pen pen)
        {
            PointF a = Polar(l.Center, inner, angle);
            PointF b = Polar(l.Center, outer, angle);
            g.DrawLine(pen, a, b);
        }

        private void PaintNeedle(Graphics g, GaugeLayout l, GaugeDial dial, float inner, float outer, float angle, Color color, FluentPalette p, float s)
        {
            PointF tip = Polar(l.Center, Math.Max(inner + (outer - inner) * 0.5f, dial.Radius * 0.86f), angle);
            double rad = angle * Math.PI / 180d;
            float halfBase = 3.2f * s;
            float nx = -(float)Math.Sin(rad);
            float ny = (float)Math.Cos(rad);
            PointF baseA = new PointF(l.Center.X + nx * halfBase, l.Center.Y + ny * halfBase);
            PointF baseB = new PointF(l.Center.X - nx * halfBase, l.Center.Y - ny * halfBase);
            using (var brush = new SolidBrush(color))
            {
                g.FillPolygon(brush, new[] { tip, baseA, baseB });
            }

            ChartDraw.FillSymbol(g, FluentChartSymbolKind.Circle, l.Center.X, l.Center.Y, Math.Max(3f * s, 4.5f * s), color);
            ChartDraw.FillSymbol(g, FluentChartSymbolKind.Circle, l.Center.X, l.Center.Y, Math.Max(1.5f * s, 2f * s), p.TextFillInverse);
        }

        private void PaintValueText(Graphics g, GaugeLayout l, FluentPalette p, float s)
        {
            GaugeDial primary = l.Dials[0];
            if (!primary.HasValue)
            {
                return;
            }

            string text = ChartMath.FormatValue(primary.Value, primary.Step, _valueTextFormat);
            Font font = FluentTypography.BodyStrong;
            Size sz = Measure(g, text, font);
            float y = l.Center.Y + l.BaseRadius * 0.3f;
            float tx = l.Center.X - sz.Width / 2f;
            float ty = y - sz.Height / 2f;
            tx = Math.Max(0f, Math.Min(l.Width - sz.Width, tx));
            ty = Math.Max(0f, Math.Min(l.Height - sz.Height, ty));
            FluentGraphics.DrawText(g, text, font, p.TextFillPrimary, new Point((int)Math.Round(tx), (int)Math.Round(ty)));
        }

        // ---------------------------------------------------------------- hit, tooltip, summary

        internal override ChartHit HitTestCore(PointF point, ChartLayout layout)
        {
            var l = layout as GaugeLayout;
            if (l == null || l.Dials == null || l.Dials.Length == 0 || l.Dials[0] == null)
            {
                return new ChartHit();
            }

            float dx = point.X - l.Center.X;
            float dy = point.Y - l.Center.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            double reach = l.BaseRadius + 4f * l.Scale;
            if (dist > reach || point.X < 0f || point.Y < 0f || point.X > l.Width || point.Y > l.Height)
            {
                return new ChartHit();
            }

            bool hasValue = false;
            for (int i = 0; i < l.Dials.Length; i++)
            {
                if (l.Dials[i].HasValue)
                {
                    hasValue = true;
                    break;
                }
            }

            if (!hasValue)
            {
                return new ChartHit();
            }

            int best = 0;
            for (int i = 0; i < l.Dials.Length; i++)
            {
                if (l.Dials[i].HasValue)
                {
                    best = i;
                    break;
                }
            }

            return new ChartHit { SeriesIndex = 0, PointIndex = best, SlotIndex = best };
        }

        internal override int SelectionSlotCount(ChartLayout layout)
        {
            var l = layout as GaugeLayout;
            if (l == null || l.Dials == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < l.Dials.Length; i++)
            {
                if (l.Dials[i].HasValue)
                {
                    count++;
                }
            }

            return count;
        }

        internal override ChartHit HitForSlot(ChartLayout layout, int slot)
        {
            var l = layout as GaugeLayout;
            if (l == null || l.Dials == null || slot < 0)
            {
                return new ChartHit();
            }

            int seen = -1;
            for (int i = 0; i < l.Dials.Length; i++)
            {
                if (!l.Dials[i].HasValue)
                {
                    continue;
                }

                seen++;
                if (seen == slot)
                {
                    return new ChartHit { SeriesIndex = 0, PointIndex = i, SlotIndex = i };
                }
            }

            return new ChartHit();
        }

        internal override FluentChartPointEventArgs DescribeHit(ChartHit hit, ChartLayout layout)
        {
            FluentChartPointEventArgs args = base.DescribeHit(hit, layout);
            var l = layout as GaugeLayout;
            if (l == null || hit == null || l.Dials == null || hit.PointIndex < 0 || hit.PointIndex >= l.Dials.Length)
            {
                return args;
            }

            GaugeDial dial = l.Dials[hit.PointIndex];
            args.SeriesName = dial.Name;
            args.X = hit.PointIndex;
            args.Y = dial.Value;
            args.Label = dial.Name;
            return args;
        }

        internal override List<ChartToolTipLine> BuildToolTip(ChartHit hit, ChartLayout layout)
        {
            var l = layout as GaugeLayout;
            if (l == null || hit == null || l.Dials == null || hit.PointIndex < 0 || hit.PointIndex >= l.Dials.Length)
            {
                return null;
            }

            GaugeDial dial = l.Dials[hit.PointIndex];
            if (!dial.HasValue)
            {
                return null;
            }

            var lines = new List<ChartToolTipLine>();
            lines.Add(new ChartToolTipLine(dial.Name, true));
            Color swatch = AccentColor.Blend(dial.Color, EffectiveSurface());
            lines.Add(new ChartToolTipLine(swatch,
                dial.Name + " = " + ChartMath.FormatValue(dial.Value, dial.Step, "{}") + " / " + ChartMath.FormatValue(dial.Max, dial.Step, "{}")));
            return lines;
        }

        /// <summary>One-line spoken summary: each dial value against its range.</summary>
        public override string GetAccessibleSummary()
        {
            if (_indicators.Count == 0)
            {
                return Localized("空表盘，暂无数据", "Empty dial, no data");
            }

            string parts = string.Empty;
            int limit = Math.Min(FluentChartLimits.MaxSeries, _indicators.Count);
            int count = 0;
            for (int i = 0; i < limit; i++)
            {
                FluentGaugeIndicator ind = _indicators[i];
                if (ind == null || !ChartMath.IsFinite(ind.Value))
                {
                    continue;
                }

                double min = DialMin(ind);
                double max = DialMax(ind, min);
                string name = !string.IsNullOrEmpty(ind.Name) ? ind.Name : Localized("读数 ", "Dial ") + (i + 1).ToString(CultureInfo.CurrentCulture);
                string piece = name + "=" + CompactNumber(ind.Value) + "/" + CompactNumber(max);
                parts += count == 0 ? piece : Localized("、", ", ") + piece;
                count++;
            }

            if (count == 0)
            {
                return Localized("空表盘，暂无数据", "Empty dial, no data");
            }

            return parts;
        }

        internal void ApplyDemoData()
        {
            _indicators.Clear();
            _indicators.Add(new FluentGaugeIndicator("CPU", 62d)
            {
                Minimum = 0d,
                Maximum = 100d,
                Color = SeriesColor(0)
            });
            _indicators.Add(new FluentGaugeIndicator(Localized("内存", "Memory"), 38d)
            {
                Minimum = 0d,
                Maximum = 100d,
                Color = SeriesColor(1),
                RadiusRatio = 0.72d
            });
            _colorStops.Clear();
            _colorStops.Add(new FluentGaugeStop(0d, SeriesColor(1)));
            _colorStops.Add(new FluentGaugeStop(0.6d, SeriesColor(2)));
            _colorStops.Add(new FluentGaugeStop(0.85d, SeriesColor(5)));
            ValueTextFormat = "{0}%";
            RefreshData();
        }
    }
}

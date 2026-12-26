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
    /// Pie and doughnut chart: equal or value-proportional angles, optional value-proportional radius,
    /// per-slice legend toggling, centre readout inside a hole and outside / inside labels.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PointClicked")]
    [DefaultProperty("ItemsSource")]
    [Description("Pie and doughnut chart with equal or value sizing, exploded slices and labels.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentChartControlDesigner))]
    public class FluentPieChart : FluentChartBase
    {
        private double _innerRadiusRatio;
        private double _startAngle = -90d;
        private double _sectorGapDegrees;
        private FluentChartSectorSizing _sectorSizing = FluentChartSectorSizing.EqualAngle;
        private double _explodeRatio;
        private FluentChartLabelStyle _labelStyle = FluentChartLabelStyle.Outside;
        private bool _showPercentLabel = true;
        private bool _showValueLabel;
        private string _centerText = string.Empty;
        private string _centerValue = string.Empty;
        private readonly HashSet<int> _hidden = new HashSet<int>();
        private int _sliceCount;

        /// <summary>Hole radius relative to the outer radius: 0 is a pie, 0.6 a doughnut; 0..0.95.</summary>
        [Category("Fluent")]
        [DefaultValue(0d)]
        [Description("Hole radius relative to the outer radius: 0 is a pie, 0.6 a doughnut; 0..0.95.")]
        public double InnerRadiusRatio
        {
            get { return _innerRadiusRatio; }
            set
            {
                double wanted = ChartMath.Coerce(value, 0d, 0d, 0.95d);
                if (Math.Abs(_innerRadiusRatio - wanted) < 1e-12)
                {
                    return;
                }

                _innerRadiusRatio = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Angle of the first sector in degrees; -90 starts at 12 o'clock and sweeps clockwise.</summary>
        [Category("Fluent")]
        [DefaultValue(-90d)]
        [Description("Angle of the first sector in degrees; -90 starts at 12 o'clock and sweeps clockwise.")]
        public double StartAngle
        {
            get { return _startAngle; }
            set
            {
                double wanted = ChartMath.Coerce(value, -90d, -360d, 360d);
                if (Math.Abs(_startAngle - wanted) < 1e-12)
                {
                    return;
                }

                _startAngle = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Gap between neighbouring sectors in degrees, 0..10; zero-value slices take no gap.</summary>
        [Category("Fluent")]
        [DefaultValue(0d)]
        [Description("Gap between neighbouring sectors in degrees, 0..10; zero-value slices take no gap.")]
        public double SectorGapDegrees
        {
            get { return _sectorGapDegrees; }
            set
            {
                double wanted = ChartMath.Coerce(value, 0d, 0d, 10d);
                if (Math.Abs(_sectorGapDegrees - wanted) < 1e-12)
                {
                    return;
                }

                _sectorGapDegrees = wanted;
                InvalidateChart();
            }
        }

        /// <summary>How slice values turn into sectors: equal angles, value-proportional angles or equal angles with proportional radius.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartSectorSizing.EqualAngle)]
        [Description("How slice values turn into sectors: equal angles, value-proportional angles or equal angles with proportional radius.")]
        public FluentChartSectorSizing SectorSizing
        {
            get { return _sectorSizing; }
            set
            {
                if (_sectorSizing == value)
                {
                    return;
                }

                _sectorSizing = value;
                InvalidateChart();
            }
        }

        /// <summary>Outward shift of the hovered sector relative to the outer radius, 0..0.2.</summary>
        [Category("Fluent")]
        [DefaultValue(0d)]
        [Description("Outward shift of the hovered sector relative to the outer radius, 0..0.2.")]
        public double ExplodeRatio
        {
            get { return _explodeRatio; }
            set
            {
                double wanted = ChartMath.Coerce(value, 0d, 0d, 0.2d);
                if (Math.Abs(_explodeRatio - wanted) < 1e-12)
                {
                    return;
                }

                _explodeRatio = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Where labels go; outside labels fall back to inside and then disappear when the sector cannot hold them.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartLabelStyle.Outside)]
        [Description("Where labels go; outside labels fall back to inside and then disappear when the sector cannot hold them.")]
        public FluentChartLabelStyle LabelStyle
        {
            get { return _labelStyle; }
            set
            {
                if (_labelStyle == value)
                {
                    return;
                }

                _labelStyle = value;
                InvalidateChart();
            }
        }

        /// <summary>Adds the share of the visible total to each slice label.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Adds the share of the visible total to each slice label.")]
        public bool ShowPercentLabel
        {
            get { return _showPercentLabel; }
            set
            {
                if (_showPercentLabel == value)
                {
                    return;
                }

                _showPercentLabel = value;
                InvalidateChart();
            }
        }

        /// <summary>Adds the raw value to each slice label.</summary>
        [Category("Fluent")]
        [DefaultValue(false)]
        [Description("Adds the raw value to each slice label.")]
        public bool ShowValueLabel
        {
            get { return _showValueLabel; }
            set
            {
                if (_showValueLabel == value)
                {
                    return;
                }

                _showValueLabel = value;
                InvalidateChart();
            }
        }

        /// <summary>Text drawn in the centre of the hole when InnerRadiusRatio is above zero.</summary>
        [Category("Fluent")]
        [DefaultValue("")]
        [Localizable(true)]
        [Description("Text drawn in the centre of the hole when InnerRadiusRatio is above zero.")]
        public string CenterText
        {
            get { return _centerText; }
            set
            {
                string wanted = value ?? string.Empty;
                if (_centerText == wanted)
                {
                    return;
                }

                _centerText = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Second centre line drawn below CenterText when InnerRadiusRatio is above zero.</summary>
        [Category("Fluent")]
        [DefaultValue("")]
        [Localizable(true)]
        [Description("Second centre line drawn below CenterText when InnerRadiusRatio is above zero.")]
        public string CenterValue
        {
            get { return _centerValue; }
            set
            {
                string wanted = value ?? string.Empty;
                if (_centerValue == wanted)
                {
                    return;
                }

                _centerValue = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Sum of the visible slice values; hidden slices and non-positive values do not count.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("Sum of the visible slice values; hidden slices and non-positive values do not count.")]
        public double TotalValue
        {
            get
            {
                SeriesPoints pts = ReadTopSeries(FluentChartLimits.MaxCategoryCount);
                double total = 0d;
                for (int i = 0; i < pts.Count; i++)
                {
                    double v = pts.Values[i];
                    if (ChartMath.IsFinite(v) && v > 0d && !_hidden.Contains(i))
                    {
                        total += v;
                    }
                }

                return total;
            }
        }

        internal override int LegendItemCountDefault
        {
            get { return _sliceCount; }
        }

        internal override FluentChartLegendPosition LegendPositionDefault
        {
            get { return FluentChartLegendPosition.Right; }
        }

        // ---------------------------------------------------------------- layout

        private sealed class PieSlice
        {
            public int Index;
            public string Label;
            public double Value;
            public Color Color;
            public bool Valid;
            public bool Drawn;
            public float StartAngle;
            public float SpanAngle;
            public float SweepAngle;
            public float OuterRadius;
            public float InnerRadius;
        }

        private sealed class PieLayout : ChartLayout
        {
            public PieSlice[] Slices;
            public List<PieSlice> Drawn = new List<PieSlice>();
            public PointF Center;
            public float Radius;
            public double Total;
        }

        private static string SliceLabel(SeriesPoints pts, int index)
        {
            if (pts.Labels != null && index < pts.Labels.Length && !string.IsNullOrEmpty(pts.Labels[index]))
            {
                return pts.Labels[index];
            }

            return "#" + (index + 1).ToString(CultureInfo.CurrentCulture);
        }

        internal override ChartLayout BuildLayout(Graphics g, float width, float height, float scale)
        {
            var l = new PieLayout { Width = width, Height = height, Scale = scale };
            SeriesPoints pts = ReadTopSeries(FluentChartLimits.MaxCategoryCount);
            int n = pts.Count;
            if (n != _sliceCount)
            {
                _hidden.Clear();
                _sliceCount = n;
            }

            l.Slices = new PieSlice[n];
            double total = 0d;
            double maxValue = 0d;
            int active = 0;
            for (int i = 0; i < n; i++)
            {
                double v = pts.Values[i];
                string label = SliceLabel(pts, i);
                Color color = SeriesColor(i);
                bool valid = ChartMath.IsFinite(v) && v > 0d;
                bool drawn = valid && !_hidden.Contains(i);
                l.Slices[i] = new PieSlice
                {
                    Index = i,
                    Label = label,
                    Value = valid ? v : double.NaN,
                    Color = color,
                    Valid = valid,
                    Drawn = drawn
                };
                l.LegendItems.Add(new ChartLegendItem
                {
                    Text = label,
                    Color = color,
                    Visible = drawn,
                    Interactive = true,
                    Index = i
                });
                if (drawn)
                {
                    active++;
                    total += v;
                    if (v > maxValue)
                    {
                        maxValue = v;
                    }
                }
            }

            LayoutChrome(g, l, scale);
            l.Plot = l.Content;
            float minSide = FluentChartLimits.SquareMinSize * scale;
            if (l.Content.Width < minSide || l.Content.Height < minSide)
            {
                l.TooSmall = true;
                return l;
            }

            if (active == 0 || total <= 0d || maxValue <= 0d)
            {
                l.Empty = true;
                return l;
            }

            float side = Math.Min(l.Content.Width, l.Content.Height);
            float labelPad = _labelStyle == FluentChartLabelStyle.Outside ? Math.Min(side * 0.16f, 36f * scale) : 4f * scale;
            float radius = Math.Max(1f, side / 2f - labelPad);
            l.Radius = radius;
            l.Center = new PointF(l.Content.X + l.Content.Width / 2f, l.Content.Y + l.Content.Height / 2f);
            l.Total = total;

            float innerBase = radius * (float)_innerRadiusRatio;
            float gap = (float)_sectorGapDegrees;
            float pos = (float)_startAngle;
            for (int i = 0; i < n; i++)
            {
                PieSlice s = l.Slices[i];
                if (!s.Drawn)
                {
                    continue;
                }

                float span;
                if (_sectorSizing == FluentChartSectorSizing.ValueAngle)
                {
                    span = (float)(s.Value / total * 360d);
                }
                else
                {
                    span = 360f / active;
                }

                float outer = radius;
                if (_sectorSizing == FluentChartSectorSizing.ValueRadius)
                {
                    float ratio = (float)(s.Value / maxValue);
                    outer = radius * (0.15f + 0.85f * ratio);
                }

                float inner = innerBase;
                if (_sectorSizing == FluentChartSectorSizing.ValueRadius && innerBase > 0f)
                {
                    inner = Math.Min(outer - 1f * scale, innerBase);
                }

                if (outer <= inner)
                {
                    outer = inner + 1f * scale;
                }

                s.StartAngle = pos;
                s.SpanAngle = span;
                s.SweepAngle = span > gap ? Math.Max(0.01f, span - gap) : span;
                s.OuterRadius = outer;
                s.InnerRadius = inner;
                pos += span;
                l.Drawn.Add(s);
            }

            return l;
        }

        private void ToggleSlice(int index, PieLayout l)
        {
            if (!_hidden.Remove(index))
            {
                _hidden.Add(index);
            }

            PieSlice s = l != null && l.Slices != null && index >= 0 && index < l.Slices.Length ? l.Slices[index] : null;
            RaiseSeriesVisibility(index, s != null ? s.Label : index.ToString(CultureInfo.CurrentCulture), !_hidden.Contains(index));
        }

        internal override void ToggleLegendItem(int index, ChartLayout layout)
        {
            ToggleSlice(index, layout as PieLayout);
        }

        // ---------------------------------------------------------------- paint

        internal override void PaintChart(Graphics g, ChartLayout layout, float progress)
        {
            var l = (PieLayout)layout;
            FluentPalette p = Palette;
            Color surface = EffectiveSurface();
            float s = l.Scale;
            float t = ChartMath.ClampF(progress, 0f, 1f);
            ChartHit active = ActiveHit;
            int hoverSlice = active != null && !active.IsEmpty ? active.PointIndex : -1;
            float explode = (float)_explodeRatio * l.Radius * t;
            for (int i = 0; i < l.Drawn.Count; i++)
            {
                PieSlice slice = l.Drawn[i];
                float sweep = slice.SweepAngle * t;
                if (sweep <= 0.001f)
                {
                    continue;
                }

                float cx = l.Center.X;
                float cy = l.Center.Y;
                if (slice.Index == hoverSlice && explode > 0f)
                {
                    double mid = (slice.StartAngle + slice.SweepAngle / 2f) * Math.PI / 180d;
                    cx += (float)Math.Cos(mid) * explode;
                    cy += (float)Math.Sin(mid) * explode;
                }

                Color color = AccentColor.Blend(slice.Color, surface);
                using (GraphicsPath path = ChartDraw.SectorPath(cx, cy, slice.OuterRadius, slice.InnerRadius, slice.StartAngle, sweep))
                {
                    using (var brush = new SolidBrush(color))
                    {
                        g.FillPath(brush, path);
                    }

                    if (slice.Index == hoverSlice && ShowHoverVisual)
                    {
                        using (var pen = new Pen(p.TextFillPrimary, Math.Max(1f, 1.25f * s)))
                        {
                            g.DrawPath(pen, path);
                        }
                    }
                }
            }

            if (t < 0.999f)
            {
                return;
            }

            PaintLabels(g, l, p, surface, s, hoverSlice, explode);
            if (_innerRadiusRatio > 0d)
            {
                PaintCenter(g, l, p, s);
            }
        }

        private void PaintCenter(Graphics g, PieLayout l, FluentPalette p, float s)
        {
            if (string.IsNullOrEmpty(_centerText) && string.IsNullOrEmpty(_centerValue))
            {
                return;
            }

            float radius = l.Radius * (float)_innerRadiusRatio;
            Font strong = FluentTypography.BodyStrong;
            Font caption = FluentTypography.Caption;
            Size textSize = Measure(g, _centerText, strong);
            Size valueSize = Measure(g, _centerValue, caption);
            float total = textSize.Height + (string.IsNullOrEmpty(_centerValue) ? 0f : valueSize.Height + 2f * s);
            float y = l.Center.Y - total / 2f;
            float maxW = radius * 1.7f;
            if (textSize.Width > maxW || valueSize.Width > maxW)
            {
                return;
            }

            if (!string.IsNullOrEmpty(_centerText))
            {
                FluentGraphics.DrawText(g, _centerText, strong, p.TextFillPrimary, new Point((int)Math.Round(l.Center.X - textSize.Width / 2f), (int)Math.Round(y)));
                y += textSize.Height + 2f * s;
            }

            if (!string.IsNullOrEmpty(_centerValue))
            {
                FluentGraphics.DrawText(g, _centerValue, caption, p.ChartAxisText, new Point((int)Math.Round(l.Center.X - valueSize.Width / 2f), (int)Math.Round(y)));
            }
        }

        private string LabelText(PieSlice slice, double total)
        {
            string text = slice.Label;
            if (_showPercentLabel && total > 0d)
            {
                double pct = slice.Value / total * 100d;
                text += " " + pct.ToString("0.#", CultureInfo.CurrentCulture) + "%";
            }

            if (_showValueLabel)
            {
                text += " " + CompactNumber(slice.Value);
            }

            return text;
        }

        private void PaintLabels(Graphics g, PieLayout l, FluentPalette p, Color surface, float s, int hoverSlice, float explode)
        {
            if (_labelStyle == FluentChartLabelStyle.None)
            {
                return;
            }

            Font font = FluentTypography.Caption;
            for (int i = 0; i < l.Drawn.Count; i++)
            {
                PieSlice slice = l.Drawn[i];
                string text = LabelText(slice, l.Total);
                Size sz = Measure(g, text, font);
                float cx = l.Center.X;
                float cy = l.Center.Y;
                if (slice.Index == hoverSlice && explode > 0f)
                {
                    double m = (slice.StartAngle + slice.SweepAngle / 2f) * Math.PI / 180d;
                    cx += (float)Math.Cos(m) * explode;
                    cy += (float)Math.Sin(m) * explode;
                }

                double mid = (slice.StartAngle + slice.SweepAngle / 2f) * Math.PI / 180d;
                double cos = Math.Cos(mid);
                double sin = Math.Sin(mid);
                if (_labelStyle == FluentChartLabelStyle.Outside)
                {
                    float r0 = slice.OuterRadius + 2f * s;
                    float r1 = slice.OuterRadius + 8f * s;
                    float x1 = cx + (float)cos * r1;
                    float y1 = cy + (float)sin * r1;
                    float lx = cos >= 0d ? x1 + 2f * s : x1 - sz.Width - 2f * s;
                    float ly = y1 - sz.Height / 2f;
                    bool fits = lx >= 0f && ly >= 0f && lx + sz.Width <= l.Width && ly + sz.Height <= l.Height;
                    if (fits)
                    {
                        using (var pen = new Pen(AccentColor.Blend(slice.Color, surface), Math.Max(1f, 1f * s)))
                        {
                            g.DrawLine(pen, cx + (float)cos * r0, cy + (float)sin * r0, x1, y1);
                        }

                        FluentGraphics.DrawText(g, text, font, p.TextFillPrimary, new Point((int)Math.Round(lx), (int)Math.Round(ly)));
                        continue;
                    }
                }

                if (TryInside(slice, sz, s))
                {
                    float rm = slice.InnerRadius + (slice.OuterRadius - slice.InnerRadius) * 0.6f;
                    float tx = cx + (float)cos * rm - sz.Width / 2f;
                    float ty = cy + (float)sin * rm - sz.Height / 2f;
                    Color bg = AccentColor.Blend(slice.Color, surface);
                    Color ink = ChartMath.InkFor(p, bg);
                    FluentGraphics.DrawText(g, text, font, ink, new Point((int)Math.Round(tx), (int)Math.Round(ty)));
                }
            }
        }

        private static bool TryInside(PieSlice slice, Size text, float s)
        {
            if (slice.SweepAngle < 12f)
            {
                return false;
            }

            float thickness = slice.OuterRadius - slice.InnerRadius;
            if (thickness < 12f * s)
            {
                return false;
            }

            float midRadius = slice.InnerRadius + thickness * 0.6f;
            double half = slice.SweepAngle * 0.5d * Math.PI / 180d;
            float chord = (float)(2d * midRadius * Math.Sin(Math.Min(Math.PI / 2d, half)));
            return text.Width <= chord * 0.9f && text.Height <= thickness * 0.9f;
        }

        // ---------------------------------------------------------------- hit, tooltip, summary

        internal override ChartHit HitTestCore(PointF point, ChartLayout layout)
        {
            var l = layout as PieLayout;
            if (l == null || l.Drawn.Count == 0)
            {
                return new ChartHit();
            }

            float dx = point.X - l.Center.X;
            float dy = point.Y - l.Center.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            float pad = 2f * l.Scale;
            double angle = Math.Atan2(dy, dx) * 180d / Math.PI;
            double relStart = ((angle - _startAngle) % 360d + 360d) % 360d;
            double rel = relStart;
            for (int i = 0; i < l.Drawn.Count; i++)
            {
                PieSlice slice = l.Drawn[i];
                if (dist < slice.InnerRadius - pad || dist > slice.OuterRadius + pad)
                {
                    continue;
                }

                double from = ((slice.StartAngle - _startAngle) % 360d + 360d) % 360d;
                double to = from + slice.SpanAngle;
                double cursor = rel;
                if (cursor + 360d >= from && cursor + 360d <= to)
                {
                    cursor += 360d;
                }

                if (cursor >= from && cursor <= to)
                {
                    return new ChartHit { SeriesIndex = 0, PointIndex = slice.Index, SlotIndex = slice.Index };
                }
            }

            return new ChartHit();
        }

        internal override int SelectionSlotCount(ChartLayout layout)
        {
            var l = layout as PieLayout;
            return l == null || l.Slices == null ? 0 : l.Slices.Length;
        }

        internal override ChartHit HitForSlot(ChartLayout layout, int slot)
        {
            var l = layout as PieLayout;
            if (l == null || l.Slices == null || slot < 0 || slot >= l.Slices.Length || !l.Slices[slot].Drawn)
            {
                return new ChartHit();
            }

            return new ChartHit { SeriesIndex = 0, PointIndex = slot, SlotIndex = slot };
        }

        private PieSlice SliceAt(PieLayout l, int index)
        {
            if (l == null || l.Slices == null || index < 0 || index >= l.Slices.Length)
            {
                return null;
            }

            return l.Slices[index];
        }

        internal override FluentChartPointEventArgs DescribeHit(ChartHit hit, ChartLayout layout)
        {
            FluentChartPointEventArgs args = base.DescribeHit(hit, layout);
            var l = layout as PieLayout;
            PieSlice slice = l != null && hit != null ? SliceAt(l, hit.PointIndex) : null;
            if (slice == null)
            {
                return args;
            }

            args.SeriesName = slice.Label;
            args.X = slice.Index;
            args.Y = slice.Value;
            args.Label = slice.Label;
            return args;
        }

        internal override List<ChartToolTipLine> BuildToolTip(ChartHit hit, ChartLayout layout)
        {
            var l = layout as PieLayout;
            PieSlice slice = l != null && hit != null ? SliceAt(l, hit.PointIndex) : null;
            if (slice == null || !slice.Valid)
            {
                return null;
            }

            var lines = new List<ChartToolTipLine>();
            lines.Add(new ChartToolTipLine(slice.Label, true));
            double pct = l.Total > 0d ? slice.Value / l.Total * 100d : 0d;
            lines.Add(new ChartToolTipLine(AccentColor.Blend(slice.Color, EffectiveSurface()),
                Localized("值 = ", "Value = ") + CompactNumber(slice.Value)
                + " (" + pct.ToString("0.#", CultureInfo.CurrentCulture) + "%)"));
            return lines;
        }

        /// <summary>One-line spoken summary: the three largest visible slices with their share.</summary>
        public override string GetAccessibleSummary()
        {
            SeriesPoints pts = ReadTopSeries(FluentChartLimits.MaxCategoryCount);
            var visible = new List<KeyValuePair<int, double>>();
            double total = 0d;
            for (int i = 0; i < pts.Count; i++)
            {
                double v = pts.Values[i];
                if (ChartMath.IsFinite(v) && v > 0d && !_hidden.Contains(i))
                {
                    visible.Add(new KeyValuePair<int, double>(i, v));
                    total += v;
                }
            }

            if (visible.Count == 0 || total <= 0d)
            {
                return Localized("0 个可见扇区，暂无数据", "0 visible slices, no data");
            }

            visible.Sort(delegate (KeyValuePair<int, double> a, KeyValuePair<int, double> b)
            {
                int cmp = b.Value.CompareTo(a.Value);
                return cmp != 0 ? cmp : a.Key.CompareTo(b.Key);
            });
            int take = Math.Min(3, visible.Count);
            string parts = string.Empty;
            for (int i = 0; i < take; i++)
            {
                int index = visible[i].Key;
                double value = visible[i].Value;
                double pct = value / total * 100d;
                string piece = SliceLabel(pts, index) + "=" + CompactNumber(value) + " (" + pct.ToString("0.#", CultureInfo.CurrentCulture) + "%)";
                parts += i == 0 ? piece : Localized("、", ", ") + piece;
            }

            return Localized(
                visible.Count + " 个可见扇区，前 " + take + " 大：" + parts,
                visible.Count + " visible slices, top " + take + ": " + parts);
        }

        private sealed class DemoItem
        {
            public string Name { get; set; }

            public double Value { get; set; }
        }

        internal void ApplyDemoData()
        {
            var items = new List<DemoItem>
            {
                new DemoItem { Name = Localized("桌面端", "Desktop"), Value = 420 },
                new DemoItem { Name = Localized("移动端", "Mobile"), Value = 310 },
                new DemoItem { Name = Localized("平板", "Tablet"), Value = 140 },
                new DemoItem { Name = Localized("其他", "Other"), Value = 70 }
            };
            ItemsSource = items;
            ValuePath = "Value";
            LabelPath = "Name";
            InnerRadiusRatio = 0.55d;
            RefreshData();
        }
    }
}

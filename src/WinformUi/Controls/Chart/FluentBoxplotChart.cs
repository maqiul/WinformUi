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
    /// Box-and-whisker plot: pre-computed five-number summaries or raw samples grouped into one box,
    /// Tukey fences with outlier dots, an optional mean diamond and the shared zoom window.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PointClicked")]
    [DefaultProperty("BoxSeries")]
    [Description("Box and whisker chart with quartiles, mean markers and outliers.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentChartControlDesigner))]
    public class FluentBoxplotChart : FluentChartZoomBase
    {
        private FluentChartBoxSeries _boxSeries;
        private double _whiskerRatio = 1.5d;
        private FluentChartQuartileMethod _quartileMethod = FluentChartQuartileMethod.Inclusive;
        private double _capWidthRatio = 0.5d;
        private bool _showOutliers = true;
        private double _outlierRadius = 2.5d;
        private bool _meanMarker;

        /// <summary>Five-number series; when null the top-level ItemsSource and ValuePath are turned into one computed box.</summary>
        [Category("Data")]
        [DefaultValue(null)]
        [Description("Five-number series; when null the top-level ItemsSource and ValuePath are turned into one computed box.")]
        public FluentChartBoxSeries BoxSeries
        {
            get { return _boxSeries; }
            set
            {
                if (ReferenceEquals(_boxSeries, value))
                {
                    return;
                }

                _boxSeries = value;
                InvalidateChart();
            }
        }

        /// <summary>Tukey fence multiplier of the interquartile range, 0..3.</summary>
        [Category("Fluent")]
        [DefaultValue(1.5d)]
        [Description("Tukey fence multiplier of the interquartile range, 0..3.")]
        public double WhiskerRatio
        {
            get { return _whiskerRatio; }
            set
            {
                double wanted = ChartMath.Coerce(value, 1.5d, 0d, 3d);
                if (Math.Abs(_whiskerRatio - wanted) < 1e-12)
                {
                    return;
                }

                _whiskerRatio = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Quartile interpolation rule; Inclusive is linear type 7, Exclusive is type 6.</summary>
        [Category("Data")]
        [DefaultValue(FluentChartQuartileMethod.Inclusive)]
        [Description("Quartile interpolation rule; Inclusive is linear type 7, Exclusive is type 6.")]
        public FluentChartQuartileMethod QuartileMethod
        {
            get { return _quartileMethod; }
            set
            {
                if (_quartileMethod == value)
                {
                    return;
                }

                _quartileMethod = value;
                InvalidateChart();
            }
        }

        /// <summary>Width of the whisker caps relative to the box width, 0..1.</summary>
        [Category("Fluent")]
        [DefaultValue(0.5d)]
        [Description("Width of the whisker caps relative to the box width, 0..1.")]
        public double CapWidthRatio
        {
            get { return _capWidthRatio; }
            set
            {
                double wanted = ChartMath.Coerce(value, 0.5d, 0d, 1d);
                if (Math.Abs(_capWidthRatio - wanted) < 1e-12)
                {
                    return;
                }

                _capWidthRatio = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Draws outlier dots beyond the Tukey fences.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draws outlier dots beyond the Tukey fences.")]
        public bool ShowOutliers
        {
            get { return _showOutliers; }
            set
            {
                if (_showOutliers == value)
                {
                    return;
                }

                _showOutliers = value;
                InvalidateChart();
            }
        }

        /// <summary>Radius of outlier dots in DIP, 1..8.</summary>
        [Category("Fluent")]
        [DefaultValue(2.5d)]
        [Description("Radius of outlier dots in DIP, 1..8.")]
        public double OutlierRadius
        {
            get { return _outlierRadius; }
            set
            {
                double wanted = ChartMath.Coerce(value, 2.5d, 1d, 8d);
                if (Math.Abs(_outlierRadius - wanted) < 1e-12)
                {
                    return;
                }

                _outlierRadius = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Draws a diamond at the mean of each box when the data carries one.</summary>
        [Category("Fluent")]
        [DefaultValue(false)]
        [Description("Draws a diamond at the mean of each box when the data carries one.")]
        public bool MeanMarker
        {
            get { return _meanMarker; }
            set
            {
                if (_meanMarker == value)
                {
                    return;
                }

                _meanMarker = value;
                InvalidateChart();
            }
        }

        internal override int LegendItemCountDefault
        {
            get { return 0; }
        }

        // ---------------------------------------------------------------- layout

        private sealed class BoxLayout : ChartLayout
        {
            public ChartFrame Frame;
            public BoxSlot[] Slots;
            public int SlotStart;
            public int SlotEnd;
            public int SlotCount;
            public int FullCount;
            public double YStep;
            public string OwnerName;
            public Color Color;
        }

        private static bool IsSlotValid(BoxSlot slot)
        {
            return slot != null && slot.Valid && ChartMath.IsFinite(slot.Min) && ChartMath.IsFinite(slot.Max)
                && ChartMath.IsFinite(slot.Q1) && ChartMath.IsFinite(slot.Median) && ChartMath.IsFinite(slot.Q3);
        }

        internal override ChartLayout BuildLayout(Graphics g, float width, float height, float scale)
        {
            var l = new BoxLayout { Width = width, Height = height, Scale = scale };
            FluentChartBoxSeries series = _boxSeries;
            if (series == null && HasTopLevelData)
            {
                series = new FluentChartBoxSeries
                {
                    Name = Localized("全部", "All"),
                    ItemsSource = ItemsSource,
                    ValuePath = ValuePath,
                    LabelPath = LabelPath
                };
            }

            l.OwnerName = series != null && !string.IsNullOrEmpty(series.Name) ? series.Name : Localized("箱线", "Boxes");
            l.Color = series != null && !series.Color.IsEmpty ? series.Color : SeriesColor(0);
            l.Slots = ChartData.ReadBoxes(series, FluentChartLimits.MaxPointCount, _quartileMethod, _whiskerRatio);
            LayoutChrome(g, l, scale);
            l.Plot = l.Content;

            int full = l.Slots != null ? l.Slots.Length : 0;
            if (full <= 0)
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
            l.SlotCount = end - start + 1;

            double yMin = double.PositiveInfinity;
            double yMax = double.NegativeInfinity;
            bool any = false;
            for (int k = start; k <= end; k++)
            {
                BoxSlot slot = l.Slots[k];
                if (!IsSlotValid(slot))
                {
                    continue;
                }

                any = true;
                if (slot.Min < yMin)
                {
                    yMin = slot.Min;
                }

                if (slot.Max > yMax)
                {
                    yMax = slot.Max;
                }

                if (_showOutliers && slot.Outliers != null)
                {
                    for (int i = 0; i < slot.Outliers.Length; i++)
                    {
                        double v = slot.Outliers[i];
                        if (!ChartMath.IsFinite(v))
                        {
                            continue;
                        }

                        if (v < yMin)
                        {
                            yMin = v;
                        }

                        if (v > yMax)
                        {
                            yMax = v;
                        }
                    }
                }
            }

            if (!any)
            {
                l.Empty = true;
                return l;
            }

            ChartNice yNice = ChartMath.NiceAxis(yMin, yMax, LeftAxisMin, LeftAxisMax, false);
            l.YStep = yNice.Step;
            var labels = new string[full];
            for (int k = 0; k < full; k++)
            {
                labels[k] = l.Slots[k] != null ? l.Slots[k].Label : null;
            }

            string[] windowLabels = ChartCart.BuildSlotLabels(start, end, labels, null);
            ChartFrame f = ChartCart.BuildFrame(
                g, l.Content, scale, start, end, windowLabels, false, 0d, 0d, 0d, new double[0], false,
                yNice, yNice, (v, step) => FormatTick(v, l.YStep), XAxisTitle, YAxisTitle, 0f);
            l.Frame = f;
            l.Plot = f.Plot;
            if (ChartCart.TooSmall(f, scale))
            {
                l.TooSmall = true;
            }

            return l;
        }

        // ---------------------------------------------------------------- paint

        internal override void PaintChart(Graphics g, ChartLayout layout, float progress)
        {
            var l = (BoxLayout)layout;
            FluentPalette p = Palette;
            Color surface = EffectiveSurface();
            float s = l.Scale;
            float t = ChartMath.ClampF(progress, 0f, 1f);
            ChartFrame f = l.Frame;
            ChartCart.PaintFrame(g, f, p, s, true, true, (v, step) => FormatTick(v, l.YStep), XAxisTitle, YAxisTitle);
            if (t <= 0f || l.Slots == null)
            {
                return;
            }

            float slotW = Math.Max(1f, f.SlotWidth);
            float bodyW = Math.Max(2f * s, slotW * 0.6f);
            float capW = bodyW * (float)_capWidthRatio;
            Color blended = AccentColor.Blend(l.Color, surface);
            Color fillColor = Color.FromArgb(150, blended.R, blended.G, blended.B);
            float whisker = Math.Max(1f, 1.25f * s);
            GraphicsState state = g.Save();
            g.SetClip(new RectangleF(f.Plot.X - 2f * s, f.Plot.Y - 2f * s, f.Plot.Width + 4f * s, f.Plot.Height + 4f * s), CombineMode.Intersect);
            try
            {
                for (int k = l.SlotStart; k <= l.SlotEnd; k++)
                {
                    BoxSlot slot = l.Slots[k];
                    if (!IsSlotValid(slot))
                    {
                        continue;
                    }

                    double med = slot.Median;
                    float yMax = f.MapY(Anim(med, slot.Max, t), false);
                    float yQ3 = f.MapY(Anim(med, slot.Q3, t), false);
                    float yMed = f.MapY(Anim(med, med, t), false);
                    float yQ1 = f.MapY(Anim(med, slot.Q1, t), false);
                    float yMin = f.MapY(Anim(med, slot.Min, t), false);
                    float cx = f.SlotCenter(k);
                    float x = ChartCart.Snap(cx);
                    float bx = cx - bodyW / 2f;
                    float top = Math.Min(yQ3, yQ1);
                    float bottom = Math.Max(yQ3, yQ1);
                    using (var pen = new Pen(blended, whisker))
                    {
                        g.DrawLine(pen, x, yMax, x, top);
                        g.DrawLine(pen, x, bottom, x, yMin);
                        float halfCap = capW / 2f;
                        g.DrawLine(pen, cx - halfCap, ChartCart.Snap(yMax), cx + halfCap, ChartCart.Snap(yMax));
                        g.DrawLine(pen, cx - halfCap, ChartCart.Snap(yMin), cx + halfCap, ChartCart.Snap(yMin));
                    }

                    float boxH = Math.Max(1f, bottom - top);
                    var box = new RectangleF(bx, top, bodyW, boxH);
                    using (var fill = new SolidBrush(fillColor))
                    {
                        g.FillRectangle(fill, box);
                    }

                    using (var pen = new Pen(blended, Math.Max(1f, 1f * s)))
                    {
                        g.DrawRectangle(pen, bx, top, bodyW, boxH);
                    }

                    using (var pen = new Pen(p.TextFillPrimary, Math.Max(1.5f * s, 2f * s)))
                    {
                        float my = ChartCart.Snap(yMed);
                        g.DrawLine(pen, bx + 1f * s, my, bx + bodyW - 1f * s, my);
                    }

                    if (_meanMarker && ChartMath.IsFinite(slot.Mean))
                    {
                        float my = f.MapY(Anim(med, slot.Mean, t), false);
                        ChartDraw.FillSymbol(g, FluentChartSymbolKind.Diamond, cx, my, Math.Max(2.5f * s, 3.5f * s), p.TextFillPrimary);
                    }

                    if (_showOutliers && slot.Outliers != null && slot.Outliers.Length > 0)
                    {
                        float radius = (float)_outlierRadius * s * t;
                        for (int i = 0; i < slot.Outliers.Length; i++)
                        {
                            double v = slot.Outliers[i];
                            if (!ChartMath.IsFinite(v) || radius <= 0.2f)
                            {
                                continue;
                            }

                            ChartDraw.FillSymbol(g, FluentChartSymbolKind.Circle, cx, f.MapY(Anim(med, v, t), false), radius, blended);
                        }
                    }
                }
            }
            finally
            {
                g.Restore(state);
            }

            if (t >= 0.999f)
            {
                PaintHover(g, l, p, f, bodyW, s);
            }
        }

        private static double Anim(double median, double value, float t)
        {
            if (t >= 0.999f)
            {
                return value;
            }

            return median + (value - median) * t;
        }

        private void PaintHover(Graphics g, BoxLayout l, FluentPalette p, ChartFrame f, float bodyW, float s)
        {
            if (!ShowHoverVisual)
            {
                return;
            }

            ChartHit hit = ActiveHit;
            if (hit == null || hit.IsEmpty || hit.PointIndex < l.SlotStart || hit.PointIndex > l.SlotEnd)
            {
                return;
            }

            BoxSlot slot = l.Slots[hit.PointIndex];
            if (!IsSlotValid(slot))
            {
                return;
            }

            float cx = f.SlotCenter(hit.PointIndex);
            float yTop = f.MapY(slot.Max, false);
            float yBot = f.MapY(slot.Min, false);
            float pad = 3f * s;
            float x0 = Math.Max(f.Plot.Left, cx - bodyW / 2f - pad);
            float x1 = Math.Min(f.Plot.Right, cx + bodyW / 2f + pad);
            float top = Math.Max(f.Plot.Top, Math.Min(yTop, yBot) - pad);
            float bottom = Math.Min(f.Plot.Bottom, Math.Max(yTop, yBot) + pad);
            if (x1 <= x0 || bottom <= top)
            {
                return;
            }

            using (var pen = new Pen(p.TextFillPrimary, 1.5f * s))
            {
                g.DrawRectangle(pen, x0, top, x1 - x0, bottom - top);
            }
        }

        // ---------------------------------------------------------------- hit, tooltip, summary

        internal override ChartHit HitTestCore(PointF point, ChartLayout layout)
        {
            var l = layout as BoxLayout;
            if (l == null || l.Frame == null || l.SlotCount <= 0 || l.Slots == null)
            {
                return new ChartHit();
            }

            ChartFrame f = l.Frame;
            float s = l.Scale;
            float slotW = Math.Max(1f, f.SlotWidth);
            float bodyW = Math.Max(2f * s, slotW * 0.6f);
            float pad = 2f * s;
            for (int k = l.SlotEnd; k >= l.SlotStart; k--)
            {
                BoxSlot slot = l.Slots[k];
                if (!IsSlotValid(slot))
                {
                    continue;
                }

                float cx = f.SlotCenter(k);
                float yTop = f.MapY(slot.Max, false);
                float yBot = f.MapY(slot.Min, false);
                var rect = new RectangleF(cx - bodyW / 2f, Math.Min(yTop, yBot), bodyW, Math.Abs(yBot - yTop));
                rect.Inflate(pad, pad);
                if (rect.Contains(point))
                {
                    return new ChartHit { SeriesIndex = 0, PointIndex = k, SlotIndex = k };
                }
            }

            return new ChartHit();
        }

        internal override int SelectionSlotCount(ChartLayout layout)
        {
            var l = layout as BoxLayout;
            return l == null ? 0 : l.SlotCount;
        }

        internal override ChartHit HitForSlot(ChartLayout layout, int slot)
        {
            var l = layout as BoxLayout;
            if (l == null)
            {
                return new ChartHit();
            }

            int index = l.SlotStart + slot;
            if (index < l.SlotStart || index > l.SlotEnd || l.Slots == null || index >= l.Slots.Length || !IsSlotValid(l.Slots[index]))
            {
                return new ChartHit();
            }

            return new ChartHit { SeriesIndex = 0, PointIndex = index, SlotIndex = index };
        }

        private string SlotText(BoxLayout l, int slot)
        {
            if (l.Slots != null && slot >= 0 && slot < l.Slots.Length && l.Slots[slot] != null && !string.IsNullOrEmpty(l.Slots[slot].Label))
            {
                return l.Slots[slot].Label;
            }

            return (slot + 1).ToString(CultureInfo.CurrentCulture);
        }

        internal override FluentChartPointEventArgs DescribeHit(ChartHit hit, ChartLayout layout)
        {
            FluentChartPointEventArgs args = base.DescribeHit(hit, layout);
            var l = layout as BoxLayout;
            if (l == null || hit == null || hit.PointIndex < 0 || l.Slots == null || hit.PointIndex >= l.Slots.Length || !IsSlotValid(l.Slots[hit.PointIndex]))
            {
                return args;
            }

            BoxSlot slot = l.Slots[hit.PointIndex];
            args.SeriesName = l.OwnerName;
            args.X = hit.PointIndex;
            args.Y = slot.Median;
            args.Label = SlotText(l, hit.PointIndex);
            return args;
        }

        internal override List<ChartToolTipLine> BuildToolTip(ChartHit hit, ChartLayout layout)
        {
            var l = layout as BoxLayout;
            if (l == null || hit == null || hit.PointIndex < 0 || l.Slots == null || hit.PointIndex >= l.Slots.Length || !IsSlotValid(l.Slots[hit.PointIndex]))
            {
                return null;
            }

            BoxSlot slot = l.Slots[hit.PointIndex];
            var lines = new List<ChartToolTipLine>();
            lines.Add(new ChartToolTipLine(SlotText(l, hit.PointIndex), true));
            lines.Add(new ChartToolTipLine(Localized("上沿 = ", "Max = ") + FormatTick(slot.Max, l.YStep)));
            lines.Add(new ChartToolTipLine(Localized("Q3 = ", "Q3 = ") + FormatTick(slot.Q3, l.YStep)));
            lines.Add(new ChartToolTipLine(Localized("中位数 = ", "Median = ") + FormatTick(slot.Median, l.YStep)));
            lines.Add(new ChartToolTipLine(Localized("Q1 = ", "Q1 = ") + FormatTick(slot.Q1, l.YStep)));
            lines.Add(new ChartToolTipLine(Localized("下沿 = ", "Min = ") + FormatTick(slot.Min, l.YStep)));
            if (ChartMath.IsFinite(slot.Mean))
            {
                lines.Add(new ChartToolTipLine(Localized("均值 = ", "Mean = ") + FormatTick(slot.Mean, l.YStep)));
            }

            if (slot.Outliers != null && slot.Outliers.Length > 0)
            {
                lines.Add(new ChartToolTipLine(Localized("离群点 = ", "Outliers = ") + slot.Outliers.Length.ToString(CultureInfo.CurrentCulture)));
            }

            return lines;
        }

        /// <summary>One-line spoken summary: box count with the highest upper whisker and lowest lower whisker.</summary>
        public override string GetAccessibleSummary()
        {
            FluentChartBoxSeries series = _boxSeries;
            if (series == null && HasTopLevelData)
            {
                series = new FluentChartBoxSeries
                {
                    Name = Localized("全部", "All"),
                    ItemsSource = ItemsSource,
                    ValuePath = ValuePath,
                    LabelPath = LabelPath
                };
            }

            BoxSlot[] slots = ChartData.ReadBoxes(series, FluentChartLimits.MaxPointCount, _quartileMethod, _whiskerRatio);
            int points = 0;
            double maxValue = double.NaN;
            double minValue = double.NaN;
            string maxLabel = string.Empty;
            string minLabel = string.Empty;
            for (int k = 0; k < slots.Length; k++)
            {
                BoxSlot slot = slots[k];
                if (!IsSlotValid(slot))
                {
                    continue;
                }

                points++;
                string label = !string.IsNullOrEmpty(slot.Label) ? slot.Label : (k + 1).ToString(CultureInfo.CurrentCulture);
                if (double.IsNaN(maxValue) || slot.Max > maxValue)
                {
                    maxValue = slot.Max;
                    maxLabel = label;
                }

                if (double.IsNaN(minValue) || slot.Min < minValue)
                {
                    minValue = slot.Min;
                    minLabel = label;
                }
            }

            return SummarizeSeries(points > 0 ? 1 : 0, points, maxLabel, maxValue, minLabel, minValue);
        }

        private sealed class DemoItem
        {
            public string Label { get; set; }

            public double Min { get; set; }

            public double Q1 { get; set; }

            public double Median { get; set; }

            public double Q3 { get; set; }

            public double Max { get; set; }

            public double[] Outliers { get; set; }
        }

        internal void ApplyDemoData()
        {
            string[] labels = new[] { "A", "B", "C", "D" };
            var items = new List<DemoItem>();
            for (int i = 0; i < labels.Length; i++)
            {
                double center = 52d + i * 7d;
                double spread = 8d + (i % 2) * 3d;
                double q1 = Math.Round(center - spread, 1);
                double median = Math.Round(center + 1d, 1);
                double q3 = Math.Round(center + spread, 1);
                double iqr = q3 - q1;
                double min = Math.Round(q1 - iqr * 0.9d, 1);
                double max = Math.Round(q3 + iqr * 1.1d, 1);
                var outliers = new	List<double>();
                if (i == 1)
                {
                    outliers.Add(Math.Round(max + iqr * 0.9d, 1));
                }
                else if (i == 3)
                {
                    outliers.Add(Math.Round(min - iqr * 0.8d, 1));
                    outliers.Add(Math.Round(max + iqr * 1.5d, 1));
                }

                items.Add(new DemoItem
                {
                    Label = labels[i],
                    Min = min,
                    Q1 = q1,
                    Median = median,
                    Q3 = q3,
                    Max = max,
                    Outliers = outliers.ToArray()
                });
            }

            BoxSeries = new FluentChartBoxSeries
            {
                Name = Localized("分组样本", "Group Samples"),
                ItemsSource = items,
                MinPath = "Min",
                Q1Path = "Q1",
                MedianPath = "Median",
                Q3Path = "Q3",
                MaxPath = "Max",
                OutlierPath = "Outliers",
                LabelPath = "Label"
            };
            RefreshData();
        }
    }
}

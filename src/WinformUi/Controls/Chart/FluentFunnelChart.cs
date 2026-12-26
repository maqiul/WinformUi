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
    /// Funnel chart: trapezoid or rectangle layers sized between MinSize and MaxSize percent,
    /// sortable descending / ascending / data order, names with leader lines on the left and
    /// conversion percentages relative to the previous layer on the right.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PointClicked")]
    [DefaultProperty("ItemsSource")]
    [Description("Funnel chart with sortable trapezoid or rectangle layers and conversion percentages.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentChartControlDesigner))]
    public class FluentFunnelChart : FluentChartBase
    {
        private FluentChartFunnelSort _sortOrder = FluentChartFunnelSort.Descending;
        private FluentChartFunnelShape _shape = FluentChartFunnelShape.Trapezoid;
        private double _minSize = 10d;
        private double _maxSize = 100d;
        private double _layerGap = 2d;
        private bool _showLabel = true;
        private bool _showPercent = true;

        /// <summary>Order layers are drawn in; None keeps the data order.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartFunnelSort.Descending)]
        [Description("Order layers are drawn in; None keeps the data order.")]
        public FluentChartFunnelSort SortOrder
        {
            get { return _sortOrder; }
            set
            {
                if (_sortOrder == value)
                {
                    return;
                }

                _sortOrder = value;
                InvalidateChart();
            }
        }

        /// <summary>Outline of each layer: trapezoid tapering to the next layer, or plain rectangle.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartFunnelShape.Trapezoid)]
        [Description("Outline of each layer: trapezoid tapering to the next layer, or plain rectangle.")]
        public FluentChartFunnelShape Shape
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

        /// <summary>Width of the smallest layer as a percentage of the plot, 1..100.</summary>
        [Category("Fluent")]
        [DefaultValue(10d)]
        [Description("Width of the smallest layer as a percentage of the plot, 1..100.")]
        public double MinSize
        {
            get { return _minSize; }
            set
            {
                double wanted = ChartMath.Coerce(value, 10d, 1d, 100d);
                if (Math.Abs(_minSize - wanted) < 1e-12)
                {
                    return;
                }

                _minSize = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Width of the largest layer as a percentage of the plot, 1..100; swapped with MinSize when below it.</summary>
        [Category("Fluent")]
        [DefaultValue(100d)]
        [Description("Width of the largest layer as a percentage of the plot, 1..100; swapped with MinSize when below it.")]
        public double MaxSize
        {
            get { return _maxSize; }
            set
            {
                double wanted = ChartMath.Coerce(value, 100d, 1d, 100d);
                if (Math.Abs(_maxSize - wanted) < 1e-12)
                {
                    return;
                }

                _maxSize = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Vertical gap between layers in DIP, 0..32.</summary>
        [Category("Fluent")]
        [DefaultValue(2d)]
        [Description("Vertical gap between layers in DIP, 0..32.")]
        public double LayerGap
        {
            get { return _layerGap; }
            set
            {
                double wanted = ChartMath.Coerce(value, 2d, 0d, 32d);
                if (Math.Abs(_layerGap - wanted) < 1e-12)
                {
                    return;
                }

                _layerGap = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Draws the layer name on the left with a leader line.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draws the layer name on the left with a leader line.")]
        public bool ShowLabel
        {
            get { return _showLabel; }
            set
            {
                if (_showLabel == value)
                {
                    return;
                }

                _showLabel = value;
                InvalidateChart();
            }
        }

        /// <summary>Draws the conversion percentage relative to the previous layer on the right.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draws the conversion percentage relative to the previous layer on the right.")]
        public bool ShowPercent
        {
            get { return _showPercent; }
            set
            {
                if (_showPercent == value)
                {
                    return;
                }

                _showPercent = value;
                InvalidateChart();
            }
        }

        internal override int LegendItemCountDefault
        {
            get { return 0; }
        }

        // ---------------------------------------------------------------- layout

        private sealed class FunnelLayer
        {
            public int SourceIndex;
            public string Label;
            public double Value;
            public double MaxValue;
            public double PreviousValue;
            public float TopWidth;
            public float BottomWidth;
            public float Top;
            public float Bottom;
            public Color Color;
        }

        private sealed class FunnelLayout : ChartLayout
        {
            public List<FunnelLayer> Layers = new List<FunnelLayer>();
            public float CenterX;
            public RectangleF PlotArea;
        }

        internal override ChartLayout BuildLayout(Graphics g, float width, float height, float scale)
        {
            var l = new FunnelLayout { Width = width, Height = height, Scale = scale };
            LayoutChrome(g, l, scale);
            l.Plot = l.Content;
            float minW = FluentChartLimits.DefaultMinWidth * scale;
            float minH = FluentChartLimits.DefaultMinHeight * scale;
            if (l.Content.Width < minW || l.Content.Height < minH)
            {
                l.TooSmall = true;
                return l;
            }

            SeriesPoints pts = ReadTopSeries(FluentChartLimits.MaxCategoryCount);
            var raw = new List<FunnelLayer>();
            double maxValue = 0d;
            for (int i = 0; i < pts.Count; i++)
            {
                double v = pts.Values[i];
                if (!ChartMath.IsFinite(v) || v <= 0d)
                {
                    continue;
                }

                string label = pts.Labels != null && i < pts.Labels.Length && !string.IsNullOrEmpty(pts.Labels[i])
                    ? pts.Labels[i]
                    : "#" + (i + 1).ToString(CultureInfo.CurrentCulture);
                raw.Add(new FunnelLayer { SourceIndex = i, Label = label, Value = v });
                if (v > maxValue)
                {
                    maxValue = v;
                }
            }

            if (raw.Count == 0 || maxValue <= 0d)
            {
                l.Empty = true;
                return l;
            }

            if (_sortOrder == FluentChartFunnelSort.Descending)
            {
                StableSort(raw, true);
            }
            else if (_sortOrder == FluentChartFunnelSort.Ascending)
            {
                StableSort(raw, false);
            }

            double minSize = Math.Min(_minSize, _maxSize);
            double maxSize = Math.Max(_minSize, _maxSize);

            Font font = FluentTypography.Caption;
            float leftGutter = 0f;
            if (_showLabel)
            {
                float maxLabelW = 0f;
                for (int i = 0; i < raw.Count; i++)
                {
                    int w = Measure(g, raw[i].Label, font).Width;
                    if (w > maxLabelW)
                    {
                        maxLabelW = w;
                    }
                }

                leftGutter = Math.Min(l.Content.Width * 0.3f, maxLabelW + 18f * scale);
            }

            float rightGutter = 0f;
            if (_showPercent)
            {
                int sample = Measure(g, "100%", font).Width;
                float maxPctW = sample;
                double prev = raw[0].Value;
                for (int i = 1; i < raw.Count; i++)
                {
                    double pct = prev > 0d ? raw[i].Value / prev * 100d : 0d;
                    prev = raw[i].Value;
                    int w = Measure(g, pct.ToString("0.#", CultureInfo.CurrentCulture) + "%", font).Width;
                    if (w > maxPctW)
                    {
                        maxPctW = w;
                    }
                }

                rightGutter = Math.Min(l.Content.Width * 0.3f, maxPctW + 18f * scale);
            }

            var area = new RectangleF(l.Content.X + leftGutter, l.Content.Y, Math.Max(1f, l.Content.Width - leftGutter - rightGutter), l.Content.Height);
            l.PlotArea = area;
            l.CenterX = area.X + area.Width / 2f;
            float gap = (float)_layerGap * scale;
            int n = raw.Count;
            float layerH = Math.Max(1f, (area.Height - gap * Math.Max(0, n - 1)) / n);
            double prevValue = 0d;
            for (int i = 0; i < n; i++)
            {
                FunnelLayer layer = raw[i];
                double ratio = layer.Value / maxValue;
                float w = area.Width * (float)((minSize + (maxSize - minSize) * ratio) / 100d);
                layer.TopWidth = w;
                layer.Top = area.Y + i * (layerH + gap);
                layer.Bottom = layer.Top + layerH;
                layer.MaxValue = maxValue;
                layer.PreviousValue = i == 0 ? layer.Value : prevValue;
                layer.Color = SeriesColor(layer.SourceIndex);
                l.Layers.Add(layer);
                prevValue = layer.Value;
            }

            for (int i = 0; i < l.Layers.Count; i++)
            {
                FunnelLayer layer = l.Layers[i];
                if (_shape == FluentChartFunnelShape.Rectangle)
                {
                    layer.BottomWidth = layer.TopWidth;
                }
                else
                {
                    layer.BottomWidth = i + 1 < l.Layers.Count ? l.Layers[i + 1].TopWidth : layer.TopWidth;
                }
            }

            return l;
        }

        private static void StableSort(List<FunnelLayer> layers, bool descending)
        {
            for (int i = 1; i < layers.Count; i++)
            {
                FunnelLayer current = layers[i];
                int j = i - 1;
                while (j >= 0 && (descending ? layers[j].Value < current.Value : layers[j].Value > current.Value))
                {
                    layers[j + 1] = layers[j];
                    j--;
                }

                layers[j + 1] = current;
            }
        }

        private static float LayerHalfWidth(FunnelLayer layer, float y, float t)
        {
            float height = Math.Max(0.001f, layer.Bottom - layer.Top);
            float f = Math.Max(0f, Math.Min(1f, (y - layer.Top) / height));
            return (layer.TopWidth + (layer.BottomWidth - layer.TopWidth) * f) * 0.5f * t;
        }

        // ---------------------------------------------------------------- paint

        internal override void PaintChart(Graphics g, ChartLayout layout, float progress)
        {
            var l = (FunnelLayout)layout;
            FluentPalette p = Palette;
            Color surface = EffectiveSurface();
            float s = l.Scale;
            float t = ChartMath.ClampF(progress, 0f, 1f);
            ChartHit active = ActiveHit;
            int hover = active != null && !active.IsEmpty ? active.PointIndex : -1;
            Font font = FluentTypography.Caption;

            for (int i = 0; i < l.Layers.Count; i++)
            {
                FunnelLayer layer = l.Layers[i];
                float topHalf = layer.TopWidth * 0.5f * t;
                float bottomHalf = layer.BottomWidth * 0.5f * t;
                Color color = AccentColor.Blend(layer.Color, surface);
                using (GraphicsPath path = BuildPath(l, layer, topHalf, bottomHalf))
                using (var brush = new SolidBrush(color))
                {
                    g.FillPath(brush, path);
                    if (i == hover && ShowHoverVisual)
                    {
                        using (var pen = new Pen(p.TextFillPrimary, Math.Max(1f, 1.5f * s)))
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

            float midY;
            for (int i = 0; i < l.Layers.Count; i++)
            {
                FunnelLayer layer = l.Layers[i];
                midY = (layer.Top + layer.Bottom) / 2f;
                float half = (layer.TopWidth + layer.BottomWidth) * 0.25f;
                if (_showLabel)
                {
                    Size sz = Measure(g, layer.Label, font);
                    float tx = Math.Max(0f, l.PlotArea.X - 8f * s - sz.Width);
                    float ty = midY - sz.Height / 2f;
                    using (var pen = new Pen(p.ChartGridLine, 1f))
                    {
                        g.DrawLine(pen, l.PlotArea.X - 6f * s, midY, l.CenterX - half, midY);
                    }

                    FluentGraphics.DrawText(g, layer.Label, font, p.TextFillPrimary, new Point((int)Math.Round(tx), (int)Math.Round(ty)));
                }

                if (_showPercent)
                {
                    double pct = layer.PreviousValue > 0d ? layer.Value / layer.PreviousValue * 100d : 0d;
                    string text = pct.ToString("0.#", CultureInfo.CurrentCulture) + "%";
                    Size sz = Measure(g, text, font);
                    float px = l.PlotArea.Right + 8f * s;
                    float ty = midY - sz.Height / 2f;
                    using (var pen = new Pen(p.ChartGridLine, 1f))
                    {
                        g.DrawLine(pen, l.CenterX + half, midY, l.PlotArea.Right + 6f * s, midY);
                    }

                    FluentGraphics.DrawText(g, text, font, p.ChartAxisText, new Point((int)Math.Round(px), (int)Math.Round(ty)));
                }
            }
        }

        private static GraphicsPath BuildPath(FunnelLayout l, FunnelLayer layer, float topHalf, float bottomHalf)
        {
            var path = new GraphicsPath();
            if ((layer.TopWidth + layer.BottomWidth) * 0.5f <= 0.05f)
            {
                return path;
            }

            PointF tl = new PointF(l.CenterX - topHalf, layer.Top);
            PointF tr = new PointF(l.CenterX + topHalf, layer.Top);
            PointF br = new PointF(l.CenterX + bottomHalf, layer.Bottom);
            PointF bl = new PointF(l.CenterX - bottomHalf, layer.Bottom);
            path.AddPolygon(new[] { tl, tr, br, bl });
            return path;
        }

        // ---------------------------------------------------------------- hit, tooltip, summary

        internal override ChartHit HitTestCore(PointF point, ChartLayout layout)
        {
            var l = layout as FunnelLayout;
            if (l == null || l.Layers.Count == 0)
            {
                return new ChartHit();
            }

            float pad = 2f * l.Scale;
            for (int i = l.Layers.Count - 1; i >= 0; i--)
            {
                FunnelLayer layer = l.Layers[i];
                if (point.Y < layer.Top || point.Y > layer.Bottom)
                {
                    continue;
                }

                float half = LayerHalfWidth(layer, point.Y, 1f);
                if (Math.Abs(point.X - l.CenterX) <= half + pad)
                {
                    return new ChartHit { SeriesIndex = 0, PointIndex = i, SlotIndex = i };
                }
            }

            return new ChartHit();
        }

        internal override int SelectionSlotCount(ChartLayout layout)
        {
            var l = layout as FunnelLayout;
            return l == null ? 0 : l.Layers.Count;
        }

        internal override ChartHit HitForSlot(ChartLayout layout, int slot)
        {
            var l = layout as FunnelLayout;
            if (l == null || slot < 0 || slot >= l.Layers.Count)
            {
                return new ChartHit();
            }

            return new ChartHit { SeriesIndex = 0, PointIndex = slot, SlotIndex = slot };
        }

        internal override FluentChartPointEventArgs DescribeHit(ChartHit hit, ChartLayout layout)
        {
            FluentChartPointEventArgs args = base.DescribeHit(hit, layout);
            var l = layout as FunnelLayout;
            if (l == null || hit == null || hit.PointIndex < 0 || hit.PointIndex >= l.Layers.Count)
            {
                return args;
            }

            FunnelLayer layer = l.Layers[hit.PointIndex];
            args.SeriesName = layer.Label;
            args.X = layer.SourceIndex;
            args.Y = layer.Value;
            args.Label = layer.Label;
            return args;
        }

        internal override List<ChartToolTipLine> BuildToolTip(ChartHit hit, ChartLayout layout)
        {
            var l = layout as FunnelLayout;
            if (l == null || hit == null || hit.PointIndex < 0 || hit.PointIndex >= l.Layers.Count)
            {
                return null;
            }

            FunnelLayer layer = l.Layers[hit.PointIndex];
            double pct = layer.PreviousValue > 0d ? layer.Value / layer.PreviousValue * 100d : 0d;
            var lines = new List<ChartToolTipLine>();
            lines.Add(new ChartToolTipLine(layer.Label, true));
            lines.Add(new ChartToolTipLine(AccentColor.Blend(layer.Color, EffectiveSurface()),
                layer.Label + " = " + CompactNumber(layer.Value) + " (" + pct.ToString("0.#", CultureInfo.CurrentCulture) + "%)"));
            return lines;
        }

        /// <summary>One-line spoken summary: layer count with the largest and smallest layers.</summary>
        public override string GetAccessibleSummary()
        {
            SeriesPoints pts = ReadTopSeries(FluentChartLimits.MaxCategoryCount);
            int points = 0;
            double maxValue = double.NaN;
            double minValue = double.NaN;
            string maxLabel = string.Empty;
            string minLabel = string.Empty;
            for (int i = 0; i < pts.Count; i++)
            {
                double v = pts.Values[i];
                if (!ChartMath.IsFinite(v) || v <= 0d)
                {
                    continue;
                }

                points++;
                string label = pts.Labels != null && i < pts.Labels.Length && !string.IsNullOrEmpty(pts.Labels[i])
                    ? pts.Labels[i]
                    : "#" + (i + 1).ToString(CultureInfo.CurrentCulture);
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

            return SummarizeSeries(points > 0 ? 1 : 0, points, maxLabel, maxValue, minLabel, minValue);
        }

        private sealed class DemoItem
        {
            public string Stage { get; set; }

            public double Count { get; set; }
        }

        internal void ApplyDemoData()
        {
            string[] stageNames = IsChineseUi
                ? new[] { "访问", "注册", "加购", "下单", "支付" }
                : new[] { "Visit", "Sign-up", "Cart", "Order", "Pay" };
            double[] values = new[] { 1000d, 620d, 310d, 180d, 96d };
            var items = new List<DemoItem>();
            for (int i = 0; i < stageNames.Length; i++)
            {
                items.Add(new DemoItem { Stage = stageNames[i], Count = values[i] });
            }

            ItemsSource = items;
            ValuePath = "Count";
            LabelPath = "Stage";
            RefreshData();
        }
    }
}

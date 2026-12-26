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
    /// Candlestick chart over OHLC entries with hollow rising bodies, an optional volume sub-plot that
    /// shares the slot grid and zoom window, a crosshair with axis bubbles and week or month aggregation.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PointClicked")]
    [DefaultProperty("IntervalSeries")]
    [Description("Candlestick and OHLC chart aggregated from interval rows or explicit fields.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentChartControlDesigner))]
    public class FluentCandlestickChart : FluentChartZoomBase
    {
        private FluentChartIntervalSeries _intervalSeries;
        private Color _risingColor = Color.Empty;
        private Color _fallingColor = Color.Empty;
        private bool _hollowRising = true;
        private double _wickThickness = 1d;
        private double _bodyWidthRatio = 0.7d;
        private bool _showVolume;
        private double _volumeHeightRatio = 0.22d;
        private double _volumeGap = 6d;
        private bool _showCrosshair = true;
        private bool _crosshairLabel = true;
        private FluentChartPeriodAggregation _periodAggregation = FluentChartPeriodAggregation.None;

        /// <summary>The OHLC entries; each entry carries open, high, low and close through its four paths.</summary>
        [Category("Data")]
        [DefaultValue(null)]
        [Description("The OHLC entries; each entry carries open, high, low and close through its four paths.")]
        public FluentChartIntervalSeries IntervalSeries
        {
            get { return _intervalSeries; }
            set
            {
                if (ReferenceEquals(_intervalSeries, value))
                {
                    return;
                }

                _intervalSeries = value;
                InvalidateChart();
            }
        }

        /// <summary>Colour of rising candles; Empty follows the UI culture (red up in Chinese, green up otherwise).</summary>
        [Category("Fluent")]
        [DefaultValue(typeof(Color), "")]
        [Description("Colour of rising candles; Empty follows the UI culture (red up in Chinese, green up otherwise).")]
        public Color RisingColor
        {
            get { return _risingColor; }
            set
            {
                if (_risingColor == value)
                {
                    return;
                }

                _risingColor = value;
                InvalidateChart();
            }
        }

        /// <summary>Colour of falling candles; Empty follows the UI culture (green down in Chinese, red down otherwise).</summary>
        [Category("Fluent")]
        [DefaultValue(typeof(Color), "")]
        [Description("Colour of falling candles; Empty follows the UI culture (green down in Chinese, red down otherwise).")]
        public Color FallingColor
        {
            get { return _fallingColor; }
            set
            {
                if (_fallingColor == value)
                {
                    return;
                }

                _fallingColor = value;
                InvalidateChart();
            }
        }

        /// <summary>Draws rising bodies hollow and falling bodies filled.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draws rising bodies hollow and falling bodies filled.")]
        public bool HollowRising
        {
            get { return _hollowRising; }
            set
            {
                if (_hollowRising == value)
                {
                    return;
                }

                _hollowRising = value;
                InvalidateChart();
            }
        }

        /// <summary>Thickness of wicks in DIP, 0.5..4.</summary>
        [Category("Fluent")]
        [DefaultValue(1d)]
        [Description("Thickness of wicks in DIP, 0.5..4.")]
        public double WickThickness
        {
            get { return _wickThickness; }
            set
            {
                double wanted = ChartMath.Coerce(value, 1d, 0.5d, 4d);
                if (Math.Abs(_wickThickness - wanted) < 1e-12)
                {
                    return;
                }

                _wickThickness = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Width of the candle body as a fraction of the slot, 0.2..1.</summary>
        [Category("Fluent")]
        [DefaultValue(0.7d)]
        [Description("Width of the candle body as a fraction of the slot, 0.2..1.")]
        public double BodyWidthRatio
        {
            get { return _bodyWidthRatio; }
            set
            {
                double wanted = ChartMath.Coerce(value, 0.7d, 0.2d, 1d);
                if (Math.Abs(_bodyWidthRatio - wanted) < 1e-12)
                {
                    return;
                }

                _bodyWidthRatio = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Draws the volume sub-plot under the price plot on the same slot grid.</summary>
        [Category("Fluent")]
        [DefaultValue(false)]
        [Description("Draws the volume sub-plot under the price plot on the same slot grid.")]
        public bool ShowVolume
        {
            get { return _showVolume; }
            set
            {
                if (_showVolume == value)
                {
                    return;
                }

                _showVolume = value;
                InvalidateChart();
            }
        }

        /// <summary>Share of the plot stack the volume sub-plot takes, 0.05..0.8.</summary>
        [Category("Fluent")]
        [DefaultValue(0.22d)]
        [Description("Share of the plot stack the volume sub-plot takes, 0.05..0.8.")]
        public double VolumeHeightRatio
        {
            get { return _volumeHeightRatio; }
            set
            {
                double wanted = ChartMath.Coerce(value, 0.22d, 0.05d, 0.8d);
                if (Math.Abs(_volumeHeightRatio - wanted) < 1e-12)
                {
                    return;
                }

                _volumeHeightRatio = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Gap in DIP between the price plot and the volume sub-plot, 0..48.</summary>
        [Category("Fluent")]
        [DefaultValue(6d)]
        [Description("Gap in DIP between the price plot and the volume sub-plot, 0..48.")]
        public double VolumeGap
        {
            get { return _volumeGap; }
            set
            {
                double wanted = ChartMath.Coerce(value, 6d, 0d, 48d);
                if (Math.Abs(_volumeGap - wanted) < 1e-12)
                {
                    return;
                }

                _volumeGap = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Draws a crosshair through the active slot and its close price.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draws a crosshair through the active slot and its close price.")]
        public bool ShowCrosshair
        {
            get { return _showCrosshair; }
            set
            {
                if (_showCrosshair == value)
                {
                    return;
                }

                _showCrosshair = value;
                InvalidateChart();
            }
        }

        /// <summary>Adds the slot label and close value bubbles to the ends of the crosshair.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Adds the slot label and close value bubbles to the ends of the crosshair.")]
        public bool CrosshairLabel
        {
            get { return _crosshairLabel; }
            set
            {
                if (_crosshairLabel == value)
                {
                    return;
                }

                _crosshairLabel = value;
                InvalidateChart();
            }
        }

        /// <summary>Aggregates daily entries into weeks or months using the OHLC merge rules.</summary>
        [Category("Data")]
        [DefaultValue(FluentChartPeriodAggregation.None)]
        [Description("Aggregates daily entries into weeks or months using the OHLC merge rules.")]
        public FluentChartPeriodAggregation PeriodAggregation
        {
            get { return _periodAggregation; }
            set
            {
                if (_periodAggregation == value)
                {
                    return;
                }

                _periodAggregation = value;
                InvalidateChart();
            }
        }

        internal override int LegendItemCountDefault
        {
            get { return 0; }
        }

        // ---------------------------------------------------------------- layout

        private sealed class CandleLayout : ChartLayout
        {
            public ChartFrame Frame;
            public IntervalPoints Data;
            public int SlotStart;
            public int SlotEnd;
            public int SlotCount;
            public int FullCount;
            public bool ShowVolume;
            public RectangleF VolumePlot;
            public double VolumeMax;
            public double VolumeStep;
            public double[] VolumeTicks = new double[0];
            public float AxisBottom;
            public double YStep;
            public Color Rising;
            public Color Falling;
            public string SeriesName;
        }

        private static bool IsBarValid(IntervalPoints data, int k)
        {
            return data != null && k >= 0 && k < data.Count
                && ChartMath.IsFinite(data.Open[k]) && ChartMath.IsFinite(data.High[k])
                && ChartMath.IsFinite(data.Low[k]) && ChartMath.IsFinite(data.Close[k]);
        }

        internal override ChartLayout BuildLayout(Graphics g, float width, float height, float scale)
        {
            var l = new CandleLayout
            {
                Width = width,
                Height = height,
                Scale = scale,
                SeriesName = _intervalSeries != null && !string.IsNullOrEmpty(_intervalSeries.Name)
                    ? _intervalSeries.Name
                    : Localized("K 线", "Candles")
            };
            FluentPalette p = Palette;
            l.Rising = !_risingColor.IsEmpty ? _risingColor : (IsChineseUi ? p.ChartFalling : p.ChartRising);
            l.Falling = !_fallingColor.IsEmpty ? _fallingColor : (IsChineseUi ? p.ChartRising : p.ChartFalling);
            IntervalPoints raw = ChartData.ReadInterval(_intervalSeries, FluentChartLimits.MaxPointCount);
            IntervalPoints data = _periodAggregation != FluentChartPeriodAggregation.None
                ? ChartMath.AggregateOhlc(raw, _periodAggregation)
                : raw;
            l.Data = data ?? raw;
            LayoutChrome(g, l, scale);
            l.Plot = l.Content;

            int full = l.Data.Count;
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
                if (!IsBarValid(l.Data, k))
                {
                    continue;
                }

                any = true;
                if (l.Data.Low[k] < yMin)
                {
                    yMin = l.Data.Low[k];
                }

                if (l.Data.High[k] > yMax)
                {
                    yMax = l.Data.High[k];
                }
            }

            if (!any)
            {
                l.Empty = true;
                return l;
            }

            ChartNice yNice = ChartMath.NiceAxis(yMin, yMax, LeftAxisMin, LeftAxisMax, false);
            l.YStep = yNice.Step;
            string[] labels = ChartCart.BuildSlotLabels(start, end, l.Data.Labels, null);
            Func<double, double, string> fmt = (v, step) => FormatTick(v, l.YStep);
            ChartFrame f = ChartCart.BuildFrame(
                g, l.Content, scale, start, end, labels, false, 0d, 0d, 0d, new double[0], false,
                yNice, yNice, fmt, XAxisTitle, YAxisTitle, 0f);
            if (_showVolume)
            {
                float gap = (float)_volumeGap * scale;
                float avail = f.Plot.Height;
                float volumeH = Math.Max(0f, (avail - gap) * (float)_volumeHeightRatio);
                if (volumeH >= 1f && avail - gap - volumeH >= 1f)
                {
                    l.ShowVolume = true;
                    float extra = volumeH + gap;
                    f = ChartCart.BuildFrame(
                        g, l.Content, scale, start, end, labels, false, 0d, 0d, 0d, new double[0], false,
                        yNice, yNice, fmt, XAxisTitle, YAxisTitle, extra);
                    f.ExtraBottom = extra;
                    l.VolumePlot = new RectangleF(f.Plot.Left, f.Plot.Bottom + gap, f.Plot.Width, volumeH);
                    f.XLabelY = l.VolumePlot.Bottom + 2f * scale;
                    double maxVol = 0d;
                    for (int k = start; k <= end; k++)
                    {
                        if (!IsBarValid(l.Data, k) || l.Data.Volume == null || k >= l.Data.Volume.Length)
                        {
                            continue;
                        }

                        double v = l.Data.Volume[k];
                        if (ChartMath.IsFinite(v) && v > maxVol)
                        {
                            maxVol = v;
                        }
                    }

                    ChartNice vNice = ChartMath.Nice(0d, maxVol <= 0d ? 1d : maxVol, 3);
                    l.VolumeMax = vNice.Max;
                    l.VolumeStep = vNice.Step;
                    l.VolumeTicks = vNice.Ticks;
                }
            }

            l.Frame = f;
            l.Plot = f.Plot;
            l.AxisBottom = l.ShowVolume ? l.VolumePlot.Bottom : f.Plot.Bottom;
            if (ChartCart.TooSmall(f, scale))
            {
                l.TooSmall = true;
            }

            return l;
        }

        // ---------------------------------------------------------------- paint

        internal override void PaintChart(Graphics g, ChartLayout layout, float progress)
        {
            var l = (CandleLayout)layout;
            FluentPalette p = Palette;
            Color surface = EffectiveSurface();
            float s = l.Scale;
            float t = ChartMath.ClampF(progress, 0f, 1f);
            ChartFrame f = l.Frame;
            ChartCart.PaintFrame(g, f, p, s, true, true, (v, step) => FormatTick(v, l.YStep), XAxisTitle, YAxisTitle);
            if (l.ShowVolume)
            {
                PaintVolumeFrame(g, l, p, s);
            }

            if (t <= 0f)
            {
                return;
            }

            float slotW = f.SlotWidth;
            float bodyW = Math.Max(1f, slotW * (float)_bodyWidthRatio);
            float wick = Math.Max(0.5f * s, (float)_wickThickness * s);
            GraphicsState state = g.Save();
            g.SetClip(new RectangleF(f.Plot.X - 2f * s, f.Plot.Y - 2f * s, f.Plot.Width + 4f * s, f.Plot.Height + 4f * s), CombineMode.Intersect);
            try
            {
                for (int k = l.SlotStart; k <= l.SlotEnd; k++)
                {
                    if (!IsBarValid(l.Data, k))
                    {
                        continue;
                    }

                    double o = l.Data.Open[k];
                    double h = l.Data.High[k];
                    double lo = l.Data.Low[k];
                    double c = l.Data.Close[k];
                    double cAnim = o + (c - o) * t;
                    double hAnim = o + (h - o) * t;
                    double lAnim = o + (lo - o) * t;
                    float cx = f.SlotCenter(k);
                    bool rising = c >= o;
                    Color color = rising ? l.Rising : l.Falling;
                    float yHigh = f.MapY(hAnim, false);
                    float yLow = f.MapY(lAnim, false);
                    float yO = f.MapY(o, false);
                    float yC = f.MapY(cAnim, false);
                    float yTop = Math.Min(yO, yC);
                    float yBot = Math.Max(yO, yC);
                    float bx = cx - bodyW / 2f;
                    using (var pen = new Pen(color, wick))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        float x = ChartCart.Snap(cx);
                        if (yTop > yHigh)
                        {
                            g.DrawLine(pen, x, yHigh, x, yTop);
                        }

                        if (yBot < yLow)
                        {
                            g.DrawLine(pen, x, yBot, x, yLow);
                        }
                    }

                    if (yBot - yTop < 1f)
                    {
                        using (var pen = new Pen(color, Math.Max(1f * s, wick)))
                        {
                            g.DrawLine(pen, bx, yO, bx + bodyW, yO);
                        }
                    }
                    else if (rising && _hollowRising)
                    {
                        var body = new RectangleF(bx, yTop, bodyW, yBot - yTop);
                        using (var fill = new SolidBrush(surface))
                        {
                            g.FillRectangle(fill, body);
                        }

                        using (var pen = new Pen(color, Math.Max(1f * s, Math.Min(wick, 1.5f * s))))
                        {
                            g.DrawRectangle(pen, body.X, body.Y, body.Width, body.Height);
                        }
                    }
                    else
                    {
                        using (var fill = new SolidBrush(color))
                        {
                            g.FillRectangle(fill, bx, yTop, bodyW, yBot - yTop);
                        }
                    }
                }
            }
            finally
            {
                g.Restore(state);
            }

            if (l.ShowVolume)
            {
                PaintVolumeBars(g, l, f, t);
            }

            if (t >= 0.999f)
            {
                PaintCrosshair(g, l, p, s);
            }
        }

        private void PaintVolumeFrame(Graphics g, CandleLayout l, FluentPalette p, float s)
        {
            RectangleF vp = l.VolumePlot;
            using (Pen pen = ChartDraw.GridPen(p.ChartGridLine, 1f, s))
            {
                float top = ChartCart.Snap(vp.Top);
                g.DrawLine(pen, vp.Left, top, vp.Right, top);
            }

            using (var pen = new Pen(p.ChartGridLine, 1f))
            {
                float bottom = ChartCart.Snap(vp.Bottom);
                g.DrawLine(pen, vp.Left, bottom, vp.Right, bottom);
                float left = ChartCart.Snap(vp.Left);
                g.DrawLine(pen, left, vp.Top, left, vp.Bottom);
            }

            if (l.VolumeTicks.Length > 0)
            {
                string text = FormatTick(l.VolumeMax, l.VolumeStep);
                FluentGraphics.DrawText(g, text, FluentTypography.Caption, p.ChartAxisText, new Point((int)Math.Round(vp.Left + 4f * s), (int)Math.Round(vp.Top + 1f * s)));
            }
        }

        private void PaintVolumeBars(Graphics g, CandleLayout l, ChartFrame f, float t)
        {
            RectangleF vp = l.VolumePlot;
            float vMax = (float)Math.Max(1e-12, l.VolumeMax);
            float vw = Math.Max(1f, (vp.Width / Math.Max(1, l.SlotCount)) * (float)_bodyWidthRatio);
            GraphicsState state = g.Save();
            g.SetClip(new RectangleF(vp.X, vp.Y - 0.5f, vp.Width, vp.Height + 1f), CombineMode.Intersect);
            try
            {
                for (int k = l.SlotStart; k <= l.SlotEnd; k++)
                {
                    if (!IsBarValid(l.Data, k) || l.Data.Volume == null || k >= l.Data.Volume.Length)
                    {
                        continue;
                    }

                    double vol = l.Data.Volume[k];
                    if (!ChartMath.IsFinite(vol) || vol <= 0d)
                    {
                        continue;
                    }

                    float h = (float)(vol / vMax) * vp.Height * t;
                    if (h <= 0f)
                    {
                        continue;
                    }

                    Color color = l.Data.Close[k] >= l.Data.Open[k] ? l.Rising : l.Falling;
                    using (var brush = new SolidBrush(Color.FromArgb(180, color.R, color.G, color.B)))
                    {
                        g.FillRectangle(brush, f.SlotCenter(k) - vw / 2f, vp.Bottom - h, vw, h);
                    }
                }
            }
            finally
            {
                g.Restore(state);
            }
        }

        private void DrawBubble(Graphics g, CandleLayout l, FluentPalette p, Font font, string text, float anchorX, float anchorY, bool below)
        {
            ChartFrame f = l.Frame;
            float s = l.Scale;
            Size sz = Measure(g, text, font);
            float padX = 4f * s;
            float w = sz.Width + padX * 2f;
            float h = sz.Height;
            float x;
            float y;
            if (below)
            {
                x = anchorX - w / 2f;
                x = Math.Max(f.Plot.Left, Math.Min(f.Plot.Right - w, x));
                y = anchorY;
            }
            else
            {
                x = anchorX - w;
                y = anchorY - h / 2f;
                y = Math.Max(f.Plot.Top, Math.Min(f.Plot.Bottom - h, y));
            }

            var rect = new RectangleF(x, y, w, h);
            using (var brush = new SolidBrush(p.TextFillPrimary))
            {
                FluentGraphics.FillRoundedRect(g, brush, rect, 2f * s);
            }

            float tx = rect.X + (rect.Width - sz.Width) / 2f;
            float ty = rect.Y + (rect.Height - sz.Height) / 2f;
            FluentGraphics.DrawText(g, text, font, p.TextFillInverse, new Point((int)Math.Round(tx), (int)Math.Round(ty)));
        }

        private void PaintCrosshair(Graphics g, CandleLayout l, FluentPalette p, float s)
        {
            if (!_showCrosshair)
            {
                return;
            }

            ChartHit hit = ActiveHit;
            if (hit == null || hit.IsEmpty || hit.PointIndex < l.SlotStart || hit.PointIndex > l.SlotEnd)
            {
                return;
            }

            int k = hit.PointIndex;
            if (!IsBarValid(l.Data, k))
            {
                return;
            }

            ChartFrame f = l.Frame;
            float cx = ChartCart.Snap(f.SlotCenter(k));
            float cy = f.MapY(l.Data.Close[k], false);
            using (var pen = new Pen(p.ChartGridLine, 1f))
            {
                pen.DashPattern = new[] { 4f, 3f };
                g.DrawLine(pen, cx, f.Plot.Top, cx, l.AxisBottom);
                g.DrawLine(pen, f.Plot.Left, ChartCart.Snap(cy), f.Plot.Right, ChartCart.Snap(cy));
            }

            if (!_crosshairLabel)
            {
                return;
            }

            Font font = FluentTypography.Caption;
            string label = l.Data.Labels != null && k < l.Data.Labels.Length && !string.IsNullOrEmpty(l.Data.Labels[k])
                ? l.Data.Labels[k]
                : (k + 1).ToString(CultureInfo.CurrentCulture);
            DrawBubble(g, l, p, font, label, cx, l.AxisBottom + 1f * s, true);
            DrawBubble(g, l, p, font, FormatTick(l.Data.Close[k], l.YStep), f.Plot.Left - 1f * s, cy, false);
        }

        // ---------------------------------------------------------------- hit, tooltip, summary

        internal override ChartHit HitTestCore(PointF point, ChartLayout layout)
        {
            var l = layout as CandleLayout;
            if (l == null || l.Frame == null || l.SlotCount <= 0)
            {
                return new ChartHit();
            }

            ChartFrame f = l.Frame;
            float s = l.Scale;
            float pad = 4f * s;
            if (point.Y < f.Plot.Top - pad || point.Y > l.AxisBottom + pad)
            {
                return new ChartHit();
            }

            if (point.X < f.Plot.Left - pad || point.X > f.Plot.Right + pad)
            {
                return new ChartHit();
            }

            float slotW = Math.Max(1f, f.SlotWidth);
            int slot = l.SlotStart + (int)Math.Floor((point.X - f.Plot.Left) / slotW);
            slot = Math.Max(l.SlotStart, Math.Min(l.SlotEnd, slot));
            if (!IsBarValid(l.Data, slot))
            {
                return new ChartHit();
            }

            return new ChartHit { SeriesIndex = 0, PointIndex = slot, SlotIndex = slot };
        }

        internal override int SelectionSlotCount(ChartLayout layout)
        {
            var l = layout as CandleLayout;
            return l == null ? 0 : l.SlotCount;
        }

        internal override ChartHit HitForSlot(ChartLayout layout, int slot)
        {
            var l = layout as CandleLayout;
            if (l == null)
            {
                return new ChartHit();
            }

            int index = l.SlotStart + slot;
            if (index < l.SlotStart || index > l.SlotEnd || !IsBarValid(l.Data, index))
            {
                return new ChartHit();
            }

            return new ChartHit { SeriesIndex = 0, PointIndex = index, SlotIndex = index };
        }

        private string SlotText(CandleLayout l, int slot)
        {
            if (l.Data.Labels != null && slot >= 0 && slot < l.Data.Labels.Length && !string.IsNullOrEmpty(l.Data.Labels[slot]))
            {
                return l.Data.Labels[slot];
            }

            return (slot + 1).ToString(CultureInfo.CurrentCulture);
        }

        internal override FluentChartPointEventArgs DescribeHit(ChartHit hit, ChartLayout layout)
        {
            FluentChartPointEventArgs args = base.DescribeHit(hit, layout);
            var l = layout as CandleLayout;
            if (l == null || hit == null || hit.PointIndex < 0 || !IsBarValid(l.Data, hit.PointIndex))
            {
                return args;
            }

            int k = hit.PointIndex;
            args.SeriesName = l.SeriesName;
            args.X = k;
            args.Y = l.Data.Close[k];
            args.Label = SlotText(l, k);
            return args;
        }

        internal override List<ChartToolTipLine> BuildToolTip(ChartHit hit, ChartLayout layout)
        {
            var l = layout as CandleLayout;
            if (l == null || hit == null || hit.PointIndex < 0 || !IsBarValid(l.Data, hit.PointIndex))
            {
                return null;
            }

            int k = hit.PointIndex;
            double o = l.Data.Open[k];
            double h = l.Data.High[k];
            double lo = l.Data.Low[k];
            double c = l.Data.Close[k];
            bool rising = c >= o;
            Color color = rising ? l.Rising : l.Falling;
            var lines = new List<ChartToolTipLine>();
            lines.Add(new ChartToolTipLine(SlotText(l, k), true));
            lines.Add(new ChartToolTipLine(color, Localized("开 = ", "Open = ") + FormatTick(o, l.YStep)));
            lines.Add(new ChartToolTipLine(Localized("高 = ", "High = ") + FormatTick(h, l.YStep)));
            lines.Add(new ChartToolTipLine(Localized("低 = ", "Low = ") + FormatTick(lo, l.YStep)));
            lines.Add(new ChartToolTipLine(Localized("收 = ", "Close = ") + FormatTick(c, l.YStep)));
            if (l.Data.Volume != null && k < l.Data.Volume.Length && ChartMath.IsFinite(l.Data.Volume[k]))
            {
                lines.Add(new ChartToolTipLine(Localized("量 = ", "Volume = ") + CompactNumber(l.Data.Volume[k])));
            }

            if (Math.Abs(o) > 1e-12)
            {
                double change = (c - o) / Math.Abs(o) * 100d;
                string sign = change >= 0d ? "+" : string.Empty;
                lines.Add(new ChartToolTipLine(Localized("涨跌幅 = ", "Change = ") + sign + change.ToString("0.##", CultureInfo.CurrentCulture) + "%"));
            }

            return lines;
        }

        /// <summary>One-line spoken summary: candle count with the highest high and the lowest low.</summary>
        public override string GetAccessibleSummary()
        {
            IntervalPoints raw = ChartData.ReadInterval(_intervalSeries, FluentChartLimits.MaxPointCount);
            IntervalPoints data = _periodAggregation != FluentChartPeriodAggregation.None
                ? ChartMath.AggregateOhlc(raw, _periodAggregation)
                : raw;
            if (data == null)
            {
                return SummarizeSeries(0, 0, string.Empty, double.NaN, string.Empty, double.NaN);
            }

            int points = 0;
            double maxValue = double.NaN;
            double minValue = double.NaN;
            string maxLabel = string.Empty;
            string minLabel = string.Empty;
            for (int k = 0; k < data.Count; k++)
            {
                if (!IsBarValid(data, k))
                {
                    continue;
                }

                points++;
                string label = data.Labels != null && k < data.Labels.Length && !string.IsNullOrEmpty(data.Labels[k])
                    ? data.Labels[k]
                    : (k + 1).ToString(CultureInfo.CurrentCulture);
                if (double.IsNaN(maxValue) || data.High[k] > maxValue)
                {
                    maxValue = data.High[k];
                    maxLabel = label;
                }

                if (double.IsNaN(minValue) || data.Low[k] < minValue)
                {
                    minValue = data.Low[k];
                    minLabel = label;
                }
            }

            return SummarizeSeries(points > 0 ? 1 : 0, points, maxLabel, maxValue, minLabel, minValue);
        }

        private sealed class DemoItem
        {
            public string Date { get; set; }

            public double Open { get; set; }

            public double High { get; set; }

            public double Low { get; set; }

            public double Close { get; set; }

            public double Volume { get; set; }
        }

        internal void ApplyDemoData()
        {
            var items = new List<DemoItem>();
            DateTime day = new DateTime(2024, 1, 2);
            double prev = 100d;
            for (int i = 0; i < 40; i++)
            {
                double close = Math.Round(100d + 11d * Math.Sin(i * 0.34d) + i * 0.45d, 2);
                double open = Math.Round(prev + 0.8d * Math.Sin(i * 0.9d), 2);
                double high = Math.Round(Math.Max(open, close) + 1.4d + 0.9d * Math.Abs(Math.Cos(i * 0.5d)), 2);
                double low = Math.Round(Math.Min(open, close) - 1.2d - 0.8d * Math.Abs(Math.Sin(i * 0.7d)), 2);
                double volume = Math.Round(1200d + 600d * Math.Abs(Math.Sin(i * 0.4d)) + (i % 5) * 90d, 0);
                items.Add(new DemoItem
                {
                    Date = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Open = open,
                    High = high,
                    Low = low,
                    Close = close,
                    Volume = volume
                });
                prev = close;
                day = day.AddDays(1);
            }

            IntervalSeries = new FluentChartIntervalSeries
            {
                Name = Localized("示例指数", "Sample Index"),
                ItemsSource = items,
                OpenPath = "Open",
                HighPath = "High",
                LowPath = "Low",
                ClosePath = "Close",
                VolumePath = "Volume",
                LabelPath = "Date"
            };
            ShowVolume = true;
            RefreshData();
        }
    }
}

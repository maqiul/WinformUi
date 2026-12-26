using System;
using System.Collections;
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
    /// Bar chart: vertical or horizontal, side by side, stacked or percent stacked, with floating range bars,
    /// histogram binning, pictographic bars and the zoom window shared by the Cartesian charts.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PointClicked")]
    [DefaultProperty("Series")]
    [Description("Bar chart: vertical or horizontal, grouped, stacked, percent stacked, ranges and histograms.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentChartControlDesigner))]
    public class FluentBarChart : FluentChartZoomBase
    {
        private readonly FluentChartSeriesCollection _series = new FluentChartSeriesCollection();
        private FluentChartOrientation _orientation = FluentChartOrientation.Vertical;
        private FluentChartGroupMode _groupMode = FluentChartGroupMode.SideBySide;
        private double _barWidthRatio = 0.6d;
        private double _barGap = 2d;
        private double _cornerRadius = 2d;
        private bool _stackTotalLabel;
        private int _histogramBins;
        private FluentChartHistogramRule _histogramBinRule = FluentChartHistogramRule.Auto;
        private IEnumerable _rangeItemsSource;
        private string _startPath = string.Empty;
        private string _endPath = string.Empty;
        private FluentChartSymbolKind _symbolKind = FluentChartSymbolKind.None;
        private double _symbolSizeRatio = 1d;
        private HistogramResult _lastHistogram;

        /// <summary>Creates an empty bar chart.</summary>
        public FluentBarChart()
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

        /// <summary>Direction bars grow in.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartOrientation.Vertical)]
        [Description("Direction bars grow in.")]
        public FluentChartOrientation Orientation
        {
            get { return _orientation; }
            set
            {
                if (_orientation == value)
                {
                    return;
                }

                _orientation = value;
                InvalidateChart();
            }
        }

        /// <summary>How series share a category slot.</summary>
        [Category("Data")]
        [DefaultValue(FluentChartGroupMode.SideBySide)]
        [Description("How series share a category slot.")]
        public FluentChartGroupMode GroupMode
        {
            get { return _groupMode; }
            set
            {
                if (_groupMode == value)
                {
                    return;
                }

                _groupMode = value;
                InvalidateChart();
            }
        }

        /// <summary>Width of the bar band inside a category slot as a fraction of the slot, 0.1..1.</summary>
        [Category("Fluent")]
        [DefaultValue(0.6d)]
        [Description("Width of the bar band inside a category slot as a fraction of the slot, 0.1..1.")]
        public double BarWidthRatio
        {
            get { return _barWidthRatio; }
            set
            {
                double wanted = ChartMath.Coerce(value, 0.6d, 0.1d, 1d);
                if (Math.Abs(_barWidthRatio - wanted) < 1e-12)
                {
                    return;
                }

                _barWidthRatio = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Gap in DIP between neighbouring bars inside a group, 0..64.</summary>
        [Category("Fluent")]
        [DefaultValue(2d)]
        [Description("Gap in DIP between neighbouring bars inside a group, 0..64.")]
        public double BarGap
        {
            get { return _barGap; }
            set
            {
                double wanted = ChartMath.Coerce(value, 2d, 0d, 64d);
                if (Math.Abs(_barGap - wanted) < 1e-12)
                {
                    return;
                }

                _barGap = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Corner radius of the outer and inner bar ends in DIP, 0..16.</summary>
        [Category("Fluent")]
        [DefaultValue(2d)]
        [Description("Corner radius of the outer and inner bar ends in DIP, 0..16.")]
        public double CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                double wanted = ChartMath.Coerce(value, 2d, 0d, 16d);
                if (Math.Abs(_cornerRadius - wanted) < 1e-12)
                {
                    return;
                }

                _cornerRadius = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Writes the stack total beyond the outermost bar of every slot.</summary>
        [Category("Fluent")]
        [DefaultValue(false)]
        [Description("Writes the stack total beyond the outermost bar of every slot.")]
        public bool StackTotalLabel
        {
            get { return _stackTotalLabel; }
            set
            {
                if (_stackTotalLabel == value)
                {
                    return;
                }

                _stackTotalLabel = value;
                InvalidateChart();
            }
        }

        /// <summary>Histogram bin count: 0 disables histogram mode, -1 lets the rule pick the bin count, positive values fix it.</summary>
        [Category("Data")]
        [DefaultValue(0)]
        [Description("Histogram bin count: 0 disables histogram mode, -1 lets the rule pick the bin count, positive values fix it.")]
        public int HistogramBins
        {
            get { return _histogramBins; }
            set
            {
                int wanted = value < 0 ? -1 : ChartMath.CoerceInt(value, 0, 512);
                if (_histogramBins == wanted)
                {
                    return;
                }

                _histogramBins = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Rule that picks the bin count when HistogramBins is -1.</summary>
        [Category("Data")]
        [DefaultValue(FluentChartHistogramRule.Auto)]
        [Description("Rule that picks the bin count when HistogramBins is -1.")]
        public FluentChartHistogramRule HistogramBinRule
        {
            get { return _histogramBinRule; }
            set
            {
                if (_histogramBinRule == value)
                {
                    return;
                }

                _histogramBinRule = value;
                InvalidateChart();
            }
        }

        /// <summary>Entries carrying a start and an end value for floating range bars; setting it makes ValuePath and Series values unused.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("Entries carrying a start and an end value for floating range bars.")]
        public IEnumerable RangeItemsSource
        {
            get { return _rangeItemsSource; }
            set
            {
                if (ReferenceEquals(_rangeItemsSource, value))
                {
                    return;
                }

                _rangeItemsSource = value;
                InvalidateChart();
            }
        }

        /// <summary>Dotted path to the numeric start of a range entry.</summary>
        [Category("Data")]
        [DefaultValue("")]
        [Description("Dotted path to the numeric start of a range entry.")]
        public string StartPath
        {
            get { return _startPath; }
            set
            {
                string wanted = value ?? string.Empty;
                if (_startPath == wanted)
                {
                    return;
                }

                _startPath = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Dotted path to the numeric end of a range entry.</summary>
        [Category("Data")]
        [DefaultValue("")]
        [Description("Dotted path to the numeric end of a range entry.")]
        public string EndPath
        {
            get { return _endPath; }
            set
            {
                string wanted = value ?? string.Empty;
                if (_endPath == wanted)
                {
                    return;
                }

                _endPath = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Symbol bars are clipped to when pictographic bars are wanted; None draws plain rounded bars.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartSymbolKind.None)]
        [Description("Symbol bars are clipped to when pictographic bars are wanted; None draws plain rounded bars.")]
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

        /// <summary>Scale of the pictogram symbol relative to the thinnest bar edge, 0.1..2.</summary>
        [Category("Fluent")]
        [DefaultValue(1d)]
        [Description("Scale of the pictogram symbol relative to the thinnest bar edge, 0.1..2.")]
        public double SymbolSizeRatio
        {
            get { return _symbolSizeRatio; }
            set
            {
                double wanted = ChartMath.Coerce(value, 1d, 0.1d, 2d);
                if (Math.Abs(_symbolSizeRatio - wanted) < 1e-12)
                {
                    return;
                }

                _symbolSizeRatio = wanted;
                InvalidateChart();
            }
        }

        internal HistogramResult DebugHistogram
        {
            get { return _lastHistogram; }
        }

        private void OnSeriesChanged(object sender, EventArgs e)
        {
            InvalidateChart();
        }

        internal override int LegendItemCountDefault
        {
            get
            {
                if (_rangeItemsSource != null || _histogramBins != 0)
                {
                    return 1;
                }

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

        private sealed class BarSeriesData
        {
            public FluentChartSeries Source;
            public int Index;
            public string Name;
            public Color Color;
            public bool Visible;
            public double[] Values;
            public double[] Base;
            public double[] RangeStart;
            public double[] RangeEnd;
            public string[] Labels;
            public int Count;
            public bool Stacked;
            public string StackKey;
            public int GroupIndex;
            public FluentChartSymbolKind Symbol;
        }

        private struct BarShape
        {
            public int SeriesIndex;
            public int Slot;
            public RectangleF Rect;
            public float Radius;
            public bool TopLeft;
            public bool TopRight;
            public bool BottomRight;
            public bool BottomLeft;
            public double Value;
        }

        private sealed class BarLayout : ChartLayout
        {
            public bool Horizontal;
            public bool IsRange;
            public bool IsHistogram;
            public HistogramResult Histogram;
            public int SlotStart;
            public int SlotEnd;
            public int SlotCount;
            public int FullCount;
            public string[] SlotLabels = new string[0];
            public double VMin;
            public double VMax;
            public double VStep;
            public double[] VTicks = new double[0];
            public float PlotLeftW;
            public float PlotRightW;
            public float TopTitleH;
            public float TopPad;
            public float BottomRow;
            public float XTitleH;
            public float XLabelY;
            public float XTitleY;
            public PointF YTitlePos;
            public int CatStep = 1;
            public float SlotH;
            public float ValueLabelMaxW;
            public float SlotPx;
            public float Band;
            public float BarThickness;
            public float BarGapPx;
            public int GroupCount = 1;
            public bool Overlapped;
            public int OverlapCount;
            public int TotalPoints;
            public List<BarSeriesData> Series = new List<BarSeriesData>();

            public float CatCenter(int slot)
            {
                float ratio = (slot - SlotStart + 0.5f) / Math.Max(1, SlotCount);
                return Horizontal
                    ? Plot.Top + ratio * Plot.Height
                    : Plot.Left + ratio * Plot.Width;
            }

            public float MapTick(double value)
            {
                double span = VMax - VMin;
                if (Math.Abs(span) < 1e-12)
                {
                    span = 1d;
                }

                double ratio = (value - VMin) / span;
                return Horizontal
                    ? (float)(Plot.Left + ratio * Plot.Width)
                    : (float)(Plot.Bottom - ratio * Plot.Height);
            }

            public float MapValue(double value)
            {
                float mapped = MapTick(value);
                float size = Horizontal ? Plot.Width : Plot.Height;
                float margin = size + 4f;
                float lo = (Horizontal ? Plot.Left : Plot.Top) - margin;
                float hi = (Horizontal ? Plot.Right : Plot.Bottom) + margin;
                return Math.Max(lo, Math.Min(hi, mapped));
            }
        }

        internal override ChartLayout BuildLayout(Graphics g, float width, float height, float scale)
        {
            var l = new BarLayout
            {
                Width = width,
                Height = height,
                Scale = scale,
                Horizontal = _orientation == FluentChartOrientation.Horizontal
            };
            _lastHistogram = null;
            BuildSeries(l);
            LayoutChrome(g, l, scale);
            l.Plot = l.Content;

            int full = 0;
            bool anyVisible = false;
            int visibleSeries = 0;
            foreach (BarSeriesData sd in l.Series)
            {
                if (!sd.Visible)
                {
                    continue;
                }

                anyVisible = true;
                visibleSeries++;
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
            l.TotalPoints = full;
            int start = (int)Math.Floor(ZoomLo * full + 1e-9);
            int end = (int)Math.Ceiling(ZoomHi * full - 1e-9) - 1;
            start = ChartMath.CoerceInt(start, 0, full - 1);
            end = ChartMath.CoerceInt(end, start, full - 1);
            l.SlotStart = start;
            l.SlotEnd = end;
            l.SlotCount = end - start + 1;

            BarSeriesData owner = null;
            foreach (BarSeriesData sd in l.Series)
            {
                if (sd.Visible && (owner == null || sd.Count > owner.Count))
                {
                    owner = sd;
                }
            }

            l.SlotLabels = ChartCart.BuildSlotLabels(start, end, owner != null && owner.Labels != null ? owner.Labels : new string[0], null);

            bool percent = _groupMode == FluentChartGroupMode.Percent && !l.IsRange && !l.IsHistogram;
            double dataMin = double.PositiveInfinity;
            double dataMax = double.NegativeInfinity;
            bool anyFinite = false;
            foreach (BarSeriesData sd in l.Series)
            {
                if (!sd.Visible)
                {
                    continue;
                }

                for (int k = start; k <= end; k++)
                {
                    if (k >= sd.Count)
                    {
                        continue;
                    }

                    if (l.IsRange)
                    {
                        double a = sd.RangeStart[k];
                        double b = sd.RangeEnd[k];
                        if (!ChartMath.IsFinite(a) || !ChartMath.IsFinite(b))
                        {
                            continue;
                        }

                        anyFinite = true;
                        double lo = Math.Min(a, b);
                        double hi = Math.Max(a, b);
                        if (lo < dataMin)
                        {
                            dataMin = lo;
                        }

                        if (hi > dataMax)
                        {
                            dataMax = hi;
                        }
                    }
                    else
                    {
                        double v = sd.Values[k];
                        if (!ChartMath.IsFinite(v))
                        {
                            continue;
                        }

                        anyFinite = true;
                        if (v < dataMin)
                        {
                            dataMin = v;
                        }

                        if (v > dataMax)
                        {
                            dataMax = v;
                        }
                    }
                }
            }

            if (!anyFinite)
            {
                l.Empty = true;
                return l;
            }

            if (!l.IsRange && !percent)
            {
                dataMin = Math.Min(dataMin, 0d);
                dataMax = Math.Max(dataMax, 0d);
            }

            ChartNice nice = ChartMath.NiceAxis(dataMin, dataMax, LeftAxisMin, LeftAxisMax, percent);
            l.VMin = nice.Min;
            l.VMax = nice.Max;
            l.VStep = nice.Step;
            l.VTicks = nice.Ticks;

            AssignGroups(l);

            bool suffixed = false;
            for (int pass = 0; pass < 2; pass++)
            {
                LayoutChrome(g, l, scale);
                LayoutPlot(g, l, scale);
                float slotPx = (l.Horizontal ? l.Plot.Height : l.Plot.Width) / Math.Max(1, l.SlotCount);
                float ratio = l.IsHistogram ? 1f : (float)_barWidthRatio;
                float band = slotPx * ratio;
                float gapPx = l.IsHistogram ? 0f : (float)_barGap * scale;
                l.SlotPx = slotPx;
                l.Band = band;
                l.BarGapPx = gapPx;
                bool overlapNow = !l.IsHistogram && _groupMode == FluentChartGroupMode.SideBySide
                    && visibleSeries > 1 && band / visibleSeries < 2f * scale;
                l.Overlapped = overlapNow;
                l.OverlapCount = overlapNow ? visibleSeries : 0;
                l.BarThickness = overlapNow
                    ? band
                    : Math.Max(1f, band / Math.Max(1, l.GroupCount) - gapPx);
                if (overlapNow == suffixed || l.IsHistogram)
                {
                    break;
                }

                suffixed = overlapNow;
                if (overlapNow)
                {
                    foreach (ChartLegendItem item in l.LegendItems)
                    {
                        if (item.Visible)
                        {
                            item.Text = item.Text + " ×" + visibleSeries.ToString(CultureInfo.CurrentCulture);
                        }
                    }
                }
            }

            if (l.Plot.Width < FluentChartLimits.MinPlotSize * scale || l.Plot.Height < FluentChartLimits.MinPlotSize * scale)
            {
                l.TooSmall = true;
            }

            return l;
        }

        private void AssignGroups(BarLayout l)
        {
            if (l.IsRange || l.IsHistogram)
            {
                foreach (BarSeriesData sd in l.Series)
                {
                    sd.GroupIndex = 0;
                }

                l.GroupCount = 1;
                return;
            }

            if (_groupMode == FluentChartGroupMode.SideBySide)
            {
                int g = 0;
                foreach (BarSeriesData sd in l.Series)
                {
                    if (!sd.Visible)
                    {
                        continue;
                    }

                    sd.GroupIndex = g++;
                }

                l.GroupCount = Math.Max(1, g);
                return;
            }

            var keys = new List<string>();
            foreach (BarSeriesData sd in l.Series)
            {
                if (sd.Visible && !keys.Contains(sd.StackKey))
                {
                    keys.Add(sd.StackKey);
                }
            }

            foreach (BarSeriesData sd in l.Series)
            {
                sd.GroupIndex = sd.StackKey == null ? 0 : Math.Max(0, keys.IndexOf(sd.StackKey));
            }

            l.GroupCount = Math.Max(1, keys.Count);
        }

        private void LayoutPlot(Graphics g, BarLayout l, float scale)
        {
            Font font = FluentTypography.Caption;
            int lineH = Measure(g, "0", font).Height;
            float gap = 6f * scale;
            RectangleF content = l.Content;

            float valMax = 0f;
            for (int i = 0; i < l.VTicks.Length; i++)
            {
                Size sz = Measure(g, FormatTick(l.VTicks[i], l.VStep), font);
                if (sz.Width > valMax)
                {
                    valMax = sz.Width;
                }
            }

            float topTitleH = string.IsNullOrEmpty(YAxisTitle) ? 0f : lineH + 2f * scale;
            float bottomRow = lineH + 4f * scale;
            float xTitleH = string.IsNullOrEmpty(XAxisTitle) ? 0f : lineH + 2f * scale;
            l.TopTitleH = topTitleH;
            l.BottomRow = bottomRow;
            l.XTitleH = xTitleH;
            l.YTitlePos = new PointF(content.X, content.Y);

            if (!l.Horizontal)
            {
                float leftW = valMax > 0f ? valMax + gap : 0f;
                float rightW = 2f * scale;
                float topPad = lineH * 0.5f + 2f * scale;
                float plotX = content.X + leftW;
                float plotY = content.Y + topTitleH + topPad;
                l.Plot = new RectangleF(
                    plotX,
                    plotY,
                    Math.Max(0f, content.Right - rightW - plotX),
                    Math.Max(0f, content.Bottom - xTitleH - bottomRow - plotY));
                l.PlotLeftW = leftW;
                l.PlotRightW = rightW;
                l.TopPad = topPad;
                l.CatStep = 1;
                l.SlotH = 0f;
            }
            else
            {
                float topPad = 2f * scale;
                float availH = content.Height - topTitleH - topPad - bottomRow - xTitleH;
                float slotH = availH / Math.Max(1, l.SlotCount);
                float minGap = lineH + 2f * scale;
                int catStep = 1;
                if (slotH > 0f && slotH < minGap)
                {
                    catStep = (int)Math.Ceiling(minGap / slotH);
                }

                if (catStep < 1)
                {
                    catStep = 1;
                }

                float catMax = 0f;
                for (int i = 0; i < l.SlotLabels.Length; i += catStep)
                {
                    Size sz = Measure(g, l.SlotLabels[i], font);
                    if (sz.Width > catMax)
                    {
                        catMax = sz.Width;
                    }
                }

                float leftW = catMax > 0f ? catMax + gap : 0f;
                float rightW = valMax > 0f ? valMax / 2f + 4f * scale : 2f * scale;
                float plotX = content.X + leftW;
                float plotY = content.Y + topTitleH + topPad;
                l.Plot = new RectangleF(
                    plotX,
                    plotY,
                    Math.Max(0f, content.Right - rightW - plotX),
                    Math.Max(0f, availH));
                l.PlotLeftW = leftW;
                l.PlotRightW = rightW;
                l.TopPad = topPad;
                l.CatStep = catStep;
                l.SlotH = slotH;
                l.ValueLabelMaxW = valMax;
            }

            l.XLabelY = l.Plot.Bottom + 2f * scale;
            l.XTitleY = content.Bottom - lineH - 2f * scale;
        }

        private void BuildSeries(BarLayout l)
        {
            if (_rangeItemsSource != null)
            {
                BuildRange(l);
                return;
            }

            if (_histogramBins != 0)
            {
                BuildHistogram(l);
                return;
            }

            List<FluentChartSeries> defined = DefinedSeries();
            var all = new List<BarSeriesData>(defined.Count);
            for (int i = 0; i < defined.Count; i++)
            {
                FluentChartSeries src = defined[i];
                string name = SeriesName(src, i);
                Color color = src != null && !src.Color.IsEmpty ? src.Color : SeriesColor(i);
                bool visible = src == null || src.Visible;
                string group = src != null ? (src.StackGroup ?? string.Empty) : string.Empty;
                var sd = new BarSeriesData
                {
                    Source = src,
                    Index = i,
                    Name = name,
                    Color = color,
                    Visible = visible,
                    Stacked = _groupMode != FluentChartGroupMode.SideBySide,
                    StackKey = group.Length > 0 ? "g:" + group : "s:" + i.ToString(CultureInfo.InvariantCulture),
                    Symbol = src != null && src.SymbolKind.HasValue ? src.SymbolKind.Value : _symbolKind
                };
                l.LegendItems.Add(new ChartLegendItem
                {
                    Text = name,
                    Color = color,
                    Visible = visible,
                    Interactive = _series.Count > 0,
                    Index = i
                });

                SeriesPoints points = src != null
                    ? ChartData.ReadSeries(src, FluentChartLimits.MaxPointCount)
                    : new SeriesPoints { Values = new double[0], Xs = new double[0], Labels = new string[0] };
                sd.Count = points.Count;
                sd.Labels = points.Labels;
                sd.Values = points.Values;
                all.Add(sd);
            }

            if (_groupMode != FluentChartGroupMode.SideBySide)
            {
                ApplyStacking(all);
            }

            l.Series = all;
        }

        private void BuildRange(BarLayout l)
        {
            l.IsRange = true;
            FluentChartSeries src = _series.Count > 0 ? _series[0] : null;
            string name = src != null && !string.IsNullOrEmpty(src.Name) ? src.Name : Localized("区间", "Range");
            Color color = src != null && !src.Color.IsEmpty ? src.Color : SeriesColor(0);
            bool visible = src == null || src.Visible;
            var starts = new List<double>();
            var ends = new List<double>();
            var labels = new List<string>();
            foreach (object item in _rangeItemsSource)
            {
                double a;
                double b;
                if (!ChartData.TryToDouble(ChartData.ReadPath(item, _startPath), out a))
                {
                    a = double.NaN;
                }

                if (!ChartData.TryToDouble(ChartData.ReadPath(item, _endPath), out b))
                {
                    b = double.NaN;
                }

                starts.Add(a);
                ends.Add(b);
                labels.Add(LabelPath.Length > 0 ? ChartData.ToLabel(ChartData.ReadPath(item, LabelPath)) : null);
                if (starts.Count >= FluentChartLimits.MaxPointCount)
                {
                    break;
                }
            }

            var sd = new BarSeriesData
            {
                Source = src,
                Index = 0,
                Name = name,
                Color = color,
                Visible = visible,
                Count = starts.Count,
                RangeStart = starts.ToArray(),
                RangeEnd = ends.ToArray(),
                Labels = labels.ToArray(),
                GroupIndex = 0,
                Symbol = src != null && src.SymbolKind.HasValue ? src.SymbolKind.Value : _symbolKind
            };
            l.Series.Add(sd);
            l.LegendItems.Add(new ChartLegendItem
            {
                Text = name,
                Color = color,
                Visible = visible,
                Interactive = _series.Count > 0,
                Index = 0
            });
        }

        private void BuildHistogram(BarLayout l)
        {
            l.IsHistogram = true;
            SeriesPoints points;
            if (HasTopLevelData)
            {
                points = ReadTopSeries(FluentChartLimits.MaxPointCount);
            }
            else if (_series.Count > 0)
            {
                points = ChartData.ReadSeries(_series[0], FluentChartLimits.MaxPointCount);
            }
            else
            {
                points = new SeriesPoints { Values = new double[0], Xs = new double[0], Labels = new string[0] };
            }

            int bins = _histogramBins < 0 ? 0 : _histogramBins;
            HistogramResult h = ChartMath.Histogram(points.Values, bins, _histogramBinRule);
            _lastHistogram = h;
            if (h == null || h.Counts == null || h.Counts.Length == 0)
            {
                return;
            }

            int n = h.Counts.Length;
            var labels = new string[n];
            for (int i = 0; i < n; i++)
            {
                labels[i] = CompactNumber(h.Edges[i]) + "–" + CompactNumber(h.Edges[i + 1]);
            }

            string name = Localized("频数", "Frequency");
            Color color = SeriesColor(0);
            var sd = new BarSeriesData
            {
                Index = 0,
                Name = name,
                Color = color,
                Visible = true,
                Count = n,
                Values = h.Counts,
                Labels = labels,
                GroupIndex = 0,
                Symbol = _symbolKind
            };
            l.Series.Add(sd);
            l.Histogram = h;
            l.LegendItems.Add(new ChartLegendItem
            {
                Text = name,
                Color = color,
                Visible = true,
                Interactive = false,
                Index = 0
            });
        }

        private void ApplyStacking(List<BarSeriesData> all)
        {
            var keys = new List<string>();
            foreach (BarSeriesData sd in all)
            {
                if (sd.Visible && !keys.Contains(sd.StackKey))
                {
                    keys.Add(sd.StackKey);
                }
            }

            bool percent = _groupMode == FluentChartGroupMode.Percent;
            foreach (string key in keys)
            {
                var members = new List<BarSeriesData>();
                int max = 0;
                foreach (BarSeriesData sd in all)
                {
                    if (sd.Visible && sd.StackKey == key)
                    {
                        members.Add(sd);
                        if (sd.Count > max)
                        {
                            max = sd.Count;
                        }
                    }
                }

                var totals = new double[max];
                if (percent)
                {
                    foreach (BarSeriesData sd in members)
                    {
                        for (int k = 0; k < sd.Count; k++)
                        {
                            if (ChartMath.IsFinite(sd.Values[k]))
                            {
                                totals[k] += sd.Values[k];
                            }
                        }
                    }
                }

                var cumulative = new double[max];
                foreach (BarSeriesData sd in members)
                {
                    double[] values = new double[sd.Count];
                    double[] bases = new double[sd.Count];
                    for (int k = 0; k < sd.Count; k++)
                    {
                        double raw = sd.Values[k];
                        if (!ChartMath.IsFinite(raw))
                        {
                            values[k] = double.NaN;
                            bases[k] = double.NaN;
                            continue;
                        }

                        if (percent)
                        {
                            double total = totals[k];
                            if (Math.Abs(total) < 1e-12)
                            {
                                values[k] = double.NaN;
                                bases[k] = double.NaN;
                            }
                            else
                            {
                                bases[k] = cumulative[k] / total * 100d;
                                cumulative[k] += raw;
                                values[k] = cumulative[k] / total * 100d;
                            }
                        }
                        else
                        {
                            bases[k] = cumulative[k];
                            cumulative[k] += raw;
                            values[k] = cumulative[k];
                        }
                    }

                    sd.Base = bases;
                    sd.Values = values;
                }
            }
        }

        private static bool IsOuterExtreme(BarLayout l, BarSeriesData sd, int slot, double value)
        {
            double max = double.NegativeInfinity;
            double min = double.PositiveInfinity;
            foreach (BarSeriesData other in l.Series)
            {
                if (!other.Visible || !other.Stacked || other.GroupIndex != sd.GroupIndex || slot >= other.Count)
                {
                    continue;
                }

                double v = other.Values[slot];
                if (!ChartMath.IsFinite(v))
                {
                    continue;
                }

                if (v > max)
                {
                    max = v;
                }

                if (v < min)
                {
                    min = v;
                }
            }

            if (!ChartMath.IsFinite(max))
            {
                return true;
            }

            return value >= 0d ? value >= max - 1e-9 : value <= min + 1e-9;
        }

        private bool TryGetBar(BarLayout l, BarSeriesData sd, int slot, float t, out BarShape shape)
        {
            shape = new BarShape();
            if (slot < l.SlotStart || slot > l.SlotEnd || slot < 0 || slot >= sd.Count || l.Band <= 0f || l.BarThickness <= 0f)
            {
                return false;
            }

            double baseVal;
            double endFinal;
            if (l.IsRange)
            {
                double a = sd.RangeStart[slot];
                double b = sd.RangeEnd[slot];
                if (!ChartMath.IsFinite(a) || !ChartMath.IsFinite(b))
                {
                    return false;
                }

                baseVal = a;
                endFinal = b;
            }
            else
            {
                double v = sd.Values[slot];
                if (!ChartMath.IsFinite(v))
                {
                    return false;
                }

                baseVal = sd.Base != null && ChartMath.IsFinite(sd.Base[slot]) ? sd.Base[slot] : 0d;
                endFinal = v;
            }

            double endVal = baseVal + (endFinal - baseVal) * ChartMath.Clamp(t, 0f, 1f);
            if (Math.Abs(endVal - baseVal) < 1e-12)
            {
                return false;
            }

            float center = l.CatCenter(slot);
            float thickness = l.BarThickness;
            float groupCenter = l.Overlapped || l.GroupCount <= 1
                ? center
                : center - l.Band / 2f + (l.Band / l.GroupCount) * (sd.GroupIndex + 0.5f);

            float p1 = l.MapValue(baseVal);
            float p2 = l.MapValue(endVal);
            float lo = Math.Min(p1, p2);
            float hi = Math.Max(p1, p2);
            if (hi - lo < 0.01f)
            {
                return false;
            }

            RectangleF rect = l.Horizontal
                ? new RectangleF(lo, groupCenter - thickness / 2f, hi - lo, thickness)
                : new RectangleF(groupCenter - thickness / 2f, lo, thickness, hi - lo);

            bool tl = false;
            bool tr = false;
            bool br = false;
            bool bl = false;
            float radius;
            if (l.IsHistogram)
            {
                radius = 0f;
            }
            else if (l.IsRange)
            {
                tl = true;
                tr = true;
                br = true;
                bl = true;
                radius = (float)_cornerRadius * l.Scale;
            }
            else if (sd.Stacked)
            {
                bool outerAtEnd = Math.Abs(endVal) >= Math.Abs(baseVal);
                double outerVal = outerAtEnd ? endVal : baseVal;
                double otherVal = outerAtEnd ? baseVal : endVal;
                bool highSide = outerVal >= otherVal;
                if (IsOuterExtreme(l, sd, slot, outerVal))
                {
                    if (l.Horizontal)
                    {
                        if (highSide)
                        {
                            tr = true;
                            br = true;
                        }
                        else
                        {
                            tl = true;
                            bl = true;
                        }
                    }
                    else
                    {
                        if (highSide)
                        {
                            tl = true;
                            tr = true;
                        }
                        else
                        {
                            bl = true;
                            br = true;
                        }
                    }
                }

                radius = (float)_cornerRadius * l.Scale;
            }
            else
            {
                bool highSide = endVal >= baseVal;
                if (l.Horizontal)
                {
                    if (highSide)
                    {
                        tr = true;
                        br = true;
                    }
                    else
                    {
                        tl = true;
                        bl = true;
                    }
                }
                else
                {
                    if (highSide)
                    {
                        tl = true;
                        tr = true;
                    }
                    else
                    {
                        bl = true;
                        br = true;
                    }
                }

                radius = (float)_cornerRadius * l.Scale;
            }

            shape = new BarShape
            {
                SeriesIndex = sd.Index,
                Slot = slot,
                Rect = rect,
                Radius = radius,
                TopLeft = tl,
                TopRight = tr,
                BottomRight = br,
                BottomLeft = bl,
                Value = endVal
            };
            return true;
        }

        // ---------------------------------------------------------------- paint

        private static ChartFrame FrameOf(BarLayout l)
        {
            var axis = new ChartNice { Min = l.VMin, Max = l.VMax, Step = l.VStep, Ticks = l.VTicks };
            return new ChartFrame
            {
                Plot = l.Plot,
                Dual = false,
                Left = axis,
                Right = axis,
                XIsValue = false,
                SlotStart = l.SlotStart,
                SlotEnd = l.SlotEnd,
                SlotCount = l.SlotCount,
                SlotLabels = l.SlotLabels,
                XLabelY = l.XLabelY,
                XTitleY = l.XTitleY,
                YTitlePos = l.YTitlePos
            };
        }

        internal override void PaintChart(Graphics g, ChartLayout layout, float progress)
        {
            var l = (BarLayout)layout;
            FluentPalette p = Palette;
            Color surface = EffectiveSurface();
            float s = l.Scale;
            float t = ChartMath.ClampF(progress, 0f, 1f);

            if (!l.Horizontal)
            {
                ChartCart.PaintFrame(g, FrameOf(l), p, s, true, true, (v, step) => FormatTick(v, l.VStep), XAxisTitle, YAxisTitle);
            }
            else
            {
                PaintHorizontalFrame(g, l, p, s);
            }

            if (t <= 0f)
            {
                return;
            }

            PaintBars(g, l, surface, t, s);

            if (t >= 0.999f)
            {
                PaintStackTotals(g, l, p, s);
                PaintHover(g, l, p, s);
            }
        }

        private void PaintHorizontalFrame(Graphics g, BarLayout l, FluentPalette p, float scale)
        {
            RectangleF plot = l.Plot;
            Font font = FluentTypography.Caption;
            Color color = p.ChartAxisText;
            float s = scale;

            using (Pen pen = ChartDraw.GridPen(p.ChartGridLine, 1f, s))
            {
                for (int i = 0; i < l.VTicks.Length; i++)
                {
                    float x = ChartCart.Snap(l.MapTick(l.VTicks[i]));
                    if (x >= plot.Left - 0.5f && x <= plot.Right + 0.5f)
                    {
                        g.DrawLine(pen, x, plot.Top, x, plot.Bottom);
                    }
                }
            }

            using (var pen = new Pen(p.ChartGridLine, 1f))
            {
                float bottom = ChartCart.Snap(plot.Bottom);
                g.DrawLine(pen, plot.Left, bottom, plot.Right, bottom);
                float left = ChartCart.Snap(plot.Left);
                g.DrawLine(pen, left, plot.Top, left, plot.Bottom);
            }

            int step = Math.Max(1, l.CatStep);
            float avail = step * l.SlotH - 2f * s;
            for (int i = 0; i < l.SlotCount; i += step)
            {
                string text = l.SlotLabels[i];
                if (step > 1)
                {
                    text = FitText(g, text, font, Math.Max(8f * s, avail));
                    if (text.Length == 0)
                    {
                        continue;
                    }
                }

                Size sz = Measure(g, text, font);
                float cy = l.CatCenter(l.SlotStart + i);
                float x = plot.Left - 6f * s - sz.Width;
                float y = cy - sz.Height / 2f;
                FluentGraphics.DrawText(g, text, font, color, new Point((int)Math.Round(x), (int)Math.Round(y)));
            }

            float span = l.VTicks.Length > 1 ? l.MapTick(l.VTicks[1]) - l.MapTick(l.VTicks[0]) : plot.Width;
            int valueStep = 1;
            if (span > 0f && l.ValueLabelMaxW + 8f * s > span)
            {
                valueStep = (int)Math.Ceiling((l.ValueLabelMaxW + 8f * s) / span);
            }

            for (int i = 0; i < l.VTicks.Length; i += Math.Max(1, valueStep))
            {
                float x = l.MapTick(l.VTicks[i]);
                if (x < plot.Left - 1f || x > plot.Right + 1f)
                {
                    continue;
                }

                string text = FormatTick(l.VTicks[i], l.VStep);
                Size sz = Measure(g, text, font);
                float tx = Math.Max(plot.Left + 1f * s, Math.Min(plot.Right - sz.Width - 1f * s, x - sz.Width / 2f));
                FluentGraphics.DrawText(g, text, font, color, new Point((int)Math.Round(tx), (int)Math.Round(l.XLabelY)));
            }

            if (!string.IsNullOrEmpty(XAxisTitle))
            {
                Size sz = Measure(g, XAxisTitle, font);
                float tx = plot.Left + Math.Max(0f, (plot.Width - sz.Width) / 2f);
                FluentGraphics.DrawText(g, XAxisTitle, font, color, new Point((int)Math.Round(tx), (int)Math.Round(l.XTitleY)));
            }

            if (!string.IsNullOrEmpty(YAxisTitle))
            {
                FluentGraphics.DrawText(g, YAxisTitle, font, color, new Point((int)Math.Round(l.YTitlePos.X), (int)Math.Round(l.YTitlePos.Y)));
            }
        }

        private void PaintBars(Graphics g, BarLayout l, Color surface, float t, float s)
        {
            foreach (BarSeriesData sd in l.Series)
            {
                if (!sd.Visible)
                {
                    continue;
                }

                for (int slot = l.SlotStart; slot <= l.SlotEnd; slot++)
                {
                    BarShape shape;
                    if (!TryGetBar(l, sd, slot, t, out shape))
                    {
                        continue;
                    }

                    using (GraphicsPath path = ChartDraw.BarCorners(shape.Rect, shape.Radius, shape.TopLeft, shape.TopRight, shape.BottomRight, shape.BottomLeft))
                    using (var brush = new SolidBrush(AccentColor.Blend(sd.Color, surface)))
                    {
                        if (sd.Symbol != FluentChartSymbolKind.None)
                        {
                            float cx = shape.Rect.X + shape.Rect.Width / 2f;
                            float cy = shape.Rect.Y + shape.Rect.Height / 2f;
                            float radius = Math.Min(shape.Rect.Width, shape.Rect.Height) / 2f * (float)_symbolSizeRatio;
                            if (radius <= 0.1f)
                            {
                                continue;
                            }

                            using (GraphicsPath sym = ChartDraw.SymbolPath(sd.Symbol, cx, cy, radius))
                            {
                                GraphicsState state = g.Save();
                                g.SetClip(sym, CombineMode.Intersect);
                                g.FillPath(brush, path);
                                g.Restore(state);
                            }
                        }
                        else
                        {
                            g.FillPath(brush, path);
                        }
                    }
                }
            }
        }

        private void PaintStackTotals(Graphics g, BarLayout l, FluentPalette p, float s)
        {
            if (!_stackTotalLabel || _groupMode == FluentChartGroupMode.SideBySide || l.IsRange || l.IsHistogram)
            {
                return;
            }

            Font font = FluentTypography.Caption;
            Color color = p.TextFillSecondary;
            for (int slot = l.SlotStart; slot <= l.SlotEnd; slot++)
            {
                for (int gi = 0; gi < l.GroupCount; gi++)
                {
                    double sum = 0d;
                    double top = double.NegativeInfinity;
                    double bottom = double.PositiveInfinity;
                    bool any = false;
                    foreach (BarSeriesData sd in l.Series)
                    {
                        if (!sd.Visible || sd.GroupIndex != gi || slot >= sd.Count)
                        {
                            continue;
                        }

                        double v = sd.Values[slot];
                        if (!ChartMath.IsFinite(v))
                        {
                            continue;
                        }

                        any = true;
                        double b = sd.Base != null && ChartMath.IsFinite(sd.Base[slot]) ? sd.Base[slot] : 0d;
                        if (v > top)
                        {
                            top = v;
                        }

                        if (v < bottom)
                        {
                            bottom = v;
                        }

                        if (b > top)
                        {
                            top = b;
                        }

                        if (b < bottom)
                        {
                            bottom = b;
                        }

                        sum += v - b;
                    }

                    if (!any)
                    {
                        continue;
                    }

                    string text = _groupMode == FluentChartGroupMode.Percent ? "100%" : CompactNumber(sum);
                    Size sz = Measure(g, text, font);
                    double outer = Math.Abs(top) >= Math.Abs(bottom) ? top : bottom;
                    float pos = l.MapValue(outer);
                    float center = l.CatCenter(slot);
                    float groupCenter = l.GroupCount <= 1
                        ? center
                        : center - l.Band / 2f + (l.Band / l.GroupCount) * (gi + 0.5f);
                    float x;
                    float y;
                    if (l.Horizontal)
                    {
                        x = outer >= 0d ? pos + 4f * s : pos - 4f * s - sz.Width;
                        y = groupCenter - sz.Height / 2f;
                    }
                    else
                    {
                        x = groupCenter - sz.Width / 2f;
                        y = outer >= 0d ? pos - sz.Height - 2f * s : pos + 2f * s;
                    }

                    FluentGraphics.DrawText(g, text, font, color, new Point((int)Math.Round(x), (int)Math.Round(y)));
                }
            }
        }

        private void PaintHover(Graphics g, BarLayout l, FluentPalette p, float s)
        {
            if (!ShowHoverVisual)
            {
                return;
            }

            ChartHit hit = ActiveHit;
            if (hit == null || hit.IsEmpty || hit.PointIndex < 0)
            {
                return;
            }

            BarSeriesData sd = FindSeries(l, hit.SeriesIndex);
            if (sd == null || !sd.Visible)
            {
                return;
            }

            BarShape shape;
            if (!TryGetBar(l, sd, hit.PointIndex, 1f, out shape))
            {
                return;
            }

            using (GraphicsPath path = ChartDraw.BarCorners(shape.Rect, shape.Radius, shape.TopLeft, shape.TopRight, shape.BottomRight, shape.BottomLeft))
            using (var pen = new Pen(p.TextFillPrimary, 1.5f * s))
            {
                g.DrawPath(pen, path);
            }
        }

        private static BarSeriesData FindSeries(BarLayout l, int index)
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

        private ChartHit MakeSlotHit(BarLayout l, int slot, int preferredSeries)
        {
            var members = new List<int>();
            foreach (BarSeriesData sd in l.Series)
            {
                if (!sd.Visible)
                {
                    continue;
                }

                BarShape shape;
                if (TryGetBar(l, sd, slot, 1f, out shape))
                {
                    members.Add(sd.Index);
                }
            }

            if (members.Count == 0)
            {
                return new ChartHit();
            }

            int first = preferredSeries >= 0 && members.Contains(preferredSeries) ? preferredSeries : members[0];
            return new ChartHit
            {
                SeriesIndex = first,
                PointIndex = slot,
                SlotIndex = slot,
                SlotSeries = members.ToArray()
            };
        }

        internal override ChartHit HitTestCore(PointF point, ChartLayout layout)
        {
            var l = layout as BarLayout;
            if (l == null || l.SlotCount <= 0)
            {
                return new ChartHit();
            }

            RectangleF plot = l.Plot;
            float s = l.Scale;
            float tol = 4f * s;
            float axisStart = l.Horizontal ? plot.Top : plot.Left;
            float axisEnd = l.Horizontal ? plot.Bottom : plot.Right;
            float crossStart = l.Horizontal ? plot.Left : plot.Top;
            float crossEnd = l.Horizontal ? plot.Right : plot.Bottom;
            float pos = l.Horizontal ? point.Y : point.X;
            float cross = l.Horizontal ? point.X : point.Y;
            if (pos < axisStart - tol || pos > axisEnd + tol || cross < crossStart - tol || cross > crossEnd + tol)
            {
                return new ChartHit();
            }

            int idx = (int)Math.Floor((pos - axisStart) / Math.Max(1f, l.SlotPx));
            idx = Math.Max(0, Math.Min(l.SlotCount - 1, idx));
            int slot = l.SlotStart + idx;
            for (int i = l.Series.Count - 1; i >= 0; i--)
            {
                BarSeriesData sd = l.Series[i];
                if (!sd.Visible)
                {
                    continue;
                }

                BarShape shape;
                if (!TryGetBar(l, sd, slot, 1f, out shape))
                {
                    continue;
                }

                RectangleF rect = RectangleF.Inflate(shape.Rect, 2f * s, 2f * s);
                if (rect.Contains(point))
                {
                    return MakeSlotHit(l, slot, sd.Index);
                }
            }

            return new ChartHit();
        }

        internal override int SelectionSlotCount(ChartLayout layout)
        {
            var l = layout as BarLayout;
            return l == null ? 0 : l.SlotCount;
        }

        internal override ChartHit HitForSlot(ChartLayout layout, int slot)
        {
            var l = layout as BarLayout;
            if (l == null)
            {
                return new ChartHit();
            }

            int index = l.SlotStart + slot;
            if (index < l.SlotStart || index > l.SlotEnd)
            {
                return new ChartHit();
            }

            return MakeSlotHit(l, index, -1);
        }

        private string SlotText(BarLayout l, int slot)
        {
            if (slot < l.SlotStart || slot > l.SlotEnd)
            {
                return (slot + 1).ToString(CultureInfo.CurrentCulture);
            }

            return l.SlotLabels[slot - l.SlotStart];
        }

        internal override FluentChartPointEventArgs DescribeHit(ChartHit hit, ChartLayout layout)
        {
            FluentChartPointEventArgs args = base.DescribeHit(hit, layout);
            var l = layout as BarLayout;
            if (l == null || hit == null || hit.PointIndex < 0)
            {
                return args;
            }

            int slot = hit.PointIndex;
            BarSeriesData sd = FindSeries(l, hit.SeriesIndex);
            if (sd != null)
            {
                args.SeriesName = sd.Name;
                args.X = slot;
                if (slot >= 0 && slot < sd.Count)
                {
                    args.Y = l.IsRange ? sd.RangeEnd[slot] : sd.Values[slot];
                }
            }

            args.Label = SlotText(l, slot);
            return args;
        }

        internal override List<ChartToolTipLine> BuildToolTip(ChartHit hit, ChartLayout layout)
        {
            var l = layout as BarLayout;
            if (l == null || hit == null || hit.PointIndex < 0 || hit.PointIndex < l.SlotStart || hit.PointIndex > l.SlotEnd)
            {
                return null;
            }

            int slot = hit.PointIndex;
            var lines = new List<ChartToolTipLine>();
            lines.Add(new ChartToolTipLine(SlotText(l, slot), true));
            Color surface = EffectiveSurface();
            int[] members = hit.SlotSeries ?? new int[0];
            for (int i = 0; i < members.Length; i++)
            {
                BarSeriesData sd = FindSeries(l, members[i]);
                if (sd == null || slot >= sd.Count)
                {
                    continue;
                }

                if (l.IsRange)
                {
                    double a = sd.RangeStart[slot];
                    double b = sd.RangeEnd[slot];
                    if (!ChartMath.IsFinite(a) || !ChartMath.IsFinite(b))
                    {
                        continue;
                    }

                    lines.Add(new ChartToolTipLine(AccentColor.Blend(sd.Color, surface), sd.Name + ": " + CompactNumber(a) + " – " + CompactNumber(b)));
                }
                else
                {
                    double v = sd.Values[slot];
                    if (!ChartMath.IsFinite(v))
                    {
                        continue;
                    }

                    lines.Add(new ChartToolTipLine(AccentColor.Blend(sd.Color, surface), sd.Name + ": " + FormatTick(v, l.VStep)));
                }
            }

            return lines;
        }

        internal override void ToggleLegendItem(int index, ChartLayout layout)
        {
            if (_series.Count > 0 && _histogramBins == 0)
            {
                ToggleSeriesLegend(_series, index);
            }
        }

        /// <summary>One-line spoken summary: series and bar counts with the largest and smallest value.</summary>
        public override string GetAccessibleSummary()
        {
            int visible = 0;
            int points = 0;
            double maxValue = double.NaN;
            double minValue = double.NaN;
            string maxLabel = string.Empty;
            string minLabel = string.Empty;

            if (_rangeItemsSource != null)
            {
                FluentChartSeries src = _series.Count > 0 ? _series[0] : null;
                if (src == null || src.Visible)
                {
                    visible = 1;
                }

                int idx = 0;
                foreach (object item in _rangeItemsSource)
                {
                    double a;
                    double b;
                    if (ChartData.TryToDouble(ChartData.ReadPath(item, _startPath), out a)
                        && ChartData.TryToDouble(ChartData.ReadPath(item, _endPath), out b))
                    {
                        points++;
                        string label = LabelPath.Length > 0 ? ChartData.ToLabel(ChartData.ReadPath(item, LabelPath)) : null;
                        if (string.IsNullOrEmpty(label))
                        {
                            label = (idx + 1).ToString(CultureInfo.CurrentCulture);
                        }

                        if (double.IsNaN(maxValue) || b > maxValue)
                        {
                            maxValue = b;
                            maxLabel = label;
                        }

                        if (double.IsNaN(minValue) || b < minValue)
                        {
                            minValue = b;
                            minLabel = label;
                        }
                    }

                    idx++;
                    if (idx >= FluentChartLimits.MaxPointCount)
                    {
                        break;
                    }
                }

                return SummarizeSeries(visible, points, maxLabel, maxValue, minLabel, minValue);
            }

            if (_histogramBins != 0)
            {
                SeriesPoints pts;
                if (HasTopLevelData)
                {
                    pts = ReadTopSeries(FluentChartLimits.MaxPointCount);
                }
                else if (_series.Count > 0)
                {
                    pts = ChartData.ReadSeries(_series[0], FluentChartLimits.MaxPointCount);
                }
                else
                {
                    pts = new SeriesPoints { Values = new double[0], Xs = new double[0], Labels = new string[0] };
                }

                int bins = _histogramBins < 0 ? 0 : _histogramBins;
                HistogramResult h = ChartMath.Histogram(pts.Values, bins, _histogramBinRule);
                if (h != null && h.Counts != null)
                {
                    visible = 1;
                    for (int i = 0; i < h.Counts.Length; i++)
                    {
                        double v = h.Counts[i];
                        if (!ChartMath.IsFinite(v))
                        {
                            continue;
                        }

                        points++;
                        string label = CompactNumber(h.Edges[i]) + "–" + CompactNumber(h.Edges[i + 1]);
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

            List<FluentChartSeries> defined = DefinedSeries();
            for (int i = 0; i < defined.Count; i++)
            {
                FluentChartSeries src = defined[i];
                if (src != null && !src.Visible)
                {
                    continue;
                }

                visible++;
                SeriesPoints pts = src != null
                    ? ChartData.ReadSeries(src, FluentChartLimits.MaxPointCount)
                    : new SeriesPoints { Values = new double[0], Xs = new double[0], Labels = new string[0] };
                for (int k = 0; k < pts.Count; k++)
                {
                    double v = pts.Values[k];
                    if (!ChartMath.IsFinite(v))
                    {
                        continue;
                    }

                    points++;
                    string label = pts.Labels != null && k < pts.Labels.Length && !string.IsNullOrEmpty(pts.Labels[k])
                        ? pts.Labels[k]
                        : (k + 1).ToString(CultureInfo.CurrentCulture);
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

            public double Value { get; set; }
        }

        internal void ApplyDemoData()
        {
            string[] quarters = IsChineseUi
                ? new[] { "一季度", "二季度", "三季度", "四季度", "一季度(去)", "二季度(去)" }
                : new[] { "Q1", "Q2", "Q3", "Q4", "Q1 prev", "Q2 prev" };
            double[][] sets =
            {
                new double[] { 42, 58, 65, 51, 36, 47 },
                new double[] { 30, 36, 41, 38, 26, 31 },
                new double[] { 22, 28, 30, 27, 18, 24 }
            };
            string[] names = IsChineseUi ? new[] { "华东", "华北", "华南" } : new[] { "East", "North", "South" };
            _series.Clear();
            for (int sIdx = 0; sIdx < sets.Length; sIdx++)
            {
                var items = new List<DemoItem>();
                for (int i = 0; i < quarters.Length; i++)
                {
                    items.Add(new DemoItem { Label = quarters[i], Value = sets[sIdx][i] });
                }

                _series.Add(new FluentChartSeries
                {
                    Name = names[sIdx],
                    ItemsSource = items,
                    ValuePath = "Value",
                    LabelPath = "Label"
                });
            }

            RefreshData();
        }
    }
}

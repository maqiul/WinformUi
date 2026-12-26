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
    /// Line and area chart with category or value x axis, optional stacking, dual value axes,
    /// LTTB downsampling for dense series and a zoom window shared with the other Cartesian charts.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PointClicked")]
    [DefaultProperty("Series")]
    [Description("Line, spline, area and step chart with zoom, tooltips and legend toggles.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentChartControlDesigner))]
    public class FluentLineChart : FluentChartZoomBase
    {
        private readonly FluentChartSeriesCollection _series = new FluentChartSeriesCollection();
        private FluentChartAxisKind _xAxisKind = FluentChartAxisKind.Category;
        private bool _showArea;
        private byte _areaOpacity = 46;
        private bool _areaGradient = true;
        private bool _smooth;
        private FluentChartStackMode _stackMode = FluentChartStackMode.None;
        private double _strokeThickness = 2d;
        private bool _showMarker = true;
        private double _markerRadius = 3d;
        private bool _showGridLines = true;
        private bool _showAxisLines = true;

        /// <summary>Creates an empty line chart.</summary>
        public FluentLineChart()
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

        /// <summary>Kind of the horizontal axis; Time and Log are reserved and rejected.</summary>
        [Category("Data")]
        [DefaultValue(FluentChartAxisKind.Category)]
        [Description("Kind of the horizontal axis; Time and Log are reserved and rejected.")]
        public FluentChartAxisKind XAxisKind
        {
            get { return _xAxisKind; }
            set
            {
                if (value != FluentChartAxisKind.Category && value != FluentChartAxisKind.Value)
                {
                    throw new ArgumentException("Only Category and Value are supported; Time and Log are reserved.", nameof(value));
                }

                if (_xAxisKind == value)
                {
                    return;
                }

                _xAxisKind = value;
                InvalidateChart();
            }
        }

        /// <summary>Fills the area under each line.</summary>
        [Category("Fluent")]
        [DefaultValue(false)]
        [Description("Fills the area under each line.")]
        public bool ShowArea
        {
            get { return _showArea; }
            set
            {
                if (_showArea == value)
                {
                    return;
                }

                _showArea = value;
                InvalidateChart();
            }
        }

        /// <summary>Alpha of the area fill at its top edge, 0..255.</summary>
        [Category("Fluent")]
        [DefaultValue((byte)46)]
        [Description("Alpha of the area fill at its top edge, 0..255.")]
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

        /// <summary>Fades the area fill from the top of the plot down to transparent.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Fades the area fill from the top of the plot down to transparent.")]
        public bool AreaGradient
        {
            get { return _areaGradient; }
            set
            {
                if (_areaGradient == value)
                {
                    return;
                }

                _areaGradient = value;
                InvalidateChart();
            }
        }

        /// <summary>Draws Catmull-Rom curves (tension 1/6) instead of straight segments.</summary>
        [Category("Fluent")]
        [DefaultValue(false)]
        [Description("Draws Catmull-Rom curves (tension 1/6) instead of straight segments.")]
        public bool Smooth
        {
            get { return _smooth; }
            set
            {
                if (_smooth == value)
                {
                    return;
                }

                _smooth = value;
                InvalidateChart();
            }
        }

        /// <summary>Stacks series that share a StackGroup; Percent fixes the axis at 0..100.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartStackMode.None)]
        [Description("Stacks series that share a StackGroup; Percent fixes the axis at 0..100.")]
        public FluentChartStackMode StackMode
        {
            get { return _stackMode; }
            set
            {
                if (_stackMode == value)
                {
                    return;
                }

                _stackMode = value;
                InvalidateChart();
            }
        }

        /// <summary>Stroke thickness in DIP, clamped to 0.5..24.</summary>
        [Category("Fluent")]
        [DefaultValue(2d)]
        [Description("Stroke thickness in DIP, clamped to 0.5..24.")]
        public double StrokeThickness
        {
            get { return _strokeThickness; }
            set
            {
                double clamped = ChartMath.Coerce(value, 2d, 0.5d, 24d);
                if (Math.Abs(_strokeThickness - clamped) < 1e-9)
                {
                    return;
                }

                _strokeThickness = clamped;
                InvalidateChart();
            }
        }

        /// <summary>Draws a marker per point while the densest series holds 120 points or fewer.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draws a marker per point while the densest series holds 120 points or fewer.")]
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

        /// <summary>Marker radius in DIP, clamped to 1..12.</summary>
        [Category("Fluent")]
        [DefaultValue(3d)]
        [Description("Marker radius in DIP, clamped to 1..12.")]
        public double MarkerRadius
        {
            get { return _markerRadius; }
            set
            {
                double clamped = ChartMath.Coerce(value, 3d, 1d, 12d);
                if (Math.Abs(_markerRadius - clamped) < 1e-9)
                {
                    return;
                }

                _markerRadius = clamped;
                InvalidateChart();
            }
        }

        /// <summary>Draws dashed grid lines at the ticks.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draws dashed grid lines at the ticks.")]
        public bool ShowGridLines
        {
            get { return _showGridLines; }
            set
            {
                if (_showGridLines == value)
                {
                    return;
                }

                _showGridLines = value;
                InvalidateChart();
            }
        }

        /// <summary>Draws the solid axis lines along the plot edges.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draws the solid axis lines along the plot edges.")]
        public bool ShowAxisLines
        {
            get { return _showAxisLines; }
            set
            {
                if (_showAxisLines == value)
                {
                    return;
                }

                _showAxisLines = value;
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

        private sealed class LineSeriesData
        {
            public FluentChartSeries Source;
            public int Index;
            public string Name;
            public Color Color;
            public DashStyle Dash;
            public int AxisId;
            public string StackGroup;
            public bool Visible;
            public double[] X;
            public double[] Raw;
            public double[] Y;
            public double[] CumBefore;
            public string[] Labels;
            public int Count;
        }

        private sealed class LineLayout : ChartLayout
        {
            public List<LineSeriesData> Series = new List<LineSeriesData>();
            public int SlotStart;
            public int SlotEnd;
            public int SlotCount;
            public int FullCount;
            public bool XIsValue;
            public double XMin;
            public double XMax;
            public double XStep;
            public double[] XTicks = new double[0];
            public string[] SlotLabels = new string[0];
            public bool Dual;
            public double YMin;
            public double YMax;
            public double YStep;
            public double[] YTicks = new double[0];
            public double RYMin;
            public double RYMax;
            public double RYStep;
            public double[] RYTicks = new double[0];
            public bool Markers;
            public float PlotLeftW;
            public float PlotRightW;
            public float TopTitleH;
            public float TopPad;
            public float BottomRow;
            public float XTitleH;
        }

        internal override ChartLayout BuildLayout(Graphics g, float width, float height, float scale)
        {
            var l = new LineLayout { Width = width, Height = height, Scale = scale };
            BuildSeries(l);
            LayoutChrome(g, l, scale);
            l.Plot = l.Content;

            int full = 0;
            bool anyVisible = false;
            foreach (LineSeriesData sd in l.Series)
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
            l.XIsValue = _xAxisKind == FluentChartAxisKind.Value;
            int start = (int)Math.Floor(ZoomLo * full + 1e-9);
            int end = (int)Math.Ceiling(ZoomHi * full - 1e-9) - 1;
            start = ChartMath.CoerceInt(start, 0, full - 1);
            end = ChartMath.CoerceInt(end, start, full - 1);
            l.SlotStart = start;
            l.SlotEnd = end;
            l.SlotCount = end - start + 1;

            bool hasLeft = false;
            bool hasRight = false;
            foreach (LineSeriesData sd in l.Series)
            {
                if (!sd.Visible)
                {
                    continue;
                }

                if (sd.AxisId == 1)
                {
                    hasRight = true;
                }
                else
                {
                    hasLeft = true;
                }
            }

            l.Dual = hasLeft && hasRight;
            double lMin = double.PositiveInfinity, lMax = double.NegativeInfinity;
            double rMin = double.PositiveInfinity, rMax = double.NegativeInfinity;
            double xMin = double.PositiveInfinity, xMax = double.NegativeInfinity;
            bool anyFinite = false;
            bool percent = _stackMode == FluentChartStackMode.Percent;
            foreach (LineSeriesData sd in l.Series)
            {
                if (!sd.Visible)
                {
                    continue;
                }

                bool right = l.Dual && sd.AxisId == 1;
                for (int k = start; k <= end; k++)
                {
                    if (k >= sd.Count || !ChartMath.IsFinite(sd.Y[k]))
                    {
                        continue;
                    }

                    anyFinite = true;
                    double v = sd.Y[k];
                    if (right)
                    {
                        if (v < rMin)
                        {
                            rMin = v;
                        }

                        if (v > rMax)
                        {
                            rMax = v;
                        }
                    }
                    else
                    {
                        if (v < lMin)
                        {
                            lMin = v;
                        }

                        if (v > lMax)
                        {
                            lMax = v;
                        }
                    }

                    if (l.XIsValue)
                    {
                        double x = sd.X[k];
                        if (ChartMath.IsFinite(x))
                        {
                            if (x < xMin)
                            {
                                xMin = x;
                            }

                            if (x > xMax)
                            {
                                xMax = x;
                            }
                        }
                    }
                }
            }

            if (!anyFinite)
            {
                l.Empty = true;
                return l;
            }

            ChartNice leftNice = AxisNice(lMin, lMax, LeftAxisMin, LeftAxisMax, percent);
            l.YMin = leftNice.Min;
            l.YMax = leftNice.Max;
            l.YStep = leftNice.Step;
            l.YTicks = leftNice.Ticks;
            if (l.Dual)
            {
                ChartNice rightNice = AxisNice(rMin, rMax, RightAxisMin, RightAxisMax, percent);
                l.RYMin = rightNice.Min;
                l.RYMax = rightNice.Max;
                l.RYStep = rightNice.Step;
                l.RYTicks = rightNice.Ticks;
            }
            else
            {
                l.RYMin = l.YMin;
                l.RYMax = l.YMax;
                l.RYStep = l.YStep;
                l.RYTicks = l.YTicks;
            }

            if (l.XIsValue)
            {
                if (!ChartMath.IsFinite(xMin) || !ChartMath.IsFinite(xMax))
                {
                    l.Empty = true;
                    return l;
                }

                ChartNice xNice = ChartMath.Nice(xMin, xMax, 5);
                l.XMin = xNice.Min;
                l.XMax = xNice.Max;
                l.XStep = xNice.Step;
                l.XTicks = xNice.Ticks;
                if (l.XMax - l.XMin < 1e-12)
                {
                    l.XMax = l.XMin + 1d;
                }
            }
            else
            {
                LineSeriesData owner = null;
                for (int i = 0; i < l.Series.Count; i++)
                {
                    LineSeriesData sd = l.Series[i];
                    if (sd.Visible && (owner == null || sd.Count > owner.Count))
                    {
                        owner = sd;
                    }
                }

                var labels = new string[l.SlotCount];
                for (int sIdx = 0; sIdx < l.SlotCount; sIdx++)
                {
                    int k = start + sIdx;
                    string text = null;
                    if (owner != null && owner.Labels != null && k < owner.Labels.Length)
                    {
                        text = owner.Labels[k];
                    }

                    if (string.IsNullOrEmpty(text))
                    {
                        text = (k + 1).ToString(CultureInfo.CurrentCulture);
                    }

                    labels[sIdx] = text;
                }

                l.SlotLabels = labels;
            }

            int totalPoints = 1;
            foreach (LineSeriesData sd in l.Series)
            {
                if (sd.Visible && sd.Count > totalPoints)
                {
                    totalPoints = sd.Count;
                }
            }

            l.Markers = _showMarker && totalPoints <= 120;

            float gap = 6f * scale;
            Font font = FluentTypography.Caption;
            int lineH = Measure(g, "0", font).Height;

            var leftLabels = new string[l.YTicks.Length];
            float leftMax = 0f;
            for (int i = 0; i < l.YTicks.Length; i++)
            {
                leftLabels[i] = FormatTick(l.YTicks[i], l.YStep);
                Size sz = Measure(g, leftLabels[i], font);
                if (sz.Width > leftMax)
                {
                    leftMax = sz.Width;
                }
            }

            float rightMax = 0f;
            if (l.Dual)
            {
                for (int i = 0; i < l.RYTicks.Length; i++)
                {
                    Size sz = Measure(g, FormatTick(l.RYTicks[i], l.RYStep), font);
                    if (sz.Width > rightMax)
                    {
                        rightMax = sz.Width;
                    }
                }
            }

            RectangleF content = l.Content;
            float leftW = leftMax > 0f ? leftMax + gap : 0f;
            float rightW = l.Dual ? rightMax + gap + 2f * scale : 2f * scale;
            float topTitleH = string.IsNullOrEmpty(YAxisTitle) ? 0f : lineH + 2f * scale;
            float topPad = lineH * 0.5f + 2f * scale;
            float bottomRow = lineH + 4f * scale;
            float xTitleH = string.IsNullOrEmpty(XAxisTitle) ? 0f : lineH + 2f * scale;

            float plotX = content.X + leftW;
            float plotY = content.Y + topTitleH + topPad;
            float plotW = content.Right - rightW - plotX;
            float plotH = content.Bottom - xTitleH - bottomRow - plotY;
            l.Plot = new RectangleF(plotX, plotY, Math.Max(0f, plotW), Math.Max(0f, plotH));
            l.PlotLeftW = leftW;
            l.PlotRightW = rightW;
            l.TopTitleH = topTitleH;
            l.TopPad = topPad;
            l.BottomRow = bottomRow;
            l.XTitleH = xTitleH;
            if (l.Plot.Width < FluentChartLimits.MinPlotSize * scale || l.Plot.Height < FluentChartLimits.MinPlotSize * scale)
            {
                l.TooSmall = true;
            }

            return l;
        }

        private void BuildSeries(LineLayout l)
        {
            List<FluentChartSeries> defined = DefinedSeries();
            var all = new List<LineSeriesData>(defined.Count);
            for (int i = 0; i < defined.Count; i++)
            {
                FluentChartSeries src = defined[i];
                string name = SeriesName(src, i);
                Color color = src != null && !src.Color.IsEmpty ? src.Color : SeriesColor(i);
                var sd = new LineSeriesData
                {
                    Source = src,
                    Index = i,
                    Name = name,
                    Color = color,
                    Dash = SeriesDash(i, src != null ? src.DashStyle : DashStyle.Solid),
                    AxisId = src != null ? src.AxisId : 0,
                    StackGroup = src != null && !string.IsNullOrEmpty(src.StackGroup)
                        ? "g:" + src.StackGroup
                        : "s:" + i.ToString(CultureInfo.InvariantCulture),
                    Visible = src == null || src.Visible
                };
                l.LegendItems.Add(new ChartLegendItem
                {
                    Text = name,
                    Color = color,
                    Visible = sd.Visible,
                    Interactive = _series.Count > 0,
                    Index = i
                });

                SeriesPoints points = src != null ? ChartData.ReadSeries(src, FluentChartLimits.MaxPointCount) : new SeriesPoints { Values = new double[0], Xs = new double[0], Labels = new string[0] };
                int count = points.Count;
                sd.Count = count;
                sd.Labels = points.Labels;
                sd.Raw = points.Values;
                sd.X = new double[count];
                sd.Y = new double[count];
                for (int k = 0; k < count; k++)
                {
                    double xv = points.Xs[k];
                    sd.X[k] = _xAxisKind == FluentChartAxisKind.Value && ChartMath.IsFinite(xv) ? xv : k;
                    sd.Y[k] = points.Values[k];
                }

                all.Add(sd);
            }

            if (_stackMode != FluentChartStackMode.None)
            {
                // Named stack groups: series with the same StackGroup share one running total.
                var groupOrder = new List<string>();
                foreach (LineSeriesData sd in all)
                {
                    if (sd.Visible && !groupOrder.Contains(sd.StackGroup))
                    {
                        groupOrder.Add(sd.StackGroup);
                    }
                }

                foreach (string key in groupOrder)
                {
                    var members = new List<LineSeriesData>();
                    int groupMax = 0;
                    foreach (LineSeriesData sd in all)
                    {
                        if (sd.Visible && sd.StackGroup == key)
                        {
                            members.Add(sd);
                            if (sd.Count > groupMax)
                            {
                                groupMax = sd.Count;
                            }
                        }
                    }

                    var totals = new double[groupMax];
                    if (_stackMode == FluentChartStackMode.Percent)
                    {
                        foreach (LineSeriesData sd in members)
                        {
                            for (int k = 0; k < sd.Count; k++)
                            {
                                if (ChartMath.IsFinite(sd.Raw[k]))
                                {
                                    totals[k] += sd.Raw[k];
                                }
                            }
                        }
                    }

                    var cumulative = new double[groupMax];
                    foreach (LineSeriesData sd in members)
                    {
                        double[] plotted = new double[sd.Count];
                        double[] before = new double[sd.Count];
                        for (int k = 0; k < sd.Count; k++)
                        {
                            double raw = sd.Raw[k];
                            if (!ChartMath.IsFinite(raw))
                            {
                                plotted[k] = double.NaN;
                                before[k] = double.NaN;
                                continue;
                            }

                            if (_stackMode == FluentChartStackMode.Percent)
                            {
                                double total = totals[k];
                                if (Math.Abs(total) < 1e-12)
                                {
                                    plotted[k] = double.NaN;
                                    before[k] = double.NaN;
                                }
                                else
                                {
                                    before[k] = cumulative[k] / total * 100d;
                                    cumulative[k] += raw;
                                    plotted[k] = cumulative[k] / total * 100d;
                                }
                            }
                            else
                            {
                                before[k] = cumulative[k];
                                cumulative[k] += raw;
                                plotted[k] = cumulative[k];
                            }
                        }

                        sd.Y = plotted;
                        sd.CumBefore = before;
                    }
                }
            }

            l.Series = all;
        }

        private static ChartNice AxisNice(double dataMin, double dataMax, double pinMin, double pinMax, bool percent)
        {
            bool noData = !ChartMath.IsFinite(dataMin) || !ChartMath.IsFinite(dataMax);
            bool noPin = !ChartMath.IsFinite(pinMin) && !ChartMath.IsFinite(pinMax);
            if (noData && noPin && !percent)
            {
                return new ChartNice { Min = 0d, Max = 1d, Step = 1d, Ticks = new[] { 0d, 1d } };
            }

            double min = percent ? 0d : (noData ? 0d : dataMin);
            double max = percent ? 100d : (noData ? 1d : dataMax);
            if (ChartMath.IsFinite(pinMin))
            {
                min = pinMin;
            }

            if (ChartMath.IsFinite(pinMax))
            {
                max = pinMax;
            }

            return ChartMath.Nice(min, max, 5);
        }

        private static float MapY(LineLayout l, LineSeriesData sd, double value)
        {
            bool right = l.Dual && sd != null && sd.AxisId == 1;
            double min = right ? l.RYMin : l.YMin;
            double max = right ? l.RYMax : l.YMax;
            double span = max - min;
            if (Math.Abs(span) < 1e-12)
            {
                span = 1d;
            }

            double ratio = (value - min) / span;
            float y = (float)(l.Plot.Bottom - ratio * l.Plot.Height);
            float margin = l.Plot.Height + 4f;
            return Math.Max(l.Plot.Top - margin, Math.Min(l.Plot.Bottom + margin, y));
        }

        private static float MapYAxis(LineLayout l, double value, bool right)
        {
            double min = right ? l.RYMin : l.YMin;
            double max = right ? l.RYMax : l.YMax;
            double span = max - min;
            if (Math.Abs(span) < 1e-12)
            {
                span = 1d;
            }

            return (float)(l.Plot.Bottom - (value - min) / span * l.Plot.Height);
        }

        private static float SlotCenter(LineLayout l, int slot)
        {
            return l.Plot.Left + (slot - l.SlotStart + 0.5f) * l.Plot.Width / Math.Max(1, l.SlotCount);
        }

        private static float ValueX(LineLayout l, double x)
        {
            double span = l.XMax - l.XMin;
            if (Math.Abs(span) < 1e-12)
            {
                span = 1d;
            }

            return (float)(l.Plot.Left + (x - l.XMin) / span * l.Plot.Width);
        }

        private static float PointX(LineLayout l, LineSeriesData sd, int index)
        {
            return l.XIsValue ? ValueX(l, sd.X[index]) : SlotCenter(l, index);
        }

        private static float Snap(float value)
        {
            return (float)Math.Floor(value) + 0.5f;
        }

        // ---------------------------------------------------------------- paint

        internal override void PaintChart(Graphics g, ChartLayout layout, float progress)
        {
            var l = (LineLayout)layout;
            FluentPalette p = Palette;
            Color surface = EffectiveSurface();
            float s = l.Scale;
            RectangleF plot = l.Plot;
            Font font = FluentTypography.Caption;

            if (_showGridLines)
            {
                using (Pen pen = ChartDraw.GridPen(p.ChartGridLine, 1f, s))
                {
                    for (int i = 0; i < l.YTicks.Length; i++)
                    {
                        float y = Snap(MapYAxis(l, l.YTicks[i], false));
                        if (y >= plot.Top - 0.5f && y <= plot.Bottom + 0.5f)
                        {
                            g.DrawLine(pen, plot.Left, y, plot.Right, y);
                        }
                    }

                    if (l.Dual)
                    {
                        for (int i = 0; i < l.RYTicks.Length; i++)
                        {
                            float y = Snap(MapYAxis(l, l.RYTicks[i], true));
                            if (y >= plot.Top - 0.5f && y <= plot.Bottom + 0.5f && !SameTick(l.YTicks, l.RYTicks[i]))
                            {
                                g.DrawLine(pen, plot.Left, y, plot.Right, y);
                            }
                        }
                    }

                    if (l.XIsValue)
                    {
                        for (int i = 0; i < l.XTicks.Length; i++)
                        {
                            float x = Snap(ValueX(l, l.XTicks[i]));
                            if (x >= plot.Left - 0.5f && x <= plot.Right + 0.5f)
                            {
                                g.DrawLine(pen, x, plot.Top, x, plot.Bottom);
                            }
                        }
                    }
                }
            }

            if (_showAxisLines)
            {
                using (var pen = new Pen(p.ChartGridLine, 1f))
                {
                    float bottom = Snap(plot.Bottom);
                    g.DrawLine(pen, plot.Left, bottom, plot.Right, bottom);
                    float left = Snap(plot.Left);
                    g.DrawLine(pen, left, plot.Top, left, plot.Bottom);
                    if (l.Dual)
                    {
                        float right = Snap(plot.Right);
                        g.DrawLine(pen, right, plot.Top, right, plot.Bottom);
                    }
                }
            }

            PaintAxisText(g, l, font, p.ChartAxisText);

            float reveal = ChartMath.ClampF(progress, 0f, 1f);
            if (reveal <= 0f)
            {
                return;
            }

            foreach (LineSeriesData sd in l.Series)
            {
                if (!sd.Visible)
                {
                    continue;
                }

                List<RunPoint>[] runs = BuildRuns(l, sd);
                List<RunPoint>[] drawn = Downsample(l, runs);
                GraphicsState state = g.Save();
                g.SetClip(new RectangleF(plot.X, plot.Top - 2f * s, plot.Width * reveal, plot.Height + 4f * s), CombineMode.Intersect);
                try
                {
                    if (_showArea)
                    {
                        PaintArea(g, l, sd, drawn, s);
                    }

                    PaintLine(g, l, sd, drawn, s);
                }
                finally
                {
                    g.Restore(state);
                }

                if (l.Markers)
                {
                    PaintMarkers(g, l, sd, reveal, s);
                }
            }

            if (reveal >= 0.999f)
            {
                PaintHover(g, l, surface, s);
            }
        }

        private static bool SameTick(double[] ticks, double value)
        {
            for (int i = 0; i < ticks.Length; i++)
            {
                if (Math.Abs(ticks[i] - value) < 1e-9)
                {
                    return true;
                }
            }

            return false;
        }

        private void PaintAxisText(Graphics g, LineLayout l, Font font, Color color)
        {
            RectangleF plot = l.Plot;
            float s = l.Scale;
            float gap = 6f * s;
            for (int i = 0; i < l.YTicks.Length; i++)
            {
                float y = MapYAxis(l, l.YTicks[i], false);
                if (y < plot.Top - 1f || y > plot.Bottom + 1f)
                {
                    continue;
                }

                string text = FormatTick(l.YTicks[i], l.YStep);
                Size sz = Measure(g, text, font);
                float x = plot.Left - gap - sz.Width;
                float ty = y - sz.Height / 2f;
                FluentGraphics.DrawText(g, text, font, color, new Point((int)Math.Round(x), (int)Math.Round(ty)));
            }

            if (l.Dual)
            {
                for (int i = 0; i < l.RYTicks.Length; i++)
                {
                    float y = MapYAxis(l, l.RYTicks[i], true);
                    if (y < plot.Top - 1f || y > plot.Bottom + 1f)
                    {
                        continue;
                    }

                    string text = FormatTick(l.RYTicks[i], l.RYStep);
                    Size sz = Measure(g, text, font);
                    float x = plot.Right + gap;
                    float ty = y - sz.Height / 2f;
                    FluentGraphics.DrawText(g, text, font, color, new Point((int)Math.Round(x), (int)Math.Round(ty)));
                }
            }

            float labelY = plot.Bottom + 2f * s;
            if (l.XIsValue)
            {
                PaintValueXTicks(g, l, font, color, labelY);
            }
            else
            {
                PaintCategoryLabels(g, l, font, color, labelY);
            }

            int lineH = Measure(g, "0", font).Height;
            if (!string.IsNullOrEmpty(XAxisTitle))
            {
                Size sz = Measure(g, XAxisTitle, font);
                float tx = plot.Left + Math.Max(0f, (plot.Width - sz.Width) / 2f);
                float ty = l.Content.Bottom - lineH - 2f * s;
                FluentGraphics.DrawText(g, XAxisTitle, font, color, new Point((int)Math.Round(tx), (int)Math.Round(ty)));
            }

            if (!string.IsNullOrEmpty(YAxisTitle))
            {
                FluentGraphics.DrawText(g, YAxisTitle, font, color, new Point((int)Math.Round(l.Content.X), (int)Math.Round(l.Content.Y)));
            }
        }

        private void PaintCategoryLabels(Graphics g, LineLayout l, Font font, Color color, float y)
        {
            int n = l.SlotCount;
            if (n <= 0)
            {
                return;
            }

            float s = l.Scale;
            float gapX = 8f * s;
            float slotW = l.Plot.Width / n;
            var widths = new float[n];
            float maxW = 0f;
            for (int i = 0; i < n; i++)
            {
                Size sz = Measure(g, l.SlotLabels[i], font);
                widths[i] = sz.Width;
                if (sz.Width > maxW)
                {
                    maxW = sz.Width;
                }
            }

            int step = 1;
            if (maxW + gapX > slotW)
            {
                step = (int)Math.Ceiling((maxW + gapX) / Math.Max(1f, slotW));
            }

            if (step >= n && n > 1)
            {
                float firstW = widths[0];
                float lastW = widths[n - 1];
                float leftX = l.Plot.Left + 2f * s;
                float rightX = l.Plot.Right - lastW - 2f * s;
                FluentGraphics.DrawText(g, l.SlotLabels[0], font, color, new Point((int)Math.Round(leftX), (int)Math.Round(y)));
                if (leftX + firstW + gapX <= rightX)
                {
                    FluentGraphics.DrawText(g, l.SlotLabels[n - 1], font, color, new Point((int)Math.Round(rightX), (int)Math.Round(y)));
                }

                return;
            }

            float avail = step > 1 ? step * slotW - gapX : slotW;
            for (int i = 0; i < n; i += step)
            {
                string text = l.SlotLabels[i];
                if (step > 1)
                {
                    text = FitText(g, text, font, avail);
                    if (text.Length == 0)
                    {
                        continue;
                    }
                }

                Size sz = Measure(g, text, font);
                float cx = l.Plot.Left + (i + 0.5f) * slotW;
                float x = cx - sz.Width / 2f;
                x = Math.Max(l.Plot.Left + 2f * s, Math.Min(l.Plot.Right - sz.Width - 2f * s, x));
                FluentGraphics.DrawText(g, text, font, color, new Point((int)Math.Round(x), (int)Math.Round(y)));
            }
        }

        private void PaintValueXTicks(Graphics g, LineLayout l, Font font, Color color, float y)
        {
            if (l.XTicks.Length == 0)
            {
                return;
            }

            float s = l.Scale;
            float gapX = 8f * s;
            var labels = new string[l.XTicks.Length];
            float maxW = 0f;
            for (int i = 0; i < l.XTicks.Length; i++)
            {
                labels[i] = FormatTick(l.XTicks[i], l.XStep);
                Size sz = Measure(g, labels[i], font);
                if (sz.Width > maxW)
                {
                    maxW = sz.Width;
                }
            }

            float span = l.XTicks.Length > 1 ? ValueX(l, l.XTicks[1]) - ValueX(l, l.XTicks[0]) : l.Plot.Width;
            int step = 1;
            if (span > 0f && maxW + gapX > span)
            {
                step = (int)Math.Ceiling((maxW + gapX) / span);
            }

            float avail = step > 1 ? step * span - gapX : span;
            for (int i = 0; i < l.XTicks.Length; i += Math.Max(1, step))
            {
                float x = ValueX(l, l.XTicks[i]);
                if (x < l.Plot.Left - 1f || x > l.Plot.Right + 1f)
                {
                    continue;
                }

                string text = labels[i];
                if (step > 1)
                {
                    text = FitText(g, text, font, Math.Max(10f * s, avail));
                }

                if (text.Length == 0)
                {
                    continue;
                }

                Size sz = Measure(g, text, font);
                float tx = Math.Max(l.Plot.Left + 2f * s, Math.Min(l.Plot.Right - sz.Width - 2f * s, x - sz.Width / 2f));
                FluentGraphics.DrawText(g, text, font, color, new Point((int)Math.Round(tx), (int)Math.Round(y)));
            }
        }

        private struct RunPoint
        {
            public float X;
            public float Y;
            public float BottomY;
        }

        private List<RunPoint>[] BuildRuns(LineLayout l, LineSeriesData sd)
        {
            var runs = new List<List<RunPoint>>();
            List<RunPoint> current = null;
            bool stacked = _stackMode != FluentChartStackMode.None && sd.CumBefore != null;
            for (int k = l.SlotStart; k <= l.SlotEnd; k++)
            {
                if (k >= sd.Count || !ChartMath.IsFinite(sd.Y[k]))
                {
                    current = null;
                    continue;
                }

                float x = PointX(l, sd, k);
                float y = MapY(l, sd, sd.Y[k]);
                float bottom = l.Plot.Bottom;
                if (stacked)
                {
                    double cb = sd.CumBefore[k];
                    bottom = ChartMath.IsFinite(cb) ? MapY(l, sd, cb) : l.Plot.Bottom;
                }

                bottom = Math.Max(l.Plot.Top, Math.Min(l.Plot.Bottom, bottom));
                if (current == null)
                {
                    current = new List<RunPoint>();
                    runs.Add(current);
                }

                current.Add(new RunPoint { X = x, Y = y, BottomY = bottom });
            }

            var result = new List<RunPoint>[runs.Count];
            for (int i = 0; i < runs.Count; i++)
            {
                result[i] = runs[i];
            }

            return result;
        }

        private static List<RunPoint>[] Downsample(LineLayout l, List<RunPoint>[] runs)
        {
            int threshold = (int)Math.Floor(l.Plot.Width / 2f);
            if (threshold < 3)
            {
                threshold = 3;
            }

            int total = 0;
            for (int i = 0; i < runs.Length; i++)
            {
                total += runs[i].Count;
            }

            if (total <= threshold)
            {
                return runs;
            }

            var result = new List<RunPoint>[runs.Length];
            for (int r = 0; r < runs.Length; r++)
            {
                List<RunPoint> run = runs[r];
                int runThr = Math.Max(3, (int)Math.Floor(threshold * (double)run.Count / total));
                if (run.Count <= runThr || run.Count < 4)
                {
                    result[r] = run;
                    continue;
                }

                var xs = new double[run.Count];
                var ys = new double[run.Count];
                for (int i = 0; i < run.Count; i++)
                {
                    xs[i] = run[i].X;
                    ys[i] = run[i].Y;
                }

                int[] idx = ChartMath.LargestTriangle(xs, ys, runThr);
                var sampled = new List<RunPoint>(idx.Length);
                for (int i = 0; i < idx.Length; i++)
                {
                    sampled.Add(run[idx[i]]);
                }

                result[r] = sampled;
            }

            return result;
        }

        private static PointF ClampPoint(PointF point, RectangleF bounds)
        {
            return new PointF(Math.Max(bounds.Left, Math.Min(bounds.Right, point.X)), Math.Max(bounds.Top, Math.Min(bounds.Bottom, point.Y)));
        }

        private static void AddSmoothCurve(GraphicsPath path, List<RunPoint> run, RectangleF clamp)
        {
            int n = run.Count;
            if (n < 2)
            {
                return;
            }

            for (int i = 0; i < n - 1; i++)
            {
                var p1 = new PointF(run[i].X, run[i].Y);
                var p2 = new PointF(run[i + 1].X, run[i + 1].Y);
                PointF p0 = i > 0 ? new PointF(run[i - 1].X, run[i - 1].Y) : p1;
                PointF p3 = i + 2 < n ? new PointF(run[i + 2].X, run[i + 2].Y) : p2;
                var c1 = new PointF(p1.X + (p2.X - p0.X) / 6f, p1.Y + (p2.Y - p0.Y) / 6f);
                var c2 = new PointF(p2.X - (p3.X - p1.X) / 6f, p2.Y - (p3.Y - p1.Y) / 6f);
                path.AddBezier(p1, ClampPoint(c1, clamp), ClampPoint(c2, clamp), p2);
            }
        }

        private void PaintArea(Graphics g, LineLayout l, LineSeriesData sd, List<RunPoint>[] runs, float s)
        {
            if (runs.Length == 0 || _areaOpacity <= 0)
            {
                return;
            }

            RectangleF plot = l.Plot;
            Color top = Color.FromArgb(_areaOpacity, sd.Color);
            Color bottom = Color.FromArgb(0, sd.Color);
            Brush brush;
            if (_areaGradient && plot.Height > 1f)
            {
                try
                {
                    brush = new LinearGradientBrush(new PointF(plot.Left, plot.Top), new PointF(plot.Left, plot.Bottom + 1f), top, bottom);
                }
                catch (ArgumentException)
                {
                    brush = new SolidBrush(top);
                }
            }
            else
            {
                brush = new SolidBrush(top);
            }

            RectangleF clamp = RectangleF.Inflate(plot, 2f * s, 2f * s);
            using (brush)
            {
                for (int r = 0; r < runs.Length; r++)
                {
                    List<RunPoint> run = runs[r];
                    if (run.Count == 0)
                    {
                        continue;
                    }

                    using (var path = new GraphicsPath())
                    {
                        path.AddLine(run[0].X, run[0].BottomY, run[0].X, run[0].Y);
                        if (run.Count >= 2)
                        {
                            if (_smooth)
                            {
                                AddSmoothCurve(path, run, clamp);
                            }
                            else
                            {
                                for (int i = 1; i < run.Count; i++)
                                {
                                    path.AddLine(run[i - 1].X, run[i - 1].Y, run[i].X, run[i].Y);
                                }
                            }
                        }

                        RunPoint last = run[run.Count - 1];
                        path.AddLine(last.X, last.Y, last.X, last.BottomY);
                        for (int i = run.Count - 2; i >= 0; i--)
                        {
                            path.AddLine(run[i + 1].X, run[i + 1].BottomY, run[i].X, run[i].BottomY);
                        }

                        path.CloseFigure();
                        g.FillPath(brush, path);
                    }
                }
            }
        }

        private void PaintLine(Graphics g, LineLayout l, LineSeriesData sd, List<RunPoint>[] runs, float s)
        {
            Color color = AccentColor.Blend(sd.Color, EffectiveSurface());
            using (var pen = new Pen(color, (float)_strokeThickness * s))
            {
                pen.DashStyle = sd.Dash;
                pen.LineJoin = LineJoin.Round;
                if (sd.Dash != DashStyle.Solid)
                {
                    pen.DashCap = DashCap.Round;
                }
                else
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                }

                RectangleF clamp = RectangleF.Inflate(l.Plot, 2f * s, 2f * s);
                for (int r = 0; r < runs.Length; r++)
                {
                    List<RunPoint> run = runs[r];
                    if (run.Count < 2)
                    {
                        continue;
                    }

                    using (var path = new GraphicsPath())
                    {
                        if (_smooth)
                        {
                            AddSmoothCurve(path, run, clamp);
                        }
                        else
                        {
                            var pts = new PointF[run.Count];
                            for (int i = 0; i < run.Count; i++)
                            {
                                pts[i] = new PointF(run[i].X, run[i].Y);
                            }

                            path.AddLines(pts);
                        }

                        g.DrawPath(pen, path);
                    }
                }
            }
        }

        private void PaintMarkers(Graphics g, LineLayout l, LineSeriesData sd, float reveal, float s)
        {
            Color color = AccentColor.Blend(sd.Color, EffectiveSurface());
            FluentChartSymbolKind kind = sd.Source != null && sd.Source.SymbolKind.HasValue ? sd.Source.SymbolKind.Value : FluentChartSymbolKind.Circle;
            float radius = (float)_markerRadius * s;
            float limitX = l.Plot.Left + l.Plot.Width * reveal + 0.01f;
            for (int k = l.SlotStart; k <= l.SlotEnd; k++)
            {
                if (k >= sd.Count || !ChartMath.IsFinite(sd.Y[k]))
                {
                    continue;
                }

                float x = PointX(l, sd, k);
                if (reveal < 0.999f && x > limitX)
                {
                    continue;
                }

                ChartDraw.FillSymbol(g, kind, x, MapY(l, sd, sd.Y[k]), radius, color);
            }
        }

        private void PaintHover(Graphics g, LineLayout l, Color surface, float s)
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

            int slot = hit.PointIndex;
            if (slot < l.SlotStart || slot > l.SlotEnd)
            {
                return;
            }

            if (!l.XIsValue)
            {
                using (var pen = new Pen(Palette.ChartGridLine, 1f))
                {
                    float gx = Snap(SlotCenter(l, slot));
                    g.DrawLine(pen, gx, l.Plot.Top, gx, l.Plot.Bottom);
                }
            }

            int[] members = hit.SlotSeries;
            if (members == null)
            {
                return;
            }

            float r = Math.Max(4.5f, (float)_markerRadius + 1.5f) * s;
            for (int i = 0; i < members.Length; i++)
            {
                LineSeriesData sd = FindSeries(l, members[i]);
                if (sd == null || slot >= sd.Count || !ChartMath.IsFinite(sd.Y[slot]))
                {
                    continue;
                }

                float x = PointX(l, sd, slot);
                float y = MapY(l, sd, sd.Y[slot]);
                using (var back = new SolidBrush(surface))
                {
                    g.FillEllipse(back, x - r, y - r, r * 2f, r * 2f);
                }

                float inner = r - 1.5f * s;
                using (var fill = new SolidBrush(AccentColor.Blend(sd.Color, surface)))
                {
                    g.FillEllipse(fill, x - inner, y - inner, inner * 2f, inner * 2f);
                }
            }
        }

        private static LineSeriesData FindSeries(LineLayout l, int index)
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

        private ChartHit MakeSlotHit(LineLayout l, int slot, bool valueMode, float pointerX, float tolerance)
        {
            var tmp = new int[l.Series.Count];
            int count = 0;
            foreach (LineSeriesData sd in l.Series)
            {
                if (!sd.Visible || slot < 0 || slot >= sd.Count || !ChartMath.IsFinite(sd.Y[slot]))
                {
                    continue;
                }

                if (valueMode && Math.Abs(PointX(l, sd, slot) - pointerX) > tolerance)
                {
                    continue;
                }

                tmp[count++] = sd.Index;
            }

            if (count == 0)
            {
                return new ChartHit();
            }

            var members = new int[count];
            Array.Copy(tmp, members, count);
            return new ChartHit { SeriesIndex = members[0], PointIndex = slot, SlotIndex = slot, SlotSeries = members };
        }

        internal override ChartHit HitTestCore(PointF point, ChartLayout layout)
        {
            var l = layout as LineLayout;
            if (l == null)
            {
                return new ChartHit();
            }

            RectangleF plot = l.Plot;
            float s = l.Scale;
            float pad = 4f * s;
            if (point.Y < plot.Top - pad || point.Y > plot.Bottom + pad || point.X < plot.Left - pad || point.X > plot.Right + pad)
            {
                return new ChartHit();
            }

            if (!l.XIsValue)
            {
                float slotW = plot.Width / Math.Max(1, l.SlotCount);
                int slot = l.SlotStart + (int)Math.Floor((point.X - plot.Left) / Math.Max(1f, slotW));
                if (slot < l.SlotStart)
                {
                    if (point.X < plot.Left - pad)
                    {
                        return new ChartHit();
                    }

                    slot = l.SlotStart;
                }

                if (slot > l.SlotEnd)
                {
                    if (point.X > plot.Right + pad)
                    {
                        return new ChartHit();
                    }

                    slot = l.SlotEnd;
                }

                return MakeSlotHit(l, slot, false, point.X, 0f);
            }

            int best = -1;
            float bestDistance = float.MaxValue;
            foreach (LineSeriesData sd in l.Series)
            {
                if (!sd.Visible)
                {
                    continue;
                }

                for (int k = l.SlotStart; k <= l.SlotEnd; k++)
                {
                    if (k >= sd.Count || !ChartMath.IsFinite(sd.Y[k]))
                    {
                        continue;
                    }

                    float distance = Math.Abs(PointX(l, sd, k) - point.X);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = k;
                    }
                }
            }

            if (best < 0)
            {
                return new ChartHit();
            }

            float spacing = plot.Width / Math.Max(1, l.SlotEnd - l.SlotStart);
            float tolerance = spacing / 2f + pad;
            if (bestDistance > tolerance)
            {
                return new ChartHit();
            }

            return MakeSlotHit(l, best, true, point.X, spacing / 2f + pad);
        }

        internal override int SelectionSlotCount(ChartLayout layout)
        {
            var l = layout as LineLayout;
            return l == null ? 0 : l.SlotCount;
        }

        internal override ChartHit HitForSlot(ChartLayout layout, int slot)
        {
            var l = layout as LineLayout;
            if (l == null)
            {
                return new ChartHit();
            }

            int index = l.SlotStart + slot;
            if (index < l.SlotStart || index > l.SlotEnd)
            {
                return new ChartHit();
            }

            return MakeSlotHit(l, index, false, 0f, float.MaxValue);
        }

        private string SlotText(LineLayout l, int slot)
        {
            if (slot < l.SlotStart || slot > l.SlotEnd)
            {
                return (slot + 1).ToString(CultureInfo.CurrentCulture);
            }

            if (!l.XIsValue)
            {
                return l.SlotLabels[slot - l.SlotStart];
            }

            foreach (LineSeriesData sd in l.Series)
            {
                if (sd.Visible && slot < sd.Count)
                {
                    return FormatTick(sd.X[slot], l.XStep);
                }
            }

            return (slot + 1).ToString(CultureInfo.CurrentCulture);
        }

        internal override FluentChartPointEventArgs DescribeHit(ChartHit hit, ChartLayout layout)
        {
            FluentChartPointEventArgs args = base.DescribeHit(hit, layout);
            var l = layout as LineLayout;
            if (l == null || hit == null || hit.PointIndex < 0)
            {
                return args;
            }

            int slot = hit.PointIndex;
            LineSeriesData sd = FindSeries(l, hit.SeriesIndex);
            if (sd != null)
            {
                args.SeriesName = sd.Name;
                if (slot < sd.Count)
                {
                    args.X = sd.X[slot];
                    args.Y = sd.Y[slot];
                }
            }

            args.Label = SlotText(l, slot);
            return args;
        }

        internal override List<ChartToolTipLine> BuildToolTip(ChartHit hit, ChartLayout layout)
        {
            var l = layout as LineLayout;
            if (l == null || hit == null || hit.PointIndex < 0 || hit.PointIndex < l.SlotStart || hit.PointIndex > l.SlotEnd)
            {
                return null;
            }

            int slot = hit.PointIndex;
            var lines = new List<ChartToolTipLine>();
            lines.Add(new ChartToolTipLine(SlotText(l, slot), true));
            int[] members = hit.SlotSeries ?? new int[0];
            for (int i = 0; i < members.Length; i++)
            {
                LineSeriesData sd = FindSeries(l, members[i]);
                if (sd == null || slot >= sd.Count || !ChartMath.IsFinite(sd.Y[slot]))
                {
                    continue;
                }

                double step = l.Dual && sd.AxisId == 1 ? l.RYStep : l.YStep;
                lines.Add(new ChartToolTipLine(AccentColor.Blend(sd.Color, EffectiveSurface()), sd.Name + ": " + FormatTick(sd.Y[slot], step)));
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

        /// <summary>One-line spoken summary: series and point counts with the largest and smallest point.</summary>
        public override string GetAccessibleSummary()
        {
            List<FluentChartSeries> defined = DefinedSeries();
            int visibleCount = 0;
            int points = 0;
            double maxValue = double.NaN;
            double minValue = double.NaN;
            string maxLabel = string.Empty;
            string minLabel = string.Empty;
            for (int i = 0; i < defined.Count; i++)
            {
                FluentChartSeries src = defined[i];
                if (src != null && !src.Visible)
                {
                    continue;
                }

                visibleCount++;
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

            if (visibleCount == 0 || points == 0)
            {
                return Localized("0 条可见序列，暂无数据", "0 visible series, no data");
            }

            string maxText = FormatCompact(maxValue);
            string minText = FormatCompact(minValue);
            return Localized(
                visibleCount + " 条序列 / " + points + " 个点，最大 " + maxLabel + "=" + maxText + "，最小 " + minLabel + "=" + minText,
                visibleCount + " series / " + points + " points, max " + maxLabel + "=" + maxText + ", min " + minLabel + "=" + minText);
        }

        internal static string FormatCompact(double value)
        {
            if (Math.Abs(value) < 1e-12)
            {
                return "0";
            }

            return value.ToString("0.##", CultureInfo.CurrentCulture);
        }

        private sealed class DemoItem
        {
            public string Label { get; set; }

            public double Value { get; set; }
        }

        internal void ApplyDemoData()
        {
            string[] months = IsChineseUi
                ? new[] { "1月", "2月", "3月", "4月", "5月", "6月", "7月", "8月", "9月", "10月", "11月", "12月" }
                : new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
            double[][] sets =
            {
                new double[] { 42, 58, 65, 51, 74, 88, 95, 82, 90, 104, 112, 98 },
                new double[] { 30, 36, 41, 38, 45, 52, 58, 54, 60, 66, 71, 68 },
                new double[] { 22, 28, 30, 27, 32, 36, 40, 39, 41, 45, 48, 50 }
            };
            string[] names = IsChineseUi ? new[] { "销售额", "成本", "利润" } : new[] { "Sales", "Cost", "Profit" };
            _series.Clear();
            for (int sIdx = 0; sIdx < sets.Length; sIdx++)
            {
                var items = new List<DemoItem>();
                for (int i = 0; i < months.Length; i++)
                {
                    items.Add(new DemoItem { Label = months[i], Value = sets[sIdx][i] });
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

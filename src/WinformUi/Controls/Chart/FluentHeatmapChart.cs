using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Globalization;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Matrix heat map over Rows x Columns with a colour ramp (sequential, light, diverging or custom),
    /// NaN cells in their own colour, optional in-cell values and a continuous visual colour bar.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PointClicked")]
    [DefaultProperty("Cells")]
    [Description("Heat map over a matrix or sparse cell list with colour ramps and empty-cell colouring.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentChartControlDesigner))]
    public class FluentHeatmapChart : FluentChartBase
    {
        private string[] _rows = new string[0];
        private string[] _columns = new string[0];
        private IEnumerable _cells;
        private double _visualMin = double.NaN;
        private double _visualMax = double.NaN;
        private FluentChartColorRamp _colorRamp = FluentChartColorRamp.Sequential;
        private Color[] _customRamp = new Color[0];
        private Color _nanColor = Color.Empty;
        private bool _showCellValues;
        private string _cellValueFormat = "{}";
        private double _cellGap = 1d;
        private bool _showVisualBar = true;
        private int _truncatedCount;

        /// <summary>Row labels; longer than the data extends the grid with NaN cells.</summary>
        [Category("Data")]
        [Description("Row labels; longer than the data extends the grid with NaN cells.")]
        public string[] Rows
        {
            get { return _rows; }
            set
            {
                _rows = value ?? new string[0];
                InvalidateChart();
            }
        }

        /// <summary>True once row labels were supplied.</summary>
        public bool ShouldSerializeRows()
        {
            return _rows != null && _rows.Length > 0;
        }

        /// <summary>Column labels; longer than the data extends the grid with NaN cells.</summary>
        [Category("Data")]
        [Description("Column labels; longer than the data extends the grid with NaN cells.")]
        public string[] Columns
        {
            get { return _columns; }
            set
            {
                _columns = value ?? new string[0];
                InvalidateChart();
            }
        }

        /// <summary>True once column labels were supplied.</summary>
        public bool ShouldSerializeColumns()
        {
            return _columns != null && _columns.Length > 0;
        }

        /// <summary>Cells as a jagged double array (row major), a sparse FluentChartHeatCell list, or a two-dimensional double array.</summary>
        [Category("Data")]
        [Description("Cells as a jagged double array (row major), a sparse FluentChartHeatCell list, or a two-dimensional double array.")]
        [Editor(typeof(WinformUi.Design.FluentChartHeatCellCollectionEditor), typeof(UITypeEditor))]
        public IEnumerable Cells
        {
            get { return _cells; }
            set
            {
                _cells = value;
                InvalidateChart();
            }
        }

        /// <summary>True once cells were supplied.</summary>
        public bool ShouldSerializeCells()
        {
            return _cells != null;
        }

        /// <summary>Lower end of the colour scale; NaN takes the smallest finite cell value.</summary>
        [Category("Fluent")]
        [DefaultValue(double.NaN)]
        [Description("Lower end of the colour scale; NaN takes the smallest finite cell value.")]
        public double VisualMin
        {
            get { return _visualMin; }
            set
            {
                double wanted = double.IsNaN(value) || double.IsInfinity(value) ? double.NaN : value;
                if (_visualMin.Equals(wanted))
                {
                    return;
                }

                _visualMin = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Upper end of the colour scale; NaN takes the largest finite cell value.</summary>
        [Category("Fluent")]
        [DefaultValue(double.NaN)]
        [Description("Upper end of the colour scale; NaN takes the largest finite cell value.")]
        public double VisualMax
        {
            get { return _visualMax; }
            set
            {
                double wanted = double.IsNaN(value) || double.IsInfinity(value) ? double.NaN : value;
                if (_visualMax.Equals(wanted))
                {
                    return;
                }

                _visualMax = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Built-in colour ramp; Custom reads CustomRamp.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartColorRamp.Sequential)]
        [Description("Built-in colour ramp; Custom reads CustomRamp.")]
        public FluentChartColorRamp ColorRamp
        {
            get { return _colorRamp; }
            set
            {
                if (_colorRamp == value)
                {
                    return;
                }

                _colorRamp = value;
                InvalidateChart();
            }
        }

        /// <summary>Stops of the custom ramp, at least two; used when ColorRamp is Custom.</summary>
        [Category("Fluent")]
        [Description("Stops of the custom ramp, at least two; used when ColorRamp is Custom.")]
        public Color[] CustomRamp
        {
            get { return _customRamp; }
            set
            {
                _customRamp = value ?? new Color[0];
                InvalidateChart();
            }
        }

        /// <summary>True once a custom ramp was supplied.</summary>
        public bool ShouldSerializeCustomRamp()
        {
            return _customRamp != null && _customRamp.Length > 0;
        }

        /// <summary>Colour of NaN cells; empty takes the palette empty-cell token.</summary>
        [Category("Fluent")]
        [DefaultValue(typeof(Color), "")]
        [Description("Colour of NaN cells; empty takes the palette empty-cell token.")]
        public Color NaNColor
        {
            get { return _nanColor; }
            set
            {
                if (_nanColor == value)
                {
                    return;
                }

                _nanColor = value;
                InvalidateChart();
            }
        }

        /// <summary>Writes the numeric value into every finite cell that is large enough to hold it.</summary>
        [Category("Fluent")]
        [DefaultValue(false)]
        [Description("Writes the numeric value into every finite cell that is large enough to hold it.")]
        public bool ShowCellValues
        {
            get { return _showCellValues; }
            set
            {
                if (_showCellValues == value)
                {
                    return;
                }

                _showCellValues = value;
                InvalidateChart();
            }
        }

        /// <summary>String format template of the in-cell value; <c>{}</c> is replaced by the number.</summary>
        [Category("Fluent")]
        [DefaultValue("{}")]
        [Description("String format template of the in-cell value; {} is replaced by the number.")]
        public string CellValueFormat
        {
            get { return _cellValueFormat; }
            set
            {
                string wanted = value ?? "{}";
                if (_cellValueFormat == wanted)
                {
                    return;
                }

                _cellValueFormat = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Gap between cells in DIP, 0..8.</summary>
        [Category("Fluent")]
        [DefaultValue(1d)]
        [Description("Gap between cells in DIP, 0..8.")]
        public double CellGap
        {
            get { return _cellGap; }
            set
            {
                double wanted = ChartMath.Coerce(value, 1d, 0d, 8d);
                if (Math.Abs(_cellGap - wanted) < 1e-12)
                {
                    return;
                }

                _cellGap = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Draws the continuous colour bar with five tick labels on the right.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draws the continuous colour bar with five tick labels on the right.")]
        public bool ShowVisualBar
        {
            get { return _showVisualBar; }
            set
            {
                if (_showVisualBar == value)
                {
                    return;
                }

                _showVisualBar = value;
                InvalidateChart();
            }
        }

        /// <summary>Cells dropped because rows x columns exceeded the hard cell ceiling.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("Cells dropped because rows x columns exceeded the hard cell ceiling.")]
        public int TruncatedCount
        {
            get { return _truncatedCount; }
        }

        internal override int LegendItemCountDefault
        {
            get { return 0; }
        }

        // ---------------------------------------------------------------- data

        private sealed class HeatLayout : ChartLayout
        {
            public string[] RowLabels;
            public string[] ColumnLabels;
            public double[] Values;
            public int Rows;
            public int Columns;
            public RectangleF Grid;
            public float CellW;
            public float CellH;
            public float Gap;
            public double Min;
            public double Max;
            public Color[] Stops;
            public Color EmptyColor;
            public RectangleF BarRect;
        }

        private void ReadGrid(out int rows, out int cols, out double[] values, out List<KeyValuePair<int, double>> sparse)
        {
            rows = _rows != null ? _rows.Length : 0;
            cols = _columns != null ? _columns.Length : 0;
            sparse = new List<KeyValuePair<int, double>>();
            int maxRow = rows;
            int maxCol = cols;
            var entries = new List<KeyValuePair<int, KeyValuePair<int, double>>>();
            if (_cells is double[,] grid)
            {
                int r = grid.GetLength(0);
                int c = grid.GetLength(1);
                if (r > maxRow)
                {
                    maxRow = r;
                }

                if (c > maxCol)
                {
                    maxCol = c;
                }

                for (int i = 0; i < r && i < FluentChartLimits.MaxHeatCells; i++)
                {
                    for (int j = 0; j < c; j++)
                    {
                        entries.Add(new KeyValuePair<int, KeyValuePair<int, double>>(i, new KeyValuePair<int, double>(j, grid[i, j])));
                    }
                }
            }
            else if (_cells != null)
            {
                int rowSeq = 0;
                foreach (object item in _cells)
                {
                    FluentChartHeatCell cell = item as FluentChartHeatCell;
                    if (cell != null)
                    {
                        if (cell.Row + 1 > maxRow)
                        {
                            maxRow = cell.Row + 1;
                        }

                        if (cell.Column + 1 > maxCol)
                        {
                            maxCol = cell.Column + 1;
                        }

                        entries.Add(new KeyValuePair<int, KeyValuePair<int, double>>(cell.Row, new KeyValuePair<int, double>(cell.Column, cell.Value)));
                        if (entries.Count > FluentChartLimits.MaxHeatCells * 2)
                        {
                            break;
                        }

                        continue;
                    }

                    double[] rowValues = item as double[];
                    if (rowValues != null)
                    {
                        if (rowSeq + 1 > maxRow)
                        {
                            maxRow = rowSeq + 1;
                        }

                        if (rowValues.Length > maxCol)
                        {
                            maxCol = rowValues.Length;
                        }

                        for (int c = 0; c < rowValues.Length; c++)
                        {
                            entries.Add(new KeyValuePair<int, KeyValuePair<int, double>>(rowSeq, new KeyValuePair<int, double>(c, rowValues[c])));
                        }

                        rowSeq++;
                    }
                }
            }

            rows = maxRow;
            cols = maxCol;
            long total = (long)rows * cols;
            _truncatedCount = 0;
            if (total > FluentChartLimits.MaxHeatCells && cols > 0)
            {
                int keepRows = Math.Max(1, FluentChartLimits.MaxHeatCells / cols);
                _truncatedCount = (int)Math.Min(int.MaxValue, total - (long)keepRows * cols);
                rows = Math.Min(rows, keepRows);
                total = (long)rows * cols;
            }

            values = new double[Math.Max(0, rows * cols)];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = double.NaN;
            }

            for (int e = 0; e < entries.Count; e++)
            {
                int r = entries[e].Key;
                int c = entries[e].Value.Key;
                double v = entries[e].Value.Value;
                if (r < 0 || c < 0 || r >= rows || c >= cols)
                {
                    continue;
                }

                values[r * cols + c] = ChartMath.IsFinite(v) ? v : double.NaN;
            }

        }

        // ---------------------------------------------------------------- layout

        internal override ChartLayout BuildLayout(Graphics g, float width, float height, float scale)
        {
            var l = new HeatLayout { Width = width, Height = height, Scale = scale };
            LayoutChrome(g, l, scale);
            l.Plot = l.Content;
            ReadGrid(out int rows, out int cols, out double[] values, out List<KeyValuePair<int, double>> sparse);
            l.Rows = rows;
            l.Columns = cols;
            l.Values = values;
            if (rows <= 0 || cols <= 0 || values.Length == 0)
            {
                l.Empty = true;
                return l;
            }

            double dataMin = double.PositiveInfinity;
            double dataMax = double.NegativeInfinity;
            bool any = false;
            for (int i = 0; i < values.Length; i++)
            {
                double v = values[i];
                if (!ChartMath.IsFinite(v))
                {
                    continue;
                }

                any = true;
                if (v < dataMin)
                {
                    dataMin = v;
                }

                if (v > dataMax)
                {
                    dataMax = v;
                }
            }

            if (!any)
            {
                l.Empty = true;
                return l;
            }

            double min = ChartMath.IsFinite(_visualMin) ? _visualMin : dataMin;
            double max = ChartMath.IsFinite(_visualMax) ? _visualMax : dataMax;
            if (min > max)
            {
                double swap = min;
                min = max;
                max = swap;
            }

            l.Min = min;
            l.Max = max;
            l.Stops = RampStops(_colorRamp, _customRamp);
            l.EmptyColor = !_nanColor.IsEmpty ? _nanColor : Palette.ChartEmptyCell;

            l.RowLabels = new string[rows];
            for (int r = 0; r < rows; r++)
            {
                l.RowLabels[r] = _rows != null && r < _rows.Length && !string.IsNullOrEmpty(_rows[r])
                    ? _rows[r]
                    : "#" + (r + 1).ToString(CultureInfo.CurrentCulture);
            }

            l.ColumnLabels = new string[cols];
            for (int c = 0; c < cols; c++)
            {
                l.ColumnLabels[c] = _columns != null && c < _columns.Length && !string.IsNullOrEmpty(_columns[c])
                    ? _columns[c]
                    : "#" + (c + 1).ToString(CultureInfo.CurrentCulture);
            }

            float minW = FluentChartLimits.DefaultMinWidth * scale;
            float minH = FluentChartLimits.DefaultMinHeight * scale;
            if (l.Content.Width < minW || l.Content.Height < minH)
            {
                l.TooSmall = true;
                return l;
            }

            Font font = FluentTypography.Caption;
            int lineH = Measure(g, "0", font).Height;
            float leftW = 0f;
            for (int r = 0; r < rows && r < 64; r++)
            {
                int w = Measure(g, l.RowLabels[r], font).Width;
                if (w > leftW)
                {
                    leftW = w;
                }
            }

            leftW = Math.Min(l.Content.Width * 0.3f, leftW + 6f * scale);
            float bottomH = lineH + 4f * scale;
            float rightW = 0f;
            if (_showVisualBar)
            {
                double step = DisplayStep(min, max);
                float maxTickW = 0f;
                for (int i = 0; i < 5; i++)
                {
                    double v = min + (max - min) * i / 4d;
                    int w = Measure(g, ChartMath.FormatValue(v, step, "{}"), font).Width;
                    if (w > maxTickW)
                    {
                        maxTickW = w;
                    }
                }

                rightW = Math.Min(l.Content.Width * 0.3f, 12f * scale + 6f * scale + maxTickW + 6f * scale);
            }

            var grid = new RectangleF(l.Content.X + leftW, l.Content.Y, Math.Max(0f, l.Content.Width - leftW - rightW), Math.Max(0f, l.Content.Height - bottomH));
            l.Grid = grid;
            l.Plot = grid;
            float minPlot = FluentChartLimits.MinPlotSize * scale;
            if (grid.Width < minPlot || grid.Height < minPlot)
            {
                l.TooSmall = true;
                return l;
            }

            l.CellW = grid.Width / cols;
            l.CellH = grid.Height / rows;
            float gap = (float)_cellGap * scale;
            l.Gap = Math.Min(gap, Math.Min(l.CellW, l.CellH) * 0.4f);
            if (_showVisualBar)
            {
                float barX = grid.Right + 8f * scale;
                float barW = 12f * scale;
                l.BarRect = new RectangleF(barX, grid.Top, barW, grid.Height);
            }

            return l;
        }

        private static double DisplayStep(double min, double max)
        {
            double raw = (max - min) / 4d;
            if (!ChartMath.IsFinite(raw) || raw <= 1e-12)
            {
                return 1d;
            }

            double baseValue;
            double step = ChartMath.NiceStep(raw, out baseValue);
            return ChartMath.IsFinite(step) && step > 1e-12 ? step : raw;
        }

        private Color CellColor(HeatLayout l, double value, Color surface)
        {
            if (!ChartMath.IsFinite(value))
            {
                return AccentColor.Blend(l.EmptyColor, surface);
            }

            double span = l.Max - l.Min;
            double t = span <= 1e-12 ? 0.5d : (value - l.Min) / span;
            return AccentColor.Blend(ChartMath.RampColor(l.Stops, t), surface);
        }

        // ---------------------------------------------------------------- paint

        internal override void PaintChart(Graphics g, ChartLayout layout, float progress)
        {
            var l = (HeatLayout)layout;
            FluentPalette p = Palette;
            Color surface = EffectiveSurface();
            float s = l.Scale;
            float t = ChartMath.ClampF(progress, 0f, 1f);
            Font font = FluentTypography.Caption;
            ChartHit active = ActiveHit;
            int hover = active != null && !active.IsEmpty ? active.CellIndex : -1;
            int alpha = (int)Math.Round(255f * t);
            bool drawText = t >= 0.999f;
            double step = DisplayStep(l.Min, l.Max);

            for (int r = 0; r < l.Rows; r++)
            {
                for (int c = 0; c < l.Columns; c++)
                {
                    int index = r * l.Columns + c;
                    double v = l.Values[index];
                    RectangleF cell = new RectangleF(l.Grid.X + c * l.CellW + l.Gap / 2f, l.Grid.Y + r * l.CellH + l.Gap / 2f,
                        Math.Max(0.5f, l.CellW - l.Gap), Math.Max(0.5f, l.CellH - l.Gap));
                    Color color = CellColor(l, v, surface);
                    if (alpha < 255)
                    {
                        color = Color.FromArgb(alpha, color.R, color.G, color.B);
                    }

                    using (var brush = new SolidBrush(color))
                    {
                        g.FillRectangle(brush, cell);
                    }

                    if (index == hover && ShowHoverVisual)
                    {
                        using (var pen = new Pen(p.TextFillPrimary, Math.Max(1f, 1.5f * s)))
                        {
                            g.DrawRectangle(pen, cell.X, cell.Y, cell.Width, cell.Height);
                        }
                    }

                    if (drawText && _showCellValues && ChartMath.IsFinite(v))
                    {
                        string text = ChartMath.FormatValue(v, step, _cellValueFormat);
                        string fit = FitText(g, text, font, cell.Width - 2f * s);
                        if (fit.Length > 0)
                        {
                            Size sz = Measure(g, fit, font);
                            if (sz.Width <= cell.Width - 1f * s && sz.Height <= cell.Height - 1f * s)
                            {
                                Color full = CellColor(l, v, surface);
                                Color ink = ChartMath.InkFor(p, full);
                                float tx = cell.X + (cell.Width - sz.Width) / 2f;
                                float ty = cell.Y + (cell.Height - sz.Height) / 2f;
                                FluentGraphics.DrawText(g, fit, font, ink, new Point((int)Math.Round(tx), (int)Math.Round(ty)));
                            }
                        }
                    }
                }
            }

            if (!drawText)
            {
                return;
            }

            PaintAxisLabels(g, l, p, font, s);
            if (_showVisualBar)
            {
                PaintVisualBar(g, l, p, font, s, surface, step);
            }
        }

        private void PaintAxisLabels(Graphics g, HeatLayout l, FluentPalette p, Font font, float s)
        {
            int rowStep = 1;
            int lineH = Measure(g, "0", font).Height;
            if (l.CellH < lineH + 2f * s && l.Rows > 1)
            {
                rowStep = Math.Max(1, (int)Math.Ceiling((lineH + 2f * s) / Math.Max(1f, l.CellH)));
            }

            float leftX0 = l.Grid.X;
            for (int r = 0; r < l.Rows; r += rowStep)
            {
                string text = FitText(g, l.RowLabels[r], font, leftX0 - 6f * s);
                if (text.Length == 0)
                {
                    continue;
                }

                Size sz = Measure(g, text, font);
                float x = Math.Max(2f * s, leftX0 - 6f * s - sz.Width);
                float y = l.Grid.Y + (r + 0.5f) * l.CellH - sz.Height / 2f;
                FluentGraphics.DrawText(g, text, font, p.ChartAxisText, new Point((int)Math.Round(x), (int)Math.Round(y)));
            }

            float colWMax = 0f;
            for (int c = 0; c < l.Columns; c++)
            {
                int w = Measure(g, l.ColumnLabels[c], font).Width;
                if (w > colWMax)
                {
                    colWMax = w;
                }
            }

            int colStep = 1;
            if (l.Columns > 1 && l.CellW < colWMax + 6f * s)
            {
                colStep = Math.Max(1, (int)Math.Ceiling((colWMax + 6f * s) / Math.Max(1f, l.CellW)));
            }

            float avail = colStep * l.CellW - 6f * s;
            for (int c = 0; c < l.Columns; c += colStep)
            {
                string text = colStep > 1 ? FitText(g, l.ColumnLabels[c], font, avail) : l.ColumnLabels[c];
                if (text.Length == 0)
                {
                    continue;
                }

                Size sz = Measure(g, text, font);
                float cx = l.Grid.X + (c + 0.5f) * l.CellW;
                float x = cx - sz.Width / 2f;
                x = Math.Max(l.Grid.X, Math.Min(l.Grid.Right - sz.Width, x));
                float y = l.Grid.Bottom + 2f * s;
                FluentGraphics.DrawText(g, text, font, p.ChartAxisText, new Point((int)Math.Round(x), (int)Math.Round(y)));
            }
        }

        private void PaintVisualBar(Graphics g, HeatLayout l, FluentPalette p, Font font, float s, Color surface, double step)
        {
            RectangleF bar = l.BarRect;
            int bands = Math.Max(1, (int)Math.Round(bar.Height / Math.Max(1f, 1f * s)));
            bands = Math.Min(bands, 256);
            for (int i = 0; i < bands; i++)
            {
                double f0 = 1d - (double)i / bands;
                double f1 = 1d - (double)(i + 1) / bands;
                double t = (f0 + f1) / 2d;
                Color color = AccentColor.Blend(ChartMath.RampColor(l.Stops, t), surface);
                float y0 = bar.Top + (float)((double)i / bands * bar.Height);
                float y1 = bar.Top + (float)((double)(i + 1) / bands * bar.Height);
                using (var brush = new SolidBrush(color))
                {
                    g.FillRectangle(brush, bar.X, y0, bar.Width, Math.Max(1f, y1 - y0 + 0.5f));
                }
            }

            for (int i = 0; i < 5; i++)
            {
                double f = i / 4d;
                double v = l.Min + (l.Max - l.Min) * f;
                string text = ChartMath.FormatValue(v, step, "{}");
                Size sz = Measure(g, text, font);
                float y = bar.Bottom - lineHOffset(sz) - (float)(f * bar.Height);
                y = Math.Max(bar.Top - sz.Height / 2f, Math.Min(bar.Bottom - sz.Height / 2f, y));
                FluentGraphics.DrawText(g, text, font, p.ChartAxisText, new Point((int)Math.Round(bar.Right + 4f * s), (int)Math.Round(y)));
            }
        }

        private static float lineHOffset(Size sz)
        {
            return sz.Height / 2f;
        }

        // ---------------------------------------------------------------- hit, tooltip, summary

        internal override ChartHit HitTestCore(PointF point, ChartLayout layout)
        {
            var l = layout as HeatLayout;
            if (l == null || l.Rows <= 0 || l.Columns <= 0 || l.CellW <= 0f || l.CellH <= 0f)
            {
                return new ChartHit();
            }

            if (!l.Grid.Contains(point))
            {
                return new ChartHit();
            }

            int c = Math.Min(l.Columns - 1, Math.Max(0, (int)((point.X - l.Grid.X) / l.CellW)));
            int r = Math.Min(l.Rows - 1, Math.Max(0, (int)((point.Y - l.Grid.Y) / l.CellH)));
            int index = r * l.Columns + c;
            if (!ChartMath.IsFinite(l.Values[index]))
            {
                return new ChartHit();
            }

            return new ChartHit { SeriesIndex = 0, PointIndex = index, SlotIndex = index, CellIndex = index };
        }

        internal override int SelectionSlotCount(ChartLayout layout)
        {
            var l = layout as HeatLayout;
            return l == null ? 0 : l.Rows * l.Columns;
        }

        internal override ChartHit HitForSlot(ChartLayout layout, int slot)
        {
            var l = layout as HeatLayout;
            if (l == null || slot < 0 || slot >= l.Values.Length || !ChartMath.IsFinite(l.Values[slot]))
            {
                return new ChartHit();
            }

            return new ChartHit { SeriesIndex = 0, PointIndex = slot, SlotIndex = slot, CellIndex = slot };
        }

        internal override FluentChartPointEventArgs DescribeHit(ChartHit hit, ChartLayout layout)
        {
            FluentChartPointEventArgs args = base.DescribeHit(hit, layout);
            var l = layout as HeatLayout;
            if (l == null || hit == null || hit.CellIndex < 0 || hit.CellIndex >= l.Values.Length)
            {
                return args;
            }

            int r = hit.CellIndex / l.Columns;
            int c = hit.CellIndex % l.Columns;
            args.SeriesName = Localized("热力图", "Heatmap");
            args.X = c;
            args.Y = l.Values[hit.CellIndex];
            args.Label = l.RowLabels[r] + " \u00b7 " + l.ColumnLabels[c];
            return args;
        }

        internal override List<ChartToolTipLine> BuildToolTip(ChartHit hit, ChartLayout layout)
        {
            var l = layout as HeatLayout;
            if (l == null || hit == null || hit.CellIndex < 0 || hit.CellIndex >= l.Values.Length || !ChartMath.IsFinite(l.Values[hit.CellIndex]))
            {
                return null;
            }

            int r = hit.CellIndex / l.Columns;
            int c = hit.CellIndex % l.Columns;
            double v = l.Values[hit.CellIndex];
            var lines = new List<ChartToolTipLine>();
            lines.Add(new ChartToolTipLine(l.RowLabels[r] + " \u00b7 " + l.ColumnLabels[c] + " = " + CompactNumber(v), true));
            lines.Add(new ChartToolTipLine(CellColor(l, v, EffectiveSurface()), Localized("值 = ", "Value = ") + CompactNumber(v)));
            return lines;
        }

        /// <summary>One-line spoken summary: finite cell count with the largest and smallest cells.</summary>
        public override string GetAccessibleSummary()
        {
            ReadGrid(out int rows, out int cols, out double[] values, out List<KeyValuePair<int, double>> sparse);
            int points = 0;
            double maxValue = double.NaN;
            double minValue = double.NaN;
            string maxLabel = string.Empty;
            string minLabel = string.Empty;
            for (int i = 0; i < values.Length; i++)
            {
                double v = values[i];
                if (!ChartMath.IsFinite(v))
                {
                    continue;
                }

                points++;
                int r = cols > 0 ? i / cols : 0;
                int c = cols > 0 ? i % cols : 0;
                string row = _rows != null && r < _rows.Length && !string.IsNullOrEmpty(_rows[r]) ? _rows[r] : "#" + (r + 1).ToString(CultureInfo.CurrentCulture);
                string col = _columns != null && c < _columns.Length && !string.IsNullOrEmpty(_columns[c]) ? _columns[c] : "#" + (c + 1).ToString(CultureInfo.CurrentCulture);
                string label = row + " \u00b7 " + col;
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

        internal void ApplyDemoData()
        {
            string[] rows = IsChineseUi
                ? new[] { "1月", "2月", "3月", "4月", "5月", "6月" }
                : new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun" };
            string[] cols = IsChineseUi
                ? new[] { "周一", "周二", "周三", "周四", "周五", "周六", "周日" }
                : new[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
            var cells = new double[rows.Length][];
            for (int r = 0; r < rows.Length; r++)
            {
                cells[r] = new double[cols.Length];
                for (int c = 0; c < cols.Length; c++)
                {
                    if (r == 2 && c == 3)
                    {
                        cells[r][c] = double.NaN;
                        continue;
                    }

                    cells[r][c] = Math.Round(20d + 12d * Math.Sin(r * 0.8d + c * 0.6d) + r * 4d + (c >= 5 ? -6d : 0d), 1);
                }
            }

            Rows = rows;
            Columns = cols;
            Cells = cells;
            ShowCellValues = true;
            RefreshData();
        }
    }
}

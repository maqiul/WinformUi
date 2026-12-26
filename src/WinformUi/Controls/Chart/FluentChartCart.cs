using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// The vertical Cartesian frame shared by the scatter, candlestick and boxplot charts: axis reserves,
    /// plot rectangle, pixel mapping and the dashed grid, axis lines and tick labels. The line chart
    /// paints the same rules inline; both paths read the same tick strings and thinning thresholds.
    /// </summary>
    internal sealed class ChartFrame
    {
        public RectangleF Plot;
        public bool Dual;
        public ChartNice Left;
        public ChartNice Right;
        public bool XIsValue;
        public double XMin;
        public double XMax;
        public double XStep;
        public int SlotStart;
        public int SlotEnd;
        public int SlotCount;
        public string[] SlotLabels = new string[0];
        public double[] XTicks = new double[0];
        public float XLabelY;
        public float XTitleY;
        public PointF YTitlePos;
        public float ExtraBottom;

        public float SlotWidth
        {
            get { return Plot.Width / Math.Max(1, SlotCount); }
        }

        public float SlotCenter(int slot)
        {
            return Plot.Left + (slot - SlotStart + 0.5f) * Plot.Width / Math.Max(1, SlotCount);
        }

        public float ValueX(double x)
        {
            double span = XMax - XMin;
            if (Math.Abs(span) < 1e-12)
            {
                span = 1d;
            }

            return (float)(Plot.Left + (x - XMin) / span * Plot.Width);
        }

        public float PointX(bool xIsValue, int slot, double x)
        {
            return xIsValue ? ValueX(x) : SlotCenter(slot);
        }

        public ChartNice Axis(bool right)
        {
            return right && Dual ? Right : Left;
        }

        public float MapY(double value, bool right)
        {
            ChartNice axis = Axis(right);
            double span = axis.Max - axis.Min;
            if (Math.Abs(span) < 1e-12)
            {
                span = 1d;
            }

            float y = (float)(Plot.Bottom - (value - axis.Min) / span * Plot.Height);
            float margin = Plot.Height + 4f;
            return Math.Max(Plot.Top - margin, Math.Min(Plot.Bottom + margin, y));
        }

        public float MapYTick(double value, bool right)
        {
            ChartNice axis = Axis(right);
            double span = axis.Max - axis.Min;
            if (Math.Abs(span) < 1e-12)
            {
                span = 1d;
            }

            return (float)(Plot.Bottom - (value - axis.Min) / span * Plot.Height);
        }
    }

    internal static class ChartCart
    {
        public static float Snap(float value)
        {
            return (float)Math.Floor(value) + 0.5f;
        }

        public static ChartFrame BuildFrame(
            Graphics g,
            RectangleF content,
            float scale,
            int slotStart,
            int slotEnd,
            string[] slotLabels,
            bool xIsValue,
            double xMin,
            double xMax,
            double xStep,
            double[] xTicks,
            bool dual,
            ChartNice left,
            ChartNice right,
            Func<double, double, string> fmtTick,
            string xTitle,
            string yTitle,
            float extraBottom)
        {
            Font font = FluentTypography.Caption;
            int lineH = FluentChartBase.Measure(g, "0", font).Height;
            float gap = 6f * scale;

            float leftMax = 0f;
            for (int i = 0; i < left.Ticks.Length; i++)
            {
                int width = FluentChartBase.Measure(g, fmtTick(left.Ticks[i], left.Step), font).Width;
                if (width > leftMax)
                {
                    leftMax = width;
                }
            }

            float rightMax = 0f;
            if (dual)
            {
                for (int i = 0; i < right.Ticks.Length; i++)
                {
                    int width = FluentChartBase.Measure(g, fmtTick(right.Ticks[i], right.Step), font).Width;
                    if (width > rightMax)
                    {
                        rightMax = width;
                    }
                }
            }

            float leftReserve = leftMax > 0f ? leftMax + gap : 0f;
            float rightReserve = dual ? rightMax + gap + 2f * scale : 2f * scale;
            float topTitleH = string.IsNullOrEmpty(yTitle) ? 0f : lineH + 2f * scale;
            float topPad = lineH * 0.5f + 2f * scale;
            float bottomRow = lineH + 4f * scale;
            float xTitleH = string.IsNullOrEmpty(xTitle) ? 0f : lineH + 2f * scale;

            float plotX = content.X + leftReserve;
            float plotY = content.Y + topTitleH + topPad;
            float plotW = content.Right - rightReserve - plotX;
            float plotH = content.Bottom - xTitleH - bottomRow - extraBottom - plotY;

            var f = new ChartFrame
            {
                Dual = dual,
                Left = left,
                Right = dual ? right : left,
                XIsValue = xIsValue,
                XMin = xMin,
                XMax = xMax,
                XStep = xStep,
                SlotStart = slotStart,
                SlotEnd = slotEnd,
                SlotCount = slotEnd - slotStart + 1,
                SlotLabels = slotLabels ?? new string[0],
                XTicks = xTicks ?? new double[0],
                ExtraBottom = extraBottom
            };
            f.Plot = new RectangleF(plotX, plotY, Math.Max(0f, plotW), Math.Max(0f, plotH));
            f.XLabelY = f.Plot.Bottom + 2f * scale;
            f.XTitleY = content.Bottom - lineH - 2f * scale;
            f.YTitlePos = new PointF(content.X, content.Y);
            return f;
        }

        public static bool TooSmall(ChartFrame f, float scale)
        {
            float min = FluentChartLimits.MinPlotSize * scale;
            return f.Plot.Width < min || (f.Plot.Height + f.ExtraBottom) < min;
        }

        public static void PaintFrame(
            Graphics g,
            ChartFrame f,
            FluentPalette p,
            float scale,
            bool showGrid,
            bool showAxes,
            Func<double, double, string> fmtTick,
            string xTitle,
            string yTitle)
        {
            RectangleF plot = f.Plot;
            Font font = FluentTypography.Caption;
            Color textColor = p.ChartAxisText;

            if (showGrid)
            {
                using (Pen pen = ChartDraw.GridPen(p.ChartGridLine, 1f, scale))
                {
                    for (int i = 0; i < f.Left.Ticks.Length; i++)
                    {
                        float y = Snap(f.MapYTick(f.Left.Ticks[i], false));
                        if (y >= plot.Top - 0.5f && y <= plot.Bottom + 0.5f)
                        {
                            g.DrawLine(pen, plot.Left, y, plot.Right, y);
                        }
                    }

                    if (f.Dual)
                    {
                        for (int i = 0; i < f.Right.Ticks.Length; i++)
                        {
                            float y = Snap(f.MapYTick(f.Right.Ticks[i], true));
                            if (y >= plot.Top - 0.5f && y <= plot.Bottom + 0.5f && !SameTick(f.Left.Ticks, f.Right.Ticks[i]))
                            {
                                g.DrawLine(pen, plot.Left, y, plot.Right, y);
                            }
                        }
                    }

                    if (f.XIsValue)
                    {
                        for (int i = 0; i < f.XTicks.Length; i++)
                        {
                            float x = Snap(f.ValueX(f.XTicks[i]));
                            if (x >= plot.Left - 0.5f && x <= plot.Right + 0.5f)
                            {
                                g.DrawLine(pen, x, plot.Top, x, plot.Bottom);
                            }
                        }
                    }
                }
            }

            if (showAxes)
            {
                using (var pen = new Pen(p.ChartGridLine, 1f))
                {
                    float bottom = Snap(plot.Bottom);
                    g.DrawLine(pen, plot.Left, bottom, plot.Right, bottom);
                    float left = Snap(plot.Left);
                    g.DrawLine(pen, left, plot.Top, left, plot.Bottom);
                    if (f.Dual)
                    {
                        float right = Snap(plot.Right);
                        g.DrawLine(pen, right, plot.Top, right, plot.Bottom);
                    }
                }
            }

            float gap = 6f * scale;
            for (int i = 0; i < f.Left.Ticks.Length; i++)
            {
                float y = f.MapYTick(f.Left.Ticks[i], false);
                if (y < plot.Top - 1f || y > plot.Bottom + 1f)
                {
                    continue;
                }

                string text = fmtTick(f.Left.Ticks[i], f.Left.Step);
                Size sz = FluentChartBase.Measure(g, text, font);
                float x = plot.Left - gap - sz.Width;
                float ty = y - sz.Height / 2f;
                FluentGraphics.DrawText(g, text, font, textColor, new Point((int)Math.Round(x), (int)Math.Round(ty)));
            }

            if (f.Dual)
            {
                for (int i = 0; i < f.Right.Ticks.Length; i++)
                {
                    float y = f.MapYTick(f.Right.Ticks[i], true);
                    if (y < plot.Top - 1f || y > plot.Bottom + 1f)
                    {
                        continue;
                    }

                    string text = fmtTick(f.Right.Ticks[i], f.Right.Step);
                    Size sz = FluentChartBase.Measure(g, text, font);
                    float x = plot.Right + gap;
                    float ty = y - sz.Height / 2f;
                    FluentGraphics.DrawText(g, text, font, textColor, new Point((int)Math.Round(x), (int)Math.Round(ty)));
                }
            }

            if (f.XIsValue)
            {
                PaintValueTicks(g, f, font, textColor, fmtTick, scale);
            }
            else
            {
                PaintCategoryLabels(g, f, font, textColor, scale);
            }

            if (!string.IsNullOrEmpty(xTitle))
            {
                Size sz = FluentChartBase.Measure(g, xTitle, font);
                float tx = plot.Left + Math.Max(0f, (plot.Width - sz.Width) / 2f);
                FluentGraphics.DrawText(g, xTitle, font, textColor, new Point((int)Math.Round(tx), (int)Math.Round(f.XTitleY)));
            }

            if (!string.IsNullOrEmpty(yTitle))
            {
                FluentGraphics.DrawText(g, yTitle, font, textColor, new Point((int)Math.Round(f.YTitlePos.X), (int)Math.Round(f.YTitlePos.Y)));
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

        private static void PaintCategoryLabels(Graphics g, ChartFrame f, Font font, Color color, float scale)
        {
            int n = f.SlotCount;
            if (n <= 0 || f.SlotLabels.Length < n)
            {
                return;
            }

            float s = scale;
            float gapX = 8f * s;
            float slotW = f.Plot.Width / n;
            var widths = new float[n];
            float maxW = 0f;
            for (int i = 0; i < n; i++)
            {
                Size sz = FluentChartBase.Measure(g, f.SlotLabels[i], font);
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

            float y = f.XLabelY;
            if (step >= n && n > 1)
            {
                float firstW = widths[0];
                float lastW = widths[n - 1];
                float leftX = f.Plot.Left + 2f * s;
                float rightX = f.Plot.Right - lastW - 2f * s;
                FluentGraphics.DrawText(g, f.SlotLabels[0], font, color, new Point((int)Math.Round(leftX), (int)Math.Round(y)));
                if (leftX + firstW + gapX <= rightX)
                {
                    FluentGraphics.DrawText(g, f.SlotLabels[n - 1], font, color, new Point((int)Math.Round(rightX), (int)Math.Round(y)));
                }

                return;
            }

            float avail = step > 1 ? step * slotW - gapX : slotW;
            for (int i = 0; i < n; i += step)
            {
                string text = f.SlotLabels[i];
                if (step > 1)
                {
                    text = FluentChartBase.FitText(g, text, font, avail);
                    if (text.Length == 0)
                    {
                        continue;
                    }
                }

                Size sz = FluentChartBase.Measure(g, text, font);
                float cx = f.Plot.Left + (i + 0.5f) * slotW;
                float x = cx - sz.Width / 2f;
                x = Math.Max(f.Plot.Left + 2f * s, Math.Min(f.Plot.Right - sz.Width - 2f * s, x));
                FluentGraphics.DrawText(g, text, font, color, new Point((int)Math.Round(x), (int)Math.Round(y)));
            }
        }

        private static void PaintValueTicks(Graphics g, ChartFrame f, Font font, Color color, Func<double, double, string> fmtTick, float scale)
        {
            if (f.XTicks.Length == 0)
            {
                return;
            }

            float s = scale;
            float gapX = 8f * s;
            var labels = new string[f.XTicks.Length];
            float maxW = 0f;
            for (int i = 0; i < f.XTicks.Length; i++)
            {
                labels[i] = fmtTick(f.XTicks[i], f.XStep);
                Size sz = FluentChartBase.Measure(g, labels[i], font);
                if (sz.Width > maxW)
                {
                    maxW = sz.Width;
                }
            }

            float span = f.XTicks.Length > 1 ? f.ValueX(f.XTicks[1]) - f.ValueX(f.XTicks[0]) : f.Plot.Width;
            int step = 1;
            if (span > 0f && maxW + gapX > span)
            {
                step = (int)Math.Ceiling((maxW + gapX) / span);
            }

            float avail = step > 1 ? step * span - gapX : span;
            for (int i = 0; i < f.XTicks.Length; i += Math.Max(1, step))
            {
                float x = f.ValueX(f.XTicks[i]);
                if (x < f.Plot.Left - 1f || x > f.Plot.Right + 1f)
                {
                    continue;
                }

                string text = labels[i];
                if (step > 1)
                {
                    text = FluentChartBase.FitText(g, text, font, Math.Max(10f * s, avail));
                }

                if (text.Length == 0)
                {
                    continue;
                }

                Size sz = FluentChartBase.Measure(g, text, font);
                float tx = Math.Max(f.Plot.Left + 2f * s, Math.Min(f.Plot.Right - sz.Width - 2f * s, x - sz.Width / 2f));
                FluentGraphics.DrawText(g, text, font, color, new Point((int)Math.Round(tx), (int)Math.Round(f.XLabelY)));
            }
        }

        public static string[] BuildSlotLabels(int slotStart, int slotEnd, string[] labels, string[] fallbackOwner)
        {
            int count = slotEnd - slotStart + 1;
            var result = new string[count];
            string[] source = fallbackOwner ?? labels;
            for (int i = 0; i < count; i++)
            {
                int k = slotStart + i;
                string text = source != null && k < source.Length ? source[k] : null;
                if (string.IsNullOrEmpty(text))
                {
                    text = (k + 1).ToString(System.Globalization.CultureInfo.CurrentCulture);
                }

                result[i] = text;
            }

            return result;
        }
    }
}

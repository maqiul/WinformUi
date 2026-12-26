using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Reflection;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Raised when a data point is clicked or the pointer moves onto another one.</summary>
    public class FluentChartPointEventArgs : EventArgs
    {
        internal FluentChartPointEventArgs()
        {
            SeriesIndex = -1;
            PointIndex = -1;
            SeriesName = string.Empty;
            Label = string.Empty;
        }

        /// <summary>Index of the series, or -1 when the chart has no series notion.</summary>
        public int SeriesIndex { get; internal set; }

        /// <summary>Index of the point inside the series, or the slot / slice index.</summary>
        public int PointIndex { get; internal set; }

        /// <summary>Name of the series.</summary>
        public string SeriesName { get; internal set; }

        /// <summary>Category label of the point.</summary>
        public string Label { get; internal set; }

        /// <summary>Numeric x of the point when the chart carries one.</summary>
        public double X { get; internal set; }

        /// <summary>Numeric y (value) of the point.</summary>
        public double Y { get; internal set; }
    }

    /// <summary>Raised when a legend entry is clicked; set <see cref="Cancel"/> to keep the state as it is.</summary>
    public class FluentChartLegendItemEventArgs : EventArgs
    {
        internal FluentChartLegendItemEventArgs()
        {
            Text = string.Empty;
        }

        /// <summary>Index of the legend entry.</summary>
        public int Index { get; internal set; }

        /// <summary>Label of the legend entry.</summary>
        public string Text { get; internal set; }

        /// <summary>Visibility of the entry before the click toggles it.</summary>
        public bool Visible { get; internal set; }

        /// <summary>True keeps the entry's visibility unchanged.</summary>
        public bool Cancel { get; set; }
    }

    /// <summary>Raised after a series or slice was hidden or shown through the legend.</summary>
    public class FluentChartSeriesVisibilityEventArgs : EventArgs
    {
        internal FluentChartSeriesVisibilityEventArgs()
        {
            SeriesName = string.Empty;
        }

        /// <summary>Index of the series or slice.</summary>
        public int SeriesIndex { get; internal set; }

        /// <summary>Name of the series or slice.</summary>
        public string SeriesName { get; internal set; }

        /// <summary>New visibility.</summary>
        public bool Visible { get; internal set; }
    }

    internal sealed class ChartToolTipLine
    {
        public string Text;
        public Color Swatch;
        public bool HasSwatch;
        public bool Strong;

        public ChartToolTipLine(string text)
        {
            Text = text ?? string.Empty;
        }

        public ChartToolTipLine(string text, bool strong)
        {
            Text = text ?? string.Empty;
            Strong = strong;
        }

        public ChartToolTipLine(Color swatch, string text)
        {
            Swatch = swatch;
            HasSwatch = true;
            Text = text ?? string.Empty;
        }
    }

    internal sealed class ChartLegendItem
    {
        public string Text = string.Empty;
        public Color Color;
        public bool Visible = true;
        public bool Interactive = true;
        public int Index = -1;
        public object Tag;
    }

    internal sealed class ChartHit
    {
        public int SeriesIndex = -1;
        public int PointIndex = -1;
        public int SlotIndex = -1;
        public int CellIndex = -1;
        public int NodeId = -1;
        public int LinkIndex = -1;
        public int[] SlotSeries;

        public bool IsEmpty
        {
            get
            {
                return SeriesIndex < 0 && PointIndex < 0 && SlotIndex < 0 && CellIndex < 0
                    && NodeId < 0 && LinkIndex < 0;
            }
        }

        public bool SameTarget(ChartHit other)
        {
            if (other == null)
            {
                return false;
            }

            if (SeriesIndex != other.SeriesIndex || PointIndex != other.PointIndex || SlotIndex != other.SlotIndex
                || CellIndex != other.CellIndex || NodeId != other.NodeId || LinkIndex != other.LinkIndex)
            {
                return false;
            }

            int a = SlotSeries == null ? 0 : SlotSeries.Length;
            int b = other.SlotSeries == null ? 0 : other.SlotSeries.Length;
            if (a != b)
            {
                return false;
            }

            for (int i = 0; i < a; i++)
            {
                if (SlotSeries[i] != other.SlotSeries[i])
                {
                    return false;
                }
            }

            return true;
        }
    }

    internal class ChartLayout
    {
        public float Width;
        public float Height;
        public float Scale = 1f;
        public RectangleF Content;
        public RectangleF Plot;
        public bool HasTitle;
        public RectangleF TitleRect;
        public bool HasLegend;
        public RectangleF LegendRect;
        public RectangleF[] LegendRects = new RectangleF[0];
        public List<ChartLegendItem> LegendItems = new List<ChartLegendItem>();
        public bool Empty;
        public bool TooSmall;
    }

    internal struct ChartNice
    {
        public double Min;
        public double Max;
        public double Step;
        public double[] Ticks;
    }

    internal sealed class SeriesPoints
    {
        public double[] Values;
        public double[] Xs;
        public string[] Labels;

        public int Count
        {
            get { return Values == null ? 0 : Values.Length; }
        }

        public bool HasFinite()
        {
            if (Values == null)
            {
                return false;
            }

            for (int i = 0; i < Values.Length; i++)
            {
                if (ChartMath.IsFinite(Values[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }

    internal sealed class IntervalPoints
    {
        public double[] Open;
        public double[] High;
        public double[] Low;
        public double[] Close;
        public double[] Volume;
        public string[] Labels;

        public int Count
        {
            get { return Open == null ? 0 : Open.Length; }
        }
    }

    internal sealed class BoxSlot
    {
        public string Label;
        public bool Valid;
        public double Min;
        public double Q1;
        public double Median;
        public double Q3;
        public double Max;
        public double Mean;
        public double[] Outliers = new double[0];
    }

    internal sealed class BoxStats
    {
        public bool Valid;
        public double Min;
        public double Q1;
        public double Median;
        public double Q3;
        public double Max;
        public double Mean;
        public double[] Outliers = new double[0];
    }

    internal sealed class HistogramResult
    {
        public double[] Edges;
        public double[] Counts;
        public double BinWidth;
    }

    /// <summary>Number crunching shared by the charts: scales, quartiles, binning, colour blends.</summary>
    internal static class ChartMath
    {
        private const double SnapEpsilon = 1e-7;

        public static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        public static double Clamp(double value, double low, double high)
        {
            if (double.IsNaN(value))
            {
                return low;
            }

            return value < low ? low : (value > high ? high : value);
        }

        public static float ClampF(float value, float low, float high)
        {
            if (float.IsNaN(value))
            {
                return low;
            }

            return value < low ? low : (value > high ? high : value);
        }

        public static double Coerce(double value, double fallback, double low, double high)
        {
            if (!IsFinite(value))
            {
                return fallback;
            }

            return value < low ? low : (value > high ? high : value);
        }

        public static int CoerceInt(int value, int low, int high)
        {
            return value < low ? low : (value > high ? high : value);
        }

        public static double EaseOutCubic(double t)
        {
            double p = Clamp(t, 0d, 1d);
            double inv = 1d - p;
            return 1d - inv * inv * inv;
        }

        public static double NiceStep(double raw, out double baseValue)
        {
            if (!IsFinite(raw) || raw <= 0)
            {
                raw = 1d;
            }

            double exp = Math.Floor(Math.Log10(raw));
            baseValue = Math.Pow(10d, exp);
            double factor = raw / baseValue;
            double[] choices = { 1d, 2d, 2.5d, 5d, 10d };
            for (int i = 0; i < choices.Length; i++)
            {
                if (choices[i] >= factor * (1d - 1e-9))
                {
                    return choices[i] * baseValue;
                }
            }

            return 10d * baseValue;
        }

        public static ChartNice Nice(double min, double max, int targetTicks)
        {
            if (!IsFinite(min) || !IsFinite(max))
            {
                min = 0d;
                max = 1d;
            }

            if (max < min)
            {
                double swap = min;
                min = max;
                max = swap;
            }

            if (targetTicks < 2)
            {
                targetTicks = 2;
            }

            if (targetTicks > 12)
            {
                targetTicks = 12;
            }

            if (max - min < 1e-9)
            {
                double center = max;
                if (Math.Abs(center) < 1e-12)
                {
                    min = 0d;
                    max = 1d;
                }
                else
                {
                    double unit = Math.Pow(10d, Math.Floor(Math.Log10(Math.Abs(center))));
                    min = center - unit * 0.5;
                    max = center + unit * 0.5;
                }
            }

            double baseValue;
            double step = NiceStep((max - min) / targetTicks, out baseValue);
            double lo = Math.Floor(min / step + SnapEpsilon) * step;
            double hi = Math.Ceiling(max / step - SnapEpsilon) * step;
            if (hi <= lo)
            {
                hi = lo + step;
            }

            return new ChartNice { Min = Clean(lo, step), Max = Clean(hi, step), Step = Clean(step, step), Ticks = BuildTicks(lo, hi, step) };
        }

        private static double Clean(double value, double step)
        {
            if (Math.Abs(value) < Math.Abs(step) * 1e-9)
            {
                return 0d;
            }

            int digits = 12 - (int)Math.Floor(Math.Log10(Math.Abs(step)));
            if (digits < 0)
            {
                digits = 0;
            }

            if (digits > 15)
            {
                digits = 15;
            }

            return Math.Round(value, digits);
        }

        public static double[] BuildTicks(double lo, double hi, double step)
        {
            if (!IsFinite(step) || step <= 0 || !IsFinite(lo) || !IsFinite(hi) || hi < lo)
            {
                return new double[0];
            }

            int count = (int)Math.Round((hi - lo) / step) + 1;
            if (count < 2)
            {
                count = 2;
            }

            if (count > 400)
            {
                return new double[0];
            }

            var ticks = new double[count];
            for (int i = 0; i < count; i++)
            {
                ticks[i] = Clean(lo + i * step, step);
            }

            ticks[count - 1] = Clean(hi, step);
            return ticks;
        }

        public static int StepDecimals(double step)
        {
            if (!IsFinite(step) || step <= 0)
            {
                return 0;
            }

            double value = Math.Abs(step);
            for (int d = 0; d <= 10; d++)
            {
                double scaled = value * Math.Pow(10d, d);
                if (Math.Abs(scaled - Math.Round(scaled)) < 1e-6)
                {
                    return d;
                }
            }

            return 10;
        }

        public static string FormatNumber(double value, double step)
        {
            if (!IsFinite(value))
            {
                return string.Empty;
            }

            int decimals = StepDecimals(step);
            if (Math.Abs(value) < 1e-12)
            {
                value = 0d;
            }

            return value.ToString(decimals == 0 ? "N0" : "N" + decimals, CultureInfo.InvariantCulture);
        }

        public static string FormatValue(double value, double step, string template)
        {
            string number = FormatNumber(value, step);
            if (string.IsNullOrEmpty(template) || template == "{}")
            {
                return number;
            }

            if (template.IndexOf("{}", StringComparison.Ordinal) >= 0)
            {
                return template.Replace("{}", number);
            }

            try
            {
                return string.Format(CultureInfo.InvariantCulture, template, value);
            }
            catch (FormatException)
            {
                return number;
            }
        }

        /// <summary>Largest-triangle-three-buckets downsampling; keeps the first and last index and is pure.</summary>
        public static int[] LargestTriangle(double[] xs, double[] ys, int threshold)
        {
            int n = xs == null ? 0 : xs.Length;
            if (n == 0)
            {
                return new int[0];
            }

            if (threshold >= n || threshold < 3)
            {
                var all = new int[n];
                for (int i = 0; i < n; i++)
                {
                    all[i] = i;
                }

                return all;
            }

            var sampled = new int[threshold];
            double every = (double)(n - 2) / (threshold - 2);
            int last = 0;
            sampled[0] = 0;
            for (int i = 0; i < threshold - 2; i++)
            {
                int avgStart = (int)Math.Floor((i + 1) * every) + 1;
                int avgEnd = (int)Math.Floor((i + 2) * every) + 1;
                if (avgStart >= n)
                {
                    avgStart = n - 1;
                }

                if (avgEnd > n)
                {
                    avgEnd = n;
                }

                double avgX = 0d;
                double avgY = 0d;
                int avgCount = 0;
                for (int j = avgStart; j < avgEnd; j++)
                {
                    avgX += xs[j];
                    avgY += ys[j];
                    avgCount++;
                }

                if (avgCount == 0)
                {
                    avgX = xs[n - 1];
                    avgY = ys[n - 1];
                }
                else
                {
                    avgX /= avgCount;
                    avgY /= avgCount;
                }

                int rangeStart = (int)Math.Floor(i * every) + 1;
                int rangeEnd = (int)Math.Floor((i + 1) * every) + 1;
                if (rangeEnd > n)
                {
                    rangeEnd = n;
                }

                double pointX = xs[last];
                double pointY = ys[last];
                double maxArea = -1d;
                int best = rangeStart;
                for (int j = rangeStart; j < rangeEnd; j++)
                {
                    double area = Math.Abs((pointX - avgX) * (ys[j] - pointY) - (pointX - xs[j]) * (avgY - pointY));
                    if (area > maxArea)
                    {
                        maxArea = area;
                        best = j;
                    }
                }

                sampled[i + 1] = best;
                last = best;
            }

            sampled[threshold - 1] = n - 1;
            return sampled;
        }

        public static double Quantile(double[] sorted, double p, FluentChartQuartileMethod method)
        {
            int n = sorted.Length;
            if (n == 0)
            {
                return double.NaN;
            }

            if (n == 1)
            {
                return sorted[0];
            }

            if (method == FluentChartQuartileMethod.Inclusive)
            {
                double h = (n - 1) * p;
                int lo = (int)Math.Floor(h);
                int hi = (int)Math.Ceiling(h);
                if (lo == hi)
                {
                    return sorted[lo];
                }

                return sorted[lo] + (h - lo) * (sorted[hi] - sorted[lo]);
            }

            double g = (n + 1) * p - 1d;
            if (g <= 0d)
            {
                return sorted[0];
            }

            if (g >= n - 1)
            {
                return sorted[n - 1];
            }

            int a = (int)Math.Floor(g);
            int b = (int)Math.Ceiling(g);
            if (a == b)
            {
                return sorted[a];
            }

            return sorted[a] + (g - a) * (sorted[b] - sorted[a]);
        }

        public static BoxStats ComputeBox(double[] samples, FluentChartQuartileMethod method, double whiskerRatio)
        {
            var stats = new BoxStats();
            if (samples == null || samples.Length == 0)
            {
                return stats;
            }

            var list = new List<double>(samples.Length);
            double sum = 0d;
            for (int i = 0; i < samples.Length; i++)
            {
                if (IsFinite(samples[i]))
                {
                    list.Add(samples[i]);
                    sum += samples[i];
                }
            }

            if (list.Count == 0)
            {
                return stats;
            }

            double[] sorted = list.ToArray();
            Array.Sort(sorted);
            int n = sorted.Length;
            double q1 = Quantile(sorted, 0.25, method);
            double median = Quantile(sorted, 0.5, method);
            double q3 = Quantile(sorted, 0.75, method);
            double iqr = q3 - q1;
            double ratio = IsFinite(whiskerRatio) ? Math.Max(0d, whiskerRatio) : 1.5d;
            double lowerFence = q1 - ratio * iqr;
            double upperFence = q3 + ratio * iqr;
            double eps = Math.Max(1e-12, Math.Abs(iqr) * 1e-12);

            int lowIdx = 0;
            while (lowIdx < n && sorted[lowIdx] < lowerFence - eps)
            {
                lowIdx++;
            }

            if (lowIdx >= n)
            {
                lowIdx = n - 1;
            }

            int highIdx = n - 1;
            while (highIdx >= 0 && sorted[highIdx] > upperFence + eps)
            {
                highIdx--;
            }

            if (highIdx < 0)
            {
                highIdx = 0;
            }

            if (lowIdx > highIdx)
            {
                double clamp = q1;
                lowIdx = 0;
                highIdx = n - 1;
                stats.Min = Math.Min(clamp, sorted[0]);
                stats.Max = Math.Max(clamp, sorted[n - 1]);
            }
            else
            {
                stats.Min = sorted[lowIdx];
                stats.Max = sorted[highIdx];
            }

            var outliers = new List<double>();
            for (int i = 0; i < lowIdx; i++)
            {
                outliers.Add(sorted[i]);
            }

            for (int i = highIdx + 1; i < n; i++)
            {
                outliers.Add(sorted[i]);
            }

            stats.Valid = true;
            stats.Q1 = q1;
            stats.Median = median;
            stats.Q3 = q3;
            stats.Mean = sum / n;
            stats.Outliers = outliers.ToArray();
            return stats;
        }

        public static HistogramResult Histogram(double[] samples, int bins, FluentChartHistogramRule rule)
        {
            if (samples == null || samples.Length == 0)
            {
                return null;
            }

            var values = new List<double>(samples.Length);
            for (int i = 0; i < samples.Length; i++)
            {
                if (IsFinite(samples[i]))
                {
                    values.Add(samples[i]);
                }
            }

            if (values.Count == 0)
            {
                return null;
            }

            double[] sorted = values.ToArray();
            Array.Sort(sorted);
            int n = sorted.Length;
            double min = sorted[0];
            double max = sorted[n - 1];

            int count = bins;
            if (count <= 0)
            {
                count = 0;
                if (rule == FluentChartHistogramRule.Fd || rule == FluentChartHistogramRule.Auto)
                {
                    double q1 = Quantile(sorted, 0.25, FluentChartQuartileMethod.Inclusive);
                    double q3 = Quantile(sorted, 0.75, FluentChartQuartileMethod.Inclusive);
                    double iqr = q3 - q1;
                    if (iqr > 1e-12)
                    {
                        double width = 2d * iqr / Math.Pow(n, 1d / 3d);
                        if (width > 0d && IsFinite(width))
                        {
                            double span = max - min;
                            if (span < 1e-12)
                            {
                                span = 1d;
                            }

                            int fd = (int)Math.Ceiling(span / width);
                            if (fd >= 1 && fd <= 512)
                            {
                                count = fd;
                            }
                        }
                    }
                }

                if (count <= 0)
                {
                    count = (int)Math.Ceiling(Math.Log(n, 2d)) + 1;
                }
            }

            count = CoerceInt(count, 1, 512);
            if (max - min < 1e-12)
            {
                min -= 0.5d;
                max += 0.5d;
            }

            double binWidth = (max - min) / count;
            var edges = new double[count + 1];
            for (int i = 0; i <= count; i++)
            {
                edges[i] = i == count ? max : min + i * binWidth;
            }

            var counts = new double[count];
            for (int i = 0; i < n; i++)
            {
                int idx = (int)Math.Floor((sorted[i] - min) / binWidth);
                if (idx < 0)
                {
                    idx = 0;
                }

                if (idx >= count)
                {
                    idx = count - 1;
                }

                counts[idx] += 1d;
            }

            return new HistogramResult { Edges = edges, Counts = counts, BinWidth = binWidth };
        }

        public static bool LinearRegression(double[] xs, double[] ys, out double slope, out double intercept)
        {
            slope = 0d;
            intercept = 0d;
            if (xs == null || ys == null || xs.Length != ys.Length)
            {
                return false;
            }

            int n = 0;
            double sumX = 0d;
            double sumY = 0d;
            double sumXY = 0d;
            double sumXX = 0d;
            for (int i = 0; i < xs.Length; i++)
            {
                if (!IsFinite(xs[i]) || !IsFinite(ys[i]))
                {
                    continue;
                }

                n++;
                sumX += xs[i];
                sumY += ys[i];
                sumXY += xs[i] * ys[i];
                sumXX += xs[i] * xs[i];
            }

            if (n < 2)
            {
                return false;
            }

            double denom = n * sumXX - sumX * sumX;
            if (Math.Abs(denom) < 1e-12)
            {
                return false;
            }

            slope = (n * sumXY - sumX * sumY) / denom;
            intercept = (sumY - slope * sumX) / n;
            return IsFinite(slope) && IsFinite(intercept);
        }

        public static void MovingAverage(double[] xs, double[] ys, out double[] outX, out double[] outY)
        {
            var indices = new List<int>();
            for (int i = 0; i < xs.Length; i++)
            {
                if (IsFinite(xs[i]) && IsFinite(ys[i]))
                {
                    indices.Add(i);
                }
            }

            int n = indices.Count;
            if (n == 0)
            {
                outX = new double[0];
                outY = new double[0];
                return;
            }

            var order = indices.ToArray();
            Array.Sort(order, delegate(int a, int b)
            {
                int cmp = xs[a].CompareTo(xs[b]);
                return cmp != 0 ? cmp : a.CompareTo(b);
            });
            int window = (int)Math.Round(Math.Sqrt(n));
            if (window < 2)
            {
                window = 2;
            }

            if (window > 30)
            {
                window = 30;
            }

            if (window > n)
            {
                window = n;
            }

            outX = new double[n];
            outY = new double[n];
            int half = window / 2;
            for (int i = 0; i < n; i++)
            {
                int from = i - half;
                int to = from + window - 1;
                if (from < 0)
                {
                    from = 0;
                    to = Math.Min(n - 1, window - 1);
                }

                if (to >= n)
                {
                    to = n - 1;
                    from = Math.Max(0, n - window);
                }

                double sum = 0d;
                for (int j = from; j <= to; j++)
                {
                    sum += ys[order[j]];
                }

                outX[i] = xs[order[i]];
                outY[i] = sum / (to - from + 1);
            }
        }

        public static IntervalPoints AggregateOhlc(IntervalPoints source, FluentChartPeriodAggregation period)
        {
            if (source == null || source.Count == 0 || period == FluentChartPeriodAggregation.None)
            {
                return source;
            }

            int count = source.Count;
            var keys = new long[count];
            bool allParsed = true;
            for (int i = 0; i < count; i++)
            {
                DateTime when;
                if (TryParseDate(source.Labels != null && i < source.Labels.Length ? source.Labels[i] : null, out when))
                {
                    keys[i] = period == FluentChartPeriodAggregation.Month
                        ? when.Year * 12L + when.Month
                        : MondayOf(when).Ticks;
                }
                else
                {
                    allParsed = false;
                    break;
                }
            }

            if (!allParsed)
            {
                int size = period == FluentChartPeriodAggregation.Month ? 30 : 7;
                for (int i = 0; i < count; i++)
                {
                    keys[i] = i / size;
                }
            }

            var open = new List<double>();
            var high = new List<double>();
            var low = new List<double>();
            var close = new List<double>();
            var volume = new List<double>();
            var labels = new List<string>();

            int pos = 0;
            while (pos < count)
            {
                long key = keys[pos];
                bool any = false;
                double o = double.NaN;
                double h = double.NaN;
                double l = double.NaN;
                double c = double.NaN;
                double v = double.NaN;
                string label = source.Labels != null && pos < source.Labels.Length ? source.Labels[pos] : null;
                while (pos < count && keys[pos] == key)
                {
                    double bo = source.Open[pos];
                    double bh = source.High[pos];
                    double bl = source.Low[pos];
                    double bc = source.Close[pos];
                    if (IsFinite(bo) && IsFinite(bh) && IsFinite(bl) && IsFinite(bc))
                    {
                        if (!any)
                        {
                            o = bo;
                        }

                        c = bc;
                        h = any ? Math.Max(h, bh) : bh;
                        l = any ? Math.Min(l, bl) : bl;
                        any = true;
                    }

                    double bv = source.Volume != null && pos < source.Volume.Length ? source.Volume[pos] : double.NaN;
                    if (IsFinite(bv))
                    {
                        v = IsFinite(v) ? v + bv : bv;
                    }

                    pos++;
                }

                if (any)
                {
                    open.Add(o);
                    high.Add(h);
                    low.Add(l);
                    close.Add(c);
                    volume.Add(v);
                    labels.Add(label);
                }
            }

            return new IntervalPoints
            {
                Open = open.ToArray(),
                High = high.ToArray(),
                Low = low.ToArray(),
                Close = close.ToArray(),
                Volume = volume.ToArray(),
                Labels = labels.ToArray()
            };
        }

        private static DateTime MondayOf(DateTime when)
        {
            int offset = ((int)when.DayOfWeek + 6) % 7;
            return when.Date.AddDays(-offset);
        }

        private static bool TryParseDate(string text, out DateTime when)
        {
            when = DateTime.MinValue;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out when)
                || DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out when);
        }

        public static ChartNice NiceAxis(double dataMin, double dataMax, double pinMin, double pinMax, bool fixedPercent)
        {
            bool noData = !IsFinite(dataMin) || !IsFinite(dataMax);
            bool noPin = !IsFinite(pinMin) && !IsFinite(pinMax);
            if (noData && noPin && !fixedPercent)
            {
                return new ChartNice { Min = 0d, Max = 1d, Step = 1d, Ticks = new[] { 0d, 1d } };
            }

            double min = fixedPercent ? 0d : (noData ? 0d : dataMin);
            double max = fixedPercent ? 100d : (noData ? 1d : dataMax);
            if (IsFinite(pinMin))
            {
                min = pinMin;
            }

            if (IsFinite(pinMax))
            {
                max = pinMax;
            }

            return Nice(min, max, 5);
        }

        public static double RelativeLuminance(Color color)
        {
            return 0.2126d * LinearChannel(color.R) + 0.7152d * LinearChannel(color.G) + 0.0722d * LinearChannel(color.B);
        }

        private static double LinearChannel(byte channel)
        {
            double c = channel / 255d;
            return c <= 0.03928d ? c / 12.92d : Math.Pow((c + 0.055d) / 1.055d, 2.4d);
        }

        public static double ContrastRatio(Color a, Color b)
        {
            double la = RelativeLuminance(a);
            double lb = RelativeLuminance(b);
            double high = Math.Max(la, lb);
            double low = Math.Min(la, lb);
            return (high + 0.05d) / (low + 0.05d);
        }

        public static Color Lerp(Color from, Color to, double t)
        {
            double p = Clamp(t, 0d, 1d);
            return Color.FromArgb(
                (int)Math.Round(from.A + (to.A - from.A) * p),
                (int)Math.Round(from.R + (to.R - from.R) * p),
                (int)Math.Round(from.G + (to.G - from.G) * p),
                (int)Math.Round(from.B + (to.B - from.B) * p));
        }

        public static Color RampColor(Color[] stops, double t)
        {
            if (stops == null || stops.Length == 0)
            {
                return Color.Empty;
            }

            if (stops.Length == 1)
            {
                return stops[0];
            }

            double p = Clamp(t, 0d, 1d) * (stops.Length - 1);
            int index = (int)Math.Floor(p);
            if (index >= stops.Length - 1)
            {
                return stops[stops.Length - 1];
            }

            return Lerp(stops[index], stops[index + 1], p - index);
        }

        /// <summary>Light cell backgrounds take dark ink, dark ones light ink; threshold on relative luminance.</summary>
        public static bool UseLightInk(Color background)
        {
            return RelativeLuminance(background) < 0.45d;
        }

        /// <summary>Readable text colour over <paramref name="background"/>; the palette's primary/inverse roles swap in dark themes.</summary>
        public static Color InkFor(FluentPalette palette, Color background)
        {
            if (palette == null)
            {
                return UseLightInk(background) ? Color.White : Color.Black;
            }

            bool darkTheme = palette.Theme == ApplicationTheme.Dark;
            bool lightInk = UseLightInk(background);
            if (lightInk)
            {
                return darkTheme ? palette.TextFillPrimary : palette.TextFillInverse;
            }

            return darkTheme ? palette.TextFillInverse : palette.TextFillPrimary;
        }
    }

    /// <summary>Reads chart data out of loose sources with the same tolerant rules as the sparkline.</summary>
    internal static class ChartData
    {
        public static bool TryToDouble(object raw, out double value)
        {
            value = 0d;
            if (raw == null)
            {
                return false;
            }

            if (raw is double)
            {
                value = (double)raw;
                return ChartMath.IsFinite(value);
            }

            if (raw is string)
            {
                return double.TryParse((string)raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                    && ChartMath.IsFinite(value);
            }

            try
            {
                value = Convert.ToDouble(raw, CultureInfo.InvariantCulture);
            }
            catch (InvalidCastException)
            {
                return false;
            }
            catch (FormatException)
            {
                return false;
            }
            catch (OverflowException)
            {
                return false;
            }

            return ChartMath.IsFinite(value);
        }

        public static object ReadPath(object target, string path)
        {
            if (target == null)
            {
                return null;
            }

            string trimmed = path == null ? string.Empty : path.Trim();
            if (trimmed.Length == 0)
            {
                return target;
            }

            object current = target;
            string[] parts = trimmed.Split('.');
            for (int i = 0; i < parts.Length && current != null; i++)
            {
                string name = parts[i].Trim();
                if (name.Length == 0)
                {
                    return null;
                }

                PropertyInfo property = current.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                if (property == null || !property.CanRead)
                {
                    return null;
                }

                try
                {
                    current = property.GetValue(current, null);
                }
                catch (TargetInvocationException)
                {
                    return null;
                }
            }

            return current;
        }

        public static string ToLabel(object raw)
        {
            if (raw == null)
            {
                return string.Empty;
            }

            string text = raw as string;
            if (text != null)
            {
                return text;
            }

            if (raw is DateTime)
            {
                return ((DateTime)raw).ToString("d", CultureInfo.CurrentCulture);
            }

            try
            {
                return Convert.ToString(raw, CultureInfo.CurrentCulture) ?? string.Empty;
            }
            catch (InvalidCastException)
            {
                return string.Empty;
            }
        }

        public static SeriesPoints ReadSeries(FluentChartSeries series, int limit)
        {
            var empty = new SeriesPoints { Values = new double[0], Xs = new double[0], Labels = new string[0] };
            if (series == null || series.ItemsSource == null || limit <= 0)
            {
                return empty;
            }

            var values = new List<double>();
            var xs = new List<double>();
            var labels = new List<string>();
            string valuePath = series.ValuePath ?? string.Empty;
            string labelPath = series.LabelPath ?? string.Empty;
            string xPath = series.XValuePath ?? string.Empty;

            foreach (object item in series.ItemsSource)
            {
                object rawValue = valuePath.Length > 0 ? ReadPath(item, valuePath) : item;
                double value;
                values.Add(TryToDouble(rawValue, out value) ? value : double.NaN);

                double x = double.NaN;
                if (xPath.Length > 0)
                {
                    double parsed;
                    if (TryToDouble(ReadPath(item, xPath), out parsed))
                    {
                        x = parsed;
                    }
                }

                xs.Add(x);
                labels.Add(labelPath.Length > 0 ? ToLabel(ReadPath(item, labelPath)) : null);

                if (values.Count >= limit)
                {
                    break;
                }
            }

            return new SeriesPoints { Values = values.ToArray(), Xs = xs.ToArray(), Labels = labels.ToArray() };
        }

        public static IntervalPoints ReadInterval(FluentChartIntervalSeries series, int limit)
        {
            var empty = new IntervalPoints
            {
                Open = new double[0], High = new double[0], Low = new double[0], Close = new double[0],
                Volume = new double[0], Labels = new string[0]
            };

            if (series == null || series.ItemsSource == null || limit <= 0)
            {
                return empty;
            }

            var open = new List<double>();
            var high = new List<double>();
            var low = new List<double>();
            var close = new List<double>();
            var volume = new List<double>();
            var labels = new List<string>();
            string openPath = series.OpenPath ?? string.Empty;
            string highPath = series.HighPath ?? string.Empty;
            string lowPath = series.LowPath ?? string.Empty;
            string closePath = series.ClosePath ?? string.Empty;
            string volumePath = series.VolumePath ?? string.Empty;
            string labelPath = series.LabelPath ?? string.Empty;

            foreach (object item in series.ItemsSource)
            {
                double o = double.NaN;
                double h = double.NaN;
                double l = double.NaN;
                double c = double.NaN;
                double v = double.NaN;
                if (ReadNumber(item, openPath, out o) && ReadNumber(item, highPath, out h)
                    && ReadNumber(item, lowPath, out l) && ReadNumber(item, closePath, out c))
                {
                    if (volumePath.Length > 0)
                    {
                        ReadNumber(item, volumePath, out v);
                    }
                }
                else
                {
                    o = double.NaN;
                    h = double.NaN;
                    l = double.NaN;
                    c = double.NaN;
                }

                open.Add(o);
                high.Add(h);
                low.Add(l);
                close.Add(c);
                volume.Add(v);
                labels.Add(labelPath.Length > 0 ? ToLabel(ReadPath(item, labelPath)) : null);
                if (open.Count >= limit)
                {
                    break;
                }
            }

            return new IntervalPoints
            {
                Open = open.ToArray(),
                High = high.ToArray(),
                Low = low.ToArray(),
                Close = close.ToArray(),
                Volume = volume.ToArray(),
                Labels = labels.ToArray()
            };
        }

        private static bool ReadNumber(object item, string path, out double value)
        {
            value = double.NaN;
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            double parsed;
            if (!TryToDouble(ReadPath(item, path), out parsed))
            {
                return false;
            }

            value = parsed;
            return true;
        }

        public static BoxSlot[] ReadBoxes(FluentChartBoxSeries series, int limit,
            FluentChartQuartileMethod method, double whiskerRatio)
        {
            if (series == null || series.ItemsSource == null || limit <= 0)
            {
                return new BoxSlot[0];
            }

            var map = new Dictionary<string, object>();
            map["min"] = series.MinPath ?? string.Empty;
            map["q1"] = series.Q1Path ?? string.Empty;
            map["median"] = series.MedianPath ?? string.Empty;
            map["q3"] = series.Q3Path ?? string.Empty;
            map["max"] = series.MaxPath ?? string.Empty;
            map["outlier"] = series.OutlierPath ?? string.Empty;

            bool precomputed = ((string)map["min"]).Length > 0 && ((string)map["q1"]).Length > 0
                && ((string)map["median"]).Length > 0 && ((string)map["q3"]).Length > 0
                && ((string)map["max"]).Length > 0;

            if (!precomputed)
            {
                // Flat sample list: one box per series, computed from every finite number it yields.
                var samples = new List<double>();
                string valuePath = series.ValuePath ?? string.Empty;
                foreach (object item in series.ItemsSource)
                {
                    double value;
                    if (TryToDouble(valuePath.Length > 0 ? ReadPath(item, valuePath) : item, out value))
                    {
                        samples.Add(value);
                    }

                    if (samples.Count >= limit)
                    {
                        break;
                    }
                }

                BoxStats stats = ChartMath.ComputeBox(samples.ToArray(), method, whiskerRatio);
                if (!stats.Valid)
                {
                    return new BoxSlot[0];
                }

                return new[]
                {
                    new BoxSlot
                    {
                        Label = series.Name,
                        Valid = true,
                        Min = stats.Min,
                        Q1 = stats.Q1,
                        Median = stats.Median,
                        Q3 = stats.Q3,
                        Max = stats.Max,
                        Mean = stats.Mean,
                        Outliers = stats.Outliers
                    }
                };
            }

            var slots = new List<BoxSlot>();
            string labelPath = series.LabelPath ?? string.Empty;
            string outlierPath = series.OutlierPath ?? string.Empty;
            foreach (object item in series.ItemsSource)
            {
                double min;
                double q1;
                double median;
                double q3;
                double max;
                var slot = new BoxSlot
                {
                    Label = labelPath.Length > 0 ? ToLabel(ReadPath(item, labelPath)) : null
                };
                if (ReadNumber(item, (string)map["min"], out min) && ReadNumber(item, (string)map["q1"], out q1)
                    && ReadNumber(item, (string)map["median"], out median) && ReadNumber(item, (string)map["q3"], out q3)
                    && ReadNumber(item, (string)map["max"], out max))
                {
                    slot.Valid = true;
                    slot.Min = Math.Min(min, Math.Min(q1, Math.Min(median, Math.Min(q3, max))));
                    slot.Q1 = q1;
                    slot.Median = median;
                    slot.Q3 = q3;
                    slot.Max = Math.Max(min, Math.Max(q1, Math.Max(median, Math.Max(q3, max))));
                    slot.Mean = double.NaN;
                    var outliers = new List<double>();
                    if (outlierPath.Length > 0)
                    {
                        IEnumerable raw = ReadPath(item, outlierPath) as IEnumerable;
                        if (raw != null && !(raw is string))
                        {
                            foreach (object entry in raw)
                            {
                                double parsed;
                                if (TryToDouble(entry, out parsed))
                                {
                                    outliers.Add(parsed);
                                }
                            }
                        }
                    }

                    slot.Outliers = outliers.ToArray();
                }

                slots.Add(slot);
                if (slots.Count >= limit)
                {
                    break;
                }
            }

            return slots.ToArray();
        }
    }

    /// <summary>Shape primitives shared by the charts: symbols, bar corners, sectors, dashed pens.</summary>
    internal static class ChartDraw
    {
        public static Pen GridPen(Color color, float width, float scale)
        {
            var pen = new Pen(color, Math.Max(1f, width)) { DashPattern = new[] { 2f, 3f } };
            return pen;
        }

        public static GraphicsPath SymbolPath(FluentChartSymbolKind kind, float cx, float cy, float radius)
        {
            var path = new GraphicsPath();
            float r = Math.Max(0.5f, radius);
            switch (kind)
            {
                case FluentChartSymbolKind.Square:
                    path.AddRectangle(new RectangleF(cx - r, cy - r, r * 2f, r * 2f));
                    break;
                case FluentChartSymbolKind.Triangle:
                    path.AddPolygon(new[]
                    {
                        new PointF(cx, cy - r), new PointF(cx + r, cy + r), new PointF(cx - r, cy + r)
                    });
                    break;
                case FluentChartSymbolKind.Diamond:
                    path.AddPolygon(new[]
                    {
                        new PointF(cx, cy - r), new PointF(cx + r, cy), new PointF(cx, cy + r), new PointF(cx - r, cy)
                    });
                    break;
                case FluentChartSymbolKind.Cross:
                    float t = r * 0.36f;
                    path.AddPolygon(new[]
                    {
                        new PointF(cx - t, cy - r), new PointF(cx + t, cy - r), new PointF(cx + t, cy - t),
                        new PointF(cx + r, cy - t), new PointF(cx + r, cy + t), new PointF(cx + t, cy + t),
                        new PointF(cx + t, cy + r), new PointF(cx - t, cy + r), new PointF(cx - t, cy + t),
                        new PointF(cx - r, cy + t), new PointF(cx - r, cy - t), new PointF(cx - t, cy - t)
                    });
                    break;
                case FluentChartSymbolKind.None:
                    break;
                default:
                    path.AddEllipse(cx - r, cy - r, r * 2f, r * 2f);
                    break;
            }

            return path;
        }

        public static void FillSymbol(Graphics g, FluentChartSymbolKind kind, float cx, float cy, float radius, Color color)
        {
            if (kind == FluentChartSymbolKind.None || radius <= 0f)
            {
                return;
            }

            using (GraphicsPath path = SymbolPath(kind, cx, cy, radius))
            using (var brush = new SolidBrush(color))
            {
                g.FillPath(brush, path);
            }
        }

        public static void DrawSymbol(Graphics g, FluentChartSymbolKind kind, float cx, float cy, float radius, Color color, float width)
        {
            if (kind == FluentChartSymbolKind.None || radius <= 0f)
            {
                return;
            }

            using (GraphicsPath path = SymbolPath(kind, cx, cy, radius))
            using (var pen = new Pen(color, Math.Max(0.5f, width)))
            {
                g.DrawPath(pen, path);
            }
        }

        public static GraphicsPath BarCorners(RectangleF rect, float radius, bool topLeft, bool topRight, bool bottomRight, bool bottomLeft)
        {
            var path = new GraphicsPath();
            float w = rect.Width;
            float h = rect.Height;
            if (w <= 0f || h <= 0f)
            {
                return path;
            }

            float max = Math.Min(w, h) / 2f;
            float r = Math.Max(0f, Math.Min(radius, max));
            float x = rect.X;
            float y = rect.Y;
            float rtl = topLeft ? r : 0f;
            float rtr = topRight ? r : 0f;
            float rbr = bottomRight ? r : 0f;
            float rbl = bottomLeft ? r : 0f;

            path.AddLine(new PointF(x + rtl, y), new PointF(x + w - rtr, y));
            if (rtr > 0f)
            {
                path.AddArc(x + w - rtr * 2f, y, rtr * 2f, rtr * 2f, 270f, 90f);
            }

            path.AddLine(new PointF(x + w, y + rtr), new PointF(x + w, y + h - rbr));
            if (rbr > 0f)
            {
                path.AddArc(x + w - rbr * 2f, y + h - rbr * 2f, rbr * 2f, rbr * 2f, 0f, 90f);
            }

            path.AddLine(new PointF(x + w - rbr, y + h), new PointF(x + rbl, y + h));
            if (rbl > 0f)
            {
                path.AddArc(x, y + h - rbl * 2f, rbl * 2f, rbl * 2f, 90f, 90f);
            }

            path.AddLine(new PointF(x, y + h - rbl), new PointF(x, y + rtl));
            if (rtl > 0f)
            {
                path.AddArc(x, y, rtl * 2f, rtl * 2f, 180f, 90f);
            }

            path.CloseFigure();
            return path;
        }

        public static GraphicsPath SectorPath(float cx, float cy, float outerRadius, float innerRadius, float startAngle, float sweepAngle)
        {
            var path = new GraphicsPath();
            if (outerRadius <= 0f || Math.Abs(sweepAngle) < 1e-4f)
            {
                return path;
            }

            if (Math.Abs(sweepAngle) >= 359.99f)
            {
                path.FillMode = FillMode.Alternate;
                path.AddEllipse(cx - outerRadius, cy - outerRadius, outerRadius * 2f, outerRadius * 2f);
                if (innerRadius > 0f)
                {
                    path.AddEllipse(cx - innerRadius, cy - innerRadius, innerRadius * 2f, innerRadius * 2f);
                }

                return path;
            }

            float sweep = Math.Max(-360f, Math.Min(360f, sweepAngle));
            var outer = new RectangleF(cx - outerRadius, cy - outerRadius, outerRadius * 2f, outerRadius * 2f);
            path.AddArc(outer, startAngle, sweep);
            if (innerRadius > 0f && innerRadius < outerRadius)
            {
                var inner = new RectangleF(cx - innerRadius, cy - innerRadius, innerRadius * 2f, innerRadius * 2f);
                path.AddArc(inner, startAngle + sweep, -sweep);
            }
            else
            {
                path.AddLine(new PointF(cx, cy), new PointF(cx, cy));
            }

            path.CloseFigure();
            return path;
        }

        public static double Distance(PointF a, PointF b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }
}

using System;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Controls;

namespace WinformUi.Gallery
{
    /// <summary>The 13 chart controls: line, bar, scatter, candlestick, boxplot, pie, radar, gauge,
    /// funnel, heatmap, treemap, sunburst and sankey. The first five form the Cartesian wheel.</summary>
    public class ChartsPage : GalleryPage
    {
        private static readonly string[] Months = { "Jan", "Feb", "Mar", "Apr", "May", "Jun" };

        public ChartsPage() : base("Charts")
        {
            AddDescription("Thirteen charts with a shared interaction core: hover tooltips, legend toggles, keyboard slot navigation, accessible summaries and PNG export. Line, Bar, Scatter, Candlestick and Boxplot add wheel/box zoom and the shared window; Pie, Radar, Gauge, Funnel, Heatmap, TreeMap, Sunburst and Sankey provide non-Cartesian layouts and show their own tooltips.");

            AddSection("FluentLineChart");
            AddRow().Controls.Add(Put(LineChart()));

            AddSection("FluentBarChart");
            AddRow().Controls.Add(Put(BarChart()));

            AddSection("FluentScatterChart");
            AddRow().Controls.Add(Put(ScatterChart()));

            AddSection("FluentCandlestickChart");
            AddRow().Controls.Add(Put(CandlestickChart()));

            AddSection("FluentBoxplotChart");
            AddRow().Controls.Add(Put(BoxplotChart()));

            AddSection("FluentPieChart");
            AddRow().Controls.Add(Put(PieChart()));

            AddSection("FluentRadarChart");
            AddRow().Controls.Add(Put(RadarChart()));

            AddSection("FluentGaugeChart");
            AddRow().Controls.Add(Put(GaugeChart()));

            AddSection("FluentFunnelChart");
            AddRow().Controls.Add(Put(FunnelChart()));

            AddSection("FluentHeatmapChart");
            AddRow().Controls.Add(Put(HeatmapChart()));

            AddSection("FluentTreeMapChart");
            AddRow().Controls.Add(Put(TreeMapChart()));

            AddSection("FluentSunburstChart");
            AddRow().Controls.Add(Put(SunburstChart()));

            AddSection("FluentSankeyChart");
            AddRow().Controls.Add(Put(SankeyChart()));
        }

        private static T Put<T>(T chart) where T : Control
        {
            chart.Size = new Size(560, 280);
            chart.Margin = new Padding(0, 0, 16, 8);
            return chart;
        }

        private static FluentLineChart LineChart()
        {
            var chart = new FluentLineChart { Title = "Weekly active teams", XAxisTitle = "Month", YAxisTitle = "Teams" };
            chart.Series.Add(new FluentChartSeries
            {
                Name = "Free",
                ItemsSource = Points(Months, 32, 45, 38, 52, 61, 58),
                ValuePath = "Value",
                LabelPath = "Name"
            });
            chart.Series.Add(new FluentChartSeries
            {
                Name = "Pro",
                ItemsSource = Points(Months, 18, 24, 29, 35, 42, 49),
                ValuePath = "Value",
                LabelPath = "Name"
            });
            return chart;
        }

        private static FluentBarChart BarChart()
        {
            var chart = new FluentBarChart { Title = "Revenue by region" };
            string[] regions = { "East", "West", "North", "South", "Central" };
            chart.Series.Add(new FluentChartSeries
            {
                Name = "2025",
                ItemsSource = Points(regions, 42, 38, 31, 27, 22),
                ValuePath = "Value",
                LabelPath = "Name"
            });
            chart.Series.Add(new FluentChartSeries
            {
                Name = "2026",
                ItemsSource = Points(regions, 48, 44, 35, 33, 26),
                ValuePath = "Value",
                LabelPath = "Name"
            });
            return chart;
        }

        private static FluentScatterChart ScatterChart()
        {
            var chart = new FluentScatterChart { Title = "Spend vs conversions", ShowTrendLine = true };
            chart.Series.Add(new FluentChartSeries
            {
                Name = "Campaign A",
                ItemsSource = new[]
                {
                    new ChartItem { X = 12, Y = 18 }, new ChartItem { X = 20, Y = 31 }, new ChartItem { X = 26, Y = 29 },
                    new ChartItem { X = 34, Y = 46 }, new ChartItem { X = 41, Y = 52 }
                },
                ValuePath = "Y",
                XValuePath = "X"
            });
            chart.Series.Add(new FluentChartSeries
            {
                Name = "Campaign B",
                ItemsSource = new[]
                {
                    new ChartItem { X = 15, Y = 14 }, new ChartItem { X = 22, Y = 24 }, new ChartItem { X = 30, Y = 33 },
                    new ChartItem { X = 36, Y = 38 }, new ChartItem { X = 45, Y = 49 }
                },
                ValuePath = "Y",
                XValuePath = "X"
            });
            return chart;
        }

        private static FluentCandlestickChart CandlestickChart()
        {
            var chart = new FluentCandlestickChart { Title = "ACME daily", ShowVolume = true };
            chart.IntervalSeries = new FluentChartIntervalSeries
            {
                Name = "ACME",
                LabelPath = "Name",
                ItemsSource = new[]
                {
                    new ChartItem { Name = "Mon", Open = 102, High = 110, Low = 99, Close = 107, Volume = 1200 },
                    new ChartItem { Name = "Tue", Open = 107, High = 112, Low = 104, Close = 105, Volume = 980 },
                    new ChartItem { Name = "Wed", Open = 105, High = 109, Low = 101, Close = 103, Volume = 870 },
                    new ChartItem { Name = "Thu", Open = 103, High = 115, Low = 103, Close = 113, Volume = 1520 },
                    new ChartItem { Name = "Fri", Open = 113, High = 118, Low = 110, Close = 116, Volume = 1310 },
                    new ChartItem { Name = "Sat", Open = 116, High = 117, Low = 108, Close = 109, Volume = 760 },
                    new ChartItem { Name = "Sun", Open = 109, High = 114, Low = 106, Close = 112, Volume = 910 }
                },
                OpenPath = "Open",
                HighPath = "High",
                LowPath = "Low",
                ClosePath = "Close",
                VolumePath = "Volume"
            };
            return chart;
        }

        private static FluentBoxplotChart BoxplotChart()
        {
            var chart = new FluentBoxplotChart { Title = "Latency by endpoint", MeanMarker = true };
            chart.BoxSeries = new FluentChartBoxSeries
            {
                Name = "Latency",
                LabelPath = "Name",
                ItemsSource = new[]
                {
                    new ChartItem { Name = "List", Min = 12, Q1 = 18, Median = 24, Q3 = 31, Max = 44, Outliers = new double[] { 52, 58 } },
                    new ChartItem { Name = "Detail", Min = 20, Q1 = 27, Median = 34, Q3 = 45, Max = 62, Outliers = new double[] { 71 } },
                    new ChartItem { Name = "Search", Min = 35, Q1 = 48, Median = 61, Q3 = 79, Max = 96, Outliers = new double[0] },
                    new ChartItem { Name = "Export", Min = 48, Q1 = 66, Median = 84, Q3 = 105, Max = 130, Outliers = new double[] { 142 } }
                },
                MinPath = "Min",
                Q1Path = "Q1",
                MedianPath = "Median",
                Q3Path = "Q3",
                MaxPath = "Max",
                OutlierPath = "Outliers"
            };
            return chart;
        }

        private static FluentPieChart PieChart()
        {
            var chart = new FluentPieChart
            {
                Title = "Traffic by device",
                InnerRadiusRatio = 0.55,
                CenterText = "Visits",
                CenterValue = "980"
            };
            chart.ItemsSource = Points(new[] { "Desktop", "Mobile", "Tablet", "Other" }, 420, 380, 120, 60);
            chart.ValuePath = "Value";
            chart.LabelPath = "Name";
            return chart;
        }

        private static FluentRadarChart RadarChart()
        {
            var chart = new FluentRadarChart { Title = "Product comparison" };
            foreach (string axis in new[] { "Speed", "Ease", "Stability", "Features", "Price" })
            {
                chart.Indicators.Add(new FluentChartRadarIndicator(axis));
            }

            chart.Series.Add(new FluentChartSeries { Name = "Product A", ItemsSource = new[] { 86d, 72d, 90d, 78d, 64d } });
            chart.Series.Add(new FluentChartSeries { Name = "Product B", ItemsSource = new[] { 70d, 88d, 76d, 92d, 80d } });
            return chart;
        }

        private static FluentGaugeChart GaugeChart()
        {
            var chart = new FluentGaugeChart { Title = "Server load", ValueTextFormat = "{0}%" };
            chart.Indicators.Add(new FluentGaugeIndicator("CPU", 62));
            chart.Indicators.Add(new FluentGaugeIndicator("Memory", 38) { RadiusRatio = 0.72 });
            chart.ColorStops.Add(new FluentGaugeStop(0, Color.FromArgb(0x2E, 0x7D, 0x32)));
            chart.ColorStops.Add(new FluentGaugeStop(0.6, Color.FromArgb(0xE0, 0x9F, 0x1A)));
            chart.ColorStops.Add(new FluentGaugeStop(0.85, Color.FromArgb(0xD1, 0x34, 0x38)));
            return chart;
        }

        private static FluentFunnelChart FunnelChart()
        {
            var chart = new FluentFunnelChart { Title = "Checkout funnel" };
            chart.ItemsSource = Points(new[] { "Visit", "Sign-up", "Cart", "Order", "Pay" }, 1000, 620, 310, 180, 96);
            chart.ValuePath = "Value";
            chart.LabelPath = "Name";
            return chart;
        }

        private static FluentHeatmapChart HeatmapChart()
        {
            var chart = new FluentHeatmapChart
            {
                Title = "Activity by weekday",
                Rows = new[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" },
                Columns = new[] { "W1", "W2", "W3", "W4", "W5", "W6" },
                ShowCellValues = true
            };
            var cells = new double[7][];
            for (int r = 0; r < 7; r++)
            {
                cells[r] = new double[6];
                for (int c = 0; c < 6; c++)
                {
                    cells[r][c] = r == 5 || r == 6 ? 20 + c * 4 + r : 55 + 30 * Math.Sin((r * 1.1 + c * 0.7)) + c * 4;
                }
            }

            chart.Cells = cells;
            return chart;
        }

        private static FluentTreeMapChart TreeMapChart()
        {
            var root = new FluentChartHierarchyNode { Label = "Product line" };
            root.Children.Add(Group("Hardware", "Servers", 42, "Devices", 28, "Parts", 18));
            root.Children.Add(Group("Software", "Desktop", 36, "Cloud", 30, "Add-ons", 12));
            var chart = new FluentTreeMapChart { Title = "Portfolio", Root = root };
            return chart;
        }

        private static FluentSunburstChart SunburstChart()
        {
            var root = new FluentChartHierarchyNode { Label = "Organization" };
            root.Children.Add(Group("Engineering", "Platform", 34, "Apps", 22, "QA", 12));
            root.Children.Add(Group("Marketing", "Brand", 18, "Growth", 14));
            root.Children.Add(Group("Operations", "Support", 12, "Content", 9, "Events", 7));
            return new FluentSunburstChart { Title = "Headcount", Root = root };
        }

        private static FluentSankeyChart SankeyChart()
        {
            var chart = new FluentSankeyChart { Title = "Acquisition flow" };
            foreach (string name in new[] { "Traffic", "Search", "Social", "Sign-up", "Return" })
            {
                chart.Nodes.Add(new FluentChartSankeyNode(name));
            }

            chart.Links.Add(new FluentChartSankeyLink { Source = "Traffic", Target = "Search", Value = 450 });
            chart.Links.Add(new FluentChartSankeyLink { Source = "Traffic", Target = "Social", Value = 450 });
            chart.Links.Add(new FluentChartSankeyLink { Source = "Traffic", Target = "Sign-up", Value = 150 });
            chart.Links.Add(new FluentChartSankeyLink { Source = "Traffic", Target = "Return", Value = 150 });
            chart.Links.Add(new FluentChartSankeyLink { Source = "Search", Target = "Sign-up", Value = 250 });
            chart.Links.Add(new FluentChartSankeyLink { Source = "Search", Target = "Return", Value = 200 });
            chart.Links.Add(new FluentChartSankeyLink { Source = "Social", Target = "Sign-up", Value = 250 });
            chart.Links.Add(new FluentChartSankeyLink { Source = "Social", Target = "Return", Value = 200 });
            return chart;
        }

        private static ChartItem[] Points(string[] names, params double[] values)
        {
            var items = new ChartItem[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                items[i] = new ChartItem { Name = names[i], Value = i < values.Length ? values[i] : double.NaN };
            }

            return items;
        }

        private static FluentChartHierarchyNode Group(string name, params object[] pairs)
        {
            var group = new FluentChartHierarchyNode { Label = name };
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                group.Children.Add(new FluentChartHierarchyNode((string)pairs[i], Convert.ToDouble(pairs[i + 1])));
            }

            return group;
        }

        private sealed class ChartItem
        {
            public string Name { get; set; }
            public double Value { get; set; }
            public double X { get; set; }
            public double Y { get; set; }
            public double Open { get; set; }
            public double High { get; set; }
            public double Low { get; set; }
            public double Close { get; set; }
            public double Volume { get; set; }
            public double Min { get; set; }
            public double Q1 { get; set; }
            public double Median { get; set; }
            public double Q3 { get; set; }
            public double Max { get; set; }
            public double[] Outliers { get; set; }
        }
    }
}

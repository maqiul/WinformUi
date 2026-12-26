using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Controls;

namespace WinformUi.Demo
{
    internal sealed class ChartsPage : DemoPage
    {
        private readonly List<FluentChartBase> _charts = new List<FluentChartBase>();

        public ChartsPage()
            : base("图表", "1.13.0 新增的 13 个图表控件:折线、柱状、散点、K 线、箱线、饼图、雷达、仪表盘、漏斗、热力图、矩形树图、旭日图与桑基图。统一支持悬停提示、图例点击隐藏与无障碍摘要。")
        {
            var switches = AddSection("外框开关", "关掉某个开关,再悬停或点击图表看效果。");
            var switchRow = switches.AddRow();
            switchRow.Controls.Add(Toggle("悬浮外框 ShowHoverVisual", true, v =>
            {
                foreach (FluentChartBase c in _charts)
                {
                    c.ShowHoverVisual = v;
                }
            }));
            switchRow.Controls.Add(Toggle("聚焦外框 ShowFocusVisual", true, v =>
            {
                foreach (FluentChartBase c in _charts)
                {
                    c.ShowFocusVisual = v;
                }
            }));
            switchRow.Controls.Add(Toggle("提示描边 ShowToolTipBorder", true, v =>
            {
                foreach (FluentChartBase c in _charts)
                {
                    c.ShowToolTipBorder = v;
                }
            }));
            switchRow.Controls.Add(Toggle("提示阴影 ShowToolTipShadow", true, v =>
            {
                foreach (FluentChartBase c in _charts)
                {
                    c.ShowToolTipShadow = v;
                }
            }));

            var s1 = AddSection("FluentLineChart", "折线图:多序列、面积填充、平滑曲线,滚轮缩放");
            Put(s1, LineChart());

            var s2 = AddSection("FluentBarChart", "柱状图:分组 / 堆叠 / 百分比堆叠,可横向");
            Put(s2, BarChart());

            var s3 = AddSection("FluentScatterChart", "散点图:可选趋势线与气泡大小");
            Put(s3, ScatterChart());

            var s4 = AddSection("FluentCandlestickChart", "K 线图:空心阳线、成交量副图与十字光标");
            Put(s4, CandlestickChart());

            var s5 = AddSection("FluentBoxplotChart", "箱线图:四分位、均值点与离群点");
            Put(s5, BoxplotChart());

            var s6 = AddSection("FluentPieChart", "饼图 / 环形图:中心文案、外部标签与百分比");
            Put(s6, PieChart(), 640, 340);

            var s7 = AddSection("FluentRadarChart", "雷达图:多指标对比,多边形或圆形网格");
            Put(s7, RadarChart(), 560, 400);

            var s8 = AddSection("FluentGaugeChart", "仪表盘:多指针嵌套、色带与刻度");
            Put(s8, GaugeChart(), 560, 380);

            var s9 = AddSection("FluentFunnelChart", "漏斗图:分层转化与百分比");
            Put(s9, FunnelChart());

            var s10 = AddSection("FluentHeatmapChart", "热力图:行列表头、单元格数值与右侧色条");
            Put(s10, HeatmapChart());

            var s11 = AddSection("FluentTreeMapChart", "矩形树图:层级面积占比,父级标题独占顶栏");
            Put(s11, TreeMapChart());

            var s12 = AddSection("FluentSunburstChart", "旭日图:层级环形,悬停聚焦并显示中心节点");
            Put(s12, SunburstChart(), 560, 380);

            var s13 = AddSection("FluentSankeyChart", "桑基图:流向与流量,节点值随带宽变化");
            Put(s13, SankeyChart());
        }

        private void Put(SectionCard card, Control chart, int width = 812, int height = 300)
        {
            chart.Size = new Size(width, height);
            chart.Margin = new Padding(0, 0, 0, 6);
            _charts.Add((FluentChartBase)chart);
            card.AddRow().Controls.Add(chart);
        }

        private static FluentCheckBox Toggle(string text, bool initial, Action<bool> apply)
        {
            var box = new FluentCheckBox { Text = text, AutoSize = true, Checked = initial, Margin = new Padding(6, 4, 22, 4) };
            box.CheckedChanged += (s, e) => apply(box.Checked);
            return box;
        }

        private static FluentLineChart LineChart()
        {
            var chart = new FluentLineChart { Title = "周活跃团队", XAxisTitle = "月份", YAxisTitle = "团队数", ShowArea = true };
            chart.Series.Add(new FluentChartSeries
            {
                Name = "免费版",
                ItemsSource = Points(new[] { "1月", "2月", "3月", "4月", "5月", "6月" }, 32, 45, 38, 52, 61, 58),
                ValuePath = "Value",
                LabelPath = "Name"
            });
            chart.Series.Add(new FluentChartSeries
            {
                Name = "专业版",
                ItemsSource = Points(new[] { "1月", "2月", "3月", "4月", "5月", "6月" }, 18, 24, 29, 35, 42, 49),
                ValuePath = "Value",
                LabelPath = "Name"
            });
            return chart;
        }

        private static FluentBarChart BarChart()
        {
            var chart = new FluentBarChart { Title = "各区域营收" };
            string[] regions = { "华东", "华南", "华北", "华中", "西部" };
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
            var chart = new FluentScatterChart { Title = "花费与转化", ShowTrendLine = true };
            chart.Series.Add(new FluentChartSeries
            {
                Name = "计划 A",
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
                Name = "计划 B",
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
            var chart = new FluentCandlestickChart { Title = "示例科技 日线", ShowVolume = true };
            chart.IntervalSeries = new FluentChartIntervalSeries
            {
                Name = "示例科技",
                LabelPath = "Name",
                ItemsSource = new[]
                {
                    new ChartItem { Name = "周一", Open = 102, High = 110, Low = 99, Close = 107, Volume = 1200 },
                    new ChartItem { Name = "周二", Open = 107, High = 112, Low = 104, Close = 105, Volume = 980 },
                    new ChartItem { Name = "周三", Open = 105, High = 109, Low = 101, Close = 103, Volume = 870 },
                    new ChartItem { Name = "周四", Open = 103, High = 115, Low = 103, Close = 113, Volume = 1520 },
                    new ChartItem { Name = "周五", Open = 113, High = 118, Low = 110, Close = 116, Volume = 1310 },
                    new ChartItem { Name = "周六", Open = 116, High = 117, Low = 108, Close = 109, Volume = 760 },
                    new ChartItem { Name = "周日", Open = 109, High = 114, Low = 106, Close = 112, Volume = 910 }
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
            var chart = new FluentBoxplotChart { Title = "接口延迟分布 (ms)", MeanMarker = true };
            chart.BoxSeries = new FluentChartBoxSeries
            {
                Name = "延迟",
                LabelPath = "Name",
                ItemsSource = new[]
                {
                    new ChartItem { Name = "列表", Min = 12, Q1 = 18, Median = 24, Q3 = 31, Max = 44, Outliers = new double[] { 52, 58 } },
                    new ChartItem { Name = "详情", Min = 20, Q1 = 27, Median = 34, Q3 = 45, Max = 62, Outliers = new double[] { 71 } },
                    new ChartItem { Name = "搜索", Min = 35, Q1 = 48, Median = 61, Q3 = 79, Max = 96, Outliers = new double[0] },
                    new ChartItem { Name = "导出", Min = 48, Q1 = 66, Median = 84, Q3 = 105, Max = 130, Outliers = new double[] { 142 } }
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
                Title = "设备流量占比",
                InnerRadiusRatio = 0.55,
                CenterText = "访问量",
                CenterValue = "980"
            };
            chart.ItemsSource = Points(new[] { "桌面端", "移动端", "平板", "其他" }, 420, 380, 120, 60);
            chart.ValuePath = "Value";
            chart.LabelPath = "Name";
            return chart;
        }

        private static FluentRadarChart RadarChart()
        {
            var chart = new FluentRadarChart { Title = "产品对比" };
            foreach (string axis in new[] { "性能", "易用", "稳定", "功能", "价格" })
            {
                chart.Indicators.Add(new FluentChartRadarIndicator(axis));
            }

            chart.Series.Add(new FluentChartSeries { Name = "方案 A", ItemsSource = new[] { 86d, 72d, 90d, 78d, 64d } });
            chart.Series.Add(new FluentChartSeries { Name = "方案 B", ItemsSource = new[] { 70d, 88d, 76d, 92d, 80d } });
            return chart;
        }

        private static FluentGaugeChart GaugeChart()
        {
            var chart = new FluentGaugeChart { Title = "服务器负载", ValueTextFormat = "{0}%" };
            chart.Indicators.Add(new FluentGaugeIndicator("CPU", 62));
            chart.Indicators.Add(new FluentGaugeIndicator("内存", 38) { RadiusRatio = 0.72 });
            chart.ColorStops.Add(new FluentGaugeStop(0, Color.FromArgb(0x2E, 0x7D, 0x32)));
            chart.ColorStops.Add(new FluentGaugeStop(0.6, Color.FromArgb(0xE0, 0x9F, 0x1A)));
            chart.ColorStops.Add(new FluentGaugeStop(0.85, Color.FromArgb(0xD1, 0x34, 0x38)));
            return chart;
        }

        private static FluentFunnelChart FunnelChart()
        {
            var chart = new FluentFunnelChart { Title = "下单转化漏斗" };
            chart.ItemsSource = Points(new[] { "访问", "注册", "加购", "下单", "支付" }, 1000, 620, 310, 180, 96);
            chart.ValuePath = "Value";
            chart.LabelPath = "Name";
            return chart;
        }

        private static FluentHeatmapChart HeatmapChart()
        {
            var chart = new FluentHeatmapChart
            {
                Title = "一周活跃度",
                Rows = new[] { "周一", "周二", "周三", "周四", "周五", "周六", "周日" },
                Columns = new[] { "第1周", "第2周", "第3周", "第4周", "第5周", "第6周" },
                ShowCellValues = true
            };
            var cells = new double[7][];
            for (int r = 0; r < 7; r++)
            {
                cells[r] = new double[6];
                for (int c = 0; c < 6; c++)
                {
                    cells[r][c] = r == 5 || r == 6 ? 20 + c * 4 + r : 55 + 30 * Math.Sin(r * 1.1 + c * 0.7) + c * 4;
                }
            }

            chart.Cells = cells;
            return chart;
        }

        private static FluentTreeMapChart TreeMapChart()
        {
            var root = new FluentChartHierarchyNode { Label = "产品线" };
            root.Children.Add(Group("硬件", "服务器", 42, "设备", 28, "配件", 18));
            root.Children.Add(Group("软件", "桌面", 36, "云端", 30, "插件", 12));
            return new FluentTreeMapChart { Title = "产品组合", Root = root };
        }

        private static FluentSunburstChart SunburstChart()
        {
            var root = new FluentChartHierarchyNode { Label = "组织架构" };
            root.Children.Add(Group("研发", "平台", 34, "应用", 22, "测试", 12));
            root.Children.Add(Group("市场", "品牌", 18, "增长", 14));
            root.Children.Add(Group("运营", "支持", 12, "内容", 9, "活动", 7));
            return new FluentSunburstChart { Title = "人员构成", Root = root };
        }

        private static FluentSankeyChart SankeyChart()
        {
            var chart = new FluentSankeyChart { Title = "获客流" };
            foreach (string name in new[] { "自然流量", "搜索", "社交", "注册", "回访" })
            {
                chart.Nodes.Add(new FluentChartSankeyNode(name));
            }

            chart.Links.Add(new FluentChartSankeyLink { Source = "自然流量", Target = "搜索", Value = 450 });
            chart.Links.Add(new FluentChartSankeyLink { Source = "自然流量", Target = "社交", Value = 450 });
            chart.Links.Add(new FluentChartSankeyLink { Source = "自然流量", Target = "注册", Value = 150 });
            chart.Links.Add(new FluentChartSankeyLink { Source = "自然流量", Target = "回访", Value = 150 });
            chart.Links.Add(new FluentChartSankeyLink { Source = "搜索", Target = "注册", Value = 250 });
            chart.Links.Add(new FluentChartSankeyLink { Source = "搜索", Target = "回访", Value = 200 });
            chart.Links.Add(new FluentChartSankeyLink { Source = "社交", Target = "注册", Value = 250 });
            chart.Links.Add(new FluentChartSankeyLink { Source = "社交", Target = "回访", Value = 200 });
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

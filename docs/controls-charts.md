# 图表控件参考

WinformUi 先落图表族，WpfUi.Common 按同一契约跟进。本文档覆盖 WinformUi 1.13.0 引入的十三个自绘图表控件：`FluentLineChart`、`FluentBarChart`、`FluentScatterChart`、`FluentCandlestickChart`、`FluentBoxplotChart`、`FluentPieChart`、`FluentRadarChart`、`FluentGaugeChart`、`FluentHeatmapChart`、`FluentTreeMapChart`、`FluentSunburstChart`、`FluentFunnelChart` 与 `FluentSankeyChart`，以及配套的集合、数据模型与枚举。全部位于命名空间 `WinformUi.Controls`，纯 GDI+ 自绘，零运行时依赖，随 `ApplicationThemeManager` 的主题与强调色自动换肤。属性、事件与默认值均以源码为准；示例片段可直接放入窗体或页面代码中（需自行引入 `System`、`System.Drawing`、`System.Windows.Forms`、`WinformUi.Controls`、`WinformUi.Theming` 等命名空间）。

## 全族通用

十三个控件都派生自抽象基类 `FluentChartBase`（不可直接实例化）。其中需要直角坐标轴、平移与缩放的五个控件——`FluentLineChart`、`FluentBarChart`、`FluentScatterChart`、`FluentCandlestickChart`、`FluentBoxplotChart`——再派生自 `FluentChartZoomBase`；其余八个（Pie / Radar / Gauge / Heatmap / TreeMap / Sunburst / Funnel / Sankey）直接派生自 `FluentChartBase`，不带任何轴、缩放或刻度属性。下文每个控件的属性表只列该控件自身声明的属性，通用属性统一在本节说明。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | "" | 图表标题，绘制在顶部，为空时不占高度；同时作为无障碍名称的兜底来源。 |
| ItemsSource | IEnumerable | null | 顶层单序列的便捷数据源，可放数值数组或对象集合；与 `Series` 同时存在时以 `Series` 为准。 |
| ValuePath | string | "" | `ItemsSource` 每项的数值属性名；为空时直接把项本身转成 double。 |
| LabelPath | string | "" | 每项的类目/显示文本属性名；为空时用序号。 |
| XValuePath | string | "" | 每项的 x 值属性名；折线 `XAxisKind=Value` 或散点图使用。 |
| ShowLegend | bool | 多序列/多扇区时为 true | 是否显示图例；未显式赋值时按当前序列数（Pie 为扇区数）是否大于 1 动态决定。 |
| LegendPosition | FluentChartLegendPosition | Top（Pie / Sunburst 为 Right） | 图例位置：Top / Bottom / Left / Right。 |
| EnableToolTip | bool | true | 悬停时显示跟随光标的浮层提示；浮层不出现在导出图像里。 |
| ShowToolTipBorder | bool | true | 悬停提示浮层的 1px 圆角描边；关闭后浮层只保留底色与阴影。 |
| ShowToolTipShadow | bool | true | 悬停提示浮层的系统投影（CS_DROPSHADOW）；关闭后无阴影。 |
| ShowHoverVisual | bool | true | 悬停数据点时突出当前元素：柱/箱/扇区/单元格/节点/连线/树图块画外框、散点与雷达画圆环、折线画引导线与放大点；关闭后悬停仍显示提示与光标变化，但不画任何突出标记。 |
| ShowFocusVisual | bool | true | 获得键盘焦点且系统显示焦点提示（ShowFocusCues）时，在整个控件外圈绘制焦点框；关闭后点击或 Tab 聚焦都不再显示。 |
| EnableAnimation | bool | true | 首次上屏或数据整体替换时播放入场动画；`SystemInformation.UIAnimationEnabled` 为 false 或处于设计模式时强制直接终态。 |
| AnimationDurationMs | int | 240 | 动画时长（毫秒），夹取到 0..2000；0 表示直接终态。 |
| EmptyText | string | 本地化「暂无数据」/「No data」 | 无可见数据（或绘图区小于 `MinPlotSize`）时居中绘制的空态文字。 |
| AxisTickLabelFormat | string | "{}" | 仅 `FluentChartZoomBase` 派生类：刻度与数值文本的模板，`{}` 替换为格式化后的数字，也可写整段 `string.Format` 模板。 |
| EnableZoom | bool | true | 仅 `FluentChartZoomBase` 派生类：允许滚轮、横向拖拽、双击与快捷键改变缩放窗口。 |
| ZoomStart | double | 0 | 仅 `FluentChartZoomBase` 派生类：可见窗口起点（0..1 的归一化比例），夹取后与 `ZoomEnd` 至少保留 0.02 间隔。 |
| ZoomEnd | double | 1 | 仅 `FluentChartZoomBase` 派生类：可见窗口终点（0..1）。 |
| LeftAxisMin | double | NaN | 仅 `FluentChartZoomBase` 派生类：左轴下限，NaN 表示自动；宿主给定值时 nice 化只向外扩、不向内缩。 |
| LeftAxisMax | double | NaN | 仅 `FluentChartZoomBase` 派生类：左轴上限，NaN 表示自动。 |
| RightAxisMin | double | NaN | 仅 `FluentChartZoomBase` 派生类：右轴（`Series.AxisId=1`）下限，NaN 表示自动。 |
| RightAxisMax | double | NaN | 仅 `FluentChartZoomBase` 派生类：右轴上限，NaN 表示自动。 |
| XAxisTitle | string | "" | 仅 `FluentChartZoomBase` 派生类：横轴标题，为空不占行。 |
| YAxisTitle | string | "" | 仅 `FluentChartZoomBase` 派生类：纵轴标题，为空不占行。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PointClicked | 点击数据点、扇区、单元格、矩形或链路时触发；参数 `FluentChartPointEventArgs` 提供 `SeriesIndex`、`PointIndex`、`SeriesName`、`Label`、`X`、`Y`。 |
| PointHoverChanged | 指针进入或离开另一个数据点时触发；参数类型同 `PointClicked`。 |
| LegendItemClicked | 点击图例项时触发；参数 `FluentChartLegendItemEventArgs` 提供 `Index`、`Text`、切换前的 `Visible` 与可写 `Cancel`，置 `Cancel=true` 可否决本次显隐切换。 |
| SeriesVisibilityChanged | 通过图例把序列、扇区或顶层节点切换显隐之后触发；参数 `FluentChartSeriesVisibilityEventArgs` 提供 `SeriesIndex`、`SeriesName`、`Visible`。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| RefreshData() | 重新读取数据源、重算布局与刻度并重绘；绑定列表内容变化但未发通知时调用它。 |
| ToBitmap(int width, int height) | 离屏按 96 DPI 渲染指定尺寸的位图，与控件当前 `Size` 无关；遵循当前缩放窗口、数据终态与可见性，不画 tooltip 与焦点框。 |
| SavePng(string path, int width, int height) | 调用 `ToBitmap` 并保存 PNG；宽高夹取到 32..16384，路径为空白、目录不存在或格式非法时抛 `ArgumentException`，不静默失败。 |
| GetAccessibleSummary() | 返回一段无障碍摘要文本，例如「2 条序列 / 8 个点，最大 42，最小 5」；同时作为辅助功能对象的 `Value`。 |
| ZoomTo(double start, double end) | 仅 `FluentChartZoomBase` 派生类：以 0..1 归一化比例设置缩放窗口，参数越界被夹取并保证最小窗口 0.02。 |
| ResetZoom() | 仅 `FluentChartZoomBase` 派生类：把缩放窗口复位为 `(0, 1)`。 |

### 三条全族语义

- **刻度只统计可见序列。** 图例隐藏序列、扇区或顶层节点后，数值轴刻度、域与空态判断都按当前可见数据重算；隐藏项留在图例里置灰，不参与刻度、命中与总量。
- **柱类不降采样。** 折线/面积在点数超过绘图宽度像素的一半时用 LTTB 保形抽稀并保留首末点，而柱状图、箱线图与 K 线图不降采样，只按缩放窗口滚动绘制，以免抽稀改写分布形态。
- **导出不含 tooltip。** `ToBitmap` 与 `SavePng` 始终按数据终态离屏绘制，不包含 tooltip 浮层、悬停高亮与焦点框。

### 示例

```csharp
var chart = new FluentLineChart
{
    Dock = DockStyle.Fill,
    Title = "月度销售额",
    XAxisTitle = "月份",
    YAxisTitle = "万元",
    ShowLegend = true,
    EnableAnimation = false
};

chart.Series.Add(new FluentChartSeries
{
    Name = "2025",
    ItemsSource = new[] { 12.0, 18.0, 15.0, 22.0, 20.0, 26.0 },
    LabelPath = "",
    ValuePath = ""
});

chart.PointClicked += (s, e) => Debug.WriteLine($"{e.SeriesName}[{e.PointIndex}] = {e.Y}");
chart.SavePng(Path.Combine(Path.GetTempPath(), "sales.png"), 800, 400);
```

### 备注

- 所有控件带 `[ToolboxItem(true)]` 与 `[Description]`，挂进 Visual Studio 工具箱；`Series`、`Indicators`、`Nodes`、`Links`、`Cells`、`Root`、`ColorStops` 等集合属性配有集合编辑器，智能标记提供「编辑序列…」「套用演示数据」「重置缩放」（仅带缩放的五个控件）与「导出 PNG…」。
- 最小尺寸：普通图表 200×120 DIP（Pie / Gauge 为 160×160），Sankey 为 280×160；绘图区小于 16 DIP 时只画 `EmptyText`。
- 键盘：Tab 进入控件后，左右键在数据点间移动，`Home`/`End` 跳首末，`Enter` 触发 `PointClicked`，`Esc` 关闭 tooltip；带缩放的控件额外支持 `Ctrl+0` 复位缩放、`Ctrl+加号/减号` 缩放，以及滚轮与左键拖拽。
- 入场动画只在首次上屏或数据整体替换时播放；`EnableAnimation=false`、`AnimationDurationMs=0`、系统关闭 UI 动画或设计模式任一成立即直接进入终态。
- 缩放窗口下，折线按窗口重算刻度；类目轴（含 Bar 与 K 线）按整槽位对齐，不出现半根柱。
- 单帧绘制元素超过 20000 时控件会主动裁剪到窗口范围，仍超则关闭标记、单元格数值等装饰项，属于刻意降级以满足流畅度。

## FluentLineChart

折线图，支持面积填充、Catmull-Rom 平滑、堆叠（数值/百分比）、双 Y 轴、类目或数值横轴，以及 LTTB 抽稀与滚轮/拖拽缩放。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Series | FluentChartSeriesCollection | 空（只读） | 折线序列集合；增删改自动重绘，每条序列可用 `StackGroup` 命名堆叠组、用 `AxisId` 指定左右轴。 |
| XAxisKind | FluentChartAxisKind | Category | `Category` 按索引槽位排布；`Value` 用 `XValuePath` 的数值排布；`Time` 与 `Log` 为保留枚举位，赋值立即抛 `ArgumentException`。 |
| ShowArea | bool | false | 是否在线下方填充面积。 |
| AreaOpacity | byte | 46 | 面积填充透明度（0..255），与 Sparkline 的面积透明度一致。 |
| AreaGradient | bool | true | 面积使用自上而下由浓到淡的渐变填充；关闭则纯色填充。 |
| Smooth | bool | false | 用 Catmull-Rom 转三次贝塞尔平滑曲线，张力固定 1/6；曲线不越过数据点的外包盒。 |
| StackMode | FluentChartStackMode | None | None / Value（数值堆叠）/ Percent（百分比堆叠，纵轴固定 0..100）。 |
| StrokeThickness | double | 2 | 折线线宽（DIP），夹取到 0.5..24。 |
| ShowMarker | bool | true | 是否绘制数据点标记；控件内部仅在全部可见序列总点数不超过 120 时实际绘制，防止密集点糊成一片。 |
| MarkerRadius | double | 3 | 数据点标记半径（DIP），夹取到 1..12。 |
| ShowGridLines | bool | true | 是否绘制水平/垂直网格线（点划样式）。 |
| ShowAxisLines | bool | true | 是否绘制坐标轴线。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PointClicked | 点击某条序列的某个数据点时触发；折线采用按列触发，`PointIndex` 指向该 x 槽位，命中同槽位上的其他可见序列也会回报。 |
| PointHoverChanged | 指针在相邻列槽之间移动时触发，参数携带当前列槽最近数据点的序列与坐标。 |
| LegendItemClicked | 点击图例项触发；`Cancel=true` 否决显隐切换。 |
| SeriesVisibilityChanged | 图例切换序列显隐后触发；隐藏后纵轴刻度立即按剩余可见序列重算。 |

### 示例

```csharp
var line = new FluentLineChart
{
    Size = new Size(600, 320),
    Title = "温度走势",
    XAxisKind = FluentChartAxisKind.Category,
    ShowArea = true,
    Smooth = true,
    StackMode = FluentChartStackMode.None
};
line.Series.Add(new FluentChartSeries
{
    Name = "最高",
    ItemsSource = new[] { 14.0, 17.0, 21.0, 19.0 },
    ValuePath = ""
});
line.Series.Add(new FluentChartSeries
{
    Name = "最低",
    ItemsSource = new[] { 5.0, 7.0, 10.0, 8.0 },
    ValuePath = ""
});
```

### 备注

- 缺失值（`NaN`）在面积模式下形成断口，不闭合到 0；单点序列只画标记不画零长线段。
- 堆叠时同 `StackGroup` 的序列叠在一起，空 `StackGroup` 与不同组各自成套；`StackMode=None` 时忽略该属性。
- 双 Y 轴：`Series.AxisId` 取 0（左轴）或 1（右轴），其他值抛 `ArgumentOutOfRangeException`；`RightAxisMin/Max` 只作用于右轴。
- 点数超过绘图宽度像素的一半时启用 LTTB 抽稀（保留首末点，同输入两次结果一致）；缩放窗口内刻度按窗口数据重算。
- 缩放交互：滚轮以光标所在 x 为锚点、单步因子 1.1；按住左键横向拖拽平移；双击绘图区复位缩放。

## FluentBarChart

柱状/条形图，支持分组、堆叠、百分比堆叠、直方图分箱、浮置区间（甘特条）与图形填充（象形柱），纵横两向镜像一致。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Series | FluentChartSeriesCollection | 空（只读） | 序列集合；`SideBySide` 时每根的柱宽为槽宽乘 `BarWidthRatio` 再按可见序列数等分。 |
| Orientation | FluentChartOrientation | Vertical | `Vertical` 纵向柱，类目在下方；`Horizontal` 横向条，类目在左侧，圆角端与总量标签位置镜像。 |
| GroupMode | FluentChartGroupMode | SideBySide | SideBySide / Stack / Percent；Percent 时各组总高归一为 100%。 |
| BarWidthRatio | double | 0.6 | 单根柱（或整组柱）占类目槽位的比例，夹取到 0.1..1。 |
| BarGap | double | 2 | 分组内相邻柱之间的间距（DIP），夹取到 0..64。 |
| CornerRadius | double | 2 | 柱体圆角半径（0..16），只圆远离基线的一侧两角，靠基线一侧保持直角。 |
| StackTotalLabel | bool | false | 堆叠模式下是否在柱顶标注该组总量。 |
| HistogramBins | int | 0 | 为 0 时按普通柱图；非 0 进入直方图模式，忽略 `Series` 并把 `ItemsSource` 中的数值分箱。正整数为固定箱数；负数（惯用 -1）表示自动选箱数，由 `HistogramBinRule` 决定。 |
| HistogramBinRule | FluentChartHistogramRule | Auto | 自动分箱规则：Auto 先按 Freedman-Diaconis，IQR 为 0 或箱数超出 1..512 时退回 Sturges；Fd 只用 FD；Sturges 只用 Sturges。 |
| RangeItemsSource | IEnumerable | null | 浮置区间（甘特条）数据源；设置后每项用 `StartPath` 与 `EndPath` 给出起止值，`ValuePath` 被忽略。 |
| StartPath | string | "" | 浮置区间的起始值属性名。 |
| EndPath | string | "" | 浮置区间的结束值属性名。 |
| SymbolKind | FluentChartSymbolKind | None | 象形柱的裁剪符号（Circle / Square / Triangle / Diamond / Cross / None）；None 为普通矩形柱。 |
| SymbolSizeRatio | double | 1 | 象形符号相对柱槽的尺寸比例。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PointClicked | 点击柱体（可见矩形外扩 2 DIP）时触发；柱间空隙不触发，`PointIndex` 为类目槽位序号。 |
| PointHoverChanged | 指针进入/离开柱体时触发；浮置区间与直方图同样按柱体命中。 |
| LegendItemClicked | 点击图例项触发；`Cancel=true` 否决显隐切换。 |
| SeriesVisibilityChanged | 图例切换序列显隐后触发；隐藏序列后分组柱宽、堆叠总和与刻度同步重算。 |

### 示例

```csharp
var bar = new FluentBarChart
{
    Size = new Size(600, 320),
    GroupMode = FluentChartGroupMode.Stack,
    StackTotalLabel = true
};
bar.Series.Add(new FluentChartSeries
{
    Name = "线上",
    ItemsSource = new[] { 30.0, 42.0, 35.0 },
    ValuePath = ""
});
bar.Series.Add(new FluentChartSeries { Name = "线下", ItemsSource = new[] { 12.0, 9.0, 16.0 }, ValuePath = "" });

var histogram = new FluentBarChart
{
    Size = new Size(600, 260),
    HistogramBins = 8,
    HistogramBinRule = FluentChartHistogramRule.Sturges
};
histogram.ItemsSource = new[] { 1.0, 2.0, 2.0, 2.5, 3.0, 3.1, 4.2, 5.0, 6.5 };
```

### 备注

- 分组模式下若单根可见柱宽小于 2 DIP，控件改为一组内重叠绘制，并在对应图例项文本后追加 ` ×N` 提示重叠条数，避免糊成一片。
- 直方图模式下由 `ItemsSource` 的数值计算分箱边界与频数，箱标签形如 `起点–终点`；`HistogramBins` 指定的箱数与规则算出的箱数都夹取到 1..512。
- 浮置区间按每项的起止值画横跨区间的矩形条（甘特条），起点大于终点也能正确绘制。
- 柱状图不降采样；类目过多时通过 `ZoomStart`/`ZoomEnd` 窗口滚动，按整槽位对齐，不出现半根柱。

## FluentScatterChart

散点图与气泡图，按数值 x/y 定位，支持气泡尺寸映射、趋势线（线性回归或滑动平均）与缩放平移。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Series | FluentChartSeriesCollection | 空（只读） | 散点序列集合；每条序列的 `XValuePath` 或顶层 `XValuePath` 提供数值 x。 |
| SizeValuePath | string | "" | 每项的气泡尺寸属性名；非空即进入气泡图模式，半径按 `sqrt(value)` 线性映射（面积感知）。 |
| MinBubbleRadius | double | 3 | 气泡最小半径（DIP）。 |
| MaxBubbleRadius | double | 24 | 气泡最大半径（DIP）；所有尺寸值相同时所有气泡半径相同。 |
| SymbolKind | FluentChartSymbolKind | Circle | 散点符号形状，序列的 `SymbolKind` 可逐条覆盖。 |
| PointOpacity | byte | 200 | 点的透明度（0..255），密集重叠时可透出下层。 |
| ShowTrendLine | bool | false | 是否叠加趋势线。 |
| TrendLineMode | FluentChartTrendLineMode | Linear | Linear 为最小二乘线性回归，端点值等于首末 x 处的 `a·x+b`；MovingAverage 为居中滑动平均，窗口 = `round(sqrt(n))` 并夹取到 2..30 且不超过有效点数 n。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PointClicked | 点击圆/气泡时触发（命中半径为气泡半径加 3 DIP）；重叠时取后画的最上层点。 |
| PointHoverChanged | 指针进入/离开散点或气泡时触发。 |
| LegendItemClicked | 点击图例项触发；`Cancel=true` 否决显隐切换。 |
| SeriesVisibilityChanged | 图例切换序列显隐后触发；刻度与趋势线随可见序列重算。 |

### 示例

```csharp
var scatter = new FluentScatterChart
{
    Size = new Size(600, 320),
    XAxisTitle = "单价",
    YAxisTitle = "销量",
    SizeValuePath = "Weight",
    ShowTrendLine = true,
    TrendLineMode = FluentChartTrendLineMode.Linear
};
scatter.Series.Add(new FluentChartSeries
{
    Name = "商品",
    ItemsSource = new[]
    {
        new { Price = 10.0, Sales = 80.0, Weight = 5.0, Name = "A" },
        new { Price = 20.0, Sales = 65.0, Weight = 12.0, Name = "B" },
        new { Price = 35.0, Sales = 40.0, Weight = 20.0, Name = "C" }
    },
    XValuePath = "Price",
    ValuePath = "Sales",
    LabelPath = "Name"
});
```

### 备注

- `XValuePath` 为空时退化为索引定位（等价于类目 x）；此时横轴按槽位显示。
- 滑动平均只统计有限值并按 x 排序后取居中窗口；有效点数为 1 时窗口为 1，不画趋势线。
- 散点不降采样，超过 `FluentChartLimits.MaxPointCount`（65536）的点会被截断，大数据集请配合 `ZoomTo` 使用。
- 缩放交互与其他直角坐标图一致：滚轮以光标为锚点、左键横向拖拽平移、双击复位、`Ctrl+0` 复位。

## FluentCandlestickChart

K 线图，支持空心阳线/实心阴线、涨跌色按文化切换、成交量副图、十字线与日线按周/月聚合。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IntervalSeries | FluentChartIntervalSeries | null | OHLC 数据序列；通过 `OpenPath`、`HighPath`、`LowPath`、`ClosePath` 与可选 `VolumePath` 读取每项字段。 |
| RisingColor | Color | Empty | 上涨颜色；Empty 时按 UI 文化取：zh 红涨绿跌，其他文化绿涨红跌。 |
| FallingColor | Color | Empty | 下跌颜色；Empty 时按 UI 文化取：zh 绿跌，其他文化红跌。 |
| HollowRising | bool | true | 阳线是否空心绘制；阴线始终实心。 |
| WickThickness | double | 1 | 上下影线线宽（DIP），夹取到 0.5..4。 |
| BodyWidthRatio | double | 0.7 | 实体宽度占槽位的比例，夹取到 0.2..1。 |
| ShowVolume | bool | false | 是否显示成交量副图；副图与主图共享 x 槽位与缩放窗口。 |
| VolumeHeightRatio | double | 0.22 | 成交量副图占绘图区高度的比例。 |
| VolumeGap | double | 6 | 主图与成交量副图之间的间距（DIP）。 |
| ShowCrosshair | bool | true | 是否显示跟随指针的十字线。 |
| CrosshairLabel | bool | true | 十字线交点在两轴端显示数值气泡。 |
| PeriodAggregation | FluentChartPeriodAggregation | None | 把日线聚合为周线（Week）或月线（Month）：开盘取首日、收盘取末日、最高取最大、最低取最小；标签不是日期时按每 7 条或 30 条分组。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PointClicked | 点击 K 线所在列槽时触发；折线式按列触发，命中同槽的全部 OHLCV 信息。 |
| PointHoverChanged | 指针移到另一列槽时触发；十字线与轴端气泡同步更新。 |
| LegendItemClicked | 点击图例项触发；`Cancel=true` 否决显隐切换。 |
| SeriesVisibilityChanged | 图例切换显隐后触发。 |

### 示例

```csharp
var candle = new FluentCandlestickChart
{
    Size = new Size(640, 360),
    ShowVolume = true,
    PeriodAggregation = FluentChartPeriodAggregation.Week
};
candle.IntervalSeries = new FluentChartIntervalSeries
{
    Name = "日线",
    ItemsSource = new[]
    {
        new { Day = "2026-01-05", O = 10.0, H = 12.0, L = 9.5, C = 11.5, V = 1200.0 },
        new { Day = "2026-01-06", O = 11.5, H = 12.8, L = 11.0, C = 11.2, V = 900.0 }
    },
    LabelPath = "Day",
    OpenPath = "O",
    HighPath = "H",
    LowPath = "L",
    ClosePath = "C",
    VolumePath = "V"
};
```

### 备注

- 涨跌色由 UI 文化决定，与系统区域无关：中文环境为红涨绿跌，其他环境为绿涨红跌；显式设置 `RisingColor` / `FallingColor` 后完全以设置为准。
- 成交量副图与主图共享类目槽位，同一条数据在两张图中落在同一 x 像素；缩放时副图同步。
- 聚合后的 OHLC 满足 `High ≥ max(Open, Close)`、`Low ≤ min(Open, Close)`；蜡烛实体与影线映射后的像素关系保持同样约束。
- K 线不降采样，只随缩放窗口滚动；`ShowCrosshair` 开启时指针附近显示十字线与轴端数值气泡，按 `Esc` 关闭提示。

## FluentBoxplotChart

箱线图，可给原始样本由控件计算五数概括，也可直接给现成的五数与离群点，支持 Tukey 围栏与均值标记。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| BoxSeries | FluentChartBoxSeries | null | 现成的箱线数据序列，通过 `MinPath`、`Q1Path`、`MedianPath`、`Q3Path`、`MaxPath` 与可选 `OutlierPath` 读取；为空时用控件级 `ItemsSource` + `ValuePath` 的原始样本计算五数。 |
| WhiskerRatio | double | 1.5 | Tukey 围栏倍数（夹取到 0..3）；须线端点不超过 `Q1 − 1.5·IQR` 与 `Q3 + 1.5·IQR`。 |
| QuartileMethod | FluentChartQuartileMethod | Inclusive | Inclusive 为线性插值（type 7）：`[1,2,3,4,5]` 的 Q1/Q2/Q3 = 2/3/4，`[1,2,3,4]` = 1.75/2.5/3.25；Exclusive 为排除中位数的对半法。 |
| CapWidthRatio | double | 0.5 | 上下须端横线宽度相对箱体宽的比例。 |
| ShowOutliers | bool | true | 是否绘制围栏之外的离群点。 |
| OutlierRadius | double | 2.5 | 离群点标记半径（DIP）。 |
| MeanMarker | bool | false | 是否在箱体内绘制均值菱形标记。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PointClicked | 点击箱体矩形（外扩 2 DIP）时触发；箱间空隙不触发。 |
| PointHoverChanged | 指针进入/离开箱体时触发。 |
| LegendItemClicked | 点击图例项触发；`Cancel=true` 否决显隐切换。 |
| SeriesVisibilityChanged | 图例切换显隐后触发。 |

### 示例

```csharp
var box = new FluentBoxplotChart
{
    Size = new Size(600, 320),
    QuartileMethod = FluentChartQuartileMethod.Inclusive,
    MeanMarker = true
};
box.ItemsSource = new[] { 12.0, 18.0, 21.0, 27.0, 30.0, 45.0 };
box.ValuePath = "";
```

### 备注

- 未提供五数字段（`MinPath` 至 `MaxPath`）时，整个 `ItemsSource` 视为一组样本，只算出一个箱体，标签取序列名（顶层数据时为「全部」/「All」）；需要多箱时在 `BoxSeries.ItemsSource` 中逐项给出五数并配 `LabelPath`，或只给 `ItemsSource` + `ValuePath` 得单箱。样本中的非有限值被跳过。
- Inclusive 口径与常见统计软件默认的 type-7 分位一致，期望值已在冒烟中写死；切换口径会改变 Q1/Q3 与须线范围。
- 离群点只出现在 `Q1 − 1.5·IQR` 以下或 `Q3 + 1.5·IQR` 以上；`WhiskerRatio=0` 时须线贴到箱体边缘，所有非箱内点都成为离群点。
- 箱线图不降采样，缩放只改变窗口，不改变分位数。

## FluentPieChart

饼图与环形图，支持等角、按值定角（玫瑰图）与等角不等径三种扇区尺寸模式，带扇区间隙、悬停/选中外移与中心读数。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| InnerRadiusRatio | double | 0 | 内径占外径的比例（夹取到 0..0.95）；0 为实心饼，0.6 为环形。 |
| StartAngle | double | -90 | 起始角度（度），-90 为 12 点钟方向，顺时针展开。 |
| SectorGapDegrees | double | 0 | 扇区之间的角度间隙（夹取到 0..10）；零值扇区不占间隙。 |
| SectorSizing | FluentChartSectorSizing | EqualAngle | EqualAngle 等角；ValueAngle 角度按值占比（玫瑰图）；ValueRadius 等角但半径按值变化。 |
| ExplodeRatio | double | 0 | 悬停或选中扇区沿中轴外移的比例（夹取到 0..0.2）。 |
| LabelStyle | FluentChartLabelStyle | Outside | 扇区标签位置：Outside / Inside / None；空间不足时依次退化为 Inside、不画。 |
| ShowPercentLabel | bool | true | 标签中显示百分比。 |
| ShowValueLabel | bool | false | 标签中显示原始数值。 |
| CenterText | string | "" | 环形中心说明文字；仅 `InnerRadiusRatio > 0` 时绘制。 |
| CenterValue | string | "" | 环形中心数值文字；仅 `InnerRadiusRatio > 0` 时绘制。 |
| TotalValue | double | 0（只读） | 当前可见扇区之和。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PointClicked | 点击扇区（同时命中角度与半径环）时触发；`PointIndex` 为扇区索引。 |
| PointHoverChanged | 指针进入/离开扇区时触发；悬停扇区外移并高亮。 |
| LegendItemClicked | 点击图例项触发；`Cancel=true` 否决显隐切换。 |
| SeriesVisibilityChanged | 图例切换扇区显隐后触发；`TotalValue` 与百分比按剩余可见扇区重算。 |

### 示例

```csharp
var pie = new FluentPieChart
{
    Size = new Size(360, 300),
    InnerRadiusRatio = 0.6,
    CenterText = "合计",
    CenterValue = "100",
    ShowPercentLabel = true
};
pie.ItemsSource = new[] { 35.0, 25.0, 20.0, 20.0 };
pie.LabelPath = "";
```

### 备注

- 全部数据为 0 或全部被隐藏时进入空态显示 `EmptyText`，不画整圆。
- 各可见扇区角度之和恒为 360°（扣除间隙前），`ValueAngle` 模式下的角度占比等于值占比。
- 饼图没有缩放、坐标轴与刻度属性；`LegendPosition` 默认在右侧。
- 环形中心文字只在内径比例大于 0 时绘制；`CenterValue` 为空时不占位。

## FluentRadarChart

雷达图，支持多边形或圆形网格、多序列填充与标记、以及共享量程或逐指标量程。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Indicators | FluentChartRadarIndicatorCollection | 空（只读） | 指标集合，每项含 `Name`、`Minimum`、`Maximum`；最小/最大为 NaN 时按可见序列在该列的取值自动定域。 |
| Series | FluentChartSeriesCollection | 空（只读） | 序列集合；每条序列按指标顺序读取一个值。 |
| SharedScale | bool | true | 所有指标共用一套 lo/hi（直接横向比较形状）；关闭后每个指标独立定域。 |
| Shape | FluentChartRadarShape | Polygon | 网格外形：Polygon 多边形 / Circle 圆形。 |
| GridLevels | int | 5 | 网格层数，夹取到 2..12。 |
| ShowAreaFill | bool | true | 是否填充序列多边形。 |
| AreaOpacity | byte | 60 | 填充透明度（0..255）。 |
| ShowMarker | bool | true | 是否绘制顶点标记。 |
| MarkerRadius | double | 3 | 顶点标记半径（DIP）。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PointClicked | 点击指标轴附近的顶点（±6 DIP）时触发；`PointIndex` 为指标索引。 |
| PointHoverChanged | 指针进入/离开顶点时触发。 |
| LegendItemClicked | 点击图例项触发；`Cancel=true` 否决显隐切换。 |
| SeriesVisibilityChanged | 图例切换序列显隐后触发；共享量程按剩余可见序列重新取并集。 |

### 示例

```csharp
var radar = new FluentRadarChart
{
    Size = new Size(360, 320),
    Shape = FluentChartRadarShape.Polygon,
    SharedScale = true
};
radar.Indicators.Add(new FluentChartRadarIndicator { Name = "性能", Minimum = 0, Maximum = 100 });
radar.Indicators.Add(new FluentChartRadarIndicator { Name = "续航" });
radar.Indicators.Add(new FluentChartRadarIndicator { Name = "便携" });
radar.Indicators.Add(new FluentChartRadarIndicator { Name = "价格" });
radar.Series.Add(new FluentChartSeries { Name = "A", ItemsSource = new[] { 90.0, 70.0, 60.0, 50.0 }, ValuePath = "" });
```

### 备注

- 第 i 个指标轴的角度为 `-90° + i·360°/n`（12 点钟起顺时针）；n = 4 时为 -90°、0°、90°、180°。
- 开启 `SharedScale` 时所有指标共用所有可见序列的并集区间；隐藏一个序列后若区间未变，剩余形状保持不变——这是刻度只统计可见序列的直接结果。关闭 `SharedScale` 后隐藏序列会改变该指标量程，形状随之变化。
- 顶点点击命中沿指标轴方向取最近邻 ±6 DIP；雷达图没有缩放属性。

## FluentGaugeChart

仪表盘，支持多指针、多量程环、分段着色环带、刻度与分割线、中心读数和进度环指针。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Indicators | FluentGaugeIndicatorCollection | 空（只读） | 指示器集合，每项含 `Name`、`Value`、`Minimum`、`Maximum`、`Color` 与 `RadiusRatio`；`RadiusRatio` 夹取到 0.2..1，表示指针/环半径占表盘半径的比例。 |
| StartAngle | double | -210 | 起始角度（度）；与 `EndAngle` 至少相隔 1°，赋值越界时按约束夹取。 |
| EndAngle | double | 30 | 结束角度（度）；与 `StartAngle` 至少相隔 1°。 |
| PointerType | FluentChartPointerType | Needle | 指针形态：Needle 指针 / Arc 进度环 / None 不画指针。 |
| SplitCount | int | 10 | 刻度分割段数，夹取到 2..60，标签按 nice 刻度生成。 |
| ShowTicks | bool | true | 是否绘制刻度线。 |
| ShowSplitLines | bool | true | 是否绘制分割线。 |
| ShowAxisLabel | bool | true | 是否绘制刻度标签。 |
| AxisBandRatio | double | 0.16 | 刻度环带厚度占表盘半径的比例。 |
| AxisBandInnerRatio | double | 0.75 | 刻度环带内径占表盘半径的比例。 |
| ShowValueText | bool | true | 是否在表盘中心绘制读数。 |
| ValueTextFormat | string | "{}" | 中心读数的格式模板，`{}` 替换为当前指示器数值。 |
| ColorStops | FluentGaugeStopCollection | 空（只读） | 分段着色停靠点集合，每项为 `(Offset, Color)`；`Offset` 在 0..1 之间并自动按升序排列。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PointClicked | 点击表盘（指针或环）整表命中时触发，`PointIndex` 为命中的指示器索引。 |
| PointHoverChanged | 指针进入/离开指示器区域时触发。 |
| LegendItemClicked | 点击图例项触发（仪表盘默认不显示图例）。 |
| SeriesVisibilityChanged | 通过图例切换指示器显隐后触发。 |

### 示例

```csharp
var gauge = new FluentGaugeChart
{
    Size = new Size(300, 260),
    StartAngle = -210,
    EndAngle = 30,
    PointerType = FluentChartPointerType.Needle,
    ValueTextFormat = "{}%"
};
gauge.ColorStops.Add(new FluentGaugeStop { Offset = 0.0, Color = Color.SeaGreen });
gauge.ColorStops.Add(new FluentGaugeStop { Offset = 0.6, Color = Color.Goldenrod });
gauge.ColorStops.Add(new FluentGaugeStop { Offset = 0.85, Color = Color.IndianRed });
gauge.Indicators.Add(new FluentGaugeIndicator { Name = "负载", Value = 72, Minimum = 0, Maximum = 100 });
```

### 备注

- `Indicators` 为空时只绘制表盘骨架（环带、刻度与分割线），不会出现空白控件。
- `Value` 先按 `Minimum..Maximum` 归一，再映射到 `StartAngle..EndAngle` 的角度区间；值超出量程时夹取到端点。
- `ColorStops` 的 `Offset` 非递增时会被自动排序，分段颜色在相邻停靠点之间按 sRGB 线性过渡并在边界处切换。
- `RadiusRatio` 用于同一表盘叠放多个不同半径的指针或进度环（例如外圈上限与内圈当前值），输入越界时夹取到 0.2..1；`NaN` 会被纠正为默认值 1。

## FluentHeatmapChart

热力图，行 × 列矩阵配连续色阶，支持稀疏单元格集合或二维锯齿数组、NaN 空值着色、单元格数值与右侧色阶条。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Rows | string[] | 空 | 行类目标签。 |
| Columns | string[] | 空 | 列类目标签。 |
| Cells | IEnumerable | null | 数据源：`FluentChartHeatCell` 稀疏集合（每项含 `Row`、`Column`、`Value`）或二维锯齿数组 `double[][]`（外层为行）。 |
| VisualMin | double | NaN | 色阶下限；NaN 时取所有有限单元格的最小值。 |
| VisualMax | double | NaN | 色阶上限；NaN 时取所有有限单元格的最大值。 |
| ColorRamp | FluentChartColorRamp | Sequential | 内置色带：Sequential / SequentialLight / Diverging / Custom。 |
| CustomRamp | Color[] | 空 | `ColorRamp=Custom` 时的自定义色带，长度至少 2，按等距停靠点线性插值。 |
| NaNColor | Color | Empty | 缺失值单元格的颜色；Empty 时取 `SubtleFillTertiary`。 |
| ShowCellValues | bool | false | 是否在单元格内绘制数值。 |
| CellValueFormat | string | "{}" | 单元格数值的格式模板。 |
| CellGap | double | 1 | 单元格间隙（DIP），夹取到 0..8。 |
| ShowVisualBar | bool | true | 是否在右侧绘制连续色阶条（含 5 个刻度标签）。 |
| TruncatedCount | int | 0（只读） | 超出 `MaxHeatCells`（200000）而被截断的单元格数。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PointClicked | 点击单元格矩形时触发；`PointIndex` 为单元格在矩阵中的序号。 |
| PointHoverChanged | 指针进入/离开单元格时触发。 |
| LegendItemClicked | 点击图例项触发（热力图默认不显示图例）。 |
| SeriesVisibilityChanged | 通过图例切换显隐后触发。 |

### 示例

```csharp
var heat = new FluentHeatmapChart
{
    Size = new Size(560, 320),
    Rows = new[] { "周一", "周二", "周三" },
    Columns = new[] { "上午", "下午", "晚上" },
    ColorRamp = FluentChartColorRamp.Sequential,
    ShowCellValues = true
};
heat.Cells = new[]
{
    new[] { 1.0, 3.0, 5.0 },
    new[] { 2.0, double.NaN, 4.0 },
    new[] { 0.5, 2.5, 6.0 }
};
```

### 备注

- `NaN` 单元格使用 `NaNColor` 绘制，且不参与 `VisualMin`/`VisualMax` 的统计；`VisualMin=VisualMax` 时色带不除零。
- `ShowCellValues=true` 时文字颜色按单元格底色亮度自动在 `TextFillPrimary` 与 `TextFillInverse` 之间翻转。
- 色带在 sRGB 分量上做线性插值，不转换到感知均匀色彩空间；自定义色带的停靠点在 0..1 上等距分布。
- 数据量超过 200000 格时截断并把被丢弃的数量写进 `TruncatedCount`。

## FluentTreeMapChart

矩形树图，用 Squarify 算法把层级节点的值铺成矩形，支持色阶着色、父层压暗、层级深度、标签模式与面包屑路径条。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Root | FluentChartHierarchyNode | null | 层级树根节点；子节点通过 `Children` 集合挂载，支持任意层级。 |
| NodeGap | double | 2 | 相邻矩形之间的间隙（DIP），夹取到 0..16。 |
| CornerRadius | double | 3 | 矩形圆角半径（0..16）。 |
| Depth | int | 2 | 只铺开前 N 层（夹取到 1..4），更深层并入父块颜色。 |
| ColorRamp | FluentChartColorRamp | SequentialLight | 叶子按值从色带取色。 |
| CustomRamp | Color[] | 空 | `ColorRamp=Custom` 时的自定义色带，长度至少 2，按等距停靠点线性插值。 |
| LeafTint | bool | true | 叶子着色、父层用同色相压暗；关闭后父子同色。 |
| LabelMode | FluentChartLabelMode | Auto | 标签模式：Auto / Inside / Outside / None；Auto 在矩形小于 48×24 DIP 时不画标签。 |
| BreadcrumbHeight | double | 0 | 大于 0 时在顶部显示当前路径面包屑（只读展示，不做下钻），数值为高度（DIP）。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PointClicked | 点击叶子矩形时触发；命中最深可见层，`PointIndex` 为节点在层级中的序号。 |
| PointHoverChanged | 指针进入/离开矩形块时触发。 |
| LegendItemClicked | 点击图例项触发（矩形树图默认不显示图例）。 |
| SeriesVisibilityChanged | 通过图例切换显隐后触发。 |

### 示例

```csharp
var tree = new FluentTreeMapChart
{
    Size = new Size(520, 320),
    Depth = 2,
    LabelMode = FluentChartLabelMode.Auto
};
tree.Root = new FluentChartHierarchyNode { Label = "全部" };
tree.Root.Children.Add(new FluentChartHierarchyNode { Label = "华东", Value = 6 });
tree.Root.Children.Add(new FluentChartHierarchyNode { Label = "华南", Value = 4 });
tree.Root.Children.Add(new FluentChartHierarchyNode { Label = "华北", Value = 3 });
```

### 备注

- 布局算法为 Squarify（worst-aspect-ratio 贪心、短边优先）；输入先按值降序、值相同按 `Label` 序、再按原索引排序，因此改变集合的插入顺序不影响结果。
- 实测上界：对 `[6,6,4,4,3,3,2,2,1]` 在 100×100 区域内，当前实现的最差宽高比为 **2.406**（门禁断言 2.406±0.02 且不超过 2.5）；子层矩形面积总和等于父层面积，各级节点面积和与总值成比例。
- 每个矩形面积与被聚合值成正比；子层面积之和不超过父层。
- 标签放不下时不省略截断到不可读，而是按 `Auto` 规则直接不画；`BreadcrumbHeight > 0` 时顶部路径条占用绘图区高度。

## FluentSunburstChart

旭日图，用同心环展示层级占比，父子角度严格守恒，支持径向/切向标签、悬停聚焦与中心文字。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Root | FluentChartHierarchyNode | null | 层级树根节点，与 `FluentTreeMapChart` 共用同一模型。 |
| InnerRadiusRatio | double | 0.15 | 内径占外径的比例，夹取到 0..0.9。 |
| RingWidthRatio | double | NaN（自动） | 单环宽度占半径的比例；NaN 时按最大深度均分剩余半径；显式赋值时夹取到 0.02..0.5。 |
| StartAngle | double | -90 | 起始角度（度），-90 为 12 点钟方向，顺时针展开。 |
| ValueAngleRule | FluentChartValueAngleRule | ByValue | ByValue 每层角度按子节点值占比；EqualSlices 每层子节点等分角度。 |
| ShowLabel | bool | true | 是否显示节点标签；弧度小于 12° 或环宽小于 14 DIP 时不画。 |
| LabelMode | FluentChartSunburstLabelMode | Auto | Auto / Radial / Tangential / None。 |
| FocusOnHover | bool | true | 悬停时非祖先/非子孙链压暗到 35% 透明度。 |
| CenterText | string | "" | 中心文字；为空时显示悬停节点名。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PointClicked | 点击环层节点（同时命中角度与半径环）时触发；`PointIndex` 为节点序号。 |
| PointHoverChanged | 指针进入/离开环层节点时触发；聚焦高亮与中心文字同步更新。 |
| LegendItemClicked | 点击图例项触发（图例列出顶层节点）。 |
| SeriesVisibilityChanged | 通过图例隐藏或显示顶层节点后触发；角度与父节点占比重算。 |

### 示例

```csharp
var sun = new FluentSunburstChart
{
    Size = new Size(360, 320),
    InnerRadiusRatio = 0.2,
    ValueAngleRule = FluentChartValueAngleRule.ByValue
};
sun.Root = new FluentChartHierarchyNode { Label = "全部" };
var a = new FluentChartHierarchyNode { Label = "A", Value = 60 };
a.Children.Add(new FluentChartHierarchyNode { Label = "A1", Value = 40 });
a.Children.Add(new FluentChartHierarchyNode { Label = "A2", Value = 20 });
sun.Root.Children.Add(a);
sun.Root.Children.Add(new FluentChartHierarchyNode { Label = "B", Value = 40 });
```

### 备注

- 每层角度之和恒为 360°；父节点角度等于其子节点角度之和（跨任意层级守恒）。
- 深度超过 `RingWidthRatio`/自动均分能容纳的层数时环宽自动平分剩余半径；`InnerRadiusRatio` 为 0 时中心不绘制文字；`CenterText` 为空时中心仅在悬停节点上显示节点名与数值。
- 悬停节点时只保留祖先与子孙链路，其余压暗；饼图同款的图例默认位置在右侧。
- `Auto` 标签模式按弧度与环宽双阈值（12°、14 DIP）判定是否绘制。

## FluentFunnelChart

漏斗图，展示分层转化，支持降序/升序/原始顺序排列、梯形或矩形块、左侧层名引线与相对上一层的转化率。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SortOrder | FluentChartFunnelSort | Descending | Descending 按值降序 / Ascending 升序 / None 保持数据顺序（转化漏斗常用）。 |
| Shape | FluentChartFunnelShape | Trapezoid | Trapezoid 梯形 / Rectangle 矩形。 |
| MinSize | double | 10 | 最小层占绘图区宽/高的百分比（1..100）；`MinSize > MaxSize` 时自动互换。 |
| MaxSize | double | 100 | 最大层占绘图区宽/高的百分比（1..100）。 |
| LayerGap | double | 2 | 相邻层之间的间隙（DIP），夹取到 0..32。 |
| ShowLabel | bool | true | 是否在左侧用引线绘制层名。 |
| ShowPercent | bool | true | 是否在右侧绘制百分比；百分比为相对**上一层**的转化率，首层为 100%。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PointClicked | 点击梯形/矩形块（带内包围盒加斜边判定）时触发；`PointIndex` 为排序后的层索引。 |
| PointHoverChanged | 指针进入/离开层块时触发。 |
| LegendItemClicked | 点击图例项触发（漏斗图默认不显示图例）。 |
| SeriesVisibilityChanged | 通过图例切换显隐后触发。 |

### 示例

```csharp
var funnel = new FluentFunnelChart
{
    Size = new Size(480, 320),
    SortOrder = FluentChartFunnelSort.None,
    Shape = FluentChartFunnelShape.Trapezoid,
    ShowPercent = true
};
funnel.ItemsSource = new[] { 100.0, 50.0, 25.0 };
funnel.LabelPath = "";
```

### 备注

- `ShowPercent` 的百分比相对上一层计算：对 `[100, 50, 25]` 依次显示 100%、50%、50%（首层恒为 100%）；这与相对最大值的百分比口径不同，已固定为本族契约。
- `Descending` 排序后逐层宽度单调不增；`None` 保留数据顺序，即使后一层数值更大也按原样绘制。
- 层块宽度在 `MinSize` 与 `MaxSize` 之间按值占最大值的比例线性映射。

## FluentSankeyChart

桑基图，展示多级节点间的流量守恒，支持左右或上下流向、节点排序、链路透明度与悬停回溯。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Nodes | FluentChartSankeyNodeCollection | 空（只读） | 节点集合，每项含 `Name`、`Label`、`Color`。 |
| Links | FluentChartSankeyLinkCollection | 空（只读） | 链路集合，每项含 `Source`、`Target`、`Value`；`Source`/`Target` 可填节点名或节点索引。 |
| NodeWidth | double | 12 | 节点矩形宽度（DIP），夹取到 4..48。 |
| NodeGap | double | 8 | 同层节点之间的垂直间隙（DIP），夹取到 0..48。 |
| LinkOpacity | byte | 110 | 链路带透明度（0..255），交叉处叠加不过曝。 |
| Orient | FluentChartSankeyOrient | LeftToRight | LeftToRight 从左到右 / TopToBottom 从上到下。 |
| NodeSort | FluentChartSankeySort | Auto | 同层节点排序：Auto 按值降序（减少交叉）/ Value 按值 / None 保持输入顺序。 |
| ShowValues | bool | true | 是否在节点旁标注进出量。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PointClicked | 点击节点矩形或链路带时触发；命中链路时 `PointIndex` 为链路索引。 |
| PointHoverChanged | 指针进入/离开节点或链路时触发；高亮关联链路并显示进球/出球量。 |
| LegendItemClicked | 点击图例项触发（桑基图默认不显示图例）。 |
| SeriesVisibilityChanged | 通过图例切换显隐后触发。 |

### 示例

```csharp
var sankey = new FluentSankeyChart
{
    Size = new Size(560, 320),
    Orient = FluentChartSankeyOrient.LeftToRight,
    ShowValues = true
};
sankey.Nodes.Add(new FluentChartSankeyNode { Name = "访问" });
sankey.Nodes.Add(new FluentChartSankeyNode { Name = "注册" });
sankey.Nodes.Add(new FluentChartSankeyNode { Name = "付费" });
sankey.Links.Add(new FluentChartSankeyLink { Source = "访问", Target = "注册", Value = 600 });
sankey.Links.Add(new FluentChartSankeyLink { Source = "注册", Target = "付费", Value = 120 });
```

### 备注

- 分层采用最长路径法：节点层号等于从源点出发的最长入路径长度；链路带有环时抛 `InvalidOperationException`，不静默画出错误布局。
- 节点数超过 `FluentChartLimits.MaxSankeyNodes`（512）或链路数超过 `MaxSankeyLinks`（4096）时抛 `InvalidOperationException`。
- 链路带宽 = `Value / 该层流量总和 × 可用高度`；节点高度与进出流量守恒，两端宽度分别匹配源节点流出量与目标节点流入量。
- 链路带为三次贝塞尔曲线带；悬停节点时关联链路高亮，tooltip 显示进出量与「目标 = 值（相对源 %）」。

## 数据模型与枚举

### 序列模型

| 类型 | 成员 | 说明 |
| --- | --- | --- |
| FluentChartSeries | Name / ValuePath / LabelPath / XValuePath / ItemsSource | 通用序列：名称、字段路径与数据源。 |
| FluentChartSeries | Color / DashStyle / Visible / StackGroup / AxisId / SymbolKind / Tag | 颜色（Empty 取调色板槽位）、线型、可见性、堆叠组、轴号（0 左 1 右）、符号覆盖与自定义标签。 |
| FluentChartIntervalSeries | OpenPath / HighPath / LowPath / ClosePath / VolumePath | 继承 `FluentChartSeries`，K 线四价与成交量字段路径。 |
| FluentChartBoxSeries | MinPath / Q1Path / MedianPath / Q3Path / MaxPath / OutlierPath | 继承 `FluentChartSeries`，箱线五数与离群点字段路径。 |

### 数据项与层级模型

| 类型 | 成员 | 说明 |
| --- | --- | --- |
| FluentChartHeatCell | Row / Column / Value | 热力图稀疏单元格。 |
| FluentChartHierarchyNode | Label / Value / Color / Children / Parent / Depth | 层级树节点（TreeMap / Sunburst 共用）；`Children` 为 `FluentChartHierarchyNodeCollection`。 |
| FluentChartSankeyNode | Name / Label / Color | 桑基节点。 |
| FluentChartSankeyLink | Source / Target / Value | 桑基链路；`Source`/`Target` 为节点名或节点索引，`Value` 为流量。 |
| FluentChartRadarIndicator | Name / Minimum / Maximum | 雷达指标；最小/最大为 NaN 时自动定域。 |
| FluentGaugeIndicator | Name / Value / Minimum / Maximum / Color / RadiusRatio | 仪表指示器；`RadiusRatio` 夹取到 0.2..1。 |
| FluentGaugeStop | Offset / Color | 仪表分段着色停靠点；`Offset` 0..1 且自动升序。 |

### 枚举

| 枚举 | 取值 | 说明 |
| --- | --- | --- |
| FluentChartAxisKind | Category / Value / Time / Log | 横轴类型；Time 与 Log 为保留位，设置即抛 `ArgumentException`。 |
| FluentChartAxisPosition | Near / Far | 轴位置（近端/远端）。 |
| FluentChartLegendPosition | Top / Bottom / Left / Right | 图例位置。 |
| FluentChartStackMode | None / Value / Percent | 折线堆叠模式。 |
| FluentChartGroupMode | SideBySide / Stack / Percent | 柱图分组模式。 |
| FluentChartOrientation | Vertical / Horizontal | 柱图方向。 |
| FluentChartSymbolKind | Circle / Square / Triangle / Diamond / Cross / None | 点标记与象形柱符号。 |
| FluentChartHistogramRule | Auto / Fd / Sturges | 直方图自动箱数规则。 |
| FluentChartTrendLineMode | Linear / MovingAverage | 散点趋势线类型。 |
| FluentChartPeriodAggregation | None / Week / Month | K 线周期聚合。 |
| FluentChartQuartileMethod | Inclusive / Exclusive | 箱线分位口径。 |
| FluentChartColorRamp | Sequential / SequentialLight / Diverging / Custom | 连续色带类型。 |
| FluentChartSectorSizing | EqualAngle / ValueAngle / ValueRadius | 饼图扇区尺寸模式。 |
| FluentChartLabelStyle | Outside / Inside / None | 饼图标签位置。 |
| FluentChartRadarShape | Polygon / Circle | 雷达网格形状。 |
| FluentChartPointerType | Needle / Arc / None | 仪表指针形态。 |
| FluentChartFunnelSort | Descending / Ascending / None | 漏斗层排序。 |
| FluentChartFunnelShape | Trapezoid / Rectangle | 漏斗层形状。 |
| FluentChartLabelMode | Auto / Inside / Outside / None | 矩形树图标签模式。 |
| FluentChartSunburstLabelMode | Auto / Radial / Tangential / None | 旭日图标签模式。 |
| FluentChartValueAngleRule | ByValue / EqualSlices | 旭日图角度规则。 |
| FluentChartSankeyOrient | LeftToRight / TopToBottom | 桑基流向。 |
| FluentChartSankeySort | Auto / Value / None | 桑基节点排序。 |

### 上限常量

| 常量 | 值 | 说明 |
| --- | --- | --- |
| MaxSeries | 32 | 单图最大序列数，超出截断。 |
| MaxPointCount | 65536 | 单序列最大点数，超出截断（折线抽稀、散点不降采样）。 |
| MaxCategoryCount | 20000 | 最大类目数，超出截断。 |
| MaxHeatCells | 200000 | 热力图最大单元格数，超出截断并记入 `TruncatedCount`。 |
| MaxTreeNodes | 20000 | 层级树最大节点数，超出截断。 |
| MaxSankeyNodes | 512 | 桑基最大节点数，超出抛 `InvalidOperationException`。 |
| MaxSankeyLinks | 4096 | 桑基最大链路数，超出抛 `InvalidOperationException`。 |
| MinPlotSize | 16 DIP | 绘图区最小尺寸，小于此值只画 `EmptyText`。 |
| DefaultMinWidth / DefaultMinHeight | 200 / 120 DIP | 普通图表最小尺寸。 |
| SquareMinSize | 160 DIP | Pie / Gauge 等方形图表最小宽高。 |
| SankeyMinWidth / SankeyMinHeight | 280 / 160 DIP | 桑基图最小宽高。 |
| MaxDrawElements | 20000 | 单帧绘制元素上限，超出触发窗口裁剪与装饰降级。 |

## 算法口径

- **nice 刻度**：数值轴步长取 1/2/2.5/5 × 10ⁿ，目标 5 段（允许 2..12），把最小/最大向外扩到步长整数倍；宿主给定 `LeftAxisMin/Max` 等固定值时只向外扩不向内缩；零域按数量级展开，`0` 特例为 `[0, 1]`。
- **直方图**：`HistogramBins=0` 为普通柱图；非 0 进入直方图模式，正数为固定箱数，负数按 `HistogramBinRule` 自动选箱。`Auto`/`Fd` 使用 Freedman-Diaconis（箱宽 `2·IQR/∛n`，IQR=0 或箱数越界时退回 Sturges），`Sturges` 为 `⌈log₂n⌉ + 1`；箱数夹取到 1..512。箱左闭右开、最后一个箱包含最大值。
- **周期聚合**：`PeriodAggregation=Week`/`Month` 把日线按周（周一起）或自然月归并：开=首根开、收=末根收、高=最大、低=最小、量求和；标签无法解析为日期时按每 7 条或 30 条分组。
- **漏斗百分比**：`ShowPercent` 相对上一层计算，首层为 100%；`[100, 50, 25]` 依次为 100 / 50 / 50。
- **滑动平均**：窗口 `round(sqrt(n))` 夹取到 2..30 且不超过有效点数 n；仅统计有限值并按 x 排序后取居中窗口。
- **箱线分位**：`Inclusive` 为 type-7 线性插值（`[1..5]` → Q1=2、Q2=3、Q3=4；`[1..4]` → 1.75/2.5/3.25）；须线止于围栏 `Q1 − 1.5·IQR` 与 `Q3 + 1.5·IQR` 内的实际极值，围栏外的点作为离群点绘制。
- **矩形树图布局**：Squarify 贪心 + 先按值降序（值相同按 Label、再按原索引），短边优先。`[6,6,4,4,3,3,2,2,1]` 在 100×100 的实测最差宽高比为 2.406；设计提案的 1.6 上界在 Squarify 下不可达，已按实测 2.406±0.02 且不超过 2.5 固化断言并在此更正。
- **缩放窗口**：`ZoomStart`/`ZoomEnd` 是 0..1 归一化比例，最小窗口 0.02；缩放后只绘制并只统计窗口内数据，类目轴按整槽位对齐；折线/面积的点数抽稀在窗口内重新判定。
- **动画**：缓动函数 `1 − (1 − t)³`，每帧 15 ms，末帧 `t=1` 与静态渲染逐像素一致；仅在首次上屏或数据整体替换时播放，增量重绘不重播。
- **导出**：`ToBitmap` 固定 96 DPI 离屏渲染（与控件当前 Size 和系统 DPI 无关），遵循当前缩放窗口、可见性与数据终态，不画 tooltip、悬停与焦点框；`SavePng` 走同一路径，宽高夹取到 32..16384，非法路径抛 `ArgumentException`。
- **tooltip 定位**：浮层落在光标右侧 12 DIP，越界翻边并夹到所在屏幕工作区；顶层浮层被系统最小轨道尺寸撑大时按实际尺寸重新落位，保证不超出工作区。

## 色阶与可读性

- **序列色循环与虚线策略**：序列默认从调色板 `ChartSeries1..8` 八个令牌依次取色，超过 8 条后循环取色，同时第 9 条起自动改为虚线（第 9/12/15… 条为 Dash、第 10/13… 条为 DashDot、第 11/14… 条为 Dot），避免同色同形难以区分。显式设置的 `Series.Color` 完全尊重；显式设置的 `Series.DashStyle`（非 Solid）也不被改写。
- **连续色带插值口径**：内置色带 `Sequential`、`SequentialLight`、`Diverging` 与自定义色带 `CustomRamp` 都在 **sRGB 分量上按停靠点等距线性插值**，不转换到感知均匀色彩空间；色带两端分别对应 `VisualMin` 与 `VisualMax`，缺失值单独使用 `NaNColor`。自定义色带至少 2 个颜色，长度不足时回退内置色带。
- **对比度下限**：八个序列默认色对 `CardBackgroundFillDefault` 的对比度均不低于 **3:1**（WCAG 非文本对比要求），浅色与深色两套主题都在冒烟中逐色数值校验；K 线涨跌色两套文化值也一并校验。禁用态整图按 `TextFillDisabled` 的透明度比例压暗；主题切换清空缓存并重绘，但不重播动画。

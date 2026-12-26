# WinformUi

把 Fluent Design(Windows 11 / WinUI 风格)完整带进 Windows Forms 的控件库。
纯 C# 实现,不依赖 WPF、不依赖任何第三方 UI 框架,图标字体内嵌,开箱即用。

- 浅色 / 深色 / 跟随系统三种主题,全局一键切换,所有控件自动换肤
- 读取 Windows 系统强调色,也可自定义强调色
- `FluentWindow` 默认纯色 Fluent 背景,Windows 11 22H2+ 可选开启 Mica / Acrylic / Tabbed 系统背景
- 内嵌 Fluent System Icons 图标字体(`SymbolRegular` / `SymbolFilled` 数千枚图标枚举)
- 高 DPI 友好:矢量绘制 + 原生度量文本渲染,清晰不模糊
- 列表控件(ComboBox / DropDownList / ListBox / ListView)支持标准数据绑定:
  `DataSource` / `DataMember` / `DisplayMember` / `ValueMember` / `SelectedValue`,
  可绑 DataTable / DataSet / BindingSource / 对象列表;设计器智能标记与原生 ComboBox 同款:
  "使用数据绑定项"勾选切换绑定 / 未绑定模式,未绑定模式提供"编辑项..."字符串集合编辑器,
  绑定模式提供"选择数据源"下拉与成员字段(.NET Framework 与 .NET 进程外设计器均支持)
- 工具箱清单收录 125 项,按「按钮 / 基础 / 输入 / 日期时间 / 集合 / 导航 / 容器 / 反馈 / 展示 / 图表 / 菜单」
  分十一个分类挂进 Visual Studio 工具箱;属性网格按 Data / Appearance / Layout / Behavior / Fluent 归类,
  集合类属性提供与设计器同款的集合编辑器
- 附带 Gallery 演示程序,覆盖全部控件与两种主题

## 文档索引

完整参考手册在 [docs/](docs/)(随 NuGet 包一并分发),中文在前、英文镜像在
[docs/en/](docs/en/),章节与小节一一对应:

| 文档 | 内容 | English |
| --- | --- | --- |
| [控件·按钮与基础](docs/controls-buttons.md) | Button / Toggle / Hyperlink / Split / DropDown / Label / Separator / Rating / ButtonGroup / ProgressButton / Shield / GotoTop / Tag | [en](docs/en/controls-buttons.md) |
| [控件·输入](docs/controls-inputs.md) | TextBox / PasswordBox / NumberBox / AutoSuggestBox / CheckBox / RadioButton / ToggleSwitch / Slider / ComboBox / SearchBar / CheckComboBox / PinBox / RangeSlider / TimeBar | [en](docs/en/controls-inputs.md) |
| [控件·日期时间颜色](docs/controls-datetime.md) | Calendar / CalendarDatePicker / DatePicker / DateTimePicker / TimePicker / ColorPicker / Clock / FlipClock / CalendarWithClock | [en](docs/en/controls-datetime.md) |
| [控件·集合](docs/controls-collections.md) | ListBox / ListView / TreeView / DataGridView / Transfer / Pagination / PropertyGrid / Timeline / LogView / Console | [en](docs/en/controls-collections.md) |
| [控件·导航与容器](docs/controls-navigation.md) | NavigationView / TabControl / BreadcrumbBar / StatusBar / Card / Expander / ScrollViewer | [en](docs/en/controls-navigation.md) |
| [控件·小组件](docs/controls-widgets.md) | Icon / PictureBox / CodeBlock / RichTextBox / ScrollBar / ToolStrip / NotifyIcon / Toast / Carousel / CoverFlow / CoverView / GifImage / CompareSlider / ChatBubble / Sparkline | [en](docs/en/controls-widgets.md) |
| [控件·图表](docs/controls-charts.md) | Line / Bar / Scatter / Candlestick / Boxplot / Pie / Radar / Gauge / Heatmap / TreeMap / Sunburst / Funnel / Sankey | [en](docs/en/controls-charts.md) |
| [控件·布局与窗口](docs/controls-layouts.md) | TabView / GridView / TreeGrid / WrapPanel / UniformGrid / FlexPanel / RelativePanel / CirclePanel / HoneycombPanel / WaterfallPanel / ElementGroup / TitleBar / ClientAreaBorder | [en](docs/en/controls-layouts.md) |
| [控件·进度与反馈](docs/controls-feedback.md) | ProgressBar / ProgressRing / InfoBar / Badge / Snackbar / LoadingScreen / StepBar / TaskbarProgress / EmptyState / Skeleton | [en](docs/en/controls-feedback.md) |
| [控件·对话框与弹出](docs/controls-dialogs.md) | MessageBox / ContentDialog / Flyout / PopupForm / Drawer / ToolTip | [en](docs/en/controls-dialogs.md) |
| [控件·菜单](docs/controls-menus.md) | MenuStrip / ContextMenuStrip / Ribbon / Fluent 渲染器 | [en](docs/en/controls-menus.md) |
| [窗口](docs/window.md) | FluentWindow、Mica/Acrylic/Tabbed 背景与回退 | [en](docs/en/window.md) |
| [主题系统](docs/theming.md) | 主题 API、完整设计令牌表、强调色派生、字体排印、自定义控件接入 | [en](docs/en/theming.md) |

每个控件文档含属性表(类型/默认值/说明)、事件、可编译示例与使用备注。

## 支持平台

| 目标框架 | 说明 |
| --- | --- |
| `net46` | .NET Framework 4.6 / 4.6.1 以下按此资产引用 |
| `net461` | .NET Framework 4.6.1 ~ 4.7.1 |
| `net472` | .NET Framework 4.7.2 |
| `net48` | .NET Framework 4.8 / 4.8.1 |
| `net6.0-windows` | .NET 6 |
| `net7.0-windows` | .NET 7 |
| `net8.0-windows` | .NET 8 |
| `net9.0-windows` | .NET 9 |
| `net10.0-windows` | .NET 10 |

九个 TFM 各有一份程序集,消费端按 NuGet 规则取「不高于自己框架版本的最近资产」,
因此 4.6 到 10 的任意项目都能拿到精确匹配,不会出现 NU1701 之类的框架回退告警。

操作系统:Windows 10 及以上可正常运行。Mica / Acrylic / Tabbed 系统背景为可选项
(`BackdropType`,需要 Windows 11 22H2+);因 GDI 渲染与全客户区 glass 合成在部分
Windows 11 版本上产生重影,1.2.1 起默认使用 Fluent 纯色背景。

## 快速开始

### 安装

NuGet(发布后):

```bash
dotnet add package WinformUi
```

或在本仓库内直接项目引用:

```bash
dotnet add reference src/WinformUi/WinformUi.csproj
```

### 启动时应用主题

```csharp
using System;
using System.Windows.Forms;
using WinformUi.Theming;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // 三选一:Light / Dark / System(跟随系统)
        ApplicationThemeManager.Apply(ApplicationTheme.System);

        Application.Run(new MainForm());
    }
}
```

### 第一个窗口

```csharp
using System.Drawing;
using WinformUi.Controls;
using WinformUi.Theming;

public class MainForm : FluentWindow
{
    public MainForm()
    {
        Text = "WinformUi 演示";
        ClientSize = new Size(800, 560);

        var button = new FluentButton
        {
            Text = "主要按钮",
            Appearance = ControlAppearance.Primary,
            Icon = SymbolRegular.Home24,
            Location = new Point(24, 24)
        };
        Controls.Add(button);

        var input = new FluentTextBox
        {
            PlaceholderText = "请输入内容",
            Location = new Point(24, 70),
            Width = 240
        };
        Controls.Add(input);
    }
}
```

`FluentWindow` 继承自 `Form`,保留原生标题栏(自动深色模式、Win11 圆角),
客户区应用系统背景。普通 `Form` 上也可以直接使用全部控件。

### 导航视图(侧栏 + 页面)

页面继承 `FluentPage`,导航项指定页面类型,`FluentNavigationView` 自带页面宿主与前进 / 后退历史;
`NavigationViewItemHeader` / `NavigationViewItemSeparator` 负责分组,`Tag` 即导航参数:

```csharp
var nav = new FluentNavigationView { Dock = DockStyle.Fill };
nav.MenuItems.Add(new NavigationViewItemHeader("浏览"));
nav.MenuItems.Add(new NavigationViewItem("首页", SymbolRegular.Home24, typeof(HomePage)));
nav.MenuItems.Add(new NavigationViewItem("输入", SymbolRegular.Code24, typeof(InputsPage)));
nav.MenuItems.Add(new NavigationViewItemSeparator());
nav.MenuItems.Add(new NavigationViewItemHeader("详情"));
nav.MenuItems.Add(new NavigationViewItem("订单 A-1001", SymbolRegular.Document24, typeof(DetailPage)) { Tag = "A-1001" });
nav.FooterMenuItems.Add(new NavigationViewItem("设置", SymbolRegular.Settings24, typeof(SettingsPage)));
Controls.Add(nav);
nav.SelectItem(nav.MenuItems[1], true);
```

页面按「类型 + 参数」缓存,`FluentPage.NavigationCacheMode` 取 `Disabled` / `Enabled` / `Required`,
宿主 `FluentFrame.CacheSize` 控制上限;重写 `OnNavigatedTo` / `OnNavigatedFrom` 拿到
`NavigationEventArgs`(含 `Parameter` 与 `Mode`)完成页面生命周期。

```csharp
public class DetailPage : FluentPage
{
    public DetailPage() { NavigationCacheMode = NavigationCacheMode.Enabled; }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        Text = "订单 " + e.Parameter;   // e.Mode: New / Back / Forward / Refresh
    }
}
```

完整用法见 [samples/WinformUi.Gallery](samples/WinformUi.Gallery)。

## 主题系统

```csharp
// 切换主题(所有已创建控件自动重绘)
ApplicationThemeManager.Apply(ApplicationTheme.Dark);

// 自定义强调色
ApplicationThemeManager.Apply(ApplicationTheme.Light, Color.FromArgb(0, 120, 212));

// 跟随系统时,系统设置变化后刷新(WM_SETTINGCHANGE 会自动触发)
ApplicationThemeManager.RefreshSystemColors();

// 订阅主题变化,刷新自定义绘制的内容
ApplicationThemeManager.ThemeChanged += (s, e) => myControl.Invalidate();

// 读取当前调色板(Fluent 设计令牌)
Color fill = ApplicationThemeManager.Palette.ControlFillDefault;
Color text = ApplicationThemeManager.Palette.TextFillPrimary;
```

`FluentPalette` 提供与 WinUI 对齐的完整设计令牌:文本填充、控件填充、
描边、卡片 / 层、强调色变体、系统状态色等,自定义控件可直接取用。

## 控件清单

| 分类 | 控件 |
| --- | --- |
| 窗口 | `FluentWindow`(Mica/Acrylic/Tabbed 背景、深色标题栏) |
| 按钮 | `FluentButton`(`Appearance` 九种外观、`Icon`)、`FluentToggleButton`、`FluentHyperlinkButton`、`FluentSplitButton`、`FluentDropDownButton`、`FluentButtonGroup`(单选 / 多选成组)、`FluentProgressButton`(按钮内嵌进度)、`FluentGotoTop`(滚动回顶按钮)、`FluentShield`、`FluentTag`、`FluentTagContainer` |
| 基础 | `FluentLabel`、`FluentSeparator`、`FluentAnchor`、`FluentIcon`、`FluentPictureBox`、`FluentScrollBar`、`FluentCodeBlock` |
| 输入 | `FluentTextBox`、`FluentRichTextBox`、`FluentMaskedTextBox`、`FluentPasswordBox`、`FluentNumberBox`、`FluentAutoSuggestBox`、`FluentCheckBox`、`FluentRadioButton`、`FluentToggleSwitch`、`FluentSlider`、`FluentComboBox`、`FluentDropDownList`、`FluentRatingControl`、`FluentThumbRate`、`FluentSearchBar`、`FluentCheckComboBox`、`FluentPinBox`、`FluentRangeSlider`(双拇指区间)、`FluentTimeBar` |
| 日期 / 时间 / 颜色 | `FluentCalendar`、`FluentCalendarDatePicker`、`FluentDatePicker`、`FluentDateTimePicker`、`FluentTimePicker`、`FluentColorPicker`、`FluentClock`、`FluentFlipClock`、`FluentCalendarWithClock` |
| 集合 | `FluentListBox`、`FluentCheckedListBox`、`FluentListView`、`FluentTreeView`、`FluentDataGridView`、`FluentGridView`、`FluentTreeGrid`、`FluentTransfer`、`FluentPagination`、`FluentPropertyGrid`、`FluentTimeline`(状态节点 + 竖轴)、`FluentLogView`(日志台账)、`FluentConsole`(输出窗口) |
| 布局面板 | `FluentWrapPanel`、`FluentUniformGrid`、`FluentFlexPanel`(方向 / 对齐 / 换行)、`FluentRelativePanel`(链式相对约束)、`FluentCirclePanel`、`FluentHoneycombPanel`、`FluentWaterfallPanel`、`FluentElementGroup`、`FluentTransitioningContentControl`、`FluentWatermark` |
| 展示 / 媒体 | `FluentCarousel`、`FluentCoverFlow`、`FluentCoverView`、`FluentGifImage`、`FluentCompareSlider`、`FluentPreviewSlider`、`FluentChatBubble`、`FluentSparkline`(迷你折线 / 面积 / 柱状) |
| 图表 | `FluentLineChart`、`FluentBarChart`、`FluentScatterChart`、`FluentCandlestickChart`、`FluentBoxplotChart`、`FluentPieChart`、`FluentRadarChart`、`FluentGaugeChart`、`FluentHeatmapChart`、`FluentTreeMapChart`、`FluentSunburstChart`、`FluentFunnelChart`、`FluentSankeyChart` |
| 导航 / 容器 | `FluentNavigationView`、`FluentPage`、`FluentFrame`、`FluentTabControl`、`FluentTabPage`、`FluentTabView`、`FluentBreadcrumbBar`、`FluentStatusBar`、`FluentStatusStrip`、`FluentSplitContainer`、`FluentCard`、`FluentCardAction`、`FluentCardColor`、`FluentExpander`、`FluentCardExpander`、`FluentScrollViewer`、`FluentTitleBar`、`FluentClientAreaBorder` |
| 进度 / 反馈 | `FluentProgressBar`、`FluentProgressRing`、`FluentArc`、`FluentInfoBar`、`FluentBadge`、`FluentInfoBadge`、`FluentSnackbar`、`FluentLoadingScreen`、`FluentErrorProvider`、`FluentStepBar`、`FluentToast`、`FluentNotifyIcon`、`FluentTaskbarProgress`(组件)、`FluentEmptyState`(空态占位)、`FluentSkeleton`(骨架屏) |
| 对话框 / 弹出 | `FluentMessageBox`、`FluentContentDialog`、`FluentFlyout`、`FluentPopupForm`、`FluentDrawer`、`FluentToolTip` |
| 菜单 / 命令区 | `FluentMenuStrip`、`FluentToolStrip`、`FluentContextMenuStrip`、`FluentRibbon`;原生 `ToolStrip` / `MenuStrip` 可换用 `FluentToolStripRenderer` + `FluentColorTable` |

输入类控件提供圆角外壳、`PlaceholderText`、`Icon`(左侧符号图标);
`FluentMaskedTextBox` 内嵌原生掩码编辑器,保留输入掩码、拒绝输入提示、类型校验与完整编辑行为。
文本框为自绘合成渲染,选区 / 光标 / 滚动与原生 edit 度量完全对齐,
深色模式下滚动条同样换肤。
列表 / 树 / 选项卡 / 步骤条等集合属性都是会自报修改的通知集合:直接在集合上增删改就能重绘并校正
派生状态;把外部列表赋给 `Items` 时控件感知不到其中的改动,改完调用该控件的 `RefreshItems()`。

## 图标

图标字体已内嵌进程序集,无需安装字体文件:

```csharp
button.Icon = SymbolRegular.Settings24;          // 线性图标
// SymbolFilled 提供同族填充图标
```

自定义绘制时也可用 `FluentGraphics.DrawGlyph` / `FluentTypography.IconRegular` /
`IconFilled` 直接画符号。

## 运行 Gallery

```bash
dotnet run --project samples/WinformUi.Gallery -f net8.0-windows
```

Gallery 左侧导航覆盖全部控件分类,Settings 页可切换浅色 / 深色 / 系统主题、
自定义强调色、切换窗口背景类型,所有页面两种主题均经过验证。

## 版本说明

### 1.13.0

新增图表族：十三个纯 GDI+ 自绘图表控件一次性落地，中英手册、Gallery 图表页、设计器智能标记与集合编辑器、PNG 导出同步交付。

- **直角坐标五控件**：`FluentLineChart`（面积渐变、Catmull-Rom 平滑、数值/百分比堆叠、双 Y 轴、类目或数值横轴、LTTB 抽稀）、`FluentBarChart`（分组/堆叠/百分比、直方图分箱、浮置区间甘特条、象形柱，纵横镜像）、`FluentScatterChart`（气泡按 `sqrt(值)` 映射半径、线性回归或滑动平均趋势线）、`FluentCandlestickChart`（空心阳线/实心阴线、按文化取涨跌色、成交量副图共享槽位、日线按周/月 OHLC 聚合、十字线）、`FluentBoxplotChart`（Inclusive=type-7 分位、Tukey 1.5·IQR 围栏、均值标记）。五者共享 `ZoomStart`/`ZoomEnd` 缩放窗口、滚轮/拖拽/双击缩放与 `Ctrl+0` 复位。
- **角度与矩阵/层级/流向八控件**：`FluentPieChart`（等角/按值定角/等角不等径、间隙与外移、环形中心读数）、`FluentRadarChart`（共享或逐指标量程）、`FluentGaugeChart`（多指针多半径、分段色带、刻度与中心读数）、`FluentHeatmapChart`（行列表格、连续色阶、NaN 独立底色、右侧色阶条）、`FluentTreeMapChart`（Squarify 布局、父层压暗、面包屑）、`FluentSunburstChart`（父子角度守恒、悬停聚焦）、`FluentFunnelChart`（相对上一层的转化率：首层 100%，`[100,50,25]` 为 100/50/50）、`FluentSankeyChart`（最长路径分层、流量守恒、有环与超限抛 `InvalidOperationException`）。
- **全族语义与可读性**：刻度只统计可见序列；柱状/箱线/K 线不降采样（折线用 LTTB 保形抽稀）；导出不含 tooltip。序列默认色从八个调色板令牌循环取用，第 9 条起改用虚线/点划线；连续色带按 sRGB 分量线性插值；八个序列色对浅深两套底色的对比度均不低于 3:1（数值断言）。
- **交互、无障碍与导出**：图例点击显隐且 `LegendItemClicked.Cancel` 可否决；`PointClicked`/`PointHoverChanged` 回报序列、点、标签与坐标；tooltip 走库内 `FluentPopupForm` 浮层并按实际尺寸夹进屏幕工作区（`FluentPopupForm.OnShown` 新增工作区夹取，`FluentGaugeIndicator.RadiusRatio` 夹取到 0.2..1）；无障碍角色 `Chart`、`GetAccessibleSummary()`；`ToBitmap` 离屏 96 DPI、遵循缩放窗口、不画 tooltip 与焦点框，`SavePng` 宽高夹取 32..16384、非法路径抛 `ArgumentException`；入场动画 `1−(1−t)³`，设计模式或系统关闭动画时直接终态；四个视觉开关默认全开且可独立关闭：`ShowHoverVisual`（悬停时柱/扇区/节点等外框、散点圆环、折线引导线）、`ShowFocusVisual`（键盘焦点框）、`ShowToolTipBorder` 与 `ShowToolTipShadow`（提示浮层描边与系统投影）。
- **设计器与工具箱**：十三控件带 `[ToolboxItem(true)]` 与 `[Description]`，工具箱清单新增「WinformUi 图表」分类（总 125 项、十一个分类）；`Series`、`Indicators`、`Nodes`、`Links`、`Cells`、`Root`、`ColorStops` 提供原生同款集合编辑器，智能标记含「编辑序列…」「套用演示数据」「重置缩放」「导出 PNG…」；Gallery 新增 Charts 页覆盖十三个控件。
- 新增中英手册 `docs/controls-charts.md` 与 `docs/en/controls-charts.md`；`charts27` harness 30 项门禁、1578 条断言全绿；九个目标框架 Release 0 error 0 warning。

### 1.12.1

外部报告里的一处焦点缺陷修掉了，另加一处滚动兜底；示例工程补上日志页。

- **焦点框落在活动行上**：`FluentLogView` 原先把焦点框描在整个控件外圈，用鼠标拖选文字时工具条也被一起圈进「被选中」的样子。现在与 `FluentListBox`、`FluentTreeView` 同一套画法——只描当前活动行，从级别色条之后起画以免盖住色条，活动行滚出视口就不画（不出现指不到行的框）。判据仍是 `ShowFocusCues`，即框架报告的键盘提示状态；实测它并不对应焦点来源，鼠标点进来后照样可能为真，所以没有另加「仅键盘」标记。未获焦时活动行是一条淡底色，获焦后换成焦点框，行始终有标记。
- **`FluentConsole` 的滚动不再打死宿主**：`ScrollToEnd()` 走 `RichTextBox.ScrollToCaret()`，.NET Framework 上 rich edit 在文档还没排好版时会回 `E_FAIL` 抛 `COMException`，一条装饰性的滚动足以把宿主拖进未处理异常。滚动下一次写入还会重做，因此就地吞掉，不再外抛。
- 示例工程 `WinformUi.Demo` 新增「日志与终端」页：台账灌 3000 行看环形裁剪、跟随尾部与未读计数、级别过滤、工具条文案切英文、级别配色覆盖、隐藏时间戳与来源、`AsTextWriter` 与 `AsTraceListener` 两条桥接，终端给 ANSI 解析 / 剥除 / 原样三态。中英手册同步；九个目标框架 0 error 0 warning，20 个 harness 全绿。

### 1.12.0

把两个日志控件接进设计器:不写一行代码也能配好台账与配色,工具条文案不再钉死英文。

- **`Entries` 与 `DataSource` 分家(破坏性变更)**:`Entries` 改为只读的 `FluentLogEntryCollection`——`Add`/`Insert`/`Remove`/`Clear` 走的就是追加系列的路径,序号、上限、过滤同样生效;绑定语义整体交给新的 `DataSource`(数组、`List`、`BindingSource`、`ObservableCollection` 都认,实现 `INotifyCollectionChanged` 时后续改动自动重读重筛,置回 null 即释放数据源并清空台账)。原先写 `log.Entries = 集合` 的地方请改成 `log.DataSource = 集合`。绑定期间写 `Entries` 抛 `InvalidOperationException`,与原生 `ListBox.Items` 同一规矩;数据源里混进非 `FluentLogEntry` 抛 `ArgumentException`,且台账保持原样不变。
- **原生同款集合编辑器**:`FluentLogEntryCollection` 与新的 `FluentLogLevelColorCollection` 都实现泛型与非泛型 `IList`,配上发 `InstanceDescriptor` 的 `TypeConverter` 和 `[DesignerSerializationVisibility(Content)]`,设计器逐行写成 `logView1.Entries.Add(new FluentLogEntry("...", FluentLogLevel.Warn, "scheduler"))`,而不是替换集合对象。编辑器对话框是库内自绘的 Fluent 窗体:左列现有行,右列分类属性面板,底下一排新增 / 删除 / 取色;不借原生 `System.Drawing.Design.CollectionEditor`(它在 .NET Framework 上属于 `System.Design` 程序集,.NET 8/10 的分离设计器又加载不到),九个目标框架同一套行为,行类型没有颜色可取时取色按钮不出现。
- **智能标记**:两个控件共用 `FluentLogControlDesigner`。台账给出「使用数据绑定条目 / 选择数据源 / 编辑条目… / 编辑级别配色… / 显示工具条 / 跟随最新」,窗口给出「显示时间戳 / ANSI 处理 / 跟随最新 / 编辑级别配色…」;标签文案随界面语言切换,勾上绑定即可从本窗体的候选集合里挑数据源,取消即释放。
- **按级别的配色覆盖**:`FluentLogLevelColor` + `FluentLogView.LevelColors` / `FluentConsole.LevelColors`,同一级别只保留一行,留空的字段继续跟随主题;类型实现 `INotifyPropertyChanged`,改一色即重绘台账、重放窗口历史。`FluentLogEntry` 同样实现该接口,但由编辑器在打开期间临时监听、关窗即解除——追加是热路径,不让每行付一次订阅。
- **工具条文案可本地化**:`FilterHint`/`LevelsHint`/`FollowOnText`/`FollowOffText`/`CopyText`/`ClearText`/`ExportText` 七个 `[Localizable(true)]` 属性,未赋值时按 `CurrentUICulture` 取中文或英文,宿主显式赋过值就以宿主的为准且换语言不再覆盖;只有显式赋值过的文案才进生成代码。
- Gallery 的 Collections 页补上「Recolour levels / 回到主题」演示;新增 `log26` 的绑定、配色、文案、编辑器四节断言与 `BindTest` 的 15 条设计器元数据断言,集合编辑器的红→绿证据逐条留档;中英手册同步;九个目标框架构建 0 error 0 warning。

### 1.11.0

补上两个日志控件:一个是留得住、查得到的台账,一个是看得清刚发生什么的窗口。

- **`FluentLogView` 日志台账**:虚拟化、全自绘的条目列表,一行四段(级别色条 / 时间戳 / 来源 / 消息)在等宽字符网格上对齐。
  `MaxEntries`(默认 5000)环形裁剪配 `TrimmedCount` 与 `EntriesTrimmed`;`VisibleLevels` + `SearchText` + `SearchIn` 过滤之后
  仍然只合成视口内的行;跟随底部按**真实滚动位置**判定,脱离时右下角亮「N new」未读角标,回到底部自动重新咬住;选择精确到
  字符,`CopySelected` / `CopyAll` / `ExportTo` 都走列出视图,过滤掉的内容不会被悄悄带出去;异常堆栈折在行末 `>>`,行宽超出
  视口时标记缩成箭头钉在右缘且照样可点;工具条按重要性让位;非 UI 线程调用追加系列自行封送并合批,宿主不用自己 Invoke。
- **`FluentConsole` 输出窗口**:派生自 `FluentRichTextBox` 的流式面板,`Write` / `WriteLine` 逐行按级别着色,`MaxLines`
  (默认 2000)按批从头裁。`AnsiRendering { Off, Strip, Parse }` 默认 `Parse`:SGR 基础 16 色、`38;5;n` 的 6×6×6 色立方与
  灰阶、`38;2;r;g;b` 真彩与加粗都认,OSC 与未知序列整段吞掉、不落方块;文本里没有转义时这条路径零开销。背景色只在 ANSI
  真的指定时才写进文档,否则跟着面板走——悬停、聚焦、换主题都不会在文字底下留下一块旧底色;主题切换按行记录重放整个窗口,
  时间戳沿用行原来的时刻。
- **选型口径写进手册**:要按级别与关键字过滤、要留两万条、要选一段复制,用 `FluentLogView`;要接进程输出、要认 ANSI 颜色、
  只想看刚打印了什么,用 `FluentConsole`——字符都落在同一个文档里,几千行很舒服,十万行就重。
- **三条接入通道,全部零外部依赖**:公开 API + `Entries` 集合(实现 `INotifyCollectionChanged` 的集合改动自动流入并重筛)+
  `EntryAdded`;`AsTextWriter()` 交给 `Console.SetOut` 或 `process.StandardOutput`,按 `\n` 拆行、半行缓冲、`AutoDetectLevel`
  按行首单词归类;`AsTraceListener()` 返回一个 `System.Diagnostics.TraceListener`,`net46` 起可用,并保留 `TraceWarning` /
  `TraceError` 自己声明的事件类型级别。**不引 Microsoft.Extensions.Logging**——引入即污染九套目标框架的依赖树,手册改给宿主侧
  的适配器示例。
- 工具箱清单由 110 项增至 112 项;Gallery 的 Collections 页补齐两控件的可交互演示;新增 `log26` harness 覆盖 121 项行为断言
  (级别配色、过滤、环形裁剪、跟随判定、字符级选择与复制、折叠命中、ANSI 解析、主题重放、头裁与记录镜像);中英手册同步;
  九个目标框架构建 0 error 0 warning。

### 1.10.0

一轮按六路审计落地的收敛:无障碍、属性面板帮助、绘制期分配、DPI 与交互一致性,没有新增控件。

- **UIA 角色与状态补齐**:自绘控件全部交出讲述人能读懂的身份——列表 / 树 / 网格报 `List` / `Outline` / `Table`,
  选项卡报 `PageTabList`,进度报 `ProgressBar`,时钟报 `Clock`,提示条报 `Alert`,徽标与标题报 `StaticText` / `TitleBar`;
  勾选、展开、只读、禁用、焦点等状态经 `IFluentAccessibleState` 与 `FluentAccessibleObject` 上报,不再只剩默认 `Client`。
- **属性面板逐条帮助**:`[Description]` 从 84 处补到 519 处,覆盖 80 个控件文件的公开面;分类、智能标记与设计器序列化
  守卫仍与原生控件同款,`[Browsable(false)]` 与 Hidden 成员不挂帮助。
- **绘制期不再反复分配**:笔刷与画笔走上限 64 的 LRU 槽,淘汰时不销毁宿主仍在使用的对象;日历、时钟、翻页时钟、
  树与标签视图的 `StringFormat` 提为字段;迷你趋势图按数据缓存一份取值数组,色带缓存位图,标题栏缓存按钮布局,
  导航视图缓存命中带——缩放或主题一类的重绘不再逐项反射取值。
- **DPI**:列表与树的行高、缩进、表头偏移改走 `Scale(...)`,125% 与 150% 下脏矩形和命中带仍然对齐整行。
- **交互与观感修正**:`FluentTabControl` 进入 Tab 顺序,方向键与 Home / End 翻页,焦点框随获得或失去焦点立即重绘;
  `FluentSkeleton` 的轮廓填充换到 `ControlAltFill` 阶梯,浅色卡片上不再等于没画;轮播、封面、表格列与树网格列的
  对象字段一改就重绘宿主,不必重排集合;卡片退订被移除子控件的 `SizeChanged`,复选列表按对象而不是槽位跟踪勾选。
- **设计器契约**:四个数据类控件公开 `ShouldSerializeItems()`,绑定 `DataSource` 之后设计器不再把 Items 字面量写进
  `.Designer.cs`,重新加载窗体也不会在绑定项之上再叠一份。
- 中英手册同步;`_test` 的 19 个 harness 全绿(新增的 kbd26 覆盖键盘导航、焦点重绘、单行脏矩形与骨架可视性),
  sync25 的 63 项渲染像素断言全过,九个目标框架构建 0 error 0 warning。

### 1.9.0

一次功能同步:新增五个控件,外加三处**只有抓真屏才会暴露**的渲染缺陷。

- **`FluentTimeline` 垂直时间线**:状态节点串在共享竖轴上,竖轴按条目逐段裁开绘制、相邻段无缝相接,
  最后一条自行收线;每条记录可逐条覆盖节点直径、列间距与接线开关,`ContentHeight` 留出的内容带交给
  `ItemPainting` 由宿主自绘(给出的是文本带,不是整行)。`ItemClick` 只在左键命中记录时触发,悬停以
  手型光标表达而不是高亮色;`AutoHeight` 只抬高不收窄。
- **`FluentSparkline` 迷你趋势图**:折线 / 面积 / 柱状三种画法,`ItemsSource` 收任意序列、配
  `ValuePath` 点号路径从对象上取数;读不出有限数值的条目只跳过自己,一行坏数据撕不破折线。纵轴默认
  跟着数据走,钉住 `Minimum` / `Maximum` 后同一列里的若干条曲线才彼此可比(超出钉住范围的点不钳制,
  映射到绘图区外由盒子裁掉);`AutoTrendColor` 按首末涨跌取绿 / 红 / 主色。
- **`FluentEmptyState` 空态占位**:大图标或位图 + 标题 + 折行说明 + 一排操作,子控件本身就是操作行,
  整组按每个子控件**实际占据**的盒子居中(WinForms 的 `AutoSize` 只增不减,按首选宽度居中会看着偏);
  留空的那一段整行收起,禁用时位图也走 alpha 颜色矩阵一起变暗。
- **`FluentSkeleton` 骨架屏**:Lines / Block / Circle 三种轮廓加高光扫过;扫光只在控件可见、`Animate`
  打开且系统「客户端区域动画」未关闭时才挂计时器,隐藏或加载完成后不耗一次重绘。高光带按整个控件
  盒子映射,并排放的多个骨架是一道波穿过而不是各自闪烁。
- **`FluentDateTimePicker` 日期时间输入框**:浮层改的是草稿——点日期、拨时分都不提交,只有确定才提交
  且恰好触发一次 `DateTimeSelected`,取消或点到别处整份丢弃;`MinDate` / `MaxDate` 先折「天」再折
  「时刻」,`MinuteIncrement` 只塑形分钟列而不重写你赋进去的值,Space / Enter / F4 / Down 打开,
  Esc 关闭,关闭态下 Delete / Backspace 清空。
- 三处抓屏才看得见的缺陷:`SymbolRegular` 码位被交给 Segoe 图标族绘制,结果是豆腐块 □(必须用内嵌的
  Fluent System Icons 字体,三个调用点用错了族);时间线被赋高度 0 时整块空白——自增高原先挂在绘制帧上,
  而零高度盒子根本没有可画的帧,现在挂在集合与属性的变更时机;待处理节点用的半透明近白填充叠在白卡片上
  差值不到 3,肉眼与像素都看不见,改为 alt 填充加 1px 细环。
- 工具箱清单由 105 项增至 110 项;Gallery 在日期时间 / 集合 / 进度 / 小组件四页补齐五个控件的可交互
  演示;新增 `sync25` harness 按渲染像素判定 63 条(先对未修复的库跑出红,修完转绿);中英手册各新增
  五章并逐对校验标题数、表格行数与条目数一致;九个目标框架 Release 构建 0 警告 0 错误。

### 1.8.1

第 23、24 轮：两处**只有看渲染结果才会发现**的缺陷，量的是像素而不是布局数字。

- **`FluentBadge` 不再把文字裁成中间一截**：胶囊原先固定 24×18，而文字用可换行的
  `StringFormat` 绘制，GDI+ 会把绘制裁进布局矩形里，于是比胶囊长的词只剩中间几个字母。
  现在按实测文字宽度自增长（左右各 6 DIP 内边距，下限 24×18），`Content`/字体/主题变化都重测，
  新增 `SizeToContent()` 与 `GetPreferredSize()` 重写；关掉 `AutoSize` 时改为单行省略号而不是折行。
- **`FluentInfoBadge` 的尺寸与文档一致**：构造函数原先给 16×16，而文档与 `Value = 0` 的圆点都是
  10×10；数字胶囊宽度原先是「位数 × 7」的估算。现在圆点就是文档里的方形点，胶囊按数字实测宽度
  （下限 18×16），两者都走 DPI 缩放。
- **`FluentGraphics.DrawGlyph` 按落墨盒居中**：原先用 `MeasureString` 的字体单元格居中，而单元格里
  含符号本体下方的 descent，所以图标在框内整体偏上，最多 1.5px——严重度圆点里最明显。现在把字形
  以参考 em 离屏栅格化一次、量出真实墨迹盒并按 em 归一化缓存，100/125/150/200% 四档下最大偏差
  0.5px；每个字形只花 0.23ms（9396 个字形全量首绘 2.2s，复绘 98ms）。这一处修的是全局 54 个调用点：
  按钮图标、导航项、展开器箭头、关闭按钮、标题栏按钮都会跟着正位。
- 新增 `audit24` harness：6 个字形 × 4 档缩放 + InfoBar 四色圆点，全部按渲染像素判定；对 1.8.0 跑是
  `AUDIT24 FAIL 14`，修复后 `AUDIT24 PASS`。中英手册同步，九个目标框架 Release 构建 0 警告 0 错误。

### 1.8.0

两轮自我检测（第 21、22 轮）的成果：30 余类缺陷逐条修复，每一条都由反射 harness 先跑出红、
修完转绿（`audit21` 64 条断言 + `audit22` 49 条断言），判据本身也用回退探针验证过能鉴别。

- **集合改动真正通知控件**：`FluentListBox`、`FluentComboBox` 系、`FluentCheckComboBox`、
  `FluentGridView`、`FluentTransfer`、`FluentButtonGroup`、`FluentPopup` 的自带 `Items` 换成会自报
  修改的 `FluentItemList`（逐项与批量都上报，批量整批只上报一次、只重绘一次；缩短列表时越界的
  选中与滚动一并校正），并新增公开方法 `RefreshItems()`——把外部列表赋给 `Items` 时控件感知不到
  其中的改动，改完调用它重读。
- **多处集合属性的声明类型换为通知集合**（破坏性）：`FluentListView.Columns`、
  `FluentNavigationView.MenuItems` / `FooterMenuItems`、`FluentTabControl.TabPages`、
  `FluentBreadcrumbBar.Items`、`FluentTabView.Pages`、`FluentTreeGrid.Columns` / `RootNodes` /
  `Nodes` / `Cells`、`FluentTreeView.RootNodes` / `Nodes`、`FluentStepBar.Steps` / `Descriptions`。
  成员与旧写法兼容，只有把它赋给 `List<T>` 变量的代码要改；折中办法是改用 `var` 或基类。
- **选中与事件语义**：列表越界索引不再选中任何行也不再把视图推走，重复点击已选行不再误抛
  `SelectedChanged` 但仍抛 `Click`，取消最后一行不留残留，Ctrl 锚点落在仍被选中的行上；
  `FluentButtonGroup.ActiveIndices` / `FluentListBox` 的选中集合返回快照而非实时视图；
  `FluentCheckComboBox` 的全选 / 清空 / 无变化操作只在真改动时抛事件；`FluentTabView` 关闭当前页后
  选中与可见页跟随列表、关闭末页清空选中；树与树表格移除选中节点会清掉选择并抛事件，且节点不再能
  把自己或自己的祖先挂为子节点。
- **折叠不再等于移除**：`FluentTreeView` / `FluentTreeGrid` 折叠父节点时其下的选中项继续被选中，
  展开后回到那个节点；只有真正移除才清选择。
- **指针交互**：`FluentCarousel` 隐藏的箭头不再吞掉点击、翻页动画进出方向与点击方向一致；
  `FluentCoverFlow` 命中的是被画在最上面的那块；`FluentCheckBox` / `FluentToggleSwitch` 要求按下与
  抬起都在控件内，顺手划过不再改状态；`FluentNumberBox` 步进前先从输入框取数（敲进去但未提交的
  数字不会被丢）、`Value` / `Minimum` / `Maximum` 拒绝 NaN、按住步进按钮期间持有鼠标捕获；
  `FluentRangeSlider` 换拇指的按键由 Tab 改为**空格**（破坏性行为变更：Tab 归还焦点管理器，控件扣住
  Tab 会让键盘用户进来就出不去）。
- **标题栏与窗口**：`SC_SIZE` 常量原先错写成 `0xF120`（那是还原命令），拖拽边框一律变成还原窗口，
  现改为 `0xF000`；无边框窗口的边缘带先于按钮做命中判定，右边缘不再被关闭按钮整条吃掉；
  最大化时宿主改写 `Padding` 不再丢掉为任务栏留的内缩，还原后按调用方留下的值交还。
- **通知气泡**：悬停离开只续跑悬停之前剩下的时间，反复划过不会把一条通知永远留在屏上；堆叠改为
  最新一条贴着屏幕角向上排，装不下的最旧几条直接关掉，而不是排到工作区外看不见。
- **绘制与滚动细节**：列表 / 树 / 树表格滚动之后悬停高亮留在光标所在行；颜色选择器的光谱绘制方向
  与取色一致（点哪个像素就取那个像素显示的颜色）；`FluentPropertyGrid` 方向键跳过类别标题行、
  `Left` 折叠之后 `Right` 能重新展开、`SelectProperty` 会自动展开属性所在的折叠类别、工具条 / 帮助条
  显隐后滚动偏移被夹回可视范围；`FluentTypography` 的字体表按最近最少使用封顶 128 项（被逐出的条目
  不主动 Dispose），字号先夹进 1–1024pt，0 / 负数 / 极端值不再抛异常。
- **布局与资源**：`FluentFlexPanel` 溢出时撑开滚动范围、拉伸子项填满交叉轴、重新添加的子项保留
  设计期尺寸；`FluentHoneycombPanel` 换方向重新切分单元格；`FluentElementGroup` / `FluentUniformGrid`
  中调用方隐藏的子项在缩放之后仍然保持隐藏；`FluentExpander` 展开让出高度、折叠收回且标题不被裁剪；
  `FluentClientAreaBorder` 保留调用方的内缩并随控件释放圆角区域句柄；`FluentCoverView` 最后一行可以
  完整滚入；`FluentScrollViewer` 的高内容可以滚动、内容释放后视口随之释放；`FluentFlyout` 关闭不再
  销毁调用方的内容且可反复打开；`FluentLoadingScreen` 重复请求不再叠加第二层遮罩；`FluentContentDialog`
  打开前由页面持有光标、打开后遮罩接管键盘；`FluentPopup` 的 NoActivate 不再抢走宿主焦点，且无论
  贴边、超高、超宽都始终落在工作区内。
- **其他**：`FluentNotifyIcon` 换图标先挂新再弃旧，托盘不再闪一下系统默认图标；`FluentCompareSlider`
  在没有宿主窗时释放裁出的那一帧，不再泄漏。
- 中英文手册同步改写；`_test/sweep.sh` 的 15 个 harness 全绿，九个目标框架的 Release 构建零警告零错误。

### 1.7.1

- **修掉手册「备注」里记着的九处设计瑕疵**,都属于属性看着能设、实际不生效或改完不通知的那类:
  - `FluentWatermark` 的颜色属性改名 `WatermarkColor`,不再与继承来的 `Control.Color` 同名混淆,
    未赋值时留空并跟随主题。
  - `FluentShield` 的 `Text` 现在写入 `Status`(读回也是右段文案),属性窗口与序列化仍只认 `Status`。
  - `FluentGotoTop` 切换 `Direction` 时只在图标仍是内置箭头才换字形,自定义图标不再被覆盖。
  - `FluentTagContainer.Tags` 改为只读集合:丢进 `Controls` 的芯片会被收养,从 `Controls` 移除不留
    悬挂项,`TagAdded` / `TagRemoved` 恰好一次,容器 Dispose 期间不再补发通知。
  - `FluentButtonGroup` 多选模式下 `SelectedIndex` 跟随最后激活的段,关掉该段后回落到仍在的段,
    并照常抛 `SelectedIndexChanged`。
  - `FluentStepBar` 的 `Steps` / `Descriptions` 换成会通知的集合,增删改后立即重绘、无需手动
    `Invalidate`;`StepIndex` 越界时按末步绘制,之后新增的步骤会把编号拉回范围内。以
    `StringCollection` 类型的变量调用仍走基类成员,不触发重绘。
  - `FluentRibbon` 的 `CommandHeight` 真正约束命令面板高度,带 `Description` 的项给出悬停提示,
    提示随控件一同释放。
  - `FluentCheckComboBox` 的勾选按对象身份跟随,在前面插入、删除或整体换列表都不再错位。
  - `FluentFlipClock` 的数字墨色改为按合成卡片底色取对比(沿用 `FluentShield` 的判据),浅色与
    深色主题下都清晰可读,不再跟随强调色。
- **三处破坏性 API 变更**:`FluentWatermark.Color` 更名为 `WatermarkColor`;`FluentTagContainer.Tags`
  由可写集合改为 `ReadOnlyCollection<FluentTag>`,增删请改用 `AddTag` / `RemoveTag`;
  `FluentStepBar.Steps` / `Descriptions` 的声明类型由 `StringCollection` 变为会通知的派生集合,
  成员与旧写法兼容。
- 中英文手册同步改写六个分类文件,九个目标框架的 Release 构建零警告零错误。

### 1.7.0

- **新增 35 个控件**,把高频缺失的控件一次补齐:
  - 输入 —— `FluentSearchBar`(搜索模式与延迟触发)、`FluentCheckComboBox`(带勾选的下拉)、
    `FluentPinBox`(掩码 / 钉住明文的口令格)、`FluentRangeSlider`(双拇指区间)、`FluentTimeBar`(时间刻度带)
  - 按钮与标签 —— `FluentButtonGroup`(单选 / 多选成组)、`FluentProgressButton`(按钮内嵌进度)、
    `FluentShield`(安全等级徽牌按钮)、`FluentGotoTop`(动画回顶)、`FluentTag`、`FluentTagContainer`(行数上限 + `+N` 溢出芯片)
  - 布局面板 —— `FluentFlexPanel`(方向 / 对齐 / 换行)、`FluentRelativePanel`(链式相对约束)、
    `FluentCirclePanel`、`FluentHoneycombPanel`、`FluentWaterfallPanel`、`FluentElementGroup`、
    `FluentTransitioningContentControl`(转场换页)、`FluentWatermark`(平铺水印容器)
  - 数据 —— `FluentTransfer`(双列移动)、`FluentPagination`(页码 / 汇总 / 省略号折叠)、
    `FluentPropertyGrid`(反射驱动的属性网格,支持 `Category` / `DisplayName` / `Description` / `ReadOnly` 特性)
  - 时间与媒体 —— `FluentClock`、`FluentFlipClock`、`FluentCalendarWithClock`、`FluentCarousel`、
    `FluentCoverFlow`、`FluentCoverView`、`FluentGifImage`、`FluentCompareSlider`、`FluentPreviewSlider`、`FluentChatBubble`
  - 命令与流程 —— `FluentRibbon`(选项卡 + 组 + 大小项)、`FluentStepBar`(线性步骤)、`FluentDrawer`(四边滑出面板)
- **Gallery 新增四页**:Input Plus / Media / Layout Plus / Action Plus,35 个新控件逐个有可交互演示,
  浅色与深色主题均已逐页截图核对。
- **工具箱清单扩到 105 项**,新增「WinformUi 展示」分类;新控件的属性同样按 Data / Appearance /
  Layout / Behavior / Fluent 归类,集类型属性(如 `FluentRibbon.Tabs`)走设计器集合编辑器。
- **中英文参考手册**新增约 5100 行,每个新控件含属性表、事件表、枚举成员表、可照抄示例与备注,
  中英两份逐节镜像。
- **顺带修掉的问题**:`FluentFlexPanel` 在 `Direction = Column` 时对 AutoSize 子项仍沿 X 轴步进;
  `FluentTagContainer` 的 `+N` 溢出芯片会被排到行数上限之外而看不见;`FluentTimeBar` 与
  `FluentCoverFlow` 的标签在密排时互相压字(现按步距抽稀 / 限宽);`FluentPropertyGrid` 在
  `IsReadOnly` 或属性自身 `[ReadOnly]` 时仍能用空格键、点击名称列翻转 bool;`FluentRibbon` 的
  `SelectedIndex` 在存在隐藏选项卡时按原始集合编号写入而选错页(现统一为可见项编号);
  `FluentTransitioningContentControl` 取快照失败时静默换页却不抛 `TransitionCompleted`;
  `FluentCarousel.ItemClicked` 声明为 `EventHandler` 却传 `MouseEventArgs`(现为
  `EventHandler<MouseEventArgs>`);`FluentClock` / `FluentFlipClock` 在控件隐藏后仍每秒走时。
- 九个目标框架与 1.6.0 相同(`net46` ~ `net48` 加 `net6.0-windows` ~ `net10.0-windows`),无破坏性 API 变更。

### 1.6.0

- **全框架显式资产**:目标框架由 4 个扩到 9 个 —— `net46` / `net461` / `net472` / `net48` 与
  `net6.0-windows` ~ `net10.0-windows`。此前 .NET 7 / 9 与 4.6.2 ~ 4.7.1 的项目会落到相邻资产
  (并可能触发 NU1701 框架回退),现在每个框架都取精确匹配的程序集:4.6.2 ~ 4.7.1 命中 `net461`,
  4.8.1 命中 `net48`,.NET 7 / 9 命中各自的 windows 目标。库内仅有 `#if NETFRAMEWORK` 分支,
  新增 TFM 未改动任何代码;代价是包体由约 9.9MB 增至约 21MB。
- 代码内容与 1.5.0 相同。

### 1.5.0

- **导航参数与页面缓存**:`FluentFrame.Navigate(pageType, parameter)` 与泛型重载把导航参数纳入
  缓存键与历史记录,同一页面类型带不同参数得到各自独立的实例;新增 `CacheSize`(默认 10)、
  `PageFactory`(`Func<Type, object, Control>`,替代无参构造)、`CurrentPageType`、`CurrentParameter`、
  `CurrentCacheMode`。`FluentPage.NavigationCacheMode` 取 `Disabled` / `Enabled` / `Required`,
  页面可重写 `OnNavigatedTo` / `OnNavigatedFrom` 取 `NavigationEventArgs`(`Mode` 为
  `New` / `Back` / `Forward` / `Refresh`);非 `FluentPage` 的控件实现 `INavigationAware` 同样生效。
- **NavigationView 分组**:`NavigationViewItemHeader` 与 `NavigationViewItemSeparator` 继承自
  `NavigationViewItem`,可直接混入 `MenuItems` / `FooterMenuItems`;两者不可选中、不参与命中测试,
  折叠侧栏时标题不占位。`NavigationViewItem.Tag` 现为导航参数,同一页面类型可注册多个入口。
- **任务栏进度**:新增 `FluentTaskbarProgress` 组件与 `TaskbarProgressState`
  (`None` / `Indeterminate` / `Normal` / `Error` / `Paused`,数值与壳层 `TBPFLAG` 一致),
  把确定、不确定、暂停、错误进度画在窗体的任务栏按钮上;`IsSupported` 探测系统能力,
  不支持时静默降级;属性可从后台线程直接赋值,内部会编组到窗体的 UI 线程再调壳层接口。
- **深色主题下的页面底色**:切换到深色主题时,`FluentPage` 会先于宿主窗体收到主题通知,
  于是把新令牌叠在旧背景上算出一个偏亮的底色并固化下来(实测深色的 `#282828` 变成
  `#C1C1C1`)。现在页面把底色更新推迟到本轮通知全部派发完成之后,导航容器里的页面
  与窗体背景保持一致。

### 1.4.2

- 仅包元数据更新，无代码变更：程序集包内声明了项目主页与 git 仓库地址，
  nuget.org 页面可直接跳转回 GitHub 源码仓库。

### 1.4.1

- **DataGridView 滚动条残影**:在表格主体上滚动滚轮(而非拖动滑块)时,滚动条通道里
  会留下上一帧的滑块残块。根因是原生滚动条子窗口在 `SetScrollInfo` 内部直接搬移通道,
  不会向子类化的窗口过程发送 `WM_PAINT`,而 `RedrawWindow(RDW_UPDATENOW)` 对这种子窗口
  同样不投递;因此 Fluent 自绘滑块只画了挂钩那一刻的位置,之后一直陈旧。现改用
  `InvalidateRect` + `UpdateWindow` 强制走子类绘制,并在 `Scroll` 事件后重绘,滚动、
  拖动、主题切换三种路径均无残影。
- **RichTextBox 禁止选中时抛异常**:把 `IsTextSelectionEnabled` 取消勾选后,消息闸门对
  每条消息取 `WParam.ToInt32()`;在 64 位进程里 `WM_MOUSEACTIVATE`(wParam 为父窗口句柄)、
  `WM_CTLCOLOR*`(wParam 为 HDC)等消息的 wParam 超过 Int32 范围,直接抛
  `System.OverflowException`("算术运算导致溢出")。现只截取低位字
  (`WParam.ToInt64() & 0xFFFF`)判断键码与鼠标状态,闸门本身行为不变:关闸即收起
  现有选区,并拦截拖拽、双击取词、Shift 扩展与 Ctrl+A。

### 1.4.0

新增 FluentIcon / FluentPictureBox / FluentToolStrip / FluentRichTextBox /
FluentScrollBar / FluentCodeBlock / FluentTabView / FluentNotifyIcon / FluentToast /
FluentWrapPanel / FluentUniformGrid / FluentGridView / FluentTreeGrid / FluentTitleBar,
Gallery 补充小组件与布局页,工具箱清单与中英文参考手册同步。

## Release notes

### 1.13.0

The chart family lands: thirteen custom-drawn GDI+ chart controls in one release, with the bilingual manual, the Gallery charts page, designer smart tags and collection editors, and PNG export delivered alongside.

- **Five Cartesian controls.** `FluentLineChart` (area gradient, Catmull-Rom smoothing, value/percent stacking, dual Y axes, category or value x axis, LTTB decimation), `FluentBarChart` (grouped/stacked/percent, histogram bins, floating Gantt ranges, pictorial bars, mirrored across orientations), `FluentScatterChart` (bubble radius mapped by `sqrt(value)`, linear regression or moving-average trend line), `FluentCandlestickChart` (hollow rising / solid falling bodies, culture-based rise/fall colors, a volume sub-panel sharing slots, daily-to-weekly/monthly OHLC aggregation, crosshair) and `FluentBoxplotChart` (Inclusive = type-7 quartiles, Tukey 1.5·IQR fences, mean marker). All five share the `ZoomStart`/`ZoomEnd` window, wheel/drag/double-click zoom and `Ctrl+0` reset.
- **Eight angular, matrix, hierarchy and flow controls.** `FluentPieChart` (equal angle / value angle / value radius, gaps and explode, donut center readouts), `FluentRadarChart` (shared or per-indicator scale), `FluentGaugeChart` (multiple pointers and radii, color stops, ticks and center readout), `FluentHeatmapChart` (row-by-column grid, continuous ramp, dedicated NaN color, right color bar), `FluentTreeMapChart` (Squarify layout, darkened parents, breadcrumb), `FluentSunburstChart` (parent/child angle conservation, hover focus), `FluentFunnelChart` (conversion rate relative to the previous layer: first layer 100%, `[100,50,25]` gives 100/50/50) and `FluentSankeyChart` (longest-path layering, flow conservation, cycles and oversized graphs throw `InvalidOperationException`).
- **Family semantics and readability.** Scale counts only visible series; bar, box plot and candlestick charts never downsample (Line uses shape-preserving LTTB); exports contain no tooltip. Default series colors cycle through eight palette tokens and switch to dashed/dash-dot patterns from the ninth series; continuous ramps interpolate linearly on sRGB components; all eight series colors reach at least 3:1 contrast against both light and dark surfaces (numeric assertions).
- **Interaction, accessibility and export.** Legend clicks toggle visibility with `LegendItemClicked.Cancel` able to veto; `PointClicked`/`PointHoverChanged` report series, point, label and coordinates; tooltips use the in-library `FluentPopupForm` popup and clamp into the screen working area using their actual size (`FluentPopupForm.OnShown` now clamps to the working area, and `FluentGaugeIndicator.RadiusRatio` is coerced to 0.2..1); accessible role `Chart` and `GetAccessibleSummary()`; `ToBitmap` renders off-screen at 96 DPI honoring the zoom window and drawing no tooltip or focus ring, `SavePng` clamps sides to 32..16384 and throws `ArgumentException` on an invalid path; the entrance animation eases as `1−(1−t)³` and jumps to the end state in design mode or when UI animation is disabled; four visual switches are on by default and can be turned off independently: `ShowHoverVisual` (hover outline on bars/sectors/nodes, scatter and radar rings, line guide line), `ShowFocusVisual` (keyboard focus frame), `ShowToolTipBorder` and `ShowToolTipShadow` (tooltip popup stroke and system drop shadow).
- **Designer and toolbox.** All thirteen controls carry `[ToolboxItem(true)]` and `[Description]`; the toolbox manifest gains a "WinformUi 图表" category (125 items in eleven categories); `Series`, `Indicators`, `Nodes`, `Links`, `Cells`, `Root` and `ColorStops` get native-style collection editors, and the smart tag offers "Edit Series...", "Apply Demo Data", "Reset Zoom" and "Export PNG..."; the Gallery gains a Charts page covering all thirteen controls.
- New bilingual manuals `docs/controls-charts.md` and `docs/en/controls-charts.md`; the `charts27` harness passes all 30 gates with 1578 assertions; the Release build is clean on all nine target frameworks with 0 errors and 0 warnings.

### 1.12.1

One focus defect from an external report is fixed, one scroll path is made harmless, and the sample application gains a log page.

- **The focus mark sits on the active row.** `FluentLogView` used to ring the whole control, so dragging a selection with the mouse framed the toolbar into the "selected" look. It now draws the way `FluentListBox` and `FluentTreeView` draw: only the active row is ringed, the ring starts after the severity bar so the bar stays readable, and a row scrolled out of view gets no ring rather than one pointing at nothing. The condition is still `ShowFocusCues`, which is the framework's keyboard-cue state; measured, it does not track how the control gained focus - it can stay true after a mouse click - so no separate "keyboard only" flag was invented. An unfocused ledger marks that row with a quiet band and a focused one swaps it for the ring, so the row is never unmarked.
- **A console scroll no longer takes the host down.** `ScrollToEnd()` calls `RichTextBox.ScrollToCaret()`, and on .NET Framework the rich edit answers with `E_FAIL` while its document is still being laid out, raising a `COMException` that reaches the host as an unhandled exception. The scroll is cosmetic and the next write repeats it, so the failure is swallowed there instead of escaping.
- The `WinformUi.Demo` sample gains a 日志与终端 page: 3000 lines through the ring ceiling, tail following with the unread count, level filtering, English toolbar captions, per-level colour overrides, hidden timestamp and source columns, and both `AsTextWriter` and `AsTraceListener` bridges; the console shows the ANSI parse / strip / raw states. The Chinese manual and its English mirror are updated in step, the Release build is clean on all nine target frameworks, and all 20 harnesses pass.

### 1.12.0

Wires both log controls into the designer: the ledger and its colours are configurable without writing a line of code, and the toolbar no longer reads English whatever language the host speaks.

- **`Entries` and `DataSource` are split (breaking change).** `Entries` is now the read-only `FluentLogEntryCollection` - `Add`/`Insert`/`Remove`/`Clear` travel the same path as the append family, with the same numbering, ceiling and filtering - and the binding story moves whole to the new `DataSource`, which accepts an array, a `List`, a `BindingSource` or an `ObservableCollection`, re-reads and re-filters on every later notification when the collection reports changes, and releases the source and empties the ledger when set back to null. Code that used to write `log.Entries = collection` should now write `log.DataSource = collection`. Writing `Entries` while bound throws `InvalidOperationException`, the way a bound `ListBox.Items` does; a value that is not a `FluentLogEntry` throws `ArgumentException` and leaves the ledger exactly as it stood.
- **Native-equivalent collection editors.** `FluentLogEntryCollection` and the new `FluentLogLevelColorCollection` implement both generic and non-generic `IList`, carry a `TypeConverter` that emits an `InstanceDescriptor`, and serialize as content, so the designer writes one `logView1.Entries.Add(new FluentLogEntry("...", FluentLogLevel.Warn, "scheduler"))` per row instead of replacing the collection object. The editor dialog is a self-drawn Fluent window from this library - rows on the left, a categorized settings pane on the right, Add / Delete / Colour along the bottom - built without the native `System.Drawing.Design.CollectionEditor` (that type lives in `System.Design` on .NET Framework and is unreachable from the .NET 8/10 out-of-process designer), so all nine target frameworks behave the same, and the colour button is left out when the row type has no colour to take.
- **Smart tags.** Both controls share `FluentLogControlDesigner`. The ledger offers "Use Data Bound Entries / Choose Data Source / Edit Entries... / Edit Level Colours... / Show Toolbar / Follow the Tail", the window offers "Show Timestamp / ANSI Handling / Follow the Tail / Edit Level Colours..."; the labels follow the interface language, and ticking the binding switch picks a source from the collections on the form and releases it when unticked.
- **Per-severity colour overrides.** `FluentLogLevelColor` behind `FluentLogView.LevelColors` and `FluentConsole.LevelColors`, one row per severity, with a colour left unset still following the theme. The type implements `INotifyPropertyChanged`, so choosing a shade repaints the ledger and replays the window's history. `FluentLogEntry` implements it too, but only the editor listens while it is open and unsubscribes on close - appending is the hot path and is not charged a subscription per line.
- **Localizable captions.** Seven `[Localizable(true)]` properties - `FilterHint`, `LevelsHint`, `FollowOnText`, `FollowOffText`, `CopyText`, `ClearText`, `ExportText` - read Chinese or English from `CurrentUICulture` until the host names one, after which the host's wording survives a culture change; only captions actually set reach generated code.
- The Gallery Collections page gained a "Recolour levels / Back to the theme" demo, `log26` gained the binding, colour, caption and editor sections alongside 15 designer-metadata assertions in `BindTest`, with each new assertion proven red before its fix, the Chinese manual and its English mirror updated in step, and the Release build clean on all nine target frameworks.

### 1.11.0

Two log controls: a ledger that keeps everything and lets you look it up, and a window that shows clearly what just happened.

- **`FluentLogView`, the log ledger.** A virtualised, entirely self-drawn list of entries where each row carries four parts -
  level colour bar, timestamp, source, message - aligned on a monospace character grid. `MaxEntries` (5000 by default) trims the
  ring and reports `TrimmedCount` and `EntriesTrimmed`; `VisibleLevels` plus `SearchText` and `SearchIn` filter the view while
  still composing only the rows inside the viewport; tail following is read from the **real scroll position**, so scrolling up
  releases it and lights an "N new" badge in the corner, and reaching the bottom re-engages it. Selection reaches down to the
  character, and `CopySelected` / `CopyAll` / `ExportTo` all read the listed view, so filtered-out content never leaves quietly.
  An attached stack stays folded behind a `>>` marker; when the row is wider than the viewport the marker shrinks to an arrow,
  pins itself to the right edge and stays clickable. The toolbar gives way by importance, and calls from a background thread
  marshal and coalesce themselves so the host never has to Invoke.
- **`FluentConsole`, the output window.** A streaming pane derived from `FluentRichTextBox` that colours each line by level and
  trims the head in batches against `MaxLines` (2000 by default). `AnsiRendering { Off, Strip, Parse }` defaults to `Parse`: SGR
  basic 16 colours, the 6x6x6 cube and grey ramp of `38;5;n`, `38;2;r;g;b` truecolour and bold are honoured, while OSC sequences
  and unknown ones are swallowed whole so nothing lands as a tofu box - and text that carries no escape costs nothing on this
  path. A background is written into the document only when ANSI actually asks for one, so hovering, focus and theme changes
  never leave an old panel colour sitting under the text, and a theme change replays the window from the line records with each
  line keeping its original timestamp.
- **The selection criteria are in the manual.** Filter by level and keyword, keep twenty thousand records, or copy a selection -
  that is `FluentLogView`. Take process output, honour ANSI colour, or simply watch what printed last - that is
  `FluentConsole`, whose characters all land in one document and therefore get heavy past a few thousand lines.
- **Three ingestion routes, none of them an external dependency.** The public API plus the `Entries` collection (changes to a
  collection implementing `INotifyCollectionChanged` flow in and re-filter by themselves) plus `EntryAdded`; `AsTextWriter()` for
  `Console.SetOut` or `process.StandardOutput`, splitting at `\n`, holding a half line, and classifying by the first word of a
  line through `AutoDetectLevel`; and `AsTraceListener()`, a `System.Diagnostics.TraceListener` available from `net46` that keeps
  the event type declared by `TraceWarning` / `TraceError`. **Microsoft.Extensions.Logging is deliberately not bridged** - taking
  that package would pollute the dependency tree of all nine target frameworks, so the manual shows a host-side adapter instead.
- The toolbox manifest grows from 110 to 112 items; the Gallery Collections page demos both controls interactively; a new `log26`
  harness grades 121 behaviour assertions (level colouring, filtering, ring trimming, follow detection, character-level selection
  and copy, fold hit-testing, ANSI parsing, theme replay, head trimming and record mirroring); the Chinese manual and its English
  mirror are updated in step, and the Release build is clean on all nine target frameworks.

### 1.10.0

A convergence round from a six-way audit: accessibility, property-grid help, paint-time allocation, DPI and
interaction consistency, with no new controls.

- **UIA roles and states filled in.** Every self-drawn control now reports an identity a screen reader can use:
  list, tree and grid report `List` / `Outline` / `Table`, the tab strip reports `PageTabList`, progress reports
  `ProgressBar`, clocks report `Clock`, banners report `Alert`, badges and captions report `StaticText` / `TitleBar`;
  checked, expanded, read-only, disabled and focused states reach the tree through `IFluentAccessibleState` and
  `FluentAccessibleObject` instead of leaving every control on the default `Client`.
- **Property-grid help for every surface.** `[Description]` grows from 84 to 519 attributes across the public face of
  80 control files; categorisation, smart tags and serialization guards stay identical to the native controls, and no
  help is attached to a `[Browsable(false)]` or Hidden member.
- **Painting stops re-allocating.** Brushes and pens come from least-recently-used slots capped at 64, and an evicted
  slot is never disposed while the host still holds it; the `StringFormat` objects for the calendar, clock, flip
  clock, tree and tab view are fields rather than per-frame constructions; the sparkline caches its resolved values
  per data set, the spectrum caches its bitmap, the title bar caches its button layout and the navigation view
  caches its hit bands, so a resize or theme repaint no longer reflects over every item.
- **DPI.** Row height, indent and header offset for the list and tree now go through `Scale(...)`, so at 125 and 150
  percent the dirty rectangles and hit bands still line up with whole rows.
- **Interaction and appearance fixes.** `FluentTabControl` joins the tab order, pages move with the arrow keys and
  Home / End, and its focus ring repaints the moment focus arrives or leaves; `FluentSkeleton` fills its silhouette
  from the `ControlAltFill` ramp so it no longer disappears on a light card; editing a field on a carousel slide, a
  cover item, a grid column or a tree-grid column repaints its host without rebuilding the collection; a card
  unsubscribes `SizeChanged` from a content child it loses, and the checked list tracks a check by item identity
  rather than by slot.
- **Designer contract.** Four data controls expose a public `ShouldSerializeItems()`, so with a `DataSource` bound the
  designer writes no Items literals into `.Designer.cs` and reloading the form cannot stack them on the bound items.
- The Chinese manual and its English mirror are updated in step; all 19 harnesses under `_test` pass (the new kbd26
  covers keyboard navigation, focus-driven repaint, the single-row dirty rectangle and skeleton visibility), all 63
  rendered-pixel assertions in sync25 pass, and the Release build is clean with 0 errors and 0 warnings on all nine
  target frameworks.

### 1.9.0

A capability sync: five new controls, plus three defects that only a screenshot of the running Gallery
exposes.

- **`FluentTimeline`, a vertical event trail.** State nodes sit on a shared spine that is cut per entry,
  so neighbours join without a seam and the last entry closes its own line; an entry may override the
  node size, the column gap and the connector one at a time, and the band reserved by `ContentHeight` is
  handed to the host through `ItemPainting` (the rectangle passed is the text column, not the whole row).
  `ItemClick` fires only on a left press that lands on an entry, hover is carried by a hand cursor rather
  than a highlight colour, and `AutoHeight` only ever grows.
- **`FluentSparkline`, a mini trend plot.** Line, area or columns from any enumerable through
  `ItemsSource`, with a dotted `ValuePath` reading the number off each entry; an entry that yields no
  finite number is skipped on its own, so one bad row never tears the line. The axis follows the data
  until `Minimum` and `Maximum` pin it — which is what makes several sparklines in one column comparable,
  since points outside a pinned range are mapped outside the plot and clipped rather than clamped — and
  `AutoTrendColor` reads green / red / accent off last versus first.
- **`FluentEmptyState`, an empty-state placeholder.** A large glyph or bitmap, a title, a wrapped
  description and an action row that is simply the child controls, centered as a group on the box each
  child *really* occupies rather than its preferred size, because WinForms `AutoSize` only grows; a
  segment left empty collapses its whole row, and a disabled placeholder dims a bitmap through an alpha
  color matrix along with the text.
- **`FluentSkeleton`, a skeleton screen.** Lines, block or circle silhouettes with a highlight sweep that
  runs only while the control is visible, `Animate` is on and the operating system allows client-area
  animation, so a hidden or finished placeholder costs no repaints. The band is mapped to the whole
  control box, so skeletons placed side by side ride one wave instead of each flickering alone.
- **`FluentDateTimePicker`, a date and time field.** The flyout edits a draft: picking a day or spinning a
  column commits nothing, OK commits and raises `DateTimeSelected` exactly once, and cancelling or
  dismissing drops the draft whole. `MinDate` / `MaxDate` fold the day before the time of day,
  `MinuteIncrement` shapes only the columns and never rewrites a value you assign, Space / Enter / F4 /
  Down open the flyout, Esc drops it, and Delete / Backspace clear while it is shut.
- Three fixes that pixel assertions missed but a screenshot did not: `SymbolRegular` codepoints handed to
  the Segoe icon family came out as tofu boxes (the embedded Fluent System Icons font is the one that
  carries them, and three call sites used the wrong family); a timeline handed a height of zero stayed
  blank because its self-sizing hung off a paint frame an empty box never receives, so the growth now
  runs at collection and property change time; and a pending timeline node used a translucent near-white
  fill that is invisible on a card, so it carries an alt fill with a hairline ring instead.
- The toolbox manifest grows from 105 to 110 items; the Gallery demos all five on the date-time,
  collections, progress and widgets pages; a new `sync25` harness grades 63 rendered-pixel assertions and
  was red against the unfixed library before it went green; the Chinese manual gains five chapters with
  its English mirror held in structural parity; the Release build is clean on all nine target frameworks.

### 1.8.1

Rounds 23 and 24: two defects that only show up by looking at what is rendered, measured off pixels
rather than off layout numbers.

- **`FluentBadge` stops cutting its caption down to a strip of middle letters.** The pill was a fixed
  24x18 and the caption was drawn with a wrapping `StringFormat`, which GDI+ clips to the layout
  rectangle, so a word longer than the pill lost its ends. The pill now grows to the measured caption
  with 6 DIP of side padding and a 24x18 floor, re-measures when the content, the font or the theme
  changes, and gains `SizeToContent()` plus a `GetPreferredSize()` override; with `AutoSize` off it
  prints one ellipsised line instead of wrapping.
- **`FluentInfoBadge` agrees with its own documentation.** The constructor preset 16x16 while the
  documented dot and the `Value = 0` geometry are both 10x10, and the numeric width came from a
  digits-times-seven estimate. The dot is now the documented square and the pill is measured against
  the digits it prints (18x16 floor), both under DPI scaling.
- **`FluentGraphics.DrawGlyph` centres on the ink, not the cell.** It used to centre on the cell
  `MeasureString` reports, which carries the descent below the symbol, so every glyph rode up to
  1.5px high inside its box — the severity dots show it plainly. A glyph is now centred on the box it
  actually inks: one scratch render per symbol at a reference em, cached in em units. Worst-case
  offset is 0.5px across 100, 125, 150 and 200 percent instead of 1.5px, and it costs 0.23ms once per
  symbol (all 9,396 codepoints cold in 2.2s, warm in 98ms). This is the shared entry point for 54 call
  sites, so button icons, navigation items, expander chevrons, close boxes and title bar buttons are
  centred too.
- A new `audit24` harness grades rendered pixels for six glyphs at four scales and for the four
  InfoBar severities: `AUDIT24 FAIL 14` against 1.8.0, `AUDIT24 PASS` after the fix. The Chinese
  manual and its English mirror are updated in step, and the Release build is clean on all nine
  target frameworks.

### 1.8.0

The output of two self-audit rounds: more than thirty defect classes fixed, each one driven red by a
reflection harness before the fix and green after it (64 assertions in `audit21` plus 49 in `audit22`),
with the oracles themselves proven discriminating by reverting selected fixes and watching only the
matching checks go red.

- **Collection edits now reach the control**: the built-in `Items` of `FluentListBox`, the
  `FluentComboBox` family, `FluentCheckComboBox`, `FluentGridView`, `FluentTransfer`,
  `FluentButtonGroup` and `FluentPopup` is now a self-notifying `FluentItemList`. Per-item and bulk
  edits both report, a bulk edit reports once and repaints once, and a shortened list corrects the
  out-of-range selection and scroll offset. Those controls also gained a public `RefreshItems()`:
  assigning an outside list to `Items` cannot be observed, so call it after editing that list.
- **Several collection properties are now declared as notifying collections** (breaking):
  `FluentListView.Columns`, `FluentNavigationView.MenuItems` / `FooterMenuItems`,
  `FluentTabControl.TabPages`, `FluentBreadcrumbBar.Items`, `FluentTabView.Pages`,
  `FluentTreeGrid.Columns` / `RootNodes` / `Nodes` / `Cells`, `FluentTreeView.RootNodes` / `Nodes`,
  `FluentStepBar.Steps` / `Descriptions`. Their members stay compatible; only code that assigned one to
  a `List<T>` variable has to change.
- **Selection and event semantics**: an out-of-range index now selects nothing and no longer pushes the
  viewport away, re-clicking the selected row raises no `SelectedChanged` but still raises `Click`,
  deselecting the only row leaves nothing behind, and the Ctrl anchor lands on a row that stays selected;
  `FluentButtonGroup.ActiveIndices` and the list-box selection set return a snapshot instead of the live
  set; `FluentCheckComboBox` select-all / clear raise events only when something actually changed;
  closing a page in `FluentTabView` moves the selection and the visible page along with the list and
  clears both when the last page goes; removing a selected tree or tree-grid node clears the selection
  and reports it, and a node can no longer parent itself or one of its own ancestors.
- **Collapsing is not removal**: folding a parent in `FluentTreeView` / `FluentTreeGrid` keeps the hidden
  selection and returns to it on re-expand; only an actual removal clears it.
- **Pointer interaction**: a hidden `FluentCarousel` arrow no longer swallows the click and the slide
  animation now enters and leaves on the correct edges; `FluentCoverFlow` selects the tile it paints on
  top; `FluentCheckBox` and `FluentToggleSwitch` require both the press and the release inside the
  control; `FluentNumberBox` reads the field before stepping so an uncommitted edit is not discarded,
  refuses NaN for `Value` / `Minimum` / `Maximum`, and keeps the mouse capture while a spin button is
  held; `FluentRangeSlider` switches thumbs with **Space** instead of Tab (breaking behaviour change —
  Tab belongs back to the focus manager, which a control holding it traps keyboard users with no way out).
- **Title bar and window**: `SC_SIZE` was declared as `0xF120`, which is the restore command, so every
  resize drag restored the window instead; it is now `0xF000`. On a borderless window the resize band is
  evaluated before the caption buttons, so the right edge is no longer eaten by the close button, and a
  `Padding` write while maximized no longer drops the work-area inset, which is handed back as the caller
  left it on restore.
- **Toasts**: leaving a hovered card resumes only the time that was left, so brushing past it repeatedly
  cannot keep it on screen forever; the stack is anchored with the newest card against the corner growing
  upward, and the oldest cards that no longer fit are dismissed instead of parked off screen.
- **Painting and scrolling**: after the wheel moves a list, tree or tree grid, the hover highlight stays
  on the row under the cursor; the colour spectrum paints and picks in the same direction, so a click
  returns the colour of the pixel it landed on; `FluentPropertyGrid` arrow keys walk past category
  headers, `Right` reopens what `Left` closed, `SelectProperty` opens the collapsed category holding the
  property, and the scroll offset is clamped when the toolbar or help strip is shown or hidden;
  `FluentTypography` caps its font table at 128 least-recently-used entries without disposing an evicted
  font, and clamps a requested size into 1–1024pt so zero, negative and extreme values no longer throw.
- **Layout and resources**: `FluentFlexPanel` grows the scroll extent when children overflow, stretches a
  fill child across the line, and keeps the designed size of a re-added child; `FluentHoneycombPanel`
  recuts its cells when the orientation flips; a child the caller hid in `FluentElementGroup` or
  `FluentUniformGrid` stays hidden through a resize; `FluentExpander` makes room when expanding, takes
  the height back when collapsing, and never clips its header; `FluentClientAreaBorder` keeps the caller
  inset and releases the region handle it rounds the control with; the last row of `FluentCoverView`
  scrolls fully into view; `FluentScrollViewer` scrolls tall content and releases the viewport when its
  content is disposed; closing a `FluentFlyout` leaves the caller's content alive and the same flyout can
  be shown again; a repeated `FluentLoadingScreen` request no longer stacks a second overlay;
  `FluentContentDialog` lets the page hold the caret before it opens and takes the keyboard once it does;
  a NoActivate `FluentPopup` leaves the owner focused and stays inside the work area whether it is pushed
  against an edge, taller than the area, or wider than it.
- **Otherwise**: `FluentNotifyIcon` installs the new icon before dropping the old one, so the tray never
  flashes the stock application glyph, and `FluentCompareSlider` disposes a frame it cut when there is no
  window left to show it in.
- The Chinese manual and its English mirror are updated in step; the fifteen harnesses in
  `_test/sweep.sh` pass and the Release build is clean on all nine target frameworks.

### 1.7.1

- **Nine design defects recorded in the manual's notes are fixed**, all of them properties that looked
  settable but were ignored or never notified the control:
  - `FluentWatermark` renames its colour property to `WatermarkColor`, so it no longer competes with the
    inherited `Control.Color`; it stays empty until a theme supplies a value.
  - `FluentShield` routes the inherited `Text` into `Status`, and reading it returns the verdict segment;
    the property grid and serialization still speak only of `Status`.
  - `FluentGotoTop` swaps its glyph on a `Direction` change only while the icon is still one of the
    built-in arrows, so a customised icon survives.
  - `FluentTagContainer.Tags` becomes a read-only collection: a chip dropped into `Controls` is adopted,
    removing it from `Controls` leaves no dangling entry, `TagAdded` / `TagRemoved` fire exactly once, and
    no notification is raised while the container disposes.
  - `FluentButtonGroup` in Multiple mode moves `SelectedIndex` to the segment last switched on, falls back
    to a segment still active when that one is switched off, and raises `SelectedIndexChanged` for each.
  - `FluentStepBar.Steps` / `Descriptions` become a notifying collection, so an add, insert, remove or
    clear repaints without a manual `Invalidate`; a `StepIndex` past the last step paints the last step,
    and a step added later pulls the index back into range. Calling through a variable typed as
    `StringCollection` still reaches the base members and skips the repaint.
  - `FluentRibbon.CommandHeight` now bounds the command panel, and an item carrying a `Description`
    opens a hover tooltip that is disposed with the control.
  - `FluentCheckComboBox` tracks checks by object identity, so inserting in front, removing or
    reassigning `Items` no longer shifts a check onto the wrong item.
  - `FluentFlipClock` measures its digit ink off the composited card the way `FluentShield` does, so the
    digits stay readable in both themes instead of following the accent colour.
- **Three breaking API changes**: `FluentWatermark.Color` is now `WatermarkColor`;
  `FluentTagContainer.Tags` is a `ReadOnlyCollection<FluentTag>`, so use `AddTag` / `RemoveTag` to change
  the chips; `FluentStepBar.Steps` / `Descriptions` are declared as the notifying derived collection instead
  of `StringCollection`, and its members stay compatible with the old calls.
- The Chinese manual and its English mirror are updated across six category files; the Release build is
  clean on all nine target frameworks.

### 1.7.0

- **35 new controls**, closing the gaps that came up most often:
  - Input — `FluentSearchBar` (search modes and debounced raising), `FluentCheckComboBox` (drop-down with
    check boxes), `FluentPinBox` (masked pin field with a reveal latch), `FluentRangeSlider` (two thumbs on
    one track), `FluentTimeBar` (tick strip with selectable span)
  - Buttons and tags — `FluentButtonGroup` (single or multiple selection), `FluentProgressButton` (progress
    painted inside the button), `FluentShield`, `FluentGotoTop` (animated scroll-to-top), `FluentTag`,
    `FluentTagContainer` (row limit plus a `+N` overflow chip)
  - Layout panels — `FluentFlexPanel` (direction, justification, wrapping), `FluentRelativePanel` (chained
    relative constraints), `FluentCirclePanel`, `FluentHoneycombPanel`, `FluentWaterfallPanel`,
    `FluentElementGroup`, `FluentTransitioningContentControl` (animated page swap), `FluentWatermark`
  - Data — `FluentTransfer` (two columns with move buttons), `FluentPagination` (page buttons, summary,
    ellipsis folding), `FluentPropertyGrid` (reflection-driven grid honouring `Category`, `DisplayName`,
    `Description` and `ReadOnly`)
  - Time and media — `FluentClock`, `FluentFlipClock`, `FluentCalendarWithClock`, `FluentCarousel`,
    `FluentCoverFlow`, `FluentCoverView`, `FluentGifImage`, `FluentCompareSlider`, `FluentPreviewSlider`,
    `FluentChatBubble`
  - Commands and workflow — `FluentRibbon` (tabs, groups, large and small items), `FluentStepBar`,
    `FluentDrawer` (slides in from any edge)
- **Four new Gallery pages**: Input Plus, Media, Layout Plus and Action Plus — every new control has an
  interactive demo, and both themes were checked page by page through off-screen captures.
- **The toolbox manifest grows to 105 items** with a new "WinformUi 展示" category; the new controls sort
  their properties into Data / Appearance / Layout / Behavior / Fluent, and collection properties such as
  `FluentRibbon.Tabs` open the designer's collection editor.
- **The reference manual gains roughly 5,100 lines across both languages**: each new control gets a property
  table, an event table, enum member tables, a copy-ready example and notes, with the English file mirroring
  the Chinese one section by section.
- **Fixed along the way**: `FluentFlexPanel` advanced auto-sizing children along the X axis even with
  `Direction = Column`; the `+N` overflow chip in `FluentTagContainer` could be laid out past the row limit
  and clipped away; `FluentTimeBar` and `FluentCoverFlow` labels collided when spacing got tight (labels are
  now thinned or clipped to the pitch); `FluentPropertyGrid` still flipped a bool through the space bar or a
  name-cell click while `IsReadOnly` or the property's own `[ReadOnly]` was in effect; `FluentRibbon` wrote
  the raw collection index on selection, which picked the wrong page once a tab was hidden (both now use the
  visible-tab numbering); `FluentTransitioningContentControl` swapped without raising `TransitionCompleted`
  when a snapshot failed; `FluentCarousel.ItemClicked` was declared `EventHandler` but raised with
  `MouseEventArgs` (now `EventHandler<MouseEventArgs>`); and `FluentClock` / `FluentFlipClock` kept ticking
  once per second while hidden.
- Same nine target frameworks as 1.6.0 (`net46` ~ `net48` plus `net6.0-windows` ~ `net10.0-windows`), no
  breaking API changes.

### 1.6.0

- **Explicit assets for every framework**: the target list grows from four to nine — `net46` / `net461` /
  `net472` / `net48` plus `net6.0-windows` through `net10.0-windows`. Before, a .NET 7 or .NET 9 project
  landed on a neighbouring asset (and 4.6.2 ~ 4.7.1 on `net46`), which can surface NU1701 framework
  fallback; now every framework resolves to its exact match: 4.6.2 ~ 4.7.1 to `net461`, 4.8.1 to `net48`,
  .NET 7 / 9 to their own windows target. The library only branches on `#if NETFRAMEWORK`, so no code
  changed — the cost is package size, from about 9.9 MB to about 21 MB.
- Source is identical to 1.5.0.

### 1.5.0

- **Navigation parameters and page caching**: `FluentFrame.Navigate(pageType, parameter)` and the
  generic overloads put the navigation parameter into both the cache key and the history, so the same
  page type reached with different parameters keeps separate instances. New members: `CacheSize`
  (10 by default), `PageFactory` (`Func<Type, object, Control>`, used instead of the parameterless
  constructor), `CurrentPageType`, `CurrentParameter`, `CurrentCacheMode`.
  `FluentPage.NavigationCacheMode` takes `Disabled` / `Enabled` / `Required`, and pages can override
  `OnNavigatedTo` / `OnNavigatedFrom` to read `NavigationEventArgs` (`Mode` is `New` / `Back` /
  `Forward` / `Refresh`); any other control gets the same lifecycle by implementing `INavigationAware`.
- **NavigationView grouping**: `NavigationViewItemHeader` and `NavigationViewItemSeparator` derive
  from `NavigationViewItem` and can be mixed straight into `MenuItems` / `FooterMenuItems`. Neither
  can be selected and both are skipped by hit-testing; headers take no space in the compact pane.
  `NavigationViewItem.Tag` is now the navigation parameter, so one page type can be registered
  several times.
- **Taskbar progress**: new `FluentTaskbarProgress` component with `TaskbarProgressState`
  (`None` / `Indeterminate` / `Normal` / `Error` / `Paused`, values matching the shell's `TBPFLAG`)
  to draw determinate, indeterminate, paused and error progress on a form's taskbar button;
  `IsSupported` probes the OS and the component degrades silently when the shell interface is absent.
  The properties may be set from a worker thread — the shell call is marshalled onto the thread that
  owns the form.
- **Page background under the dark theme**: on a theme switch a `FluentPage` receives the notification
  before its host window repaints, so it blended the new token over the previous background and froze
  there — the dark `#282828` surface came out as `#C1C1C1`. The page now defers the recalculation until
  the notification round, window included, has finished, so navigated pages match the window background.

### 1.4.2

- Packaging metadata only, no code change: the package now declares its project
  URL and git repository, so the nuget.org page links back to the GitHub source.

### 1.4.1

- **DataGridView scrollbar ghosting**: scrolling with the mouse wheel over the grid body
  (rather than dragging the thumb) left the previous frame's thumb in the channel. A native
  scrollbar child window moves its thumb by blitting inside `SetScrollInfo`, which never
  sends `WM_PAINT` to the subclassed window procedure, and `RedrawWindow(RDW_UPDATENOW)`
  does not deliver one either — so the Fluent-drawn thumb stayed wherever it had been when
  the hook was installed. Repainting now goes through `InvalidateRect` + `UpdateWindow` and
  also runs after the `Scroll` event, so wheel scrolling, thumb dragging and theme switches
  are all clean.
- **Overflow when disabling text selection**: unchecking "允许选中" (`IsTextSelectionEnabled`)
  made the message gate call `WParam.ToInt32()` on every message. In a 64-bit process
  `WM_MOUSEACTIVATE` (parent HWND in wParam) and `WM_CTLCOLOR*` (HDC in wParam) exceed the
  Int32 range and threw `System.OverflowException`. The gate now masks the low word
  (`WParam.ToInt64() & 0xFFFF`) to read the key code or mouse-state flag; its behaviour is
  unchanged — turning it off collapses the current selection and blocks dragging,
  double-click word selection, Shift extension and Ctrl+A.

### 1.4.0

Added FluentIcon, FluentPictureBox, FluentToolStrip, FluentRichTextBox, FluentScrollBar,
FluentCodeBlock, FluentTabView, FluentNotifyIcon, FluentToast, FluentWrapPanel,
FluentUniformGrid, FluentGridView, FluentTreeGrid and FluentTitleBar; the Gallery gained
Widgets and Layout pages; the toolbox manifest and the Chinese/English reference manuals
were updated.

## Documentation

The full reference manual lives in [docs/](docs/) in Chinese, with an English mirror in
[docs/en/](docs/en/) that keeps the same chapter and section structure — see the
documentation index above.

## Build and packaging

```bash
# 构建(九个目标框架)
dotnet build WinformUi.slnx

# 生成 NuGet 包(输出 src/WinformUi/bin/Release/*.nupkg)
dotnet pack src/WinformUi/WinformUi.csproj -c Release
```

包内包含九个 TFM 的程序集、内嵌图标字体、XML 文档、本 README 与
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。

发布到 nuget.org(需要自己的账号与 API Key):

```bash
dotnet nuget push src/WinformUi/bin/Release/WinformUi.1.13.0.nupkg \
    --api-key <YOUR_API_KEY> --source https://api.nuget.org/v3/index.json
```

## 使用建议

- **DPI**:建议在应用 manifest 中声明 `PerMonitorV2` DPI 感知
  (可直接抄 [samples/WinformUi.Gallery/app.manifest](samples/WinformUi.Gallery/app.manifest)),
  多显示器混合缩放时保持清晰。
- **设计器**:控件均标注了设计器特性,可加入 VS 工具箱拖拽使用;
  包内 `tools/VisualStudioToolsManifest.xml` 让 VS2017+ 工具箱按
  "WinformUi 按钮 / 输入 / 导航 / 反馈 / 图表…" 十一个分类 tab 自动填充
  (需开启 工具→选项→Windows Forms 设计器→Automatically Populate Toolbox);
  主题在运行时由 `ApplicationThemeManager` 统一驱动。
- **混用原生控件**:原生 WinForms 控件放在 Fluent 窗体上时,主题切换会自动
  重绘整棵控件树;菜单 / 工具条换用 Fluent 渲染器即可统一风格。
- **自定义控件**:继承 `FluentControlBase` 或订阅 `ThemeSubscription`,
  从 `ApplicationThemeManager.Palette` 取色,即可自动跟随主题。

## 许可

本项目采用 [MIT 许可](LICENSE)。图标 glyph 索引等衍生材料的第三方许可声明见
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md),随包一并分发。
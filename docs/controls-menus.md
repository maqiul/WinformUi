# 菜单与工具栏渲染

本篇介绍 WinformUi 的菜单体系:`FluentMenuStrip`(菜单栏)、`FluentContextMenuStrip`(右键菜单)、`FluentToolStripRenderer`(Fluent 渲染器)、`FluentColorTable`(Fluent 配色表)和 `FluentRibbon`(选项卡式命令功能区)。均位于命名空间 `WinformUi.Controls`。核心思路是保留原生 `MenuStrip` / `ContextMenuStrip` / `ToolStrip` 的全部功能,只替换渲染层,因此也可以给既有原生控件直接换肤。示例代码省略 `using` 行,使用时请引入 `System`、`System.Drawing`、`System.Windows.Forms`、`WinformUi.Controls`、`WinformUi.Theming` 等命名空间。

## FluentMenuStrip

Fluent 菜单栏:透明底、悬停时显示圆角微填充的 `MenuStrip` 子类,适合放在 Mica 窗体顶部。

### 属性

无自己声明的新公开属性;继承 `MenuStrip` 的全部属性。构造函数已预设:`Renderer = new FluentToolStripRenderer()`、`BackColor = Color.Transparent`、`Font = FluentTypography.Body`、`Padding = new Padding(4, 2, 4, 2)`。

### 事件/方法

无自己声明的新公开事件或方法;菜单项仍使用标准 `ToolStripMenuItem`、`ToolStripSeparator` 等,事件用法与原生完全一致。

### 示例

```csharp
var menu = new FluentMenuStrip { Dock = DockStyle.Top };

var file = new ToolStripMenuItem("文件(&F)");
file.DropDownItems.Add(new ToolStripMenuItem("新建", null, (s, e) => Console.WriteLine("新建")));
file.DropDownItems.Add(new ToolStripMenuItem("打开..."));
file.DropDownItems.Add(new ToolStripSeparator());
file.DropDownItems.Add(new ToolStripMenuItem("退出", null, (s, e) => Close()));

var edit = new ToolStripMenuItem("编辑(&E)");
edit.DropDownItems.Add(new ToolStripMenuItem("剪切") { ShortcutKeys = Keys.Control | Keys.X });
edit.DropDownItems.Add(new ToolStripMenuItem("复制") { ShortcutKeys = Keys.Control | Keys.C });

var view = new ToolStripMenuItem("视图(&V)");
view.DropDownItems.Add(new ToolStripMenuItem("状态栏") { Checked = true, CheckOnClick = true });

menu.Items.AddRange(new ToolStripItem[] { file, edit, view });
Controls.Add(menu);
MainMenuStrip = menu;
```

### 备注

- 菜单栏本体透明,直接透出窗体背景(Mica 场景下由渲染器用 GDI+ 绘制顶层文字,避免 DWM 把 GDI 文字当成透明像素)。
- 下拉部分自动获得 Fluent 弹出层外观:不透明表面、描边、圆角悬停项。
- 需要把 Fluent 外观应用到窗体上所有原生工具栏时,见下文 `FluentToolStripRenderer` 的全局用法。

## FluentContextMenuStrip

Fluent 右键菜单:弹出层表面 + 圆角悬停项的 `ContextMenuStrip` 子类,打开时自动应用圆角 Region。

### 属性

无自己声明的新公开属性;继承 `ContextMenuStrip` 的全部属性。构造函数已预设:`Renderer = new FluentToolStripRenderer()`、`BackColor = Palette.AcrylicBackgroundFillDefault`、`Font = FluentTypography.Body`、`ShowImageMargin = false`、`Padding = new Padding(2)`,并挂接 `Opening` 事件刷新背景色与圆角。

### 事件/方法

无自己声明的新公开事件或方法;用法与原生 `ContextMenuStrip` 一致。

### 示例

```csharp
var ctxMenu = new FluentContextMenuStrip();
ctxMenu.Items.Add(new ToolStripMenuItem("刷新", null, (s, e) => Console.WriteLine("刷新")));
ctxMenu.Items.Add(new ToolStripMenuItem("重命名"));
ctxMenu.Items.Add(new ToolStripSeparator());

var sortMenu = new ToolStripMenuItem("排序方式");
sortMenu.DropDownItems.Add("名称");
sortMenu.DropDownItems.Add("修改日期");
sortMenu.DropDownItems.Add("大小");
ctxMenu.Items.Add(sortMenu);

ctxMenu.Items.Add(new ToolStripSeparator());
ctxMenu.Items.Add(new ToolStripMenuItem("删除"));

// 挂到任意控件(包括原生控件)上
var target = new Panel { Size = new Size(320, 90), BorderStyle = BorderStyle.FixedSingle };
target.ContextMenuStrip = ctxMenu;
Controls.Add(target);
```

### 备注

- 每次 `Opening` 都会按当前主题重取背景色并重建圆角 Region,主题切换后无需重建菜单。
- 默认关闭图标边距(`ShowImageMargin = false`),需要显示图标列时可自行改回 true。

## FluentToolStripRenderer

Fluent 工具栏渲染器:继承 `ToolStripProfessionalRenderer`,产出圆角悬停填充、主题化文字/箭头/分隔线的菜单外观;构造时自动使用 `FluentColorTable`,并设 `RoundedEdges = false`。

### 属性

无自己声明的新公开属性;继承 `ToolStripProfessionalRenderer` 的属性(如 `RoundedEdges`、`ColorTable`)。

### 事件/方法

无自己声明的新公开事件或方法;通过重写 `OnRender*` 系列受保护方法实现外观:

- 菜单项背景:悬停/按下时绘制内缩 2px 的圆角填充;MenuStrip 顶层项按窗体有效背景合成,下拉项按弹出层表面合成。
- 文字:启用项用主文本色、禁用项用禁用色;MenuStrip 顶层文字用 GDI+ 绘制(兼容 Mica),下拉文字用原生 GDI。
- 分隔线:两端内缩 8px 的主题色细线;箭头用次级文本色。
- MenuStrip 本体不画背景与边框(保持透明);其他 ToolStrip 画弹出层背景 + 描边。

### 示例

给原生 `MenuStrip` / `ToolStrip` / `ContextMenuStrip` 换 Fluent 渲染器有两种方式:

```csharp
// 方式一:逐个控件替换(只影响该控件及其下拉)
var nativeMenu = new MenuStrip();
nativeMenu.Renderer = new FluentToolStripRenderer();

var nativeToolStrip = new ToolStrip();
nativeToolStrip.Renderer = new FluentToolStripRenderer();

var nativeContext = new ContextMenuStrip();
nativeContext.Renderer = new FluentToolStripRenderer();
```

```csharp
// 方式二:全局替换,应用内所有 ToolStrip 系控件(含设计器拖出的)统一换肤
// 建议在 Program.Main 中、创建任何窗体之前设置
ToolStripManager.Renderer = new FluentToolStripRenderer();
```

### 备注

- 全局方式最省事,但设计器生成的 `MenuStrip` 若在属性里显式设置了 Renderer,会覆盖全局值,需删掉该行。
- 渲染器实时读取 `ApplicationThemeManager.Palette`,主题切换后重绘即生效,无需更换实例。
- 给原生控件换渲染器只改变外观;要获得透明菜单栏效果,还需把 `MenuStrip.BackColor` 设为 `Color.Transparent`(参考 `FluentMenuStrip` 的预设)。

## FluentColorTable

Fluent 配色表:继承 `ProfessionalColorTable`,把菜单/工具栏的各颜色槽位映射到 Fluent 主题令牌,供 `FluentToolStripRenderer` 使用,也可单独配给其他 Professional 渲染器。

### 属性

全部为重写的只读颜色属性,实时取自当前主题调色板(`P = ApplicationThemeManager.Palette`;Surface = `P.AcrylicBackgroundFillDefault`,Hover = SubtleFillSecondary 与 Surface 合成,Pressed = SubtleFillTertiary 与 Surface 合成):

| 属性 | 类型 | 返回值 | 说明 |
| --- | --- | --- | --- |
| MenuBorder | Color | P.SurfaceStrokeFlyout | 下拉菜单边框。 |
| MenuItemBorder | Color | Transparent | 菜单项边框(隐藏)。 |
| MenuItemSelected / MenuItemSelectedGradientBegin / MenuItemSelectedGradientEnd | Color | Hover | 悬停菜单项填充。 |
| MenuItemPressedGradientBegin / Middle / End | Color | Pressed | 按下菜单项填充。 |
| MenuStripGradientBegin / End | Color | Transparent | 菜单栏本体透明。 |
| ToolStripBorder | Color | Transparent | 工具栏边框(由渲染器另画)。 |
| ToolStripGradientBegin / Middle / End | Color | Transparent | 工具栏渐变(隐藏)。 |
| ToolStripDropDownBackground | Color | Surface | 下拉背景。 |
| ImageMarginGradientBegin / Middle / End | Color | Surface | 图标边距列背景。 |
| SeparatorDark | Color | DividerStrokeDefault 与 Surface 合成 | 分隔线。 |
| SeparatorLight | Color | Transparent | 分隔线亮边(隐藏)。 |
| CheckBackground | Color | P.SystemAccentColorPrimary | 勾选标记背景。 |
| CheckPressedBackground / CheckSelectedBackground | Color | P.AccentFillSecondary | 勾选标记按下/悬停背景。 |
| ButtonSelectedBorder | Color | Transparent | 工具栏按钮悬停边框(隐藏)。 |
| ButtonSelectedHighlight / ButtonSelectedGradientBegin / Middle / End | Color | Hover | 工具栏按钮悬停填充。 |
| ButtonPressedGradientBegin / Middle / End | Color | Pressed | 工具栏按钮按下填充。 |
| OverflowButtonGradientBegin / Middle / End | Color | Transparent | 溢出按钮渐变(隐藏)。 |

### 事件/方法

无自己声明的公开事件或方法。

### 示例

```csharp
// 通常无需直接使用:FluentToolStripRenderer 构造时已内置
var renderer = new FluentToolStripRenderer();

// 也可以把 Fluent 配色单独配给原生 Professional 渲染器
var toolStrip = new ToolStrip();
toolStrip.Renderer = new ToolStripProfessionalRenderer(new FluentColorTable());
Controls.Add(toolStrip);
```

### 备注

- 所有属性都是动态计算(每次读取都取当前调色板),因此浅色/深色切换即时生效。
- 半透明令牌已预先与弹出层表面合成为不透明色,避免 GDI 绘制出现 alpha 问题。

## FluentRibbon

Fluent 风格功能区:顶部一排选项卡标题,下方是一块自绘的命令面板,命令按组分块、组间用细分隔线分开、组底部居中显示组标题。适合把窗体的主要命令按场景分页集中放置(编辑器、工具类主界面)。与上面三个类型的"原生 ToolStrip 换渲染器"路线完全不同:`FluentRibbon` 整块由单个控件自绘,选项卡、组、命令都不是 `Control`,不产生子句柄,上百条命令依然只是一个窗口、一次绘制。

### 结构

对象分四层,除 `FluentRibbon` 本身是控件外其余都是普通类,且构造函数为 `internal`——只能由上一层集合的便捷方法创建,不能自己 `new`:

```text
FluentRibbon
└── Tabs  : FluentRibbonTabCollection    -> FluentRibbonTab
    └── Groups : FluentRibbonGroupCollection -> FluentRibbonGroup
        └── Items : FluentRibbonItemCollection -> FluentRibbonItem
```

三个集合都继承 `System.Collections.CollectionBase`,因此具备 `Count`、`Clear`、`foreach` 遍历能力,索引器返回强类型元素。把组加到某个选项卡、把选项卡加到功能区时,集合会自动回写父级引用并触发重绘;从中间加入(`Insert`)或替换(`this[i] = ...`)同样会重新绑定,因此绑定关系不需要手工维护。

### 属性(FluentRibbon)

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Tabs | FluentRibbonTabCollection | 空集合 | 只读,标题条上的选项卡;往它 `Add` 即可建页。类上标注 `[DefaultProperty("Tabs")]`。集合上的增删改(含 `Clear` 与索引器赋值)都会自动重绘,当前页被删掉时选中随即回落到剩余页或 -1。 |
| SelectedIndex | int | -1 | 当前显示的选项卡序号;负数收敛为 -1,超过范围收敛为最后一项。功能区没有任何可见选项卡时为 -1。见备注中的索引语义。 |
| SelectedTab | FluentRibbonTab | null(空功能区) | 只读,当前显示的选项卡。 |
| CommandHeight | int | 92 | 赋值时钳制为不小于 40,是命令面板想要的行高;面板最终取它与控件剩余高度的较小值,见备注。 |
| ShowScrollButtons | bool | true | 组超出面板宽度时是否提供左右翻滚箭头,同时决定鼠标滚轮能否横向滚动;置为 false 时命令面板的横向滚动位置回到起点。 |
| StatusText | string | "" | 底边一条 20 像素高(随 DPI 缩放)状态栏的文字;为空则整条不绘制,面板高度相应变大。 |

其余继承自 `FluentControlBase`(即 `Control`)。构造函数预设:`Size = new Size(720, 124)`(32 标题条 + 92 面板)、`MinimumSize = new Size(160, 40)`、可获焦(`TabStop` 为基类默认的 true)。类上标注 `[DefaultEvent("ItemClicked")]`。

### 属性(FluentRibbonTab / FluentRibbonGroup)

`FluentRibbonTab`:

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | "" | 标题条上的选项卡文字;选中项用加粗字重与强调色绘制。 |
| Image | Image | null | 标题文字左侧的图标,绘制在 18×18(随 DPI 缩放)的方框内;为 null 时不预留图标位。 |
| Visible | bool | true | 是否提供该选项卡;置 false 后从标题条消失,且不占用 `SelectedIndex` 的可见序号空间。 |
| IsSelected | bool | false | 只读(内部写),标记当前页,由控件维护。 |
| Groups | FluentRibbonGroupCollection | 空集合 | 只读,该页上的组;整组的增删与 `Clear` 同样自动重绘功能区。 |

`FluentRibbonGroup`:

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | "" | 组底部居中的标题(Caption 字号、次级文本色);为空则不占标题行以外的绘制。 |
| Visible | bool | true | 是否参与布局;false 的组既不绘制也不计入滚动宽度。 |
| Items | FluentRibbonItemCollection | 空集合 | 只读,该组的命令列表,顺序即绘制顺序;增删条目与 `Clear` 都会自动重绘,不必手动调用控件的 Invalidate。 |

### 属性(FluentRibbonItem)

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | "" | 标题文字。大磁贴画在图标下方(单行,超出用省略号),小项画在图标右侧(单行,省略号截断)。 |
| Image | Image | null | 图标。大磁贴内缩放到 30×30,小项内缩放到 16×16;为 null 时绘制占位图形(磁贴为圆角方框描边,小项为实心圆角方块)。 |
| Large | bool | true | true 走"大磁贴"列(独占一个横向槽位、图标在上),false 走"堆叠行"列(图标在左、三个一行)。 |
| Kind | FluentRibbonItemKind | Button | 绘制与交互类型,见下表。 |
| Enabled | bool | true | false 时文字/图标转禁用色、背景画禁用填充,点击被忽略。 |
| Checked | bool | false | 锁定状态,仅对 `Kind = Toggle` 有意义;勾选时底衬用 `AccentFillSecondary`,小项再叠一圈强调色描边。 |
| Description | string | "" | 悬停说明文本;命令面板上的按钮停稳约 0.4 秒后浮出 ToolTip,详见备注。 |
| Tag | object | null | 自由负载,用于把命令映射回业务对象。 |

`FluentRibbonItemKind` 枚举(定义于 `WinformUi.Controls`):

| 成员 | 含义 |
| --- | --- |
| Button | 普通按钮命令:悬停/按下画圆角微填充,点击后不保留状态。 |
| Toggle | 可锁定命令:点击时控件自动翻转 `Checked`,并持续绘制选中底衬。 |
| Separator | 分隔线:画一条竖向细线,只占 8 像素(随 DPI 缩放)宽度,无文字、无图标、不可点击。 |

### 集合方法

| 方法 | 返回 | 说明 |
| --- | --- | --- |
| `Tabs.Add(string text)` | FluentRibbonTab | 追加一个选项卡并返回它。 |
| `Tabs.Add(FluentRibbonTab tab)` / `Insert` / `Remove` / `IndexOf` / `this[i]` | — | 集合的标准增删查;`Add(FluentRibbonTab)` 返回索引。 |
| `tab.AddGroup(string title)` | FluentRibbonGroup | 等价于 `tab.Groups.Add(title)`,追加一个带标题的组。 |
| `tab.Groups.Add(string title)` | FluentRibbonGroup | 追加一个组并返回它。 |
| `items.Add(string text, Image image)` | FluentRibbonItem | 追加一个**大磁贴**命令(`Large = true`)。 |
| `items.AddSmall(string text, Image image)` | FluentRibbonItem | 追加一个**堆叠小项**命令(`Large = false`)。 |
| `items.AddSeparator()` | FluentRibbonItem | 追加一条分隔线(`Kind = Separator`、`Large = false`)。 |
| `items.Add(FluentRibbonItem item)` / `Insert` / `Remove` / `Contains` / `IndexOf` / `this[i]` | — | 标准增删查;`Add(FluentRibbonItem)` 返回索引。 |

`FluentRibbonItem`、`FluentRibbonGroup`、`FluentRibbonTab` 都带 `[TypeConverter(ExpandableObjectConverter)]` 与 `Category`/`DefaultValue` 标注,可在设计器属性窗口里展开编辑;`Items`、`Groups`、`Tabs` 标注为 `Content`,子对象随窗体序列化。

### 事件

| 事件 | 委托类型 | 说明 |
| --- | --- | --- |
| ItemClicked | `EventHandler<FluentRibbonItemEventArgs>` | 命令被激活(左键在同一个项上按下并抬起)后触发。禁用项与分隔线不会触发。 |
| SelectedTabChanged | `EventHandler` | 显示的选项卡发生变化后触发;仅在序号真的改变时触发。 |
| item.Click( FluentRibbonItem 上) | `EventHandler` | 单条命令自己的激活事件,先于 `ItemClicked` 触发。 |

`FluentRibbonItemEventArgs` 只有一个只读属性 `Item`(`FluentRibbonItem`),即被激活的命令;读 `Item.Text`、`Item.Tag`、`Item.Checked` 即可分流业务。`Toggle` 项的 `Checked` 在触发这两个事件**之前**已经翻转完毕。

### 方法

| 方法 | 说明 |
| --- | --- |
| `void SelectTab(FluentRibbonTab tab)` | 显示指定选项卡;该选项卡不属于本功能区时静默忽略。 |
| `void SelectNext(int step)` | 相对当前可见页移动若干步并在首尾之间回环;空功能区直接返回。 |

键盘:控件获焦后 `Left`/`Right` 逐页移动(回环),`Home`/`End` 跳到首/末页。命令项本身不支持键盘激活。

### 排版规则

所有常量都按控件 DPI 缩放(`Scale()`),下面给的是 96 DPI 原始值。

- 标题条高 32,选项卡最小宽 44、内边距 24,选中项底部画一条 3 像素高的强调色圆角标记。
- 组左右各 8 像素内边距,组之间画一条 `ControlStrokeTertiary` 竖线,组底部标题行高 18。
- 大磁贴宽度 = `max(54, 文字宽度 + 10)`,即磁贴会随标题变长而加宽;图标 30×30 居中在上,标题在下。
- 小项行高 = `max(26, (可用高度 - 2) / 3)`,同一列的**列宽**取该组所有小项中最宽者(`文字宽度 + 40`);每列最多 3 行,第 4 个小项起另起一列,列间留 2 像素。
- 分隔线只占 8 像素,不影响大小项的分列。
- 一个组内大项与小项按加入顺序混排:小项堆成列,后续大项排在这列的右侧。
- 组的总宽 = 分隔线宽度 + 大项宽度之和 + 小项列数 × 列宽(+ 列间距);超出面板可视宽度后,右下方出现左右箭头,滚轮同样横向滚动,单次滚动量为 `max(120, 可视宽度 / 2)`。箭头与滚轮是仅有的两个横向滚动入口,都由 `ShowScrollButtons` 控制。

### 示例

```csharp
var ribbon = new FluentRibbon { Dock = DockStyle.Top, Height = 148, StatusText = "就绪" };

// 选项卡 -> 组 -> 命令,逐层用便捷方法创建
FluentRibbonTab home = ribbon.Tabs.Add("开始");
home.Image = Properties.Resources.Home;                     // 标题左侧 18x18

FluentRibbonGroup file = home.AddGroup("文件");
file.Items.Add("新建", Properties.Resources.New);            // 大磁贴
file.Items.Add("打开", Properties.Resources.Open);
file.Items.AddSeparator();                                  // 分隔线
file.Items.AddSmall("保存", Properties.Resources.Save);      // 堆叠小项
file.Items.AddSmall("打印", Properties.Resources.Print);

FluentRibbonGroup edit = home.AddGroup("编辑");
edit.Items.AddSmall("剪切", Properties.Resources.Cut);
edit.Items.AddSmall("复制", Properties.Resources.Copy);
edit.Items.AddSmall("粘贴", Properties.Resources.Paste);
edit.Items.AddSmall("撤销", Properties.Resources.Undo);      // 第 4 个起另起一列

// 有开/关语义的命令用 Toggle,Checked 由控件在点击时自动翻转
FluentRibbonItem bold = edit.Items.AddSmall("加粗", Properties.Resources.Bold);
bold.Kind = FluentRibbonItemKind.Toggle;

FluentRibbonTab view = ribbon.Tabs.Add("视图");
view.AddGroup("缩放").Items.Add("放大", Properties.Resources.ZoomIn);
view.Groups.Add("布局").Items.AddSmall("窗格", null);         // Image 为空画占位图形

FluentRibbonItem offline = file.Items.AddSmall("离线", null);
offline.Enabled = false;                                    // 置灰且忽略点击

ribbon.ItemClicked += (s, e) =>
{
    ribbon.StatusText = "命令: " + e.Item.Text + (e.Item.Checked ? " (已锁定)" : "");
};
ribbon.SelectedTabChanged += (s, e) => Console.WriteLine("选项卡: " + ribbon.SelectedTab.Text);

Controls.Add(ribbon);
ribbon.SelectedIndex = 0;   // 新建后没有任何页被选中(-1),需要显式指定首页
```

### 备注

- 空的功能区不显示任何页面,`SelectedIndex` 为 -1;加完第一张选项卡后请显式设置 `SelectedIndex = 0` 或调用 `SelectTab`,否则面板是空的。
- `SelectedIndex` 始终按**可见选项卡**编号:隐藏的选项卡不占位,`Tabs` 集合里的位置和 `SelectedIndex` 可以不同。要让某页显示出来,直接给它 `SelectedIndex`(0 起,超出可见范围会收敛到最后一个可见页)或把选项卡对象交给 `SelectTab`;`SelectTab` 对隐藏页与不属于本功能区的页都静默忽略。
- 面板高度取 `min(CommandHeight, 控件实际剩余高度)`:改 `CommandHeight` 会把面板压矮(例如 60 让按钮更紧凑),但控件本身不够高时不会溢出,想要更高的面板仍需加大 `Height`(或 `Dock`)。
- 命中的项矩形在绘制阶段才生成:从未绘制过(控件未创建句柄/不可见)时点击不会触发事件;同理,组或项的属性改动只会触发整块重绘,没有增量布局。
- 只有左键能激活命令,且必须**在同一个项上**抬起;按下后移开再抬起不算激活。
- 命令项的 `Description` 通过内建 `ToolTip` 展示:鼠标停在面板按钮上约 0.4 秒浮出,移开或按钮画到边界外即隐藏;控件释放时一并销毁。没有填 `Description` 的按钮不会弹出提示。
- 图标会被直接拉伸到固定方框(30/16/18 像素),请提供正方形且不小于该尺寸的位图;功能区不做 DPI 位图换源,只提供高分辨率源图即可。
- 主题色全部取自 `ApplicationThemeManager.Palette`,切换 `ApplicationThemeManager.Apply(ApplicationTheme.Light|Dark)` 后重绘即生效,无需重建命令列表。
- 该控件自己处理鼠标与键盘,内部不创建任何子控件;若需要真正把按钮宿主进来(例如内嵌输入框),`FluentRibbon` 不适用,应改用 `FluentToolStrip` 系或自绘面板。
- 尺寸计算全部来自上文的常量与文字测量(槽位宽度按 `TextRenderer.MeasureText` + `FluentTypography.Body`(强调项用 `BodyStrong`)量出,绘制标题时才换用 `Caption`),与库内布局面板使用的子控件尺寸缓存机制无关——功能区没有子控件可缓存,宽度完全由标题文字长度决定。
- 当前显示的选项卡被隐藏、命令区自动切到其他页时,会照常触发 `SelectedTabChanged`,订阅者不会漏掉这次被动切换。
- 把 `ShowScrollButtons` 由 true 改为 false 会连带取消箭头与滚轮这两个唯一的滚动入口,因此命令面板的横向滚动位置立即复位到起点,先前被滚出左侧的分组重新可见;切回 true 后从起点开始滚动。切换选项卡同样会把滚动位置归零。
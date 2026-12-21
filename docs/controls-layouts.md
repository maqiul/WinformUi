# 布局与窗口控件参考

本文档覆盖 WinformUi 中布局与窗口相关的十五个类型:`FluentTabView`(含页签类 `FluentTabViewPage`)、`FluentGridView`、`FluentTreeGrid`(含 `FluentTreeGridColumn` / `FluentTreeGridNode`)、`FluentWrapPanel`、`FluentFlexPanel`、`FluentRelativePanel`、`FluentCirclePanel`、`FluentHoneycombPanel`、`FluentWaterfallPanel`、`FluentElementGroup`、`FluentUniformGrid`、`FluentTransitioningContentControl`、`FluentTitleBar`、`FluentClientAreaBorder`、`FluentWatermark`。全部位于命名空间 `WinformUi.Controls`,其中继承 `FluentControlBase` 的控件随 `ApplicationThemeManager` 的主题自动换肤,布局面板与内容容器也会订阅主题变化重绘背景。属性、事件与默认值均以源码为准;为节省篇幅,示例片段省略 `using` 行(需自行引入 `System`、`System.Drawing`、`System.Windows.Forms`、`WinformUi.Controls` 等命名空间)。

## FluentTabView

浏览器风格的页签容器:每个页签是一个可携带图标、可关闭的圆角标签,选中页签顶部有强调色横条;标签行放不下时自动换行,支持鼠标拖动重排、悬停显示关闭按钮、可选的"新建标签"按钮,页签内容为真实子控件容器(与 TabControl 用法一致)。默认尺寸 400×240。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Pages | FluentTabViewPageCollection | 空集合 | 页签页面集合(内容属性,设计器可直接编辑);对它的增删改会自动挂接/摘除页面子控件,设计器的集合编辑器与代码走同一条路径。只有 CloseTab 会触发可取消的 TabClosing 事件,从集合里移除不触发。 |
| SelectedIndex | int | -1 | 当前选中页签索引;越界或 -1 视为无选中;赋值触发 SelectedIndexChanged。 |
| SelectedPage | FluentTabViewPage | null | 选中页面对象;为 Browsable(false),赋值等价于按 IndexOf 设置 SelectedIndex。 |
| CanReorderTabs | bool | true | 是否允许按住标签拖动重排(拖动距离超过系统 DragSize 后激活)。 |
| CanAddTabs | bool | true | 是否在标签行右侧绘制"+"按钮,点击调用 AddTab() 新建默认页签。 |
| TabHeight | int | 36 | 标签行高度(DIP,内部按 DPI 缩放);赋值钳制到不小于 24。 |

页签类 `FluentTabViewPage`(继承 Panel):

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | "Tab" | 页签标题;修改后自动重排标签行。继承自 Panel。 |
| Icon | SymbolRegular | SymbolRegular.Empty | 页签左侧 16px 图标;Empty 不绘制。 |
| IsClosable | bool | true | 是否在页签右侧绘制关闭按钮(悬停/按下时出现圆角底)。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| SelectedIndexChanged | 选中页签变化时触发(点击、键盘、代码赋值)。 |
| TabAdding | AddTab 前触发,参数 TabViewTabAddingEventArgs 携带 Page;置 Cancel = true 可取消添加,也可在处理器里替换/补上 Page(未传页面时控件会自建默认页签)。AddPage 不触发此事件。 |
| TabClosing | 点击关闭按钮或调用 CloseTab 时触发,参数 TabViewTabClosingEventArgs 携带 Page;置 Cancel = true 可阻止关闭(CloseTab 返回 false)。 |

另提供方法:`AddTab(page = null, title = null)` 走 TabAdding 流程并选中新页签,返回添加的页面(被取消时为 null);`AddPage(page, title = null)` 直接注册页面、绕过 TabAdding,若当前无选中则选中它;`CloseTab(page)` 走 TabClosing 流程,返回是否真正关闭。

### 示例

```csharp
var tabs = new FluentTabView { Dock = DockStyle.Fill };

// 方式一:AddTab 一步创建并选中
var home = tabs.AddTab(title: "首页");
home.Icon = SymbolRegular.Home24;
var label = new FluentLabel { Text = "Home", AutoSize = true, Location = new Point(16, 16) };
home.Controls.Add(label);

// 方式二:先构造页面再注册
var settingsPage = new FluentTabViewPage
{
    Text = "设置",
    Icon = SymbolRegular.Settings24,
    IsClosable = false
};
tabs.AddPage(settingsPage);

// 拦截关闭:未保存时禁止关掉"设置"页
bool unsavedChanges = true;
tabs.TabClosing += (s, e) =>
{
    if (e.Page == settingsPage && unsavedChanges)
        e.Cancel = true;
};

// 点"+"按钮时自定义新页签
tabs.TabAdding += (s, e) =>
{
    e.Page = e.Page ?? new FluentTabViewPage();
    if (e.Page != null)
        e.Page.Text = "标签 " + (tabs.Pages.Count + 1);
};

Controls.Add(tabs);
```

### 备注

- 标签文本按 FluentTypography.Body 测量,最小宽度 48px(DIP);行尾放不下自动换到下一行,标签行数随内容增长,内容区紧贴标签条底部并绘制下缘圆角的 1px 分隔边框。
- 键盘 Left/Right 在相邻页签间切换(仅当焦点在 FluentTabView 自身而非子控件时);点击标签即选中,按住标签横向拖动可重排(CanReorderTabs)。
- 按下标签或右侧"+"按钮时控件会接管鼠标捕获,因此重排可以把指针拖出标签条甚至拖出窗口;正常松手与捕获被系统拿走(Alt+Tab、途中弹出模态窗、在别的窗口上松开按键)都会干净收尾:按下态、重排意图和进行中的重排一并清掉,标签不会继续跟着没有按下按键的指针跑。
- CanAddTabs 开启时右侧固定预留 "+" 按钮区域;点击"+"触发的 AddTab 会先抛 TabAdding,可在该事件里 Cancel 或替换页面。
- 所有尺寸均经控件的 Scale 方法按 DPI 缩放,高 DPI 下无需手工调整。
- 主题切换时页面背景被设为透明以透出容器底色,不要在页面上重设 BackColor 依赖固定颜色。
- 若把 FluentTabView 与其他控件一起用 Dock 布局,注意 WinForms 的 Dock 次序规则:先加的控件更靠边缘。
- `Pages` 的类型是 `FluentTabViewPageCollection`(继承 `Collection<FluentTabViewPage>` 并重新实现非泛型 `IList`):对它的 `Add`/`Insert`/索引赋值/`Remove`/`Clear` 都会同步子控件关系——加入即成为 `FluentTabView` 的子控件并隐藏(被选中时才显示),移除即脱离父容器并修正选中项;设计器的集合编辑器走同一条路径。已有的 `tabs.Pages.Add(page)`、`Pages[i]`、`Pages.Count` 写法无需改动,但 `Pages.Remove`/`Pages.Clear` 是直接移除,不触发可取消的 `TabClosing`,需要拦截关闭请走 `CloseTab`。

## FluentGridView

虚拟化磁贴视图:等大圆角卡片按列自动换行排布,只绘制可见行;单击选中(选中卡片带 2px 强调色描边),滚轮整行滚动,支持方向键导航,数据绑定模型与 FluentListBox 完全一致(IList / BindingSource / DataTable 等)。默认尺寸 320×220。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | IList | 空的 FluentItemList | 未绑定模式的数据项;自带的列表会自报修改,运行时加删改磁贴立即重绘并校对选中。整体替换会清空选择并复位滚动。已设置 DataSource 时读取或赋值 Items 抛 InvalidOperationException。Browsable(false),设计器属性窗格不显示。 |
| DataSource | object | null | 数据源:IList、IListSource、IEnumerable、DataTable、BindingSource 等,解析方式与 FluentListBox 相同(经 BindingContext/CurrencyManager)。 |
| DataMember | string | "" | 绑定 DataSet 时的表名。 |
| DisplayMember | string | "" | 用作卡片标题的项属性名;为空时 ToString()。 |
| ValueMember | string | "" | 用作 SelectedValue 的项属性名。 |
| SelectedValue | object | null | 选中项的 ValueMember 值;赋值按值定位选中项(遍历查找);赋 null 或匹配不到任何项的值会清空选中并触发 SelectedIndexChanged。 |
| TextSelector | Func&lt;object, string&gt; | null | 自定义标题提取函数;优先于 DisplayMember,为 null 时走绑定文本/ToString。 |
| IconSelector | Func&lt;object, SymbolRegular&gt; | null | 每项上方绘制的 16px 图标;为 null 或返回 Empty 时不绘制。 |
| TileSize | Size | 88, 88 | 磁贴尺寸(DIP);宽高分别钳制到不小于 24。StretchTiles 为 true 时仅宽度作为列数计算基准。 |
| Spacing | int | 6 | 磁贴间距及四边留白(DIP);不小于 0。 |
| StretchTiles | bool | true | 是否把整行宽度平分给磁贴(否则保持 TileSize 固定宽度)。 |
| SelectedIndex | int | -1 | 选中项索引;越界视为 -1;赋值会自动滚动到可见并同步绑定位置,触发 SelectedIndexChanged。 |
| SelectedItem | object | null | 选中项对象;赋值按 IndexOf 定位,未找到时不变。 |

卡片点击参数类 `FluentGridViewItemClickEventArgs` 携带 `Index`(int)与 `Item`(object)。

### 事件

| 事件 | 说明 |
| --- | --- |
| SelectedIndexChanged | 选择变化时触发:点击、键盘导航或代码赋值。 |
| ItemClicked | 鼠标左键在磁贴上按下并抬起于同一磁贴时触发(在 SelectedIndexChanged 之后)。 |

另提供方法 `RefreshItems()`:绑定列表被原地修改后重新解析绑定并刷新。

### 示例

```csharp
var grid = new FluentGridView { Size = new Size(360, 260) };
grid.Items.Add("Azure");
grid.Items.Add("Bing");
grid.Items.Add("Copilot");
grid.Items.Add("Edge");
grid.Items.Add("GitHub");
grid.Items.Add("Windows");
grid.IconSelector = item => SymbolRegular.Home24;
grid.SelectedIndexChanged += (s, e) =>
    Console.WriteLine("selected: " + grid.SelectedItem);
grid.ItemClicked += (s, e) =>
    Console.WriteLine("clicked #" + e.Index);

// 绑定自定义对象(App 为在窗体外声明的普通类:
// class App { public string Name { get; set; } public string Id { get; set; } })
var apps = new List<App> { new App { Name = "邮件", Id = "mail" } };
var bound = new FluentGridView
{
    Size = new Size(360, 260),
    TileSize = new Size(110, 96),
    DisplayMember = "Name",
    ValueMember = "Id",
    DataSource = new BindingSource { DataSource = apps }
};
string id = (string)bound.SelectedValue;

Controls.Add(grid);
Controls.Add(bound);
```

### 备注

- 仅绘制可见行(按滚动位置计算首末行),大量条目时绘制开销与可见区成正比;数据项多时优先用它而不是 FluentWrapPanel。
- 键盘:Left/Right 相邻项、Up/Down 上下同列、Home/End 首末项,选中项自动滚动到可见区;滚动只靠滚轮,不绘制滚动条,每次滚轮一格一行(按 Delta/120 计行)。
- 选中卡片为 ControlFillSecondary 底 + 2px 强调色圆角描边,悬停有轻微底色变化;自定义卡片内容可重写受保护的 `PaintTile(Graphics, int, RectangleF)`。
- 设计器智能标记与 FluentListBox 同款:选中控件点右上角箭头即可切换"使用数据绑定项",未绑定时打开 Items 字符串集合编辑器,绑定时候选数据源下拉与 DataMember/DisplayMember/ValueMember 直填项都可点。
- Items、TextSelector、IconSelector、SelectedValue、SelectedItem 标记了 Browsable(false),仅供代码使用;设计器数据绑定走 DataSource/DisplayMember/ValueMember。同一数据源的多个列表控件经 CurrencyManager 同步选中位置。
- 全部布局尺寸(TileSize、Spacing)按 DPI Scale 后参与列数计算,高 DPI 下列数会自动适配。
- 改 `TileSize`、`Spacing`、`StretchTiles` 或 DPI 环境都会让缓存的布局度量立即失效:列数与单元格尺寸按新值重算,前三者还会把滚动位置夹回新范围,因此赋值后就能看到重新排布,不必再靠改控件尺寸或换数据触发。
- 选中变化一律经属性路径通知:绑定列表原地收缩使当前选中索引越界时会被夹回新范围,赋 null 或匹配不到的值时清空选中,两种情况都沿 SelectedIndex 触发一次 SelectedIndexChanged,不会静默保留旧行。
- 自带的 `Items` 是 `FluentItemList`:逐项增删改、索引器赋值与 `AddRange` 等批量方法都会上报控件,整批只上报一次;上报会立即重绘磁贴、作废缓存的行列度量、把越界选中夹回并夹回滚动偏移。把外部列表赋给 `Items` 后编辑该列表需调用公开方法 `RefreshItems()`,否则控件看不到变化。

## FluentTreeGrid

树形数据网格:表头行 + 多列树形行,行可像 TreeView 一样展开/折叠(折叠节点显示向右箭头,展开显示向下箭头),整行选中(强调色底 + 左侧 3px 竖条),列分隔线与行分隔线,支持滚轮滚动与树形键盘导航。默认尺寸 480×240。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Columns | FluentTreeGridColumnCollection | 空列表 | 列定义集合(内容属性);增删列立即重绘;为空时整行只显示节点 Text,无表头文字列。 |
| RootNodes | FluentTreeNodeCollection | 空列表 | 根节点集合(内容属性);运行时增删或替换节点会立即重新展平可见行并重绘,无需手工调用 Rebuild()。 |
| SelectedNode | FluentTreeGridNode | null | 选中节点;赋值会展开链路上的可见性检查并滚动到可见,触发 SelectedNodeChanged。Browsable(false)。 |

列类 `FluentTreeGridColumn`:

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | "" | 表头文字。 |
| Width | int | 0 | 列宽(DIP);0 表示与其余 0 宽列平分剩余空间。 |
| TextAlign | HorizontalAlignment | Left | 表头与单元格对齐方式(Left/Center/Right)。 |

节点类 `FluentTreeGridNode`:

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | "" | 第 0 列(树列)文本。 |
| Icon | SymbolRegular | SymbolRegular.Empty | 文本左侧 16px 图标;Empty 不绘制。 |
| Tag | object | null | 任意业务数据。 |
| Cells | FluentTreeGridCellCollection | 空列表 | 第 1 列起的单元格值(Cells[i] 对应 Columns[i+1]),不足时按空字符串绘制;增删或改写都会立即重绘网格。 |
| IsExpanded | bool | false | 是否展开子节点;运行时点击箭头或键盘 Left/Right 会翻转它,代码赋值改变展开状态同样立即重展平并重绘。 |
| Nodes | FluentTreeNodeCollection | 空列表 | 子节点集合;增删立即重新展平并刷新所属网格。 |

构造便捷:`new FluentTreeGridNode("文本", child1, child2...)` 可同时填 Text 与子节点;`new FluentTreeGridColumn("标题", 宽度)` 可同时填 Title 与 Width。

### 事件

| 事件 | 说明 |
| --- | --- |
| SelectedNodeChanged | SelectedNode 变化时触发。 |
| NodeExpandedChanged | 节点展开/折叠状态变化时触发(鼠标点箭头或键盘 Left/Right)。 |

### 示例

```csharp
var treeGrid = new FluentTreeGrid { Dock = DockStyle.Fill };
treeGrid.Columns.Add(new FluentTreeGridColumn("名称", 220));
treeGrid.Columns.Add(new FluentTreeGridColumn("大小", 100) { TextAlign = HorizontalAlignment.Right });
treeGrid.Columns.Add(new FluentTreeGridColumn("类型"));   // Width = 0,平分剩余

var project = new FluentTreeGridNode("WinformUi") { IsExpanded = true };
project.Cells.Add("—");
var src = new FluentTreeGridNode("src") { IsExpanded = true };
src.Nodes.Add(new FluentTreeGridNode("FluentTabView.cs"));
project.Nodes.Add(src);
treeGrid.RootNodes.Add(project);
treeGrid.RootNodes.Add(new FluentTreeGridNode("README.md"));

treeGrid.SelectedNodeChanged += (s, e) =>
    Console.WriteLine(treeGrid.SelectedNode != null ? treeGrid.SelectedNode.Text : "(none)");

Controls.Add(treeGrid);
```

### 备注

- `Columns`、`RootNodes`、每个节点的 `Nodes` 与 `Cells` 都是专用集合类型(`FluentTreeGridColumnCollection` / `FluentTreeNodeCollection` / `FluentTreeGridCellCollection`),都派生自 `Collection<T>`:`Add`/`Insert`/`Remove`/`RemoveAt`/`Clear`、索引器与 `Count` 照旧可用,另提供 `AddRange(IEnumerable<T>)`(节点批处理只重新展平一次);`Sort`、`BinarySearch` 等 `List<T>` 特有成员不再提供。
- 运行时修改 `RootNodes`、任意深度节点的 `Nodes` 或某个节点的 `IsExpanded`,控件立即重新展平可见行并重绘;`Rebuild()` 仍是公开入口,适合外部批量改完后一次性重展平。
- 布局常量(DIP,内部按 DPI 缩放):表头高 36、行高 30、每层缩进 18;选中/滚动均自动确保行可见——连续向下选中(方向键、End、逐个下移 `SelectedNode`)时视口按行的绝对位置稳定前滚,被选中的行始终留在可视区内。
- 键盘:Up/Down 在可见行间移动,Left 折叠当前节点、Right 展开,Home/End 跳首/末可见行;滚动仅靠滚轮,一次一行,表头固定不滚出。
- 折叠父节点不会丢掉选中:行只是被隐藏,节点仍在集合里,`SelectedNode` 保持不变,重新展开后选中回到当初那一行;真正把节点从集合移除(或换掉整个节点集)才会清空选中并重报事件。滚轮滚动之后悬停高亮指向光标下的那一行,与列表框、树视图一致。
- 第 0 列文本前依序绘制箭头(有子节点时)与可选图标;点击箭头矩形区域(18px 宽、整行高)切换展开,点击行内其他位置选中。
- 该控件为自绘展示控件,不提供单元格编辑、排序或数据源绑定;需要编辑网格请用 FluentDataGridView。
- 直接改列对象的 `Title`、`Width`、`TextAlign` 也会立刻重绘:列持有宿主控件引用,不再需要手动 Invalidate 或改集合成员来触发。

## FluentWrapPanel

带主题背景的换行流式面板,继承 `FlowLayoutPanel`:子控件按 Margin 从左到右排布、到边界自动换行,内容超出时自动出现滚动条。适合少量等大卡片/标签的松散排布;条目多、需虚拟化滚动的场景请改用 FluentGridView。

### 属性

FluentWrapPanel 自身不新增公共属性,全部沿用 `FlowLayoutPanel`,构造函数预设了三个值:

| 属性(继承) | 类型 | 构造预设 | 说明 |
| --- | --- | --- | --- |
| WrapContents | bool | true | 到达边缘自动换行;可再改回 false 变单向滚动。 |
| FlowDirection | FlowDirection | LeftToRight | 排列方向;可改为 TopDown/RightToLeft 等。 |
| AutoScroll | bool | true | 内容超出客户区时启用自动滚动。 |

其余如 `Padding`、各子控件的 `Margin`、`FlowDirection` 等按 FlowLayoutPanel 常规用法调整间距与对齐。

### 示例

```csharp
var wrap = new FluentWrapPanel
{
    Dock = DockStyle.Fill,
    Padding = new Padding(8)
};

foreach (string name in new[] { "Azure", "Bing", "Copilot", "Edge", "GitHub", "Office", "OneDrive", "Outlook", "Teams" })
{
    var chip = new FluentButton { Text = name, AutoSize = true, Margin = new Padding(4) };
    wrap.Controls.Add(chip);
}

Controls.Add(wrap);
```

### 备注

- 背景在 OnPaintBackground 里走控件统一的实心背景绘制(ControlHelper.PaintFullBackground),随 ApplicationThemeManager 主题切换自动重绘(内部经 ThemeSubscription 订阅)。
- 无虚拟化:所有子控件都是真实控件并参与布局,几十上百个条目时性能与滚动平滑度不如 FluentGridView。
- 与原生 FlowLayoutPanel 一样按子控件 DesiredSize/AutoSize 排布,行高由该行最高控件决定,不保证等高;需要严格等大单元格网格用 FluentUniformGrid 或 FluentGridView。

## FluentFlexPanel

弹性盒子(flexbox)布局面板,继承 `Panel`:子控件沿单一主轴依次排布,剩余空间按 JustifyContent 规则分配而非按坐标摆放,交叉轴按 AlignItems 对齐。与 FluentWrapPanel 的区别在于它提供"分布/对齐"语义(两端撑开、居中等),适合工具栏、卡片头、按钮组这类宽度由内容决定而位置由容器决定的场景。默认尺寸 420×120。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Direction | FluentFlexDirection | Row | 主轴方向;赋值触发 PerformLayout。 |
| Wrap | bool | false | 主轴放不下时是否另起一行(列);false 时所有子控件排进同一条线,溢出靠滚动扩展。 |
| JustifyContent | FluentFlexJustify | Start | 主轴剩余空间在一条线内的分配方式。 |
| AlignItems | FluentFlexAlign | Stretch | 子控件在交叉轴上的对齐方式。 |
| Spacing | int | 6 | 子控件之间以及行(列)之间的间隙;赋值钳制到不小于 0。 |

继承 `Panel` 的 `Padding`、`AutoScroll` 均参与布局:AutoScroll 开启时面板会把内容实测范围写入 AutoScrollMinSize,溢出自动出滚动条。

### 枚举

`FluentFlexDirection`(主轴):

| 成员 | 说明 |
| --- | --- |
| Row | 子控件从左到右排。 |
| Column | 子控件从上到下排。 |
| RowReverse | 子控件从右到左排(镜像)。 |
| ColumnReverse | 子控件从下到上排(镜像)。 |

`FluentFlexJustify`(主轴剩余空间分配,剩余量 = 可用主轴长度 − 子控件占位 − Spacing 间隙):

| 成员 | 说明 |
| --- | --- |
| Start | 子控件贴线起点,剩余空间留在末端。 |
| Center | 剩余空间对半分在前后。 |
| End | 子控件贴线末端,剩余空间留在起端。 |
| SpaceBetween | 剩余空间均分到子控件之间的间隙,两端不留。 |
| SpaceAround | 剩余空间环绕每个子控件,两端各留一半。 |
| SpaceEvenly | 剩余空间切成数量相同的等份间隙,包含两端。 |

`FluentFlexAlign`(交叉轴):

| 成员 | 说明 |
| --- | --- |
| Start | 子控件贴交叉轴起点(横向布局即贴顶)。 |
| Center | 子控件在行厚内垂直居中。 |
| End | 子控件贴交叉轴末端。 |
| Stretch | 子控件被拉伸到整行厚度(默认)。 |

### 事件

无额外事件,继承标准 WinForms 事件。

### 示例

```csharp
// 卡片头:标题贴左、按钮贴右,中间撑开
var header = new FluentFlexPanel
{
    Size = new Size(360, 44),
    JustifyContent = FluentFlexJustify.SpaceBetween,
    AlignItems = FluentFlexAlign.Center,
    Padding = new Padding(8)
};
header.Controls.Add(new FluentLabel { Text = "设置", AutoSize = true });
header.Controls.Add(new FluentButton { Text = "保存", AutoSize = true });

// 纵向堆叠:Direction = Column,AutoSize 子控件沿 Y 轴逐个步进,互不重叠
var stack = new FluentFlexPanel
{
    Size = new Size(200, 140),
    Direction = FluentFlexDirection.Column,
    AlignItems = FluentFlexAlign.Start,
    Spacing = 6
};
stack.Controls.Add(new FluentLabel { Text = "Wi-Fi", AutoSize = true });
stack.Controls.Add(new FluentToggleSwitch { Text = "已开启", AutoSize = true });
stack.Controls.Add(new FluentCheckBox { Text = "可用时连接", AutoSize = true });
```

### 备注

- 子控件测量:AutoSize 子控件每轮布局现取 GetPreferredSize,面板只写它的 Location 不写尺寸(否则会被控件自己改回去);非 AutoSize 子控件记住"加入面板时的大小",此后用户在布局之外改 Size 会更新该值,但面板写入的 Bounds 不会被误读为新偏好。
- Direction = Column(或 ColumnReverse)时主轴是 Y 轴:AutoSize 子控件的 Y 坐标按各自测量高度加 Spacing 逐个步进,X 坐标落在交叉轴上——即纵向 AutoSize 堆叠不会横向错位重叠。
- 行厚 = 该行子控件交叉尺寸的最大值;AlignItems = Stretch 时行厚还会取"交叉轴可用空间按行数(减行间隙)均分"的份额,即多行会自动撑满交叉轴。Stretch 只作用于非 AutoSize 子控件。
- Wrap = false 时不分行,所有子控件挤一条线;总长超出时若 AutoScroll 开启会出现滚动条,否则被裁掉。Reverse 方向以内容盒而不是客户区远边缘为轴做镜像:集合中第一个子控件离起点最远;条目超出可用空间时镜像长度取内容总长,不会有元素被排到负坐标、从而无法通过滚动到达;正向排布的坐标不受影响,不溢出时镜像结果与按面板远边缘一致。
- 空间分配全部整数除法,余数留在末端;子控件占位最小按 1px 计算。
- 背景经 OnPaintBackground 走主题化实心绘制,随 ApplicationThemeManager 换主题自动重绘;布局尺寸按设备像素参与计算,面板自身不做 DPI 缩放。

## FluentRelativePanel

相对定位布局面板,继承 `Panel`:每个子控件声明"自己的边贴在谁身上"(面板边缘、某个兄弟控件、或两者之间),而不是记一个坐标。适合表单行、带拉伸搜索框的工具栏、"头/体/固定底栏"卡片这类随尺寸变化要保持相对关系的布局。默认尺寸 420×240,构造预设 Padding = 8。

### 属性

面板自身只有方法,约束记在每个子控件的 `FluentRelativePlacement` 上(经 `GetPlacement(child)` 取得):

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Target | Control | null | target 类锚点默认参照的兄弟控件;可被逐边参照物覆盖。 |
| Left | FluentRelativeAnchor | PanelStart | 左缘锚点。 |
| Right | FluentRelativeAnchor | None | 右缘锚点。 |
| Top | FluentRelativeAnchor | PanelStart | 上缘锚点。 |
| Bottom | FluentRelativeAnchor | None | 下缘锚点。 |
| LeftTarget / RightTarget / TopTarget / BottomTarget | Control | null | 逐边参照兄弟(Browsable(false)),用于在两个控件之间跨撑。 |
| StretchesHorizontally / StretchesVertically | bool | 随锚点 | 只读;该轴两缘均有非 Center 锚点时为 true(子控件被拉伸)。 |

`FluentRelativeAnchor` 枚举(一条边归属哪里,Start/End 指所解轴向的近端/远端):

| 成员 | 说明 |
| --- | --- |
| None | 不约束:该边跟随另一条边,或子控件自身尺寸。 |
| PanelStart | 面板近端(水平轴为左,垂直轴为上)。 |
| PanelEnd | 面板远端(右/下)。 |
| TargetStart | 参照兄弟的左缘/上缘。 |
| TargetEnd | 参照兄弟的右缘/下缘。 |
| Center | 参照兄弟的中线;无参照兄弟时为面板中线。 |

### 事件

无额外事件,继承标准 WinForms 事件。

### 方法

| 方法 | 说明 |
| --- | --- |
| GetPlacement(Control child) | 取子控件的约束对象,首次调用按面板默认值(Left=PanelStart、Top=PanelStart、Right/Bottom=None)创建;child 为 null 抛 ArgumentNullException。链式调整的入口。 |
| SetPlacement(Control child, FluentRelativePlacement placement) | 整体替换约束;传 null 恢复默认。随后 PerformLayout。 |
| ClearPlacement(Control child) | 遗忘该子控件的约束,供"换父不销毁"的场景。 |

FluentRelativePlacement 的链式快捷方法(均返回自身,可串联;构造函数为 internal,对象只能经 GetPlacement 获得):

| 方法 | 效果 |
| --- | --- |
| RightOf(neighbor) / LeftOf(neighbor) | 位于参照兄弟右侧/左侧。 |
| Below(neighbor) / Above(neighbor) | 位于参照兄弟下方/上方。 |
| AlignLeftWith(neighbor) / AlignTopWith(neighbor) | 与其共享左缘/上缘。 |
| AlignRightWith(neighbor) / AlignBottomWith(neighbor) | 与其共享右缘/下缘。 |
| CenterOn(neighbor) | 在参照兄弟(或面板)上居中。 |
| PinRight() / PinBottom() | 钉到面板右缘/底缘,尺寸保留子控件自身。 |
| DockWidth() / DockHeight() | 水平/垂直方向撑满面板。 |
| Fill() | 两轴同时撑满。 |
| FillsFrom(start) | 从兄弟的外缘撑到面板远端。 |
| BetweenHorizontal(a, b) / BetweenVertical(above, below) | 在两个兄弟之间横向/纵向跨撑(使用逐边 Target)。 |

### 示例

```csharp
var panel = new FluentRelativePanel { Size = new Size(430, 240) };
var header = new FluentLabel { Text = "区域", AutoSize = true };
var side = new FluentLabel { Text = "左侧列", AutoSize = true, MaximumSize = new Size(150, 0) };
var body = new FluentLabel { Text = "正文在头部之下、左列之右", AutoSize = true, MaximumSize = new Size(230, 0) };
var save = new FluentButton { Text = "保存", AutoSize = true };
var cancel = new FluentButton { Text = "取消", AutoSize = true };

panel.Controls.Add(header);
panel.Controls.Add(side);
panel.Controls.Add(body);
panel.Controls.Add(save);
panel.Controls.Add(cancel);

// 约束必须经 GetPlacement 拿到 placement 再链式设置,每个 setter 自动触发布局
panel.GetPlacement(header).DockWidth();
panel.GetPlacement(side).Below(header);
panel.GetPlacement(body).Below(header).RightOf(side);
panel.GetPlacement(save).PinRight().PinBottom();
panel.GetPlacement(cancel).LeftOf(save).AlignBottomWith(save);
```

### 备注

- 正确调用顺序:先把子控件加入 `Controls`,再 `GetPlacement(child)` 链式设约束。约束的任何改动(直接赋值属性或调用快捷方法)都会立即 PerformLayout 重排,不需要也不能依赖手工触发;GetPlacement 返回的对象是同一个实例,重复取用继续叠加即可。
- 默认约束是 Left=PanelStart、Top=PanelStart:未设任何约束的子控件全部叠在面板左上角(各自留 Margin),这是常见误区,请为每个子控件显式声明边关系。
- 解算规则:某轴两缘都是实锚点(非 None 非 Center)→ 子控件被拉伸填满两锚点之间(最小 1px);只有一缘 → 贴住该缘并保持自身尺寸;某缘为 Center → 保持自身尺寸并忽略另一缘;两缘皆 None → 落在面板起点 + 自身 Margin。子控件的 Margin 在锚点坐标上向外步进(起点边加、终点边减)。
- 参照兄弟尚未摆好时会等待:面板最多做 Controls.Count 轮重排队;循环引用或引用了不在本面板内的控件时,相关子控件被"停放"在 (Padding.Left, Padding.Top) 处按自身尺寸摆放——出现整堆左上角时先检查引用环。
- 子控件尺寸偏好与 FluentFlexPanel 同机制:AutoSize 现测,固定尺寸记加入时的大小;要改子控件"设计尺寸"请在布局之外赋值 Size。
- 从 Controls 移除子控件会同时清掉它的约束记录;FluentRelativePlacement 的构造函数是 internal,SetPlacement 只用于换入另一份已存在的约束对象。
- 背景走主题化实心绘制,随 ApplicationThemeManager 换主题重绘;布局按设备像素计算,不做 DPI 缩放。

## FluentCirclePanel

环形布局面板,继承 `Panel`:把子控件等角度(或按给定步长)摆在一条圆环上,每个子控件保持自己的尺寸,面板只决定它在环上的位置。适合拨号盘、工具环、围绕中心 hub 的头像组。默认尺寸 260×260。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Radius | int | 0 | 环半径(设备像素);0 表示自动适配:环恰好放进面板(取客户区宽高较小者的一半,再减去最大子控件边的一半)。赋值钳制到不小于 0。 |
| StartAngle | float | -90 | 第一个子控件的角度(度,从右缘顺时针量);-90 即 12 点钟方向。 |
| AngleStep | float | 0 | 相邻子控件的角度步(度);0 表示按子控件数在整圈均分(多于 1 个时为 360/n,只有 1 个时为 0)。赋值钳制到不小于 0。 |
| ItemSize | Size | 空 | 强加给每个子控件的尺寸;宽高都为正才生效,否则各子控件保持自己的偏好尺寸。单边赋值只记录不小于 0 的值,不生效。 |
| Center | Point | 随尺寸 | 只读(Browsable(false));填充盒中心的客户区坐标。 |

### 事件

无额外事件,继承标准 WinForms 事件。

### 示例

```csharp
var ring = new FluentCirclePanel
{
    Size = new Size(220, 220),
    Radius = 82,          // 0 = 自动贴合面板
    StartAngle = -90f,    // 第一个在正上方
    ItemSize = new Size(28, 28)
};
SymbolRegular[] symbols =
{
    SymbolRegular.Home24, SymbolRegular.Play24, SymbolRegular.Code24,
    SymbolRegular.Calendar24, SymbolRegular.Settings24, SymbolRegular.Alert24
};
foreach (SymbolRegular symbol in symbols)
{
    ring.Controls.Add(new FluentIcon { Symbol = symbol });
}
// 所有子控件都会被摆到环上;中心区域请放兄弟控件叠放,不要加进本面板
```

### 备注

- 排列算法:第 i 个子控件中心落在 `Center + Radius·(cos θ, sin θ)`,θ = StartAngle + AngleStep·i(GDI+ 角度制,顺时针,Y 轴向下);控件按自身尺寸围绕该点居中摆放。
- 固定尺寸子控件被直接写入 Bounds(含 ItemSize 生效时的全部子控件);AutoSize 子控件只写 Location,保持自己测出的尺寸,不会被 ItemSize 之外的手段拉伸。
- AngleStep 大于均分角时子控件不再绕满一圈,而是从起始角单向铺成一段弧;子控件较多且半径小会互相叠压,面板不做防重叠。
- Radius 为 0 的自动半径只保证"环+最大子控件"放进客户区,子控件尺寸差异大时较小者离圆心视觉上偏松,建议配合 ItemSize 统一。
- 所有尺寸为设备像素,面板不做 DPI 缩放;高 DPI 下请自行放大 Radius/ItemSize 或依赖子控件自身缩放。
- 背景走主题化实心绘制,随 ApplicationThemeManager 换主题自动重绘。
- 增删子控件、改变面板尺寸都会即时重排(布局在 OnLayout 中完成);StartAngle 为负角时按顺时针从该角起步,例如 -90 是正上方、0 是正右方。

## FluentHoneycombPanel

蜂窝布局面板,继承 `Panel`:子控件按六边形单元格互锁排布(奇数列/行错开半个单元格),这是普通网格做不到的;可把方形子控件裁切成单元格六边形,让整片蜂窝读作一个面。默认尺寸 360×260。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Columns | int | 0 | 列数;0 表示按可用宽度尽量放。赋值钳制到不小于 0;显式值与子控件数取小。 |
| Rows | int | 0 | 行数;0 表示按可用高度尽量放。只指定 Rows 时,Columns 反推为 ceil(子控件数 / Rows)。 |
| CellSize | Size | 空 | 单元格尺寸;空取最大子控件(下限 24)。六边形形状由 Orientation 决定,给定另一边会按 0.866 比例换算,不匹配的组合只是把单元格拉长。 |
| Gap | int | 4 | 相邻单元格间隙;不小于 0。 |
| Orientation | FluentHoneycombOrientation | Horizontal | 错轴方向,见下表。 |
| ClipChildren | bool | false | 是否把每个子控件裁切成所在单元格的六边形(设置控件 Region);关闭时子控件保持矩形。 |

`FluentHoneycombOrientation`:

| 成员 | 说明 |
| --- | --- |
| Horizontal | 平顶六边形按列排布,每隔一列向下错开半个单元格;子控件沿"互锁轴"先填满一列再进下一列(列优先)。 |
| Vertical | 尖顶六边形按行排布,每隔一行向内错开半个单元格;子控件按行优先填充。 |

### 事件

无额外事件,继承标准 WinForms 事件。

### 示例

```csharp
var comb = new FluentHoneycombPanel
{
    Size = new Size(260, 220),
    CellSize = new Size(62, 54),   // 高 ≈ 宽 × 0.866,正六边形
    Gap = 4,
    Columns = 3,
    ClipChildren = true            // 子控件被裁成六边形
};
for (int i = 0; i < 9; i++)
{
    comb.Controls.Add(new FluentCard { Text = "H" + (i + 1) });
}
```

### 备注

- 互锁常量:六边形长短边比固定 0.866。Horizontal 时单元格 xStep = 0.75×宽 + Gap(相邻列水平重叠四分之一),错列偏移为半个 yStep;Vertical 对称。
- 填充顺序与视觉直觉不同:Horizontal 时第 i 个子控件位于第 i/Rows 列、第 i%Rows 行,即先竖着一列列填满,保证一"柱"蜂窝连续;超过指定 Rows×Columns 的子控件不会消失,蜂窝继续向外生长,AutoScroll 开启时由 AutoScrollMinSize 覆盖成滚动区。
- 每个子控件都被直接写入单元格 Bounds(不区分 AutoSize);AutoSize 子控件可能按自身测量改回大小,建议用固定尺寸控件或设 Item 大小一致的 FluentCard。
- ClipChildren = true 会给子控件设置 Region:被裁掉的角不再接收鼠标消息,子控件悬停/点击热区随之变成六边形;面板会在尺寸变化时重建并释放旧 Region;子控件被移出面板(包括移除最后一个)时立即归还它领到的六边形——Region 置空并由面板释放,把该控件再挂到别的容器不会带着一块六边形透明区;面板 Dispose 时清掉全部遗留 Region。请勿再手工设置这些子控件的 Region。
- CellSize 为空时以最大子控件为单元格,配合不同尺寸子控件会得到被整体撑大的统一格;想要正六边形请只给一边或按 0.866 比例给两边。
- 尺寸为设备像素,不做 DPI 缩放;背景随 ApplicationThemeManager 换主题重绘。
- 子控件全部移除后面板会归还滚动范围(`AutoScrollMinSize` 归零),滚动条不再按已消失的蜂窝尺寸保留;`Orientation` 为 Horizontal 时只设 `Columns` 也会按列数折行(行数按子控件数除以 `Columns` 向上取整反推),该方向下 `Columns` 不再被忽略。

## FluentWaterfallPanel

瀑布流(masonry)布局面板,继承 `Panel`:轨道宽度固定、条目高度保留自身测量值,每个新条目总是落进当前最短的轨道,混合高度的卡片流因此没有空洞。面板把铺完后的总范围写进 AutoScrollMinSize,请保持 AutoScroll 开启(构造已预设)。默认尺寸 420×320。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Columns | int | 2 | 并行轨道数;赋值钳制到不小于 1。Vertical 时为列数,Horizontal 时为行数。 |
| Gap | int | 6 | 条目之间以及轨道之间的间隙;不小于 0。 |
| Orientation | FluentWaterfallOrientation | Vertical | 生长方向,见下表。 |

`FluentWaterfallOrientation`:

| 成员 | 说明 |
| --- | --- |
| Vertical | 固定列,每个条目落进最短的一列,整体向下生长。 |
| Horizontal | 固定行,每个条目落进最短的一行,整体向右生长。 |

### 事件

无额外事件,继承标准 WinForms 事件。

### 示例

```csharp
var feed = new FluentWaterfallPanel
{
    Size = new Size(420, 320),   // AutoScroll 构造已开启
    Columns = 3,
    Gap = 8
};
int[] heights = { 120, 220, 90, 160, 260, 110 };
for (int i = 0; i < heights.Length; i++)
{
    feed.Controls.Add(new FluentCard { Text = "卡片 " + (i + 1), Size = new Size(120, heights[i]) });
}
```

### 备注

- 轨道宽度 = (主轴可用尺寸 − Gap×(Columns−1)) / Columns,整数除法;Vertical 时主轴是宽度,Horizontal 时是高度。
- 固定尺寸子控件被横向拉满整条轨道(跨轴取轨道宽),沿轴长度直接读它当前的 Height/Width——每次布局都读实时值,所以代码改条目大小后下次布局即生效,但也意味着面板写入不会回读为"偏好"。
- AutoSize 子控件是例外:面板只写 Location,不覆盖其尺寸;跨轴宽度取 GetPreferredSize 的自由测量(可能超出轨道宽),沿轴长度按"给定轨道厚度"的约束测量(`GetPreferredSize(track × ∞)`),因此带 MaximumSize 的换行文本能得到真实高度。
- 落位规则是贪心的:条目按 Controls 顺序依次进当前最短轨道,轨道长度 = 前长 + 条目长 + Gap;整体范围(末条轨道长 − 一个 Gap)写入 AutoScrollMinSize。
- 与 FluentFlexPanel 的 Wrap 不同,瀑布流不保证行/列对齐,只保证无洞;需要严格等高格用 FluentUniformGrid,需要虚拟化大列表用 FluentGridView。
- 尺寸为设备像素,不做 DPI 缩放;背景随 ApplicationThemeManager 换主题重绘。
- 布局在 OnLayout 中完成:增删条目、改 Columns/Gap/Orientation 或面板尺寸都会立即整列重排,所有条目按新轨道重新分配,不是只追加到末尾。
- 条目被全部移除后,面板会把 AutoScrollMinSize 归零,把滚动范围交还出去,滚动条不再按已经消失的条目长度保留;重新加入条目时范围会随下次布局写回。

## FluentElementGroup

等分单元格布局面板,继承 `Panel`:给每个子控件相同大小的单元格(尺寸显式指定,或由最大子控件推出),排满自动换行/换列。与 FluentUniformGrid 的区别:ElementGroup 按可用空间动态决定行列数并可设上限,UniformGrid 则是先把客户区按固定 Rows×Columns 切分。默认尺寸 320×160,构造预设 Padding = 6。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| CellWidth | int | 0 | 单元格宽;0 取最宽子控件的自然宽(下限 24,见备注)。赋值钳制到不小于 0。 |
| CellHeight | int | 0 | 单元格高;0 取最高子控件的自然高(下限 24,见备注)。 |
| Gap | int | 6 | 相邻单元格间隙;不小于 0。 |
| MaxRows | int | 0 | 行数上限;0 表示按剩余空间自由换行。 |
| MaxColumns | int | 0 | 列数上限;0 表示自由换列。 |
| Direction | FluentElementGroupDirection | LeftToRight | 填充顺序,见下表。 |

`FluentElementGroupDirection`:

| 成员 | 说明 |
| --- | --- |
| LeftToRight | 单元格从左到右填充,排满换行(先行后列)。 |
| TopToBottom | 单元格从上到下填充,排满换列(先列后行)。 |

### 事件

无额外事件,继承标准 WinForms 事件。

### 示例

```csharp
var group = new FluentElementGroup
{
    Size = new Size(320, 160),
    CellWidth = 84,
    CellHeight = 56,
    Gap = 6,
    MaxRows = 3
};
string[] names = { "邮件", "日历", "设置", "音乐", "照片", "商店", "地图" };
foreach (string name in names)
{
    group.Controls.Add(new FluentButton { Text = name });
}
// 3 行 × 列数由宽度决定,放不下的第 7 个会被隐藏
```

### 备注

- 自动单元格尺寸取每个子控件"自然尺寸"的最大值(下限 24),与其他布局面板同一测量规则:AutoSize 子控件取 GetPreferredSize 的测量值,固定尺寸子控件取它加入面板时的 Size(此后在布局之外改尺寸会更新该记录,面板布局写回的边界不算新偏好)。固定尺寸子控件不会因为被按无限可用空间询问首选尺寸而把单元格撑爆(此前会出现负坐标、超出面板的单元格);缩小某个子控件后,格子会跟着变小。混合尺寸的一堆控件仍会全部按最大的那个对齐。
- 行列数计算:先用可用区域除以(单元格 + Gap)得到自适应行/列数,再与 MaxRows/MaxColumns、子控件数取小;LeftToRight 先定列后反推行,TopToBottom 先定行后反推列。
- 放不下的子控件被置 `Visible = false`,不滚动也不重叠(恢复显示前请改回尺寸或减少条目);布局每轮都会重写可见性。
- 所有子控件无条件被写入单元格 Bounds,AutoSize 子控件也会被拉伸到单元格尺寸——这与 FluentFlexPanel / FluentWaterfallPanel 对 AutoSize 子控件只摆位置的做法不同,AutoSize 控件可能自行改回尺寸导致单元格内不完全贴合。
- 区域计算用的是控件 Width/Height 而非 ClientSize(面板默认无边框,通常无差),若给面板设置了 BorderStyle 请注意边缘单元格可能贴边。
- 背景走主题化实心绘制,随 ApplicationThemeManager 换主题自动重绘;尺寸为设备像素,不做 DPI 缩放。

## FluentUniformGrid

等分单元格布局面板,继承 `Panel`:把客户区按 Rows × Columns 均分成等大单元格,子控件按加入顺序(Controls 索引)依次填入。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Rows | int | 0 | 行数;0 表示自动:若 Columns > 1 则按子控件数向上取整算出行数,否则行数取子控件总数(单列)。赋值钳制到不小于 0。 |
| Columns | int | 1 | 列数;不小于 1。Rows 已指定且 Columns 为默认 1 时,若子控件数超过行数,列数按向上取整自动增加。 |

### 示例

```csharp
var uniform = new FluentUniformGrid { Dock = DockStyle.Fill, Rows = 2, Columns = 3 };
for (int i = 1; i <= 6; i++)
{
    var card = new FluentCard { Text = "卡片 " + i, Margin = new Padding(4) };
    uniform.Controls.Add(card);
}

// 只定列数,行数自动
var autoRows = new FluentUniformGrid { Columns = 4 };
foreach (string s in new[] { "A", "B", "C", "D", "E" })
    autoRows.Controls.Add(new FluentLabel { Text = s, AutoSize = true });

Controls.Add(uniform);
Controls.Add(autoRows);
```

### 备注

- 单元格尺寸 = 客户区宽/列数、高/行数(整数除法,至少 1px);子控件被直接设置 Bounds 填满单元格,子控件自身的 Margin/Padding 不参与计算——需要间隙请在子控件外层再套一个面板或用带内边距的控件。
- 排不下(行号 ≥ Rows)的子控件会被置 Visible = false 隐藏而不是滚动,请确保单元格数量足够。
- 布局在 OnLayout 中完成,增删子控件、改变尺寸都会自动重排;背景同 FluentWrapPanel 走主题化实心绘制。
- 索引顺序即视觉顺序:第 i 个子控件位于第 i / Columns 行、第 i % Columns 列。
- 布局遵守面板自身的 `Padding`:单元格尺寸与起点都从内缩后的客户区算起,子控件不再贴到面板边缘;要给整片内容留白直接设 `Padding` 即可(子控件自己的 Margin/Padding 仍不参与计算)。

## FluentTransitioningContentControl

带动画切换的单页内容容器,继承 `Panel`:同一时刻只显示一个"页面"控件,换页时按配置的转场动画把旧页换成新页(滑动直接搬动两个真实控件,淡入淡出走快照叠层)。适合向导步骤、详情面板、设置页签内容这类"整页替换"的场景。表面自绘为 ControlFillDefault 底色 + 圆角描边。默认尺寸 420×300。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Transition | FluentContentTransition | Fade | 换页时播放的动画;见下表。 |
| Duration | int | 260 | 换页时长(毫秒);赋值钳制到不小于 0,0 表示瞬切(不播动画)。 |
| Content | Control | null | 当前页面;赋值等价调用 Show(该页)。Browsable(false),设计器不序列化。 |
| IsTransitioning | bool | false | 只读;是否有换页动画正在播放。 |

`FluentContentTransition`:

| 成员 | 说明 |
| --- | --- |
| None | 不播动画,直接换页。 |
| Fade | 旧页快照直接溶入新页快照(默认)。 |
| SlideLeft | 页面向左行进:旧页向左退出,新页从右侧进入。 |
| SlideRight | 页面向右行进:旧页向右退出,新页从左侧进入。 |
| SlideUp | 页面向上行进:旧页从顶部退出,新页从底部进入。 |
| SlideDown | 页面向下行进:旧页从底部退出,新页从顶部进入。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| TransitionStarted | 一次换页动画开始播放时触发(仅动画路径;瞬切与直接换页不触发)。 |
| TransitionCompleted | 换页播完或被提前收尾时触发;Duration = 0 / Transition = None / 句柄未建时的直接换页也会触发。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| Show(Control page) | 切换到给定页面,按配置播放动画;page 与当前页相同则直接返回;传 null 卸下当前页(Content 变为 null);动画进行中再调用会先把上一段立即收尾。 |

### 示例

```csharp
var host = new FluentTransitioningContentControl
{
    Size = new Size(330, 260),
    Transition = FluentContentTransition.SlideLeft,
    Duration = 320
};
var pageA = new FluentCard { Text = "第一页" };
var pageB = new FluentCard { Text = "第二页" };
host.Show(pageA);

var next = new FluentButton { Text = "下一页", AutoSize = true };
int index = 0;
Control[] pages = { pageA, pageB };
next.Click += (s, e) =>
{
    index = (index + 1) % pages.Length;
    host.Show(pages[index]);   // 换走的页只是被隐藏,对象可以再次 Show 回来
};
```

### 备注

- 换页收尾时对旧页只做两件事:`Visible = false` 并从 `Controls` 移除,不调用 Dispose;新页若挂在别的父控件上会被先摘下来再加入本控件。因此页面对象可以反复 Show,也可以被容器长期持有复用。
- Fade 走快照路径:切换瞬间对新旧两页各做一次 DrawToBitmap,用透明叠层控件溶解交叉;取不到位图(控件过小、绘制异常)时静默降级为直接换页,与"动画时长为 0"一样只抛 TransitionCompleted。动画期间新旧页都不真正重叠绘制。
- Slide 直接搬动两个活控件:动画期间页的 Dock 被临时置为 None 并按 ClientSize 摆放,收尾时当前页恢复 `Dock = DockStyle.Fill` 并置顶。页面内部请用 Dock 布局,不要在动画期间依赖页面自己的 Bounds。
- 动画由 15ms 的内部 Timer 驱动,缓动为三次方缓出;动画期间改控件尺寸会立即收尾(触发 TransitionCompleted)而不是重排动画;动画期间再次 Show 也是先收尾再开新段。
- 句柄尚未创建(如窗体加载早期)时第一次 Show 走直接换页,不播动画。
- 表面颜色经 ControlHelper.BlendOverParent 取 ControlFillDefault 叠在父底色上,随 ApplicationThemeManager 换主题重绘;Duration、尺寸为设备毫秒/像素,不做 DPI 缩放。
- 滑动过渡里新旧两页在任何一帧都恰好相差一个过渡跨度:旧页从新页的目的地朝反方向滑出,位移方向与 `Transition` 一致,不会出现旧页先被推出视口,再从另一侧绕进来的观感。

## FluentTitleBar

无边框窗体的 Fluent 标题栏:左侧可选图标(自动取所属 Form.Icon)与标题文字,右侧为帮助/最小化/还原/最大化/关闭按钮组,支持标题区拖拽移动、双击最大化、顶端边缘拖拽调整大小、右键弹出系统菜单;无边框最大化时自动给窗体补 Padding,防止内容被屏幕边缘裁掉。建议停靠于 `FormBorderStyle.None` 窗体顶部,默认停靠高度固定为 48px(DPI 缩放)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | "" | 标题文字(本地化属性 Localizable);加粗 BodyStrong 字体绘制,超长省略号截断。 |
| ShowHelpButton | bool | false | 是否在最小化按钮左侧显示"?"帮助按钮,点击触发 HelpButtonClick。 |
| LeadingContent | Control | null | 紧跟标题右侧插槽控件(垂直居中);Browsable(false),赋值自动加入/移除子控件并重新布局。 |
| TrailingContent | Control | null | 按钮组左侧插槽控件(垂直居中);同上。 |

按钮组的可见性由所属窗体决定:Form.MinimizeBox 为 false 时不画最小化按钮,Form.MaximizeBox 为 false 时不画最大化按钮;窗体处于最大化时最大化按钮自动变为"还原"图标。所属窗体设置了 Icon 则自动绘制 16px 图标,未设置则标题左移补位——标题栏本身没有 ShowIcon 属性。

### 事件

| 事件 | 说明 |
| --- | --- |
| HelpButtonClick | 点击帮助按钮时触发;不会自动打开任何帮助窗口,行为完全由订阅方决定。 |

### 示例

```csharp
public sealed class ChromeForm : Form
{
    public ChromeForm()
    {
        Text = "自定义标题栏演示";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(720, 480);
        Icon = SystemIcons.Application;

        // 注意:先加 Fill 内容,再 Dock 标题栏到 Top,
        // 否则 Fill 区域会被标题栏遮挡(WinForms Dock 次序规则)。
        var content = new FluentWrapPanel { Dock = DockStyle.Fill };
        Controls.Add(content);

        var titleBar = new FluentTitleBar
        {
            Dock = DockStyle.Top,
            Title = "WinformUi 演示",
            ShowHelpButton = true
        };
        titleBar.HelpButtonClick += (s, e) =>
            MessageBox.Show("帮助");
        titleBar.TrailingContent = new FluentLabel
            { Text = "已保存", AutoSize = true };
        Controls.Add(titleBar);
    }
}
```

### 备注

- 命中测试通过重写 WM_NCHITTEST 实现:按钮区返回 HTMINBUTTON/HTMAXBUTTON/HTCLOSE/HTHELP(保留 DWM 悬停追踪,点击由控件自行处理),非最大化且普通状态时顶端两角与左右边缘分别返回 HTTOPLEFT/HTTOPRIGHT/HTTOP/HTLEFT/HTRIGHT 供拉伸,其余区域返回 HTCAPTION——空白处可拖拽移动、双击最大化/还原(双击遵循 Form.MaximizeBox:为 false 的窗体双击标题区不进入最大化,否则栏上不会出现还原按钮、窗口会被困在最大化态);右键标题区弹出窗体系统菜单(移动/大小/最小化/关闭),弹出前先把宿主窗体置为前台窗口、菜单跟踪结束后再向宿主补发一条空消息,未激活窗体上的菜单也能正常跟踪,点击菜单外部即可关闭。底边缘的拉伸由窗体其他客户区处理,不属于标题栏职责。边缘判定先于按钮判定:最右侧按钮虽然压在边框带上绘制,那 5 像素仍归系统拉伸,否则无边框窗口的左右边缘会被按钮整个吃掉、无处可拖。
- 最大化补偿:当所属窗体为 FormBorderStyle.None 且 WindowState = Maximized 时,控件把 Form.Padding 临时改为 SystemInformation.FrameBorderSize 宽度(析构或还原时恢复原值);因此内容面板应依赖 Padding 而不是负边距布局。若内容区使用 FluentClientAreaBorder,则由其负责同样的填充,两者搭配时以窗体实际布局为准避免双重留白观感。标题栏控件句柄销毁(被移出窗体、或句柄重建)时,若窗体此刻仍处于最大化,先前记录的 Padding 会一并还原,"最大化状态下把标题栏移除"不会留下永久性的内容内缩。最大化期间宿主自己改写 `Padding` 也不会把这份内缩弄丢:被改写的值记作还原时应当交回的 Padding,内缩随即重新施加,窗口还原后拿到的是调用方最后写下的那一份。
- 停靠 Top 或 Bottom 时高度被 SetBoundsCore 锁定为 Scale(48),按钮尺寸 46×32(DIP),手工设置无效。
- 关闭按钮悬停为红色(SystemFillCritical)白色图标,其余按钮悬停为 SubtleFill 圆角底;窗体 Enabled = false 时按钮命中失效。
- 背景绘制区分宿主:宿主为已应用回底的 FluentWindow 时透出回底,否则绘制不透明窗体色,避免 PrintWindow 截屏发黑。
- Dock 次序提醒:WinForms 中先加入的 Dock 控件占据更外侧边缘。要让标题栏占满整行顶部,应先 Controls.Add 内容区(Fill)再 Controls.Add 标题栏(Top);顺序颠倒时 Fill 内容会盖到标题栏区域。设计器里等价操作是把 FluentTitleBar 的"置于前端/顶端顺序"调到最后。
- 按钮的按下态在收到抬起消息时无条件清除并重绘,所以在按钮上按下、拖到别处(标题文字、其他按钮、栏外)再释放,按钮不会停在悬停/按下的底色上,不必再点一次才恢复。

## FluentClientAreaBorder

自定义边框窗体的内容容器面板,继承 `Panel`:专用于 FormBorderStyle.None 的窗体,负责两件事——宿主窗体最大化时给自身加上窗口拉伸框厚度的 Padding(无边框最大化默认会把内容顶出屏幕边缘),以及在缺少现代窗口描边的旧系统上绘制 1px 外框线。

### 属性

FluentClientAreaBorder 不新增任何公共属性,全部沿用 `Panel`(典型用法是 `Dock = DockStyle.Fill`)。内部行为相关:

| 内部机制 | 说明 |
| --- | --- |
| Padding(自动) | 宿主窗体为 None 边框且最大化时,自动设为 SystemInformation.FrameBorderSize 的宽高最大值;其余状态恢复为 0。请勿手工覆盖该 Padding,否则最大化时会被本控件重写。 |
| 边框线(自动) | 系统是否自带现代窗口边框按库内的真实系统版本探测(ntdll RtlGetVersion)判断:主版本号 < 10 时才绘制 1px 矩形描边,颜色随 ApplicationThemeManager 当前主题(深色 #3A3A3A,浅色 #7A7A7A);Windows 10+ 上不绘制,交给系统 DWM 描边。 |
| 窗体跟踪 | OnHandleCreated / OnParentChanged 时挂接宿主窗体的 LocationChanged / Resize 重算 Padding,Dispose 时解绑。 |

### 示例

```csharp
public sealed class BorderlessForm : Form
{
    public BorderlessForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ClientSize = new Size(640, 420);

        // 先加 Fill 内容容器,再加 Top 标题栏,保证标题栏占满顶行
        var body = new FluentClientAreaBorder { Dock = DockStyle.Fill };
        var hello = new FluentLabel { Text = "内容区", AutoSize = true, Location = new Point(20, 20) };
        body.Controls.Add(hello);
        Controls.Add(body);

        var titleBar = new FluentTitleBar { Dock = DockStyle.Top, Title = "无边框窗体" };
        Controls.Add(titleBar);
    }
}
```

### 备注

- 与 FluentTitleBar 配套使用:标题栏处理窗口非客户区交互(拖动、命中测试),本控件处理内容区在最大化时的安全区内缩,二者都检测 FormBorderStyle.None + Maximized 状态。
- 背景为 Panel 默认绘制,主题切换时经 ThemeSubscription 自动重绘;子控件请在其客户区内自行 Dock/定位,最大化时它会感受到 Padding 变化而整体内移,这是预期行为。
- 描边只在 Windows 8.1 及更早系统上绘制;版本判断用的是真实系统版本探测,不依赖 Environment.OSVersion,因此在 .NET Framework 4.6/4.7.2 宿主上运行 Windows 10/11 也不会被误判为旧系统、在本已存在的系统细边框之上多画一条;项目多目标支持 net48 至 net10,运行于现代 Windows 时该边框由系统提供。
- 它不做圆角、不做投影,仅是"内容安全区 + 兼容描边"的轻量容器;需要整体窗口效果请配合 FluentWindow 使用。

## FluentWatermark

平铺水印容器,继承 `Panel`:在自己的绘制层上重复渲染旋转的半透明文字,子控件排在文字之上,常用作"草稿/内部资料"盖章或品牌底纹;整块盖在别的控件上方即可给它蒙一层水印(背景透明)。默认尺寸 360×240,构造预设 BackColor = Transparent。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | "Watermark" | 水印文字(重写 Panel.Text,Localizable);置空串则只画背景不画文字。 |
| Angle | float | -30 | 每个水印的旋转角(度)。 |
| Opacity | double | 0.12 | 水印浓度,0(不可见)到 1(实心);赋值钳制到 0~1。 |
| Tile | bool | true | true 按平铺网格铺满整个表面;false 只在正中画一个。 |
| TileWidth | int | 200 | 平铺单元宽(像素);不小于 16。 |
| TileHeight | int | 140 | 平铺单元高(像素);不小于 16。 |
| WatermarkColor | Color | Color.Empty | 水印颜色;Empty 跟随当前主题的 TextFillSecondary 文字色。 |
| FontSize | float | 20 | 水印字号(96 dpi 下的像素值,内部按控件 DPI 缩放);不小于 6。 |

### 事件

无额外事件,继承标准 WinForms 事件。

### 示例

```csharp
// 用法一:作为容器,内容控件加在它身上,文字垫在内容下面
var sheet = new FluentWatermark
{
    Dock = DockStyle.Fill,
    Text = "DRAFT",
    Angle = -28f,
    Opacity = 0.22,
    Tile = true,
    TileWidth = 150,
    TileHeight = 90
};
sheet.Controls.Add(new FluentButton { Text = "内容盖在水印上", AutoSize = true, Location = new Point(16, 16) });
Controls.Add(sheet);

// 用法二:作为覆盖层,整个盖住已有内容(注意它会挡住鼠标)
var overlay = new FluentWatermark { Text = "机密", Tile = false, FontSize = 48f };
overlay.Bounds = targetControl.Bounds;
targetControl.Parent.Controls.Add(overlay);
overlay.BringToFront();
```

### 备注

- 绘制发生在 OnPaint:先走统一的背景绘制(背景透明时透出宿主),再逐格画文字;Panel 的子控件永远绘制在其上,所以"水印垫在内容下"就把内容做成它的子控件,"水印盖在内容上"就把它整体叠放为兄弟控件并 BringToFront。
- 覆盖层用法下,水印区域会拦截鼠标点击(WinForms 容器不点击穿透),需要放行时置 Enabled = false 或按时序只短暂显示。
- Tile 平铺从 (-1, -1) 格开始、行列数按 宽/TileWidth + 2 计算,保证旋转后边缘无缝;平铺密度由 TileWidth/TileHeight 控制,与 Text 长度无关,文字过长会在格内被裁切(绘制带 NoWrap、居中)。
- 最终透明度 = 主题文字色(或自定 WatermarkColor)自身 alpha × Opacity;WatermarkColor 跟随主题,深浅色切换时水印自动反色,自定 WatermarkColor 则固定不变。
- 颜色属性名为 `WatermarkColor` 而不是 `Color`:后者会与 `Control` 体系里"颜色"惯例混淆,且 Panel 本身已有 `BackColor`/`ForeColor`,单名 `Color` 在属性浏览器里含义不清。
- FontSize 按控件所在窗口的 DPI 缩放(ControlHelper.DpiOf),TileWidth/TileHeight、Angle 不缩放;高 DPI 下想让格子同步变大需自行调整。
- 文字用 FluentTypography.BodyStrong 字体族的粗体绘制;背景随 ApplicationThemeManager 换主题自动重绘(ThemeSubscription)。

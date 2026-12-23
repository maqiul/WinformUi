# 集合与数据控件参考

本文档覆盖 WinformUi 中集合/数据展示相关的十一个控件:`FluentListBox`、`FluentCheckedListBox`、`FluentListView`、`FluentTreeView`(含节点类 `FluentTreeNode`)、`FluentDataGridView`,以及双列互选的 `FluentTransfer`、页码导航条 `FluentPagination`、反射式属性编辑网格 `FluentPropertyGrid`、垂直时间线 `FluentTimeline`(含条目类 `FluentTimelineItem`)、日志台账 `FluentLogView`(含条目类 `FluentLogEntry`)和流式输出窗口 `FluentConsole`。全部位于命名空间 `WinformUi.Controls`,随 `ApplicationThemeManager` 的主题自动换肤。属性、事件与默认值均以源码为准,示例片段可直接放入窗体或页面代码中(需自行引入 `System`、`System.Drawing`、`System.Windows.Forms`、`WinformUi.Controls`、`WinformUi.Theming` 等命名空间)。

## FluentListBox

Fluent 风格列表框:32 像素行高、微妙悬停高亮、选中行左侧强调色竖条,支持单选/多选与滚轮滚动。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | IList | 空的 FluentItemList | 数据项集合;可直接 Add,也可整体替换(替换会清空选择并复位滚动;原有选中时,清空走公开的 SelectedIndex 属性,随之触发一次 SelectedIndexChanged)。控件自带的列表会自报修改:运行时加行、删行、换行(索引器赋值)都会立即重绘并校对状态。设置 DataSource 后指向绑定列表,此时赋值 Items 抛 InvalidOperationException。 |
| DataSource | object | null | 数据源:IList、IListSource、IEnumerable、DataTable、DataSet、BindingSource 等;设计器智能标记与属性窗格(Data 分类)均提供数据源下拉。 |
| DataMember | string | "" | 绑定 DataSet 时指定表名;无效成员绑定空列表,不抛异常。 |
| DisplayMember | string | "" | 用作显示文本的项属性名;为空时 ToString();TextSelector 优先于它。 |
| ValueMember | string | "" | 用作 SelectedValue 的项属性名;为空时 SelectedValue 即项本身。 |
| SelectedValue | object | null | 选中项的 ValueMember 值;赋值按值定位选中项。赋 null 或在数据里匹配不到任何项时,清空选中并经 SelectedIndex 属性触发一次 SelectedIndexChanged。 |
| TextSelector | Func&lt;object, string&gt; | null | 自定义每项显示文本的提取函数;为 null 时调用项的 ToString()。 |
| MultiSelect | bool | false | 是否允许多选;开启后按住 Ctrl 点击可增删选择。关闭时只保留当前单选行。 |
| SelectedIndex | int | -1 | 当前单选/焦点行索引;赋值会清空多选集合并滚动到该行,触发 SelectedIndexChanged。 |
| SelectedItem | object | null | 当前选中项;赋值等价于按 IndexOf 设置 SelectedIndex。 |
| SelectedIndices | IEnumerable&lt;int&gt; | 空集合 | 只读,当前所有被选中的行索引(多选时包含 Ctrl 点选的行)。 |
| ItemHeight | int | 32 | 只读虚属性,行高,按 DPI 缩放(96 下 32 像素,192 下 64);派生类可重写(如 FluentListView 详情模式为 30,同样随 DPI 缩放)。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| SelectedIndexChanged | 选择变化时触发:鼠标点选、键盘导航或代码设置 SelectedIndex。 |
| ItemClicked | 鼠标左键点击某一行时触发(在 SelectedIndexChanged 之后)。 |

### 示例

```csharp
var list = new FluentListBox { Size = new Size(240, 190) };
foreach (string s in new[] { "Azure", "Bing", "Copilot", "Edge", "GitHub", "Windows" })
{
    list.Items.Add(s);
}
list.SelectedIndex = 0;
var state = new FluentLabel { Text = "Azure", AutoSize = true };
list.SelectedIndexChanged += (s, e) =>
    state.Text = list.SelectedItem != null ? list.SelectedItem.ToString() : "(none)";

// 多选:Ctrl + 点击
var multi = new FluentListBox { Size = new Size(240, 190), MultiSelect = true };
foreach (string s in new[] { "Red", "Green", "Blue", "Cyan" })
{
    multi.Items.Add(s);
}
multi.SelectedIndexChanged += (s, e) =>
{
    foreach (int i in multi.SelectedIndices)
        Console.WriteLine(multi.Items[i]);
};

// 自定义对象 + 文本提取
var dates = new FluentListBox { Width = 240 };
dates.TextSelector = item => ((DateTime)item).ToString("d");
dates.Items.Add(new DateTime(2026, 11, 1));
dates.Items.Add(new DateTime(2026, 12, 25));

// 标准数据绑定(与原生 ListBox 同语义)
var bound = new FluentListBox { Width = 240, DisplayMember = "Name", ValueMember = "Id" };
bound.DataSource = users;                          // List<T>/BindingList<T>/BindingSource/DataTable…
bound.SelectedIndexChanged += (s, e) => Console.WriteLine(bound.SelectedValue);

Controls.Add(list);
Controls.Add(multi);
Controls.Add(dates);
Controls.Add(bound);
```

### 备注

- 默认尺寸 220×160;键盘 Up/Down 移动选择,Home/End 跳到首/末行;设置 SelectedIndex 会自动滚动确保可见。获焦与失焦都会重绘,焦点框不会留在已经失去焦点的列表上。
- 滚动仅靠鼠标滚轮,不绘制滚动条;自定义行绘制可重写受保护的 `PaintItem(Graphics, int, RectangleF)`。
- 数据绑定经 BindingContext/CurrencyManager 解析:绑定后默认选中第 0 项;同一数据源的多个列表控件选中位置互相同步;IBindingList/BindingSource 的增删实时刷新并钳制选择——列表变短把当前选中挤出范围时,清理走 SelectedIndex 属性,宿主会收到一次 SelectedIndexChanged;DataSource = null 恢复未绑定 Items。FluentListView 继承全部绑定能力。
- 绑定列表收缩到选中项之外、或换一份数据源导致选中项被丢弃时,`SelectedIndexChanged` 照常触发(索引通过属性回落),宿主不会拿着一个已经不存在的行;条目减少、控件放大或改变尺寸都会把滚动偏移夹回内容范围,视图不会停在空白处。
- 自带的 `Items` 是 `FluentItemList`:`Add`/`Insert`/`Remove`/`RemoveAt`/`RemoveRange`/`Clear`、索引器赋值与 `AddRange` 这类批量方法都会上报控件,整批只上报一次,批量填充只重绘一次;列表缩短时越界的选择索引被剔除,越界的当前选中经公开的 SelectedIndex 属性清空并触发一次事件,滚动偏移同时夹回内容范围。选择按索引记账,中间删掉一项后高亮留在原位置而不是跟着条目走,与原生 ListBox 一致。把外部列表赋给 `Items` 时该列表的修改无法被感知,改完调用公开方法 `RefreshItems()` 重读列表并做同样的校对。
- 滚轮滚动之后,悬停高亮指向光标下那一行:滚轮把行从静止的指针下面推过去,高亮跟着行走,不会留在原来的行号上。
- 悬停高亮换行时只重绘进出的两行,不是整表:长列表上来回晃鼠标不再每帧走完所有可见行。
- 设计器智能标记与原生 ComboBox 同款:选中控件点右上角小箭头,"使用数据绑定项"勾选切换两种模式。未勾选为"未绑定模式",提供"编辑项..."打开字符串集合编辑器(Items 可在设计器编辑并随窗体序列化);勾选为"绑定模式",提供"选择数据源"下拉(列出本窗体上的 BindingSource/DataSet 等数据组件,.NET Framework 与 .NET 6/8/10 进程外设计器均支持)及 DataMember/DisplayMember/ValueMember 直填项;取消勾选清掉 DataSource 并恢复未绑定 Items。.NET Framework 项目绑定模式另含"添加项目数据源..."打开数据源窗口,.NET 项目请用 VS 菜单"视图→其他窗口→数据源"新建。FluentListView 继承同款智能标记。

## FluentCheckedListBox

带复选框的 Fluent 列表框。继承 `FluentListBox` 的列表显示、单选/多选、滚动、键盘、数据绑定和智能标记,每行左侧增加一个 17px 复选框。

适合权限、功能开关、任务清单等“同一列表既要选择又要勾选”的场景。如果只有几个独立选项,用多个 `FluentCheckBox` 更直观;如果需要树形层级勾选,当前库没有提供对应组件。

### 快速开始

```csharp
using System;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Controls;

public sealed class CheckedListDemoForm : Form
{
    public CheckedListDemoForm()
    {
        Text = "CheckedListBox demo";
        ClientSize = new Size(420, 300);

        var list = new FluentCheckedListBox
        {
            Location = new Point(20, 20),
            Size = new Size(240, 200),
            ThreeState = true
        };
        foreach (string text in new[] { "设计器", "工具箱", "数据绑定", "深色模式" })
            list.Items.Add(text);
        list.SetItemChecked(0, true);
        list.SetItemCheckState(1, CheckState.Indeterminate);

        var summary = new FluentLabel
        {
            Location = new Point(280, 20),
            AutoSize = true,
            Text = "已选: 0"
        };
        list.ItemCheck += (s, e) =>
        {
            Console.WriteLine(e.Index + ": " + e.CurrentValue + " -> " + e.NewValue);
            list.BeginInvoke(new Action(() =>
            {
                summary.Text = "已选索引: " + string.Join(", ", list.CheckedIndices);
            }));
        };
        summary.Text = "已选索引: " + string.Join(", ", list.CheckedIndices);

        Controls.AddRange(new Control[] { list, summary });
    }
}
```

`ItemCheck` 在状态提交前触发。上面的 `BeginInvoke` 把摘要更新排到消息队列中,因此读到的是提交后的状态。如果业务允许使用事件中的 `e.NewValue`,也可以按它先计算新状态,但不要把旧集合当成最终结果。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| CheckOnClick | bool | `true` | 鼠标点击复选框区域时是否切换状态;false 时仍可用空格切换 |
| ThreeState | bool | `false` | 鼠标/空格是否按三态循环;代码始终可设置 Indeterminate |
| CheckedItems | IList | 空快照,只读属性 | 所有非 Unchecked 项的当前快照;Indeterminate 也计入 |
| CheckedIndices | IEnumerable&lt;int&gt; | 空快照,只读属性 | 所有非 Unchecked 项的当前索引快照 |
| Items | IList | 空的 `FluentItemList` | 列表项;自带列表的运行时增删改会立即重绘并清掉越界的勾选索引;整体赋值会清空全部勾选状态 |
| DataSource / DataMember / DisplayMember / ValueMember / SelectedValue | 继承 | 同 FluentListBox | 标准 WinForms 数据绑定 |
| MultiSelect / SelectedIndex / SelectedItem / SelectedIndices | 继承 | 同 FluentListBox | 行选择能力,与勾选状态相互独立 |
| ItemHeight | int | `32`,只读虚属性 | 行高;复选框和文字在该行内垂直居中 |

`CheckedItems` 与 `CheckedIndices` 每次读取都会生成新集合,不是实时视图。保存集合引用后,后续勾选变化不会自动反映到旧引用中。

### 方法

| 方法 | 说明 |
| --- | --- |
| `bool GetItemChecked(int index)` | 非 Unchecked 返回 true;Checked 与 Indeterminate 都返回 true |
| `void SetItemChecked(int index, bool value)` | true 设为 Checked,false 设为 Unchecked |
| `CheckState GetItemCheckState(int index)` | 读取精确三态;未记录的状态视为 Unchecked |
| `void SetItemCheckState(int index, CheckState value)` | 请求设置三态;与当前值不同才触发 ItemCheck |
| `void RefreshItems()` | 重读 Items 并执行同款校对:清掉越界的勾选索引、把滚动夹回内容、重绘;编辑过赋给 Items 的外部列表之后调用 |

索引必须在 `[0, Items.Count - 1]` 内,否则抛出 `ArgumentOutOfRangeException`。`SetItemCheckState` 只接受 `CheckState.Unchecked`、`Checked`、`Indeterminate`;事件处理器把 `e.NewValue` 改成非法枚举值也会抛异常。

### 事件

| 事件 | 说明 |
| --- | --- |
| ItemCheck | 请求的状态与当前状态不同时,在提交前触发;可取消或改写结果 |
| SelectedIndexChanged | 选中行变化时触发;勾选变化本身不一定改变选中行 |
| ItemClicked | 鼠标点击某一行时触发,与 CheckOnClick 是否开启无关 |

#### 取消或覆盖一次勾选

```csharp
list.ItemCheck += (s, e) =>
{
    // 禁止勾选第 2 项
    if (e.Index == 1)
        e.NewValue = e.CurrentValue;

    // 把所有“勾选”改成“不确定”
    if (e.Index == 2 && e.NewValue == CheckState.Checked)
        e.NewValue = CheckState.Indeterminate;
};
```

事件顺序为“当前状态 → 请求状态 → 事件处理 → 最终提交”。因此:

- `e.CurrentValue` 是修改前状态。
- `e.NewValue` 初始是请求状态,可改写。
- 把 `e.NewValue` 设为 `e.CurrentValue` 可取消。
- 相同状态重复赋值不会触发事件。
- 不建议在事件中递归调用 `SetItemCheckState` 或同时增删列表项。

如果需要在最终状态提交后更新业务模型,可以用 `BeginInvoke` 延迟读取,或由设置方法返回后自行同步:

```csharp
list.ItemCheck += (s, e) => list.BeginInvoke(new Action(() =>
{
    bool finalChecked = list.GetItemChecked(e.Index);
    UpdateBusinessState(e.Index, finalChecked);
}));
```

### 鼠标与键盘操作

默认不会在打开窗体时自动选中第一项,请先设置 `SelectedIndex` 或由用户点击一行,空格才会作用于当前选中项。

| 操作 | 结果 |
| --- | --- |
| 点击行左侧 x ∈ [8, 30) 的复选框区域 | CheckOnClick = true 时切换勾选 |
| 点击复选框以外的文本区域 | 只改变行选择,不切换勾选 |
| 空格 | 切换当前选中行的勾选状态,不受 CheckOnClick 限制 |
| 上下方向键 / Home / End | 移动选中行,不切换勾选 |
| Ctrl + 点击 | MultiSelect = true 时增删行选择,与勾选分别保存 |

`ThreeState = true` 时点击/空格循环为:未选 → 选中 → 不确定 → 未选。`ThreeState = false` 时只在未选/选中间切换,但代码仍可设置不确定态。

### 数据绑定示例

```csharp
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Controls;

public sealed class Option
{
    public int Id { get; set; }
    public string Name { get; set; }
}

var options = new BindingList<Option>
{
    new Option { Id = 1, Name = "接收通知" },
    new Option { Id = 2, Name = "启用同步" }
};

var bound = new FluentCheckedListBox
{
    Size = new Size(280, 160),
    DataSource = options,
    DisplayMember = "Name",
    ValueMember = "Id"
};
bound.SetItemChecked(0, true);
```

列表项绑定与 `FluentListBox` 相同,但**勾选状态不会自动绑定到数据对象的 bool 属性**,需要业务代码自己读写(通过 SetItemChecked / ItemCheck)。

### 绑定与动态列表限制

勾选状态跟着数据对象走,但仍有这些边界:

- 每一行同时记住它当时对应的那个对象;在中间插入、删除或重排之后,状态跟着对象移动,不会把邻行的勾选落到你脚下。
- 配对从上一次命中的位置往后找,所以重复条目各归各的:第二个 "A" 不会拿走第一个 "A" 的勾选。
- 列表缩短时,被删那行的状态一起消失;配不到对象的新行以未勾选起头。
- 整体替换 `Items`、换绑另一份列表实例都会重建全部行,勾选全部归零。
- `BindingList<T>` / `BindingSource` 的增删触发一次重排;就地修改条目对象的内容(仍是同一引用)不影响归属,改完调用 `RefreshItems()` 重绘即可。

换一批数据(整体替换列表或改绑另一份数据源)之后如需保持勾选,用稳定 Id 自己保存状态,新列表就位后重新应用:

```csharp
var checkedIds = new HashSet<int>();
for (int i = 0; i < list.Items.Count; i++)
{
    var option = (Option)list.Items[i];
    if (checkedIds.Contains(option.Id)) list.SetItemChecked(i, true);
}

list.ItemCheck += (s, e) =>
{
    var option = (Option)list.Items[e.Index];
    if (e.NewValue != CheckState.Unchecked) checkedIds.Add(option.Id);
    else checkedIds.Remove(option.Id);
};
```

只要还是同一份列表,排序与插入都不需要再保存 Id——状态按对象回到原位;上面这套只在换列表实例时才必要。

### 设计器使用

- 沿用 `FluentListControlDesigner`,智能标记提供“使用数据绑定项”和“编辑项...”。取消绑定模式后,“编辑项...”打开字符串集合编辑器,适合普通字符串列表。
- Items、DataSource、DisplayMember、ValueMember 等可设计器序列化。
- **勾选状态当前不随窗体设计器持久化**。重新打开窗体后,需在窗体构造或 Load 事件中调用 SetItemChecked/SetItemCheckState。
- ThreeState、CheckOnClick 可在属性窗口 Behavior 分类设置。
- 默认不选中第一项;需要空格键立即勾选时,先通过代码或用户点击设置 `SelectedIndex`。

### 常见坑

- `GetItemChecked()` 对 Indeterminate 返回 true;需要精确三态时用 `GetItemCheckState()`。
- `ItemCheck` 不是“提交后通知”,在事件内读取控件状态可能还是旧值。
- `CheckOnClick = false` 只关闭鼠标勾选,不会关闭空格键。
- 行选择与勾选是两套状态;读取 CheckedIndices 不等于 SelectedIndices。
- 复选框不会为图标或自定义内容预留额外空间;自定义 PaintItem 时应保留左侧约 34px 文字起点。

## FluentListView

Fluent 列表视图:继承 `FluentListBox`,列表模式行为完全一致;开启 DetailsView 后在表头下按等宽文本列渲染详情行。

### 属性

仅列出本类新声明的属性,其余继承自 FluentListBox(Items、SelectedIndex、MultiSelect 等)。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Columns | FluentListViewColumnCollection | 空列表 | 列标题集合;Add/AddRange/索引器改动都会立即重绘表头。各列宽度均分控件宽度。 |
| SubItemSelector | Func&lt;object, string[]&gt; | null | 从数据项提取各列单元格文本;为 null 时详情行退回单文本绘制。 |
| DetailsView | bool | false | 是否启用详情(多列)模式;开启且有列标题时显示 30 像素表头,行高变为 30。 |
| ItemHeight | int | 详情模式 30,否则 32 | 只读,重写自 FluentListBox。 |

### 事件

继承 FluentListBox 的 SelectedIndexChanged 与 ItemClicked,本类未新增事件。

### 示例

```csharp
var listView = new FluentListView { Size = new Size(560, 200), DetailsView = true };
listView.Columns.AddRange(new[] { "Name", "Publisher", "Year" });
listView.SubItemSelector = item => (string[])item;
listView.Items.Add(new[] { "Windows Terminal", "Microsoft", "2019" });
listView.Items.Add(new[] { "PowerToys", "Microsoft", "2019" });
listView.Items.Add(new[] { "7-Zip", "Igor Pavlov", "1999" });
listView.SelectedIndex = 0;
listView.SelectedIndexChanged += (s, e) =>
{
    var row = (string[])listView.SelectedItem;
    if (row != null) Console.WriteLine(row[0]);
};

// 详情模式同样可以绑定 DataTable,SubItemSelector 从 DataRowView 取列
var boundView = new FluentListView { Size = new Size(560, 200), DetailsView = true };
boundView.Columns.AddRange(new[] { "Id", "Name" });
boundView.SubItemSelector = item =>
{
    var row = (DataRowView)item;
    return new[] { row["Id"].ToString(), row["Name"].ToString() };
};
boundView.DataSource = usersTable;

Controls.Add(listView);
Controls.Add(boundView);
```

### 备注

- 详情模式的表头高度与行高一起按 DPI 缩放,行高取 `Scale(30)`、表头取 `Scale(30)`;列表模式下沿用 FluentListBox 的 `Scale(32)`。
- 往 `Columns` 里成批加列(AddRange)只在结束时重绘一次,单条增删改则每次都重绘。
- 列宽为控件宽度平均分配,不支持拖动调整列宽或点击表头排序。
- DetailsView = false 或未添加 Columns 时,绘制与交互和 FluentListBox 完全相同。

## FluentTreeNode

`FluentTreeView` 的数据节点(普通类,非控件)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | null | 节点显示文本;已挂到树上的节点改文本会立即重绘该行。 |
| Icon | SymbolRegular | SymbolRegular.Empty | 节点图标;为 Empty 时不绘制图标;改图标同样立即重绘该行。 |
| Tag | object | null | 任意附加数据。 |
| IsExpanded | bool | false | 是否展开子节点;修改后所属树自动重新展平可见行并重绘。 |
| Nodes | FluentTreeViewNodeCollection | 空列表 | 子节点集合;运行时增删或替换节点会立即重新展平并刷新所属树。 |

构造函数:`FluentTreeNode()`、`FluentTreeNode(string text)`、`FluentTreeNode(string text, params FluentTreeNode[] children)`。

## FluentTreeView

Fluent 树视图:层级缩进 + 箭头(chevron)展开/折叠,微妙悬停与选中行强调色竖条。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| RootNodes | FluentTreeViewNodeCollection | 空列表 | 根节点集合;运行时增删或替换节点会立即重新展平可见行并重绘,无需手工调用 Rebuild()。 |
| SelectedNode | FluentTreeNode | null | 当前选中节点;变化时触发 SelectedNodeChanged。把选中的节点(或其祖先)从集合里移除时,选中自动清空并触发一次 SelectedNodeChanged。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| SelectedNodeChanged | 选中节点变化时触发:点击节点、键盘导航或代码设置 SelectedNode。 |
| NodeExpandedChanged | 节点展开状态变化时触发:点击箭头或按左/右方向键。 |

公开方法:`void Rebuild()` —— 按 RootNodes 与各节点 IsExpanded 重新展平可见行并重绘;集合与节点属性的改动已会自动触发,只在绕过这些集合自己另存了节点引用做批量改动时才需要调用。

### 示例

```csharp
var tree = new FluentTreeView { Size = new Size(300, 220) };
var work = new FluentTreeNode("Work documents") { Icon = SymbolRegular.Folder24, IsExpanded = true };
work.Nodes.Add(new FluentTreeNode("Quarterly report.docx") { Icon = SymbolRegular.Document24 });
work.Nodes.Add(new FluentTreeNode("Budget.xlsx") { Icon = SymbolRegular.Document24 });
var pictures = new FluentTreeNode("Pictures",
    new FluentTreeNode("Vacation 2026",
        new FluentTreeNode("beach.png") { Icon = SymbolRegular.Image24 }),
    new FluentTreeNode("profile.jpg") { Icon = SymbolRegular.Image24 })
{ Icon = SymbolRegular.Image24, IsExpanded = true };
tree.RootNodes.Add(work);
tree.RootNodes.Add(pictures);

var state = new FluentLabel { Text = "Select a node", AutoSize = true };
tree.SelectedNodeChanged += (s, e) =>
    state.Text = tree.SelectedNode != null ? tree.SelectedNode.Text : "(none)";
tree.NodeExpandedChanged += (s, e) => Console.WriteLine("expand/collapse");

Controls.Add(tree);
Controls.Add(state);
```

### 备注

- 行高 30 像素、每层缩进 18 像素,两者都按 DPI 缩放;点击行首箭头区域(约 18 像素宽)切换展开,点击其余区域选中节点。获焦与失焦都会重绘焦点框,悬停换行只重绘进出的两行。
- `RootNodes` 与每个节点的 `Nodes` 是专用集合类型 `FluentTreeViewNodeCollection`,派生自 `Collection<T>`:`Add`/`Insert`/`Remove`/`RemoveAt`/`Clear`、索引器与 `Count` 照旧可用,另提供 `AddRange(IEnumerable<T>)`(整批只重新展平一次);`Sort`、`BinarySearch` 等 `List<T>` 特有成员不再提供。
- 绑定完成后仍可继续改树:增删根节点、增删任意层子节点、替换节点、切换 `IsExpanded`、改 `Text`/`Icon`,控件都会即时重绘;集合改动无需再调用 `Rebuild()`。已脱离树的节点(被移除或从未加入)改动不影响任何控件。
- 键盘:Up/Down 在可见行间移动,Right 展开选中节点,Left 折叠;滚轮滚动,不绘制滚动条。
- 用 Up/Down 移动选择会把新选中行滚动进视口,选中行不会再永久停在屏幕外;折叠节点使可见行变少、或控件放大之后,滚动偏移自动夹回当前内容高度。
- 折叠父节点不会丢掉选中:节点只是被隐藏,并没有离开树,`SelectedNode` 原样保留,重新展开后选中仍在当初那个节点上;真正把节点移除(或换掉整个节点集)才会清空选中并重报 `SelectedNodeChanged`。滚轮滚动后悬停高亮同样跟着行走,与列表框一致。

## FluentDataGridView

Fluent 主题的 `DataGridView` 派生类:用主题调色板统一驱动表头、行、交替行、网格线、选中色,并对原生滚动条换肤。

### 属性

本类未声明新的公开属性,完整继承标准 `DataGridView` 的全部属性(Columns、Rows、DataSource、DefaultCellStyle 等)。构造函数预设了以下默认值:

| 继承属性 | 构造时预设值 |
| --- | --- |
| BorderStyle | BorderStyle.None |
| CellBorderStyle | SingleHorizontal(仅水平分隔线) |
| ColumnHeadersBorderStyle | Single |
| RowHeadersVisible | false |
| EnableHeadersVisualStyles | false |
| AllowUserToAddRows | false |
| AllowUserToResizeRows | false |
| SelectionMode | FullRowSelect |
| MultiSelect | false |
| AutoSizeColumnsMode | Fill |
| ColumnHeadersHeight | 36(且 DisableResizing) |
| RowTemplate.Height | 32 |
| DoubleBuffered | true |

### 事件

本类未声明新事件,继承标准 DataGridView 事件(CellClick、SelectionChanged、CellPainting 等)。

### 示例

```csharp
var grid = new FluentDataGridView { Size = new Size(640, 220) };
grid.Columns.Add("Product", "Product");
grid.Columns.Add("Category", "Category");
grid.Columns.Add("Price", "Price");
grid.Rows.Add("Surface Pro", "Hardware", "$999");
grid.Rows.Add("Surface Laptop", "Hardware", "$1299");
grid.Rows.Add("Arc Mouse", "Accessory", "$79");
grid.SelectionChanged += (s, e) =>
{
    if (grid.CurrentRow != null)
        Console.WriteLine(grid.CurrentRow.Cells[0].Value);
};

Controls.Add(grid);
```

### 备注

- 换肤范围:背景/单元格/交替行/表头的底色与文本色、选中色、网格线色均由当前主题调色板计算,主题切换时自动重新应用;单元格内边距固定为左右 8 像素。
- 单元格文本由控件用 GDI+ 自绘(重写 OnCellPainting),以兼容 Mica 等系统背景下的透明合成;自定义 CellPainting 事件处理时注意此默认绘制已被接管。接管只针对文本列:按钮、复选框、图像、链接与模板列一律先放行宿主事件、再交回原生绘制,复选框不会被画成一段文字。
- 垂直/水平滚动条通过窗口子类化用 Fluent 样式重绘,内容首次溢出时才出现的滚动条也会被自动挂钩。
- 原生滚动条子窗口在 `SetScrollInfo` 内部直接搬移通道,不给子类化窗口过程发 `WM_PAINT`(`RedrawWindow(RDW_UPDATENOW)` 对这种子窗口同样不投递),因此重绘必须走 `InvalidateRect` + `UpdateWindow`(1.4.1 修复滚动条残影的根因)。

## FluentTransfer

双列互选拾取器:左列候选、右列已选,中间最多四个移动按钮,支持单选/多选与整体搬运,派生自 `Panel`。

与 `FluentCheckedListBox` 的区别:后者在单个列表内用勾选表达结果,前者用"移动"把结果直接沉淀为右列列表,读取 `TargetItems` 即得最终集合,无需再同步勾选状态。适合角色成员管理、标签挑选、字段映射一类"从候选池取出一批"的场景。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | IList | 内置空 `FluentItemList` | 源列数据。get 返回当前生效的活引用;自带列表的增删改会立即刷新左列与标题计数;赋值整体替换(null 回落为内置空列表)并重排布局 |
| TargetItems | IList | 内置空 `FluentItemList` | 目标列数据;行为与 Items 相同,增删改同样立即刷新右列与标题计数 |
| SourceTitle | string | Available | 左列标题,绘制时自动追加 "(数量)" 后缀 |
| TargetTitle | string | Selected | 右列标题,同样带 "(数量)" 后缀 |
| CanMultipleSelect | bool | true | 两个列表是否允许 Ctrl 多选 |
| ShowAllButtons | bool | true | 是否显示两个"全部移动"按钮;false 时仅保留移动选中项按钮并重新垂直居中 |
| SelectedSourceItems | IList | 只读 | 源列当前选中项的快照,按列表顺序;无选择时为空集合 |
| SelectedTargetItems | IList | 只读 | 目标列当前选中项的快照 |

### 事件

| 事件 | 说明 |
| --- | --- |
| Transferred | 移动提交后触发一次,是控件的默认事件(DefaultEvent) |

#### FluentTransferEventArgs / TransferDirection

| 成员 | 类型 | 说明 |
| --- | --- | --- |
| Items | IList | 本次被移动的项,顺序与它们在目标列中的排列一致 |
| Direction | TransferDirection | Forward 表示源列到目标列,Back 表示目标列回源列 |

TransferDirection 只有两个成员:`Forward`、`Back`。

### 方法

| 方法 | 说明 |
| --- | --- |
| `void MoveSelected()` | 把源列选中项移到目标列顶部;无选中时什么都不做,也不触发 Transferred |
| `void MoveAll()` | 把源列全部项追加到目标列末尾;源列为空时什么都不移动,也不触发 Transferred |
| `void MoveSelectedBack()` | 把目标列选中项移到源列顶部;无选中时什么都不做,也不触发 Transferred |
| `void MoveAllBack()` | 把目标列全部项追加到源列末尾;目标列为空时什么都不移动,也不触发 Transferred |
| `void RefreshItems()` | 让两侧列表各自重读 Items 并校对选择、滚动与重绘,随后重排面板;编辑过赋给 Items/TargetItems 的外部列表后调用 |

### 示例

```csharp
var transfer = new FluentTransfer
{
    Size = new Size(520, 260),
    SourceTitle = "Available fonts",
    TargetTitle = "Installed"
};
foreach (string font in new[] { "Segoe UI", "Arial", "Consolas", "Cascadia Code" })
    transfer.Items.Add(font);
transfer.TargetItems.Add("Microsoft YaHei");

transfer.Transferred += (s, e) =>
{
    string side = e.Direction == TransferDirection.Forward ? "right" : "left";
    Console.WriteLine(e.Items.Count + " item(s) moved " + side);
};

// Ctrl 多选后可从快照读取选中项
transfer.CanMultipleSelect = true;
IList picked = transfer.SelectedSourceItems;

// 代码触发一次正向移动,等价于点击 "→" 按钮
transfer.MoveSelected();
```

### 备注

- 左右两列是真实的 `FluentListBox`(32 像素行高、滚轮滚动、不绘制滚动条);列表项文本走 ToString(),控件未暴露 TextSelector。
- 默认尺寸 520×260,内边距 Padding 8;标题带高 24 像素,中间按钮列宽 44 像素,列间距 8 像素,每列列表最小宽度 60 像素。
- 移动选中项时按索引从后向前逐个插到目标列表首位,因此一批移动后仍保持原有的相对顺序;"全部移动"则按源列顺序追加到目标列末尾。
- Transferred 在数据变更完成、源列选择清空之后触发,处理器内可直接读 Items/TargetItems 得到最终状态;每次移动清空的是出发列的选择(多选集合一并清掉)。
- Items 与 TargetItems 是活引用:按钮的增删直接落在你传入的列表上,不是拷贝;两个属性均为 Browsable(false) 且不随设计器序列化,数据须在代码里填充。
- 标题后的 "(数量)" 绘制在面板表面:经本控件完成的移动(按钮或 Move 方法)会让面板连同两个列表一起重绘,"Available (n)/Selected (n)" 计数立即更新;运行时直接改自带的 Items/TargetItems 同样如此——两份列表的上报会一起刷新所在侧的 `FluentListBox`(选择、滚动、行)与面板计数,不必再手动 Invalidate()。赋的是外部列表时没有这种上报,改完调用本控件的 `RefreshItems()`。
- 中间四个按钮是 Secondary 外观的 `FluentButton`(图标 ArrowRight24、ArrowStepOver20、ArrowLeft24、ArrowStepBack20),TabStop 为 false,键盘焦点由两个列表承担。

## FluentPagination

页码导航条:右对齐的数字按钮组,页数多时按省略号折叠,配上一页/下一页箭头,左侧可选 "起-止 / 总数" 汇总文字。

控件只决定"当前在第几页",数据切片要自己在 PageIndexChanged 里完成。与 `FluentStepBar` 的区别:后者表达线性流程的进度,前者是分页列表的随机跳转器,可以点任意页码。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| DataCount | int | 0 | 条目总数;负值钳为 0 |
| PageSize | int | 10 | 每页条目数;小于 1 钳为 1 |
| PageIndex | int | 1 | 当前页,从 1 起;赋值钳位到 [1, PageCount],钳位后的值与当前值不同才触发 PageIndexChanged |
| PageCount | int | 只读 | 总页数,ceil(DataCount / PageSize),最小为 1 |
| MaxPageButtons | int | 5 | 页码按钮窗口大小;小于 1 钳为 1 |
| ShowSummary | bool | true | 是否在左侧绘制 "起-止 / 总数";DataCount 为 0 时显示 "0-0 / 0" |

### 事件

| 事件 | 说明 |
| --- | --- |
| PageIndexChanged | 当前页真正变化后触发(点击、键盘或属性赋值),是控件的默认事件(DefaultEvent) |

#### FluentPaginationEventArgs

| 成员 | 类型 | 说明 |
| --- | --- | --- |
| PageIndex | int | 新的当前页码,从 1 起(不是从 0 起的索引) |
| PageCount | int | 事件发生时的总页数 |

### 方法

| 方法 | 说明 |
| --- | --- |
| `void GoPrevious()` | 翻到上一页;已在第一页时无效果 |
| `void GoNext()` | 翻到下一页;已在最后一页时无效果 |

### 示例

```csharp
var pager = new FluentPagination
{
    Size = new Size(560, 40),
    DataCount = 437,
    PageSize = 10
};
pager.PageIndexChanged += (s, e) =>
{
    int first = (e.PageIndex - 1) * pager.PageSize;   // PageIndex 从 1 起
    LoadRows(first, pager.PageSize);
    Console.WriteLine("page " + e.PageIndex + " of " + e.PageCount);
};

// 紧凑内嵌布局:隐藏汇总、收窄页码窗口
var compact = new FluentPagination
{
    Size = new Size(300, 38),
    ShowSummary = false,
    MaxPageButtons = 3,
    DataCount = 260
};
compact.GoNext();
```

### 备注

- 默认尺寸 460×38;按钮高 30 像素、间距 6 像素,整组按钮右对齐。
- 汇总文字画在按钮组左侧剩下的空间里(与第一颗按钮留 12 像素间隙),放不下时直接裁切而不是省略号。默认参数下建议控件宽度不少于 560 像素,否则 "1-10 / 437" 这类汇总会被截断;空间紧张时把 ShowSummary 关掉。
- 折叠规则:总页数 ≤ MaxPageButtons + 2 时全部页码直接铺开;否则显示 1、省略号、以当前页为中心的 MaxPageButtons − 2 滑动窗口、省略号、末页。省略号是占位符,不可点击。
- 修改 DataCount 或 PageSize 会内部重新钳位 PageIndex;若钳位导致页码变化,同样触发 PageIndexChanged。
- 第一页时上一页箭头禁用、最后一页时下一页箭头禁用(灰色图标且不响应点击);当前页按钮画成主题强调色实心块加粗体文本。
- 键盘:控件获得焦点后 Left/Right 翻上/下一页,Home/End 跳首/末页,获焦时整组按钮外围有焦点环;鼠标点击要求在同一颗按钮上按下并抬起才生效。

## FluentPropertyGrid

反射驱动的属性编辑网格:把任意普通对象绑定到 `SelectedObject`,即按 `System.ComponentModel` 特性生成可折叠分组、名称/值两列的编辑表格,底部带说明条,写回直接落在对象属性上。

与原生 `PropertyGrid` 相比,它由本库主题调色板全程驱动、行自绘,值单元格内嵌的是本库编辑器(FluentCheckBox/FluentComboBox/FluentNumberBox/FluentTextBox),风格与其余控件统一;适合设置面板、检查器窗口。字段集合固定、需要精确布局的表单,手工摆控件仍然更直接。

### 属性

#### 数据与选择

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SelectedObject | object | null | 被编辑的对象,是 DefaultProperty。行集来自 TypeDescriptor.GetProperties 的 IsBrowsable 属性;赋相同引用直接忽略;更换对象时打开的编辑器被放弃且不提交,选择清空 |
| SelectedProperty | string | 只读 | 当前选中属性行的 DisplayName;无选中或选中的是类别头时为空字符串 |
| RowCount | int | 只读 | 当前生成的行数,含类别头;被折叠分组的属性行不计入 |

#### 布局与行为

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SortMode | FluentPropertyGridSortMode | Categorized | 分组方式;赋值重建行 |
| ShowToolbar | bool | true | 顶部 26 像素工具条:分类、A-Z、刷新三个按钮,点击即切换 SortMode 或调用 Reload |
| ShowHelp | bool | true | 底部 44 像素说明条,显示选中行的标题与 Description |
| SplitterPercent | int | 42 | 名称列宽度占比,钳位到 [20, 80];名称列最小 70 像素(逻辑值) |
| IsReadOnly | bool | false | 叠加在每个属性自身只读状态之上的全局禁编辑开关 |

### 事件

| 事件 | 说明 |
| --- | --- |
| PropertyChanged | 属性值写入成功后触发(控件默认事件,DefaultEvent 即指向它)。e.PropertyName 是行的 DisplayName 而非 CLR 成员名;SetValue 抛异常时被静默吞掉,事件不触发;提交值与属性当前值 Equals 相等时视为未改动,不调用 setter、不触发本事件,仅重绘 |

#### FluentPropertyGridSortMode

| 成员 | 说明 |
| --- | --- |
| Categorized | 按 descriptor.Category 分组,组名忽略大小写 A-Z 排序,组内属性行按 DisplayName 排序;类别头可点击折叠/展开 |
| Alphabetical | 无头的平铺列表,按 DisplayName 忽略大小写 A-Z 排序 |

#### FluentPropertyGridValueChangedEventArgs

| 成员 | 类型 | 说明 |
| --- | --- | --- |
| PropertyName | string | 被写入的属性的 DisplayName |
| OldValue | object | 写入前的值(写入前再读一次 GetValue 取得) |
| NewValue | object | 请求写入并成功落地的值 |

#### System.ComponentModel 特性如何影响行

| 特性 | 效果 |
| --- | --- |
| [Category("...")] | 决定分组与头标题。未标注时 descriptor.Category 为空字符串,Categorized 模式下这些属性聚到一个空标题组,排最上方;建议为每个可编辑属性标注 |
| [DisplayName("...")] | 名称列文本,也是 PropertyChanged 的 e.PropertyName、SelectedProperty 的值来源;未标注回落为成员名 |
| [Description("...")] | 底部说明条第二行的内容 |
| [Browsable(false)] | 该属性完全不出现在网格中 |
| [ReadOnly(true)] | 行文本按禁用色绘制;值列不弹编辑器;bool 行点名称列/空格同样无效(与 IsReadOnly 共用一道写入门禁) |
| [DefaultValue(...)] | 当前值不等于默认值时(ShouldSerializeValue 为 true)属性名加粗,表示"已修改" |

### 方法

| 方法 | 说明 |
| --- | --- |
| `void Reload()` | 从对象重新读取全部值并重建行,保留分组折叠与选中位置;先提交打开中的编辑器 |
| `void ExpandAll()` | 展开所有被折叠的类别 |
| `void CollapseAll()` | 折叠所有类别(仅 Categorized 模式有意义) |
| `bool SelectProperty(string name)` | 按 DisplayName 或成员名(忽略大小写)选中属性行并滚动到可视区;属性藏在已折叠的类别里时先展开该类别再定位;找不到返回 false |

### 编辑器与提交链

同一时刻只存在一个编辑器,悬浮在选中行的值单元格上,其余时间整个网格是自绘的。编辑器按属性类型选择:

| 属性类型 | 编辑器 | 提交时机 |
| --- | --- | --- |
| bool | FluentCheckBox | 编辑器的勾选状态一变就提交并关闭;直接点击行名称列或按空格则不打开编辑器,原地翻转提交 |
| 任意枚举 | FluentComboBox(项为 Enum.GetNames) | 选中某项即提交 |
| int / long / short / byte / uint / ulong / ushort / sbyte / double / float / decimal | FluentNumberBox | Enter 提交,失焦提交,Esc 取消 |
| 其他 TypeConverter 支持从 string 转换的类型 | FluentTextBox | Enter 提交,失焦提交,Esc 取消 |
| 其余类型 | 无 | 点击值列无任何反应 |

提交链:编辑器内容转回属性类型(数值走 Convert.ChangeType,文本走 ConvertFromInvariantString,枚举走 Enum.Parse),再由 PropertyDescriptor.SetValue 写到对象上。转换抛异常(如文本框输入了非法值)时编辑器保持打开并全选内容,旧值保持不变;转换成功且解析出的值与属性当前值确实不同才写值、才触发 PropertyChanged——写入前会先读一次当前值,两者 Equals 相等即视为未改动,不调用 setter、不触发事件,仅重绘。因此光标进入编辑框再移开(没有真正改动)不会反复触发"应用变更"逻辑。滚动(滚轮、拖滑块、点轨道)、改变尺寸、调整 SplitterPercent 都会以"提交"方式关闭编辑器;按 Esc、更换 SelectedObject 则以"放弃"方式关闭。

### 示例

```csharp
public enum EditorDensity { Compact, Comfortable, Roomy }

public sealed class EditorSettings
{
    public EditorSettings()
    {
        Title = "Draft";
        ShowGridLines = true;
        ZoomPercent = 100;
        Density = EditorDensity.Comfortable;
        Created = new DateTime(2026, 1, 1);
    }

    [Category("Appearance")]
    [DisplayName("Title")]
    [Description("Caption shown in the title bar.")]
    public string Title { get; set; }

    [Category("Appearance")]
    [DefaultValue(true)]
    public bool ShowGridLines { get; set; }

    [Category("Layout")]
    [DefaultValue(100)]
    public int ZoomPercent { get; set; }

    [Category("Layout")]
    public EditorDensity Density { get; set; }

    // DateTime 有 TypeConverter 支持从字符串转换,落到文本框编辑器
    [Category("Data")]
    [ReadOnly(true)]
    public DateTime Created { get; private set; }

    [Browsable(false)]
    public string InternalKey { get; set; }
}

var settings = new EditorSettings();
var grid = new FluentPropertyGrid
{
    Size = new Size(340, 360),
    SelectedObject = settings,
    SplitterPercent = 38
};
grid.PropertyChanged += (s, e) =>
    Console.WriteLine(e.PropertyName + ": " + e.OldValue + " -> " + e.NewValue);

// 外部代码改了对象之后,网格不会自动感知,需手动刷新
settings.ZoomPercent = 150;
grid.Reload();

// 编程定位某一行
grid.SelectProperty("ZoomPercent");
```

### 备注

- 默认尺寸 300×420。各高度是 96 DPI 逻辑像素、按控件 DPI 缩放:类别头 24、属性行 23、工具条 26、说明条 44、滚动条槽宽 11、名称列最小 70。
- 行集完全由 TypeDescriptor 给出,控件没有手动增删行的 API。想让自定义类型动态多出几行,需实现 ICustomTypeDescriptor(或继承 CustomTypeDescriptor)注入额外 PropertyDescriptor;编辑器仍按属性类型与 TypeConverter 选择,提供可从 string 转换的自定义 TypeConverter 即可得到文本框编辑。
- 值列显示规则:null 显示 (null);数组显示 "N item(s)" 不展开内容;其余值经 Converter.ConvertToInvariantString;GetValue 抛异常时显示 {not available}。
- 说明条标题在 Categorized 模式为 "类别 | 属性名",Alphabetical 模式只有属性名;Description 为空时只显示标题行。
- 选中行是浅色底加左侧 2 像素强调色竖条;悬停行微妙高亮;名称/值两列间有竖分隔线,列宽不够时两端省略号截断。
- 滚动:滚轮每格 3 行;内容溢出时右侧出现细悬浮滑块,可拖动滑块或点击轨道空白翻页,没有原生滚动条。
- 按住悬浮滑块拖动时网格会接管鼠标捕获,指针滑出网格甚至滑出窗口仍在跟踪;在网格外松手,或捕获被系统拿走(Alt+Tab、弹出模态窗),拖拽都会即刻收尾,滑块不会粘在没有任何按键按下的指针上。
- 键盘:Up/Down 只在属性行之间移动,类别头被跳过、不会被选中(表头不是一个属性,选中它等于选中一个不存在的东西);Categorized 模式下 Left 折叠当前属性所在组并记住这一组,Right 把它重新展开;Enter/F2 对选中行开始编辑;空格翻转类别折叠或 bool 值;Esc 取消当前编辑。编辑器打开期间网格键盘导航被让位。
- `IsReadOnly = true` 与属性自身的 `[ReadOnly(true)]` 走同一道写入门禁:值列不弹编辑器、bool 行的名称列点击与空格键也不再原地翻转,行文本按禁用色绘制,可放心用作全局锁编辑。
- 网格数据不会随对象变化自动刷新,改完对象要调 Reload();更换 SelectedObject 也不会触发 PropertyChanged。
- 重建行表后选中跟随属性本身而不是它原来所在的行号:折叠或展开类别、在 Categorized 与 Alphabetical 之间切换都不会丢掉选中,也不会错位到别的行;会抛异常的 getter/setter 在 bool 原地翻转与编辑提交两条路径上都被接住,数值编辑器转换失败按无效编辑处理(编辑器保持打开、旧值不变)而不是抛出;复选框与下拉编辑器在失去焦点时同样提交。

## FluentTimelineState

`FluentTimelineItem.State` 的取值,决定节点圆点的配色、描环与图形颜色。

| 值 | 说明 |
| --- | --- |
| Default | 尚未开始的常规事件:浅灰软底圆点,外圈 1 像素细描边、图形取次要文本色,保证在白色卡片上也不会隐形 |
| Current | 进行中的步骤:强调色圆点,外罩一圈更浅的强调色光晕环(约 3 DIP),图形反白 |
| Done | 已完成:绿色成功色圆点,白色图形 |
| Failed | 被驳回或失败:红色警示色圆点,白色图形 |

## FluentConnectorMode

控制单个条目节点下方的连线段是否绘制。

| 值 | 说明 |
| --- | --- |
| Inherit | 交给所属时间线的 `ShowConnector` 开关决定(条目默认值) |
| Show | 无视时间线设置,始终绘制本条目下方的连线段 |
| Hide | 无论时间线怎么设置,本条目下方都不接线 |

无论取何值,最后一条记录下方永远不接线:它是链条的终点。

## FluentTimelineItem

时间线的单条记录:脊线上的一个状态节点,右侧依次是时间戳、标题、正文,末尾可选一块宿主自绘的内容带。普通类,不是控件;所有字符串属性的 null 赋值一律按空串处理。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Header | string | "" | 条目的主行文本,如 Manager approved;以加粗大字号绘制,空串隐藏该行 |
| Label | string | "" | 标题上方的小字时间戳或阶段标记(Caption 小字、三级文本色);空串隐藏 |
| Description | string | "" | 标题下方的正文,按文本列宽度自动换行;空串隐藏 |
| State | FluentTimelineState | Default | 节点状态,决定圆点配色,见 FluentTimelineState |
| Icon | SymbolRegular | SymbolRegular.Empty | 节点内绘制的图形;Empty 时圆点保持素面;图形按节点直径的约 55% 取号,与图标字体自身的点字号无关 |
| NodeSize | int | 0 | 本条目节点直径(DIP);0 表示跟随时间线的 NodeSize,其余值钳进 [6,64] |
| ColumnGap | float | NaN | 节点列与文本列的间距(DIP);NaN 跟随时间线,数值钳进 [0,512];属性窗格中不显示 |
| Connector | FluentConnectorMode | Inherit | 本条目下方连线段的显隐,见 FluentConnectorMode |
| ContentHeight | int | 0 | 正文下方预留给宿主自绘内容带的高度(DIP),钳进 [0,4096];0 表示没有内容带,ItemPainting 也不会为该条目触发 |
| Tag | object | null | 任意附加数据;赋值不触发重绘 |
| Text | string | "" | 条目的文本句柄,供以字符串挂数据的宿主使用;赋值不触发重绘 |

构造函数:`FluentTimelineItem(string header)`、`FluentTimelineItem(string label, string header)`、`FluentTimelineItem(string label, string header, string description)`。

### 备注

- 已挂进时间线的条目,改 Header/Label/Description/State/Icon/NodeSize/ColumnGap/Connector/ContentHeight 任意一项都会让所属时间线立即重绘,不需要任何手工刷新调用;从集合移除后条目与控件脱钩,再改属性不再牵动界面。
- 同一条目不能同时属于两个时间线:把已被别家占用的条目 Add/Insert 或经索引器放进另一条时间线会抛 ArgumentException;条目离开时间线(Remove、Clear、被替换)后归属清空,可以再次放进任何时间线。
- Tag 与 Text 是纯数据槽,写入既不重绘也不参与布局;其余属性的 setter 在新值与当前值相等时直接返回,不做多余失效。

## FluentTimeline

垂直时间线:审批链、操作日志、发货跟踪这类少量有序事件。每条记录把状态节点串在共享竖线上,右侧是时间戳、标题与正文,还可为单条记录留出一块宿主自绘的内容带。默认尺寸 420×240,不接收焦点;默认属性是 Items,默认事件是 ItemClick,Items 以内容形式随窗体序列化。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | FluentTimelineItemCollection | 空集合 | 自上而下的条目集合;集合的增删替换清空都会立即重绘,条目自身改动同样上报 |
| NodeSize | int | 14 | 节点直径(DIP),钳进 [6,64];条目可用自身 NodeSize 逐条覆盖 |
| ColumnGap | float | 12 | 节点列与文本列的间距(DIP),钳进 [0,512];传 NaN 回落默认值 12;条目可用自身 ColumnGap 覆盖 |
| ItemGap | int | 16 | 每条记录下方留出的空隙(DIP),钳进 [0,512];连线照常穿过这段空隙 |
| ShowConnector | bool | true | 是否绘制贯穿的竖线;关闭后每条记录只剩自己的节点,条目可用 Connector 逐条豁免 |
| AutoHeight | bool | false | 打开后控件只会变高,把高度抬到条目所需的 RequiredHeight;关闭时超出的列表保持裁切 |
| HoveredIndex | int | -1 | 只读。指针所在记录的条目索引;不在任何记录上或指针离开控件后为 -1 |
| RequiredHeight | int | 随内容 | 只读。当前宽度下全部条目所需的总高度(像素),读取会按需重建布局缓存 |

公开常量(均为 DIP 上限):`MaxNodeSize = 64`、`MaxColumnGap = 512`、`MaxItemGap = 512`、`MaxContentHeight = 4096`。

### 事件

| 事件 | 说明 |
| --- | --- |
| ItemClick | 左键在一条记录上按下时触发,携带条目与索引;点在空白处、右键或中键都不触发 |
| ItemPainting | 只为设置了 ContentHeight 的条目触发,宿主向该条目的内容带自绘,每个绘制帧各一次 |

#### FluentTimelineItemEventArgs

| 成员 | 类型 | 说明 |
| --- | --- | --- |
| Item | FluentTimelineItem | 被按下的条目 |
| Index | int | 它在 Items 中的位置 |

#### FluentTimelineItemPaintEventArgs

| 成员 | 类型 | 说明 |
| --- | --- | --- |
| Item | FluentTimelineItem | 正在绘制内容带的条目 |
| ContentBounds | Rectangle | 内容带的位置与大小,时间线客户区坐标 |

FluentTimelineItemPaintEventArgs 派生自 PaintEventArgs,Graphics 与 Clip 直接可用;Clip 矩形是整条记录的行带(0, Top, 控件宽, 行高),ContentBounds 只是行带内文本列的那块内容带。

### 方法

| 方法 | 说明 |
| --- | --- |
| `FluentTimelineItem ItemAt(Point point)` | 按客户区坐标定位条目;只按 Y 是否落进记录的 Top..Bottom 判定,整行宽度都算命中;没有命中返回 null |
| `Size GetPreferredSize(Size proposedSize)` | 重写自基类;宽度取 proposedSize(不大于 0 时回退 420),高度为当前宽度下条目所需的总高 |

### 示例

```csharp
var timeline = new FluentTimeline { Size = new Size(430, 0), AutoHeight = true };
timeline.Items.Add(new FluentTimelineItem("2026-12-17 09:10", "Order submitted", "Customer placed WO-2481 from the portal.")
{
    State = FluentTimelineState.Done,
    Icon = SymbolRegular.Checkmark24
});
timeline.Items.Add(new FluentTimelineItem("2026-12-17 09:42", "Manager approved", "Dept. review passed without changes.")
{
    State = FluentTimelineState.Done,
    Icon = SymbolRegular.CheckboxChecked24
});
timeline.Items.Add(new FluentTimelineItem("2026-12-17 11:05", "Warehouse picking", "Picking slips printed for two lines.")
{
    State = FluentTimelineState.Current,
    Icon = SymbolRegular.Box24
});
timeline.Items.Add(new FluentTimelineItem("2026-12-17 11:20", "Address check failed", "The courier rejected the postal code.")
{
    State = FluentTimelineState.Failed,
    Icon = SymbolRegular.DismissCircle24
});
timeline.Items.Add(new FluentTimelineItem("Pending", "Handed to the carrier")
{
    State = FluentTimelineState.Default
});
var state = new FluentLabel { Text = "Click an item", AutoSize = true, MaximumSize = new Size(260, 0) };
timeline.ItemClick += (s, e) => state.Text = e.Item.Header;

// 紧凑时间线:无脊线、小节点,直接用 Add 快捷重载建条目
var compact = new FluentTimeline
{
    Size = new Size(430, 0),
    AutoHeight = true,
    ShowConnector = false,
    NodeSize = 10
};
compact.Items.Add("Step 1", "Draft", "Written by the operator.");
compact.Items.Add("Step 2", "Review", "Two reviewers signed off.");
compact.Items.Add("Step 3", "Publish", null);

Controls.Add(timeline);
Controls.Add(state);
Controls.Add(compact);
```

### 备注

- 竖线按条目逐段裁开绘制:每段从本条目节点下方 2 DIP 起、画到本条目底边,相邻段无缝相接;ItemGap 是线照常穿过的空间,最后一条自行收线不向下接。线宽 2 DIP,颜色为分隔色叠在当前父背景上,深浅主题都跟着走。
- ItemPainting 给出的 ContentBounds 是条目的文本带(其左侧的节点列不在带内),不是整条记录;事件里覆盖整行记录的矩形是绘制带的 Clip,两者别混用。
- ItemClick 只在左键按下且 ItemAt 命中记录(Top..Bottom 行区间)时触发;悬停时指针经过记录会变成手型、滑出记录恢复默认——控件没有悬停高亮色,悬停状态全部体现在光标上。
- AutoHeight 只会把控件抬高,从不收窄:条目变少或文字变矮后高度保持已长出的值。抬升发生在集合增删、条目改动、属性变化与布局时机,不是坐等绘制帧——即便控件被赋了高度 0 也照样长出来,因为零高度的盒子根本没有可画的帧。
- ShowConnector 的结果被烘进布局缓存:每条记录是否接线在排布时定死,切换开关会强制重建布局,即使没有任何文本变化也能正确重绘。
- 所有尺寸都以 96 DPI 为基准按控件 DPI 缩放;三段文本用 TextRenderer 按 WordBreak 量高,条目高度随控件宽度变化——改宽度、换字体、改 Padding 或主题切换都会触发布局重建,而布局只在测量输入真正变了的时候才重算。
- Items 是自报修改的 Collection&lt;FluentTimelineItem&gt;:Add/Insert/索引器赋值/Remove/Clear 都会立刻重绘宿主;另有 Add(label, header, description) 快捷重载,建好条目放进集合并返回它。没有 AddRange 之类 List&lt;T&gt; 批量成员。
- 往集合里放 null 抛 ArgumentNullException;放一条已属于另一时间线的条目抛 ArgumentException。条目一旦离开集合,对它属性的修改不再影响任何控件。
- Enabled=false 时整块淡化:节点填充、描环、图形与全部文本一起走 alpha 115 的淡出路径,不是只灰文字。
- 节点内图形按节点盒子换算字号绘制;Default 状态的软灰点在白卡片上靠 1 像素细描边兜底不会隐形,Current 的光晕环宽约 3 DIP 且随 DPI 缩放。
- 文本三行的字号与颜色固定:Label 用 Caption、Header 用缓存表里的 13.5 磅加粗字体(约 18 DIP)、Description 用 Body;Label/Description 为空串时整行隐藏,不保留占位高度。
- 超出控件高度的记录既不滚动也不绘制,要么开 AutoHeight,要么自己保证高度够。

## FluentLogLevel

条目严重级别,从静到响:`Trace`、`Debug`、`Info`、`Warn`、`Error`、`Fatal`。级别决定行首色条与整行墨色:`Trace`/`Debug` 走次要与安静色,`Info` 用正文色,`Warn` 用警示色,`Error`/`Fatal` 用严重色。

## FluentLogLevels

`[Flags]` 组合,给 `FluentLogView.VisibleLevels` 用:`None = 0`、`Trace = 1`、`Debug = 2`、`Info = 4`、`Warn = 8`、`Error = 16`、`Fatal = 32`、`All = Trace|Debug|Info|Warn|Error|Fatal`。

## FluentLogSearchIn

`[Flags]`,决定 `SearchText` 比对哪些字段:`Message = 1`、`Source = 2`、`All = Message|Source`。

## FluentLogEntry

台账里的一条记录。消息里的换行会占满对应的行,宿主不必先拆;`ExceptionText` 默认折在类型名后面,读者点开才展开。

四个构造函数:`FluentLogEntry()`、`FluentLogEntry(string message)`、`FluentLogEntry(string message, FluentLogLevel level)`、`FluentLogEntry(string message, FluentLogLevel level, string source)`。无参构造把时间戳定为当前本地时间、级别定为 `Info`、消息与来源与异常文本置为空串;三参构造正是设计器生成代码所用的形状。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Timestamp | DateTime | 构造时的本地时间 | 行首时间戳列的取值,格式由视图的 TimestampFormat 决定 |
| Source | string | "" | 来源列;超过视图 SourceChars 的宽度会被截断并补点 |
| Message | string | "" | 消息正文;内嵌换行按行铺开,每行同色同级别 |
| Level | FluentLogLevel | Info | 决定色条与整行墨色 |
| ExceptionText | string | "" | 堆栈文本;非空时行末出现折叠标记,展开后按缩进追加在消息之下 |
| Expanded | bool | false | 堆栈是否展开;改这个属性不会自动重绘,请用 `FluentLogView.SetExpanded` |
| Tag | object | null | 宿主自用的挂点,控件不读不写 |
| ExceptionType | string | 只读 | ExceptionText 的第一行非空文本,即异常类型名;没有堆栈时为空串 |

`Timestamp`/`Source`/`Message`/`Level`/`ExceptionText`/`Expanded` 六个属性都实现 `INotifyPropertyChanged`(事件 `PropertyChanged`,改哪个报哪个)。视图本身不为每条常驻监听——追加是热路径,每条都订阅等于每行付一次开销;只有集合编辑器打开期间临时盯着这些条目,关窗即放。因此「在编辑器的属性面板里改一行,台账当场跟着变」成立,而常态下改动属性仍要靠 `RefreshEntries` 或集合自身的增删来重绘。

`ToString()` 给出「级别 · 来源 · 消息首行」,多行消息在首行末尾补省略号,正是集合编辑器左侧一行放不下整条记录时的行标签。

## FluentLogEntryCollection

`FluentLogView.Entries` 的类型,即台账本身。读操作回答视图实际持有的行,写操作全部经由视图,所以从这里加进去的条目和 `Append` 交进去的一样被编号、受上限裁剪、被重新列出。除泛型 `IList<T>` 外还实现非泛型 `IList`,设计器因此能把每一行写成对集合的一次 `Add`,而不是整体替换。

| 成员 | 说明 |
| --- | --- |
| `this[int index]` | 取第 index 条(旧到新);赋值即原地替换 |
| Count | 台账里的条数,被过滤掉的行同样计入 |
| IsBound | 台账是否由 `DataSource` 持有;true 时写操作一律抛 `InvalidOperationException` |
| IsReadOnly | 与 `IsBound` 同义,给只按 `ICollection<T>` 观察的调用方 |
| `Add(FluentLogEntry)` | 追加一条,序号与尾部跟随都按视图的规则处理 |
| `AddRange(IEnumerable<FluentLogEntry>)` | 一次追加一批,只重排一次编号、只重绘一次 |
| `Insert(int, FluentLogEntry)` | 在中间插入,其后的条目重新编号 |
| `Remove` / `RemoveAt` / `Clear` | 移出条目;`Clear` 与视图的 `Clear()` 同样复位计数 |
| `Contains` / `IndexOf` / `CopyTo` / 枚举 | 按台账顺序回答 |

放进 null 抛 `ArgumentException`。绑定期间写操作抛出的消息与原生列表控件同一口径:`Entries collection cannot be modified when the DataSource property is set.`

## FluentLogLevelColor

一个级别所用的颜色,盖掉它本会读取的主题令牌:`Foreground` 是整行墨色,`Bar` 是行首色条。留作 `Color.Empty` 的那一路继续跟随调色板,所以给 `Warn` 指定前景不会把别的级别钉死在当前主题上。三个属性都实现 `INotifyPropertyChanged`,选色器里换一色,受影响的行当场变过去。

| 成员 | 类型 | 说明 |
| --- | --- | --- |
| Level | FluentLogLevel | 这组颜色属于哪个级别 |
| Foreground | Color | 整行文字颜色;`Color.Empty` 表示跟随主题 |
| Bar | Color | 行首色条颜色;`Color.Empty` 表示跟随主题 |
| PropertyChanged | 事件 | 级别或任一颜色变化时触发 |

构造函数三个:无参(按 `Info`)、`FluentLogLevelColor(FluentLogLevel level)`、`FluentLogLevelColor(FluentLogLevel level, Color foreground, Color bar)`;第三个是设计器生成代码的形状。`ToString()` 给出级别名。

## FluentLogLevelColorCollection

`FluentLogView.LevelColors` 与 `FluentConsole.LevelColors` 的类型:按级别的覆盖表,同一级别最多一行——重复添加同一个级别是替换而不是叠加,编辑器因此不会就同一个问题给出两个答案。

| 成员 | 说明 |
| --- | --- |
| `this[FluentLogLevel level]` | 该级别已配的覆盖,没有则为 null |
| `this[int index]` | 按加入顺序取第 index 行 |
| Count / IsReadOnly | 行数;集合本身始终可写 |
| `Add(FluentLogLevelColor)` | 加入一行覆盖;同级别的旧覆盖被换掉 |
| `Add(FluentLogLevel)` | 取得或新建该级别的覆盖并返回它,便于就地填颜色 |
| `Insert(int, FluentLogLevelColor)` | 在指定位置插入一行 |
| `Remove(FluentLogLevelColor)` / `Remove(FluentLogLevel)` / `RemoveAt` / `Clear` | 撤掉覆盖,对应级别重新跟随主题 |
| `Contains` / `IndexOf` / `CopyTo` / 枚举 | 按加入顺序回答 |

行内改颜色会立刻生效:台账按当前覆盖重新取墨色重绘,窗口重放整个文档——因为窗口的颜色是烘进富文本的,不重放就照旧。

## FluentLogView

日志台账:虚拟化、全自绘的条目列表。一行四段——级别色条、时间戳、来源、消息,等宽字符网格对齐;过滤后仍然只合成看得见的行,尾部跟随按真实滚动位置判定,选择精确到字符,复制出来的就是读者划到的那段。默认尺寸 560×300、等宽 9 磅、IBeam 指针、最小 160×60;默认属性 `MaxEntries`,默认事件 `EntryActivated`。

条目住在环形缓冲里,进程跑多久都只留 `MaxEntries` 条。后台线程调用追加系列会自行封送到 UI 线程并合批,宿主既不用 Invoke,也不会每行吃一次重绘。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Entries | FluentLogEntryCollection | 只读集合 | 台账本身,旧到新。`Add`/`Insert`/`Remove`/`Clear` 走的就是追加系列的路径,序号、上限、过滤同样生效;流式追加仍推荐追加系列——它们只碰变化的那几行。设计器里由智能标记的集合编辑器修改 |
| DataSource | object | null | 绑定路径:交给它宿主自己的集合——数组、`List`、`BindingSource`、`ObservableCollection` 都认。赋值即接管当下内容;集合报变更通知时,后续每次改动都重读重筛,不需要宿主再叫一声。置回 null 释放数据源并清空台账,因为那些条目属于调用方。集合里混进非 `FluentLogEntry` 时抛 `ArgumentException`,且台账保持原样 |
| LevelColors | FluentLogLevelColorCollection | 只读集合 | 按级别覆盖行首色条与整行墨色;留空的字段继续跟随主题。设计器由智能标记打开编辑器 |
| MaxEntries | int | 5000 | 环形上限,低于 1 按 1 处理;超出即丢最旧 |
| TrimmedCount | int | 0 | 只读。自填满或清空以来被上限丢掉的条目数 |
| PendingCount | int | 0 | 只读。视图脱离底部期间到达的条目数,即未读角标上的数字 |
| VisibleEntryCount | int | 0 | 只读。过滤后当前列出的条目数 |
| RowCount | int | 0 | 只读。过滤并展开后当前列出的行数;多行消息与展开的堆栈都按行计 |
| IsAutoScroll | bool | true | 是否咬住最新条目。向上滚开即脱离跟随,角标开始计数;滚回底部自动重新咬住。判定来自真实滚动位置,不是猜。置 true 会顺带滚到最新 |
| VisibleLevels | FluentLogLevels | All | 列出哪些级别;其余级别被过滤掉,条目仍在台账里 |
| SearchText | string | "" | 不区分大小写的子串,条目必须命中才列出;空串列出全部 |
| SearchIn | FluentLogSearchIn | All | SearchText 比对的字段:消息、来源,或两者 |
| ShowTimestamp | bool | true | 是否绘制时间戳列 |
| TimestampFormat | string | "HH:mm:ss" | 时间戳列的 DateTime 格式串 |
| ShowLevelTags | bool | true | 是否在来源与消息之间绘制 `[LEVEL]` 标签 |
| ShowSource | bool | true | 是否绘制来源列 |
| SourceChars | int | 12 | 来源列的字符宽度,超出的名字截断补点 |
| ShowToolbar | bool | true | 是否显示行首上方的工具条:过滤框、级别多选、跟随开关、复制、清空、导出与计数 |
| NewEntriesFormat | string | "{0} new" | 未读角标的格式串,{0} 是漏掉的条数;空串按 "{0}" 处理 |
| SelectedText | string | 只读 | 高亮范围的文本,行按屏幕上的样子分隔;折叠标记不会进剪贴板 |
| HasSelection | bool | 只读 | 是否存在非空高亮范围 |
| ActiveEntry | FluentLogEntry | 只读 | 行当前锚定的条目,台账为空时为 null |
| FilterHint | string | 跟随界面语言 | 工具条过滤框内的占位文案;未显式赋值时按 UI 文化取中文或英文 |
| LevelsHint | string | 跟随界面语言 | 级别多选里的占位文案 |
| FollowOnText | string | 跟随界面语言 | 跟随开关咬住最新时的文案 |
| FollowOffText | string | 跟随界面语言 | 跟随开关松开尾部时的文案 |
| CopyText | string | 跟随界面语言 | 复制按钮的文案 |
| ClearText | string | 跟随界面语言 | 清空按钮的文案 |
| ExportText | string | 跟随界面语言 | 导出按钮的文案 |

### 事件

| 事件 | 说明 |
| --- | --- |
| SelectionChanged | 高亮范围变化时触发,包括被清空 |
| EntryActivated | 双击或回车激活指针/焦点所在条目时触发,携带条目;宿主可借此跳到源码 |
| EntryAdded | 每次有条目进台账都触发,携带该条目 |
| EntriesTrimmed | 上限丢掉条目时触发 |

`SelectionChanged` 与 `EntriesTrimmed` 使用普通 `EventHandler`;`EntryActivated` 与 `EntryAdded` 使用 `FluentLogEntryEventArgs`,其唯一成员 `Entry`(FluentLogEntry)表示事件所指的条目,台账为空时可为 null。

### 方法

| 方法 | 说明 |
| --- | --- |
| `Trace/Debug/Info/Warn/Error/Fatal(string message)` | 按级别追加一条,来源为空 |
| `Trace/Debug/Info/Warn/Error/Fatal(string message, string source)` | 按级别追加一条并盖来源 |
| `Append(string message, FluentLogLevel level, string source)` | 追加一条指定级别与来源的记录 |
| `Append(string message, string source, Exception exception)` | 追加一条错误并把异常的 ToString 作为堆栈附上,默认折叠在类型名后 |
| `Append(FluentLogEntry entry)` | 追加一条现成条目 |
| `AppendLines(IEnumerable<FluentLogEntry> entries)` | 一次追加多条,只重绘一次 |
| `AppendLines(IEnumerable<string> messages, FluentLogLevel level)` | 一次追加多条同级别消息,只重绘一次 |
| `AsTextWriter()` | 返回一个 TextWriter,可交给 `Console.SetOut` 或 `process.StandardOutput`;按 `\n` 拆行,半行等它的后半 |
| `AsTextWriter(string source, FluentLogLevel level)` | 同上,但给每行盖来源与默认级别 |
| `AsTraceListener()` | 返回一个挂到本台账的 `System.Diagnostics.TraceListener` |
| `Clear()` | 清空台账并复位计数 |
| `RefreshEntries()` | 重新合成全部列出的行。已在台账里的条目是拷贝进行里的,事后改了消息/级别/来源/展开状态要调它;只改展开用更便宜的 SetExpanded |
| `ScrollToEnd()` | 滚到最新条目并恢复跟随 |
| `ScrollToEntry(FluentLogEntry entry)` | 把条目的首行滚进视口并设为活动条目;只滚动,不改选择 |
| `SetExpanded(FluentLogEntry entry, bool expanded)` | 展开或折叠某条的堆栈,并重绘受影响的行 |
| `ClearSelection()` / `SelectAll()` | 清空高亮 / 高亮全部列出的行(等价 Ctrl+A) |
| `CopySelected()` | 复制高亮文本;没有选择时返回 false。剪贴板被别的进程占住时同样返回 false,高亮保留,读者可以再试 |
| `CopyAll()` | 复制整个列出视图:每行带上屏幕排布的列(时间戳、来源、标签、消息连同列间距),行之间用换行分隔;过滤生效,复制的是读者看到的,不是整本台账 |
| `ExportTo(string path)` | 把列出的条目写成制表符分隔的四列(完整到毫秒的时间戳、级别名、来源、消息压成一行),堆栈按缩进附在所属条目下;文件为带 BOM 的 UTF-8;过滤同样生效 |

### 示例

```csharp
var log = new FluentLogView { Size = new Size(620, 230) };
log.Info("worker started", "host");
log.Warn("queue depth above 40", "scheduler");
log.Append("checkout rejected", FluentLogLevel.Error, "gateway");
log.Append(new FluentLogEntry("the file handle was already closed", FluentLogLevel.Fatal, "io")
{
    ExceptionText = "System.IO.IOException: the handle is invalid\n   at Stream.Read()\n   at Worker.Pump()",
    Timestamp = DateTime.Now
});
log.Debug("cache miss for key WO-2481", "cache");

var state = new FluentLabel { Text = "Double-click a row to activate it", AutoSize = true };
log.EntryActivated += (s, e) =>
    state.Text = e.Entry == null ? "Double-click a row" : e.Entry.Level + " · " + e.Entry.Message;

// 一次灌 50 行,只重绘一次;后台线程同样安全
var feed = new FluentButton { Text = "Feed 50 lines", Size = new Size(140, 30) };
feed.Click += (s, e) =>
{
    for (int i = 0; i < 50; i++)
    {
        log.Info("generated line " + i, "producer");
    }
};

// 绑定宿主自己的集合:集合改动会自己流进视图
log.DataSource = viewModel.entries;   // ObservableCollection<FluentLogEntry>

// 不绑定就直接写台账,和 Append 同一条路径
log.Entries.Add(new FluentLogEntry("restored from disk", FluentLogLevel.Info, "store"));
log.Entries.AddRange(viewModel.backup);

// 只把警告压成琥珀色,其余级别继续跟随主题
log.LevelColors.Add(new FluentLogLevelColor(FluentLogLevel.Warn,
    Color.FromArgb(0x9D, 0x5D, 0x00), Color.FromArgb(0x9D, 0x5D, 0x00)));

// 只要错误和致命,且消息里含 timeout
log.VisibleLevels = FluentLogLevels.Error | FluentLogLevels.Fatal;
log.SearchIn = FluentLogSearchIn.Message;
log.SearchText = "timeout";
```

### 设计器

选中控件后右上角的智能标记给出这些项(界面语言为中文时显示中文,以下按英文键名说明):

| 项 | 说明 |
| --- | --- |
| Use Data Bound Entries | 在「绑定宿主集合」与「台账自持条目」之间切换。勾上后标记里出现 Choose Data Source,放开后回到 Edit Entries… |
| Choose Data Source | 绑定态下从本窗体的候选集合里挑数据源,即写 `DataSource` |
| Edit Entries… | 打开条目集合编辑器 |
| Edit Level Colours… | 打开级别配色集合编辑器 |
| Show Toolbar / Follow the Tail | 直接改写 `ShowToolbar` 与 `IsAutoScroll` |

两个编辑器都是 Fluent 风格的自绘对话框:左边列出集合现有的行,底部一排按钮(新增 / 删除 / 取色…),右边是分类排列的属性面板,改哪一行就落在那一行上。条目编辑器的行标签来自 `FluentLogEntry.ToString()`;新增按钮按无参构造交出一条空记录,填完即成为台账的一行;删除作用于选中的那一行。级别配色编辑器同一形状,一行一个级别,`Foreground`/`Bar` 可以在面板里直接键入,也可以选中那一格按「取色…」打开系统的颜色对话框——取色按钮只认当前选中的那个颜色属性,非颜色属性按下去没有反应;条目本身没有颜色可取,所以条目编辑器里这个按钮不出现。

编辑期间的改动实时反映到控件上:对话框临时监听每一条的 `PropertyChanged`,并在关闭时解除;台账走 `RefreshEntries()`,窗口重放文档。因此颜色还在挑,行已经跟着变。点「取消」则整份还原:打开对话框时把每一行及其全部可写属性的原值留了档,撤销时连期间新增或删除的行一并恢复。对话框通过设计器的编辑器服务显示,宿主被关掉时它随之消失。

绑定态下条目编辑器直接不接手(集合被数据源持有时判定为不可编辑),`Entries` 的写操作也照样抛异常,与原生列表控件同一规矩。生成代码方面:`Entries` 与 `LevelColors` 都是内容序列化,设计器写出的是逐条 `Add`,而不是替换集合对象;只有台账非空且未绑定时 `Entries` 才进代码,只有真配了覆盖时 `LevelColors` 才进代码。七个文案属性带 `Localizable`,.resx 里按语言各存一份即可。

### 备注

- 行按序列号寻址:每条条目带一个内部序号,多行消息与展开的堆栈按 `序号 + 行内序号` 排成一条有序行表。选择端点、展开状态、过滤与环形裁剪全部通过二分在这张表上定位,所以追加一行不等于重建整表。
- 等宽字符网格:单元格宽度按字符 `M` 量得,行高取文本高加内边距与 17 DIP 的较大者。纯 ASCII 行标记为等宽行,字符↔像素是直接换算;含宽字符的行按实测宽度记账,横向滚动与选择同样精确。
- 折叠标记 `>>` 紧跟消息末尾;行宽超出视口时标记缩成箭头并钉在右边缘(背后垫一块本色底),照样可点,横向滚过去仍能看到完整类型名。展开后标记变成 `<<`,同一个点击位置负责折回。
- 工具条按重要性让位:宽度不够时先隐藏跟随开关,再隐藏级别多选,再隐藏清空;过滤框与负责把文本送出去的复制、导出留下。级别多选的选中摘要显示为「首个级别 +N」,而不是把名字截成 `TRA…`。
- 未读角标只在脱离跟随时出现在右下角,回到底部即清零;`PendingCount` 给出同一个数。
- 折叠的堆栈不进选择也不进复制:行末标记属于交互件,不属于日志文本。
- 复制与导出走的是列出视图,所以过滤掉的内容不会被悄悄带出去;要整本台账请自己遍历 `Entries`。
- 控件是文档角色(Document)的自绘面,对读屏器申报「只读 + 可选」;键盘可 Tab 聚焦,方向键与 PageUp/PageDown/Home/End 移动活动条目(按住 Shift 同时扩选),左右键横向滚动 32 DIP,回车激活,Esc 清空选择,Ctrl+A 全选,Ctrl+C 复制选择。
- 焦点标记落在活动行上,与列表、树同一套画法:整控件外圈不描边,工具条不会被框进「被选中」的样子。框从级别色条之后起画,色条不会被描边盖住。未获焦时活动行是一条淡底色,获焦后换成焦点框(只在框架报告处于键盘提示状态时画,判据是 `ShowFocusCues`);活动行滚出视口就不画,不会出现一个指不到行的框。
- 工具条文案按界面语言取默认值:中文界面读作「筛选 / 级别 / 跟随 / 已暂停 / 复制 / 清空 / 导出」,其余界面语言取英文。宿主显式赋过值就以宿主的为准,换语言不再覆盖;显式赋值过的文案才进生成代码。
- 级别配色只改绘制用的墨色与色条,不改条目本身:`Level` 仍是判定过滤、角标与导出的依据,清空覆盖即整套回到主题令牌。

## FluentConsole

流式输出窗口:接进程输出、无结构日志、构建控制台。逐行按级别着色,并认得文本里自带的 ANSI 颜色。它派生自 `FluentRichTextBox`,构造即只读、关闭 URL 检测、关闭自动换行、等宽 9 磅、默认尺寸 560×260;默认属性 `MaxLines`,默认事件 `LineWritten`;编辑与选择相关的属性沿用基类。

代价说清楚:字符都落在同一个文档里,几千行很舒服,十万行就重。要「留两万条、按级别过滤、选一段复制」,用 `FluentLogView`——它只合成看得见的行。

### FluentAnsiRendering

| 成员 | 说明 |
| --- | --- |
| Off | 把转义字符当普通文本原样打印 |
| Strip | 去掉转义序列,保留控制台自己的级别配色 |
| Parse | 按序列着色(默认) |

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IsAutoScroll | bool | true | 是否把最新一行留在屏上。向上滚开即脱离,回到底部重新咬住 |
| MaxLines | int | 2000 | 行数上限,超出即从头部成批裁掉;0 表示全留 |
| ShowTimestamp | bool | false | 每行前加时间戳 |
| TimestampFormat | string | "HH:mm:ss" | 时间戳格式串 |
| AnsiRendering | FluentAnsiRendering | Parse | 对 ANSI 转义序列的处理方式 |
| Level | FluentLogLevel | Info | 不带级别的输出用哪个级别着色 |
| AutoDetectLevel | bool | false | 按行首单词判定级别,让本来就写着 INFO/WARN/ERROR/EXCEPTION 的输出不用重报 |
| LevelColors | FluentLogLevelColorCollection | 只读集合 | 按级别覆盖窗口墨色;留空的字段继续跟随主题。改覆盖会重放整个窗口,已经写过的行同样换色 |
| LineCount | int | 只读 | 当前行数,未写完的那半行也计入 |

### 事件

| 事件 | 说明 |
| --- | --- |
| LineWritten | 每写完一行触发一次,携带去掉转义序列后的行文本与判定出的级别 |

`FluentConsoleLineEventArgs` 有两个只读成员:`Text`(string)与 `Level`(FluentLogLevel)。

### 方法

| 方法 | 说明 |
| --- | --- |
| `Write(string text)` | 追加文本;文本里的换行负责收尾,没有换行的部分留在当前行上继续接 |
| `Write(string text, FluentLogLevel level)` | 按指定级别追加,按换行拆成多行 |
| `WriteLine(string text)` / `WriteLine(FluentLogLevel level, string text)` | 追加一行 |
| `Newline()` | 收尾当前未完成的行,用于流式提示符后另起一行 |
| `ScrollToEnd()` | 滚到最新一行 |
| `Clear()` | 清空窗口与计数 |
| `CopyAll()` | 复制窗口当前持有的全部内容 |
| `AsTextWriter()` | 返回一个 TextWriter,可交给 `Console.SetOut` 或 `process.StandardOutput`;没写完的行照样出现 |
| `AsTraceListener()` | 返回一个挂到本窗口的 `System.Diagnostics.TraceListener` |

### 示例

```csharp
var console = new FluentConsole { Size = new Size(620, 180) };
console.Write("build started\n", FluentLogLevel.Info);
console.Write("\x1b[32m  restored 4 projects\x1b[0m in 1.4s\n");
console.Write("\x1b[38;5;208m  warning CS0618: obsolete member\x1b[0m\n");
console.Write("\x1b[1;31m  error CS1002: } expected\x1b[0m\n");
console.WriteLine(FluentLogLevel.Info, "exit code 1");

var count = new FluentLabel { Text = "Lines: " + console.LineCount, AutoSize = true };
console.LineWritten += (s, e) => count.Text = "Lines: " + console.LineCount;

// 直接接管进程输出
var proc = Process.Start(psi);
proc.OutputDataReceived += (s, e) => { if (e.Data != null) console.WriteLine(e.Data); };
proc.BeginOutputReadLine();

// 或者接管 Console
Console.SetOut(console.AsTextWriter());
```

### 设计器

窗口的智能标记比台账少一项绑定:显示时间戳、ANSI 处理、跟随最新,以及 Edit Level Colours…(编辑级别配色…)打开同一个级别配色编辑器。三项开关分别写 `ShowTimestamp`、`AnsiRendering`、`IsAutoScroll`,取值改变即重放窗口,读者当场看到效果。

生成代码只写真正被改过的东西:`LevelColors` 是内容序列化,逐行写成 `fluentConsole1.LevelColors.Add(new FluentLogLevelColor(FluentLogLevel.Error, Color.FromArgb(...), Color.FromArgb(...)))`;没有覆盖时不会在 `.Designer.cs` 里留下空集合。

### 备注

- ANSI 支持 SGR 基础 16 色(前景 30–37、背景 40–47,亮色 90–97 与 100–107)、`38;5;n`/`48;5;n` 的 6×6×6 色立方与灰阶(232–255 从 8 起步、每级 +10;越界索引按 16 取模回绕)、`38;2;r;g;b`/`48;2;r;g;b` 真彩、`1`/`22` 加粗、`39`/`49` 复位前景/背景、`0` 全复位。参数无法解析时按 0 处理。OSC 序列(`ESC ]` 到 BEL 或 `ESC \`)整段吞掉,裸的 `ESC X` 成对吞掉,`\r` 丢弃——进度行不会堆出一屏控制字符。未知序列同样吃掉,不会落下方块。
- 文本里没有任何转义时,这条路径零开销:解析器只产出一个无样式段,颜色仍走级别墨色。
- 只有 ANSI 真的指定了背景色时,才把背景烘进文档;没有背景色的行不带背景,跟着面板走——悬停、聚焦、换主题都不会在文字底下留下一块旧底色。
- 颜色是写进文档的,不是绘制时查的,所以主题切换会重放整个窗口:按记录的原样(含转义序列)重算级别与配色,时间戳沿用行原来的时刻,`LineWritten` 不在重放中重复触发。上限裁掉的行同样从记录里删掉,重放不会把裁掉的旧行又请回来。
- 头部裁剪按批走:每次到达一行就删一行会让整篇文档反复搬家,所以攒够一批(至少 16 行或上限的八分之一)再一刀切掉。
- 后台线程调用 Write 系列会自行封送到 UI 线程;控件句柄还没建时,先到的文本暂存在内部缓冲里,首次显示时补写进去,启动阶段的第一行不会丢。
- `ScrollToEnd()` 走的是 `RichTextBox.ScrollToCaret()`,而 .NET Framework 上的 rich edit 在文档还没排好版时会回 `E_FAIL` 抛 `COMException`。滚动只是装饰,下一次写入还会再滚一遍,所以这个失败就地吞掉——一个滚不动的视图不该把宿主拖进未处理异常。
- `MaxLines` 为 0 时全留,此时长文档的编辑代价由宿主自己承担。

## 日志接入的三条通道

三条路都不引外部包,可以混用。

### 一:公开 API 与集合

控件从不主动读任何外部源。要么直接调 `Info/Warn/Error/Fatal/Debug/Trace`、`Append`、`AppendLines`,要么往 `FluentLogView.Entries` 里添,要么把宿主自己的集合交给 `FluentLogView.DataSource`——后者实现 `INotifyCollectionChanged` 时,后续改动会自动流进视图并重新过滤;绑定期间 `Entries` 变成只读。配合 `EntryAdded` 可以在每条落地时同步写文件、更新状态栏。

### 二:FluentLogTextWriter

`AsTextWriter()` 返回的 `TextWriter`,给 `Console.SetOut(...)` 或 `process.StandardOutput`。

| 成员 | 说明 |
| --- | --- |
| Encoding | 固定报告 UTF-8 |
| Level | 没有声明级别的行用哪个级别 |
| AutoDetectLevel | 是否由行首单词判定级别 |
| Source | 盖在每行上的来源,给带来源列的视图用 |
| `Write(string)` / `Write(char)` / `WriteLine()` / `WriteLine(string)` | 按 `\n` 拆行交付;半行扣在缓冲里等它的后半 |
| `Flush()` | 交出一个始终没等到换行的行——提示符正是靠它才显示出来 |

级别判定会跳过行首的方括号、破折号与空格,所以 `[ERROR]`、`- Error -`、`WARN disk is almost full` 都能归位;认不出就用回退级别。

### 三:FluentLogTraceListener

`System.Diagnostics.TraceListener` 的直接子类,`net46` 起可用,不需要任何扩展包。三个构造分别接 `FluentLogView`、`FluentConsole`,或一个 `Action<string, FluentLogLevel>` 回调;公开属性同样是 `Level`、`AutoDetectLevel`、`Source`。

`TraceEvent`、`TraceData`(单参与多参)、`Fail` 都被覆写,因此 `Trace.TraceWarning(...)`、`Trace.TraceError(...)` 这类结构化调用保留自己声明的级别,而不是被格式串抹平。`TraceEventType` 到级别的映射:`Critical` → Fatal、`Error` → Error、`Warning` → Warn、`Information` → Info、`Verbose` → Debug,其余为 Trace;`Write`/`WriteLine` 这类没有事件类型的调用仍走 `Level` 与 `AutoDetectLevel`;`Fail` 把断言失败按 Error 落账,带说明时用 ` | ` 拼在正文之后。

```csharp
var view = new FluentLogView();
var listener = new FluentLogTraceListener(view) { AutoDetectLevel = true };
Trace.Listeners.Add(listener);
Trace.WriteLine("WARN disk is almost full");
```

### 需要 Microsoft.Extensions.Logging 时

库本身不引这个包:一旦引入,`net46` 到 `net10.0-windows` 九套目标框架的依赖树都会被它污染。真要用,在宿主工程里写一个适配器就够了——它只依赖你已经引用的控件库:

```csharp
internal sealed class WinformUiLogger : ILogger
{
    private readonly FluentLogView _view;
    private readonly string _category;

    public WinformUiLogger(FluentLogView view, string category) { _view = view; _category = category; }
    public IDisposable BeginScope<TState>(TState state) => null;
    public bool IsEnabled(LogLevel level) => true;

    public void Log<TState>(LogLevel level, EventId id, TState state, Exception error,
        Func<TState, Exception, string> formatter)
    {
        if (!IsEnabled(level)) return;
        var severity = level <= LogLevel.Warning ? FluentLogLevel.Info : FluentLogLevel.Error;
        if (level == LogLevel.Warning) severity = FluentLogLevel.Warn;
        if (level == LogLevel.Debug || level == LogLevel.Trace) severity = FluentLogLevel.Debug;
        _view.Append(formatter(state, error), severity, _category);
        if (error != null) _view.Append(string.Empty, _category, error);
    }
}

internal sealed class WinformUiLoggerProvider : ILoggerProvider
{
    private readonly FluentLogView _view;
    public WinformUiLoggerProvider(FluentLogView view) { _view = view; }
    public ILogger CreateLogger(string category) => new WinformUiLogger(_view, category);
    public void Dispose() { }
}

// 注册:logging.AddProvider(new WinformUiLoggerProvider(logView));
```

## 台账还是窗口

| 需求 | 用哪个 |
| --- | --- |
| 结构化记录:级别、来源、时间戳分列对齐 | FluentLogView |
| 进程输出、构建日志、无结构的字符流 | FluentConsole |
| 要按级别与关键字过滤,过滤后仍要流畅滚动 | FluentLogView |
| 要认 ANSI 颜色 | FluentConsole |
| 挂几个小时不涨内存,留两万条 | FluentLogView(MaxEntries) |
| 几千行以内、只想看刚打印了什么 | FluentConsole(MaxLines) |
| 异常堆栈折在行末,点开再看 | FluentLogView(ExceptionText) |
| 选一段字符复制、导出成表 | FluentLogView |
| 直接 `Console.SetOut` 或重定向 StandardOutput | 两者都行,窗口更省事 |

一句话:`FluentLogView` 是台账,负责留得住、查得到;`FluentConsole` 是窗口,负责看得清刚发生了什么。两者都提供 `AsTextWriter()` 与 `AsTraceListener()`,同一份输出可以并行喂给它们。

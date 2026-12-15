# 按钮与展示类控件参考

本文档覆盖 WinformUi 中按钮家族(FluentButton 及其派生类)与轻量展示类控件的属性、事件和用法,所有 API 均与 `WinformUi.Controls` 命名空间下的源码一致。示例代码假定已引入 `WinformUi.Controls`、`WinformUi.Theming` 等命名空间,可直接放入窗体或页面代码中使用。

## FluentButton

Fluent 风格按钮:自绘圆角外观,带悬停/按下视觉状态、可选 Fluent 图标和键盘焦点框。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Appearance | ControlAppearance | ControlAppearance.Secondary | 按钮外观样式,可选值见下方备注 |
| Icon | SymbolRegular | SymbolRegular.Empty | 显示在文本左侧的 Fluent 图标,Empty 表示不显示图标 |
| CornerRadius | float | FluentGraphics.ControlCornerRadius(4f) | 圆角半径(像素) |

### 事件

无额外事件,继承标准 WinForms 事件(Click、MouseEnter 等)。

### 示例

```csharp
var saveButton = new FluentButton
{
    Text = "保存",
    Appearance = ControlAppearance.Primary,
    Icon = SymbolRegular.Save24,
    CornerRadius = 4f
};
saveButton.Click += (s, e) => MessageBox.Show("已保存");
Controls.Add(saveButton);
```

### 备注

- `ControlAppearance` 枚举共九个值:`Secondary`(默认标准按钮)、`Primary`(强调色)、`Info`、`Success`、`Caution`、`Danger`、`Transparent`(无背景)、`Dark`、`Light`。
- 构造函数中 `AutoSize = true`,首选尺寸按"图标 + 文本 + 内边距"计算,最小高度 32px;图标与文本作为整体水平居中。
- 控件订阅主题变化,切换亮/暗主题时自动重绘,无需手动刷新。

## FluentToggleButton

可切换状态的按钮(继承 FluentButton):选中时以强调色填充,点击在选中/未选中间切换。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Checked | bool | false | 是否处于选中状态;选中时按钮显示强调色填充 |

继承自 FluentButton 的 `Appearance`、`Icon`、`CornerRadius` 同样可用。

### 事件

- `CheckedChanged`(EventHandler):`Checked` 值变化时触发,点击和代码赋值都会触发。

### 示例

```csharp
var pinButton = new FluentToggleButton
{
    Text = "固定到顶部",
    Icon = SymbolRegular.Pin24
};
pinButton.CheckedChanged += (s, e) =>
{
    TopMost = pinButton.Checked;
};
Controls.Add(pinButton);
```

### 备注

- 点击时先翻转 `Checked` 再触发 `Click`,因此在 `Click` 处理器中读到的已是新状态。
- 与 FluentCheckBox 不同,它的外观是"按钮"而非勾选框,适合工具栏开关类场景。

## FluentHyperlinkButton

超链接样式按钮(继承 FluentButton):强调色文字、透明背景,点击可打开指定 URI。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| NavigateUri | string | null | 点击时通过系统 Shell 打开的 URI(如网址);为空则不导航 |

### 事件

无额外事件,继承标准 WinForms 事件(可用 `Click` 自定义行为)。

### 示例

```csharp
var link = new FluentHyperlinkButton
{
    Text = "查看在线文档",
    NavigateUri = "https://example.com/docs"
};
Controls.Add(link);
```

### 备注

- 默认 `Appearance = ControlAppearance.Transparent`、手型光标;文字颜色使用主题的强调文本色(AccentTextFill 系列),悬停/按下时自动变浅。
- 导航是"尽力而为":URI 无效或系统没有关联程序时静默忽略,不会抛异常。
- 若只想响应点击而不打开链接,保持 `NavigateUri` 为空并订阅 `Click` 即可。

## FluentSplitButton

拆分按钮(继承 FluentButton):左侧为主操作区,右侧 32px 的箭头区点击后弹出 Flyout 菜单。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Flyout | ContextMenuStrip | null | 点击右侧箭头区时弹出的菜单 |

### 事件

无额外事件,继承标准 WinForms 事件。注意:点击箭头区不会触发 `Click`,只有主操作区会。

### 示例

```csharp
var menu = new ContextMenuStrip();
menu.Items.Add("另存为...");
menu.Items.Add("导出 PDF");

var split = new FluentSplitButton
{
    Text = "保存",
    Appearance = ControlAppearance.Primary,
    Flyout = menu,
    Size = new Size(160, 32)
};
split.Click += (s, e) => SaveDocument();
Controls.Add(split);
```

### 备注

- 右侧箭头区宽度固定 32px,默认 `Padding` 右侧预留 40px 以免文字与分隔线重叠;手动设置尺寸时请保证足够宽度。
- `Flyout` 为 null 时点击箭头区无任何效果。

## FluentDropDownButton

下拉按钮(继承 FluentButton):整个按钮点击后在下方弹出 Flyout 菜单,右侧绘制箭头图标。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Flyout | ContextMenuStrip | null | 点击按钮时弹出的菜单 |

### 事件

无额外事件,继承标准 WinForms 事件(`Click` 正常触发,随后弹出菜单)。

### 示例

```csharp
var menu = new ContextMenuStrip();
menu.Items.Add("选项一");
menu.Items.Add("选项二");
menu.Items.Add(new ToolStripSeparator());
menu.Items.Add("选项三");

var drop = new FluentDropDownButton
{
    Text = "更多操作",
    Flyout = menu,
    Size = new Size(150, 32)
};
Controls.Add(drop);
```

### 备注

- 与 FluentSplitButton 的区别:没有独立主操作区,任何位置点击都会弹出菜单并触发 `Click`。
- 默认 `Padding` 右侧预留 36px 用于绘制箭头。

## FluentButtonGroup

分段按钮组:把若干互斥或可各自开关的命令画进同一个 Fluent 外壳,一段即一个选项。适合视图切换、时间粒度选择这类"多选一"或"多选多"场景;与逐个摆 FluentToggleButton 的区别是它自己管理一组项,带数据绑定、活动集合与键盘导航。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | IList | 空的 FluentItemList | 分段内容,可直接 Add 也可整体替换(替换会清空选择,原焦点段随之触发一次 `SelectedIndexChanged`)。默认列表会自报修改:直接在 Items 上增删改会自动重绘并校对状态,越界的活动索引被剔除、越界的焦点段经公开的 `SelectedIndex` 属性清空(触发一次事件),分段矩形同时立即重算;批量方法整批只上报一次,批量填充只重绘一次。已设置 DataSource 时赋值抛 InvalidOperationException。给 Items 赋外部列表时,该列表的修改控件感知不到,改完需调用 `RefreshItems()`。 |
| DataSource | object | null | 数据源:IList、IListSource、IEnumerable、DataTable、DataSet、BindingSource 等。 |
| DataMember | string | "" | 绑定 DataSet 时指定表名。 |
| DisplayMember | string | "" | 用作分段文本的项属性名;为空时取 ToString();TextSelector 优先于它。 |
| ValueMember | string | "" | 用作 SelectedValue 的项属性名;为空时 SelectedValue 即项本身。 |
| SelectedValue | object | null(未选中时) | 焦点段的 ValueMember 值;赋值按值定位并选中对应分段,赋 null 或一个任何分段都匹配不到的值都会清空选中(原先有焦点段时照常通知一次)。 |
| TextSelector | Func&lt;object, string&gt; | null | 自定义每段文本的提取函数。 |
| Appearance | ControlAppearance | ControlAppearance.Primary | 活动段的填充风格;Primary 为强调色实心药丸,其余值(含 Secondary)为中性浅色底。 |
| SelectionMode | FluentButtonGroupSelectionMode | FluentButtonGroupSelectionMode.Single | 单选或多选;切换模式会清空当前选择。 |
| CornerRadius | float | FluentGraphics.ControlCornerRadius(4f) | 外壳圆角,赋值钳制到非负;内段圆角自动减 1px。 |
| SelectedIndex | int | -1 | 焦点段索引;赋值会把活动集合重置为"仅该段",越界自动钳制;选择因集合变化而失效时也走这条属性路径清空。 |
| SelectedItem | object | null | 焦点段对应的项;赋值等价于按 IndexOf 设置 SelectedIndex。 |
| ActiveIndices | IEnumerable&lt;int&gt; | 空集合 | 只读,当前处于活动状态的段索引;每次读取返回一份快照,调用方把它留在手里不会看到集合被控件后续改动改写。 |
| ActiveItems | IList | 空集合 | 只读,活动段对应的项,按索引升序排列。 |

`FluentButtonGroupSelectionMode`:

| 成员 | 含义 |
| --- | --- |
| Single | 恰好一段处于选中态;点击已选中的段不会取消选中。 |
| Multiple | 任意多段可同时活动;点击在激活与取消之间切换。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| SelectedIndexChanged | 焦点段变化时触发:鼠标点选、方向键、代码赋值。 |
| ItemClicked | 左键在某段上抬起后触发,Enter/Space 也会触发。参数是普通 EventArgs,不携带索引,需读 ActiveItems 或 SelectedIndex 才知道点了什么。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| bool GetItemActive(int index) | 该段是否处于活动状态;index 为负返回 false。 |
| void SetItemActive(int index, bool value) | 代码设置某段的活动状态;index 越界抛 ArgumentOutOfRangeException;Single 模式下等价于设置 SelectedIndex。 |
| Size GetPreferredSize(Size) | 按各段内容宽度累加,最小 62 宽、高度取 Max(30, 字体高 + 16)。 |
| void RefreshItems() | 重读 Items 列表,执行同款选择校对并立即重排分段矩形、重绘;编辑过赋值给 Items 的外部列表后调用。 |

### 示例

```csharp
var granularity = new FluentButtonGroup
{
    Size = new Size(240, 34),
    Appearance = ControlAppearance.Primary
};
foreach (string s in new[] { "日", "周", "月", "年" })
{
    granularity.Items.Add(s);
}
granularity.SelectedIndex = 0;
granularity.SelectedIndexChanged += (s, e) => ApplyGranularity(granularity.SelectedIndex);
granularity.ItemClicked += (s, e) =>
{
    // 事件参数不带索引,从 ActiveItems 取当前活动项
    Console.WriteLine("当前粒度:" + granularity.SelectedItem);
};

// 多选 + 数据绑定
var filters = new FluentButtonGroup
{
    SelectionMode = FluentButtonGroupSelectionMode.Multiple,
    DataSource = categories,          // List<T>/BindingSource/DataTable…
    DisplayMember = "Name",
    ValueMember = "Id"
};
filters.SetItemActive(0, true);
filters.ItemClicked += (s, e) =>
{
    foreach (object item in filters.ActiveItems)
        Console.WriteLine(item);
};

Controls.Add(granularity);
Controls.Add(filters);
```

### 备注

- 默认尺寸 240x34、手型光标、背景透明。外壳内边距 3px、段间 1px、每段最小宽 56px、文本左右各留 14px;段宽先按内容分配再拉伸填满控件宽度,空间不足时改为等宽并用省略号裁剪文本。控件不启用自动尺寸,请按项数给足 `Width`。
- 选择状态有两套口径:`SelectedIndex` 记录"焦点段",`ActiveIndices`/`ActiveItems` 才是视觉上的活动集合。Single 模式下两者始终一致;Multiple 模式下点击同样增删活动集合,并且 `SelectedIndex` 跟随最后一次被切开的段;把当前焦点段关掉时,它退到剩余活动段中最小的索引,全部关掉后为 -1。每次焦点段变化都会触发 `SelectedIndexChanged`,所以订阅者总能用 `SelectedIndex` 指回一个活动段。
- 选择被集合变化取消时走 `SelectedIndex` 属性路径:清空活动集合并通知一次 `SelectedIndexChanged`(本来就没有焦点段时不产生变化,也就不触发)。触发场景:替换 `Items`、更换 `DataSource` 导致底层列表对象变化、切换 `SelectionMode`,以及绑定态下列表收缩到当前焦点段越界。绑定态下增删项时,位置仍有效的焦点段保持不变,只有越界的活动索引被剔除。赋 `SelectedValue` 时任何分段都匹配不到也走同一条路径,不会保留旧选中按钮。
- 键盘:Left/Right 移动焦点段(Right 到末段后回到第 0 段,Left 到第 0 段为止),Enter/Space 切换焦点段的活动状态并触发 `ItemClicked`;获得焦点且显示焦点框时会绘制焦点视觉。`TabStop` 默认 true。
- 禁用态下不响应悬停,活动段文字色在 Primary 外观下用 TextOnAccentDisabled,其余用 TextFillDisabled。
- 数据绑定语义与设计器智能标记与 FluentListBox 一致,详见《集合与数据控件参考》。
- 绑定源或 `Items` 变化后分段矩形会立即重排,即使此时还没发生重绘,紧随其后的点击也能命中正确的分段。
- 默认的 `Items` 集合是 `FluentItemList`:逐项增删改和 `AddRange`/`InsertRange`/`RemoveRange`/`Sort` 等批量方法都会上报给控件,整批只上报一次,批量填充只重绘一次;列表缩短时越界的活动索引被剔除,越界的焦点段经公开的 `SelectedIndex` 属性清空并触发一次 `SelectedIndexChanged`。给 `Items` 赋值的外部列表其修改控件感知不到,改完调用 `RefreshItems()`。

## FluentProgressButton

进度按钮(继承 FluentButton):空闲时是普通按钮,任务开始后在按钮内部画一条确定进度条或一段循环滑块,期间不再响应点击。适合上传、提交、同步这类"点了就地开始、就地反馈"的操作。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IsProgressing | bool | false | 是否处于进度态;置 true 启动内部动画定时器并吞掉 Click。 |
| ProgressStyle | FluentProgressStyle | FluentProgressStyle.Continuous | 进度视觉:确定条或不定长循环段。 |
| ProgressValue | double | 0 | 当前进度值,赋值钳制到 [0, ProgressMaximum]。 |
| ProgressMaximum | double | 100 | 进度上限;赋 0 或负数按 1 处理,并重新钳制 ProgressValue。 |
| ProgressThickness | float | 3f | 进度条厚度(96dpi 逻辑像素),绘制时按 DPI 缩放,最小 1f。 |

继承属性(`Appearance`、`Icon`、`CornerRadius`)见 FluentButton 一节;注意本控件的外观默认仍是 FluentButton 的 `Secondary`。

`FluentProgressStyle`:

| 成员 | 含义 |
| --- | --- |
| Continuous | 确定模式:按 ProgressValue / ProgressMaximum 画出比例条。 |
| Cyclic | 不定模式:一段占宽度 34% 的滑块沿按钮来回滚动。 |

### 事件

无新增事件,继承标准 WinForms 事件。进度态期间 `OnClick` 被直接拦截,`Click` 不会触发,也没有"进度完成"事件。

### 方法

| 方法 | 说明 |
| --- | --- |
| void StartProgress() | 把 ProgressValue 归零并进入进度态,等价于 `IsProgressing = true`。 |
| void StopProgress() | 退出进度态并把 ProgressValue 归零。 |
| void Increment(double value) | 在当前值上累加,结果仍按 [0, ProgressMaximum] 钳制。 |

### 示例

```csharp
var upload = new FluentProgressButton
{
    Text = "上传",
    Appearance = ControlAppearance.Primary,
    Icon = SymbolRegular.CloudArrowUp24
};

upload.Click += (s, e) =>
{
    upload.StartProgress();
    upload.ProgressMaximum = 100;
    var t = new Timer { Interval = 100 };
    t.Tick += (s2, e2) =>
    {
        upload.Increment(5);
        if (upload.ProgressValue >= upload.ProgressMaximum)
        {
            t.Stop();
            upload.StopProgress();       // 不会自动停止,必须自己调
            upload.Text = "已完成";
        }
    };
    t.Start();
};

// 不定长:任务时长未知时用滑块动画
var sync = new FluentProgressButton { Text = "同步", Icon = SymbolRegular.ArrowSync24, ProgressStyle = FluentProgressStyle.Cyclic };
sync.Click += (s, e) => sync.StartProgress();
Controls.Add(upload);
Controls.Add(sync);
```

### 备注

- 进度条贴在按钮内框底边,绘制前用圆角路径裁剪,不会溢出圆角;颜色规则:`Appearance` 为 Primary 时用 TextOnAccentPrimary(强调底上的浅色),否则用 SystemAccentColorPrimary。
- Continuous 模式只要 `ProgressValue > 0` 就会画条,即使没进 `IsProgressing`;Cyclic 模式的滑块仅在 `IsProgressing = true` 时可见,且完全忽略 `ProgressValue`。
- 动画由内部 WinForms Timer 驱动,固定 40ms 一拍、每拍推进 0.02,运行在 UI 线程;后台线程更新 `ProgressValue` 需自行 Invoke 回 UI 线程。控件 Dispose 时定时器一并释放。
- 进度态只屏蔽点击,外观不会自动置灰;若希望视觉上明确"不可再点",请自行设 `Enabled = false` 或换文案。
- 达到上限后不会自动结束动画,请自己调用 `StopProgress()`;想复用按钮做"取消",只能在 `IsProgressing` 前后手动切分逻辑。

## FluentShield

盾形状态徽标:两段式只读徽章,左段深色写"报告对象",右段彩色写"结论",尺寸按内容自适应。适合构建状态、版本号、许可证、健康度这类指标展示;与 FluentLabel 的区别是它自带两段语义配色。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Subject | string | "build" | 左段文本(报告对象);赋 null 转为空字符串并重算尺寸。 |
| Status | string | "passing" | 右段文本(结论),即 DefaultProperty;同样接受 null 转空串。 |
| Appearance | ControlAppearance | ControlAppearance.Success | 决定右段配色,映射关系见备注;只影响颜色不影响尺寸。 |
| Icon | SymbolRegular | SymbolRegular.Shield24 | 画在 Subject 前的 12px 字形;SymbolRegular.Empty 隐藏并重算尺寸。 |
| CornerRadius | float | FluentGraphics.ControlCornerRadius(4f) | 徽章圆角,赋值钳制到非负。 |

### 事件

无事件:纯展示控件,不响应点击与悬停。

### 方法

| 方法 | 说明 |
| --- | --- |
| void SizeToContent() | 按"内边距 + 图标 + 两段文本"重算控件尺寸,最小宽 24px。 |
| Size GetPreferredSize(Size) | 返回同样的内容尺寸,供 TableLayoutPanel/FlowLayoutPanel 布局使用。 |

### 示例

```csharp
var build = new FluentShield
{
    Subject = "build",
    Status = "passing",
    Appearance = ControlAppearance.Success
};

var version = new FluentShield
{
    Subject = "nuget",
    Status = "1.6.0",
    Appearance = ControlAppearance.Primary,
    Icon = SymbolRegular.Box24
};

var license = new FluentShield { Subject = "license", Status = "MIT" };          // Secondary:两段同色,呈灰阶
var broken = new FluentShield { Subject = "health", Status = "failing", Appearance = ControlAppearance.Danger, Icon = SymbolRegular.Empty };

Controls.Add(build);
Controls.Add(version);
Controls.Add(license);
Controls.Add(broken);
```

### 备注

- 文案取自 `Subject`/`Status`。继承来的 `Text` 是 `Status` 的别名:写 `shield.Text = "1.7.0"` 等同写 `Status`,读回也是右段文本;它标了 `Browsable(false)` 与隐藏序列化,不会在属性窗口里与 `Status` 重复出现,序列化仍走 `Status`。
- 构造函数设置 `AutoSize = true`、`TabStop = false`、默认光标、背景透明;度量用 BodyStrong 字重,左右内边距 8px、图标框 12px、段间距 6px,均为逻辑像素并按 DPI 缩放,高度取 Max(20, 字体高 + 6)。更换 `Font` 后需要手动调用 `SizeToContent()`。
- 右段配色映射:Success→SystemFillSuccess、Danger→SystemFillCritical、Caution→SystemFillCaution、Info→SystemFillAttention、Primary→AccentFillDefault、Dark→固定深灰、Light→固定浅灰、Secondary 与 Transparent→ControlStrongFillDefault。右段文字按填充亮度自动在深/浅之间选择,保证可读。
- 左段固定使用深色底 ControlStrongFillDefault 与 TextOnAccentPrimary,因此 `Appearance` 不会改变左段。
- 手动加宽时右段文字始终贴右内边距排列,左段宽度仍按内容计算;宽度小于内容需求时两段会重叠,建议保持自适应尺寸。
- `Enabled = false` 时两段填充按约 38% 不透明度压到底色上、文字统一变禁用色,是"淡化"而非隐藏;主题切换后自动重绘。

## FluentGotoTop

滚动跳转按钮(继承 FluentButton):每次激活让目标滚动宿主按固定步长平滑滑行一段距离,支持向上/向下。适合长列表、日志区、富文本旁的滚动辅助按钮。注意它并非"一键回顶",一次点击只移动 `Step` 像素。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Target | Control | null | 被滚动的控件;设计器提供同窗体控件下拉(ReferenceConverter)。未设置时点击无任何效果。 |
| Step | int | 96 | 每次激活移动的距离,单位是设备像素;赋值钳制到最小 1。 |
| Duration | int | 220 | 滑行时长(毫秒);0 表示不动画、一次跳到位;赋值钳制到非负。 |
| Direction | FluentGotoTopDirection | FluentGotoTopDirection.Up | 滚动方向;图标仍是内置箭头时一并换成 ArrowUp24/ArrowDown24,自定义图标不受影响。 |
| IsScrolling | bool | false | 只读,滑行是否仍在进行。 |

继承属性(`Appearance`、`Icon`、`CornerRadius`)见 FluentButton 一节。

`FluentGotoTopDirection`:

| 成员 | 含义 |
| --- | --- |
| Up | 向顶部方向滚动(负偏移)。 |
| Down | 向底部方向滚动(正偏移)。 |

### 事件

无新增事件,继承标准 WinForms 事件;`Click` 先触发,随后才开始滚动,因此可以在 `Click` 里改 `Target` 或 `Step` 影响本次滚动。

### 方法

| 方法 | 说明 |
| --- | --- |
| void PerformGoto() | 手动执行一次滚动;Target 为 null 或已释放时静默返回。重复调用会中断上一次滑行并重新起算。 |

### 示例

```csharp
var log = new RichTextBox { Dock = DockStyle.Fill, ScrollBars = RichTextBoxScrollBars.Vertical };

var gotoTop = new FluentGotoTop
{
    Target = log,
    Direction = FluentGotoTopDirection.Up,
    Step = 96,
    Duration = 220,
    Size = new Size(40, 40),
    Appearance = ControlAppearance.Secondary
};
gotoTop.Click += (s, e) => Console.WriteLine("已上移 " + gotoTop.Step + " 像素");

var gotoBottom = new FluentGotoTop
{
    Target = log,
    Direction = FluentGotoTopDirection.Down,
    Size = new Size(40, 40)
};

Controls.Add(log);
Controls.Add(gotoTop);
Controls.Add(gotoBottom);
```

### 备注

- 构造函数把 `Text` 置空、`Icon` 设为 ArrowUp24,即默认是纯图标按钮;继承的 `AutoSize` 此时只算出内边距宽度,请显式给定 `Size`(如 40x40)或设置 `Text`。
- 修改 `Direction` 只在图标仍是内置箭头(ArrowUp24/ArrowDown24)时替换字形;一旦你把 `Icon` 换成别的符号,之后改 `Direction` 不再覆盖它,滚动方向仍然生效。
- 滑行由 15ms 一拍的 WinForms Timer 驱动,采用三次缓出曲线(1 - (1 - t)^3)按累计偏移增量滚动,结束时补齐余量;`Duration = 0` 则单步到位。滑行期间 `IsScrolling` 为 true。
- `Target` 的类型决定滚动方式:开启 `AutoScroll` 的 ScrollableControl 走 `AutoScrollPosition`;ListBox 走 `TopIndex`;DataGridView 走 `FirstDisplayedScrollingRowIndex`;TextBox/RichTextBox 通过 EM_LINESCROLL 消息按行滚;TreeView 逐可见节点推进 `TopNode`;其他控件向句柄投递 WM_MOUSEWHEEL(每 120 单位一格)。目标必须是这些类型之一或自身处理滚轮消息,否则不动。
- `Step` 是设备像素,不随 DPI 自动缩放;高 DPI 下想保持视觉距离需自行按比例放大。
- 按钮内部不持有 Target 的生命周期:Target 先被释放时后续点击静默无效,但 Target 为 null 也不会报错。

## FluentLabel

Fluent 风格文本标签(继承 Label):默认使用次要文本色,随主题与禁用状态自动变色。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| UseSecondaryColor | bool | true | true 使用次要文本色(TextFillSecondary),false 使用主要文本色(TextFillPrimary) |

### 事件

无额外事件,继承标准 WinForms 事件。

### 示例

```csharp
var caption = new FluentLabel
{
    Text = "此设置将在下次启动时生效",
    AutoSize = true
};
var title = new FluentLabel
{
    Text = "常规设置",
    UseSecondaryColor = false,
    AutoSize = true
};
Controls.Add(caption);
Controls.Add(title);
```

### 备注

- 控件禁用(`Enabled = false`)时自动切换为禁用文本色(TextFillDisabled),与 `UseSecondaryColor` 无关。
- 构造函数设置 `UseMnemonic = false`,文本中的 `&` 按字面显示,不会被解释为助记键。
- 内部启用 `UseCompatibleTextRendering`(GDI+ 渲染),以保证在 Mica 等系统 backdrop 上文字 alpha 正确。

## FluentSeparator

Fluent 风格分隔线:1px 细线,颜色取主题的分隔线色(DividerStrokeDefault)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Orientation | Orientation | Orientation.Horizontal | 分隔线方向;Vertical 时绘制竖线 |

### 事件

无额外事件,继承标准 WinForms 事件。

### 示例

```csharp
var hLine = new FluentSeparator { Width = 300 };

var vLine = new FluentSeparator
{
    Orientation = Orientation.Vertical,
    Size = new Size(1, 48)
};
Controls.Add(hLine);
Controls.Add(vLine);
```

### 备注

- 默认尺寸 100x1、`TabStop = false`、背景透明;线绘制在控件宽/高的中点位置。
- 用作竖线时需要手动把 `Width` 设为 1(或较小值)并给定 `Height`。

## FluentAnchor

相对定位容器(继承 Panel):把第一个子控件摆放在可用空间内 0~1 的相对位置上。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| RelativePosition | PointF | (0.5f, 0.5f) | 子控件的相对位置,X/Y 取值 0~1;(0,0) 左上、(0.5,0.5) 居中、(1,1) 右下 |

### 事件

无额外事件,继承标准 WinForms 事件。

### 示例

```csharp
var anchor = new FluentAnchor
{
    Dock = DockStyle.Fill,
    RelativePosition = new PointF(1f, 1f) // 右下角
};
anchor.Controls.Add(new FluentButton
{
    Text = "下一步",
    Appearance = ControlAppearance.Primary
});
Controls.Add(anchor);
```

### 备注

- 只布局 `Controls[0]`(第一个子控件),其余子控件不受影响;位置按 `(容器尺寸 - 子控件尺寸) * 相对值` 计算并钳制到非负。
- 背景透明,本身不绘制任何内容;容器尺寸变化时自动重新布局。

## FluentRatingControl

星级评分控件:交互式五角星评分,支持悬停预览与只读展示。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Value | int | 0 | 当前评分(点亮的星数),自动钳制到 0~Maximum |
| Maximum | int | 5 | 星星总数,最小为 1 |
| ReadOnly | bool | false | 只读模式:不响应点击与悬停,光标恢复为默认箭头 |

### 事件

- `ValueChanged`(EventHandler):`Value` 变化时触发。

### 示例

```csharp
var rating = new FluentRatingControl
{
    Maximum = 5,
    Value = 3,
    Size = new Size(160, 32)
};
rating.ValueChanged += (s, e) =>
{
    Console.WriteLine("当前评分:" + rating.Value);
};
Controls.Add(rating);

var showOnly = new FluentRatingControl { Value = 4, ReadOnly = true };
Controls.Add(showOnly);
```

### 备注

- 鼠标悬停时以强调色预览将要选中的星数,离开后恢复实际值;左键点击第 N 颗星即把 `Value` 设为 N。
- 星星尺寸由控件大小自动推算(`Min(Height-4, (Width-4)/Maximum)`),默认尺寸 140x28;修改 `Maximum` 后建议同步加宽控件。
- 调小 `Maximum` 时,超出的评分会被夹回新上限并触发 `ValueChanged`,指向已消失星星的悬停预览也会一并清除,不会残留半截高亮。

## FluentThumbRate

赞/踩二选一评价控件:一对拇指图标,选中项以强调色高亮。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Value | int | 0 | 评价状态:1 = 赞,-1 = 踩,0 = 未评价;赋值自动钳制到 [-1, 1] |

### 事件

- `ValueChanged`(EventHandler):`Value` 变化时触发。

### 示例

```csharp
var thumb = new FluentThumbRate();
thumb.ValueChanged += (s, e) =>
{
    switch (thumb.Value)
    {
        case 1: SendFeedback("like"); break;
        case -1: SendFeedback("dislike"); break;
        default: SendFeedback("none"); break;
    }
};
Controls.Add(thumb);
```

### 备注

- 再次点击已选中的拇指会取消评价(`Value` 回到 0),赞与踩互斥。
- 默认尺寸 72x32,两个点击区各为 32x28,分别贴左、贴右;悬停时显示浅色底。

## FluentArc

圆弧控件:绘制一段带圆头端点的圆环弧线,常用于拼出进度环/加载环等视觉效果。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| StartAngle | float | 0f | 起始角度(度),GDI+ 约定:0 度指向 3 点钟方向,顺时针为正 |
| EndAngle | float | 270f | 结束角度(度),绘制从 StartAngle 到 EndAngle 的弧 |
| Thickness | float | 4f | 弧线粗细(像素) |
| ArcColor | Color | Color.Empty | 弧线颜色;Empty 时使用主题强调色(SystemAccentColorPrimary) |

### 事件

无额外事件,继承标准 WinForms 事件。

### 示例

```csharp
var arc = new FluentArc
{
    Size = new Size(48, 48),
    StartAngle = -90f,
    EndAngle = 180f,   // 从 12 点钟方向顺时针画 270 度
    Thickness = 5f
};
Controls.Add(arc);
```

### 备注

- 扫过角度(`EndAngle - StartAngle`)接近 0 时不绘制任何内容;端点为圆头(LineCap.Round)。
- 本身不含动画;配合 Timer 周期性修改 `StartAngle`/`EndAngle` 即可实现旋转加载环。
- `TabStop = false`,纯展示控件,不参与 Tab 焦点循环。

## FluentTag

标签芯片:带可选前置图标和右侧移除按钮的小圆角块,尺寸按内容自适应。通常由 FluentTagContainer 承载做换行排布,也可以单独放在任意容器上当作可点击/可删除的标记使用。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | "" | 芯片文本,重写自 Control.Text;赋值后自动重算尺寸。 |
| Icon | SymbolRegular | SymbolRegular.Empty | 文本左侧的 14px 字形;Empty 表示不显示,赋值后重算尺寸。 |
| Appearance | ControlAppearance | ControlAppearance.Secondary | Primary 为强调色实心填充且不描边,其余值为浅色底加描边。 |
| CanRemove | bool | true | 是否显示右侧移除按钮;显式赋值后该芯片不再受容器 CanRemoveTags 策略覆盖。 |
| CornerRadius | float | FluentGraphics.ControlCornerRadius(4f) | 芯片圆角,赋值钳制到非负。 |
| AutoSize | bool | true | 构造函数中开启;关闭后尺寸需自行给定,文本按省略号裁剪。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| TagClicked | 左键在芯片非移除区抬起时触发(Enabled 为 true),即 DefaultEvent。 |
| Removing | EventHandler&lt;FluentTagCancelEventArgs&gt;:移除动作前触发,参数 `Tag` 指向本芯片,置 `Cancel = true` 可阻止移除。 |
| Removed | EventHandler:仅当芯片的直接父容器不是 FluentTagContainer 时,由 RequestRemove 触发。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| void RequestRemove() | 依次执行:触发 Removing(可取消)→ 从父容器移除 → 触发 Removed → Dispose。父容器是 FluentTagContainer 时转交其 RemoveTag,由容器触发 TagRemoved,此时本芯片的 Removed 不会触发。 |
| void SizeToContent() | AutoSize 为 true 时按"内边距 + 图标 + 文本 + 移除区"重算尺寸,最小 24x22。 |
| Size GetPreferredSize(Size) | 返回同样的内容尺寸,忽略传入的建议值;容器布局依赖它。 |

### 示例

```csharp
var plain = new FluentTag { Text = "fluent" };

var primary = new FluentTag
{
    Text = "winforms",
    Appearance = ControlAppearance.Primary,
    CanRemove = false            // 固定项,不给移除按钮
};

var typed = new FluentTag { Text = "design tokens", Icon = SymbolRegular.Tag24, Appearance = ControlAppearance.Info };
typed.TagClicked += (s, e) => FilterBy(typed.Text);
typed.Removing += (s, e) =>
{
    if (!ConfirmDelete()) e.Cancel = true;    // 拦截删除
};
typed.Removed += (s, e) => Console.WriteLine("已移除(仅非容器宿主时触发)");

Controls.Add(plain);
Controls.Add(primary);
Controls.Add(typed);
```

### 备注

- 移除热区是右侧固定 18px,关闭字形 12px 居中绘制,悬停时从次要文字色升到主文字色;点击该区域走 RequestRemove,不会触发 `TagClicked`。
- 尺寸构成:左右各 10px 内边距、图标 14px 加 4px 间距、移除区 18px,最小 24x22、高度取 Max(22, 字体高 + 10);构造函数先给 Height = 26 再调用 SizeToContent,最终高度由字体决定。
- 键盘:聚焦后按 Delete 或 Back 等价于点击移除按钮(同样经过 `Removing` 可取消);Enter/Space 无动作。`TabStop` 默认 true,焦点框在显示焦点提示时绘制。
- 非 Primary 外观用 ControlAltFill 系列(悬停/按下逐档加深)加 CardStrokeDefaultSolid 描边;Primary 外观走按钮同款填充与 TextOnAccent 前景。
- 由 FluentTagContainer 承载时,`CanRemove` 的初值会被容器当前的 `CanRemoveTags` 覆盖(除非你在 AddTag 之前显式赋过值);Dispose 由容器负责,移除后不要再引用该实例。

## FluentTagContainer

标签宿主(继承 Panel):把 FluentTag 芯片按行流式排布、自动换行,并可用 `MaxRows` 把超出部分收进一个 `+N` 溢出芯片。适合关键词、收件人、附件这类可能超出一行的标签集合。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Gap | int | 6 | 芯片之间的水平与垂直间距(像素);赋值钳制到非负,立即重排并重绘容器表面。 |
| MaxRows | int | 0 | 行数上限,0 表示不限行数、全部显示;赋值钳制到非负,重排并重绘容器表面。 |
| CanRemoveTags | bool | true | 容器级移除策略,施加到所有未显式设置过 CanRemove 的芯片。 |
| Tags | ReadOnlyCollection&lt;FluentTag&gt; | 空集合 | 只读视图,当前托管的标签列表;任何增删操作都会抛 `NotSupportedException`。 |
| HiddenCount | int | 0 | 只读,被收进 `+N` 芯片的标签数量。 |
| Padding | Padding | 6 | 构造函数设定的内容内边距,参与布局与溢出判定。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| TagAdded | EventHandler&lt;FluentTagEventArgs&gt;:AddTag 成功后触发,参数 `Tag` 为新增芯片;即 DefaultEvent。 |
| TagRemoved | EventHandler&lt;FluentTagEventArgs&gt;:RemoveTag 中在重排之后、Dispose 之前触发,处理器内仍可读取被移除芯片的 Text 等属性。 |
| OverflowClicked | 左键按下在 `+N` 溢出芯片上时触发,参数为普通 EventArgs;容器不会因此展开标签。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| FluentTag AddTag(string text) | 新建一个仅设置 Text 的 FluentTag 并加入容器,返回该实例。 |
| FluentTag AddTag(FluentTag tag) | 加入已有芯片(施加容器移除策略、加入 Controls 并重排),返回同一实例;tag 为 null 抛 ArgumentNullException。 |
| void RemoveTag(FluentTag tag) | 移除并重排、触发 TagRemoved、Dispose 该芯片;tag 为 null 或不属于本容器时静默返回。 |
| void ClearTags() | 逐个调用 RemoveTag 清空,每个标签都会触发一次 TagRemoved。 |

### 示例

```csharp
var tags = new FluentTagContainer
{
    Size = new Size(360, 96),
    Gap = 6,
    MaxRows = 2,
    CanRemoveTags = true
};
tags.AddTag(new FluentTag { Text = "winforms", Appearance = ControlAppearance.Primary });
tags.AddTag(new FluentTag { Text = "fluent", Icon = SymbolRegular.Play24 });
tags.AddTag(new FluentTag { Text = "design tokens", Appearance = ControlAppearance.Info });
tags.AddTag("net46 → net10");
tags.AddTag("mica");
tags.AddTag("backdrop");                       // 第 2 行放不下,折叠成 +N

tags.TagAdded += (s, e) => Console.WriteLine("新增:" + e.Tag.Text);
tags.TagRemoved += (s, e) => Console.WriteLine("剩余:" + tags.Tags.Count);
tags.OverflowClicked += (s, e) =>
{
    tags.MaxRows = 0;                          // 自己实现"展开全部"
    tags.Height = 240;
};

var editable = new FluentTagContainer { Dock = DockStyle.Top, CanRemoveTags = true };
var fresh = editable.AddTag("tag " + (editable.Tags.Count + 1));
fresh.TagClicked += (s, e) => BeginRename(fresh.Text);

Controls.Add(tags);
Controls.Add(editable);
```

### 备注

- 芯片有两条等价入口:`AddTag`(直接调用即可)与把 `FluentTag` 放进容器 `Controls`(设计器生成的代码走这条)。后者会被容器自动收养——登记进 `Tags`、套用容器移除策略、参与换行布局并触发 `TagAdded`;反之 `Controls.Remove` 与 `RemoveTag` 都只走一条路,`Tags` 不会残留悬挂引用,`TagRemoved` 恰好触发一次。容器 `Dispose` 时子控件自行脱落,不再向订阅者抛事件。
- `Tags` 返回 `ReadOnlyCollection<FluentTag>` 快照式视图,任何增删都会抛 `NotSupportedException`;要改集合请用 `AddTag`/`RemoveTag` 或直接操作 `Controls`。
- 布局按 `Width - Padding` 判定换行:仅由容器宽度和 `MaxRows` 决定,与容器 `Height` 无关。高度不足时后面的行会被裁掉,需要自己给足高度。
- 达到 `MaxRows` 时在末行剩余位置画 `+N`(N = HiddenCount,最小宽 34px、高度取当前行高且不小于 22px),并把其余芯片 `Visible = false`。若末行已无空间容纳该芯片,溢出芯片会占用最后一个已放置标签的矩形并把它隐藏(仅有一个标签时退化为从 Padding.Left 起画)。
- 溢出芯片只是绘制在容器表面,不是子控件:它只在 `HiddenCount > 0` 时可点,且点击不会自动展开,请在 `OverflowClicked` 里自行放宽 `MaxRows` 或加高容器。也正因为由容器绘制,改 `Gap` 与改 `MaxRows` 一样会在重排之外整体重绘容器,溢出片跟着搬到新位置。
- 移除按钮显隐遵循"芯片显式赋值优先":容器 `CanRemoveTags` 只影响未单独设置过 `CanRemove` 的芯片,已设置过的保持自己的值。
- 容器开启双缓冲与 UserPaint,背景透明,订阅主题变化后自动重绘;芯片的实际高度取 `FluentTag.GetPreferredSize` 的行高,同一行内标签高度会被拉齐到该行最大值。
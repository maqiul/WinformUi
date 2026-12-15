# 对话框与弹出层控件

本篇介绍 WinformUi 的对话框与弹出层:`FluentMessageBox`(Fluent 风格消息框)、`FluentContentDialog`(窗体内模态内容对话框)、`FluentFlyout`(锚定弹出层)、`FluentPopupForm`(无边框圆角弹出窗体)、`FluentDrawer`(滑入式侧面板)和 `FluentToolTip`(Fluent 风格工具提示)。均位于命名空间 `WinformUi.Controls`。示例代码省略 `using` 行,使用时请引入 `System`、`System.Drawing`、`System.Windows.Forms`、`WinformUi.Controls`、`WinformUi.Theming` 等命名空间。

## FluentMessageBox

Fluent 消息框:静态类,弹出一个无边框、圆角、随主题换肤的模态对话框,顶部可选严重级别图标与标题,底部分隔线下方排布按钮,同步返回 `DialogResult`。

### 方法

| 重载 | 说明 |
| --- | --- |
| `static DialogResult Show(string text)` | 只显示正文,无标题无图标,单个 OK 按钮。 |
| `static DialogResult Show(string text, string title)` | 带标题,单个 OK 按钮。 |
| `static DialogResult Show(IWin32Window owner, string text, string title, MessageBoxButtons buttons, MessageBoxIcon icon)` | 完整重载。`owner` 为 null 时以当前活动窗体为宿主(无宿主则按屏幕居中);`buttons` 决定按钮组合;`icon` 决定标题左侧的级别图标。 |

参数取值均为 WinForms 标准枚举:

| MessageBoxButtons | 按钮(左→右) | 主按钮 |
| --- | --- | --- |
| OK | OK | OK |
| OKCancel | OK、Cancel | OK |
| YesNo | Yes、No | Yes |
| YesNoCancel | Yes、No、Cancel | Yes |
| RetryCancel | Retry、Cancel | Retry |
| AbortRetryIgnore | Abort、Retry、Ignore | Retry |

| MessageBoxIcon | 图标 | 颜色 |
| --- | --- | --- |
| None | 不绘制 | — |
| Information | 信息符号 | `SystemFillAttention` |
| Warning | 警告三角 | `SystemFillCaution` |
| Error | 错误圆圈 | `SystemFillCritical` |
| Question | 问号 | `SystemFillAttention` |

### 示例

```csharp
// 最简单的提示
FluentMessageBox.Show("已保存到剪贴板");

// 确认对话框
if (FluentMessageBox.Show(null, "删除后无法恢复,确定继续吗?", "删除记录",
        MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
{
    DeleteSelected();
}

// 父窗体拥有焦点与位置
DialogResult result = FluentMessageBox.Show(this, "网络请求失败,是否重试?", "离线",
    MessageBoxButtons.RetryCancel, MessageBoxIcon.Error);
```

### 备注

- 对话框为 `FormBorderStyle.None` + 圆角 Region,`ShowInTaskbar = false`、`TopMost = true`,
  `StartPosition = CenterParent`;固定宽 440 像素,高度按正文换行后的实际行数计算。
- 主按钮使用 `ControlAppearance.Primary` 并成为 `AcceptButton`(回车触发);带 `DialogResult.Cancel`
  的按钮成为 `CancelButton`(Esc 触发)。按钮文字为英文 OK/Cancel/Yes/No/Retry/Abort/Ignore,
  需要本地化文案时请改用 `FluentContentDialog`。
- `Show` 是阻塞的模态调用,返回值即用户点击的按钮;内部对话框实例在返回前已 `Dispose`。
- 标题与图标都为空时不绘制头部,对话框更紧凑;标题非空但图标为 None 时只画标题文字。
- 消息框背景始终跟随当前主题调色板:即使在本实例构造之后再切换深浅主题,弹出的消息框也会重涂成新主题,不会残留旧主题底色。

## FluentContentDialog

Fluent 内容对话框:在窗体客户区内铺一层烟色遮罩,中央显示圆角对话框面板,底部最多三个按钮(主按钮/次按钮/关闭按钮)。

注意:它是普通类,**不是 Form 也不是 Control**,`Show` 不阻塞、不返回 `DialogResult`;结果通过按钮事件获取。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | null | 对话框标题(Subtitle 字体)。 |
| Content | Control | null | 内容控件,置于标题下方;宽度被强制为面板宽 - 48,高度取 `max(Content.Height, 60)`。 |
| PrimaryButtonText | string | null | 主按钮(强调色)文本;为空则不创建该按钮。 |
| SecondaryButtonText | string | null | 次按钮文本;为空则不创建该按钮。 |
| CloseButtonText | string | "Close" | 关闭按钮文本;置为空字符串可隐藏该按钮。 |

### 事件/方法

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| PrimaryButtonClick | event EventHandler | 点击主按钮时触发,随后自动 Close。 |
| SecondaryButtonClick | event EventHandler | 点击次按钮时触发,随后自动 Close。 |
| CloseButtonClick | event EventHandler | 点击关闭按钮时触发,随后自动 Close。 |
| Closed | event EventHandler | 对话框关闭(任意按钮或点击遮罩)后触发。 |
| Show | void Show(Form owner) | 在指定窗体内显示对话框;立即返回,不阻塞。重复调用或 owner 为 null 时忽略。 |
| Close | void Close() | 移除并销毁遮罩,触发 Closed。 |

### 示例

```csharp
var content = new Panel { Size = new Size(360, 90), BackColor = Color.Transparent };
var input = new FluentTextBox { Width = 360, PlaceholderText = "项目名称", Location = new Point(0, 28) };
content.Controls.Add(new FluentLabel { Text = "输入新项目的名称:", AutoSize = true, Location = new Point(0, 0) });
content.Controls.Add(input);

var dialog = new FluentContentDialog
{
    Title = "创建项目",
    Content = content,
    PrimaryButtonText = "创建",
    SecondaryButtonText = "取消",
    CloseButtonText = "关闭"
};

// 通过事件取"结果":主按钮里读取输入,在 Closed 中统一收尾
dialog.PrimaryButtonClick += (s, e) => Console.WriteLine("创建项目:" + input.Text);
dialog.SecondaryButtonClick += (s, e) => Console.WriteLine("用户取消");
dialog.Closed += (s, e) => Console.WriteLine("对话框已关闭");

dialog.Show(this);   // this 为当前 Form;非阻塞,代码继续往下执行

// 也可以在业务代码中主动关闭
// dialog.Close();
```

### 备注

- 点击烟色遮罩(对话框以外区域)等同于轻关闭:直接 `Close()`,只触发 `Closed`,不触发任何按钮事件。
- 三个按钮点击后都会自动关闭,无需在事件里再调 `Close()`;需要"校验失败不关闭"的场景请改用自定义窗体。
- `Show` 会通过反射把 Content 的 `DoubleBuffered` 设为 true,以避免 Mica 背景下内容控件出现透明破洞;Content 会被 reparent 到对话框面板,`Close` 时只是从面板摘下、不会连同面板一起被 Dispose,同一个内容控件可以在下一次 `Show` 里继续用。宿主窗体已释放时调用 `Close` 也安全返回,不抛异常。
- 遮罩与对话框面板的底色都是在 `Show` 时从当时调色板复制的,因此两者内部都订阅了主题变化:对话框打开期间切换主题,烟色遮罩与面板会即时重着色,不必等下一次 `Show`。
- 宿主窗体关闭时,对话框会先自行 `Close()` 再放行窗体:内容控件先从遮罩上摘下,不会被遮罩连带销毁,`Parent` 回到 `null`,实例交还调用方继续复用。
- 对话框宽度会随宿主收窄,但不会在很窄的宿主上算成负数或挤没:最小保持 240 像素。

## FluentFlyout

Fluent 弹出层:把任意内容控件放进圆角弹出窗体,锚定在某个控件下方显示,失焦自动关闭。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Content | Control | null | 弹出层内容;弹出窗体客户区尺寸为内容尺寸四周各加 8px。 |

### 事件/方法

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| Closed | event EventHandler | 弹出窗体关闭(含轻关闭)后触发。 |
| ShowAt | void ShowAt(Control anchor) | 在锚点控件下方弹出;已打开、Content 或 anchor 为 null 时忽略。 |
| Close | void Close() | 关闭弹出层。 |

### 示例

```csharp
var anchorButton = new FluentButton { Text = "更多操作", AutoSize = true, Location = new Point(24, 24) };
Controls.Add(anchorButton);

var content = new Panel { Size = new Size(240, 96) };
content.Controls.Add(new FluentLabel
{
    Text = "快捷操作",
    AutoSize = true,
    UseSecondaryColor = false,
    Location = new Point(12, 10)
});
var action = new FluentButton { Text = "重命名", AutoSize = true, Location = new Point(12, 40) };
content.Controls.Add(action);

var flyout = new FluentFlyout { Content = content };
action.Click += (s, e) => flyout.Close();
flyout.Closed += (s, e) => Console.WriteLine("弹出层已关闭");
anchorButton.Click += (s, e) => flyout.ShowAt(anchorButton);
```

### 备注

- 内部使用 `FluentPopupForm` 承载:点击弹出层以外区域(窗体失活)即自动关闭,Esc 也可关闭。
- 屏幕下方放不下时自动翻转到锚点上方,并保证不超出屏幕工作区右缘。
- 内容控件会被 reparent 到弹出窗体;窗体关闭会 Dispose 内容,复用内容前请注意生命周期。

## FluentPopupForm

无边框圆角弹出窗体:ComboBox、AutoSuggestBox、各类选择器共用的弹出宿主,带 Fluent 弹出层表面(圆角、描边、阴影)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| NoActivate | bool | false | 为 true 时弹出层不抢占焦点(拦截 WM_MOUSEACTIVATE),且失活不自动关闭;用于输入时保持焦点的建议列表。 |

### 事件/方法

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| ShowBelow | void ShowBelow(Control anchor, int popupHeight, int popupWidth = 0) | 在锚点下方定位并以锚点所在窗体为 owner 非模态显示;popupWidth 为 0 时取 `max(anchor.Width, 120)`。 |

其余为继承自 `Form` 的成员(`Show`、`Close`、`FormClosed` 等)。

### 示例

```csharp
var anchorButton = new FluentButton { Text = "选择", AutoSize = true, Location = new Point(24, 24) };
Controls.Add(anchorButton);

var popup = new FluentPopupForm();
var list = new FluentDropDownList
{
    Items = new List<string> { "选项一", "选项二", "选项三" },
    Dock = DockStyle.Fill
};
list.ItemClicked += (s, e) =>
{
    Console.WriteLine(list.SelectedItem);
    popup.Close();
};
popup.Controls.Add(list);
anchorButton.Click += (s, e) => popup.ShowBelow(anchorButton, 120);
```

### 备注

- 构造即设定:无边框、不显示任务栏、`TopMost = true`、手动定位、DPI 缩放、类阴影(CS_DROPSHADOW),背景为 `AcrylicBackgroundFillDefault`。
- 默认(`NoActivate = false`)失活即 `Close()`,按 Esc 也会关闭;显示与尺寸变化时自动应用圆角 Region。
- `ShowBelow` 的 popupHeight 是窗体总高度;下方空间不足时自动改为锚点上方弹出。

## FluentDrawer

Fluent 抽屉:一个从容器某条边滑入的侧面板,可选地在背后铺一层可点击关闭的暗化遮罩。适合放不值得另开对话框的次要内容(筛选条件、属性列表、辅助导航)。与 `FluentContentDialog` 的区别是:它不居中、不阻塞,而且它就是**一个 `Panel`**——放在哪个容器里,就只覆盖那个容器的客户区,内容控件直接加进它的 `Controls`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Placement | FluentDrawerPlacement | Left | 滑出所在的边。Left/Right 时面板占满宿主高度、`PanelWidth` 即宽度;Top/Bottom 时占满宿主宽度、`PanelWidth` 即高度。 |
| PanelWidth | int | 280 | 从所在边算起的面板厚度,赋值钳制为不小于 24。单位是设备像素,不做 DPI 缩放。 |
| Duration | int | 240 | 滑入/滑出时长(毫秒),钳制为不小于 0;0 表示瞬开瞬关,不启动定时器。 |
| ShowScrim | bool | true | 是否在面板下方铺暗化遮罩;运行中置 false 会立即移除已经存在的遮罩。 |
| ScrimOpacity | double | 0.55 | 遮罩的压暗程度,取值 0~1(超出自动钳制)。实际 alpha = round(opacity × 255 × 动画进度)。 |
| CloseOnScrimClick | bool | true | 点击遮罩即关闭(仅在完全打开状态下生效)。 |
| CloseOnEscape | bool | true | 用 Esc 关闭;经 `ProcessCmdKey` 实现,焦点需落在抽屉或其宿主链上。 |
| IsOpen | bool | false | 只读,仅在滑入动画完整跑完后为 true。 |
| IsAnimating | bool | false | 只读,当前是否有滑动正在进行。 |

其余继承 `Panel`。构造函数预设 `Size = new Size(280, 320)`、`Visible = false`、`TabStop = false`;类上标注 `[DefaultEvent("Opened")]`。位置与尺寸由控件自己按宿主 `ClientSize` 写入 `Bounds`,不要给抽屉设 `Dock`、`Anchor` 或 `Location`。

`FluentDrawerPlacement` 枚举(定义于 `WinformUi.Controls`):

| 值 | 含义 |
| --- | --- |
| Left | 从左边缘滑入(默认)。 |
| Right | 从右边缘滑入。 |
| Top | 从上边缘滑入。 |
| Bottom | 从下边缘滑入。 |

### 事件

| 事件 | 委托类型 | 说明 |
| --- | --- | --- |
| Opening | CancelEventHandler | 滑入开始前触发;置 `Cancel = true` 则保持关闭,面板不会显示。 |
| Closing | CancelEventHandler | 滑出开始前触发;置 `Cancel = true` 则保持打开。只有已完全打开时才会询问——打断一次正在进行的滑入不会触发它。 |
| Opened | EventHandler | 面板完全打开后触发。 |
| Closed | EventHandler | 面板完全收起后触发,此时 `Visible` 已为 false、遮罩已移除。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| `void Open()` | 滑入。`Parent` 为 null 时直接返回;已在滑入或已打开时重复调用,会从当前进度继续而不是重新开始。 |
| `void Close()` | 滑出。既没打开也不在滑入过程中时忽略。 |
| `void Toggle()` | 开则关、关则开。 |

### 示例

```csharp
// 宿主可以是任何容器:抽屉只覆盖它的客户区
var host = new Panel { Size = new Size(360, 280), BorderStyle = BorderStyle.FixedSingle };
Controls.Add(host);

var drawer = new FluentDrawer
{
    Placement = FluentDrawerPlacement.Right,
    PanelWidth = 190,
    Duration = 240,
    ShowScrim = true,
    CloseOnScrimClick = true,
    CloseOnEscape = true
};

// 它是 Panel:内容直接加进 Controls,自己给 Location 或 Dock
drawer.Controls.Add(new FluentLabel { Text = "筛选条件", AutoSize = true, Location = new Point(14, 16) });
var apply = new FluentButton
{
    Text = "应用",
    Appearance = ControlAppearance.Primary,
    Size = new Size(88, 32),
    Location = new Point(14, 200)
};
drawer.Controls.Add(apply);

apply.Click += (s, e) => drawer.Close();
drawer.Opened += (s, e) => Console.WriteLine("筛选面板已打开");
drawer.Closed += (s, e) => Console.WriteLine("筛选面板已关闭");

// 是否允许在未保存改动时收起
bool hasUnsaved = false;
drawer.Closing += (s, e) => e.Cancel = hasUnsaved;

host.Controls.Add(drawer);   // 必须先进容器,否则 Open() 不起作用
drawer.Open();               // 之后可用 drawer.Toggle() 开合
```

### 备注

- 宿主决定覆盖范围:抽屉是父容器 `Controls` 里的普通子控件,滑过的是**父控件的客户区**,不是整个窗体更不是屏幕。要盖住整窗就把它加到 `Form` 上(或一个铺满客户区的容器),加到 `SplitContainer` 的面板里就只覆盖那一块。
- z 序:`Open()` 把抽屉提到父容器 z 序最前(内部 `SetChildIndex(this, 0)`),遮罩紧随其后(index 1),因此会盖住同容器内的其他控件;关闭后抽屉只是 `Visible = false`,不会回到原来的层序位置。
- 遮罩是位图快照:内部遮罩控件在打开时用 `DrawToBitmap` 抓一张父容器图像,再叠一层黑色半透明。所以遮罩期间背景是静止画面,后面控件的重绘不会显示出来;父容器尺寸变化时会自动重抓。抓取失败(例如窗体已最小化)时退回用父背景色填充整块。
- 遮罩会拦截输入:即使 `CloseOnScrimClick = false`,遮罩仍然覆盖并吃掉下层的点击。要保留背景可交互就设 `ShowScrim = false`——抽屉本身不是模态,不屏蔽任何输入。
- `IsOpen` 只在动画结束后翻转:滑入过程中查询仍是 false,而此刻调用 `Toggle()` 会走"再次 Open"的分支续跑动画,不会把方向反过来;需要中途状态请查 `IsAnimating`。
- 动画是 15ms 一跳的三次缓出(cubic ease-out);中途反向 `Open`/`Close` 会从当前进度接着走(并按缓出曲线折算已耗时),不会跳回起点。
- `PanelWidth` 刻意不参与 DPI 缩放,高分屏下请按比例自行折算厚度;抽屉表面用 `LayerFillDefault`,朝向内容的一侧画一条 1 像素 `SurfaceStrokeFlyout` 描边,没有阴影。
- 主题切换时抽屉会自动重绘(内部订阅了 `ApplicationThemeManager`),无需手工 `Invalidate`。
- 关闭完成时遮罩会被移除并 Dispose;控件 `Dispose` 时会停表、解除父容器订阅并清掉遮罩,可随窗体正常释放。
- 关闭状态下抽屉被摆在宿主边缘外侧的收起位置,`Location` 因此不可用于判断可见性,请改用 `IsOpen` 或 `Visible`。
- 动画进行中父容器改变尺寸不会把面板硬 snap 到端点:剩余行程会按新尺寸继续滑完,遮罩透明度也同步刷新。

## FluentToolTip

Fluent 工具提示:自绘的圆角弹出层外观,替代系统默认的黄色方框 ToolTip。

### 属性

无自己声明的新公开属性;继承 `ToolTip` 的全部属性。构造函数已预设:`OwnerDraw = true`、`InitialDelay = 400`、`ReshowDelay = 100`、`AutoPopDelay = 8000`,可按需覆盖。

### 事件/方法

无自己声明的新公开事件或方法;内部已挂接继承的 `Popup`(按 DPI 精确测量文本尺寸)与 `Draw`(绘制圆角表面)事件。日常使用继承的 `SetToolTip(Control control, string caption)` 等方法即可。

### 示例

```csharp
var toolTip = new FluentToolTip();

var saveButton = new FluentButton { Text = "保存", Appearance = ControlAppearance.Primary, AutoSize = true };
toolTip.SetToolTip(saveButton, "保存当前文档(Ctrl+S)");

var openButton = new FluentButton { Text = "打开", AutoSize = true };
toolTip.SetToolTip(openButton, "工具提示会自动跟随当前主题。");

// 可选:调整延时
toolTip.InitialDelay = 300;
toolTip.AutoPopDelay = 5000;
```

### 备注

- 尺寸在 Popup 时按关联控件的 DPI 用 GDI 测量,绘制用 GDI+,两者一致保证文本恰好放下;不要自行订阅 Draw 覆盖外观。
- 外观取自当前主题调色板(`AcrylicBackgroundFillDefault` 表面 + `SurfaceStrokeFlyout` 描边),主题切换后自动生效。
- 一个实例可服务多个控件;文本为单行,不支持多行换行。
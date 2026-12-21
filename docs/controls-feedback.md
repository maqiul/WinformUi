# 反馈与进度控件

本篇介绍 WinformUi 中用于向用户传达状态与结果的控件:`FluentProgressBar`、`FluentProgressRing`、`FluentInfoBar`、`FluentBadge`、`FluentInfoBadge`、`FluentStepBar`、`FluentSnackbar`、`FluentErrorProvider`、`FluentLoadingScreen`、`FluentTaskbarProgress`、`FluentEmptyState`、`FluentSkeleton`。所有类型位于命名空间 `WinformUi.Controls`,配色随 `ApplicationThemeManager` 当前主题自动切换。示例代码省略 `using` 行,使用时请引入 `System`、`System.Drawing`、`System.Windows.Forms`、`WinformUi.Controls`、`WinformUi.Theming` 等命名空间。

## FluentProgressBar

Fluent 风格进度条:4 像素高的圆角轨道,支持确定进度与不确定(循环滚动)两种模式。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Minimum | double | 0 | 进度范围下限。 |
| Maximum | double | 100 | 进度范围上限。 |
| Value | double | 0 | 当前进度,自动钳制到 [Minimum, Maximum] 区间。 |
| IsIndeterminate | bool | false | 为 true 时播放循环滚动动画(内部 16ms 定时器),忽略 Value。 |

### 事件/方法

无自己声明的公开事件或方法;通过上述属性驱动。构造函数默认尺寸 200×8。

### 示例

```csharp
var progress = new FluentProgressBar
{
    Width = 320,
    Minimum = 0,
    Maximum = 100,
    Value = 40
};
Controls.Add(progress);

// 任务进度未知时切换为不确定模式
progress.IsIndeterminate = true;

// 拿到进度后切回确定模式
progress.IsIndeterminate = false;
progress.Value = 75;
```

### 备注

- 控件禁用(`Enabled = false`)时只绘制轨道,不绘制进度填充。
- 轨道高度固定为 4px 并在控件高度内垂直居中,增加 Height 不会加粗轨道。
- 进度填充使用系统强调色(`Palette.SystemAccentColorPrimary`)。

## FluentProgressRing

Fluent 风格进度环:旋转的强调色圆弧,表示"正在处理、进度未知"。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IsActive | bool | true | 为 true 时旋转动画运行;为 false 时停止定时器且不绘制任何内容。 |

### 事件/方法

无自己声明的公开事件或方法。构造函数默认尺寸 32×32;句柄创建时若 `IsActive` 为 true 会自动启动动画。

### 示例

```csharp
var ring = new FluentProgressRing
{
    Size = new Size(48, 48),
    Location = new Point(24, 24)
};
Controls.Add(ring);

// 工作完成后停止(停止后控件不绘制圆弧)
ring.IsActive = false;
```

### 备注

- 圆弧粗细随尺寸自适应:`max(2, min(Width, Height) / 10)`。
- 只有不确定模式,没有百分比进度;需要数值进度请用 `FluentProgressBar`。

## FluentInfoBar

Fluent 信息栏:按严重级别着色的横幅,含圆形图标、标题、正文和可选关闭按钮。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Severity | InfoBarSeverity | Informational | 严重级别,决定背景色、图标圆底色与图标字形。 |
| Title | string | "" | 加粗标题;与 Message 同时存在时分两行显示。 |
| Message | string | "" | 正文文本;单独存在时垂直居中显示。 |
| IsClosable | bool | true | 是否显示右侧关闭按钮。 |

`InfoBarSeverity` 枚举(定义于 `WinformUi.Controls`):

| 值 | 含义 |
| --- | --- |
| Informational | 信息(注意力色) |
| Success | 成功(绿色系) |
| Warning | 警告(警示色) |
| Error | 错误(严重色) |

### 事件/方法

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| CloseButtonClick | event EventHandler | 点击关闭按钮时触发(随后控件自动隐藏)。 |
| Closed | event EventHandler | 关闭按钮点击导致 `Visible = false` 之后触发。 |

### 示例

```csharp
var bar = new FluentInfoBar
{
    Severity = InfoBarSeverity.Warning,
    Title = "磁盘空间不足",
    Message = "剩余空间低于 10%,建议清理临时文件。",
    IsClosable = true,
    Width = 640
};
bar.CloseButtonClick += (s, e) => Console.WriteLine("用户关闭了提示");
Controls.Add(bar);
```

### 备注

- 构造函数默认尺寸 400×52;文本超宽时以省略号截断,不换行。
- 点击关闭按钮只会把 `Visible` 置为 false,不会从父容器移除控件;如需彻底移除请在 `Closed` 事件中自行 `Controls.Remove` 并 `Dispose`。
- 浅色主题下 Warning 图标使用深色字形以保证对比度,其余级别为白色字形。

## FluentBadge

Fluent 徽标:小胶囊形状的标签,用于展示 "New"、"Beta" 等短文本。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Content | string | "1" | 胶囊内显示的文本;赋值后控件按文本宽度重新量出胶囊尺寸。 |
| Appearance | ControlAppearance | Primary | 外观变体,决定填充色与前景色。 |

### 事件/方法

| 方法 | 说明 |
| --- | --- |
| `void SizeToContent()` | 按当前 `Content` 量宽并写回 `Size`;仅在 `AutoSize = true` 时生效。 |

构造函数预设 `AutoSize = true` 并立即量一次尺寸,高度固定 18 DIP(随 DPI 缩放),宽度按文本测量、最小 24 DIP。

### 示例

```csharp
var row = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 32 };
row.Controls.Add(new FluentBadge { Content = "New" });
row.Controls.Add(new FluentBadge { Content = "Preview", Appearance = ControlAppearance.Info });
row.Controls.Add(new FluentBadge { Content = "Beta", Appearance = ControlAppearance.Caution });
row.Controls.Add(new FluentBadge { Content = "Deprecated", Appearance = ControlAppearance.Danger });
Controls.Add(row);
```

### 备注

- `ControlAppearance` 可选值:Secondary、Primary、Info、Success、Caution、Danger、Transparent、Dark、Light。
- Secondary 外观特殊处理为强填充底色 + 反色文字。
- 胶囊圆角为高度的一半;`AutoSize` 默认开启,控件用绘制文本的同一套字体量出宽度,把胶囊加宽到文本 + 左右各 6 DIP(最小 24×18),因此 "New" 与 "Deprecated" 各自贴合自己的字数,不会再被裁成中间几个字母。
- 关掉 `AutoSize` 后 `Width` 归调用方管;文本装不下时按单行绘制并以省略号收尾,不会换行压字。

## FluentInfoBadge

Fluent 信息徽标:严重级别着色的小圆点(Value ≤ 0)或数字胶囊(Value > 0),常用于导航项角标。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Value | int | 0 | 0 或负数绘制圆点;正数绘制数字胶囊,并按数字的实际宽度自动调整尺寸。 |
| Severity | InfoBadgeSeverity | Attention | 严重级别,决定填充色。 |

`InfoBadgeSeverity` 枚举(定义于 `WinformUi.Controls`):

| 值 | 含义 |
| --- | --- |
| Attention | 注意力(默认,强调色系) |
| Informational | 信息 |
| Success | 成功 |
| Caution | 警示 |
| Critical | 严重 |

### 事件/方法

无自己声明的公开事件或方法。构造函数即按圆点尺寸初始化(10×10 DIP,随 DPI 缩放),与 `Value = 0` 的结果一致。

### 示例

```csharp
// 未读小红点
var dot = new FluentInfoBadge();

// 数字角标
var count = new FluentInfoBadge { Value = 12, Severity = InfoBadgeSeverity.Critical };

// 成功状态数字
var done = new FluentInfoBadge { Value = 8, Severity = InfoBadgeSeverity.Success };
```

### 备注

- 设置 `Value` 会自动改尺寸:正数为按数字实测宽度 + 左右各 4 DIP(最小 18×16)的胶囊,否则为 10×10 的圆点;构造函数与 `Value` 走同一套算法,不要再手动固定 Size。
- 数字文本使用反色(`Palette.TextFillInverse`)居中绘制。

## FluentStepBar

Fluent 步骤条:一排带序号的圆点由一条连线串起来,每步有标题和可选的第二行说明。用于分步流程(安装向导、分页表单、任务流水线)的进度指示。与 `FluentProgressBar` 的分工很清楚:进度条表达"完成了百分之多少",步骤条表达"离散的当前第几步、这一步是否失败";而且步骤条只负责展示,不接管上一步/下一步按钮,也不可点击。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Steps | FluentStepCollection | 空集合 | 按顺序给出每步标题的集合(继承 `StringCollection`,并重新实现非泛型 `IList`)。步数完全由它的条目数决定;集合的增删改会自动重绘控件,见备注。 |
| Descriptions | FluentStepCollection | 空集合 | 与 `Steps` 按索引对齐的第二行说明,同样自动重绘;某步缺项则该步不画说明。 |
| StepIndex | int | 0 | 当前步的从零开始的序号;序号小于它的步骤按"已完成"绘制(圆点变勾形)。赋值只保证不小于 0,绘制时再按实际步数收敛,类上标注 `[DefaultProperty("StepIndex")]`。 |
| Status | FluentStepStatus | Progress | 当前步的标记方式,同时影响连线填充,见枚举表。 |
| Orientation | FluentStepBarOrientation | Horizontal | 排列方向。 |
| ShowDescriptions | bool | true | 是否绘制说明行;为 false 时即使 `Descriptions` 有内容也不画。 |

其余继承 `FluentControlBase`(即 `Control`)。构造函数预设 `Size = new Size(520, 92)`,并设 `TabStop = false`、摘掉 `ControlStyles.Selectable`。

`FluentStepStatus` 枚举(定义于 `WinformUi.Controls`):

| 值 | 含义 |
| --- | --- |
| Progress | 当前步进行中:圆点为强调色实心 + 序号,连线只填充到当前步之前。 |
| Success | 整条流程成功完成:所有步骤(含当前步)都按已完成绘制,勾形填满、连线整条填充。 |
| Error | 当前步失败:仅当前圆点换成严重色底与白色序号,之前的步骤仍为已完成。 |

`FluentStepBarOrientation` 枚举(定义于 `WinformUi.Controls`):

| 值 | 含义 |
| --- | --- |
| Horizontal | 步骤自左向右排列,标题居中在圆点下方,说明再往下一行。 |
| Vertical | 步骤自上而下排列,标题左对齐在圆点右侧。 |

### 事件

无自己声明的公开事件。控件不接收焦点也不处理鼠标,点击某个步骤不会产生任何跳转。

### 方法

无自己声明的公开方法,完全由上述属性驱动;每个属性赋值都会立即重绘。

### 配色来源

| 元素 | 主题令牌 |
| --- | --- |
| 已完成/进行中圆点的填充 | `SystemAccentColorPrimary` |
| 圆点内的序号与勾形前景 | `TextOnAccentPrimary`(出错态改为白色) |
| 出错态当前圆点的填充 | `SystemFillCritical` |
| 未到达圆点的底/描边 | `ControlFillSecondary`(与父背景合成)/ `ControlStrokeDefault` |
| 连线已过段与未到段 | `SystemAccentColorPrimary` 与 `DividerStrokeDefault` |
| 步骤标题(已到达/未到达/整体禁用) | `TextFillPrimary` / `TextFillSecondary` / `TextFillDisabled` |
| 说明文字 | `TextFillSecondary` |
| 已完成圆点的勾形字形 | `SymbolRegular.Checkmark24` |

### 示例

```csharp
var steps = new FluentStepBar { Size = new Size(520, 96), StepIndex = 1 };
steps.Steps.AddRange(new[] { "准备", "打包", "推送", "校验" });
steps.Descriptions.AddRange(new[] { "提交", "构建", "发布", "轮询" });
Controls.Add(steps);

// 前进:最后一步之后再点就宣告整条流程成功
nextButton.Click += (s, e) =>
{
    if (steps.StepIndex >= steps.Steps.Count - 1)
    {
        steps.Status = FluentStepStatus.Success;
    }
    else
    {
        steps.Status = FluentStepStatus.Progress;
        steps.StepIndex = steps.StepIndex + 1;
    }
};

// 后退:回到上一步时清掉成功/错误标记
backButton.Click += (s, e) =>
{
    steps.Status = FluentStepStatus.Progress;
    steps.StepIndex = Math.Max(0, steps.StepIndex - 1);
};

// 当前步失败:只把 Status 换成 Error,StepIndex 保持不动
steps.Status = FluentStepStatus.Error;

// 竖向排布:标题落在圆点右侧,说明行仍然跟随
steps.Orientation = FluentStepBarOrientation.Vertical;
```

### 备注

- `Steps`/`Descriptions` 的类型是 `FluentStepCollection`(继承 `System.Collections.Specialized.StringCollection`):`Add`/`AddRange`/`Insert`/`Remove`/`RemoveAt`/`Clear` 和索引器赋值都会自动让控件重绘,运行期填步骤不必再手动 `Invalidate()`。因为基类的这些方法是密封的,通知靠 `new` 隐藏实现——把变量声明成 `StringCollection` 再调用就不会重绘,所以请直接用 `stepBar.Steps.xxx` 或声明为 `FluentStepCollection`。
- `StepIndex` 不做上限钳制,但绘制按"当前步 = `min(StepIndex, 步数-1)`"取值:赋一个超过最后一步的值只会停在最后一步,不会把整条流程画成已完成;稍后追加更多步骤时,当前步会自动落回该索引。想表达"全部完成"请用"StepIndex 停在最后一步 + `Status = Success`"。
- 步数按 `max(1, Steps.Count)` 计算;`Steps` 为空时整个控件不绘制任何东西,连空轨道也没有。
- 圆点直径固定 28 像素(随 DPI 缩放),连线粗细 2 像素;已完成圆点画勾形,进行中和未到达圆点画序号。
- 水平模式按控件宽度均分:第一个圆点落在 `Width / (步数 × 2)`,其余按 `(Width - 首点 × 2) / (步数 - 1)` 排开,每步标题区最小 60 像素。步数多或标题长时相邻标题会互相挤压并省略号截断,此时应加大 `Width` 或改用 `Vertical`。
- 垂直模式同理按 `Height` 均分圆点位置,标题可用宽度为 `Width - 圆点中心横坐标 - 圆点直径`,宽度过窄同样会截断。
- 说明行画在标题下方 18 像素(随 DPI 缩放)、高 16 像素,单行不换行。
- 设置 `Enabled = false` 只把文字换成禁用色、未到达圆点变暗,已完成与进行中的圆点仍是强调色,整体不会灰成一片。
- 想要"点某步跳某步"的向导交互,请自己在外部放按钮或在该区域盖一个透明控件按索引算命中,再写 `StepIndex`。
- `Steps`/`Descriptions` 在 `new` 隐藏成员之外还重新实现了非泛型 `IList`:经由 `IList` 的 `Add`/`Insert`/`Remove`/`RemoveAt`/`Clear`/索引器改动集合同样会走通知路径并自动重绘(设计器集合编辑器即走这条路径);放入非字符串条目会抛 `ArgumentException`。

## FluentSnackbar

Fluent Snackbar:窗体底部的瞬时通知条,可带一个操作按钮,超时自动隐藏。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | "" | 加粗标题;与 Message 同时存在时分两行显示。 |
| Message | string | "" | 正文文本。 |
| ActionText | string | "" | 右侧操作按钮文本;为空则不显示按钮。 |
| Timeout | int | 4000 | 自动隐藏延时(毫秒),设置时钳制为不小于 500。 |

### 事件/方法

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| ActionClick | event EventHandler | 点击操作按钮区域时触发(不会自动隐藏)。 |
| Hidden | event EventHandler | 调用 `HideSnackbar()`(含超时自动隐藏)后触发。 |
| ShowSnackbar | void ShowSnackbar() | 显示控件、置顶并重启超时计时。 |
| HideSnackbar | void HideSnackbar() | 停止计时、隐藏控件并触发 Hidden。 |
| Show(静态) | static FluentSnackbar Show(Form owner, string title, string message, string actionText = null) | 在窗体底部居中创建并显示一条 Snackbar,返回实例;隐藏后自动从窗体移除并 Dispose。 |

### 示例

```csharp
// 一行弹出(推荐):底部居中,4 秒后自动消失并自清理
FluentSnackbar.Show(this, "消息已发送", "你的消息已送达。", "撤销");

// 需要响应操作按钮时,接住返回的实例
var snackbar = FluentSnackbar.Show(this, "已删除 3 项", "", "撤销");
snackbar.ActionClick += (s, e) =>
{
    // 在这里执行撤销逻辑
    snackbar.HideSnackbar();
};

// 也可以手动放置并控制显示时机
var manual = new FluentSnackbar
{
    Title = "同步完成",
    Message = "共同步 128 个文件。",
    Timeout = 6000,
    Location = new Point(16, ClientSize.Height - 72),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Left
};
Controls.Add(manual);
manual.ShowSnackbar();
```

### 备注

- 构造函数默认尺寸 420×56;静态 `Show` 使用 `AnchorStyles.Bottom` 锚定在窗体底部上方 16px 处。
- 静态 `Show` 返回的实例在 Hidden 后已被移除并 Dispose,不要在隐藏后再访问它。
- 点击操作按钮只触发 `ActionClick`,是否隐藏由你决定(通常调用 `HideSnackbar()`)。

## FluentErrorProvider

Fluent 验证错误组件:继承 `Component`,不是可视 `Control`,也不是 WinForms 原生 `ErrorProvider` 那样的 `IExtenderProvider`。它在关联控件的**客户区内部**绘制严重色边框与右上角错误图标,并通过 Fluent 风格提示消息提供错误详情。

适合把业务校验结果显示在输入框、下拉框、掩码输入框等控件上。它只负责显示错误,不执行校验、不增加“Error”扩展属性,也不会自动阻止按钮点击或保存操作。

### 快速开始

下面是一个包含名称与邮箱两个字段、点击“保存”时校验的完整窗体。`FluentErrorProvider` 由窗体持有并显式释放,不需要加入 `Controls` 集合。

```csharp
using System;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Controls;

public sealed class ValidationDemoForm : FluentWindow
{
    private readonly FluentErrorProvider _errors = new FluentErrorProvider();

    private readonly FluentTextBox _name = new FluentTextBox
    {
        PlaceholderText = "请输入名称",
        Location = new Point(24, 24),
        Size = new Size(260, 32)
    };

    private readonly FluentTextBox _email = new FluentTextBox
    {
        PlaceholderText = "name@example.com",
        Location = new Point(24, 68),
        Size = new Size(260, 32)
    };

    public ValidationDemoForm()
    {
        Text = "ErrorProvider demo";
        ClientSize = new Size(420, 180);

        var save = new FluentButton
        {
            Text = "保存",
            Appearance = ControlAppearance.Primary,
            Location = new Point(24, 120),
            Size = new Size(88, 32)
        };

        Controls.AddRange(new Control[] { _name, _email, save });
        _name.TextChanged += (s, e) => _errors.ClearError(_name);
        _email.TextChanged += (s, e) => _errors.ClearError(_email);
        save.Click += OnSaveClick;
        _errors.ErrorChanged += OnErrorChanged;
    }

    private void OnSaveClick(object sender, EventArgs e)
    {
        // 示例只演示显示错误;实际项目中应仅在业务数据通过后保存。
        _errors.ClearErrors();

        if (string.IsNullOrWhiteSpace(_name.Text))
        {
            _errors.SetError(_name, "名称不能为空");
        }
        else if (_name.Text.Trim().Length > 30)
        {
            _errors.SetError(_name, "名称不能超过 30 个字符");
        }

        string email = (_email.Text ?? string.Empty).Trim();
        if (email.Length == 0)
        {
            _errors.SetError(_email, "邮箱不能为空");
        }
        else if (email.IndexOf('@') <= 0 || email.LastIndexOf('.') <= email.IndexOf('@') + 1)
        {
            _errors.SetError(_email, "请输入有效的邮箱地址");
        }
    }

    private void OnErrorChanged(object sender, ErrorChangedEventArgs e)
    {
        Console.WriteLine(e.Control.Name + ": " + _errors.GetError(e.Control));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _errors.Dispose();
        }

        base.Dispose(disposing);
    }
}
```

这个示例的邮箱判断只用于演示错误展示,不是完整的邮件地址解析器。生产环境可使用项目的邮箱校验规则或成熟库。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Icon | Image | `SystemIcons.Error` 生成的位图 | 错误图标。设为 `null` 时仍绘制错误边框,只隐藏图标。 |
| IconPadding | int | `2` | 图标距关联控件客户区边缘的内边距,单位为像素;不能为负数。 |
| BlinkStyle | ErrorBlinkStyle | `BlinkIfDifferentError` | 图标闪烁策略,使用原生 `System.Windows.Forms.ErrorBlinkStyle` 枚举。 |

设置自定义 `Icon` 后,组件只引用图像,不会释放调用方传入的 `Image`。请由设置图像的一方管理其生命周期。图标按原始宽高绘制,高度超过关联控件客户区高度时会被压缩;不会预留布局空间。

### 方法

| 方法 | 说明 |
| --- | --- |
| `void SetError(Control control, string message)` | 添加、替换或清除错误。`null` 和空字符串都会清除;纯空白字符串仍是一条有效错误消息。 |
| `string GetError(Control control)` | 返回指定控件的错误消息;无记录时返回 `null`。 |
| `void ClearError(Control control)` | 调用 `SetError(control, null)`。 |
| `void ClearErrors()` | 清除当前所有记录;每个实际被清除的控件分别触发一次 `ErrorChanged`。 |

`control` 为 `null` 时,`SetError` 和 `GetError` 抛出 `ArgumentNullException`。组件释放后,`SetError`、`Icon`、`IconPadding`、`BlinkStyle` 的设置操作抛出 `ObjectDisposedException`;`GetError` 读取空字典返回 `null`,`ClearError` 因空消息且无记录而直接返回,`ClearErrors` 直接返回。

### 事件

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| ErrorChanged | `event EventHandler<ErrorChangedEventArgs>` | 某个控件实际新增、修改或清除错误后触发。 |
| ErrorChangedEventArgs.Control | `Control` | 只读,返回错误发生变化的控件。 |

事件语义需要特别注意:

- 第一次设置非空消息、把消息 A 改成消息 B、把已有消息清空,都会触发事件。
- 重复设置相同消息,或对从未设置错误的控件调用清除,不会触发。
- `ClearErrors()` 按控件逐条触发;没有错误时不触发。
- 关联控件被 `Dispose` 时,对应记录被静默移除,不触发 `ErrorChanged`。
- 释放 `FluentErrorProvider` 本身会移除全部显示,也不触发 `ErrorChanged`。

如果需要在错误清除后执行“保存并关闭”,应检查业务数据是否有效,或读取 `GetError`,不要只依赖事件次数。

### ErrorBlinkStyle 行为

| 值 | 行为 |
| --- | --- |
| NeverBlink | 图标始终显示,不启动内部定时器。 |
| BlinkIfDifferentError | 默认值。已有错误的消息发生变化时,图标短暂闪烁约 4 个 500ms 节拍,然后恢复显示。首次设置错误不闪烁。 |
| AlwaysBlink | 只要存在错误就持续闪烁。 |

修改 `BlinkStyle` 会重置可见状态和闪烁计数。`Icon = null` 时没有可闪烁图标,但错误边框仍然显示。

### 设计器使用

1. 从工具箱把 `FluentErrorProvider` 拖到窗体上;它出现在组件栏,不会占据窗体客户区。
2. 在“属性”窗口设置 `Icon`、`IconPadding`、`BlinkStyle`。
3. 在代码中调用 `SetError` 关联运行时控件。当前组件不提供设计器中的控件选择器或 `Error` 扩展属性,也不会序列化运行时的错误文本。

设计器模式下关联控件不会挂接运行时 `Paint` 处理器,因此设计器不会显示错误边框。运行窗体后才会显示。

### 常见坑

- **它不是 `ErrorProvider` 的视觉换皮。** 原生 `ErrorProvider` 通常在控件外侧工作,本组件在客户区内绘制;不要按原生扩展属性模型编写代码。
- **图标和边框会覆盖内容。** 输入框右侧如果放密码显示按钮、清除按钮或状态图标,需要为错误图标预留位置,避免重叠。增加 `IconPadding` 只是调整偏移,不会改变控件布局。
- **提示文本会占用原 ToolTip 文本。** 内部使用 `FluentToolTip.SetToolTip(control, message)` 设置消息,清除错误时再设为 `null`;控件原来的 ToolTip 文本不会被保存和恢复。同一控件不要同时依赖两套 ToolTip 文本。
- **一个错误入口只保留一条消息。** 同一控件再次 `SetError` 会替换旧消息;如果需要展示多条错误,请先在业务层合并成一条字符串。
- **错误显示不等于校验通过。** 点击保存、关闭窗体、切换页面前是否继续,必须由你自己的业务逻辑决定。
- **及时释放组件。** 推荐把它作为窗体字段并在 `Dispose(bool)` 中释放,或放入支持 `IContainer` 的设计器组件生命周期中。
- **不要缓存旧提示结果。** 控件被释放后记录会自动消失,再次查询应使用 `GetError`。
- **组件只处置自己造的图标。** 未设置自定义 `Icon` 时,组件内部生成的默认告警位图会在被替换或组件 `Dispose` 时释放;调用方传入的 `Image` 不会被组件处置,生命周期仍归设置方管理。

## FluentLoadingScreen

Fluent 加载屏:铺满父容器的全屏遮罩,中央显示进度环和加载文字。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| LoadingText | string | "Loading..." | 进度环下方居中显示的提示文字。 |

### 事件/方法

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| Show(静态) | static FluentLoadingScreen Show(Form owner, string text) | 创建加载屏加入窗体并置顶,返回实例。 |
| HideScreen | void HideScreen() | 从父容器移除并 Dispose 自身。 |

### 示例

```csharp
// 弹出一个全窗体加载层,可在按钮点击后手动隐藏
var loading = FluentLoadingScreen.Show(this, "正在加载...");
loading.HideScreen();
```

### 备注

- 加载层会覆盖父容器并拦截交互,加载结束后必须调用 `HideScreen()`。
- 隐藏后实例已被释放,不要再次访问。
- 示例应放在实际加载任务完成或失败的分支中,不要加载后一直保留遮罩。

## FluentTaskbarProgress

非可视化组件(`Component`):把进度画在窗体的**任务栏按钮**上,支持不确定动画、确定进度、暂停(琥珀色)与错误(红色)四种状态,对应 Windows 壳层的 `ITaskbarList3`。把它拖到窗体的组件栏并指定 `Form` 即可,值变化实时生效。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Form | Form | null | 显示进度的窗体。赋值时订阅 `HandleCreated`/`FormClosed`:句柄已存在则立即应用,尚未创建则等创建后自动补画;换绑或置 null 会先清除旧窗体按钮上的进度。 |
| State | TaskbarProgressState | None | 任务栏进度状态,枚举值见下表。 |
| Value | int | 0 | 已完成量,范围 `0 ~ Total`;小于 0 自动收敛为 0,大于 Total 在写壳层时按 Total 截断。 |
| Total | int | 100 | 总量;`<= 0` 归一化为 100。 |
| IsSupported(静态) | bool | — | 只读,当前系统是否提供任务栏进度接口(Windows 7 及以上为 true)。 |

### TaskbarProgressState

数值与壳层 `TBPFLAG` 完全一致,可直接透传:

| 值 | 数值 | 外观 |
| --- | --- | --- |
| None | 0 | 不显示进度。 |
| Indeterminate | 1 | 绿色来回滚动的不确定动画。 |
| Normal | 2 | 系统强调色的确定进度条。 |
| Error | 4 | 红色的确定进度条。 |
| Paused | 8 | 琥珀色的确定进度条。 |

### 事件/方法

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| 构造 | `FluentTaskbarProgress()` | 独立实例,自行设置 `Form`。 |
| 构造 | `FluentTaskbarProgress(IContainer container)` | 加入容器(设计器的组件栏)由其接管释放。 |
| Apply | `void Apply()` | 用当前 `State`/`Value`/`Total` 重画一次,句柄重建后可手动调用。 |
| Reset | `void Reset()` | 清除任务栏按钮上的进度并把 `State` 复位为 `None`。 |
| Dispose | `void Dispose()` | 释放组件前先把所绑窗体任务栏按钮上的进度清成无进度(与 `Form` 置 null/换绑的处理一致),再解除窗体订阅。 |

### 示例

```csharp
// 窗体字段
private FluentTaskbarProgress _taskbar;

private void OnLoad(EventArgs e)
{
    _taskbar = new FluentTaskbarProgress { Form = this };
}

private async Task DownloadAsync()
{
    if (!FluentTaskbarProgress.IsSupported) return;

    _taskbar.Total = 100;
    _taskbar.State = TaskbarProgressState.Normal;
    foreach (int percent in await GetProgressAsync())
    {
        _taskbar.Value = percent;           // 任务栏按钮实时填充
    }

    try
    {
        await CommitAsync();
        _taskbar.Reset();                   // 成功后清除
    }
    catch
    {
        _taskbar.State = TaskbarProgressState.Error;
        _taskbar.Value = _taskbar.Total;    // 红色满条提示失败
    }
}

// 耗时不明的阶段用不确定动画
_taskbar.State = TaskbarProgressState.Indeterminate;
```

### 备注

- `Value` 只在 `Normal`/`Error`/`Paused` 三种确定状态下写回壳层;`Indeterminate` 与 `None` 只设置状态,避免壳层把滚动动画当成数值条。
- 壳层的 `ITaskbarList3` 对象按 UI 线程缓存且不会释放:提前 `Marshal.ReleaseComObject` 会让任务栏按钮丢掉正在显示的进度条,因此组件内部保留单例,`Dispose` 不释放该单例,只把所绑窗体按钮上的进度清成无进度并解除窗体订阅。
- 属性可从任意线程设置:组件会把写壳层的动作 `BeginInvoke` 编组到窗体的 UI 线程,不会在工作线程上另建一个 `ITaskbarList3`。窗体句柄尚未创建时本次更新直接跳过,`HandleCreated` 之后自动补画。
- 系统不支持或组策略禁用时,所有调用静默忽略,进度不显示但不会抛异常;可先用 `IsSupported` 判断。
- 多窗体应用应各自创建一个组件实例并把 `Form` 指向自己的顶层窗体,任务栏按钮彼此独立。
- 窗体关闭时会自动清除该按钮上的进度,无需手动 `Reset()`。
- 向正在关闭的窗体投递进度不再抛异常:句柄检查与跨线程封送之间窗体恰好关掉的那次更新会被静默丢弃,不影响其余进度写入。

## FluentEmptyState

Fluent 空状态占位:用一个大图标(或一张图)加标题、说明和一排操作,替代空列表、空表格、无搜索结果时留下的空白区域。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | "" | 标题行,13.5 磅粗体、主文本色;赋 `null` 等同空串,为空时整行收起。 |
| Description | string | "" | 标题下方的说明行,正文字号、次级文本色,超过 TextMaxWidth 自动折行;为空时整行收起。 |
| Glyph | SymbolRegular | Box24 | 绘制的图标字形,取自内置图标字体;`Image` 挂着位图时不生效。 |
| GlyphSize | int | 48 | 图标/图片方块的边长(DIP),钳制到 [1, MaxGlyphSize=512]。 |
| Image | Image | null | 替代图标显示的位图,按原比例缩放进 GlyphSize 方块居中;置 null 回到字形。 |
| TextMaxWidth | int | 320 | 标题与说明允许的最宽行宽(DIP),钳制到 [1, MaxTextWidth=4096]。 |

### 事件/方法

无自己声明的公开事件。公开方法只有重写的 `GetPreferredSize`,返回当前宽度下整个块需要的高度;另有公开常量 `MaxGlyphSize`(512)与 `MaxTextWidth`(4096)给出两处钳制的上限。类上标注 `[DefaultProperty("Title")]`。

### 示例

```csharp
// 空工单队列:操作按钮直接放进子控件,它们会被整组居中到文字下方
var empty = new FluentEmptyState
{
    Size = new Size(320, 200),
    Title = "暂无工单",
    Description = "当前筛选条件下没有任何工单。可以放宽日期范围,或者为这个队列创建第一条工单。"
};
var create = new FluentButton { Text = "创建工单", AutoSize = true, Appearance = ControlAppearance.Primary };
var reset = new FluentButton { Text = "清除筛选", AutoSize = true };
create.Click += (s, e) => { /* TODO: 创建工单 */ };
reset.Click += (s, e) => { /* TODO: 清除筛选条件 */ };
empty.Controls.Add(create);
empty.Controls.Add(reset);
Controls.Add(empty);

// 只要图标 + 标题的轻量提示:Controls 留空,操作行整行收起
var hint = new FluentEmptyState
{
    Size = new Size(200, 150),
    Glyph = SymbolRegular.Search24,
    GlyphSize = 40,
    Title = "没有找到结果"
};
```

### 备注

- 控件继承 `Panel`:子控件就是操作行。把按钮直接 `Controls.Add` 进来即可,它们会被整组水平居中排在文字下方、相间 8 DIP(随 DPI 缩放),不需要再套一层 `FlowLayoutPanel` 自己排。
- 不可见的子控件不占位:按钮 `Visible = false` 后操作行不会给它留下空槽,其余按钮按剩余宽度重新成组居中。
- 任何一段留空都会收起整行:标题、说明赋空串或 `null` 归一为空,不占高度,只有图标加标题、甚至只有图标都是完整形态;没有可见子控件时操作行同样不占高度。
- `Image` 与 `Glyph` 互斥:位图在场时字形完全不画,两者永不叠放;位图按自身比例缩放进 `GlyphSize` 的方块并居中,比例不合时上下或左右留白。
- `GetPreferredSize` 返回当前宽度下整个块(图标、两行文字、操作行)实际需要的高度,配合 Dock 或 AutoSize 容器时让控件自己定高即可。
- 整块内容像图标一样在控件内垂直居中:给占位框的空间比内容需要的大时,它不会贴着顶边;内容比 `Height` 高时,布局会把 `Height` 自动长到需要的值。
- 操作行居中按子控件**实际占据**的盒子量宽,而不是 `GetPreferredSize`:WinForms 的 `AutoSize` 是 GrowOnly,设计器里按默认 75px 建好的按钮即使文字 64px 就装得下也仍占 75px——按首选宽度居中会看着偏。
- 摆放过程中 `AutoSize` 子控件若在被定位时又自改尺寸,请求会被记下来并补一轮二次定位,不会因重入而丢位。
- 禁用态下文字与图标按 alpha 115 淡出并与背景合成;位图走 alpha 颜色矩阵,所以图片也会跟着变暗,不是只有文字变灰。
- 图标绘制用的是库内嵌的 Fluent System Icons 字体,任何机器上都无需安装系统字体;构造函数默认尺寸 320×180,`TabStop = false`,占位块本身不接收焦点。

## FluentSkeleton

Fluent 骨架占位:画出内容到达前那块区域将占据的灰色轮廓,并让一道高光缓缓扫过,让界面读作"内容有料要来了"而不是干转一个加载圈。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Shape | FluentSkeletonShape | Lines | 绘制的轮廓形状,三个取值见下文 FluentSkeletonShape 一节。 |
| Lines | int | 3 | Lines 轮廓画几行文字条,钳制到 [1, MaxLines=64];对 Block、Circle 无效。 |
| RowHeight | double | 14 | 单行文字条的厚度(DIP),钳制到 [4, MaxLength=512]。 |
| RowGap | double | 10 | 行间距(DIP),钳制到 [0, MaxLength=512];同时充当头像与文字条之间的槽宽。 |
| CornerRadius | double | 4 | 文字条与块状的圆角(DIP),钳制到 [0, MaxLength=512]。 |
| ShowAvatar | bool | true | Lines 轮廓是否在左侧画头像圆盘。 |
| AvatarSize | double | 40 | 头像圆盘直径(DIP),钳制到 [8, MaxLength=512]。 |
| Animate | bool | true | 高光是否扫动;置 false 留下静态轮廓。 |
| ShimmerPhase | double | — | 只读,高光当前位置(0 刚出错位左侧,1 刚扫出右侧),由内部定时器驱动;定时器停摆时恒为 0。 |

### 事件/方法

无自己声明的公开事件或方法。公开成员为重写的 `GetPreferredSize`、只读属性 `ShimmerPhase`,以及公开常量 `ShimmerSeconds`(1.6,一次扫描的秒数)、`MaxLines`(64)、`MaxLength`(512)。类上标注 `[DefaultProperty("Shape")]`。

### 示例

```csharp
// 一排三种轮廓:行骨架、图片块、头像圆
var rowSkeleton = new FluentSkeleton { Size = new Size(240, 64) };
var blockSkeleton = new FluentSkeleton
{
    Shape = FluentSkeletonShape.Block,
    CornerRadius = 10,
    Size = new Size(120, 84)
};
var avatarSkeleton = new FluentSkeleton
{
    Shape = FluentSkeletonShape.Circle,
    Size = new Size(64, 64)
};

// 没有头像、只要两行文字的列表行
var textSkeleton = new FluentSkeleton
{
    Lines = 2,
    ShowAvatar = false,
    Size = new Size(200, 44)
};

// 加载完成时把占位换成真内容:隐藏的那一刻定时器就停,不再产生重绘
var loadButton = new FluentButton { Text = "加载完成", AutoSize = true };
loadButton.Click += (s, e) =>
{
    rowSkeleton.Visible = false;
    loadedCard.Visible = true;
};
```

### 备注

- 轮廓色取 `ControlAltFillQuarternary` 再与父表面混合后画出:浅色卡片上仍留约 9% 黑度的可辨轮廓——撑起“正在加载”语义的是那道扫过的高光,但灰块本身得先看得见,否则骨架在白底上等于没画。
- 扫描是定时器对 `ShimmerPhase` 的推进,周期 `ShimmerSeconds` = 1.6 秒,按 UTC 时刻算相位,所以同一窗体里的多个骨架天然同步。
- 定时器只在四个条件同时成立时才跑:控件可见、句柄已创建、`Animate` 为 true、系统的"客户端区动画"开关(SPI_GETCLIENTAREAANIMATION)开着。隐藏或已换真内容的骨架不花一次重绘;关了动画偏好的用户看到静态轮廓。
- 高光亮带映射到**整个控件盒子**而不是每块轮廓各自铺一条:并排放几个骨架时看到的是同一道波横扫过去,而不是各闪各的;亮带峰值 alpha 封顶 90,任何主题都不会晃眼。
- Lines 轮廓的最后一行故意只画其余行 2/3 的宽度,让块读起来像一段还没写完的段落;只有一行时不会缩短,占满整行。
- `RowGap` 一词两用:既是行间距,也是头像圆盘到文字条的横向槽宽;设成 0 也不会让两者贴死,仍留 4 DIP(随 DPI 缩放)的最小间隔。
- 文字条的圆角被行高的一半封顶,`CornerRadius` 给再大也只会画成胶囊,不会鼓出行外;块状(Block)的圆角不受此限制。
- 尺寸钳制各有下限:`Lines` 到 [1, 64],`RowHeight` 到 [4, 512],`RowGap`、`CornerRadius` 到 [0, 512],`AvatarSize` 到 [8, 512];喂 NaN 回落到该属性的默认值,正负无穷钳到边界。
- `GetPreferredSize`:Lines 给 240 DIP 宽、行栈实际需要的高(不低于头像圆盘)的高度;Block 与 Circle 一律给 120×120;构造函数默认 240×64。
- 禁用态把填充令牌降到 `ControlAltFillTertiary`,比启用态浅一档但同样与父表面可辨;行栈在控件高度内垂直居中,头像圆盘同样居中,给再多空间也不会缩在顶部。

## FluentSkeletonShape

`FluentSkeleton.Shape` 使用的枚举(定义于 `WinformUi.Controls`),决定占位画出哪种轮廓:

| 值 | 说明 |
| --- | --- |
| Lines | 左侧一个头像圆盘加右侧几条文字横条,适合列表行与段落。 |
| Block | 一个圆角矩形,适合卡片、图片或整块内容。 |
| Circle | 一个圆盘,适合头像或图标位。 |

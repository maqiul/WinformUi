# 输入类控件参考

本文档覆盖 WinformUi 中文本输入、数值输入与选择类控件的属性、事件和用法,所有 API 均与 `WinformUi.Controls` 命名空间下的源码一致。示例代码假定已引入 `WinformUi.Controls` 等命名空间。

说明:`FluentTextBox`、`FluentPasswordBox`、`FluentNumberBox`、`FluentAutoSuggestBox`、`FluentSearchBar`、`FluentPinBox` 都派生自库内的 `FluentTextInputBase`(圆角外壳 + 内嵌原生 TextBox 的组合控件)。它们共享的输入属性统一列在 FluentTextBox 一节,其余控件只列各自新增的成员。`FluentMaskedTextBox` 同样采用 Fluent 圆角外壳,但内嵌原生 `MaskedTextBox` 以保留完整的输入掩码、校验和编辑行为。

## FluentTextBox

Fluent 单行/多行文本框:圆角外壳带悬停/焦点视觉,聚焦时底部显示 2px 强调色下划线,支持占位文本与左侧图标。

### 属性

以下属性声明于公共基类 FluentTextInputBase,六个输入控件均可用:

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| PlaceholderText | string | "" | 占位提示文本,仅在内容为空时显示 |
| Icon | SymbolRegular | SymbolRegular.Empty | 左侧图标;设置后自动为图标预留 32px 左边距 |
| Multiline | bool | false | 是否多行模式 |
| ReadOnly | bool | false | 是否只读 |
| MaxLength | int | 32767 | 最大可输入字符数 |
| TextAlign | HorizontalAlignment | HorizontalAlignment.Left | 文本水平对齐方式 |
| ScrollBars | ScrollBars | ScrollBars.None | 滚动条,需配合 Multiline = true 使用 |
| InnerTextBox | TextBox | (内部实例,只读) | 承载输入的原生 TextBox,供高级场景直接操作 |
| SelectedText | string | "" | 当前选中的文本(读写) |
| SelectionStart | int | 0 | 选区起始位置 |
| SelectionLength | int | 0 | 选区长度 |

另提供 `SelectAll()`、`Clear()`、`Focus()` 方法(Focus 会把焦点转给内部文本框)。

### 事件

无额外事件,继承标准 WinForms 事件。`TextChanged`、`KeyDown`、`KeyPress`、`KeyUp` 由内部文本框转发到外壳控件,可直接订阅。

### 示例

```csharp
var search = new FluentTextBox
{
    PlaceholderText = "搜索...",
    Icon = SymbolRegular.Search24,
    Width = 240
};
search.TextChanged += (s, e) => DoSearch(search.Text);
Controls.Add(search);

var notes = new FluentTextBox
{
    Multiline = true,
    ScrollBars = ScrollBars.Vertical,
    PlaceholderText = "输入备注(可多行)",
    Size = new Size(320, 120)
};
Controls.Add(notes);
```

### 备注

- `ScrollBars` 只有在 `Multiline = true` 时才有意义,这是原生 TextBox 的约定;多行模式下内部编辑区上下各留 8px 边距。
- `ReadOnly = true` 时仍可选中、复制文本,只是不能编辑;禁用请用 `Enabled = false`(外壳与文字都会变为禁用配色)。
- 占位文本颜色、选区颜色均取自主题;需要更底层控制(如输入掩码)时可通过 `InnerTextBox` 访问原生 TextBox。

## FluentMaskedTextBox

带 Fluent 圆角外壳的掩码输入框。内部使用原生 `MaskedTextBox`,因此保留原生掩码校验、插入/覆盖模式、剪贴板格式、输入法、光标和选区行为;外层负责主题、图标、占位提示和焦点视觉。

适合电话、日期、身份证号、邮编等“字符位置和格式固定”的输入。如果只是限制普通文本长度,使用 `FluentTextBox.MaxLength` 更简单;如果需要“输入文本 + 候选列表”,使用 `FluentAutoSuggestBox`。

### 快速开始

下面示例可直接放入普通 `Form`。它演示了掩码输入、拒绝输入提示、类型转换和错误显示:

```csharp
using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using WinformUi.Controls;

public sealed class MaskedDemoForm : Form
{
    private readonly FluentErrorProvider _errors = new FluentErrorProvider();
    private readonly FluentMaskedTextBox _date = new FluentMaskedTextBox
    {
        Location = new Point(20, 20),
        Size = new Size(260, 32),
        Mask = "00/00/0000",
        PlaceholderText = "MM/DD/YYYY",
        Icon = SymbolRegular.CalendarDay16,
        ValidatingType = typeof(DateTime),
        Culture = CultureInfo.GetCultureInfo("en-US")
    };

    public MaskedDemoForm()
    {
        Text = "MaskedTextBox demo";
        ClientSize = new Size(360, 150);

        _date.MaskInputRejected += (s, e) =>
            _errors.SetError(_date, "此处只能输入数字,位置:" + e.Position);

        _date.TypeValidationCompleted += (s, e) =>
        {
            if (e.IsValidInput)
                _errors.ClearError(_date);
            else
                _errors.SetError(_date, e.Message ?? "日期无效");
        };

        var validate = new FluentButton
        {
            Text = "校验",
            Location = new Point(20, 70),
            AutoSize = true,
            Appearance = ControlAppearance.Primary
        };
        validate.Click += (s, e) =>
        {
            object value = _date.ValidateText();
            if (value is DateTime date)
                Text = date.ToString("D", _date.Culture);
            else if (_date.ValidatingType == null)
                _errors.SetError(_date, "尚未设置 ValidatingType");
            else if (!_date.MaskCompleted)
                _errors.SetError(_date, "请完整填写日期");
            else
                _errors.SetError(_date, "日期格式无效");
        };

        Controls.AddRange(new Control[] { _date, validate });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _errors.Dispose();
        base.Dispose(disposing);
    }
}
```

`TypeValidationCompleted` 的参数使用 **`e.IsValidInput`**,不是 `e.IsValid`。转换成功时 `e.ReturnValue` 是已转换对象;失败时通常为 null,并可通过 `e.Message` 取得原生提示。

### 掩码字符速查

| 掩码字符 | 含义 | 示例 |
| --- | --- | --- |
| `9` | 可选数字 0–9 | `99999` 五位邮编,允许少填 |
| `0` | 必须输入的数字 0–9 | `000-0000` 区号与号码都必须填满 |
| `L` | 必须输入的字母 | `LLLLLLLLLL` 固定长度字母串 |
| `?` | 可选字母 | 允许字母序列提前结束 |
| `A` | 必须输入的字母或数字 | 产品编号 |
| `a` | 可选的字母或数字 | 可选字母数字位 |
| `&` | 必须输入的任意字符 | 固定长度验证码 |
| `C` | 可选的任意字符 | 可选任意字符位 |
| `<` / `>` | 后续字符转为小写 / 大写 | `<LLL 转换为小写 |
| `\` | 转义下一个掩码字符,使其成为字面量 | `\9` 显示普通字符 9 |

日期分隔符 `/` 会按 `Culture` 使用对应地区的日期分隔符。电话号码可直接写成 `"(000) 000-0000"`;掩码中的空格、括号、短横线都是自动显示的字面量,用户无需输入。

### 属性

#### Fluent 外观

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| PlaceholderText | string | `""` | 内容为空时显示的 cue banner 提示,支持中文;与 `PromptChar` 是两套不同提示 |
| Icon | SymbolRegular | `SymbolRegular.Empty` | 左侧图标;非 Empty 时预留 32px 图标区 |
| Font / Enabled / RightToLeft / ImeMode | 继承属性 | — | 会同步到内部原生编辑器;RTL 切换时重新布局 |

#### 掩码与输入行为

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Mask | string | `""` | 输入掩码;null 会被规范化为空字符串 |
| PromptChar | char | `'_'` | 未填写位置的提示字符,不是光标提示文本 |
| BeepOnError | bool | `true` | 拒绝非法输入时是否响铃 |
| TextMaskFormat | MaskFormat | `IncludePromptAndLiterals` | 决定 `Text` 是否包含提示字符和掩码字面量 |
| CutCopyMaskFormat | MaskFormat | `IncludeLiterals` | 决定剪切/复制文本的格式 |
| InsertKeyMode | InsertKeyMode | `Default` | 原生插入/覆盖模式策略 |
| SkipLiterals | bool | `true` | 输入时是否自动跳过掩码字面量 |
| ResetOnPrompt | bool | `true` | 输入提示字符时是否重置后续输入 |
| ResetOnSpace | bool | `true` | 输入空格时是否重置后续输入 |
| RejectInputOnFirstFailure | bool | `false` | 第一次失败后是否拒绝本次输入 |
| AllowPromptAsInput | bool | `false` | 是否允许把提示字符当作有效输入 |
| AsciiOnly | bool | `false` | 是否把输入限制为 ASCII 字符 |
| ReadOnly | bool | `false` | 只读;仍可选择、复制,禁止编辑请用 Enabled = false |
| MaxLength | int | `32767` | 最大长度;实际输入还受 Mask 约束 |
| TextAlign | HorizontalAlignment | `Left` | 文本水平对齐 |

#### 类型校验与密码显示

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| ValidatingType | Type | `null` | 类型校验目标,例如 `typeof(DateTime)`、`typeof(int)`、`typeof(decimal)` |
| Culture | CultureInfo | 构造时继承当前区域文化 | 数字/日期解析文化;赋值为 null 会抛出 `ArgumentNullException` |
| UseSystemPasswordChar | bool | `false` | 使用系统密码字符;优先级高于 PasswordChar |
| PasswordChar | char | `'\0'` | 自定义密码字符,仅在 UseSystemPasswordChar = false 时生效 |
| MaskCompleted | bool | 取决于 Mask 与 Text,只读 | 所有**必需**位置是否填写完成 |
| MaskFull | bool | 取决于 Mask 与 Text,只读 | 必需位置和可选位置是否全部填写 |

`MaskCompleted` 与 `MaskFull` 不要求同时为 true。例如掩码包含可选数字位时,必需位填完即可通过 `MaskCompleted`,类型校验也可能成功,但 `MaskFull` 仍为 false。

#### 文本、选区与内部编辑器

| 成员 | 类型 | 说明 |
| --- | --- | --- |
| Text | string | 转发内部 Text;null 赋值会变为空字符串;具体格式由 TextMaskFormat 决定 |
| SelectedText | string | 当前选区文本,可读写 |
| SelectionStart | int | 选区起点,可读写 |
| SelectionLength | int | 选区长度,可读写 |
| InnerMaskedTextBox | MaskedTextBox | 内部原生编辑器,只读引用;高级场景可访问未在外层暴露的原生成员 |

`InnerMaskedTextBox`、`MaskCompleted`、`MaskFull` 和选区属性不会出现在设计器属性网格中。

### 方法

| 方法 | 说明 |
| --- | --- |
| `void SelectAll()` | 全选内部编辑器内容 |
| `void Clear()` | 清空输入,保留 Mask 等配置 |
| `new bool Focus()` | 把焦点交给内部 MaskedTextBox,返回是否成功 |
| `object ValidateText()` | 按 ValidatingType 转换当前文本,返回装箱后的值;失败返回 null |

`ValidateText()` 的详细行为:

1. `ValidatingType == null` 时返回 null,不触发类型校验事件。
2. 必需掩码位未填完时,`ValidateText()` 返回 `null`;原生编辑器在部分失焦校验路径中会触发 `TypeValidationCompleted`。
3. 转换成功时返回 `DateTime`、`int` 等装箱对象,事件参数 `e.IsValidInput == true`。
4. 事件处理器中抛出的异常会按 .NET 事件调用链继续传播;需要健壮校验时应按业务代码捕获。

显式调用 `ValidateText()` 时,返回 `null` 可能是“没有 ValidatingType”“掩码未完成”或“转换失败”三种情况。需要区分时,先检查 `ValidatingType` 和 `MaskCompleted`,再结合事件参数或业务解析判断。

### 事件

| 事件 | 触发时机 / 用法 |
| --- | --- |
| MaskChanged | Mask 实际变化后触发 |
| MaskInputRejected | 用户输入被掩码拒绝;可读取 Position、RejectionHint |
| TypeValidationCompleted | 原生类型校验完成时触发,包括显式 ValidateText() 和失焦校验;读取 IsValidInput、ReturnValue、Message、ValidatingType |
| TextChanged | 内部文本变化后触发 |
| GotFocus / LostFocus | 内部编辑器获得/失去焦点;外层同步焦点下划线 |
| KeyDown / KeyPress / KeyUp / Validating | 从内部编辑器转发,可直接在外层订阅 |

`Validated` 没有单独转发。需要该事件或 MaskedTextBox 的其他冷门成员时,可访问 `InnerMaskedTextBox`。外层 `TabStop = false`,键盘 Tab 导航最终聚焦到内部编辑器。

### 常用示例

#### 只取得用户输入的数字

```csharp
var phone = new FluentMaskedTextBox
{
    Mask = "(000) 000-0000",
    PlaceholderText = "电话号码",
    Icon = SymbolRegular.Call24,
    TextMaskFormat = MaskFormat.ExcludePromptAndLiterals,
    Width = 260
};

string digits = phone.Text; // 例如 13800138000,不含括号、空格和短横线
if (digits.Length == 11) SavePhone(digits);
```

`TextMaskFormat` 的四个选项:

| 值 | Text 中包含的内容 |
| --- | --- |
| IncludePromptAndLiterals | 提示字符 + 掩码字面量 |
| IncludeLiterals | 只包含掩码字面量,不包含未填位置的提示字符 |
| ExcludePromptAndLiterals | 两者都不包含 |
| IncludePrompt | 提示字符,但不包含掩码字面量 |

#### 校验失败时取消失焦

```csharp
_date.Validating += (s, e) =>
{
    if (!_date.MaskCompleted)
    {
        _errors.SetError(_date, "请完整填写日期");
        e.Cancel = true;
    }
};
```

`TypeValidationCompleted.Cancel` 也可在原生失焦校验过程中取消焦点转移;但它不会改变已经显式调用的 `ValidateText()` 返回值。

#### 掩码显示的密码

```csharp
var pin = new FluentMaskedTextBox
{
    Mask = "000000",
    PromptChar = '*',
    PasswordChar = '●',
    UseSystemPasswordChar = false,
    PlaceholderText = "六位验证码",
    Width = 220
};
```

使用系统密码字符时,不要把 `PromptChar` 设置得与 `PasswordChar` 相同,否则原生 MaskedTextBox 可能抛出 `InvalidOperationException`。

### 设计器使用

- 工具箱拖入后,在属性窗口的 Behavior 分类设置 `Mask`、`PromptChar`、`ValidatingType`、`Culture` 等;Fluent 分类设置 `PlaceholderText`、`Icon`。
- `Mask`、`Text`、字体、大小、位置等可随窗体设计器序列化;运行时的勾选/输入结果仍需业务代码处理。
- 默认事件为 `MaskInputRejected`,双击控件通常会进入该事件处理器。
- 默认尺寸 200×32;有图标时编辑区左侧会额外让出 32px,建议宽度不少于 180px。

### 常见坑

- `PlaceholderText` 是空内容时的整体提示,`PromptChar` 是每个未填掩码位置的占位符,不要混用。
- `MaskCompleted` 是属性,没有 `MaskCompleted` 事件。
- 类型校验不是提交按钮保护;是否允许保存由业务代码决定。
- `Culture = null` 不被允许。需要跟随系统文化时不要赋值,需要固定格式时指定明确文化。
- `UseSystemPasswordChar = true` 会忽略自定义 `PasswordChar`。
- 需要完全原生的 MaskedTextBox API 时再使用 `InnerMaskedTextBox`;直接改其尺寸可能被外层下一次 Resize/FontChanged 覆盖。

## FluentPasswordBox

Fluent 密码框(继承 FluentTextInputBase):默认以系统密码字符掩码显示输入内容。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| PasswordChar | char | '\0' | 自定义掩码字符;默认 '\0' 且构造函数已开启 InnerTextBox.UseSystemPasswordChar,显示为 ● |

共享的 PlaceholderText、Icon、MaxLength 等见 FluentTextBox 一节。

### 事件

无额外事件,继承标准 WinForms 事件。

### 示例

```csharp
var password = new FluentPasswordBox
{
    PlaceholderText = "请输入密码",
    Icon = SymbolRegular.LockClosed24,
    Width = 240
};
password.KeyDown += (s, e) =>
{
    if (e.KeyCode == Keys.Enter) Login(password.Text);
};
Controls.Add(password);
```

### 备注

- `Text` 属性返回的始终是真实明文,掩码只影响显示;自定义掩码字符时设置 `PasswordChar`,若想让自定义字符生效需同时把 `InnerTextBox.UseSystemPasswordChar` 设为 false。
- 默认单行;密码框一般不需要 Multiline。

## FluentPinBox

Fluent PIN/口令输入框(继承 FluentTextInputBase):默认掩码显示,获得焦点时自动明文,右侧另有"眼睛"按钮可把内容钉住常显。相比 FluentPasswordBox 的固定掩码,它更适合"输入后需要回头核对"的 PIN、验证码场景。

构造函数默认设置 `Icon = SymbolRegular.LockClosed24`、`PlaceholderText = "PIN"`。共享的 PlaceholderText、MaxLength、ReadOnly 等属性见 FluentTextBox 一节。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Password | string | "" | 明文内容的读写入口,与 Text 完全等价(别名属性) |
| IsPassword | bool | true | 是否启用掩码;false 时任何时候都明文显示 |
| RevealOnFocus | bool | true | 光标在框内时是否自动显示明文 |
| ShowRevealButton | bool | true | 是否显示右侧眼睛按钮;显示时固定预留 30px |
| IsPinned | bool | false(只读) | 眼睛按钮当前是否已把内容钉住常显 |

### 事件

无额外事件,继承标准 WinForms 事件;`TextChanged`、`KeyDown` 等由内部文本框转发到外壳。

### 示例

```csharp
var pin = new FluentPinBox
{
    PlaceholderText = "输入六位 PIN",
    MaxLength = 6,
    Width = 240
};
pin.KeyDown += (s, e) =>
{
    if (e.KeyCode == Keys.Enter) Verify(pin.Password);
};
Controls.Add(pin);
```

### 备注

- 掩码条件是 `IsPassword && !(IsPinned || (RevealOnFocus && 已聚焦))`:失焦且未钉住时回到 ● 显示,钉住后无论是否聚焦都保持明文。
- 单击眼睛按钮切换钉住状态;钉住期间按钮显示 EyeOff 图形并以强调色标识。
- 控件会随掩码状态自动把左侧 Icon 在 LockClosed24/LockOpen24 之间切换,手动赋值 `Icon` 会被下一次掩码变化覆盖,不要用它做自定义图标。
- 切换掩码需要重建内部编辑框句柄,控件把这一步延迟到消息队列空闲时执行(防止焦点事件互相触发),因此掩码切换比焦点变化慢一拍,属预期行为。
- `Password` 与 `Text` 是同一份数据,取明文用哪个都行;默认占位文本是英文 "PIN",中文界面请自行覆盖。
- 控件的默认属性为 `Password`,设计器属性网格中位于 Data 分类,可随窗体序列化(不建议把真实口令写进设计器)。

## FluentNumberBox

Fluent 数值输入框(继承 FluentTextInputBase):右侧内嵌加/减步进按钮,支持键盘步进、滚轮调节与上下限钳制。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Value | double | 0d | 当前数值,自动钳制到 Minimum~Maximum |
| Minimum | double | double.MinValue | 允许的最小值;修改后会立即重新钳制当前值 |
| Maximum | double | double.MaxValue | 允许的最大值;修改后会立即重新钳制当前值 |
| SmallChange | double | 1d | 小步进:点击步进按钮、↑/↓ 键、滚轮一格的增量 |
| LargeChange | double | 10d | 大步进:PageUp/PageDown 键的增量 |

### 事件

- `ValueChanged`(EventHandler):`Value` 变化时触发(键盘、按钮、滚轮、代码赋值均会触发)。

### 示例

```csharp
var count = new FluentNumberBox
{
    Value = 42,
    Minimum = 0,
    Maximum = 1000,
    SmallChange = 1,
    LargeChange = 10,
    Width = 180
};
count.ValueChanged += (s, e) => UpdateQuantity(count.Value);
Controls.Add(count);
```

### 备注

- 手动键入的文本在按 Enter 或失去焦点时提交:按当前区域文化(CurrentCulture)解析,解析失败则回退为原值;超出上下限的输入会被钳制。
- 控件右侧固定预留 56px 给两个步进按钮,设置宽度时需留出这部分空间。
- `Value` 与显示文本同步,显示格式同样使用 CurrentCulture;读写数值请优先用 `Value` 而不是 `Text`。
- 滚轮在文本区上也会步进(每格 `SmallChange`),不必把指针移到右侧步进按钮;`Value` 赋值即使数值没变也会把文本框刷成规范文本;`Minimum` 与 `Maximum` 不再允许倒挂:抬高下界会带动上界,压低上界也会带动下界;在框内按 Enter 仍抑制提示音与字符,但按键不标记为已处理,宿主(如属性网格的内联编辑器)仍能收到 Enter。
- 步进(方向键、滚轮、两侧步进按钮)先从输入框取数:已经敲进去但还没提交的文本就是屏幕上的数字,步进会在它基础上加减小步长,不会把这段编辑悄悄丢掉。`Value`、`Minimum`、`Maximum` 都拒绝 NaN——NaN 比不过任何比较,一旦收下就卡在边界外,界面显示 "NaN" 且再也调不回来。按住步进按钮期间控件持有鼠标捕获,指针滑出按钮甚至滑出控件,抬起照样收尾,按下的那颗按钮不会停在按下态。

## FluentAutoSuggestBox

Fluent 自动建议框(继承 FluentTextInputBase):输入时在下方弹出候选列表,选中候选项后回填文本。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | IList&lt;string&gt; | 空的 List&lt;string&gt; | 候选项全集;控件按输入内容实时过滤 |

### 事件

- `SuggestionChosen`(EventHandler):用户通过点击或 Enter 选中某个候选项、文本已回填后触发。

### 示例

```csharp
var suggest = new FluentAutoSuggestBox
{
    PlaceholderText = "输入水果名称...",
    Width = 240
};
suggest.Items = new List<string>
{
    "Apple", "Apricot", "Banana", "Blueberry",
    "Cherry", "Grape", "Mango", "Orange"
};
suggest.SuggestionChosen += (s, e) =>
{
    Console.WriteLine("已选择:" + suggest.Text);
};
Controls.Add(suggest);
```

### 备注

- 过滤规则为"包含匹配"(不区分大小写、按当前文化比较),不是前缀匹配;输入为空、无匹配项或失去焦点时列表自动关闭。
- 弹出列表不抢焦点(NoActivate 弹出窗),可边打字边用 ↑/↓ 移动高亮、Enter 确认、Esc 关闭;列表高度上限 280px。
- 控件右侧固定绘制搜索图标并预留 32px;`SuggestionChosen` 只在"选中候选项"时触发,手动输入不触发。

## FluentSearchBar

Fluent 搜索框(继承 FluentTextInputBase):左侧放大镜图标、右侧清除按钮,以"回车触发"或"停止输入后防抖触发"两种模式把关键词通过同一个 SearchInvoked 事件交给业务层。与 FluentAutoSuggestBox 的区别是它不弹候选列表,只负责发起搜索。

构造函数默认设置 `Icon = SymbolRegular.Search24`、`PlaceholderText = "Search"`。共享的 PlaceholderText、MaxLength、ReadOnly 等属性见 FluentTextBox 一节。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SearchMode | FluentSearchMode | FluentSearchMode.EnterKey | 搜索触发模式 |
| SuggestDelay | int | 300 | Suggest 模式下停止输入多少毫秒后触发搜索;赋值小于 50 时被钳制为 50 |
| ShowClearButton | bool | true | 是否显示右侧清除按钮;开启时固定预留 28px(与按钮是否可见无关),切换会连带重排内置编辑框 |

`FluentSearchMode` 枚举成员:

| 成员 | 含义 |
| --- | --- |
| EnterKey | 仅在按 Enter 时触发 `SearchInvoked` |
| Suggest | 每次输入停歇 `SuggestDelay` 毫秒后触发一次 `SearchInvoked` |

### 事件

| 事件 | 说明 |
| --- | --- |
| SearchInvoked(`EventHandler<FluentSearchEventArgs>`) | 搜索触发;事件参数的 `Keyword` 为当前文本(null 会被规范化为空字符串) |
| SearchCleared(`EventHandler`) | 调用 `ClearText()` 清空文本后触发 |

### 方法

| 方法 | 说明 |
| --- | --- |
| `void ClearText()` | 停止防抖定时器、清空文本并触发 `SearchCleared` |

### 示例

```csharp
var search = new FluentSearchBar
{
    PlaceholderText = "搜索商品",
    SearchMode = FluentSearchMode.Suggest,
    SuggestDelay = 250,
    Width = 280
};
search.SearchInvoked += (s, e) =>
{
    if (e.Keyword.Length > 0) Query(e.Keyword);
};
Controls.Add(search);
```

### 备注

- Suggest 模式的防抖是一次性的:定时器触发后立即停止,每输入一个字符重新计时;文本被删空时不启动定时器也不触发事件,清空后的界面处理需要业务自己在 `TextChanged` 里做。
- EnterKey 模式下按 Enter 必触发 `SearchInvoked`,即使文本为空;Suggest 模式下 Enter 不被拦截,可照常作为窗体 AcceptButton 提交。
- 清除按钮仅在 `ShowClearButton = true`、非 ReadOnly 且文本非空时出现;单击它调用 `ClearText()` 并把焦点还给输入区。
- 切换 `ShowClearButton` 会重排内置编辑框的宽度:置为 `false` 后文本立刻占满腾出的 28px,置为 `true` 后编辑区让出这 28px,文字不会压在清除按钮之下;`FluentPinBox.ShowRevealButton` 同理。
- 有文本且开启清除按钮时,按 Esc 等效于点击清除;注意该键盘路径不检查 ReadOnly,只读状态下 Esc 仍会清空文本。
- 默认事件为 `SearchInvoked`,设计器中双击控件即进入该处理器;左侧图标区 32px、右侧清除按钮区 28px,窄宽度布局时注意给编辑区留够空间。

## FluentCheckBox

Fluent 复选框:20px 圆角方框,选中时强调色填充 + 对勾,支持三态(不确定态显示横杠)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Checked | bool | false | 是否选中;读写会映射到 CheckState(Checked/Unchecked) |
| ThreeState | bool | false | 是否启用三态循环 |
| CheckState | CheckState | CheckState.Unchecked | 勾选状态:Unchecked / Checked / Indeterminate |
| AutoSize | bool | true | 按文本自动调整尺寸(方框 20px + 间距 8px + 文本宽度) |

### 事件

- `CheckedChanged`(EventHandler):`Checked` 布尔值变化时触发。
- `CheckStateChanged`(EventHandler):`CheckState` 变化时触发(三态场景下更精确)。

### 示例

```csharp
var agree = new FluentCheckBox { Text = "我已阅读并同意条款" };
agree.CheckedChanged += (s, e) => submitButton.Enabled = agree.Checked;
Controls.Add(agree);

var partial = new FluentCheckBox
{
    Text = "全选(三态)",
    ThreeState = true,
    CheckState = CheckState.Indeterminate
};
Controls.Add(partial);
```

### 备注

- `ThreeState = true` 时点击循环顺序为:未选 → 选中 → 不确定 → 未选;`Checked` 在 Indeterminate 下也为 true(即"非 Unchecked")。
- 支持键盘:获得焦点后按空格切换状态;`CheckState` 变化会同时触发 CheckedChanged 与 CheckStateChanged(只要状态确实改变)。
- 默认尺寸 120x24,但 `AutoSize = true` 会在设置 Text/Font 后自动收缩到合适大小。
- 一次点击要求按下与抬起都在框内:在框外按下、拖进框里抬起不会勾上,反之在框内按下、拖出去抬起也不会取消——与原生 CheckBox 一致,也避免了顺手划过控件就改动状态。

## FluentRadioButton

Fluent 单选按钮:20px 圆形,选中时强调色填充 + 白色圆点;同一父容器内自动互斥。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Checked | bool | false | 是否选中;设为 true 时自动取消同父容器内其他 FluentRadioButton 的选中 |
| AutoSize | bool | true | 按文本自动调整尺寸(圆形 20px + 间距 8px + 文本宽度) |

### 事件

- `CheckedChanged`(EventHandler):`Checked` 变化时触发(包括被同组其他按钮挤掉时)。

### 示例

```csharp
var group = new Panel { AutoSize = true };

var light = new FluentRadioButton { Text = "浅色", Checked = true, Location = new Point(0, 0) };
var dark = new FluentRadioButton { Text = "深色", Location = new Point(0, 28) };
var system = new FluentRadioButton { Text = "跟随系统", Location = new Point(0, 56) };

light.CheckedChanged += (s, e) => { if (light.Checked) SetTheme("light"); };
dark.CheckedChanged += (s, e) => { if (dark.Checked) SetTheme("dark"); };
system.CheckedChanged += (s, e) => { if (system.Checked) SetTheme("system"); };

group.Controls.AddRange(new Control[] { light, dark, system });
Controls.Add(group);
```

### 备注

- 互斥范围是"同一个 Parent 容器",没有 GroupName 概念;需要多组单选时,把每组放进各自的 Panel。
- 与标准 RadioButton 一致:点击已选中的按钮不会取消选中,只能通过选中同组其他项或代码赋值改变。
- 支持空格键选中;按下状态中央圆点会缩小,呈现 Fluent 按压反馈。

## FluentToggleSwitch

Fluent 开关:40x20 胶囊轨道 + 滑动旋钮,切换时带约 150ms 的滑动动画,右侧可显示开/关文案。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Checked | bool | false | 开关状态;变化时启动旋钮滑动动画 |
| OnContent | string | "On" | 打开状态时右侧显示的文案,空字符串则不显示 |
| OffContent | string | "Off" | 关闭状态时右侧显示的文案,空字符串则不显示 |

### 事件

- `CheckedChanged`(EventHandler):`Checked` 变化时触发。

### 示例

```csharp
var wifi = new FluentToggleSwitch
{
    OnContent = "已开启",
    OffContent = "已关闭",
    Checked = true,
    Width = 140
};
wifi.CheckedChanged += (s, e) => SetWifiEnabled(wifi.Checked);
Controls.Add(wifi);
```

### 备注

- 动画由内部 15ms 定时器驱动,`CheckedChanged` 在状态翻转时立即触发,不等待动画结束。
- 轨道左侧固定 40px 宽,文案从轨道右侧 10px 处开始绘制,加长文案时请相应加宽控件(默认 110x24)。
- 空格键按下记账、抬起才翻转,长按不会反复切换——与原生复选框和 FluentCheckBox 的答复一致;带修饰键的 Space(例如 Ctrl+Space)仍算控件自己的输入键,`Enabled = false` 时只记下按下、不做翻转。
- 控件 Dispose 时会停止并释放动画定时器,无需手动清理。
- 开关同样要求按下与抬起都在控件内:从别处按下、滑到开关上抬起不会翻转,在开关上按下后拖出去抬起也不算操作,与 FluentCheckBox 保持同一条规则。

## FluentSlider

Fluent 滑块:4px 圆角轨道 + 强调色已填充段 + 20px 复合拇指(实心外圈 + 强调色内点),支持拖动、键盘与滚轮。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Minimum | double | 0d | 最小值;抬到 Maximum 之上时 Maximum 跟随上移,改动后当前值立即按新量程重新钳制 |
| Maximum | double | 100d | 最大值;压到 Minimum 之下时 Minimum 跟随下移,改动后当前值立即按新量程重新钳制 |
| Value | double | 0d | 当前值,自动钳制到 Minimum~Maximum |
| TickFrequency | double | 0d | 刻度间隔(按值计算);0 表示不绘制刻度,间隔过密时单次最多绘制 512 条 |

### 事件

- `ValueChanged`(EventHandler):`Value` 变化时触发,拖动过程中会连续触发。

### 示例

```csharp
var volume = new FluentSlider
{
    Minimum = 0,
    Maximum = 100,
    Value = 60,
    TickFrequency = 10,
    Width = 260
};
volume.ValueChanged += (s, e) => SetVolume(volume.Value);
Controls.Add(volume);
```

### 备注

- 键盘:←/↓ 与 →/↑ 按量程的 1% 步进,Home/End 跳到最小/最大值;滚轮每格调整量程的 3%。刻度值不会吸附,仅为视觉参考。
- 刻度线绘制在轨道下方(拇指下缘再往下 2px、高 4px),默认高度 32px 刚好容纳;控件太矮时会被裁掉,控件处于禁用状态时刻度整行不画。
- 量程两端互相当兜底:`Minimum` 抬过 `Maximum` 时 `Maximum` 跟着上移,压低 `Maximum` 时 `Minimum` 跟着下移。倒挂的区间会让每一次钳制都落到同一端,滑块看起来就是死的,所以边界自己让位。
- `TickFrequency` 细到亚像素级别时,一次绘制最多落 512 条刻度就收手——按这个间隔真画下去只会拖垮一帧,而看不出的差别等于没有差别。
- 按下时控件接管鼠标捕获,拖动中指针滑出控件甚至滑出窗口,松手仍然落回滑块上;若捕获被系统拿走(Alt+Tab、弹出模态窗、在别的窗口上松开),手势同样当场结束,拇指不会再跟着一个没按按键的指针跑。
- `ValueChanged` 在拖动中高频触发,若处理开销大(如写文件、网络请求),建议在处理器内做节流或改用 MouseUp 后提交。

## FluentRangeSlider

Fluent 区间滑块:同一根轨道上两个复合拇指,拇指之间的强调色线段即选中区间。相比 FluentSlider 的单值选择,它适合价格带、时间窗等"选一段"的场景。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Minimum | double | 0d | 量程左端;设置后若 Maximum 低于它会被抬到 Minimum,两个值随即重新钳制 |
| Maximum | double | 100d | 量程右端;若 Minimum 高于它会被压到 Maximum,规则同上 |
| LowerValue | double | 25d | 左(下)拇指的值,自动钳制到 Minimum~UpperValue |
| UpperValue | double | 75d | 右(上)拇指的值,自动钳制到 LowerValue~Maximum |
| TickFrequency | double | 0d | 刻度间隔(按值计算);0 表示不绘制刻度,间隔过密时单次最多绘制 512 条 |
| ActiveThumb | int | 1 | 当前接收键盘/滚轮输入的拇指(1=下拇指,2=上拇指);非 2 的赋值一律归一为 1;不在设计器属性网格显示 |
| Range | double | UpperValue - LowerValue(只读) | 选中区间的宽度 |

### 事件

| 事件 | 说明 |
| --- | --- |
| ValueChanged(`EventHandler`) | 任一拇指的值变化时触发,拖动过程中连续触发 |

### 示例

```csharp
var price = new FluentRangeSlider
{
    Minimum = 0,
    Maximum = 1000,
    LowerValue = 200,
    UpperValue = 600,
    TickFrequency = 100,
    Width = 280
};
price.ValueChanged += (s, e) => Filter(price.LowerValue, price.UpperValue);
Controls.Add(price);
```

### 备注

- 两个拇指不能交叉:LowerValue 的上限就是 UpperValue,反之亦然;代码赋一个交叉值得到的是钳制结果,而不是两值交换。
- 鼠标:拖动拇指跟手更新;点击轨道空白处会把"离得较近"的那个拇指移动到点击位置,并将其设为 ActiveThumb。
- 拇指按下的那一刻控件就接管鼠标捕获,把拇指拖出轨道两端依旧跟手,松手也照样落回自己手里;万一捕获被系统收走(Alt+Tab、模态窗、在别的窗口上松键),拖动即刻收尾,拇指不会继续追着一个没有按键的指针。
- 键盘:←/↓ 与 →/↑ 按 (Maximum-Minimum)/100 步进移动活动拇指,Home/End 把活动拇指拉到量程两端,滚轮每格为 3 倍步进,空格在两个拇指之间切换活动状态。
- 切换拇指用的是空格,Tab 归还给焦点管理器:控件扣住 Tab 会让键盘用户进来之后再也走不出去。原先靠 Tab 换拇指的写法要改成空格。
- 刻度线绘制在拇指下缘再往下 2px、高 4px,默认高度 32px 刚好容纳;拇指为 20px 圆,值不吸附刻度。
- `TickFrequency` 细到亚像素级别时,一次绘制最多落 512 条刻度就收手,频率设得再小也只是把上限用完,不会拖垮绘制;这条上限与 `FluentSlider` 相同。
- 活动拇指的内点会放大(拖动时缩小),视觉可据此判断当前键盘作用在哪个拇指上。
- 改变量程端点时两个拇指按正确顺序重新夹紧:抬高 `Minimum` 先移动下拇指、再按新量程夹上拇指,压低 `Maximum` 方向相反,所以不会出现 LowerValue 与 UpperValue 互换位置的情况。

## FluentTimeBar

Fluent 时间尺:带刻度的横向轨道上有一个可拖动、可缩放的高亮区间,用于在"一天"这类大范围内圈选时间段。相比 FluentRangeSlider,它带时间刻度标签、吸附步长和"整体平移区间"的能力。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Minimum | double | 0d | 尺子左端值(默认按小时解读) |
| Maximum | double | 24d | 尺子右端值;赋值不大于 Minimum 时自动改为 Minimum + 1 |
| SelectionStart | double | 6d | 区间左边缘的值;先按 Step 吸附再钳制到 [Minimum, Maximum],超过 SelectionEnd 时会把右边缘一起右推 |
| SelectionEnd | double | 12d | 区间右边缘的值,规则对称(低于左边缘时左拉 SelectionStart) |
| TickInterval | double | 3d | 相邻刻度的值间隔;0 隐藏刻度,负值钳制为 0 |
| ShowLabels | bool | true | 是否在刻度下方绘制时间标签;可用宽度不够时按文字实测宽度自动抽稀 |
| Step | double | 0.25d | 选择边缘落点的吸附步长;小于 0.0001 的赋值被钳制为 0.0001 |
| ReadOnly | bool | false | 为 true 时鼠标与键盘都不能改变选区,只能代码赋值 |
| SelectionRange | double | SelectionEnd - SelectionStart(只读) | 选中区间的宽度 |

`FluentTimeBarEdge` 枚举(标记键盘输入移动哪个选择边缘):

| 成员 | 含义 |
| --- | --- |
| Start | 较早(左侧)边缘 |
| End | 较晚(右侧)边缘,默认的活动边缘 |

### 事件

| 事件 | 说明 |
| --- | --- |
| SelectionChanged(`EventHandler`) | 选区任一边缘变化时触发,包括拖动、键盘操作和代码赋值 |

### 方法

| 方法 | 说明 |
| --- | --- |
| `void ShiftSelection(double delta)` | 将整个区间平移 delta 并按 Step 吸附,区间长度不变,平移自动在尺子两端停住 |

### 示例

```csharp
var booking = new FluentTimeBar
{
    Minimum = 0,
    Maximum = 24,
    SelectionStart = 9,
    SelectionEnd = 10.5,
    TickInterval = 2,
    Step = 0.5,
    Width = 520
};
booking.SelectionChanged += (s, e) => ShowSlot(booking.SelectionStart, booking.SelectionEnd);
Controls.Add(booking);
```

### 备注

- 鼠标交互:拖两端圆形手柄缩放区间,在区间内按下可整体平移,点击区间外的空白会把较近的边缘移动到点击位置;悬停手柄或区间时光标变为左右箭头。
- 按下即接管鼠标捕获:手柄拖出尺规边界仍然跟手,松手落回本控件;捕获被系统拿走时(Alt+Tab、弹出模态窗、在别的窗口上松开)拖动当场结束,区间边缘不会继续跟着一个没按按键的指针走。
- 键盘:←/→(及 ↓/↑)按 Step 移动活动边缘,按住 Shift 一步走 4 倍 Step,Home/End 把活动边缘跳到量程端点,Tab 切换活动边缘;Tab 同样被控件吞掉,焦点无法用 Tab 移出。
- 标签按不变文化格式化为 `hh:mm`,数值按总小时数解读(不是 TimeSpan.Hours),因此 24 小时尺的右端读作 "24:00"。
- 标签放不下时会自行抽稀:每个 TickInterval 的刻度线都照画,文字从左到右贪心分配——值等于 Minimum 的首个标签必定绘制,后续标签的实测文字与上一条已绘制文字右边缘之间留不出 4px(DPI 缩放后)的间距就跳过,只留刻度线;每条标签在宽 48px(DPI 缩放后)、以刻度为中心的文本盒里排版,靠近控件两端时盒子被推回边界之内。判定用的是文字实测宽度而非盒子宽度,所以控件越宽、TickInterval 越大,标签越密。
- 刻度与标签尺寸随 DPI 缩放,默认尺寸 420×56 恰好容纳轨道、手柄和一行标签;轨道长度还会让出控件 Padding。
- 赋值给 SelectionStart/SelectionEnd 的值总是先按 Step 吸附,读回值可能与写入值不同;不足吸附精度的微小变化不会触发 `SelectionChanged`。
- 选区已经贴住尺规端点时,继续朝那个方向拖动不再重复上报 `SelectionChanged`(值没动就没有事件);调大 `Step` 会把已有的选区边界重新吸附到新的步长上,真的挪动了就上报一次变更。

## FluentComboBox

Fluent 组合框(不可编辑):圆角外壳 + 右侧箭头,点击弹出带悬停高亮与强调色选中条的浮出列表。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | IList | 空的 FluentItemList | 候选项集合,元素可为任意对象;默认列表会自报修改,直接在 Items 上增删改会自动重绘并校对派生状态(越界选中经公开的 SelectedIndex 属性清空,宿主收到一次 SelectedIndexChanged);设置 DataSource 后指向绑定列表,此时赋值 Items 抛 InvalidOperationException;换上的列表更短以致当前选中越界时,选中经 SelectedIndex 属性清空,宿主收到一次 SelectedIndexChanged;给 Items 赋外部列表时该列表的修改控件感知不到,改完请调用 RefreshItems() |
| DataSource | object | null | 数据源:IList、IListSource、IEnumerable、DataTable、DataSet、BindingSource 等;整体换成另一份数据源后选中不再沿用旧索引,而是跟随新数据源的货币位置(刚绑上时是第 0 项,空列表为未选中);设计器智能标记与属性窗格(Data 分类)均提供数据源下拉 |
| DataMember | string | "" | 绑定 DataSet 时指定表名;无效成员不抛异常,绑定空列表 |
| DisplayMember | string | "" | 用作显示文本的项属性名;为空时 ToString();TextSelector 优先于它 |
| ValueMember | string | "" | 用作 SelectedValue 的项属性名;为空时 SelectedValue 即项本身 |
| SelectedValue | object | null | 选中项的 ValueMember 值;赋值按值定位选中项,赋 null 或没有项携带该值时都清空为未选中(-1)并经 SelectedIndex 属性发出通知 |
| TextSelector | Func&lt;object, string&gt; | null | 项到显示文本的转换函数(相当于 DisplayMember);null 时调用项的 ToString() |
| SelectedIndex | int | -1 | 选中项索引;-1 表示未选中,赋值自动钳制到 [-1, Items.Count-1] |
| SelectedItem | object | null | 选中项对象;赋值时按 IndexOf 定位,不存在则回到 -1 |
| SelectedText | string | ""(只读) | 选中项经 TextSelector 转换后的显示文本 |
| DroppedDown | bool | false(只读) | 下拉列表当前是否展开 |

另提供 `OpenDropDown()` / `CloseDropDown()` 方法。

### 事件

- `SelectedIndexChanged`(EventHandler):选中项变化时触发。
- `DropDownOpened`(EventHandler):下拉列表打开后触发。
- `DropDownClosed`(EventHandler):下拉列表关闭后触发。

### 示例

```csharp
var combo = new FluentComboBox { Width = 200 };
combo.Items = new List<object> { "浅色", "深色", "跟随系统" };
combo.SelectedIndex = 0;
combo.SelectedIndexChanged += (s, e) =>
{
    ApplyTheme(combo.SelectedItem as string);
};
Controls.Add(combo);

// 绑定自定义对象时用 TextSelector 指定显示文本
var fontCombo = new FluentComboBox
{
    Width = 220,
    Items = new List<object> { new Font("Segoe UI", 9f), new Font("Consolas", 10f) },
    TextSelector = item => ((Font)item).Name
};
Controls.Add(fontCombo);

// 标准数据绑定:对象列表 / DataTable / BindingSource 均可
var userCombo = new FluentComboBox { Width = 220, DisplayMember = "Name", ValueMember = "Id" };
userCombo.DataSource = users;                      // List<User>、BindingList<User>、BindingSource…
userCombo.SelectedIndexChanged += (s, e) => LoadUser((int)userCombo.SelectedValue);

var tableCombo = new FluentComboBox { Width = 220, DisplayMember = "Name", ValueMember = "Id" };
tableCombo.DataSource = dataSet;                   // DataSet 需配合 DataMember
tableCombo.DataMember = "Users";
Controls.Add(userCombo);
Controls.Add(tableCombo);
```

### 备注

- 不支持编辑文本,只支持从列表选择;需要"可输入 + 候选"请用 FluentAutoSuggestBox。
- 键盘:F4/空格/Enter 展开或收起,收起状态下 ↑/↓ 直接切换选中项,Esc 关闭列表;列表高度上限 320px,超出可滚动。
- 弹出列表是独立的无边框圆角窗体(FluentPopupForm),失去激活自动关闭;`Items` 为空时 `OpenDropDown()` 不生效。
- 数据绑定与原生 ListControl 同语义:经 BindingContext/CurrencyManager 解析,绑定后默认选中第 0 项;同一数据源的多个控件共享货币位置(选中互相同步);IBindingList/BindingSource 增删项实时刷新;解除绑定(DataSource = null)恢复未绑定时的 Items。
- 选中跟着列表走:换上一份更短的 `Items`、或绑定列表删项把选中挤到界外时,清理一律走 `SelectedIndex` 属性,所以选中真的变了就一定有一次 `SelectedIndexChanged` 到达宿主,而不是让外面继续读一项自己没选过的内容;给 `SelectedValue` 赋 `null` 或一个没有任何项携带的值同样把选中清成 -1 并发出通知,赋一个能匹配上的值则选中它所在的那一行。整体换掉 `DataSource` 时位置交给新数据源的货币管理器:刚绑上落在第 0 项,新列表为空则是未选中,索引因此变化同样经 `SelectedIndex` 属性通知一次,没变化就不重复发事件。
- `Items` 集合是 `FluentItemList`:逐项增删改和 `AddRange`/`InsertRange`/`RemoveRange`/`Sort` 等批量方法都会上报给控件,整批只上报一次,批量填充只产生一次重绘与状态校对;这仅限控件自带的列表,给 `Items` 赋值的外部列表其修改无法被感知,改完调用公开方法 `RefreshItems()` 让控件重读列表并做选中清理与重绘。
- 设计器智能标记与原生 ComboBox 同款:选中控件点右上角小箭头,"使用数据绑定项"勾选切换两种模式。未勾选为"未绑定模式",提供"编辑项..."打开字符串集合编辑器(Items 可在设计器编辑并随窗体序列化);勾选为"绑定模式",提供"选择数据源"下拉(列出本窗体上的 BindingSource/DataSet 等数据组件,.NET Framework 与 .NET 6/8/10 进程外设计器均支持)及 DataMember/DisplayMember/ValueMember 直填项;取消勾选会清掉 DataSource 并恢复未绑定 Items。属性窗格 DataSource 的下拉与智能标记等价。.NET Framework 项目绑定模式另含"添加项目数据源..."打开数据源窗口;.NET 项目新建数据源请用 VS 菜单"视图→其他窗口→数据源"。
- `ShouldSerializeItems()` 是公开方法:绑了 `DataSource` 就返回 false,设计器因此不会把 Items 的字面量写进 .Designer.cs——重新加载窗体时不会在绑定项之上再叠一份同样的内容。

## FluentCheckComboBox

Fluent 多选组合框:圆角外壳 + 下箭头,点击弹出可勾选的列表(内部用 FluentCheckedListBox 承载),勾选项以 Separator 拼接后摘要显示在外壳内,默认勾选时下拉保持展开以便连续勾选。与单选 FluentComboBox 不同,它没有"当前选中项"概念,取值靠 CheckedItems / CheckedValues。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | IList | 空的 FluentItemList | 项集合;默认列表会自报修改,直接在 Items 上增删改会自动重绘,勾选状态里已不在列表中的对象会被剔除,下拉行与勾选标记同步刷新;设置 DataSource 后赋值抛 InvalidOperationException;重新赋值时保留仍在新列表里的对象的勾选状态;给 Items 赋外部列表后该列表的修改控件感知不到,改完请调用 RefreshItems() |
| DataSource | object | null | 数据源,语义与 FluentComboBox 相同(IList/DataTable/DataSet/BindingSource…),含同款设计器智能标记 |
| DataMember | string | "" | 绑定 DataSet 时的表名 |
| DisplayMember | string | "" | 用作显示文本的项属性名;为空时 ToString() |
| ValueMember | string | "" | 用作 CheckedValues 的项属性名;为空时项本身 |
| TextSelector | Func&lt;object, string&gt; | null | 项到显示文本的转换函数,优先于 DisplayMember;不在设计器属性网格显示 |
| Separator | string | ", " | 外壳内勾选项之间的分隔符;null 被规范化为空字符串 |
| PlaceholderText | string | "" | 未勾选任何项时外壳显示的提示文本 |
| MaxDropDownHeight | int | 320 | 下拉高度上限(像素),最小 32;列表超出滚动 |
| MaxSelectedItemsDisplay | int | 0 | 外壳最多逐个列出几个勾选项,其余折叠为 "+N" 项;0 表示全部列出 |
| KeepDropDownOpen | bool | true | 勾选一项后下拉是否保持展开 |
| DroppedDown | bool | false(只读) | 下拉当前是否展开 |
| CheckedItems | IList | 只读 | 按索引升序返回的勾选项对象快照(每次读取新建列表) |
| CheckedValues | IList | 只读 | 勾选项的 ValueMember 值集合 |
| CheckedIndices | IEnumerable&lt;int&gt; | 只读 | 勾选项的索引,升序 |
| SummaryText | string | 只读 | 外壳摘要文本:勾选项按 Separator 拼接;未勾选时为空字符串(外壳此时显示 PlaceholderText) |

### 事件

| 事件 | 说明 |
| --- | --- |
| CheckedItemsChanged(`EventHandler`) | 勾选集合变化时触发:列表勾选、SetItemChecked、SelectAll、ClearSelection 均会;批量操作只触发一次 |
| DropDownOpened(`EventHandler`) | 下拉打开后触发 |
| DropDownClosed(`EventHandler`) | 下拉关闭后触发(含失活自动关闭) |

### 方法

| 方法 | 说明 |
| --- | --- |
| `bool GetItemChecked(int index)` | 查询指定索引是否勾选;越界返回 false |
| `void SetItemChecked(int index, bool value)` | 代码设置勾选项;索引越界抛 ArgumentOutOfRangeException;值未变化则静默返回 |
| `void SelectAll()` / `void ClearSelection()` | 全选 / 清空勾选 |
| `void OpenDropDown()` / `void CloseDropDown()` | 打开 / 关闭下拉;Items 为空、禁用或已展开时 Open 不生效 |
| `void RefreshItems()` | 重读 Items 列表并执行同款校对:剔除已不在列表里的勾选对象、同步下拉行与勾选标记、重绘;编辑过赋值给 Items 的外部列表后调用 |

### 示例

```csharp
var tags = new FluentCheckComboBox
{
    PlaceholderText = "选择标签",
    MaxSelectedItemsDisplay = 2,
    Width = 260
};
tags.Items = new List<object> { "紧急", "进行中", "受阻", "已完成" };
tags.SetItemChecked(0, true);
tags.CheckedItemsChanged += (s, e) => ApplyFilter(tags.CheckedItems);
Controls.Add(tags);
```

### 备注

- 勾选状态按"对象本身"记录,不按索引:绑定列表在前面插入或删除某项后,其余勾选仍跟着原来那一项;换上一份新的 `Items`/数据源时,新旧列表里都存在的对象保持勾选,已经不存在的对象自动丢弃(不会残留成别的项)。
- 默认的 `Items` 集合是 `FluentItemList`,逐项增删改与 `AddRange`/`InsertRange`/`RemoveRange`/`Sort` 等批量方法都会自动上报控件,整批只上报一次;删掉的项会同步从勾选状态里剔除并重绘。给 `Items` 赋值的外部列表其修改无法被感知,改完调用 `RefreshItems()` 重读列表做同样的校对。
- `CheckedItems` / `CheckedValues` 每次读取都构造新列表,修改返回的列表不会反过来改变控件状态,写回请用 `SetItemChecked`。
- 下拉是独立的 FluentPopupForm,失活自动关闭并触发 `DropDownClosed`;`KeepDropDownOpen = false` 时勾选完一项即关闭。
- 键盘:F4/空格/Enter 展开或收起下拉,Esc 关闭;进入下拉后焦点在勾选列表上。
- 外壳文本过长时按省略号截断,控制篇幅请优先用 `MaxSelectedItemsDisplay`;左侧 12px、右侧 32px 箭头区固定,默认尺寸 240×32。
- 设计器提供与 FluentComboBox 同款的智能标记(未绑定模式编辑 Items / 绑定模式选择数据源)。
- 外壳配色跟随主题切换刷新;主题订阅只在首个句柄建立时创建一次,并随控件一起释放,因此反复重建句柄不会累积订阅,反复创建销毁该控件的长时间运行窗体也不会留下悬挂的主题回调。

## FluentDropDownList

Fluent 浮出列表控件:32px 行高、悬停浅色填充、选中项左侧带强调色竖条;是 ComboBox / AutoSuggestBox 弹出列表的内部实现,也可独立使用。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | IList | 空的 FluentItemList | 列表项集合;默认列表会自报修改,直接在 Items 上增删改会自动重绘,越界的选中经 SelectedIndex 属性清空并触发事件;重新赋值会重置滚动位置;设置 DataSource 后赋值 Items 抛 InvalidOperationException;给 Items 赋外部列表后该列表的修改控件感知不到,改完请调用 RefreshItems() |
| DataSource | object | null | 数据源,语义与 FluentComboBox 相同(IList/DataTable/DataSet/BindingSource…),含同款设计器智能标记 |
| DataMember | string | "" | DataSet 的表名成员 |
| DisplayMember | string | "" | 显示文本属性名;TextSelector 优先 |
| ValueMember | string | "" | SelectedValue 属性名 |
| SelectedValue | object | null | 选中项的 ValueMember 值,可按值赋值定位;没有项携带该值时清空为未选中(-1)并触发 SelectedIndexChanged |
| TextSelector | Func&lt;object, string&gt; | null | 项到显示文本的转换函数;null 时调用 ToString() |
| SelectedIndex | int | -1 | 选中项索引;变化时自动滚动使其可见 |
| SelectedItem | object | null(只读) | 当前选中项对象 |
| ItemHeight | int | 32(只读) | 固定行高,可用于计算弹出窗高度 |

### 事件

- `ItemClicked`(EventHandler):鼠标点击某项或选中项上按 Enter 时触发。
- `SelectedIndexChanged`(EventHandler):`SelectedIndex` 变化时触发(键盘移动高亮也会触发)。

### 示例

```csharp
var popup = new FluentPopupForm();
var list = new FluentDropDownList
{
    Items = new List<object> { "新建", "打开", "保存" },
    Dock = DockStyle.Fill
};
list.ItemClicked += (s, e) =>
{
    ExecuteCommand(list.SelectedItem as string);
    popup.Close();
};
popup.Padding = new Padding(4);
popup.Controls.Add(list);
popup.ShowBelow(anchorButton, list.ItemHeight * 3 + 8);
```

### 备注

- 键盘:↑/↓ 移动选中项,Home/End 跳到首/末项,Enter 触发 `ItemClicked`;滚轮滚动列表(无滚动条,靠滚动偏移)。
- 自绘背景使用主题的 AcrylicBackgroundFillDefault 色,通常放在 FluentPopupForm 内使用以获得完整的 Fluent 浮出面效果(圆角、阴影、Esc/失活关闭)。
- 与 FluentComboBox 不同,它没有外壳与箭头,`SelectedIndexChanged` 只表示高亮变化,"确认选择"请以 `ItemClicked` 为准。
- `SelectedValue` 与 FluentComboBox 同一套规矩:赋值能匹配到项就选中那一行,匹配不到就把选中清成 -1 并触发 `SelectedIndexChanged`,不会出现"看着选过、其实没这项"的悬空状态。
- 绑定源的变化把当前高亮项挤掉时(列表收缩到选中项之外、换数据源等),`SelectedIndex` 会通过属性回落到有效值(通常是 -1)并触发 `SelectedIndexChanged`,宿主能同步刷新自己的状态,不会留下一个与列表不符的静默选中值。
- 默认的 `Items` 集合是 `FluentItemList`,逐项增删改与 `AddRange`/`InsertRange`/`RemoveRange`/`Sort` 等批量方法都会自动上报控件,整批只上报一次,改完即重绘并校对越界高亮;公开方法 `RefreshItems()` 用于编辑赋值到 `Items` 的外部列表之后,让控件重读列表并执行同样的选中清理与重绘。
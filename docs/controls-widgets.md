# 小组件参考

本文档覆盖 WinformUi 中的十六个小组件:八个基础小组件——`FluentIcon`(符号/图片图标呈现器)、`FluentPictureBox`(圆角图片框)、`FluentCodeBlock`(语法高亮代码块)、`FluentRichTextBox`(Fluent 富文本编辑/只读框)、`FluentScrollBar`(细长动态滚动条)、`FluentToolStrip`(主题化工具栏)、`FluentNotifyIcon`(托盘图标组件)与 `FluentToast`(应用内浮动通知);以及八个媒体/展示类控件——`FluentGifImage`(动图容器)、`FluentCompareSlider`(前后对比滑块)、`FluentPreviewSlider`(拖动预览滑块)、`FluentCarousel`(轮播)、`FluentCoverFlow`(封面流)、`FluentCoverView`(封面墙)、`FluentChatBubble`(聊天气泡)与 `FluentSparkline`(迷你趋势图)。全部位于命名空间 `WinformUi.Controls`,主题色随 `ApplicationThemeManager` 的当前调色板自动换肤;凡订阅主题的控件均在句柄创建时建立订阅、在 `Dispose` 中释放。属性、事件与默认值均以源码为准,以下示例片段均省略 `using` 行,可直接放入窗体或页面代码中。

## FluentIcon

轻量图标呈现器:在一个不可聚焦、不参与 Tab 的 16×16 默认小控件里绘制 Fluent System Symbol(常规或填充变体)、任意图标字体的原始字形字符,或一张图片,并按控件尺寸自动缩放、按主题着色。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Symbol | SymbolRegular | SymbolRegular.Empty | 常规变体 Fluent 符号;为 Empty 时回落到其他图标来源。 |
| FilledSymbol | SymbolFilled | SymbolFilled.Empty | 填充变体 Fluent 符号;非 Empty 时优先于 Symbol。 |
| Glyph | string | "" | 原始字形字符(可来自任意图标字体);仅在未设置符号和图片时使用。赋 null 按空字符串处理。 |
| Image | Image | null | 位图来源,居中并按等比(aspect-fit)缩放绘制;优先级高于所有字形来源。标记 RefreshProperties.Repaint。 |
| Foreground | Color | 跟随主题 | ForeColor 的别名包装器;对设计器隐藏(Browsable=false,不序列化),不显式赋值时始终跟随主题文字色。 |

绘制优先级为:Image > FilledSymbol > Symbol > Glyph;四者都未设置时只绘制空白。

### 示例

```csharp
// Fluent 符号图标(常规 + 填充)
var search = new FluentIcon
{
    Symbol = SymbolRegular.Search20,
    Size = new Size(20, 20),
    Location = new Point(12, 12)
};
var searchFilled = new FluentIcon
{
    FilledSymbol = SymbolFilled.Search20,
    Size = new Size(20, 20),
    Location = new Point(40, 12)
};

// 原始字形字符
var glyphIcon = new FluentIcon
{
    Glyph = "\uE713",
    Size = new Size(16, 16),
    Location = new Point(68, 12)
};

// 图片来源:等比缩放居中
var pictureIcon = new FluentIcon
{
    Image = Image.FromFile("logo.png"),
    Size = new Size(48, 48),
    Location = new Point(92, 8)
};

Controls.Add(search);
Controls.Add(searchFilled);
Controls.Add(glyphIcon);
Controls.Add(pictureIcon);
```

### 备注

- 默认尺寸 16×16;构造时设置 `TabStop = false` 并关闭 `ControlStyles.Selectable`,永远不可聚焦、不响应键盘。
- 字形字号按控件短边自动计算:`max(6, min(宽, 高)) × 0.75` 磅,因此改变 `Size` 即可缩放图标。
- 禁用(`Enabled = false`)时字形改用调色板 `Palette.TextFillDisabled` 着色。
- 字形使用内部缓存的共享字体绘制,用户代码不涉及其生命周期,不要尝试释放这些字体。
- 图片绘制启用 HighQualityBicubic 插值;`Image` 属性不会拥有传入图片的生命周期,控件 `Dispose` 后仍需由调用方释放 `Image`。
- 绘图前通过 `FluentGraphics.SetupGraphics` 统一设置抗锯齿等图形质量。

## FluentPictureBox

继承原生 `PictureBox` 的 Fluent 化图片框:构造时即把 `SizeMode` 设为 `Zoom`(等比缩放),背景在未显式设置时改为透明,并可选地以 `CornerRadius` 实现圆角裁剪加 1px 分隔色描边。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| CornerRadius | int | 0 | 以 96 DPI 设备无关像素计的圆角半径;0 表示不裁剪、不画边框;负值钳制为 0。内部按控件当前 DPI 缩放。 |
| SizeMode | PictureBoxSizeMode | Zoom(构造预设) | 继承自 PictureBox;构造器预设等比缩放模式,可按需改回。 |
| BackColor | Color | Transparent(主题应用后) | 构造时若仍为 SystemColors.Control 则替换为透明,使图片悬浮于父容器表面。 |

其余属性(`Image`、`InitialImage`、`ErrorImage` 等)均为 `PictureBox` 原生能力,未做改动。

### 示例

```csharp
var avatar = new FluentPictureBox
{
    Image = Image.FromFile("avatar.jpg"),
    Size = new Size(96, 96),
    CornerRadius = 48,          // 圆形头像
    Location = new Point(16, 16)
};

var banner = new FluentPictureBox
{
    Image = Image.FromFile("banner.png"),
    Size = new Size(320, 120),
    CornerRadius = 8,
    Location = new Point(16, 128)
};

Controls.Add(avatar);
Controls.Add(banner);
```

### 备注

- `CornerRadius > 0` 时:用圆角矩形路径裁剪后调用基类绘制,再沿内缩 0.5px 的圆角矩形以 `Palette.DividerStrokeDefault` 画 1px 发丝边框;半径按 `ControlHelper.DpiOf(this) / 96f` 缩放,高 DPI 下视觉比例一致。
- 主题订阅在 `OnHandleCreated` 时建立,主题切换自动重绘;`Dispose` 时释放订阅。
- 显式设置过 `BackColor` 的实例不会被主题应用逻辑改成透明。
- 继承 PictureBox 的 Image 生命周期语义:请在使用完毕后自行释放赋入的 `Image`。

## FluentGifImage

动图容器:播放 GIF 一类的多帧图片,画面以圆角裁剪面和 Fluent 提升描边包裹,可随时暂停在某一帧。与 `FluentPictureBox` 的区别:它自己接管帧推进与重绘节奏,适合表情动画、加载动图等场景;静态图片也能用,退化为一个带圆角描边的图片面。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Image | Image | null | 要显示的图片,动画格式逐帧播放;赋新图先停止旧图动画、`FrameIndex` 归 0,`AutoPlay` 为 true 时立即开播。DefaultProperty。 |
| SizeMode | PictureBoxSizeMode | Zoom | 支持 Normal/Zoom/StretchImage/CenterImage 四档,均考虑 `Padding`;Zoom 等比缩放居中。 |
| CornerRadius | int | 4 | 画面圆角裁剪半径,单位为原始像素(不随 DPI 换算);负值钳制为 0,0 表示不裁剪。 |
| ShowBorder | bool | true | `CornerRadius > 0` 时画圆角提升描边,否则画 1px 直角描边;关闭后只剩画面。 |
| AutoPlay | bool | true | 赋图即播;置 false 立即停帧,置 true 立即开播。 |
| IsPlaying | bool | — | 只读;当前是否正在推进帧。 |
| CanAnimate | bool | — | 只读;当前图片是否为多帧(`ImageAnimator.CanAnimate`)。 |
| FrameIndex | int | — | 只读;自图片赋入以来收到的帧节数,静态图片恒为 0。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| Play() | 开始推进帧;注意它会把 `AutoPlay` 一并置回 true。 |
| Pause() | 停止推进帧,画面冻结在当前帧;再次 `Play()` 从当前帧继续,不回头。 |

### 示例

```csharp
var gif = new FluentGifImage
{
    Location = new Point(16, 16),
    Size = new Size(160, 160),
    CornerRadius = 8
};
gif.Image = Image.FromFile(@"Assets\loading.gif");

var toggle = new FluentButton { Text = "暂停", AutoSize = true, Location = new Point(16, 188) };
toggle.Click += (s, e) =>
{
    if (gif.IsPlaying) { gif.Pause(); toggle.Text = "播放"; }
    else { gif.Play(); toggle.Text = "暂停"; }
};

Controls.Add(gif);
Controls.Add(toggle);

// 静态图片同样可用:退化为一个圆角描边图片面
var still = new FluentGifImage
{
    Image = Image.FromFile(@"Assets\logo.png"),
    Size = new Size(96, 96),
    CornerRadius = 48,
    ShowBorder = false,
    Location = new Point(190, 16)
};

Controls.Add(still);
```

### 备注

- 帧动画由 GDI+ `ImageAnimator` 驱动,控件内部没有自己的 Timer:注册动画后,帧变化回调把 `FrameIndex` 加一并经 `BeginInvoke`  marshal 一次 `Invalidate`,真正的帧切换发生在重绘时的 `ImageAnimator.UpdateFrames`。因此控件需要运行在消息循环里,句柄未创建时回退为直接重绘。
- 控件不拥有 `Image`:替换图片不会释放旧图,`Dispose` 也只停止动画而不释放图片;赋入的 `Image` 必须在播放期间保持存活,用毕由调用方释放。
- 要重新开始播放,重新给 `Image` 赋值即可(即使赋回同一对象引用会因 ReferenceEquals 短路而无效,需先赋 null)。
- 构造时 `TabStop = false` 并关闭 `Selectable` 样式,不可聚焦、不进 Tab 序。
- 静态图片(`CanAnimate == false`)按单帧正常渲染,`Play`/`Pause` 均无操作。
- 圆角裁剪只作用于绘制,不改变矩形的命中区域;控件本身不响应鼠标交互,默认尺寸 160×160。
- 描边与衬色随主题(基类在句柄创建时订阅、Dispose 释放);换主题即时重绘。
- Zoom 档下若图片宽或高 ≤ 0,绘制区退化为填满 `Padding` 内的可用矩形,不会抛异常。

## FluentCompareSlider

两张图的前后对比滑块:一条竖直分隔线加圆形把手把呈现面分成左右,线左显示 `BeforeImage`、线右显示 `AfterImage`;拖拽或点击区域任意位置即移动分隔线,用于"原图/修图"这类同坐标擦除对比。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| BeforeImage | Image | null | 分隔线左侧图片;为 null 时左半露出底层衬色。 |
| AfterImage | Image | null | 分隔线右侧图片;为 null 时右半露出衬色。 |
| Value | double | 50 | 分隔线位置,占控件宽度的百分比,范围 0–100;越界赋值钳制,一切实际改变(拖拽、键盘、代码)触发 `ValueChanged`。DefaultEvent。 |
| ImageLayout | PictureBoxSizeMode | Zoom | 两图在整控件范围内的摆法:Zoom/Normal 等比居中、StretchImage 拉伸充满、CenterImage 原尺寸居中。 |
| CornerRadius | float | 4(FluentGraphics.ControlCornerRadius) | 呈现面圆角裁剪半径;负值钳制为 0。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| ValueChanged | `Value` 实际改变后触发;参数为 EventArgs.Empty,新值从 `Value` 属性读取。 |

### 示例

```csharp
var compare = new FluentCompareSlider
{
    Location = new Point(16, 16),
    Size = new Size(320, 200)
};
compare.BeforeImage = new Bitmap(@"Assets\original.jpg");
compare.AfterImage = new Bitmap(@"Assets\enhanced.jpg");
compare.ValueChanged += (s, e) => Console.WriteLine("对比位置: {0:F1}%", compare.Value);

// 读数标签:把百分比同步到界面;点击获得焦点后左右键可键盘步进
var readout = new FluentLabel { Text = "50.0%", AutoSize = true, Location = new Point(16, 222) };
compare.ValueChanged += (s, e) => readout.Text = compare.Value.ToString("F1") + "%";

// 复位按钮:代码赋值同样触发 ValueChanged
var reset = new FluentButton { Text = "复位", AutoSize = true, Location = new Point(16, 250) };
reset.Click += (s, e) => compare.Value = 50;

Controls.Add(compare);
Controls.Add(readout);
Controls.Add(reset);
```

### 备注

- 两张图都各自铺满整个控件范围再被分隔线裁剪,而不是分别缩进各自半区——两张图必须同尺寸、同构图才有"同一位置擦除"的视觉效果。
- 分隔线 X = `Value / 100 × Width`,按原始像素计,不随 DPI 换算;按下左键即跳到按下位置并开始跟手,无需点中把手。按下同时接管鼠标捕获,拖到控件外甚至窗口外分隔线仍跟随;手势只由"结束"收尾——正常松手,或系统抢走捕获(Alt+Tab、弹出模态窗、在别的窗口上松开按键),之后分隔线不再跟着没有按键的指针走。
- 键盘:`Left`/`Right` 步长 1,按住 Shift 步长 10,`Home`/`End` 归 0/100;基类逻辑使左键按下自动获得焦点,焦点环随 `ShowFocusCues` 绘制。
- 把手为 30px 圆形,填充 `AcrylicBackgroundFillDefault` 与父背景的混合色、1px `TextOnAccentPrimary` 描边,内嵌 `SymbolRegular.ChevronLeft24`/`ChevronRight24` 两个字形;分隔线为 2px `TextOnAccentPrimary`,画在裁剪之外。
- 分隔线与把手始终压在最上层;`CornerRadius` 只裁剪图片与衬色,不裁剪分隔线。
- 两张图可以都为 null:此时整块呈现 `ControlAltFillQuarternary` 混合衬色加一条分隔线,可当作纯滑条使用。
- 赋入与当前值相同(或钳制后相同)的值不会触发 `ValueChanged`;拖拽期间 `Value` 按 double 精度变化,事件频率与鼠标移动一致,处理程序里避免重活。
- `Enabled = false` 时叠加一层洗淡覆盖并忽略鼠标拖拽,但代码赋值与键盘步进仍然有效。
- 不接管两张图片的生命周期,赋入的 `Image` 由调用方释放。
- 继承 `FluentControlBase`:可聚焦,内部维护 `IsHovered`/`IsPressed`,句柄创建时订阅主题、Dispose 释放;无图区域的衬色取 `ControlAltFillQuarternary` 与父背景的混合色。
- 与下一节 `FluentPreviewSlider` 定义在同一源文件中,但职责不同:本控件是"双图 + 分屏对比",后者是"单图 + 拖动擦洗出帧预览"。
- 默认尺寸 320×200,构造时把光标预设为 `SizeWE`;本控件无公开业务方法,派生类可重写 `protected virtual OnValueChanged(EventArgs)`。
- 左右两个半区的矩形裁剪与圆角轮廓取交集后再切图,图片四角始终是圆润的,不会被方形的半区削成直角;`CornerRadius` 为 0 时才恢复成方角。

## FluentPreviewSlider

带预览的拖动进度条:上方呈现主图,底部一条进度轨道;拖动手柄时,手柄上方弹出一个不抢焦点的浮窗,显示当前值对应的画面帧。帧可来自 `FrameProvider` 委托,或把 `Image` 按横向等宽切帧当作"胶片带"。与 `FluentCompareSlider` 的区别:本控件只有一张图和一个数值,定位是视频定位/擦洗(scrubbing),不是两图对比。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Image | Image | null | 主图,绘制在轨道以上的区域;`FrameCount > 1` 时被解释为横向排列的等宽帧序列。 |
| FrameProvider | Func&lt;double, Image&gt; | null | "值 → 预览帧"委托,优先于 `FrameCount`;对设计器隐藏。 |
| FrameCount | int | 1 | 从 `Image` 横向切出的等宽帧数,钳制 ≥1;1 表示预览直接显示整图。 |
| Minimum / Maximum | double | 0 / 100 | 值域;任一改变都会把当前 `Value` 重新钳制回区间。 |
| Value | double | 0 | 当前值,赋值钳制到 [Minimum, Maximum];拖拽期间的改变会同步刷新预览浮窗。DefaultEvent 为 ValueChanged。 |
| PreviewWidth / PreviewHeight | int | 160 / 90 | 预览浮窗的客户区尺寸,下限分别钳制为 32 / 24。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| ValueChanged | `Value` 实际改变后触发(代码、拖拽、键盘皆算)。 |
| DragStarted | 左键按下立即进入拖拽并触发(无移动阈值)。 |
| DragCompleted | 拖拽结束、预览浮窗收起后触发:左键释放收尾,捕获被系统抢走时同样收起浮窗并触发一次。 |

### 示例

```csharp
var scrub = new FluentPreviewSlider
{
    Location = new Point(16, 16),
    Size = new Size(320, 200),
    Image = new Bitmap(@"Assets\filmstrip.png"), // 10 帧横向等宽排列
    FrameCount = 10,
    PreviewWidth = 160,
    PreviewHeight = 90
};
scrub.ValueChanged += (s, e) => Console.WriteLine("进度: {0:F1}", scrub.Value);

// 或用委托自行供帧
scrub.FrameProvider = value =>
{
    var bmp = new Bitmap(160, 90);
    using (Graphics g = Graphics.FromImage(bmp))
    {
        g.Clear(Color.Black);
        g.DrawString(value.ToString("F0"), SystemFonts.DefaultFont, Brushes.White, 4, 4);
    }
    return bmp;
};

Controls.Add(scrub);
```

### 备注

- 预览浮窗是内部 `FluentPopupForm`(`NoActivate = true`,不抢焦点),锚定在手柄正上方(底边比控件顶沿高 10px),水平方向钳制进所在屏幕工作区;上方放不下时翻到控件下沿。浮窗惰性创建,`Dispose` 时先收起再随控件释放。
- 帧来源优先级:`FrameProvider` > 把 `Image` 切成 `FrameCount` 等宽帧 > 整张 `Image`。所有权规则:控件只释放自己生成的帧——即 `FrameCount > 1` 时从 `Image` 切出的临时 `Bitmap`,浮窗换帧或拖拽结束时回收;`FrameProvider` 交回的帧一概不由控件释放,用完仍归调用方管理,因此可以放心返回自己还要继续用的缓存对象。
- 轨道几何固定:底部条带高 28px,轨道粗 4px、左右各内缩 9px,手柄直径 14px;主图绘制区为 `Height - 28`。呈现面圆角固定取 `FluentGraphics.ControlCornerRadius`(4),不可配置。
- 按下左键即把 `Value` 跳到按下位置并开始拖拽,不需要点中手柄;光标为 `Hand`。按下同时接管鼠标捕获,指针滑出控件甚至滑出窗口,拖拽也不会丢;正常松手与捕获被系统抢走(Alt+Tab、弹出模态窗、在别的窗口上松开按键)走同一条收尾路径——浮窗收起、`DragCompleted` 触发,不会留下悬着的预览浮窗。
- 键盘:`Left`/`Right` 步长为 (Maximum−Minimum)/100,`Home`/`End` 跳到端点。
- 不拥有 `Image`,赋入的图片由调用方释放;`Minimum > Maximum` 的退化区间会把 `Value` 钳到 `Minimum`。

## FluentCarousel

轮播:一次呈现一张幻灯片,圆点指示器与左右箭头叠绘在画面上,标题/副标题画在图片底部的渐隐带上,支持自动播放、悬停暂停与键盘步进。与 `FluentCoverFlow` 的区别:同一时刻只看到当前一张(过渡中两张并存),后者是多块并见的选取条带。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | FluentCarouselItemCollection | 空集合 | 按序排列的幻灯片;设计器按内容序列化;加入 null 项抛 ArgumentNullException。 |
| SelectedIndex | int | -1(首个条目加入后自动置 0) | 当前幻灯片;越界赋值(≥ 条目数)钳到末张,负值或空集合得 -1(无选中);代码赋值立即跳转、不做动画。DefaultProperty。 |
| Interval | int | 4000 | 自动播放时每张停留的毫秒数;赋值钳制 ≥200。 |
| TransitionDuration | int | 350 | 过渡动画毫秒数;0 表示立即切换;负值钳制为 0。 |
| Transition | FluentCarouselTransition | Slide | 切换效果。 |
| ImageFit | FluentCarouselImageFit | Zoom | 图片在幻灯片画框内的填充方式。 |
| AutoScroll | bool | true | 是否由内部 Timer 自动推进;仅当条目数 ≥ 2 时才会真正启动。 |
| PauseOnHover | bool | true | 指针悬停在控件上时暂停自动播放;过渡动画进行期间同样暂停计时。 |
| ShowIndicators | bool | true | 底部居中圆点指示器;点击圆点跳到对应张。 |
| ShowArrows | bool | true | 左右两侧 32px 箭头按钮,点击触发 Previous/Next。 |
| ShowCaptions | bool | true | 把当前张的 Title/Description 画在底部 62px 渐变带上。 |
| ItemCount | int | — | 只读;幻灯片数量。 |
| IsAnimating | bool | — | 只读;是否处于过渡动画中。 |

`FluentCarouselItem` 成员(集合项类型,`ExpandableObjectConverter`):

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Image | Image | null | 幻灯片图片;为 null 时画纯色占位块。 |
| Title | string | "" | 主标题,Subtitle 字号,赋 null 按空串。 |
| Description | string | "" | 副标题,Body 字号,赋 null 按空串。 |
| Tag | object | null | 随片携带的应用数据。 |

构造函数有 `()`、`(Image, string)`、`(Image, string, string)` 三个;集合另有 `Add(Image, string)` 便捷重载,返回新项索引。

`FluentCarouselTransition` 枚举:

| 成员 | 说明 |
| --- | --- |
| Slide | 新旧两张沿水平方向推入推出(默认)。 |
| Fade | 交叉淡入淡出。 |
| None | 立即切换,无动画。 |

`FluentCarouselImageFit` 枚举:

| 成员 | 说明 |
| --- | --- |
| Zoom | 等比放大铺满画框并裁掉溢出(aspect-fill)。 |
| Fit | 等比缩到完整落入画框,四周留白居中。 |
| Stretch | 直接拉伸充满画框,不保持比例。 |
| Center | 按图片原始尺寸居中绘制,不缩放。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| SelectedIndexChanged | DefaultEvent;可见幻灯片改变时触发,含集合增删引起的自动钳制/自动选中。 |
| ItemClicked | 左键点击不属于箭头、圆点的区域时触发;事件为 `EventHandler<MouseEventArgs>`,直接取本次点击的坐标。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| Next() / Previous() | 下一张/上一张,到头尾循环回绕;当前为 -1 时 `Next()` 进第 0 张、`Previous()` 进末张。 |

### 示例

```csharp
var carousel = new FluentCarousel
{
    Location = new Point(16, 16),
    Size = new Size(560, 260)
};
carousel.Items.Add(Image.FromFile(@"Assets\banner1.jpg"), "第一张横幅");
carousel.Items.Add(new FluentCarouselItem(new Bitmap(@"Assets\banner2.jpg"), "第二张横幅")
{
    Description = "图片默认等比裁切铺满"
});
carousel.Transition = FluentCarouselTransition.Fade;
carousel.Interval = 3000;
carousel.SelectedIndexChanged += (s, e) =>
    Console.WriteLine("当前张: " + carousel.SelectedIndex);

Controls.Add(carousel);
```

### 备注

- 自动播放由内部 `Timer` 驱动,须同时满足:`AutoScroll = true`、条目数 ≥ 2、控件 `Enabled`、句柄已创建、且不处于悬停暂停或动画中;其中任一条件变化(含进出悬停、Enabled 切换、选中改变)都会重建启停,不需要手动干预。
- 空控件加入第一张幻灯片会自动把 `SelectedIndex` 置 0 并触发 `SelectedIndexChanged`;删除条目使选中越界时自动钳回末张并触发事件;`Items.Clear()` 后回到 -1。给 `SelectedIndex` 赋负值同样落到 -1。
- 过渡动画以 15ms tick 推进,三次缓出(cubic ease-out),按 `DateTime.UtcNow` 的耗时对齐进度,掉帧不会拖长动画;`TransitionDuration = 0` 或 `Transition = None` 时完全跳过动画计时器。
- 代码赋值 `SelectedIndex` 是瞬移(不播动画);`Next()`/`Previous()`/点击圆点才走动画。
- 几何尺寸均以 96 DIP 为基准经 `Scale()` 按 DPI 换算:箭头 32px 见方、边距 10px,圆点 7px、间隔 6px、距底边 12px,说明带高 62px;圆点命中区每边额外外扩 4px。
- 控件可聚焦(Tab 停靠),`Left`/`Right` 键步进;指针悬停到箭头或圆点上光标变为 `Hand`。
- 控件不拥有幻灯片图片:移除条目或清空集合后,赋入的 `Image` 仍需调用方自行释放。
- 自动播放的定时器在每次切换动画收尾时重新武装,间隔从动画结束那一刻重新起算,不会播完第一张就永久停住;`AutoScroll` 在句柄建立之前设好也会在句柄创建时自动起播,控件隐藏期间计时停止、重新可见后恢复。
- 改幻灯片对象的 `Image`/`Title`/`Description` 会立刻重绘轮播:条目持有宿主控件引用,不必再重排一次集合来逼刷新;`Tag` 不参与绘制,赋它不会触发重绘。

## FluentCoverFlow

封面流:横向条带里一次可见多块瓦片,聚焦瓦片全尺寸居中,相邻瓦片按距离几何级缩放并剪切倾斜让出中线,聚焦块戴 2px 高亮边框;可用方向键、滚轮、点击邻块或直接拖拽条带来改变选中。与 `FluentCarousel` 的区别:纯选取式呈现,没有自动播放。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | FluentCoverItemCollection | 空集合 | 按序排列的瓦片;与 `FluentCoverView` 共用条目类型。 |
| SelectedIndex | int | -1(首个条目加入后自动置 0) | 居中瓦片;负值或空集合得 -1,越界钳到末块;赋值带动画过渡(与 `FluentCarousel` 的瞬移不同)。DefaultProperty。 |
| ItemSize | Size | 150×112 | 聚焦瓦片尺寸,邻块由它按比例缩放;宽高分别钳制 ≥8。 |
| Overlap | int | 55 | 百分比而非像素:邻块向中线推进的步距 = `ItemSize.Width × Overlap/100 × 邻居缩放系数`;钳制 6–100。详见备注。 |
| NeighbourScale | int | 72 | 紧邻瓦片相对聚焦瓦片的尺寸百分比,随距离几何级衰减(距离 2 为平方);钳制 40–100。 |
| Perspective | int | 40 | 邻块倾斜程度,占瓦片高度的百分比;钳制 0–100;聚焦块不倾斜。 |
| ShowLabels | bool | true | 是否在瓦片下方绘制 `Label`;开启时控件底部预留 22px 标签行。 |
| ItemCount | int | — | 只读;瓦片数量。 |
| SelectedItem | FluentCoverItem | — | 只读;聚焦瓦片,条带为空时为 null。 |

`FluentCoverItem` 成员(`FluentCoverFlow` 与 `FluentCoverView` 共用):

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Image | Image | null | 瓦片正面;为 null 时是一块纯色圆角面板。 |
| Label | string | "" | 画在瓦片下方的一行文字,赋 null 按空串。 |
| Description | string | "" | 第二行文字,仅 `FluentCoverView` 绘制。 |
| Tag | object | null | 随块携带的应用数据。 |

构造函数有 `()`、`(Image, string)`、`(Image, string, string)` 三个;集合另有 `Add(Image, string)` 重载返回新项索引,加入 null 抛 ArgumentNullException。

### 事件

| 事件 | 说明 |
| --- | --- |
| SelectedIndexChanged | DefaultEvent;聚焦瓦片改变,含集合增删引起的自动调整。 |
| ItemClicked | 非拖拽的按下在瓦片上释放时触发:先把该块置为选中再触发;参数为 EventArgs.Empty。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| SelectNext() / SelectPrevious() | 聚焦下一块/上一块;到头尾钳制不回绕(与 `FluentCarousel.Next()` 的回绕语义不同);当前无选中时 `SelectNext()` 进第 0 块、`SelectPrevious()` 进末块。 |

### 示例

```csharp
var flow = new FluentCoverFlow
{
    Location = new Point(16, 16),
    Size = new Size(520, 220)
};
string[] covers = { "album1.jpg", "album2.jpg", "album3.jpg", "album4.jpg", "album5.jpg" };
foreach (string file in covers)
{
    flow.Items.Add(Image.FromFile(@"Assets\" + file), Path.GetFileNameWithoutExtension(file));
}
flow.ItemSize = new Size(180, 134);
flow.Overlap = 75;   // 步距 = 180 × 0.75 = 135px,标题基本不会被截断
flow.SelectedIndex = 1;
flow.ItemClicked += (s, e) => Console.WriteLine("选中: " + flow.SelectedItem.Label);

Controls.Add(flow);
```

### 备注

- `Overlap` 是百分比而非像素,这是最常见的误配点:每条标题的可用宽度被限制为"该块与邻块的步距"(下限 28 DIP),步距小于标题宽度时库里按步距限宽并以省略号截断。默认 `ItemSize` 宽 150 且 `Overlap` 55 时步距仅约 82px,稍长的标题就会被截断;保持默认瓦片宽时建议 `Overlap` 至少 70,或加大 `ItemSize.Width`。
- 条带动画为 15ms tick、固定 260ms、三次缓出;控件没有任何自动播放定时器。拖拽会立即停掉动画计时器,松手吸附到最近一块。
- 只绘制聚焦块及其左右各 5 块,由远及近绘制保证聚焦块压在最上层;聚焦块有 2px `AccentFillDefault` 边框、画面内缩 2px,邻块按距离衰减半透明遮罩并画暗色描边。
- 倾斜不是真 3D 变换:GDI+ 只支持仿射矩阵,实现为纵向剪切加远边收拢,`Perspective` 决定剪切量。
- 滚轮向下前进、向上后退;左键在条带上拖动超过 6px 进入拖拽模式(因此单击选块与拖拽不冲突),拖拽按步距映射位移,松手吸附。条带可以甩出面板边界,所以按下即接管鼠标捕获:指针滑出控件甚至窗口,释放消息仍回到本控件;若捕获被系统抢走(Alt+Tab、弹出模态窗),拖拽同样干净收束——吸附到最近一块,不会留下半偏的条带继续跟随指针。
- 键盘:`Left`/`Right` 步进,`Home`/`End` 跳首末。控件可聚焦。
- 不拥有瓦片图片,调用方负责释放;默认尺寸 520×220。
- 点击命中测试与绘制用的是同一套几何:步距同样随瓦片缩放逐级收缩,点在哪块可见瓦片上就选中哪块;落在收缩留下的空隙上则什么都不改变。

## FluentCoverView

封面墙:瓦片以等大尺寸换行排成网格,标题/副标题在每块底部说明区,聚焦块戴 2px 高亮边框;内容放不下视口时滚轮逐行滚动并在右侧画一条细滚动条。与 `FluentCoverFlow` 的区别:没有缩放与倾斜,适合密集库浏览。条目类型 `FluentCoverItem` 与封面流共用(成员表见上节)。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Items | FluentCoverItemCollection | 空集合 | 按序排列的瓦片。 |
| SelectedIndex | int | -1(首个条目加入后自动置 0) | 聚焦瓦片;负值或空集合得 -1,越界钳到末块;赋值自动滚动使该块完整进入视口。DefaultProperty。 |
| ItemSize | Size | 140×116 | 单块尺寸,含说明区:底部固定预留 34px 给标题/副标题,画面高为 `Height - 34`;宽高分别钳制 ≥24。 |
| Gap | int | 8 | 瓦片横竖向间距,同一取值;负值钳制为 0。 |
| Columns | int | 0 | 每行块数;0 表示按控件宽度自动计算,随尺寸变化。 |
| ShowDescription | bool | true | 是否在 Label 之下再画一行 `Description`。 |
| ItemCount | int | — | 只读;瓦片数量。 |
| SelectedItem | FluentCoverItem | — | 只读;聚焦瓦片,画廊为空时为 null。 |
| RowCount | int | — | 只读;按当前宽度所需行数。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| SelectedIndexChanged | DefaultEvent;聚焦瓦片改变,含集合增删引起的自动调整。 |
| ItemClicked | 左键按下命中瓦片时触发:先把该块置为选中再触发;参数为 EventArgs.Empty。 |

### 示例

```csharp
var view = new FluentCoverView
{
    Location = new Point(16, 16),
    Size = new Size(480, 320),
    Columns = 3,
    ItemSize = new Size(140, 116),
    Gap = 10
};
for (int i = 1; i <= 9; i++)
{
    view.Items.Add(new FluentCoverItem(new Bitmap(@"Assets\thumb" + i + ".jpg"), "条目标题 " + i)
    {
        Description = "副标题 " + i
    });
}
view.SelectedIndexChanged += (s, e) => Console.WriteLine("选中索引: " + view.SelectedIndex);

Controls.Add(view);
```

### 备注

- 没有自动播放,也没有动画定时器:选择、滚轮、尺寸变化都同步重绘;行列布局在每次绘制、命中测试与滚动时按当前宽度重排。
- 滚轮每格(delta/120)滚动一整行(行高 + 间距);滚动偏移钳制在 [0, 内容高 − 视口高]。右侧 6px 圆角滚动块仅在内容超出视口时出现(块长下限 28px),纯指示、不可点按拖拽。
- `ItemSize` 含说明区:标题与副标题各占一行、单行截断加省略号;把高度配得过小时画面区被挤压(下限 1px),建议高度不低于约 90。
- 瓦片画面按 aspect-fill 裁切绘制;聚焦块 2px `AccentFillDefault` 边框;悬停块背景提亮并画 1px `ControlStrokeDefault` 描边、光标变 `Hand`。
- 键盘:`Left`/`Right` 步进 ±1,`Up`/`Down` 按当前列数跨行,`Home`/`End` 跳首末;控件可聚焦,获得焦点时在选中块上画焦点环。
- 布局考虑 `Padding`:`Padding.Left/Top` 决定网格原点,视口按 `ClientSize` 扣除内边距计算;右侧滚动块则紧贴控件右沿(内缩 2px),不随 `Padding` 移动。
- 点击空白处不改变选中;只有命中瓦片矩形才会触发选择与 `ItemClicked`,命中区以最近一次重排的块矩形为准。
- 首个条目加入自动选中 0,删除越界自动钳回末块并触发 `SelectedIndexChanged`;控件不拥有瓦片图片,调用方负责释放。
- 默认尺寸 480×320。
- 不足一格(delta 小于 120)的滚轮增量按一格处理:触控板的轻推同样滚动一整行,不会被整除直接吞掉。
- 封面条目的绘制字段(图片、标题、描述)一改就重绘宿主:条目与轮播共用同一套宿主引用机制,不需要重新赋 `Items`。

## FluentCodeBlock

继承 `FluentRichTextBox` 的只读、可选中、主题感知代码呈现控件:内置针对 XAML 与 C# 的正则着色器(注释/字符串/数字/关键字、标签/特性/实体分色),深浅主题各有一套颜色,并提供一键复制源码到剪贴板的方法。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Code | string | "" | 要显示的源码(即内部 Text 的包装);赋值自动重新着色。DefaultProperty,支持本地化。 |
| Language | SyntaxLanguage | SyntaxLanguage.Autodetect | 着色语言:`Autodetect`、`Xaml`、`CSharp`、`Plain`;切换立即重新着色。 |
| Text | string | — | 基类文本属性,对设计器隐藏(Browsable=false,不序列化);运行时读写仍有效,着色请用 Code。 |

`SyntaxLanguage` 枚举成员:`Autodetect`、`Xaml`、`CSharp`、`Plain`。继承自 FluentRichTextBox 的行为属性在构造时预设为 `ReadOnly = true`、`WordWrap = false`、`DetectUrls = false`,默认尺寸 420×180。

### 示例

```csharp
var block = new FluentCodeBlock
{
    Location = new Point(16, 16),
    Size = new Size(420, 180)
};
block.Language = SyntaxLanguage.CSharp;
block.Code = "public sealed class Greeter\n{\n    public string Hello => \"world\"; // 注释\n}";

var xaml = new FluentCodeBlock
{
    Location = new Point(16, 208),
    Size = new Size(420, 140),
    Language = SyntaxLanguage.Xaml,
    Code = "<ContentDialog Title=\"提示\" PrimaryButtonText=\"OK\" />"
};

var copy = new FluentButton { Text = "复制源码", AutoSize = true, Location = new Point(16, 356) };
copy.Click += (s, e) => block.CopySourceToClipboard();

Controls.Add(block);
Controls.Add(xaml);
Controls.Add(copy);
```

### 备注

- 自动检测规则:源码 `TrimStart()` 后以 `<` 开头判为 XAML,否则按 C# 处理;文本为 null 时按 XAML。`Plain` 完全不着色,仅使用默认文字色。
- 着色基于正则匹配(关键字表为约 80 个 C# 关键字),是纯呈现层着色,不是完整解析器;重叠匹配以后者覆盖前者。
- 默认正文颜色随主题切换:深色主题用 Aqua(#9CDCFE),浅色主题用 CornflowerBlue(#6495ED);注释、字符串、关键字、标签、特性、数字各有独立的深/浅配色。
- 字体在首次创建时探测系统已安装字体,优先 Fira Code / Cascadia Code / JetBrains Mono,其次 Consolas,最后 Courier New(10 磅),结果进程内缓存;显式改 `Font` 可覆盖。
- 着色在文本变化、语言切换和主题切换时自动重跑,内部用防重入标志避免递归;句柄未创建时跳过。
- 只读通过基类 `ReadOnly` 实现:仍可框选、Ctrl+C 复制;`CopySourceToClipboard()` 复制的是未着色纯文本源码。
- 其余行为(DPI、圆角外壳、焦点强调条、主题订阅与释放)与 FluentRichTextBox 相同,见下一节。
- 等宽字体由整个进程共用一份:第一次创建时探测出的 `FontFamily` 与 `Font` 属于库,各实例只引用不复制、也不负责释放,满页代码块不会成对占用 GDI 句柄;`Dispose` 其中一个不影响其余块继续用同一份字体,显式赋 `Font` 时那份字体仍归调用方。

## FluentRichTextBox

基于原生 `RichTextBox` 编辑引擎的 Fluent 富文本控件:外壳自绘圆角背景、悬停/禁用填充与焦点态 2px 强调色底边,内嵌无边框编辑区;`IsTextSelectionEnabled` 置 false 时彻底禁止用户框选(拖拽、双击取词、Shift 扩展、Ctrl+A 均被拦截),编辑与光标定位不受影响。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| IsTextSelectionEnabled | bool | true | 用户选择模式:false 时禁止一切用户选择操作并收起现有选区;与 ReadOnly 相互独立。 |
| ReadOnly | bool | false | 只读;置 true 后禁止编辑,仍保留框选与复制。 |
| WordWrap | bool | true | 是否自动换行,直通内部 RichTextBox。 |
| DetectUrls | bool | false | 是否自动把 URL 识别为链接,直通内部控件。 |
| MaxLength | int | 0 | 最大字符数,0 表示不限制,直通内部控件。 |
| Text | string | "" | 纯文本内容;赋 null 按空字符串处理。DefaultEvent 为 TextChanged。 |
| Rtf | string | — | RTF 内容读写,对设计器隐藏;可整体替换富文本。 |
| SelectedText / SelectedRtf | string | — | 选区文本/RTF,读写均对设计器隐藏。 |
| SelectionStart / SelectionLength | int | — | 选区位置与长度,对设计器隐藏。 |
| SelectionFontValue / SelectionColorValue | Font / Color | — | 对选区应用字体/颜色的包装属性,对设计器隐藏。 |
| InnerRichTextBox | RichTextBox | 内部实例 | 只读,暴露内嵌原生控件以使用其余 RichTextBox API;对设计器隐藏。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| LinkClicked | 点击 `DetectUrls` 或 RTF 链接时触发,转发自内部控件,参数为 LinkClickedEventArgs。 |
| TextChanged | 继承自 Control;内部编辑区文本变化时触发。 |

### 示例

```csharp
var editor = new FluentRichTextBox
{
    Location = new Point(16, 16),
    Size = new Size(320, 150),
    DetectUrls = true
};
editor.Text = "访问 https://example.com 了解更多。";
editor.LinkClicked += (s, e) => MessageBox.Show(e.LinkText);

// 只读呈现:可选可复制、不可编辑
var viewer = new FluentRichTextBox
{
    Location = new Point(16, 180),
    Size = new Size(320, 100),
    ReadOnly = true
};
viewer.AppendText("第一段\n");
viewer.AppendText("第二段\n");
viewer.SelectAll();

// 用 RTF 直接加载富文本
viewer.Rtf = @"{\rtf1\ansi 这是{\b 加粗}文本}";

Controls.Add(editor);
Controls.Add(viewer);
```

### 备注

- 除属性外还提供公开方法:`Select(int start, int length)`、`SelectAll()`、`Clear()`、`AppendText(string text)`;`Focus()` 被重写为直接把焦点转给内部编辑区。
- 默认尺寸 280×150,`MinimumSize` 为 60×34;外壳圆角使用 `FluentGraphics.ControlCornerRadius`,内嵌编辑区四周内缩 2px。
- 外壳填充按状态分层混合到父容器背景上:禁用 → `ControlFillDisabled`,获得焦点 → `ControlFillInputActive`,悬停 → `ControlFillSecondary`,常态 → `ControlFillDefault`;焦点且启用时底部再画 2px 强调色圆角裁剪条。
- 控件本体 `TabStop = false`,焦点由内部编辑区承载(内部 `TabStop = true`);点击外壳任意处即把焦点转给编辑区。
- CreateParams 追加 WS_CLIPCHILDREN,配合全窗体双缓冲自绘,避免外壳与子窗口互相撕裂。
- 内部编辑区的非客户区滚动条由 `FluentNcScrollBar` 在 WM_NCPAINT 中重绘为 Fluent 样式,主题切换时调用 `FluentNcScrollBar.Redraw` 刷新。
- 选择闸门按消息逐条过滤,只从 `WParam.ToInt64() & 0xFFFF` 取键码/鼠标状态位;x64 下 `WM_MOUSEACTIVATE`、`WM_CTLCOLOR*` 等消息的 wParam 是指针,直接 `ToInt32()` 会抛 `System.OverflowException`(1.4.1 修复)。
- `Font` 变化自动同步到内部控件,`Enabled` 变化同步只读文字色 `Palette.TextFillDisabled`;主题订阅在句柄创建时建立、Dispose 时释放。
- FluentCodeBlock 继承本控件并重写 Text 序列化、默认 WordWrap/DetectUrls 等,勿在 CodeBlock 上直接改这些预设。

## FluentScrollBar

细长 Fluent 滚动条(14 DIP 轨道):圆角滑块悬停加粗、方向箭头按钮悬停淡入,支持拖动、翻页点击、连按重复与滚轮;开启 `Dynamic` 后变为自动隐藏变体——静止超时后淡出、交互时淡入。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Orientation | Orientation | Vertical | 方向;切换时自动交换宽/高。 |
| Dynamic | bool | false | 自动隐藏模式:未悬停且无交互时全透明,交互时淡入,静止 Timeout 毫秒后淡出。 |
| Timeout | int | 1000 | 动态模式下淡出前的静止毫秒数;负值钳制为 0,实际定时器下限 50ms。 |
| Minimum | int | 0 | 最小值;若大于 Maximum 会连带抬升 Maximum。 |
| Maximum | int | 100 | 最大值;若小于 Minimum 会连带压低 Minimum。 |
| Value | int | 0 | 当前值;实际可用上限为 `Maximum - LargeChange + 1`,赋值自动钳制。带 Int32Converter。 |
| SmallChange | int | 1 | 单步量(箭头按钮/滚轮基数);最小钳制为 1。 |
| LargeChange | int | 10 | 翻页量,同时决定滑块长度比例;最小钳制为 1。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| ValueChanged | Value 因任意途径(代码赋值、拖动、滚轮、按钮、翻页)实际改变时触发。 |
| Scroll | DefaultEvent;携带 ScrollEventArgs,拖动中为 ThumbTrack、松手为 EndScroll,滚轮为 SmallIncrement/SmallDecrement,翻页为 LargeIncrement/LargeDecrement/ThumbPosition,箭头为 Small*。 |

### 示例

```csharp
var bar = new FluentScrollBar
{
    Location = new Point(240, 16),
    Size = new Size(14, 180),
    Minimum = 0,
    Maximum = 1000,
    SmallChange = 20,
    LargeChange = 100
};
var readout = new FluentLabel { Text = "Value: 0", AutoSize = true, Location = new Point(16, 16) };
bar.ValueChanged += (s, e) => readout.Text = "Value: " + bar.Value;

// 横向 + 自动隐藏
var hbar = new FluentScrollBar
{
    Orientation = Orientation.Horizontal,
    Location = new Point(16, 210),
    Size = new Size(240, 14),
    Dynamic = true,
    Timeout = 1500
};

Controls.Add(bar);
Controls.Add(hbar);
Controls.Add(readout);
```

### 备注

- 默认尺寸 14×100,`BackColor` 预设透明;构造时关闭 `Selectable` 样式且 `TabStop = false`,不提供键盘操作,纯鼠标交互。
- 全部几何尺寸(12px 箭头按钮、12px 轨道胶囊、6px/悬停 8px 滑块厚度、最小 24px 滑块长度)均以 96 DIP 为基准经 `Scale()` 按控件 DPI 换算。
- 悬停或拖动时:滑块加厚换色,两端箭头按钮( Chevron 字形)淡入显示;平时只显示胶囊轨道与滑块。
- 按住箭头按钮以 100ms 间隔连发单步;按下即接管鼠标捕获,指针滑出滚动条连发也照常继续,直到 `MouseUp` 或捕获被系统抢走(Alt+Tab、弹出模态窗、在别的窗口上松开按键)才停止重复,不会留下永不停歇的自动步进。拖动滑块同理:两条路径都会干净结束并发出 `EndScroll`。
- 滚轮每格(120 delta)移动 `SmallChange × 3`,多格滚轮按格数放大。
- 动态模式由三个惰性 Timer 协作:16ms 淡入淡出(每帧 alpha 步进 26)、静止隐藏计时(≥50ms);Dispose 时三个定时器全部释放。
- 滑块位置线性映射自 `[Minimum, Maximum - LargeChange + 1]`;区间退化(最大值 ≤ 最小值)时固定停靠在轨道起点。
- 范围收窄(改 `Minimum`/`Maximum` 或调大 `LargeChange`)把 `Value` 夹回区间时,夹取按写 `Value` 属性完成,宿主一定会收到 `ValueChanged`,不会停留在已被越出的旧位置上。

## FluentToolStrip

继承原生 `ToolStrip` 的主题化工具栏:按钮、切换按钮、下拉、分隔线、溢出等全部保留标准 ToolStrip 项模型,外观由内置 Fluent 渲染器接管(平面底色、悬停/按下高亮、底部分隔线)。

### 属性

本控件不新增公开属性,以下继承属性在构造时被预设:

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Dock | DockStyle | Top | 预设停靠顶部,可改。 |
| AutoSize | bool | true | 预设自适应高度。 |
| ImageScalingSize | Size | 16×16 | 预设图标尺寸,与 FluentIcon 体系一致。 |
| GripStyle | ToolStripGripStyle | Hidden | 预设隐藏拖动把手。 |
| Padding | Padding | 6,3,6,3 | 预设内边距。 |
| Renderer | ToolStripRenderer | 内置 Fluent 渲染器 | 构造时替换为 Fluent 渲染器(继承 ToolStripProfessionalRenderer 与统一色表,RoundedEdges=false);对设计器隐藏。 |

### 示例

```csharp
var strip = new FluentToolStrip();

var bold = new ToolStripButton("加粗") { DisplayStyle = ToolStripItemDisplayStyle.Text };
var italic = new ToolStripButton("斜体") { DisplayStyle = ToolStripItemDisplayStyle.Text };
var undo = new ToolStripButton("撤销", SystemIcons.Application.ToBitmap())
{
    DisplayStyle = ToolStripItemDisplayStyle.ImageAndText
};

var zoom = new ToolStripDropDownButton("缩放", new[]
{
    (ToolStripItem)new ToolStripButton("50%") { DisplayStyle = ToolStripItemDisplayStyle.Text },
    new ToolStripButton("100%") { DisplayStyle = ToolStripItemDisplayStyle.Text },
    new ToolStripButton("200%") { DisplayStyle = ToolStripItemDisplayStyle.Text }
});

strip.Items.AddRange(new ToolStripItem[] { bold, italic, undo, new ToolStripSeparator(), zoom });
bold.Click += (s, e) => Console.WriteLine("bold");

// 放入表单(可先包一层 ToolStripContainer,或直接 Dock)
Controls.Add(strip);
```

### 备注

- 停靠在表单上的工具栏绘制自身混合后的 `ControlFillDefault` 底色,并在水平模式下沿底边画 1px `DividerStrokeDefault` 分隔线;弹出子菜单则沿用 FluentMenu 体系的弹出面渲染。
- 主题订阅在 `OnHandleCreated` 时建立;`OnParentChanged` 和 `OnItemAdded` 都会重新应用配色,新加项自动获得前景色;Dispose 释放订阅。
- 前景色统一取 `Palette.TextFillPrimary`,并逐项写入每个 `ToolStripItem.ForeColor`;项的选中/按下高亮由渲染器基于 `SubtleFillSecondary/SubtleTertiary` 与当前表面混合绘制。
- 标准功能(Overflow 溢出按钮、快捷键 Mnemonic、ImageList、布局方向)不受影响,按原生 ToolStrip 语义工作。
- 与其他 ToolStrip 家族一样支持放入 `ToolStripContainer` 或直接 `Controls.Add`;设计器中是工具箱可见控件(ToolboxItem=true)。

## FluentNotifyIcon

托盘(通知区域)图标组件:继承 `Component` 而非 Control,放在组件栏里使用,封装 Shell 托盘的图标、提示文字、右键上下文菜单、气泡提示,以及按鼠标键路由的点击事件。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| TooltipText | string | "" | 悬停提示;超过 63 字符自动截断(Shell 限制),支持本地化。 |
| Icon | Icon | null | 托盘图标;赋 null 时只显示提示文字。 |
| Menu | FluentContextMenuStrip | null | 右键菜单;任何 ContextMenuStrip 均可用,但 FluentContextMenuStrip 保持主题外观。 |
| FocusOnLeftClick | bool | true | 左键单击时自动恢复并激活第一个打开的窗体(跳过通知宿主窗)。 |
| MenuOnRightClick | bool | true | 右键是否弹出 Menu;切换即时挂接/摘除 ContextMenuStrip。 |
| BalloonTimeout | TimeSpan | 00:00:03 | 气泡停留时长;不带时长参数的重载 `ShowBalloonTip(title, message, icon)` 取此值,显式传入 `TimeSpan` 的重载不受影响。 |
| Visible | bool | false | 是否在托盘中显示;与 Register/Unregister 等价。 |
| IsRegistered | bool | — | 只读,当前是否已注册显示;对设计器隐藏。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| Register() | 把图标加入托盘(Visible = true)。 |
| Unregister() | 从托盘移除(Visible = false)。 |
| SetIcon(Bitmap bitmap) | 便捷方法:由位图构建 Icon 并赋值;会销毁上一次由本方法创建的图标及其非托管句柄,通过 `Icon` 属性传入的图标不受影响。bitmap 为 null 时清空图标。 |
| ShowBalloonTip(TimeSpan timeout) | 显示空白气泡。 |
| ShowBalloonTip(string title, string message, ToolTipIcon icon = Info) | 显示带标题/内容/图标的气泡提示,停留时长取 `BalloonTimeout`(默认 3 秒)。 |
| ShowBalloonTip(TimeSpan timeout, string title, string message, ToolTipIcon icon = Info) | 显示带标题/内容/图标的系统气泡提示,停留时长用调用时传入的 `timeout`。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| LeftClick / LeftDoubleClick | 左键单击/双击(委托类型 RoutedNotifyIconEventHandler);单击默认附带主窗恢复激活。 |
| RightClick / RightDoubleClick | 右键单击/双击;右键同时按 MenuOnRightClick 弹出菜单。 |
| MiddleClick / MiddleDoubleClick | 中键单击/双击。 |
| BalloonTipShown / BalloonTipClosed / BalloonTipClicked | 气泡显示、关闭、被点击,转发自底层 NotifyIcon。 |

### 示例

```csharp
// 通常声明为窗体字段,并手动加入 components 容器以获得自动 Dispose
var tray = new FluentNotifyIcon
{
    TooltipText = "WinformUi 示例程序",
    Icon = SystemIcons.Application,
    FocusOnLeftClick = true
};

var menu = new FluentContextMenuStrip();
menu.Items.Add("退出", null, (s, e) => Application.Exit());
tray.Menu = menu;

components.Add(tray); // 交给容器自动 Dispose

tray.LeftDoubleClick += (s, e) => Console.WriteLine("双击托盘图标");
tray.ShowBalloonTip("提示", "程序已在后台运行"); // 停留时长取 BalloonTimeout,默认 3 秒
tray.ShowBalloonTip(TimeSpan.FromSeconds(5), "提示", "程序已在后台运行", ToolTipIcon.Info);
tray.Register();
```

### 备注

- 作为 Component 不会随窗体自动释放:本类只有无参构造,请像上例那样声明字段并 `components.Add(tray)`,或手动 `Dispose`;Dispose 时自动隐藏图标(Visible = false)并释放内部 NotifyIcon。
- `SetIcon` 用 `Icon.FromHandle(bitmap.GetHicon())` 构建图标,因此也由它负责回收:再次调用 `SetIcon`、改赋 `Icon` 属性或 `Dispose` 时,上一次创建的图标连同那个非托管句柄一起销毁,反复换图不会逐个积压 HICON。通过 `Icon` 属性自行传入的图标始终归调用方所有,控件不会释放;传入的 `Bitmap` 同样请自行管理生命周期。
- 左键恢复主窗逻辑:遍历 `Application.OpenForms`,跳过未创建句柄的窗体和 `FluentToastHost`,将第一个命中的窗体从最小化还原并 Activate,只处理一个窗体。
- `TooltipText` 写入前统一截断到 63 字符,读回的始终是完整原值。
- 事件委托 `RoutedNotifyIconEventHandler(object sender, EventArgs e)` 不区分鼠标坐标,只按鼠标键路由。
- `ShowBalloonTip` 共三个重载:显式传入 `TimeSpan` 的两个用调用时给出的时长;`ShowBalloonTip(title, message, icon = Info)` 用 `BalloonTimeout`(默认 3 秒)作为停留时长。
- 默认不可见(`Visible = false`),必须显式 `Register()` 或设置 `Visible = true` 才出现在托盘。
- 更换托盘图标走“先挂新、再弃旧”:新图标先交给托盘,随后才销毁控件自己建的那份句柄,替换过程不会中途回落到系统默认图标;`Dispose` 同样先 `Visible = false` 把图标摘下再清理句柄,退出时不会闪出一个陌生图标。

## FluentToast

应用内浮动通知:`FluentToast` 本身是纯数据+展示的 sealed 辅助类(不是 Control),`Show()` 后由内部 `FluentToastHost`(无边框顶层窗体)承载卡片,从主屏工作区右上角滑入堆叠,悬停暂停计时,超时后淡出关闭。

### 属性(FluentToast)

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Title | string | null | 标题;与 Message 同时非空时卡片为双行高(74 DIP),单行高 50 DIP。 |
| Message | string | null | 正文字符串。 |
| Severity | InfoBarSeverity | InfoBarSeverity.Informational | 严重级别,决定图标、圆点颜色与背景:`Informational`、`Success`、`Warning`、`Error`。 |
| Duration | TimeSpan | 00:00:04 | 自动消失前的停留时长;实际下限 500ms;悬停期间计时暂停。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| Show() | 实例方法:显示本条通知,返回宿主窗口 FluentToastHost(可用于高级处理,如提前关闭)。 |
| static Show(string title, string message, InfoBarSeverity severity = Informational, TimeSpan? duration = null) | 静态快捷方法:一条语句构造并显示,返回宿主 FluentToastHost。 |

### 示例

```csharp
// 静态快捷方式
FluentToast.Show("已保存", "所有更改都已写入磁盘。", InfoBarSeverity.Success);

// 实例方式:自定义时长与级别
var toast = new FluentToast
{
    Title = "磁盘空间不足",
    Message = "还剩 120 MB,建议清理后继续。",
    Severity = InfoBarSeverity.Warning,
    Duration = TimeSpan.FromSeconds(8)
};
toast.Show();

// 错误级 + 拿到宿主窗
FluentToastHost host = FluentToast.Show("操作失败", "无法连接到服务器。", InfoBarSeverity.Error);
```

### 备注

- 宿主 `FluentToastHost` 是无边框、`TopMost`、不进任务栏的透明启动窗体(`ShowWithoutActivation`,不抢焦点),8 DIP 圆角裁剪,1px `CardStrokeDefaultSolid` 描边;宽 340 DIP,高随标题/正文有无取 74 或 50 DIP,全部按 DPI 缩放。
- 位置固定在主显示器工作区右上角:最新一条贴着角落,其余向上堆叠,间距 12 DIP;新通知插到最前,任一关闭后其余自动重新布局。屏幕高度装不下整摞时,放不进去的最旧几条直接关掉,而不是排到工作区外看不见。
- 淡入以每 30ms 提升 0.15 不透明度直到 1,达到完全不透明后该计时器自行停止,直到退场开始才再启动;关闭(超时或点 ×)后每 30ms 降 0.1 淡出,归零时从管理器移除并 Close。
- 悬停整个卡片会暂停自动关闭计时,移开只把悬停之前剩下的那段时间继续走完——反复划过不会把一条通知永远留在屏幕上;右上 22×22 DIP 关闭按钮带悬停高亮,点击立即进入淡出。
- 严重级别配色来自调色板:Informational → SystemFillAttention 系,Success → SystemFillSuccess 系,Warning → SystemFillCaution 系,Error → SystemFillCritical 系;Warning 在浅色主题下字形改用深红以保证对比度。
- 文本超宽自动按行截断加省略号(LineLimit + EllipsisCharacter);仅当标题与正文都非空时才双行排版,否则单行。
- 主题切换通过主题订阅即时重绘;Dispose 时释放自动关闭计时器、淡出计时器与订阅。
- 句柄重建是幂等的:主题订阅与淡入/自动关闭两个计时器只在尚不存在时创建,窗体句柄被重建不会叠出第二份订阅或第二对计时器——否则淡出与关闭都会按双倍速进行。宿主窗口也可以被调用方直接 `Dispose`:管理器把它从堆叠列表摘掉并重新排版,而不是继续持有一个已释放的窗体。
- `FluentNotifyIcon` 恢复主窗时会把 Toast 宿主窗排除在候选之外,避免"激活"了一个通知窗。

## FluentChatBubble

聊天气泡:把头像圆盘、可选昵称行、可选图片和自动换行的文本包进一个一角削平的圆角气泡,可选一条指向头像方向的三角尾巴。控件 `AutoSize`,宽高随内容自动伸缩;多条气泡纵向排布即成聊天记录,左右对齐交给容器或手工 `Location`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Text | string | "Message" | 消息正文,按 `MaxContentWidth` 断词换行。DefaultProperty。 |
| Header | string | "" | 气泡内容顶部的小字(通常是昵称);赋 null 按空串。 |
| Image | Image | null | 气泡内图片,排在文字上方;等比钳制进 `MaxContentWidth` 范围。 |
| Placement | FluentChatPlacement | Left | 气泡朝向,决定头像所在侧、削角位置与尾巴方向。 |
| ShowAvatar | bool | true | 是否绘制 32px 头像圆盘。 |
| AvatarGlyph | SymbolRegular | SymbolRegular.Person24 | 头像盘中心的符号;`Empty` 只留色盘。 |
| ShowTail | bool | false | 是否绘制指向头像的三角尾巴(96 DIP 基准下宽 7、高 12)。 |
| UseAccent | bool | true | 右侧(本地)气泡是否用主色填充与反色文字;对 `Left` 朝向无影响。 |
| MaxContentWidth | int | 320 | 正文换行前的最大内容宽,设备无关像素;赋值钳制 ≥80。 |

`FluentChatPlacement` 枚举:

| 成员 | 说明 |
| --- | --- |
| Left | 对方消息:头像在左、中性底色气泡,左下角削平,尾巴朝左。 |
| Right | 本地用户消息:头像在右、主色填充气泡,右下角削平,尾巴朝右。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| SizeToContent() | 按当前内容重算尺寸并赋给 `Size`;各内容属性 setter 已自动调用,仅当绕开这些入口改外观(如直接换 `Font`)后需要手动调一次。 |
| GetPreferredSize(Size) | 重写为返回测量结果,供 `AutoSize`/布局容器使用。 |

### 示例

```csharp
var incoming = new FluentChatBubble
{
    Text = "会议纪要已经发你了,有空看一下。",
    Header = "小李",
    Placement = FluentChatPlacement.Left,
    Location = new Point(16, 16)
};

var outgoing = new FluentChatBubble
{
    Text = "收到,今天下班前我给你确认。",
    Header = "我",
    Placement = FluentChatPlacement.Right,
    ShowTail = true,
    Location = new Point(16, 96)
};

var withImage = new FluentChatBubble
{
    Text = "这个方案?",
    Placement = FluentChatPlacement.Right,
    Image = new Bitmap(@"Assets\screenshot.png"),
    MaxContentWidth = 260,
    Location = new Point(16, 176)
};

Controls.Add(incoming);
Controls.Add(outgoing);
Controls.Add(withImage);
```

### 备注

- 构造时预设 `AutoSize = true`、`BackColor = Color.Transparent`、`TabStop = false`;总宽 = 头像列(32 + 8 间距)+ 气泡 + 尾巴内缩,总高不低于头像盘直径,全部按控件 DPI 换算。
- `Placement` 决定削角缺口与尾巴朝向,且两者始终在"靠头像一侧的底沿":`Left` 左下角削平、尾巴向左下伸出;`Right` 镜像。不开 `ShowTail` 时削角仍然保留。
- 配色随朝向:默认尺寸/`Left` 气泡 = `ControlFillDefault` 与父背景混合,加 1px `CardStrokeDefaultSolid` 描边,文字 `TextFillPrimary`/`TextFillSecondary`;`Right` 且 `UseAccent` = 主色填充、无描边,文字 `TextOnAccentPrimary`/`TextOnAccentSecondary`。禁用时整块洗淡、文字转禁用色。
- 头像盘取 `Palette.AccentFillDefault` 按不同透明度混入背景(右侧更实、左侧更淡),符号框径为盘径的 62%;符号用 `AccentTextFillPrimary`。
- 文本用 `TextRenderer` 断词测量;图片直接等比缩放绘制,没有独立圆角;把 `Image` 置回 null 会自动收缩尺寸并停止绘制。
- 控件不拥有 `Image`,赋入的图片由调用方释放;主题换肤由基类订阅负责。
- `Placement` 赋成当前值时直接返回,不重排、不重绘、尺寸也不动;朝向真正改变时会按新方向重新测量内容并刷新尺寸,批量刷新属性的代码可以放心重复赋值。

## FluentSparkline

迷你趋势图:把一串数字画成折线、面积或柱子,小得能塞进表格单元或状态卡的角落,只回答一个问题——这条曲线在往哪走。纵轴默认跟着数据走,钉住上下界后同一列里的若干条曲线才彼此可比。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Kind | FluentSparklineKind | Line | 画法:折线看方向、面积看体量、柱子看离散对比。 |
| ItemsSource | IEnumerable | null | 数值序列,或配合 `ValuePath` 取数的对象序列。DefaultProperty;标记 Browsable=false,设计器不序列化。 |
| ValuePath | string | "" | 从每个条目上取数值的点号属性路径(如 `Metrics.Load`);留空表示条目本身就是数值。 |
| Minimum | double | NaN | 纵轴下界;NaN(默认)由数据最值决定,赋 NaN/无穷即回到自动。Browsable=false。 |
| Maximum | double | NaN | 纵轴上界,规则同 `Minimum`。Browsable=false。 |
| StrokeColor | Color | Color.Empty | 折线颜色与柱子填充;Empty 取趋势色,即主色,或在 `AutoTrendColor` 开启时按涨跌取色。 |
| FillColor | Color | Color.Empty | 仅面积画法使用;Empty 把线色稀释成约 18% 不透明度的底色铺到绘图区底边。 |
| AutoTrendColor | bool | false | 按首末差取线色:升=成功绿、降=危险红、平=主色;显式 `StrokeColor` 优先于它。 |
| StrokeThickness | float | 2 | 线宽(DIP),钳制 [0.5, 24],赋 NaN 回落 2;柱子画法只受它带来的内缩留白影响。 |
| ColumnGap | float | 2 | 柱间距(DIP),钳制 [0, 64],赋 NaN 回落 2。 |
| CornerRadius | float | 1.5 | 柱子圆角半径(DIP),钳制 [0, 16],实际还会被半根柱宽截断。 |
| HighlightLast | bool | true | 折线与面积画法在末点(也就是"现在")画强调圆点,柱子画法不画点但仍按圆点半径预留内缩。 |
| PointCount | int | — | 只读;真正画出来的点数,读不出有限数值的条目不计入。 |

`FluentSparklineKind` 枚举:

| 成员 | 说明 |
| --- | --- |
| Line | 单条折线:占位最小,读方向。 |
| Area | 折线向下填充到基线:读体量。 |
| Column | 每点一根柱子:读离散对比,柱子以 0 基线为准上下生长。 |

公开常量(均为 DIP):`MaxPointCount = 4096`、`MinStrokeThickness = 0.5f`、`MaxStrokeThickness = 24f`、`MaxColumnGap = 64f`、`MaxCornerRadius = 16f`。控件不可聚焦,默认尺寸与首选尺寸同为 160×40。

### 方法

| 方法 | 说明 |
| --- | --- |
| GetPreferredSize(Size) | 重写为恒返回 160×40,不随序列长度或内容变化;摆布位置与大小请交给布局容器或显式 `Size`。 |

### 示例

```csharp
// 状态卡角落:序列直接给数值,颜色随涨跌
var readings = new List<double> { 12, 18, 9, 24, 21, 30, 27, 35, 33, 41 };
var card = new FluentSparkline
{
    Kind = FluentSparklineKind.Area,
    ItemsSource = readings,
    AutoTrendColor = true,
    Size = new Size(180, 48),
    Location = new Point(12, 12)
};

// 表格里的一列:条目是对象,用 ValuePath 指出数值成员,并钉住同一根轴以便横向比较
var rows = new[]
{
    new { Name = "web-01", Load = 10.4 },
    new { Name = "web-02", Load = 22.8 },
    new { Name = "web-03", Load = 18.1 },
    new { Name = "web-04", Load = 31.6 },
    new { Name = "web-05", Load = 27.3 }
};
var cell = new FluentSparkline
{
    Kind = FluentSparklineKind.Column,
    ItemsSource = rows,
    ValuePath = "Load",
    Minimum = 0,
    Maximum = 100,
    ColumnGap = 1f,
    HighlightLast = false,
    Size = new Size(120, 32),
    Location = new Point(12, 72)
};

// 实时追加:换成可观察集合,增删元素即重绘
var live = new System.Collections.ObjectModel.ObservableCollection<double>(readings);
card.ItemsSource = live;

Controls.Add(card);
Controls.Add(cell);
```

### 备注

- 取数走统一的 `TryToDouble`:`double` 直接用,字符串按不变文化(invariant)浮点解析,其余类型走 `Convert.ToDouble`;凡读不出有限数值的条目(null、非数字字符串、NaN、±∞)只跳过它自己,不会牵连同行的其他点,所以一行坏数据撕不破折线。
- `ValuePath` 逐段查找公共实例属性:任一段不存在、不可读或 getter 抛异常,本条目就当作取不到值被静默跳过,异常不会传到调用方。
- 条目多于 `MaxPointCount`(4096)时只取前 4096 个有限数值,之后的条目不再遍历;`PointCount` 因此封顶在 4096。
- 钉轴时若 `Maximum <= Minimum`(或序列本身是平线),控件绕中线撑开一格空间来画,而不是除零;此时曲线落在垂直正中。0 个条目直接不画,1 个条目画在水平正中。
- 超出钉住范围的数值不会被钳制:它们被线性映射到绘图区之外,再由控件边界裁掉。这正是让一列 sparkline 彼此可比的机制,代价是尖峰可能被削顶。
- 柱状画法从 0 基线量起,基线是轴上 0 在绘图区内落点(越界则贴到边),因此跨零序列会朝上下两个方向长柱;柱宽 = (绘图区宽 − 柱间距 ×(n−1))/n 且最小保底 1 像素,所以控件被压得再窄、序列再密,也只是画成发丝宽的一排,不会抛异常。柱圆角还会再被半根柱宽截断。
- `HighlightLast` 的圆点半径为 1.6×线宽,绘图区的内缩按整个半径预留(关掉后回落到半线宽),圆点因此不会被盒子边缘咬掉。折线端点与拐角都是圆帽、圆角连接。
- 面积画法的填充默认是把线色以约 46/255(≈18%)不透明度混到父背景上;`FillColor` 显式赋值后同样先与父背景混合再铺,区域始终闭合到绘图区底边而不是 0 线。
- 集合变化只有可观察源才看得见:替换 `ItemsSource` 立即重绘;原地改 `List<T>` 的内容不会触发重绘,得重新赋一次或自行 `Invalidate()`。实现 `INotifyCollectionChanged` 的源在赋值期间被订阅,`Dispose` 时退订。
- 线宽、柱间距、圆角、内缩全部按 DIP 记录、绘制时乘控件 DPI 缩放,高分屏下比例关系与 96 DPI 完全一致。
- 配色来源:`StrokeColor` 为空时取 `Palette.SystemAccentColorPrimary`,`AutoTrendColor` 开启后末值高于首值取 `Palette.SystemFillSuccess`、低于取 `Palette.SystemFillCritical`、相等仍取主色。
- 构造时 `TabStop = false` 并关闭 `ControlStyles.Selectable`,不参与 Tab 与键盘;主题换肤由基类订阅负责,控件本身不暴露任何事件。
- 取数结果缓存成一份数组:`ItemsSource` 或 `ValuePath` 变化时缓存作废重算;缩放、主题一类的重绘直接复用缓存,不再逐项反射取值。

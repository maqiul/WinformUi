# 日期、时间与颜色控件参考

本文档覆盖 WinformUi 中日期/时间/颜色相关的九个控件:`FluentCalendar`、`FluentCalendarDatePicker`、`FluentDatePicker`、`FluentTimePicker`、`FluentClock`、`FluentFlipClock`、`FluentCalendarWithClock`、`FluentColorPicker`、`FluentDateTimePicker`。全部位于命名空间 `WinformUi.Controls`,随 `ApplicationThemeManager` 的主题(浅色/深色/强调色)自动换肤。属性、事件与默认值均以源码为准,示例片段可直接放入窗体或页面代码中(需自行引入 `System`、`System.Drawing`、`System.Windows.Forms`、`WinformUi.Controls`、`WinformUi.Theming` 等命名空间)。

## FluentCalendar

自绘月历:月份标题与上/下月导航按钮、星期行、6×7 日期网格,带今日圆形高亮、选中圆角块与悬停反馈。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| DisplayMonth | DateTime | 当前月份的第一天 | 当前显示的月份;赋值时自动归一化到该月 1 日,变化时触发 DisplayMonthChanged。 |
| SelectedDate | DateTime? | null | 选中的日期;带时分秒的赋值会归一化到当天 0 点——网格单元本身就是零点,带时间的值匹配不到任何一格;赋非空值时会把 DisplayMonth 切换到该日期所在月份。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| DateSelected | 用户点击某个日期格、选中确实变化时触发(点击上/下月溢出的日期也会选中并跳转月份);重复点击已经选中的那一格不再触发。 |
| DisplayMonthChanged | 显示月份变化时触发(点击导航按钮或设置 DisplayMonth/SelectedDate 引起)。 |

### 示例

```csharp
var calendar = new FluentCalendar();
var state = new FluentLabel { Text = "Click a day", AutoSize = true };
calendar.DateSelected += (s, e) => state.Text = calendar.SelectedDate.HasValue
    ? calendar.SelectedDate.Value.ToString("D") : "Click a day";
calendar.DisplayMonthChanged += (s, e) =>
    Console.WriteLine(calendar.DisplayMonth.ToString("Y"));

// 预设选中日期(会自动跳转到对应月份)
calendar.SelectedDate = new DateTime(2026, 5, 20);

Controls.Add(calendar);
Controls.Add(state);
```

### 备注

- 星期行使用当前文化的 `ShortestDayNames`(最短星期名),每周起始日取当前文化的 `FirstDayOfWeek`。
- 默认尺寸 280×292,`TabStop = false`,不参与 Tab 键焦点循环。
- 今日绘制为强调色实心圆,选中日期绘制为强调色圆角块;非本月日期使用禁用文本色。

## FluentCalendarDatePicker

日历式日期选择框:文本外壳 + 日历图标,点击弹出内嵌 `FluentCalendar` 的浮层。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SelectedDate | DateTime? | null | 选中日期,赋值归一化到当天零点;为空时显示占位文本。注意:通过代码赋一个不同的日期也会触发 DateSelected;赋归一化后与当前相同的值直接返回,不发事件。 |
| PlaceholderText | string | "Pick a date" | 未选择日期时显示的占位文本。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| DateSelected | 选中日期变化时触发,包括用户在弹出日历中点选和代码设置 SelectedDate。 |

### 示例

```csharp
var picker = new FluentCalendarDatePicker { Width = 200, PlaceholderText = "选择日期" };
var state = new FluentLabel { Text = "No date selected", AutoSize = true };
picker.DateSelected += (s, e) => state.Text = picker.SelectedDate.HasValue
    ? picker.SelectedDate.Value.ToString("D") : "No date selected";

Controls.Add(picker);
Controls.Add(state);
```

### 备注

- 默认尺寸 200×32;点击、空格键或回车键打开日历浮层,Esc 关闭。
- 已选日期按当前文化的短日期格式("d")显示。
- 浮层由内部的 `FluentPopupForm` 承载,控件 Dispose 时自动关闭。

## FluentDatePicker

分段式日期选择器:日 / 月 / 年三个分段,每段点击弹出对应的下拉列表。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SelectedDate | DateTime | DateTime.Today | 选中日期;值变化时触发 DateSelected。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| DateSelected | 用户在分段列表中选定新值导致日期变化,或代码赋新值时触发。 |

### 示例

```csharp
var datePicker = new FluentDatePicker { Width = 280 };
datePicker.DateSelected += (s, e) =>
    Console.WriteLine(datePicker.SelectedDate.ToString("d"));

// 预设日期
datePicker.SelectedDate = new DateTime(2026, 11, 1);

Controls.Add(datePicker);
```

### 备注

- 默认尺寸 260×32;月份名取自当前文化的 `DateTimeFormat.MonthNames`。
- 年份列表范围为当前选中年份 ±50 年;切换月/年时会自动把"日"收敛到目标月份的天数上限(如 1 月 31 日切到 2 月变为 28/29 日)。
- 分段列表使用内部 `FluentDropDownList`,弹出位置自动避让屏幕下边缘(空间不足时向上弹出)。
- 键盘:焦点落在字段上时,←/→ 在日/月/年三段之间移动活动分段(活动段描高亮底),↑/↓ 就地加减该段(日段按所在月份天数进位,越界自动滚到上个月或下个月),Enter/Space/F4 打开该段的下拉列表,Esc 收起列表。点击某段也会把它设为活动段,所以鼠标和键盘交替使用不会互相错位。

## FluentTimePicker

时间选择框:显示 HH:mm,点击弹出小时/分钟两列列表,底部带确认(✓)与取消(✕)按钮。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SelectedTime | TimeSpan | DateTime.Now.TimeOfDay(构造时的当前时间) | 选中时间;仅显示并选择小时与分钟,秒在确认时归零。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| TimeSelected | 用户点击确认按钮选定新时间,或代码赋新值时触发;点击取消不触发。 |

### 示例

```csharp
var timePicker = new FluentTimePicker { Width = 160 };
timePicker.TimeSelected += (s, e) =>
    Console.WriteLine(string.Format("{0:00}:{1:00}",
        timePicker.SelectedTime.Hours, timePicker.SelectedTime.Minutes));

// 预设为 09:30
timePicker.SelectedTime = new TimeSpan(9, 30, 0);

Controls.Add(timePicker);
```

### 备注

- 默认尺寸 160×32;小时列 00–23,分钟列 00–59,均为 24 小时制。
- 只有点击确认按钮才提交选择;点击取消或直接关闭浮层不会修改 SelectedTime。

## FluentClock

模拟表盘时钟:自绘表盘、刻度、时分秒指针与底部数字行,时间来源默认是系统时钟,也可由应用赋值 Time 驱动指针(倒计时、演示等场景)。它是展示控件而不是输入控件;需要用户选取时间时用 `FluentTimePicker` 或 `FluentCalendarWithClock`。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Time | DateTime | DateTime.Now(构造时刻) | 指针指示的时间。任何赋值都会让控件脱离系统时间(等效于把 UseSystemTime 置 false)并停表;赋相同值不触发事件。该属性没有 [DefaultValue] 标注,设计器序列化只在手动模式下写出该属性。 |
| UseSystemTime | bool | true | 指针是否跟随系统时钟,每秒刷新;置 true 会立即把 Time 重置为 DateTime.Now。 |
| ShowSeconds | bool | true | 是否绘制秒针(强调色)。 |
| SweepSeconds | bool | false | 秒针是否平滑扫动而非每秒跳一格:为 true 时定时器间隔降为 60ms,绘制会用到时间的毫秒部分;仅在 UseSystemTime 为 true 时有意义。 |
| ShowNumerals | bool | true | 表盘内是否绘制 12、3、6、9 四个数字。 |
| ShowDigital | bool | true | 表盘下方是否绘制数字时间行;开启时在底部预留 28(经 DPI 缩放)的高度。 |
| Is24Hour | bool | true | 数字行格式:true 为 HH:mm:ss / HH:mm,false 为 12 小时制并带 AM/PM;不影响指针角度。 |
| RingThickness | int | 3 | 外圈强调色环的粗细(单位为逻辑像素,按 DPI 缩放);小于 0 被夹为 0,0 表示不画环。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| TimeChanged | 显示时间前进时触发:系统时间模式下每个刻度一次(1000ms;开启 SweepSeconds 后为 60ms),手动赋值且值发生变化时也触发。 |

### 示例

```csharp
var clock = new FluentClock { Size = new Size(200, 220) };
clock.TimeChanged += (s, e) => Console.WriteLine(clock.Time.ToString("T"));

// 外观开关:隐藏数字与底部数字行
clock.ShowNumerals = false;
clock.ShowDigital = false;

// 接管时间源,显示固定时间(赋值自动停止跟随系统时钟)
clock.Time = new DateTime(2026, 5, 20, 15, 4, 30);

// 恢复跟随系统时间,并改用平滑秒针(定时器间隔随之降为 60ms)
clock.UseSystemTime = true;
clock.SweepSeconds = true;

// 去掉外环:秒针与外环都使用主题强调色
clock.RingThickness = 0;

Controls.Add(clock);
```

### 备注

- 默认尺寸 180×200,`TabStop = false`,同时清除了可选中的焦点样式;控件本身不响应任何鼠标或键盘交互。
- 表盘按控件的短边居中布局;ShowDigital 开启时,表盘可用的正方形高度为控件高度减去数字行预留值。
- 时、分针背面带一段约 16% 针长的尾针,针的两端都是圆头。
- 即使关闭 SweepSeconds,时针与分针也按秒连续比例推进(分针每走一秒动一格),不是整分跳变。
- 数字行的秒跟随 ShowSeconds:关闭后显示 HH:mm(或 hh:mm tt)。
- 表盘面颜色由主题 `ControlAltFillSecondary` 与父容器背景混合而来,放到不同底色上会自动贴合。
- 定时器是 WinForms 的 `System.Windows.Forms.Timer`,刻度与 TimeChanged 都在 UI 线程派发。
- 定时器启停只看 UseSystemTime、Enabled 与句柄是否创建:Enabled 置 false 或切换到手动模式会停表,但控件不检查 Visible——隐藏后定时器仍在走、TimeChanged 仍在触发,只是 Invalidate 不再产生绘制。
- 手动模式(UseSystemTime=false)下时间不会自行前进,定时器完全停止;需要动画请自行从外部驱动(例如挂一个倒计时)。
- 表盘绘制 60 个刻度,整点/刻度的 4 个加粗加长;时、分针与刻度取文本主色,秒针与外环取强调色,中心有一个轴心圆点。
- Enabled=false 时时、分针与刻度切到禁用色,秒针与外环仍保持强调色。
- 数字行以标题字号水平居中绘制在表盘下方;Is24Hour=false 时的 AM/PM 指示符取自当前区域设置。
- 所有外观元素取自当前调色板,用 `ApplicationThemeManager.Apply(ApplicationTheme.Light|Dark)` 切换主题后自动换肤。

## FluentFlipClock

翻页式时钟:时、分、秒的每位数字各占一张深色卡片,数字变化时卡片沿中线对折落下,呈 split-flap 动画。与 `FluentClock` 一样是展示控件;接管 Time 后可驱动倒计时或任意数据源。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Time | DateTime | DateTime.Now(构造时刻) | 卡片显示的时间。任何赋值都会让控件脱离系统时间(等效于把 UseSystemTime 置 false)。该属性没有 [DefaultValue] 标注。 |
| UseSystemTime | bool | true | 卡片是否跟随系统时钟,每秒刷新;置 true 会立即把 Time 重置为 DateTime.Now。 |
| ShowSeconds | bool | true | 是否显示秒的两位卡片:开启为 6 张卡片,关闭为 4 张。 |
| Is24Hour | bool | true | 小时卡取值 00–23 或 12 小时制;12 小时制时在卡片行右侧绘制 AM/PM。 |
| DigitSize | Size | 46×66 | 单张数字卡的基础尺寸(按 DPI 缩放);赋值时宽度至少 16、高度至少 24。 |
| FlipDuration | int | 320 | 一次翻页的毫秒数;0 表示不做动画直接落定,负值被夹为 0。 |
| CardBackColor | Color | Color.Empty | 卡片底色;Empty 跟随主题的 `ControlStrongFillDefault`(浅色主题为半透明深灰、深色主题为半透明浅灰),赋值后立即重绘。 |
| CardForeColor | Color | Color.Empty | 数字颜色;Empty 时按合成后的卡片底色亮度自动选深/浅,赋值后固定使用该颜色。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| TimeChanged | 卡片显示的数字组合发生变化时触发;在检测到变化时立即触发,不等待翻页动画结束。赋值后若时、分、秒六个数字都没变(例如只改了毫秒),不会触发。 |

### 示例

```csharp
var flip = new FluentFlipClock { Size = new Size(340, 100) };
flip.TimeChanged += (s, e) => Console.WriteLine(flip.Time.ToString("HH:mm:ss"));

// 只看时分:隐藏秒卡片,整行变为 4 张
flip.ShowSeconds = false;

// 放大卡片、加快翻页
flip.DigitSize = new Size(56, 80);
flip.FlipDuration = 200;

// 外部驱动一个 10 分钟倒计时:先接管时间源,再自行推进
flip.UseSystemTime = false;
flip.Time = DateTime.Now.AddMinutes(10);
var ticker = new System.Windows.Forms.Timer { Interval = 1000 };
ticker.Tick += (s, e) => flip.Time = flip.Time.AddSeconds(-1);
ticker.Start();

Controls.Add(flip);
```

### 备注

- 默认尺寸 320×92,`TabStop = false`,不响应鼠标与键盘;卡片行整体在控件内水平、垂直居中。
- 内部有两个定时器:系统时间定时器间隔 1000ms(仅在 UseSystemTime=true 且 Enabled=true 且句柄已创建时运行,Visible=false 不停表);动画定时器间隔 15ms(约 66 fps),只在有卡片处于翻页中时启动,全部落定后自动停止。翻页按二次缓出减速,动画中途修改 FlipDuration 会在下一拍按已流逝时间重新计算进度。
- 每张卡片由上半、下半与一个运动的"翻页翼"组成:前半程旧数字的上半向下折,后半程新数字的下半展开,翼面高度与数字随之压扁并叠加随折叠程度变化的阴影,卡片中部始终有一条折痕线。
- 卡面默认取调色板的 `ControlStrongFillDefault`、数字按合成后的卡面亮度自动在深/浅之间选择,因此浅色与深色主题下都是"卡片与页面反差最强"的一组配色;折痕线取数字色的 47% 不透明度。仅冒号分隔点与 AM/PM 文本另取调色板,Enabled=false 时数字降到 47% 不透明度。
- 修改 ShowSeconds 或 Is24Hour 会重置内部数字缓存,下一帧直接按新布局落定,不播放翻页动画。
- 每张卡片独立跟踪自己的数字与进度:同一对卡片里只有变化的那一位会翻页,另一位不动。
- 数字字号按卡片高度约 0.62 倍计算并缓存,卡片尺寸或 DPI 变化时自动重建字体;布局尺寸(卡片间隙 4、冒号列 14、AM/PM 列 30)都按 DPI 缩放。
- 12 小时制下小时卡显示 01–12,AM/PM 由底层 Time 的小时是否小于 12 决定,与卡片上显示的数字无关。
- ShowSeconds=false 时显示只含时分:系统时间模式下每秒都在推进,但只有时分数字真正变化(约每分钟一次)才触发 TimeChanged。
- FlipDuration=0 时新数字直接落定,动画定时器根本不会启动;动画中途改成 0,正在翻的卡片会在下一拍(约 15ms 后)直接完成。
- 两个定时器都是 WinForms 的 `System.Windows.Forms.Timer`,刻度与 TimeChanged 在 UI 线程派发。
- 内部按最多 8 个数字位分配状态;时钟显示最多用到 6 位,不会触顶。
- 显示只精确到秒,毫秒不参与布局与动画;卡片行按内容宽度居中且不会随控件缩小:控件窄于内容时两端被裁切,12 小时制时午夜 00 点的小时卡显示为 12。
- 用 `ApplicationThemeManager.Apply(ApplicationTheme.Light|Dark)` 切换主题时,卡片底色、数字、折痕线、分隔点与 AM/PM 全部跟随主题重算;若显式设过 `CardBackColor`/`CardForeColor`,对应部分则保持你给的颜色不变。

## FluentCalendarWithClock

日历与时钟并排的复合选择器:左半区是面板自绘的月网格(头部带下月/上月箭头与"今天"按钮),右列上半是时、分两行步进输入框,下半是指表盘(内部 `FluentClock`),底部可显示确认/取消两个按钮。适合内嵌在窗体、抽屉或弹出层里一次性选取日期加时间;与点击后弹层选取的 `FluentTimePicker`、`FluentCalendarDatePicker` 形态不同。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SelectedDateTime | DateTime | 今天 00:00(即 DateTime.Today) | 选中的日期与时间。赋值时日期部分被夹进 [MinDate, MaxDate] 区间、时间部分保留;无论值是否变化都会触发 SelectedDateTimeChanged。想显示"当前时刻"请显式赋 DateTime.Now。 |
| MinDate | DateTime | 1900-01-01 | 最早可选日期;赋值时截去时间部分,若晚于 MaxDate 则把 MaxDate 抬到同一天。 |
| MaxDate | DateTime | 2100-12-31 | 最晚可选日期;截去时间部分,若早于 MinDate 则把 MinDate 压到同一天。 |
| ShowClock | bool | true | 是否显示右列(时分输入框与表盘);关闭后网格占满整宽,确认/取消按钮不受影响。 |
| ShowConfirmButtons | bool | true | 是否显示底部确认/取消两个按钮。 |
| SelectTimeOnConfirm | bool | true | 表盘是否跟随所选时间:true 时内部时钟脱离系统时间、与 SelectedDateTime 同步;false 时表盘回落显示系统时间(仅展示,不会写回 SelectedDateTime)。 |
| ConfirmText | string | "OK" | 确认按钮标题,标记为可本地化。 |
| CancelText | string | "Cancel" | 取消按钮标题,标记为可本地化。 |
| VisibleMonth | DateTime | 当前月份的第一天 | 只读;当前显示的月份。属性面板中隐藏,不可赋值。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| SelectedDateTimeChanged | 选中日期或时分变化时触发:点选日期、步进时分、代码赋值,以及 MinDate/MaxDate 收紧导致已选日期被折回区间。 |
| Confirmed | 点击确认按钮,或面板获得焦点时按回车;仅发信号,不修改任何值。 |
| Cancelled | 点击取消按钮;不会回退此前的任何修改。 |

### 方法

| 方法 | 说明 |
| --- | --- |
| PreviousMonth() | 视图回退一个月;目标整月都早于 MinDate 时不动。 |
| NextMonth() | 视图前进一个月;目标整月都晚于 MaxDate 时不动。 |
| SelectToday() | 选中今天并把视图带回当前月;保留已选的时分。 |
| AddHours(int hours) | 对 SelectedDateTime 整体做小时加减(不是小时字段内取模),跨天时日期与月视图一起进退,日期越界时折回 MinDate/MaxDate 并保留时刻;参数为 0 时不执行。 |
| AddMinutes(int minutes) | 同上,以分钟为单位,会进位到小时乃至日。 |

### 示例

```csharp
var picker = new FluentCalendarWithClock { Size = new Size(500, 340) };

// 默认值是今天 00:00,赋 Now 才带上当前时间
picker.SelectedDateTime = DateTime.Now;

// 限制只能选未来 7 天内的预约
picker.MinDate = DateTime.Today;
picker.MaxDate = DateTime.Today.AddDays(7);

picker.Confirmed += (s, e) => Console.WriteLine(picker.SelectedDateTime.ToString("G"));
picker.Cancelled += (s, e) => picker.SelectedDateTime = DateTime.Today;

Controls.Add(picker);
```

### 备注

- 派生自 `Panel`:默认尺寸 460×320,MinimumSize 320×240;Padding 未设置时按 10 的内边距布局。月网格、头部按钮和时分输入框全部由面板自绘,真正的子控件只有内部 `FluentClock`(构造时 ShowDigital=false、ShowSeconds=false)和两个 `FluentButton`(确认 Primary、取消 Secondary)。
- 右列布局自上而下是:小时输入框、分钟输入框、表盘、按钮行;表盘边长取列剩余高度与列宽的较小值并水平居中,按钮行贴右下角。
- 时分输入框是自绘的,不是真实文本框:没有键盘输入通路,只能通过行右侧上下箭头或滚轮步进(滚轮悬停在输入框或箭头上都生效);点击输入框会将其设为活动字段(描强调色边框)。
- 步进是整体 `DateTime + TimeSpan` 进位:00:30 减一小时会变成前一天 23:30,网格选中与月视图随之移动。
- MinDate/MaxDate 收紧会立即把越界的已选日期折回区间端点并触发 SelectedDateTimeChanged;网格中区间外日期显示为禁用色,点击无效。
- 确认/取消没有"草稿提交"语义:每次点选与步进都即时生效并触发 SelectedDateTimeChanged,Cancelled 不回滚。需要"确认才生效"请自行缓存初始值,在 Cancelled 中恢复。
- 键盘:Left/Right 翻月,Up/Down 步进当前活动字段(未选中字段时默认调小时),Enter 等效点击确认;面板自身 TabStop=false,两个内部按钮参与 Tab 循环。
- 控件订阅主题变化,背景取主题的 `ApplicationBackground`;内嵌表盘与 `FluentClock` 一样按调色板自动换肤,用 `ApplicationThemeManager.Apply(ApplicationTheme.Light|Dark)` 切换即可。

## FluentColorPicker

颜色选择器:色相/饱和度光谱区、明度滑条、十六进制输入框与颜色预览块。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| Color | Color | 红色 #FF0000(HSV 初始为 0,1,1) | 当前颜色;内部以 HSV 存储,读取时转换为 RGB(Alpha 恒为 255)。赋入不同的颜色会触发 ColorChanged;赋入与当前相同的颜色不触发任何事件。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| ColorChanged | 颜色实际变化时触发:在光谱/明度滑条上拖动时,仅当落点算出的颜色与当前不同才触发;十六进制输入提交或代码设置出一个不同的颜色时也触发。 |

### 示例

```csharp
var picker = new FluentColorPicker();
var state = new FluentLabel { Text = "#FF0000", AutoSize = true };
picker.ColorChanged += (s, e) =>
{
    Color c = picker.Color;
    state.Text = string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
};

// 预设颜色
picker.Color = Color.FromArgb(0x00, 0x78, 0xD4);

Controls.Add(picker);
Controls.Add(state);
```

### 备注

- 默认尺寸 260×264,`TabStop = false`;光谱横轴为色相(0–360°)、纵轴为饱和度(顶部饱和、底部白),下方滑条控制明度。取色与绘制共用同一套坐标:点在哪一个像素上,拿到的就是那个像素显示的颜色。
- 十六进制输入框接受 `#RRGGBB` 或 `RRGGBB`(6 位),在失去焦点或按回车时提交;非法输入会回退为当前颜色文本。
- 拖动过程中 ColorChanged 会高频触发,若处理逻辑较重建议自行节流。
- 控件被压到极窄极矮时,光谱与明度矩形仍保有至少 1 像素的宽高:把指针位置换算成色相/饱和度/明度的除法永远有真实的分母,绘制不会在零宽矩形上失败。

## FluentDateTimePicker

日期加时间输入框:外壳按格式串显示当前值,右侧一枚日历图标;点击弹出浮层,左边是月历,右边是时/分(可选秒)步进列,底部是确定与取消两个按钮。它是能直接放进表单行的紧凑形态,与需要整块内嵌的 `FluentCalendarWithClock` 形态不同。

### 属性

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| SelectedDateTime | DateTime? | null | 已选的日期与时间,为空表示没选过、显示占位文本。赋值会先折进 [MinDate, MaxDate],折回后与当前值相同则直接返回、不发事件。属性的默认成员,但在属性面板中隐藏且不参与设计器序列化,只能在代码里设。 |
| PlaceholderText | string | "Pick a date and time" | 未选值时显示的占位文本,标记为可本地化;赋 null 按空串处理。 |
| DateFormat | string | "g" | 渲染值用的格式串,"g" 即当前文化的短日期加短时间,按当前文化格式化。赋 null 或空串自动回到 "g"。 |
| MinDate | DateTime? | null | 最早可选的日期与时间;为空表示下端开放。赋值当场就把已选值折进新范围(值真变了才发事件)。 |
| MaxDate | DateTime? | null | 最晚可选的日期与时间;为空表示上端开放。区间交叉(MinDate 晚于 MaxDate)时值一律折到 MaxDate。 |
| ShowSeconds | bool | false | 浮层是否带秒列;关闭时既没有秒列,提交出去的值秒也归零。 |
| MinuteIncrement | int | 1 | 分钟列的档位间隔,例如 15 得到 00 / 15 / 30 / 45;赋值夹到 [1, 60]。 |
| ConfirmText | string | "OK" | 提交按钮的标题,可本地化;赋 null 按空串处理。 |
| CancelText | string | "Cancel" | 放弃按钮的标题,可本地化;赋 null 按空串处理。 |

### 事件

| 事件 | 说明 |
| --- | --- |
| DateTimeSelected | 值发生变化时触发:点确定提交草稿、代码赋 SelectedDateTime、调用 Clear(),以及 MinDate/MaxDate 收紧把已选值折回区间。取消或点别处关掉浮层不触发;折回后值没变也不触发。 |

### 示例

```csharp
var picked = new FluentDateTimePicker { Width = 240, DateFormat = "yyyy-MM-dd HH:mm" };
picked.MinDate = DateTime.Today;
picked.MaxDate = DateTime.Today.AddDays(30);
picked.MinuteIncrement = 5;
picked.PlaceholderText = "选择日期时间";

var state = new FluentLabel { Text = "未选择", AutoSize = true };
picked.DateTimeSelected += (s, e) => state.Text = picked.SelectedDateTime.HasValue
    ? picked.SelectedDateTime.Value.ToString("F") : "未选择";

// 代码赋值同样触发 DateTimeSelected;越界的值会被当场折进区间
picked.SelectedDateTime = DateTime.Today.AddHours(14);

var open = new FluentButton { Text = "打开", AutoSize = true };
open.Click += (s, e) => picked.OpenDropDown();
var clear = new FluentButton { Text = "清空", AutoSize = true };
clear.Click += (s, e) => picked.Clear();

Controls.Add(picked);
Controls.Add(state);
Controls.Add(open);
Controls.Add(clear);
```

### 备注

- 默认尺寸 240×32,TabStop=true;浮层左侧是一张 280×292 的 `FluentCalendar`,右侧是每列 56 宽、236 高的时/分两列(开秒后三列),客户区约 408×338,带秒列约 468×338。浮层由内部 `FluentPopupForm` 承载,控件 Dispose 时自动关闭,位置贴锚点下方、放不下时翻到上方并整体收进工作区。
- 浮层改的是草稿:点一天、拨一列都只挪草稿,字段仍旧显示旧值。只有点确定才提交;点取消、按 Esc、或点到别处让浮层失焦关闭,草稿整个丢弃,一个事件都不发。
- 确定做的事就是把草稿赋给 SelectedDateTime,所以一次提交恰好触发一次 DateTimeSelected;草稿最终与当前值相同(例如打开后什么都没动就点确定)时,赋值被提前吞掉,不触发。
- 折进区间的顺序是先折"天"再折"时刻":越过上界的值先被挪到 MaxDate 那一天并保留原时刻,只有时刻仍晚于 MaxDate 时才贴到 MaxDate 本身;越过下界的值同理先落到 MinDate 那天,时刻不低于 MinDate 就原样保留。于是一个远处的日期配上区间内的时刻,折回来仍是那天那个时刻,而不是被钉死在区间端点上。MinDate 晚于 MaxDate 的交叉区间一律折到 MaxDate。
- MinDate/MaxDate 一改就重算已选值:区间在你脚下收紧时,越界值当场被折回端点并触发 DateTimeSelected。这两个边界只约束提交的结果,浮层里的月份照样能翻出区间、区外的日期照样能点,只是点完会被折回来。
- 浮层一旦打开就定型了:列的取值、有没有秒列、确定与取消的标题都在 OpenDropDown 里一次建好,浮层开着时改 ShowSeconds、MinuteIncrement、ConfirmText、CancelText 都只影响下一次打开。
- MinuteIncrement 只塑形分钟列,不会重写你赋进去的值:档位设成 15 之后 SelectedDateTime 依然可以是 :37,此时列上高亮的是不大于它的最近一档(30),草稿也继续带着 37,直到你去点分钟列的某一格。
- 没选过值时打开浮层,草稿以 DateTime.Now 起头,分钟向下对齐到档位、秒在关闭秒列时归零,保证列上高亮的那一格确实是可选的组合;已经有值时草稿从该值起头,同样做一次折区间。
- 每次点选与步进之后草稿会被回写到浮层上:区间挪动过的结果按它真正落下的位置显示日历高亮和列选中,而不是停在你点下去的那一格。
- 小时列固定 00–23(24 小时制),秒列 00–59,列内文字按当前文化格式化;ShowSeconds=false 时提交出去的值秒恒为 0,想要真实秒请开秒列。
- 键盘:Space、Enter、F4、Down 打开浮层,Esc 关闭并丢弃草稿,浮层没打开时 Delete 或 Backspace 清空当前值——等价于调用 Clear(),走的都是赋 null 这条路,同样触发 DateTimeSelected。OpenDropDown() 在浮层已开或 Enabled=false 时是空操作。浮层打开以后焦点在浮层里:Space 与 Enter 都等同点确定(提交草稿),Esc 等同点取消(丢弃草稿);唯一的例外是焦点正落在时/分(秒)列上时的 Enter,它先归那一列选中高亮那一格,之后再用 Space 或 Tab 到确定键提交。日历与列上的方向键照旧可用。
- 字段本身不是文本框,没有键盘输入通路,值只能从浮层里选出来;右侧 28 像素留给图标,图标取自库内嵌的 Fluent System Icons 字体(SymbolRegular.CalendarClock24),不依赖系统装了什么字体,浮层打开期间字段不再描焦点框。
- 显示文本按当前文化用 DateFormat 渲染,超宽时以省略号截断:格式串给得长、控件又窄,值就会被裁。DateFormat 赋 null 或空串退回默认 "g" 而非抛异常,但语法本身不合法的自定义格式串不会在赋值时被校验,问题要等到渲染值的那一刻才暴露。
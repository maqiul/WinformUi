# Button and Presentation Controls Reference

This document covers the property, event and usage details of the button family in WinformUi (FluentButton and its derived classes) together with the lightweight presentation controls. All APIs match the sources under the `WinformUi.Controls` namespace. The examples assume that namespaces such as `WinformUi.Controls` and `WinformUi.Theming` have been imported, and can be dropped straight into form or page code.

## FluentButton

Fluent-style button: self-drawn rounded appearance, with hover/pressed visual states, an optional Fluent icon and a keyboard focus rectangle.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Appearance | ControlAppearance | ControlAppearance.Secondary | Visual style of the button; see the Notes below for the available values |
| Icon | SymbolRegular | SymbolRegular.Empty | Fluent icon shown to the left of the text; Empty means no icon is shown |
| CornerRadius | float | FluentGraphics.ControlCornerRadius(4f) | Corner radius (pixels) |

### Events

No additional events; inherits the standard WinForms events (Click, MouseEnter, etc.).

### Example

```csharp
var saveButton = new FluentButton
{
    Text = "Save",
    Appearance = ControlAppearance.Primary,
    Icon = SymbolRegular.Save24,
    CornerRadius = 4f
};
saveButton.Click += (s, e) => MessageBox.Show("Saved");
Controls.Add(saveButton);
```

### Notes

- The `ControlAppearance` enum has nine values: `Secondary` (the default standard button), `Primary` (accent color), `Info`, `Success`, `Caution`, `Danger`, `Transparent` (no background), `Dark`, `Light`.
- The constructor sets `AutoSize = true`; the preferred size is computed as "icon + text + padding", with a minimum height of 32px; the icon and the text are centered horizontally as a single unit.
- The control subscribes to theme changes and repaints automatically when switching between light and dark themes; no manual refresh is needed.

## FluentToggleButton

A button whose state can be toggled (derives from FluentButton): when checked it is filled with the accent color, and each click switches between the checked and unchecked states.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Checked | bool | false | Whether the button is in the checked state; when checked the button shows an accent-color fill |

`Appearance`, `Icon` and `CornerRadius` inherited from FluentButton remain available.

### Events

- `CheckedChanged` (EventHandler): raised when the `Checked` value changes; triggered both by clicking and by assigning the property in code.

### Example

```csharp
var pinButton = new FluentToggleButton
{
    Text = "Pin to top",
    Icon = SymbolRegular.Pin24
};
pinButton.CheckedChanged += (s, e) =>
{
    TopMost = pinButton.Checked;
};
Controls.Add(pinButton);
```

### Notes

- On click, `Checked` is flipped first and `Click` is raised afterwards, so a `Click` handler already reads the new state.
- Unlike FluentCheckBox, its appearance is a "button" rather than a checkbox, which makes it suitable for toolbar-style on/off switches.

## FluentHyperlinkButton

Hyperlink-styled button (derives from FluentButton): accent-colored text on a transparent background, and clicking opens the specified URI.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| NavigateUri | string | null | URI opened through the system shell on click (a web address, for instance); if empty, no navigation happens |

### Events

No additional events; inherits the standard WinForms events (use `Click` to implement custom behavior).

### Example

```csharp
var link = new FluentHyperlinkButton
{
    Text = "View online docs",
    NavigateUri = "https://example.com/docs"
};
Controls.Add(link);
```

### Notes

- Defaults are `Appearance = ControlAppearance.Transparent` and a hand cursor; the text color uses the theme's accent text color (the AccentTextFill family) and automatically lightens on hover and when pressed.
- Navigation is "best effort": an invalid URI, or the absence of a registered handler on the system, is silently ignored and never throws.
- If you only want to react to the click without opening a link, leave `NavigateUri` empty and subscribe to `Click`.

## FluentSplitButton

Split button (derives from FluentButton): the left side is the primary action area, and clicking the 32px arrow area on the right opens a Flyout menu.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Flyout | ContextMenuStrip | null | Menu shown when the arrow area on the right is clicked |

### Events

No additional events; inherits the standard WinForms events. Note: clicking the arrow area does not raise `Click`; only the primary action area does.

### Example

```csharp
var menu = new ContextMenuStrip();
menu.Items.Add("Save as...");
menu.Items.Add("Export PDF");

var split = new FluentSplitButton
{
    Text = "Save",
    Appearance = ControlAppearance.Primary,
    Flyout = menu,
    Size = new Size(160, 32)
};
split.Click += (s, e) => SaveDocument();
Controls.Add(split);
```

### Notes

- The arrow area on the right has a fixed width of 32px, and the default `Padding` reserves 40px on the right so that the text does not overlap the separator line; when sizing the control manually, make sure the width is large enough.
- When `Flyout` is null, clicking the arrow area has no effect at all.

## FluentDropDownButton

Drop-down button (derives from FluentButton): clicking anywhere on the button opens a Flyout menu below it, with an arrow icon drawn on the right.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Flyout | ContextMenuStrip | null | Menu shown when the button is clicked |

### Events

No additional events; inherits the standard WinForms events (`Click` is raised normally, followed by the menu opening).

### Example

```csharp
var menu = new ContextMenuStrip();
menu.Items.Add("Option one");
menu.Items.Add("Option two");
menu.Items.Add(new ToolStripSeparator());
menu.Items.Add("Option three");

var drop = new FluentDropDownButton
{
    Text = "More actions",
    Flyout = menu,
    Size = new Size(150, 32)
};
Controls.Add(drop);
```

### Notes

- Difference from FluentSplitButton: there is no separate primary action area, so a click at any position opens the menu and raises `Click`.
- The default `Padding` reserves 36px on the right for drawing the arrow.

## FluentButtonGroup

Segmented button group: several mutually exclusive or individually toggleable commands painted into a single Fluent shell, one segment per option. Use it for view switching, time-granularity pickers and similar "pick one" or "pick many" scenarios; unlike laying out several FluentToggleButton controls by hand, it owns the item set, the active collection, data binding and keyboard navigation.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | IList | empty FluentItemList | Group contents; items can be added in place or the list replaced wholesale (replacing clears the selection and raises `SelectedIndexChanged` once for the segment that was focused). The default list reports its own edits: adding, removing or replacing entries directly in Items repaints the control and reconciles state — active indices past the new count are pruned, an out-of-range focused segment is cleared through the public SelectedIndex property (raising the event once), and the segment rectangles are recomputed at once; the batch methods report once for the whole batch, so a bulk fill repaints once. Assigning while DataSource is set throws InvalidOperationException. Edits to an external list assigned to Items are invisible to the control; call `RefreshItems()` after editing such a list. |
| DataSource | object | null | Source to bind: IList, IListSource, IEnumerable, DataTable, DataSet, BindingSource, and so on. |
| DataMember | string | "" | Table name when binding a DataSet. |
| DisplayMember | string | "" | Item property used as the segment text; ToString() is used when empty; TextSelector takes precedence over it. |
| ValueMember | string | "" | Item property used for SelectedValue; when empty, SelectedValue is the item itself. |
| SelectedValue | object | null (when nothing is selected) | ValueMember value of the focused segment; assigning selects the matching segment, while assigning null or a value no segment carries clears the selection (one notification when a segment was focused). |
| TextSelector | Func&lt;object, string&gt; | null | Custom function that produces the text of each segment. |
| Appearance | ControlAppearance | ControlAppearance.Primary | Fill of the active segment; Primary paints a solid accent pill, any other value (Secondary included) paints a neutral light pill. |
| SelectionMode | FluentButtonGroupSelectionMode | FluentButtonGroupSelectionMode.Single | Single or multiple selection; changing the mode clears the current selection. |
| CornerRadius | float | FluentGraphics.ControlCornerRadius(4f) | Shell corner radius, assignments are clamped to non-negative; inner segments use one pixel less. |
| SelectedIndex | int | -1 | Index of the focused segment; assigning resets the active set to "just that segment", out-of-range values are clamped, and a selection invalidated by an item-list change is cleared through this same property. |
| SelectedItem | object | null | Item behind the focused segment; assigning is equivalent to setting SelectedIndex through IndexOf. |
| ActiveIndices | IEnumerable&lt;int&gt; | empty collection | Read-only indices of the segments that are currently active; each read returns a snapshot, so a caller that keeps it never watches the set change underneath. |
| ActiveItems | IList | empty collection | Read-only items behind the active segments, sorted by index. |

`FluentButtonGroupSelectionMode`:

| Member | Meaning |
| --- | --- |
| Single | Exactly one segment is selected; clicking the selected segment keeps it selected. |
| Multiple | Any number of segments can be active; clicking toggles a segment. |

### Events

| Event | Description |
| --- | --- |
| SelectedIndexChanged | Raised when the focused segment changes: mouse click, arrow keys or assigning in code. |
| ItemClicked | Raised after the left button is released over a segment, and also by Enter/Space. The argument is a plain EventArgs with no index, so read ActiveItems or SelectedIndex to find out what was clicked. |

### Methods

| Method | Description |
| --- | --- |
| bool GetItemActive(int index) | Whether the segment is active; returns false for a negative index. |
| void SetItemActive(int index, bool value) | Sets the active state of a segment in code; throws ArgumentOutOfRangeException for an out-of-range index; in Single mode this is equivalent to setting SelectedIndex. |
| Size GetPreferredSize(Size) | Sums the content-driven widths of all segments; minimum 62 wide, height is Max(30, font height + 16). |
| void RefreshItems() | Re-reads the Items list and runs the same selection reconciliation, relayout of the segment rectangles and repaint; call it after editing a list you assigned to Items. |

### Example

```csharp
var granularity = new FluentButtonGroup
{
    Size = new Size(240, 34),
    Appearance = ControlAppearance.Primary
};
foreach (string s in new[] { "Day", "Week", "Month", "Year" })
{
    granularity.Items.Add(s);
}
granularity.SelectedIndex = 0;
granularity.SelectedIndexChanged += (s, e) => ApplyGranularity(granularity.SelectedIndex);
granularity.ItemClicked += (s, e) =>
{
    // The event carries no index; read the active set instead
    Console.WriteLine("Current granularity: " + granularity.SelectedItem);
};

// Multiple selection with data binding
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

### Notes

- Default size 240x34, hand cursor, transparent background. The shell has 3px inner padding, 1px between segments, each segment is at least 56px wide with 14px of horizontal margin around its text; segment widths start from their content and are then stretched to fill the control, and when there is not enough room they become equal width with ellipsis trimming. The control does not use auto sizing, so give it enough `Width` for the item count.
- Selection has two vocabularies: `SelectedIndex` is the focused segment, while `ActiveIndices`/`ActiveItems` are the visually active set. They always agree in Single mode. In Multiple mode a click updates the active set and `SelectedIndex` follows the segment that was last switched on; turning off the focused segment moves it to the lowest remaining active index, or -1 when nothing stays active. Every change to the focused segment raises `SelectedIndexChanged`, so subscribers can always use `SelectedIndex` to point at an active segment.
- A selection invalidated by a collection change goes through the `SelectedIndex` property: the active set is cleared and `SelectedIndexChanged` fires once (no change, and therefore no event, when nothing was focused). This happens when `Items` is replaced, when `DataSource` changes to a different underlying list object, when `SelectionMode` is switched, and when a bound list shrinks past the focused segment. Adding or removing items while bound keeps a segment that is still in range and only prunes out-of-range indices from the active set. Assigning a `SelectedValue` that no segment carries takes the same route instead of leaving the old button selected.
- Keyboard: Left/Right move the focused segment (Right wraps to segment 0 after the last one, Left stops at 0), Enter/Space toggles the active state of the focused segment and raises `ItemClicked`. The focus visual is drawn when the control is focused and focus cues are shown. `TabStop` is true by default.
- When disabled, hover feedback is suppressed and the active segment's text uses TextOnAccentDisabled with the Primary appearance, TextFillDisabled otherwise.
- Data binding and the designer smart tag behave exactly as for FluentListBox; see the collections and data controls reference.
- When the bound source or `Items` changes, the segment rectangles are relaid out immediately, so a click that arrives before the next repaint still hits the correct segment.
- The default `Items` collection is a `FluentItemList`: single-item edits and the batch methods (`AddRange`/`InsertRange`/`RemoveRange`/`Sort`) report back to the control, and a whole batch reports once, so a bulk fill repaints once. When the list shrinks, active indices past the new count are pruned and an out-of-range focused segment is cleared through the public `SelectedIndex` property, raising `SelectedIndexChanged` once. Edits to an external list assigned to `Items` are invisible to the control — call `RefreshItems()` after editing such a list.

## FluentProgressButton

Progress button (derives from FluentButton): an ordinary button while idle that paints a determinate bar or an indeterminate sliding segment inside itself once work starts, and stops accepting clicks while doing so. Suited to upload, submit and sync actions where the click both starts the work and reports it in place.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IsProgressing | bool | false | Whether the progress visual is active; setting true starts the internal animation timer and swallows Click. |
| ProgressStyle | FluentProgressStyle | FluentProgressStyle.Continuous | Progress visual: determinate bar or indeterminate sliding segment. |
| ProgressValue | double | 0 | Current value; assignment is clamped to [0, ProgressMaximum]. |
| ProgressMaximum | double | 100 | Upper bound; a value of 0 or less becomes 1 and ProgressValue is re-clamped. |
| ProgressThickness | float | 3f | Bar thickness in logical pixels at 96dpi, scaled by DPI when drawn; minimum 1f. |

See the FluentButton section for the inherited `Appearance`, `Icon` and `CornerRadius`; note this control still inherits the `Secondary` appearance default.

`FluentProgressStyle`:

| Member | Meaning |
| --- | --- |
| Continuous | Determinate: the bar length follows ProgressValue / ProgressMaximum. |
| Cyclic | Indeterminate: a segment spanning 34% of the width glides across the button. |

### Events

No new events; the standard WinForms events are inherited. While progressing, `OnClick` returns early, so `Click` never fires, and there is no "progress finished" event.

### Methods

| Method | Description |
| --- | --- |
| void StartProgress() | Resets ProgressValue to 0 and enters the progressing state; equivalent to `IsProgressing = true`. |
| void StopProgress() | Leaves the progressing state and resets ProgressValue to 0. |
| void Increment(double value) | Adds to the current value, still clamped to [0, ProgressMaximum]. |

### Example

```csharp
var upload = new FluentProgressButton
{
    Text = "Upload",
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
            upload.StopProgress();       // not automatic: you must call it
            upload.Text = "Completed";
        }
    };
    t.Start();
};

// Indeterminate: use the sliding animation when the duration is unknown
var sync = new FluentProgressButton { Text = "Sync", Icon = SymbolRegular.ArrowSync24, ProgressStyle = FluentProgressStyle.Cyclic };
sync.Click += (s, e) => sync.StartProgress();
Controls.Add(upload);
Controls.Add(sync);
```

### Notes

- The bar sits against the inside of the bottom edge and is drawn through a rounded-rectangle clip, so it never leaks past the corners. Color: TextOnAccentPrimary when `Appearance` is Primary (light on accent), otherwise SystemAccentColorPrimary.
- In Continuous mode the bar is painted whenever `ProgressValue > 0`, even without entering `IsProgressing`; the Cyclic slider is only visible while `IsProgressing = true` and ignores `ProgressValue` entirely.
- The animation runs on an internal WinForms Timer with a fixed 40ms interval, advancing 0.02 per tick, so it runs on the UI thread; updates coming from a background thread must be marshalled back with Invoke. The timer is disposed with the control.
- The progressing state only blocks clicks; the button is not greyed out automatically. Set `Enabled = false` yourself if the disabled look is required.
- Reaching the maximum does not stop the animation on its own, so call `StopProgress()`; to reuse the button as a cancel affordance, the logic has to be split around `IsProgressing` manually.

## FluentShield

Shield status badge: a two-segment read-only badge where the dark left segment names what is being reported and the colored right segment carries the verdict; the control sizes itself to its content. Use it for build status, versions, licenses and health indicators; compared with FluentLabel it brings two semantically colored segments.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Subject | string | "build" | Left segment (what is being reported); null becomes an empty string and the size is recomputed. |
| Status | string | "passing" | Right segment (the verdict); this is the DefaultProperty and null also becomes an empty string. |
| Appearance | ControlAppearance | ControlAppearance.Success | Chooses the color of the right segment, mapping listed in the Notes; changes color only, never size. |
| Icon | SymbolRegular | SymbolRegular.Shield24 | 12px glyph drawn before the subject; SymbolRegular.Empty hides it and recomputes the size. |
| CornerRadius | float | FluentGraphics.ControlCornerRadius(4f) | Badge corner radius; assignments are clamped to non-negative. |

### Events

None: this is a pure display control that reacts to neither clicks nor hovering.

### Methods

| Method | Description |
| --- | --- |
| void SizeToContent() | Resizes the badge from "padding + glyph + both segments"; minimum width 24px. |
| Size GetPreferredSize(Size) | Returns the same content-driven size, used by TableLayoutPanel/FlowLayoutPanel. |

### Example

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

var license = new FluentShield { Subject = "license", Status = "MIT" };          // Secondary: both segments share one dark fill
var broken = new FluentShield { Subject = "health", Status = "failing", Appearance = ControlAppearance.Danger, Icon = SymbolRegular.Empty };

Controls.Add(build);
Controls.Add(version);
Controls.Add(license);
Controls.Add(broken);
```

### Notes

- The wording comes from `Subject`/`Status`. The inherited `Text` property is an alias of `Status`: `shield.Text = "1.7.0"` is the same as assigning `Status`, and reading it returns the verdict segment. It is marked `Browsable(false)` and hidden from serialization, so it never duplicates `Status` in the property window and the designer still writes `Status`.
- The constructor sets `AutoSize = true`, `TabStop = false`, the default cursor and a transparent background. Measuring uses the BodyStrong weight with 8px horizontal padding, a 12px glyph box and a 6px segment gap, all logical pixels scaled by DPI; height is Max(20, font height + 6). After changing `Font`, call `SizeToContent()`.
- Right segment fill mapping: Success→SystemFillSuccess, Danger→SystemFillCritical, Caution→SystemFillCaution, Info→SystemFillAttention, Primary→AccentFillDefault, Dark/Light→fixed dark/light grey, Secondary and Transparent→ControlStrongFillDefault. The verdict text color is picked automatically between dark and light from the fill luminance so it stays readable.
- The left segment always uses the dark ControlStrongFillDefault fill with TextOnAccentPrimary text, so `Appearance` never changes it.
- When the width is set by hand, the verdict text stays right aligned against the inner padding while the subject segment width remains content driven; a width smaller than the content makes the two segments overlap, so prefer the auto size.
- With `Enabled = false` both fills are blended onto the backdrop at roughly 38% opacity and the text becomes the disabled color: the badge fades rather than disappears. Theme changes repaint automatically.

## FluentGotoTop

Scroll jump button (derives from FluentButton): each activation glides a scrollable target a fixed distance with an eased animation, in either direction. Useful next to long lists, log panes or rich text as a scroll helper. Note that it does not jump to the very top: one click moves `Step` pixels.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Target | Control | null | The control that gets scrolled; the designer offers a dropdown of controls on the same form (ReferenceConverter). Clicking does nothing while it is unset. |
| Step | int | 96 | Distance travelled per activation, in device pixels; assignments are clamped to at least 1. |
| Duration | int | 220 | Glide length in milliseconds; 0 jumps instantly with no animation; assignments are clamped to non-negative. |
| Direction | FluentGotoTopDirection | FluentGotoTopDirection.Up | Scroll direction; while the icon is still a built-in arrow it also swaps to ArrowUp24/ArrowDown24, a custom icon is left untouched. |
| IsScrolling | bool | false | Read-only; whether a glide is still running. |

See the FluentButton section for the inherited `Appearance`, `Icon` and `CornerRadius`.

`FluentGotoTopDirection`:

| Member | Meaning |
| --- | --- |
| Up | Scrolls towards the top (negative offset). |
| Down | Scrolls towards the bottom (positive offset). |

### Events

No new events; the standard WinForms events are inherited. `Click` is raised before the scroll starts, so a handler can still change `Target` or `Step` for this activation.

### Methods

| Method | Description |
| --- | --- |
| void PerformGoto() | Performs one scroll manually; returns silently when Target is null or disposed. Calling it again interrupts the running glide and starts a fresh one. |

### Example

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
gotoTop.Click += (s, e) => Console.WriteLine("Scrolled up " + gotoTop.Step + " pixels");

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

### Notes

- The constructor clears `Text` and sets `Icon` to ArrowUp24, so the button is icon-only by default; with the inherited auto sizing that leaves barely more than the horizontal padding, so set an explicit `Size` (40x40 is a good starting point) or give it `Text`.
- Assigning `Direction` only swaps the glyph while the icon is still one of the built-in arrows (ArrowUp24/ArrowDown24). Once you set `Icon` to something else, changing `Direction` leaves it alone and only the scroll direction changes.
- The glide is driven by a WinForms Timer ticking every 15ms with a cubic ease-out curve (1 - (1 - t)^3), scrolling the delta between eased positions and settling the remainder at the end; `Duration = 0` moves in a single step. `IsScrolling` is true for the duration of the animation.
- The runtime type of `Target` decides how it scrolls: a ScrollableControl with `AutoScroll` uses `AutoScrollPosition`; ListBox uses `TopIndex`; DataGridView uses `FirstDisplayedScrollingRowIndex`; TextBox/RichTextBox receive an EM_LINESCROLL message in lines; TreeView walks visible nodes into `TopNode`; anything else receives a WM_MOUSEWHEEL message (120 units per notch). The target must be one of those or handle wheel messages itself, otherwise nothing moves.
- `Step` is expressed in device pixels and is not scaled by DPI; raise it proportionally on high-DPI displays to keep the same visual distance.
- The button does not own the target's lifetime: if the target is disposed first, later activations silently do nothing, and a null Target is likewise not an error.

## FluentLabel

Fluent-style text label (derives from Label): uses the secondary text color by default and changes color automatically with the theme and the disabled state.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| UseSecondaryColor | bool | true | true uses the secondary text color (TextFillSecondary), false uses the primary text color (TextFillPrimary) |

### Events

No additional events; inherits the standard WinForms events.

### Example

```csharp
var caption = new FluentLabel
{
    Text = "This setting takes effect on the next start",
    AutoSize = true
};
var title = new FluentLabel
{
    Text = "General settings",
    UseSecondaryColor = false,
    AutoSize = true
};
Controls.Add(caption);
Controls.Add(title);
```

### Notes

- When the control is disabled (`Enabled = false`) it automatically switches to the disabled text color (TextFillDisabled), regardless of `UseSecondaryColor`.
- The constructor sets `UseMnemonic = false`, so a `&` in the text is displayed literally and is not interpreted as a mnemonic.
- Internally `UseCompatibleTextRendering` (GDI+ rendering) is enabled so that text alpha is correct over system backdrops such as Mica.

## FluentSeparator

Fluent-style separator line: a 1px thin line whose color comes from the theme's divider color (DividerStrokeDefault).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Orientation | Orientation | Orientation.Horizontal | Direction of the separator; a vertical line is drawn when set to Vertical |

### Events

No additional events; inherits the standard WinForms events.

### Example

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

### Notes

- Default size 100x1, `TabStop = false`, transparent background; the line is drawn at the midpoint of the control's width/height.
- For a vertical line you need to set `Width` to 1 (or another small value) manually and provide a `Height`.

## FluentAnchor

Relative-positioning container (derives from Panel): places the first child control at a relative position, in the range 0 to 1, within the available space.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| RelativePosition | PointF | (0.5f, 0.5f) | Relative position of the child control; X/Y take values from 0 to 1. (0,0) is top-left, (0.5,0.5) is centered, (1,1) is bottom-right |

### Events

No additional events; inherits the standard WinForms events.

### Example

```csharp
var anchor = new FluentAnchor
{
    Dock = DockStyle.Fill,
    RelativePosition = new PointF(1f, 1f) // bottom-right corner
};
anchor.Controls.Add(new FluentButton
{
    Text = "Next",
    Appearance = ControlAppearance.Primary
});
Controls.Add(anchor);
```

### Notes

- Only `Controls[0]` (the first child control) is laid out; other child controls are unaffected. The position is computed as `(container size - child size) * relative value` and clamped to non-negative.
- The background is transparent and the container draws nothing itself; layout is redone automatically when the container size changes.

## FluentRatingControl

Star rating control: interactive five-pointed-star rating with hover preview and read-only display.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Value | int | 0 | Current rating (number of lit stars); automatically clamped to 0~Maximum |
| Maximum | int | 5 | Total number of stars; minimum is 1 |
| ReadOnly | bool | false | Read-only mode: does not react to clicks or hovering, and the cursor reverts to the default arrow |

### Events

- `ValueChanged` (EventHandler): raised when `Value` changes.

### Example

```csharp
var rating = new FluentRatingControl
{
    Maximum = 5,
    Value = 3,
    Size = new Size(160, 32)
};
rating.ValueChanged += (s, e) =>
{
    Console.WriteLine("Current rating: " + rating.Value);
};
Controls.Add(rating);

var showOnly = new FluentRatingControl { Value = 4, ReadOnly = true };
Controls.Add(showOnly);
```

### Notes

- While the mouse hovers over the control, the number of stars that would be selected is previewed in the accent color, and the actual value is restored after the pointer leaves; a left click on the Nth star sets `Value` to N.
- The star size is derived automatically from the control size (`Min(Height-4, (Width-4)/Maximum)`), and the default size is 140x28; after changing `Maximum` it is a good idea to widen the control accordingly.
- Lowering `Maximum` clamps an out-of-range `Value` back to the new limit and raises `ValueChanged`, and a hover preview pointing at stars that no longer exist is cleared instead of leaving a partial highlight behind.

## FluentThumbRate

Thumbs-up / thumbs-down either-or feedback control: a pair of thumb icons, where the selected one is highlighted in the accent color.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Value | int | 0 | Feedback state: 1 = like, -1 = dislike, 0 = not rated; assignment is automatically clamped to [-1, 1] |

### Events

- `ValueChanged` (EventHandler): raised when `Value` changes.

### Example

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

### Notes

- Clicking the already-selected thumb again clears the feedback (`Value` returns to 0); like and dislike are mutually exclusive.
- Default size 72x32; the two click areas are 32x28 each, aligned to the left and to the right respectively, and a light background is shown on hover.

## FluentArc

Arc control: draws a ring segment with round end caps, typically combined with other elements to build progress-ring or spinner-style visual effects.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| StartAngle | float | 0f | Start angle in degrees, following the GDI+ convention: 0 degrees points to 3 o'clock and clockwise is positive |
| EndAngle | float | 270f | End angle in degrees; the arc is drawn from StartAngle to EndAngle |
| Thickness | float | 4f | Stroke thickness of the arc (pixels) |
| ArcColor | Color | Color.Empty | Arc color; when Empty the theme's accent color (SystemAccentColorPrimary) is used |

### Events

No additional events; inherits the standard WinForms events.

### Example

```csharp
var arc = new FluentArc
{
    Size = new Size(48, 48),
    StartAngle = -90f,
    EndAngle = 180f,   // draws 270 degrees clockwise starting from 12 o'clock
    Thickness = 5f
};
Controls.Add(arc);
```

### Notes

- Nothing is drawn when the swept angle (`EndAngle - StartAngle`) is close to 0; the end caps are round (LineCap.Round).
- The control has no animation of its own; periodically modifying `StartAngle`/`EndAngle` from a Timer is enough to implement a spinning loader ring.
- `TabStop = false`: it is a pure display control and does not take part in the Tab focus cycle.

## FluentTag

Tag chip: a small rounded chip with an optional leading glyph and a trailing remove button, sized to its content. It is normally hosted by FluentTagContainer for the wrapping layout, but a chip can also be placed on any container as a clickable, removable marker.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | "" | Chip caption, overridden from Control.Text; assigning recomputes the size. |
| Icon | SymbolRegular | SymbolRegular.Empty | 14px glyph to the left of the text; Empty shows none, assigning recomputes the size. |
| Appearance | ControlAppearance | ControlAppearance.Secondary | Primary paints a solid accent fill with no border; every other value paints a light fill with a border. |
| CanRemove | bool | true | Whether the trailing remove button is shown; once assigned explicitly, the container's CanRemoveTags policy no longer overrides this chip. |
| CornerRadius | float | FluentGraphics.ControlCornerRadius(4f) | Chip corner radius; assignments are clamped to non-negative. |
| AutoSize | bool | true | Enabled by the constructor; when turned off you size the chip yourself and the text is ellipsis-trimmed. |

### Events

| Event | Description |
| --- | --- |
| TagClicked | Raised when the left button is released over the chip outside the remove zone while the control is enabled; this is the DefaultEvent. |
| Removing | EventHandler&lt;FluentTagCancelEventArgs&gt;: raised before a removal; the argument's `Tag` points at this chip and setting `Cancel = true` stops the removal. |
| Removed | EventHandler: raised by RequestRemove only when the chip's direct parent is not a FluentTagContainer. |

### Methods

| Method | Description |
| --- | --- |
| void RequestRemove() | Runs the sequence: raise Removing (cancellable) → detach from the parent → raise Removed → Dispose. When the parent is a FluentTagContainer the work is delegated to its RemoveTag, which raises the container's TagRemoved instead, so this chip's Removed never fires. |
| void SizeToContent() | While AutoSize is true, resizes from "padding + glyph + text + remove zone"; minimum 24x22. |
| Size GetPreferredSize(Size) | Returns the same content size, ignoring the proposed value; the container lays out through it. |

### Example

```csharp
var plain = new FluentTag { Text = "fluent" };

var primary = new FluentTag
{
    Text = "winforms",
    Appearance = ControlAppearance.Primary,
    CanRemove = false            // pinned item: no remove button
};

var typed = new FluentTag { Text = "design tokens", Icon = SymbolRegular.Tag24, Appearance = ControlAppearance.Info };
typed.TagClicked += (s, e) => FilterBy(typed.Text);
typed.Removing += (s, e) =>
{
    if (!ConfirmDelete()) e.Cancel = true;    // veto the removal
};
typed.Removed += (s, e) => Console.WriteLine("Removed (only raised outside a container host)");

Controls.Add(plain);
Controls.Add(primary);
Controls.Add(typed);
```

### Notes

- The remove hotspot is a fixed 18px strip on the right; the close glyph is 12px and centered, and it brightens from the secondary to the primary text color on hover. Clicking that strip runs RequestRemove and does not raise `TagClicked`.
- Size composition: 10px of horizontal padding on each side, a 14px glyph plus 4px spacing, an 18px remove zone, minimum 24x22 with height Max(22, font height + 10). The constructor sets Height to 26 first and then calls SizeToContent, so the final height is driven by the font.
- Keyboard: with focus, Delete or Back is equivalent to clicking the remove button (still passing through the cancellable `Removing`); Enter and Space do nothing. `TabStop` is true by default and the focus visual is drawn when focus cues are shown.
- Non-Primary appearances use the ControlAltFill family (darkening through the hover and pressed states) plus a CardStrokeDefaultSolid border; the Primary appearance uses the same fill and TextOnAccent foreground as buttons.
- When hosted by a container, the effective `CanRemove` initial value comes from the container's `CanRemoveTags` unless the chip was assigned explicitly before being added; the container disposes the chip, so do not reuse an instance after it was removed.

## FluentTagContainer

Tag host (derives from Panel): lays FluentTag chips out in a wrapping flow and can collapse whatever does not fit into a `+N` overflow chip through `MaxRows`. Suited to keywords, recipients, attachments and other tag sets that may exceed one line.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Gap | int | 6 | Horizontal and vertical distance between chips in pixels; assignments are clamped to non-negative, relayout the chips and repaint the container surface. |
| MaxRows | int | 0 | Row cap; 0 means unlimited and shows every tag; assignments are clamped to non-negative, relayout and repaint the container surface. |
| CanRemoveTags | bool | true | Container-wide remove policy, applied to every chip that has not assigned CanRemove itself. |
| Tags | ReadOnlyCollection&lt;FluentTag&gt; | empty collection | Read-only view of the hosted chips; any attempt to mutate it throws `NotSupportedException`. |
| HiddenCount | int | 0 | Read-only number of tags collapsed behind the `+N` chip. |
| Padding | Padding | 6 | Content padding set by the constructor; it participates in wrapping and overflow measurement. |

### Events

| Event | Description |
| --- | --- |
| TagAdded | EventHandler&lt;FluentTagEventArgs&gt;: raised after AddTag succeeds, with the new chip in `Tag`; this is the DefaultEvent. |
| TagRemoved | EventHandler&lt;FluentTagEventArgs&gt;: raised by RemoveTag after the relayout but before the chip is disposed, so handlers can still read Text and the other properties of the removed chip. |
| OverflowClicked | Raised when the left button is pressed on the `+N` chip, with a plain EventArgs; the container does not expand anything by itself. |

### Methods

| Method | Description |
| --- | --- |
| FluentTag AddTag(string text) | Creates a FluentTag with only Text set, hosts it and returns the instance. |
| FluentTag AddTag(FluentTag tag) | Hosts an existing chip (applies the remove policy, adds it to Controls, relayouts) and returns the same instance; throws ArgumentNullException when tag is null. |
| void RemoveTag(FluentTag tag) | Detaches, relayouts, raises TagRemoved and disposes the chip; returns silently for null or for a tag that is not hosted here. |
| void ClearTags() | Calls RemoveTag for every hosted chip, so TagRemoved fires once per tag. |

### Example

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
tags.AddTag("backdrop");                       // no room left on row 2, collapsed into +N

tags.TagAdded += (s, e) => Console.WriteLine("Added: " + e.Tag.Text);
tags.TagRemoved += (s, e) => Console.WriteLine("Remaining: " + tags.Tags.Count);
tags.OverflowClicked += (s, e) =>
{
    tags.MaxRows = 0;                          // "show all" is yours to implement
    tags.Height = 240;
};

var editable = new FluentTagContainer { Dock = DockStyle.Top, CanRemoveTags = true };
var fresh = editable.AddTag("tag " + (editable.Tags.Count + 1));
fresh.TagClicked += (s, e) => BeginRename(fresh.Text);

Controls.Add(tags);
Controls.Add(editable);
```

### Notes

- Chips have two equivalent entry points: calling `AddTag`, or placing a `FluentTag` into the container's `Controls` (which is what designer-generated code does). The second path is adopted automatically - the chip is tracked in `Tags`, given the container removal policy, laid out with the others and raises `TagAdded`. Likewise `Controls.Remove` and `RemoveTag` share one route: no dangling entry is left and `TagRemoved` fires exactly once. When the container itself is disposed, children detach without notifying subscribers.
- `Tags` is a `ReadOnlyCollection<FluentTag>` view; mutate the chips through `AddTag`/`RemoveTag` or through `Controls`.
- Wrapping is measured against `Width - Padding` and depends only on the container width and `MaxRows`, not on `Height`. If the height is too small the trailing rows are clipped, so size the container yourself.
- Once `MaxRows` is reached, a `+N` chip (N = HiddenCount, at least 34px wide, as tall as the current row with a 22px floor) is painted in the remaining space of the last row and the rest of the chips are set to `Visible = false`. If there is no room for that chip, it takes over the rectangle of the last placed chip - cutting its width to the available right edge - and hides that chip instead (with a single chip present it falls back to starting at Padding.Left).
- The overflow chip is only painted on the container surface, it is not a child control: it is clickable solely while `HiddenCount > 0`, and clicking it does not expand the list, so respond to `OverflowClicked` by relaxing `MaxRows` or growing the container. Because the container paints it, changing `Gap` relayouts and repaints the whole container just like changing `MaxRows`, and the chip moves to its new position at once.
- Remove-button visibility follows "the chip wins": the container `CanRemoveTags` only affects chips that never assigned `CanRemove` themselves, and explicitly configured chips keep their own value.
- The container is a double-buffered UserPaint panel with a transparent background that subscribes to theme changes and repaints on its own. Chip heights come from `FluentTag.GetPreferredSize` and all chips in a row are stretched to that row's maximum height.

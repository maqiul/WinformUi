# Dialog and Popup Controls

This document covers the dialogs and popups in WinformUi: `FluentMessageBox` (a Fluent message box), `FluentContentDialog` (a modal in-form content dialog), `FluentFlyout` (an anchored popup), `FluentPopupForm` (a borderless rounded popup form), `FluentDrawer` (a slide-in side panel) and `FluentToolTip` (a Fluent-styled tooltip). All of them live in the `WinformUi.Controls` namespace. The example code omits the `using` lines; when using it, import namespaces such as `System`, `System.Drawing`, `System.Windows.Forms`, `WinformUi.Controls`, `WinformUi.Theming`.

## FluentMessageBox

A Fluent message box: a static class that pops a borderless, rounded, theme-aware modal dialog with
an optional severity glyph and title on top and a button footer under a divider line, returning a
`DialogResult` synchronously.

### Methods

| Overload | Description |
| --- | --- |
| `static DialogResult Show(string text)` | Body text only: no title, no icon, a single OK button. |
| `static DialogResult Show(string text, string title)` | With a title and a single OK button. |
| `static DialogResult Show(IWin32Window owner, string text, string title, MessageBoxButtons buttons, MessageBoxIcon icon)` | Full overload. A null `owner` falls back to the application's active form (or screen centering when there is none); `buttons` selects the button set; `icon` selects the severity glyph beside the title. |

Both parameters are standard WinForms enums:

| MessageBoxButtons | Buttons (left to right) | Primary |
| --- | --- | --- |
| OK | OK | OK |
| OKCancel | OK, Cancel | OK |
| YesNo | Yes, No | Yes |
| YesNoCancel | Yes, No, Cancel | Yes |
| RetryCancel | Retry, Cancel | Retry |
| AbortRetryIgnore | Abort, Retry, Ignore | Retry |

| MessageBoxIcon | Glyph | Color |
| --- | --- | --- |
| None | Not drawn | — |
| Information | Info symbol | `SystemFillAttention` |
| Warning | Warning triangle | `SystemFillCaution` |
| Error | Error circle | `SystemFillCritical` |
| Question | Question mark | `SystemFillAttention` |

### Example

```csharp
// The simplest notice
FluentMessageBox.Show("Saved to the clipboard");

// A confirmation
if (FluentMessageBox.Show(null, "This cannot be undone. Continue?", "Delete record",
        MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
{
    DeleteSelected();
}

// Owned by a parent form for positioning and ownership
DialogResult result = FluentMessageBox.Show(this, "The request failed. Retry?", "Offline",
    MessageBoxButtons.RetryCancel, MessageBoxIcon.Error);
```

### Notes

- The dialog is `FormBorderStyle.None` with a rounded Region, `ShowInTaskbar = false`,
  `TopMost = true`, `StartPosition = CenterParent`; it is 440 pixels wide and its height follows the
  wrapped body text.
- The primary button uses `ControlAppearance.Primary` and becomes the `AcceptButton` (Enter); the
  button carrying `DialogResult.Cancel` becomes the `CancelButton` (Esc). Button captions are the
  English OK/Cancel/Yes/No/Retry/Abort/Ignore — use `FluentContentDialog` when you need localized
  captions.
- `Show` is a blocking modal call whose return value is the button clicked; the internal dialog
  instance is disposed before it returns.
- When both the title and the icon are empty the header is skipped and the dialog is more compact; a
  title without an icon renders the text alone.
- The message box background always tracks the current theme palette: even if the light/dark theme is
  switched after this instance was constructed, the box repaints in the new theme rather than keeping
  the old surface color.

## FluentContentDialog

Fluent content dialog: lays a smoke-colored overlay over the form's client area, shows a rounded dialog panel in the center, and has up to three buttons at the bottom (primary button / secondary button / close button).

Note: it is a plain class — **not a Form and not a Control**; `Show` does not block and does not return a `DialogResult`; the result is obtained through the button events.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | null | Dialog title (Subtitle font). |
| Content | Control | null | Content control, placed below the title; its width is forced to the panel width minus 48, and its height is `max(Content.Height, 60)`. |
| PrimaryButtonText | string | null | Text of the primary (accent-color) button; if empty, the button is not created. |
| SecondaryButtonText | string | null | Text of the secondary button; if empty, the button is not created. |
| CloseButtonText | string | "Close" | Text of the close button; set it to an empty string to hide the button. |

### Events/Methods

| Member | Signature | Description |
| --- | --- | --- |
| PrimaryButtonClick | event EventHandler | Raised when the primary button is clicked; the dialog then closes automatically. |
| SecondaryButtonClick | event EventHandler | Raised when the secondary button is clicked; the dialog then closes automatically. |
| CloseButtonClick | event EventHandler | Raised when the close button is clicked; the dialog then closes automatically. |
| Closed | event EventHandler | Raised after the dialog closes (via any button or a click on the overlay). |
| Show | void Show(Form owner) | Shows the dialog inside the given form; returns immediately and does not block. Repeated calls, or a null owner, are ignored. |
| Close | void Close() | Removes and destroys the overlay, and raises Closed. |

### Example

```csharp
var content = new Panel { Size = new Size(360, 90), BackColor = Color.Transparent };
var input = new FluentTextBox { Width = 360, PlaceholderText = "Project name", Location = new Point(0, 28) };
content.Controls.Add(new FluentLabel { Text = "Enter a name for the new project:", AutoSize = true, Location = new Point(0, 0) });
content.Controls.Add(input);

var dialog = new FluentContentDialog
{
    Title = "Create project",
    Content = content,
    PrimaryButtonText = "Create",
    SecondaryButtonText = "Cancel",
    CloseButtonText = "Close"
};

// Get the "result" through events: read the input in the primary-button handler, do the wrap-up in Closed
dialog.PrimaryButtonClick += (s, e) => Console.WriteLine("Creating project: " + input.Text);
dialog.SecondaryButtonClick += (s, e) => Console.WriteLine("User cancelled");
dialog.Closed += (s, e) => Console.WriteLine("Dialog closed");

dialog.Show(this);   // this is the current Form; non-blocking, code keeps executing

// You can also close it explicitly from business code
// dialog.Close();
```

### Notes

- Clicking the smoke-colored overlay (the area outside the dialog) is a light dismissal: it calls `Close()` directly and raises only `Closed`, never any button event.
- All three buttons close the dialog automatically, so there is no need to call `Close()` again from an event handler; for scenarios such as "validation failed, keep the dialog open", use a custom form instead.
- `Show` sets the Content's `DoubleBuffered` to true via reflection, to avoid transparent holes appearing in the content controls under a Mica background; the Content is reparented into the dialog panel, and `Close` only detaches it from the panel instead of disposing it with the panel, so the same content control can be shown again in the next `Show`. Calling `Close` after the host form has been disposed returns safely instead of throwing.
- The overlay and the dialog panel both copy the palette as they are built in `Show`, so each of them subscribes to theme changes: switching the theme while the dialog is open recolors the smoke overlay and the surface immediately, without waiting for the next `Show`.
- When the owner form closes, the dialog closes itself first: the content control is detached from the overlay before it is disposed, so it is not destroyed along with the overlay, its `Parent` returns to `null`, and the instance is handed back to the caller for reuse.
- The dialog width follows a shrinking owner but never collapses to a negative or invisible size on a very narrow host: it keeps a 240-pixel minimum.

## FluentFlyout

Fluent flyout: puts any content control into a rounded popup form, shown anchored below a control, and closes automatically when it loses focus.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Content | Control | null | Flyout content; the popup form's client size is the content size plus 8px on every side. |

### Events/Methods

| Member | Signature | Description |
| --- | --- | --- |
| Closed | event EventHandler | Raised after the popup form closes (including a light dismissal). |
| ShowAt | void ShowAt(Control anchor) | Pops up below the anchor control; ignored if already open, or if Content or anchor is null. |
| Close | void Close() | Closes the flyout. |

### Example

```csharp
var anchorButton = new FluentButton { Text = "More actions", AutoSize = true, Location = new Point(24, 24) };
Controls.Add(anchorButton);

var content = new Panel { Size = new Size(240, 96) };
content.Controls.Add(new FluentLabel
{
    Text = "Quick actions",
    AutoSize = true,
    UseSecondaryColor = false,
    Location = new Point(12, 10)
});
var action = new FluentButton { Text = "Rename", AutoSize = true, Location = new Point(12, 40) };
content.Controls.Add(action);

var flyout = new FluentFlyout { Content = content };
action.Click += (s, e) => flyout.Close();
flyout.Closed += (s, e) => Console.WriteLine("Flyout closed");
anchorButton.Click += (s, e) => flyout.ShowAt(anchorButton);
```

### Notes

- Internally hosted by a `FluentPopupForm`: clicking outside the flyout (the form deactivating) closes it automatically, and Esc also closes it.
- When there is not enough room below, it automatically flips to above the anchor, and it never extends past the right edge of the screen work area.
- The content control is reparented into the popup form; closing the form disposes the content, so mind the lifetime before reusing content.

## FluentPopupForm

Borderless rounded popup form: the shared popup host used by ComboBox, AutoSuggestBox and the various picker controls, with a Fluent overlay surface (rounded corners, stroke, shadow).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| NoActivate | bool | false | When true the popup does not steal focus (it intercepts WM_MOUSEACTIVATE) and does not close automatically on deactivation; intended for suggestion lists that must keep focus while typing. |

### Events/Methods

| Member | Signature | Description |
| --- | --- | --- |
| ShowBelow | void ShowBelow(Control anchor, int popupHeight, int popupWidth = 0) | Positions below the anchor and shows modelessly with the anchor's form as owner; when popupWidth is 0, `max(anchor.Width, 120)` is used. |

Everything else is inherited from `Form` (`Show`, `Close`, `FormClosed`, etc.).

### Example

```csharp
var anchorButton = new FluentButton { Text = "Choose", AutoSize = true, Location = new Point(24, 24) };
Controls.Add(anchorButton);

var popup = new FluentPopupForm();
var list = new FluentDropDownList
{
    Items = new List<string> { "Option one", "Option two", "Option three" },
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

### Notes

- Set at construction time: borderless, not shown in the taskbar, `TopMost = true`, manual positioning, DPI scaling, class shadow (CS_DROPSHADOW), and `AcrylicBackgroundFillDefault` as the background.
- By default (`NoActivate = false`) the form calls `Close()` as soon as it deactivates, and Esc also closes it; the rounded Region is reapplied whenever the form is shown or its size changes.
- The popupHeight of `ShowBelow` is the total form height; when there is not enough space below, it automatically pops up above the anchor instead.

## FluentDrawer

A Fluent drawer: a side panel that slides in from one edge of its container, optionally laying a click-to-close dim overlay behind it. Use it for secondary content that does not deserve a dialog (filter criteria, a property list, auxiliary navigation). Where it differs from `FluentContentDialog`: it is not centered, it does not block, and it **is a `Panel`** — whatever container it sits in is exactly the client area it covers, and content controls go straight into its `Controls`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Placement | FluentDrawerPlacement | Left | The edge the panel slides out from. Left/Right stretch it to the host's height and `PanelWidth` is its width; Top/Bottom stretch it to the host's width and `PanelWidth` is its height. |
| PanelWidth | int | 280 | Panel thickness measured from that edge, clamped to a minimum of 24 on assignment. The unit is device pixels — no DPI scaling is applied. |
| Duration | int | 240 | Slide length in milliseconds, clamped to a minimum of 0; 0 snaps open and closed without starting the timer. |
| ShowScrim | bool | true | Whether a dim overlay is laid under the panel; setting it false while running removes an existing overlay immediately. |
| ScrimOpacity | double | 0.55 | How strongly the overlay darkens the content, 0 to 1 (values outside are clamped). Effective alpha = round(opacity × 255 × animation progress). |
| CloseOnScrimClick | bool | true | A click on the overlay closes the panel (only honored when fully open). |
| CloseOnEscape | bool | true | Escape closes the panel; implemented through `ProcessCmdKey`, so focus must be on the drawer or somewhere in its host chain. |
| IsOpen | bool | false | Read-only; becomes true only after the slide-in has fully completed. |
| IsAnimating | bool | false | Read-only; whether a slide is currently running. |

Everything else is inherited from `Panel`. The constructor presets `Size = new Size(280, 320)`, `Visible = false` and `TabStop = false`; the class is marked `[DefaultEvent("Opened")]`. The control writes its own `Bounds` from the host's `ClientSize`, so do not set `Dock`, `Anchor` or `Location` on a drawer.

The `FluentDrawerPlacement` enum (in `WinformUi.Controls`):

| Value | Meaning |
| --- | --- |
| Left | Slides in from the left edge (default). |
| Right | Slides in from the right edge. |
| Top | Slides in from the top edge. |
| Bottom | Slides in from the bottom edge. |

### Events

| Event | Description |
| --- | --- |
| Opening — CancelEventHandler | Raised before the slide-in starts; setting `Cancel = true` keeps the panel closed and never shows it. |
| Closing — CancelEventHandler | Raised before the slide-out starts; setting `Cancel = true` keeps it open. The prompt only happens when the panel is fully open — interrupting an in-flight slide-in does not raise it. |
| Opened — EventHandler | Raised once the panel is fully open. |
| Closed — EventHandler | Raised once the panel is fully retracted; by then `Visible` is false and the overlay is gone. |

### Methods

| Method | Description |
| --- | --- |
| `void Open()` | Slides the panel in. Returns immediately when `Parent` is null; calling it again while opening or already open resumes from the current progress instead of restarting. |
| `void Close()` | Slides the panel back out. Ignored when the panel is neither open nor mid-slide-in. |
| `void Toggle()` | Opens when closed, closes when open. |

### Example

```csharp
// Any container works as the host: the drawer only covers its client area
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

// It is a Panel: add content to Controls and place it yourself (Location or Dock)
drawer.Controls.Add(new FluentLabel { Text = "Filter criteria", AutoSize = true, Location = new Point(14, 16) });
var apply = new FluentButton
{
    Text = "Apply",
    Appearance = ControlAppearance.Primary,
    Size = new Size(88, 32),
    Location = new Point(14, 200)
};
drawer.Controls.Add(apply);

apply.Click += (s, e) => drawer.Close();
drawer.Opened += (s, e) => Console.WriteLine("Filter panel opened");
drawer.Closed += (s, e) => Console.WriteLine("Filter panel closed");

// Decide whether a dismissal is allowed while changes are pending
bool hasUnsaved = false;
drawer.Closing += (s, e) => e.Cancel = hasUnsaved;

host.Controls.Add(drawer);   // it must be inside a container first, or Open() does nothing
drawer.Open();               // use drawer.Toggle() afterwards to open and close
```

### Notes

- The host defines the coverage: a drawer is an ordinary child in its parent's `Controls`, so it slides over the **parent's client area**, not over the whole window and not over the screen. Add it to the `Form` (or to a container docked to the client area) to cover the window; add it to a `SplitContainer` panel and it only covers that panel.
- Z-order: `Open()` moves the drawer to the front of the parent's z-order (`SetChildIndex(this, 0)` internally) and puts the overlay just behind it at index 1, so both sit above the other children of that container. After closing, the drawer is merely `Visible = false` — it is not restored to its original z position.
- The overlay is a bitmap snapshot: the internal scrim control captures the parent with `DrawToBitmap` when opening and paints a black wash over that image. Content behind the overlay is therefore frozen — repaints of the controls underneath are not shown while the drawer is open. A parent resize recaptures it automatically; when the capture fails (a minimized window, for example) the layer falls back to filling with the parent's background color.
- The overlay swallows input: even with `CloseOnScrimClick = false` it still covers the content and eats clicks aimed at it. Set `ShowScrim = false` to keep the background usable — the drawer itself is not modal and blocks no input.
- `IsOpen` only flips after the animation: querying it mid-slide-in still returns false, and calling `Toggle()` at that moment takes the "open again" branch and resumes the animation instead of reversing it. Use `IsAnimating` when you need the in-between state.
- The animation ticks every 15ms with a cubic ease-out curve; reversing `Open`/`Close` mid-flight continues from the current progress (the elapsed time is back-calculated from the eased value) rather than jumping to the start.
- `PanelWidth` deliberately skips DPI scaling, so scale the thickness yourself on high-DPI displays; the drawer surface uses `LayerFillDefault` and the edge facing the content gets a 1-pixel `SurfaceStrokeFlyout` line — there is no shadow.
- The drawer repaints automatically on a theme switch (it subscribes to `ApplicationThemeManager` internally); no manual `Invalidate` is needed.
- The overlay is removed and disposed when closing completes; disposing the control stops the timer, unhooks the parent and clears the overlay, so it can simply be released with the form.
- While closed the drawer is parked just outside the host's placement edge, so its `Location` says nothing about visibility — test `IsOpen` or `Visible` instead.
- Resizing the parent while the animation is in flight no longer snaps the panel hard to its end point: the remaining travel keeps sliding against the new size, and the overlay opacity refreshes in sync.

## FluentToolTip

Fluent tooltip: a self-drawn rounded overlay appearance that replaces the system default square tooltip.

### Properties

No new public properties declared by this class; all properties of `ToolTip` are inherited. The constructor already presets `OwnerDraw = true`, `InitialDelay = 400`, `ReshowDelay = 100`, `AutoPopDelay = 8000`, which you may override as needed.

### Events/Methods

No new public events or methods declared by this class; the inherited `Popup` event (measures the text size precisely according to DPI) and `Draw` event (draws the rounded surface) are already hooked internally. For everyday use the inherited `SetToolTip(Control control, string caption)` and similar methods are all you need.

### Example

```csharp
var toolTip = new FluentToolTip();

var saveButton = new FluentButton { Text = "Save", Appearance = ControlAppearance.Primary, AutoSize = true };
toolTip.SetToolTip(saveButton, "Save the current document (Ctrl+S)");

var openButton = new FluentButton { Text = "Open", AutoSize = true };
toolTip.SetToolTip(openButton, "The tooltip follows the current theme automatically.");

// Optional: adjust the delays
toolTip.InitialDelay = 300;
toolTip.AutoPopDelay = 5000;
```

### Notes

- The size is measured with GDI at Popup time using the DPI of the associated control, and drawing uses GDI+; the two are consistent so that the text always fits exactly; do not subscribe to Draw yourself to override the appearance.
- The appearance comes from the current theme's palette (`AcrylicBackgroundFillDefault` surface + `SurfaceStrokeFlyout` stroke) and takes effect automatically after a theme switch.
- One instance can serve multiple controls; the text is a single line and does not support multi-line wrapping.

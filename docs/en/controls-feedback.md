# Feedback and Progress Controls

This chapter introduces the controls WinformUi uses to communicate status and results to the user: `FluentProgressBar`, `FluentProgressRing`, `FluentInfoBar`, `FluentBadge`, `FluentInfoBadge`, `FluentStepBar`, `FluentSnackbar`, `FluentErrorProvider`, `FluentLoadingScreen`, `FluentTaskbarProgress`, `FluentEmptyState` and `FluentSkeleton`. All types live in the `WinformUi.Controls` namespace and their colors follow the current `ApplicationThemeManager` theme automatically. The example code omits the `using` lines; when using it, import the `System`, `System.Drawing`, `System.Windows.Forms`, `WinformUi.Controls`, `WinformUi.Theming`, etc. namespaces.

## FluentProgressBar

A Fluent-style progress bar: a rounded track 4 pixels high, supporting both determinate progress and indeterminate (continuously looping) mode.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Minimum | double | 0 | Lower bound of the progress range. |
| Maximum | double | 100 | Upper bound of the progress range. |
| Value | double | 0 | Current progress, automatically clamped into the [Minimum, Maximum] interval. |
| IsIndeterminate | bool | false | When true the looping animation plays (an internal 16ms timer) and Value is ignored. |

### Events/Methods

No public events or methods declared by the control itself; it is driven through the properties above. The constructor's default size is 200×8.

### Example

```csharp
var progress = new FluentProgressBar
{
    Width = 320,
    Minimum = 0,
    Maximum = 100,
    Value = 40
};
Controls.Add(progress);

// Switch to indeterminate mode while the task progress is unknown
progress.IsIndeterminate = true;

// Switch back to determinate mode once the progress is known
progress.IsIndeterminate = false;
progress.Value = 75;
```

### Notes

- When the control is disabled (`Enabled = false`) only the track is drawn, not the progress fill.
- The track height is fixed at 4px and vertically centered within the control's height; increasing Height does not make the track thicker.
- The progress fill uses the system accent color (`Palette.SystemAccentColorPrimary`).

## FluentProgressRing

A Fluent-style progress ring: a rotating accent-colored arc that means "working, progress unknown".

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IsActive | bool | true | The rotation animation runs when true; when false the timer stops and nothing is drawn at all. |

### Events/Methods

No public events or methods declared by the control itself. The constructor's default size is 32×32; if `IsActive` is true when the handle is created the animation starts automatically.

### Example

```csharp
var ring = new FluentProgressRing
{
    Size = new Size(48, 48),
    Location = new Point(24, 24)
};
Controls.Add(ring);

// Stop when the work is done (once stopped the control draws no arc)
ring.IsActive = false;
```

### Notes

- The stroke thickness of the arc adapts to the size: `max(2, min(Width, Height) / 10)`.
- There is only an indeterminate mode, no percentage progress; use `FluentProgressBar` when you need a numeric value.

## FluentInfoBar

A Fluent info bar: a banner colored by severity, with a circular icon, a title, a body message and an optional close button.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Severity | InfoBarSeverity | Informational | Severity level; decides the background color, the icon circle's fill color and the icon glyph. |
| Title | string | "" | Bold title; when both it and Message are present they are shown on two lines. |
| Message | string | "" | Body text; when it appears alone it is vertically centered. |
| IsClosable | bool | true | Whether the close button on the right is shown. |

The `InfoBarSeverity` enum (defined in `WinformUi.Controls`):

| Value | Meaning |
| --- | --- |
| Informational | Information (attention color) |
| Success | Success (green tones) |
| Warning | Warning (caution color) |
| Error | Error (critical color) |

### Events/Methods

| Member | Signature | Description |
| --- | --- | --- |
| CloseButtonClick | event EventHandler | Raised when the close button is clicked (the control then hides itself automatically). |
| Closed | event EventHandler | Raised after the close-button click has set `Visible = false`. |

### Example

```csharp
var bar = new FluentInfoBar
{
    Severity = InfoBarSeverity.Warning,
    Title = "Low disk space",
    Message = "Less than 10% is free, consider cleaning up temporary files.",
    IsClosable = true,
    Width = 640
};
bar.CloseButtonClick += (s, e) => Console.WriteLine("User dismissed the bar");
Controls.Add(bar);
```

### Notes

- The constructor's default size is 400×52; text that is too wide is truncated with an ellipsis and never wrapped onto several lines.
- Clicking the close button only sets `Visible` to false; the control is not removed from its parent container. To remove it completely, call `Controls.Remove` and `Dispose` yourself in the `Closed` event.
- In the light theme the Warning icon uses a dark glyph to guarantee contrast; the other levels use a white glyph.

## FluentBadge

A Fluent badge: a small pill-shaped label for short texts such as "New" or "Beta".

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Content | string | "1" | The text shown inside the pill; assigning it re-measures the pill against that text. |
| Appearance | ControlAppearance | Primary | Appearance variant; decides the fill and foreground colors. |

### Events/Methods

| Method | Description |
| --- | --- |
| `void SizeToContent()` | Measures the current `Content` and writes the resulting size back to `Size`; only takes effect while `AutoSize = true`. |

The constructor presets `AutoSize = true` and measures once right away: the height is fixed at 18 DIP (scaled with DPI) and the width is measured from the text with a 24 DIP floor.

### Example

```csharp
var row = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 32 };
row.Controls.Add(new FluentBadge { Content = "New" });
row.Controls.Add(new FluentBadge { Content = "Preview", Appearance = ControlAppearance.Info });
row.Controls.Add(new FluentBadge { Content = "Beta", Appearance = ControlAppearance.Caution });
row.Controls.Add(new FluentBadge { Content = "Deprecated", Appearance = ControlAppearance.Danger });
Controls.Add(row);
```

### Notes

- Available `ControlAppearance` values: Secondary, Primary, Info, Success, Caution, Danger, Transparent, Dark, Light.
- The Secondary appearance is handled specially as a strong fill background plus inverted text color.
- The pill's corner radius is half of the height; `AutoSize` is on by default and the control measures the caption with the same font it paints with, widening the pill to the text plus 6 DIP on each side (24×18 at minimum), so "New" and "Deprecated" each fit their own word instead of being cut down to a strip of middle letters.
- With `AutoSize` off, `Width` is the caller's again; a caption that does not fit is drawn on one line and trimmed with an ellipsis rather than wrapped onto the next.

## FluentInfoBadge

A Fluent info badge: a small dot (Value ≤ 0) or numeric pill (Value > 0) colored by severity, commonly used as a corner marker on navigation items.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Value | int | 0 | Zero or a negative value draws a dot; a positive value draws a numeric pill whose size follows the measured digit width. |
| Severity | InfoBadgeSeverity | Attention | Severity level; decides the fill color. |

The `InfoBadgeSeverity` enum (defined in `WinformUi.Controls`):

| Value | Meaning |
| --- | --- |
| Attention | Attention (the default, accent-color tones) |
| Informational | Information |
| Success | Success |
| Caution | Caution |
| Critical | Critical |

### Events/Methods

No public events or methods declared by the control itself. The constructor already sizes the control as a dot (10×10 DIP, scaled with DPI), matching what `Value = 0` produces.

### Example

```csharp
// Unread red dot
var dot = new FluentInfoBadge();

// Numeric badge
var count = new FluentInfoBadge { Value = 12, Severity = InfoBadgeSeverity.Critical };

// Success-state count
var done = new FluentInfoBadge { Value = 8, Severity = InfoBadgeSeverity.Success };
```

### Notes

- Setting `Value` changes the size automatically: a positive value gives a pill measured from the digits plus 4 DIP on each side (18×16 at minimum), otherwise a 10×10 dot; the constructor and the setter run through the same arithmetic, so do not fix Size manually any more.
- The numeric text is drawn centered with the inverted color (`Palette.TextFillInverse`).

## FluentStepBar

A Fluent step bar: numbered dots strung together by a connector line, each step with a caption and an optional second description line. Use it for staged flows (setup wizards, paged forms, task pipelines). The division of labor with `FluentProgressBar` is clean: a progress bar says "how many percent is done", a step bar says "which discrete step we are on, and whether that step failed". The step bar only reports state — it does not own the Previous/Next buttons, and it is not clickable.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Steps | FluentStepCollection | empty collection | Collection giving every step caption in order (it derives from `StringCollection` and re-implements the non-generic `IList`). The step count is exactly its entry count, and mutations repaint the control automatically, see the notes. |
| Descriptions | FluentStepCollection | empty collection | Second-line descriptions, index-aligned with `Steps`, also repainting on change; a step with no entry simply draws no description. |
| StepIndex | int | 0 | Zero-based index of the current step; steps with a lower index are drawn as completed (the dot turns into a check). The setter only guarantees it is not negative, and painting keeps the current step within the steps that exist. The class is marked `[DefaultProperty("StepIndex")]`. |
| Status | FluentStepStatus | Progress | How the current step is marked, and it also affects how far the connector line is filled; see the enum table. |
| Orientation | FluentStepBarOrientation | Horizontal | The direction the steps walk in. |
| ShowDescriptions | bool | true | Whether the description line is drawn; when false nothing is painted even if `Descriptions` has entries. |

Everything else is inherited from `FluentControlBase` (that is, from `Control`). The constructor presets `Size = new Size(520, 92)`, sets `TabStop = false` and clears `ControlStyles.Selectable`.

The `FluentStepStatus` enum (in `WinformUi.Controls`):

| Value | Meaning |
| --- | --- |
| Progress | The current step is running: an accent-filled dot with its number, and the connector is filled only up to that step. |
| Success | The whole walk finished: every step, including the current one, renders as completed — checks everywhere and the connector filled end to end. |
| Error | The current step failed: only that dot switches to the critical fill with a white number; earlier steps remain completed. |

The `FluentStepBarOrientation` enum (in `WinformUi.Controls`):

| Value | Meaning |
| --- | --- |
| Horizontal | Steps run left to right, captions centered under each dot and the description one line further down. |
| Vertical | Steps run top to bottom, captions left-aligned to the right of each dot. |

### Events

No public events of its own. The control takes no focus and handles no mouse input, so clicking a step never jumps anywhere.

### Methods

No public methods of its own; it is driven purely by the properties above, and every assignment repaints immediately.

### Color sources

| Element | Theme token |
| --- | --- |
| Fill of completed and in-progress dots | `SystemAccentColorPrimary` |
| Number and checkmark inside a dot | `TextOnAccentPrimary` (white in the error state) |
| Fill of the failed current dot | `SystemFillCritical` |
| Fill/outline of a not-yet-reached dot | `ControlFillSecondary` (blended over the parent) / `ControlStrokeDefault` |
| Connector, passed section vs. upcoming section | `SystemAccentColorPrimary` vs. `DividerStrokeDefault` |
| Step caption (reached / upcoming / control disabled) | `TextFillPrimary` / `TextFillSecondary` / `TextFillDisabled` |
| Description text | `TextFillSecondary` |
| Checkmark glyph of a completed dot | `SymbolRegular.Checkmark24` |

### Example

```csharp
var steps = new FluentStepBar { Size = new Size(520, 96), StepIndex = 1 };
steps.Steps.AddRange(new[] { "Prepare", "Package", "Push", "Verify" });
steps.Descriptions.AddRange(new[] { "Commit", "Build", "Release", "Poll" });
Controls.Add(steps);

// Forward: once past the last step, declare the whole walk successful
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

// Backward: clear the success/error marker when returning to a previous step
backButton.Click += (s, e) =>
{
    steps.Status = FluentStepStatus.Progress;
    steps.StepIndex = Math.Max(0, steps.StepIndex - 1);
};

// The current step failed: change only Status to Error and leave StepIndex alone
steps.Status = FluentStepStatus.Error;

// Vertical layout: captions land right of the dots, the description line still follows
steps.Orientation = FluentStepBarOrientation.Vertical;
```

### Notes

- `Steps`/`Descriptions` are `FluentStepCollection` instances (deriving from `System.Collections.Specialized.StringCollection`): `Add`/`AddRange`/`Insert`/`Remove`/`RemoveAt`/`Clear` and the indexer all repaint the control, so filling steps at run time needs no manual `Invalidate()`. The base members are sealed, so the notification works through `new` hiding - calling through a variable typed `StringCollection` instead of `FluentStepCollection` (or through `stepBar.Steps` directly) skips the repaint.
- `StepIndex` is not clamped on assignment, but painting treats the current step as `min(StepIndex, count - 1)`: a value past the last step simply rests on the last step instead of marking the whole walk finished, and appending more steps later pulls the current step back to that index. To signal completion, keep `StepIndex` on the last step and set `Status = Success`.
- The step count is `max(1, Steps.Count)`; when `Steps` is empty the control paints nothing at all, not even an empty track.
- The dot diameter is fixed at 28 pixels (DPI-scaled) and the connector is 2 pixels wide; completed dots draw a checkmark, current and upcoming dots draw their number.
- In horizontal mode the width is divided evenly: the first dot sits at `Width / (count × 2)` and the rest follow at `(Width - first × 2) / (count - 1)`, with each caption zone at least 60 pixels wide. Many steps or long captions squeeze each other and get ellipsized — widen `Width` or switch to `Vertical`.
- Vertical mode divides `Height` the same way; the caption's available width is `Width - dot center x - dot diameter`, and narrow widths get truncated just the same.
- The description line sits 18 pixels (DPI-scaled) below the caption in a 16-pixel band, single line, no wrapping.
- Setting `Enabled = false` only swaps the text to the disabled ink and dims the unreached dots; completed and current dots stay accent-colored, so the bar does not fade out as a whole.
- For a "click a step to jump there" wizard, add your own buttons outside, or overlay a transparent control that maps the click coordinate back to a step index and then write `StepIndex`.
- Besides the `new`-hidden members, `Steps`/`Descriptions` now also re-implement the non-generic `IList`: `Add`/`Insert`/`Remove`/`RemoveAt`/`Clear`/indexer calls made through `IList` (the route the designer's collection editor takes) go through the same notification path and repaint automatically; a non-string entry throws `ArgumentException`.

## FluentSnackbar

A Fluent Snackbar: a transient notification bar at the bottom of a form, optionally with one action button, which hides itself after a timeout.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | "" | Bold title; when both it and Message are present they are shown on two lines. |
| Message | string | "" | Body text. |
| ActionText | string | "" | Text of the action button on the right; no button is shown when it is empty. |
| Timeout | int | 4000 | Delay in milliseconds before hiding automatically; clamped to no less than 500 when assigned. |

### Events/Methods

| Member | Signature | Description |
| --- | --- | --- |
| ActionClick | event EventHandler | Raised when the action button area is clicked (the snackbar does not hide automatically). |
| Hidden | event EventHandler | Raised after `HideSnackbar()` is called (including the automatic hide on timeout). |
| ShowSnackbar | void ShowSnackbar() | Shows the control, brings it to the front and restarts the timeout timer. |
| HideSnackbar | void HideSnackbar() | Stops the timer, hides the control and raises Hidden. |
| Show (static) | static FluentSnackbar Show(Form owner, string title, string message, string actionText = null) | Creates and shows a Snackbar centered at the bottom of the form and returns the instance; after hiding it removes itself from the form and Disposes itself. |

### Example

```csharp
// One-line popup (recommended): bottom-centered, disappears by itself after 4 seconds and cleans up
FluentSnackbar.Show(this, "Message sent", "Your message has been delivered.", "Undo");

// When you need to react to the action button, keep the returned instance
var snackbar = FluentSnackbar.Show(this, "3 items deleted", "", "Undo");
snackbar.ActionClick += (s, e) =>
{
    // Run the undo logic here
    snackbar.HideSnackbar();
};

// You can also place it manually and control when it is shown
var manual = new FluentSnackbar
{
    Title = "Sync complete",
    Message = "128 files synced in total.",
    Timeout = 6000,
    Location = new Point(16, ClientSize.Height - 72),
    Anchor = AnchorStyles.Bottom | AnchorStyles.Left
};
Controls.Add(manual);
manual.ShowSnackbar();
```

### Notes

- The constructor's default size is 420×56; the static `Show` anchors the snackbar with `AnchorStyles.Bottom` 16px above the bottom edge of the form.
- The instance returned by the static `Show` has already been removed and Disposed after Hidden, so do not access it again once it has been hidden.
- Clicking the action button only raises `ActionClick`; whether to hide is up to you (typically by calling `HideSnackbar()`).

## FluentErrorProvider

A Fluent validation-error component: it derives from `Component`, so it is not a visible `Control`, and it is not an `IExtenderProvider` like the native WinForms `ErrorProvider`. It draws a critical-colored border and an error icon in the top-right corner **inside the client area** of the associated control, and provides the error details through a Fluent-style tooltip message.

It is meant for surfacing business-validation results on controls such as text boxes, combo boxes and masked input boxes. It only displays errors: it performs no validation, adds no "Error" extended property, and never automatically blocks a button click or a save operation.

### Quick Start

Below is a complete form with a name and an e-mail field, validated when "save" is clicked. The form owns the `FluentErrorProvider` and disposes it explicitly; it does not need to be added to the `Controls` collection.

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
        PlaceholderText = "Enter a name",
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
            Text = "Save",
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
        // This example only demonstrates showing errors; in a real project you should save only after the business data passes validation.
        _errors.ClearErrors();

        if (string.IsNullOrWhiteSpace(_name.Text))
        {
            _errors.SetError(_name, "Name is required");
        }
        else if (_name.Text.Trim().Length > 30)
        {
            _errors.SetError(_name, "Name must be 30 characters or fewer");
        }

        string email = (_email.Text ?? string.Empty).Trim();
        if (email.Length == 0)
        {
            _errors.SetError(_email, "Email is required");
        }
        else if (email.IndexOf('@') <= 0 || email.LastIndexOf('.') <= email.IndexOf('@') + 1)
        {
            _errors.SetError(_email, "Enter a valid email address");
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

The e-mail check in this example exists only to demonstrate error display; it is not a complete e-mail address parser. In production, use the project's e-mail validation rules or a mature library.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Icon | Image | a bitmap generated from `SystemIcons.Error` | The error icon. When it is set to `null` the error border is still drawn; only the icon is hidden. |
| IconPadding | int | `2` | Padding, in pixels, between the icon and the edge of the associated control's client area; it cannot be negative. |
| BlinkStyle | ErrorBlinkStyle | `BlinkIfDifferentError` | Icon blinking policy, using the native `System.Windows.Forms.ErrorBlinkStyle` enum. |

After you set a custom `Icon`, the component only references the image and never disposes the `Image` passed in by the caller; whoever sets the image manages its lifetime. The icon is drawn at its original width and height and is squashed when its height exceeds the associated control's client-area height; no layout space is reserved for it.

### Methods

| Method | Description |
| --- | --- |
| `void SetError(Control control, string message)` | Adds, replaces or clears an error. Both `null` and the empty string clear it; a string of only whitespace is still a valid error message. |
| `string GetError(Control control)` | Returns the error message of the given control; `null` when nothing is recorded. |
| `void ClearError(Control control)` | Calls `SetError(control, null)`. |
| `void ClearErrors()` | Clears every current record; each control that actually gets cleared raises `ErrorChanged` once. |

When `control` is `null`, `SetError` and `GetError` throw `ArgumentNullException`. After the component is disposed, the setters of `SetError`, `Icon`, `IconPadding` and `BlinkStyle` throw `ObjectDisposedException`; `GetError` reads the empty dictionary and returns `null`, `ClearError` returns immediately because the message is empty and nothing is recorded, and `ClearErrors` returns immediately.

### Events

| Member | Signature | Description |
| --- | --- | --- |
| ErrorChanged | `event EventHandler<ErrorChangedEventArgs>` | Raised after a control actually gains, modifies or clears an error. |
| ErrorChangedEventArgs.Control | `Control` | Read-only; returns the control whose error changed. |

The event semantics deserve special attention:

- Setting a non-empty message for the first time, changing message A into message B, or clearing an existing message all raise the event.
- Setting the same message again, or clearing a control that never had an error, does not raise it.
- `ClearErrors()` raises the event control by control; nothing is raised when there are no errors.
- When an associated control is `Dispose`d its record is removed silently, without raising `ErrorChanged`.
- Disposing the `FluentErrorProvider` itself removes all displays, and it also does not raise `ErrorChanged`.

If you need to "save and close" after an error is cleared, check whether the business data is valid, or read `GetError` - do not rely on how often the event fires.

### ErrorBlinkStyle Behavior

| Value | Behavior |
| --- | --- |
| NeverBlink | The icon is always shown and the internal timer is never started. |
| BlinkIfDifferentError | The default. When the message of an existing error changes, the icon blinks briefly for about 4 beats of 500ms and then returns to being shown. Setting an error for the first time does not blink. |
| AlwaysBlink | Keeps blinking as long as an error exists. |

Changing `BlinkStyle` resets the visible state and the blink counter. With `Icon = null` there is no icon to blink, but the error border is still shown.

### Designer Usage

1. Drag `FluentErrorProvider` from the toolbox onto the form; it appears in the component tray and does not occupy the form's client area.
2. Set `Icon`, `IconPadding` and `BlinkStyle` in the Properties window.
3. Call `SetError` in code to associate runtime controls. The component currently offers no control picker in the designer and no `Error` extended property, and it does not serialize runtime error text either.

In designer mode no runtime `Paint` handler is attached to the associated controls, so the designer does not show the error border. It only appears once you run the form.

### Common Pitfalls

- **It is not a reskinned `ErrorProvider`.** The native `ErrorProvider` usually works outside the control, whereas this component draws inside the client area; do not write code against the native extended-property model.
- **The icon and border paint over content.** If the right side of an input box holds a show-password button, a clear button or a status icon, reserve room for the error icon to avoid overlapping. Increasing `IconPadding` only shifts the offset; it does not change the control's layout.
- **The message takes over the original ToolTip text.** Internally the message is set through `FluentToolTip.SetToolTip(control, message)` and reset to `null` when the error is cleared; the control's previous ToolTip text is neither saved nor restored. Do not rely on two sets of ToolTip text for the same control.
- **One error slot keeps only one message.** Calling `SetError` again on the same control replaces the old message; if you need to show several errors, merge them into a single string in your business layer first.
- **Showing an error is not the same as validation passing.** Whether to continue when Save is clicked, the form is closed, or a page is switched must be decided by your own business logic.
- **Dispose the component promptly.** The recommendation is to keep it as a form field and dispose it in `Dispose(bool)`, or to put it into a designer component lifetime based on `IContainer`.
- **Do not cache stale results.** Records disappear automatically once the control is disposed; query again with `GetError`.
- **The component only disposes the icon it built itself.** The default warning bitmap generated internally when no custom `Icon` is set is released when it is replaced or when the component is `Dispose`d; an `Image` supplied by the caller is never disposed by the component — that one stays under the owner's lifetime management.

## FluentLoadingScreen

A Fluent loading screen: a full-screen overlay covering the parent container, with a progress ring and loading text in the center.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| LoadingText | string | "Loading..." | Prompt text shown centered below the progress ring. |

### Events/Methods

| Member | Signature | Description |
| --- | --- | --- |
| Show (static) | static FluentLoadingScreen Show(Form owner, string text) | Creates the loading screen, adds it to the form and brings it to the front, then returns the instance. |
| HideScreen | void HideScreen() | Removes the control from its parent container and Disposes itself. |

### Example

```csharp
// Pop up a loading layer covering the whole form; hide it manually after a button click
var loading = FluentLoadingScreen.Show(this, "Loading...");
loading.HideScreen();
```

### Notes

- The loading layer covers the parent container and intercepts interaction, so `HideScreen()` must be called once the loading is over.
- After hiding, the instance has been disposed; do not access it again.
- Put the call in the branch where the actual loading task finishes or fails; do not keep the overlay up forever after loading.

## FluentTaskbarProgress

A non-visual `Component` that paints progress on the form's **taskbar button**, covering the
indeterminate animation plus determinate, paused (amber) and error (red) states through the shell's
`ITaskbarList3`. Drop it on a form's component tray, set `Form`, and the value updates live.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Form | Form | null | The form whose taskbar button shows progress. Assigning subscribes to `HandleCreated`/`FormClosed`: the state is applied immediately when the handle exists and replayed once it is created; rebinding or assigning null first clears the progress on the previous button. |
| State | TaskbarProgressState | None | The taskbar progress state; see the table below. |
| Value | int | 0 | Completed amount, in the range `0 ~ Total`; below 0 it is clamped to 0, above Total it is clipped to Total when written to the shell. |
| Total | int | 100 | The total; values `<= 0` are normalized to 100. |
| IsSupported (static) | bool | — | Read-only, whether the current OS exposes taskbar progress (true on Windows 7 and later). |

### TaskbarProgressState

The numbers match the shell's `TBPFLAG` exactly, so they pass straight through:

| Value | Number | Appearance |
| --- | --- | --- |
| None | 0 | No progress shown. |
| Indeterminate | 1 | Green animation sliding back and forth. |
| Normal | 2 | Determinate bar in the system accent color. |
| Error | 4 | Determinate bar in red. |
| Paused | 8 | Determinate bar in amber. |

### Events and methods

| Member | Signature | Description |
| --- | --- | --- |
| Constructor | `FluentTaskbarProgress()` | Standalone instance; set `Form` yourself. |
| Constructor | `FluentTaskbarProgress(IContainer container)` | Adds itself to a container (the designer's component tray) so the container disposes it. |
| Apply | `void Apply()` | Repaints with the current `State`/`Value`/`Total`; useful after the handle was recreated. |
| Reset | `void Reset()` | Clears the taskbar button and returns `State` to `None`. |
| Dispose | `void Dispose()` | Before releasing the component, clears the bound form's taskbar button to no progress (the same handling as setting `Form` to null or rebinding it) and unhooks the form events. |

### Example

```csharp
// form field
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
        _taskbar.Value = percent;           // the taskbar button fills in real time
    }

    try
    {
        await CommitAsync();
        _taskbar.Reset();                   // clear on success
    }
    catch
    {
        _taskbar.State = TaskbarProgressState.Error;
        _taskbar.Value = _taskbar.Total;    // full red bar to signal failure
    }
}

// Use the indeterminate animation for a phase with unknown duration
_taskbar.State = TaskbarProgressState.Indeterminate;
```

### Notes

- `Value` is only written to the shell in the `Normal`/`Error`/`Paused` states; `Indeterminate` and
  `None` set the state alone, so the shell never turns the sliding animation into a numeric bar.
- The shell's `ITaskbarList3` object is cached per UI thread and never released: calling
  `Marshal.ReleaseComObject` makes the taskbar button drop the progress bar it was showing, so the
  component keeps one instance; `Dispose` does not release that instance, it only clears the bound
  form's taskbar button to no progress — the same handling as setting `Form` to null or rebinding
  it — and unhooks the form events.
- The properties may be set from any thread: the component marshals the shell call with
  `BeginInvoke` onto the thread that owns the form, so a worker thread never builds a second
  `ITaskbarList3`. If the form handle does not exist yet the update is skipped and reapplied
  automatically once `HandleCreated` fires.
- When the OS does not support it or group policy disables it, the calls are ignored silently:
  no progress appears but nothing throws. Check `IsSupported` first.
- In a multi-form application give each top-level form its own component instance and point `Form`
  at it; taskbar buttons stay independent.
- Closing the form clears the progress on its button automatically, so an explicit `Reset()` is not
  required.
- Posting progress to a form that is closing no longer throws: the race where the form disappears
  between the handle check and the cross-thread marshal simply drops that one update, leaving later
  writes unaffected.

## FluentEmptyState

A Fluent empty-state placeholder: one large glyph (or a picture) with a title, a description and a row of actions, which stands in for the blank area of an empty list, grid or search result.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | "" | Head line, drawn bold at 13.5pt in the primary text color; `null` becomes the empty string, and an empty title collapses the whole row. |
| Description | string | "" | Quieter body line under the title, body size, secondary text color, wrapped once it passes TextMaxWidth; empty collapses the whole row. |
| Glyph | SymbolRegular | Box24 | Icon glyph drawn for the picture, taken from the built-in icon font; ignored while `Image` carries a bitmap. |
| GlyphSize | int | 48 | Side of the glyph/picture square in DIP, clamped into [1, MaxGlyphSize=512]. |
| Image | Image | null | Bitmap that replaces the glyph, scaled inside the GlyphSize square at its own proportion and centered; null falls back to the glyph. |
| TextMaxWidth | int | 320 | Widest the title and description may run, in DIP, clamped into [1, MaxTextWidth=4096]. |

### Events/Methods

No public events of its own. The only public method is the overridden `GetPreferredSize`, which returns the height the whole block needs at the current width; the public constants `MaxGlyphSize` (512) and `MaxTextWidth` (4096) are the clamp ceilings. The class is marked `[DefaultProperty("Title")]`.

### Example

```csharp
// Empty ticket queue: drop the action buttons in and they center as a group under the text
var empty = new FluentEmptyState
{
    Size = new Size(320, 200),
    Title = "No tickets yet",
    Description = "Nothing matches this filter. Widen the date range, or create the first ticket for the queue."
};
var create = new FluentButton { Text = "Create ticket", AutoSize = true, Appearance = ControlAppearance.Primary };
var reset = new FluentButton { Text = "Clear filters", AutoSize = true };
create.Click += (s, e) => { /* TODO: create the ticket */ };
reset.Click += (s, e) => { /* TODO: clear the filters */ };
empty.Controls.Add(create);
empty.Controls.Add(reset);
Controls.Add(empty);

// A lighter hint with only a glyph and a title: leave Controls empty and the action row collapses
var hint = new FluentEmptyState
{
    Size = new Size(200, 150),
    Glyph = SymbolRegular.Search24,
    GlyphSize = 40,
    Title = "No results"
};
```

### Notes

- The control derives from `Panel` and its child controls ARE the action row: `Controls.Add` the buttons directly and they get centered as one group under the text, 8 DIP apart (DPI-scaled), no extra `FlowLayoutPanel` to arrange by hand.
- Hidden children take no slot: a button with `Visible = false` leaves no empty gap in the row, and the remaining buttons re-center as a group around their own widths.
- Any segment left empty collapses its whole row: an empty or `null` title/description normalizes away and claims no height, so glyph-plus-title or even glyph-only is a complete look; with no visible children the action row takes no height either.
- `Image` and `Glyph` are mutually exclusive: while a bitmap is set the glyph is never drawn and the two never stack; the bitmap keeps its own aspect ratio, fits inside the `GlyphSize` square and centers, so mismatched proportions leave letterboxing.
- `GetPreferredSize` returns the height the whole block (picture, both text lines, action row) actually needs at the current width, so in a Docked or AutoSize container you can simply let the control pick its own height.
- The whole block is vertically centered inside the control the same way the picture is, so a placeholder given more room than it needs does not cling to the top edge; when the content is taller than `Height`, the layout grows `Height` to what is needed.
- Action centering sizes each child from the box it REALLY occupies rather than from `GetPreferredSize`: WinForms `AutoSize` is GrowOnly, so a button that started at the default 75 px keeps that width even when its text would fit in 64 — centering on the preferred size would look visibly off-center.
- If an `AutoSize` child resizes itself while being placed, the re-entrant request is remembered and settled in a second arranging pass, so the child does not lose its placement.
- When disabled, the text and glyph fade through an alpha path (alpha 115 blended over the background) and a bitmap goes through an alpha color matrix, so the picture dims along with the words instead of staying fully lit.
- The glyph is drawn from the library's embedded Fluent System Icons font, so no system font install is needed anywhere; the constructor presets 320×180 and `TabStop = false`, so the placeholder itself never takes focus.

## FluentSkeleton

A Fluent skeleton placeholder: it draws the grey outline of the area the content will occupy and sweeps a highlight across it, so the layout reads as "content is coming here" instead of a spinning loader.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Shape | FluentSkeletonShape | Lines | Which silhouette is drawn; the three values are covered in the FluentSkeletonShape section below. |
| Lines | int | 3 | How many text bars the Lines silhouette draws, clamped into [1, MaxLines=64]; ignored by Block and Circle. |
| RowHeight | double | 14 | Thickness of one text bar in DIP, clamped into [4, MaxLength=512]. |
| RowGap | double | 10 | Gap between rows in DIP, clamped into [0, MaxLength=512]; it is also the avatar-to-text gutter. |
| CornerRadius | double | 4 | Corner radius of the bars and the block in DIP, clamped into [0, MaxLength=512]. |
| ShowAvatar | bool | true | Whether the Lines silhouette draws the avatar disc at the left. |
| AvatarSize | double | 40 | Diameter of the avatar disc in DIP, clamped into [8, MaxLength=512]. |
| Animate | bool | true | Whether the highlight sweeps; off leaves a static silhouette. |
| ShimmerPhase | double | — | Read-only position of the highlight (0 just off the left edge, 1 just off the right), driven by the internal timer; pinned at 0 while the timer is parked. |

### Events/Methods

No public events or methods of its own. The public surface is the overridden `GetPreferredSize`, the read-only `ShimmerPhase`, and the public constants `ShimmerSeconds` (1.6 seconds per sweep), `MaxLines` (64) and `MaxLength` (512). The class is marked `[DefaultProperty("Shape")]`.

### Example

```csharp
// Three silhouettes side by side: a row, a picture block, an avatar disc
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

// A list row with no avatar, just two text bars
var textSkeleton = new FluentSkeleton
{
    Lines = 2,
    ShowAvatar = false,
    Size = new Size(200, 44)
};

// When loading finishes, swap the placeholder for real content: hiding it stops the timer at once
var loadButton = new FluentButton { Text = "Finish loading", AutoSize = true };
loadButton.Click += (s, e) =>
{
    rowSkeleton.Visible = false;
    loadedCard.Visible = true;
};
```

### Notes

- The silhouette is filled with `ControlAltFillQuarternary` blended over the parent surface, which keeps roughly 9% black separation on a light card: the sweeping highlight carries the “busy” meaning, but the block itself has to be visible first, otherwise a skeleton on white draws nothing.
- The sweep is a timer advancing `ShimmerPhase` with a `ShimmerSeconds` = 1.6 s period, and the phase is computed from the UTC clock, so several skeletons on one page march in sync.
- The timer runs only while all four conditions hold: the control is visible, its handle exists, `Animate` is on, and the OS "client area animation" setting (SPI_GETCLIENTAREAANIMATION) is enabled. A hidden or already-replaced skeleton costs no repaints, and users who switched animations off get a static silhouette.
- The highlight band is mapped across the WHOLE control box instead of each shape separately, so several skeletons side by side show one wave crossing them rather than each flickering on its own; its peak alpha is capped at 90, so no theme can make it glare.
- In the Lines silhouette the last text bar is intentionally only 2/3 as wide as the others so the block reads as a paragraph that has not finished; with a single row there is no shortening and it spans the full track.
- `RowGap` pulls double duty as the gutter between the avatar disc and the text bars; setting it to 0 does not let them touch — a 4 DIP (DPI-scaled) minimum gutter is kept.
- The bars' corner radius is capped at half the row height, however large `CornerRadius` is: a fat row becomes a capsule, never a bulge outside its own band; the Block shape's radius is not capped this way.
- The clamps all have their own floors: `Lines` into [1, 64], `RowHeight` into [4, 512], `RowGap` and `CornerRadius` into [0, 512], `AvatarSize` into [8, 512]; a NaN falls back to that property's default and infinities clamp to the bound.
- `GetPreferredSize`: Lines wants 240 DIP wide and exactly the height the row stack needs (never less than the avatar disc); Block and Circle both want 120×120; the constructor presets 240×64.
- The disabled state drops the fill token to `ControlAltFillTertiary`, one step lighter than the enabled fill and still separable from the parent surface; the row stack is centred vertically inside the control height, the avatar disc with it, so extra space does not push it to the top.

## FluentSkeletonShape

The enum `FluentSkeleton.Shape` takes (defined in `WinformUi.Controls`), deciding which silhouette the placeholder draws:

| Value | Meaning |
| --- | --- |
| Lines | An avatar disc at the left plus a few text bars, for a list row or a paragraph. |
| Block | One rounded rectangle, for a card, a picture or a whole content block. |
| Circle | A plain disc, for an avatar or an icon slot. |

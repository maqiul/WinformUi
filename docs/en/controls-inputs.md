# Input Controls Reference

This document covers the text-input, numeric-input and selection controls in WinformUi: their properties, events and usage. All APIs match the sources under the `WinformUi.Controls` namespace. The example snippets assume that namespaces such as `WinformUi.Controls` have been imported.

Note: `FluentTextBox`, `FluentPasswordBox`, `FluentNumberBox`, `FluentAutoSuggestBox`, `FluentSearchBar` and `FluentPinBox` all derive from the library's `FluentTextInputBase` (a composite control made of a rounded shell plus an embedded native TextBox). The input properties they share are listed once, in the FluentTextBox section; the other controls only list the members they add themselves. `FluentMaskedTextBox` uses the same Fluent rounded shell but embeds a native `MaskedTextBox` in order to keep the full input-mask, validation and editing behavior.

## FluentTextBox

Fluent single-line/multi-line text box: a rounded shell with hover/focus visuals, a 2px accent-colored underline shown at the bottom when focused, plus placeholder text and a left-side icon.

### Properties

The following properties are declared on the shared base class FluentTextInputBase and are available on all six input controls:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| PlaceholderText | string | "" | Placeholder hint text, shown only while the content is empty |
| Icon | SymbolRegular | SymbolRegular.Empty | Left-side icon; once set, a 32px left margin is reserved for the icon automatically |
| Multiline | bool | false | Whether multi-line mode is on |
| ReadOnly | bool | false | Whether the control is read-only |
| MaxLength | int | 32767 | Maximum number of characters that can be entered |
| TextAlign | HorizontalAlignment | HorizontalAlignment.Left | Horizontal text alignment |
| ScrollBars | ScrollBars | ScrollBars.None | Scroll bars; must be used together with Multiline = true |
| InnerTextBox | TextBox | (internal instance, read-only) | The native TextBox that carries the input, exposed for advanced scenarios |
| SelectedText | string | "" | The currently selected text (read/write) |
| SelectionStart | int | 0 | Start position of the selection |
| SelectionLength | int | 0 | Length of the selection |

The methods `SelectAll()`, `Clear()` and `Focus()` are also provided (Focus hands the focus over to the inner text box).

### Events

No additional events; inherits the standard WinForms events. `TextChanged`, `KeyDown`, `KeyPress` and `KeyUp` are forwarded from the inner text box to the shell control, so they can be subscribed to directly.

### Example

```csharp
var search = new FluentTextBox
{
    PlaceholderText = "Search...",
    Icon = SymbolRegular.Search24,
    Width = 240
};
search.TextChanged += (s, e) => DoSearch(search.Text);
Controls.Add(search);

var notes = new FluentTextBox
{
    Multiline = true,
    ScrollBars = ScrollBars.Vertical,
    PlaceholderText = "Enter a note (multi-line allowed)",
    Size = new Size(320, 120)
};
Controls.Add(notes);
```

### Notes

- `ScrollBars` is only meaningful when `Multiline = true`; this is the native TextBox convention. In multi-line mode the inner editing area keeps an 8px margin on the top and on the bottom.
- With `ReadOnly = true` the text can still be selected and copied, it just cannot be edited; to disable the control use `Enabled = false` (both the shell and the text switch to the disabled colors).
- The placeholder text color and the selection color both come from the theme. If you need lower-level control (input masks, for instance), reach the native TextBox through `InnerTextBox`.

## FluentMaskedTextBox

A masked input box with a Fluent rounded shell. Internally it uses a native `MaskedTextBox`, so the native mask validation, insert/overwrite mode, clipboard format, IME, caret and selection behavior are all preserved; the outer control is responsible for the theme, icon, placeholder hint and focus visuals.

It suits inputs where "the character positions and the format are fixed", such as phone numbers, dates, ID card numbers and postal codes. If you only want to limit the length of ordinary text, `FluentTextBox.MaxLength` is simpler; if you need "typed text + a candidate list", use `FluentAutoSuggestBox`.

### Quick Start

The example below can be dropped straight into a plain `Form`. It demonstrates masked input, rejected-input hints, type conversion and error display:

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
            _errors.SetError(_date, "Digits only here, position: " + e.Position);

        _date.TypeValidationCompleted += (s, e) =>
        {
            if (e.IsValidInput)
                _errors.ClearError(_date);
            else
                _errors.SetError(_date, e.Message ?? "Invalid date");
        };

        var validate = new FluentButton
        {
            Text = "Validate",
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
                _errors.SetError(_date, "ValidatingType is not set");
            else if (!_date.MaskCompleted)
                _errors.SetError(_date, "Please fill in the full date");
            else
                _errors.SetError(_date, "Invalid date format");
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

The argument of `TypeValidationCompleted` uses **`e.IsValidInput`**, not `e.IsValid`. When the conversion succeeds, `e.ReturnValue` holds the converted object; on failure it is usually null, and the native hint can be read from `e.Message`.

### Mask Character Cheat Sheet

| Mask character | Meaning | Example |
| --- | --- | --- |
| `9` | Optional digit 0–9 | `99999` five-digit postal code, fewer entries allowed |
| `0` | Required digit 0–9 | `000-0000` both the area code and the number must be filled |
| `L` | Required letter | `LLLLLLLLLL` fixed-length letter string |
| `?` | Optional letter | Allows the letter sequence to end early |
| `A` | Required letter or digit | Product codes |
| `a` | Optional letter or digit | An optional alphanumeric position |
| `&` | Required character of any kind | Fixed-length verification code |
| `C` | Optional character of any kind | An optional position that accepts any character |
| `<` / `>` | Converts the following characters to lowercase / uppercase | `<LLL` converts to lowercase |
| `\` | Escapes the next mask character, turning it into a literal | `\9` displays a plain character 9 |

The date separator `/` is rendered as the date separator of the region given by `Culture`. Phone numbers can be written directly as `"(000) 000-0000"`; the spaces, parentheses and hyphens in the mask are literals that are displayed automatically, so the user does not have to type them.

### Properties

#### Fluent Appearance

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| PlaceholderText | string | `""` | Cue banner hint shown while the content is empty; supports Chinese. It is a different kind of hint from `PromptChar` |
| Icon | SymbolRegular | `SymbolRegular.Empty` | Left-side icon; when not Empty, a 32px icon area is reserved |
| Font / Enabled / RightToLeft / ImeMode | Inherited properties | — | Synced to the inner native editor; the layout is recalculated when RTL is toggled |

#### Mask and Input Behavior

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Mask | string | `""` | Input mask; null is normalized to an empty string |
| PromptChar | char | `'_'` | Prompt character for unfilled positions; it is not caret text |
| BeepOnError | bool | `true` | Whether a beep is played when illegal input is rejected |
| TextMaskFormat | MaskFormat | `IncludePromptAndLiterals` | Determines whether `Text` includes prompt characters and mask literals |
| CutCopyMaskFormat | MaskFormat | `IncludeLiterals` | Determines the format of cut/copied text |
| InsertKeyMode | InsertKeyMode | `Default` | Native insert/overwrite mode policy |
| SkipLiterals | bool | `true` | Whether mask literals are skipped automatically while typing |
| ResetOnPrompt | bool | `true` | Whether typing the prompt character resets the following input |
| ResetOnSpace | bool | `true` | Whether typing a space resets the following input |
| RejectInputOnFirstFailure | bool | `false` | Whether the whole input is rejected after the first failure |
| AllowPromptAsInput | bool | `false` | Whether the prompt character is accepted as valid input |
| AsciiOnly | bool | `false` | Whether input is restricted to ASCII characters |
| ReadOnly | bool | `false` | Read-only; the text can still be selected and copied. To forbid editing use Enabled = false |
| MaxLength | int | `32767` | Maximum length; the actual input is additionally constrained by Mask |
| TextAlign | HorizontalAlignment | `Left` | Horizontal text alignment |

#### Type Validation and Password Display

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| ValidatingType | Type | `null` | Target type for validation, for example `typeof(DateTime)`, `typeof(int)`, `typeof(decimal)` |
| Culture | CultureInfo | Inherits the current regional culture at construction time | Culture used to parse numbers/dates; assigning null throws `ArgumentNullException` |
| UseSystemPasswordChar | bool | `false` | Uses the system password character; takes precedence over PasswordChar |
| PasswordChar | char | `'\0'` | Custom password character; effective only when UseSystemPasswordChar = false |
| MaskCompleted | bool | Depends on Mask and Text, read-only | Whether every **required** position has been filled |
| MaskFull | bool | Depends on Mask and Text, read-only | Whether all required and optional positions have been filled |

`MaskCompleted` and `MaskFull` are not required to be true at the same time. For example, when the mask contains optional digit positions, the type validation can succeed as soon as the required positions are filled and `MaskCompleted` passes, while `MaskFull` is still false.

#### Text, Selection and Inner Editor

| Member | Type | Description |
| --- | --- | --- |
| Text | string | Forwards the inner Text; assigning null becomes an empty string; the exact format is determined by TextMaskFormat |
| SelectedText | string | Text of the current selection, read/write |
| SelectionStart | int | Start of the selection, read/write |
| SelectionLength | int | Length of the selection, read/write |
| InnerMaskedTextBox | MaskedTextBox | The inner native editor, a read-only reference; advanced scenarios can use native members that are not exposed on the outer control |

`InnerMaskedTextBox`, `MaskCompleted`, `MaskFull` and the selection properties do not appear in the designer property grid.

### Methods

| Method | Description |
| --- | --- |
| `void SelectAll()` | Selects all content in the inner editor |
| `void Clear()` | Clears the input, keeping Mask and the other settings |
| `new bool Focus()` | Hands the focus to the inner MaskedTextBox and returns whether it succeeded |
| `object ValidateText()` | Converts the current text according to ValidatingType and returns the boxed value; returns null on failure |

Detailed behavior of `ValidateText()`:

1. When `ValidatingType == null` it returns null and does not raise the type validation event.
2. When the required mask positions are not filled, `ValidateText()` returns `null`; the native editor raises `TypeValidationCompleted` on some of the losing-focus validation paths.
3. When the conversion succeeds it returns a boxed object such as `DateTime` or `int`, and the event argument has `e.IsValidInput == true`.
4. Exceptions thrown inside the event handler keep propagating along the .NET event invocation chain; robust validation should therefore be wrapped in try/catch by your business code.

When you call `ValidateText()` explicitly, a `null` return can mean any of three things: "no ValidatingType", "mask not completed", or "conversion failed". To tell them apart, check `ValidatingType` and `MaskCompleted` first, then combine the event arguments or your own parsing logic.

### Events

| Event | When it is raised / usage |
| --- | --- |
| MaskChanged | Raised after Mask actually changes |
| MaskInputRejected | Raised when user input is rejected by the mask; Position and RejectionHint can be read |
| TypeValidationCompleted | Raised when the native type validation completes, including explicit ValidateText() calls and losing-focus validation; read IsValidInput, ReturnValue, Message, ValidatingType |
| TextChanged | Raised after the inner text changes |
| GotFocus / LostFocus | The inner editor gains/loses focus; the outer control syncs the focus underline |
| KeyDown / KeyPress / KeyUp / Validating | Forwarded from the inner editor and can be subscribed to directly on the outer control |

`Validated` is not forwarded separately. If you need that event or other rarely used MaskedTextBox members, go through `InnerMaskedTextBox`. The outer control has `TabStop = false`; Tab keyboard navigation ultimately lands on the inner editor.

### Common Examples

#### Getting Only the Digits the User Typed

```csharp
var phone = new FluentMaskedTextBox
{
    Mask = "(000) 000-0000",
    PlaceholderText = "Phone number",
    Icon = SymbolRegular.Call24,
    TextMaskFormat = MaskFormat.ExcludePromptAndLiterals,
    Width = 260
};

string digits = phone.Text; // For example 2125550138, without parentheses, spaces or hyphens
if (digits.Length == 10) SavePhone(digits);
```

The four options of `TextMaskFormat`:

| Value | What `Text` contains |
| --- | --- |
| IncludePromptAndLiterals | Prompt characters + mask literals |
| IncludeLiterals | Only mask literals, without the prompt characters of unfilled positions |
| ExcludePromptAndLiterals | Neither |
| IncludePrompt | Prompt characters, but without mask literals |

#### Cancel Losing Focus When Validation Fails

```csharp
_date.Validating += (s, e) =>
{
    if (!_date.MaskCompleted)
    {
        _errors.SetError(_date, "Please fill in the full date");
        e.Cancel = true;
    }
};
```

`TypeValidationCompleted.Cancel` can also cancel the focus transfer during the native losing-focus validation, but it does not change the return value of a `ValidateText()` call that was already made explicitly.

#### A Password Displayed Through a Mask

```csharp
var pin = new FluentMaskedTextBox
{
    Mask = "000000",
    PromptChar = '*',
    PasswordChar = '●',
    UseSystemPasswordChar = false,
    PlaceholderText = "Enter the 6-digit code",
    Width = 220
};
```

When you use the system password character, do not set `PromptChar` to the same character as `PasswordChar`; otherwise the native MaskedTextBox may throw `InvalidOperationException`.

### Using the Designer

- After dragging the control from the toolbox, set `Mask`, `PromptChar`, `ValidatingType`, `Culture` and so on in the Behavior category of the properties window, and `PlaceholderText` / `Icon` in the Fluent category.
- `Mask`, `Text`, font, size and position can be serialized together with the form designer; check states and typed results at runtime still have to be handled by your business code.
- The default event is `MaskInputRejected`, so double-clicking the control usually takes you into that event handler.
- The default size is 200×32; when an icon is present the editing area yields an extra 32px on the left, so a width of at least 180px is recommended.

### Common Pitfalls

- `PlaceholderText` is the overall hint shown when the content is empty, whereas `PromptChar` is the placeholder of each unfilled mask position; do not confuse the two.
- `MaskCompleted` is a property; there is no `MaskCompleted` event.
- Type validation is not a guard on your submit button; whether saving is allowed is a decision for your business code.
- `Culture = null` is not allowed. To follow the system culture, do not assign anything; to pin the format, specify an explicit culture.
- `UseSystemPasswordChar = true` makes the custom `PasswordChar` be ignored.
- Only reach for `InnerMaskedTextBox` when you need the fully native MaskedTextBox API; size changes made directly on it may be overwritten by the next Resize/FontChanged of the outer control.

## FluentPasswordBox

Fluent password box (derives from FluentTextInputBase): the entered content is masked with the system password character by default.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| PasswordChar | char | '\0' | Custom mask character; the default is '\0' and the constructor already enables InnerTextBox.UseSystemPasswordChar, so input is displayed as ● |

The shared PlaceholderText, Icon, MaxLength and so on are listed in the FluentTextBox section.

### Events

No additional events; inherits the standard WinForms events.

### Example

```csharp
var password = new FluentPasswordBox
{
    PlaceholderText = "Enter your password",
    Icon = SymbolRegular.LockClosed24,
    Width = 240
};
password.KeyDown += (s, e) =>
{
    if (e.KeyCode == Keys.Enter) Login(password.Text);
};
Controls.Add(password);
```

### Notes

- The `Text` property always returns the real plaintext; the mask only affects the display. To use a custom mask character, set `PasswordChar` and at the same time set `InnerTextBox.UseSystemPasswordChar` to false, otherwise the custom character will not take effect.
- Single-line by default; password boxes generally do not need Multiline.

## FluentPinBox

Fluent PIN/passphrase input box (derives from FluentTextInputBase): masked by default, shown in plain text while the caret is inside, and a trailing eye button pins the content visible permanently. Where FluentPasswordBox masks unconditionally, this control suits PIN and verification-code flows where "the user wants to double-check what was typed".

The constructor sets `Icon = SymbolRegular.LockClosed24` and `PlaceholderText = "PIN"` by default. The shared PlaceholderText, MaxLength, ReadOnly and so on are listed in the FluentTextBox section.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Password | string | "" | Read/write access to the plain content; exactly equivalent to Text (an alias property) |
| IsPassword | bool | true | Whether masking is enabled; when false the text is always shown in plain |
| RevealOnFocus | bool | true | Whether the plain text is revealed automatically while the box has focus |
| ShowRevealButton | bool | true | Whether the trailing eye button is shown; when on, 30px are reserved for it |
| IsPinned | bool | false(read-only) | Whether the eye button currently pins the content visible |

### Events

No additional events; inherits the standard WinForms events. `TextChanged`, `KeyDown` and the like are forwarded from the inner text box to the shell.

### Example

```csharp
var pin = new FluentPinBox
{
    PlaceholderText = "Enter the 6-digit PIN",
    MaxLength = 6,
    Width = 240
};
pin.KeyDown += (s, e) =>
{
    if (e.KeyCode == Keys.Enter) Verify(pin.Password);
};
Controls.Add(pin);
```

### Notes

- The masking condition is `IsPassword && !(IsPinned || (RevealOnFocus && focused))`: once the box loses focus and nothing is pinned, the display returns to ●; while pinned, the text stays plain regardless of focus.
- Clicking the eye button toggles the pinned state; while pinned the button shows the EyeOff glyph in the accent color.
- The control switches the left-side Icon between LockClosed24 and LockOpen24 according to the masking state, so a manually assigned `Icon` is overwritten by the next mask change; do not use Icon for custom imagery here.
- Toggling the mask recreates the inner edit handle, so the control defers the change to the message queue (preventing focus events from re-triggering each other); the mask therefore flips one beat after the focus change, which is intended behavior.
- `Password` and `Text` carry the same value; either one returns the plain text. The default placeholder is the English "PIN", so override it for localized UIs.
- `Password` is the control's default property, listed under the Data category of the designer property grid and serialized with the form (do not put a real secret in the designer).

## FluentNumberBox

Fluent numeric input box (derives from FluentTextInputBase): plus/minus spin buttons embedded on the right side, with keyboard stepping, mouse wheel adjustment and min/max clamping.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Value | double | 0d | Current numeric value, automatically clamped to Minimum~Maximum |
| Minimum | double | double.MinValue | Smallest allowed value; after a change the current value is re-clamped immediately |
| Maximum | double | double.MaxValue | Largest allowed value; after a change the current value is re-clamped immediately |
| SmallChange | double | 1d | Small step: the increment used by clicking the spin buttons, the ↑/↓ keys, and one mouse wheel notch |
| LargeChange | double | 10d | Large step: the increment used by the PageUp/PageDown keys |

### Events

- `ValueChanged` (EventHandler): raised when `Value` changes (triggered by the keyboard, the buttons, the mouse wheel and by assigning the value in code alike).

### Example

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

### Notes

- Text typed manually is committed when Enter is pressed or when the control loses focus: it is parsed with the current regional culture (CurrentCulture), and if parsing fails the previous value is restored; input outside the min/max bounds is clamped.
- A fixed 56px on the right side of the control is reserved for the two spin buttons, so this space has to be accounted for when you set the width.
- `Value` stays in sync with the displayed text, and the display format also uses CurrentCulture; to read and write the number, prefer `Value` over `Text`.
- The mouse wheel steps the value over the text area too (one `SmallChange` per notch), so the pointer no longer has to sit on the spin buttons; assigning `Value` repaints the field with the canonical text even when the number itself did not move; `Minimum` and `Maximum` can no longer end up inverted — raising the lower bound drags the upper one along, and lowering the upper one drags the lower along; pressing Enter inside the field still suppresses the beep and the character, but the key is no longer marked handled, so a host (such as the property grid's inline editor) still receives Enter.
- Stepping (arrow keys, the wheel, either spin button) reads the field first: text that was typed but not committed is the number on screen, so a step applies to it instead of silently discarding the edit. `Value`, `Minimum` and `Maximum` all refuse NaN — NaN loses every comparison, so once accepted it sits outside the bounds, the field shows "NaN", and no adjustment can bring it back. While a spin button is held the control keeps the mouse capture, so releasing outside the button or even outside the control still ends the press and the button never stays painted down.

## FluentAutoSuggestBox

Fluent auto-suggest box (derives from FluentTextInputBase): while the user types, a candidate list pops up underneath, and choosing a candidate fills the text back in.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | IList&lt;string&gt; | Empty List&lt;string&gt; | The full set of candidates; the control filters them live against the typed text |

### Events

- `SuggestionChosen` (EventHandler): raised after the user picks a candidate by clicking it or by pressing Enter, once the text has been filled back in.

### Example

```csharp
var suggest = new FluentAutoSuggestBox
{
    PlaceholderText = "Enter a fruit name...",
    Width = 240
};
suggest.Items = new List<string>
{
    "Apple", "Apricot", "Banana", "Blueberry",
    "Cherry", "Grape", "Mango", "Orange"
};
suggest.SuggestionChosen += (s, e) =>
{
    Console.WriteLine("Selected: " + suggest.Text);
};
Controls.Add(suggest);
```

### Notes

- The filtering rule is "contains" matching (case-insensitive, compared with the current culture), not prefix matching; the list closes automatically when the input is empty, when nothing matches, or when the control loses focus.
- The popup list does not steal focus (it is a NoActivate popup window), so you can keep typing while moving the highlight with ↑/↓, confirm with Enter, and close with Esc; the list height is capped at 280px.
- A search icon is drawn on the right side of the control and 32px are reserved for it; `SuggestionChosen` is raised only when a candidate is actually chosen, not for manually typed text.

## FluentSearchBar

Fluent search box (derives from FluentTextInputBase): a magnifier glyph on the left, a clear button on the right, and two trigger modes — on Enter or after a pause in typing — that hand the keyword to your code through a single SearchInvoked event. Unlike FluentAutoSuggestBox it shows no candidate list; it only initiates the search.

The constructor sets `Icon = SymbolRegular.Search24` and `PlaceholderText = "Search"` by default. The shared PlaceholderText, MaxLength, ReadOnly and so on are listed in the FluentTextBox section.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SearchMode | FluentSearchMode | FluentSearchMode.EnterKey | How the search is triggered |
| SuggestDelay | int | 300 | Milliseconds of typing silence after which Suggest mode invokes the search; values below 50 are clamped to 50 |
| ShowClearButton | bool | true | Whether the trailing clear button is enabled; when on, 28px are reserved for it (whether or not the button is currently visible), and toggling it also re-lays out the hosted edit box |

Members of the `FluentSearchMode` enum:

| Member | Meaning |
| --- | --- |
| EnterKey | `SearchInvoked` is raised only when Enter is pressed |
| Suggest | `SearchInvoked` is raised once after `SuggestDelay` ms of typing silence |

### Events

| Event | Description |
| --- | --- |
| SearchInvoked (`EventHandler<FluentSearchEventArgs>`) | Raised when a search is invoked; the event argument's `Keyword` holds the current text (null is normalized to an empty string) |
| SearchCleared (`EventHandler`) | Raised after `ClearText()` empties the box |

### Methods

| Method | Description |
| --- | --- |
| `void ClearText()` | Stops the debounce timer, clears the text and raises `SearchCleared` |

### Example

```csharp
var search = new FluentSearchBar
{
    PlaceholderText = "Search products",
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

### Notes

- The Suggest-mode debounce is one-shot: the timer stops as soon as it fires and restarts on every typed character; when the text is deleted down to empty the timer is not started and nothing is raised, so clearing the UI is your business code's job (subscribe to `TextChanged`).
- In EnterKey mode pressing Enter always raises `SearchInvoked`, even with empty text; in Suggest mode Enter is not intercepted and still works as the form's AcceptButton submit.
- The clear button appears only when `ShowClearButton = true`, the control is not read-only, and the text is not empty; clicking it calls `ClearText()` and returns the focus to the input area.
- Toggling `ShowClearButton` re-runs the layout of the hosted edit box: switching it to `false` lets the text take the 28px that just freed up immediately, switching it to `true` narrows the editing area by those 28px so the text is never hidden under the clear button. `FluentPinBox.ShowRevealButton` behaves the same way.
- With text present and the clear button enabled, pressing Esc is equivalent to clicking the clear button; note this keyboard path does not check ReadOnly — Esc can still empty the text on a read-only box.
- The default event is `SearchInvoked`, so double-clicking the control in the designer enters that handler; with 32px reserved for the left icon and 28px for the clear button, leave enough width for the editing area in tight layouts.

## FluentCheckBox

Fluent checkbox: a 20px rounded square, filled with the accent color plus a check mark when checked, with three-state support (the indeterminate state shows a dash).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Checked | bool | false | Whether the box is checked; reading and writing map onto CheckState (Checked/Unchecked) |
| ThreeState | bool | false | Whether the three-state cycle is enabled |
| CheckState | CheckState | CheckState.Unchecked | Check state: Unchecked / Checked / Indeterminate |
| AutoSize | bool | true | Sizes itself to the text automatically (20px box + 8px gap + text width) |

### Events

- `CheckedChanged` (EventHandler): raised when the `Checked` boolean value changes.
- `CheckStateChanged` (EventHandler): raised when `CheckState` changes (more precise in three-state scenarios).

### Example

```csharp
var agree = new FluentCheckBox { Text = "I have read and accept the terms" };
agree.CheckedChanged += (s, e) => submitButton.Enabled = agree.Checked;
Controls.Add(agree);

var partial = new FluentCheckBox
{
    Text = "Select all (three-state)",
    ThreeState = true,
    CheckState = CheckState.Indeterminate
};
Controls.Add(partial);
```

### Notes

- With `ThreeState = true` the click cycle is: unchecked → checked → indeterminate → unchecked; `Checked` is also true in the Indeterminate state (that is, it means "not Unchecked").
- Keyboard supported: press the space key while focused to toggle the state; a change of `CheckState` raises both CheckedChanged and CheckStateChanged (as long as the state really changed).
- The default size is 120x24, but with `AutoSize = true` the control shrinks to a suitable size once Text/Font are set.
- A click has to start and end inside the box: pressing outside and releasing over it does not check it, and pressing inside then dragging out before releasing does not uncheck it — the same rule the native CheckBox applies, which keeps a stray pass of the mouse from changing state.

## FluentRadioButton

Fluent radio button: a 20px circle, filled with the accent color plus a white dot when checked; buttons that share the same parent container are mutually exclusive automatically.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Checked | bool | false | Whether the button is checked; setting it to true automatically unchecks the other FluentRadioButton instances in the same parent container |
| AutoSize | bool | true | Sizes itself to the text automatically (20px circle + 8px gap + text width) |

### Events

- `CheckedChanged` (EventHandler): raised when `Checked` changes (including when the button gets displaced by another button of the same group).

### Example

```csharp
var group = new Panel { AutoSize = true };

var light = new FluentRadioButton { Text = "Light", Checked = true, Location = new Point(0, 0) };
var dark = new FluentRadioButton { Text = "Dark", Location = new Point(0, 28) };
var system = new FluentRadioButton { Text = "Follow system", Location = new Point(0, 56) };

light.CheckedChanged += (s, e) => { if (light.Checked) SetTheme("light"); };
dark.CheckedChanged += (s, e) => { if (dark.Checked) SetTheme("dark"); };
system.CheckedChanged += (s, e) => { if (system.Checked) SetTheme("system"); };

group.Controls.AddRange(new Control[] { light, dark, system });
Controls.Add(group);
```

### Notes

- The exclusivity scope is "the same Parent container"; there is no GroupName concept. For several radio groups, put each group into its own Panel.
- Consistent with the standard RadioButton: clicking an already selected button does not uncheck it; the selection can only change by checking another button of the same group or by assigning values in code.
- The space key can check the button; while pressed, the central dot shrinks to give Fluent-style press feedback.

## FluentToggleSwitch

Fluent toggle switch: a 40x20 pill-shaped track plus a sliding knob, with a roughly 150ms slide animation on toggle and optional on/off text on the right.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Checked | bool | false | Switch state; starting an animation of the knob when it changes |
| OnContent | string | "On" | Text shown on the right in the on state; an empty string shows nothing |
| OffContent | string | "Off" | Text shown on the right in the off state; an empty string shows nothing |

### Events

- `CheckedChanged` (EventHandler): raised when `Checked` changes.

### Example

```csharp
var wifi = new FluentToggleSwitch
{
    OnContent = "On",
    OffContent = "Off",
    Checked = true,
    Width = 140
};
wifi.CheckedChanged += (s, e) => SetWifiEnabled(wifi.Checked);
Controls.Add(wifi);
```

### Notes

- The animation is driven by an internal 15ms timer; `CheckedChanged` is raised immediately when the state flips and does not wait for the animation to finish.
- The track is a fixed 40px wide on the left, and the text starts drawing 10px to the right of the track, so lengthening the text requires widening the control accordingly (default 110x24).
- Space latches on the key-down and toggles on the key-up, so holding the key down is one flip rather than a repeating one — the same answer the native check box and FluentCheckBox give. A Space carrying modifier keys (Ctrl+Space, for instance) is still treated as the control's own input key, and a switch with `Enabled = false` records the press but flips nothing.
- When the control is disposed the animation timer is stopped and disposed, so no manual cleanup is needed.
- The switch also requires both the press and the release inside its bounds: a press started elsewhere and released over the switch does not flip it, and a press started on the switch and released outside is ignored as well, matching FluentCheckBox.

## FluentSlider

Fluent slider: a 4px rounded track plus an accent-colored filled portion and a 20px composite thumb (solid outer ring + accent-colored inner dot), with dragging, keyboard and mouse wheel support.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Minimum | double | 0d | Minimum value; raising it past Maximum carries Maximum along, and the current value is re-clamped against the new span immediately |
| Maximum | double | 100d | Maximum value; pushing it below Minimum carries Minimum along, and the current value is re-clamped against the new span immediately |
| Value | double | 0d | Current value, automatically clamped to Minimum~Maximum |
| TickFrequency | double | 0d | Tick interval (in value units); 0 means no ticks are drawn, and an interval that is too dense paints at most 512 ticks per pass |

### Events

- `ValueChanged` (EventHandler): raised when `Value` changes; it fires continuously while dragging.

### Example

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

### Notes

- Keyboard: ←/↓ and →/↑ step by 1% of the range, Home/End jump to the minimum/maximum value; each mouse wheel notch adjusts by 3% of the range. Values do not snap to the ticks, which are only a visual reference.
- The tick marks are drawn below the track (2px further down from the lower edge of the thumb, 4px high); the default height of 32px accommodates them exactly, so a control that is too short will clip them, and the whole tick row is skipped while the control is disabled.
- The two ends of the span back each other up: raising `Minimum` above `Maximum` pulls `Maximum` up with it, and lowering `Maximum` below `Minimum` pulls `Minimum` down. An inverted pair makes every clamp resolve onto the same end, which reads as a dead slider, so the far bound gives way instead.
- A `TickFrequency` fine enough to ask for a sub-pixel tick stops at 512 drawn ticks per pass: painting them all would only outlast the frame, and a difference nobody can see is not worth the cost.
- The press takes the mouse capture, so a pointer that wanders off the control — or off the window — still delivers its release to the slider. If the capture is torn away by the system instead (alt-tab, a modal dialog, a button let go over another window), the gesture ends right there, and the thumb stops following a pointer that holds no button.
- `ValueChanged` fires at a high rate while dragging. If the handling is expensive (writing files, network requests), throttle inside the handler or commit on MouseUp instead.

## FluentRangeSlider

Fluent range slider: two composite thumbs on a single track, with the accent-colored segment between them marking the selected range. Where FluentSlider picks one value, this control picks a span — price bands, time windows and the like.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Minimum | double | 0d | Left end of the range; after a change, a Maximum below it is raised to Minimum and both values are re-clamped |
| Maximum | double | 100d | Right end of the range; a Minimum above it is pushed down to Maximum, same rule |
| LowerValue | double | 25d | Value of the left (lower) thumb, automatically clamped to Minimum~UpperValue |
| UpperValue | double | 75d | Value of the right (upper) thumb, automatically clamped to LowerValue~Maximum |
| TickFrequency | double | 0d | Tick interval (in value units); 0 means no ticks are drawn, and an interval that is too dense paints at most 512 ticks per pass |
| ActiveThumb | int | 1 | The thumb that currently receives keyboard/wheel input (1 = lower, 2 = upper); any assigned value other than 2 is normalized to 1; hidden from the designer property grid |
| Range | double | UpperValue - LowerValue(read-only) | Width of the selected span |

### Events

| Event | Description |
| --- | --- |
| ValueChanged (`EventHandler`) | Raised when either thumb's value changes; fires continuously while dragging |

### Example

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

### Notes

- The thumbs cannot cross: the upper bound of LowerValue is UpperValue and vice versa; assigning crossing values in code yields a clamped result, not a swap of the two.
- Mouse: dragging a thumb tracks the pointer; clicking an empty part of the track moves the nearer thumb onto the click position and makes it the active thumb.
- A thumb press takes the mouse capture right away, so a thumb dragged past either end of the track keeps following the pointer and its release still lands back on the slider. Should the system reclaim the capture (alt-tab, a modal dialog, a button let go over another window), the drag is wrapped up at once instead of leaving the thumb chasing a pointer with no button held.
- Keyboard: ←/↓ and →/↑ step the active thumb by (Maximum-Minimum)/100, Home/End send it to the range ends, each mouse wheel notch adjusts by 3 steps, and Space switches which thumb is active.
- The thumb switch is Space, not Tab: Tab belongs to the focus manager, and a control that holds it traps keyboard users with no way out. Code that switched thumbs with Tab should use Space now.
- The tick marks are drawn 2px below the lower edge of the thumbs, 4px high; the default height of 32px accommodates them exactly, and a shorter control clips them. The thumbs are 20px circles, and values do not snap to the ticks.
- A `TickFrequency` fine enough to ask for sub-pixel spacing stops at 512 drawn ticks per pass, so shrinking it further only uses up that ceiling instead of outlasting the frame; it is the same ceiling `FluentSlider` applies.
- The active thumb's inner dot grows (and shrinks again while being dragged), so the visual tells you which thumb the keyboard is acting on.
- When the range ends change, the two thumbs are re-clamped in the right order: raising `Minimum` moves the lower thumb first and only then clamps the upper one against the new span, and lowering `Maximum` works the other way round, so LowerValue and UpperValue never swap places.

## FluentTimeBar

Fluent time ruler: a tick-marked horizontal track with a draggable, resizable highlighted span, used to mark a time slot inside a range such as a day. Compared with FluentRangeSlider it adds time-scale labels, a snapping step, and the ability to shift the whole span.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Minimum | double | 0d | Value at the left end of the ruler (interpreted as hours by default) |
| Maximum | double | 24d | Value at the right end; an assigned value not greater than Minimum is corrected to Minimum + 1 |
| SelectionStart | double | 6d | Value of the span's earlier edge; snapped to Step and clamped to [Minimum, Maximum], and pushing it past SelectionEnd drags the later edge along |
| SelectionEnd | double | 12d | Value of the span's later edge, with symmetric rules (below the earlier edge it pulls SelectionStart) |
| TickInterval | double | 3d | Value gap between ruler ticks; 0 hides the ticks, negative values are clamped to 0 |
| ShowLabels | bool | true | Whether a time label is painted under the ticks; labels are thinned out automatically by measured text width when the available room runs short |
| Step | double | 0.25d | Snap granularity a selection edge can land on; values below 0.0001 are clamped to 0.0001 |
| ReadOnly | bool | false | When true, neither mouse nor keyboard can change the selection; only code assignment can |
| SelectionRange | double | SelectionEnd - SelectionStart(read-only) | Width of the selected span |

Members of the `FluentTimeBarEdge` enum (identifies which selection edge keyboard input moves):

| Member | Meaning |
| --- | --- |
| Start | The earlier (left) edge |
| End | The later (right) edge, the active edge by default |

### Events

| Event | Description |
| --- | --- |
| SelectionChanged (`EventHandler`) | Raised when either edge of the selection changes — by dragging, by keyboard, or by assigning the properties in code |

### Methods

| Method | Description |
| --- | --- |
| `void ShiftSelection(double delta)` | Moves the whole span by delta units and snaps it, keeping its length; the shift stops at the ruler ends |

### Example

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

### Notes

- Mouse: drag the round handles at the ends to resize the span, press inside the span to move it as a whole, and clicking outside the span moves the nearer edge onto the click position; the cursor turns into a left-right arrow over a handle or the span.
- The press takes the mouse capture: a handle dragged past the ends of the ruler keeps tracking the pointer and its release still arrives here, and when the capture is taken away by the system (alt-tab, a modal dialog, a button let go over another window) the drag ends on the spot rather than leaving the trim chasing a pointer that holds no button.
- Keyboard: ←/→ (and ↓/↑) move the active edge by Step, Shift multiplies a step by 4, Home/End jump the active edge to the ruler ends, and Tab switches the active edge; Tab is consumed by the control, so focus cannot leave via Tab either.
- Labels are formatted as `hh:mm` under the invariant culture, with values read as total hours (not TimeSpan.Hours), so the right end of a 24-hour ruler reads "24:00".
- When there is not enough room the labels thin themselves out: the tick mark of every TickInterval step is always painted, while the texts are handed out greedily from left to right — the label whose value equals Minimum is always drawn, and any later label whose measured text leaves less than 4px (DPI-scaled) of gap to the right edge of the last drawn one is skipped, keeping only its tick. Each label is laid out in a 48px-wide (DPI-scaled) box centered on its tick, and that box is nudged back inside the control near either end. The test compares measured text widths rather than box widths, so a wider control or a larger TickInterval means more labels.
- Tick spacing and label sizes scale with DPI, and the default 420×56 size accommodates the track, handles and one row of labels exactly; the track also yields space to the control's Padding.
- Values assigned to SelectionStart/SelectionEnd are always snapped to Step first, so reading back may return something other than what you wrote; a change smaller than the snap precision does not raise `SelectionChanged`.
- Once the span is pinned against an end of the ruler, dragging further in that direction no longer repeats `SelectionChanged` (no value moved, no event); increasing `Step` re-snaps the existing selection edges onto the new step and reports one change when they actually move.

## FluentComboBox

Fluent combo box (non-editable): a rounded shell plus an arrow on the right; clicking opens a flyout list with hover highlighting and an accent-colored selection bar.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | IList | Empty FluentItemList | Collection of candidates; elements may be any object. The default list reports its own edits: adding, removing or replacing entries directly in Items repaints the control and reconciles its derived state (a selection pushed out of range is cleared through the public SelectedIndex property, so the host receives a SelectedIndexChanged). After DataSource is set it points to the bound list, and assigning Items then throws InvalidOperationException; when the replacement list is shorter and the selection falls out of it, the selection is cleared through the SelectedIndex property, so the host receives a SelectedIndexChanged. Edits to an external list assigned to Items are invisible to the control; call RefreshItems() after editing such a list |
| DataSource | object | null | Data source: IList, IListSource, IEnumerable, DataTable, DataSet, BindingSource and the like; after the source is replaced wholesale the selection does not keep the old index, it follows the new source's currency position (item 0 right after binding, nothing selected for an empty list); both the designer smart tag and the properties window (Data category) offer a data-source dropdown |
| DataMember | string | "" | Table name to use when binding a DataSet; an invalid member does not throw, it binds an empty list |
| DisplayMember | string | "" | Name of the item property used as the display text; when empty, ToString() is used; TextSelector takes precedence over it |
| ValueMember | string | "" | Name of the item property used for SelectedValue; when empty, SelectedValue is the item itself |
| SelectedValue | object | null | ValueMember value of the selected item; assigning a value locates the selected item by value, and null or a value no item carries clears the selection to -1 with the change announced through the SelectedIndex property |
| TextSelector | Func&lt;object, string&gt; | null | Function that converts an item to its display text (equivalent to DisplayMember); when null, the item's ToString() is called |
| SelectedIndex | int | -1 | Index of the selected item; -1 means nothing is selected, and assignments are clamped automatically to [-1, Items.Count-1] |
| SelectedItem | object | null | The selected item object; when assigned, the position is located via IndexOf, and an item that is not present resets it to -1 |
| SelectedText | string | ""(read-only) | Display text of the selected item after conversion by TextSelector |
| DroppedDown | bool | false(read-only) | Whether the drop-down list is currently expanded |

The methods `OpenDropDown()` / `CloseDropDown()` are also provided.

### Events

- `SelectedIndexChanged` (EventHandler): raised when the selected item changes.
- `DropDownOpened` (EventHandler): raised after the drop-down list opens.
- `DropDownClosed` (EventHandler): raised after the drop-down list closes.

### Example

```csharp
var combo = new FluentComboBox { Width = 200 };
combo.Items = new List<object> { "Light", "Dark", "Follow system" };
combo.SelectedIndex = 0;
combo.SelectedIndexChanged += (s, e) =>
{
    ApplyTheme(combo.SelectedItem as string);
};
Controls.Add(combo);

// Use TextSelector to specify the display text when binding custom objects
var fontCombo = new FluentComboBox
{
    Width = 220,
    Items = new List<object> { new Font("Segoe UI", 9f), new Font("Consolas", 10f) },
    TextSelector = item => ((Font)item).Name
};
Controls.Add(fontCombo);

// Standard data binding: object lists / DataTable / BindingSource all work
var userCombo = new FluentComboBox { Width = 220, DisplayMember = "Name", ValueMember = "Id" };
userCombo.DataSource = users;                      // List<User>, BindingList<User>, BindingSource…
userCombo.SelectedIndexChanged += (s, e) => LoadUser((int)userCombo.SelectedValue);

var tableCombo = new FluentComboBox { Width = 220, DisplayMember = "Name", ValueMember = "Id" };
tableCombo.DataSource = dataSet;                   // A DataSet needs DataMember as well
tableCombo.DataMember = "Users";
Controls.Add(userCombo);
Controls.Add(tableCombo);
```

### Notes

- Typing text is not supported; items can only be chosen from the list. For "editable + candidates", use FluentAutoSuggestBox.
- Keyboard: F4/space/Enter expand or collapse, and while collapsed ↑/↓ switch the selected item directly; Esc closes the list. The list height is capped at 320px, and anything beyond that scrolls.
- The popup list is a separate borderless rounded form (FluentPopupForm) that closes automatically when it loses activation; `OpenDropDown()` does nothing when `Items` is empty.
- Data binding has the same semantics as the native ListControl: it is resolved through BindingContext/CurrencyManager, and after binding the item at index 0 is selected by default; several controls on the same data source share the currency position (their selections sync with each other); additions and removals on an IBindingList/BindingSource refresh the list in real time; unbinding (DataSource = null) restores the Items you had in the unbound state.
- The selection follows the list: when a shorter `Items` list is handed over, or removals in a bound list push the selection out of range, the cleanup is done through the `SelectedIndex` property — so a selection that really moved always reaches the host as a `SelectedIndexChanged`, instead of leaving outside code reading an item it never chose. Assigning `SelectedValue` `null` or a value no item carries likewise clears the selection to -1 and notifies; a value that does match selects the row carrying it. Replacing the `DataSource` wholesale hands the position over to the new source's currency manager: binding lands on item 0, an empty new list leaves nothing selected, and the resulting index change is again announced through `SelectedIndex` — no change means no extra event.
- The `Items` collection is a `FluentItemList`: single-item edits and the batch methods (`AddRange`/`InsertRange`/`RemoveRange`/`Sort`) all report back to the control, and a whole batch reports once, so a bulk fill produces a single repaint and reconciliation. This only covers the list the control hands out; edits to an external list assigned to `Items` are not observed — call the public `RefreshItems()` afterwards to re-read the list and reconcile selection and repaint.
- The designer smart tag matches the native ComboBox: select the control and click the small arrow in its top-right corner, and the "Use data binding items" checkbox switches between the two modes. Unchecked means "unbound mode", offering "Edit Items..." which opens the string collection editor (Items can be edited in the designer and are serialized with the form); checked means "bound mode", offering a "Choose Data Source" dropdown (listing the data components on this form, such as BindingSource/DataSet; supported both by .NET Framework and by the out-of-process designer of .NET 6/8/10) plus direct DataMember/DisplayMember/ValueMember entries. Unchecking it clears the DataSource and restores the unbound Items. The DataSource dropdown in the properties window is equivalent to the smart tag. .NET Framework projects additionally offer "Add Project Data Source..." in bound mode, which opens the data source wizard; for .NET projects, create new data sources through the VS menu "View → Other Windows → Data Sources".
- `ShouldSerializeItems()` is public and returns false while a `DataSource` is set, so the designer writes no Items literals into .Designer.cs and reloading the form cannot stack them on top of the bound items.

## FluentCheckComboBox

Fluent multi-selection combo box: a rounded shell with a chevron that opens a checkable list (hosted on a FluentCheckedListBox internally); the checked items are summarized inside the shell joined by Separator, and the drop-down stays open while ticking boxes. Unlike the single-selection FluentComboBox it has no "current item" concept — you read the result through CheckedItems / CheckedValues.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | IList | Empty FluentItemList | Collection of items. The default list reports its own edits, so adding, removing or replacing entries in Items repaints the control, drops checked entries whose object left the list, and re-syncs the drop-down rows and check marks. Assigning it while DataSource is set throws InvalidOperationException; reassigning keeps the checks for objects that survive into the new list. Edits to an external list assigned to Items are invisible; call RefreshItems() after editing it |
| DataSource | object | null | Data source, with the same semantics as in FluentComboBox (IList/DataTable/DataSet/BindingSource…), including the same designer smart tag |
| DataMember | string | "" | Table name to use when binding a DataSet |
| DisplayMember | string | "" | Name of the item property used as the display text; when empty, ToString() |
| ValueMember | string | "" | Name of the item property behind CheckedValues; when empty, the item itself |
| TextSelector | Func&lt;object, string&gt; | null | Function converting an item to its display text; takes precedence over DisplayMember; hidden from the designer property grid |
| Separator | string | ", " | Text placed between checked items inside the shell; null is normalized to an empty string |
| PlaceholderText | string | "" | Text shown inside the shell while nothing is checked |
| MaxDropDownHeight | int | 320 | Pixel cap for the drop-down height, minimum 32; the list scrolls beyond it |
| MaxSelectedItemsDisplay | int | 0 | How many checked items the shell names before the summary collapses into a "+N" entry; 0 lists all of them |
| KeepDropDownOpen | bool | true | Whether the drop-down stays open after an item is ticked |
| DroppedDown | bool | false(read-only) | Whether the drop-down is currently expanded |
| CheckedItems | IList | read-only | The checked item objects in ascending index order, as a freshly built snapshot on every read |
| CheckedValues | IList | read-only | The ValueMember values of the checked items |
| CheckedIndices | IEnumerable&lt;int&gt; | read-only | Indices of the checked items, ascending |
| SummaryText | string | read-only | Shell summary text: checked items joined by Separator; an empty string when nothing is checked (the shell then shows PlaceholderText) |

### Events

| Event | Description |
| --- | --- |
| CheckedItemsChanged (`EventHandler`) | Raised when the checked set changes: ticking in the list, SetItemChecked, SelectAll, ClearSelection; a batch operation raises it once |
| DropDownOpened (`EventHandler`) | Raised after the drop-down opens |
| DropDownClosed (`EventHandler`) | Raised after the drop-down closes (including the automatic close on deactivation) |

### Methods

| Method | Description |
| --- | --- |
| `bool GetItemChecked(int index)` | Whether the item at the given index is checked; out-of-range returns false |
| `void SetItemChecked(int index, bool value)` | Sets one item's check in code; an out-of-range index throws ArgumentOutOfRangeException; assigning the current value does nothing |
| `void SelectAll()` / `void ClearSelection()` | Check every item / clear all checks |
| `void OpenDropDown()` / `void CloseDropDown()` | Open/close the drop-down; Open does nothing when Items is empty, the control is disabled, or it is already dropped |
| `void RefreshItems()` | Re-reads the Items list and runs the same reconciliation: drops checks for objects no longer in the list, re-syncs the drop-down rows and check marks, repaints. Call it after editing a list you assigned to Items |

### Example

```csharp
var tags = new FluentCheckComboBox
{
    PlaceholderText = "Select tags",
    MaxSelectedItemsDisplay = 2,
    Width = 260
};
tags.Items = new List<object> { "Urgent", "In Progress", "Blocked", "Done" };
tags.SetItemChecked(0, true);
tags.CheckedItemsChanged += (s, e) => ApplyFilter(tags.CheckedItems);
Controls.Add(tags);
```

### Notes

- Checks are recorded against the items themselves, not their positions: inserting or removing an entry in a bound list keeps every remaining check on the object it belongs to, and handing the control a new `Items` list or data source keeps the checks for objects present in both lists while quietly dropping the ones that no longer exist.
- The default `Items` collection is a `FluentItemList`; single-item edits and batch methods (`AddRange`/`InsertRange`/`RemoveRange`/`Sort`) report back to the control, a batch reporting once. Removed items are also dropped from the checked state and the control repaints. Edits to an external list assigned to `Items` are invisible to the control; call `RefreshItems()` afterwards to re-read the list and run the same reconciliation.
- `CheckedItems` / `CheckedValues` build a new list on every read; mutating the returned list does not change the control, use `SetItemChecked` to write state back.
- The drop-down is a separate FluentPopupForm that closes automatically on deactivation and raises `DropDownClosed`; with `KeepDropDownOpen = false` it closes right after each tick.
- Keyboard: F4/space/Enter expand or collapse the drop-down, Esc closes it; once open, the focus sits on the check list.
- Overlong shell text is trimmed with an ellipsis; to control the verbosity prefer `MaxSelectedItemsDisplay` over shrinking the control. The layout reserves 12px on the left and a 32px chevron area on the right; the default size is 240×32.
- The designer offers the same smart tag as FluentComboBox (edit Items in unbound mode / pick a data source in bound mode).
- The shell follows theme switches: its colors refresh with the palette. The theme subscription is created once, when the first handle is created, and released together with the control, so rebuilding the handle repeatedly does not stack up subscriptions and a form that keeps creating and disposing this control over a long run is left with no dangling theme callback.

## FluentDropDownList

Fluent flyout list control: 32px rows, a light fill on hover, and an accent-colored vertical bar to the left of the selected item. It is the internal implementation of the ComboBox / AutoSuggestBox popup list, but it can also be used on its own.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | IList | Empty FluentItemList | Collection of list items. The default list reports its own edits: adding, removing or replacing entries in Items repaints the control, and an out-of-range selection is cleared through the SelectedIndex property (raising the event). Reassigning it resets the scroll position. Assigning Items after DataSource is set throws InvalidOperationException. Edits to an external list assigned to Items are invisible to the control; call RefreshItems() after editing such a list |
| DataSource | object | null | Data source, with the same semantics as in FluentComboBox (IList/DataTable/DataSet/BindingSource…), including the same designer smart tag |
| DataMember | string | "" | Table member of a DataSet |
| DisplayMember | string | "" | Name of the display-text property; TextSelector takes precedence |
| ValueMember | string | "" | Property name behind SelectedValue |
| SelectedValue | object | null | ValueMember value of the selected item; can be assigned to locate the item by value, and a value no item carries clears the selection to -1 and raises SelectedIndexChanged |
| TextSelector | Func&lt;object, string&gt; | null | Function that converts an item to its display text; when null, ToString() is called |
| SelectedIndex | int | -1 | Index of the selected item; when it changes, the list scrolls automatically to make it visible |
| SelectedItem | object | null(read-only) | The currently selected item object |
| ItemHeight | int | 32(read-only) | Fixed row height, useful for computing the height of the popup form |

### Events

- `ItemClicked` (EventHandler): raised when an item is clicked with the mouse, or when Enter is pressed on the selected item.
- `SelectedIndexChanged` (EventHandler): raised when `SelectedIndex` changes (moving the highlight with the keyboard also triggers it).

### Example

```csharp
var popup = new FluentPopupForm();
var list = new FluentDropDownList
{
    Items = new List<object> { "New", "Open", "Save" },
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

### Notes

- Keyboard: ↑/↓ move the selected item, Home/End jump to the first/last item, Enter raises `ItemClicked`; the mouse wheel scrolls the list (there is no scroll bar, only a scroll offset).
- The self-drawn background uses the theme's AcrylicBackgroundFillDefault color. It is normally hosted inside a FluentPopupForm to get the complete Fluent flyout surface (rounded corners, shadow, Esc/loss-of-activation closing).
- Unlike FluentComboBox, it has no shell and no arrow, and `SelectedIndexChanged` only signals a highlight change; use `ItemClicked` as the point where a choice is actually confirmed.
- `SelectedValue` follows the same rule as in FluentComboBox: a value no item carries clears the selection to -1 and raises `SelectedIndexChanged`, and there is no way to end up displaying an item nobody selected.
- When a change in the bound source pushes the highlighted item out of the list (the list shrank past the selection, or the data source was swapped), `SelectedIndex` falls back to a valid value — usually -1 — through the property and `SelectedIndexChanged` is raised, so the host learns about it instead of being left with a silently rewritten selection that no longer matches the list.
- The default `Items` collection is a `FluentItemList`; single-item edits and batch methods (`AddRange`/`InsertRange`/`RemoveRange`/`Sort`) report back to the control, a batch reporting once, so edits repaint and reconcile an out-of-range highlight right away. The public `RefreshItems()` method covers the case of an external list assigned to `Items`: call it after editing such a list to re-read the collection and run the same selection cleanup and repaint.

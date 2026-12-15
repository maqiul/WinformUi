# Date, Time and Color Controls Reference

This document covers the eight date/time/color related controls in WinformUi: `FluentCalendar`, `FluentCalendarDatePicker`, `FluentDatePicker`, `FluentTimePicker`, `FluentClock`, `FluentFlipClock`, `FluentCalendarWithClock`, `FluentColorPicker`. All of them live in the namespace `WinformUi.Controls` and re-skin automatically with the theme (light/dark/accent color) driven by `ApplicationThemeManager`. Properties, events and default values all follow the sources; the example snippets can be dropped straight into form or page code (you need to import namespaces such as `System`, `System.Drawing`, `System.Windows.Forms`, `WinformUi.Controls`, `WinformUi.Theming` yourself).

## FluentCalendar

Self-drawn monthly calendar: a month title with previous/next month navigation buttons, a weekday header row, and a 6×7 date grid, with a circular highlight for today, a rounded block for the selected date, and hover feedback.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| DisplayMonth | DateTime | First day of the current month | The month currently displayed; assigning a value automatically normalizes it to the 1st of that month, and a change raises DisplayMonthChanged. |
| SelectedDate | DateTime? | null | The selected date; an assignment carrying a time component is normalized to midnight of that day — the grid holds midnight cells, so a timed value would match none of them; assigning a non-null value switches DisplayMonth to the month that contains the date. |

### Events

| Event | Description |
| --- | --- |
| DateSelected | Raised when the user clicks a date cell and the selection actually changes (clicking a date that overflows into the previous/next month also selects it and jumps to that month); clicking the already-selected cell again does not raise it. |
| DisplayMonthChanged | Raised when the displayed month changes (caused by clicking the navigation buttons or by setting DisplayMonth/SelectedDate). |

### Example

```csharp
var calendar = new FluentCalendar();
var state = new FluentLabel { Text = "Click a day", AutoSize = true };
calendar.DateSelected += (s, e) => state.Text = calendar.SelectedDate.HasValue
    ? calendar.SelectedDate.Value.ToString("D") : "Click a day";
calendar.DisplayMonthChanged += (s, e) =>
    Console.WriteLine(calendar.DisplayMonth.ToString("Y"));

// Preselect a date (automatically jumps to the corresponding month)
calendar.SelectedDate = new DateTime(2026, 5, 20);

Controls.Add(calendar);
Controls.Add(state);
```

### Notes

- The weekday row uses the current culture's `ShortestDayNames`, and the first day of the week comes from the current culture's `FirstDayOfWeek`.
- Default size 280×292, `TabStop = false`, so it does not take part in the Tab key focus cycle.
- Today is drawn as a filled circle in the accent color and the selected date as a rounded block in the accent color; dates outside the displayed month use the disabled text color.

## FluentCalendarDatePicker

Calendar-style date picker: a text shell plus a calendar icon; clicking opens a flyout that hosts an embedded `FluentCalendar`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SelectedDate | DateTime? | null | The selected date; assignments are normalized to midnight of that day. When empty the placeholder text is shown. Note: assigning a different date in code also raises DateSelected; assigning a value that is unchanged after normalization returns early and raises nothing. |
| PlaceholderText | string | "Pick a date" | Placeholder text shown while no date is selected. |

### Events

| Event | Description |
| --- | --- |
| DateSelected | Raised when the selected date changes, including both the user picking a date in the popped-up calendar and code setting SelectedDate. |

### Example

```csharp
var picker = new FluentCalendarDatePicker { Width = 200, PlaceholderText = "Select a date" };
var state = new FluentLabel { Text = "No date selected", AutoSize = true };
picker.DateSelected += (s, e) => state.Text = picker.SelectedDate.HasValue
    ? picker.SelectedDate.Value.ToString("D") : "No date selected";

Controls.Add(picker);
Controls.Add(state);
```

### Notes

- Default size 200×32; a click, the space bar, or the Enter key opens the calendar flyout, and Esc closes it.
- The selected date is displayed using the current culture's short date pattern ("d").
- The flyout is hosted by an internal `FluentPopupForm`, which closes automatically when the control is disposed.

## FluentDatePicker

Segmented date picker: three segments for day / month / year, each of which opens the corresponding drop-down list when clicked.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SelectedDate | DateTime | DateTime.Today | The selected date; a change of the value raises DateSelected. |

### Events

| Event | Description |
| --- | --- |
| DateSelected | Raised when the date changes because the user picked a new value in a segment list, or when a new value is assigned in code. |

### Example

```csharp
var datePicker = new FluentDatePicker { Width = 280 };
datePicker.DateSelected += (s, e) =>
    Console.WriteLine(datePicker.SelectedDate.ToString("d"));

// Preselect a date
datePicker.SelectedDate = new DateTime(2026, 11, 1);

Controls.Add(datePicker);
```

### Notes

- Default size 260×32; month names come from the current culture's `DateTimeFormat.MonthNames`.
- The year list spans the currently selected year ±50; when the month or year changes, the "day" segment is automatically narrowed to the number of days in the target month (so January 31 becomes February 28/29 when switching to February).
- The segment lists use an internal `FluentDropDownList`, and the pop-up position automatically avoids the bottom screen edge (opening upwards when there is not enough room).

## FluentTimePicker

Time picker: displays HH:mm, and clicking opens a two-column list of hours/minutes with Confirm (✓) and Cancel (✕) buttons at the bottom.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SelectedTime | TimeSpan | DateTime.Now.TimeOfDay (the current time at construction) | The selected time; only hours and minutes are displayed and selectable, and seconds are zeroed on confirmation. |

### Events

| Event | Description |
| --- | --- |
| TimeSelected | Raised when the user picks a new time by clicking the Confirm button, or when a new value is assigned in code; clicking Cancel does not raise it. |

### Example

```csharp
var timePicker = new FluentTimePicker { Width = 160 };
timePicker.TimeSelected += (s, e) =>
    Console.WriteLine(string.Format("{0:00}:{1:00}",
        timePicker.SelectedTime.Hours, timePicker.SelectedTime.Minutes));

// Preselect 09:30
timePicker.SelectedTime = new TimeSpan(9, 30, 0);

Controls.Add(timePicker);
```

### Notes

- Default size 160×32; the hour column covers 00–23 and the minute column 00–59, both on a 24-hour clock.
- The selection is committed only when the Confirm button is clicked; clicking Cancel, or simply closing the flyout, leaves SelectedTime unchanged.

## FluentClock

Analog clock face: a self-drawn dial with ticks, hour/minute/second hands and a digital line underneath; it follows the system clock by default, but the application can assign Time to drive the hands (a countdown, a demo, any custom time source). It displays the time rather than collecting input — use `FluentTimePicker` or `FluentCalendarWithClock` when the user should pick a time.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Time | DateTime | DateTime.Now (at construction) | The time shown by the hands. Any assignment takes the control off the system clock (equivalent to setting UseSystemTime to false) and stops its timer; assigning the current value raises no event. The property carries no [DefaultValue] attribute, and designer serialization only writes it while in manual mode. |
| UseSystemTime | bool | true | Whether the hands follow the system clock, refreshed once per second; setting it to true immediately resets Time to DateTime.Now. |
| ShowSeconds | bool | true | Whether the second hand (accent color) is drawn. |
| SweepSeconds | bool | false | Whether the second hand glides instead of stepping once a second: while true, the timer interval drops to 60 ms and the millisecond part of the time is taken into account; only meaningful while UseSystemTime is true. |
| ShowNumerals | bool | true | Whether the numerals 12, 3, 6 and 9 are drawn inside the dial. |
| ShowDigital | bool | true | Whether the digital time line is drawn under the dial; when on, it reserves 28 (DPI-scaled) units of height at the bottom. |
| Is24Hour | bool | true | Digital-line format: HH:mm:ss / HH:mm when true, 12-hour with AM/PM when false; does not affect hand angles. |
| RingThickness | int | 3 | Thickness of the outer accent ring in logical units (scaled by DPI); values below 0 clamp to 0, and 0 skips the ring. |

### Events

| Event | Description |
| --- | --- |
| TimeChanged | Raised whenever the displayed time moves on: once per tick in system-time mode (1000 ms, or 60 ms when SweepSeconds is on), and whenever an assignment changes the manual value. |

### Example

```csharp
var clock = new FluentClock { Size = new Size(200, 220) };
clock.TimeChanged += (s, e) => Console.WriteLine(clock.Time.ToString("T"));

// Appearance toggles: hide the numerals and the digital line
clock.ShowNumerals = false;
clock.ShowDigital = false;

// Take over the time source and show a fixed time (assigning stops the system clock automatically)
clock.Time = new DateTime(2026, 5, 20, 15, 4, 30);

// Resume following the system clock with a sweeping second hand (the timer interval drops to 60 ms)
clock.UseSystemTime = true;
clock.SweepSeconds = true;

// Drop the outer ring (both the ring and the second hand use the accent color)
clock.RingThickness = 0;

Controls.Add(clock);
```

### Notes

- Default size 180×200, `TabStop = false`, and the control clears its selectable style; it reacts to no mouse or keyboard interaction at all.
- The dial is a circle laid out and centered using the shorter side of the control; with ShowDigital on, the dial's square height is the control height minus the reserved line.
- The hour and minute hands carry a short tail behind the center (about 16% of the hand length), and both ends of every hand are rounded.
- Even with SweepSeconds off, the hour and minute hands advance continuously in proportion to the seconds (the minute hand nudges once a second) rather than jumping on the full minute.
- The seconds in the digital line follow ShowSeconds: when it is off the line reads HH:mm (or hh:mm tt).
- The dial surface blends the theme's `ControlAltFillSecondary` over the parent's background, so it adapts automatically to whatever it sits on.
- The timer is WinForms' `System.Windows.Forms.Timer`; ticks and TimeChanged are dispatched on the UI thread.
- Starting and stopping the timer depend only on UseSystemTime, Enabled and whether the handle is created: setting Enabled to false or switching to manual mode stops it, but the control never checks Visible — a hidden control keeps ticking and keeps raising TimeChanged; its Invalidate calls simply produce no painting.
- In manual mode (UseSystemTime = false) the time does not advance on its own and the timer is fully stopped; drive any animation yourself from the outside, for example a countdown.
- The dial draws 60 ticks, with the four quarter marks thicker and longer; the hour and minute hands and the ticks use the primary text color, the second hand and the ring use the accent color, and a small hub dot covers the center.
- With Enabled = false the hour/minute hands and the ticks switch to the disabled text color while the second hand and the ring keep the accent color.
- The digital line is centered under the dial at title size; when Is24Hour is false, the AM/PM designator comes from the current culture.
- All visuals read from the current palette, so switching themes with `ApplicationThemeManager.Apply(ApplicationTheme.Light|Dark)` re-skins the control automatically.

## FluentFlipClock

Split-flap clock: each hour/minute/second digit sits on its own dark card, and a card folds down along its midline whenever its digit changes. Like `FluentClock` it is a display-only control; take over Time to drive it from a countdown or any other data source.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Time | DateTime | DateTime.Now (at construction) | The time shown by the cards. Any assignment takes the control off the system clock (equivalent to setting UseSystemTime to false). The property carries no [DefaultValue] attribute. |
| UseSystemTime | bool | true | Whether the cards follow the system clock, refreshed once per second; setting it to true immediately resets Time to DateTime.Now. |
| ShowSeconds | bool | true | Whether the two seconds cards are shown: on gives 6 cards, off gives 4. |
| Is24Hour | bool | true | The hour cards run 00–23 or 12-hour; in 12-hour mode an AM/PM label is drawn to the right of the card row. |
| DigitSize | Size | 46×66 | Base size of one digit card (scaled by DPI); assignments clamp the width to at least 16 and the height to at least 24. |
| FlipDuration | int | 320 | Milliseconds a flap takes to fold down; 0 snaps the digit with no animation, negative values clamp to 0. |
| CardBackColor | Color | Color.Empty | Card surface colour; Color.Empty follows the theme's `ControlStrongFillDefault` (translucent dark grey in light, translucent pale grey in dark), and the control repaints on assignment. |
| CardForeColor | Color | Color.Empty | Digit colour; while empty it is chosen dark or light from the composited card surface, and an explicit value is used as given. |

### Events

| Event | Description |
| --- | --- |
| TimeChanged | Raised when the digit combination on show changes; it fires as soon as the change is detected, without waiting for the flip animation to finish. An assignment that leaves all six hour/minute/second digits unchanged (a millisecond-only change, say) does not raise it. |

### Example

```csharp
var flip = new FluentFlipClock { Size = new Size(340, 100) };
flip.TimeChanged += (s, e) => Console.WriteLine(flip.Time.ToString("HH:mm:ss"));

// Hours and minutes only: hide the seconds cards and the row shrinks to 4 cards
flip.ShowSeconds = false;

// Bigger cards, snappier flip
flip.DigitSize = new Size(56, 80);
flip.FlipDuration = 200;

// Drive a 10-minute countdown from outside: take over the time source first, then advance it
flip.UseSystemTime = false;
flip.Time = DateTime.Now.AddMinutes(10);
var ticker = new System.Windows.Forms.Timer { Interval = 1000 };
ticker.Tick += (s, e) => flip.Time = flip.Time.AddSeconds(-1);
ticker.Start();

Controls.Add(flip);
```

### Notes

- Default size 320×92, `TabStop = false`, no mouse or keyboard handling; the card row is centered inside the control.
- Two internal timers drive the control: the system-time timer runs at a 1000 ms interval (only while UseSystemTime = true, Enabled = true and the handle is created — hiding the control does not stop it), and the animation timer runs at 15 ms (about 66 fps), starting only while some card is mid-flap and stopping itself once all cards have landed. The fold decelerates with a quadratic ease-out, and changing FlipDuration mid-animation is picked up on the next tick from the already elapsed time.
- Each card is built from a top half, a bottom half and a moving flap: during the first half of the fold the old digit's top swings down, during the second half the new digit's bottom unfolds, with the flap and its digit squeezed together and a shadow whose strength tracks the fold, over a permanent crease line.
- The card surface comes from the palette's `ControlStrongFillDefault` and the digit ink is picked dark or light from the composited card, so both themes get the strongest available contrast; the crease line is the ink at 47% opacity. The digits are bold in the library's resolved font family, and the colon separator dots and AM/PM label come from the palette as well. With `Enabled = false` the digits drop to 47% opacity.
- Changing ShowSeconds or Is24Hour resets the internal digit cache, so the next frame lands on the new layout directly without playing a flip.
- Each card tracks its own digit and fold progress: within a pair, only the position whose value changed flips while its neighbour stays put.
- The digit font size is recomputed as roughly 0.62 × the card height and cached, rebuilt when the card size or the DPI changes; layout metrics (4-unit card gaps, a 14-unit colon column, a 30-unit AM/PM column) all scale with the DPI.
- In 12-hour mode the hour cards run 01–12, and AM/PM is decided by whether the underlying Time's hour is below 12, independent of the digits shown.
- With ShowSeconds = false the display holds hours and minutes only: the system tick still runs every second, but TimeChanged fires only when an hour or minute digit actually changes (about once a minute).
- With FlipDuration = 0 new digits land immediately and the animation timer never starts; setting it to 0 mid-flap finishes the fold on the next tick (roughly 15 ms later).
- Both timers are `System.Windows.Forms.Timer`; ticks and TimeChanged are dispatched on the UI thread.
- Internal state is allocated for up to 8 digit slots; the clock display uses at most 6, so the cap is never reached.
- The display is accurate to the second only — milliseconds affect neither layout nor animation; the row is laid out centered by its content width and does not scale down with the control, so a control narrower than the content clips the outer cards, and midnight 00 renders as 12 in 12-hour mode.
- Switching themes with `ApplicationThemeManager.Apply(ApplicationTheme.Light|Dark)` recomputes the card surface, the digits, the crease, the separator dots and the AM/PM label together; a colour you set through `CardBackColor` or `CardForeColor` stays exactly as given.

## FluentCalendarWithClock

A calendar and a clock side by side in one picker: the left half is a month grid painted by the panel itself (with a header carrying previous/next arrows and a today button), the right column has hour and minute stepper fields on top and an analog dial (an internal `FluentClock`) below, plus an optional confirm/cancel button row at the bottom. It suits being embedded in a form, a drawer or a flyout to pick date and time in one surface; it is a different shape from the click-then-pick-out `FluentTimePicker` and `FluentCalendarDatePicker`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SelectedDateTime | DateTime | Today at 00:00 (i.e. DateTime.Today) | The picked date and time. Assignments clamp the date into [MinDate, MaxDate] while keeping its time-of-day, and always raise SelectedDateTimeChanged even when the value does not change. To show the current moment, assign DateTime.Now explicitly. |
| MinDate | DateTime | 1900-01-01 | Earliest selectable day; the time part is dropped on assignment, and a value later than MaxDate pushes MaxDate up to the same day. |
| MaxDate | DateTime | 2100-12-31 | Latest selectable day; the time part is dropped on assignment, and a value earlier than MinDate pulls MinDate down to the same day. |
| ShowClock | bool | true | Whether the right column (time fields and dial) is shown; turning it off lets the grid take the full width, and the confirm/cancel buttons are unaffected. |
| ShowConfirmButtons | bool | true | Whether the bottom confirm/cancel button row is shown. |
| SelectTimeOnConfirm | bool | true | Whether the dial follows the picked time: true detaches the internal clock from the system and syncs it to SelectedDateTime; false lets the dial fall back to the system time (display only — it never writes back into SelectedDateTime). |
| ConfirmText | string | "OK" | Caption of the confirm button, marked localizable. |
| CancelText | string | "Cancel" | Caption of the cancel button, marked localizable. |
| VisibleMonth | DateTime | First day of the current month | Read-only; the month the grid is showing. Hidden from the property browser and not assignable. |

### Events

| Event | Description |
| --- | --- |
| SelectedDateTimeChanged | Raised when the picked date or time changes: clicking a day, stepping hours/minutes, assigning in code, and MinDate/MaxDate tightening that folds the picked day back into the range. |
| Confirmed | Raised when the confirm button is clicked, or when Enter is pressed while the panel has focus; it only signals — it does not change any value. |
| Cancelled | Raised when the cancel button is clicked; it does not revert any earlier change. |

### Methods

| Method | Description |
| --- | --- |
| PreviousMonth() | Moves the grid one month back; does nothing when the whole target month lies before MinDate. |
| NextMonth() | Moves the grid one month forward; does nothing when the whole target month lies after MaxDate. |
| SelectToday() | Selects today and brings the view back to the current month; keeps the picked time of day. |
| AddHours(int hours) | Adds hours to the whole SelectedDateTime (not a modulo inside the hour field): crossing a day moves the date and the month view along with it, an out-of-range day folds back to MinDate/MaxDate while keeping the time-of-day; a zero argument does nothing. |
| AddMinutes(int minutes) | Same rules, in minutes, carrying into the hour and the day. |

### Example

```csharp
var picker = new FluentCalendarWithClock { Size = new Size(500, 340) };

// The default is today at 00:00; assign Now to bring in the current time
picker.SelectedDateTime = DateTime.Now;

// Restrict the choice to appointments within the next 7 days
picker.MinDate = DateTime.Today;
picker.MaxDate = DateTime.Today.AddDays(7);

picker.Confirmed += (s, e) => Console.WriteLine(picker.SelectedDateTime.ToString("G"));
picker.Cancelled += (s, e) => picker.SelectedDateTime = DateTime.Today;

Controls.Add(picker);
```

### Notes

- Derived from `Panel`: default size 460×320, MinimumSize 320×240; with Padding left unset the layout uses an implicit 10-unit inset. The month grid, header buttons and time fields are all painted by the panel; the only real children are the internal `FluentClock` (created with ShowDigital = false, ShowSeconds = false) and two `FluentButton`s (confirm Primary, cancel Secondary).
- The right column stacks, from top to bottom: the hour field, the minute field, the dial, then the button row; the dial's side is the smaller of the column's remaining height and its width, centered horizontally, and the buttons hug the bottom-right corner.
- The hour/minute fields are painted, not real text boxes: there is no typing path, only the up/down arrows beside each row or the mouse wheel over a field (arrows and boxes both respond), stepping by one; clicking a field makes it the active one (accent border).
- Stepping is a whole `DateTime + TimeSpan` addition: subtracting an hour from 00:30 yields 23:30 of the previous day, with the grid selection and the month view moving together.
- Tightening MinDate/MaxDate immediately folds an out-of-range picked day back to the nearest range end and raises SelectedDateTimeChanged; days outside the range render in the disabled color and ignore clicks.
- Confirm/cancel carry no "commit draft" semantics: every click and step applies live and raises SelectedDateTimeChanged, and Cancelled rolls nothing back. For confirm-to-apply behavior, cache the initial value yourself and restore it in Cancelled.
- Keyboard: Left/Right change the month, Up/Down step the active field (the hour by default when no field is active), Enter is the same as clicking confirm; the panel itself has TabStop = false while the two inner buttons take part in the Tab cycle.
- The control subscribes to theme changes and paints with the theme's `ApplicationBackground`; the embedded dial re-skins from the palette like `FluentClock` does, so `ApplicationThemeManager.Apply(ApplicationTheme.Light|Dark)` covers the whole composite.

## FluentColorPicker

Color picker: a hue/saturation spectrum area, a brightness slider, a hex input box, and a color preview swatch.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Color | Color | Red #FF0000 (initial HSV is 0,1,1) | The current color; stored internally as HSV and converted to RGB on read (Alpha is always 255). Assigning a different color raises ColorChanged; assigning the color it already has raises nothing. |

### Events

| Event | Description |
| --- | --- |
| ColorChanged | Raised when the color actually changes: while dragging in the spectrum area or on the brightness slider it fires only when the resulting color differs from the current one, and also when the hex input commits or code sets a different Color. |

### Example

```csharp
var picker = new FluentColorPicker();
var state = new FluentLabel { Text = "#FF0000", AutoSize = true };
picker.ColorChanged += (s, e) =>
{
    Color c = picker.Color;
    state.Text = string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
};

// Preselect a color
picker.Color = Color.FromArgb(0x00, 0x78, 0xD4);

Controls.Add(picker);
Controls.Add(state);
```

### Notes

- Default size 260×264, `TabStop = false`; in the spectrum area the horizontal axis is hue (0–360°) and the vertical axis is saturation (1 at the top, 0 at the bottom, i.e. fully saturated over white), with the slider below controlling brightness. Picking and painting share one coordinate system: clicking a pixel returns the colour that pixel shows.
- The hex input box accepts `#RRGGBB` or `RRGGBB` (6 digits) and commits on losing focus or when Enter is pressed; invalid input reverts to the current color's text.
- During dragging, ColorChanged fires at a high rate, so apply your own throttling if the handler does significant work.
- Even when the control is squeezed to a tiny size, the spectrum and value rectangles keep at least 1 pixel of width and height: the divisions that map the pointer to hue, saturation, and brightness always have a real denominator, so painting cannot fail on a zero-width rectangle.

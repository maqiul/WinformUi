# Widgets Reference

This document covers sixteen widgets in WinformUi: the eight basic widgets — `FluentIcon` (symbol/image icon renderer), `FluentPictureBox` (rounded-corner picture box), `FluentCodeBlock` (syntax-highlighted code block), `FluentRichTextBox` (Fluent rich-text editing/read-only box), `FluentScrollBar` (thin dynamic scrollbar), `FluentToolStrip` (themed toolbar), `FluentNotifyIcon` (tray icon component), and `FluentToast` (in-app floating notification) — plus eight media/presentation controls: `FluentGifImage` (animated image host), `FluentCompareSlider` (before/after comparison slider), `FluentPreviewSlider` (scrub slider with frame preview), `FluentCarousel` (slide show), `FluentCoverFlow` (cover flow), `FluentCoverView` (cover gallery), `FluentChatBubble` (chat bubble), and `FluentSparkline` (sparkline). All live in the `WinformUi.Controls` namespace; theme colors automatically reskin with the current palette of `ApplicationThemeManager`. Every control that subscribes to theme changes establishes the subscription when its handle is created and releases it in `Dispose`. Properties, events, and default values are all taken from the source code; the example snippets below omit `using` lines and can be dropped directly into form or page code.

## FluentIcon

A lightweight icon renderer: inside a small, non-focusable, Tab-excluded control (16×16 by default) it paints a Fluent System Symbol (regular or filled variant), a raw glyph character from any icon font, or an image, scaling automatically to the control size and tinting according to the theme.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Symbol | SymbolRegular | SymbolRegular.Empty | Regular-variant Fluent symbol; falls back to other icon sources when Empty. |
| FilledSymbol | SymbolFilled | SymbolFilled.Empty | Filled-variant Fluent symbol; takes priority over Symbol when non-Empty. |
| Glyph | string | "" | Raw glyph character (can come from any icon font); used only when no symbol or image is set. Assigning null is treated as an empty string. |
| Image | Image | null | Bitmap source, drawn centered and aspect-fit scaled; takes priority over all glyph sources. Marked RefreshProperties.Repaint. |
| Foreground | Color | Follows theme | Alias wrapper over ForeColor; hidden from the designer (Browsable=false, not serialized); always follows the theme text color when not explicitly assigned. |

Painting priority is: Image > FilledSymbol > Symbol > Glyph; when none of the four is set, only blank space is drawn.

### Example

```csharp
// Fluent symbol icons (regular + filled)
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

// Raw glyph character
var glyphIcon = new FluentIcon
{
    Glyph = "\uE713",
    Size = new Size(16, 16),
    Location = new Point(68, 12)
};

// Image source: aspect-fit scaling, centered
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

### Notes

- Default size is 16×16; the constructor sets `TabStop = false` and turns off `ControlStyles.Selectable`, so the control can never receive focus and does not respond to the keyboard.
- The glyph font size is computed automatically from the control's shorter side: `max(6, min(width, height)) × 0.75` points, so changing `Size` scales the icon.
- When disabled (`Enabled = false`), the glyph is tinted with the palette's `Palette.TextFillDisabled`.
- Glyphs are drawn with shared fonts cached internally; user code is not involved in their lifecycle, so do not attempt to dispose these fonts.
- Image drawing enables HighQualityBicubic interpolation; the `Image` property does not take ownership of the passed-in image, and the caller must still dispose the `Image` after the control is disposed.
- Before painting, `FluentGraphics.SetupGraphics` uniformly configures antialiasing and other graphics quality settings.

## FluentPictureBox

A Fluent-flavored picture box derived from the native `PictureBox`: the constructor sets `SizeMode` to `Zoom` (aspect-fit scaling), replaces the background with transparent unless it was explicitly set, and optionally uses `CornerRadius` to achieve corner clipping plus a 1px divider-color outline.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| CornerRadius | int | 0 | Corner radius in 96-DPI device-independent pixels; 0 means no clipping and no border; negative values are clamped to 0. Scaled internally by the control's current DPI. |
| SizeMode | PictureBoxSizeMode | Zoom (preset by constructor) | Inherited from PictureBox; the constructor presets the aspect-fit zoom mode, which you may change back as needed. |
| BackColor | Color | Transparent (after theme application) | At construction, if it is still SystemColors.Control it is replaced with transparent, so the image floats over the parent surface. |

All other properties (`Image`, `InitialImage`, `ErrorImage`, etc.) are native `PictureBox` capabilities, left unchanged.

### Example

```csharp
var avatar = new FluentPictureBox
{
    Image = Image.FromFile("avatar.jpg"),
    Size = new Size(96, 96),
    CornerRadius = 48,          // Circular avatar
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

### Notes

- When `CornerRadius > 0`: painting is clipped to a rounded-rect path before calling the base class, then a 1px hairline border is drawn along a rounded rect inset by 0.5px using `Palette.DividerStrokeDefault`; the radius is scaled by `ControlHelper.DpiOf(this) / 96f`, keeping the visual proportion consistent at high DPI.
- The theme subscription is established in `OnHandleCreated`, and theme switches trigger an automatic repaint; the subscription is released in `Dispose`.
- Instances whose `BackColor` was explicitly set are not changed to transparent by the theme-application logic.
- Inherits PictureBox's Image lifecycle semantics: dispose the assigned `Image` yourself when you are done with it.

## FluentGifImage

An animated image host: it plays GIF-style multi-frame images inside a rounded, clipped surface with a Fluent elevation border, and can be frozen on any frame. Unlike `FluentPictureBox`, it takes over frame advancement and repaint pacing itself, making it the right choice for emoji animations, loading spinners, and similar content; static images work too, degrading to a rounded bordered image surface.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Image | Image | null | The picture to display; animated formats play frame by frame. Assigning a new image stops the old animation, resets `FrameIndex` to 0, and starts playing immediately if `AutoPlay` is true. DefaultProperty. |
| SizeMode | PictureBoxSizeMode | Zoom | Supports Normal/Zoom/StretchImage/CenterImage, all honoring `Padding`; Zoom scales aspect-fit and centers. |
| CornerRadius | int | 4 | Corner radius of the clipped surface, in raw pixels (not DPI-scaled); negative values are clamped to 0, 0 disables clipping. |
| ShowBorder | bool | true | Draws a rounded elevation border when `CornerRadius > 0`, otherwise a 1px square border; turning it off leaves only the picture. |
| AutoPlay | bool | true | Starts playing as soon as a picture is assigned; setting false stops frames immediately, setting true resumes. |
| IsPlaying | bool | — | Read-only; whether frames are currently being advanced. |
| CanAnimate | bool | — | Read-only; whether the assigned picture is multi-frame (`ImageAnimator.CanAnimate`). |
| FrameIndex | int | — | Read-only; frame ticks received since the picture was assigned; stays 0 for a static image. |

### Methods

| Method | Description |
| --- | --- |
| Play() | Starts advancing frames; note that it also sets `AutoPlay` back to true. |
| Pause() | Stops frame advancement and freezes the picture on the current frame; a later `Play()` continues from that frame instead of restarting. |

### Example

```csharp
var gif = new FluentGifImage
{
    Location = new Point(16, 16),
    Size = new Size(160, 160),
    CornerRadius = 8
};
gif.Image = Image.FromFile(@"Assets\loading.gif");

var toggle = new FluentButton { Text = "Pause", AutoSize = true, Location = new Point(16, 188) };
toggle.Click += (s, e) =>
{
    if (gif.IsPlaying) { gif.Pause(); toggle.Text = "Play"; }
    else { gif.Play(); toggle.Text = "Pause"; }
};

Controls.Add(gif);
Controls.Add(toggle);

// Static pictures work too: the control degrades to a rounded bordered image surface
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

### Notes

- The animation is driven by GDI+'s `ImageAnimator`, not a timer owned by the control: after registration, the frame-changed callback increments `FrameIndex` and marshals an `Invalidate` through `BeginInvoke`, and the actual frame switch happens via `ImageAnimator.UpdateFrames` during painting. The control therefore needs a running message loop; before the handle exists it falls back to a direct invalidate.
- The control does not own `Image`: replacing the picture does not dispose the old one, and `Dispose` only stops the animation without releasing the picture. The assigned `Image` must stay alive throughout playback and be disposed by the caller afterwards.
- To restart from the first frame, assign `Image` again (assigning the same reference short-circuits via ReferenceEquals, so assign null first).
- The constructor sets `TabStop = false` and turns off the `Selectable` style: never focusable, excluded from the tab order.
- A static picture (`CanAnimate == false`) renders as a single frame; `Play`/`Pause` are no-ops.
- The corner clip affects painting only, not the rectangular hit area; the control never responds to the mouse, and the default size is 160×160.
- Border and backing colors follow the theme (the base class subscribes when the handle is created and releases it in Dispose); theme switches repaint instantly.
- With Zoom, an image whose width or height is ≤ 0 degrades to filling the usable rectangle inside `Padding` instead of throwing.

## FluentCompareSlider

A before/after image comparison slider: a vertical divider with a circular handle splits the surface in two, showing `BeforeImage` left of the line and `AfterImage` right of it; dragging or clicking anywhere in the area moves the divider. Built for "original vs. enhanced" style wipes.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| BeforeImage | Image | null | Image shown left of the divider; when null, the left half shows the backing fill. |
| AfterImage | Image | null | Image shown right of the divider; when null, the right half shows the backing fill. |
| Value | double | 50 | Divider position as a percentage of the control width, range 0–100; out-of-range assignments are clamped, and every actual change (drag, keyboard, code) raises `ValueChanged`. DefaultEvent. |
| ImageLayout | PictureBoxSizeMode | Zoom | How both images are laid out over the full control area: Zoom/Normal scale aspect-fit and center, StretchImage fills, CenterImage keeps native size centered. |
| CornerRadius | float | 4 (FluentGraphics.ControlCornerRadius) | Corner radius of the clipped surface; negative values are clamped to 0. |

### Events

| Event | Description |
| --- | --- |
| ValueChanged | Raised after `Value` actually changes; the argument is EventArgs.Empty and the new value is read from the `Value` property. |

### Example

```csharp
var compare = new FluentCompareSlider
{
    Location = new Point(16, 16),
    Size = new Size(320, 200)
};
compare.BeforeImage = new Bitmap(@"Assets\original.jpg");
compare.AfterImage = new Bitmap(@"Assets\enhanced.jpg");
compare.ValueChanged += (s, e) => Console.WriteLine("Split at: {0:F1}%", compare.Value);

// Readout: sync the percentage into a label; after a click focuses the control, the arrow keys step it
var readout = new FluentLabel { Text = "50.0%", AutoSize = true, Location = new Point(16, 222) };
compare.ValueChanged += (s, e) => readout.Text = compare.Value.ToString("F1") + "%";

// Reset button: code assignment raises ValueChanged the same way
var reset = new FluentButton { Text = "Reset", AutoSize = true, Location = new Point(16, 250) };
reset.Click += (s, e) => compare.Value = 50;

Controls.Add(compare);
Controls.Add(readout);
Controls.Add(reset);
```

### Notes

- Both images are fitted across the entire control area and then clipped by the divider — they are not scaled into their own halves. The two images must share size and composition to get the "same-spot wipe" effect.
- Divider X = `Value / 100 × Width`, computed in raw pixels without DPI scaling; pressing the left button jumps to the press position and dragging follows the pointer — the handle itself does not have to be hit. The press also takes the mouse capture, so the divider keeps following even when the pointer wanders off the control or out of the window; the gesture ends only when something ends it — a normal release, or the system tearing the capture away (alt-tab, a modal popping up, the button let go over another window) — after which the divider stops following a button-less pointer.
- Keyboard: `Left`/`Right` step by 1, holding Shift steps by 10, `Home`/`End` go to 0/100; the base class focuses the control on left click, and the focus visual follows `ShowFocusCues`.
- The handle is a 30px circle filled with `AcrylicBackgroundFillDefault` blended over the parent and outlined with a 1px `TextOnAccentPrimary` pen, carrying `SymbolRegular.ChevronLeft24`/`ChevronRight24` glyphs; the divider is a 2px `TextOnAccentPrimary` line painted outside the clip.
- The divider and handle always sit on top; `CornerRadius` clips only the images and backing fill, never the divider.
- Both images may be null: the surface then shows the blended `ControlAltFillQuarternary` backing plus the divider, effectively a plain slider.
- Assigning a value equal to the current one (or equal after clamping) does not raise `ValueChanged`; while dragging, `Value` changes at double precision, so the event fires at pointer-move frequency — keep handlers cheap.
- With `Enabled = false` a washed overlay is painted and mouse dragging is ignored, while code assignment and keyboard stepping still work.
- The control takes no ownership of either image; the caller disposes the assigned `Image` objects.
- It derives from `FluentControlBase`: focusable, tracks `IsHovered`/`IsPressed` internally, subscribes to the theme when the handle is created and releases it in Dispose; the backing behind image-less areas blends `ControlAltFillQuarternary` over the parent.
- Defined in the same source file as `FluentPreviewSlider` (next section) but with a different job: this one is "two images, split-screen comparison", that one is "one image, drag to scrub out frames".
- Default size is 320×200; the constructor presets the cursor to `SizeWE`. There are no business methods to call; derived classes may override `protected virtual OnValueChanged(EventArgs)`.
- Each rectangular half is clipped to the intersection of that half and the rounded outline, so the pictures keep round corners instead of being squared off by the half-region clip; square corners only come back when `CornerRadius` is 0.

## FluentPreviewSlider

A scrub slider with a live preview: it shows a main image with a progress track at the bottom, and while the thumb is dragged a non-activating popup appears above it displaying the frame for the current value. Frames come either from a `FrameProvider` delegate or from `Image` sliced into horizontally equal-width frames — a film strip. Unlike `FluentCompareSlider`, this control has a single image and a single value: it is meant for video scrubbing, not image comparison.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Image | Image | null | Main image, drawn above the track; when `FrameCount > 1` it is interpreted as a horizontally ordered film strip of equal-width, full-height frames. |
| FrameProvider | Func&lt;double, Image&gt; | null | A "value → preview frame" delegate; takes priority over `FrameCount`. Hidden from the designer. |
| FrameCount | int | 1 | Number of equal-width frames sliced horizontally from `Image`; clamped to ≥ 1; 1 previews the whole image. |
| Minimum / Maximum | double | 0 / 100 | Value range; changing either re-clamps the current `Value` through its setter. |
| Value | double | 0 | Current value, clamped to [Minimum, Maximum] on assignment; changes while dragging also refresh the preview popup. The DefaultEvent is ValueChanged. |
| PreviewWidth / PreviewHeight | int | 160 / 90 | Client size of the preview popup; floors are clamped to 32 / 24. |

### Events

| Event | Description |
| --- | --- |
| ValueChanged | Raised whenever `Value` actually changes (code, dragging, or keyboard). |
| DragStarted | Raised the moment the left button goes down — dragging starts immediately, with no movement threshold. |
| DragCompleted | Raised when the drag ends and the preview popup has been dismissed — on left-button release, and equally when the capture is taken away by the system. |

### Example

```csharp
var scrub = new FluentPreviewSlider
{
    Location = new Point(16, 16),
    Size = new Size(320, 200),
    Image = new Bitmap(@"Assets\filmstrip.png"), // 10 equal-width frames side by side
    FrameCount = 10,
    PreviewWidth = 160,
    PreviewHeight = 90
};
scrub.ValueChanged += (s, e) => Console.WriteLine("Position: {0:F1}", scrub.Value);

// Or supply frames through a delegate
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

### Notes

- The preview popup is an internal `FluentPopupForm` (`NoActivate = true`, never steals focus), anchored above the thumb (its bottom edge 10px above the control's top), clamped horizontally into the working area of the containing screen; when there is no room above it flips below the control. The popup is created lazily on first drag and disposed with the control.
- Frame source priority: `FrameProvider` > `Image` sliced into `FrameCount` equal-width frames > the whole `Image`. Ownership rule: the control only disposes frames it generated itself — the temporary `Bitmap`s sliced from `Image` when `FrameCount > 1`, reclaimed when the popup swaps frames or the drag ends. A frame handed back by `FrameProvider` is never disposed by the control and stays the caller's to manage, so returning a cached object you keep using is fine.
- Fixed geometry: the bottom strip band is 28px tall, the track is 4px thick inset 9px on each side, the thumb is 14px across; the main image occupies `Height - 28`. The surface corner radius is fixed at `FluentGraphics.ControlCornerRadius` (4) and is not configurable.
- Pressing the left button anywhere immediately jumps `Value` to that x position and starts dragging — the thumb does not have to be hit; the cursor is `Hand`. The press takes the mouse capture, so the drag survives the pointer sliding off the control or even out of the window; a normal release and a capture torn away by the system (alt-tab, a modal popping up, the button let go over another window) run the same teardown — the floating thumbnail is hidden and `DragCompleted` fires, so no preview popup is ever left dangling.
- Keyboard: `Left`/`Right` step by (Maximum − Minimum)/100, `Home`/`End` jump to the bounds.
- The control does not own `Image`, and the caller disposes it; with a degenerate range (`Minimum > Maximum`) `Value` clamps to `Minimum`.

## FluentCarousel

A slide show: one picture at a time, with dot indicators and side arrows painted over the surface and a title/subtitle drawn on a gradient band at the bottom of the image; it supports auto-play, pause-on-hover, and keyboard stepping. Unlike `FluentCoverFlow`, only the current slide is visible (two coexist mid-transition), whereas the latter is a selection strip with several tiles in view.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | FluentCarouselItemCollection | empty | The slides, in order; serialized by content in the designer; inserting a null item throws ArgumentNullException. |
| SelectedIndex | int | -1 (set to 0 automatically when the first item is added) | Current slide; an out-of-range assignment (≥ count) clamps to the last slide, a negative value or an empty collection yields -1 (no selection); assigning in code jumps instantly, without animation. DefaultProperty. |
| Interval | int | 4000 | Milliseconds each slide stays up before auto-advancing; assignments are clamped to ≥ 200. |
| TransitionDuration | int | 350 | Milliseconds the transition takes; 0 makes it instant; negative values are clamped to 0. |
| Transition | FluentCarouselTransition | Slide | Transition effect. |
| ImageFit | FluentCarouselImageFit | Zoom | How the image fills the slide frame. |
| AutoScroll | bool | true | Whether an internal Timer advances the slides; the timer can only actually run with ≥ 2 items. |
| PauseOnHover | bool | true | Pauses auto-play while the pointer is over the control; the timer is also held during a transition. |
| ShowIndicators | bool | true | Dots centered at the bottom; clicking a dot jumps to that slide. |
| ShowArrows | bool | true | 32px arrow buttons on both sides; clicking runs Previous/Next. |
| ShowCaptions | bool | true | Draws the current slide's Title/Description over a 62px gradient band at the bottom. |
| ItemCount | int | — | Read-only; number of slides. |
| IsAnimating | bool | — | Read-only; whether a transition is in progress. |

`FluentCarouselItem` members (the collection's item type, an `ExpandableObjectConverter`):

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| Image | Image | null | Slide picture; null paints a solid placeholder block. |
| Title | string | "" | Head line at Subtitle size; null is treated as empty. |
| Description | string | "" | Second line at Body size; null is treated as empty. |
| Tag | object | null | Application data carried with the slide. |

Constructors: `()`, `(Image, string)`, `(Image, string, string)`; the collection adds an `Add(Image, string)` convenience overload returning the new index.

`FluentCarouselTransition` enum:

| Member | Description |
| --- | --- |
| Slide | The new and old slides push each other along the strip (default). |
| Fade | Cross-fade in place. |
| None | Immediate switch, no animation. |

`FluentCarouselImageFit` enum:

| Member | Description |
| --- | --- |
| Zoom | Scale aspect-fill to cover the frame and crop the overflow. |
| Fit | Scale aspect-fit so the whole image lands inside the frame, letterboxed and centered. |
| Stretch | Stretch to fill, ignoring the aspect ratio. |
| Center | Draw at native size, centered, no scaling. |

### Events

| Event | Description |
| --- | --- |
| SelectedIndexChanged | DefaultEvent; raised when the visible slide changes, including auto-clamping/auto-selection caused by collection edits. |
| ItemClicked | Raised when the left button clicks an area that is not an arrow or a dot; the event is `EventHandler<MouseEventArgs>`, so the click coordinates arrive directly. |

### Methods

| Method | Description |
| --- | --- |
| Next() / Previous() | Go to the next/previous slide, wrapping around at both ends; with no selection (-1) `Next()` enters slide 0 and `Previous()` enters the last one. |

### Example

```csharp
var carousel = new FluentCarousel
{
    Location = new Point(16, 16),
    Size = new Size(560, 260)
};
carousel.Items.Add(Image.FromFile(@"Assets\banner1.jpg"), "First banner");
carousel.Items.Add(new FluentCarouselItem(new Bitmap(@"Assets\banner2.jpg"), "Second banner")
{
    Description = "Pictures are cropped aspect-fill by default"
});
carousel.Transition = FluentCarouselTransition.Fade;
carousel.Interval = 3000;
carousel.SelectedIndexChanged += (s, e) =>
    Console.WriteLine("Slide: " + carousel.SelectedIndex);

Controls.Add(carousel);
```

### Notes

- Auto-play runs on an internal `Timer` that only starts when all of the following hold: `AutoScroll = true`, ≥ 2 items, the control is `Enabled`, the handle exists, and the pointer is neither hovering (with PauseOnHover) nor mid-transition. A change on any of these axes (hover enter/leave, Enabled, selection) re-evaluates start/stop automatically.
- Adding the first slide to an empty control automatically sets `SelectedIndex` to 0 and raises `SelectedIndexChanged`; removing items so the selection falls out of range clamps it back to the last slide and also raises the event; `Items.Clear()` returns it to -1. Assigning a negative value to `SelectedIndex` likewise yields -1, not 0.
- The transition ticks every 15ms with a cubic ease-out curve, aligned to elapsed `DateTime.UtcNow` rather than tick counts, so dropped frames never stretch the animation; `TransitionDuration = 0` or `Transition = None` skips the animation timer entirely.
- Assigning `SelectedIndex` in code jumps instantly; only `Next()`/`Previous()`/dot clicks play the animation.
- All geometry is defined at 96 DIP and converted through `Scale()` by DPI: 32px arrows with a 10px margin, 7px dots with 6px spacing set 12px above the bottom edge, a 62px caption band; dot hit areas are inflated 4px on each side.
- The control is focusable (a tab stop) and steps with `Left`/`Right`; the cursor becomes `Hand` over arrows and dots.
- The control does not own slide images: after removing items or clearing the collection, the caller must still dispose the assigned `Image` objects.
- The auto-play timer is re-armed when every changeover animation finishes, so the interval is counted from the end of the animation and playback does not stall permanently after the first slide; `AutoScroll` set before the handle exists starts as soon as the handle is created, and the timer stops while the control is hidden and resumes once it is visible again.
- Setting `Image`, `Title` or `Description` on a slide repaints the carousel immediately: each item keeps a reference to its host, so the collection no longer has to be rebuilt to force a refresh. `Tag` is not painted, so assigning it does not repaint.

## FluentCoverFlow

A cover flow: a horizontal strip where several tiles are visible at once — the focused tile sits full size in the middle while its neighbours shrink geometrically with distance and shear away from the center line; the focused tile wears a 2px accent frame. Selection moves via the arrow keys, the wheel, clicking a neighbour, or dragging the strip directly. Unlike `FluentCarousel`, it is a purely selection-driven presentation with no auto-play.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | FluentCoverItemCollection | empty | The tiles, in order; the item type is shared with `FluentCoverView`. |
| SelectedIndex | int | -1 (set to 0 automatically when the first item is added) | The centered tile; a negative value or an empty collection yields -1, out-of-range clamps to the last tile; assignment animates (unlike `FluentCarousel`'s instant jump). DefaultProperty. |
| ItemSize | Size | 150×112 | Size of the focused tile; neighbours scale from it; width and height are each clamped to ≥ 8. |
| Overlap | int | 55 | A percentage, not pixels: the distance a neighbour advances toward the middle = `ItemSize.Width × Overlap/100 × neighbour scale factor`; clamped to 6–100. See the notes. |
| NeighbourScale | int | 72 | Immediate-neighbour size as a percentage of the focused tile, decaying geometrically with distance (distance 2 means squared); clamped to 40–100. |
| Perspective | int | 40 | How far neighbours lean away, as a percentage of tile height; clamped to 0–100; the focused tile never leans. |
| ShowLabels | bool | true | Whether to draw `Label` under each tile; when on, 22px at the bottom of the control is reserved for the caption row. |
| ItemCount | int | — | Read-only; number of tiles. |
| SelectedItem | FluentCoverItem | — | Read-only; the focused tile, null when the strip is empty. |

`FluentCoverItem` members (shared by `FluentCoverFlow` and `FluentCoverView`):

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| Image | Image | null | Tile face; null leaves a plain rounded panel. |
| Label | string | "" | Line drawn under the tile; null is treated as empty. |
| Description | string | "" | Second line, drawn only by `FluentCoverView`. |
| Tag | object | null | Application data carried with the tile. |

Constructors: `()`, `(Image, string)`, `(Image, string, string)`; the collection adds an `Add(Image, string)` overload returning the new index, and inserting null throws ArgumentNullException.

### Events

| Event | Description |
| --- | --- |
| SelectedIndexChanged | DefaultEvent; raised when the focused tile changes, including adjustments caused by collection edits. |
| ItemClicked | Raised when a non-drag press is released over a tile: the tile is focused first, then the event fires with EventArgs.Empty. |

### Methods

| Method | Description |
| --- | --- |
| SelectNext() / SelectPrevious() | Focus the next/previous tile; clamped at both ends without wrapping (unlike `FluentCarousel.Next()`'s wrap-around); with no selection, `SelectNext()` enters tile 0 and `SelectPrevious()` enters the last one. |

### Example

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
flow.Overlap = 75;   // Step = 180 × 0.75 = 135px, wide enough for most titles
flow.SelectedIndex = 1;
flow.ItemClicked += (s, e) => Console.WriteLine("Chose: " + flow.SelectedItem.Label);

Controls.Add(flow);
```

### Notes

- `Overlap` is a percentage rather than a pixel distance, the most common misconfiguration: each caption may be no wider than the step distance to the neighbour (floor 28 DIP), and when the step is narrower than the title the control caps the label at the step width and ellipsizes it. With the default tile width of 150 and `Overlap` 55 the step is only ~82px, so moderately long titles get truncated; keep `Overlap` at roughly 70 or more with the default `ItemSize`, or widen `ItemSize.Width`.
- Strip animation ticks every 15ms over a fixed 260ms with a cubic ease-out; the control has no auto-play timer of any kind. Dragging stops the animation timer immediately, and releasing snaps to the nearest tile.
- Only the focused tile and five on each side are drawn, painted far-to-near so the focused tile ends up on top; it gets a 2px `AccentFillDefault` frame and its face is inset 2px, while neighbours carry a distance-decaying alpha dim plus a dark outline.
- The lean is not true 3D: GDI+ supports affine transforms only, so it is implemented as a vertical shear with the far edge pulled in, and `Perspective` sets the shear amount.
- The wheel steps forward on the down scroll and back on the up scroll; pressing and dragging the strip by more than 6px enters drag mode (so single clicks still select and raise `ItemClicked`), movement maps by step distance, and release snaps. A strip is meant to be flung past the panel edge, so the press takes the mouse capture: the release message comes back to the control even when the pointer is off it or off the window, and if the system tears the capture away (alt-tab, a modal popping up) the drag settles the same way — snapped onto the nearest tile, never left half-offset and still following an unpressed pointer.
- Keyboard: `Left`/`Right` step, `Home`/`End` jump to the ends. The control is focusable.
- The control does not own the tile images; the caller disposes them. Default size is 520×220.
- The click hit test walks the strip with the same geometry the painter uses — the step distance shrinks with each tile's scale — so clicking a visible tile selects that tile, while a click landing in the gap left by the shrinking changes nothing.

## FluentCoverView

A cover gallery: tiles wrap into rows of equal size, each with its label and description in a caption band inside the tile, and the focused tile wears a 2px accent frame; when the content no longer fits, the wheel scrolls it row by row and a thin scrollbar is painted on the right. Unlike `FluentCoverFlow`, there is no shrinking or leaning, which suits dense library browsing. The `FluentCoverItem` type is shared with the cover flow (member table in the previous section).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | FluentCoverItemCollection | empty | The tiles, in order. |
| SelectedIndex | int | -1 (set to 0 automatically when the first item is added) | The focused tile; a negative value or an empty collection yields -1, out-of-range clamps to the last tile; assignment auto-scrolls until the tile is fully in view. DefaultProperty. |
| ItemSize | Size | 140×116 | Tile size including the caption: the bottom 34px is always reserved for label/description, so the face height is `Height - 34`; width and height are each clamped to ≥ 24. |
| Gap | int | 8 | Spacing between tiles, applied to both directions; negative values are clamped to 0. |
| Columns | int | 0 | Tiles per row; 0 computes as many as the current width allows, updating on resize. |
| ShowDescription | bool | true | Whether the `Description` line is drawn under the label. |
| ItemCount | int | — | Read-only; number of tiles. |
| SelectedItem | FluentCoverItem | — | Read-only; the focused tile, null when the gallery is empty. |
| RowCount | int | — | Read-only; rows the tiles need at the current width. |

### Events

| Event | Description |
| --- | --- |
| SelectedIndexChanged | DefaultEvent; raised when the focused tile changes, including adjustments caused by collection edits. |
| ItemClicked | Raised when the left button goes down on a tile: the tile is focused first, then the event fires with EventArgs.Empty. |

### Example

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
    view.Items.Add(new FluentCoverItem(new Bitmap(@"Assets\thumb" + i + ".jpg"), "Item " + i)
    {
        Description = "Detail " + i
    });
}
view.SelectedIndexChanged += (s, e) => Console.WriteLine("Selected: " + view.SelectedIndex);

Controls.Add(view);
```

### Notes

- There is neither auto-play nor an animation timer: selection, wheel, and resizing all repaint synchronously; the row layout is rebuilt from the current width on every paint, hit test, and scroll.
- Each wheel notch (delta/120) scrolls exactly one row (row height + gap); the scroll offset is clamped to [0, content height − viewport height]. The 6px rounded thumb on the right appears only when the content exceeds the viewport (minimum length 28px); it is purely indicative — not clickable or draggable, so scroll with the wheel.
- The caption lives inside `ItemSize`: label and description each take one line, truncated with an ellipsis; squeezing the height shrinks the face accordingly (floor 1px), so a height around 90 or above is recommended.
- Tile faces are drawn aspect-fill cropped; the selected tile gets a 2px `AccentFillDefault` frame; hovered tiles brighten their background, gain a 1px `ControlStrokeDefault` outline, and switch the cursor to `Hand`.
- Keyboard: `Left`/`Right` step ±1, `Up`/`Down` move by the current column count, `Home`/`End` jump to the ends; the control is focusable and paints a focus visual on the selected tile once focused.
- The layout honors `Padding`: `Padding.Left/Top` set the grid origin and the viewport is `ClientSize` minus the padding; the right-side scrollbar thumb, however, hugs the control's right edge (inset 2px) regardless of padding.
- Clicking empty space changes nothing; only a hit inside a tile rectangle triggers selection and `ItemClicked`, tested against the rectangles from the most recent layout pass.
- Adding the first tile auto-selects index 0; removing tiles clamps an out-of-range selection back to the last tile and raises `SelectedIndexChanged`; the control does not own tile images.
- Default size is 480×320.
- A wheel delta smaller than one notch (below 120) counts as a full notch, so trackpad nudges scroll a whole row instead of being swallowed by integer division.
- Editing a cover item's painted fields (image, caption, description) repaints its host: covers use the same host-reference mechanism as the carousel, so `Items` does not have to be reassigned.

## FluentCodeBlock

A read-only, selectable, theme-aware code presentation control derived from `FluentRichTextBox`: it ships built-in regex colorizers for XAML and C# (comments/strings/numbers/keywords, tags/attributes/entities each in their own color), has a distinct color set for dark and light themes, and provides a one-call method to copy the source code to the clipboard.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Code | string | "" | The source code to display (a wrapper over the internal Text); assigning it automatically re-colorizes. DefaultProperty, supports localization. |
| Language | SyntaxLanguage | SyntaxLanguage.Autodetect | Colorizing language: `Autodetect`, `Xaml`, `CSharp`, `Plain`; switching re-colorizes immediately. |
| Text | string | — | Base-class text property, hidden from the designer (Browsable=false, not serialized); reading/writing at runtime still works, but use Code for colorizing. |

`SyntaxLanguage` enum members: `Autodetect`, `Xaml`, `CSharp`, `Plain`. Behavior properties inherited from FluentRichTextBox are preset in the constructor to `ReadOnly = true`, `WordWrap = false`, `DetectUrls = false`; default size is 420×180.

### Example

```csharp
var block = new FluentCodeBlock
{
    Location = new Point(16, 16),
    Size = new Size(420, 180)
};
block.Language = SyntaxLanguage.CSharp;
block.Code = "public sealed class Greeter\n{\n    public string Hello => \"world\"; // comment\n}";

var xaml = new FluentCodeBlock
{
    Location = new Point(16, 208),
    Size = new Size(420, 140),
    Language = SyntaxLanguage.Xaml,
    Code = "<ContentDialog Title=\"Heads up\" PrimaryButtonText=\"OK\" />"
};

var copy = new FluentButton { Text = "Copy source", AutoSize = true, Location = new Point(16, 356) };
copy.Click += (s, e) => block.CopySourceToClipboard();

Controls.Add(block);
Controls.Add(xaml);
Controls.Add(copy);
```

### Notes

- Auto-detection rule: after `TrimStart()`, source text starting with `<` is treated as XAML, otherwise as C#; a null text is treated as XAML. `Plain` disables colorization entirely and uses only the default text color.
- Colorization is based on regex matching (the keyword table contains roughly 80 C# keywords); it is pure presentation-layer coloring, not a full parser; overlapping matches let the later one paint over the earlier one.
- The default body color follows the theme: the dark theme uses Aqua (#9CDCFE), the light theme uses CornflowerBlue (#6495ED); comments, strings, keywords, tags, attributes, and numbers each have their own dark/light color pairs.
- The font probes installed system fonts on first creation, preferring Fira Code / Cascadia Code / JetBrains Mono, then Consolas, then Courier New (10 pt); the result is cached process-wide. Explicitly setting `Font` overrides this.
- Colorization automatically re-runs on text changes, language switches, and theme switches; an internal re-entrancy guard prevents recursion, and it is skipped while the handle is not yet created.
- Read-only behavior is implemented through the base class `ReadOnly`: rubber-band selection and Ctrl+C still work; `CopySourceToClipboard()` copies the un-colorized plain-text source.
- All other behavior (DPI, rounded shell, focus accent bar, theme subscription and disposal) is the same as FluentRichTextBox; see the next section.
- The monospace face is shared by the whole process: the `FontFamily` and `Font` probed on first creation belong to the library, every instance only references them and none disposes them, so a page full of blocks no longer occupies a pair of GDI handles each, and disposing one block leaves the shared font working for the rest. A `Font` you assign explicitly stays yours.

## FluentRichTextBox

A Fluent rich-text control built on the native `RichTextBox` editing engine: the shell paints its own rounded background, hover/disabled fills, and a 2px accent-colored bottom edge in the focused state, with a borderless editing area embedded inside; when `IsTextSelectionEnabled` is set to false, all user text selection is completely disabled (dragging, double-click word selection, Shift-extension, and Ctrl+A are all intercepted), while editing and caret placement are unaffected.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IsTextSelectionEnabled | bool | true | User selection mode: false disables all user selection operations and clears any existing selection; independent of ReadOnly. |
| ReadOnly | bool | false | Read-only; setting true forbids editing but keeps selection and copying. |
| WordWrap | bool | true | Whether to auto-wrap lines, passed straight through to the inner RichTextBox. |
| DetectUrls | bool | false | Whether to auto-detect URLs as links, passed straight through to the inner control. |
| MaxLength | int | 0 | Maximum character count, 0 means unlimited, passed straight through to the inner control. |
| Text | string | "" | Plain-text content; assigning null is treated as an empty string. The DefaultEvent is TextChanged. |
| Rtf | string | — | RTF content read/write, hidden from the designer; can replace the whole rich-text content. |
| SelectedText / SelectedRtf | string | — | Selection text/RTF; both reading and writing are hidden from the designer. |
| SelectionStart / SelectionLength | int | — | Selection position and length, hidden from the designer. |
| SelectionFontValue / SelectionColorValue | Font / Color | — | Wrapper properties that apply a font/color to the selection, hidden from the designer. |
| InnerRichTextBox | RichTextBox | Inner instance | Read-only; exposes the embedded native control for the remaining RichTextBox APIs; hidden from the designer. |

### Events

| Event | Description |
| --- | --- |
| LinkClicked | Raised when a `DetectUrls` or RTF link is clicked; forwarded from the inner control with LinkClickedEventArgs. |
| TextChanged | Inherited from Control; raised when the inner editing area's text changes. |

### Example

```csharp
var editor = new FluentRichTextBox
{
    Location = new Point(16, 16),
    Size = new Size(320, 150),
    DetectUrls = true
};
editor.Text = "Visit https://example.com to learn more.";
editor.LinkClicked += (s, e) => MessageBox.Show(e.LinkText);

// Read-only presentation: selectable and copyable, not editable
var viewer = new FluentRichTextBox
{
    Location = new Point(16, 180),
    Size = new Size(320, 100),
    ReadOnly = true
};
viewer.AppendText("First paragraph\n");
viewer.AppendText("Second paragraph\n");
viewer.SelectAll();

// Load rich text directly via RTF
viewer.Rtf = @"{\rtf1\ansi This is {\b bold} text}";

Controls.Add(editor);
Controls.Add(viewer);
```

### Notes

- Besides properties, public methods are provided: `Select(int start, int length)`, `SelectAll()`, `Clear()`, `AppendText(string text)`; `Focus()` is overridden to hand focus directly to the inner editing area.
- Default size is 280×150, `MinimumSize` is 60×34; the shell corner radius uses `FluentGraphics.ControlCornerRadius`, and the embedded editing area is inset 2px on all sides.
- The shell fill is layered by state and blended onto the parent container's background: disabled → `ControlFillDisabled`, focused → `ControlFillInputActive`, hovered → `ControlFillSecondary`, normal → `ControlFillDefault`; when focused and enabled, a 2px accent-colored bottom bar (rounded-clipped) is drawn on top.
- The control itself has `TabStop = false`; focus is carried by the inner editing area (inner `TabStop = true`); clicking anywhere on the shell hands focus to the editing area.
- CreateParams appends WS_CLIPCHILDREN, which together with full-control double-buffered self-painting prevents the shell and the child window from tearing each other.
- The inner editing area's non-client-area scrollbars are repainted in Fluent style by `FluentNcScrollBar` during WM_NCPAINT; on theme switches `FluentNcScrollBar.Redraw` is called to refresh them.
- The selection gate filters messages one by one and reads the key code / mouse-state flags only from `WParam.ToInt64() & 0xFFFF`; on x64 the wParam of messages such as `WM_MOUSEACTIVATE` and `WM_CTLCOLOR*` is a pointer, and calling `ToInt32()` on it throws `System.OverflowException` (fixed in 1.4.1).
- `Font` changes are automatically synced to the inner control, and `Enabled` changes sync the read-only text color `Palette.TextFillDisabled`; the theme subscription is established when the handle is created and released in Dispose.
- FluentCodeBlock derives from this control and overrides Text serialization, the default WordWrap/DetectUrls, etc.; do not change these presets directly on a CodeBlock.

## FluentScrollBar

A thin Fluent scrollbar (14-DIP track): the rounded thumb thickens on hover, the direction arrow buttons fade in on hover, and it supports dragging, page clicks, press-and-hold repeat, and the mouse wheel. Enabling `Dynamic` turns it into the auto-hiding variant — it fades out after an idle timeout and fades in during interaction.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Orientation | Orientation | Vertical | Direction; switching automatically swaps width/height. |
| Dynamic | bool | false | Auto-hide mode: fully transparent when not hovered and idle, fades in during interaction, fades out after Timeout milliseconds of inactivity. |
| Timeout | int | 1000 | Milliseconds of inactivity before fade-out in dynamic mode; negative values are clamped to 0, and the actual timer floor is 50ms. |
| Minimum | int | 0 | Minimum value; if greater than Maximum it also raises Maximum accordingly. |
| Maximum | int | 100 | Maximum value; if less than Minimum it also lowers Minimum accordingly. |
| Value | int | 0 | Current value; the effective upper bound is `Maximum - LargeChange + 1`, and assignment is automatically clamped. Has an Int32Converter. |
| SmallChange | int | 1 | Single-step amount (arrow button/wheel base); clamped to a minimum of 1. |
| LargeChange | int | 10 | Page amount, which also determines the thumb length ratio; clamped to a minimum of 1. |

### Events

| Event | Description |
| --- | --- |
| ValueChanged | Raised whenever Value actually changes through any path (code assignment, dragging, wheel, buttons, page clicks). |
| Scroll | DefaultEvent; carries ScrollEventArgs — ThumbTrack while dragging, EndScroll on release, SmallIncrement/SmallDecrement for the wheel, LargeIncrement/LargeDecrement/ThumbPosition for page clicks, Small* for the arrows. |

### Example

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

// Horizontal + auto-hiding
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

### Notes

- Default size is 14×100, and `BackColor` is preset to transparent; the constructor turns off the `Selectable` style and sets `TabStop = false`, offering no keyboard interaction — it is mouse-only by design.
- All geometry (12px arrow buttons, 12px track capsule, 6px/8px-on-hover thumb thickness, minimum 24px thumb length) is defined at 96 DIP and converted through `Scale()` by the control's DPI.
- On hover or drag: the thumb thickens and changes color, and the arrow buttons at both ends (chevron glyphs) fade in; otherwise only the capsule track and thumb are shown.
- Holding an arrow button fires single steps repeatedly at a 100ms interval; the press takes the mouse capture, so the repeat keeps stepping while the pointer wanders off the bar, and it stops on `MouseUp` or when the system tears the capture away (alt-tab, a modal popping up, the button let go over another window) — never left repeating forever. Thumb dragging works the same way: both paths end the gesture cleanly and raise `EndScroll`.
- Each wheel notch (120 delta) moves `SmallChange × 3`; multi-notch wheel deltas are scaled by the notch count.
- Dynamic mode is coordinated by three lazily created Timers: 16ms fade-in/fade-out (alpha steps of 26 per frame), and the idle-hide timer (≥50ms); all three timers are disposed in Dispose.
- The thumb position maps linearly from `[Minimum, Maximum - LargeChange + 1]`; if the range degenerates (maximum ≤ minimum), the thumb stays pinned at the start of the track.
- When a narrowed range (changing `Minimum`/`Maximum` or raising `LargeChange`) clamps `Value` back into bounds, the clamp happens through the `Value` property, so the host always receives `ValueChanged` rather than being left driving a stale position.

## FluentToolStrip

A themed toolbar derived from the native `ToolStrip`: buttons, toggle buttons, dropdowns, separators, overflow, and so on all keep the standard ToolStrip item model, while the look is taken over by a built-in Fluent renderer (flat background, hover/press highlights, bottom divider line).

### Properties

This control adds no new public properties; the following inherited properties are preset in the constructor:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Dock | DockStyle | Top | Preset to dock at the top; can be changed. |
| AutoSize | bool | true | Preset to auto-size the height. |
| ImageScalingSize | Size | 16×16 | Preset icon size, consistent with the FluentIcon system. |
| GripStyle | ToolStripGripStyle | Hidden | Preset to hide the drag grip. |
| Padding | Padding | 6,3,6,3 | Preset padding. |
| Renderer | ToolStripRenderer | Built-in Fluent renderer | Replaced with the Fluent renderer at construction (derives from ToolStripProfessionalRenderer with a unified color table, RoundedEdges=false); hidden from the designer. |

### Example

```csharp
var strip = new FluentToolStrip();

var bold = new ToolStripButton("Bold") { DisplayStyle = ToolStripItemDisplayStyle.Text };
var italic = new ToolStripButton("Italic") { DisplayStyle = ToolStripItemDisplayStyle.Text };
var undo = new ToolStripButton("Undo", SystemIcons.Application.ToBitmap())
{
    DisplayStyle = ToolStripItemDisplayStyle.ImageAndText
};

var zoom = new ToolStripDropDownButton("Zoom", new[]
{
    (ToolStripItem)new ToolStripButton("50%") { DisplayStyle = ToolStripItemDisplayStyle.Text },
    new ToolStripButton("100%") { DisplayStyle = ToolStripItemDisplayStyle.Text },
    new ToolStripButton("200%") { DisplayStyle = ToolStripItemDisplayStyle.Text }
});

strip.Items.AddRange(new ToolStripItem[] { bold, italic, undo, new ToolStripSeparator(), zoom });
bold.Click += (s, e) => Console.WriteLine("bold");

// Place on the form (optionally wrap in a ToolStripContainer first, or just Dock it)
Controls.Add(strip);
```

### Notes

- A toolbar docked on the form paints its own blended `ControlFillDefault` background and, in horizontal orientation, draws a 1px `DividerStrokeDefault` divider along its bottom edge; popped-up submenus reuse the FluentMenu system's flyout-surface rendering.
- The theme subscription is established in `OnHandleCreated`; both `OnParentChanged` and `OnItemAdded` re-apply the colors, so newly added items automatically get the foreground color; the subscription is released in Dispose.
- The foreground color uniformly comes from `Palette.TextFillPrimary` and is written item-by-item into each `ToolStripItem.ForeColor`; item selected/press highlights are painted by the renderer by blending `SubtleFillSecondary/SubtleTertiary` with the current surface.
- Standard features (the overflow button, mnemonic shortcuts, ImageList, layout direction) are unaffected and work with native ToolStrip semantics.
- Like the rest of the ToolStrip family, it supports being placed in a `ToolStripContainer` or added via `Controls.Add` directly; in the designer it is a visible toolbox control (ToolboxItem=true).

## FluentNotifyIcon

A tray (notification area) icon component: it derives from `Component` rather than Control and is used from the component tray, wrapping the Shell tray's icon, tooltip text, right-click context menu, balloon tips, and click events routed by mouse button.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| TooltipText | string | "" | Hover tooltip; automatically truncated beyond 63 characters (Shell limit), supports localization. |
| Icon | Icon | null | Tray icon; when null, only the tooltip text is shown. |
| Menu | FluentContextMenuStrip | null | Right-click menu; any ContextMenuStrip works, but FluentContextMenuStrip keeps the themed look. |
| FocusOnLeftClick | bool | true | Automatically restores and activates the first open form on left click (skipping notification host windows). |
| MenuOnRightClick | bool | true | Whether a right click pops up Menu; toggling immediately attaches/detaches the ContextMenuStrip. |
| BalloonTimeout | TimeSpan | 00:00:03 | How long a balloon stays up; used by the `ShowBalloonTip(title, message, icon)` overload that takes no duration, while overloads given an explicit `TimeSpan` are unaffected. |
| Visible | bool | false | Whether to show in the tray; equivalent to Register/Unregister. |
| IsRegistered | bool | — | Read-only; whether the icon is currently registered and visible; hidden from the designer. |

### Methods

| Method | Description |
| --- | --- |
| Register() | Adds the icon to the tray (Visible = true). |
| Unregister() | Removes it from the tray (Visible = false). |
| SetIcon(Bitmap bitmap) | Convenience method: builds an Icon from a bitmap and assigns it; destroys the icon previously created by this method along with its unmanaged handle, and leaves an icon assigned through the `Icon` property untouched. A null bitmap clears the icon. |
| ShowBalloonTip(TimeSpan timeout) | Shows an empty balloon tip. |
| ShowBalloonTip(string title, string message, ToolTipIcon icon = Info) | Shows a balloon tip with title/content/icon, staying up for `BalloonTimeout` (3 seconds by default). |
| ShowBalloonTip(TimeSpan timeout, string title, string message, ToolTipIcon icon = Info) | Shows a system balloon tip with title/content/icon, staying up for the `timeout` given at the call site. |

### Events

| Event | Description |
| --- | --- |
| LeftClick / LeftDoubleClick | Left single/double click (delegate type RoutedNotifyIconEventHandler); the single click restores and activates the main window by default. |
| RightClick / RightDoubleClick | Right single/double click; the right click also pops up the menu according to MenuOnRightClick. |
| MiddleClick / MiddleDoubleClick | Middle single/double click. |
| BalloonTipShown / BalloonTipClosed / BalloonTipClicked | Balloon shown, closed, clicked; forwarded from the underlying NotifyIcon. |

### Example

```csharp
// Typically declared as a form field and manually added to the components container for automatic Dispose
var tray = new FluentNotifyIcon
{
    TooltipText = "WinformUi sample app",
    Icon = SystemIcons.Application,
    FocusOnLeftClick = true
};

var menu = new FluentContextMenuStrip();
menu.Items.Add("Exit", null, (s, e) => Application.Exit());
tray.Menu = menu;

components.Add(tray); // Hand it to the container for automatic Dispose

tray.LeftDoubleClick += (s, e) => Console.WriteLine("Tray icon double-clicked");
tray.ShowBalloonTip("Hint", "The program keeps running in the background"); // Duration comes from BalloonTimeout, 3 seconds by default
tray.ShowBalloonTip(TimeSpan.FromSeconds(5), "Hint", "The program keeps running in the background", ToolTipIcon.Info);
tray.Register();
```

### Notes

- As a Component it is not disposed automatically with the form: this class only has a parameterless constructor, so declare a field and call `components.Add(tray)` as in the example above, or dispose it manually; on Dispose the icon is hidden automatically (Visible = false) and the internal NotifyIcon is released.
- `SetIcon` builds the icon through `Icon.FromHandle(bitmap.GetHicon())`, and with that it also owns it: the icon created by the previous `SetIcon` call, together with its unmanaged handle, is destroyed when `SetIcon` runs again, when the `Icon` property is assigned, or on `Dispose`, so swapping icons repeatedly no longer piles up HICONs. An icon handed in through the `Icon` property always stays the caller's and is never disposed by the control; the `Bitmap` you pass in is likewise yours to manage.
- Left-click main-window restoration logic: iterates `Application.OpenForms`, skips forms whose handles are not yet created and `FluentToastHost` windows, restores the first matching form from minimized state and calls Activate — only one form is handled.
- `TooltipText` is uniformly truncated to 63 characters before being written, but reading it back always returns the full original value.
- The event delegate `RoutedNotifyIconEventHandler(object sender, EventArgs e)` carries no mouse coordinates; it routes only by mouse button.
- `ShowBalloonTip` has three overloads: the two given an explicit `TimeSpan` stay up for the duration passed at the call site, while `ShowBalloonTip(title, message, icon = Info)` uses `BalloonTimeout` (3 seconds by default).
- Invisible by default (`Visible = false`); you must explicitly call `Register()` or set `Visible = true` for it to appear in the tray.
- Swapping the tray icon installs the new one before the old one is dropped: the replacement reaches the tray first and the handle the control built is destroyed afterwards, so the swap never falls back to the stock application glyph in between. `Dispose` clears `Visible` before releasing the handle for the same reason, so shutdown does not flash a foreign icon.

## FluentToast

An in-app floating notification: `FluentToast` itself is a sealed data + presentation helper class (not a Control); after `Show()`, an internal `FluentToastHost` (a borderless top-level form) hosts the card, which slides in from the top-right of the primary screen's work area and stacks; hovering pauses the timer, and after the timeout it fades out and closes.

### Properties (FluentToast)

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | null | Title; when both Title and Message are non-null the card is two lines tall (74 DIP), otherwise single-line height is 50 DIP. |
| Message | string | null | Body text string. |
| Severity | InfoBarSeverity | InfoBarSeverity.Informational | Severity level, which determines the icon, dot color, and background: `Informational`, `Success`, `Warning`, `Error`. |
| Duration | TimeSpan | 00:00:04 | How long the toast stays before auto-dismissal; effective floor is 500ms; the timer pauses while hovered. |

### Methods

| Method | Description |
| --- | --- |
| Show() | Instance method: displays this notification and returns the host window FluentToastHost (usable for advanced handling, e.g. early dismissal). |
| static Show(string title, string message, InfoBarSeverity severity = Informational, TimeSpan? duration = null) | Static shortcut: constructs and displays in one statement, returning the host FluentToastHost. |

### Example

```csharp
// Static shortcut
FluentToast.Show("Saved", "All changes were written to disk.", InfoBarSeverity.Success);

// Instance style: custom duration and severity
var toast = new FluentToast
{
    Title = "Low disk space",
    Message = "120 MB left, consider cleaning up before you continue.",
    Severity = InfoBarSeverity.Warning,
    Duration = TimeSpan.FromSeconds(8)
};
toast.Show();

// Error severity + grab the host window
FluentToastHost host = FluentToast.Show("Action failed", "Unable to connect to the server.", InfoBarSeverity.Error);
```

### Notes

- The host `FluentToastHost` is a borderless, `TopMost`, taskbar-hidden transparent startup form (`ShowWithoutActivation`, does not steal focus) with 8 DIP corner clipping and a 1px `CardStrokeDefaultSolid` outline; it is 340 DIP wide, with height 74 or 50 DIP depending on the presence of title/body, all scaled by DPI.
- Position is anchored to the top-right of the primary monitor's work area: the newest card sits against the corner and the rest stack upward with 12 DIP spacing; new notifications insert at the front, and closing any one triggers an automatic re-layout of the rest. When the stack grows taller than the screen, the oldest cards that no longer fit are dismissed instead of being parked outside the work area where nobody would see them.
- Fade-in raises opacity by 0.15 every 30ms until fully opaque, at which point that timer stops itself and stays stopped until the dismissal starts; after dismissal (timeout or clicking ×) opacity drops by 0.1 every 30ms, and at zero the toast is removed from the manager and Closed.
- Hovering anywhere on the card pauses the auto-dismiss timer; moving away resumes only the time that was left when the pointer arrived, so repeatedly brushing past a card cannot keep it on screen forever. The 22×22 DIP close button at the top-right has a hover highlight, and clicking it immediately starts the fade-out.
- Severity colors come from the palette: Informational → the SystemFillAttention family, Success → the SystemFillSuccess family, Warning → the SystemFillCaution family, Error → the SystemFillCritical family; for Warning in the light theme the glyph switches to dark red to guarantee contrast.
- Over-wide text is automatically truncated line-by-line with an ellipsis (LineLimit + EllipsisCharacter); two-line layout is used only when both title and body are non-empty, otherwise single-line.
- Theme switches trigger an immediate repaint via the theme subscription; Dispose releases the auto-dismiss timer, the fade-out timer, and the subscription.
- Handle rebuilds are idempotent: the theme subscription and both timers (fade and auto-dismiss) are created only if absent, so a recreated window handle never stacks a second subscription or a second pair of timers — which would fade and dismiss at double speed. The caller may also `Dispose` the host window directly; the manager then removes it from the stack and relayouts the rest instead of holding on to a disposed form.
- When `FluentNotifyIcon` restores the main window, it excludes toast host windows from the candidates so it never "activates" a notification window.

## FluentChatBubble

A chat bubble: an avatar disc, an optional display-name line, an optional picture, and word-wrapped text, all packed into a corner-flattened rounded bubble with an optional triangular tail pointing at the avatar. The control is `AutoSize`, growing and shrinking with its content; stack bubbles vertically in a panel to build a transcript, leaving left/right alignment to the container or explicit `Location`.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | "Message" | Message body, word-wrapped at `MaxContentWidth`. DefaultProperty. |
| Header | string | "" | Small caption above the bubble content (usually a display name); null is treated as empty. |
| Image | Image | null | Picture inside the bubble, drawn above the text; scaled aspect-fit within `MaxContentWidth`. |
| Placement | FluentChatPlacement | Left | Bubble orientation; decides the avatar side, the flattened corner, and the tail direction. |
| ShowAvatar | bool | true | Whether the 32px avatar disc is painted. |
| AvatarGlyph | SymbolRegular | SymbolRegular.Person24 | Symbol centered on the avatar disc; `Empty` leaves just the disc. |
| ShowTail | bool | false | Whether the tail triangle pointing at the avatar is drawn (7 wide × 12 tall at 96 DIP). |
| UseAccent | bool | true | Whether the local (right) side uses the accent fill with inverted text; has no effect on the `Left` orientation. |
| MaxContentWidth | int | 320 | Widest the content grows before text wraps, in device-independent pixels; assignments are clamped to ≥ 80. |

`FluentChatPlacement` enum:

| Member | Description |
| --- | --- |
| Left | Somebody else: avatar on the left, neutral bubble, bottom-left corner flattened, tail points left. |
| Right | The local user: avatar on the right, accent-filled bubble, bottom-right corner flattened, tail points right. |

### Methods

| Method | Description |
| --- | --- |
| SizeToContent() | Recomputes the size from the current content and assigns it to `Size`; every content-property setter already calls it, so you only need it after appearance changes the control cannot observe (such as setting `Font` directly). |
| GetPreferredSize(Size) | Overridden to return the measured size, for `AutoSize` and layout containers. |

### Example

```csharp
var incoming = new FluentChatBubble
{
    Text = "The meeting notes are in your inbox, take a look when you can.",
    Header = "Li",
    Placement = FluentChatPlacement.Left,
    Location = new Point(16, 16)
};

var outgoing = new FluentChatBubble
{
    Text = "Got it, I will confirm before end of day.",
    Header = "Me",
    Placement = FluentChatPlacement.Right,
    ShowTail = true,
    Location = new Point(16, 96)
};

var withImage = new FluentChatBubble
{
    Text = "How about this one?",
    Placement = FluentChatPlacement.Right,
    Image = new Bitmap(@"Assets\screenshot.png"),
    MaxContentWidth = 260,
    Location = new Point(16, 176)
};

Controls.Add(incoming);
Controls.Add(outgoing);
Controls.Add(withImage);
```

### Notes

- The constructor presets `AutoSize = true`, `BackColor = Color.Transparent`, and `TabStop = false`; the total width = avatar column (32 + 8 gap) + bubble + tail insets, and the height never drops below the avatar disc diameter — all scaled by the control's DPI.
- `Placement` decides both the flattened corner and the tail direction, and both always sit on the avatar-facing bottom edge: `Left` flattens the bottom-left corner with the tail sticking out to the left, `Right` mirrors it. The flattened corner stays even when `ShowTail` is off.
- Colors follow the orientation: the `Left` (or non-accent) bubble blends `ControlFillDefault` over the parent with a 1px `CardStrokeDefaultSolid` outline and uses `TextFillPrimary`/`TextFillSecondary` text; `Right` with `UseAccent` fills with the accent color, drops the outline, and uses `TextOnAccentPrimary`/`TextOnAccentSecondary`. When disabled the whole bubble washes out and text switches to disabled colors.
- The avatar disc is `Palette.AccentFillDefault` blended into the background at different strengths (more opaque on the right side, softer on the left); the glyph box diameter is 62% of the disc, tinted with `AccentTextFillPrimary`.
- Text is measured with `TextRenderer` word-breaking; the picture is drawn by plain aspect scaling with no independent corner clipping. Setting `Image` back to null shrinks and stops drawing it automatically.
- The control does not own the `Image`; the caller disposes it. Theme reskinning is handled by the base-class subscription.
- Assigning `Placement` its current value returns immediately — no relayout, no repaint, no size change; a real change re-measures the content for the new orientation and refreshes the control, so property blocks that re-apply every value are safe.

## FluentSparkline

A sparkline: a run of numbers drawn as a line, an area, or columns, small enough to sit in a table cell or the corner of a stat card, where it answers a single question — where is this series heading. The vertical axis follows the data by default; pin it and the sparklines in one column finally become comparable.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Kind | FluentSparklineKind | Line | How the series is plotted: a line reads direction, an area reads magnitude, columns read a discrete comparison. |
| ItemsSource | IEnumerable | null | The numeric series, or the objects a `ValuePath` reads numbers off. DefaultProperty; Browsable=false, so the designer does not serialize it. |
| ValuePath | string | "" | Dotted property path to the numeric member of each entry (for example `Metrics.Load`); left empty, the entry itself has to be the number. |
| Minimum | double | NaN | Lower axis bound; NaN (the default) lets the data decide, and assigning NaN or an infinity returns it to automatic. Browsable=false. |
| Maximum | double | NaN | Upper axis bound, same rules as `Minimum`. Browsable=false. |
| StrokeColor | Color | Color.Empty | Line color and column fill; Empty takes the trend color, which is the accent, or the up/down color when `AutoTrendColor` is on. |
| FillColor | Color | Color.Empty | Used by the area plot only; Empty washes the line color out to roughly 18 percent opacity and fills down to the bottom of the plot. |
| AutoTrendColor | bool | false | Colors the line by the first-to-last delta: rising green, falling red, flat accent; an explicit `StrokeColor` wins over it. |
| StrokeThickness | float | 2 | Line width in DIP, clamped to [0.5, 24]; NaN restores 2. The column plot only feels the insets the width costs it. |
| ColumnGap | float | 2 | Gap between columns in DIP, clamped to [0, 64]; NaN restores 2. |
| CornerRadius | float | 1.5 | Column corner radius in DIP, clamped to [0, 16], and further capped at half the bar width. |
| HighlightLast | bool | true | The line and area plots ring the last point — the "now"; the column plot draws no dot, yet still pays the inset reserved for it. |
| PointCount | int | — | Read-only; how many points were actually plotted, excluding entries that yielded no finite value. |

`FluentSparklineKind` enum:

| Member | Description |
| --- | --- |
| Line | A single polyline: the least space, reads the direction. |
| Area | The polyline filled down to the baseline: reads the magnitude. |
| Column | One bar per point: reads a discrete comparison, with bars growing up and down from the zero line. |

Public constants (all in DIP): `MaxPointCount = 4096`, `MinStrokeThickness = 0.5f`, `MaxStrokeThickness = 24f`, `MaxColumnGap = 64f`, `MaxCornerRadius = 16f`. The control cannot take focus, and its default and preferred size are both 160×40.

### Methods

| Method | Description |
| --- | --- |
| GetPreferredSize(Size) | Overridden to always return 160×40, independent of series length or content; place and size the control through a layout container or an explicit `Size`. |

### Example

```csharp
// Corner of a stat card: plain numbers in, color follows the trend
var readings = new List<double> { 12, 18, 9, 24, 21, 30, 27, 35, 33, 41 };
var card = new FluentSparkline
{
    Kind = FluentSparklineKind.Area,
    ItemsSource = readings,
    AutoTrendColor = true,
    Size = new Size(180, 48),
    Location = new Point(12, 12)
};

// A table column: the entries are objects, so ValuePath names the numeric member and pinned bounds make the row comparable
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

// Appending live: swap in an observable collection so adds and removes repaint
var live = new System.Collections.ObjectModel.ObservableCollection<double>(readings);
card.ItemsSource = live;

Controls.Add(card);
Controls.Add(cell);
```

### Notes

- Reading a number goes through one shared `TryToDouble` path: a `double` is taken as is, a string is parsed as an invariant-culture float, and everything else goes through `Convert.ToDouble`; an entry that yields no finite number (null, a non-numeric string, NaN, ±infinity) is skipped on its own and never drags its neighbours with it, so one bad row cannot tear the line.
- `ValuePath` walks public instance properties segment by segment: a missing member, an unreadable one, or a getter that throws makes that single entry unreadable and it is skipped silently — the exception never reaches the caller.
- Beyond `MaxPointCount` (4096) entries the series is capped at the first 4096 finite values and the rest of the source is not enumerated; `PointCount` therefore saturates at 4096.
- When you pin the bounds with `Maximum <= Minimum` — or when the series is simply flat — the control opens one grid of room around the center line instead of dividing by zero, and the plot lands dead center vertically. Zero entries paint nothing; a single entry paints at the horizontal center.
- Values outside pinned bounds are not clamped: they are mapped linearly outside the plot area and then clipped by the control box. That is exactly what keeps a column of sparklines comparable, and the price is a spike that can get its top cut off.
- Column bars are measured from the zero line, which is where 0 falls on the axis inside the plot (clamped to an edge when it falls outside), so a series that crosses zero draws bars in both directions. Bar width = (plot width − gap × (n−1)) / n with a 1-pixel floor, so a squeezed control or a dense series still paints a hairline row instead of throwing; bar corner radius is additionally capped at half the bar width.
- The `HighlightLast` dot has a radius of 1.6 × line width, and the plot insets reserve that whole radius (they drop back to half a width when the highlight is off), so the ring is never bitten off at the box edge. Line caps and joins are round.
- The area fill defaults to the line color blended over the parent at about 46/255 (≈18 percent) opacity; an explicit `FillColor` is blended over the parent the same way, and the filled region always closes to the bottom of the plot rather than to the zero line.
- Only an observable source shows its edits: replacing `ItemsSource` repaints immediately, while mutating a `List<T>` in place does not — re-assign it or call `Invalidate()`. A source implementing `INotifyCollectionChanged` is subscribed while it stays assigned and unsubscribed in `Dispose`.
- Stroke width, column gap, corner radius, and insets are all recorded in DIP and multiplied by the control's DPI at paint time, so the proportions on a high-DPI screen match 96 DPI exactly.
- Where the colors come from: with an empty `StrokeColor` the plot takes `Palette.SystemAccentColorPrimary`; with `AutoTrendColor` on, a last value above the first takes `Palette.SystemFillSuccess`, below takes `Palette.SystemFillCritical`, and equal keeps the accent.
- The constructor sets `TabStop = false` and clears `ControlStyles.Selectable`, so the control never joins the Tab order or handles keys; theme reskinning is handled by the base-class subscription, and the control exposes no events of its own.
- Resolved values are cached in one array and dropped when `ItemsSource` or `ValuePath` changes; repaints such as resize or a theme switch reuse the cache instead of reflecting over every item.

# Menus and Toolbar Rendering

This document covers the WinformUi menu system: `FluentMenuStrip` (menu bar), `FluentContextMenuStrip` (context menu), `FluentToolStripRenderer` (Fluent renderer), `FluentColorTable` (Fluent color table), and `FluentRibbon` (a tabbed command ribbon). All live in the `WinformUi.Controls` namespace. The core idea is to keep every feature of the native `MenuStrip` / `ContextMenuStrip` / `ToolStrip` and replace only the rendering layer, so existing native controls can also be reskinned directly. Example code omits `using` lines; in real usage, import the `System`, `System.Drawing`, `System.Windows.Forms`, `WinformUi.Controls`, `WinformUi.Theming`, and other relevant namespaces.

## FluentMenuStrip

The Fluent menu bar: a `MenuStrip` subclass with a transparent background that shows a rounded, subtly filled highlight on hover, ideal for the top of a Mica window.

### Properties

No new public properties of its own; inherits all properties of `MenuStrip`. The constructor presets: `Renderer = new FluentToolStripRenderer()`, `BackColor = Color.Transparent`, `Font = FluentTypography.Body`, `Padding = new Padding(4, 2, 4, 2)`.

### Events/Methods

No new public events or methods of its own; menu items still use the standard `ToolStripMenuItem`, `ToolStripSeparator`, etc., and event usage is exactly the same as native.

### Example

```csharp
var menu = new FluentMenuStrip { Dock = DockStyle.Top };

var file = new ToolStripMenuItem("File(&F)");
file.DropDownItems.Add(new ToolStripMenuItem("New", null, (s, e) => Console.WriteLine("New")));
file.DropDownItems.Add(new ToolStripMenuItem("Open..."));
file.DropDownItems.Add(new ToolStripSeparator());
file.DropDownItems.Add(new ToolStripMenuItem("Exit", null, (s, e) => Close()));

var edit = new ToolStripMenuItem("Edit(&E)");
edit.DropDownItems.Add(new ToolStripMenuItem("Cut") { ShortcutKeys = Keys.Control | Keys.X });
edit.DropDownItems.Add(new ToolStripMenuItem("Copy") { ShortcutKeys = Keys.Control | Keys.C });

var view = new ToolStripMenuItem("View(&V)");
view.DropDownItems.Add(new ToolStripMenuItem("Status Bar") { Checked = true, CheckOnClick = true });

menu.Items.AddRange(new ToolStripItem[] { file, edit, view });
Controls.Add(menu);
MainMenuStrip = menu;
```

### Notes

- The menu bar itself is transparent and shows the window background directly (in Mica scenarios the renderer draws the top-level text with GDI+, preventing DWM from treating the GDI text as transparent pixels).
- Drop-downs automatically get the Fluent flyout appearance: opaque surface, outline, rounded hover items.
- To apply the Fluent look to every native toolbar on a form, see the global usage of `FluentToolStripRenderer` below.

## FluentContextMenuStrip

The Fluent context menu: a `ContextMenuStrip` subclass with a flyout surface + rounded hover items that automatically applies a rounded Region when opened.

### Properties

No new public properties of its own; inherits all properties of `ContextMenuStrip`. The constructor presets: `Renderer = new FluentToolStripRenderer()`, `BackColor = Palette.AcrylicBackgroundFillDefault`, `Font = FluentTypography.Body`, `ShowImageMargin = false`, `Padding = new Padding(2)`, and hooks the `Opening` event to refresh the background color and rounded corners.

### Events/Methods

No new public events or methods of its own; usage is the same as the native `ContextMenuStrip`.

### Example

```csharp
var ctxMenu = new FluentContextMenuStrip();
ctxMenu.Items.Add(new ToolStripMenuItem("Refresh", null, (s, e) => Console.WriteLine("Refresh")));
ctxMenu.Items.Add(new ToolStripMenuItem("Rename"));
ctxMenu.Items.Add(new ToolStripSeparator());

var sortMenu = new ToolStripMenuItem("Sort By");
sortMenu.DropDownItems.Add("Name");
sortMenu.DropDownItems.Add("Date Modified");
sortMenu.DropDownItems.Add("Size");
ctxMenu.Items.Add(sortMenu);

ctxMenu.Items.Add(new ToolStripSeparator());
ctxMenu.Items.Add(new ToolStripMenuItem("Delete"));

// Attach to any control (including native ones)
var target = new Panel { Size = new Size(320, 90), BorderStyle = BorderStyle.FixedSingle };
target.ContextMenuStrip = ctxMenu;
Controls.Add(target);
```

### Notes

- Every `Opening` re-reads the background color from the current theme and rebuilds the rounded Region, so there is no need to recreate the menu after a theme switch.
- The image margin is disabled by default (`ShowImageMargin = false`); set it back to true yourself if you need the icon column.

## FluentToolStripRenderer

The Fluent toolbar renderer: derived from `ToolStripProfessionalRenderer`, it produces a menu look with rounded hover fills and themed text/arrows/separators; the constructor automatically uses `FluentColorTable` and sets `RoundedEdges = false`.

### Properties

No new public properties of its own; inherits the properties of `ToolStripProfessionalRenderer` (such as `RoundedEdges`, `ColorTable`).

### Events/Methods

No new public events or methods of its own; the appearance is implemented by overriding the `OnRender*` family of protected methods:

- Menu item backgrounds: on hover/press, a rounded fill inset by 2px is drawn; top-level MenuStrip items blend against the form's effective background, while dropdown items blend against the flyout surface.
- Text: enabled items use the primary text color, disabled items the disabled color; MenuStrip top-level text is drawn with GDI+ (Mica-compatible), dropdown text with native GDI.
- Separators: a thin themed line inset by 8px at both ends; arrows use the secondary text color.
- The MenuStrip body itself draws no background or border (stays transparent); other ToolStrips draw the flyout background + outline.

### Example

There are two ways to give a native `MenuStrip` / `ToolStrip` / `ContextMenuStrip` the Fluent renderer:

```csharp
// Option 1: replace per control (affects only that control and its dropdowns)
var nativeMenu = new MenuStrip();
nativeMenu.Renderer = new FluentToolStripRenderer();

var nativeToolStrip = new ToolStrip();
nativeToolStrip.Renderer = new FluentToolStripRenderer();

var nativeContext = new ContextMenuStrip();
nativeContext.Renderer = new FluentToolStripRenderer();
```

```csharp
// Option 2: global replacement — every ToolStrip-family control in the app (including designer-dropped ones) is reskinned
// Recommended to set in Program.Main, before any form is created
ToolStripManager.Renderer = new FluentToolStripRenderer();
```

### Notes

- The global approach is the least work, but if a designer-generated `MenuStrip` explicitly sets its Renderer in the properties, that overrides the global value and the line must be removed.
- The renderer reads `ApplicationThemeManager.Palette` live, so a theme switch takes effect on the next repaint without replacing the instance.
- Swapping the renderer on a native control changes only the appearance; to get the transparent menu-bar effect you also need to set `MenuStrip.BackColor` to `Color.Transparent` (see the `FluentMenuStrip` presets).

## FluentColorTable

The Fluent color table: derived from `ProfessionalColorTable`, it maps the various menu/toolbar color slots onto Fluent theme tokens for use by `FluentToolStripRenderer`, and can also be attached on its own to other Professional renderers.

### Properties

All are overridden read-only color properties, read live from the current theme palette (`P = ApplicationThemeManager.Palette`; Surface = `P.AcrylicBackgroundFillDefault`, Hover = SubtleFillSecondary blended over Surface, Pressed = SubtleFillTertiary blended over Surface):

| Property | Type | Returns | Description |
| --- | --- | --- | --- |
| MenuBorder | Color | P.SurfaceStrokeFlyout | Drop-down menu border. |
| MenuItemBorder | Color | Transparent | Menu item border (hidden). |
| MenuItemSelected / MenuItemSelectedGradientBegin / MenuItemSelectedGradientEnd | Color | Hover | Hovered menu item fill. |
| MenuItemPressedGradientBegin / Middle / End | Color | Pressed | Pressed menu item fill. |
| MenuStripGradientBegin / End | Color | Transparent | Menu bar body is transparent. |
| ToolStripBorder | Color | Transparent | Toolbar border (drawn separately by the renderer). |
| ToolStripGradientBegin / Middle / End | Color | Transparent | Toolbar gradient (hidden). |
| ToolStripDropDownBackground | Color | Surface | Drop-down background. |
| ImageMarginGradientBegin / Middle / End | Color | Surface | Icon margin column background. |
| SeparatorDark | Color | DividerStrokeDefault blended over Surface | Separator line. |
| SeparatorLight | Color | Transparent | Separator light edge (hidden). |
| CheckBackground | Color | P.SystemAccentColorPrimary | Check-mark background. |
| CheckPressedBackground / CheckSelectedBackground | Color | P.AccentFillSecondary | Check-mark pressed/hovered background. |
| ButtonSelectedBorder | Color | Transparent | Toolbar button hover border (hidden). |
| ButtonSelectedHighlight / ButtonSelectedGradientBegin / Middle / End | Color | Hover | Toolbar button hover fill. |
| ButtonPressedGradientBegin / Middle / End | Color | Pressed | Toolbar button pressed fill. |
| OverflowButtonGradientBegin / Middle / End | Color | Transparent | Overflow button gradient (hidden). |

### Events/Methods

No public events or methods of its own.

### Example

```csharp
// Normally you don't need to use it directly: FluentToolStripRenderer already includes it at construction
var renderer = new FluentToolStripRenderer();

// You can also attach the Fluent color table alone to a native Professional renderer
var toolStrip = new ToolStrip();
toolStrip.Renderer = new ToolStripProfessionalRenderer(new FluentColorTable());
Controls.Add(toolStrip);
```

### Notes

- All properties are computed dynamically (each read takes the current palette), so light/dark switching takes effect immediately.
- Semi-transparent tokens are pre-blended with the flyout surface into opaque colors to avoid alpha issues in GDI painting.

## FluentRibbon

A Fluent-style ribbon: a row of tab headers on top of a self-drawn command panel, where commands are grouped into blocks separated by hairlines and each block shows its caption centered at the bottom. Use it to page an application's primary commands by context (editors, tool-style main windows). Unlike the three types above, which reskin a native `ToolStrip`, `FluentRibbon` paints the whole strip from a single control: tabs, groups and items are not `Control` instances and create no child handles, so a hundred commands still cost one window and one paint.

### Structure

There are four object levels. Apart from `FluentRibbon` itself, which is a control, they are plain classes with `internal` constructors — you obtain them through the convenience methods of the owning collection, you cannot call `new` on them:

```text
FluentRibbon
└── Tabs  : FluentRibbonTabCollection    -> FluentRibbonTab
    └── Groups : FluentRibbonGroupCollection -> FluentRibbonGroup
        └── Items : FluentRibbonItemCollection -> FluentRibbonItem
```

All three collections derive from `System.Collections.CollectionBase`, so they offer `Count`, `Clear` and `foreach`, and their indexers return strongly typed elements. Adding a group to a tab or a tab to the ribbon rewrites the parent back-reference and triggers a repaint; `Insert` and indexer replacement re-bind as well, so you never maintain the ownership links by hand.

### Properties (FluentRibbon)

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Tabs | FluentRibbonTabCollection | empty collection | Read-only; the tabs in the header strip. `Add` onto it to create a page. The class is marked `[DefaultProperty("Tabs")]`. Adding, removing, replacing and `Clear` on the collection repaint on their own; deleting the page currently on screen moves the selection to a remaining tab or to -1. |
| SelectedIndex | int | -1 | Index of the shown tab. Negative values collapse to -1 and out-of-range values clamp to the last page; -1 while no tab is visible. See the notes on index semantics. |
| SelectedTab | FluentRibbonTab | null (empty ribbon) | Read-only; the tab currently shown. |
| CommandHeight | int | 92 | Clamped to a minimum of 40 on assignment; it is the height the command panel wants, and the panel finally takes the smaller of this and the space the control actually has, see the notes. |
| ShowScrollButtons | bool | true | Whether left/right chevrons appear once the groups overflow the panel, and whether the mouse wheel scrolls sideways; setting it to false also returns the panel's horizontal scroll offset to the start. |
| StatusText | string | "" | Text for a 20-pixel (DPI-scaled) status line along the bottom edge; when empty the line is skipped and the panel gains that height. |

Everything else is inherited from `FluentControlBase` (that is, from `Control`). The constructor presets: `Size = new Size(720, 124)` (32 header + 92 panel), `MinimumSize = new Size(160, 40)`, and it can take focus (`TabStop` keeps the base default of true). The class is marked `[DefaultEvent("ItemClicked")]`.

### Properties (FluentRibbonTab / FluentRibbonGroup)

`FluentRibbonTab`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | "" | The header caption; the selected tab is drawn in the bold weight and the accent color. |
| Image | Image | null | Icon drawn before the caption inside an 18×18 (DPI-scaled) box; no space is reserved when it is null. |
| Visible | bool | true | Whether the tab is offered. Setting it false removes it from the strip and from the visible-tab numbering. |
| IsSelected | bool | false | Read-only (internal setter); marks the current page and is maintained by the control. |
| Groups | FluentRibbonGroupCollection | empty collection | Read-only; the groups on this page. Adding, removing and `Clear` repaint the ribbon on their own. |

`FluentRibbonGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | "" | Caption centered under the block (Caption font, secondary text color). |
| Visible | bool | true | Whether the group takes part in layout; an invisible group is neither painted nor counted in the scroll width. |
| Items | FluentRibbonItemCollection | empty collection | Read-only; the commands in this block, painted in insertion order. Adding, removing and `Clear` repaint on their own, so no manual Invalidate call is needed. |

### Properties (FluentRibbonItem)

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | "" | Caption. On a large tile it sits under the icon (single line, ellipsized); on a small row it sits right of the icon (single line, ellipsized). |
| Image | Image | null | Glyph, scaled into a 30×30 box on a tile and a 16×16 box on a row. When null a placeholder is drawn (outlined rounded square on a tile, filled rounded square on a row). |
| Large | bool | true | true claims a tall tile of its own (icon above caption); false joins the stacked column (icon before caption). |
| Kind | FluentRibbonItemKind | Button | Paint and interaction mode, see the table below. |
| Enabled | bool | true | When false the glyph and caption use the disabled ink, a disabled fill is drawn, and clicks are ignored. |
| Checked | bool | false | Latched state, meaningful only for `Kind = Toggle`; a checked item paints the `AccentFillSecondary` fill, and a small row adds an accent outline. |
| Description | string | "" | Hover explanation; after the pointer rests on a panel button for about 0.4 s a ToolTip appears, see the notes. |
| Tag | object | null | Free-form payload, typically used to map a command back to a business object. |

The `FluentRibbonItemKind` enum (in `WinformUi.Controls`):

| Member | Meaning |
| --- | --- |
| Button | An ordinary command: a rounded micro-fill on hover/press, no state retained after the click. |
| Toggle | A latching command: the control flips `Checked` for you on each click and keeps the selected fill painted. |
| Separator | A divider: a thin vertical line that costs 8 pixels (DPI-scaled) of width, has no text or icon, and cannot be clicked. |

### Collection methods

| Method | Returns | Description |
| --- | --- | --- |
| `Tabs.Add(string text)` | FluentRibbonTab | Appends a tab and returns it. |
| `Tabs.Add(FluentRibbonTab tab)` / `Insert` / `Remove` / `IndexOf` / `this[i]` | — | The usual add/remove/lookup members; the `Add` overload returns an index. |
| `tab.AddGroup(string title)` | FluentRibbonGroup | Same as `tab.Groups.Add(title)`: appends a titled block. |
| `tab.Groups.Add(string title)` | FluentRibbonGroup | Appends a group and returns it. |
| `items.Add(string text, Image image)` | FluentRibbonItem | Appends a **large tile** command (`Large = true`). |
| `items.AddSmall(string text, Image image)` | FluentRibbonItem | Appends a **stacked row** command (`Large = false`). |
| `items.AddSeparator()` | FluentRibbonItem | Appends a divider (`Kind = Separator`, `Large = false`). |
| `items.Add(FluentRibbonItem item)` / `Insert` / `Remove` / `Contains` / `IndexOf` / `this[i]` | — | The usual add/remove/lookup members; the `Add` overload returns an index. |

`FluentRibbonItem`, `FluentRibbonGroup` and `FluentRibbonTab` all carry `[TypeConverter(ExpandableObjectConverter)]` plus `Category`/`DefaultValue` attributes, so they can be edited in the designer property grid; `Items`, `Groups` and `Tabs` are marked `Content`, so the child objects are serialized with the form.

### Events

| Event | Description |
| --- | --- |
| ItemClicked — `EventHandler<FluentRibbonItemEventArgs>` | Raised after a command is activated (left button pressed and released over the same item). Disabled items and separators never raise it. |
| SelectedTabChanged — `EventHandler` | Raised after the shown tab changes; only when the index really moved. |
| item.Click on `FluentRibbonItem` — `EventHandler` | The item's own activation event, raised before `ItemClicked`. |

`FluentRibbonItemEventArgs` exposes a single read-only property `Item` (`FluentRibbonItem`), the command that was activated; read `Item.Text`, `Item.Tag` or `Item.Checked` to dispatch your logic. For a `Toggle` item, `Checked` has already been flipped before both events fire.

### Methods

| Method | Description |
| --- | --- |
| `void SelectTab(FluentRibbonTab tab)` | Shows the given tab; silently ignored when the tab does not belong to this ribbon. |
| `void SelectNext(int step)` | Moves a relative number of pages, wrapping at both ends; returns immediately on an empty ribbon. |

Keyboard: once the control has focus, `Left`/`Right` step through pages with wrapping and `Home`/`End` jump to the first/last page. The command items themselves cannot be activated from the keyboard.

### Layout rules

Every constant below is scaled by the control's DPI (`Scale()`); the values given are the raw 96 DPI ones.

- The header strip is 32 tall; a tab is at least 44 wide with 24 of internal padding, and the selected tab carries a 3-pixel rounded accent marker at its bottom edge.
- A group has 8 pixels of padding on each side, a `ControlStrokeTertiary` hairline separates neighbouring groups, and the caption row under a group is 18 tall.
- A large tile is `max(54, text width + 10)` wide — the tile grows with its caption; the 30×30 icon is centered above the text.
- A small row is `max(26, (available height - 2) / 3)` tall, and the whole column is as wide as the widest small row in that group (`text width + 40`); at most 3 rows per column, so the fourth small item starts a new column with 2 pixels between columns.
- A separator costs 8 pixels and does not influence how large and small items are split into columns.
- Large and small items interleave in insertion order inside a group: small items pile up into columns and any large item that follows lands to the right of that column.
- A group's total width = separator widths + large tile widths + (column count × column width, plus column gaps). Once the groups exceed the visible panel width, chevrons appear at the lower right and the wheel scrolls too, one step being `max(120, visible width / 2)`. Those two are the only ways to scroll sideways and both are governed by `ShowScrollButtons`.

### Example

```csharp
var ribbon = new FluentRibbon { Dock = DockStyle.Top, Height = 148, StatusText = "Ready" };

// Tab -> group -> command, each level created through the convenience methods
FluentRibbonTab home = ribbon.Tabs.Add("Home");
home.Image = Properties.Resources.Home;                     // 18x18 beside the header

FluentRibbonGroup file = home.AddGroup("File");
file.Items.Add("New", Properties.Resources.New);             // large tile
file.Items.Add("Open", Properties.Resources.Open);
file.Items.AddSeparator();                                  // divider
file.Items.AddSmall("Save", Properties.Resources.Save);      // stacked row
file.Items.AddSmall("Print", Properties.Resources.Print);

FluentRibbonGroup edit = home.AddGroup("Edit");
edit.Items.AddSmall("Cut", Properties.Resources.Cut);
edit.Items.AddSmall("Copy", Properties.Resources.Copy);
edit.Items.AddSmall("Paste", Properties.Resources.Paste);
edit.Items.AddSmall("Undo", Properties.Resources.Undo);      // the 4th one starts a new column

// Commands with an on/off meaning use Toggle; the control flips Checked for you
FluentRibbonItem bold = edit.Items.AddSmall("Bold", Properties.Resources.Bold);
bold.Kind = FluentRibbonItemKind.Toggle;

FluentRibbonTab view = ribbon.Tabs.Add("View");
view.AddGroup("Zoom").Items.Add("Zoom In", Properties.Resources.ZoomIn);
view.Groups.Add("Layout").Items.AddSmall("Panes", null);      // a null image draws the placeholder

FluentRibbonItem offline = file.Items.AddSmall("Offline", null);
offline.Enabled = false;                                    // greyed out, clicks ignored

ribbon.ItemClicked += (s, e) =>
{
    ribbon.StatusText = "Command: " + e.Item.Text + (e.Item.Checked ? " (Locked)" : "");
};
ribbon.SelectedTabChanged += (s, e) => Console.WriteLine("Tab: " + ribbon.SelectedTab.Text);

Controls.Add(ribbon);
ribbon.SelectedIndex = 0;   // a fresh ribbon has no page selected (-1); pick the first one
```

### Notes

- An empty ribbon shows no page and reports `SelectedIndex` = -1; after adding the first tab, set `SelectedIndex = 0` or call `SelectTab` explicitly, otherwise the panel stays blank.
- `SelectedIndex` always numbers the **visible** tabs: a hidden tab takes no slot, so its position inside `Tabs` may differ from its `SelectedIndex`. To show a page, assign `SelectedIndex` directly (0-based, clamped to the last visible page) or hand the tab object to `SelectTab`; `SelectTab` silently ignores hidden tabs and tabs that belong to another ribbon.
- The panel height is `min(CommandHeight, the space actually left in the control)`: lowering `CommandHeight` shrinks the panel (60 gives a compact row), while a control that is too short never lets the panel spill over, so a taller panel still means growing `Height` (or `Dock`).
- Item hit-test rectangles are produced during painting: clicking before the control has ever painted (no handle yet, or invisible) raises no event, and any property change on a group or item invalidates the whole surface rather than doing an incremental layout.
- Only the left button activates a command, and it must be released **over the same item**; pressing on an item and releasing elsewhere does not count as activation.
- A command's `Description` is shown through a built-in `ToolTip`: it appears after the pointer rests on a panel button for about 0.4 s, hides when the pointer leaves or the button is scrolled out of the painted area, and is disposed with the control. Buttons without a `Description` never open a tip.
- Icons are stretched straight into their fixed box (30/16/18 pixels), so supply square bitmaps at least that large; the ribbon does not swap bitmap sources per DPI, a single high-resolution source is enough.
- All colors come from `ApplicationThemeManager.Palette`, so after `ApplicationThemeManager.Apply(ApplicationTheme.Light|Dark)` the next repaint is correct — there is no need to rebuild the command list.
- The control handles mouse and keyboard itself and creates no child controls. If you genuinely need hosted controls in the strip (an inline edit box, for instance), `FluentRibbon` is the wrong tool; use the `FluentToolStrip` family or your own panel.
- The sizing above comes entirely from those constants plus text measurement (slots are measured with `TextRenderer.MeasureText` against `FluentTypography.Body`, or `BodyStrong` for emphasised items; the `Caption` font is only used when the text is actually drawn); it has nothing to do with the child-size tracking the library's layout panels use — the ribbon has no children to track, and widths are driven purely by caption length.
- When the tab currently on screen is hidden and the command area switches to another page as a result, `SelectedTabChanged` is raised as usual, so subscribers do not miss this passive switch.
- Switching `ShowScrollButtons` from true to false turns off the chevrons and the wheel, the only two ways to scroll, so the command panel resets its horizontal scroll offset to the start at once and groups previously scrolled past the left edge are reachable again; turning the arrows back on starts from the beginning. Changing tab also zeroes the offset.

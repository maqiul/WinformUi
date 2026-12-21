# Layout and Window Controls Reference

This document covers the fifteen layout- and window-related types in WinformUi: `FluentTabView` (together with its tab class `FluentTabViewPage`), `FluentGridView`, `FluentTreeGrid` (together with `FluentTreeGridColumn` / `FluentTreeGridNode`), `FluentWrapPanel`, `FluentFlexPanel`, `FluentRelativePanel`, `FluentCirclePanel`, `FluentHoneycombPanel`, `FluentWaterfallPanel`, `FluentElementGroup`, `FluentUniformGrid`, `FluentTransitioningContentControl`, `FluentTitleBar`, `FluentClientAreaBorder` and `FluentWatermark`. All of them live in the `WinformUi.Controls` namespace; controls that derive from `FluentControlBase` re-skin automatically with the theme managed by `ApplicationThemeManager`, and layout panels and content containers also subscribe to theme changes in order to repaint their background. Properties, events and default values are all taken from the source code; to keep this document short, the example snippets omit the `using` lines (you need to import the `System`, `System.Drawing`, `System.Windows.Forms`, `WinformUi.Controls`, etc. namespaces yourself).

## FluentTabView

A browser-style tab container: every tab is a rounded label that may carry an icon and may be closable, and the selected tab has an accent-colored bar along its top edge. The tab row wraps automatically when the labels no longer fit, tabs can be reordered by dragging with the mouse, the close button appears on hover, and an optional "new tab" button can be shown. The content of a tab is a real child-control container (used exactly like a TabControl). Default size 400×240.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Pages | FluentTabViewPageCollection | empty collection | The collection of tab pages (the content property, editable directly in the designer); mutating it — adding, inserting, assigning an index, removing or clearing — attaches or detaches the page control automatically, and the designer's collection editor takes exactly the same path. Only CloseTab honours the cancelable TabClosing event; removal through the collection does not raise it. |
| SelectedIndex | int | -1 | Index of the currently selected tab; an out-of-range value or -1 means no selection; assigning it raises SelectedIndexChanged. |
| SelectedPage | FluentTabViewPage | null | The selected page object; Browsable(false); assigning it is equivalent to setting SelectedIndex via IndexOf. |
| CanReorderTabs | bool | true | Whether a label may be reordered by holding it and dragging (the drag becomes active once the distance exceeds the system DragSize). |
| CanAddTabs | bool | true | Whether a "+" button is drawn to the right of the tab row; clicking it calls AddTab() to create a default tab. |
| TabHeight | int | 36 | Height of the tab row (DIP, scaled internally by DPI); assigned values are clamped to no less than 24. |

The tab class `FluentTabViewPage` (derives from Panel):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | "Tab" | Title of the tab; changing it re-lays out the tab row automatically. Inherited from Panel. |
| Icon | SymbolRegular | SymbolRegular.Empty | 16px icon to the left of the tab; Empty is not drawn. |
| IsClosable | bool | true | Whether a close button is drawn on the right side of the tab (a rounded background appears for it on hover/press). |

### Events

| Event | Description |
| --- | --- |
| SelectedIndexChanged | Raised when the selected tab changes (by clicking, by keyboard, or by assigning the property in code). |
| TabAdding | Raised before AddTab; the TabViewTabAddingEventArgs argument carries Page. Setting Cancel = true cancels the addition, and a handler may also replace or supply Page (when no page is passed the control creates a default tab itself). AddPage does not raise this event. |
| TabClosing | Raised when the close button is clicked or CloseTab is called; the TabViewTabClosingEventArgs argument carries Page. Setting Cancel = true prevents closing (CloseTab then returns false). |

The following methods are also provided: `AddTab(page = null, title = null)` goes through the TabAdding flow and selects the new tab, returning the added page (null when the addition was cancelled); `AddPage(page, title = null)` registers a page directly, bypassing TabAdding, and selects it if there is no selection at the moment; `CloseTab(page)` goes through the TabClosing flow and returns whether the tab was actually closed.

### Example

```csharp
var tabs = new FluentTabView { Dock = DockStyle.Fill };

// Option 1: AddTab creates and selects the page in one step
var home = tabs.AddTab(title: "Home");
home.Icon = SymbolRegular.Home24;
var label = new FluentLabel { Text = "Home", AutoSize = true, Location = new Point(16, 16) };
home.Controls.Add(label);

// Option 2: build the page first, then register it
var settingsPage = new FluentTabViewPage
{
    Text = "Settings",
    Icon = SymbolRegular.Settings24,
    IsClosable = false
};
tabs.AddPage(settingsPage);

// Intercept closing: refuse to close the settings page while there are unsaved changes
bool unsavedChanges = true;
tabs.TabClosing += (s, e) =>
{
    if (e.Page == settingsPage && unsavedChanges)
        e.Cancel = true;
};

// Customize the new tab when the "+" button is clicked
tabs.TabAdding += (s, e) =>
{
    e.Page = e.Page ?? new FluentTabViewPage();
    if (e.Page != null)
        e.Page.Text = "Tab " + (tabs.Pages.Count + 1);
};

Controls.Add(tabs);
```

### Notes

- Tab text is measured with FluentTypography.Body and has a minimum width of 48px (DIP); when a label no longer fits at the end of a row it wraps to the next one, the number of tab rows grows with the content, the content area sits directly below the tab strip, and a 1px separator border with rounded bottom corners is drawn.
- The Left/Right keys switch between adjacent tabs (only when focus is on the FluentTabView itself and not on a child control); clicking a label selects it, and holding a label and dragging it horizontally reorders it (CanReorderTabs).
- Pressing a tab or the "+" button on the right takes the mouse capture, so a reorder may carry the pointer outside the tab strip or even outside the window; an ordinary release and a capture torn away by the system (Alt+Tab, a modal popping up, releasing over another window) both end the gesture cleanly — the pressed state, the reorder intention and an in-flight reorder are all cleared, and a tab is never left following a pointer with no button held.
- When CanAddTabs is enabled, space for the "+" button area is permanently reserved on the right; the AddTab triggered by clicking "+" raises TabAdding first, so you can Cancel it or replace the page in that event.
- All sizes go through the control's Scale methods and are scaled by DPI, so no manual adjustment is needed on high-DPI displays.
- On a theme switch the page backgrounds are set to transparent so the container's base color shows through; do not reset BackColor on pages in a way that relies on fixed colors.
- If you lay FluentTabView out together with other controls using Dock, remember the WinForms Dock ordering rule: the control added first ends up closer to the edge.
- `Pages` is a `FluentTabViewPageCollection` (it derives from `Collection<FluentTabViewPage>` and re-implements the non-generic `IList`): `Add`/`Insert`/indexer assignment/`Remove`/`Clear` all keep the child-control relationship in sync — an added page becomes a child of the `FluentTabView` and stays hidden (shown only once selected), a removed one leaves the parent and the selection is corrected — and the designer's collection editor goes through the very same path. Existing `tabs.Pages.Add(page)`, `Pages[i]` and `Pages.Count` code needs no change, but `Pages.Remove`/`Pages.Clear` do remove straight away and do not raise the cancelable `TabClosing`; go through `CloseTab` when closing has to be interceptable.

## FluentGridView

A virtualized tile view: equally sized rounded cards are arranged in columns and wrap automatically, and only the visible rows are painted. A single click selects (the selected card gets a 2px accent-colored border), the mouse wheel scrolls a whole row at a time, arrow-key navigation is supported, and the data-binding model is exactly the same as FluentListBox (IList / BindingSource / DataTable, and so on). Default size 320×220.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | IList | empty FluentItemList | The data items in unbound mode. The list the control hands out reports its own edits, so adding, removing or changing tiles at runtime repaints and reconciles the selection at once. Replacing the whole list clears the selection and resets scrolling. Reading or assigning Items while DataSource is set throws InvalidOperationException. Browsable(false), so it is not shown in the designer property grid. |
| DataSource | object | null | The data source: IList, IListSource, IEnumerable, DataTable, BindingSource and so on; resolved the same way as in FluentListBox (through BindingContext/CurrencyManager). |
| DataMember | string | "" | Table name when binding to a DataSet. |
| DisplayMember | string | "" | Name of the item property used as the card title; ToString() is used when it is empty. |
| ValueMember | string | "" | Name of the item property used for SelectedValue. |
| SelectedValue | object | null | The ValueMember value of the selected item; assigning it locates and selects the item by value (by scanning the list); assigning null or a value that matches no item clears the selection and raises SelectedIndexChanged. |
| TextSelector | Func&lt;object, string&gt; | null | Custom title-extraction function; takes precedence over DisplayMember, and when it is null the bound text/ToString path is used. |
| IconSelector | Func&lt;object, SymbolRegular&gt; | null | 16px icon drawn above each item; nothing is drawn when it is null or returns Empty. |
| TileSize | Size | 88, 88 | Tile size (DIP); width and height are each clamped to no less than 24. When StretchTiles is true only the width is used as the basis for computing the column count. |
| Spacing | int | 6 | Spacing between tiles and the padding around all four edges (DIP); no less than 0. |
| StretchTiles | bool | true | Whether the full row width is divided evenly among the tiles (otherwise the fixed TileSize width is kept). |
| SelectedIndex | int | -1 | Index of the selected item; an out-of-range value is treated as -1; assigning it scrolls the item into view and syncs the binding position, and raises SelectedIndexChanged. |
| SelectedItem | object | null | The selected item object; assigning it locates the item by IndexOf and leaves the selection unchanged when the item is not found. |

The card click argument class `FluentGridViewItemClickEventArgs` carries `Index` (int) and `Item` (object).

### Events

| Event | Description |
| --- | --- |
| SelectedIndexChanged | Raised when the selection changes: by clicking, keyboard navigation, or assigning in code. |
| ItemClicked | Raised when the left mouse button is pressed on a tile and released on the same tile (after SelectedIndexChanged). |

The method `RefreshItems()` is also provided: use it to re-resolve the binding and refresh after the bound list has been modified in place.

### Example

```csharp
var grid = new FluentGridView { Size = new Size(360, 260) };
grid.Items.Add("Azure");
grid.Items.Add("Bing");
grid.Items.Add("Copilot");
grid.Items.Add("Edge");
grid.Items.Add("GitHub");
grid.Items.Add("Windows");
grid.IconSelector = item => SymbolRegular.Home24;
grid.SelectedIndexChanged += (s, e) =>
    Console.WriteLine("selected: " + grid.SelectedItem);
grid.ItemClicked += (s, e) =>
    Console.WriteLine("clicked #" + e.Index);

// Binding custom objects (App is a plain class declared outside the form:
// class App { public string Name { get; set; } public string Id { get; set; } })
var apps = new List<App> { new App { Name = "Mail", Id = "mail" } };
var bound = new FluentGridView
{
    Size = new Size(360, 260),
    TileSize = new Size(110, 96),
    DisplayMember = "Name",
    ValueMember = "Id",
    DataSource = new BindingSource { DataSource = apps }
};
string id = (string)bound.SelectedValue;

Controls.Add(grid);
Controls.Add(bound);
```

### Notes

- Only the visible rows are painted (the first and last visible row are computed from the scroll position), so with many items the drawing cost is proportional to the visible area; prefer it over FluentWrapPanel when there are many data items.
- Keyboard: Left/Right move between adjacent items, Up/Down move to the row above/below in the same column, Home/End jump to the first/last item, and the selected item is scrolled into view automatically. Scrolling is mouse-wheel only and no scroll bar is drawn; each wheel notch scrolls one row (the row count is computed from Delta/120).
- The selected card uses a ControlFillSecondary background plus a 2px accent-colored rounded border, and hovering produces a slight background change; to customize the card content override the protected `PaintTile(Graphics, int, RectangleF)`.
- The designer smart tag matches FluentListBox: pick the control, click the arrow at its corner, and "Use data-bound items" toggles between the Items string-collection editor and the data-source dropdown with DataMember/DisplayMember/ValueMember filled in place.
- Items, TextSelector, IconSelector, SelectedValue and SelectedItem are marked Browsable(false) and are for code use only; designer data binding goes through DataSource/DisplayMember/ValueMember. Several list controls bound to the same data source share their current position through the CurrencyManager.
- All layout sizes (TileSize, Spacing) are DPI-scaled before they take part in the column-count computation, so the number of columns adapts automatically on high DPI.
- Changing `TileSize`, `Spacing` or `StretchTiles`, or moving the control to a different DPI, invalidates the cached layout metrics at once: the column count and the cell size are recomputed from the new values, and the first three also clamp the scroll offset back into the new range — the relayout shows up as soon as the value is assigned, without having to resize the control or swap the data to provoke it.
- Every selection change is notified through the property path: when the bound list shrinks in place so the current index falls out of range it is clamped back into the new range, and assigning null or a value that matches nothing clears the selection — both raise SelectedIndexChanged once through SelectedIndex instead of silently keeping the old row.
- The built-in `Items` is a `FluentItemList`: single-item edits, assigning through the indexer and batch methods such as `AddRange` report back to the control, a whole batch reporting once. A report repaints the tiles at once, discards the cached row and column metrics, clamps an out-of-range selection and clamps the scroll offset. After editing an external list you assigned to `Items`, call the public `RefreshItems()` — otherwise the control cannot see the change.

## FluentTreeGrid

A tree data grid: a header row plus multi-column tree rows. Rows expand and collapse like a TreeView (a collapsed node shows a right-pointing arrow, an expanded one a down-pointing arrow), selection covers the whole row (accent-colored background plus a 3px vertical bar on the left), column and row separator lines are drawn, and mouse-wheel scrolling plus tree keyboard navigation are supported. Default size 480×240.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Columns | FluentTreeGridColumnCollection | empty list | Collection of column definitions (the content property); adding or removing columns repaints at once; when it is empty each row shows only the node Text and no header text columns are drawn. |
| RootNodes | FluentTreeNodeCollection | empty list | Collection of root nodes (the content property); adding, removing or replacing nodes at run time re-flattens the visible rows and repaints at once, with no manual Rebuild() call. |
| SelectedNode | FluentTreeGridNode | null | The selected node; assigning it performs a visibility check along the ancestor chain, scrolls the node into view and raises SelectedNodeChanged. Browsable(false). |

The column class `FluentTreeGridColumn`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | "" | Header text. |
| Width | int | 0 | Column width (DIP); 0 means the remaining space is divided evenly with the other columns whose width is 0. |
| TextAlign | HorizontalAlignment | Left | Alignment of the header and the cells (Left/Center/Right). |

The node class `FluentTreeGridNode`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | "" | Text of column 0 (the tree column). |
| Icon | SymbolRegular | SymbolRegular.Empty | 16px icon to the left of the text; Empty is not drawn. |
| Tag | object | null | Arbitrary business data. |
| Cells | FluentTreeGridCellCollection | empty list | Cell values from column 1 onwards (Cells[i] corresponds to Columns[i+1]); missing entries are drawn as empty strings. Adding, removing or rewriting one repaints the grid at once. |
| IsExpanded | bool | false | Whether the child nodes are expanded; at run time clicking the arrow or pressing Left/Right toggles it, and assigning it in code likewise re-flattens and repaints at once. |
| Nodes | FluentTreeNodeCollection | empty list | Collection of child nodes; adding or removing one re-flattens and refreshes the owning grid immediately. |

Convenient constructors: `new FluentTreeGridNode("text", child1, child2...)` fills Text and the child nodes at the same time; `new FluentTreeGridColumn("title", width)` fills Title and Width at the same time.

### Events

| Event | Description |
| --- | --- |
| SelectedNodeChanged | Raised when SelectedNode changes. |
| NodeExpandedChanged | Raised when a node's expanded/collapsed state changes (clicking the arrow with the mouse or pressing Left/Right). |

### Example

```csharp
var treeGrid = new FluentTreeGrid { Dock = DockStyle.Fill };
treeGrid.Columns.Add(new FluentTreeGridColumn("Name", 220));
treeGrid.Columns.Add(new FluentTreeGridColumn("Size", 100) { TextAlign = HorizontalAlignment.Right });
treeGrid.Columns.Add(new FluentTreeGridColumn("Type"));   // Width = 0, divides up the remaining space

var project = new FluentTreeGridNode("WinformUi") { IsExpanded = true };
project.Cells.Add("—");
var src = new FluentTreeGridNode("src") { IsExpanded = true };
src.Nodes.Add(new FluentTreeGridNode("FluentTabView.cs"));
project.Nodes.Add(src);
treeGrid.RootNodes.Add(project);
treeGrid.RootNodes.Add(new FluentTreeGridNode("README.md"));

treeGrid.SelectedNodeChanged += (s, e) =>
    Console.WriteLine(treeGrid.SelectedNode != null ? treeGrid.SelectedNode.Text : "(none)");

Controls.Add(treeGrid);
```

### Notes

- `Columns`, `RootNodes`, every node's `Nodes`, and `Cells` are dedicated collection types (`FluentTreeGridColumnCollection` / `FluentTreeNodeCollection` / `FluentTreeGridCellCollection`), all derived from `Collection<T>`: `Add`/`Insert`/`Remove`/`RemoveAt`/`Clear`, the indexer and `Count` all keep working as before, and `AddRange(IEnumerable<T>)` is offered too (a node batch re-flattens once); `List<T>`-only members such as `Sort` and `BinarySearch` are no longer offered.
- Modifying `RootNodes`, the `Nodes` of a node at any depth, or a node's `IsExpanded` at run time makes the control re-flatten the visible rows and repaint at once; `Rebuild()` remains the public entry point, useful to re-flatten once after a batch of changes made from the outside.
- Layout constants (DIP, scaled internally by DPI): header height 36, row height 30, indentation per level 18; both selection and scrolling automatically make the row visible — when the selection moves down repeatedly (arrow keys, End, or stepping `SelectedNode` down one by one) the viewport advances steadily based on the row's absolute position, so the selected row always stays in view.
- Keyboard: Up/Down move between visible rows, Left collapses the current node, Right expands it, Home/End jump to the first/last visible row; scrolling is mouse-wheel only, one row at a time, and the header stays fixed and never scrolls out of view.
- Collapsing a parent no longer discards the selection: the row is only hidden and the node stays in the collection, so `SelectedNode` is unchanged and the same row is selected again once the branch opens; only really removing the node (or replacing the whole node collection) clears the selection and raises the event. After a wheel scroll the hover highlight points at the row under the cursor, matching the list box and the tree view.
- In column 0 the arrow (when the node has children) and then the optional icon are drawn in order before the text; clicking the arrow rectangle (18px wide, full row height) toggles expansion, while clicking anywhere else in the row selects it.
- This control is a self-drawn display control; it offers no cell editing, sorting or data-source binding. Use FluentDataGridView when you need an editable grid.
- Setting `Title`, `Width` or `TextAlign` on a column object repaints immediately as well: the column holds a reference to its host control, so no manual Invalidate or collection edit is needed to make the change show.

## FluentWrapPanel

A wrapping flow panel with a themed background, derived from `FlowLayoutPanel`: child controls are laid out from left to right according to their Margin, wrapping automatically at the boundary, and scroll bars appear automatically when the content overflows. Suitable for loose arrangement of a small number of equal-sized cards or chips; switch to FluentGridView when there are many items and virtualized scrolling is needed.

### Properties

FluentWrapPanel adds no public properties of its own; everything is inherited from `FlowLayoutPanel`, and the constructor presets three values:

| Property (inherited) | Type | Constructor preset | Description |
| --- | --- | --- | --- |
| WrapContents | bool | true | Wraps automatically at the edge; can be set back to false to get single-direction scrolling. |
| FlowDirection | FlowDirection | LeftToRight | Layout direction; can be changed to TopDown/RightToLeft and so on. |
| AutoScroll | bool | true | Enables automatic scrolling when the content exceeds the client area. |

Everything else — `Padding`, the `Margin` of each child control, `FlowDirection` and so on — is adjusted using the normal FlowLayoutPanel conventions to control spacing and alignment.

### Example

```csharp
var wrap = new FluentWrapPanel
{
    Dock = DockStyle.Fill,
    Padding = new Padding(8)
};

foreach (string name in new[] { "Azure", "Bing", "Copilot", "Edge", "GitHub", "Office", "OneDrive", "Outlook", "Teams" })
{
    var chip = new FluentButton { Text = name, AutoSize = true, Margin = new Padding(4) };
    wrap.Controls.Add(chip);
}

Controls.Add(wrap);
```

### Notes

- The background is painted in OnPaintBackground through the control library's shared solid-background drawing (ControlHelper.PaintFullBackground), and it repaints automatically when ApplicationThemeManager switches themes (subscribed internally through ThemeSubscription).
- There is no virtualization: every child control is a real control and takes part in layout, so with tens or hundreds of items the performance and scroll smoothness are worse than FluentGridView.
- Like the plain FlowLayoutPanel, it arranges children by their DesiredSize/AutoSize; a row's height is determined by the tallest control in it and equal heights are not guaranteed. Use FluentUniformGrid or FluentGridView when you need a strict grid of identical cells.

## FluentFlexPanel

A flexbox layout panel derived from `Panel`: child controls flow along a single main axis, the leftover space is distributed by the JustifyContent rules rather than by coordinates, and items align across the line according to AlignItems. Unlike FluentWrapPanel, which follows the FlowLayoutPanel "pack into lines" logic, it offers distribution/alignment semantics (push to the ends, center, and so on), which is what a toolbar, a card header, or a button row wants when the widths come from the content but the positions come from the container. Default size 420×120.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Direction | FluentFlexDirection | Row | Main-axis direction; assigning it triggers PerformLayout. |
| Wrap | bool | false | Whether a second line starts when the main axis runs out; with false every child stays on one line and overflow extends the scroll area. |
| JustifyContent | FluentFlexJustify | Start | How the leftover main-axis space is distributed within a line. |
| AlignItems | FluentFlexAlign | Stretch | How items are placed across the line. |
| Spacing | int | 6 | Space kept between items and between wrapped lines; assigned values are clamped to no less than 0. |

The inherited `Padding` and `AutoScroll` both take part in layout: with AutoScroll on, the panel writes the measured content extent into AutoScrollMinSize, so a scroll bar appears automatically on overflow.

### Enums

`FluentFlexDirection` (main axis):

| Member | Description |
| --- | --- |
| Row | Items run left to right. |
| Column | Items run top to bottom. |
| RowReverse | Items run right to left (mirrored). |
| ColumnReverse | Items run bottom to top (mirrored). |

`FluentFlexJustify` (main-axis free space; the leftover = available main size − item footprints − Spacing gaps):

| Member | Description |
| --- | --- |
| Start | Items sit at the start, the leftover space stays at the end. |
| Center | Items sit in the middle with the leftover space split in front and behind. |
| End | Items sit at the end, the leftover space stays at the start. |
| SpaceBetween | Leftover space goes between the items, none at the ends. |
| SpaceAround | Leftover space surrounds every item, half of it at each end. |
| SpaceEvenly | Leftover space is split into equal gaps, including both ends. |

`FluentFlexAlign` (cross axis):

| Member | Description |
| --- | --- |
| Start | Items sit at the start of the line (the top edge for a horizontal layout). |
| Center | Items are centered within the line thickness. |
| End | Items sit at the end of the line. |
| Stretch | Items grow to the full thickness of their line (default). |

### Events

No additional events; the standard WinForms events are inherited.

### Example

```csharp
// Card header: title hugs the left edge, the button hugs the right, the middle stretches
var header = new FluentFlexPanel
{
    Size = new Size(360, 44),
    JustifyContent = FluentFlexJustify.SpaceBetween,
    AlignItems = FluentFlexAlign.Center,
    Padding = new Padding(8)
};
header.Controls.Add(new FluentLabel { Text = "Settings", AutoSize = true });
header.Controls.Add(new FluentButton { Text = "Save", AutoSize = true });

// Vertical stack: with Direction = Column, auto-sizing children step along the Y axis
var stack = new FluentFlexPanel
{
    Size = new Size(200, 140),
    Direction = FluentFlexDirection.Column,
    AlignItems = FluentFlexAlign.Start,
    Spacing = 6
};
stack.Controls.Add(new FluentLabel { Text = "Wi-Fi", AutoSize = true });
stack.Controls.Add(new FluentToggleSwitch { Text = "On", AutoSize = true });
stack.Controls.Add(new FluentCheckBox { Text = "Connect when in range", AutoSize = true });
```

### Notes

- Child measurement: an AutoSize child is re-measured through GetPreferredSize on every pass and the panel only writes its Location (forcing a size on it would just be reverted by the control itself); a non-auto-sizing child keeps the size it was added with — a later Size assignment made outside a layout pass updates that record, but the bounds the panel writes are never read back as a new preference.
- With Direction = Column (or ColumnReverse) the main axis is vertical: auto-sized children advance along Y one measured height plus Spacing at a time, while X carries the cross-axis offset — a vertical stack of auto-sizing controls therefore never collapses into overlapping rows.
- Line thickness = the largest cross size among the items; with AlignItems = Stretch it additionally takes at least the cross axis divided among the lines (minus line gaps), so several lines fill the cross axis. Stretch stretches non-auto-sizing children only.
- With Wrap = false nothing wraps: all items share one line, and on overflow a scroll bar shows when AutoScroll is on, otherwise items are clipped. The reverse directions mirror inside the content box rather than against the far client edge: the first child in the collection ends up furthest from the start; when the items exceed the available space the mirror span follows the content length, so no element is pushed to negative coordinates that scrolling can never reach. Forward directions keep their coordinates untouched, and a non-overflowing line mirrors to the same place as before.
- All distribution uses integer division and the remainder stays at the end; each item footprint is at least 1px.
- The background goes through the themed solid paint in OnPaintBackground and repaints when ApplicationThemeManager switches themes; layout sizes are device pixels — the panel itself applies no DPI scaling.

## FluentRelativePanel

A relative-positioning layout panel derived from `Panel`: each child states where its edges belong (against the panel, against a sibling, or in the gap between the two) instead of storing a coordinate pair. This is what a form row, a toolbar with a stretching search box, or a header/body/pinned-footer card wants without recomputing positions on every resize. Default size 420×240; the constructor presets Padding = 8.

### Properties

The panel itself only offers methods; the constraints live on each child's `FluentRelativePlacement` (obtained via `GetPlacement(child)`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Target | Control | null | The sibling that target-type anchors point at unless an edge overrides it. |
| Left | FluentRelativeAnchor | PanelStart | Anchor of the left edge. |
| Right | FluentRelativeAnchor | None | Anchor of the right edge. |
| Top | FluentRelativeAnchor | PanelStart | Anchor of the top edge. |
| Bottom | FluentRelativeAnchor | None | Anchor of the bottom edge. |
| LeftTarget / RightTarget / TopTarget / BottomTarget | Control | null | Per-edge reference siblings (Browsable(false)), used to span between two siblings. |
| StretchesHorizontally / StretchesVertically | bool | follows anchors | Read-only; true when both edges of that axis have non-Center anchors (the child is stretched). |

The `FluentRelativeAnchor` enum (where one edge belongs; Start/End mean the near/far side of the axis being solved):

| Member | Description |
| --- | --- |
| None | Unconstrained: the edge follows the other edge, or the child's own size. |
| PanelStart | The panel's near edge: its left side horizontally, top side vertically. |
| PanelEnd | The panel's far edge: its right side horizontally, bottom side vertically. |
| TargetStart | The referenced sibling's left or top edge. |
| TargetEnd | The referenced sibling's right or bottom edge. |
| Center | The middle of the referenced sibling, or of the panel when there is none. |

### Events

No additional events; the standard WinForms events are inherited.

### Methods

| Method | Description |
| --- | --- |
| GetPlacement(Control child) | Returns the child's constraint object, created with the panel defaults (Left=PanelStart, Top=PanelStart, Right/Bottom=None) on first use; throws ArgumentNullException when child is null. This is the entry point for chained adjustments. |
| SetPlacement(Control child, FluentRelativePlacement placement) | Replaces the constraints wholesale; passing null restores the defaults. Followed by PerformLayout. |
| ClearPlacement(Control child) | Forgets the child's constraints, for code that re-parents without disposing. |

The chained shortcut methods of FluentRelativePlacement (all return this, so they can be strung together; the constructor is internal, so the object can only come from GetPlacement):

| Method | Effect |
| --- | --- |
| RightOf(neighbor) / LeftOf(neighbor) | Sits to the right / to the left of the referenced sibling. |
| Below(neighbor) / Above(neighbor) | Sits below / above the referenced sibling. |
| AlignLeftWith(neighbor) / AlignTopWith(neighbor) | Shares its left / top edge with the sibling. |
| AlignRightWith(neighbor) / AlignBottomWith(neighbor) | Shares its right / bottom edge with the sibling. |
| CenterOn(neighbor) | Centres itself on the sibling, or on the panel without one. |
| PinRight() / PinBottom() | Pins to the panel's right / bottom edge, keeping the child's own size. |
| DockWidth() / DockHeight() | Stretches across the panel horizontally / vertically. |
| Fill() | Stretches in both axes. |
| FillsFrom(start) | Stretches from the far edge of a sibling to the panel's far edge. |
| BetweenHorizontal(a, b) / BetweenVertical(above, below) | Spans horizontally / vertically between two siblings (sets the per-edge targets). |

### Example

```csharp
var panel = new FluentRelativePanel { Size = new Size(430, 240) };
var header = new FluentLabel { Text = "Region", AutoSize = true };
var side = new FluentLabel { Text = "Left column", AutoSize = true, MaximumSize = new Size(150, 0) };
var body = new FluentLabel { Text = "Body sits below the header and to the right of the column", AutoSize = true, MaximumSize = new Size(230, 0) };
var save = new FluentButton { Text = "Save", AutoSize = true };
var cancel = new FluentButton { Text = "Cancel", AutoSize = true };

panel.Controls.Add(header);
panel.Controls.Add(side);
panel.Controls.Add(body);
panel.Controls.Add(save);
panel.Controls.Add(cancel);

// Constraints must go through GetPlacement, then chain; every setter re-lays out by itself
panel.GetPlacement(header).DockWidth();
panel.GetPlacement(side).Below(header);
panel.GetPlacement(body).Below(header).RightOf(side);
panel.GetPlacement(save).PinRight().PinBottom();
panel.GetPlacement(cancel).LeftOf(save).AlignBottomWith(save);
```

### Notes

- Correct call order: add the child to `Controls` first, then `GetPlacement(child)` and chain the constraints. Any change to a constraint (a direct property assignment or a shortcut call) triggers PerformLayout immediately — you never need to re-layout by hand; GetPlacement returns the same instance every time, so picking it up again keeps adding to the existing constraints.
- The default constraints are Left=PanelStart, Top=PanelStart: a child with no constraints at all piles up at the panel's top-left corner (offset by its own Margin). This is the usual trap — declare the edge relationships of every child explicitly.
- Solve rules per axis: both edges anchored to real anchors (neither None nor Center) → the child is stretched between them (at least 1px); one anchored edge → the child sticks to it and keeps its own size; either edge Center → the child keeps its own size and the other edge is ignored; both None → the child sits at the panel start plus its own Margin. The child's Margin steps the coordinate outward from the referenced sibling, or from the panel when nothing is referenced (added on the start edge, subtracted on the end edge).
- A sibling that has not been placed yet is waited for: the panel makes up to Controls.Count rounds of re-queuing; when constraints form a cycle, or reference a control that is not in this panel, the affected children are parked at (Padding.Left, Padding.Top) at their own size — a heap of children in the corner usually means a reference cycle.
- Child preferred sizes work exactly like in FluentFlexPanel: auto-sizing children are measured live, fixed ones keep the size they arrived with; to change a child's "design size", assign its Size outside a layout pass.
- Removing a child from Controls also drops its constraint record; the FluentRelativePlacement constructor is internal, so SetPlacement is only for swapping in another already-existing constraint object.
- The background uses the themed solid paint and repaints with ApplicationThemeManager; layout works in device pixels with no DPI scaling applied.

## FluentCirclePanel

A radial layout panel derived from `Panel`: it sets its children around the circumference of a circle, each child keeping its own size while the panel only decides where on the ring it sits. Useful for dial pads, tool rings, and avatars around a hub. Default size 260×260.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Radius | int | 0 | Ring radius in device pixels; 0 fits the ring into the panel (half the smaller client dimension, minus half the largest child side). Assigned values are clamped to no less than 0. |
| StartAngle | float | -90 | Angle of the first child in degrees, measured clockwise from the right edge; -90 is the 12 o'clock position. |
| AngleStep | float | 0 | Angle between neighbours in degrees; 0 spreads the children evenly over the ring (360/n with more than one child, 0 with a single one). Assigned values are clamped to no less than 0. |
| ItemSize | Size | empty | Size forced on every child; takes effect only when both width and height are positive, otherwise each child keeps its own preferred size. Assigned components are kept at no less than 0. |
| Center | Point | follows size | Read-only (Browsable(false)); the centre of the padding box in client coordinates. |

### Events

No additional events; the standard WinForms events are inherited.

### Example

```csharp
var ring = new FluentCirclePanel
{
    Size = new Size(220, 220),
    Radius = 82,          // 0 = fit the ring into the panel
    StartAngle = -90f,    // the first child straight above
    ItemSize = new Size(28, 28)
};
SymbolRegular[] symbols =
{
    SymbolRegular.Home24, SymbolRegular.Play24, SymbolRegular.Code24,
    SymbolRegular.Calendar24, SymbolRegular.Settings24, SymbolRegular.Alert24
};
foreach (SymbolRegular symbol in symbols)
{
    ring.Controls.Add(new FluentIcon { Symbol = symbol });
}
// Every child is placed on the ring; put hub content in a sibling overlay, not into this panel
```

### Notes

- Placement formula: the centre of child i lands at `Center + Radius·(cos θ, sin θ)` with θ = StartAngle + AngleStep·i (GDI+ degrees, clockwise, Y pointing down); each control is centred on that point at its own size.
- Fixed-size children (and every child while ItemSize is in effect) get their Bounds written directly; an auto-sizing child only receives a Location and stays at the size it measured, so it is never stretched by anything other than ItemSize.
- When AngleStep is larger than the even spread, children no longer close the circle but fan out from the start angle into an arc; with many children on a small radius they overlap — the panel does no collision avoidance.
- The automatic radius (Radius = 0) only guarantees that "ring + largest child" fits the client area; with children of very different sizes the small ones read as loose, so pair it with a uniform ItemSize.
- All sizes are device pixels and this panel applies no DPI scaling; on high-DPI displays enlarge Radius/ItemSize yourself or rely on the children's own scaling.
- The background uses the themed solid paint and repaints automatically when ApplicationThemeManager switches themes.
- Adding or removing children and resizing the panel relayout instantly (the work happens in OnLayout); a negative StartAngle simply means the first child starts clockwise from that angle — -90 is straight above, 0 is straight right.

## FluentHoneycombPanel

A honeycomb layout panel derived from `Panel`: children are packed into interlocking hexagonal cells — every second column (or row) is offset by half a cell — which a plain grid cannot do. With clipping on, square controls are cut to the hexagon of their cell so the comb reads as one surface. Default size 360×260.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Columns | int | 0 | Cells across the panel; 0 fits as many as the width allows. Assigned values are clamped to no less than 0; an explicit value is capped at the child count. |
| Rows | int | 0 | Cells down the panel; 0 fits as many as the height allows. With Rows set and Columns left at 0, Columns is derived as ceil(child count / Rows). |
| CellSize | Size | empty | Cell size; empty takes the largest child (floor 24). The hexagon shape is fixed by Orientation: the other side is converted at the 0.866 ratio, and a mismatched pair simply stretches the cell. |
| Gap | int | 4 | Space kept between neighbouring cells; no less than 0. |
| Orientation | FluentHoneycombOrientation | Horizontal | Which axis the cells stagger along; see the table below. |
| ClipChildren | bool | false | Whether every child is cut to the hexagon of its cell (by setting the control's Region); off leaves children rectangular. |

`FluentHoneycombOrientation`:

| Member | Description |
| --- | --- |
| Horizontal | Columns of flat-topped cells, every second column dropped by half a cell; children fill a column before the next one (column-major) along the interlocking axis. |
| Vertical | Rows of pointy-topped cells, every second row pushed in by half a cell; children fill row by row. |

### Events

No additional events; the standard WinForms events are inherited.

### Example

```csharp
var comb = new FluentHoneycombPanel
{
    Size = new Size(260, 220),
    CellSize = new Size(62, 54),   // height ≈ width × 0.866 gives regular hexagons
    Gap = 4,
    Columns = 3,
    ClipChildren = true            // children are cut to hexagons
};
for (int i = 0; i < 9; i++)
{
    comb.Controls.Add(new FluentCard { Text = "H" + (i + 1) });
}
```

### Notes

- Interlocking constant: the hexagon long/short side ratio is fixed at 0.866. In Horizontal orientation the column step is 0.75×cell width + Gap (neighbouring columns overlap by a quarter) and alternating columns are dropped by half a row step; Vertical is the mirror image.
- The fill order differs from the visual intuition: in Horizontal orientation child i sits in column i/Rows and row i%Rows, i.e. the comb is filled one vertical column at a time so each "bar" of cells stays together. Children beyond the requested Rows×Columns do not disappear — the comb keeps growing outwards and, with AutoScroll on, AutoScrollMinSize covers the whole extent.
- Every child gets its cell Bounds written directly (regardless of AutoSize); an auto-sizing child may measure itself back to another size, so uniform fixed-size controls — or matching FluentCards — work best.
- With ClipChildren = true the panel assigns a hexagonal Region to each child: the clipped-off corners stop receiving mouse messages, so hover/click hot spots become hexagons. The panel rebuilds and releases the regions as cells resize; when a child leaves the panel (including the last one) it immediately hands back the hexagon it was given — its Region is set to null and disposed by the panel — so re-parenting that control elsewhere no longer drags a hexagonal transparent area along; leftover regions are cleared when the panel is disposed. Do not set the Region of these children yourself afterwards.
- With CellSize empty, the largest child sets the cell, so mixed-size children all balloon to one big uniform cell; to get regular hexagons, give one side only, or both sides at the 0.866 ratio.
- Sizes are device pixels with no DPI scaling; the background repaints with ApplicationThemeManager.
- Removing every child hands the scroll range back (`AutoScrollMinSize` drops to zero), so the bars no longer stay sized for a comb that is gone; with `Orientation` = Horizontal, setting `Columns` alone now wraps the comb after that many columns (the row count is derived from the child count divided by `Columns`, rounded up), so `Columns` is no longer ignored in that direction.

## FluentWaterfallPanel

A masonry (waterfall) layout panel derived from `Panel`: tracks have fixed widths while items keep their own height, and every new item lands in the currently shortest track, so a feed of mixed-size cards packs without holes. The panel reports the packed extent as its minimum scroll size — keep AutoScroll on (the constructor already does). Default size 420×320.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Columns | int | 2 | Number of tracks packed in parallel; assigned values are clamped to no less than 1. Columns when Vertical, rows when Horizontal. |
| Gap | int | 6 | Space kept between neighbouring items and tracks; no less than 0. |
| Orientation | FluentWaterfallOrientation | Vertical | Which way the panel grows; see the table below. |

`FluentWaterfallOrientation`:

| Member | Description |
| --- | --- |
| Vertical | Fixed columns; each item drops into the shortest one and the panel grows downwards. |
| Horizontal | Fixed rows; each item joins the shortest one and the panel grows to the right. |

### Events

No additional events; the standard WinForms events are inherited.

### Example

```csharp
var feed = new FluentWaterfallPanel
{
    Size = new Size(420, 320),   // AutoScroll is already on from the constructor
    Columns = 3,
    Gap = 8
};
int[] heights = { 120, 220, 90, 160, 260, 110 };
for (int i = 0; i < heights.Length; i++)
{
    feed.Controls.Add(new FluentCard { Text = "Card " + (i + 1), Size = new Size(120, heights[i]) });
}
```

### Notes

- Track thickness = (available size along the cross axis − Gap×(Columns−1)) / Columns, with integer division; Vertical measures this across the width, Horizontal across the height.
- A fixed-size child is stretched across the full track (its cross size becomes the track thickness) while its along-track length is read from its current Height/Width live on every pass — so changing an item's size in code takes effect on the next layout; bounds the panel writes back are not mistaken for a preference beyond the cross stretch.
- Auto-sizing children are the exception: only the Location is written and their own size is kept; their cross size comes from an unconstrained GetPreferredSize (it may exceed the track), while their along-track length is measured with the track thickness as the proposal (`GetPreferredSize(track × ∞)`), so a label with MaximumSize wraps and reports a realistic height.
- The drop rule is greedy: items go, in Controls order, into whichever track has consumed the least so far, and that track's length grows by item + Gap. The overall extent (longest track minus one trailing Gap) is written into AutoScrollMinSize.
- Unlike FluentFlexPanel's Wrap, a waterfall makes no attempt to align rows/columns — it only guarantees there are no holes; use FluentUniformGrid for strict equal cells and FluentGridView for large virtualized lists.
- Sizes are device pixels with no DPI scaling; the background repaints with ApplicationThemeManager.
- Layout happens in OnLayout: adding or removing items, changing Columns/Gap/Orientation, or resizing the panel re-packs every item into the tracks from scratch, rather than just appending at the end.
- When the last item is removed, the panel resets AutoScrollMinSize to zero and hands the scroll range back, so the bars no longer stay sized for items that are gone; re-adding items writes the extent back on the next layout.

## FluentElementGroup

An equal-cell layout panel derived from `Panel`: every child gets the same cell, sized explicitly or derived from the largest child, and the group wraps when the surface runs out. The difference from FluentUniformGrid: ElementGroup derives its row/column count from the available space (with optional caps), while UniformGrid cuts the client area by a fixed Rows×Columns first. Default size 320×160; the constructor presets Padding = 6.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| CellWidth | int | 0 | Cell width; 0 takes the natural width of the widest child (floor 24, see the notes). Assigned values are clamped to no less than 0. |
| CellHeight | int | 0 | Cell height; 0 takes the natural height of the tallest child (floor 24, see the notes). |
| Gap | int | 6 | Space left between neighbouring cells; no less than 0. |
| MaxRows | int | 0 | Highest number of rows used; 0 lets the panel wrap freely. |
| MaxColumns | int | 0 | Highest number of columns used; 0 lets the panel wrap freely. |
| Direction | FluentElementGroupDirection | LeftToRight | The order cells are filled in; see the table below. |

`FluentElementGroupDirection`:

| Member | Description |
| --- | --- |
| LeftToRight | Cells fill left to right, wrapping into new rows. |
| TopToBottom | Cells fill top to bottom, wrapping into new columns. |

### Events

No additional events; the standard WinForms events are inherited.

### Example

```csharp
var group = new FluentElementGroup
{
    Size = new Size(320, 160),
    CellWidth = 84,
    CellHeight = 56,
    Gap = 6,
    MaxRows = 3
};
string[] names = { "Mail", "Calendar", "Settings", "Music", "Photos", "Store", "Maps" };
foreach (string name in names)
{
    group.Controls.Add(new FluentButton { Text = name });
}
// Three rows, the column count follows the width; the seventh item that no longer fits is hidden
```

### Notes

- The automatic cell size is the maximum of the children's "natural size" (floor 24), following the same measurement rule as the other layout panels: an AutoSize child contributes its GetPreferredSize measurement, a fixed-size child contributes the Size it was added to the panel with (a later size change made outside a layout pass updates that record; bounds the layout writes back do not count as a new preference). A fixed-size child can no longer blow the cell up by being asked for its preference with an unbounded proposal (which previously produced negative coordinates and cells larger than the panel), and shrinking a child now shrinks the cells with it. A mix of differently sized controls still aligns to the biggest one.
- Row/column computation: the available area is divided by (cell + Gap) to get the auto counts, then capped by MaxRows/MaxColumns and the child count; LeftToRight fixes the columns first and derives the rows, TopToBottom fixes the rows first and derives the columns.
- Children that no longer fit are set to `Visible = false` — they neither scroll nor overlap; every layout pass rewrites the visibility, so bring items back by resizing or removing entries rather than setting Visible yourself.
- Every child is unconditionally given its cell Bounds, including auto-sizing ones — unlike FluentFlexPanel and FluentWaterfallPanel, which only place auto-sized children by Location. An auto-sizing control may resize itself back, leaving a cell that is not perfectly packed.
- The area is computed from Width/Height rather than ClientSize (a panel has no border by default, so this normally makes no difference); with a BorderStyle set, the edge cells can touch the border.
- The background uses the themed solid paint and repaints with ApplicationThemeManager; sizes are device pixels with no DPI scaling.

## FluentUniformGrid

An even-cell layout panel derived from `Panel`: it divides the client area into equally sized cells of Rows × Columns, and child controls are placed into the cells in the order they were added (their Controls index).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Rows | int | 0 | Number of rows; 0 means automatic: if Columns > 1 the row count is derived from the number of child controls rounded up, otherwise the row count equals the number of child controls (a single column). Assigned values are clamped to no less than 0. |
| Columns | int | 1 | Number of columns; no less than 1. When Rows is specified and Columns is still the default 1, the column count grows by rounding up if the number of child controls exceeds the row count. |

### Example

```csharp
var uniform = new FluentUniformGrid { Dock = DockStyle.Fill, Rows = 2, Columns = 3 };
for (int i = 1; i <= 6; i++)
{
    var card = new FluentCard { Text = "Card " + i, Margin = new Padding(4) };
    uniform.Controls.Add(card);
}

// Only the column count is fixed, the row count is automatic
var autoRows = new FluentUniformGrid { Columns = 4 };
foreach (string s in new[] { "A", "B", "C", "D", "E" })
    autoRows.Controls.Add(new FluentLabel { Text = s, AutoSize = true });

Controls.Add(uniform);
Controls.Add(autoRows);
```

### Notes

- Cell size = client-area width / column count and height / row count (integer division, at least 1px); child controls are given Bounds directly so they fill the cell, and the child controls' own Margin/Padding take no part in the computation — if you need gaps, wrap each child in another panel or use a control with internal padding.
- Child controls that do not fit (row index >= Rows) are hidden by setting Visible = false rather than scrolled, so make sure the cell count is large enough.
- Layout happens in OnLayout; adding or removing child controls and changing the size both trigger an automatic relayout. The background uses the same themed solid drawing as FluentWrapPanel.
- The index order is the visual order: the i-th child control sits in row i / Columns and column i % Columns.
- The panel's own `Padding` is honoured: both the cell size and the cell origins are computed from the inset client area, so children no longer sit flush against the panel edge — set `Padding` for whitespace around the whole grid (the child controls' own Margin/Padding still take no part in the computation).

## FluentTransitioningContentControl

A single-page content host derived from `Panel` that animates the changeover between pages: at any moment one "page" control is visible, and swapping plays the configured transition — slides move the two live controls, fades dissolve through a snapshot overlay. Suited to wizard steps, detail panes, and settings-tab bodies where a whole page is replaced at once. The surface paints itself with a ControlFillDefault fill and a rounded elevation border. Default size 420×300.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Transition | FluentContentTransition | Fade | The animation played when the page changes; see the table below. |
| Duration | int | 260 | Changeover length in milliseconds; assigned values are clamped to no less than 0, and 0 swaps instantly (no animation). |
| Content | Control | null | The active page; assigning it is equivalent to calling Show on that page. Browsable(false), not serialized by the designer. |
| IsTransitioning | bool | false | Read-only; whether a changeover animation is running. |

`FluentContentTransition`:

| Member | Description |
| --- | --- |
| None | Swap without animation. |
| Fade | The outgoing page dissolves directly into the incoming one (default). |
| SlideLeft | Pages travel left: the old one exits to the left, the new one enters from the right. |
| SlideRight | Pages travel right: the old one exits to the right, the new one enters from the left. |
| SlideUp | Pages travel up: the old one exits at the top, the new one enters from the bottom. |
| SlideDown | Pages travel down: the old one exits at the bottom, the new one enters from the top. |

### Events

| Event | Description |
| --- | --- |
| TransitionStarted | Raised when a changeover animation starts playing (only on the animated path; an instant swap does not raise it). |
| TransitionCompleted | Raised when a changeover has played out or was completed early; it also fires for direct swaps made with Duration = 0, Transition = None, or before the handle exists. |

### Methods

| Method | Description |
| --- | --- |
| Show(Control page) | Swaps to the given page, animating according to the configuration; returns immediately when page is the current one; passing null detaches the current page (Content becomes null); calling it while an animation runs completes the previous one instantly first. |

### Example

```csharp
var host = new FluentTransitioningContentControl
{
    Size = new Size(330, 260),
    Transition = FluentContentTransition.SlideLeft,
    Duration = 320
};
var pageA = new FluentCard { Text = "First page" };
var pageB = new FluentCard { Text = "Second page" };
host.Show(pageA);

var next = new FluentButton { Text = "Next page", AutoSize = true };
int index = 0;
Control[] pages = { pageA, pageB };
next.Click += (s, e) =>
{
    index = (index + 1) % pages.Length;
    host.Show(pages[index]);   // a swapped-out page is only hidden, so it can be shown again
};
```

### Notes

- Completion only hides the outgoing page (`Visible = false`) and removes it from `Controls`; it is never disposed. A new page already parented elsewhere is detached from that parent and re-added here, so page objects can be kept and shown again any number of times.
- Fade works through snapshots: at swap time both pages are captured with DrawToBitmap and a transparent overlay control dissolves one image into the other; if a capture fails (too small, drawing exception) the swap silently degrades to a plain change, which — like a zero duration — raises TransitionCompleted and nothing else. The two pages never actually overlap on screen during the animation.
- Slide moves the two live controls: while animating, each page's Dock is temporarily set to None and its Bounds driven from ClientSize; at completion the current page is restored to `Dock = DockStyle.Fill` and brought to the front. Lay pages out with Dock and do not rely on their own Bounds during the animation.
- The animation runs on an internal 15ms timer with a cubic ease-out curve; resizing the control mid-animation completes it instantly (raising TransitionCompleted) instead of re-tweening, and calling Show mid-animation likewise completes the previous segment before starting the new one.
- The first Show before the handle exists (early in form loading) takes the direct-swap path and plays no animation.
- The surface colour is ControlFillDefault blended over the parent (ControlHelper.BlendOverParent) and repaints with ApplicationThemeManager; Duration and sizes are milliseconds/device pixels with no DPI scaling.
- During a slide the two pages stay exactly one transition span apart on every frame: the outgoing page leaves from the spot the incoming page is heading to and travels in the direction `Transition` names, so it is no longer pushed off the viewport first and then slid back in from the other side.

## FluentTitleBar

A Fluent title bar for borderless forms: an optional icon on the left (taken automatically from the owning Form.Icon) plus the title text, and a group of help/minimize/restore/maximize/close buttons on the right. It supports dragging the title area to move the window, double-click to maximize, resizing by dragging the top edge, and a system menu on right-click; when a borderless window is maximized it automatically adds Padding to the form so that content is not clipped by the screen edge. It is meant to be docked at the top of a `FormBorderStyle.None` form, and the default docked height is fixed at 48px (DPI-scaled).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | "" | Title text (localization attribute Localizable); drawn with the bold BodyStrong font and truncated with an ellipsis when it is too long. |
| ShowHelpButton | bool | false | Whether a "?" help button is shown to the left of the minimize button; clicking it raises HelpButtonClick. |
| LeadingContent | Control | null | Slot control placed immediately to the right of the title (vertically centered); Browsable(false), and assigning it adds/removes the child control automatically and re-lays out. |
| TrailingContent | Control | null | Slot placed to the left of the button group (vertically centered); same as above. |

The visibility of the button group is decided by the owning form: no minimize button is drawn when Form.MinimizeBox is false, and no maximize button is drawn when Form.MaximizeBox is false; while the form is maximized the maximize button automatically turns into the "restore" glyph. If the owning form has an Icon it is drawn as a 16px icon, and if it has none the title shifts left to take the space — the title bar itself has no ShowIcon property.

### Events

| Event | Description |
| --- | --- |
| HelpButtonClick | Raised when the help button is clicked; no help window is opened automatically, the behavior is entirely up to the subscriber. |

### Example

```csharp
public sealed class ChromeForm : Form
{
    public ChromeForm()
    {
        Text = "Custom title bar demo";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(720, 480);
        Icon = SystemIcons.Application;

        // Note: add the Fill content first, then dock the title bar to Top,
        // otherwise the Fill area is covered by the title bar (WinForms Dock ordering rule).
        var content = new FluentWrapPanel { Dock = DockStyle.Fill };
        Controls.Add(content);

        var titleBar = new FluentTitleBar
        {
            Dock = DockStyle.Top,
            Title = "WinformUi demo",
            ShowHelpButton = true
        };
        titleBar.HelpButtonClick += (s, e) =>
            MessageBox.Show("Help");
        titleBar.TrailingContent = new FluentLabel
            { Text = "Saved", AutoSize = true };
        Controls.Add(titleBar);
    }
}
```

### Notes

- Hit testing is implemented by overriding WM_NCHITTEST: the button area returns HTMINBUTTON/HTMAXBUTTON/HTCLOSE/HTHELP (which keeps DWM hover tracking, while the click itself is handled by the control), and when the window is not maximized and is in its normal state the top corners and the left/right edges return HTTOPLEFT/HTTOPRIGHT/HTTOP/HTLEFT/HTRIGHT so they can be stretched, while the remaining area returns HTCAPTION — so blank space can be dragged to move the window and double-clicked to maximize/restore (the double-click honours Form.MaximizeBox: a form with it set to false does not enter the maximized state when the title area is double-clicked, which would otherwise leave the window trapped maximized with no restore button on the bar); right-clicking the title area pops up the form's system menu (Move/Size/Minimize/Close) — the control first brings the host form to the foreground and posts a null message to it once the menu stops tracking, so the menu tracks correctly even on an unfocused form and closes when clicking outside it. Stretching by the bottom edge is handled by the rest of the form's client area and is not the title bar's responsibility. The edges are tested before the buttons: the rightmost button is painted on top of the frame band, but those five pixels still belong to shell resizing, otherwise the buttons would swallow the entire left and right edge of a borderless window.
- Maximization compensation: when the owning form has FormBorderStyle.None and WindowState = Maximized, the control temporarily changes Form.Padding to the width of SystemInformation.FrameBorderSize (the original value is restored when the control is disposed or the window is restored); content panels should therefore rely on Padding rather than negative margins for layout. When the content area uses FluentClientAreaBorder, that control takes care of the same fill, so when the two are combined follow the form's actual layout to avoid the look of doubled whitespace. When the title bar's own handle is destroyed (the bar is removed from the form, or its handle is rebuilt) while the form is maximized, the previously recorded Padding is restored as well — removing the bar from a maximized window no longer leaves a permanent content inset. Writing `Form.Padding` yourself while the window is maximized does not lose the inset either: the value you wrote is recorded as what restoring should hand back, and the inset is re-applied straight away, so a restored window ends up with whatever the caller last set.
- When docked Top or Bottom the height is locked by SetBoundsCore to Scale(48), and the buttons are 46×32 (DIP); setting these manually has no effect.
- The close button turns red (SystemFillCritical) with a white icon on hover, while the other buttons get a SubtleFill rounded background on hover; when the form has Enabled = false the buttons stop responding to hit testing.
- Background painting distinguishes the host: when the host is a FluentWindow that has already applied its backdrop the backdrop shows through, otherwise an opaque window color is painted, so that PrintWindow captures do not come out black.
- Dock ordering reminder: in WinForms the Dock control added first takes the more outer edge. To have the title bar span the whole top row, call Controls.Add for the content area (Fill) first and then for the title bar (Top); reversing the order makes the Fill content cover the title bar area. The equivalent operation in the designer is to move FluentTitleBar to the end of the "bring to front / top ordering".
- The pressed state of a button is cleared unconditionally and repainted as soon as the release message arrives, so pressing a button and releasing elsewhere — over the title text, another button, or outside the bar — leaves no lingering hover/pressed background, and no extra click is needed to reset it.

## FluentClientAreaBorder

A content container panel for custom-bordered forms, derived from `Panel`: it is intended for forms with FormBorderStyle.None and does two things — it adds Padding equal to the thickness of the window resize border to itself when the host form is maximized (a borderless maximized window would otherwise push content off the screen edge), and on older systems that lack a modern window border it draws a 1px outer outline.

### Properties

FluentClientAreaBorder adds no public properties at all; everything comes from `Panel` (the typical usage is `Dock = DockStyle.Fill`). The relevant internal behavior:

| Internal mechanism | Description |
| --- | --- |
| Padding (automatic) | When the host form has no border and is maximized, this is automatically set to the larger of the width and height of SystemInformation.FrameBorderSize; in every other state it is restored to 0. Do not override this Padding manually, or this control will rewrite it on maximizing. |
| Border line (automatic) | Whether the system ships a modern window border is decided by the library's real system-version probe (ntdll RtlGetVersion): the 1px rectangular outline is drawn only when the probed major version is below 10, using the color of the current ApplicationThemeManager theme (dark #3A3A3A, light #7A7A7A); on Windows 10+ nothing is drawn and the system DWM outline is left in charge. |
| Form tracking | On OnHandleCreated / OnParentChanged it hooks the host form's LocationChanged / Resize to recompute Padding, and unhooks them in Dispose. |

### Example

```csharp
public sealed class BorderlessForm : Form
{
    public BorderlessForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ClientSize = new Size(640, 420);

        // Add the Fill content container first, then the Top title bar, so the title bar spans the top row
        var body = new FluentClientAreaBorder { Dock = DockStyle.Fill };
        var hello = new FluentLabel { Text = "Content area", AutoSize = true, Location = new Point(20, 20) };
        body.Controls.Add(hello);
        Controls.Add(body);

        var titleBar = new FluentTitleBar { Dock = DockStyle.Top, Title = "Borderless form" };
        Controls.Add(titleBar);
    }
}
```

### Notes

- Use it together with FluentTitleBar: the title bar handles the non-client-area interaction (dragging, hit testing) while this control handles the content area's safe-area inset when maximized, and both detect the FormBorderStyle.None + Maximized state.
- The background uses Panel's default painting and repaints automatically on theme switches through ThemeSubscription; dock or position child controls inside its client area as usual — on maximizing they will notice the Padding change and move inwards as a whole, which is the intended behavior.
- The outline appears only on Windows 8.1 and earlier, and the version check uses the real system-version probe rather than Environment.OSVersion: running Windows 10/11 on a .NET Framework 4.6/4.7.2 host is no longer mistaken for an old system, so the control does not draw its own line on top of the thin border the system already provides; the project multi-targets from net48 up to net10, and when running on modern Windows the border is provided by the system.
- It does not do rounded corners and does not do shadows; it is only a lightweight "content safe area plus compatibility outline" container. For the overall window look, combine it with FluentWindow.

## FluentWatermark

A tiled watermark container derived from `Panel`: it paints repeating rotated semi-transparent text on its own drawing layer, with child controls rendered above the text. Use it to brand a surface or stamp it "draft": add content as children and the marks sit behind them, or lay the whole panel over other controls to veil them (the background is transparent). Default size 360×240; the constructor presets BackColor = Transparent.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | "Watermark" | The watermark text (overrides Panel.Text, Localizable); an empty string paints only the background. |
| Angle | float | -30 | Rotation of each mark in degrees. |
| Opacity | double | 0.12 | Mark strength from 0 (invisible) to 1 (solid); assigned values are clamped to 0~1. |
| Tile | bool | true | True repeats the mark across the whole surface in a grid; false draws a single centred mark. |
| TileWidth | int | 200 | Tile cell width in pixels; no less than 16. |
| TileHeight | int | 140 | Tile cell height in pixels; no less than 16. |
| WatermarkColor | Color | Color.Empty | Mark colour; Color.Empty follows the current theme's TextFillSecondary text colour. |
| FontSize | float | 20 | Mark glyph size in pixels at 96 dpi (scaled internally by the control's DPI); no less than 6. |

### Events

No additional events; the standard WinForms events are inherited.

### Example

```csharp
// Usage 1: as a container — content goes inside it and the marks sit underneath
var sheet = new FluentWatermark
{
    Dock = DockStyle.Fill,
    Text = "DRAFT",
    Angle = -28f,
    Opacity = 0.22,
    Tile = true,
    TileWidth = 150,
    TileHeight = 90
};
sheet.Controls.Add(new FluentButton { Text = "Content stays on top", AutoSize = true, Location = new Point(16, 16) });
Controls.Add(sheet);

// Usage 2: as an overlay — veil an existing control (it will also swallow mouse input)
var overlay = new FluentWatermark { Text = "CONFIDENTIAL", Tile = false, FontSize = 48f };
overlay.Bounds = targetControl.Bounds;
targetControl.Parent.Controls.Add(overlay);
overlay.BringToFront();
```

### Notes

- The marks are drawn in OnPaint: first the shared background paint (which lets the host show through while the background is transparent), then the text cell by cell. A Panel always renders its children above its own painting, so "marks behind the content" means adding the content as children of the watermark, while "marks over the content" means stacking the watermark over it as a sibling and bringing it to the front.
- In the overlay role the watermark region intercepts mouse clicks (WinForms containers are not click-through); set Enabled = false or show it only briefly when clicks must pass through.
- Tiling starts at cell (-1, -1) with columns = width/TileWidth + 2 and rows = height/TileHeight + 2, which keeps the rotated pattern seamless at the edges; density is set by TileWidth/TileHeight and is independent of the text length — long text is clipped inside its cell (drawn centred, NoWrap).
- The final alpha = the base colour's own alpha × Opacity. With WatermarkColor left empty the mark follows the theme, so light/dark switches flip the watermark automatically; an explicit WatermarkColor stays fixed.
- The colour property is named `WatermarkColor` rather than `Color`: a bare `Color` on a `Panel` is ambiguous next to the inherited `BackColor` and `ForeColor`, and the property browser reads better with the qualifier.
- FontSize is scaled by the DPI of the hosting window (ControlHelper.DpiOf); TileWidth/TileHeight and Angle are not — grow the cells yourself on high-DPI displays.
- The text is painted bold from the FluentTypography.BodyStrong font family; the control repaints automatically when ApplicationThemeManager switches themes (via ThemeSubscription).

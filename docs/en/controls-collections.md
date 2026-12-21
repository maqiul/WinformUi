# Collection and Data Controls Reference

This document covers the nine collection/data-display controls in WinformUi: `FluentListBox`, `FluentCheckedListBox`, `FluentListView`, `FluentTreeView` (including the node class `FluentTreeNode`), `FluentDataGridView`, the two-column picker `FluentTransfer`, the page selector strip `FluentPagination`, the reflective property editor `FluentPropertyGrid` and the vertical timeline `FluentTimeline` (with its entry class `FluentTimelineItem`). All of them live in the `WinformUi.Controls` namespace and automatically reskin with the theme of `ApplicationThemeManager`. Properties, events and default values all follow the source code; the example snippets can be placed directly in form or page code (you need to import namespaces such as `System`, `System.Drawing`, `System.Windows.Forms`, `WinformUi.Controls`, `WinformUi.Theming`).

## FluentListBox

Fluent-styled list box: 32-pixel row height, subtle hover highlight, an accent-color vertical bar on the left of the selected row, with single/multi selection and mouse-wheel scrolling.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | IList | empty FluentItemList | Collection of data items; you can Add directly or replace the whole collection (replacing clears the selection and resets scrolling; when something was selected the clear goes through the public SelectedIndex property, raising SelectedIndexChanged once). The list the control hands out reports its own edits, so adding, removing or replacing rows at runtime repaints and reconciles state immediately. Once DataSource is set this points at the bound list, and assigning to Items then throws InvalidOperationException. |
| DataSource | object | null | Data source: IList, IListSource, IEnumerable, DataTable, DataSet, BindingSource, etc.; both the designer smart tag and the property window (Data category) offer a data-source drop-down. |
| DataMember | string | "" | Table name to bind when the data source is a DataSet; an invalid member binds an empty list instead of throwing. |
| DisplayMember | string | "" | Name of the item property used as display text; when empty, ToString() is used; TextSelector takes precedence over it. |
| ValueMember | string | "" | Name of the item property used for SelectedValue; when empty, SelectedValue is the item itself. |
| SelectedValue | object | null | The ValueMember value of the selected item; assigning locates and selects the item by value. Assigning null or a value no item carries clears the selection and raises SelectedIndexChanged once through the SelectedIndex property. |
| TextSelector | Func&lt;object, string&gt; | null | Custom function extracting the display text of each item; when null, the item's ToString() is called. |
| MultiSelect | bool | false | Whether multi selection is allowed; when enabled, Ctrl + click adds to or removes from the selection. When disabled only the current single-selection row is kept. |
| SelectedIndex | int | -1 | Index of the current single-selection/focus row; assigning clears the multi-selection set, scrolls to that row and raises SelectedIndexChanged. |
| SelectedItem | object | null | The currently selected item; assigning is equivalent to setting SelectedIndex via IndexOf. |
| SelectedIndices | IEnumerable&lt;int&gt; | empty collection | Read-only; the indices of all currently selected rows (in multi selection this includes Ctrl-clicked rows). |
| ItemHeight | int | 32 | Read-only virtual property, the row height, scaled with DPI (32 pixels at 96 DPI, 64 at 192); derived classes may override it (FluentListView detail mode uses 30, scaled the same way). |

### Events

| Event | Description |
| --- | --- |
| SelectedIndexChanged | Raised when the selection changes: mouse click, keyboard navigation, or code setting SelectedIndex. |
| ItemClicked | Raised when the left mouse button clicks a row (after SelectedIndexChanged). |

### Example

```csharp
var list = new FluentListBox { Size = new Size(240, 190) };
foreach (string s in new[] { "Azure", "Bing", "Copilot", "Edge", "GitHub", "Windows" })
{
    list.Items.Add(s);
}
list.SelectedIndex = 0;
var state = new FluentLabel { Text = "Azure", AutoSize = true };
list.SelectedIndexChanged += (s, e) =>
    state.Text = list.SelectedItem != null ? list.SelectedItem.ToString() : "(none)";

// Multi selection: Ctrl + click
var multi = new FluentListBox { Size = new Size(240, 190), MultiSelect = true };
foreach (string s in new[] { "Red", "Green", "Blue", "Cyan" })
{
    multi.Items.Add(s);
}
multi.SelectedIndexChanged += (s, e) =>
{
    foreach (int i in multi.SelectedIndices)
        Console.WriteLine(multi.Items[i]);
};

// Custom objects + text extraction
var dates = new FluentListBox { Width = 240 };
dates.TextSelector = item => ((DateTime)item).ToString("d");
dates.Items.Add(new DateTime(2026, 11, 1));
dates.Items.Add(new DateTime(2026, 12, 25));

// Standard data binding (same semantics as the native ListBox)
var bound = new FluentListBox { Width = 240, DisplayMember = "Name", ValueMember = "Id" };
bound.DataSource = users;                          // List<T>/BindingList<T>/BindingSource/DataTable…
bound.SelectedIndexChanged += (s, e) => Console.WriteLine(bound.SelectedValue);

Controls.Add(list);
Controls.Add(multi);
Controls.Add(dates);
Controls.Add(bound);
```

### Notes

- Default size 220x160; the Up/Down keys move the selection, Home/End jump to the first/last row; setting SelectedIndex scrolls automatically to make the row visible. Gaining and losing focus both repaint, so the focus outline never stays on a list that no longer has focus.
- Scrolling works only through the mouse wheel; no scroll bar is drawn. For custom row drawing, override the protected `PaintItem(Graphics, int, RectangleF)`.
- Data binding is resolved through BindingContext/CurrencyManager: after binding, item 0 is selected by default; several list controls sharing the same data source keep their current-position in sync; additions and removals on an IBindingList/BindingSource refresh the list in real time and clamp the selection — when a shrinking list pushes the current selection out of range the clear goes through the SelectedIndex property, so the host hears a SelectedIndexChanged; `DataSource = null` restores the unbound Items. FluentListView inherits all binding capabilities.
- When the bound list shrinks past the selected row, or swapping the data source discards the selected item, `SelectedIndexChanged` is still raised (the index is corrected through the property), so the host is never left holding a row that no longer exists; fewer items, a larger control, or any resize clamp the scroll offset back inside the content, so the view cannot end up stranded in blank space.
- The built-in `Items` is a `FluentItemList`: `Add`/`Insert`/`Remove`/`RemoveAt`/`RemoveRange`/`Clear`, assigning through the indexer and batch methods such as `AddRange` all report back to the control, a whole batch reporting once, so filling the list in bulk repaints once. When the list shrinks, selected indices past the new count are dropped, a current selection that falls out of range is cleared through the public SelectedIndex property (raising the event once) and the scroll offset is clamped back inside the content. Selection is accounted for by index, so deleting a row in the middle leaves the highlight on the position rather than following the item — the same rule the native ListBox applies. Edits to an external list assigned to `Items` cannot be observed; call the public `RefreshItems()` afterwards to re-read the list and run the same reconciliation.
- After a wheel scroll the hover highlight points at the row under the cursor: the rows slide past a pointer that never moved, and the highlight follows them instead of staying on the old row number.
- Moving the hover highlight repaints only the row it leaves and the row it enters rather than the whole list, so waving the pointer over a long list no longer redraws every visible row per frame.
- The designer smart tag matches the native ComboBox: select the control and click the small arrow at its top-right corner; the "Use Data Bound Items" checkbox switches between the two modes. Unchecked gives "unbound mode", offering "Edit Items..." which opens the string collection editor (Items can be edited in the designer and are serialized with the form); checked gives "bound mode", offering a "Choose Data Source" drop-down (listing the BindingSource/DataSet and other data components on this form; supported both by .NET Framework and by the out-of-process designer of .NET 6/8/10) plus direct DataMember/DisplayMember/ValueMember entries; unchecking again clears DataSource and restores the unbound Items. In .NET Framework projects, bound mode additionally offers "Add Project Data Source..." which opens the data source window; in .NET projects, create one via the VS menu "View → Other Windows → Data Sources". FluentListView inherits the same smart tag.

## FluentCheckedListBox

A Fluent list box with checkboxes. It inherits the list display, single/multi selection, scrolling, keyboard handling, data binding and smart tag of `FluentListBox`, and adds a 17px checkbox on the left of each row.

It suits scenarios such as permissions, feature switches and task lists, where "the same list must both select and check". For only a few independent options, several `FluentCheckBox` controls are more intuitive; for hierarchical checking in a tree, the library currently provides no matching component.

### Quick Start

```csharp
using System;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Controls;

public sealed class CheckedListDemoForm : Form
{
    public CheckedListDemoForm()
    {
        Text = "CheckedListBox demo";
        ClientSize = new Size(420, 300);

        var list = new FluentCheckedListBox
        {
            Location = new Point(20, 20),
            Size = new Size(240, 200),
            ThreeState = true
        };
        foreach (string text in new[] { "Designer", "Toolbox", "Data binding", "Dark mode" })
            list.Items.Add(text);
        list.SetItemChecked(0, true);
        list.SetItemCheckState(1, CheckState.Indeterminate);

        var summary = new FluentLabel
        {
            Location = new Point(280, 20),
            AutoSize = true,
            Text = "Selected: 0"
        };
        list.ItemCheck += (s, e) =>
        {
            Console.WriteLine(e.Index + ": " + e.CurrentValue + " -> " + e.NewValue);
            list.BeginInvoke(new Action(() =>
            {
                summary.Text = "Selected indices: " + string.Join(", ", list.CheckedIndices);
            }));
        };
        summary.Text = "Selected indices: " + string.Join(", ", list.CheckedIndices);

        Controls.AddRange(new Control[] { list, summary });
    }
}
```

`ItemCheck` is raised before the state is committed. The `BeginInvoke` above defers the summary update into the message queue, so it reads the committed state. If your business logic can use `e.NewValue` from the event, you may compute the new state from it, but do not treat the old collection as the final result.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| CheckOnClick | bool | `true` | Whether clicking the checkbox area with the mouse toggles the state; when false, the space bar still works |
| ThreeState | bool | `false` | Whether mouse/space cycle through the three states; code can always set Indeterminate |
| CheckedItems | IList | empty snapshot, read-only property | Snapshot of all items whose state is not Unchecked; Indeterminate counts as checked |
| CheckedIndices | IEnumerable&lt;int&gt; | empty snapshot, read-only property | Snapshot of the indices of all items whose state is not Unchecked |
| Items | IList | empty `FluentItemList` | List items; editing the built-in list at runtime repaints at once and drops check states whose index left the list; assigning a whole new collection clears all check states |
| DataSource / DataMember / DisplayMember / ValueMember / SelectedValue | inherited | same as FluentListBox | Standard WinForms data binding |
| MultiSelect / SelectedIndex / SelectedItem / SelectedIndices | inherited | same as FluentListBox | Row-selection capabilities, independent of the check states |
| ItemHeight | int | `32`, read-only virtual property | Row height; the checkbox and the text are vertically centered within the row |

`CheckedItems` and `CheckedIndices` build a new collection on every read; they are not live views. If you keep a reference to the returned collection, later check changes will not be reflected in that old reference.

### Methods

| Method | Description |
| --- | --- |
| `bool GetItemChecked(int index)` | Returns true for anything not Unchecked; both Checked and Indeterminate return true |
| `void SetItemChecked(int index, bool value)` | true sets Checked, false sets Unchecked |
| `CheckState GetItemCheckState(int index)` | Reads the exact three-state value; a state that was never recorded is treated as Unchecked |
| `void SetItemCheckState(int index, CheckState value)` | Requests a three-state value; ItemCheck is raised only when it differs from the current value |
| `void RefreshItems()` | Re-reads Items and runs the same reconciliation: drops check states past the new count, clamps scrolling back into the content and repaints. Call it after editing an external list you assigned to Items |

The index must lie within `[0, Items.Count - 1]`, otherwise `ArgumentOutOfRangeException` is thrown. `SetItemCheckState` accepts only `CheckState.Unchecked`, `Checked` and `Indeterminate`; an event handler that sets `e.NewValue` to an invalid enum value also throws.

### Events

| Event | Description |
| --- | --- |
| ItemCheck | Raised before the commit when the requested state differs from the current state; the outcome can be cancelled or rewritten |
| SelectedIndexChanged | Raised when the selected row changes; a check change by itself does not necessarily change the selected row |
| ItemClicked | Raised when the mouse clicks a row, regardless of whether CheckOnClick is enabled |

#### Cancel or Override a Single Check

```csharp
list.ItemCheck += (s, e) =>
{
    // Forbid checking the 2nd item
    if (e.Index == 1)
        e.NewValue = e.CurrentValue;

    // Turn every "checked" into "indeterminate"
    if (e.Index == 2 && e.NewValue == CheckState.Checked)
        e.NewValue = CheckState.Indeterminate;
};
```

The event order is "current state → requested state → event handling → final commit". Therefore:

- `e.CurrentValue` is the state before the change.
- `e.NewValue` starts out as the requested state and may be rewritten.
- Setting `e.NewValue` to `e.CurrentValue` cancels the change.
- Assigning the same state again does not raise the event.
- Do not recursively call `SetItemCheckState` from within the event, and do not add or remove list items there.

To update your business model after the final state has been committed, either defer the read with `BeginInvoke` or synchronize yourself once the setter returns:

```csharp
list.ItemCheck += (s, e) => list.BeginInvoke(new Action(() =>
{
    bool finalChecked = list.GetItemChecked(e.Index);
    UpdateBusinessState(e.Index, finalChecked);
}));
```

### Mouse and Keyboard Interaction

By default the first item is not selected automatically when the form opens; set `SelectedIndex` first or let the user click a row, otherwise the space bar has no current row to act on.

| Action | Result |
| --- | --- |
| Click the checkbox area on the left of a row, x ∈ [8, 30) | Toggles the check when CheckOnClick = true |
| Click the text area outside the checkbox | Changes only the row selection, does not toggle the check |
| Space | Toggles the check of the currently selected row, not limited by CheckOnClick |
| Up/Down arrows / Home / End | Move the selected row, do not toggle the check |
| Ctrl + click | Adds to or removes from the row selection when MultiSelect = true, stored separately from the checks |

With `ThreeState = true`, clicks/space cycle through: unchecked → checked → indeterminate → unchecked. With `ThreeState = false` only unchecked/checked are toggled, but code can still set the indeterminate state.

### Data Binding Example

```csharp
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Controls;

public sealed class Option
{
    public int Id { get; set; }
    public string Name { get; set; }
}

var options = new BindingList<Option>
{
    new Option { Id = 1, Name = "Receive notifications" },
    new Option { Id = 2, Name = "Enable sync" }
};

var bound = new FluentCheckedListBox
{
    Size = new Size(280, 160),
    DataSource = options,
    DisplayMember = "Name",
    ValueMember = "Id"
};
bound.SetItemChecked(0, true);
```

Item binding works exactly as in `FluentListBox`, but **the check states are not automatically bound to a bool property of the data object**; business code reads and writes them itself through SetItemChecked and ItemCheck.

### Binding and Dynamic List Limitations

Check states follow the data object, with these edges:

- Each row remembers the object it pointed at, so inserting, removing or reordering items in the middle carries every state along with its item instead of dropping a neighbour's check onto the row under your cursor.
- Matching resumes after the previous hit, so repeated entries keep their own state: the second "A" never inherits the first "A"'s check.
- When the list shortens the state of the removed row goes with it; a row that matches no previously tracked object starts unchecked.
- Assigning a new `Items` list, or rebinding to another list instance, rebuilds every row and clears all checks.
- Additions and removals on a `BindingList<T>` / `BindingSource` trigger one realignment; mutating an item object in place keeps it the same object, so call `RefreshItems()` to repaint without moving any state.

If a fresh batch of data has to keep its checks — a new `Items` list or a different data source — keep the state under stable Ids yourself and reapply it once the list is in place:

```csharp
var checkedIds = new HashSet<int>();
for (int i = 0; i < list.Items.Count; i++)
{
    var option = (Option)list.Items[i];
    if (checkedIds.Contains(option.Id)) list.SetItemChecked(i, true);
}

list.ItemCheck += (s, e) =>
{
    var option = (Option)list.Items[e.Index];
    if (e.NewValue != CheckState.Unchecked) checkedIds.Add(option.Id);
    else checkedIds.Remove(option.Id);
};
```

While the same list instance stays in place, sorting and inserting need no saved Ids at all: every state returns to its own item. The pattern above is only needed when the list instance is replaced.

### Designer Usage

- It reuses `FluentListControlDesigner`, so the smart tag offers "Use Data Bound Items" and "Edit Items...". After leaving bound mode, "Edit Items..." opens the string collection editor, which suits plain string lists.
- Items, DataSource, DisplayMember, ValueMember and the like can be serialized by the designer.
- **The check states are currently not persisted with the form designer.** After reopening the form, call SetItemChecked/SetItemCheckState from the form constructor or the Load event.
- ThreeState and CheckOnClick can be set in the Behavior category of the property window.
- The first item is not selected by default; if the space bar should check immediately, set `SelectedIndex` first through code or let the user click a row.

### Common Pitfalls

- `GetItemChecked()` returns true for Indeterminate; use `GetItemCheckState()` when you need the exact three-state value.
- `ItemCheck` is not a "post-commit notification"; reading the control's state inside the handler may still give the old value.
- `CheckOnClick = false` disables only mouse checking, not the space bar.
- Row selection and checking are two separate states; reading CheckedIndices is not the same as reading SelectedIndices.
- The checkbox reserves no extra space for icons or custom content; when painting custom rows via PaintItem, keep the text starting at roughly 34px from the left.

## FluentListView

Fluent list view: derives from `FluentListBox`; in list mode the behavior is identical, and with DetailsView enabled detail rows are rendered as equal-width text columns beneath a header.

### Properties

Only the properties newly declared by this class are listed; the rest are inherited from FluentListBox (Items, SelectedIndex, MultiSelect, etc.).

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Columns | FluentListViewColumnCollection | empty list | Collection of column headers; Add/AddRange and indexer edits repaint the header row at once. Each column gets an equal share of the control width. |
| SubItemSelector | Func&lt;object, string[]&gt; | null | Extracts the per-column cell texts from a data item; when null, detail rows fall back to single-text drawing. |
| DetailsView | bool | false | Whether detail (multi-column) mode is enabled; when enabled and column headers exist, a 30-pixel header is shown and the row height becomes 30. |
| ItemHeight | int | 30 in detail mode, otherwise 32 | Read-only, overrides FluentListBox. |

### Events

Inherits SelectedIndexChanged and ItemClicked from FluentListBox; this class adds no events.

### Example

```csharp
var listView = new FluentListView { Size = new Size(560, 200), DetailsView = true };
listView.Columns.AddRange(new[] { "Name", "Publisher", "Year" });
listView.SubItemSelector = item => (string[])item;
listView.Items.Add(new[] { "Windows Terminal", "Microsoft", "2019" });
listView.Items.Add(new[] { "PowerToys", "Microsoft", "2019" });
listView.Items.Add(new[] { "7-Zip", "Igor Pavlov", "1999" });
listView.SelectedIndex = 0;
listView.SelectedIndexChanged += (s, e) =>
{
    var row = (string[])listView.SelectedItem;
    if (row != null) Console.WriteLine(row[0]);
};

// Detail mode can bind a DataTable as well; SubItemSelector reads the columns from the DataRowView
var boundView = new FluentListView { Size = new Size(560, 200), DetailsView = true };
boundView.Columns.AddRange(new[] { "Id", "Name" });
boundView.SubItemSelector = item =>
{
    var row = (DataRowView)item;
    return new[] { row["Id"].ToString(), row["Name"].ToString() };
};
boundView.DataSource = usersTable;

Controls.Add(listView);
Controls.Add(boundView);
```

### Notes

- In details view the header band scales with DPI like the rows do: the row height is `Scale(30)` and the header `Scale(30)`; list mode keeps FluentListBox's `Scale(32)`.
- Adding a batch of columns (AddRange) repaints once at the end, while a single add/remove/change repaints on the spot.
- Column widths are an equal split of the control width; resizing columns by dragging and sorting by clicking a header are not supported.
- With DetailsView = false, or when no Columns have been added, drawing and interaction are exactly the same as FluentListBox.

## FluentTreeNode

The data node of `FluentTreeView` (a plain class, not a control).

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Text | string | null | Node display text; editing a node that is already attached to a tree repaints that row at once. |
| Icon | SymbolRegular | SymbolRegular.Empty | Node icon; when Empty no icon is drawn; editing the icon repaints the row the same way. |
| Tag | object | null | Arbitrary attached data. |
| IsExpanded | bool | false | Whether the child nodes are expanded; changing it re-flattens the visible rows of the owning tree and repaints on its own. |
| Nodes | FluentTreeViewNodeCollection | empty list | Collection of child nodes; adding, removing or replacing a node at run time re-flattens and refreshes the owning tree immediately. |

Constructors: `FluentTreeNode()`, `FluentTreeNode(string text)`, `FluentTreeNode(string text, params FluentTreeNode[] children)`.

## FluentTreeView

Fluent tree view: hierarchical indentation plus chevron expand/collapse, with subtle hover highlighting and an accent-color vertical bar on the selected row.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| RootNodes | FluentTreeViewNodeCollection | empty list | Collection of root nodes; adding, removing or replacing nodes at run time re-flattens the visible rows and repaints at once, with no manual Rebuild() call. |
| SelectedNode | FluentTreeNode | null | The currently selected node; raising SelectedNodeChanged when it changes. Removing the selected node (or one of its ancestors) from the collection clears the selection and raises SelectedNodeChanged once. |

### Events

| Event | Description |
| --- | --- |
| SelectedNodeChanged | Raised when the selected node changes: clicking a node, keyboard navigation, or code setting SelectedNode. |
| NodeExpandedChanged | Raised when a node's expansion state changes: clicking the chevron or pressing the left/right arrow key. |

Public methods: `void Rebuild()` — re-flattens the visible rows according to RootNodes and each node's IsExpanded, and repaints; changes through the collections and node properties already trigger it, so you only need it after batch edits that bypass those collections on node references you kept yourself.

### Example

```csharp
var tree = new FluentTreeView { Size = new Size(300, 220) };
var work = new FluentTreeNode("Work documents") { Icon = SymbolRegular.Folder24, IsExpanded = true };
work.Nodes.Add(new FluentTreeNode("Quarterly report.docx") { Icon = SymbolRegular.Document24 });
work.Nodes.Add(new FluentTreeNode("Budget.xlsx") { Icon = SymbolRegular.Document24 });
var pictures = new FluentTreeNode("Pictures",
    new FluentTreeNode("Vacation 2026",
        new FluentTreeNode("beach.png") { Icon = SymbolRegular.Image24 }),
    new FluentTreeNode("profile.jpg") { Icon = SymbolRegular.Image24 })
{ Icon = SymbolRegular.Image24, IsExpanded = true };
tree.RootNodes.Add(work);
tree.RootNodes.Add(pictures);

var state = new FluentLabel { Text = "Select a node", AutoSize = true };
tree.SelectedNodeChanged += (s, e) =>
    state.Text = tree.SelectedNode != null ? tree.SelectedNode.Text : "(none)";
tree.NodeExpandedChanged += (s, e) => Console.WriteLine("expand/collapse");

Controls.Add(tree);
Controls.Add(state);
```

### Notes

- The row height is 30 pixels and each indentation level is 18, both scaled with DPI; clicking the chevron area at the start of a row (about 18 pixels wide) toggles expansion, clicking anywhere else selects the node. Gaining and losing focus repaint the focus outline, and moving the hover highlight repaints only the two rows involved.
- `RootNodes` and every node's `Nodes` are the dedicated collection type `FluentTreeViewNodeCollection`, derived from `Collection<T>`: `Add`/`Insert`/`Remove`/`RemoveAt`/`Clear`, the indexer and `Count` all keep working as before, and `AddRange(IEnumerable<T>)` is offered as well (one re-flatten for the whole batch); `List<T>`-only members such as `Sort` and `BinarySearch` are no longer offered.
- The tree stays editable after binding: adding, removing or replacing root nodes, adding or removing children at any depth, toggling `IsExpanded`, and changing `Text`/`Icon` all repaint immediately, and collection edits no longer need a `Rebuild()` call. A node that has left the tree (removed, or never added) affects no control when you edit it.
- Keyboard: Up/Down move between visible rows, Right expands the selected node, Left collapses it; the mouse wheel scrolls and no scroll bar is drawn.
- Moving the selection with Up/Down scrolls the newly selected row into view, so a selected row can no longer stay permanently off-screen; collapsing nodes or enlarging the control clamp the scroll offset back into the current content height.
- Collapsing a parent no longer discards the selection: the node is only hidden, it has not left the tree, so `SelectedNode` stays put and the same node is selected again once the branch opens; only really removing a node (or swapping the node collection) clears the selection and raises `SelectedNodeChanged`. After a wheel scroll the hover highlight follows the rows here too, like the list box.

## FluentDataGridView

A Fluent-themed `DataGridView` derived class: the theme palette uniformly drives the headers, rows, alternating rows, grid lines and selection colors, and the native scroll bars are reskinned as well.

### Properties

This class declares no new public properties; it inherits the full set of standard `DataGridView` properties (Columns, Rows, DataSource, DefaultCellStyle, etc.). The constructor presets the following defaults:

| Inherited property | Value preset in the constructor |
| --- | --- |
| BorderStyle | BorderStyle.None |
| CellBorderStyle | SingleHorizontal (horizontal dividers only) |
| ColumnHeadersBorderStyle | Single |
| RowHeadersVisible | false |
| EnableHeadersVisualStyles | false |
| AllowUserToAddRows | false |
| AllowUserToResizeRows | false |
| SelectionMode | FullRowSelect |
| MultiSelect | false |
| AutoSizeColumnsMode | Fill |
| ColumnHeadersHeight | 36 (with DisableResizing) |
| RowTemplate.Height | 32 |
| DoubleBuffered | true |

### Events

This class declares no new events; it inherits the standard DataGridView events (CellClick, SelectionChanged, CellPainting, etc.).

### Example

```csharp
var grid = new FluentDataGridView { Size = new Size(640, 220) };
grid.Columns.Add("Product", "Product");
grid.Columns.Add("Category", "Category");
grid.Columns.Add("Price", "Price");
grid.Rows.Add("Surface Pro", "Hardware", "$999");
grid.Rows.Add("Surface Laptop", "Hardware", "$1299");
grid.Rows.Add("Arc Mouse", "Accessory", "$79");
grid.SelectionChanged += (s, e) =>
{
    if (grid.CurrentRow != null)
        Console.WriteLine(grid.CurrentRow.Cells[0].Value);
};

Controls.Add(grid);
```

### Notes

- Reskinning scope: the background/cell/alternating-row/header fill and text colors, the selection color and the grid-line colors are all computed from the current theme palette and reapplied automatically on a theme switch; the cell padding is fixed at 8 pixels on the left and right.
- Cell text is drawn by the control itself with GDI+ (by overriding OnCellPainting) so that transparent composition works over system backdrops such as Mica; when you handle CellPainting yourself, note that this default painting has already been taken over. The takeover covers text columns only: button, check-box, image, link and template columns are handed back to the native renderer after the host event runs, so a check box is never painted as a string.
- The vertical/horizontal scroll bars are redrawn in the Fluent style via window subclassing; scroll bars that appear only when the content first overflows are hooked automatically as well.
- A native scrollbar child window moves its thumb by blitting inside `SetScrollInfo` and never sends `WM_PAINT` to the subclassed window procedure (`RedrawWindow(RDW_UPDATENOW)` does not deliver one either), so repaints must go through `InvalidateRect` + `UpdateWindow` (the root cause of the scrollbar ghosting fixed in 1.4.1).

## FluentTransfer

A two-column picker: candidates on the left, chosen items on the right, up to four move buttons in the middle, with single/multi selection and bulk moves; derived from `Panel`.

How it differs from `FluentCheckedListBox`: the latter records the outcome as checks inside one list, while the former materializes the outcome as the target list itself — reading `TargetItems` gives the final collection with no extra state synchronization. It fits role/member management, tag picking, field mapping and similar "take a batch out of a pool" scenarios.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | IList | built-in empty `FluentItemList` | Source-column data. The getter returns the live collection in use; edits to the built-in list refresh the left column and the title count at once; assigning replaces it wholesale (null falls back to the built-in empty list) and relayouts |
| TargetItems | IList | built-in empty `FluentItemList` | Target-column data; behaves exactly like Items, so edits also refresh the right column and its title count |
| SourceTitle | string | Available | Left column title; a "(count)" suffix is appended automatically when painted |
| TargetTitle | string | Selected | Right column title, also with the "(count)" suffix |
| CanMultipleSelect | bool | true | Whether both lists allow Ctrl multi selection |
| ShowAllButtons | bool | true | Whether the two "move all" buttons are shown; when false only the move-selection buttons remain, re-centered vertically |
| SelectedSourceItems | IList | read-only | Snapshot of the items currently selected in the source column, in list order; empty when nothing is selected |
| SelectedTargetItems | IList | read-only | Snapshot of the items currently selected in the target column |

### Events

| Event | Description |
| --- | --- |
| Transferred | Raised once after a move has been committed; it is the control's default event (DefaultEvent) |

#### FluentTransferEventArgs / TransferDirection

| Member | Type | Description |
| --- | --- | --- |
| Items | IList | The items moved this time, in the order they now have in the destination column |
| Direction | TransferDirection | Forward means source to target, Back means target back to source |

TransferDirection has exactly two members: `Forward` and `Back`.

### Methods

| Method | Description |
| --- | --- |
| `void MoveSelected()` | Moves the source selection to the top of the target list; with nothing selected it does nothing and does not raise Transferred |
| `void MoveAll()` | Appends every remaining source item to the end of the target list; when the source list is empty it moves nothing and does not raise Transferred |
| `void MoveSelectedBack()` | Moves the target selection to the top of the source list; with nothing selected it does nothing and does not raise Transferred |
| `void MoveAllBack()` | Appends every target item to the end of the source list; when the target list is empty it moves nothing and does not raise Transferred |
| `void RefreshItems()` | Makes both columns re-read their lists and reconcile selection, scrolling and repaint, then relayouts the panel; call it after editing an external list assigned to Items/TargetItems |

### Example

```csharp
var transfer = new FluentTransfer
{
    Size = new Size(520, 260),
    SourceTitle = "Available fonts",
    TargetTitle = "Installed"
};
foreach (string font in new[] { "Segoe UI", "Arial", "Consolas", "Cascadia Code" })
    transfer.Items.Add(font);
transfer.TargetItems.Add("Microsoft YaHei");

transfer.Transferred += (s, e) =>
{
    string side = e.Direction == TransferDirection.Forward ? "right" : "left";
    Console.WriteLine(e.Items.Count + " item(s) moved " + side);
};

// With multi selection on, the snapshots expose the picked items
transfer.CanMultipleSelect = true;
IList picked = transfer.SelectedSourceItems;

// Move from code; equivalent to clicking the "right arrow" button
transfer.MoveSelected();
```

### Notes

- The two columns are real `FluentListBox` controls (32-pixel rows, wheel scrolling, no drawn scroll bar); item text goes through ToString(), and the control exposes no TextSelector.
- Default size 520x260 with Padding 8; the title band is 24 pixels tall, the button column 44 pixels wide, the column gap 8 pixels, and each list is at least 60 pixels wide.
- Moving a selection removes the indices from back to front and inserts each item at position 0 of the destination, so a batch keeps its original relative order there; "move all" appends the source order to the end of the destination instead.
- Transferred fires after the data has changed and the departure column's selection has been cleared (multi selections included), so handlers can read Items/TargetItems for the final state directly.
- Items and TargetItems are live references: button moves add/remove inside the collection you supplied, not a copy; both properties are Browsable(false) and not serialized by the designer, so data must be populated in code.
- The "(count)" suffix in a title is painted on the panel surface: a move completed through the control (a button or a Move method) repaints the panel together with the two lists, so the "Available (n)/Selected (n)" counts update immediately. Editing the built-in Items/TargetItems at runtime behaves the same way — the report from either list refreshes the `FluentListBox` on that side (selection, scrolling, rows) together with the panel counts, so no manual Invalidate() is needed. A list you assign yourself reports nothing; call this control's `RefreshItems()` after editing it.
- The four middle buttons are Secondary-appearance `FluentButton` instances (icons ArrowRight24, ArrowStepOver20, ArrowLeft24, ArrowStepBack20) with TabStop = false; keyboard focus belongs to the two lists.

## FluentPagination

A page selector strip: right-aligned numbered buttons that fold into ellipses when there are many pages, previous/next arrows, and an optional "first-last / total" summary on the left.

The control only decides "which page you are on"; slicing the data is up to your PageIndexChanged handler. How it differs from `FluentStepBar`: a step bar expresses progress through a linear flow, whereas this is a random-access pager for a paged list — any page number can be clicked.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| DataCount | int | 0 | Total number of items; negative values are clamped to 0 |
| PageSize | int | 10 | Items per page; values below 1 are clamped to 1 |
| PageIndex | int | 1 | The current page, one-based; assigning clamps into [1, PageCount] and raises PageIndexChanged only when the clamped value differs from the current one |
| PageCount | int | read-only | Total pages: ceil(DataCount / PageSize), at least 1 |
| MaxPageButtons | int | 5 | Size of the page-button window; values below 1 are clamped to 1 |
| ShowSummary | bool | true | Whether the "first-last / total" range is painted on the left; with DataCount 0 it reads "0-0 / 0" |

### Events

| Event | Description |
| --- | --- |
| PageIndexChanged | Raised after the current page actually changed (click, keyboard, or property assignment); it is the control's default event (DefaultEvent) |

#### FluentPaginationEventArgs

| Member | Type | Description |
| --- | --- | --- |
| PageIndex | int | The new current page, one-based (not a zero-based index) |
| PageCount | int | Total number of pages at the moment of the event |

### Methods

| Method | Description |
| --- | --- |
| `void GoPrevious()` | Goes to the previous page; no effect on the first page |
| `void GoNext()` | Goes to the next page; no effect on the last page |

### Example

```csharp
var pager = new FluentPagination
{
    Size = new Size(560, 40),
    DataCount = 437,
    PageSize = 10
};
pager.PageIndexChanged += (s, e) =>
{
    int first = (e.PageIndex - 1) * pager.PageSize;   // PageIndex starts at 1
    LoadRows(first, pager.PageSize);
    Console.WriteLine("page " + e.PageIndex + " of " + e.PageCount);
};

// Compact embedded layout: hide the summary and narrow the page window
var compact = new FluentPagination
{
    Size = new Size(300, 38),
    ShowSummary = false,
    MaxPageButtons = 3,
    DataCount = 260
};
compact.GoNext();
```

### Notes

- Default size 460x38; buttons are 30 pixels tall with a 6-pixel gap, and the whole strip is right-aligned.
- The summary text is painted in whatever space is left to the left of the button strip (with a 12-pixel gap before the first button); when that space is too narrow the text is simply clipped, not ellipsized. With the default settings keep the control at least about 560 pixels wide so a summary like "1-10 / 437" fits; turn ShowSummary off when space is tight.
- Folding rule: with total pages ≤ MaxPageButtons + 2 every page gets its own button; otherwise the strip shows 1, an ellipsis, a sliding window of MaxPageButtons − 2 pages around the current page, another ellipsis, and the last page. Ellipses are placeholders and not clickable.
- Changing DataCount or PageSize re-clamps PageIndex internally; if the clamped value differs, PageIndexChanged is raised as well.
- The previous arrow is disabled on the first page and the next arrow on the last page (grayed glyphs, clicks ignored); the current page button is a solid accent-colored block with bold text.
- Keyboard: once focused, Left/Right go a page back/forward and Home/End jump to the first/last page; the focus visual rings the whole button strip; a mouse click activates only when press and release happen on the same button.

## FluentPropertyGrid

A reflective property editing grid: bind any plain object to `SelectedObject` and it builds a name/value table with collapsible category headers from the `System.ComponentModel` attributes, plus a description strip along the bottom; edits write straight back into the object.

Compared with the native `PropertyGrid`, this control is driven end-to-end by the library's theme palette, owner-draws every row, and hosts library editors (FluentCheckBox/FluentComboBox/FluentNumberBox/FluentTextBox) over the value cells, so it stays visually consistent with the rest of the toolkit; it suits settings panels and inspector windows. For forms with a fixed, small set of fields and pixel-exact layout needs, arranging individual editors by hand is still more direct.

### Properties

#### Data and selection

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SelectedObject | object | null | The object being edited; also the DefaultProperty. Rows come from the IsBrowsable properties of TypeDescriptor.GetProperties; assigning the same reference is ignored; changing the object discards any open editor without committing and clears the selection |
| SelectedProperty | string | read-only | DisplayName of the selected property row; empty when nothing is selected or a category header is selected |
| RowCount | int | read-only | Number of rows currently built, headers included; property rows of collapsed groups are not counted |

#### Layout and behavior

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SortMode | FluentPropertyGridSortMode | Categorized | Grouping mode; assigning rebuilds the rows |
| ShowToolbar | bool | true | Paints the 26-pixel top toolbar with categorized, A-Z and refresh buttons; clicking them switches SortMode or calls Reload |
| ShowHelp | bool | true | Paints the 44-pixel description strip along the bottom edge |
| SplitterPercent | int | 42 | Percentage of the width taken by the name column, clamped to [20, 80]; the name column is at least 70 pixels (logical) wide |
| IsReadOnly | bool | false | A global edit lock stacked on top of each property's own read-only state |

### Events

| Event | Description |
| --- | --- |
| PropertyChanged | Raised after a property value was written successfully (it is the control's default event, DefaultEvent). e.PropertyName is the row's DisplayName, not the CLR member name; if SetValue throws, the exception is swallowed silently and no event is raised; a commit whose value Equals the property's current value counts as no change — the setter is not called and the event does not fire, the grid only repaints |

#### FluentPropertyGridSortMode

| Member | Description |
| --- | --- |
| Categorized | Grouped by descriptor.Category; groups ordered A-Z case-insensitively, rows within a group ordered by DisplayName; headers collapse and expand |
| Alphabetical | One flat header-less list ordered by DisplayName case-insensitively A-Z |

#### FluentPropertyGridValueChangedEventArgs

| Member | Type | Description |
| --- | --- | --- |
| PropertyName | string | DisplayName of the property that was written |
| OldValue | object | Value read just before the write |
| NewValue | object | Value that was written successfully |

#### How System.ComponentModel attributes shape the rows

| Attribute | Effect |
| --- | --- |
| [Category("...")] | Determines the group and its header text. Without it descriptor.Category is an empty string, so in Categorized mode those properties gather under one untitled group that sorts first; annotate every editable property |
| [DisplayName("...")] | The name-column text, and the source of PropertyChanged's e.PropertyName and of SelectedProperty; falls back to the member name |
| [Description("...")] | The second line of the bottom description strip |
| [Browsable(false)] | The property never appears in the grid |
| [ReadOnly(true)] | The row is painted with disabled colors; the value cell opens no editor; bool rows do not toggle from the name cell or the space bar either (one write gate shared with IsReadOnly) |
| [DefaultValue(...)] | When the current value differs from the default (ShouldSerializeValue is true), the property name is drawn bold to mark "modified" |

### Methods

| Method | Description |
| --- | --- |
| `void Reload()` | Re-reads every value from the object and rebuilds the rows, keeping group collapse state and the selection; commits an open editor first |
| `void ExpandAll()` | Expands every collapsed category |
| `void CollapseAll()` | Collapses every category (meaningful only in Categorized mode) |
| `bool SelectProperty(string name)` | Selects a property row by DisplayName or member name (case-insensitive) and scrolls it into view; if the property is folded away inside a collapsed category, that category is opened first; returns false when nothing matches |

### Editors and the commit chain

Only one editor exists at a time, hosted over the value cell of the selected row; the rest of the grid stays owner-drawn. The editor is chosen by property type:

| Property type | Editor | Commit timing |
| --- | --- | --- |
| bool | FluentCheckBox | Opening it commits as soon as the check state changes (then it closes); clicking the name cell or pressing Space flips the value in place without any editor |
| any enum | FluentComboBox (items from Enum.GetNames) | Commits on selection |
| int / long / short / byte / uint / ulong / ushort / sbyte / double / float / decimal | FluentNumberBox | Enter commits, losing focus commits, Esc cancels |
| other types whose TypeConverter can convert from string | FluentTextBox | Enter commits, losing focus commits, Esc cancels |
| anything else | none | Clicking the value cell does nothing |

The commit chain: the editor's content is converted back to the property type (numbers via Convert.ChangeType, text via ConvertFromInvariantString, enums via Enum.Parse) and written with PropertyDescriptor.SetValue. A conversion failure (illegal text, say) keeps the editor open with everything selected and leaves the old value untouched; the value is written and PropertyChanged raised only when the conversion succeeds and the parsed value actually differs from the property's current one — the current value is read first, and when Equals reports the two identical the commit is treated as no change: no setter call, no event, just a repaint. Moving focus into an editor and back out without really changing anything therefore never runs the "apply on change" logic in a loop. Scrolling (wheel, thumb drag, track click), resizing and changing SplitterPercent all close the editor by committing; Esc and replacing SelectedObject close it by discarding.

### Example

```csharp
public enum EditorDensity { Compact, Comfortable, Roomy }

public sealed class EditorSettings
{
    public EditorSettings()
    {
        Title = "Draft";
        ShowGridLines = true;
        ZoomPercent = 100;
        Density = EditorDensity.Comfortable;
        Created = new DateTime(2026, 1, 1);
    }

    [Category("Appearance")]
    [DisplayName("Title")]
    [Description("Caption shown in the title bar.")]
    public string Title { get; set; }

    [Category("Appearance")]
    [DefaultValue(true)]
    public bool ShowGridLines { get; set; }

    [Category("Layout")]
    [DefaultValue(100)]
    public int ZoomPercent { get; set; }

    [Category("Layout")]
    public EditorDensity Density { get; set; }

    // DateTime has a TypeConverter that can convert from a string, so it gets the text-box editor
    [Category("Data")]
    [ReadOnly(true)]
    public DateTime Created { get; private set; }

    [Browsable(false)]
    public string InternalKey { get; set; }
}

var settings = new EditorSettings();
var grid = new FluentPropertyGrid
{
    Size = new Size(340, 360),
    SelectedObject = settings,
    SplitterPercent = 38
};
grid.PropertyChanged += (s, e) =>
    Console.WriteLine(e.PropertyName + ": " + e.OldValue + " -> " + e.NewValue);

// The grid does not notice object changes made elsewhere; refresh manually
settings.ZoomPercent = 150;
grid.Reload();

// Locate a row programmatically
grid.SelectProperty("ZoomPercent");
```

### Notes

- Default size 300x420. The layout constants are logical pixels at 96 DPI, scaled by the control's DPI: category header 24, property row 23, toolbar 26, description strip 44, scroll track 11, minimum name column 70.
- Rows come entirely from TypeDescriptor; the control has no API to add or remove rows manually. To make a custom type grow extra rows dynamically, implement ICustomTypeDescriptor (or derive from CustomTypeDescriptor) and inject additional PropertyDescriptor objects; the editor is still chosen from the property type and its TypeConverter — supplying a converter that can convert from string yields a text-box editor.
- Value-cell display rules: null renders as (null); arrays render as "N item(s)" without expanding their content; other values go through Converter.ConvertToInvariantString; a throwing GetValue renders as {not available}.
- The description strip title reads "category | property name" in Categorized mode and just the property name in Alphabetical mode; when Description is empty only the title line shows.
- The selected row has a subtle fill plus a 2-pixel accent bar on its left edge; hovering a row highlights it faintly; the two columns are separated by a vertical line and both end-ellipsis-truncate when the width runs out.
- Scrolling: the wheel moves 3 rows per tick; when content overflows a slim floating thumb appears in the right track, draggable directly, and clicking the empty track pages toward the click; there is no native scroll bar.
- Grabbing that thumb takes the mouse capture for the grid, so the drag keeps tracking even when the pointer slides out of the grid or out of the window; releasing outside the grid, or the capture being torn away by the system (alt-tab, a modal dialog), ends the drag immediately instead of leaving the thumb glued to a pointer with no button held.
- Keyboard: Up/Down walk property rows only and step over category headers (a header is not a property, so selecting one would mean selecting nothing); in Categorized mode Left collapses the group the current property sits in and remembers which group that was, so Right opens it again; Enter/F2 start editing the selected row; Space toggles a group or a bool value; Esc cancels the current edit. While an editor is open, the grid's own key handling yields to it.
- `IsReadOnly = true` and a property's own `[ReadOnly(true)]` share one write gate: the value cell opens no editor, and the bool shortcuts — clicking the name cell or pressing Space — no longer flip the value, while the row is painted with disabled colors, so the global lock is reliable.
- The grid never refreshes on its own when the object changes — call Reload() after external edits; replacing SelectedObject does not raise PropertyChanged either.
- After the row table is rebuilt the selection follows the property itself rather than the row number it used to sit on, so collapsing or expanding a category, or switching between Categorized and Alphabetical, neither loses the selection nor leaves it on some other row; getters and setters that throw are caught on both the in-place bool toggle and the editor commit path, and a numeric editor whose conversion fails is treated as an invalid edit (the editor stays open, the old value stands) instead of throwing; the check-box and drop-down editors commit when they lose focus as well.

## FluentTimelineState

The values of `FluentTimelineItem.State`; the state decides how the node is colored.

| Value | Description |
| --- | --- |
| Default | A plain, not-yet-started event: a soft grey disc with a 1-pixel hairline ring and a secondary-tone glyph, so it stays readable on a white card |
| Current | The step in progress: an accent-colored disc wearing a lighter accent halo ring (about 3 DIP), with the glyph knocked out in white |
| Done | A finished step: a green success disc with a white glyph |
| Failed | A rejected or failed step: a red critical disc with a white glyph |

## FluentConnectorMode

Decides whether the connector segment below a single item's node is drawn.

| Value | Description |
| --- | --- |
| Inherit | Defers to the owning timeline's `ShowConnector` switch (the item default) |
| Show | Always draws the segment below this item, whatever the timeline says |
| Hide | Never draws the segment below this item |

Whatever the value, the last entry never carries a segment downward: it ends the chain.

## FluentTimelineItem

One entry of a timeline: a state node on the spine, then a timestamp, a header, a description, and an optional band the owner paints into. A plain class, not a control; every string property turns a null assignment into an empty string.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Header | string | "" | The main line of the entry, e.g. Manager approved; drawn in the large bold face, an empty string hides the line |
| Label | string | "" | The small timestamp or stage tag above the header (Caption size, tertiary text color); an empty string hides it |
| Description | string | "" | The body text under the header, wrapped to the width of the text column; an empty string hides it |
| State | FluentTimelineState | Default | The node state, which decides the disc color; see FluentTimelineState |
| Icon | SymbolRegular | SymbolRegular.Empty | The glyph drawn inside the node; Empty leaves the dot plain; the glyph is sized at roughly 55% of the node diameter, independent of the icon font's point size |
| NodeSize | int | 0 | This entry's node diameter in DIP; 0 follows the timeline's NodeSize, any other value is clamped into [6,64] |
| ColumnGap | float | NaN | Gap between the node column and the text column in DIP; NaN follows the timeline, a number is clamped into [0,512]; hidden from the property grid |
| Connector | FluentConnectorMode | Inherit | Whether this entry draws the connector below it; see FluentConnectorMode |
| ContentHeight | int | 0 | Height in DIP reserved under the description for the owner to paint into, clamped into [0,4096]; 0 leaves the band out and ItemPainting never fires for this entry |
| Tag | object | null | Arbitrary attached data; assigning it does not repaint |
| Text | string | "" | A text handle for hosts that key their own data off a string; assigning it does not repaint |

Constructors: `FluentTimelineItem(string header)`, `FluentTimelineItem(string label, string header)`, `FluentTimelineItem(string label, string header, string description)`.

### Notes

- Editing Header/Label/Description/State/Icon/NodeSize/ColumnGap/Connector/ContentHeight on an item that is already in a timeline repaints the owning timeline immediately, with no manual refresh call of any kind; once an item is removed from the collection it detaches from the control and further edits touch nothing.
- One item cannot live in two timelines at once: Add, Insert or indexer-assigning an item that another timeline already owns throws ArgumentException; when an item leaves a timeline (Remove, Clear, replaced) its ownership is cleared and it can be placed into any timeline again.
- Tag and Text are plain data slots: writing them neither repaints nor takes part in layout; every other setter returns straight away when the new value equals the current one, without invalidating anything.

## FluentTimeline

Vertical timeline: the few ordered events of an approval chain, an operation log or a shipment. Each entry puts a state node on a shared spine with a timestamp, a header and a description beside it, and can reserve a custom band for the owner to paint into. The control starts at 420x240 and never takes focus; its default property is Items, its default event is ItemClick, and Items serializes with the form as content.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Items | FluentTimelineItemCollection | empty collection | The entries, top to bottom; add/remove/replace/clear on the collection repaints immediately, and edits to an item itself report the same way |
| NodeSize | int | 14 | Node diameter in DIP, clamped into [6,64]; an item may override it per entry |
| ColumnGap | float | 12 | Gap between the node column and the text column in DIP, clamped into [0,512]; passing NaN falls back to the default 12; an item may override it per entry |
| ItemGap | int | 16 | Space left under each entry in DIP, clamped into [0,512]; the connector runs straight through it |
| ShowConnector | bool | true | Draws the spine through the entries; off leaves each entry with only its node, and an item may exempt itself through Connector |
| AutoHeight | bool | false | When on, the control only ever grows, lifting its height to the RequiredHeight the entries need; when off, a clipped list stays clipped |
| HoveredIndex | int | -1 | Read-only. The index of the entry under the pointer; -1 when the pointer is on no entry or has left the control |
| RequiredHeight | int | depends on content | Read-only. The total height in pixels the entries need at the current width; reading it rebuilds the layout cache when necessary |

Public constants (all DIP upper bounds): `MaxNodeSize = 64`, `MaxColumnGap = 512`, `MaxItemGap = 512`, `MaxContentHeight = 4096`.

### Events

| Event | Description |
| --- | --- |
| ItemClick | Fires when the left button is pressed on an entry, carrying the item and its index; clicks on empty space and right/middle presses do not fire it |
| ItemPainting | Fires only for entries with a nonzero ContentHeight; the owner paints into that entry's band, once per entry per paint frame |

#### FluentTimelineItemEventArgs

| Member | Type | Description |
| --- | --- | --- |
| Item | FluentTimelineItem | The entry that was pressed |
| Index | int | Its position in Items |

#### FluentTimelineItemPaintEventArgs

| Member | Type | Description |
| --- | --- | --- |
| Item | FluentTimelineItem | The entry whose band is being painted |
| ContentBounds | Rectangle | Where the custom band sits, in timeline client coordinates |

FluentTimelineItemPaintEventArgs derives from PaintEventArgs, so Graphics and Clip are available directly; the Clip rectangle is the full entry row (0, Top, control width, row height), while ContentBounds is only the text-column band inside that row.

### Methods

| Method | Description |
| --- | --- |
| `FluentTimelineItem ItemAt(Point point)` | Locates the entry at a client point; the hit test only checks whether Y falls in the entry's Top..Bottom band, so the whole row width counts; returns null on a miss |
| `Size GetPreferredSize(Size proposedSize)` | Overrides the base; the width comes from proposedSize (falling back to 420 when it is not positive), the height is what the entries need at that width |

### Example

```csharp
var timeline = new FluentTimeline { Size = new Size(430, 0), AutoHeight = true };
timeline.Items.Add(new FluentTimelineItem("2026-12-17 09:10", "Order submitted", "Customer placed WO-2481 from the portal.")
{
    State = FluentTimelineState.Done,
    Icon = SymbolRegular.Checkmark24
});
timeline.Items.Add(new FluentTimelineItem("2026-12-17 09:42", "Manager approved", "Dept. review passed without changes.")
{
    State = FluentTimelineState.Done,
    Icon = SymbolRegular.CheckboxChecked24
});
timeline.Items.Add(new FluentTimelineItem("2026-12-17 11:05", "Warehouse picking", "Picking slips printed for two lines.")
{
    State = FluentTimelineState.Current,
    Icon = SymbolRegular.Box24
});
timeline.Items.Add(new FluentTimelineItem("2026-12-17 11:20", "Address check failed", "The courier rejected the postal code.")
{
    State = FluentTimelineState.Failed,
    Icon = SymbolRegular.DismissCircle24
});
timeline.Items.Add(new FluentTimelineItem("Pending", "Handed to the carrier")
{
    State = FluentTimelineState.Default
});
var state = new FluentLabel { Text = "Click an item", AutoSize = true, MaximumSize = new Size(260, 0) };
timeline.ItemClick += (s, e) => state.Text = e.Item.Header;

// Compact timeline: no spine, smaller nodes, built with the Add shortcut
var compact = new FluentTimeline
{
    Size = new Size(430, 0),
    AutoHeight = true,
    ShowConnector = false,
    NodeSize = 10
};
compact.Items.Add("Step 1", "Draft", "Written by the operator.");
compact.Items.Add("Step 2", "Review", "Two reviewers signed off.");
compact.Items.Add("Step 3", "Publish", null);

Controls.Add(timeline);
Controls.Add(state);
Controls.Add(compact);
```

### Notes

- The spine is cut per entry rather than drawn once: every stretch starts 2 DIP below its own node and ends at that entry's bottom edge, so neighbours join without a seam; the ItemGap between entries is space the line still runs through, and the last entry stops its own line. The 2-DIP-wide stroke is the divider color blended over the current parent background, so it follows light and dark themes.
- The ContentBounds handed to ItemPainting is the text band of the entry (the node column to its left is not inside it), not the whole entry row; the rectangle covering the full row is the paint band's Clip, so do not mix the two up.
- ItemClick fires only on a left-button press that lands on an entry via ItemAt's Top..Bottom band; over an entry the pointer turns into a hand and back to default elsewhere - the control has no hover highlight color, the hover state is spent entirely on the cursor.
- AutoHeight only ever grows the box, never shrinks it: after entries are removed or the text gets shorter, the height stays at what was already grown to. The growth happens at mutation and layout time - collection edits, item edits, property changes - not only during a paint frame, so even a control handed a height of 0 still lifts itself, because an empty box would never get a frame to wait for.
- The ShowConnector decision is baked into the cached layout: whether each entry carries a connector is fixed when the layout is built, and flipping the switch forces a rebuild, so the repaint stays correct even when no text changed.
- Everything is scaled from 96 DPI through the control's DPI scale; the three text lines are measured with TextRenderer using word-breaking, so the entry height follows the width you give the control - changing the width, the font, the Padding or the theme invalidates the layout, which is rebuilt only when a measurement input actually changed.
- Items is a self-notifying Collection&lt;FluentTimelineItem&gt;: Add/Insert/indexer assignment/Remove/Clear all repaint the owner immediately, and there is an Add(label, header, description) shortcut that builds the entry, puts it in the collection and returns it. List&lt;T&gt;-style batch members such as AddRange are not available.
- Putting a null item into the collection throws ArgumentNullException; putting an item that another timeline already owns throws ArgumentException. Once an item leaves the collection, editing its properties affects no control at all.
- With Enabled=false the whole block fades: node fill, ring, glyph and every text line go through the alpha-115 fade path together, not just the text.
- The node glyph is sized off the box it has to fit rather than the icon font's own point size; the soft grey disc of a Default node keeps a 1-pixel hairline so it never vanishes on a white card, and the Current halo ring is about 3 DIP wide and DPI-scaled.
- The three text lines have fixed sizes and colors: Label uses Caption, Header uses the cached 13.5-point bold font (about 18 DIP), Description uses Body; an empty Label or Description hides the whole line instead of leaving placeholder height.
- Entries that no longer fit inside the control are neither scrolled nor painted: either turn on AutoHeight or make sure the height is enough yourself.

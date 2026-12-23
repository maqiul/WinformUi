# Collection and Data Controls Reference

This document covers the eleven collection/data-display controls in WinformUi: `FluentListBox`, `FluentCheckedListBox`, `FluentListView`, `FluentTreeView` (including the node class `FluentTreeNode`), `FluentDataGridView`, the two-column picker `FluentTransfer`, the page selector strip `FluentPagination`, the reflective property editor `FluentPropertyGrid`, the vertical timeline `FluentTimeline` (with its entry class `FluentTimelineItem`), the log ledger `FluentLogView` (with its entry class `FluentLogEntry`) and the streaming output window `FluentConsole`. All of them live in the `WinformUi.Controls` namespace and automatically reskin with the theme of `ApplicationThemeManager`. Properties, events and default values all follow the source code; the example snippets can be placed directly in form or page code (you need to import namespaces such as `System`, `System.Drawing`, `System.Windows.Forms`, `WinformUi.Controls`, `WinformUi.Theming`).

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

## FluentLogLevel

How loud a record is, from quietest to loudest: `Trace`, `Debug`, `Info`, `Warn`, `Error`, `Fatal`. The level decides the colour bar at the head of the row and the ink of the whole row: `Trace`/`Debug` use the secondary and muted inks, `Info` uses body text, `Warn` uses the caution colour and `Error`/`Fatal` use the critical colour.

## FluentLogLevels

A `[Flags]` combination used by `FluentLogView.VisibleLevels`: `None = 0`, `Trace = 1`, `Debug = 2`, `Info = 4`, `Warn = 8`, `Error = 16`, `Fatal = 32`, `All = Trace|Debug|Info|Warn|Error|Fatal`.

## FluentLogSearchIn

A `[Flags]` value deciding which fields `SearchText` is compared against: `Message = 1`, `Source = 2`, `All = Message|Source`.

## FluentLogEntry

One record in the ledger. Newlines inside the message take up the rows they need, so the host does not have to split them first; `ExceptionText` stays folded behind the type name until a reader opens it.

Four constructors: `FluentLogEntry()`, `FluentLogEntry(string message)`, `FluentLogEntry(string message, FluentLogLevel level)`, `FluentLogEntry(string message, FluentLogLevel level, string source)`. The parameterless one stamps the current local time, sets the level to `Info` and leaves the message, source and exception text as empty strings; the three-argument one is the shape the designer writes into generated code.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Timestamp | DateTime | Local time at construction | Value shown in the timestamp column; the view's TimestampFormat decides how it is printed |
| Source | string | "" | Source column; names wider than the view's SourceChars are truncated with an ellipsis |
| Message | string | "" | Message body; embedded newlines spread across rows, each row keeping the same colour and level |
| Level | FluentLogLevel | Info | Decides the colour bar and the ink of the whole row |
| ExceptionText | string | "" | Stack text; when non-empty a fold marker appears at the end of the row, and expanding appends the stack indented under the message |
| Expanded | bool | false | Whether the stack is open; setting this property does not repaint on its own, use `FluentLogView.SetExpanded` |
| Tag | object | null | A hook for the host; the control never reads or writes it |
| ExceptionType | string | read-only | The first non-empty line of ExceptionText, i.e. the exception type name; empty when there is no stack |

`Timestamp`/`Source`/`Message`/`Level`/`ExceptionText`/`Expanded` all implement `INotifyPropertyChanged` (the `PropertyChanged` event names whichever property changed). The view deliberately does not keep a permanent listener on every entry - appending is the hot path and subscribing per entry charges every line - so only the collection editor watches the rows, while it is open, and releases them when it closes. That is why changing a row in the editor's settings pane repaints the ledger at once, while a property changed elsewhere still needs `RefreshEntries` or a structural edit to repaint.

`ToString()` yields "level - source - first line of the message", with an ellipsis when the message spans lines, which is exactly the row label the collection editor has room for.

## FluentLogEntryCollection

The type of `FluentLogView.Entries`, i.e. the ledger itself. Reads answer from the rows the view actually holds and every write goes through the view, so an entry added here is numbered, trimmed and re-listed the same way one handed over by `Append` is. Besides generic `IList<T>` it implements the non-generic `IList`, which is what lets the designer write each row as one `Add` against the collection instead of replacing it.

| Member | Description |
| --- | --- |
| `this[int index]` | The entry at a position, oldest first; setting replaces it in place |
| Count | How many entries the ledger holds, filtered rows included |
| IsBound | Whether `DataSource` owns the ledger; while true every write throws `InvalidOperationException` |
| IsReadOnly | Same as `IsBound`, for callers that only see `ICollection<T>` |
| `Add(FluentLogEntry)` | Appends one entry, numbering and tail following handled by the view |
| `AddRange(IEnumerable<FluentLogEntry>)` | Appends a batch, renumbering once and repainting once |
| `Insert(int, FluentLogEntry)` | Inserts in the middle; later entries are renumbered |
| `Remove` / `RemoveAt` / `Clear` | Takes entries out; `Clear` resets the counters like the view's own `Clear()` |
| `Contains` / `IndexOf` / `CopyTo` / enumeration | Answer in ledger order |

A null entry throws `ArgumentException`. Writes while bound fail with the same wording the native list controls use: `Entries collection cannot be modified when the DataSource property is set.`

## FluentLogLevelColor

The colours one severity is drawn with, overriding the theme tokens it would otherwise read: `Foreground` is the ink of the row, `Bar` is the colour bar at its head. A field left as `Color.Empty` keeps following the palette, so pinning `Warn` does not freeze the other levels against the current theme. All three properties implement `INotifyPropertyChanged`, so a shade chosen in the editor changes the affected rows while the reader is still picking it.

| Member | Type | Description |
| --- | --- | --- |
| Level | FluentLogLevel | Which severity these colours belong to |
| Foreground | Color | Ink of the text; `Color.Empty` follows the theme |
| Bar | Color | Colour of the row bar; `Color.Empty` follows the theme |
| PropertyChanged | event | Raised when the severity or either colour changes |

Three constructors: parameterless (for `Info`), `FluentLogLevelColor(FluentLogLevel level)` and `FluentLogLevelColor(FluentLogLevel level, Color foreground, Color bar)`; the last one is the shape generated code carries. `ToString()` yields the level name.

## FluentLogLevelColorCollection

The type of `FluentLogView.LevelColors` and `FluentConsole.LevelColors`: an override table with at most one row per severity - adding an override for a level that already has one replaces it, which keeps the editor from offering two answers to the same question.

| Member | Description |
| --- | --- |
| `this[FluentLogLevel level]` | The override configured for a severity, or null when that level follows the palette |
| `this[int index]` | The row at a position in insertion order |
| Count / IsReadOnly | How many rows; the collection itself is always writable |
| `Add(FluentLogLevelColor)` | Adds an override; the one already configured for that level is replaced |
| `Add(FluentLogLevel)` | Gets or creates the override of one severity and returns it, so a caller can fill in the colours |
| `Insert(int, FluentLogLevelColor)` | Inserts a row at a position |
| `Remove(FluentLogLevelColor)` / `Remove(FluentLogLevel)` / `RemoveAt` / `Clear` | Takes overrides away; those severities follow the theme again |
| `Contains` / `IndexOf` / `CopyTo` / enumeration | Answer in insertion order |

A colour changed inside a row takes effect at once: the ledger reads its ink from the current overrides and repaints, the console replays its document - because the console bakes colour into the rich text, and without a replay the old ink stays.

## FluentLogView

The log ledger: a virtualised, entirely self-drawn list of entries. Every row carries four parts - level colour bar, timestamp, source, message - aligned on a monospace character grid; even after filtering only the visible rows are composed, tail following is read from the real scroll position, selection reaches down to the character and a copy yields exactly the text the reader highlighted. Default size 560x300, monospaced 9 pt, IBeam cursor, minimum 160x60; default property `MaxEntries`, default event `EntryActivated`.

Entries live in a ring, so the control holds `MaxEntries` of them however long the process runs. Calls to the append family from a background thread marshal themselves onto the UI thread and coalesce, so the host neither has to Invoke nor pays one invalidation per line.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Entries | FluentLogEntryCollection | read-only collection | The ledger itself, oldest first. `Add`/`Insert`/`Remove`/`Clear` travel the same path as the append family, with the same numbering, ceiling and filtering; streaming appends still belong to the append family, which touches only the rows that changed. The designer edits it through the collection editor behind the smart tag |
| DataSource | object | null | The binding path: hand it the host's own collection - an array, a `List`, a `BindingSource` or an ObservableCollection all work. Assigning takes over whatever it holds now, and when the collection notifies of changes every later change is re-read and re-filtered without another word from the host. Setting it back to null releases the source and leaves the ledger empty, because those entries belong to the caller. A value that is not a FluentLogEntry throws `ArgumentException` and leaves the ledger exactly as it stood |
| LevelColors | FluentLogLevelColorCollection | read-only collection | Per-severity overrides of the row bar and the ink; a colour left unset keeps following the theme. The smart tag opens the editor in the designer |
| MaxEntries | int | 5000 | Ring ceiling, values below 1 are treated as 1; the oldest entry is dropped on overflow |
| TrimmedCount | int | 0 | Read-only. Entries the ceiling has dropped since the ring filled or the ledger was cleared |
| PendingCount | int | 0 | Read-only. Entries that arrived while the view was off the bottom, which is the number on the unread badge |
| VisibleEntryCount | int | 0 | Read-only. Entries currently listed after filtering |
| RowCount | int | 0 | Read-only. Rows currently listed after filtering and expansion; multi-line messages and open stacks count as rows |
| IsAutoScroll | bool | true | Whether the view bites the newest entry. Scrolling up releases the follow and the badge starts counting; returning to the bottom re-engages it. The decision comes from the real scroll position, not a guess. Setting true also scrolls to the newest |
| VisibleLevels | FluentLogLevels | All | Which levels are listed; the others are filtered out but stay in the ledger |
| SearchText | string | "" | Case-insensitive substring an entry must hit to be listed; an empty string lists everything |
| SearchIn | FluentLogSearchIn | All | Fields SearchText is compared against: message, source, or both |
| ShowTimestamp | bool | true | Whether the timestamp column is painted |
| TimestampFormat | string | "HH:mm:ss" | DateTime format string for the timestamp column |
| ShowLevelTags | bool | true | Whether a `[LEVEL]` tag is painted between source and message |
| ShowSource | bool | true | Whether the source column is painted |
| SourceChars | int | 12 | Character width of the source column; longer names are truncated with an ellipsis |
| ShowToolbar | bool | true | Whether the strip above the rows is shown: filter box, level multi-select, follow switch, copy, clear, export and the count |
| NewEntriesFormat | string | "{0} new" | Format for the unread badge, where {0} is how many lines were missed; an empty string behaves like "{0}" |
| SelectedText | string | read-only | Text of the highlighted range, rows separated as they look on screen; fold markers never reach the clipboard |
| HasSelection | bool | read-only | Whether a non-empty highlight exists |
| ActiveEntry | FluentLogEntry | read-only | The entry the current row is anchored to; null when the ledger is empty |
| FilterHint | string | follows the UI language | Caption inside the toolbar's filter box; unset it reads English or Chinese according to the UI culture |
| LevelsHint | string | follows the UI language | Caption inside the level picker |
| FollowOnText | string | follows the UI language | Caption of the follow switch while it keeps the newest entry on screen |
| FollowOffText | string | follows the UI language | Caption of the follow switch while the tail is released |
| CopyText | string | follows the UI language | Caption of the copy button |
| ClearText | string | follows the UI language | Caption of the clear button |
| ExportText | string | follows the UI language | Caption of the export button |

### Events

| Event | Description |
| --- | --- |
| SelectionChanged | Raised when the highlighted range changes, including when it is cleared |
| EntryActivated | Raised when a double-click or Enter activates the entry under the pointer or the focus, carrying it; the host can jump to source from here |
| EntryAdded | Raised every time an entry enters the ledger, carrying that entry |
| EntriesTrimmed | Raised when the ceiling drops entries |

`SelectionChanged` and `EntriesTrimmed` use a plain `EventHandler`; `EntryActivated` and `EntryAdded` use `FluentLogEntryEventArgs`, whose single member `Entry` (FluentLogEntry) is the entry the event is about and may be null when the ledger is empty.

### Methods

| Method | Description |
| --- | --- |
| `Trace/Debug/Info/Warn/Error/Fatal(string message)` | Appends one entry at the given level with an empty source |
| `Trace/Debug/Info/Warn/Error/Fatal(string message, string source)` | Appends one entry at the given level and stamps its source |
| `Append(string message, FluentLogLevel level, string source)` | Appends one record with an explicit level and source |
| `Append(string message, string source, Exception exception)` | Appends an error and attaches the exception's ToString as its stack, folded behind the type name by default |
| `Append(FluentLogEntry entry)` | Appends a ready-made entry |
| `AppendLines(IEnumerable<FluentLogEntry> entries)` | Appends many entries at once with a single repaint |
| `AppendLines(IEnumerable<string> messages, FluentLogLevel level)` | Appends many messages at the same level with a single repaint |
| `AsTextWriter()` | Returns a TextWriter you can hand to `Console.SetOut` or `process.StandardOutput`; splits on `\n` and holds a half line until its other half arrives |
| `AsTextWriter(string source, FluentLogLevel level)` | Same, but stamps every line with a source and a default level |
| `AsTraceListener()` | Returns a `System.Diagnostics.TraceListener` attached to this ledger |
| `Clear()` | Empties the ledger and resets the counters |
| `RefreshEntries()` | Recomposes every listed row. Rows carry copies of the entries, so changing the message, level, source or expansion of an entry already in the ledger needs this call; for expansion alone, SetExpanded is cheaper |
| `ScrollToEnd()` | Scrolls to the newest entry and restores following |
| `ScrollToEntry(FluentLogEntry entry)` | Scrolls the first row of an entry into the viewport and makes it active; scrolls only, leaves the selection alone |
| `SetExpanded(FluentLogEntry entry, bool expanded)` | Opens or folds an entry's stack and repaints the affected rows |
| `ClearSelection()` / `SelectAll()` | Clears the highlight / highlights every listed row (same as Ctrl+A) |
| `CopySelected()` | Copies the highlighted text; returns false when there is no selection. Also returns false when another process holds the clipboard, in which case the highlight stays so the reader can retry |
| `CopyAll()` | Copies the whole listed view: each row carries the columns as laid out on screen (timestamp, source, tag, message with their gaps), rows separated by newlines; the filter applies, so this is what the reader sees rather than the whole ledger |
| `ExportTo(string path)` | Writes the listed entries as four tab-separated columns (timestamp down to the millisecond, level name, source, message flattened to one line) with stacks indented under their entry; the file is UTF-8 with a BOM; the filter applies as well |

### Example

```csharp
var log = new FluentLogView { Size = new Size(620, 230) };
log.Info("worker started", "host");
log.Warn("queue depth above 40", "scheduler");
log.Append("checkout rejected", FluentLogLevel.Error, "gateway");
log.Append(new FluentLogEntry("the file handle was already closed", FluentLogLevel.Fatal, "io")
{
    ExceptionText = "System.IO.IOException: the handle is invalid\n   at Stream.Read()\n   at Worker.Pump()",
    Timestamp = DateTime.Now
});
log.Debug("cache miss for key WO-2481", "cache");

var state = new FluentLabel { Text = "Double-click a row to activate it", AutoSize = true };
log.EntryActivated += (s, e) =>
    state.Text = e.Entry == null ? "Double-click a row" : e.Entry.Level + " · " + e.Entry.Message;

// 50 lines in one go, a single repaint; safe from a background thread too
var feed = new FluentButton { Text = "Feed 50 lines", Size = new Size(140, 30) };
feed.Click += (s, e) =>
{
    for (int i = 0; i < 50; i++)
    {
        log.Info("generated line " + i, "producer");
    }
};

// Bind the host's own collection: collection edits flow into the view by themselves
log.DataSource = viewModel.entries;   // ObservableCollection<FluentLogEntry>

// Or write the ledger directly - the same path the append family takes
log.Entries.Add(new FluentLogEntry("restored from disk", FluentLogLevel.Info, "store"));
log.Entries.AddRange(viewModel.backup);

// Only the warnings turn amber; the other levels keep following the theme
log.LevelColors.Add(new FluentLogLevelColor(FluentLogLevel.Warn,
    Color.FromArgb(0x9D, 0x5D, 0x00), Color.FromArgb(0x9D, 0x5D, 0x00)));

// Only errors and fatal, and the message must contain timeout
log.VisibleLevels = FluentLogLevels.Error | FluentLogLevels.Fatal;
log.SearchIn = FluentLogSearchIn.Message;
log.SearchText = "timeout";
```

### Designer

Selecting the control reveals its smart tag, which offers these items (the labels follow the interface language; the English keys are used below):

| Item | Description |
| --- | --- |
| Use Data Bound Entries | Switches between the host's collection and entries the ledger owns. Ticked, the tag shows Choose Data Source; unticked, it shows Edit Entries... again |
| Choose Data Source | While bound, picks the source from the collections on the form, which writes `DataSource` |
| Edit Entries... | Opens the entry collection editor |
| Edit Level Colours... | Opens the per-severity colour collection editor |
| Show Toolbar / Follow the Tail | Write `ShowToolbar` and `IsAutoScroll` directly |

Both editors are the same Fluent-styled, self-drawn dialog: the left side lists the rows the collection holds, a row of buttons along its bottom (Add, Delete, Colour...) and a categorized settings pane on the right, which edits whichever row is selected. The entry editor labels its rows with `FluentLogEntry.ToString()`; Add hands over one empty record built by the parameterless constructor, which becomes a ledger row as soon as it is filled in, and Delete works on the selected row. The colour editor has the same shape with one row per severity, where `Foreground` and `Bar` can be typed into the settings pane or chosen with the Colour... button, which opens the native colour dialog for the colour setting selected there - pressing it while a non-colour property is selected does nothing, and the entry editor leaves the button out altogether because none of its rows carries a colour.

Edits reach the control while the dialog is still open: the dialog temporarily listens to `PropertyChanged` on the rows and unsubscribes when it closes, the ledger through `RefreshEntries()` and the console through a document replay, so a row changes colour while the shade is still being picked. Cancel undoes everything: opening the dialog records every row together with all of its writable property values, and restoring puts those values back, including rows added or removed in the meantime. The dialog is shown through the designer's editor service and disappears with the host.

While a data source owns the ledger the entry editor refuses to open at all, and writes to `Entries` throw, exactly as with the native list controls. As for generated code: both `Entries` and `LevelColors` serialize as content, so the designer writes one `Add` per row rather than replacing the collection object; `Entries` only reaches the code when the ledger is non-empty and unbound, and `LevelColors` only when overrides were actually configured. The seven caption properties are localizable, so one entry per language in a .resx is enough.

### Notes

- Rows are addressed by sequence: every entry carries an internal sequence number, and multi-line messages plus open stacks are laid out as one ordered row table keyed by `sequence + row index within the entry`. Selection endpoints, expansion state, filtering and ring trimming all resolve with a binary search on that table, so appending one row never means rebuilding the table.
- Monospace character grid: the cell width is measured from the character `M` and the row height is the larger of the text height plus padding and 17 DIP. Rows of pure ASCII are flagged as grid rows, so character-to-pixel is a direct conversion; rows containing wide characters are recorded with measured widths, and horizontal scrolling and selection stay exact there too.
- The fold marker `>>` sits right after the message. When the row is wider than the viewport the marker shrinks to an arrow and pins itself to the right edge (on a patch of the row's own background) and remains clickable, while scrolling sideways still reveals the full type name. Once open, the marker becomes `<<` and the same click spot folds it back.
- The toolbar gives way by importance: when width runs short the follow switch goes first, then the level multi-select, then the clear button; the filter box and the commands that move text out of the control - copy and export - stay. The selection summary of the level multi-select reads as "first level +N" rather than truncating the name into `TRA...`.
- The unread badge only appears in the lower-right corner while the view is off the follow, and clears as soon as the bottom is reached; `PendingCount` reports the same number.
- A folded stack takes part in neither the selection nor a copy: the marker at the end of a row belongs to the interaction, not to the log text.
- Copying and exporting read the listed view, so filtered-out content never leaves quietly; for the whole ledger walk `Entries` yourself.
- The control is a self-drawn surface with the Document accessibility role and announces itself as read-only plus selectable; it takes Tab focus, arrow keys together with PageUp/PageDown/Home/End move the active entry (holding Shift extends the selection), Left/Right scroll horizontally by 32 DIP, Enter activates, Escape clears the selection, Ctrl+A selects all and Ctrl+C copies the selection.
- The focus mark sits on the active row, drawn the way the list and the tree draw it: nothing rings the whole control, so the toolbar is never framed into the selection. The ring starts after the severity bar, which keeps the bar readable. An unfocused ledger marks that row with a quiet band; a focused one swaps it for the cue ring, which is drawn only while the framework reports focus cues. A row scrolled out of view gets no ring rather than a ring pointing at nothing.
- Toolbar captions read their default from the UI culture: a Chinese interface shows the filter, level, follow, paused, copy, clear and export captions in Chinese, every other culture in English. A caption the host named itself wins and survives a culture change; only captions that were set by hand reach generated code.
- Level colours change only the ink and the bar that are drawn, never the entry itself: `Level` still decides filtering, the unread badge and an export, and clearing the overrides hands every severity back to the theme tokens.

## FluentConsole

The streaming output window: process output, unstructured logs, build consoles. Lines are coloured by level as they arrive and the pane honours ANSI colour carried by the text itself. It derives from `FluentRichTextBox` and is read-only on construction, with URL detection off, word wrap off, monospaced 9 pt and a default size of 560x260; default property `MaxLines`, default event `LineWritten`; editing and selection properties come from the base class.

The cost, stated plainly: every character lands in one document, which is comfortable for a few thousand lines and heavy at a hundred thousand. If you need "keep twenty thousand records, filter by level, copy a selection", use `FluentLogView` - it composes only the rows you can see.

### FluentAnsiRendering

| Member | Description |
| --- | --- |
| Off | Prints escape characters verbatim as ordinary text |
| Strip | Removes escape sequences and keeps the console's own level colours |
| Parse | Colours according to the sequences (default) |

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IsAutoScroll | bool | true | Whether the newest line stays on screen. Scrolling up releases it, reaching the bottom re-engages it |
| MaxLines | int | 2000 | Line ceiling; above it lines are cut off the head in batches. 0 keeps everything |
| ShowTimestamp | bool | false | Prefixes every line with a timestamp |
| TimestampFormat | string | "HH:mm:ss" | Timestamp format string |
| AnsiRendering | FluentAnsiRendering | Parse | How ANSI escape sequences are treated |
| Level | FluentLogLevel | Info | Which level colours output that carries none |
| AutoDetectLevel | bool | false | Reads the level from the first word of a line so output that already says INFO/WARN/ERROR/EXCEPTION does not have to be re-stated |
| LevelColors | FluentLogLevelColorCollection | read-only collection | Per-severity overrides of the ink the window writes with; a colour left unset keeps following the theme. Changing an override replays the window, so lines already written recolour too |
| LineCount | int | read-only | Lines currently held, including an unfinished last line |

### Events

| Event | Description |
| --- | --- |
| LineWritten | Raised once per completed line, carrying the line text with escape sequences removed and the level it was resolved to |

`FluentConsoleLineEventArgs` has two read-only members: `Text` (string) and `Level` (FluentLogLevel).

### Methods

| Method | Description |
| --- | --- |
| `Write(string text)` | Appends text; the newlines inside it close lines and the part without one stays on the current line to be continued |
| `Write(string text, FluentLogLevel level)` | Appends at an explicit level, split into lines at newlines |
| `WriteLine(string text)` / `WriteLine(FluentLogLevel level, string text)` | Appends one line |
| `Newline()` | Closes the currently unfinished line, for starting a fresh line after a streaming prompt |
| `ScrollToEnd()` | Scrolls to the newest line |
| `Clear()` | Empties the window and the counters |
| `CopyAll()` | Copies everything the window currently holds |
| `AsTextWriter()` | Returns a TextWriter you can hand to `Console.SetOut` or `process.StandardOutput`; a line that never got its newline still shows up |
| `AsTraceListener()` | Returns a `System.Diagnostics.TraceListener` attached to this window |

### Example

```csharp
var console = new FluentConsole { Size = new Size(620, 180) };
console.Write("build started\n", FluentLogLevel.Info);
console.Write("\x1b[32m  restored 4 projects\x1b[0m in 1.4s\n");
console.Write("\x1b[38;5;208m  warning CS0618: obsolete member\x1b[0m\n");
console.Write("\x1b[1;31m  error CS1002: } expected\x1b[0m\n");
console.WriteLine(FluentLogLevel.Info, "exit code 1");

var count = new FluentLabel { Text = "Lines: " + console.LineCount, AutoSize = true };
console.LineWritten += (s, e) => count.Text = "Lines: " + console.LineCount;

// Take over a process directly
var proc = Process.Start(psi);
proc.OutputDataReceived += (s, e) => { if (e.Data != null) console.WriteLine(e.Data); };
proc.BeginOutputReadLine();

// Or take over Console
Console.SetOut(console.AsTextWriter());
```

### Designer

The window's smart tag carries one item less than the ledger's, because there is nothing to bind: Show Timestamp, ANSI Handling, Follow the Tail, and Edit Level Colours... which opens the same per-severity colour collection editor. The three switches write `ShowTimestamp`, `AnsiRendering` and `IsAutoScroll` respectively, and each change replays the window so the effect is visible immediately.

Generated code carries only what was actually changed: `LevelColors` serializes as content, one line per override as `fluentConsole1.LevelColors.Add(new FluentLogLevelColor(FluentLogLevel.Error, Color.FromArgb(...), Color.FromArgb(...)))`, and an empty override table never appears in `.Designer.cs`.

### Notes

- ANSI covers SGR basic 16 colours (foreground 30-37, background 40-47, bright 90-97 and 100-107), the 6x6x6 cube and grey ramp of `38;5;n`/`48;5;n` (232-255 start at 8 and step by 10; an out-of-range index wraps modulo 16), `38;2;r;g;b`/`48;2;r;g;b` truecolour, `1`/`22` for bold, `39`/`49` to reset the foreground/background and `0` to reset everything. A parameter that will not parse is read as 0. OSC sequences (`ESC ]` up to a BEL or `ESC \`) are swallowed whole, a bare `ESC X` pair is swallowed and `\r` is dropped - a progress line does not pile control characters across the screen. Unknown sequences are swallowed the same way, so nothing lands as a tofu box.
- When the text carries no escape at all this path costs nothing: the parser yields a single unstyled segment and the colour still comes from the level ink.
- A background is baked into the document only when ANSI actually asks for one; lines without a background colour carry none and follow the pane - hovering, focus and theme changes never leave an old panel colour sitting under the text.
- Colours are written into the document rather than looked up at paint time, so a theme change replays the whole window: levels and colours are recomputed from the records as they arrived (escapes included), timestamps keep the moment of the original line and `LineWritten` does not fire again during the replay. Lines the ceiling cut are removed from the records too, so the replay cannot resurrect them.
- Head trimming runs in batches: cutting one line per arrival would keep shuffling the whole document, so the overflow accumulates and one pass removes it (at least 16 lines, or one eighth of the ceiling, whichever is larger).
- Calls to the Write family from a background thread marshal themselves onto the UI thread; while the control has no handle yet, early text is parked in an internal buffer and written when the pane first appears, so the first line of a startup sequence is not lost.
- `ScrollToEnd()` goes through `RichTextBox.ScrollToCaret()`, and the rich edit on .NET Framework answers `E_FAIL` with a `COMException` while its document is still being laid out. Scrolling is cosmetic and the next write scrolls again, so that failure is swallowed where it happens - a view that refused to scroll should not drag the host into an unhandled exception.
- With `MaxLines` set to 0 everything is kept, and the editing cost of a long document becomes the host's own.

## Three ways to feed the log

All three routes come with no external package and can be mixed freely.

### One: the public API and a collection

The controls never go and read an external source. Either call `Info/Warn/Error/Fatal/Debug/Trace`, `Append` or `AppendLines` directly, add to `FluentLogView.Entries` yourself, or hand your own collection to `FluentLogView.DataSource` - when it implements `INotifyCollectionChanged`, later changes flow into the view and get re-filtered by themselves, and `Entries` turns read-only while the source is set. Pair it with `EntryAdded` to write a file or refresh a status bar as each entry lands.

### Two: FluentLogTextWriter

What `AsTextWriter()` returns, meant for `Console.SetOut(...)` or `process.StandardOutput`.

| Member | Description |
| --- | --- |
| Encoding | Reports UTF-8 always |
| Level | Level for lines that declare none |
| AutoDetectLevel | Whether the level is read from the first word of the line |
| Source | Source stamped on every line, for the view that has a source column |
| `Write(string)` / `Write(char)` / `WriteLine()` / `WriteLine(string)` | Deliver the stream split at `\n`; a half line is held in the buffer until its other half |
| `Flush()` | Hands over a line that never got a newline - this is what makes a prompt appear |

Level detection skips leading brackets, dashes and spaces, so `[ERROR]`, `- Error -` and `WARN disk is almost full` all land correctly; anything unrecognised falls back to the configured level.

### Three: FluentLogTraceListener

A direct subclass of `System.Diagnostics.TraceListener`, available from `net46` up with no extension package. The three constructors take a `FluentLogView`, a `FluentConsole`, or an `Action<string, FluentLogLevel>` callback; the public properties are `Level`, `AutoDetectLevel` and `Source`.

`TraceEvent`, `TraceData` (single and array) and `Fail` are all overridden, so structured calls such as `Trace.TraceWarning(...)` and `Trace.TraceError(...)` keep the severity they declare instead of losing it in a format string. `TraceEventType` maps to levels as `Critical` to Fatal, `Error` to Error, `Warning` to Warn, `Information` to Info, `Verbose` to Debug and anything else to Trace; plain `Write`/`WriteLine` calls, which carry no event type, still go through `Level` and `AutoDetectLevel`; `Fail` records an assertion failure as Error, joining the detail text with ` | ` when there is one.

```csharp
var view = new FluentLogView();
var listener = new FluentLogTraceListener(view) { AutoDetectLevel = true };
Trace.Listeners.Add(listener);
Trace.WriteLine("WARN disk is almost full");
```

### When you need Microsoft.Extensions.Logging

The library does not take that package: once it is referenced, the dependency trees of all nine target frameworks from `net46` to `net10.0-windows` are polluted by it. If you really need it, an adapter in the host project is enough - it only depends on the control library you already reference:

```csharp
internal sealed class WinformUiLogger : ILogger
{
    private readonly FluentLogView _view;
    private readonly string _category;

    public WinformUiLogger(FluentLogView view, string category) { _view = view; _category = category; }
    public IDisposable BeginScope<TState>(TState state) => null;
    public bool IsEnabled(LogLevel level) => true;

    public void Log<TState>(LogLevel level, EventId id, TState state, Exception error,
        Func<TState, Exception, string> formatter)
    {
        if (!IsEnabled(level)) return;
        var severity = level <= LogLevel.Warning ? FluentLogLevel.Info : FluentLogLevel.Error;
        if (level == LogLevel.Warning) severity = FluentLogLevel.Warn;
        if (level == LogLevel.Debug || level == LogLevel.Trace) severity = FluentLogLevel.Debug;
        _view.Append(formatter(state, error), severity, _category);
        if (error != null) _view.Append(string.Empty, _category, error);
    }
}

internal sealed class WinformUiLoggerProvider : ILoggerProvider
{
    private readonly FluentLogView _view;
    public WinformUiLoggerProvider(FluentLogView view) { _view = view; }
    public ILogger CreateLogger(string category) => new WinformUiLogger(_view, category);
    public void Dispose() { }
}

// Registration: logging.AddProvider(new WinformUiLoggerProvider(logView));
```

## Ledger or window

| Need | Which one |
| --- | --- |
| Structured records with level, source and timestamp in aligned columns | FluentLogView |
| Process output, build logs, unstructured character streams | FluentConsole |
| Filter by level and keyword while scrolling stays smooth | FluentLogView |
| Honour ANSI colour | FluentConsole |
| Run for hours without growing, keep twenty thousand entries | FluentLogView (MaxEntries) |
| A few thousand lines, and you mainly want what just printed | FluentConsole (MaxLines) |
| Fold an exception stack behind the row and open it on demand | FluentLogView (ExceptionText) |
| Select a span of characters, or export a table | FluentLogView |
| `Console.SetOut` directly, or redirect StandardOutput | Both work; the window is less effort |

In one line: `FluentLogView` is the ledger - it keeps everything and lets you look it up; `FluentConsole` is the window - it shows what just happened clearly. Both offer `AsTextWriter()` and `AsTraceListener()`, so the same output can feed them side by side.


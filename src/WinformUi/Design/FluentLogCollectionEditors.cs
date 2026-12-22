using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Globalization;
using System.Windows.Forms;
using WinformUi.Controls;
using WinformUi.Theming;
#if NETFRAMEWORK
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
#endif

namespace WinformUi.Design
{
    /// <summary>
    /// Opens a typed collection the way the native controls do: a modal editor with the items on one side
    /// and their settings on the other. The dialog edits the live objects, so the control repaints while
    /// the reader is still choosing, and the values are written back when it is cancelled.
    /// </summary>
    public abstract class FluentCollectionEditor : UITypeEditor
    {
        /// <summary>The collection is changed through a dialog, not painted into the grid cell.</summary>
        public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
        {
            return UITypeEditorEditStyle.Modal;
        }

        /// <summary>
        /// Shows the editor. The collection object itself is what the property keeps, so the designer
        /// writes the items as calls against it rather than replacing it.
        /// </summary>
        public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            IList list = value as IList;
            if (list == null || !CanEdit(list))
            {
                return value;
            }

            List<CapturedRow> history = Capture(list);
            if (context != null)
            {
                context.OnComponentChanging();
            }

            object owner = context != null ? context.Instance : null;
            var dialog = new FluentCollectionEditorDialog(
                list, new Func<object>(CreateItem), Caption(), ItemType, new Action(delegate { RefreshOwner(owner); }));
            DialogResult result;
            try
            {
                result = Show(context, provider, dialog);
            }
            finally
            {
                dialog.Dispose();
            }

            if (result != DialogResult.OK)
            {
                Restore(list, history);
            }

            if (context != null)
            {
                context.OnComponentChanged();
            }

            return list;
        }

        /// <summary>The type a new row is built as, which is what the settings pane reflects.</summary>
        protected abstract Type ItemType { get; }

        /// <summary>Window title, already in the language the interface is running in.</summary>
        protected abstract string Caption();

        /// <summary>Builds the row the add button hands over.</summary>
        protected abstract object CreateItem();

        /// <summary>False when something else owns the collection and the dialog would only be refused.</summary>
        protected virtual bool CanEdit(IList list)
        {
            return true;
        }

        /// <summary>
        /// Asks the control whose collection is open to show what was just changed in the settings pane.
        /// The dialog edits the live objects, so without this the reader sees nothing until the row is
        /// added or removed.
        /// </summary>
        protected virtual void RefreshOwner(object owner)
        {
            Control control = owner as Control;
            if (control != null)
            {
                control.Invalidate();
            }
        }

        /// <summary>
        /// The values every writable property held when the dialog opened, kept so cancelling puts the
        /// collection back exactly as it was, including the rows that were added or removed meanwhile.
        /// </summary>
        private static List<CapturedRow> Capture(IList list)
        {
            var history = new List<CapturedRow>();
            for (int i = 0; i < list.Count; i++)
            {
                object item = list[i];
                PropertyDescriptorCollection properties = EditableProperties(item);
                var values = new object[properties.Count];
                for (int p = 0; p < properties.Count; p++)
                {
                    try
                    {
                        values[p] = properties[p].GetValue(item);
                    }
                    catch (Exception)
                    {
                        values[p] = null;
                    }
                }

                history.Add(new CapturedRow(item, properties, values));
            }

            return history;
        }

        private static PropertyDescriptorCollection EditableProperties(object item)
        {
            if (item == null)
            {
                return new PropertyDescriptorCollection(new PropertyDescriptor[0]);
            }

            PropertyDescriptorCollection all = TypeDescriptor.GetProperties(item);
            var writable = new List<PropertyDescriptor>();
            for (int i = 0; i < all.Count; i++)
            {
                if (!all[i].IsReadOnly)
                {
                    writable.Add(all[i]);
                }
            }

            return new PropertyDescriptorCollection(writable.ToArray());
        }

        private static void Restore(IList list, List<CapturedRow> history)
        {
            list.Clear();
            for (int i = 0; i < history.Count; i++)
            {
                CapturedRow row = history[i];
                if (!list.Contains(row.Item))
                {
                    list.Add(row.Item);
                }

                for (int p = 0; p < row.Properties.Count; p++)
                {
                    try
                    {
                        row.Properties[p].SetValue(row.Item, row.Values[p]);
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }

        /// <summary>One row as it stood before the dialog opened: the object, its writable settings and their values.</summary>
        private sealed class CapturedRow
        {
            public CapturedRow(object item, PropertyDescriptorCollection properties, object[] values)
            {
                Item = item;
                Properties = properties;
                Values = values;
            }

            public object Item { get; private set; }

            public PropertyDescriptorCollection Properties { get; private set; }

            public object[] Values { get; private set; }
        }

        private static DialogResult Show(ITypeDescriptorContext context, IServiceProvider provider, Form dialog)
        {
#if NETFRAMEWORK
            if (provider != null)
            {
                var service = provider.GetService(typeof(IWindowsFormsEditorService)) as IWindowsFormsEditorService;
                if (service != null)
                {
                    return service.ShowDialog(dialog);
                }
            }
#endif
            Control owner = context != null ? context.Instance as Control : null;
            Form host = owner != null ? owner.FindForm() : null;
            if (host == null)
            {
                host = Form.ActiveForm;
            }

            if (host != null && host != dialog)
            {
                dialog.StartPosition = FormStartPosition.CenterParent;
                return dialog.ShowDialog(host);
            }

            dialog.StartPosition = FormStartPosition.CenterScreen;
            return dialog.ShowDialog();
        }
    }

    /// <summary>Edits the ledger of a <see cref="FluentLogView"/>.</summary>
    public sealed class FluentLogEntryCollectionEditor : FluentCollectionEditor
    {
        /// <summary>The entry type the settings pane reflects.</summary>
        protected override Type ItemType
        {
            get { return typeof(FluentLogEntry); }
        }

        /// <summary>Title of the ledger editor.</summary>
        protected override string Caption()
        {
            return FluentDesignSupport.Text("Edit Log Entries", "编辑日志条目");
        }

        /// <summary>A new entry is an information line waiting for its message.</summary>
        protected override object CreateItem()
        {
            return new FluentLogEntry();
        }

        /// <summary>The rows are composed from the entries, so an edited message needs a rebuild.</summary>
        protected override void RefreshOwner(object owner)
        {
            FluentLogView view = owner as FluentLogView;
            if (view != null)
            {
                view.RefreshEntries();
                return;
            }

            base.RefreshOwner(owner);
        }

        /// <summary>A bound ledger belongs to the caller's collection, so there is nothing to edit here.</summary>
        protected override bool CanEdit(IList list)
        {
            FluentLogEntryCollection entries = list as FluentLogEntryCollection;
            return entries == null || !entries.IsBound;
        }
    }

    /// <summary>Edits the per-severity colour overrides of a log control.</summary>
    public sealed class FluentLogLevelColorCollectionEditor : FluentCollectionEditor
    {
        /// <summary>The override type the settings pane reflects.</summary>
        protected override Type ItemType
        {
            get { return typeof(FluentLogLevelColor); }
        }

        /// <summary>Title of the colour editor.</summary>
        protected override string Caption()
        {
            return FluentDesignSupport.Text("Level Colours", "级别配色");
        }

        /// <summary>A new row takes the first severity nobody has configured yet.</summary>
        protected override object CreateItem()
        {
            return new FluentLogLevelColor(FluentLogLevel.Info);
        }
    }

    /// <summary>
    /// The editor dialog itself: the rows on the left, their settings on the right, and the commands under
    /// the rows. It is a plain window rather than one of the library's forms because the designer owns the
    /// frame, but it follows the active theme like every other control in here.
    /// </summary>
    internal sealed class FluentCollectionEditorDialog : Form
    {
        private readonly IList _list;
        private SplitContainer _split;
        private readonly Func<object> _factory;
        private readonly Type _itemType;
        private FluentListBox _rows;
        private FluentPropertyGrid _grid;
        private FluentButton _add;
        private FluentButton _remove;
        private FluentButton _pick;
        private FluentButton _ok;
        private FluentButton _cancel;
        private readonly Action _onChanged;
        private readonly List<INotifyPropertyChanged> _watched = new List<INotifyPropertyChanged>();
        private bool _loading;

        public FluentCollectionEditorDialog(IList list, Func<object> factory, string caption, Type itemType, Action onChanged)
        {
            _list = list;
            _factory = factory;
            _itemType = itemType;
            _onChanged = onChanged;
            Text = caption;
            SuspendLayout();
            ClientSize = new Size(660, 420);
            MinimumSize = new Size(520, 300);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            HelpButton = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = FluentTypography.Body;
            BuildChildren();
            _pick.Visible = OffersColourPicker(itemType);
            ApplyPalette();
            ResumeLayout(true);
            new ThemeSubscription(this, new Action(ApplyPaletteAndReload));
            PlaceSplitter();
            ReloadRows(-1);
        }

        /// <summary>
        /// The picker writes into a colour setting, so a row type without one gets a dialog with no button
        /// that would only ever sit there doing nothing.
        /// </summary>
        private static bool OffersColourPicker(Type itemType)
        {
            if (itemType == null)
            {
                return false;
            }

            PropertyDescriptorCollection all = TypeDescriptor.GetProperties(itemType);
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].PropertyType == typeof(Color) && !all[i].IsReadOnly)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The divider and the room each side keeps are applied once the window has been measured. While the
        /// layout is still suspended the panel is zero wide, and the values are refused.
        /// </summary>
        private void PlaceSplitter()
        {
            _split.Panel1MinSize = 160;
            _split.Panel2MinSize = 220;
            _split.SplitterDistance = 244;
        }

        /// <summary>The row listeners belong to this dialog, so they go with it.</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Release();
            }

            base.Dispose(disposing);
        }

        /// <summary>
        /// Listens to the rows while the dialog is open so an edit in the settings pane reaches the control
        /// immediately. The subscriptions belong to the dialog and go away with it, which keeps a ledger of
        /// thousands of entries free of handlers once the editor is closed.
        /// </summary>
        private void WatchRows()
        {
            for (int i = _watched.Count - 1; i >= 0; i--)
            {
                if (!_list.Contains(_watched[i]))
                {
                    Release(_watched[i]);
                    _watched.RemoveAt(i);
                }
            }

            for (int i = 0; i < _list.Count; i++)
            {
                INotifyPropertyChanged item = _list[i] as INotifyPropertyChanged;
                if (item != null && !_watched.Contains(item))
                {
                    _watched.Add(item);
                    item.PropertyChanged += OnItemChanged;
                }
            }
        }

        private void OnItemChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_onChanged != null)
            {
                _onChanged();
            }
        }

        private void Release()
        {
            for (int i = 0; i < _watched.Count; i++)
            {
                Release(_watched[i]);
            }

            _watched.Clear();
        }

        private void Release(INotifyPropertyChanged item)
        {
            item.PropertyChanged -= OnItemChanged;
        }

        private void BuildChildren()
        {
            _split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterWidth = 6,
                FixedPanel = FixedPanel.Panel1
            };

            _rows = new FluentListBox { Dock = DockStyle.Fill };
            _rows.SelectedIndexChanged += OnRowChanged;

            var commands = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 44,
                Padding = new Padding(6, 6, 6, 6),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            _add = new FluentButton { Text = FluentDesignSupport.Text("Add", "新增"), AutoSize = false, Width = 84 };
            _add.Click += OnAdd;
            _remove = new FluentButton { Text = FluentDesignSupport.Text("Delete", "删除"), AutoSize = false, Width = 84 };
            _remove.Click += OnRemove;
            _pick = new FluentButton { Text = FluentDesignSupport.Text("Colour…", "取色…"), AutoSize = false, Width = 92 };
            _pick.Click += OnPickColour;
            commands.Controls.Add(_add);
            commands.Controls.Add(_remove);
            commands.Controls.Add(_pick);

            _split.Panel1.Controls.Add(_rows);
            _split.Panel1.Controls.Add(commands);

            _grid = new FluentPropertyGrid
            {
                Dock = DockStyle.Fill,
                ShowToolbar = false,
                ShowHelp = true,
                SortMode = FluentPropertyGridSortMode.Categorized
            };

            _split.Panel2.Controls.Add(_grid);

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 48,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(8, 8, 8, 8)
            };
            _cancel = new FluentButton
            {
                Text = FluentDesignSupport.Text("Cancel", "取消"),
                DialogResult = DialogResult.Cancel,
                AutoSize = false,
                Width = 96
            };
            _cancel.Click += OnClose;
            _ok = new FluentButton
            {
                Text = FluentDesignSupport.Text("OK", "确定"),
                DialogResult = DialogResult.OK,
                AutoSize = false,
                Width = 96
            };
            _ok.Click += OnClose;
            buttons.Controls.Add(_cancel);
            buttons.Controls.Add(_ok);

            Controls.Add(_split);
            Controls.Add(buttons);
            AcceptButton = _ok;
            CancelButton = _cancel;
        }

        /// <summary>A resized window still gets its share of room on the settings side.</summary>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            PlaceSplitter();
        }

        private void ApplyPaletteAndReload()
        {
            ApplyPalette();
        }

        private void ApplyPalette()
        {
            FluentPalette p = ApplicationThemeManager.Palette;
            BackColor = p.ApplicationBackground;
            ForeColor = p.TextFillPrimary;
        }

        private void ReloadRows(int select)
        {
            _loading = true;
            _rows.Items.Clear();
            for (int i = 0; i < _list.Count; i++)
            {
                object item = _list[i];
                _rows.Items.Add(item == null ? string.Empty : Display(item));
            }

            if (select >= 0 && select < _rows.Items.Count)
            {
                _rows.SelectedIndex = select;
            }
            else if (_rows.Items.Count > 0)
            {
                _rows.SelectedIndex = 0;
            }
            else
            {
                _rows.SelectedIndex = -1;
                _grid.SelectedObject = null;
            }

            _loading = false;
            WatchRows();
            ShowSelected();
        }

        /// <summary>
        /// The row label. An entry is listed under its severity and message, an override under its
        /// severity, which is the shortest thing that still tells the two apart at a glance.
        /// </summary>
        private string Display(object item)
        {
            string text = Convert.ToString(item, CultureInfo.CurrentCulture);
            return string.IsNullOrEmpty(text) ? _itemType.Name : text;
        }

        private int SelectedIndex
        {
            get { return _rows.SelectedIndex; }
        }

        private object SelectedItem
        {
            get
            {
                int index = SelectedIndex;
                return index >= 0 && index < _list.Count ? _list[index] : null;
            }
        }

        private void OnRowChanged(object sender, EventArgs e)
        {
            if (_loading)
            {
                return;
            }

            ShowSelected();
        }

        private void ShowSelected()
        {
            object item = SelectedItem;
            _grid.SelectedObject = item;
            _grid.Reload();
            _remove.Enabled = item != null;
        }

        private void OnAdd(object sender, EventArgs e)
        {
            object item = _factory();
            if (item == null)
            {
                return;
            }

            _list.Add(item);
            ReloadRows(_list.Count - 1);
        }

        private void OnRemove(object sender, EventArgs e)
        {
            int index = SelectedIndex;
            if (index < 0 || index >= _list.Count)
            {
                return;
            }

            _list.RemoveAt(index);
            ReloadRows(index < _list.Count ? index : _list.Count - 1);
        }

        /// <summary>
        /// Writes the colour the native picker returns into whichever colour setting is selected in the
        /// table, which is how a reader picks a shade without having to know its name.
        /// </summary>
        private void OnPickColour(object sender, EventArgs e)
        {
            object item = SelectedItem;
            string name = _grid.SelectedProperty;
            if (item == null || string.IsNullOrEmpty(name))
            {
                return;
            }

            PropertyDescriptor descriptor = TypeDescriptor.GetProperties(item)[name];
            if (descriptor == null || descriptor.PropertyType != typeof(Color) || descriptor.IsReadOnly)
            {
                return;
            }

            using (var dialog = new ColorDialog())
            {
                Color current;
                try
                {
                    current = (Color)descriptor.GetValue(item);
                }
                catch (Exception)
                {
                    current = Color.Empty;
                }

                if (current != Color.Empty)
                {
                    dialog.Color = current;
                }

                dialog.FullOpen = true;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                descriptor.SetValue(item, dialog.Color);
                ShowSelected();
            }
        }

        private void OnClose(object sender, EventArgs e)
        {
            DialogResult result = DialogResult.OK;
            var button = sender as FluentButton;
            if (button != null)
            {
                result = button.DialogResult;
            }

            DialogResult = result;
            Close();
        }
    }
}

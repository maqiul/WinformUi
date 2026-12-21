using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Which side of a <see cref="FluentTransfer"/> the moved items travelled to.</summary>
    public enum TransferDirection
    {
        /// <summary>Source to target.</summary>
        Forward,

        /// <summary>Target back to source.</summary>
        Back
    }

    /// <summary>Payload of <see cref="FluentTransfer.Transferred"/>.</summary>
    public class FluentTransferEventArgs : EventArgs
    {
        public FluentTransferEventArgs(IList items, TransferDirection direction)
        {
            Items = items;
            Direction = direction;
        }

        /// <summary>The items that moved, in their new order.</summary>
        [Description("The items that moved, in their new order.")]
        public IList Items { get; private set; }

        [Description("Which list the items were moved from and which they landed in.")]
        public TransferDirection Direction { get; private set; }
    }

    /// <summary>
    /// Two-list picker with move buttons in the middle: items travel between the source and
    /// the target list, optionally several at a time.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("Transferred")]
    public class FluentTransfer : Panel
    {
        /// <summary>Two sources and the commands between them are one group, not a pane.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.Grouping);
        }

        private const int TitleHeight = 24;
        private const int ButtonColumnWidth = 44;
        private const int ColumnGap = 8;

        private readonly FluentListBox _sourceList = new FluentListBox();
        private readonly FluentListBox _targetList = new FluentListBox();
        private readonly FluentButton _moveSelected = new FluentButton();
        private readonly FluentButton _moveAll = new FluentButton();
        private readonly FluentButton _moveBackSelected = new FluentButton();
        private readonly FluentButton _moveAllBack = new FluentButton();
        // The panel paints the item counts in its own band, so an edit to either list has to
        // reach the child that draws the rows and the panel that draws the totals.
        private readonly FluentItemList _sourceItems;
        private readonly FluentItemList _targetItems;
        private ThemeSubscription _themeSubscription;
        private IList _source = null;
        private IList _target = null;
        private string _sourceTitle = "Available";
        private string _targetTitle = "Selected";
        private bool _canMultipleSelect = true;
        private bool _showAllButtons = true;

        public event EventHandler<FluentTransferEventArgs> Transferred;

        public FluentTransfer()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(520, 260);
            BackColor = Color.Transparent;
            Padding = new Padding(8);

            _sourceItems = new FluentItemList(() => { _sourceList.RefreshItems(); Invalidate(); });
            _targetItems = new FluentItemList(() => { _targetList.RefreshItems(); Invalidate(); });
            _source = _sourceItems;
            _target = _targetItems;
            _sourceList.Items = _sourceItems;
            _targetList.Items = _targetItems;

            _sourceList.MultiSelect = _canMultipleSelect;
            _targetList.MultiSelect = _canMultipleSelect;
            _sourceList.Cursor = Cursors.Default;
            _targetList.Cursor = Cursors.Default;
            Controls.Add(_sourceList);
            Controls.Add(_targetList);

            ConfigureButton(_moveSelected, SymbolRegular.ArrowRight24, () => MoveSelected(_sourceList, TransferDirection.Forward));
            ConfigureButton(_moveAll, SymbolRegular.ArrowStepOver20, () => MoveAll(_sourceList, TransferDirection.Forward));
            ConfigureButton(_moveBackSelected, SymbolRegular.ArrowLeft24, () => MoveSelected(_targetList, TransferDirection.Back));
            ConfigureButton(_moveAllBack, SymbolRegular.ArrowStepBack20, () => MoveAll(_targetList, TransferDirection.Back));
        }

        private void ConfigureButton(FluentButton button, SymbolRegular icon, Action action)
        {
            button.Appearance = ControlAppearance.Secondary;
            button.Icon = icon;
            button.TabStop = false;
            button.Click += (s, e) => action();
            Controls.Add(button);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_themeSubscription == null)
            {
                _themeSubscription = new ThemeSubscription(this, () => Invalidate());
            }

            Invalidate();
        }

        /// <summary>Items offered on the source side.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IList Items
        {
            get { return _source; }
            set
            {
                _source = value ?? _sourceItems;
                _sourceList.Items = _source;
                PerformLayout();
                Invalidate();
            }
        }

        /// <summary>Items already moved to the target side.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IList TargetItems
        {
            get { return _target; }
            set
            {
                _target = value ?? _targetItems;
                _targetList.Items = _target;
                PerformLayout();
                Invalidate();
            }
        }

        [DefaultValue("Available")]
        [Category("Fluent")]
        [Localizable(true)]
        [Description("Caption above the source list.")]
        public string SourceTitle
        {
            get { return _sourceTitle; }
            set { _sourceTitle = value ?? string.Empty; Invalidate(); }
        }

        [DefaultValue("Selected")]
        [Category("Fluent")]
        [Localizable(true)]
        [Description("Caption above the target list.")]
        public string TargetTitle
        {
            get { return _targetTitle; }
            set { _targetTitle = value ?? string.Empty; Invalidate(); }
        }

        /// <summary>Whether the lists allow ctrl-click multi selection and the bulk buttons are shown.</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Whether the lists allow ctrl-click multi selection and the bulk buttons are shown.")]
        public bool CanMultipleSelect
        {
            get { return _canMultipleSelect; }
            set
            {
                _canMultipleSelect = value;
                _sourceList.MultiSelect = value;
                _targetList.MultiSelect = value;
                PerformLayout();
            }
        }

        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Whether the move-all buttons are offered between the single-item ones.")]
        public bool ShowAllButtons
        {
            get { return _showAllButtons; }
            set { _showAllButtons = value; PerformLayout(); Invalidate(); }
        }

        [Browsable(false)]
        public IList SelectedSourceItems
        {
            get { return Snapshot(_sourceList, _source); }
        }

        [Browsable(false)]
        public IList SelectedTargetItems
        {
            get { return Snapshot(_targetList, _target); }
        }

        /// <summary>Moves the source selection to the target list.</summary>
        public void MoveSelected()
        {
            MoveSelected(_sourceList, TransferDirection.Forward);
        }

        /// <summary>Moves every remaining source item to the target list.</summary>
        public void MoveAll()
        {
            MoveAll(_sourceList, TransferDirection.Forward);
        }

        /// <summary>Moves the target selection back to the source list.</summary>
        public void MoveSelectedBack()
        {
            MoveSelected(_targetList, TransferDirection.Back);
        }

        /// <summary>Moves every target item back to the source list.</summary>
        public void MoveAllBack()
        {
            MoveAll(_targetList, TransferDirection.Back);
        }

        /// <summary>
        /// Re-reads both columns after edits this control cannot observe, which is the case once
        /// the caller assigns its own list to Items or TargetItems.
        /// </summary>
        public void RefreshItems()
        {
            _sourceList.RefreshItems();
            _targetList.RefreshItems();
            PerformLayout();
            Invalidate();
        }
        private void MoveSelected(FluentListBox fromList, TransferDirection direction)
        {
            IList from = direction == TransferDirection.Forward ? _source : _target;
            IList to = direction == TransferDirection.Forward ? _target : _source;
            int[] indices = SelectedIndices(fromList);
            if (indices.Length == 0)
            {
                return;
            }

            var moved = new List<object>();
            for (int i = indices.Length - 1; i >= 0; i--)
            {
                object item = from[indices[i]];
                from.RemoveAt(indices[i]);
                to.Insert(0, item);
                moved.Insert(0, item);
            }

            Finish(fromList, moved, direction);
        }

        private void MoveAll(FluentListBox fromList, TransferDirection direction)
        {
            IList from = direction == TransferDirection.Forward ? _source : _target;
            IList to = direction == TransferDirection.Forward ? _target : _source;
            if (from.Count == 0)
            {
                return;
            }

            var moved = new List<object>();
            while (from.Count > 0)
            {
                object item = from[0];
                from.RemoveAt(0);
                to.Add(item);
                moved.Add(item);
            }

            Finish(fromList, moved, direction);
        }

        private void Finish(FluentListBox fromList, List<object> moved, TransferDirection direction)
        {
            fromList.SelectedIndex = -1;
            _sourceList.Invalidate();
            _targetList.Invalidate();
            // The counts live in the band the panel paints itself, not in either list.
            Invalidate();
            PerformLayout();
            Transferred?.Invoke(this, new FluentTransferEventArgs(moved, direction));
        }

        private static int[] SelectedIndices(FluentListBox list)
        {
            if (list.MultiSelect)
            {
                var indices = new List<int>(list.SelectedIndices);
                indices.Sort();
                return indices.ToArray();
            }

            return list.SelectedIndex < 0 ? new int[0] : new int[] { list.SelectedIndex };
        }

        private static IList Snapshot(FluentListBox list, IList source)
        {
            var snapshot = new List<object>();
            foreach (int index in SelectedIndices(list))
            {
                if (index < source.Count)
                {
                    snapshot.Add(source[index]);
                }
            }

            return snapshot;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int contentWidth = Math.Max(0, Width - Padding.Left - Padding.Right);
            int listHeight = Math.Max(0, Height - Padding.Top - Padding.Bottom - TitleHeight);
            int listWidth = Math.Max(60, (contentWidth - ButtonColumnWidth - ColumnGap * 2) / 2);
            int y = Padding.Top + TitleHeight;

            // Inset by a pixel so the painted surface border is not covered by the list.
            var source = new Rectangle(Padding.Left, y, listWidth, listHeight);
            int buttonX = source.Right + ColumnGap;
            int rightX = buttonX + ButtonColumnWidth + ColumnGap;
            var target = new Rectangle(rightX, y, Math.Max(60, Width - Padding.Right - rightX), listHeight);
            _sourceList.Bounds = Rectangle.Inflate(source, -1, -1);
            _targetList.Bounds = Rectangle.Inflate(target, -1, -1);

            const int buttonHeight = 30;
            int rows = _showAllButtons ? 4 : 2;
            int stackHeight = rows * buttonHeight + (rows - 1) * 6;
            int top = y + Math.Max(0, (listHeight - stackHeight) / 2);

            _moveSelected.Bounds = new Rectangle(buttonX, top, ButtonColumnWidth, buttonHeight);
            _moveAll.Bounds = new Rectangle(buttonX, top + buttonHeight + 6, ButtonColumnWidth, buttonHeight);
            _moveAll.Visible = _showAllButtons;

            int backTop = _showAllButtons ? top + 2 * (buttonHeight + 6) : top;
            _moveBackSelected.Bounds = new Rectangle(buttonX, backTop, ButtonColumnWidth, buttonHeight);
            _moveAllBack.Bounds = new Rectangle(buttonX, backTop + buttonHeight + 6, ButtonColumnWidth, buttonHeight);
            _moveAllBack.Visible = _showAllButtons;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);

            int width = Math.Max(0, Width - Padding.Horizontal);
            int listWidth = Math.Max(60, (width - ButtonColumnWidth - ColumnGap * 2) / 2);
            Color title = Enabled ? Palette.TextFillPrimary : Palette.TextFillDisabled;

            DrawTitle(g, _sourceTitle, _source.Count, Padding.Left, listWidth, title);
            DrawTitle(g, _targetTitle, _target.Count, Padding.Left + listWidth + ButtonColumnWidth + ColumnGap * 2, listWidth, title);
        }

        /// <summary>Paints the bordered card each list sits on.</summary>
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            PaintSurface(g, Rectangle.Inflate(_sourceList.Bounds, 1, 1));
            PaintSurface(g, Rectangle.Inflate(_targetList.Bounds, 1, 1));
        }

        private void PaintSurface(Graphics g, Rectangle bounds)
        {
            var surface = new RectangleF(bounds.X, bounds.Y, bounds.Width, bounds.Height);
            using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, Palette.ControlFillDefault)))
            {
                FluentGraphics.FillRoundedRect(g, brush, surface, FluentGraphics.ControlCornerRadius);
            }

            FluentGraphics.DrawElevationBorder(g, RectangleF.Inflate(surface, -0.5f, -0.5f), FluentGraphics.ControlCornerRadius, Palette);
        }

        private void DrawTitle(Graphics g, string text, int count, int x, int width, Color color)
        {
            string label = text;
            if (!string.IsNullOrEmpty(label))
            {
                label += " (" + count + ")";
            }

            using (var format = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                FluentGraphics.DrawText(g, label, FluentTypography.BodyStrong, color, new RectangleF(x, 0, width, TitleHeight), format);
            }
        }

        private FluentPalette Palette
        {
            get { return ApplicationThemeManager.Palette; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _themeSubscription?.Dispose();
                _themeSubscription = null;
            }

            base.Dispose(disposing);
        }
    }
}

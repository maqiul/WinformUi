using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>A tab page in <see cref="FluentTabControl"/>.</summary>
    public class FluentTabPage
    {
        private string _text;
        private Control _content;

        internal FluentTabControl Owner;

        public FluentTabPage()
        {
        }

        public FluentTabPage(string text, Control content)
        {
            Text = text;
            Content = content;
        }

        /// <summary>Header caption; editing a page that is already in a tab strip repaints it.</summary>
        [Description("Header caption; editing a page that is already in a tab strip repaints it.")]
        public string Text
        {
            get { return _text; }
            set
            {
                if (_text != value)
                {
                    _text = value;
                    Owner?.PagesChanged();
                }
            }
        }

        /// <summary>
        /// The surface shown while this page is selected; assigning it to a page that is already
        /// in a tab strip puts the new control under the strip and hides the old one.
        /// </summary>
        [Description("The control shown while this page is selected.")]
        public Control Content
        {
            get { return _content; }
            set
            {
                if (_content != value)
                {
                    Control previous = _content;
                    _content = value;
                    Owner?.PageSurfaceChanged(this, previous);
                }
            }
        }

        [Description("Application data carried with the page.")]
        public object Tag { get; set; }
    }

    /// <summary>Pages of a <see cref="FluentTabControl"/>; every edit wires the surfaces into the strip.</summary>
    public sealed class FluentTabPageCollection : Collection<FluentTabPage>
    {
        private readonly FluentTabControl _owner;

        internal FluentTabPageCollection(FluentTabControl owner)
        {
            _owner = owner;
        }

        /// <summary>Adds several pages and refreshes the strip once.</summary>
        public void AddRange(IEnumerable<FluentTabPage> pages)
        {
            if (pages == null)
            {
                return;
            }

            foreach (FluentTabPage page in pages)
            {
                Add(page);
            }
        }

        protected override void InsertItem(int index, FluentTabPage item)
        {
            base.InsertItem(index, item);
            _owner.PageAdded(item, index);
        }

        protected override void RemoveItem(int index)
        {
            FluentTabPage item = this[index];
            bool wasSelected = index == _owner.SelectedIndexValue;
            base.RemoveItem(index);
            _owner.PageRemoved(item, index, wasSelected);
        }

        protected override void SetItem(int index, FluentTabPage item)
        {
            FluentTabPage previous = this[index];
            bool wasSelected = index == _owner.SelectedIndexValue;
            base.SetItem(index, item);
            _owner.PageRemoved(previous, index, wasSelected);
            _owner.PageAdded(item, index);
        }

        protected override void ClearItems()
        {
            foreach (FluentTabPage page in Items)
            {
                _owner.Detach(page);
            }

            base.ClearItems();
            _owner.StripCleared();
        }
    }

    /// <summary>
    /// Fluent tab control: header strip where the
    /// selected tab merges into the content surface.
    /// </summary>
    public class FluentTabControl : Control
    {
        /// <summary>The strip of headers selects a page, which is the page tab list role.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.PageTabList);
        }

        private const int HeaderHeight = 36;

        private readonly FluentTabPageCollection _tabPages;
        private ThemeSubscription _themeSubscription;
        private int _selectedIndex = -1;
        private int _hoverIndex = -1;
        private readonly List<RectangleF> _headerRects = new List<RectangleF>();

        public event EventHandler SelectedIndexChanged;

        protected override void OnPaintBackground(PaintEventArgs e) => ControlHelper.PaintFullBackground(this, e.Graphics);

        public FluentTabControl()
        {
            _tabPages = new FluentTabPageCollection(this);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Font = FluentTypography.Body;
            Size = new Size(400, 250);
            TabStop = true;
        }

        /// <summary>The pages; adding one puts its content under the header and selecting it shows it.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentTabPageCollection TabPages => _tabPages;

        [DefaultValue(-1)]
        [Category("Fluent")]
        [Description("Position of the shown page; -1 shows none.")]
        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int clamped = value < -1 ? -1 : (value >= _tabPages.Count ? _tabPages.Count - 1 : value);
                if (_selectedIndex != clamped)
                {
                    _selectedIndex = clamped;
                    UpdateContentVisibility();
                    OnSelectedIndexChanged(EventArgs.Empty);
                    Invalidate();
                }
            }
        }

        protected FluentPalette Palette => ApplicationThemeManager.Palette;

        public FluentTabPage AddTab(string text, Control content)
        {
            var page = new FluentTabPage(text, content);
            _tabPages.Add(page);
            return page;
        }

        internal int SelectedIndexValue => _selectedIndex;

        /// <summary>Takes ownership of a page that entered the strip: its surface becomes a child.</summary>
        internal void PageAdded(FluentTabPage page, int index)
        {
            if (page == null)
            {
                return;
            }

            page.Owner = this;
            Attach(page);
            if (_selectedIndex < 0)
            {
                _selectedIndex = 0;
                OnSelectedIndexChanged(EventArgs.Empty);
            }

            PagesChanged();
        }

        /// <summary>Gives up a page that left the strip, so its surface does not linger over the rest.</summary>
        internal void PageRemoved(FluentTabPage page, int index, bool wasSelected)
        {
            if (page == null)
            {
                return;
            }

            page.Owner = null;
            Detach(page);
            if (_tabPages.Count == 0)
            {
                _selectedIndex = -1;
                if (wasSelected)
                {
                    OnSelectedIndexChanged(EventArgs.Empty);
                }
            }
            else if (wasSelected)
            {
                _selectedIndex = Math.Min(index, _tabPages.Count - 1);
                OnSelectedIndexChanged(EventArgs.Empty);
            }
            else if (_selectedIndex > index)
            {
                _selectedIndex--;
            }

            PagesChanged();
        }

        internal void StripCleared()
        {
            if (_selectedIndex != -1)
            {
                _selectedIndex = -1;
                OnSelectedIndexChanged(EventArgs.Empty);
            }

            PagesChanged();
        }

        /// <summary>A page swapped its surface in from outside the collection.</summary>
        internal void PageSurfaceChanged(FluentTabPage page, Control previous)
        {
            // The field already holds the new control by the time this runs, so the caller hands
            // over what was displaced; releasing the current one would leave the old surface behind.
            if (previous != null && previous.Parent == this)
            {
                Controls.Remove(previous);
            }

            Attach(page);
            PagesChanged();
        }

        private void Attach(FluentTabPage page)
        {
            Control content = page.Content;
            if (content == null)
            {
                return;
            }

            content.Dock = DockStyle.None;
            content.Visible = false;
            if (content.Parent != this)
            {
                Controls.Add(content);
            }
        }

        internal void Detach(FluentTabPage page)
        {
            Control content = page == null ? null : page.Content;
            if (content != null && content.Parent == this)
            {
                Controls.Remove(content);
            }
        }

        /// <summary>Re-lays the surfaces into the body, fixes which one is shown and repaints the headers.</summary>
        internal void PagesChanged()
        {
            UpdateContentVisibility();
            LayoutContent();
            Invalidate();
        }

        protected virtual void OnSelectedIndexChanged(EventArgs e)
        {
            SelectedIndexChanged?.Invoke(this, e);
        }

        private void UpdateContentVisibility()
        {
            for (int i = 0; i < _tabPages.Count; i++)
            {
                if (_tabPages[i].Content != null)
                {
                    _tabPages[i].Content.Visible = i == _selectedIndex;
                    if (i == _selectedIndex)
                    {
                        _tabPages[i].Content.BringToFront();
                    }
                }
            }
        }

        private void LayoutContent()
        {
            foreach (var page in _tabPages)
            {
                if (page.Content != null)
                {
                    page.Content.Bounds = new Rectangle(1, HeaderHeight, Math.Max(0, Width - 2), Math.Max(0, Height - HeaderHeight - 1));
                }
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutContent();
            Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_themeSubscription == null)
            {
                _themeSubscription = new ThemeSubscription(this, () => Invalidate());
            }

            LayoutContent();
            UpdateContentVisibility();
        }

        private void MeasureHeaders(Graphics g)
        {
            _headerRects.Clear();
            float x = 4;
            foreach (var page in _tabPages)
            {
                SizeF size = TextRenderer.MeasureText(page.Text ?? string.Empty, Font);
                float width = size.Width + 28;
                _headerRects.Add(new RectangleF(x, 4, width, HeaderHeight - 4));
                x += width + 2;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hover = -1;
            for (int i = 0; i < _headerRects.Count; i++)
            {
                if (_headerRects[i].Contains(e.Location))
                {
                    hover = i;
                    break;
                }
            }

            if (_hoverIndex != hover)
            {
                _hoverIndex = hover;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                if (!Focused)
                {
                    Focus();
                }

                for (int i = 0; i < _headerRects.Count; i++)
                {
                    if (_headerRects[i].Contains(e.Location))
                    {
                        SelectedIndex = i;
                        break;
                    }
                }
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Up:
                case Keys.Down:
                case Keys.Home:
                case Keys.End:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        /// <summary>
        /// Arrow keys walk the header strip like the native tab control: the selection moves with
        /// focus, so a keyboard user never has to reach the mouse to change pages.
        /// </summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int count = _tabPages.Count;
            if (count == 0)
            {
                return;
            }

            int current = _selectedIndex;
            switch (e.KeyCode)
            {
                case Keys.Right:
                case Keys.Down:
                    SelectedIndex = current < 0 ? 0 : (current + 1) % count;
                    e.Handled = true;
                    break;
                case Keys.Left:
                case Keys.Up:
                    SelectedIndex = current < 0 ? count - 1 : (current - 1 + count) % count;
                    e.Handled = true;
                    break;
                case Keys.Home:
                    SelectedIndex = 0;
                    e.Handled = true;
                    break;
                case Keys.End:
                    SelectedIndex = count - 1;
                    e.Handled = true;
                    break;
            }
        }

        /// <summary>The focus ring is painted, so the strip has to repaint when focus arrives or leaves.</summary>
        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            MeasureHeaders(g);

            Color surface = ControlHelper.BlendOverParent(this, Palette.SolidBackgroundFillTertiary);

            // Sync content BackColor to the painted surface: a plain panel's GDI
            // erase with a non-opaque backcolor leaves alpha-0 holes that the DWM
            // backdrop shows through instead of this surface.
            foreach (var page in _tabPages)
            {
                if (page.Content != null && page.Content.BackColor != surface)
                {
                    page.Content.BackColor = surface;
                }
            }

            // Content surface
            if (_selectedIndex >= 0)
            {
                var contentRect = new RectangleF(0.5f, HeaderHeight - 4.5f, Width - 1f, Height - HeaderHeight + 4f);
                using (var brush = new SolidBrush(surface))
                using (var pen = new Pen(Palette.CardStrokeDefault, 1f))
                {
                    FluentGraphics.FillRoundedRect(g, brush, contentRect, FluentGraphics.ControlCornerRadius);
                    FluentGraphics.DrawRoundedRect(g, pen, contentRect, FluentGraphics.ControlCornerRadius);
                }
            }

            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                for (int i = 0; i < _tabPages.Count; i++)
                {
                    RectangleF rect = _headerRects[i];
                    bool selected = i == _selectedIndex;
                    bool hovered = i == _hoverIndex;

                    if (selected)
                    {
                        // Selected tab merges with the content surface below.
                        var tabRect = new RectangleF(rect.X, rect.Y, rect.Width, rect.Height + 5);
                        using (var brush = new SolidBrush(surface))
                        using (var path = FluentGraphics.RoundedRect(tabRect, FluentGraphics.ControlCornerRadius))
                        {
                            g.FillPath(brush, path);
                        }

                        using (var pen = new Pen(Palette.CardStrokeDefault, 1f))
                        {
                            g.DrawLine(pen, rect.X, rect.Bottom + 1, rect.X, rect.Y + 4);
                            g.DrawLine(pen, rect.Right, rect.Y + 4, rect.Right, rect.Bottom + 1);
                            using (var topPath = new System.Drawing.Drawing2D.GraphicsPath())
                            {
                                topPath.AddArc(rect.X, rect.Y, 8, 8, 180, 90);
                                topPath.AddArc(rect.Right - 8, rect.Y, 8, 8, 270, 90);
                                g.DrawPath(pen, topPath);
                            }
                        }
                    }
                    else if (hovered)
                    {
                        using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, Palette.SubtleFillSecondary)))
                        {
                            FluentGraphics.FillRoundedRect(g, brush, rect, FluentGraphics.ControlCornerRadius);
                        }
                    }

                    Color textColor = selected ? Palette.TextFillPrimary : Palette.TextFillSecondary;
                    FluentGraphics.DrawText(g, _tabPages[i].Text ?? string.Empty, selected ? FluentTypography.BodyStrong : Font, textColor, rect, format);

                    if (Focused && ShowFocusCues && selected)
                    {
                        FluentGraphics.DrawFocusVisual(g, new RectangleF(rect.X + 2f, rect.Y + 2f, rect.Width - 4f, rect.Height - 4f), FluentGraphics.ControlCornerRadius, Palette);
                    }
                }
            }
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

    /// <summary>Path items of a <see cref="FluentBreadcrumbBar"/>; every edit repaints the bar.</summary>
    public sealed class FluentBreadcrumbItemCollection : Collection<string>
    {
        private readonly FluentBreadcrumbBar _owner;

        internal FluentBreadcrumbItemCollection(FluentBreadcrumbBar owner)
        {
            _owner = owner;
        }

        /// <summary>Appends several items and repaints once.</summary>
        public void AddRange(IEnumerable<string> items)
        {
            if (items == null)
            {
                return;
            }

            foreach (string item in items)
            {
                Add(item);
            }
        }

        protected override void InsertItem(int index, string item)
        {
            base.InsertItem(index, item);
            _owner.Invalidate();
        }

        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            _owner.Invalidate();
        }

        protected override void SetItem(int index, string item)
        {
            base.SetItem(index, item);
            _owner.Invalidate();
        }

        protected override void ClearItems()
        {
            base.ClearItems();
            _owner.Invalidate();
        }
    }

    /// <summary>Fluent breadcrumb bar: chevron-separated path items.</summary>
    [System.ComponentModel.ToolboxItem(true)]
    public class FluentBreadcrumbBar : FluentControlBase
    {
        /// <summary>A trail of locations is a list of links.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.List; }
        }

        private readonly FluentBreadcrumbItemCollection _items;
        private int _hoverIndex = -1;
        private readonly List<RectangleF> _itemRects = new List<RectangleF>();

        public event EventHandler<int> ItemClicked;

        public FluentBreadcrumbBar()
        {
            _items = new FluentBreadcrumbItemCollection(this);
            Size = new Size(300, 28);
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        /// <summary>The path, left to right; the last item renders as the current location.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentBreadcrumbItemCollection Items => _items;

        public void SetPath(params string[] items)
        {
            _items.Clear();
            _items.AddRange(items);
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hover = -1;
            for (int i = 0; i < _itemRects.Count; i++)
            {
                if (_itemRects[i].Contains(e.Location))
                {
                    hover = i;
                    break;
                }
            }

            if (_hoverIndex != hover)
            {
                _hoverIndex = hover;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && _hoverIndex >= 0)
            {
                ItemClicked?.Invoke(this, _hoverIndex);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            _itemRects.Clear();

            float x = 0;
            using (var format = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    bool current = i == _items.Count - 1;
                    Font font = current ? FluentTypography.BodyStrong : Font;
                    SizeF size = TextRenderer.MeasureText(_items[i], font);
                    var rect = new RectangleF(x, 0, size.Width + 12, Height);
                    _itemRects.Add(rect);

                    if (_hoverIndex == i && !current)
                    {
                        using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, Palette.SubtleFillSecondary)))
                        {
                            FluentGraphics.FillRoundedRect(g, brush, rect, FluentGraphics.ControlCornerRadius);
                        }
                    }

                    Color color = current ? Palette.TextFillPrimary : (_hoverIndex == i ? Palette.TextFillSecondary : Palette.TextFillPrimary);
                    FluentGraphics.DrawText(g, _items[i], font, color, new RectangleF(rect.X + 6, 0, rect.Width - 12, Height), format);

                    x += rect.Width;

                    if (!current)
                    {
                        FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph(0xE76C), FluentTypography.Icon(8f), Palette.TextFillSecondary, new RectangleF(x, (Height - 12) / 2f, 12, 12));
                        x += 14;
                    }
                }
            }
        }
    }

    /// <summary>Fluent status bar: bottom strip with divider.</summary>
    public class FluentStatusBar : Panel
    {
        /// <summary>A status area has its own role; a bare panel is read as an unlabelled client area.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.StatusBar);
        }

        private ThemeSubscription _themeSubscription;

        protected override void OnPaintBackground(PaintEventArgs e) => ControlHelper.PaintFullBackground(this, e.Graphics);

        public FluentStatusBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Dock = DockStyle.Bottom;
            Height = 28;
            Font = FluentTypography.Caption;
            Padding = new Padding(8, 0, 8, 0);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_themeSubscription == null)
            {
                _themeSubscription = new ThemeSubscription(this, () =>
                {
                    BackColor = ControlHelper.BlendOverParent(this, ApplicationThemeManager.Palette.SolidBackgroundFillSecondary);
                    Invalidate();
                });
            }

            BackColor = ControlHelper.BlendOverParent(this, ApplicationThemeManager.Palette.SolidBackgroundFillSecondary);
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            BackColor = ControlHelper.BlendOverParent(this, ApplicationThemeManager.Palette.SolidBackgroundFillSecondary);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            FluentPalette p = ApplicationThemeManager.Palette;
            Color fill = ControlHelper.BlendOverParent(this, p.SolidBackgroundFillSecondary);
            using (var brush = new SolidBrush(fill))
            {
                e.Graphics.FillRectangle(brush, ClientRectangle);
            }

            using (var pen = new Pen(ControlHelper.BlendOverParent(this, p.DividerStrokeDefault), 1f))
            {
                e.Graphics.DrawLine(pen, 0, 0, Width, 0);
            }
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
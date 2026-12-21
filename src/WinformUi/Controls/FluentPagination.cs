using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Payload of <see cref="FluentPagination.PageIndexChanged"/>.</summary>
    public class FluentPaginationEventArgs : EventArgs
    {
        public FluentPaginationEventArgs(int pageIndex, int pageCount)
        {
            PageIndex = pageIndex;
            PageCount = pageCount;
        }

        /// <summary>One-based page number now shown.</summary>
        [Description("One-based page number now shown.")]
        public int PageIndex { get; private set; }

        [Description("Number of pages the current item count is split into.")]
        public int PageCount { get; private set; }
    }

    /// <summary>
    /// Page selector strip: numbered buttons with ellipsis folding plus previous and
    /// next arrows, with an optional item-range summary.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PageIndexChanged")]
    public class FluentPagination : FluentControlBase
    {
        /// <summary>Choosing a page selects one of several, which is what a tab list announces.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.PageTabList; }
        }

        private const int ButtonHeight = 30;
        private const int ButtonGap = 6;
        private const int EllipsisWidth = 22;

        private readonly List<Rectangle> _buttonRects = new List<Rectangle>();
        private readonly List<int> _buttonPages = new List<int>();
        private int _dataCount;
        private int _pageSize = 10;
        private int _pageIndex = 1;
        private int _maxPageButtons = 5;
        private bool _showSummary = true;
        private int _hoveredButton = -1;
        private int _pressedButton = -1;
        private int _currentSlot = -1;

        public event EventHandler<FluentPaginationEventArgs> PageIndexChanged;

        public FluentPagination()
        {
            Size = new Size(460, 38);
            Cursor = Cursors.Default;
        }

        /// <summary>Total number of items being paged.</summary>
        [DefaultValue(0)]
        [Category("Data")]
        [Description("Total number of items being paged.")]
        public int DataCount
        {
            get { return _dataCount; }
            set
            {
                _dataCount = Math.Max(0, value);
                PageIndex = _pageIndex;
                Invalidate();
            }
        }

        /// <summary>Items offered on every page.</summary>
        [DefaultValue(10)]
        [Category("Data")]
        [Description("Items offered on every page.")]
        public int PageSize
        {
            get { return _pageSize; }
            set
            {
                _pageSize = Math.Max(1, value);
                PageIndex = _pageIndex;
                Invalidate();
            }
        }

        /// <summary>One-based current page; clamped to the available range.</summary>
        [DefaultValue(1)]
        [Category("Data")]
        [Description("One-based current page; clamped to the available range.")]
        public int PageIndex
        {
            get { return _pageIndex; }
            set
            {
                int clamped = Math.Max(1, Math.Min(PageCount, value));
                if (_pageIndex == clamped)
                {
                    return;
                }

                _pageIndex = clamped;
                OnPageIndexChanged(new FluentPaginationEventArgs(_pageIndex, PageCount));
                Invalidate();
            }
        }

        /// <summary>Highest number of plain page buttons before the list folds into ellipses.</summary>
        [DefaultValue(5)]
        [Category("Fluent")]
        [Description("Highest number of plain page buttons before the list folds into ellipses.")]
        public int MaxPageButtons
        {
            get { return _maxPageButtons; }
            set { _maxPageButtons = Math.Max(1, value); Invalidate(); }
        }

        /// <summary>Paints the "first-last of total" range to the left of the buttons.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Paints the range of items shown on the left of the buttons.")]
        public bool ShowSummary
        {
            get { return _showSummary; }
            set { _showSummary = value; Invalidate(); }
        }

        /// <summary>Number of pages the current data and page size produce.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int PageCount
        {
            get
            {
                int pages = (_dataCount + _pageSize - 1) / _pageSize;
                return Math.Max(1, pages);
            }
        }

        protected virtual void OnPageIndexChanged(FluentPaginationEventArgs e)
        {
            PageIndexChanged?.Invoke(this, e);
        }

        /// <summary>Moves to the previous page when one exists.</summary>
        public void GoPrevious()
        {
            PageIndex = _pageIndex - 1;
        }

        /// <summary>Moves to the next page when one exists.</summary>
        public void GoNext()
        {
            PageIndex = _pageIndex + 1;
        }

        private List<int> BuildPages()
        {
            var pages = new List<int>();
            int total = PageCount;
            if (total <= _maxPageButtons + 2)
            {
                for (int p = 1; p <= total; p++)
                {
                    pages.Add(p);
                }

                return pages;
            }

            int window = Math.Max(1, _maxPageButtons - 2);
            int left = Math.Max(2, _pageIndex - window / 2);
            int right = Math.Min(total - 1, left + window - 1);
            left = Math.Max(2, right - window + 1);

            pages.Add(1);
            if (left > 2)
            {
                pages.Add(0);
            }

            for (int p = left; p <= right; p++)
            {
                pages.Add(p);
            }

            if (right < total - 1)
            {
                pages.Add(0);
            }

            pages.Add(total);
            return pages;
        }

        private static int SlotWidth(string text)
        {
            int measured = TextRenderer.MeasureText(text, FluentTypography.Body).Width;
            return Math.Max(ButtonHeight, measured + 16);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                _pressedButton = HitButton(e.Location);
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int index = HitButton(e.Location);
            if (index >= 0 && index == _pressedButton)
            {
                Activate(index);
            }

            if (_pressedButton != -1)
            {
                _pressedButton = -1;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = HitButton(e.Location);
            if (index != _hoveredButton)
            {
                _hoveredButton = index;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoveredButton >= 0)
            {
                _hoveredButton = -1;
                Invalidate();
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Home:
                case Keys.End:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            switch (e.KeyCode)
            {
                case Keys.Left:
                    GoPrevious();
                    e.Handled = true;
                    break;
                case Keys.Right:
                    GoNext();
                    e.Handled = true;
                    break;
                case Keys.Home:
                    PageIndex = 1;
                    e.Handled = true;
                    break;
                case Keys.End:
                    PageIndex = PageCount;
                    e.Handled = true;
                    break;
            }
        }

        private void Activate(int index)
        {
            int page = _buttonPages[index];
            if (index == 0)
            {
                GoPrevious();
                return;
            }

            if (index == _buttonPages.Count - 1)
            {
                GoNext();
                return;
            }

            if (page > 0)
            {
                PageIndex = page;
            }
        }

        private int HitButton(Point point)
        {
            for (int i = 0; i < _buttonRects.Count; i++)
            {
                if (_buttonRects[i].Contains(point))
                {
                    return i;
                }
            }

            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);

            LayoutButtons();
            int top = (Height - ButtonHeight) / 2;
            PaintArrow(g, _buttonRects[0], true);
            for (int i = 1; i < _buttonRects.Count - 1; i++)
            {
                PaintSlot(g, _buttonRects[i], i);
            }

            PaintArrow(g, _buttonRects[_buttonRects.Count - 1], false);

            if (_showSummary)
            {
                PaintSummary(g, top);
            }

            if (Focused && ShowFocusCues && _buttonRects.Count > 1)
            {
                Rectangle first = _buttonRects[0];
                Rectangle last = _buttonRects[_buttonRects.Count - 1];
                var ring = new RectangleF(first.X - 2f, first.Y - 2f, last.Right - first.X + 4f, ButtonHeight + 4f);
                FluentGraphics.DrawFocusVisual(g, ring, FluentGraphics.ControlCornerRadius, Palette);
            }
        }

        /// <summary>Rebuilds the button strip, right-aligned, and records the hit rectangles.</summary>
        private void LayoutButtons()
        {
            _buttonRects.Clear();
            _buttonPages.Clear();
            List<int> pages = BuildPages();
            int arrow = ButtonHeight;

            int width = arrow * 2 + ButtonGap * (pages.Count + 1);
            var slots = new List<int>();
            foreach (int page in pages)
            {
                int slot = page == 0 ? EllipsisWidth : SlotWidth(page.ToString(CultureInfo.InvariantCulture));
                slots.Add(slot);
                width += slot + ButtonGap;
            }

            int top = (Height - ButtonHeight) / 2;
            int x = Math.Max(Padding.Left, Width - Padding.Right - width);
            _buttonRects.Add(new Rectangle(x, top, arrow, ButtonHeight));
            _buttonPages.Add(-1);
            x += arrow + ButtonGap;

            for (int i = 0; i < pages.Count; i++)
            {
                _buttonRects.Add(new Rectangle(x, top, slots[i], ButtonHeight));
                _buttonPages.Add(pages[i]);
                x += slots[i] + ButtonGap;
            }

            _buttonRects.Add(new Rectangle(x, top, arrow, ButtonHeight));
            _buttonPages.Add(-2);
            _currentSlot = _buttonPages.IndexOf(_pageIndex);
        }

        private void PaintSummary(Graphics g, int top)
        {
            int first = _dataCount == 0 ? 0 : (_pageIndex - 1) * _pageSize + 1;
            int last = Math.Min(_dataCount, _pageIndex * _pageSize);
            string text = first + "-" + last + " / " + _dataCount;
            Color color = Enabled ? Palette.TextFillSecondary : Palette.TextFillDisabled;
            using (var format = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                int left = Padding.Left;
                int right = _buttonRects.Count > 0 ? _buttonRects[0].Left - 12 : Width - Padding.Right;
                FluentGraphics.DrawText(g, text, FluentTypography.Body, color, new RectangleF(left, top, Math.Max(0, right - left), ButtonHeight), format);
            }
        }

        private void PaintArrow(Graphics g, Rectangle bounds, bool previous)
        {
            int index = _buttonRects.IndexOf(bounds);
            bool enabled = Enabled && (previous ? _pageIndex > 1 : _pageIndex < PageCount);
            PaintSurface(g, bounds, index, enabled);
            Color glyph = enabled ? Palette.TextFillPrimary : Palette.TextFillDisabled;
            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)(previous ? SymbolRegular.ChevronLeft24 : SymbolRegular.ChevronRight24)),
                FluentTypography.IconRegular(9f), glyph, bounds);
        }

        private void PaintSlot(Graphics g, Rectangle bounds, int index)
        {
            int page = _buttonPages[index];
            if (page == 0)
            {
                Color dim = Enabled ? Palette.TextFillSecondary : Palette.TextFillDisabled;
                using (var brush = new SolidBrush(dim))
                using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.DrawString("…", FluentTypography.Body, brush, bounds, format);
                }

                return;
            }

            bool current = index == _currentSlot;
            PaintSurface(g, bounds, index, true);
            Color text = current
                ? Palette.TextOnAccentPrimary
                : Enabled ? Palette.TextFillPrimary : Palette.TextFillDisabled;
            Font font = current ? FluentTypography.BodyStrong : FluentTypography.Body;
            using (var brush = new SolidBrush(text))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(page.ToString(CultureInfo.InvariantCulture), font, brush, bounds, format);
            }
        }

        private void PaintSurface(Graphics g, Rectangle bounds, int index, bool enabled)
        {
            if (!enabled)
            {
                return;
            }

            bool current = index == _currentSlot;
            var surface = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1f, bounds.Height - 1f);
            using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, FillFor(index, current))))
            {
                FluentGraphics.FillRoundedRect(g, brush, surface, FluentGraphics.ControlCornerRadius);
            }

            if (!current)
            {
                FluentGraphics.DrawElevationBorder(g, surface, FluentGraphics.ControlCornerRadius, Palette);
            }
        }

        private Color FillFor(int index, bool current)
        {
            if (current)
            {
                return Palette.SystemAccentColorPrimary;
            }

            if (!Enabled)
            {
                return Palette.ControlFillDisabled;
            }

            if (index == _pressedButton)
            {
                return Palette.ControlFillTertiary;
            }

            if (index == _hoveredButton)
            {
                return Palette.ControlFillSecondary;
            }

            return Palette.ControlFillDefault;
        }
    }
}

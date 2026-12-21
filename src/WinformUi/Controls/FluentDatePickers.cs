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
    /// <summary>
    /// Owner-drawn month calendar:
    /// header navigation, weekday row, 6x7 day grid with today/selected/hover treatments.
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    public class FluentCalendar : FluentControlBase
    {
        /// <summary>Reports as a layout region rather than an unlabelled client area.</summary>
        protected override AccessibleRole DefaultAccessibleRole => AccessibleRole.Pane;

        private DateTime _displayMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        private DateTime? _selectedDate;
        private int _hoverDay; // day number in displayed month, 0 = none
        private int _hoverHeader; // 0 none, 1 prev, 2 next
        private DateTime _gridStart;

        public event EventHandler DateSelected;
        public event EventHandler DisplayMonthChanged;

        public FluentCalendar()
        {
            Size = new Size(280, 292);
            Cursor = Cursors.Hand;
            TabStop = false;
            RecomputeGridStart();
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DateTime DisplayMonth
        {
            get { return _displayMonth; }
            set
            {
                var month = new DateTime(value.Year, value.Month, 1);
                if (_displayMonth != month)
                {
                    _displayMonth = month;
                    RecomputeGridStart();
                    OnDisplayMonthChanged(EventArgs.Empty);
                    Invalidate();
                }
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DateTime? SelectedDate
        {
            get { return _selectedDate; }
            set
            {
                // The grid holds midnight cells, so a value carrying a time would match none of them
                // and the selection would look empty.
                _selectedDate = value.HasValue ? value.Value.Date : (DateTime?)null;
                if (value.HasValue)
                {
                    DisplayMonth = value.Value;
                }

                Invalidate();
            }
        }

        protected virtual void OnDateSelected(EventArgs e)
        {
            DateSelected?.Invoke(this, e);
        }

        protected virtual void OnDisplayMonthChanged(EventArgs e)
        {
            DisplayMonthChanged?.Invoke(this, e);
        }

        private void RecomputeGridStart()
        {
            int firstDayOfWeek = (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
            int offset = ((int)_displayMonth.DayOfWeek - firstDayOfWeek + 7) % 7;
            _gridStart = _displayMonth.AddDays(-offset);
        }

        private const int Pad = 8;
        private const int HeaderHeight = 36;
        private const int WeekdayHeight = 24;

        private float CellWidth => (Width - Pad * 2) / 7f;
        private float CellHeight => 30f;
        private float GridTop => Pad + HeaderHeight + WeekdayHeight;

        private RectangleF PrevButtonRect => new RectangleF(Width - Pad - 60, Pad + 4, 28, 28);
        private RectangleF NextButtonRect => new RectangleF(Width - Pad - 28, Pad + 4, 28, 28);

        private RectangleF DayRect(int index)
        {
            int row = index / 7;
            int col = index % 7;
            return new RectangleF(Pad + col * CellWidth, GridTop + row * CellHeight, CellWidth, CellHeight);
        }

        private int DayIndexAt(Point point)
        {
            if (point.Y < GridTop || point.Y > GridTop + 6 * CellHeight)
            {
                return -1;
            }

            int col = (int)((point.X - Pad) / CellWidth);
            int row = (int)((point.Y - GridTop) / CellHeight);
            if (col < 0 || col > 6 || row < 0 || row > 5)
            {
                return -1;
            }

            return row * 7 + col;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int header = PrevButtonRect.Contains(e.Location) ? 1 : (NextButtonRect.Contains(e.Location) ? 2 : 0);
            int index = DayIndexAt(e.Location);
            int day = 0;
            if (index >= 0)
            {
                DateTime date = _gridStart.AddDays(index);
                if (date.Month == _displayMonth.Month)
                {
                    day = date.Day;
                }
            }

            if (_hoverHeader != header || _hoverDay != day)
            {
                _hoverHeader = header;
                _hoverDay = day;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverHeader = 0;
            _hoverDay = 0;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (PrevButtonRect.Contains(e.Location))
            {
                DisplayMonth = _displayMonth.AddMonths(-1);
                return;
            }

            if (NextButtonRect.Contains(e.Location))
            {
                DisplayMonth = _displayMonth.AddMonths(1);
                return;
            }

            int index = DayIndexAt(e.Location);
            if (index >= 0)
            {
                DateTime date = _gridStart.AddDays(index);
                bool changed = !_selectedDate.HasValue || _selectedDate.Value != date;
                _selectedDate = date;
                if (date.Month != _displayMonth.Month)
                {
                    DisplayMonth = date;
                }

                if (changed)
                {
                    OnDateSelected(EventArgs.Empty);
                }

                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            FluentPalette p = Palette;

            using (var brush = new SolidBrush(p.AcrylicBackgroundFillDefault))
            {
                g.FillRectangle(brush, ClientRectangle);
            }

            // Header: month title + navigation buttons.
            string title = _displayMonth.ToString("Y", CultureInfo.CurrentCulture);
            using (var format = new StringFormat { LineAlignment = StringAlignment.Center })
            {
                FluentGraphics.DrawText(g, title, FluentTypography.BodyStrong, p.TextFillPrimary, new RectangleF(Pad + 4, Pad, Width - 80, HeaderHeight), format);
            }

            DrawHeaderButton(g, PrevButtonRect, 0xE76B, _hoverHeader == 1);
            DrawHeaderButton(g, NextButtonRect, 0xE76C, _hoverHeader == 2);

            // Weekday row.
            string[] dayNames = CultureInfo.CurrentCulture.DateTimeFormat.ShortestDayNames;
            int firstDayOfWeek = (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                for (int i = 0; i < 7; i++)
                {
                    string name = dayNames[(firstDayOfWeek + i) % 7];
                    FluentGraphics.DrawText(g, name, Font, p.TextFillSecondary, new RectangleF(Pad + i * CellWidth, Pad + HeaderHeight, CellWidth, WeekdayHeight), format);
                }
            }

            // Day grid.
            DateTime today = DateTime.Today;
            using (var centerFormat = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int i = 0; i < 42; i++)
                {
                    DateTime date = _gridStart.AddDays(i);
                    RectangleF cell = DayRect(i);
                    var inner = RectangleF.Inflate(cell, -3, -2);

                    bool inMonth = date.Month == _displayMonth.Month;
                    bool isToday = date == today;
                    bool isSelected = _selectedDate.HasValue && date == _selectedDate.Value;
                    bool isHover = inMonth && date.Day == _hoverDay;

                    if (isSelected)
                    {
                        using (var brush = new SolidBrush(p.SystemAccentColorPrimary))
                        {
                            FluentGraphics.FillRoundedRect(g, brush, inner, FluentGraphics.ControlCornerRadius);
                        }
                    }
                    else if (isToday)
                    {
                        using (var brush = new SolidBrush(p.SystemAccentColorPrimary))
                        {
                            float d = Math.Min(inner.Width, inner.Height);
                            g.FillEllipse(brush, inner.X + (inner.Width - d) / 2f, inner.Y + (inner.Height - d) / 2f, d, d);
                        }
                    }
                    else if (isHover)
                    {
                        using (var brush = new SolidBrush(AccentColor.Blend(p.SubtleFillSecondary, p.AcrylicBackgroundFillDefault)))
                        {
                            FluentGraphics.FillRoundedRect(g, brush, inner, FluentGraphics.ControlCornerRadius);
                        }
                    }

                    Color textColor;
                    if (isSelected || isToday)
                    {
                        textColor = p.TextOnAccentPrimary;
                    }
                    else if (!inMonth)
                    {
                        textColor = p.TextFillDisabled;
                    }
                    else
                    {
                        textColor = p.TextFillPrimary;
                    }

                    FluentGraphics.DrawText(g, date.Day.ToString(), Font, textColor, cell, centerFormat);
                }
            }
        }

        private void DrawHeaderButton(Graphics g, RectangleF rect, int glyph, bool hovered)
        {
            FluentPalette p = Palette;
            if (hovered)
            {
                using (var brush = new SolidBrush(AccentColor.Blend(p.SubtleFillSecondary, p.AcrylicBackgroundFillDefault)))
                {
                    FluentGraphics.FillRoundedRect(g, brush, rect, FluentGraphics.ControlCornerRadius);
                }
            }

            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph(glyph), FluentTypography.Icon(9f), p.TextFillPrimary, rect);
        }
    }

    /// <summary>
    /// Fluent calendar date picker:
    /// text shell + calendar glyph, flyout month calendar.
    /// </summary>
    public class FluentCalendarDatePicker : Control
    {
        /// <summary>Reports as a combo box that drops down a list.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.ComboBox);
        }

        private ThemeSubscription _themeSubscription;
        private DateTime? _selectedDate;
        private bool _hovered;
        private FluentPopupForm _popup;
        private string _placeholderText = "Pick a date";

        public event EventHandler DateSelected;

        protected override void OnPaintBackground(PaintEventArgs e) => ControlHelper.PaintFullBackground(this, e.Graphics);

        public FluentCalendarDatePicker()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Font = FluentTypography.Body;
            Size = new Size(200, 32);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DateTime? SelectedDate
        {
            get { return _selectedDate; }
            set
            {
                DateTime? day = value.HasValue ? value.Value.Date : (DateTime?)null;
                if (day == _selectedDate)
                {
                    return;
                }

                _selectedDate = day;
                OnDateSelected(EventArgs.Empty);
                Invalidate();
            }
        }

        [DefaultValue("Pick a date")]
        [Category("Fluent")]
        [Description("Text shown while no date is picked.")]
        public string PlaceholderText
        {
            get { return _placeholderText; }
            set { _placeholderText = value; Invalidate(); }
        }

        protected FluentPalette Palette => ApplicationThemeManager.Palette;

        protected virtual void OnDateSelected(EventArgs e)
        {
            DateSelected?.Invoke(this, e);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_themeSubscription == null)
            {
                _themeSubscription = new ThemeSubscription(this, () => Invalidate());
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                if (!Focused) Focus();
                OpenCalendar();
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return (keyData & Keys.KeyCode) == Keys.Space || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                OpenCalendar();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                _popup?.Close();
                e.Handled = true;
            }
        }

        private void OpenCalendar()
        {
            if (_popup != null || !Enabled)
            {
                return;
            }

            _popup = new FluentPopupForm();
            var calendar = new FluentCalendar
            {
                SelectedDate = _selectedDate,
                Location = new Point(4, 4)
            };
            calendar.DateSelected += (s, e) =>
            {
                SelectedDate = calendar.SelectedDate;
                _popup?.Close();
            };
            _popup.ClientSize = new Size(calendar.Width + 8, calendar.Height + 8);
            _popup.Controls.Add(calendar);
            _popup.FormClosed += (s, e) => { _popup = null; Invalidate(); };
            _popup.ShowBelow(this, _popup.Height, _popup.ClientSize.Width);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);

            Color fill = !Enabled
                ? ControlHelper.BlendOverParent(this, Palette.ControlFillDisabled)
                : (_hovered || _popup != null
                    ? ControlHelper.BlendOverParent(this, Palette.ControlFillSecondary)
                    : ControlHelper.BlendOverParent(this, Palette.ControlFillDefault));

            var bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (var brush = new SolidBrush(fill))
            {
                FluentGraphics.FillRoundedRect(g, brush, bounds, FluentGraphics.ControlCornerRadius);
            }

            FluentGraphics.DrawElevationBorder(g, bounds, FluentGraphics.ControlCornerRadius, Palette);

            bool hasDate = _selectedDate.HasValue;
            string text = hasDate ? _selectedDate.Value.ToString("d", CultureInfo.CurrentCulture) : _placeholderText;
            Color textColor = !Enabled ? Palette.TextFillDisabled : (hasDate ? Palette.TextFillPrimary : Palette.TextPlaceholder);
            using (var format = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                FluentGraphics.DrawText(g, text, Font, textColor, new RectangleF(12, 0, Width - 44, Height), format);
            }

            Color glyphColor = Enabled ? Palette.TextFillSecondary : Palette.TextFillDisabled;
            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph(0xE787), FluentTypography.Icon(11f), glyphColor, new RectangleF(Width - 28, (Height - 16) / 2f, 16, 16));

            if (Focused && ShowFocusCues && _popup == null)
            {
                FluentGraphics.DrawFocusVisual(g, new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f), FluentGraphics.ControlCornerRadius, Palette);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _popup?.Close();
                _themeSubscription?.Dispose();
                _themeSubscription = null;
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Fluent date picker: day / month / year segments,
    /// each opening a flyout list.
    /// </summary>
    public class FluentDatePicker : Control, IFluentAccessibleState
    {
        /// <summary>Reports as a combo box that drops down a list.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.ComboBox);
        }

        AccessibleStates IFluentAccessibleState.AccessibleStateExtras
        {
            get { return _popup != null ? AccessibleStates.Expanded : AccessibleStates.Collapsed; }
        }
        private ThemeSubscription _themeSubscription;
        private DateTime _selectedDate = DateTime.Today;
        private FluentPopupForm _popup;
        private int _hoverSegment; // 0 none, 1 day, 2 month, 3 year
        private int _activeSegment = 1;

        public event EventHandler DateSelected;

        protected override void OnPaintBackground(PaintEventArgs e) => ControlHelper.PaintFullBackground(this, e.Graphics);

        public FluentDatePicker()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Font = FluentTypography.Body;
            Size = new Size(260, 32);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DateTime SelectedDate
        {
            get { return _selectedDate; }
            set
            {
                if (_selectedDate != value)
                {
                    _selectedDate = value;
                    OnDateSelected(EventArgs.Empty);
                    Invalidate();
                }
            }
        }

        protected FluentPalette Palette => ApplicationThemeManager.Palette;

        protected virtual void OnDateSelected(EventArgs e)
        {
            DateSelected?.Invoke(this, e);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_themeSubscription == null)
            {
                _themeSubscription = new ThemeSubscription(this, () => Invalidate());
            }
        }

        private RectangleF SegmentRect(int segment)
        {
            float w = (Width - 1f) / 3f;
            return new RectangleF(0.5f + (segment - 1) * w, 0.5f, w, Height - 1f);
        }

        private int SegmentAt(Point point)
        {
            for (int i = 1; i <= 3; i++)
            {
                if (SegmentRect(i).Contains(point))
                {
                    return i;
                }
            }

            return 0;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int segment = SegmentAt(e.Location);
            if (_hoverSegment != segment)
            {
                _hoverSegment = segment;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverSegment = 0;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                if (!Focused) Focus();
                int segment = SegmentAt(e.Location);
                if (segment > 0)
                {
                    _activeSegment = segment;
                    Invalidate();
                    OpenSegment(segment);
                }
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Up:
                case Keys.Down:
                case Keys.Left:
                case Keys.Right:
                case Keys.Enter:
                case Keys.Space:
                case Keys.F4:
                case Keys.Escape:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        /// <summary>
        /// Segments step in place with the arrows and open their flyout with the same keys a mouse
        /// uses. Without this the control only answered the Tab key, so a keyboard user could reach
        /// it but never change the date it shows.
        /// </summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Enabled)
            {
                return;
            }

            switch (e.KeyCode)
            {
                case Keys.Left:
                    SelectSegment(Math.Max(1, _activeSegment - 1));
                    e.Handled = true;
                    break;
                case Keys.Right:
                    SelectSegment(Math.Min(3, _activeSegment + 1));
                    e.Handled = true;
                    break;
                case Keys.Up:
                    ShiftSegment(_activeSegment, 1);
                    e.Handled = true;
                    break;
                case Keys.Down:
                    ShiftSegment(_activeSegment, -1);
                    e.Handled = true;
                    break;
                case Keys.F4:
                case Keys.Enter:
                case Keys.Space:
                    OpenSegment(_activeSegment);
                    e.Handled = true;
                    break;
                case Keys.Escape:
                    if (_popup != null)
                    {
                        _popup.Close();
                        e.Handled = true;
                    }

                    break;
            }
        }

        private void SelectSegment(int segment)
        {
            if (_activeSegment != segment)
            {
                _activeSegment = segment;
                Invalidate();
            }
        }

        private void ShiftSegment(int segment, int delta)
        {
            DateTime date = _selectedDate;
            if (segment == 1)
            {
                // Day is bounded by the month it belongs to, so stepping off the end rolls the
                // month instead of throwing on a nonexistent day.
                date = date.AddDays(delta);
            }
            else if (segment == 2)
            {
                date = date.AddMonths(delta);
            }
            else
            {
                date = date.AddYears(delta);
            }

            SelectedDate = date;
            Invalidate();
        }

        private void OpenSegment(int segment)
        {
            _popup?.Close();

            var items = new List<object>();
            int selected = 0;

            if (segment == 1)
            {
                int days = DateTime.DaysInMonth(_selectedDate.Year, _selectedDate.Month);
                for (int d = 1; d <= days; d++) items.Add(d);
                selected = _selectedDate.Day - 1;
            }
            else if (segment == 2)
            {
                string[] names = CultureInfo.CurrentCulture.DateTimeFormat.MonthNames;
                for (int m = 0; m < 12; m++) items.Add(names[m]);
                selected = _selectedDate.Month - 1;
            }
            else
            {
                for (int y = _selectedDate.Year - 50; y <= _selectedDate.Year + 50; y++) items.Add(y);
                selected = 50;
            }

            _popup = new FluentPopupForm();
            var list = new FluentDropDownList
            {
                Items = items,
                SelectedIndex = selected,
                Dock = DockStyle.Fill
            };
            list.ItemClicked += (s, e) =>
            {
                int index = list.SelectedIndex;
                DateTime date = _selectedDate;
                if (segment == 1)
                {
                    date = new DateTime(date.Year, date.Month, index + 1);
                }
                else if (segment == 2)
                {
                    int day = Math.Min(date.Day, DateTime.DaysInMonth(date.Year, index + 1));
                    date = new DateTime(date.Year, index + 1, day);
                }
                else
                {
                    int year = (int)items[index];
                    int day = Math.Min(date.Day, DateTime.DaysInMonth(year, date.Month));
                    date = new DateTime(year, date.Month, day);
                }

                SelectedDate = date;
                _popup?.Close();
            };
            _popup.Padding = new Padding(4);
            _popup.Controls.Add(list);
            _popup.FormClosed += (s, e) => { _popup = null; Invalidate(); };

            RectangleF rect = SegmentRect(segment);
            int height = Math.Min(items.Count * list.ItemHeight + 8, 320);
            Point screen = PointToScreen(new Point((int)rect.X, Height));
            Screen area = Screen.FromControl(this);
            if (screen.Y + height > area.WorkingArea.Bottom)
            {
                screen = PointToScreen(new Point((int)rect.X, -height));
            }

            _popup.Bounds = new Rectangle(screen, new Size((int)rect.Width + 8, height));
            _popup.Show(FindForm());
            list.Focus();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);

            var bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color shellFill = ControlHelper.BlendOverParent(this, Enabled ? Palette.ControlFillDefault : Palette.ControlFillDisabled);
            using (var brush = new SolidBrush(shellFill))
            {
                FluentGraphics.FillRoundedRect(g, brush, bounds, FluentGraphics.ControlCornerRadius);
            }

            string[] texts =
            {
                _selectedDate.Day.ToString(),
                CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(_selectedDate.Month),
                _selectedDate.Year.ToString()
            };

            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                for (int i = 1; i <= 3; i++)
                {
                    RectangleF rect = SegmentRect(i);
                    if (Enabled && (_hoverSegment == i || (Focused && _activeSegment == i)))
                    {
                        using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, Palette.ControlFillSecondary)))
                        {
                            FluentGraphics.FillRoundedRect(g, brush, RectangleF.Inflate(rect, -2, -2), FluentGraphics.ControlCornerRadius);
                        }
                    }

                    Color textColor = Enabled ? Palette.TextFillPrimary : Palette.TextFillDisabled;
                    FluentGraphics.DrawText(g, texts[i - 1], Font, textColor, rect, format);

                    if (i < 3)
                    {
                        using (var pen = new Pen(Palette.DividerStrokeDefault, 1f))
                        {
                            g.DrawLine(pen, rect.Right, 6, rect.Right, Height - 6);
                        }
                    }
                }
            }

            FluentGraphics.DrawElevationBorder(g, bounds, FluentGraphics.ControlCornerRadius, Palette);

            if (Focused && ShowFocusCues && _popup == null)
            {
                FluentGraphics.DrawFocusVisual(g, new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f), FluentGraphics.ControlCornerRadius, Palette);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _popup?.Close();
                _themeSubscription?.Dispose();
                _themeSubscription = null;
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Date-and-time field: a shell showing the value in a format string, with a flyout that carries a
    /// month calendar beside hour / minute (/ second) columns and a confirm row.
    /// <para>
    /// The flyout works on a draft: picking a day or a time only moves the draft, and the field keeps
    /// the old value until OK commits it, so closing the flyout by clicking away discards the change.
    /// Unlike <see cref="FluentCalendarWithClock"/>, which is a panel you embed, this is the compact
    /// form you drop into a form row.
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("DateTimeSelected")]
    [DefaultProperty("SelectedDateTime")]
    public class FluentDateTimePicker : Control
    {
        /// <summary>Reports as a combo box that drops down a list.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.ComboBox);
        }

        private const int CalendarWidth = 280;
        private const int CalendarHeight = 292;
        private const int ColumnWidth = 56;
        private const int ColumnGap = 4;
        private const int ListHeight = 236;
        private const int FooterGap = 8;
        private const int ButtonWidth = 78;
        private const int ButtonHeight = 30;
        private const int ButtonGap = 8;
        private const int Pad = 4;
        private const int GlyphSize = 16;
        private const int TextLeftIndent = 12;
        private const int GlyphRightInset = 28;

        private ThemeSubscription _themeSubscription;
        private FluentPopupForm _popup;
        private FluentCalendar _calendar;
        private FluentDropDownList _hourList;
        private FluentDropDownList _minuteList;
        private FluentDropDownList _secondList;
        private DateTime? _selectedDateTime;
        private DateTime _draft;
        private bool _syncing;
        private bool _hovered;
        private string _placeholderText = "Pick a date and time";
        private string _dateFormat = "g";
        private string _confirmText = "OK";
        private string _cancelText = "Cancel";
        private DateTime? _minDate;
        private DateTime? _maxDate;
        private int _minuteIncrement = 1;
        private bool _showSeconds;

        /// <summary>Raised when the value changes, whether by OK, by code, or by <see cref="Clear"/>.</summary>
        public event EventHandler DateTimeSelected;

        protected override void OnPaintBackground(PaintEventArgs e) => ControlHelper.PaintFullBackground(this, e.Graphics);

        public FluentDateTimePicker()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Font = FluentTypography.Body;
            Size = new Size(240, 32);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        /// <summary>The picked date and time; null means nothing picked. Writes are folded into the allowed range.</summary>
        [Browsable(false)]
        [DefaultValue(null)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DateTime? SelectedDateTime
        {
            get { return _selectedDateTime; }
            set
            {
                DateTime? folded = value.HasValue ? ClampToRange(value.Value) : (DateTime?)null;
                if (folded == _selectedDateTime)
                {
                    return;
                }

                _selectedDateTime = folded;
                OnDateTimeSelected(EventArgs.Empty);
                Invalidate();
            }
        }

        /// <summary>Text shown while nothing is picked.</summary>
        [DefaultValue("Pick a date and time")]
        [Category("Fluent")]
        [Localizable(true)]
        [Description("Text shown while nothing is picked.")]
        public string PlaceholderText
        {
            get { return _placeholderText; }
            set
            {
                _placeholderText = value ?? string.Empty;
                Invalidate();
            }
        }

        /// <summary>The format string the value is rendered with, defaulting to the current culture's short date plus short time.</summary>
        [DefaultValue("g")]
        [Category("Fluent")]
        [Description("Format string used to show the value.")]
        public string DateFormat
        {
            get { return _dateFormat; }
            set
            {
                _dateFormat = string.IsNullOrEmpty(value) ? "g" : value;
                Invalidate();
            }
        }

        /// <summary>Earliest pickable date and time; null leaves the lower end open.</summary>
        [DefaultValue(null)]
        [Category("Fluent")]
        [Description("Earliest pickable date and time.")]
        public DateTime? MinDate
        {
            get { return _minDate; }
            set
            {
                _minDate = value;
                FoldIntoRange();
            }
        }

        /// <summary>Latest pickable date and time; null leaves the upper end open. A range that crosses folds to the upper end.</summary>
        [DefaultValue(null)]
        [Category("Fluent")]
        [Description("Latest pickable date and time.")]
        public DateTime? MaxDate
        {
            get { return _maxDate; }
            set
            {
                _maxDate = value;
                FoldIntoRange();
            }
        }

        /// <summary>Whether the flyout carries a seconds column; off zeroes the seconds on commit.</summary>
        [DefaultValue(false)]
        [Category("Fluent")]
        [Description("Whether the flyout shows a seconds column.")]
        public bool ShowSeconds
        {
            get { return _showSeconds; }
            set
            {
                if (_showSeconds == value)
                {
                    return;
                }

                _showSeconds = value;
                Invalidate();
            }
        }

        /// <summary>Step between the minutes column entries, for example 15 for 00 / 15 / 30 / 45, clamped into [1, 60].</summary>
        [DefaultValue(1)]
        [Category("Fluent")]
        [Description("Step between the minutes column entries.")]
        public int MinuteIncrement
        {
            get { return _minuteIncrement; }
            set { _minuteIncrement = Math.Max(1, Math.Min(value, 60)); }
        }

        /// <summary>Caption of the commit button.</summary>
        [DefaultValue("OK")]
        [Category("Fluent")]
        [Localizable(true)]
        [Description("Caption of the commit button.")]
        public string ConfirmText
        {
            get { return _confirmText; }
            set
            {
                _confirmText = value ?? string.Empty;
                Invalidate();
            }
        }

        /// <summary>Caption of the dismiss button.</summary>
        [DefaultValue("Cancel")]
        [Category("Fluent")]
        [Localizable(true)]
        [Description("Caption of the dismiss button.")]
        public string CancelText
        {
            get { return _cancelText; }
            set
            {
                _cancelText = value ?? string.Empty;
                Invalidate();
            }
        }

        protected FluentPalette Palette => ApplicationThemeManager.Palette;

        protected virtual void OnDateTimeSelected(EventArgs e)
        {
            DateTimeSelected?.Invoke(this, e);
        }

        /// <summary>Drops the value and shows the placeholder again.</summary>
        public void Clear()
        {
            SelectedDateTime = null;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_themeSubscription == null)
            {
                _themeSubscription = new ThemeSubscription(this, () => Invalidate());
            }
        }

        /// <summary>Folds the picked value into a range that moved underneath it.</summary>
        private void FoldIntoRange()
        {
            if (_selectedDateTime.HasValue && ClampToRange(_selectedDateTime.Value) != _selectedDateTime.Value)
            {
                SelectedDateTime = _selectedDateTime.Value;
            }

            Invalidate();
        }

        /// <summary>Folds a value into the allowed range: the day moves first, then the time of day.</summary>
        private DateTime ClampToRange(DateTime value)
        {
            DateTime result = value;
            if (_minDate.HasValue && result.Date < _minDate.Value.Date)
            {
                result = WithTime(_minDate.Value.Date, result.TimeOfDay);
            }

            if (_maxDate.HasValue && result.Date > _maxDate.Value.Date)
            {
                result = WithTime(_maxDate.Value.Date, result.TimeOfDay);
            }

            if (_minDate.HasValue && result < _minDate.Value)
            {
                result = _minDate.Value;
            }

            if (_maxDate.HasValue && result > _maxDate.Value)
            {
                result = _maxDate.Value;
            }

            return result;
        }

        /// <summary>A day plus a time of day, kept inside <see cref="DateTime.MaxValue"/>.</summary>
        private static DateTime WithTime(DateTime day, TimeSpan time)
        {
            TimeSpan room = DateTime.MaxValue - day;
            return day.Add(time > room ? room : time);
        }

        /// <summary>The minutes column is stepped, so a minute is located at the slot that starts at or before it.</summary>
        private int MinuteIndexOf(int minute)
        {
            int increment = MinuteIncrement;
            int index = minute / increment;
            int last = (59 + increment) / increment - 1;
            return index > last ? last : index;
        }

        private int MinuteAt(int index)
        {
            return index * MinuteIncrement;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                if (!Focused) Focus();
                OpenDropDown();
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return (keyData & Keys.KeyCode) == Keys.Space || (keyData & Keys.KeyCode) == Keys.F4
                || (keyData & Keys.KeyCode) == Keys.Down || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_popup == null && SelectedDateTime.HasValue && (e.KeyCode == Keys.Delete || e.KeyCode == Keys.Back))
            {
                Clear();
                e.Handled = true;
                return;
            }

            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter || e.KeyCode == Keys.F4 || e.KeyCode == Keys.Down)
            {
                OpenDropDown();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                _popup?.Close();
                e.Handled = true;
            }
        }

        /// <summary>
        /// Opens the flyout. The draft starts from the picked value, or from now while nothing is
        /// picked, lined up with the minutes step so the columns show a selectable combination.
        /// </summary>
        public void OpenDropDown()
        {
            if (_popup != null || !Enabled)
            {
                return;
            }

            DateTime seed = _selectedDateTime ?? DateTime.Now;
            int minute = MinuteIndexOf(seed.Minute) * MinuteIncrement;
            _draft = ClampToRange(new DateTime(seed.Year, seed.Month, seed.Day, seed.Hour, minute,
                _showSeconds ? seed.Second : 0));

            _popup = new FluentPopupForm();
            _calendar = new FluentCalendar
            {
                SelectedDate = _draft.Date,
                Bounds = new Rectangle(Pad, Pad, CalendarWidth, CalendarHeight)
            };
            _calendar.DateSelected += OnDraftCalendarSelected;

            _hourList = BuildColumn(HourItems(), _draft.Hour, Pad);
            _minuteList = BuildColumn(MinuteItems(), MinuteIndexOf(_draft.Minute), Pad + ColumnWidth + ColumnGap);
            _hourList.ItemClicked += OnDraftColumnClicked;
            _minuteList.ItemClicked += OnDraftColumnClicked;

            int columnsWidth = 2 * ColumnWidth + ColumnGap;
            if (_showSeconds)
            {
                _secondList = BuildColumn(SecondItems(), _draft.Second, Pad + 2 * (ColumnWidth + ColumnGap));
                _secondList.ItemClicked += OnDraftColumnClicked;
                columnsWidth = 3 * ColumnWidth + 2 * ColumnGap;
            }

            var confirm = new FluentButton
            {
                Appearance = ControlAppearance.Primary,
                Text = _confirmText,
                Bounds = new Rectangle(Pad, Pad + CalendarHeight + FooterGap, ButtonWidth, ButtonHeight)
            };
            confirm.Click += OnConfirmClick;

            var cancel = new FluentButton
            {
                Appearance = ControlAppearance.Secondary,
                Text = _cancelText,
                Bounds = new Rectangle(Pad + ButtonWidth + ButtonGap, Pad + CalendarHeight + FooterGap, ButtonWidth, ButtonHeight)
            };
            cancel.Click += OnCancelClick;

            var parts = new List<Control> { _calendar, _hourList, _minuteList, confirm, cancel };
            if (_secondList != null)
            {
                parts.Add(_secondList);
            }

            _popup.ClientSize = new Size(Pad * 2 + CalendarWidth + ColumnGap + columnsWidth,
                Pad * 2 + CalendarHeight + FooterGap + ButtonHeight);
            _popup.Controls.AddRange(parts.ToArray());
            _popup.FormClosed += (s, e) => OnDropDownClosed();

            // The columns and the calendar keep focus inside the flyout, so Enter and Escape have to
            // be read there. Without preview they reached the list box first and a keyboard user had
            // to leave the flyout and click the button.
            _popup.KeyPreview = true;
            _popup.KeyDown += (s, e) =>
            {
                // A column list commits its own highlighted row with Enter, so the dialog only
                // takes the key when focus is not sitting on one of them.
                bool onColumn = _popup.ActiveControl is FluentDropDownList;
                if (e.KeyCode == Keys.Space || (e.KeyCode == Keys.Enter && !onColumn))
                {
                    OnConfirmClick(confirm, EventArgs.Empty);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    OnCancelClick(cancel, EventArgs.Empty);
                    e.Handled = true;
                }
            };

            _popup.ShowBelow(this, _popup.Height, _popup.ClientSize.Width);
            Invalidate();
        }

        private FluentDropDownList BuildColumn(List<object> items, int selectedIndex, int x)
        {
            var list = new FluentDropDownList
            {
                Items = items,
                Bounds = new Rectangle(x, Pad, ColumnWidth, ListHeight)
            };

            // Set after the bounds: the list scrolls the selection into view only once it knows its height.
            list.SelectedIndex = Math.Max(0, Math.Min(selectedIndex, items.Count - 1));
            return list;
        }

        private static List<object> HourItems()
        {
            var items = new List<object>();
            for (int h = 0; h < 24; h++)
            {
                items.Add(h.ToString("00", CultureInfo.CurrentCulture));
            }

            return items;
        }

        private List<object> MinuteItems()
        {
            var items = new List<object>();
            for (int m = 0; m < 60; m += MinuteIncrement)
            {
                items.Add(m.ToString("00", CultureInfo.CurrentCulture));
            }

            return items;
        }

        private static List<object> SecondItems()
        {
            var items = new List<object>();
            for (int s = 0; s < 60; s++)
            {
                items.Add(s.ToString("00", CultureInfo.CurrentCulture));
            }

            return items;
        }

        private void OnDraftCalendarSelected(object sender, EventArgs e)
        {
            if (_syncing || _calendar == null)
            {
                return;
            }

            DateTime? picked = _calendar.SelectedDate;
            if (!picked.HasValue)
            {
                return;
            }

            _draft = ClampToRange(WithTime(picked.Value.Date, _draft.TimeOfDay));
            ReflectDraft();
        }

        private void OnDraftColumnClicked(object sender, EventArgs e)
        {
            if (_syncing)
            {
                return;
            }

            int hour = PickedIndex(_hourList, _draft.Hour);
            int minute = MinuteAt(PickedIndex(_minuteList, MinuteIndexOf(_draft.Minute)));
            int second = _secondList == null ? 0 : PickedIndex(_secondList, _draft.Second);
            _draft = ClampToRange(WithTime(_draft.Date, new TimeSpan(hour, minute, second)));
            ReflectDraft();
        }

        private static int PickedIndex(FluentDropDownList list, int fallback)
        {
            if (list == null || list.SelectedIndex < 0)
            {
                return fallback;
            }

            return list.SelectedIndex;
        }

        /// <summary>
        /// Writes the draft back into the calendar and the columns, so a draft the range moved shows
        /// where it actually landed rather than where it was clicked.
        /// </summary>
        private void ReflectDraft()
        {
            _syncing = true;
            try
            {
                if (_calendar != null)
                {
                    _calendar.SelectedDate = _draft.Date;
                }

                if (_hourList != null)
                {
                    _hourList.SelectedIndex = _draft.Hour;
                }

                if (_minuteList != null)
                {
                    _minuteList.SelectedIndex = MinuteIndexOf(_draft.Minute);
                }

                if (_secondList != null)
                {
                    _secondList.SelectedIndex = _draft.Second;
                }
            }
            finally
            {
                _syncing = false;
            }
        }

        private void OnConfirmClick(object sender, EventArgs e)
        {
            SelectedDateTime = _draft;
            _popup?.Close();
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            _popup?.Close();
        }

        /// <summary>Drops the references to the flyout parts so the next open builds them again.</summary>
        private void OnDropDownClosed()
        {
            _popup = null;
            _calendar = null;
            _hourList = null;
            _minuteList = null;
            _secondList = null;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);

            Color fill = !Enabled
                ? ControlHelper.BlendOverParent(this, Palette.ControlFillDisabled)
                : (_hovered || _popup != null
                    ? ControlHelper.BlendOverParent(this, Palette.ControlFillSecondary)
                    : ControlHelper.BlendOverParent(this, Palette.ControlFillDefault));

            var bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (var brush = new SolidBrush(fill))
            {
                FluentGraphics.FillRoundedRect(g, brush, bounds, FluentGraphics.ControlCornerRadius);
            }

            FluentGraphics.DrawElevationBorder(g, bounds, FluentGraphics.ControlCornerRadius, Palette);

            bool picked = _selectedDateTime.HasValue;
            string text = picked ? _selectedDateTime.Value.ToString(DateFormat, CultureInfo.CurrentCulture) : _placeholderText;
            Color textColor = !Enabled ? Palette.TextFillDisabled : (picked ? Palette.TextFillPrimary : Palette.TextPlaceholder);
            using (var format = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                FluentGraphics.DrawText(g, text, Font, textColor,
                    new RectangleF(TextLeftIndent, 0, Math.Max(1f, Width - TextLeftIndent - GlyphRightInset), Height), format);
            }

            Color glyphColor = Enabled ? Palette.TextFillSecondary : Palette.TextFillDisabled;
            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)SymbolRegular.CalendarClock24), FluentTypography.IconRegular(11f), glyphColor,
                new RectangleF(Width - GlyphRightInset, (Height - GlyphSize) / 2f, GlyphSize, GlyphSize));

            if (Focused && ShowFocusCues && _popup == null)
            {
                FluentGraphics.DrawFocusVisual(g, new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f), FluentGraphics.ControlCornerRadius, Palette);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _popup?.Close();
                _themeSubscription?.Dispose();
                _themeSubscription = null;
            }

            base.Dispose(disposing);
        }
    }
}
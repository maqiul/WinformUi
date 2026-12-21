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
    /// Date and time picker in one surface: a month grid on the left, a dial and hour/minute fields on
    /// the right, so one appointment is picked without leaving the panel. The grid is
    /// drawn by the panel itself, so the whole control is one piece of layout rather than a bag of children.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SelectedDateTimeChanged")]
    [DefaultProperty("SelectedDateTime")]
    public class FluentCalendarWithClock : Panel
    {
        /// <summary>Reports as a layout region rather than an unlabelled client area.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.Pane);
        }

        private const int HeaderHeight = 30;
        private const int WeekRowHeight = 22;
        private const int CellRows = 6;
        private const int TimeRowHeight = 34;
        private const int ButtonHeight = 30;
        private const int ColumnGap = 12;
        private const int ArrowWidth = 26;
        private const int MaximumCachedBrushes = 64;
        private static readonly DateTime DefaultMin = new DateTime(1900, 1, 1);
        private static readonly DateTime DefaultMax = new DateTime(2100, 12, 31);

        private ThemeSubscription _themeSubscription;
        private readonly FluentClock _clock;
        private readonly FluentButton _ok;
        private readonly FluentButton _cancel;

        // The day text cycles through four tokens per pass, so its brushes are keyed per color.
        private readonly StringFormat _cellFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap
        };
        private readonly Dictionary<int, SolidBrush> _brushes = new Dictionary<int, SolidBrush>();
        private Pen _todayPen;
        private Pen _fieldPen;
        private readonly Rectangle[] _dayCells = new Rectangle[42];
        private readonly DateTime[] _monthDays = new DateTime[42];
        private Rectangle _content = Rectangle.Empty;
        private Rectangle _column = Rectangle.Empty;
        private Rectangle _previousMonth = Rectangle.Empty;
        private Rectangle _nextMonth = Rectangle.Empty;
        private Rectangle _todayButton = Rectangle.Empty;
        private Rectangle _hourBox = Rectangle.Empty;
        private Rectangle _minuteBox = Rectangle.Empty;
        private Rectangle _hourUp = Rectangle.Empty;
        private Rectangle _hourDown = Rectangle.Empty;
        private Rectangle _minuteUp = Rectangle.Empty;
        private Rectangle _minuteDown = Rectangle.Empty;
        private DateTime _selected = DateTime.Today;
        private DateTime _visible = DateTime.Today;
        private DateTime _minDate = DefaultMin;
        private DateTime _maxDate = DefaultMax;
        private int _hour;
        private int _minute;
        private int _activeField;
        private int _hoverDay = -1;
        private bool _showClock = true;
        private bool _showConfirmButtons = true;
        private bool _selectTimeOnConfirm = true;

        /// <summary>Raised when the date or the time part changes.</summary>
        public event EventHandler SelectedDateTimeChanged;

        /// <summary>Raised when the confirm button is pressed.</summary>
        public event EventHandler Confirmed;

        /// <summary>Raised when the cancel button is pressed.</summary>
        public event EventHandler Cancelled;

        public FluentCalendarWithClock()
        {
            Size = new Size(460, 320);
            MinimumSize = new Size(320, 240);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            TabStop = false;

            _clock = new FluentClock
            {
                Name = "clock",
                ShowDigital = false,
                ShowSeconds = false,
                UseSystemTime = false,
                TabStop = false
            };
            Controls.Add(_clock);

            _ok = new FluentButton
            {
                Name = "ok",
                Text = "OK",
                Appearance = ControlAppearance.Primary,
                Size = new Size(84, ButtonHeight),
                Visible = true,
                TabStop = true
            };
            _ok.Click += delegate { Raise(Confirmed); };
            Controls.Add(_ok);

            _cancel = new FluentButton
            {
                Name = "cancel",
                Text = "Cancel",
                Appearance = ControlAppearance.Secondary,
                Size = new Size(84, ButtonHeight),
                Visible = true,
                TabStop = true
            };
            _cancel.Click += delegate { Raise(Cancelled); };
            Controls.Add(_cancel);

            ApplyTheme();
        }

        /// <summary>Date and time picked by the control.</summary>
        [Category("Data")]
        [Description("Date and time picked by the control.")]
        public DateTime SelectedDateTime
        {
            get { return _selected.Date.Add(new TimeSpan(_hour, _minute, 0)); }
            set
            {
                DateTime clamped = Clamp(value);
                _selected = clamped.Date;
                _hour = clamped.Hour;
                _minute = clamped.Minute;
                _visible = _selected;
                SyncClock();
                Invalidate();
                Raise(SelectedDateTimeChanged);
            }
        }

        private bool ShouldSerializeSelectedDateTime()
        {
            return SelectedDateTime != DateTime.Today;
        }

        private void ResetSelectedDateTime()
        {
            SelectedDateTime = DateTime.Today;
        }

        /// <summary>Earliest selectable day.</summary>
        [Category("Data")]
        [Description("Earliest selectable day.")]
        public DateTime MinDate
        {
            get { return _minDate; }
            set
            {
                _minDate = value.Date;
                if (_maxDate.Date < _minDate.Date)
                {
                    _maxDate = _minDate.Date;
                }

                FoldSelection();
                Invalidate();
            }
        }

        private bool ShouldSerializeMinDate()
        {
            return _minDate.Date != DefaultMin.Date;
        }

        private void ResetMinDate()
        {
            MinDate = DefaultMin;
        }

        /// <summary>Latest selectable day.</summary>
        [Category("Data")]
        [Description("Latest selectable day.")]
        public DateTime MaxDate
        {
            get { return _maxDate; }
            set
            {
                _maxDate = value.Date;
                if (_minDate.Date > _maxDate.Date)
                {
                    _minDate = _maxDate.Date;
                }

                FoldSelection();
                Invalidate();
            }
        }

        private bool ShouldSerializeMaxDate()
        {
            return _maxDate.Date != DefaultMax.Date;
        }

        private void ResetMaxDate()
        {
            MaxDate = DefaultMax;
        }

        /// <summary>Whether the dial and the time fields are shown next to the grid.</summary>
        [DefaultValue(true)]
        [Category("Appearance")]
        [Description("Whether the dial and the time fields are shown next to the grid.")]
        public bool ShowClock
        {
            get { return _showClock; }
            set
            {
                _showClock = value;
                _clock.Visible = value;
                _ok.Visible = _showConfirmButtons;
                _cancel.Visible = _showConfirmButtons;
                PerformLayout();
                Invalidate();
            }
        }

        /// <summary>Whether the confirm and cancel row is shown under the dial.</summary>
        [DefaultValue(true)]
        [Category("Appearance")]
        [Description("Whether the confirm and cancel row is shown under the dial.")]
        public bool ShowConfirmButtons
        {
            get { return _showConfirmButtons; }
            set
            {
                _showConfirmButtons = value;
                _ok.Visible = value;
                _cancel.Visible = value;
                PerformLayout();
                Invalidate();
            }
        }

        /// <summary>Whether the dial follows the picked time instead of the system clock.</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Whether the dial follows the picked time instead of the system clock.")]
        public bool SelectTimeOnConfirm
        {
            get { return _selectTimeOnConfirm; }
            set
            {
                _selectTimeOnConfirm = value;
                _clock.UseSystemTime = !value;
                SyncClock();
            }
        }

        /// <summary>Caption of the confirm button.</summary>
        [Category("Appearance")]
        [Localizable(true)]
        [DefaultValue("OK")]
        [Description("Caption of the confirm button.")]
        public string ConfirmText
        {
            get { return _ok.Text; }
            set { _ok.Text = value; PerformLayout(); }
        }

        /// <summary>Caption of the cancel button.</summary>
        [Category("Appearance")]
        [Localizable(true)]
        [DefaultValue("Cancel")]
        [Description("Caption of the cancel button.")]
        public string CancelText
        {
            get { return _cancel.Text; }
            set { _cancel.Text = value; PerformLayout(); }
        }

        /// <summary>Month the grid is showing.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DateTime VisibleMonth
        {
            get { return new DateTime(_visible.Year, _visible.Month, 1); }
        }

        /// <summary>
        /// Moves the grid one month back, stopping at the month that holds the earliest selectable day.
        /// </summary>
        public void PreviousMonth()
        {
            StepMonth(-1);
        }

        /// <summary>Moves the grid one month forward, stopping at the month that holds the latest day.</summary>
        public void NextMonth()
        {
            StepMonth(1);
        }

        private void StepMonth(int months)
        {
            DateTime first = new DateTime(_visible.Year, _visible.Month, 1);
            DateTime target = first.AddMonths(months);
            if (target.AddMonths(1).AddDays(-1).Date < _minDate.Date || target.Date > _maxDate.Date)
            {
                return;
            }

            _visible = target;
            Invalidate();
        }

        /// <summary>Shows the current month and selects today.</summary>
        public void SelectToday()
        {
            SelectedDateTime = DateTime.Today.Add(SelectedDateTime.TimeOfDay);
        }

        /// <summary>Adds hours to the picked time, carrying into the next or previous day.</summary>
        public void AddHours(int hours)
        {
            if (hours != 0)
            {
                StepTime(TimeSpan.FromHours(hours));
            }
        }

        /// <summary>Adds minutes to the picked time, carrying into the hour and the day.</summary>
        public void AddMinutes(int minutes)
        {
            if (minutes != 0)
            {
                StepTime(TimeSpan.FromMinutes(minutes));
            }
        }

        private void StepTime(TimeSpan delta)
        {
            DateTime target = SelectedDateTime + delta;
            DateTime day = target.Date;
            if (day < _minDate.Date)
            {
                day = _minDate.Date;
                target = day.Add(target.TimeOfDay);
            }
            else if (day > _maxDate.Date)
            {
                day = _maxDate.Date;
                target = day.Add(target.TimeOfDay);
            }

            if ((day - _selected.Date).Days != 0)
            {
                _selected = day;
                _visible = day;
            }

            _hour = target.Hour;
            _minute = target.Minute;
            CommitTime();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_themeSubscription == null)
            {
                _themeSubscription = new ThemeSubscription(this, delegate
                {
                    ApplyTheme();
                    Invalidate();
                });
            }

            ApplyTheme();
            PerformLayout();
            Invalidate();
        }

        private void ApplyTheme()
        {
            BackColor = ApplicationThemeManager.Palette.ApplicationBackground;
            ForeColor = ApplicationThemeManager.Palette.TextFillPrimary;
        }

        /// <summary>Folds the picked day back into the range after the bounds move.</summary>
        private bool FoldSelection()
        {
            DateTime day = _selected.Date;
            if (day >= _minDate.Date && day <= _maxDate.Date)
            {
                return false;
            }

            _selected = day < _minDate.Date ? _minDate.Date : _maxDate.Date;
            _visible = _selected;
            SyncClock();
            Raise(SelectedDateTimeChanged);
            return true;
        }

        private DateTime Clamp(DateTime value)
        {
            DateTime date = value.Date;
            if (date < _minDate.Date)
            {
                return _minDate.Date.Add(value.TimeOfDay);
            }

            return date > _maxDate.Date ? _maxDate.Date.Add(value.TimeOfDay) : value;
        }

        private void SyncClock()
        {
            if (_selectTimeOnConfirm)
            {
                _clock.Time = SelectedDateTime;
            }
        }

        private void CommitTime()
        {
            SyncClock();
            Invalidate();
            Raise(SelectedDateTimeChanged);
        }

        private void Raise(EventHandler handler)
        {
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (_clock == null || _ok == null || _cancel == null)
            {
                return;
            }

            Padding pad = PaddingIfSet();
            GridArea();
            int buttons = _showConfirmButtons ? ButtonHeight + Scale(8) : 0;
            int time = _showClock ? 2 * Scale(TimeRowHeight) + Scale(16) : 0;
            int dialHeight = Math.Max(1, _column.Height - buttons - time);
            int dialSide = Math.Max(1, Math.Min(dialHeight, _column.Width));
            _clock.Bounds = new Rectangle(_column.Left + (_column.Width - dialSide) / 2,
                _column.Top + time, dialSide, dialSide);
            if (_showConfirmButtons)
            {
                int top = ClientSize.Height - pad.Bottom - ButtonHeight;
                _cancel.Bounds = new Rectangle(ClientSize.Width - pad.Right - _cancel.Width, top,
                    _cancel.Width, ButtonHeight);
                _ok.Bounds = new Rectangle(_cancel.Left - Scale(8) - _ok.Width, top, _ok.Width, ButtonHeight);
            }
        }

        /// <summary>
        /// Left grid rectangle, recording the content area and the right column along the way so the
        /// painted time fields and the arranged dial divide the same space.
        /// </summary>
        private Rectangle GridArea()
        {
            Padding pad = PaddingIfSet();
            _content = new Rectangle(pad.Left, pad.Top,
                Math.Max(1, ClientSize.Width - pad.Horizontal),
                Math.Max(1, ClientSize.Height - pad.Vertical));
            if (!_showClock)
            {
                _column = new Rectangle(_content.Right, _content.Top, 1, _content.Height);
                return _content;
            }

            int gap = Scale(ColumnGap);
            int arrows = Scale(ArrowWidth);
            int narrowest = arrows + Scale(34) + gap;
            int width = Math.Max(Scale(180), (int)Math.Round(_content.Width * 0.58d));
            width = Math.Min(width, Math.Max(1, _content.Width - gap - narrowest));
            var grid = new Rectangle(_content.Left, _content.Top, width, _content.Height);
            _column = new Rectangle(grid.Right + gap, _content.Top,
                Math.Max(1, _content.Right - grid.Right - gap), _content.Height);
            return grid;
        }

        private Padding PaddingIfSet()
        {
            Padding pad = Padding;
            return pad == Padding.Empty ? new Padding(10) : pad;
        }

        private int Scale(int value)
        {
            return ControlHelper.Scale(this, value);
        }

        private float ScaleF(float value)
        {
            return ControlHelper.ScaleF(this, value);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // Retiring the table between paints keeps a churning palette bounded without disposing a live brush.
            if (_brushes.Count > MaximumCachedBrushes)
            {
                ClearBrushes();
            }

            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            PaintGrid(g, GridArea());
            if (_showClock)
            {
                PaintTime(g);
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
        }

        private void PaintGrid(Graphics g, Rectangle area)
        {
            FluentPalette palette = ApplicationThemeManager.Palette;
            DateTime first = new DateTime(_visible.Year, _visible.Month, 1);
            int offset = (int)first.DayOfWeek - (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
            if (offset < 0)
            {
                offset += 7;
            }

            DateTime start = first.AddDays(-offset);
            int header = Scale(HeaderHeight);
            int weekRow = Scale(WeekRowHeight);
            int cellHeight = Math.Max(Scale(24),
                (area.Height - header - weekRow - Scale(6)) / CellRows);
            int cellWidth = Math.Max(Scale(24), (area.Width - Scale(2)) / 7);

            PaintMonthHeader(g, area, header, palette);

            string[] names = CultureInfo.CurrentCulture.DateTimeFormat.AbbreviatedDayNames;
            int firstDay = (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
            SolidBrush weekBrush = BrushFor(palette.TextFillSecondary);
            for (int i = 0; i < 7; i++)
            {
                string name = names[(firstDay + i) % 7];
                var cell = new RectangleF(area.Left + i * cellWidth, area.Top + header, cellWidth, weekRow);
                g.DrawString(name, FluentTypography.Caption, weekBrush, cell, _cellFormat);
            }

            int top = area.Top + header + weekRow + Scale(3);
            DateTime today = DateTime.Today;
            for (int i = 0; i < _dayCells.Length; i++)
            {
                DateTime day = start.AddDays(i);
                var cell = new Rectangle(area.Left + (i % 7) * cellWidth, top + (i / 7) * cellHeight,
                    cellWidth, cellHeight);
                _dayCells[i] = cell;
                _monthDays[i] = day;

                bool outside = day.Month != first.Month;
                bool selected = day.Date == _selected.Date;
                bool inRange = day.Date >= _minDate.Date && day.Date <= _maxDate.Date;
                Color text = selected
                    ? palette.TextOnAccentPrimary
                    : !inRange ? palette.TextFillDisabled
                    : outside ? palette.TextFillTertiary : palette.TextFillPrimary;

                if (selected)
                {
                    FluentGraphics.FillRoundedRect(g, BrushFor(palette.AccentFillDefault), cell,
                        ScaleF(FluentGraphics.ControlCornerRadius));
                }
                else if (i == _hoverDay && inRange)
                {
                    FluentGraphics.FillRoundedRect(g,
                        BrushFor(ControlHelper.BlendOverParent(this, palette.SubtleFillSecondary)), cell,
                        ScaleF(FluentGraphics.ControlCornerRadius));
                }
                else if (day.Date == today)
                {
                    FluentGraphics.DrawRoundedRect(g, CachedPen(ref _todayPen, palette.AccentFillDefault, ScaleF(1f)),
                        new RectangleF(cell.X + 2.5f, cell.Y + 2.5f, cell.Width - 5, cell.Height - 5),
                        ScaleF(FluentGraphics.ControlCornerRadius));
                }

                g.DrawString(day.Day.ToString(CultureInfo.CurrentCulture),
                    selected ? FluentTypography.BodyStrong : FluentTypography.Body, BrushFor(text), cell, _cellFormat);
            }
        }

        private void PaintMonthHeader(Graphics g, Rectangle area, int header, FluentPalette palette)
        {
            int arrow = Scale(24);
            _previousMonth = new Rectangle(area.Left, area.Top + Scale(3), arrow, arrow);
            _nextMonth = new Rectangle(area.Right - arrow, area.Top + Scale(3), arrow, arrow);
            _todayButton = new Rectangle(_previousMonth.Right + Scale(4), area.Top + Scale(3), arrow, arrow);
            string title = _visible.ToString("Y", CultureInfo.CurrentCulture);
            g.DrawString(title, FluentTypography.BodyStrong, BrushFor(palette.TextFillPrimary),
                new RectangleF(_todayButton.Right + Scale(4), area.Top,
                    Math.Max(1, _nextMonth.Left - _todayButton.Right - Scale(8)), header), _cellFormat);

            PaintChevron(g, _previousMonth, SymbolRegular.ChevronLeft24, false);
            PaintChevron(g, _nextMonth, SymbolRegular.ChevronRight24, false);
            PaintChevron(g, _todayButton, SymbolRegular.Calendar24, true);
        }

        private void PaintChevron(Graphics g, Rectangle bounds, SymbolRegular icon, bool quiet)
        {
            FluentPalette palette = ApplicationThemeManager.Palette;
            if (!quiet)
            {
                FluentGraphics.FillRoundedRect(g,
                    BrushFor(ControlHelper.BlendOverParent(this, palette.SubtleFillSecondary)), bounds,
                    ScaleF(FluentGraphics.ControlCornerRadius));
            }

            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)icon), FluentTypography.IconRegular(9f),
                palette.TextFillPrimary, bounds);
        }

        /// <summary>
        /// The hour and minute fields under the dial, with an up and down arrow beside each. They are
        /// painted rather than hosted so the right column keeps one visual rhythm.
        /// </summary>
        private void PaintTime(Graphics g)
        {
            FluentPalette palette = ApplicationThemeManager.Palette;
            Rectangle column = _column;
            int arrows = Scale(ArrowWidth);
            int gap = Scale(6);
            int row = Math.Max(Scale(26), Math.Min(Scale(TimeRowHeight), column.Height / 3));
            int field = Math.Max(1, column.Width - arrows - gap);
            int top = column.Top + Scale(4);
            int half = row / 2;

            _hourBox = new Rectangle(column.Left, top, field, row);
            _hourUp = new Rectangle(column.Left + field + gap, top, arrows, half);
            _hourDown = new Rectangle(column.Left + field + gap, top + row - half, arrows, half);
            int second = top + row + gap;
            _minuteBox = new Rectangle(column.Left, second, field, row);
            _minuteUp = new Rectangle(column.Left + field + gap, second, arrows, half);
            _minuteDown = new Rectangle(column.Left + field + gap, second + row - half, arrows, half);

            PaintField(g, _hourBox, _hour.ToString("00", CultureInfo.InvariantCulture), _activeField == 1, palette);
            PaintField(g, _minuteBox, _minute.ToString("00", CultureInfo.InvariantCulture), _activeField == 2, palette);
            PaintArrow(g, _hourUp, SymbolRegular.ChevronUp24, palette);
            PaintArrow(g, _hourDown, SymbolRegular.ChevronDown24, palette);
            PaintArrow(g, _minuteUp, SymbolRegular.ChevronUp24, palette);
            PaintArrow(g, _minuteDown, SymbolRegular.ChevronDown24, palette);
        }

        private void PaintField(Graphics g, Rectangle bounds, string text, bool focused, FluentPalette palette)
        {
            FluentGraphics.FillRoundedRect(g,
                BrushFor(ControlHelper.BlendOverParent(this, palette.ControlAltFillSecondary)), bounds,
                ScaleF(FluentGraphics.ControlCornerRadius));

            if (focused)
            {
                FluentGraphics.DrawRoundedRect(g,
                    CachedPen(ref _fieldPen, palette.AccentFillDefault, ScaleF(1.5f)),
                    new RectangleF(bounds.X + 1, bounds.Y + 1, bounds.Width - 2, bounds.Height - 2),
                    ScaleF(FluentGraphics.ControlCornerRadius));
            }

            g.DrawString(text, FluentTypography.BodyStrong, BrushFor(palette.TextFillPrimary), bounds, _cellFormat);
        }

        private void PaintArrow(Graphics g, Rectangle bounds, SymbolRegular icon, FluentPalette palette)
        {
            FluentGraphics.FillRoundedRect(g,
                BrushFor(ControlHelper.BlendOverParent(this, palette.SubtleFillSecondary)), bounds,
                ScaleF(FluentGraphics.ControlCornerRadius));

            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)icon), FluentTypography.IconRegular(8f),
                palette.TextFillSecondary, bounds);
        }

        private SolidBrush BrushFor(Color color)
        {
            int key = color.ToArgb();
            SolidBrush brush;
            if (_brushes.TryGetValue(key, out brush))
            {
                return brush;
            }

            brush = new SolidBrush(color);
            _brushes[key] = brush;
            return brush;
        }

        private Pen CachedPen(ref Pen slot, Color color, float width)
        {
            if (slot != null && slot.Color.ToArgb() == color.ToArgb() && slot.Width == width)
            {
                return slot;
            }

            Pen previous = slot;
            slot = new Pen(color, width);
            if (previous != null)
            {
                previous.Dispose();
            }

            return slot;
        }

        private void ClearBrushes()
        {
            foreach (SolidBrush cached in _brushes.Values)
            {
                cached.Dispose();
            }

            _brushes.Clear();
        }

        /// <summary>Day cell under a point, or -1 outside the grid.</summary>
        private int DayAt(Point location)
        {
            for (int i = 0; i < _dayCells.Length; i++)
            {
                if (_dayCells[i].Contains(location))
                {
                    return i;
                }
            }

            return -1;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (_previousMonth.Contains(e.Location))
            {
                PreviousMonth();
                return;
            }

            if (_nextMonth.Contains(e.Location))
            {
                NextMonth();
                return;
            }

            if (_todayButton.Contains(e.Location))
            {
                SelectToday();
                return;
            }

            int day = DayAt(e.Location);
            if (day >= 0)
            {
                DateTime picked = _monthDays[day];
                if (picked.Date >= _minDate.Date && picked.Date <= _maxDate.Date)
                {
                    SelectedDateTime = picked.Date.Add(SelectedDateTime.TimeOfDay);
                }

                return;
            }

            if (!_showClock)
            {
                return;
            }

            if (_hourBox.Contains(e.Location))
            {
                _activeField = 1;
                Invalidate();
            }
            else if (_minuteBox.Contains(e.Location))
            {
                _activeField = 2;
                Invalidate();
            }
            else if (_hourUp.Contains(e.Location))
            {
                _activeField = 1;
                AddHours(1);
            }
            else if (_hourDown.Contains(e.Location))
            {
                _activeField = 1;
                AddHours(-1);
            }
            else if (_minuteUp.Contains(e.Location))
            {
                _activeField = 2;
                AddMinutes(1);
            }
            else if (_minuteDown.Contains(e.Location))
            {
                _activeField = 2;
                AddMinutes(-1);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = DayAt(e.Location);
            if (hit != _hoverDay)
            {
                _hoverDay = hit;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverDay != -1)
            {
                _hoverDay = -1;
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!_showClock)
            {
                return;
            }

            int step = e.Delta >= 0 ? 1 : -1;
            if (_hourBox.Contains(e.Location) || _hourUp.Contains(e.Location) || _hourDown.Contains(e.Location))
            {
                _activeField = 1;
                AddHours(step);
            }
            else if (_minuteBox.Contains(e.Location) || _minuteUp.Contains(e.Location)
                || _minuteDown.Contains(e.Location))
            {
                _activeField = 2;
                AddMinutes(step);
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Up:
                case Keys.Down:
                case Keys.Enter:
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
                    PreviousMonth();
                    e.Handled = true;
                    break;
                case Keys.Right:
                    NextMonth();
                    e.Handled = true;
                    break;
                case Keys.Up:
                    AddHours(_activeField == 2 ? 0 : 1);
                    AddMinutes(_activeField == 2 ? 1 : 0);
                    e.Handled = true;
                    break;
                case Keys.Down:
                    AddHours(_activeField == 2 ? 0 : -1);
                    AddMinutes(_activeField == 2 ? -1 : 0);
                    e.Handled = true;
                    break;
                case Keys.Enter:
                    Raise(Confirmed);
                    e.Handled = true;
                    break;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _themeSubscription?.Dispose();
                _themeSubscription = null;
                ClearBrushes();
                _cellFormat.Dispose();
                _todayPen?.Dispose();
                _fieldPen?.Dispose();
                _clock.Dispose();
                _ok.Dispose();
                _cancel.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

using System;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Controls;
using WinformUi.Theming;

namespace WinformUi.Gallery
{
    public class DateTimePage : GalleryPage
    {
        public DateTimePage() : base("Date & Time")
        {
            AddSection("Pickers");
            var row = AddRow();
            var calendarPicker = WithMargin(new FluentCalendarDatePicker { Width = 200 });
            var calendarState = WithMargin(new FluentLabel { Text = "No date selected", AutoSize = true });
            calendarPicker.DateSelected += (s, e) => calendarState.Text = calendarPicker.SelectedDate.HasValue
                ? calendarPicker.SelectedDate.Value.ToString("D") : "No date selected";
            row.Controls.AddRange(new Control[] { calendarPicker, calendarState });

            var row2 = AddRow();
            row2.Controls.Add(WithMargin(new FluentDatePicker { Width = 280 }));
            row2.Controls.Add(WithMargin(new FluentTimePicker { Width = 160 }));

            AddSection("Date and time field");
            AddDescription("A value in a format string, with a calendar and hour / minute columns in the flyout. The flyout edits a draft: OK commits it, clicking away keeps the old value.");
            var dateTimeRow = AddRow();
            var dateTime = WithMargin(new FluentDateTimePicker { Width = 240 });
            var dateTimeState = WithMargin(new FluentLabel { Text = "Nothing picked", AutoSize = true });
            dateTime.DateTimeSelected += (s, e) => dateTimeState.Text = dateTime.SelectedDateTime.HasValue
                ? dateTime.SelectedDateTime.Value.ToString("F") : "Nothing picked";
            var dateTimeClear = WithMargin(new FluentButton { Text = "Clear", AutoSize = true });
            dateTimeClear.Click += (s, e) => dateTime.Clear();
            dateTimeRow.Controls.AddRange(new Control[] { dateTime, dateTimeState, dateTimeClear });

            var dateTimeRow2 = AddRow();
            dateTimeRow2.Controls.Add(WithMargin(new FluentDateTimePicker
            {
                Width = 240,
                ShowSeconds = true,
                MinuteIncrement = 5,
                SelectedDateTime = new DateTime(2026, 12, 17, 9, 30, 15)
            }));
            dateTimeRow2.Controls.Add(WithMargin(new FluentDateTimePicker
            {
                Width = 220,
                DateFormat = "yyyy-MM-dd HH:mm",
                MinDate = DateTime.Today,
                MaxDate = DateTime.Today.AddDays(30),
                SelectedDateTime = DateTime.Today.AddHours(14)
            }));
            dateTimeRow2.Controls.Add(WithMargin(new FluentLabel
            {
                Text = "Seconds column on the left; the right field only accepts the next 30 days.",
                AutoSize = true,
                MaximumSize = new Size(240, 0)
            }));

            AddSection("Calendar");
            var calRow = AddRow();
            var calendar = new FluentCalendar { Margin = new Padding(0, 0, 16, 8) };
            var calState = WithMargin(new FluentLabel { Text = "Click a day", AutoSize = true });
            calendar.DateSelected += (s, e) => calState.Text = calendar.SelectedDate.HasValue
                ? calendar.SelectedDate.Value.ToString("D") : "Click a day";
            calRow.Controls.AddRange(new Control[] { calendar, calState });

            AddSection("Color picker");
            var colorRow = AddRow();
            var picker = new FluentColorPicker { Margin = new Padding(0, 0, 16, 8) };
            var colorState = WithMargin(new FluentLabel { Text = "#FF0000", AutoSize = true });
            picker.ColorChanged += (s, e) =>
            {
                Color c = picker.Color;
                colorState.Text = string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
            };
            colorRow.Controls.AddRange(new Control[] { picker, colorState });
        }
    }

    public class ProgressPage : GalleryPage
    {
        private readonly Timer _timer;
        private readonly FluentProgressBar _determinate;

        public ProgressPage() : base("Progress & Sliders")
        {
            AddSection("Progress bars");
            var barRow = AddRow();
            _determinate = WithMargin(new FluentProgressBar { Value = 0, Width = 320 });
            barRow.Controls.Add(_determinate);
            var barRow2 = AddRow();
            barRow2.Controls.Add(WithMargin(new FluentProgressBar { IsIndeterminate = true, Width = 320 }));
            barRow2.Controls.Add(WithMargin(new FluentProgressRing()));
            barRow2.Controls.Add(WithMargin(new FluentProgressRing { Size = new Size(48, 48) }));

            _timer = new Timer { Interval = 50 };
            _timer.Tick += (s, e) =>
            {
                _determinate.Value = (_determinate.Value + 1) % 101;
                if (_taskbar != null && _taskbar.State == TaskbarProgressState.Normal)
                {
                    _taskbar.Value = (int)_determinate.Value;
                }
            };
            _timer.Start();

            AddSection("Sliders");
            var sliderRow = AddRow();
            var slider = WithMargin(new FluentSlider { Value = 40, Width = 300 });
            var sliderState = WithMargin(new FluentLabel { Text = "40", AutoSize = true });
            slider.ValueChanged += (s, e) => sliderState.Text = ((int)slider.Value).ToString();
            sliderRow.Controls.AddRange(new Control[] { slider, sliderState });
            var sliderRow2 = AddRow();
            sliderRow2.Controls.Add(WithMargin(new FluentSlider { Value = 60, TickFrequency = 10, Width = 300 }));
            sliderRow2.Controls.Add(WithMargin(new FluentSlider { Value = 30, Width = 200, Enabled = false }));

            AddSection("Rating");
            var ratingRow = AddRow();
            var rating = WithMargin(new FluentRatingControl { Value = 3 });
            var ratingState = WithMargin(new FluentLabel { Text = "3 / 5", AutoSize = true });
            rating.ValueChanged += (s, e) => ratingState.Text = rating.Value + " / 5";
            var thumb = WithMargin(new FluentThumbRate());
            var thumbState = WithMargin(new FluentLabel { Text = "No vote", AutoSize = true });
            thumb.ValueChanged += (s, e) => thumbState.Text = thumb.Value == 1 ? "Liked" : (thumb.Value == -1 ? "Disliked" : "No vote");
            ratingRow.Controls.AddRange(new Control[] { rating, ratingState, thumb, thumbState });

            AddSection("Arc");
            var arcRow = AddRow();
            arcRow.Controls.Add(WithMargin(new FluentArc { StartAngle = -90, EndAngle = 180 }));
            arcRow.Controls.Add(WithMargin(new FluentArc { StartAngle = 0, EndAngle = 270, Thickness = 8, Size = new Size(64, 64) }));

            AddSection("Taskbar button");
            AddDescription("Progress is drawn on the window's taskbar button; the Normal bar follows the progress bar above.");
            var taskbarRow = AddRow();
            var tbNormal = WithMargin(new FluentButton { Text = "Normal", AutoSize = true });
            var tbPaused = WithMargin(new FluentButton { Text = "Paused", AutoSize = true });
            var tbError = WithMargin(new FluentButton { Text = "Error", AutoSize = true });
            var tbIndeterminate = WithMargin(new FluentButton { Text = "Indeterminate", AutoSize = true });
            var tbClear = WithMargin(new FluentButton { Text = "Clear", AutoSize = true });
            tbNormal.Click += (s, e) =>
            {
                AttachTaskbar();
                _taskbar.State = TaskbarProgressState.Normal;
            };
            tbPaused.Click += (s, e) =>
            {
                AttachTaskbar();
                _taskbar.State = TaskbarProgressState.Paused;
            };
            tbError.Click += (s, e) =>
            {
                AttachTaskbar();
                _taskbar.State = TaskbarProgressState.Error;
            };
            tbIndeterminate.Click += (s, e) =>
            {
                AttachTaskbar();
                _taskbar.State = TaskbarProgressState.Indeterminate;
            };
            tbClear.Click += (s, e) =>
            {
                AttachTaskbar();
                _taskbar.Reset();
            };
            taskbarRow.Controls.AddRange(new Control[] { tbNormal, tbPaused, tbError, tbIndeterminate, tbClear });

            AddSection("Skeleton placeholder");
            AddDescription("Grey silhouette with a highlight sweep, so the space reads as “content is arriving” instead of a spinner.");
            var skeletonRow = AddRow();
            skeletonRow.Controls.Add(WithMargin(new FluentSkeleton { Size = new Size(240, 64) }, 16));
            skeletonRow.Controls.Add(WithMargin(new FluentSkeleton { Shape = FluentSkeletonShape.Lines, Lines = 2, ShowAvatar = false, Size = new Size(200, 44) }, 16));
            skeletonRow.Controls.Add(WithMargin(new FluentSkeleton { Shape = FluentSkeletonShape.Block, CornerRadius = 10, Size = new Size(120, 84) }, 16));
            skeletonRow.Controls.Add(WithMargin(new FluentSkeleton { Shape = FluentSkeletonShape.Circle, Size = new Size(64, 64) }, 16));
            skeletonRow.Controls.Add(WithMargin(new FluentSkeleton { Animate = false, Size = new Size(200, 64) }, 16));

            var skeletonRow2 = AddRow();
            var loadingSkeleton = new FluentSkeleton { Size = new Size(280, 64) };
            var loadedCard = new FluentCard { Size = new Size(280, 64), Visible = false };
            loadedCard.Controls.Add(new FluentLabel
            {
                Text = "Report ready: 41 tickets closed this week.",
                AutoSize = true,
                Location = new Point(16, 22)
            });
            var loadButton = WithMargin(new FluentButton { Text = "Finish loading", AutoSize = true });
            loadButton.Click += (s, e) =>
            {
                loadingSkeleton.Visible = !loadingSkeleton.Visible;
                loadedCard.Visible = loadingSkeleton.Visible;
                loadButton.Text = loadingSkeleton.Visible ? "Finish loading" : "Show skeleton again";
            };
            skeletonRow2.Controls.Add(WithMargin(loadingSkeleton, 16));
            skeletonRow2.Controls.Add(WithMargin(loadedCard, 16));
            skeletonRow2.Controls.Add(loadButton);

            AddSection("Empty state");
            AddDescription("Glyph, title, description and a centered action row; any segment left empty collapses its line.");
            var emptyRow = AddRow();
            var empty = new FluentEmptyState
            {
                Size = new Size(320, 200),
                Title = "No tickets yet",
                Description = "Nothing matches this filter. Widen the date range, or create the first ticket for the queue.",
                Margin = new Padding(0, 0, 16, 8)
            };
            var create = new FluentButton { Text = "Create ticket", AutoSize = true, Appearance = ControlAppearance.Primary };
            var reset = new FluentButton { Text = "Clear filters", AutoSize = true };
            var emptyStateLabel = new FluentLabel { Text = "Nothing chosen yet", AutoSize = true, MaximumSize = new Size(300, 0) };
            create.Click += (s, e) => emptyStateLabel.Text = "Create ticket clicked";
            reset.Click += (s, e) => emptyStateLabel.Text = "Clear filters clicked";
            empty.Controls.Add(create);
            empty.Controls.Add(reset);
            emptyRow.Controls.Add(empty);
            emptyRow.Controls.Add(WithMargin(emptyStateLabel));

            var emptyRow2 = AddRow();
            emptyRow2.Controls.Add(WithMargin(new FluentEmptyState
            {
                Size = new Size(200, 150),
                Glyph = SymbolRegular.Search24,
                GlyphSize = 40,
                Title = "No results"
            }, 16));
            emptyRow2.Controls.Add(WithMargin(new FluentEmptyState
            {
                Size = new Size(200, 150),
                Glyph = SymbolRegular.Box24,
                GlyphSize = 40,
                Title = "Draft box",
                Description = "Saved drafts show up here.",
                Enabled = false
            }, 16));
        }

        private FluentTaskbarProgress _taskbar;

        private void AttachTaskbar()
        {
            if (_taskbar == null)
            {
                _taskbar = new FluentTaskbarProgress();
            }

            if (_taskbar.Form == null)
            {
                _taskbar.Form = FindForm();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
                if (_taskbar != null)
                {
                    _taskbar.Dispose();
                }
            }

            base.Dispose(disposing);
        }
    }
}
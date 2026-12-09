using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Controls;
using WinformUi.Theming;

namespace WinformUi.Gallery
{
    /// <summary>FluentSearchBar / FluentButtonGroup / FluentCheckComboBox / FluentPinBox / FluentProgressButton /
    /// FluentRangeSlider / FluentTimeBar / FluentTransfer / FluentPropertyGrid.</summary>
    public class InputPlusPage : GalleryPage
    {
        public InputPlusPage() : base("Input Plus")
        {
            AddDescription("Extra editors: a search shell, a segmented group, a checklist combo, a PIN box, a button that reports its own progress, a two-thumb slider, a time ruler, a two-list picker and a reflective property panel.");

            AddSection("FluentSearchBar");
            var searchRow = AddRow();
            var searchState = new FluentLabel { Text = "Idle.", AutoSize = true, Margin = new Padding(12, 6, 0, 0) };
            var search = WithMargin(new FluentSearchBar
            {
                Size = new Size(280, 34),
                PlaceholderText = "Search the gallery",
                SearchMode = FluentSearchMode.Suggest,
                SuggestDelay = 400
            }, 12);
            search.SearchInvoked += (s, e) => searchState.Text = "Searching for \"" + e.Keyword + "\"";
            search.SearchCleared += (s, e) => searchState.Text = "Cleared.";
            searchRow.Controls.Add(search);
            searchRow.Controls.Add(searchState);

            AddSection("FluentButtonGroup");
            var groupRow = AddRow();
            var groupState = new FluentLabel { Text = "Selected: Day", AutoSize = true, Margin = new Padding(12, 6, 0, 0) };
            var single = WithMargin(new FluentButtonGroup { Size = new Size(260, 34) }, 12);
            single.Items.Add("Day");
            single.Items.Add("Week");
            single.Items.Add("Month");
            single.SelectedIndex = 0;
            single.SelectedIndexChanged += (s, e) => groupState.Text = "Selected: " + single.SelectedItem;
            var multi = WithMargin(new FluentButtonGroup
            {
                Size = new Size(320, 34),
                SelectionMode = FluentButtonGroupSelectionMode.Multiple,
                Appearance = ControlAppearance.Primary
            }, 12);
            multi.Items.Add("Bold");
            multi.Items.Add("Italic");
            multi.Items.Add("Underline");
            multi.SetItemActive(0, true);
            multi.ItemClicked += (s, e) => groupState.Text = "Active: " + multi.ActiveItems.Count + " of " + multi.Items.Count;
            groupRow.Controls.Add(single);
            groupRow.Controls.Add(multi);
            groupRow.Controls.Add(groupState);

            AddSection("FluentCheckComboBox");
            var comboRow = AddRow();
            var comboState = new FluentLabel { Text = "Nothing ticked.", AutoSize = true, MaximumSize = new Size(300, 0), Margin = new Padding(12, 6, 0, 0) };
            var checks = WithMargin(new FluentCheckComboBox { Size = new Size(260, 34), PlaceholderText = "Choose columns" }, 12);
            foreach (string column in new[] { "Name", "Type", "Size", "Date", "Owner", "Tags" })
            {
                checks.Items.Add(column);
            }

            checks.SetItemChecked(0, true);
            checks.SetItemChecked(2, true);
            comboState.Text = checks.SummaryText;
            checks.CheckedItemsChanged += (s, e) => comboState.Text = checks.SummaryText;
            comboRow.Controls.Add(checks);
            comboRow.Controls.Add(comboState);

            AddSection("FluentPinBox");
            var pinRow = AddRow();
            var pin = WithMargin(new FluentPinBox { Size = new Size(180, 34), Text = "1234", PlaceholderText = "PIN" }, 12);
            var pinPlain = new FluentPinBox { Size = new Size(180, 34), Text = "1234", IsPassword = false };
            var pinState = new FluentLabel { Text = "Masked while empty of focus; the eye pins it open.", AutoSize = true, MaximumSize = new Size(240, 0), Margin = new Padding(12, 6, 0, 0) };
            pin.Leave += (s, e) => pinState.Text = "Length: " + pin.Password.Length + "   Pinned: " + pin.IsPinned;
            pinRow.Controls.Add(pin);
            pinRow.Controls.Add(pinPlain);
            pinRow.Controls.Add(pinState);

            AddSection("FluentProgressButton");
            var progressRow = AddRow();
            var determinate = WithMargin(new FluentProgressButton { Text = "Upload", Appearance = ControlAppearance.Primary, AutoSize = true }, 12);
            determinate.Click += (s, e) =>
            {
                if (determinate.IsProgressing)
                {
                    determinate.Increment(25);
                    if (determinate.ProgressValue >= determinate.ProgressMaximum)
                    {
                        determinate.StopProgress();
                        determinate.Text = "Upload";
                    }
                    else
                    {
                        determinate.Text = (int)determinate.ProgressValue + "%";
                    }
                }
                else
                {
                    determinate.ProgressValue = 0;
                    determinate.StartProgress();
                    determinate.Text = "Keep clicking";
                }
            };
            var cyclic = WithMargin(new FluentProgressButton
            {
                Text = "Sync",
                Appearance = ControlAppearance.Secondary,
                AutoSize = true,
                ProgressStyle = FluentProgressStyle.Cyclic
            }, 12);
            cyclic.Click += (s, e) =>
            {
                cyclic.StartProgress();
                var timer = new Timer { Interval = 2200 };
                timer.Tick += (sender, args) => { timer.Stop(); timer.Dispose(); cyclic.StopProgress(); };
                timer.Start();
            };
            progressRow.Controls.Add(determinate);
            progressRow.Controls.Add(cyclic);

            AddSection("FluentRangeSlider + FluentTimeBar");
            var sliderRow = AddRow();
            var rangeState = new FluentLabel { Text = "20 – 70", AutoSize = true, Margin = new Padding(12, 6, 0, 0) };
            var range = WithMargin(new FluentRangeSlider
            {
                Size = new Size(300, 38),
                Minimum = 0d,
                Maximum = 100d,
                LowerValue = 20d,
                UpperValue = 70d,
                TickFrequency = 10d
            }, 12);
            range.ValueChanged += (s, e) => rangeState.Text = (int)range.LowerValue + " – " + (int)range.UpperValue;
            var bar = WithMargin(new FluentTimeBar
            {
                Size = new Size(300, 58),
                Minimum = 0d,
                Maximum = 24d,
                SelectionStart = 9d,
                SelectionEnd = 17d,
                TickInterval = 3d,
                ShowLabels = true
            }, 12);
            var barState = new FluentLabel { Text = "09:00 – 17:00", AutoSize = true, Margin = new Padding(12, 6, 0, 0) };
            bar.SelectionChanged += (s, e) => barState.Text = string.Format("{0:00}:00 – {1:00}:00", bar.SelectionStart, bar.SelectionEnd);
            sliderRow.Controls.Add(range);
            sliderRow.Controls.Add(rangeState);
            sliderRow.Controls.Add(bar);
            sliderRow.Controls.Add(barState);

            AddSection("FluentTransfer");
            var transferRow = AddRow();
            var transfer = WithMargin(new FluentTransfer
            {
                Size = new Size(420, 220),
                SourceTitle = "Available",
                TargetTitle = "Selected",
                CanMultipleSelect = true,
                ShowAllButtons = true
            }, 12);
            for (int i = 1; i <= 8; i++)
            {
                transfer.Items.Add("Font " + i);
            }

            transfer.TargetItems.Add("Segoe UI");
            var transferState = new FluentLabel { Text = "Move items with the middle buttons.", AutoSize = true, MaximumSize = new Size(220, 0) };
            transfer.Transferred += (s, e) => transferState.Text = e.Items.Count + " item(s) moved " + (e.Direction == TransferDirection.Forward ? "right." : "left.");
            transferRow.Controls.Add(transfer);
            transferRow.Controls.Add(transferState);

            AddSection("FluentPropertyGrid");
            var gridRow = AddRow();
            var gridState = new FluentLabel { Text = "Edit any row; the grid writes straight back.", AutoSize = true, MaximumSize = new Size(240, 0), Margin = new Padding(12, 6, 0, 0) };
            var grid = WithMargin(new FluentPropertyGrid { Size = new Size(340, 320), SelectedObject = new GallerySettings() }, 12);
            grid.PropertyChanged += (s, e) => gridState.Text = e.PropertyName + ": " + e.OldValue + " → " + e.NewValue;
            gridRow.Controls.Add(grid);
            gridRow.Controls.Add(gridState);
        }
    }

    /// <summary>Settings object edited by the gallery property grid.</summary>
    internal sealed class GallerySettings
    {
        public GallerySettings()
        {
            Title = "WinformUi gallery";
            Opacity = 0.9d;
            Dark = true;
            Density = GalleryDensity.Comfortable;
            Width = 1024;
            Note = "Written by the grid itself.";
        }

        [Category("Appearance")]
        [DisplayName("Title")]
        [Description("Caption shown in the title bar.")]
        public string Title { get; set; }

        [Category("Appearance")]
        [Description("Paints the window with the dark palette.")]
        public bool Dark { get; set; }

        [Category("Appearance")]
        public double Opacity { get; set; }

        [Category("Layout")]
        public int Width { get; set; }

        [Category("Layout")]
        public GalleryDensity Density { get; set; }

        [Category("Data")]
        [ReadOnly(true)]
        public string Note { get; private set; }
    }

    internal enum GalleryDensity
    {
        Compact,
        Comfortable,
        Spacious
    }

    /// <summary>FluentCarousel / FluentCoverFlow / FluentCoverView / FluentGifImage / FluentCompareSlider /
    /// FluentPreviewSlider / FluentWatermark / FluentClock / FluentFlipClock / FluentCalendarWithClock.</summary>
    public class MediaPage : GalleryPage
    {
        public MediaPage() : base("Media")
        {
            AddDescription("Slideshows, galleries, animated pictures, image comparison, watermarks and the clock family.");

            AddSection("FluentCarousel");
            var carouselRow = AddRow();
            var carousel = WithMargin(new FluentCarousel
            {
                Size = new Size(420, 200),
                Transition = FluentCarouselTransition.Slide,
                Interval = 3200,
                AutoScroll = true,
                PauseOnHover = true
            }, 12);
            carousel.Items.Add(Swatch(Color.SteelBlue), "Design tokens");
            carousel.Items.Add(Swatch(Color.SeaGreen), "Nine target frameworks");
            carousel.Items.Add(Swatch(Color.DarkOrange), "Designer parity");
            var carouselState = new FluentLabel { Text = "Slide 1 of 3", AutoSize = true, Margin = new Padding(12, 6, 0, 0) };
            carousel.SelectedIndexChanged += (s, e) => carouselState.Text = "Slide " + (carousel.SelectedIndex + 1) + " of 3";
            var carouselNext = new FluentButton { Text = "Next", AutoSize = true, Margin = new Padding(12, 24, 0, 0) };
            carouselNext.Click += (s, e) => carousel.Next();
            carouselRow.Controls.Add(carousel);
            carouselRow.Controls.Add(carouselState);
            carouselRow.Controls.Add(carouselNext);

            AddSection("FluentCoverFlow");
            var flowRow = AddRow();
            var flow = WithMargin(new FluentCoverFlow
            {
                Size = new Size(460, 190),
                ItemSize = new Size(120, 90),
                Overlap = 78,
                Perspective = 26
            }, 12);
            for (int i = 0; i < 5; i++)
            {
                flow.Items.Add(Swatch(Color.FromArgb(70 + i * 30, 110, 190 - i * 22)), "Album " + (i + 1));
            }

            flow.SelectedIndex = 2;
            var flowState = new FluentLabel { Text = "Album 3", AutoSize = true, Margin = new Padding(12, 6, 0, 0) };
            flow.ItemClicked += (s, e) => flowState.Text = flow.SelectedItem.Label;
            flowRow.Controls.Add(flow);
            flowRow.Controls.Add(flowState);

            AddSection("FluentCoverView");
            var coverRow = AddRow();
            var cover = WithMargin(new FluentCoverView
            {
                Size = new Size(420, 260),
                ItemSize = new Size(120, 104),
                Columns = 3,
                Gap = 10,
                ShowDescription = true
            }, 12);
            for (int i = 0; i < 9; i++)
            {
                cover.Items.Add(new FluentCoverItem(Swatch(Color.FromArgb(190 - i * 12, 90 + i * 14, 140)), "Tile " + (i + 1), "Second line"));
            }

            var coverState = new FluentLabel { Text = "Click a tile.", AutoSize = true, MaximumSize = new Size(200, 0), Margin = new Padding(12, 6, 0, 0) };
            cover.SelectedIndexChanged += (s, e) => coverState.Text = "Focused: " + (cover.SelectedItem == null ? "-" : cover.SelectedItem.Label);
            coverRow.Controls.Add(cover);
            coverRow.Controls.Add(coverState);

            AddSection("FluentGifImage");
            var gifRow = AddRow();
            var gif = WithMargin(new FluentGifImage
            {
                Size = new Size(140, 100),
                Image = Swatch(Color.MediumSlateBlue),
                CornerRadius = 8,
                ShowBorder = true,
                AutoPlay = true
            }, 12);
            var gifPause = new FluentButton { Text = "Pause", AutoSize = true, Margin = new Padding(0, 0, 8, 0) };
            gifPause.Click += (s, e) =>
            {
                if (gif.IsPlaying)
                {
                    gif.Pause();
                    gifPause.Text = "Play";
                }
                else
                {
                    gif.Play();
                    gifPause.Text = "Pause";
                }
            };
            var gifNote = new FluentLabel
            {
                Text = "Assign a multi-frame .gif and the control steps its own frames; a still image simply renders.",
                AutoSize = true,
                MaximumSize = new Size(240, 0),
                Margin = new Padding(12, 6, 0, 0)
            };
            gifRow.Controls.Add(gif);
            gifRow.Controls.Add(gifPause);
            gifRow.Controls.Add(gifNote);

            AddSection("FluentCompareSlider + FluentPreviewSlider");
            var compareRow = AddRow();
            var compare = WithMargin(new FluentCompareSlider
            {
                Size = new Size(300, 170),
                BeforeImage = Swatch(Color.SlateGray),
                AfterImage = Swatch(Color.DarkOrange),
                Value = 50d,
                CornerRadius = 6
            }, 12);
            var preview = new FluentPreviewSlider
            {
                Size = new Size(300, 170),
                Image = Swatch(Color.Teal),
                Minimum = 0d,
                Maximum = 100d,
                Value = 40d,
                FrameCount = 24,
                PreviewWidth = 96,
                PreviewHeight = 60
            };
            compareRow.Controls.Add(compare);
            compareRow.Controls.Add(preview);

            AddSection("FluentWatermark");
            var markRow = AddRow();
            var mark = WithMargin(new FluentWatermark
            {
                Size = new Size(320, 140),
                Text = "DRAFT",
                Angle = -28f,
                Opacity = 0.22d,
                Tile = true,
                TileWidth = 150,
                TileHeight = 90,
                BorderStyle = BorderStyle.FixedSingle
            }, 12);
            mark.Controls.Add(new FluentButton { Text = "Content stays on top", AutoSize = true, Location = new Point(16, 16) });
            var markSingle = new FluentWatermark
            {
                Size = new Size(320, 140),
                Text = "one mark",
                Angle = 0f,
                Opacity = 0.16d,
                Tile = false,
                BorderStyle = BorderStyle.FixedSingle
            };
            markRow.Controls.Add(mark);
            markRow.Controls.Add(markSingle);

            AddSection("FluentClock + FluentFlipClock");
            var clockRow = AddRow();
            var clock = WithMargin(new FluentClock { Size = new Size(180, 210), ShowDigital = true, SweepSeconds = true }, 12);
            var compact = new FluentClock
            {
                Size = new Size(150, 150),
                ShowDigital = false,
                ShowSeconds = false,
                ShowNumerals = false,
                RingThickness = 6
            };
            var flip = WithMargin(new FluentFlipClock { Size = new Size(340, 92), ShowSeconds = true }, 12);
            var clockState = new FluentLabel { Text = "-", AutoSize = true, Margin = new Padding(12, 6, 0, 0) };
            clock.TimeChanged += (s, e) => clockState.Text = clock.Time.ToString("T");
            clockRow.Controls.Add(clock);
            clockRow.Controls.Add(compact);
            clockRow.Controls.Add(flip);
            clockRow.Controls.Add(clockState);

            AddSection("FluentCalendarWithClock");
            var calendarRow = AddRow();
            var calendar = WithMargin(new FluentCalendarWithClock { Size = new Size(470, 330) }, 12);
            calendar.SelectedDateTime = DateTime.Now;
            var calendarState = new FluentLabel { Text = "Pick a day and a time.", AutoSize = true, MaximumSize = new Size(220, 0), Margin = new Padding(12, 6, 0, 0) };
            calendar.SelectedDateTimeChanged += (s, e) => calendarState.Text = calendar.SelectedDateTime.ToString("g");
            calendar.Confirmed += (s, e) => FluentToast.Show("Calendar", "Confirmed " + calendar.SelectedDateTime, InfoBarSeverity.Success);
            calendarRow.Controls.Add(calendar);
            calendarRow.Controls.Add(calendarState);
        }

        private static Bitmap Swatch(Color color)
        {
            var bmp = new Bitmap(160, 110);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(color);
                using (var pen = new Pen(Color.FromArgb(120, Color.White), 3))
                {
                    g.DrawEllipse(pen, 30, 22, 100, 66);
                }
            }

            return bmp;
        }
    }
}

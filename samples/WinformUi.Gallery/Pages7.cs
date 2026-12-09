using System;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Controls;
using WinformUi.Theming;

namespace WinformUi.Gallery
{
    /// <summary>FluentFlexPanel / FluentRelativePanel / FluentCirclePanel / FluentHoneycombPanel /
    /// FluentWaterfallPanel / FluentElementGroup / FluentTag / FluentShield / FluentChatBubble.</summary>
    public class LayoutPlusPage : GalleryPage
    {
        public LayoutPlusPage() : base("Layout Plus")
        {
            AddDescription("CSS-like flex and relative arrangement, radial and honeycomb and masonry panels, an equal-cell grid, removable tags, badges and chat bubbles.");

            AddSection("FluentFlexPanel");
            var flexRow = AddRow();
            var flex = WithMargin(new FluentFlexPanel
            {
                Size = new Size(360, 110),
                Direction = FluentFlexDirection.Row,
                Wrap = true,
                JustifyContent = FluentFlexJustify.SpaceBetween,
                AlignItems = FluentFlexAlign.Center,
                Spacing = 10
            }, 12);
            for (int i = 1; i <= 4; i++)
            {
                flex.Controls.Add(new FluentButton { Text = "Item " + i, AutoSize = true });
            }

            var column = new FluentFlexPanel
            {
                Size = new Size(150, 110),
                Direction = FluentFlexDirection.Column,
                AlignItems = FluentFlexAlign.Start,
                Spacing = 6
            };
            column.Controls.Add(new FluentLabel { Text = "Column", AutoSize = true, UseSecondaryColor = true });
            column.Controls.Add(new FluentToggleSwitch { Text = "Enabled", AutoSize = true });
            column.Controls.Add(new FluentCheckBox { Text = "Include", AutoSize = true });
            flexRow.Controls.Add(flex);
            flexRow.Controls.Add(column);

            AddSection("FluentRelativePanel");
            var relativeRow = AddRow();
            var relative = WithMargin(new FluentRelativePanel { Size = new Size(430, 240) }, 12);
            var header = new FluentLabel { Text = "Region", Font = FluentTypography.Subtitle, AutoSize = true, UseSecondaryColor = false };
            var side = new FluentLabel { Text = "Left column, anchored below the header.", AutoSize = true, MaximumSize = new Size(150, 0), UseSecondaryColor = true };
            var body = new FluentLabel { Text = "Body sits to the right of that column and below the header.", AutoSize = true, MaximumSize = new Size(230, 0) };
            var save = new FluentButton { Text = "Save", Appearance = ControlAppearance.Primary, AutoSize = true };
            var cancel = new FluentButton { Text = "Cancel", AutoSize = true };
            relative.Controls.Add(header);
            relative.Controls.Add(side);
            relative.Controls.Add(body);
            relative.Controls.Add(save);
            relative.Controls.Add(cancel);
            relative.GetPlacement(header).DockWidth();
            relative.GetPlacement(side).Below(header);
            relative.GetPlacement(body).Below(header).RightOf(side);
            relative.GetPlacement(save).PinRight().PinBottom();
            relative.GetPlacement(cancel).LeftOf(save).AlignBottomWith(save);
            var saveState = new FluentLabel { Text = "Relative placement chains: RightOf / Below / PinRight / PinBottom.", AutoSize = true, MaximumSize = new Size(240, 0) };
            relativeRow.Controls.Add(relative);
            relativeRow.Controls.Add(saveState);

            AddSection("FluentCirclePanel + FluentHoneycombPanel");
            var radialRow = AddRow();
            var circle = WithMargin(new FluentCirclePanel { Size = new Size(220, 220), Radius = 82 }, 12);
            SymbolRegular[] ring =
            {
                SymbolRegular.Home24, SymbolRegular.Play24, SymbolRegular.Code24,
                SymbolRegular.Calendar24, SymbolRegular.Settings24, SymbolRegular.Alert24
            };
            foreach (SymbolRegular symbol in ring)
            {
                circle.Controls.Add(new FluentIcon { Symbol = symbol, Size = new Size(28, 28) });
            }

            var comb = new FluentHoneycombPanel { Size = new Size(240, 200), CellSize = new Size(62, 54), Gap = 4 };
            for (int i = 0; i < 6; i++)
            {
                var cell = new GalleryTile("C" + (i + 1), i) { Padding = new Padding(2) };
                comb.Controls.Add(cell);
            }

            radialRow.Controls.Add(circle);
            radialRow.Controls.Add(comb);

            AddSection("FluentWaterfallPanel + FluentElementGroup");
            var masonryRow = AddRow();
            var fall = WithMargin(new FluentWaterfallPanel { Size = new Size(320, 250), Columns = 3, Gap = 8 }, 12);
            int[] heights = { 70, 130, 96, 60, 150, 84, 110, 76 };
            for (int i = 0; i < heights.Length; i++)
            {
                fall.Controls.Add(new GalleryTile("Card " + (i + 1), i) { Size = new Size(10, heights[i]) });
            }

            var elements = new FluentElementGroup { Size = new Size(240, 250), CellWidth = 72, CellHeight = 60, Gap = 6 };
            for (int i = 0; i < 12; i++)
            {
                elements.Controls.Add(new FluentIcon { Symbol = SymbolRegular.Apps24, Size = new Size(24, 24) });
            }

            masonryRow.Controls.Add(fall);
            masonryRow.Controls.Add(elements);

            AddSection("FluentTag / FluentTagContainer");
            var tagRow = AddRow();
            var tags = WithMargin(new FluentTagContainer { Size = new Size(360, 96), Gap = 6, MaxRows = 2, CanRemoveTags = true }, 12);
            tags.AddTag(new FluentTag { Text = "winforms", Appearance = ControlAppearance.Primary });
            tags.AddTag(new FluentTag { Text = "fluent", Icon = SymbolRegular.Play24 });
            tags.AddTag(new FluentTag { Text = "design tokens", Appearance = ControlAppearance.Info, CanRemove = true });
            tags.AddTag(new FluentTag { Text = "net46 → net10", Appearance = ControlAppearance.Success });
            tags.AddTag(new FluentTag { Text = "mica", Appearance = ControlAppearance.Caution });
            tags.AddTag(new FluentTag { Text = "backdrop", Appearance = ControlAppearance.Danger });
            var tagState = new FluentLabel { Text = "Click the × on a tag; the container reports overflow.", AutoSize = true, MaximumSize = new Size(220, 0) };
            tags.TagRemoved += (s, e) => tagState.Text = "Removed \"" + e.Tag.Text + "\" — " + tags.Tags.Count + " left, " + tags.HiddenCount + " hidden.";
            var addTag = new FluentButton { Text = "Add tag", AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
            addTag.Click += (s, e) =>
            {
                FluentTag fresh = tags.AddTag("tag " + (tags.Tags.Count + 1));
                fresh.CanRemove = true;
                tagState.Text = "Added \"" + fresh.Text + "\".";
            };
            tagRow.Controls.Add(tags);
            tagRow.Controls.Add(tagState);
            tagRow.Controls.Add(addTag);

            AddSection("FluentShield");
            var shieldRow = AddRow();
            shieldRow.Controls.Add(WithMargin(new FluentShield { Subject = "build", Status = "passing", Appearance = ControlAppearance.Success }, 12));
            shieldRow.Controls.Add(WithMargin(new FluentShield { Subject = "nuget", Status = "1.6.0", Appearance = ControlAppearance.Primary, Icon = SymbolRegular.Box24 }, 12));
            shieldRow.Controls.Add(WithMargin(new FluentShield { Subject = "license", Status = "MIT", Appearance = ControlAppearance.Secondary }, 12));
            shieldRow.Controls.Add(WithMargin(new FluentShield { Subject = "coverage", Status = "87%", Appearance = ControlAppearance.Caution }, 12));

            AddSection("FluentChatBubble");
            var chatRow = AddRow();
            var chatHost = WithMargin(new SurfacePanel { Size = new Size(430, 220) }, 12);
            var incoming = new FluentChatBubble
            {
                Header = "Library author",
                Text = "Which frameworks does the package target?",
                Placement = FluentChatPlacement.Left,
                ShowAvatar = true,
                AvatarGlyph = SymbolRegular.Person24,
                AutoSize = true,
                Location = new Point(8, 10)
            };
            var outgoing = new FluentChatBubble
            {
                Text = "Nine of them — net46 through net10.0-windows, matched exactly per build.",
                Placement = FluentChatPlacement.Right,
                ShowAvatar = false,
                UseAccent = true,
                MaxContentWidth = 260,
                AutoSize = true,
                Location = new Point(8, 92)
            };
            chatHost.Controls.Add(incoming);
            chatHost.Controls.Add(outgoing);
            var chatNote = new FluentLabel
            {
                Text = "Bubbles size to their wrapped content; Right placement switches to the accent fill.",
                AutoSize = true,
                MaximumSize = new Size(220, 0)
            };
            chatRow.Controls.Add(chatHost);
            chatRow.Controls.Add(chatNote);
        }
    }

    /// <summary>Small coloured card used to make panel arrangement and page swaps visible.</summary>
    internal sealed class GalleryTile : FluentCard
    {
        private static readonly Color[] Tones =
        {
            Color.SteelBlue, Color.SeaGreen, Color.DarkOrange, Color.MediumSlateBlue,
            Color.Teal, Color.Crimson, Color.SlateGray, Color.Goldenrod
        };

        private readonly Color _tone;

        public GalleryTile(string text, int index)
        {
            _tone = Tones[Math.Abs(index) % Tones.Length];
            Controls.Add(new Label
            {
                Text = text,
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Font = FluentTypography.Caption
            });
        }

        /// <summary>FluentCard repaints its own fill, so the tone has to go through CardFill.</summary>
        protected override Color CardFill => _tone;
    }

    /// <summary>FluentPagination / FluentStepBar / FluentRibbon / FluentDrawer /
    /// FluentTransitioningContentControl / FluentGotoTop.</summary>
    public class ActionPage : GalleryPage
    {
        public ActionPage() : base("Action Plus")
        {
            AddDescription("Paging, wizards, a ribbon strip, a slide-in drawer, animated page swaps and an animated scroll-to-top button.");

            AddSection("FluentPagination + FluentStepBar");
            var pageRow = AddRow();
            var pager = WithMargin(new FluentPagination { Size = new Size(560, 40), DataCount = 437, PageSize = 10, ShowSummary = true }, 12);
            var pageState = new FluentLabel { Text = "Page 1", AutoSize = true, Margin = new Padding(12, 8, 0, 0) };
            pager.PageIndexChanged += (s, e) => pageState.Text = "Page " + e.PageIndex + " of " + e.PageCount;
            pageRow.Controls.Add(pager);
            pageRow.Controls.Add(pageState);

            var steps = WithMargin(new FluentStepBar
            {
                Size = new Size(520, 96),
                ShowDescriptions = true,
                StepIndex = 1,
                Status = FluentStepStatus.Progress
            }, 12);
            steps.Steps.AddRange(new[] { "Prepare", "Pack", "Push", "Verify" });
            steps.Descriptions.AddRange(new[] { "Commit", "Build", "Publish", "Poll" });
            var stepBack = new FluentButton { Text = "Previous step", AutoSize = true, Margin = new Padding(0, 0, 8, 0) };
            var stepForward = new FluentButton { Text = "Next step", Appearance = ControlAppearance.Primary, AutoSize = true };
            stepBack.Click += (s, e) =>
            {
                steps.Status = FluentStepStatus.Progress;
                steps.StepIndex = Math.Max(0, steps.StepIndex - 1);
            };
            stepForward.Click += (s, e) =>
            {
                if (steps.StepIndex >= steps.Steps.Count - 1)
                {
                    steps.Status = FluentStepStatus.Success;
                }
                else
                {
                    steps.StepIndex = steps.StepIndex + 1;
                }
            };
            var stepRow = AddRow();
            stepRow.Controls.Add(steps);
            stepRow.Controls.Add(stepBack);
            stepRow.Controls.Add(stepForward);

            AddSection("FluentRibbon");
            var ribbonIntro = AddDescription("Tabs and groups collapse into an overflow chevron when the strip is too narrow; large items stack, small items list.");
            ribbonIntro.Margin = new Padding(0, 0, 0, 6);
            var ribbon = new FluentRibbon { Size = new Size(760, 148) };
            BuildRibbon(ribbon);
            var ribbonState = new FluentLabel { Text = "Pick an item.", AutoSize = true, Margin = new Padding(0, 6, 0, 8) };
            ribbon.ItemClicked += (s, e) => ribbonState.Text = e.Item.Text + (e.Item.Checked ? " (checked)" : "");
            AddRow().Controls.Add(ribbon);
            AddRow().Controls.Add(ribbonState);

            AddSection("FluentDrawer + FluentTransitioningContentControl");
            var mixedRow = AddRow();
            var drawerHost = WithMargin(new SurfacePanel { Size = new Size(330, 260), BorderStyle = BorderStyle.FixedSingle }, 12);
            drawerHost.Controls.Add(new FluentLabel
            {
                Text = "The drawer slides in over this surface.",
                AutoSize = true,
                Location = new Point(14, 16)
            });
            var drawer = new FluentDrawer
            {
                Placement = FluentDrawerPlacement.Right,
                PanelWidth = 190,
                ShowScrim = true,
                CloseOnScrimClick = true,
                CloseOnEscape = true
            };
            drawer.Controls.Add(new FluentLabel
            {
                Text = "Drawer content.\n\nEscape or a click on the scrim closes it.",
                AutoSize = false,
                Location = new Point(14, 16),
                Size = new Size(160, 90)
            });
            var drawerOpen = new FluentButton { Text = "Open drawer", Appearance = ControlAppearance.Primary, AutoSize = true, Location = new Point(14, 200) };
            drawerOpen.Click += (s, e) => drawer.Toggle();
            drawerHost.Controls.Add(drawer);
            drawerHost.Controls.Add(drawerOpen);

            var swap = new FluentTransitioningContentControl
            {
                Size = new Size(330, 260),
                Transition = FluentContentTransition.SlideLeft,
                Duration = 320
            };
            var swapPages = new Control[]
            {
                new GalleryTile("First page", 0),
                new GalleryTile("Second page", 1),
                new GalleryTile("Third page", 2)
            };
            var swapModes = new[]
            {
                FluentContentTransition.SlideLeft,
                FluentContentTransition.Fade,
                FluentContentTransition.SlideUp
            };
            swap.Show(swapPages[0]);
            var swapNext = new FluentButton { Text = "Swap page", AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
            int[] swapIndex = { 0 };
            swapNext.Click += (s, e) =>
            {
                swapIndex[0] = (swapIndex[0] + 1) % swapPages.Length;
                swap.Transition = swapModes[swapIndex[0]];
                swap.Show(swapPages[swapIndex[0]]);
            };
            var swapColumn = new SurfacePanel { Size = new Size(330, 260 + 44) };
            swap.Location = new Point(0, 0);
            swapNext.Location = new Point(0, 268);
            swapColumn.Controls.Add(swap);
            swapColumn.Controls.Add(swapNext);
            mixedRow.Controls.Add(drawerHost);
            mixedRow.Controls.Add(WithMargin(swapColumn, 0));

            AddSection("FluentGotoTop");
            var gotoRow = AddRow();
            var gotoBox = WithMargin(new SurfacePanel { Size = new Size(304, 194), BorderStyle = BorderStyle.FixedSingle }, 12);
            var scrollHost = new FluentScrollViewer { Size = new Size(300, 190), Location = new Point(2, 2) };
            var longText = new FluentLabel
            {
                Text = "Long content begins here.\n\nScroll down a little, then press the floating button.",
                AutoSize = true,
                MaximumSize = new Size(240, 0)
            };
            for (int i = 0; i < 40; i++)
            {
                longText.Text += "\nLine " + (i + 1);
            }

            scrollHost.Content = longText;
            var gotoTop = new FluentGotoTop
            {
                Target = scrollHost,
                Direction = FluentGotoTopDirection.Up,
                Step = 6,
                Duration = 450,
                Size = new Size(40, 40)
            };
            var gotoState = new FluentLabel { Text = "Animated native scrolling.", AutoSize = true, Margin = new Padding(12, 8, 0, 0) };
            gotoBox.Controls.Add(scrollHost);
            gotoRow.Controls.Add(gotoBox);
            gotoRow.Controls.Add(gotoTop);
            gotoRow.Controls.Add(gotoState);
        }

        private static void BuildRibbon(FluentRibbon ribbon)
        {
            Image icon = MakeRibbonIcon(Color.SteelBlue);
            Image alt = MakeRibbonIcon(Color.DarkOrange);

            FluentRibbonTab home = ribbon.Tabs.Add("Home");
            FluentRibbonGroup file = home.AddGroup("File");
            file.Items.Add("New", icon);
            file.Items.Add("Open", alt);
            file.Items.AddSeparator();
            file.Items.AddSmall("Save", icon);
            file.Items.AddSmall("Print", alt);
            FluentRibbonGroup edit = home.AddGroup("Edit");
            edit.Items.AddSmall("Cut", icon);
            edit.Items.AddSmall("Copy", alt);
            edit.Items.AddSmall("Paste", icon);
            edit.Items.AddSmall("Select", alt);
            FluentRibbonTab view = ribbon.Tabs.Add("View");
            FluentRibbonGroup zoom = view.AddGroup("Zoom");
            zoom.Items.Add("Zoom in", icon);
            zoom.Items.AddSmall("Zoom out", alt);
            zoom.Items.AddSmall("Reset", icon);
            view.AddGroup("Layout").Items.Add("Pane", alt);
            ribbon.SelectedIndex = 0;
        }

        private static Bitmap MakeRibbonIcon(Color color)
        {
            var bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                using (var brush = new SolidBrush(color))
                {
                    g.FillRectangle(brush, 4, 4, 24, 24);
                }

                g.DrawRectangle(Pens.White, 4, 4, 24, 24);
            }

            return bmp;
        }
    }
}

using System;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Controls;
using WinformUi.Theming;

namespace WinformUi.Gallery
{
    public class CollectionsPage : GalleryPage
    {
        public CollectionsPage() : base("Collections")
        {
            AddSection("List box");
            var listRow = AddRow();
            var list = new FluentListBox { Size = new Size(240, 190) };
            foreach (string s in new[] { "Azure", "Bing", "Copilot", "Dynamics", "Edge", "GitHub", "LinkedIn", "Office", "OneDrive", "Outlook", "Surface", "Teams", "Visual Studio", "Windows", "Xbox" })
            {
                list.Items.Add(s);
            }
            list.SelectedIndex = 0;
            var listState = WithMargin(new FluentLabel { Text = "Azure", AutoSize = true });
            list.SelectedIndexChanged += (s, e) => listState.Text = list.SelectedItem != null ? list.SelectedItem.ToString() : "(none)";
            listRow.Controls.Add(WithMargin(list, 16));
            listRow.Controls.Add(listState);

            var multi = new FluentListBox { Size = new Size(240, 190), MultiSelect = true };
            foreach (string s in new[] { "Red", "Green", "Blue", "Cyan", "Magenta", "Yellow" })
            {
                multi.Items.Add(s);
            }
            var multiState = WithMargin(new FluentLabel { Text = "Multi-select: click items", AutoSize = true });
            multi.SelectedIndexChanged += (s, e) => multiState.Text = "Selected: " + string.Join(", ", System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(multi.SelectedIndices, i => multi.Items[i].ToString())));
            listRow.Controls.Add(WithMargin(multi, 16));
            listRow.Controls.Add(multiState);

            AddSection("Checked list box");
            var checkedRow = AddRow();
            var checkedList = new FluentCheckedListBox { Size = new Size(300, 190), ThreeState = true };
            foreach (string s in new[] { "Designer", "Toolbox", "Data binding", "Dark theme", "High DPI", "NuGet" })
            {
                checkedList.Items.Add(s);
            }
            checkedList.SetItemChecked(0, true);
            checkedList.SetItemCheckState(1, CheckState.Indeterminate);
            var checkedState = WithMargin(new FluentLabel { Text = "Checked: 0", AutoSize = true });
            checkedList.ItemCheck += (s, e) => checkedState.Text = "Checked: " + string.Join(", ", checkedList.CheckedIndices);
            checkedRow.Controls.Add(WithMargin(checkedList, 16));
            checkedRow.Controls.Add(checkedState);

            AddSection("List view (details)");
            var lvRow = AddRow();
            var listView = new FluentListView { Size = new Size(560, 200), DetailsView = true };
            listView.Columns.AddRange(new[] { "Name", "Publisher", "Year" });
            listView.SubItemSelector = item =>
            {
                var app = (string[])item;
                return app;
            };
            listView.Items.Add(new[] { "Windows Terminal", "Microsoft", "2019" });
            listView.Items.Add(new[] { "PowerToys", "Microsoft", "2019" });
            listView.Items.Add(new[] { "Visual Studio Code", "Microsoft", "2015" });
            listView.Items.Add(new[] { "Paint.NET", "dotPDN", "2004" });
            listView.Items.Add(new[] { "ShareX", "ShareX Team", "2007" });
            listView.Items.Add(new[] { "7-Zip", "Igor Pavlov", "1999" });
            listView.SelectedIndex = 0;
            lvRow.Controls.Add(WithMargin(listView));

            AddSection("Tree view");
            var treeRow = AddRow();
            var tree = new FluentTreeView { Size = new Size(300, 220) };
            var work = new FluentTreeNode("Work documents") { Icon = SymbolRegular.Folder24, IsExpanded = true };
            work.Nodes.Add(new FluentTreeNode("Quarterly report.docx") { Icon = SymbolRegular.Document24 });
            work.Nodes.Add(new FluentTreeNode("Budget.xlsx") { Icon = SymbolRegular.Document24 });
            var pictures = new FluentTreeNode("Pictures") { Icon = SymbolRegular.Image24, IsExpanded = true };
            var vacation = new FluentTreeNode("Vacation 2026") { Icon = SymbolRegular.Folder24 };
            vacation.Nodes.Add(new FluentTreeNode("beach.png") { Icon = SymbolRegular.Image24 });
            vacation.Nodes.Add(new FluentTreeNode("sunset.png") { Icon = SymbolRegular.Image24 });
            pictures.Nodes.Add(vacation);
            pictures.Nodes.Add(new FluentTreeNode("profile.jpg") { Icon = SymbolRegular.Image24 });
            tree.RootNodes.Add(work);
            tree.RootNodes.Add(pictures);
            tree.RootNodes.Add(new FluentTreeNode("Music") { Icon = SymbolRegular.MusicNote224 });
            tree.Rebuild();
            var treeState = WithMargin(new FluentLabel { Text = "Select a node", AutoSize = true });
            tree.SelectedNodeChanged += (s, e) => treeState.Text = tree.SelectedNode != null ? tree.SelectedNode.Text : "(none)";
            treeRow.Controls.Add(WithMargin(tree, 16));
            treeRow.Controls.Add(treeState);

            AddSection("Data grid view");
            var gridRow = AddRow();
            var grid = new FluentDataGridView { Size = new Size(640, 220) };
            grid.Columns.Add("Product", "Product");
            grid.Columns.Add("Category", "Category");
            grid.Columns.Add("Price", "Price");
            grid.Columns.Add("Stock", "Stock");
            grid.Rows.Add("Surface Pro", "Hardware", "$999", "128");
            grid.Rows.Add("Surface Laptop", "Hardware", "$1299", "64");
            grid.Rows.Add("Xbox Controller", "Gaming", "$59", "512");
            grid.Rows.Add("Arc Mouse", "Accessory", "$79", "230");
            grid.Rows.Add("Modern Webcam", "Accessory", "$99", "87");
            grid.Rows.Add("USB-C Dock", "Accessory", "$199", "42");
            gridRow.Controls.Add(WithMargin(grid));

            AddSection("Timeline");
            AddDescription("Approval trail, operation log, shipment track: one item per event with a state node on the spine.");
            var timelineRow = AddRow();
            var timeline = new FluentTimeline { Size = new Size(430, 0), AutoHeight = true, Margin = new Padding(0, 0, 16, 8) };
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
            timeline.Items.Add(new FluentTimelineItem("Pending", "Handed to the carrier", null)
            {
                State = FluentTimelineState.Default
            });
            var timelineState = WithMargin(new FluentLabel { Text = "Click an item", AutoSize = true, MaximumSize = new Size(260, 0) });
            timeline.ItemClick += (s, e) => timelineState.Text = e.Item == null ? "Click an item" : e.Item.Header;
            timelineRow.Controls.Add(timeline);
            timelineRow.Controls.Add(timelineState);

            var timelineRow2 = AddRow();
            var compactTimeline = new FluentTimeline
            {
                Size = new Size(430, 0),
                AutoHeight = true,
                ShowConnector = false,
                NodeSize = 10,
                Margin = new Padding(0, 0, 16, 8)
            };
            compactTimeline.Items.Add("Step 1", "Draft", "Written by the operator.");
            compactTimeline.Items.Add("Step 2", "Review", "Two reviewers signed off.");
            compactTimeline.Items.Add("Step 3", "Publish", null);
            timelineRow2.Controls.Add(compactTimeline);
            timelineRow2.Controls.Add(WithMargin(new FluentLabel
            {
                Text = "Nodes without the spine, sized down.",
                AutoSize = true,
                MaximumSize = new Size(220, 0)
            }));

            AddSection("Log view");
            AddDescription("Structured ledger: level bar, timestamp, source and message on one monospaced row. Filters stay virtualized, the tail follows until you scroll up, and the ceiling keeps a long run from growing. In the designer the smart tag edits the rows and the level colours without any code.");
            var logRow = AddRow();
            var log = new FluentLogView { Size = new Size(620, 230), Margin = new Padding(0, 0, 16, 8) };
            log.Info("worker started", "host");
            log.Warn("queue depth above 40", "scheduler");
            log.Append("checkout rejected", FluentLogLevel.Error, "gateway");
            log.Append(new FluentLogEntry("the file handle was already closed", FluentLogLevel.Fatal, "io")
            {
                ExceptionText = "System.IO.IOException: the handle is invalid\n   at Stream.Read()\n   at Worker.Pump()",
                Timestamp = DateTime.Now
            });
            log.Debug("cache miss for key WO-2481", "cache");
            var logState = WithMargin(new FluentLabel { Text = "Double-click a row to activate it", AutoSize = true, MaximumSize = new Size(200, 0) });
            log.EntryActivated += (s, e) => logState.Text = e.Entry == null ? "Double-click a row" : e.Entry.Level + " · " + e.Entry.Message;
            logRow.Controls.Add(WithMargin(log, 16));
            logRow.Controls.Add(logState);

            var logButtons = AddRow();
            var feed = new FluentButton { Text = "Feed 50 lines", AutoSize = false, Size = new Size(140, 30), Margin = new Padding(0, 0, 12, 8) };
            int fed = 0;
            feed.Click += (s, e) =>
            {
                for (int i = 0; i < 50; i++)
                {
                    log.Info("generated line " + (++fed), "producer");
                }
            };

            var followState = new FluentLabel { Text = "Following: " + log.IsAutoScroll, AutoSize = true, Margin = new Padding(0, 6, 12, 8) };
            var pin = new FluentButton { Text = "Follow the tail", AutoSize = false, Size = new Size(140, 30), Margin = new Padding(0, 0, 12, 8) };
            pin.Click += (s, e) =>
            {
                log.IsAutoScroll = true;
                followState.Text = "Following: " + log.IsAutoScroll + " · unread " + log.PendingCount;
            };

            var copy = new FluentButton { Text = "Copy all", AutoSize = false, Size = new Size(110, 30), Margin = new Padding(0, 0, 12, 8) };
            copy.Click += (s, e) => copy.Text = log.CopyAll() ? "Copied" : "Nothing";
            var tones = new FluentButton { Text = "Recolour levels", AutoSize = false, Size = new Size(150, 30) };
            bool overridden = false;
            tones.Click += (s, e) =>
            {
                log.LevelColors.Clear();
                if (!overridden)
                {
                    log.LevelColors.Add(new FluentLogLevelColor(FluentLogLevel.Warn, Color.FromArgb(0, 120, 215), Color.FromArgb(0, 120, 215)));
                    log.LevelColors.Add(new FluentLogLevelColor(FluentLogLevel.Error, Color.FromArgb(0x6b, 0x2f, 0x8a), Color.FromArgb(0x6b, 0x2f, 0x8a)));
                }

                overridden = !overridden;
                tones.Text = overridden ? "Back to the theme" : "Recolour levels";
            };

            logButtons.Controls.Add(feed);
            logButtons.Controls.Add(pin);
            logButtons.Controls.Add(copy);
            logButtons.Controls.Add(tones);
            logButtons.Controls.Add(followState);

            AddSection("Console");
            AddDescription("Streaming pane for process output: colour comes from the level or from ANSI escapes in the text itself. It is the window, the ledger above is the book — past a few thousand lines keep the window short.");
            var consoleRow = AddRow();
            var console = new FluentConsole { Size = new Size(620, 180), Margin = new Padding(0, 0, 16, 8) };
            console.Write("build started\n", FluentLogLevel.Info);
            console.Write("\x1b[32m  restored 4 projects\x1b[0m in 1.4s\n");
            console.Write("\x1b[38;5;208m  warning CS0618: obsolete member\x1b[0m\n");
            console.Write("\x1b[1;31m  error CS1002: } expected\x1b[0m\n");
            console.WriteLine(FluentLogLevel.Info, "exit code 1");
            var consoleOut = WithMargin(new FluentLabel { Text = "Lines: " + console.LineCount, AutoSize = true });
            console.LineWritten += (s, e) => consoleOut.Text = "Lines: " + console.LineCount;
            var ansi = new FluentButton { Text = "Write coloured text", AutoSize = false, Size = new Size(160, 30), Margin = new Padding(0, 0, 12, 8) };
            int step = 0;
            ansi.Click += (s, e) => console.Write("\x1b[38;2;17;168;205mstep " + (++step)
                + "\x1b[0m \x1b[4mcopied\x1b[0m from the stream\n");
            consoleRow.Controls.Add(WithMargin(console, 16));
            consoleRow.Controls.Add(consoleOut);
            consoleRow.Controls.Add(ansi);
        }
    }

    public class ContainersPage : GalleryPage
    {
        public ContainersPage() : base("Containers")
        {
            AddSection("Cards");
            var cardRow = AddRow();

            // Stack body below the title's measured bounds: fixed offsets clip
            // the first body line behind the title label at higher DPI scales.
            void FillCard(FluentCard c, string title, string body, int x)
            {
                var titleLabel = new FluentLabel { Text = title, AutoSize = true, UseSecondaryColor = false, Font = FluentTypography.Subtitle, Location = new Point(x, 12) };
                var bodyLabel = new FluentLabel { Text = body, AutoSize = true, MaximumSize = new Size(c.Width - 2 * x - 16, 0) };
                c.Controls.Add(titleLabel);
                c.Controls.Add(bodyLabel);
                bodyLabel.Location = new Point(x, titleLabel.Bottom + 6);
                c.Height = bodyLabel.Bottom + 12;
            }

            var card = new FluentCard { Size = new Size(280, 110), Padding = new Padding(16) };
            FillCard(card, "Card", "A simple content surface with a border and rounded corners.", 16);
            cardRow.Controls.Add(WithMargin(card, 12));

            var actionCard = new FluentCardAction { Size = new Size(280, 110) };
            FillCard(actionCard, "Card action", "Hover and press me — I respond like a button.", 16);
            var actionState = WithMargin(new FluentLabel { Text = "Clicks: 0", AutoSize = true });
            int clicks = 0;
            actionCard.Click += (s, e) => actionState.Text = "Clicks: " + (++clicks);
            cardRow.Controls.Add(WithMargin(actionCard, 12));
            cardRow.Controls.Add(actionState);

            var colorRow = AddRow();
            var colorCard = new FluentCardColor { Size = new Size(280, 90), AccentColor = Color.FromArgb(0x00, 0x78, 0xD4) };
            FillCard(colorCard, "Card color", "Accent strip highlights the card category.", 20);
            colorRow.Controls.Add(WithMargin(colorCard, 12));
            var colorCard2 = new FluentCardColor { Size = new Size(280, 90), AccentColor = Color.FromArgb(0x0F, 0x7B, 0x0F) };
            FillCard(colorCard2, "Success", "Different accent colors categorize content.", 20);
            colorRow.Controls.Add(WithMargin(colorCard2, 12));

            AddSection("Expander");
            var expRow = AddRow();
            var expander = new FluentExpander { Header = "Settings group", HeaderIcon = SymbolRegular.Settings24, Width = 420 };
            expander.ContentPanel.Padding = new Padding(12);
            expander.ContentPanel.Controls.Add(new FluentToggleSwitch { OnContent = "Enable feature", OffContent = "Enable feature", Checked = true, Width = 180, Location = new Point(12, 8) });
            expander.ContentPanel.Controls.Add(new FluentCheckBox { Text = "Show advanced options", Location = new Point(12, 44) });
            expRow.Controls.Add(WithMargin(expander, 16));

            var cardExpander = new FluentCardExpander { Header = "Card expander", HeaderIcon = SymbolRegular.Info24, Width = 420 };
            cardExpander.ContentPanel.Padding = new Padding(12);
            cardExpander.ContentPanel.Controls.Add(new FluentLabel
            {
                Text = "A FluentCard styled expander — the header and content share one card surface.",
                AutoSize = true,
                MaximumSize = new Size(390, 0),
                Location = new Point(12, 8)
            });
            expRow.Controls.Add(WithMargin(cardExpander));

            AddSection("Tab control");
            var tabRow = AddRow();
            var tabs = new FluentTabControl { Size = new Size(560, 220) };
            var tab1 = new SurfacePanel { Dock = DockStyle.Fill };
            tab1.Controls.Add(new FluentLabel { Text = "First tab content. Tabs merge into the content surface like WinUI.", AutoSize = true, Location = new Point(16, 16) });
            var tab2 = new SurfacePanel { Dock = DockStyle.Fill };
            tab2.Controls.Add(new FluentButton { Text = "A button on tab two", Appearance = ControlAppearance.Primary, Location = new Point(16, 16), AutoSize = true });
            var tab3 = new SurfacePanel { Dock = DockStyle.Fill };
            tab3.Controls.Add(new FluentTextBox { Width = 240, PlaceholderText = "Type on tab three...", Location = new Point(16, 16) });
            tabs.AddTab("Overview", tab1);
            tabs.AddTab("Actions", tab2);
            tabs.AddTab("Input", tab3);
            tabRow.Controls.Add(WithMargin(tabs));

            AddSection("Split container");
            var splitRow = AddRow();
            var split = new FluentSplitContainer
            {
                Size = new Size(640, 240),
                SplitterWidth = 8,
                Panel1MinSize = 120,
                Panel2MinSize = 120
            };
            split.Panel1.Controls.Add(new FluentLabel { Text = "Panel 1", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter });
            split.Panel2.Controls.Add(new FluentLabel { Text = "Panel 2", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter });
            split.SetSplitterRatio(0.4);
            var splitState = WithMargin(new FluentLabel { Text = "Ratio: 40%", AutoSize = true });
            split.SplitterMoved += (s, e) => splitState.Text = "Ratio: " + (int)(split.SplitterRatio * 100) + "%";
            splitRow.Controls.Add(WithMargin(split, 16));
            splitRow.Controls.Add(splitState);

            AddSection("Breadcrumb bar");
            var crumbRow = AddRow();
            var crumbs = new FluentBreadcrumbBar { Width = 420 };
            crumbs.SetPath("Home", "Documents", "Projects", "WinformUi");
            var crumbState = WithMargin(new FluentLabel { Text = "Click a segment", AutoSize = true });
            crumbs.ItemClicked += (s, i) => crumbState.Text = "Navigated to: " + crumbs.Items[i];
            crumbRow.Controls.AddRange(new Control[] { crumbs, crumbState });
        }
    }
}
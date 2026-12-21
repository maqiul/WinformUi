using System;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Interop;

namespace WinformUi.Controls
{
    /// <summary>Which end a <see cref="FluentGotoTop"/> walks its target towards.</summary>
    public enum FluentGotoTopDirection
    {
        /// <summary>Scroll to the top.</summary>
        Up,

        /// <summary>Scroll to the bottom.</summary>
        Down
    }

    /// <summary>
    /// Scroll jump button: nudges a scrollable target a fixed distance with an animated glide,
    /// in either direction.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("Click")]
    public class FluentGotoTop : FluentButton
    {
        private const int TickInterval = 15;
        private const int EmLineScroll = 0x00B6;
        private const int WmMouseWheel = 0x020A;

        private readonly Timer _timer = new Timer();
        private Control _target;
        private int _step = 96;
        private int _duration = 220;
        private FluentGotoTopDirection _direction = FluentGotoTopDirection.Up;
        private int _planned;
        private int _applied;
        private DateTime _started;

        public FluentGotoTop()
        {
            Text = string.Empty;
            Icon = SymbolRegular.ArrowUp24;
            Step = 96;
            _timer.Interval = TickInterval;
            _timer.Tick += OnTick;
        }

        /// <summary>The scrollable control the button moves.</summary>
        [Category("Fluent")]
        [Description("The scrollable control the button moves.")]
        [DefaultValue(null)]
        [RefreshProperties(RefreshProperties.All)]
        [TypeConverter(typeof(ReferenceConverter))]
        public Control Target
        {
            get { return _target; }
            set { _target = value; }
        }

        /// <summary>Distance travelled per activation, in device pixels.</summary>
        [DefaultValue(96)]
        [Category("Fluent")]
        [Description("Distance travelled per activation, in device pixels.")]
        public int Step
        {
            get { return _step; }
            set { _step = Math.Max(1, value); }
        }

        /// <summary>Glide length in milliseconds; 0 jumps at once.</summary>
        [DefaultValue(220)]
        [Category("Fluent")]
        [Description("Glide length in milliseconds; 0 jumps at once.")]
        public int Duration
        {
            get { return _duration; }
            set { _duration = Math.Max(0, value); }
        }

        /// <summary>
        /// Which end the button walks towards. Changing it swaps the glyph only while the icon is still
        /// one of the two built-in arrows, so a customised <see cref="FluentButton.Icon"/> survives.
        /// </summary>
        [DefaultValue(FluentGotoTopDirection.Up)]
        [Category("Fluent")]
        [Description("Which end the button walks towards.")]
        public FluentGotoTopDirection Direction
        {
            get { return _direction; }
            set
            {
                _direction = value;
                SyncIcon();
            }
        }

        private void SyncIcon()
        {
            if (Icon == SymbolRegular.ArrowUp24 || Icon == SymbolRegular.ArrowDown24)
            {
                Icon = _direction == FluentGotoTopDirection.Up
                    ? SymbolRegular.ArrowUp24
                    : SymbolRegular.ArrowDown24;
            }
        }

        /// <summary>Whether a glide is still running.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsScrolling
        {
            get { return _timer.Enabled; }
        }

        /// <summary>Scrolls the target by one step, gliding unless the duration is zero.</summary>
        public void PerformGoto()
        {
            if (_target == null || _target.IsDisposed)
            {
                return;
            }

            StopGlide();
            _planned = _step * (_direction == FluentGotoTopDirection.Up ? -1 : 1);
            _applied = 0;
            if (_duration == 0)
            {
                ScrollBy(_planned);
                return;
            }

            _started = DateTime.UtcNow;
            _timer.Start();
        }

        private void OnTick(object sender, EventArgs e)
        {
            double elapsed = (DateTime.UtcNow - _started).TotalMilliseconds;
            double t = _duration <= 0 ? 1d : elapsed / _duration;
            if (t > 1d)
            {
                t = 1d;
            }

            float progress = (float)(1d - Math.Pow(1d - t, 3d));
            int wanted = (int)Math.Round(_planned * progress);
            int delta = wanted - _applied;
            if (delta != 0)
            {
                ScrollBy(delta);
                _applied += delta;
            }

            if (t < 1d)
            {
                return;
            }

            StopGlide();
            int rest = _planned - _applied;
            if (rest != 0)
            {
                ScrollBy(rest);
            }
        }

        private void StopGlide()
        {
            _timer.Stop();
            _applied = 0;
            _planned = 0;
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            PerformGoto();
        }

        /// <summary>Positive delta scrolls towards the bottom, negative towards the top.</summary>
        private void ScrollBy(int delta)
        {
            if (delta == 0)
            {
                return;
            }

            Control target = _target;
            ScrollableControl scroll = target as ScrollableControl;
            if (scroll != null && scroll.AutoScroll)
            {
                // The getter reports the offset negated, the setter takes it positive.
                Point position = scroll.AutoScrollPosition;
                scroll.AutoScrollPosition = new Point(-position.X, Math.Max(0, -position.Y + delta));
                return;
            }

            ListBox list = target as ListBox;
            if (list != null)
            {
                int lineHeight = Math.Max(1, list.ItemHeight);
                int top = Math.Max(0, Math.Min(Math.Max(0, list.Items.Count - 1), list.TopIndex + Lines(delta, lineHeight)));
                list.TopIndex = top;
                return;
            }

            DataGridView grid = target as DataGridView;
            if (grid != null && grid.RowCount > 0)
            {
                int rowHeight = grid.RowTemplate != null && grid.RowTemplate.Height > 0 ? grid.RowTemplate.Height : 22;
                int first = Math.Max(0, Math.Min(grid.RowCount - 1, grid.FirstDisplayedScrollingRowIndex + Lines(delta, rowHeight)));
                grid.FirstDisplayedScrollingRowIndex = first;
                return;
            }

            TextBoxBase text = target as TextBoxBase;
            if (text != null && text.IsHandleCreated)
            {
                int fontHeight = Math.Max(1, text.Font.Height);
                // EM_LINESCROLL packs the vertical line count into the high word of lParam.
                SendLineMessage(text, EmLineScroll, 0, Lines(delta, fontHeight) << 16);
                return;
            }

            TreeView tree = target as TreeView;
            if (tree != null && tree.IsHandleCreated && tree.Nodes.Count > 0)
            {
                ScrollTree(tree, delta);
                return;
            }

            if (target.IsHandleCreated)
            {
                int notches = Math.Max(1, Math.Abs(delta) / 120);
                int wheel = delta < 0 ? -120 * notches : 120 * notches;
                PostWheel(target, wheel);
            }
        }

        /// <summary>Walks the visible nodes so the tree's top node travels the given distance.</summary>
        private static void ScrollTree(TreeView tree, int delta)
        {
            int lineHeight = Math.Max(1, tree.ItemHeight);
            int steps = Math.Max(1, Math.Abs(delta) / lineHeight);
            TreeNode node = tree.TopNode ?? tree.Nodes[0];
            for (int i = 0; i < steps; i++)
            {
                TreeNode next = delta < 0 ? node.PrevVisibleNode : node.NextVisibleNode;
                if (next == null)
                {
                    break;
                }

                node = next;
            }

            // Realising the node first is what makes the top-node assignment actually scroll.
            node.EnsureVisible();
            tree.TopNode = node;
        }

        private static int Lines(int delta, int lineHeight)
        {
            int height = Math.Max(1, lineHeight);
            int lines = delta / height;
            if (lines == 0)
            {
                return delta < 0 ? -1 : 1;
            }

            return lines;
        }

        private static void SendLineMessage(Control target, int message, int wParam, int lines)
        {
            IntPtr w = new IntPtr(wParam);
            IntPtr l = new IntPtr(lines);
            SendMessage(target.Handle, message, w, l);
        }

        private static void PostWheel(Control target, int delta)
        {
            Point screen = target.PointToScreen(new Point(target.Width / 2, target.Height / 2));
            IntPtr wParam = new IntPtr((uint)(delta << 16));
            IntPtr lParam = new IntPtr((screen.Y << 16) | (screen.X & 0xFFFF));
            SendMessage(target.Handle, WmMouseWheel, wParam, lParam);
        }

        private static IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                return NativeMethods.SendMessage(handle, message, wParam, lParam);
            }
            catch (Exception)
            {
                // The handle may have gone away mid-glide; the jump simply stops.
                return IntPtr.Zero;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Tick -= OnTick;
                _timer.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

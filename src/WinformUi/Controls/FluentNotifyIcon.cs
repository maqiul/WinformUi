using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace WinformUi.Controls
{
    /// <summary>
    /// Fluent notification-area (system tray) icon component: tooltip, icon,
    /// themed context menu, and per-button click events, layered on top of the
    /// Win32 shell tray.
    /// </summary>
    [DefaultEvent("LeftClick")]
    public class FluentNotifyIcon : Component
    {
        private readonly NotifyIcon _notify = new NotifyIcon();
        private FluentContextMenuStrip _menu;
        private bool _focusOnLeftClick = true;
        private bool _menuOnRightClick = true;
        private string _tooltipText = string.Empty;
        private TimeSpan _balloonTimeout = TimeSpan.FromSeconds(3);
        private Icon _builtIcon;
        private IntPtr _builtHandle = IntPtr.Zero;

        public FluentNotifyIcon()
        {
            _notify.MouseClick += OnNotifyMouseClick;
            _notify.MouseDoubleClick += OnNotifyMouseDoubleClick;
            _notify.BalloonTipShown += (s, e) => BalloonTipShown?.Invoke(this, e);
            _notify.BalloonTipClosed += (s, e) => BalloonTipClosed?.Invoke(this, e);
            _notify.BalloonTipClicked += (s, e) => BalloonTipClicked?.Invoke(this, e);
        }

        /// <summary>Tooltip shown when the pointer rests over the tray icon.</summary>
        [Category("Behavior")]
        [DefaultValue("")]
        [Localizable(true)]
        [Description("Tooltip shown when the pointer rests over the tray icon.")]
        public string TooltipText
        {
            get { return _tooltipText; }
            set
            {
                _tooltipText = value ?? string.Empty;
#if NETFRAMEWORK
                // The shell accepts 127 characters from Vista onward, but the framework NotifyIcon
                // setter still rejects anything past 63 with an ArgumentException; .NET 6+ lifted it.
                _notify.Text = Truncate(_tooltipText, 63);
#else
                _notify.Text = Truncate(_tooltipText, 127);
#endif
            }
        }

        /// <summary>The tray icon. Use the application icon or a custom .ico.</summary>
        [Category("Behavior")]
        [DefaultValue(null)]
        [Description("The tray icon. Use the application icon or a custom .ico.")]
        public Icon Icon
        {
            get { return _notify.Icon; }
            set
            {
                // An icon handed in by the caller belongs to the caller; only the one SetIcon built
                // is ours to destroy.
                _notify.Icon = value;
                ReleaseBuiltIcon();
            }
        }

        /// <summary>Convenience: builds an Icon from a bitmap and assigns it.</summary>
        public void SetIcon(Bitmap bitmap)
        {
            if (bitmap == null)
            {
                _notify.Icon = null;
                ReleaseBuiltIcon();
                return;
            }

            // GetHicon allocates an unmanaged icon that Icon.FromHandle merely wraps, so the handle
            // has to be destroyed by hand once the icon is replaced. The replacement goes up first so
            // the tray never shows the stock glyph between the two writes.
            IntPtr handle = bitmap.GetHicon();
            if (handle == IntPtr.Zero)
            {
                // The conversion can fail on a bitmap the shell will not take (an icon mask it
                // cannot build). Assigning the resulting null handle would blank the tray icon and
                // leave nothing to report, so keep the icon that is already up.
                return;
            }

            Icon icon = Icon.FromHandle(handle);
            _notify.Icon = icon;
            ReleaseBuiltIcon();
            _builtHandle = handle;
            _builtIcon = icon;
        }

        private void ReleaseBuiltIcon()
        {
            if (_builtIcon != null)
            {
                // Only the icon the tray is still showing has to be withdrawn; once a replacement is
                // already assigned, dropping this one must not reach over and clear it.
                if (ReferenceEquals(_notify.Icon, _builtIcon))
                {
                    _notify.Icon = null;
                }

                _builtIcon.Dispose();
                _builtIcon = null;
            }

            if (_builtHandle != IntPtr.Zero)
            {
                WinformUi.Interop.NativeMethods.DestroyIcon(_builtHandle);
                _builtHandle = IntPtr.Zero;
            }
        }

        /// <summary>
        /// Menu shown on right-click. FluentContextMenuStrip keeps the themed look;
        /// any ContextMenuStrip works too.
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(null)]
        [Description("Menu opened by a right-click; any ContextMenuStrip keeps the themed look.")]
        public FluentContextMenuStrip Menu
        {
            get { return _menu; }
            set
            {
                _menu = value;
                _notify.ContextMenuStrip = _menuOnRightClick ? _menu : null;
            }
        }

        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Left-click restores and activates the application's first open form.")]
        public bool FocusOnLeftClick
        {
            get { return _focusOnLeftClick; }
            set { _focusOnLeftClick = value; }
        }

        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Whether a right-click opens Menu instead of only raising the event.")]
        public bool MenuOnRightClick
        {
            get { return _menuOnRightClick; }
            set
            {
                _menuOnRightClick = value;
                _notify.ContextMenuStrip = value ? _menu : null;
            }
        }

        /// <summary>How long <see cref="ShowBalloonTip(string,string,ToolTipIcon)"/> keeps the balloon up.</summary>
        [Category("Behavior")]
        [DefaultValue(typeof(TimeSpan), "00:00:03")]
        [Description("How long ShowBalloonTip(string,string,ToolTipIcon) keeps the balloon up.")]
        public TimeSpan BalloonTimeout
        {
            get { return _balloonTimeout; }
            set { _balloonTimeout = value; }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsRegistered => _notify.Visible;

        /// <summary>Adds the icon to the tray.</summary>
        public void Register()
        {
            _notify.Visible = true;
        }

        /// <summary>Removes the icon from the tray.</summary>
        public void Unregister()
        {
            _notify.Visible = false;
        }

        [Category("Behavior")]
        [DefaultValue(false)]
        [Description("Whether the icon is sitting in the notification area.")]
        public bool Visible
        {
            get { return _notify.Visible; }
            set { _notify.Visible = value; }
        }

        public void ShowBalloonTip(TimeSpan timeout)
        {
            _notify.ShowBalloonTip((int)timeout.TotalMilliseconds);
        }

        /// <summary>Shows a balloon for as long as <see cref="BalloonTimeout"/> says.</summary>
        public void ShowBalloonTip(string title, string message, ToolTipIcon icon = ToolTipIcon.Info)
        {
            ShowBalloonTip(_balloonTimeout, title, message, icon);
        }

        public void ShowBalloonTip(TimeSpan timeout, string title, string message, ToolTipIcon icon = ToolTipIcon.Info)
        {
            _notify.BalloonTipTitle = title ?? string.Empty;
            _notify.BalloonTipText = message ?? string.Empty;
            _notify.BalloonTipIcon = icon;
            _notify.ShowBalloonTip((int)timeout.TotalMilliseconds);
        }

        public event RoutedNotifyIconEventHandler LeftClick;
        public event RoutedNotifyIconEventHandler LeftDoubleClick;
        public event RoutedNotifyIconEventHandler RightClick;
        public event RoutedNotifyIconEventHandler RightDoubleClick;
        public event RoutedNotifyIconEventHandler MiddleClick;
        public event RoutedNotifyIconEventHandler MiddleDoubleClick;
        public event EventHandler BalloonTipShown;
        public event EventHandler BalloonTipClosed;
        public event EventHandler BalloonTipClicked;

        private void OnNotifyMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                LeftClick?.Invoke(this, EventArgs.Empty);
                if (_focusOnLeftClick)
                {
                    FocusMainWindow();
                }
            }
            else if (e.Button == MouseButtons.Right)
            {
                RightClick?.Invoke(this, EventArgs.Empty);
            }
            else if (e.Button == MouseButtons.Middle)
            {
                MiddleClick?.Invoke(this, EventArgs.Empty);
            }
        }

        private void OnNotifyMouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                LeftDoubleClick?.Invoke(this, EventArgs.Empty);
            }
            else if (e.Button == MouseButtons.Right)
            {
                RightDoubleClick?.Invoke(this, EventArgs.Empty);
            }
            else if (e.Button == MouseButtons.Middle)
            {
                MiddleDoubleClick?.Invoke(this, EventArgs.Empty);
            }
        }

        private void FocusMainWindow()
        {
            Form target = null;
            foreach (Form form in Application.OpenForms)
            {
                if (!form.IsHandleCreated || form is FluentToastHost)
                {
                    continue;
                }

                // A tray app keeps a hidden helper window open, and Activate() on one of those does
                // nothing at all: the window the user can see is the one to bring forward.
                if (target == null || (form.Visible && !target.Visible))
                {
                    target = form;
                }
            }

            if (target == null)
            {
                return;
            }

            if (target.WindowState == FormWindowState.Minimized)
            {
                target.WindowState = FormWindowState.Normal;
            }

            if (!target.Visible)
            {
                target.Show();
            }

            target.Activate();
        }

        private static string Truncate(string value, int max)
        {
            return value != null && value.Length > max ? value.Substring(0, max) : value;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                // Out of the tray first: nulling the icon of a visible NotifyIcon makes WinForms
                // paint the stock application glyph in its place, which the user would see flash.
                _notify.Visible = false;
                ReleaseBuiltIcon();
                _notify.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>Delegate for tray icon click events, routed per mouse button.</summary>
    public delegate void RoutedNotifyIconEventHandler(object sender, EventArgs e);
}

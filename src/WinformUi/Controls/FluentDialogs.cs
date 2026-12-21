using System.ComponentModel;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Fluent message box: borderless rounded dialog with
    /// severity glyph, title, message and a themed button footer.
    /// </summary>
    public static class FluentMessageBox
    {
        public static DialogResult Show(string text)
        {
            return Show(null, text, string.Empty, MessageBoxButtons.OK, MessageBoxIcon.None);
        }

        public static DialogResult Show(string text, string title)
        {
            return Show(null, text, title, MessageBoxButtons.OK, MessageBoxIcon.None);
        }

        public static DialogResult Show(IWin32Window owner, string text, string title, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            using (var dialog = new MessageDialogForm(text, title, buttons, icon))
            {
                return owner == null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
            }
        }

        private sealed class MessageDialogForm : Form
        {
            private readonly string _text;
            private readonly string _title;
            private readonly MessageBoxIcon _icon;
            private readonly List<FluentButton> _buttons = new List<FluentButton>();
            private readonly ThemeSubscription _themeSubscription;
            private readonly float _dpiScale;
            private Region _roundedRegion;

            public MessageDialogForm(string text, string title, MessageBoxButtons buttons, MessageBoxIcon icon)
            {
                _text = text ?? string.Empty;
                _title = title ?? string.Empty;
                _icon = icon;

                // One snapshot taken before any child is sized: the layout in the constructor and the
                // paint later must not read different DPI values for the same dialog.
                _dpiScale = ControlHelper.DpiOf(this) / 96f;

                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.CenterParent;
                BackColor = ApplicationThemeManager.Palette.SolidBackgroundFillBase;
                Font = FluentTypography.Body;
                KeyPreview = true;
                TopMost = true;

                // Text and strokes are read from the live palette while painting, so a theme switch
                // with the dialog open would otherwise leave the surface on the old color.
                _themeSubscription = new ThemeSubscription(this, OnThemeChanged);

                BuildButtons(buttons);
                LayoutDialog();
            }

            private void OnThemeChanged()
            {
                BackColor = ApplicationThemeManager.Palette.SolidBackgroundFillBase;
                Invalidate();
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    cp.ClassStyle |= 0x20000;
                    return cp;
                }
            }

            private void BuildButtons(MessageBoxButtons buttons)
            {
                switch (buttons)
                {
                    case MessageBoxButtons.OKCancel:
                        AddButton("OK", DialogResult.OK, true);
                        AddButton("Cancel", DialogResult.Cancel, false);
                        break;
                    case MessageBoxButtons.YesNo:
                        AddButton("Yes", DialogResult.Yes, true);
                        AddButton("No", DialogResult.No, false);
                        break;
                    case MessageBoxButtons.YesNoCancel:
                        AddButton("Yes", DialogResult.Yes, true);
                        AddButton("No", DialogResult.No, false);
                        AddButton("Cancel", DialogResult.Cancel, false);
                        break;
                    case MessageBoxButtons.RetryCancel:
                        AddButton("Retry", DialogResult.Retry, true);
                        AddButton("Cancel", DialogResult.Cancel, false);
                        break;
                    case MessageBoxButtons.AbortRetryIgnore:
                        AddButton("Abort", DialogResult.Abort, false);
                        AddButton("Retry", DialogResult.Retry, true);
                        AddButton("Ignore", DialogResult.Ignore, false);
                        break;
                    default:
                        AddButton("OK", DialogResult.OK, true);
                        break;
                }
            }

            private int Scale(int value)
            {
                return (int)Math.Round(value * _dpiScale);
            }

            private void AddButton(string text, DialogResult result, bool primary)
            {
                var button = new FluentButton
                {
                    Text = text,
                    Appearance = primary ? ControlAppearance.Primary : ControlAppearance.Secondary,
                    DialogResult = result,
                    Size = new Size(Scale(110), Scale(32))
                };
                button.Click += (s, e) => { DialogResult = result; Close(); };
                _buttons.Add(button);
                Controls.Add(button);
                if (primary)
                {
                    AcceptButton = button;
                }

                if (result == DialogResult.Cancel)
                {
                    CancelButton = button;
                }
            }

            private void LayoutDialog()
            {
                // The rows are measured with device-scaled fonts, so the fixed bands they share the
                // client with have to scale too or the footer clips them at high DPI.
                int width = Scale(440);
                int pad = Scale(24);

                SizeF textSize = TextRenderer.MeasureText(_text, FluentTypography.Body, new Size(width - pad * 2, int.MaxValue), TextFormatFlags.WordBreak);

                int headerHeight = string.IsNullOrEmpty(_title) && _icon == MessageBoxIcon.None ? 0 : Scale(40);
                int contentHeight = (int)Math.Ceiling(textSize.Height) + Scale(8);
                int footerHeight = Scale(64);
                int height = pad + headerHeight + contentHeight + footerHeight;

                ClientSize = new Size(width, height);

                float buttonX = width - pad;
                for (int i = _buttons.Count - 1; i >= 0; i--)
                {
                    buttonX -= _buttons[i].Width;
                    _buttons[i].Location = new Point((int)buttonX, height - footerHeight + Scale(16));
                    buttonX -= Scale(8);
                }

                RegionOwner.Apply(this, ref _roundedRegion, new RectangleF(0, 0, Width, Height), FluentGraphics.PopupCornerRadius);
            }

            protected override void Dispose(bool disposing)
            {
                base.Dispose(disposing);
                if (disposing)
                {
                    RegionOwner.Release(ref _roundedRegion);
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                ControlHelper.PaintFullBackground(this, e.Graphics);
                base.OnPaint(e);
                Graphics g = e.Graphics;
                FluentGraphics.SetupGraphics(g);
                FluentPalette p = ApplicationThemeManager.Palette;

                int pad = Scale(24);
                float y = pad;

                if (_icon != MessageBoxIcon.None || !string.IsNullOrEmpty(_title))
                {
                    if (_icon != MessageBoxIcon.None)
                    {
                        int glyph;
                        Color color;
                        switch (_icon)
                        {
                            case MessageBoxIcon.Error:
                                glyph = 0xEA39; color = p.SystemFillCritical; break;
                            case MessageBoxIcon.Warning:
                                glyph = 0xE7BA; color = p.SystemFillCaution; break;
                            case MessageBoxIcon.Question:
                                glyph = 0xE9CE; color = p.SystemFillAttention; break;
                            default:
                                glyph = 0xE946; color = p.SystemFillAttention; break;
                        }

                        FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph(glyph), FluentTypography.Icon(18f), color, new RectangleF(pad, y, Scale(28), Scale(28)));
                    }

                    if (!string.IsNullOrEmpty(_title))
                    {
                        float titleX = _icon != MessageBoxIcon.None ? pad + Scale(38) : pad;
                        using (var format = new StringFormat { LineAlignment = StringAlignment.Center })
                        {
                            FluentGraphics.DrawText(g, _title, FluentTypography.Subtitle, p.TextFillPrimary, new RectangleF(titleX, y - Scale(4), Width - titleX - pad, Scale(36)), format);
                        }
                    }

                    y += Scale(40);
                }

                FluentGraphics.DrawText(g, _text, FluentTypography.Body, p.TextFillPrimary, new RectangleF(pad, y, Width - pad * 2, Height - y - Scale(64)), null);

                // Footer divider
                using (var pen = new Pen(p.CardStrokeDefault, 1f))
                {
                    g.DrawLine(pen, 0, Height - Scale(64), Width, Height - Scale(64));
                }

                using (var pen = new Pen(p.SurfaceStrokeDefault, 1f))
                {
                    FluentGraphics.DrawRoundedRect(g, pen, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), FluentGraphics.PopupCornerRadius);
                }
            }
        }
    }

    /// <summary>
    /// Fluent content dialog: modal smoke overlay inside a form
    /// with a centered dialog surface and up to three footer buttons.
    /// </summary>
    public class FluentContentDialog
    {
        private Panel _overlay;
        private Panel _dialog;
        private Region _dialogRegion;
        private Form _owner;
        private Control _focusedBefore;
        private ThemeSubscription _themeSubscription;

        [Description("Head line drawn across the top of the dialog.")]
        public string Title { get; set; }
        [Description("Control hosted in the body of the dialog.")]
        public Control Content { get; set; }
        [Description("Caption of the primary button; empty leaves the button out.")]
        public string PrimaryButtonText { get; set; }
        [Description("Caption of the secondary button; empty leaves the button out.")]
        public string SecondaryButtonText { get; set; }
        [Description("Caption of the close button; empty leaves the button out.")]
        public string CloseButtonText { get; set; } = "Close";

        public event EventHandler PrimaryButtonClick;
        public event EventHandler SecondaryButtonClick;
        public event EventHandler CloseButtonClick;
        public event EventHandler Closed;

        public void Show(Form owner)
        {
            if (_overlay != null || owner == null)
            {
                return;
            }

            _owner = owner;
            FluentPalette p = ApplicationThemeManager.Palette;
            float scale = ControlHelper.DpiOf(owner) / 96f;

            _overlay = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AccentColor.Blend(p.SmokeFillDefault, p.ApplicationBackground)
            };
            _overlay.Click += (s, e) => Close();

            // Both surfaces copy the palette as they are built, so a theme switched while the dialog
            // is open has to be applied here rather than waiting for the next Show.
            _themeSubscription = new ThemeSubscription(_overlay, () =>
            {
                FluentPalette live = ApplicationThemeManager.Palette;
                _overlay.BackColor = AccentColor.Blend(live.SmokeFillDefault, live.ApplicationBackground);
                _dialog.BackColor = live.SolidBackgroundFillBase;
                _overlay.Invalidate(true);
            });

            int footerBand = Scaled(scale, 64);
            _dialog = new DialogSurface
            {
                BackColor = p.SolidBackgroundFillBase,
                FooterHeight = footerBand,
                // A narrow owner would otherwise yield a zero or negative width here and the
                // layout arithmetic below runs off it.
                Size = new Size(Math.Max(240, Math.Min(520, owner.ClientSize.Width - Scaled(scale, 48))), 200)
            };

            var titleLabel = new FluentLabel
            {
                Text = Title ?? string.Empty,
                Font = FluentTypography.Subtitle,
                UseSecondaryColor = false,
                AutoSize = false,
                Bounds = new Rectangle(Scaled(scale, 24), Scaled(scale, 20), _dialog.Width - Scaled(scale, 48), Scaled(scale, 32)),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _dialog.Controls.Add(titleLabel);

            int contentTop = Scaled(scale, 60);
            int footerHeight = footerBand;
            int contentHeight = 100;

            if (Content != null)
            {
                // A non-buffered content control erases on its live window DC,
                // where GDI+ fills preserve the destination alpha; under Mica
                // those alpha-0 pixels become backdrop holes. Buffering gives
                // the content surface real alpha.
                typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(Content, true);
                contentHeight = Math.Max(Content.Height, Scaled(scale, 60));
                Content.Location = new Point(Scaled(scale, 24), contentTop);
                Content.Width = _dialog.Width - Scaled(scale, 48);
                _dialog.Controls.Add(Content);
            }

            _dialog.Height = contentTop + contentHeight + Scaled(scale, 16) + footerHeight;

            var buttons = new List<FluentButton>();
            if (!string.IsNullOrEmpty(PrimaryButtonText))
            {
                var b = new FluentButton { Text = PrimaryButtonText, Appearance = ControlAppearance.Primary };
                b.Click += (s, e) => { PrimaryButtonClick?.Invoke(this, EventArgs.Empty); Close(); };
                buttons.Add(b);
            }

            if (!string.IsNullOrEmpty(SecondaryButtonText))
            {
                var b = new FluentButton { Text = SecondaryButtonText };
                b.Click += (s, e) => { SecondaryButtonClick?.Invoke(this, EventArgs.Empty); Close(); };
                buttons.Add(b);
            }

            if (!string.IsNullOrEmpty(CloseButtonText))
            {
                var b = new FluentButton { Text = CloseButtonText };
                b.Click += (s, e) => { CloseButtonClick?.Invoke(this, EventArgs.Empty); Close(); };
                buttons.Add(b);
            }

            float totalWidth = buttons.Count * Scaled(scale, 130) + (buttons.Count - 1) * Scaled(scale, 8);
            float x = (_dialog.Width - totalWidth) / 2f;
            foreach (var b in buttons)
            {
                b.Size = new Size(Scaled(scale, 130), Scaled(scale, 32));
                b.Location = new Point((int)x, _dialog.Height - footerHeight + Scaled(scale, 16));
                x += Scaled(scale, 138);
                _dialog.Controls.Add(b);
            }

            _dialog.Location = new Point(
                (owner.ClientSize.Width - _dialog.Width) / 2,
                (owner.ClientSize.Height - _dialog.Height) / 2);

            _overlay.Controls.Add(_dialog);
            owner.Controls.Add(_overlay);
            _overlay.BringToFront();

            // The smoke layer only means the page behind is unreachable if the keyboard stops here
            // too, so the caret moves onto the dialog and back where it came from afterwards.
            _focusedBefore = owner.ActiveControl;
            if (buttons.Count > 0)
            {
                buttons[0].Select();
            }

            // The overlay is a child of the owner, so an owner that closes would take the caller's
            // content down with it; the dialog dismisses itself first instead.
            _owner.FormClosing += OnOwnerClosing;

            RegionOwner.Apply(_dialog, ref _dialogRegion, new RectangleF(0, 0, _dialog.Width, _dialog.Height), FluentGraphics.PopupCornerRadius);
        }

        public void Close()
        {
            if (_overlay == null)
            {
                return;
            }

            // Disposing the overlay disposes its children, and the content page is the caller's
            // control: it is detached first so the instance survives the dialog and can be shown again.
            if (_owner != null)
            {
                _owner.FormClosing -= OnOwnerClosing;
            }

            _themeSubscription?.Dispose();
            _themeSubscription = null;

            Control content = Content;
            if (content != null && content.Parent != null)
            {
                content.Parent.Controls.Remove(content);
            }

            if (_owner != null && !_owner.IsDisposed)
            {
                _owner.Controls.Remove(_overlay);
            }

            _overlay.Dispose();
            _overlay = null;
            _dialog = null;
            RegionOwner.Release(ref _dialogRegion);

            Control restore = _focusedBefore;
            _focusedBefore = null;
            if (restore != null && !restore.IsDisposed && restore.IsHandleCreated)
            {
                restore.Select();
            }

            _owner = null;
            Closed?.Invoke(this, EventArgs.Empty);
        }

        private void OnOwnerClosing(object sender, FormClosingEventArgs e)
        {
            Close();
        }

        private static int Scaled(float scale, int value)
        {
            return (int)Math.Round(value * scale);
        }
    }

    /// <summary>Fluent flyout: arbitrary content in a rounded popup.</summary>
    public class FluentFlyout
    {
        private FluentPopupForm _popup;

        [Description("Control hosted inside the flyout.")]
        public Control Content { get; set; }
        public event EventHandler Closed;

        public void ShowAt(Control anchor)
        {
            if (_popup != null || Content == null || anchor == null)
            {
                return;
            }

            _popup = new FluentPopupForm();
            FluentPopupForm popup = _popup;
            Content.Location = new Point(8, 8);
            Size contentSize = Content.Size;
            if (Content.AutoSize)
            {
                Size preferred = Content.GetPreferredSize(Size.Empty);
                contentSize = new Size(Math.Max(contentSize.Width, preferred.Width), Math.Max(contentSize.Height, preferred.Height));
            }

            _popup.ClientSize = new Size(contentSize.Width + 16, contentSize.Height + 16);
            _popup.Controls.Add(Content);
            popup.FormClosed += (s, e) =>
            {
                // The popup owns its window, not the caller's control. Left parented, closing the
                // flyout disposes the content with the form and the next show has nothing left to
                // put in it.
                if (Content != null && ReferenceEquals(Content.Parent, popup))
                {
                    popup.Controls.Remove(Content);
                }

                _popup = null;
                Closed?.Invoke(this, EventArgs.Empty);
            };
            _popup.ShowBelow(anchor, _popup.Height, _popup.ClientSize.Width);
        }

        public void Close()
        {
            _popup?.Close();
        }
    }

    /// <summary>Fluent loading screen: full overlay with progress ring.</summary>
    public class FluentLoadingScreen : Control
    {
        /// <summary>Reports as a decorative graphic.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.Graphic);
        }

        private readonly FluentProgressRing _ring;
        private string _text = "Loading...";

        protected override void OnPaintBackground(PaintEventArgs e) => ControlHelper.PaintFullBackground(this, e.Graphics);

        public FluentLoadingScreen()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Dock = DockStyle.Fill;
            _ring = new FluentProgressRing { Size = new Size(48, 48) };
            Controls.Add(_ring);
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string LoadingText
        {
            get { return _text; }
            set { _text = value; Invalidate(); }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _ring.Location = new Point((Width - _ring.Width) / 2, (Height - _ring.Height) / 2 - 16);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            FluentPalette p = ApplicationThemeManager.Palette;
            if (_ring.BackColor != p.ApplicationBackground)
            {
                _ring.BackColor = p.ApplicationBackground;
            }

            ControlHelper.PaintFullBackground(this, e.Graphics);
            using (var brush = new SolidBrush(p.ApplicationBackground))
            {
                e.Graphics.FillRectangle(brush, ClientRectangle);
            }

            using (var format = new StringFormat { Alignment = StringAlignment.Center })
            {
                FluentGraphics.DrawText(e.Graphics, _text, FluentTypography.Body, p.TextFillPrimary, new RectangleF(0, _ring.Bottom + 12, Width, 24), format);
            }
        }

        public static FluentLoadingScreen Show(Form owner, string text)
        {
            foreach (Control child in owner.Controls)
            {
                var shown = child as FluentLoadingScreen;
                if (shown != null)
                {
                    // A second request belongs to the same wait: stacking another full-client
                    // overlay would leave one behind that nothing can reach to dismiss.
                    shown.LoadingText = text;
                    shown.BringToFront();
                    return shown;
                }
            }

            var screen = new FluentLoadingScreen { LoadingText = text };
            owner.Controls.Add(screen);
            screen.BringToFront();
            return screen;
        }

        public void HideScreen()
        {
            Parent?.Controls.Remove(this);
            Dispose();
        }
    }

    /// <summary>ContentDialog surface: buffered so border and divider survive the backdrop blit.</summary>
    internal sealed class DialogSurface : Panel
    {
        /// <summary>Footer band the divider sits on; the dialog sets it to its DPI-scaled value.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int FooterHeight { get; set; } = 64;

        public DialogSurface()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            base.OnPaint(e);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            FluentPalette p = ApplicationThemeManager.Palette;
            using (var pen = new Pen(p.SurfaceStrokeDefault, 1f))
            {
                FluentGraphics.DrawRoundedRect(g, pen, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), FluentGraphics.PopupCornerRadius);
            }

            using (var pen = new Pen(p.CardStrokeDefault, 1f))
            {
                g.DrawLine(pen, 0, Height - FooterHeight, Width, Height - FooterHeight);
            }
        }
    }
}
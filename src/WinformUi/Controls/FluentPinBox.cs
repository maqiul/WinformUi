using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// PIN / password box: masked while unfocused and readable while the caret is inside,
    /// with an eye button that pins the text visible.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Password")]
    public class FluentPinBox : FluentTextInputBase, IFluentAccessibleState
    {
        /// <summary>The field is confidential while it is masking, which the reveal latch turns off.</summary>
        AccessibleStates IFluentAccessibleState.AccessibleStateExtras
        {
            get
            {
                AccessibleStates states = ReadOnly ? AccessibleStates.ReadOnly : AccessibleStates.None;
                if (Masked)
                {
                    states |= AccessibleStates.Protected;
                }

                return states;
            }
        }

        private const int RevealButtonWidth = 30;

        private bool _isPassword = true;
        private bool _revealOnFocus = true;
        private bool _showRevealButton = true;
        private bool _pinned;
        private bool _revealHovered;
        private bool _maskQueued;

        public FluentPinBox()
        {
            Icon = SymbolRegular.LockClosed24;
            PlaceholderText = "PIN";
            InnerTextBox.GotFocus += (s, e) => QueueMaskUpdate();
            InnerTextBox.LostFocus += (s, e) => QueueMaskUpdate();
            UpdateMask();
        }

        /// <summary>The secret text; same value as <see cref="Control.Text"/>.</summary>
        [Browsable(true)]
        [Localizable(false)]
        [Category("Data")]
        [DefaultValue("")]
        [Description("The secret text; same value as Control.Text.")]
        public string Password
        {
            get { return Text; }
            set { Text = value ?? string.Empty; }
        }

        /// <summary>Whether the text is masked when the box is neither focused nor pinned.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Whether the text is masked when the box is neither focused nor pinned.")]
        public bool IsPassword
        {
            get { return _isPassword; }
            set { _isPassword = value; UpdateMask(); }
        }

        /// <summary>Shows the plain text while the caret is inside the box.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Shows the plain text while the caret is inside the box.")]
        public bool RevealOnFocus
        {
            get { return _revealOnFocus; }
            set { _revealOnFocus = value; UpdateMask(); }
        }

        /// <summary>Shows the trailing eye button that pins the text visible.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Shows the trailing eye button that pins the text visible.")]
        public bool ShowRevealButton
        {
            get { return _showRevealButton; }
            set
            {
                _showRevealButton = value;
                LayoutInner();
                Invalidate();
            }
        }

        /// <summary>Whether the eye button currently pins the text visible.</summary>
        [Browsable(false)]
        public bool IsPinned
        {
            get { return _pinned; }
        }

        protected override int ReservedRight
        {
            get { return _showRevealButton ? RevealButtonWidth : 0; }
        }

        private bool Masked
        {
            get { return _isPassword && !(_pinned || (_revealOnFocus && IsInputFocused)); }
        }

        /// <summary>
        /// Masking recreates the edit handle, and that recreation raises focus events
        /// again. Applying the change once the focus traffic has settled — one shot per
        /// burst — keeps the two from recursing until the window-handle quota is gone.
        /// </summary>
        private void QueueMaskUpdate()
        {
            if (_maskQueued)
            {
                return;
            }

            if (IsDisposed || !IsHandleCreated)
            {
                UpdateMask();
                return;
            }

            _maskQueued = true;
            BeginInvoke(new Action(UpdateMask));
        }

        private void UpdateMask()
        {
            _maskQueued = false;
            bool masked = Masked;
            if (InnerTextBox.UseSystemPasswordChar != masked)
            {
                InnerTextBox.UseSystemPasswordChar = masked;
            }

            Icon = masked ? SymbolRegular.LockClosed24 : SymbolRegular.LockOpen24;
            Invalidate(RevealButtonBounds);
        }

        private Rectangle RevealButtonBounds
        {
            get { return new Rectangle(Width - RevealButtonWidth, 0, RevealButtonWidth, Height); }
        }

        [Description("Digits held by the box; the same value as Password.")]
        public override string Text
        {
            get { return base.Text; }
            set
            {
                base.Text = value;
                Invalidate(RevealButtonBounds);
            }
        }

        protected override void ApplyTheme()
        {
            base.ApplyTheme();
            UpdateMask();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled && _showRevealButton && RevealButtonBounds.Contains(e.Location))
            {
                _pinned = !_pinned;
                UpdateMask();
                return;
            }

            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_showRevealButton || !Enabled)
            {
                return;
            }

            bool hovered = RevealButtonBounds.Contains(e.Location);
            if (hovered != _revealHovered)
            {
                _revealHovered = hovered;
                Invalidate(RevealButtonBounds);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_revealHovered)
            {
                _revealHovered = false;
                Invalidate(RevealButtonBounds);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!_showRevealButton)
            {
                return;
            }

            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            Rectangle bounds = RevealButtonBounds;

            if (_revealHovered)
            {
                var pill = new RectangleF(bounds.X + 3, (Height - 20) / 2f, 20, 20);
                using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, Palette.SubtleFillSecondary)))
                {
                    FluentGraphics.FillRoundedRect(g, brush, pill, FluentGraphics.ControlCornerRadius);
                }
            }

            Color glyph = !Enabled
                ? Palette.TextFillDisabled
                : _pinned ? Palette.SystemAccentColorPrimary : Palette.TextFillSecondary;
            const int size = 14;
            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)(_pinned ? SymbolRegular.EyeOff24 : SymbolRegular.Eye24)),
                FluentTypography.IconRegular(size * 0.7f), glyph, new RectangleF(bounds.X + (bounds.Width - size) / 2f, (Height - size) / 2f, size, size));
        }
    }
}

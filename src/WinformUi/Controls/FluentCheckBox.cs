using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Fluent check box: 20px rounded square, accent fill when checked,
    /// optional indeterminate state.
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    public class FluentCheckBox : FluentControlBase, IFluentAccessibleState
    {
        /// <summary>Announced as a check box; the tick is reported as a state rather than as painted pixels.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.CheckButton; }
        }

        AccessibleStates IFluentAccessibleState.AccessibleStateExtras
        {
            get
            {
                // The third value has its own state: reporting it as checked would hide it from a reader.
                if (_checkState == CheckState.Indeterminate)
                {
                    return AccessibleStates.Indeterminate;
                }

                return _checkState == CheckState.Checked ? AccessibleStates.Checked : AccessibleStates.None;
            }
        }

        private const int BoxSize = 20;
        private const int TextGap = 8;

        private bool _checked;
        private bool _threeState;
        private CheckState _checkState = CheckState.Unchecked;
        private bool _autoSize = true;
        private bool _spaceDown;

        public event EventHandler CheckedChanged;
        public event EventHandler CheckStateChanged;

        public FluentCheckBox()
        {
            Size = new Size(120, 24);
            Cursor = Cursors.Hand;
        }

        [DefaultValue(false)]
        [Category("Fluent")]
        [Description("Whether the box is ticked; an indeterminate box reads as ticked.")]
        public bool Checked
        {
            get { return _checked; }
            set
            {
                CheckState = value ? CheckState.Checked : CheckState.Unchecked;
            }
        }

        [DefaultValue(false)]
        [Category("Fluent")]
        [Description("Whether clicking cycles the box through the indeterminate state.")]
        public bool ThreeState
        {
            get { return _threeState; }
            set
            {
                _threeState = value;
                if (!value && _checkState == CheckState.Indeterminate)
                {
                    CheckState = CheckState.Unchecked;
                }
            }
        }

        [DefaultValue(CheckState.Unchecked)]
        [Category("Fluent")]
        [Description("Checked, unchecked or indeterminate state of the box.")]
        public CheckState CheckState
        {
            get { return _checkState; }
            set
            {
                if (_checkState != value)
                {
                    _checkState = value;
                    _checked = value != CheckState.Unchecked;
                    OnCheckedChanged(EventArgs.Empty);
                    OnCheckStateChanged(EventArgs.Empty);
                    Invalidate();
                }
            }
        }

        [DefaultValue(true)]
        [Description("Whether the control grows to fit its caption.")]
        public override bool AutoSize
        {
            get { return _autoSize; }
            set
            {
                _autoSize = value;
                if (value)
                {
                    UpdateAutoSize();
                }
            }
        }

        protected virtual void OnCheckedChanged(EventArgs e)
        {
            CheckedChanged?.Invoke(this, e);
        }

        protected virtual void OnCheckStateChanged(EventArgs e)
        {
            CheckStateChanged?.Invoke(this, e);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            UpdateAutoSize();
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            UpdateAutoSize();
            Invalidate();
        }

        private void UpdateAutoSize()
        {
            if (!_autoSize)
            {
                return;
            }

            SizeF textSize = TextRenderer.MeasureText(Text ?? string.Empty, Font);

            int width = BoxSize + (string.IsNullOrEmpty(Text) ? 0 : TextGap + (int)Math.Ceiling(textSize.Width));
            int height = Math.Max(BoxSize + 4, (int)Math.Ceiling(textSize.Height) + 4);
            Size = new Size(width, height);
        }

        private bool _pressInside;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _pressInside = e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            bool completes = _pressInside && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
            _pressInside = false;
            if (completes)
            {
                Toggle();
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Space || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space)
            {
                // Toggling on the press repeats while the key is held; the release is one action,
                // matching how the native check box answers Space.
                _spaceDown = true;
                e.Handled = true;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (e.KeyCode == Keys.Space && _spaceDown)
            {
                _spaceDown = false;
                Toggle();
                e.Handled = true;
            }
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            _spaceDown = false;
        }

        private void Toggle()
        {
            if (!Enabled)
            {
                return;
            }

            if (_threeState)
            {
                switch (_checkState)
                {
                    case CheckState.Unchecked: CheckState = CheckState.Checked; break;
                    case CheckState.Checked: CheckState = CheckState.Indeterminate; break;
                    default: CheckState = CheckState.Unchecked; break;
                }
            }
            else
            {
                CheckState = _checked ? CheckState.Unchecked : CheckState.Checked;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);

            FluentVisualState state = VisualState;
            bool isChecked = _checkState != CheckState.Unchecked;

            float y = (Height - BoxSize) / 2f;
            var box = new RectangleF(0.5f, y + 0.5f, BoxSize - 1f, BoxSize - 1f);

            Color fill;
            Color stroke;

            if (isChecked)
            {
                switch (state)
                {
                    case FluentVisualState.Hover: fill = Palette.AccentFillSecondary; break;
                    case FluentVisualState.Pressed: fill = Palette.AccentFillTertiary; break;
                    case FluentVisualState.Disabled: fill = Palette.AccentFillDisabled; break;
                    default: fill = Palette.AccentFillDefault; break;
                }

                stroke = Color.Transparent;
            }
            else
            {
                switch (state)
                {
                    case FluentVisualState.Hover: fill = ControlHelper.BlendOverParent(this, Palette.ControlAltFillTertiary); break;
                    case FluentVisualState.Pressed: fill = ControlHelper.BlendOverParent(this, Palette.ControlAltFillQuarternary); break;
                    case FluentVisualState.Disabled: fill = ControlHelper.BlendOverParent(this, Palette.ControlAltFillDisabled); break;
                    default: fill = ControlHelper.BlendOverParent(this, Palette.ControlAltFillSecondary); break;
                }

                stroke = state == FluentVisualState.Disabled
                    ? Palette.ControlStrongStrokeDisabled
                    : Palette.ControlStrongStrokeDefault;
            }

            using (var brush = new SolidBrush(fill))
            {
                FluentGraphics.FillRoundedRect(g, brush, box, FluentGraphics.ControlCornerRadius);
            }

            if (stroke.A > 0)
            {
                using (var pen = new Pen(stroke, 1f))
                {
                    FluentGraphics.DrawRoundedRect(g, pen, box, FluentGraphics.ControlCornerRadius);
                }
            }

            if (isChecked)
            {
                Color glyphColor = state == FluentVisualState.Disabled
                    ? Palette.TextOnAccentDisabled
                    : Palette.TextOnAccentPrimary;

                if (_checkState == CheckState.Indeterminate)
                {
                    using (var brush = new SolidBrush(glyphColor))
                    {
                        g.FillRectangle(brush, box.X + 5, box.Y + box.Height / 2f - 1f, box.Width - 10, 2f);
                    }
                }
                else
                {
                    // Checkmark glyph E73E (Segoe Fluent Icons "CheckMark").
                    FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph(0xE73E), FluentTypography.Icon(10f), glyphColor, box);
                }
            }

            if (!string.IsNullOrEmpty(Text))
            {
                Color textColor = Enabled ? Palette.TextFillPrimary : Palette.TextFillDisabled;
                using (var format = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                {
                    FluentGraphics.DrawText(g, Text, Font, textColor, new RectangleF(BoxSize + TextGap, 0, Width - BoxSize - TextGap, Height), format);
                }
            }

            if (Focused && ShowFocusCues)
            {
                FluentGraphics.DrawFocusVisual(g, new RectangleF(box.X - 2, box.Y - 2, box.Width + 4, box.Height + 4), FluentGraphics.ControlCornerRadius, Palette);
            }
        }
    }
}
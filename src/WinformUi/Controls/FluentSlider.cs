using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Fluent slider: 4px track with accent fill and a
    /// 20px composite thumb (solid outer ring + accent inner dot).
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    public class FluentSlider : FluentControlBase
    {
        /// <summary>One thumb along a track.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.Slider; }
        }

        private const float ThumbSize = 20f;
        private const float TrackHeight = 4f;

        private double _minimum;
        private double _maximum = 100;
        private double _value;
        private double _tickFrequency;
        private bool _dragging;

        // A frequency fine enough to ask for a tick per sub-pixel is a mistake rather than a
        // request, and painting it would outlast the frame.
        private const int MaxTicks = 512;

        public event EventHandler ValueChanged;

        public FluentSlider()
        {
            Size = new Size(200, 32);
            Cursor = Cursors.Hand;
        }

        [DefaultValue(0d)]
        [Category("Fluent")]
        [Description("Value read at the near end of the track.")]
        public double Minimum
        {
            get { return _minimum; }
            set
            {
                _minimum = value;

                // An inverted pair makes every clamp resolve to one end, which reads as a dead
                // slider, so the far bound follows instead.
                if (_maximum < _minimum)
                {
                    _maximum = _minimum;
                }

                Value = _value;
                Invalidate();
            }
        }

        [DefaultValue(100d)]
        [Category("Fluent")]
        [Description("Value read at the far end of the track.")]
        public double Maximum
        {
            get { return _maximum; }
            set
            {
                _maximum = value;

                if (_minimum > _maximum)
                {
                    _minimum = _maximum;
                }

                Value = _value;
                Invalidate();
            }
        }

        [DefaultValue(0d)]
        [Category("Fluent")]
        [Description("Position of the thumb, clamped between Minimum and Maximum.")]
        public double Value
        {
            get { return _value; }
            set
            {
                double clamped = Math.Max(_minimum, Math.Min(_maximum, value));
                if (_value != clamped)
                {
                    _value = clamped;
                    OnValueChanged(EventArgs.Empty);
                    Invalidate();
                }
            }
        }

        /// <summary>Tick mark interval; 0 disables ticks.</summary>
        [DefaultValue(0d)]
        [Category("Fluent")]
        [Description("Tick mark interval; 0 disables ticks.")]
        public double TickFrequency
        {
            get { return _tickFrequency; }
            set { _tickFrequency = value; Invalidate(); }
        }

        protected virtual void OnValueChanged(EventArgs e)
        {
            ValueChanged?.Invoke(this, e);
        }

        private float TrackLeft => ThumbSize / 2f;
        private float TrackRight => Width - ThumbSize / 2f;

        private float ValueToX(double value)
        {
            double range = _maximum - _minimum;
            float fraction = range <= 0 ? 0 : (float)((value - _minimum) / range);
            return TrackLeft + fraction * (TrackRight - TrackLeft);
        }

        private double XToValue(float x)
        {
            float fraction = (x - TrackLeft) / Math.Max(1f, TrackRight - TrackLeft);
            fraction = Math.Max(0, Math.Min(1, fraction));
            return _minimum + fraction * (_maximum - _minimum);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                // Without the capture a release outside the control never arrives, and the thumb then
                // keeps following the pointer with no button held.
                Capture = true;
                _dragging = true;
                Value = XToValue(e.X);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                Value = XToValue(e.X);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            EndDrag();
        }

        protected override void OnCaptureLost()
        {
            EndDrag();
        }

        private void EndDrag()
        {
            if (!_dragging)
            {
                return;
            }

            _dragging = false;
            Capture = false;
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (Enabled)
            {
                double step = (_maximum - _minimum) / 100d;
                Value = _value + (e.Delta > 0 ? step : -step) * 3;
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Up:
                case Keys.Down:
                case Keys.Home:
                case Keys.End:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            double step = (_maximum - _minimum) / 100d;
            switch (e.KeyCode)
            {
                case Keys.Left:
                case Keys.Down:
                    Value = _value - step;
                    e.Handled = true;
                    break;
                case Keys.Right:
                case Keys.Up:
                    Value = _value + step;
                    e.Handled = true;
                    break;
                case Keys.Home:
                    Value = _minimum;
                    e.Handled = true;
                    break;
                case Keys.End:
                    Value = _maximum;
                    e.Handled = true;
                    break;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);

            float centerY = Height / 2f;
            float thumbX = ValueToX(_value);
            bool disabled = !Enabled;

            // Ticks
            if (_tickFrequency > 0 && !disabled)
            {
                Color tickColor = ControlHelper.BlendOverParent(this, Palette.ControlStrongFillDefault);
                using (var brush = new SolidBrush(tickColor))
                {
                    int drawn = 0;
                    for (double v = _minimum; v <= _maximum + 0.0001 && drawn < MaxTicks; v += _tickFrequency, drawn++)
                    {
                        float x = ValueToX(v);
                        g.FillRectangle(brush, x - 0.5f, centerY + ThumbSize / 2f + 2f, 1f, 4f);
                    }
                }
            }

            // Track
            var track = new RectangleF(TrackLeft, centerY - TrackHeight / 2f, TrackRight - TrackLeft, TrackHeight);
            Color trackColor = disabled
                ? ControlHelper.BlendOverParent(this, Palette.ControlStrongFillDisabled)
                : ControlHelper.BlendOverParent(this, Palette.ControlStrongFillDefault);
            using (var brush = new SolidBrush(trackColor))
            {
                FluentGraphics.FillRoundedRect(g, brush, track, TrackHeight / 2f);
            }

            // Filled portion
            float fillWidth = thumbX - TrackLeft;
            if (fillWidth > 0.5f)
            {
                Color fillColor = disabled ? Palette.AccentFillDisabled : Palette.SystemAccentColorPrimary;
                using (var brush = new SolidBrush(fillColor))
                {
                    FluentGraphics.FillRoundedRect(g, brush, new RectangleF(TrackLeft, centerY - TrackHeight / 2f, fillWidth, TrackHeight), TrackHeight / 2f);
                }
            }

            // Thumb: outer solid circle + elevation border + inner accent dot.
            var outer = new RectangleF(thumbX - ThumbSize / 2f, centerY - ThumbSize / 2f, ThumbSize, ThumbSize);
            Color outerFill = disabled
                ? ControlHelper.BlendOverParent(this, Palette.ControlFillDisabled)
                : Palette.ControlSolidFillDefault;
            using (var brush = new SolidBrush(outerFill))
            {
                g.FillEllipse(brush, outer);
            }

            if (!disabled)
            {
                using (var pen = new Pen(Palette.ControlStrokeDefault, 1f))
                {
                    g.DrawEllipse(pen, outer);
                }
            }

            float innerSize = IsHovered || _dragging ? 12f : 10f;
            if (IsPressed)
            {
                innerSize = 8f;
            }

            Color innerColor = disabled ? Palette.AccentFillDisabled : Palette.SystemAccentColorPrimary;
            using (var brush = new SolidBrush(innerColor))
            {
                g.FillEllipse(brush, thumbX - innerSize / 2f, centerY - innerSize / 2f, innerSize, innerSize);
            }

            if (Focused && ShowFocusCues)
            {
                FluentGraphics.DrawFocusVisual(g, RectangleF.Inflate(outer, 2f, 2f), ThumbSize / 2f, Palette);
            }
        }
    }
}
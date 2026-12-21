using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Two-thumb Fluent slider: the accent segment between the thumbs is the selected
    /// range.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("ValueChanged")]
    public class FluentRangeSlider : FluentControlBase
    {
        /// <summary>Two thumbs on one track are still a slider to a reader.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.Slider; }
        }

        private const float ThumbSize = 20f;
        private const float TrackHeight = 4f;

        private double _minimum;
        private double _maximum = 100;
        private double _lowerValue = 25;
        private double _upperValue = 75;
        private double _tickFrequency;
        private int _dragThumb;
        private int _activeThumb = 1;

        // A frequency fine enough to ask for a tick per sub-pixel is a mistake rather than a
        // request, and painting it would outlast the frame.
        private const int MaxTicks = 512;

        public event EventHandler ValueChanged;

        public FluentRangeSlider()
        {
            Size = new Size(220, 32);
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
                if (_maximum < _minimum)
                {
                    _maximum = _minimum;
                }

                // The lower thumb moves first: re-clamping the upper one against a lower thumb that
                // is still below the new floor leaves the pair inverted.
                LowerValue = _lowerValue;
                UpperValue = _upperValue;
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

                UpperValue = _upperValue;
                LowerValue = _lowerValue;
                Invalidate();
            }
        }

        [DefaultValue(25d)]
        [Category("Fluent")]
        [Description("Value the first thumb stands for, never above UpperValue.")]
        public double LowerValue
        {
            get { return _lowerValue; }
            set
            {
                double clamped = Math.Max(_minimum, Math.Min(_upperValue, value));
                if (_lowerValue != clamped)
                {
                    _lowerValue = clamped;
                    OnValueChanged(EventArgs.Empty);
                    Invalidate();
                }
            }
        }

        [DefaultValue(75d)]
        [Category("Fluent")]
        [Description("Value the second thumb stands for, never below LowerValue.")]
        public double UpperValue
        {
            get { return _upperValue; }
            set
            {
                double clamped = Math.Min(_maximum, Math.Max(_lowerValue, value));
                if (_upperValue != clamped)
                {
                    _upperValue = clamped;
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

        /// <summary>The thumb moved by the arrow keys; the nearest one after a click.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int ActiveThumb
        {
            get { return _activeThumb; }
            set { _activeThumb = value == 2 ? 2 : 1; Invalidate(); }
        }

        /// <summary>Width of the selected span, in value units.</summary>
        [Browsable(false)]
        public double Range
        {
            get { return _upperValue - _lowerValue; }
        }

        protected virtual void OnValueChanged(EventArgs e)
        {
            ValueChanged?.Invoke(this, e);
        }

        private float TrackLeft
        {
            get { return ThumbSize / 2f; }
        }

        private float TrackRight
        {
            get { return Width - ThumbSize / 2f; }
        }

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

        private double ThumbValue(int thumb)
        {
            return thumb == 2 ? _upperValue : _lowerValue;
        }

        private void SetThumb(int thumb, double value)
        {
            if (thumb == 2)
            {
                UpperValue = value;
            }
            else
            {
                LowerValue = value;
            }
        }

        /// <summary>The thumb whose handle contains the point, or 0 when the track was hit.</summary>
        private int HitThumb(Point point)
        {
            float centerY = Height / 2f;
            if (Math.Abs(point.X - ValueToX(_lowerValue)) <= ThumbSize / 2f && Math.Abs(point.Y - centerY) <= ThumbSize)
            {
                return 1;
            }

            if (Math.Abs(point.X - ValueToX(_upperValue)) <= ThumbSize / 2f && Math.Abs(point.Y - centerY) <= ThumbSize)
            {
                return 2;
            }

            return 0;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled)
            {
                return;
            }

            int thumb = HitThumb(e.Location);
            if (thumb == 0)
            {
                // Clicking the track moves the nearest thumb onto the click.
                thumb = Math.Abs(e.X - ValueToX(_lowerValue)) <= Math.Abs(e.X - ValueToX(_upperValue)) ? 1 : 2;
                SetThumb(thumb, XToValue(e.X));
            }

            _activeThumb = thumb;
            _dragThumb = thumb;

            // A thumb dragged past the control edge still has to answer moves and, above all,
            // receive its own release.
            Capture = true;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragThumb != 0)
            {
                SetThumb(_dragThumb, XToValue(e.X));
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            EndThumbDrag();
        }

        protected override void OnCaptureLost()
        {
            EndThumbDrag();
        }

        private void EndThumbDrag()
        {
            if (_dragThumb == 0)
            {
                return;
            }

            _dragThumb = 0;
            Capture = false;
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (Enabled)
            {
                SetThumb(_activeThumb, ThumbValue(_activeThumb) + (e.Delta > 0 ? 1 : -1) * Step() * 3);
            }
        }

        private double Step()
        {
            return (_maximum - _minimum) / 100d;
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
                case Keys.Space:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            double step = Step();
            switch (e.KeyCode)
            {
                case Keys.Left:
                case Keys.Down:
                    SetThumb(_activeThumb, ThumbValue(_activeThumb) - step);
                    e.Handled = true;
                    break;
                case Keys.Right:
                case Keys.Up:
                    SetThumb(_activeThumb, ThumbValue(_activeThumb) + step);
                    e.Handled = true;
                    break;
                case Keys.Home:
                    SetThumb(_activeThumb, _minimum);
                    e.Handled = true;
                    break;
                case Keys.End:
                    SetThumb(_activeThumb, _maximum);
                    e.Handled = true;
                    break;
                case Keys.Space:
                    // Tab belongs to the focus manager: taking it would trap the keyboard inside the
                    // slider with no way out but the mouse.
                    ActiveThumb = _activeThumb == 1 ? 2 : 1;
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
            float lowerX = ValueToX(_lowerValue);
            float upperX = ValueToX(_upperValue);
            bool disabled = !Enabled;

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

            var track = new RectangleF(TrackLeft, centerY - TrackHeight / 2f, TrackRight - TrackLeft, TrackHeight);
            Color trackColor = disabled
                ? ControlHelper.BlendOverParent(this, Palette.ControlStrongFillDisabled)
                : ControlHelper.BlendOverParent(this, Palette.ControlStrongFillDefault);
            using (var brush = new SolidBrush(trackColor))
            {
                FluentGraphics.FillRoundedRect(g, brush, track, TrackHeight / 2f);
            }

            float fillWidth = upperX - lowerX;
            if (fillWidth > 0.5f)
            {
                Color fillColor = disabled ? Palette.AccentFillDisabled : Palette.SystemAccentColorPrimary;
                using (var brush = new SolidBrush(fillColor))
                {
                    FluentGraphics.FillRoundedRect(g, brush, new RectangleF(lowerX, centerY - TrackHeight / 2f, fillWidth, TrackHeight), TrackHeight / 2f);
                }
            }

            PaintThumb(g, lowerX, centerY, 1, disabled);
            PaintThumb(g, upperX, centerY, 2, disabled);

            if (Focused && ShowFocusCues)
            {
                float focusX = _activeThumb == 2 ? upperX : lowerX;
                var focusRect = new RectangleF(focusX - ThumbSize / 2f, centerY - ThumbSize / 2f, ThumbSize, ThumbSize);
                FluentGraphics.DrawFocusVisual(g, RectangleF.Inflate(focusRect, 2f, 2f), ThumbSize / 2f, Palette);
            }
        }

        private void PaintThumb(Graphics g, float x, float centerY, int thumb, bool disabled)
        {
            var outer = new RectangleF(x - ThumbSize / 2f, centerY - ThumbSize / 2f, ThumbSize, ThumbSize);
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

            bool hot = thumb == _activeThumb;
            float innerSize = 10f;
            if (hot)
            {
                innerSize = _dragThumb == thumb ? 8f : 12f;
            }

            Color innerColor = disabled ? Palette.AccentFillDisabled : Palette.SystemAccentColorPrimary;
            using (var brush = new SolidBrush(innerColor))
            {
                g.FillEllipse(brush, x - innerSize / 2f, centerY - innerSize / 2f, innerSize, innerSize);
            }
        }
    }
}

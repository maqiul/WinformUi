using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Which edge of a <see cref="FluentTimeBar"/> selection a key press moves.</summary>
    public enum FluentTimeBarEdge
    {
        /// <summary>The earlier edge.</summary>
        Start,

        /// <summary>The later edge.</summary>
        End
    }

    /// <summary>
    /// Horizontal time ruler with a draggable, resizable selection window, used to mark a span
    /// inside a range such as a day.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SelectionChanged")]
    public class FluentTimeBar : FluentControlBase, IFluentAccessibleState
    {
        /// <summary>A span selected on a ruler is a slider with two ends.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.Slider; }
        }

        AccessibleStates IFluentAccessibleState.AccessibleStateExtras
        {
            get { return _readOnly ? AccessibleStates.ReadOnly : AccessibleStates.None; }
        }

        private const float TrackHeight = 6f;
        private const float HandleSize = 16f;
        private const int HandleHit = 12;

        private double _minimum;
        private double _maximum = 24;
        private double _selectionStart = 6;
        private double _selectionEnd = 12;
        private double _tickInterval = 3;
        private bool _showLabels = true;
        private bool _readOnly;
        private double _step = 0.25;
        private FluentTimeBarEdge _activeEdge = FluentTimeBarEdge.End;

        private enum DragMode
        {
            None,
            Start,
            End,
            Move
        }

        private DragMode _drag = DragMode.None;
        private double _dragOffset;
        private int _hoveredHandle = -1;

        public event EventHandler SelectionChanged;

        public FluentTimeBar()
        {
            Size = new Size(420, 56);
            Cursor = Cursors.Default;
        }

        /// <summary>Value at the left end of the ruler.</summary>
        [DefaultValue(0d)]
        [Category("Data")]
        [Description("Value at the left end of the ruler.")]
        public double Minimum
        {
            get { return _minimum; }
            set { _minimum = value; ClampAll(); }
        }

        /// <summary>Value at the right end of the ruler.</summary>
        [DefaultValue(24d)]
        [Category("Data")]
        [Description("Value at the right end of the ruler.")]
        public double Maximum
        {
            get { return _maximum; }
            set { _maximum = value; ClampAll(); }
        }

        /// <summary>Earlier edge of the highlighted span.</summary>
        [DefaultValue(6d)]
        [Category("Data")]
        [Description("Earlier edge of the highlighted span.")]
        public double SelectionStart
        {
            get { return _selectionStart; }
            set
            {
                double clamped = Snap(Math.Max(_minimum, Math.Min(_maximum, value)));
                if (Math.Abs(clamped - _selectionStart) < 0.0001)
                {
                    return;
                }

                _selectionStart = clamped;
                if (_selectionEnd < _selectionStart)
                {
                    _selectionEnd = _selectionStart;
                }

                RaiseChanged();
            }
        }

        /// <summary>Later edge of the highlighted span.</summary>
        [DefaultValue(12d)]
        [Category("Data")]
        [Description("Later edge of the highlighted span.")]
        public double SelectionEnd
        {
            get { return _selectionEnd; }
            set
            {
                double clamped = Snap(Math.Max(_minimum, Math.Min(_maximum, value)));
                if (Math.Abs(clamped - _selectionEnd) < 0.0001)
                {
                    return;
                }

                _selectionEnd = clamped;
                if (_selectionStart > _selectionEnd)
                {
                    _selectionStart = _selectionEnd;
                }

                RaiseChanged();
            }
        }

        /// <summary>Hours between ruler ticks; 0 hides them.</summary>
        [DefaultValue(3d)]
        [Category("Fluent")]
        [Description("Hours between ruler ticks; 0 hides them.")]
        public double TickInterval
        {
            get { return _tickInterval; }
            set { _tickInterval = Math.Max(0, value); Invalidate(); }
        }

        /// <summary>Paints the ruler value under every tick.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Paints the ruler value under every tick.")]
        public bool ShowLabels
        {
            get { return _showLabels; }
            set { _showLabels = value; Invalidate(); }
        }

        /// <summary>Smallest value a selection edge can land on.</summary>
        [DefaultValue(0.25d)]
        [Category("Behavior")]
        [Description("Smallest value a selection edge can land on.")]
        public double Step
        {
            get { return _step; }
            set
            {
                _step = Math.Max(0.0001, value);

                // Edges snap on assignment, so text set under the old step can sit between the new
                // ones; re-snapping keeps the painted span where the reported values are.
                double start = Snap(_selectionStart);
                double end = Snap(_selectionEnd);
                if (start != _selectionStart || end != _selectionEnd)
                {
                    _selectionStart = Math.Max(_minimum, start);
                    _selectionEnd = Math.Min(_maximum, Math.Max(_selectionStart, end));
                    RaiseChanged();
                }
                else
                {
                    Invalidate();
                }
            }
        }

        /// <summary>Selection can only be changed in code.</summary>
        [DefaultValue(false)]
        [Category("Behavior")]
        [Description("Selection can only be changed in code.")]
        public bool ReadOnly
        {
            get { return _readOnly; }
            set { _readOnly = value; Invalidate(); }
        }

        /// <summary>Highlighted span, in the ruler's own units.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double SelectionRange
        {
            get { return _selectionEnd - _selectionStart; }
        }

        private bool Interactive
        {
            get { return Enabled && !_readOnly; }
        }

        private void ClampAll()
        {
            if (_maximum <= _minimum)
            {
                _maximum = _minimum + 1;
            }

            _selectionStart = Snap(Math.Max(_minimum, Math.Min(_maximum, _selectionStart)));
            _selectionEnd = Snap(Math.Max(_minimum, Math.Min(_maximum, _selectionEnd)));
            if (_selectionEnd < _selectionStart)
            {
                _selectionEnd = _selectionStart;
            }

            Invalidate();
        }

        private double Snap(double value)
        {
            return Math.Round(value / _step) * _step;
        }

        private float ValueToX(double value)
        {
            double range = _maximum - _minimum;
            double fraction = range <= 0 ? 0 : (value - _minimum) / range;
            return TrackLeft + (float)fraction * (TrackRight - TrackLeft);
        }

        private double XToValue(float x)
        {
            float fraction = (x - TrackLeft) / Math.Max(1f, TrackRight - TrackLeft);
            fraction = Math.Max(0f, Math.Min(1f, fraction));
            return _minimum + fraction * (_maximum - _minimum);
        }

        private float TrackLeft
        {
            get { return HandleSize / 2f + Padding.Left; }
        }

        private float TrackRight
        {
            get { return Width - HandleSize / 2f - Padding.Right; }
        }

        private float TrackCenterY
        {
            get
            {
                int labelSpace = _showLabels ? Scale(16) : 0;
                return Padding.Top + (Height - Padding.Vertical - labelSpace - TrackHeight) / 2f + TrackHeight / 2f;
            }
        }

        private RectangleF HandleBounds(bool start)
        {
            float x = ValueToX(start ? _selectionStart : _selectionEnd);
            float centerY = TrackCenterY;
            return new RectangleF(x - HandleSize / 2f, centerY - HandleSize / 2f, HandleSize, HandleSize);
        }

        private void RaiseChanged()
        {
            OnSelectionChanged(EventArgs.Empty);
            Invalidate();
        }

        protected virtual void OnSelectionChanged(EventArgs e)
        {
            SelectionChanged?.Invoke(this, e);
        }

        /// <summary>Moves the whole span by the given number of units, keeping its length.</summary>
        public void ShiftSelection(double delta)
        {
            double length = _selectionEnd - _selectionStart;
            double start = Math.Max(_minimum, Math.Min(_maximum - length, _selectionStart + delta));
            double newStart = Snap(start);
            double newEnd = Snap(Math.Min(_maximum, newStart + length));
            if (newStart == _selectionStart && newEnd == _selectionEnd)
            {
                // A drag that stops against the end of the ruler keeps arriving with sub-step
                // movement; reporting a change of a span that did not move is noise for the host.
                return;
            }

            _selectionStart = newStart;
            _selectionEnd = newEnd;
            RaiseChanged();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Interactive)
            {
                return;
            }

            // Dragging a handle past the ruler edge must still move it, and the release has to land
            // here rather than on whatever window ends up under the pointer.
            Capture = true;

            if (HandleBounds(true).Contains(e.Location))
            {
                _drag = DragMode.Start;
                _activeEdge = FluentTimeBarEdge.Start;
            }
            else if (HandleBounds(false).Contains(e.Location))
            {
                _drag = DragMode.End;
                _activeEdge = FluentTimeBarEdge.End;
            }
            else if (InsideSpan(e.Location))
            {
                _drag = DragMode.Move;
                _dragOffset = XToValue(e.X) - _selectionStart;
            }
            else
            {
                double value = Snap(XToValue(e.X));
                bool nearerStart = Math.Abs(value - _selectionStart) <= Math.Abs(value - _selectionEnd);
                if (nearerStart)
                {
                    SelectionStart = value;
                    _drag = DragMode.Start;
                    _activeEdge = FluentTimeBarEdge.Start;
                }
                else
                {
                    SelectionEnd = value;
                    _drag = DragMode.End;
                    _activeEdge = FluentTimeBarEdge.End;
                }
            }

            Focus();
            Invalidate();
        }

        private bool InsideSpan(Point point)
        {
            float left = ValueToX(_selectionStart);
            float right = ValueToX(_selectionEnd);
            float centerY = TrackCenterY;
            return point.X >= left - HandleHit && point.X <= right + HandleHit
                && Math.Abs(point.Y - centerY) <= HandleSize;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            switch (_drag)
            {
                case DragMode.Start:
                    SelectionStart = XToValue(e.X);
                    break;
                case DragMode.End:
                    SelectionEnd = XToValue(e.X);
                    break;
                case DragMode.Move:
                    ShiftSelection(XToValue(e.X) - _dragOffset - _selectionStart);
                    break;
                default:
                    if (Interactive)
                    {
                        Cursor = ComputeCursor(e.Location);
                        int handle = HitHandle(e.Location);
                        if (handle != _hoveredHandle)
                        {
                            _hoveredHandle = handle;
                            Invalidate();
                        }
                    }

                    break;
            }
        }

        private Cursor ComputeCursor(Point point)
        {
            if (HitHandle(point) >= 0)
            {
                return Cursors.SizeWE;
            }

            return InsideSpan(point) ? Cursors.SizeWE : Cursors.Default;
        }

        private int HitHandle(Point point)
        {
            if (HandleBounds(true).Contains(point))
            {
                return 0;
            }

            return HandleBounds(false).Contains(point) ? 1 : -1;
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
            if (_drag == DragMode.None)
            {
                return;
            }

            _drag = DragMode.None;
            Capture = false;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Cursor = Cursors.Default;
            if (_hoveredHandle != -1)
            {
                _hoveredHandle = -1;
                Invalidate();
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
                case Keys.Tab:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Interactive)
            {
                return;
            }

            double delta = e.Shift ? _step * 4 : _step;
            switch (e.KeyCode)
            {
                case Keys.Left:
                case Keys.Down:
                    MoveEdge(-delta);
                    e.Handled = true;
                    break;
                case Keys.Right:
                case Keys.Up:
                    MoveEdge(delta);
                    e.Handled = true;
                    break;
                case Keys.Home:
                    if (_activeEdge == FluentTimeBarEdge.Start)
                    {
                        SelectionStart = _minimum;
                    }
                    else
                    {
                        SelectionEnd = _minimum;
                    }

                    e.Handled = true;
                    break;
                case Keys.End:
                    if (_activeEdge == FluentTimeBarEdge.Start)
                    {
                        SelectionStart = _maximum;
                    }
                    else
                    {
                        SelectionEnd = _maximum;
                    }

                    e.Handled = true;
                    break;
                case Keys.Tab:
                    _activeEdge = _activeEdge == FluentTimeBarEdge.Start ? FluentTimeBarEdge.End : FluentTimeBarEdge.Start;
                    e.Handled = true;
                    break;
            }
        }

        private void MoveEdge(double delta)
        {
            if (_activeEdge == FluentTimeBarEdge.Start)
            {
                SelectionStart = _selectionStart + delta;
            }
            else
            {
                SelectionEnd = _selectionEnd + delta;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            float centerY = TrackCenterY;
            float left = TrackLeft;
            float right = TrackRight;

            if (_tickInterval > 0)
            {
                PaintTicks(g, centerY, left, right);
            }

            var track = new RectangleF(left, centerY - TrackHeight / 2f, right - left, TrackHeight);
            Color trackColor = !Enabled
                ? ControlHelper.BlendOverParent(this, Palette.ControlStrongFillDisabled)
                : ControlHelper.BlendOverParent(this, Palette.ControlStrongFillDefault);
            using (var brush = new SolidBrush(trackColor))
            {
                FluentGraphics.FillRoundedRect(g, brush, track, TrackHeight / 2f);
            }

            float startX = ValueToX(_selectionStart);
            float endX = ValueToX(_selectionEnd);
            if (endX - startX > 0.5f)
            {
                Color span = Enabled ? Palette.SystemAccentColorPrimary : Palette.AccentFillDisabled;
                using (var brush = new SolidBrush(span))
                {
                    FluentGraphics.FillRoundedRect(g, brush, new RectangleF(startX, centerY - TrackHeight / 2f, endX - startX, TrackHeight), TrackHeight / 2f);
                }
            }

            PaintHandle(g, true);
            PaintHandle(g, false);

            if (Focused && ShowFocusCues)
            {
                var ring = new RectangleF(left - 4f, centerY - HandleSize / 2f - 4f, right - left + 8f, HandleSize + 8f);
                FluentGraphics.DrawFocusVisual(g, ring, HandleSize / 2f + 2f, Palette);
            }
        }

        private void PaintTicks(Graphics g, float centerY, float left, float right)
        {
            Color tick = ControlHelper.BlendOverParent(this, Palette.ControlStrongFillDefault);
            Color label = Enabled ? Palette.TextFillSecondary : Palette.TextFillDisabled;
            float boxWidth = Scale(48);
            float top = centerY + TrackHeight / 2f + Scale(6);
            using (var brush = new SolidBrush(tick))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near, FormatFlags = StringFormatFlags.NoWrap })
            {
                float lastRight = float.MinValue;
                for (double value = _minimum; value <= _maximum + 0.0001; value += _tickInterval)
                {
                    float x = ValueToX(value);
                    g.FillRectangle(brush, x - 0.5f, centerY + TrackHeight / 2f + 2f, 1f, Scale(4));
                    if (!_showLabels)
                    {
                        continue;
                    }

                    var bounds = new RectangleF(Math.Min(Math.Max(x - boxWidth / 2f, 0f), Math.Max(0f, Width - boxWidth)), top, boxWidth, Scale(14));
                    SizeF text = g.MeasureString(Format(value), FluentTypography.Caption);
                    float textLeft = bounds.Left + (bounds.Width - text.Width) / 2f;
                    if (value != _minimum && textLeft < lastRight + Scale(4))
                    {
                        // Too little room for another label: keep the tick, drop the text.
                        continue;
                    }

                    FluentGraphics.DrawText(g, Format(value), FluentTypography.Caption, label, bounds, format);
                    lastRight = textLeft + text.Width;
                }
            }
        }

        private string Format(double value)
        {
            // Total hours, not TimeSpan.Hours: a day ruler has to read 24:00 at the end.
            int hours = (int)Math.Floor(value);
            int minutes = (int)Math.Round((value - hours) * 60d);
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", hours, minutes);
        }

        private void PaintHandle(Graphics g, bool start)
        {
            RectangleF bounds = HandleBounds(start);
            bool active = Interactive && (start ? _activeEdge == FluentTimeBarEdge.Start : _activeEdge == FluentTimeBarEdge.End);
            bool hovered = Interactive && _hoveredHandle == (start ? 0 : 1);
            float size = HandleSize + (hovered ? 2f : 0f);
            var outer = new RectangleF(bounds.X + (bounds.Width - size) / 2f, bounds.Y + (bounds.Height - size) / 2f, size, size);

            Color fill = Enabled ? Palette.ControlSolidFillDefault : Palette.ControlFillDisabled;
            using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, fill)))
            {
                g.FillEllipse(brush, outer);
            }

            Color stroke = active && Enabled ? Palette.SystemAccentColorPrimary : Palette.ControlStrokeDefault;
            using (var pen = new Pen(stroke, active ? 2f : 1f))
            {
                g.DrawEllipse(pen, RectangleF.Inflate(outer, -1f, -1f));
            }

            Color dot = Enabled && !active ? Palette.SystemAccentColorPrimary : Palette.TextFillSecondary;
            float dotSize = active ? 0f : 6f;
            if (dotSize > 0f)
            {
                using (var brush = new SolidBrush(dot))
                {
                    g.FillEllipse(brush, outer.X + (outer.Width - dotSize) / 2f, outer.Y + (outer.Height - dotSize) / 2f, dotSize, dotSize);
                }
            }
        }

    }
}

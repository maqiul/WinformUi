using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Analogue clock face with an optional digital line: the hands track the system clock, or whatever
    /// time the application assigns. It is the dial half of an analogue timepiece, sized by the control so
    /// it can sit in a sidebar or a widget without any child controls.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("TimeChanged")]
    [DefaultProperty("Time")]
    public class FluentClock : FluentControlBase
    {
        /// <summary>Reports as a time display.</summary>
        protected override AccessibleRole DefaultAccessibleRole => AccessibleRole.Clock;

        private const int SystemTick = 1000;
        private const int SweepTick = 60;

        private readonly Timer _timer = new Timer();
        private static readonly string[] Numerals = { "12", "3", "6", "9" };

        private readonly StringFormat _numeralFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        private readonly StringFormat _digitalFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap
        };
        private SolidBrush _faceBrush;
        private SolidBrush _inkBrush;
        private Pen _ringPen;
        private Pen _minorTickPen;
        private Pen _majorTickPen;
        private Pen _hourHandPen;
        private Pen _minuteHandPen;
        private Pen _secondHandPen;

        private DateTime _time = DateTime.Now;
        private bool _useSystemTime = true;
        private bool _showSeconds = true;
        private bool _showNumerals = true;
        private bool _showDigital = true;
        private bool _is24Hour = true;
        private bool _sweepSeconds;
        private int _ringThickness = 3;

        /// <summary>Raised whenever the displayed time moves on.</summary>
        public event EventHandler TimeChanged;

        public FluentClock()
        {
            Size = new Size(180, 200);
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
            _timer.Interval = SystemTick;
            _timer.Tick += OnTick;
            UpdateTimer();
        }

        /// <summary>Time drawn by the hands. Assigning it stops the clock from following the system.</summary>
        [Category("Data")]
        [Description("Time drawn by the hands. Assigning it stops the clock from following the system.")]
        public DateTime Time
        {
            get { return _time; }
            set
            {
                DateTime next = value;
                if (_useSystemTime)
                {
                    // Keep the seconds of a bound time honest: the system clock only supplies them while
                    // nobody has assigned a value.
                    _useSystemTime = false;
                    UpdateTimer();
                }

                if (_time == next)
                {
                    return;
                }

                _time = next;
                Invalidate();
                RaiseChanged();
            }
        }

        private bool ShouldSerializeTime()
        {
            // The design-time default is "follow the system clock", so an assigned time is the only
            // case worth writing into the designer file.
            return !_useSystemTime;
        }

        private void ResetTime()
        {
            UseSystemTime = true;
        }

        /// <summary>Whether the hands follow <see cref="DateTime.Now"/>.</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Whether the hands follow DateTime.Now.")]
        public bool UseSystemTime
        {
            get { return _useSystemTime; }
            set
            {
                _useSystemTime = value;
                if (value)
                {
                    _time = DateTime.Now;
                }

                UpdateTimer();
                Invalidate();
            }
        }

        /// <summary>Whether the second hand is drawn.</summary>
        [DefaultValue(true)]
        [Category("Appearance")]
        [Description("Whether the second hand is drawn.")]
        public bool ShowSeconds
        {
            get { return _showSeconds; }
            set
            {
                _showSeconds = value;
                UpdateTimer();
                Invalidate();
            }
        }

        /// <summary>Whether the second hand glides instead of stepping once a second.</summary>
        [DefaultValue(false)]
        [Category("Appearance")]
        [Description("Whether the second hand glides instead of stepping once a second.")]
        public bool SweepSeconds
        {
            get { return _sweepSeconds; }
            set
            {
                _sweepSeconds = value;
                UpdateTimer();
                Invalidate();
            }
        }

        /// <summary>Whether the twelve, three, six and nine sit inside the ring.</summary>
        [DefaultValue(true)]
        [Category("Appearance")]
        [Description("Whether the twelve, three, six and nine sit inside the ring.")]
        public bool ShowNumerals
        {
            get { return _showNumerals; }
            set
            {
                _showNumerals = value;
                Invalidate();
            }
        }

        /// <summary>Whether the time is repeated as text under the dial.</summary>
        [DefaultValue(true)]
        [Category("Appearance")]
        [Description("Whether the time is repeated as text under the dial.")]
        public bool ShowDigital
        {
            get { return _showDigital; }
            set
            {
                _showDigital = value;
                Invalidate();
            }
        }

        [DefaultValue(true)]
        [Category("Appearance")]
        [Description("Whether the digital line runs 00-23 or 1-12 with AM and PM.")]
        public bool Is24Hour
        {
            get { return _is24Hour; }
            set
            {
                _is24Hour = value;
                Invalidate();
            }
        }

        /// <summary>Thickness of the accent ring, in device-independent pixels.</summary>
        [DefaultValue(3)]
        [Category("Appearance")]
        [Description("Thickness of the accent ring, in device-independent pixels.")]
        public int RingThickness
        {
            get { return _ringThickness; }
            set
            {
                _ringThickness = Math.Max(0, value);
                Invalidate();
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (!_useSystemTime)
            {
                return;
            }

            _time = DateTime.Now;
            Invalidate();
            RaiseChanged();
        }

        private void UpdateTimer()
        {
            _timer.Stop();
            if (!IsHandleCreated || !Enabled || !Visible)
            {
                return;
            }

            if (_useSystemTime)
            {
                _timer.Interval = _sweepSeconds && _showSeconds ? SweepTick : SystemTick;
                _timer.Start();
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateTimer();
        }

        private void RaiseChanged()
        {
            EventHandler handler = TimeChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateTimer();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            UpdateTimer();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int reserved = _showDigital ? Scale(28) : 0;
            int diameter = Math.Min(Width, Height - reserved);
            diameter = Math.Max(Scale(40), diameter);
            var face = new RectangleF((Width - diameter) / 2f, Math.Max(0, (Height - reserved - diameter) / 2f),
                diameter, diameter);
            PaintFace(g, face);
            if (_showDigital)
            {
                PaintDigital(g, face);
            }
        }

        private void PaintFace(Graphics g, RectangleF face)
        {
            float inset = ScaleF(RingThickness) + ScaleF(6f);
            var ring = new RectangleF(face.Left + inset / 2f, face.Top + inset / 2f,
                face.Width - inset, face.Height - inset);
            Color surface = ControlHelper.BlendOverParent(this, Palette.ControlAltFillSecondary);
            g.FillEllipse(CachedBrush(ref _faceBrush, surface), ring);

            if (_ringThickness > 0)
            {
                g.DrawEllipse(CachedPen(ref _ringPen, Palette.AccentFillDefault, ScaleF(_ringThickness)),
                    new RectangleF(face.Left + ScaleF(_ringThickness) / 2f,
                        face.Top + ScaleF(_ringThickness) / 2f,
                        face.Width - ScaleF(_ringThickness), face.Height - ScaleF(_ringThickness)));
            }

            Point centre = CentreOf(face);
            float radius = face.Width / 2f - ScaleF(RingThickness) - ScaleF(8f);
            PaintTicks(g, centre, radius);
            if (_showNumerals)
            {
                PaintNumerals(g, centre, radius);
            }

            PaintHands(g, centre, radius);
        }

        private static Point CentreOf(RectangleF face)
        {
            return new Point((int)Math.Round(face.Left + face.Width / 2f),
                (int)Math.Round(face.Top + face.Height / 2f));
        }

        private void PaintTicks(Graphics g, Point centre, float radius)
        {
            Color minor = Enabled ? Palette.TextFillTertiary : Palette.TextFillDisabled;
            Color major = Enabled ? Palette.TextFillPrimary : Palette.TextFillDisabled;
            Pen minorPen = CachedPen(ref _minorTickPen, minor, 1f);
            Pen majorPen = CachedPen(ref _majorTickPen, major, ScaleF(2f));
            for (int i = 0; i < 60; i++)
            {
                bool quarter = i % 15 == 0;
                double angle = i * 6d * Math.PI / 180d;
                float inner = radius - (quarter ? ScaleF(10f) : ScaleF(5f));
                var from = new PointF(centre.X + (float)Math.Sin(angle) * inner,
                    centre.Y - (float)Math.Cos(angle) * inner);
                var to = new PointF(centre.X + (float)Math.Sin(angle) * radius,
                    centre.Y - (float)Math.Cos(angle) * radius);
                g.DrawLine(quarter ? majorPen : minorPen, from, to);
            }
        }

        private void PaintNumerals(Graphics g, Point centre, float radius)
        {
            Color color = Enabled ? Palette.TextFillPrimary : Palette.TextFillDisabled;
            float distance = radius - ScaleF(20f);
            SolidBrush brush = CachedBrush(ref _inkBrush, color);
            for (int i = 0; i < Numerals.Length; i++)
            {
                double angle = i * 90d * Math.PI / 180d;
                var point = new PointF(centre.X + (float)Math.Sin(angle) * distance,
                    centre.Y - (float)Math.Cos(angle) * distance);
                g.DrawString(Numerals[i], FluentTypography.BodyStrong, brush, point, _numeralFormat);
            }
        }

        private void PaintHands(Graphics g, Point centre, float radius)
        {
            double seconds = _time.Second + (_sweepSeconds ? _time.Millisecond / 1000d : 0d);
            double minutes = _time.Minute + seconds / 60d;
            double hours = (_time.Hour % 12) + minutes / 60d;
            Color ink = Enabled ? Palette.TextFillPrimary : Palette.TextFillDisabled;

            DrawHand(g, CachedPen(ref _hourHandPen, ink, ScaleF(5f)), centre, hours / 12d * 360d, radius * 0.55f);
            DrawHand(g, CachedPen(ref _minuteHandPen, ink, ScaleF(3.5f)), centre, minutes / 60d * 360d, radius * 0.8f);
            if (_showSeconds)
            {
                DrawHand(g, CachedPen(ref _secondHandPen, Palette.AccentFillDefault, ScaleF(1.5f)), centre,
                    seconds / 60d * 360d, radius * 0.9f);
            }

            float cap = ScaleF(4f);
            g.FillEllipse(CachedBrush(ref _inkBrush, ink), centre.X - cap, centre.Y - cap, cap * 2f, cap * 2f);
        }

        private void DrawHand(Graphics g, Pen pen, Point centre, double degrees, float length)
        {
            double angle = degrees * Math.PI / 180d;
            var tip = new PointF(centre.X + (float)Math.Sin(angle) * length,
                centre.Y - (float)Math.Cos(angle) * length);
            var tail = new PointF(centre.X - (float)Math.Sin(angle) * length * 0.16f,
                centre.Y + (float)Math.Cos(angle) * length * 0.16f);
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            g.DrawLine(pen, tail, tip);
        }

        private void PaintDigital(Graphics g, RectangleF face)
        {
            string text = _is24Hour
                ? _time.ToString(_showSeconds ? "HH:mm:ss" : "HH:mm")
                : _time.ToString(_showSeconds ? "hh:mm:ss tt" : "hh:mm tt");
            Color color = Enabled ? Palette.TextFillPrimary : Palette.TextFillDisabled;
            int top = (int)Math.Round(face.Bottom) + Scale(2);
            g.DrawString(text, FluentTypography.Title, CachedBrush(ref _inkBrush, color),
                new RectangleF(0, top, Width, Scale(24)), _digitalFormat);
        }

        // A palette switch reaches the next paint as a different color, which refits the slot.
        private SolidBrush CachedBrush(ref SolidBrush slot, Color color)
        {
            if (slot != null && slot.Color.ToArgb() == color.ToArgb())
            {
                return slot;
            }

            SolidBrush previous = slot;
            slot = new SolidBrush(color);
            if (previous != null)
            {
                previous.Dispose();
            }

            return slot;
        }

        private Pen CachedPen(ref Pen slot, Color color, float width)
        {
            if (slot != null && slot.Color.ToArgb() == color.ToArgb() && slot.Width == width)
            {
                return slot;
            }

            Pen previous = slot;
            slot = new Pen(color, width);
            if (previous != null)
            {
                previous.Dispose();
            }

            return slot;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                _numeralFormat.Dispose();
                _digitalFormat.Dispose();
                _faceBrush?.Dispose();
                _inkBrush?.Dispose();
                _ringPen?.Dispose();
                _minorTickPen?.Dispose();
                _majorTickPen?.Dispose();
                _hourHandPen?.Dispose();
                _minuteHandPen?.Dispose();
                _secondHandPen?.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

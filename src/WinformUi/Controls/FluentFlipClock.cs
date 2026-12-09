using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Split-flap clock: the digits are cards whose upper half folds down whenever a value changes.
    /// Assign <see cref="Time"/> to drive it from anything other than the system clock, such as a
    /// countdown.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("TimeChanged")]
    [DefaultProperty("Time")]
    public class FluentFlipClock : FluentControlBase
    {
        private const int TickInterval = 15;
        private const int MaximumDigits = 8;

        private readonly Timer _systemTimer = new Timer();
        private readonly Timer _flipTimer = new Timer();
        private readonly int[] _shown = new int[MaximumDigits];
        private readonly int[] _target = new int[MaximumDigits];
        private readonly double[] _progress = new double[MaximumDigits];
        private readonly DateTime[] _started = new DateTime[MaximumDigits];
        private readonly int[] _lastDigits = new int[MaximumDigits];

        private DateTime _time = DateTime.Now;
        private bool _useSystemTime = true;
        private bool _showSeconds = true;
        private bool _is24Hour = true;
        private Size _digitSize = new Size(46, 66);
        private int _flipDuration = 320;
        private Color _cardBackColor = Color.Empty;
        private Color _cardForeColor = Color.Empty;
        private Font _digitFont;
        private int _digitFontHeight;

        /// <summary>Raised whenever the digits on show change.</summary>
        public event EventHandler TimeChanged;

        public FluentFlipClock()
        {
            Size = new Size(320, 92);
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
            _systemTimer.Interval = 1000;
            _systemTimer.Tick += OnSystemTick;
            _flipTimer.Interval = TickInterval;
            _flipTimer.Tick += OnFlipTick;
            for (int i = 0; i < MaximumDigits; i++)
            {
                _shown[i] = -1;
                _lastDigits[i] = -1;
            }

            UpdateSystemTimer();
        }

        /// <summary>Time shown by the cards. Assigning it stops the clock from following the system.</summary>
        [Category("Data")]
        [Description("Time shown by the cards. Assigning it stops the clock from following the system.")]
        public DateTime Time
        {
            get { return _time; }
            set
            {
                if (_useSystemTime)
                {
                    _useSystemTime = false;
                    UpdateSystemTimer();
                }

                if (_time == value)
                {
                    return;
                }

                _time = value;
                ApplyTime();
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

        /// <summary>Whether the cards follow <see cref="DateTime.Now"/>.</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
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

                UpdateSystemTimer();
                ApplyTime();
            }
        }

        /// <summary>Whether the seconds pair is shown.</summary>
        [DefaultValue(true)]
        [Category("Appearance")]
        public bool ShowSeconds
        {
            get { return _showSeconds; }
            set
            {
                _showSeconds = value;
                ResetShown();
                Invalidate();
            }
        }

        /// <summary>Whether the hour card runs 00-23 or 01-12.</summary>
        [DefaultValue(true)]
        [Category("Appearance")]
        public bool Is24Hour
        {
            get { return _is24Hour; }
            set
            {
                _is24Hour = value;
                ResetShown();
                Invalidate();
            }
        }

        /// <summary>Size of one digit card.</summary>
        [Category("Layout")]
        [DefaultValue(typeof(Size), "46, 66")]
        public Size DigitSize
        {
            get { return _digitSize; }
            set
            {
                _digitSize = new Size(Math.Max(16, value.Width), Math.Max(24, value.Height));
                InvalidateDigitFont();
                Invalidate();
            }
        }

        /// <summary>Milliseconds a flap takes to fold down; 0 snaps the digit.</summary>
        [Category("Behavior")]
        [DefaultValue(320)]
        public int FlipDuration
        {
            get { return _flipDuration; }
            set { _flipDuration = Math.Max(0, value); }
        }

        /// <summary>
        /// Card surface colour; <see cref="Color.Empty"/> follows the theme, which keeps the cards in
        /// contrast with the page in both light and dark.
        /// </summary>
        [Category("Fluent")]
        [DefaultValue(typeof(Color), "")]
        public Color CardBackColor
        {
            get { return _cardBackColor; }
            set
            {
                _cardBackColor = value;
                Invalidate();
            }
        }

        /// <summary>Digit colour; <see cref="Color.Empty"/> follows the theme.</summary>
        [Category("Fluent")]
        [DefaultValue(typeof(Color), "")]
        public Color CardForeColor
        {
            get { return _cardForeColor; }
            set
            {
                _cardForeColor = value;
                Invalidate();
            }
        }

        private Color CardSurface
        {
            get { return _cardBackColor.IsEmpty ? Palette.ControlStrongFillDefault : _cardBackColor; }
        }

        private Color CardInk
        {
            get
            {
                if (!_cardForeColor.IsEmpty)
                {
                    return _cardForeColor;
                }

                // The card follows the strong-fill token, which inverts between themes, so the digit
                // colour is measured off the composited card the same way FluentShield reads its subject
                // segment: light digits on the dark card a light page produces, dark ones on the pale
                // card a dark page produces.
                Color card = AccentColor.Blend(CardSurface, ControlHelper.GetEffectiveBackground(this));
                int luma = (int)(0.299d * card.R + 0.587d * card.G + 0.114d * card.B);
                return luma > 150 ? Color.FromArgb(255, 24, 24, 24) : Palette.TextOnAccentPrimary;
            }
        }

        private void OnSystemTick(object sender, EventArgs e)
        {
            if (!_useSystemTime)
            {
                return;
            }

            _time = DateTime.Now;
            ApplyTime();
        }

        private void UpdateSystemTimer()
        {
            _systemTimer.Stop();
            if (_useSystemTime && IsHandleCreated && Enabled && Visible)
            {
                _systemTimer.Start();
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateSystemTimer();
        }

        private void ResetShown()
        {
            for (int i = 0; i < MaximumDigits; i++)
            {
                _shown[i] = -1;
                _progress[i] = 1d;
            }
        }

        /// <summary>Pushes the current time into the digit cards, flipping the ones that moved.</summary>
        private void ApplyTime()
        {
            int[] digits = CurrentDigits();
            bool changed = false;
            bool animating = false;
            for (int i = 0; i < MaximumDigits; i++)
            {
                int next = i < digits.Length ? digits[i] : -1;
                if (next != _lastDigits[i])
                {
                    changed = true;
                    _lastDigits[i] = next;
                }

                if (next < 0 || next == _shown[i])
                {
                    continue;
                }

                if (_shown[i] < 0 || _flipDuration == 0)
                {
                    _shown[i] = next;
                    _progress[i] = 1d;
                    continue;
                }

                _target[i] = next;
                _progress[i] = 0d;
                _started[i] = DateTime.UtcNow;
                animating = true;
            }

            if (animating && IsHandleCreated)
            {
                _flipTimer.Start();
            }

            Invalidate();
            if (changed)
            {
                RaiseChanged();
            }
        }

        private void RaiseChanged()
        {
            EventHandler handler = TimeChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void OnFlipTick(object sender, EventArgs e)
        {
            bool running = false;
            for (int i = 0; i < MaximumDigits; i++)
            {
                if (_progress[i] >= 1d)
                {
                    continue;
                }

                double elapsed = (DateTime.UtcNow - _started[i]).TotalMilliseconds;
                double t = _flipDuration <= 0 ? 1d : elapsed / _flipDuration;
                if (t >= 1d)
                {
                    _shown[i] = _target[i];
                    _progress[i] = 1d;
                }
                else
                {
                    // The fold slows as it lands, so the card settles instead of snapping.
                    _progress[i] = 1d - Math.Pow(1d - t, 2d);
                    running = true;
                }
            }

            Invalidate();
            if (!running)
            {
                _flipTimer.Stop();
            }
        }

        /// <summary>Hour, minute and second as single digits, most significant first.</summary>
        private int[] CurrentDigits()
        {
            int hour = _is24Hour ? _time.Hour : ((_time.Hour + 11) % 12) + 1;
            var digits = new List<int>();
            AppendPair(digits, hour);
            AppendPair(digits, _time.Minute);
            if (_showSeconds)
            {
                AppendPair(digits, _time.Second);
            }

            return digits.ToArray();
        }

        private static void AppendPair(List<int> digits, int value)
        {
            digits.Add(value / 10 % 10);
            digits.Add(value % 10);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateSystemTimer();
            ApplyTime();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            UpdateSystemTimer();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            int[] digits = CurrentDigits();
            int width = Scale(_digitSize.Width);
            int height = Scale(_digitSize.Height);
            int gap = Scale(4);
            int separator = Scale(14);
            int total = digits.Length * width + separator * (digits.Length / 2 - 1) + (digits.Length - 1) * gap;
            if (!_is24Hour)
            {
                total += Scale(30);
            }

            int x = Math.Max(0, (Width - total) / 2);
            int y = Math.Max(0, (Height - height) / 2);
            for (int i = 0; i < digits.Length && i < MaximumDigits; i++)
            {
                if (i > 0 && i % 2 == 0)
                {
                    PaintSeparator(g, x + gap / 2, y, separator - gap, height);
                    x += separator;
                }

                PaintCard(g, new Rectangle(x, y, width, height), _shown[i], _target[i], _progress[i]);
                x += width + gap;
            }

            if (!_is24Hour)
            {
                PaintMeridiem(g, x, y, height);
            }
        }

        private void PaintCard(Graphics g, Rectangle bounds, int shown, int target, double progress)
        {
            using (var brush = new SolidBrush(CardSurface))
            {
                FluentGraphics.FillRoundedRect(g, brush, bounds, ScaleF(6f));
            }

            int half = Math.Max(1, bounds.Height / 2);
            bool folding = progress < 1d && shown >= 0 && target >= 0;
            DrawHalf(g, bounds, half, folding ? target : shown, true);
            DrawHalf(g, bounds, half, folding && progress >= 0.5d ? target : shown, false);
            if (folding)
            {
                PaintFlap(g, bounds, half, shown, target, progress);
            }

            using (var pen = new Pen(Color.FromArgb(120, CardInk), 1f))
            {
                g.DrawLine(pen, bounds.Left + 1, bounds.Top + half, bounds.Right - 1, bounds.Top + half);
            }
        }

        /// <summary>One static half of the card: the digit laid out over the whole card, cut at the fold.</summary>
        private void DrawHalf(Graphics g, Rectangle card, int half, int digit, bool upper)
        {
            if (digit < 0)
            {
                return;
            }

            Rectangle area = upper
                ? new Rectangle(card.Left, card.Top, card.Width, half)
                : new Rectangle(card.Left, card.Top + half, card.Width, card.Height - half);
            DrawDigit(g, card, area, digit);
        }

        /// <summary>
        /// The moving part of the fold: the old top half swings down over the fold line, then the new
        /// bottom half unfolds from it. The digit is squeezed with the flap so the card reads as one
        /// sheet of plastic rather than two clipped halves.
        /// </summary>
        private void PaintFlap(Graphics g, Rectangle card, int half, int shown, int target, double progress)
        {
            bool first = progress < 0.5d;
            double share = first ? progress * 2d : (progress - 0.5d) * 2d;
            double height = first ? 1d - share : share;
            int flapHeight = Math.Max(1, (int)Math.Round(half * height));
            Rectangle flap = first
                ? new Rectangle(card.Left, card.Top + half - flapHeight, card.Width, flapHeight)
                : new Rectangle(card.Left, card.Top + half, card.Width, flapHeight);
            DrawDigit(g, flap, flap, first ? shown : target);

            using (var brush = new SolidBrush(Color.FromArgb((int)Math.Round(110 * (1d - height)), 0, 0, 0)))
            {
                g.FillRectangle(brush, flap);
            }
        }

        private void DrawDigit(Graphics g, Rectangle layout, Rectangle clip, int digit)
        {
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(clip, CombineMode.Replace);
                Color ink = CardInk;
                if (!Enabled && _cardForeColor.IsEmpty)
                {
                    ink = Color.FromArgb(119, ink.R, ink.G, ink.B);
                }
                using (var brush = new SolidBrush(ink))
                using (var format = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center,
                    FormatFlags = StringFormatFlags.NoWrap
                })
                {
                    g.DrawString(digit.ToString(), DigitFont(layout.Height), brush, layout, format);
                }
            }
            finally
            {
                g.Restore(state);
            }
        }

        /// <summary>Bold digit sized to fill a card of the given height.</summary>
        private Font DigitFont(int height)
        {
            if (_digitFont == null || _digitFontHeight != height)
            {
                Font previous = _digitFont;
                float points = height * 0.62f * 72f / Math.Max(96, ControlHelper.DpiOf(this));
                _digitFont = new Font(FluentTypography.ResolvedFamily, Math.Max(6f, points),
                    FontStyle.Bold, GraphicsUnit.Point);
                _digitFontHeight = height;
                if (previous != null)
                {
                    previous.Dispose();
                }
            }

            return _digitFont;
        }

        private void InvalidateDigitFont()
        {
            _digitFontHeight = 0;
        }

        private void PaintSeparator(Graphics g, int x, int y, int width, int height)
        {
            Color color = Enabled ? CardInk : Palette.TextFillDisabled;
            int dot = Scale(5);
            int centre = x + Math.Max(0, (width - dot) / 2);
            using (var brush = new SolidBrush(color))
            {
                g.FillEllipse(brush, centre, y + height / 2 - dot, dot, dot);
                g.FillEllipse(brush, centre, y + height / 2 + Scale(3), dot, dot);
            }
        }

        private void PaintMeridiem(Graphics g, int x, int y, int height)
        {
            string text = _time.Hour < 12 ? "AM" : "PM";
            Color color = Enabled ? Palette.TextFillSecondary : Palette.TextFillDisabled;
            using (var format = new StringFormat
            {
                Alignment = StringAlignment.Near,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap
            })
            using (var brush = new SolidBrush(color))
            {
                g.DrawString(text, FluentTypography.BodyStrong, brush,
                    new RectangleF(x + Scale(4), y, Scale(30), height), format);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _systemTimer.Dispose();
                _flipTimer.Dispose();
                if (_digitFont != null)
                {
                    _digitFont.Dispose();
                    _digitFont = null;
                }
            }

            base.Dispose(disposing);
        }
    }
}

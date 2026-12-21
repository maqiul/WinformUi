using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Progress visual drawn inside a <see cref="FluentProgressButton"/>.</summary>
    public enum FluentProgressStyle
    {
        /// <summary>A bar that grows with <see cref="FluentProgressButton.ProgressValue"/>.</summary>
        Continuous,
        /// <summary>An indeterminate segment sliding along the button.</summary>
        Cyclic
    }

    /// <summary>
    /// Button that doubles as a progress indicator: the click stays available while idle and
    /// a determinate or indeterminate Fluent progress visual is drawn inside the shell once
    /// the work starts.
    /// </summary>
    [ToolboxItem(true)]
    public class FluentProgressButton : FluentButton
    {
        private const double CyclicSpan = 0.34;

        private readonly Timer _timer;
        private bool _isProgressing;
        private double _progressValue;
        private double _progressMaximum = 100;
        private float _progressThickness = 3f;
        private FluentProgressStyle _progressStyle = FluentProgressStyle.Continuous;
        private double _cyclicOffset;

        public FluentProgressButton()
        {
            _timer = new Timer { Interval = 40 };
            _timer.Tick += (s, e) =>
            {
                _cyclicOffset += 0.02;
                if (_cyclicOffset > 1 + CyclicSpan)
                {
                    _cyclicOffset = -CyclicSpan;
                }

                Invalidate();
            };
        }

        /// <summary>Whether the button is showing a progress visual and ignoring clicks.</summary>
        [DefaultValue(false)]
        [Category("Behavior")]
        [Description("Whether the button is showing a progress visual and ignoring clicks.")]
        public bool IsProgressing
        {
            get { return _isProgressing; }
            set
            {
                if (_isProgressing != value)
                {
                    _isProgressing = value;
                    if (value)
                    {
                        _cyclicOffset = -CyclicSpan;
                        _timer.Start();
                    }
                    else
                    {
                        _timer.Stop();
                    }

                    Invalidate();
                }
            }
        }

        [DefaultValue(FluentProgressStyle.Continuous)]
        [Category("Fluent")]
        [Description("Whether the button shows a growing bar or a sliding segment.")]
        public FluentProgressStyle ProgressStyle
        {
            get { return _progressStyle; }
            set { _progressStyle = value; Invalidate(); }
        }

        [DefaultValue(0d)]
        [Category("Data")]
        [Description("How far the progress visual is filled.")]
        public double ProgressValue
        {
            get { return _progressValue; }
            set
            {
                double clamped = Math.Max(0, Math.Min(_progressMaximum, value));
                if (Math.Abs(_progressValue - clamped) > double.Epsilon)
                {
                    _progressValue = clamped;
                    Invalidate();
                }
            }
        }

        [DefaultValue(100d)]
        [Category("Data")]
        [Description("Value the progress visual reads as full; zero or less counts as 100 percent.")]
        public double ProgressMaximum
        {
            get { return _progressMaximum; }
            set
            {
                _progressMaximum = value <= 0 ? 1 : value;
                ProgressValue = _progressValue;
                Invalidate();
            }
        }

        /// <summary>Thickness of the progress bar in device-independent pixels.</summary>
        [DefaultValue(3f)]
        [Category("Fluent")]
        [Description("Thickness of the progress bar in device-independent pixels.")]
        public float ProgressThickness
        {
            get { return _progressThickness; }
            set { _progressThickness = Math.Max(1f, value); Invalidate(); }
        }

        /// <summary>Starts the visual; equivalent to <c>IsProgressing = true</c>.</summary>
        public void StartProgress()
        {
            ProgressValue = 0;
            IsProgressing = true;
        }

        /// <summary>Stops the visual and clears the value.</summary>
        public void StopProgress()
        {
            IsProgressing = false;
            ProgressValue = 0;
        }

        /// <summary>Adds to <see cref="ProgressValue"/>, clamped to <see cref="ProgressMaximum"/>.</summary>
        public void Increment(double value)
        {
            ProgressValue = _progressValue + value;
        }

        protected override void OnClick(EventArgs e)
        {
            if (_isProgressing)
            {
                return;
            }

            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            // A determinate value paints even before the indeterminate visual is started.
            bool determinate = _progressStyle == FluentProgressStyle.Continuous && _progressValue > 0;
            if (!_isProgressing && !determinate)
            {
                return;
            }

            Graphics g = e.Graphics;
            var bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fill = Appearance == ControlAppearance.Primary
                ? Palette.TextOnAccentPrimary
                : Palette.SystemAccentColorPrimary;

            var state = g.Save();
            using (var path = FluentGraphics.RoundedRect(bounds, CornerRadius))
            {
                g.SetClip(path);
                float thickness = ProgressThickness * (DpiScaleForPaint);
                float y = bounds.Bottom - thickness - 0.5f;

                if (_progressStyle == FluentProgressStyle.Continuous)
                {
                    double fraction = _progressMaximum <= 0 ? 0 : _progressValue / _progressMaximum;
                    fraction = Math.Max(0, Math.Min(1, fraction));
                    using (var brush = new SolidBrush(fill))
                    {
                        g.FillRectangle(brush, bounds.X, y, bounds.Width * (float)fraction, thickness);
                    }
                }
                else
                {
                    float left = bounds.X + bounds.Width * (float)_cyclicOffset;
                    using (var brush = new SolidBrush(fill))
                    {
                        g.FillRectangle(brush, left, y, bounds.Width * (float)CyclicSpan, thickness);
                    }
                }

                g.Restore(state);
            }
        }

        private float DpiScaleForPaint => ControlHelper.DpiOf(this) / 96f;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

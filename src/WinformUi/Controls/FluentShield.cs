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
    /// Fluent shield: a two-segment status badge with a subject on the dark side and the verdict on
    /// the coloured side. Build servers, licence states and health indicators fit it; the control
    /// sizes itself to its content.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Status")]
    public class FluentShield : FluentControlBase
    {
        /// <summary>A subject and a verdict are information a reader should speak, so it is static text.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.StaticText; }
        }

        private const int HorizontalPadding = 8;
        private const int GlyphSize = 12;
        private const int SegmentGap = 6;

        private string _subject = "build";
        private string _status = "passing";
        private ControlAppearance _appearance = ControlAppearance.Success;
        private SymbolRegular _icon = SymbolRegular.Shield24;
        private float _cornerRadius = FluentGraphics.ControlCornerRadius;

        public FluentShield()
        {
            BackColor = Color.Transparent;
            AutoSize = true;
            TabStop = false;
            Cursor = Cursors.Default;
            SizeToContent();
        }

        /// <summary>Left segment label: what is being reported.</summary>
        [DefaultValue("build")]
        [Category("Fluent")]
        [Description("Left segment label: what is being reported.")]
        public string Subject
        {
            get { return _subject; }
            set
            {
                _subject = value ?? string.Empty;
                SizeToContent();
                Invalidate();
            }
        }

        /// <summary>Right segment label: the verdict.</summary>
        [DefaultValue("passing")]
        [Category("Fluent")]
        [Description("Right segment label: the verdict.")]
        public string Status
        {
            get { return _status; }
            set
            {
                _status = value ?? string.Empty;
                SizeToContent();
                Invalidate();
            }
        }

        /// <summary>Alias of <see cref="Status"/>, so assigning the inherited text reaches the verdict segment.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override string Text
        {
            get { return _status; }
            set { Status = value; }
        }

        /// <summary>Selects the colour of the verdict segment.</summary>
        [DefaultValue(ControlAppearance.Success)]
        [Category("Fluent")]
        [Description("Selects the colour of the verdict segment.")]
        public ControlAppearance Appearance
        {
            get { return _appearance; }
            set
            {
                _appearance = value;
                Invalidate();
            }
        }

        /// <summary>Glyph painted in front of the subject; <see cref="SymbolRegular.Empty"/> hides it.</summary>
        [DefaultValue(SymbolRegular.Shield24)]
        [Category("Fluent")]
        [Description("Glyph painted in front of the subject; SymbolRegular.Empty hides it.")]
        public SymbolRegular Icon
        {
            get { return _icon; }
            set
            {
                _icon = value;
                SizeToContent();
                Invalidate();
            }
        }

        [DefaultValue(FluentGraphics.ControlCornerRadius)]
        [Category("Fluent")]
        [Description("Roundness of the two segments, in device-independent pixels.")]
        public float CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                _cornerRadius = Math.Max(0f, value);
                Invalidate();
            }
        }

        private int BadgeHeight
        {
            get { return Math.Max(Scale(20), Scale(Font.Height + 6)); }
        }

        /// <summary>Resizes the badge to both segments; <see cref="Control.PreferredSize"/> relies on it.</summary>
        public void SizeToContent()
        {
            Size preferred = Measure();
            Size = new Size(Math.Max(Scale(24), preferred.Width), preferred.Height);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size preferred = Measure();
            return new Size(Math.Max(Scale(24), preferred.Width), preferred.Height);
        }

        private Size Measure()
        {
            if (IsHandleCreated)
            {
                using (Graphics g = CreateGraphics())
                {
                    return MeasureCore(g);
                }
            }

            using (var canvas = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(canvas))
            {
                return MeasureCore(g);
            }
        }

        private Size MeasureCore(Graphics g)
        {
            int width = Scale(HorizontalPadding) * 2;
            if (_icon != SymbolRegular.Empty)
            {
                width += Scale(GlyphSize) + Scale(4);
            }

            width += MeasureWidth(g, _subject) + MeasureWidth(g, _status) + Scale(SegmentGap) * 2;
            return new Size(width, BadgeHeight);
        }

        private int MeasureWidth(Graphics g, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            return TextRenderer.MeasureText(g, text, FluentTypography.BodyStrong, Size.Empty,
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;
        }

        private Color StatusFill
        {
            get
            {
                FluentPalette p = Palette;
                switch (_appearance)
                {
                    case ControlAppearance.Success:
                        return p.SystemFillSuccess;
                    case ControlAppearance.Danger:
                        return p.SystemFillCritical;
                    case ControlAppearance.Caution:
                        return p.SystemFillCaution;
                    case ControlAppearance.Info:
                        return p.SystemFillAttention;
                    case ControlAppearance.Primary:
                        return p.AccentFillDefault;
                    case ControlAppearance.Dark:
                        return Color.FromArgb(255, 32, 32, 32);
                    case ControlAppearance.Light:
                        return Color.FromArgb(255, 238, 238, 238);
                    case ControlAppearance.Transparent:
                    case ControlAppearance.Secondary:
                    default:
                        return p.ControlStrongFillDefault;
                }
            }
        }

        private Color StatusText
        {
            get
            {
                if (_appearance == ControlAppearance.Light || _appearance == ControlAppearance.Transparent)
                {
                    return Palette.TextFillPrimary;
                }

                return _appearance == ControlAppearance.Secondary || _appearance == ControlAppearance.Dark
                    ? Palette.TextOnAccentPrimary
                    : ContrastingText(StatusFill);
            }
        }

        /// <summary>Picks light or dark text so the verdict stays readable on any fill.</summary>
        private Color ContrastingText(Color fill)
        {
            int luminance = (int)(0.299d * fill.R + 0.587d * fill.G + 0.114d * fill.B);
            return luminance > 150 ? Color.FromArgb(255, 24, 24, 24) : Palette.TextOnAccentPrimary;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);

            Color subjectFill = Palette.ControlStrongFillDefault;
            Color statusFill = StatusFill;
            Color subjectText = Enabled ? Palette.TextOnAccentPrimary : Palette.TextOnAccentDisabled;
            Color statusText = Enabled ? StatusText : Palette.TextOnAccentDisabled;
            if (!Enabled)
            {
                statusFill = AccentColor.Blend(Color.FromArgb(96, statusFill), ControlHelper.GetEffectiveBackground(this));
                subjectFill = AccentColor.Blend(Color.FromArgb(96, subjectFill), ControlHelper.GetEffectiveBackground(this));
            }

            var bounds = new RectangleF(0f, 0f, Width, Height);
            int subjectWidth = SubjectWidth(g);

            GraphicsState state = g.Save();
            using (var path = FluentGraphics.RoundedRect(bounds, _cornerRadius))
            using (var clip = new Region(path))
            {
                g.SetClip(clip, CombineMode.Replace);
                using (var brush = new SolidBrush(subjectFill))
                {
                    g.FillRectangle(brush, 0, 0, subjectWidth, Height);
                }

                using (var brush = new SolidBrush(statusFill))
                {
                    g.FillRectangle(brush, subjectWidth, 0, Math.Max(0, Width - subjectWidth), Height);
                }

                using (var line = new Pen(Color.FromArgb(36, 255, 255, 255), 1f))
                {
                    g.DrawLine(line, subjectWidth, 0, subjectWidth, Height);
                }
            }

            g.Restore(state);

            int x = Scale(HorizontalPadding);
            if (_icon != SymbolRegular.Empty)
            {
                int box = Scale(GlyphSize);
                FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)_icon),
                    FluentTypography.IconRegular(box * 0.72f), subjectText,
                    new RectangleF(x, (Height - box) / 2f, box, box));
                x += box + Scale(4);
            }

            using (var format = new StringFormat(StringFormatFlags.NoWrap))
            {
                format.Alignment = StringAlignment.Near;
                format.LineAlignment = StringAlignment.Center;

                if (!string.IsNullOrEmpty(_subject))
                {
                    int textWidth = MeasureWidth(g, _subject);
                    FluentGraphics.DrawText(g, _subject, FluentTypography.BodyStrong, subjectText,
                        new RectangleF(x, 0, textWidth, Height), format);
                }

                if (!string.IsNullOrEmpty(_status))
                {
                    int right = Width - Scale(HorizontalPadding);
                    int textWidth = MeasureWidth(g, _status);
                    FluentGraphics.DrawText(g, _status, FluentTypography.BodyStrong, statusText,
                        new RectangleF(Math.Max(subjectWidth + Scale(3), right - textWidth), 0, textWidth, Height), format);
                }
            }
        }

        private int SubjectWidth(Graphics g)
        {
            int width = Scale(HorizontalPadding);
            if (_icon != SymbolRegular.Empty)
            {
                width += Scale(GlyphSize) + Scale(4);
            }

            width += MeasureWidth(g, _subject) + Scale(SegmentGap);
            return Math.Min(Width, Math.Max(Scale(8), width));
        }
    }
}

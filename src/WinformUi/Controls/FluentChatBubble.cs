using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Which side of the conversation a <see cref="FluentChatBubble"/> sits on.</summary>
    public enum FluentChatPlacement
    {
        /// <summary>Somebody else: avatar on the left, neutral bubble.</summary>
        Left,

        /// <summary>The local user: avatar on the right, accent fill.</summary>
        Right
    }

    /// <summary>
    /// Fluent chat bubble: avatar, optional header, optional image and wrapped text inside a
    /// corner-flattened bubble, optionally pointed at the avatar.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Text")]
    public class FluentChatBubble : FluentControlBase
    {
        /// <summary>A message bubble carries plain text, and its Text is that message.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.StaticText; }
        }

        private const int AvatarBox = 32;
        private const int AvatarGap = 8;
        private const int BubblePadding = 10;
        private const int Radius = 8;
        private const int TailWidth = 7;
        private const int TailHeight = 12;
        private const int HeaderGap = 3;
        private const int ImageGap = 6;

        private string _header = string.Empty;
        private Image _image;
        private bool _showAvatar = true;
        private bool _showTail;
        private bool _useAccent = true;
        private SymbolRegular _avatarGlyph = SymbolRegular.Person24;
        private FluentChatPlacement _placement = FluentChatPlacement.Left;
        private int _maxContentWidth = 320;

        public FluentChatBubble()
        {
            BackColor = Color.Transparent;
            AutoSize = true;
            TabStop = false;
            Text = "Message";
            SizeToContent();
        }

        /// <summary>Small caption above the message, usually a display name.</summary>
        [DefaultValue("")]
        [Category("Fluent")]
        [Description("Small caption above the message, usually a display name.")]
        public string Header
        {
            get { return _header; }
            set
            {
                _header = value ?? string.Empty;
                SizeToContent();
                Invalidate();
            }
        }

        /// <summary>Picture rendered above the message inside the bubble.</summary>
        [DefaultValue(null)]
        [RefreshProperties(RefreshProperties.Repaint)]
        [Localizable(true)]
        [Category("Fluent")]
        [Description("Picture rendered above the message inside the bubble.")]
        public Image Image
        {
            get { return _image; }
            set
            {
                _image = value;
                SizeToContent();
                Invalidate();
            }
        }

        [DefaultValue(FluentChatPlacement.Left)]
        [Category("Fluent")]
        [Description("Which side of the conversation the bubble sits on.")]
        public FluentChatPlacement Placement
        {
            get { return _placement; }
            set
            {
                if (_placement == value)
                {
                    return;
                }

                _placement = value;
                SizeToContent();
                Invalidate();
            }
        }

        /// <summary>Whether the avatar disc is painted.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Whether the avatar disc is painted.")]
        public bool ShowAvatar
        {
            get { return _showAvatar; }
            set
            {
                _showAvatar = value;
                SizeToContent();
                Invalidate();
            }
        }

        [DefaultValue(SymbolRegular.Person24)]
        [Category("Fluent")]
        [Description("Glyph drawn inside the avatar disc.")]
        public SymbolRegular AvatarGlyph
        {
            get { return _avatarGlyph; }
            set { _avatarGlyph = value; Invalidate(); }
        }

        /// <summary>Whether the pointer triangle is drawn towards the avatar.</summary>
        [DefaultValue(false)]
        [Category("Fluent")]
        [Description("Whether the pointer triangle is drawn towards the avatar.")]
        public bool ShowTail
        {
            get { return _showTail; }
            set
            {
                _showTail = value;
                SizeToContent();
                Invalidate();
            }
        }

        /// <summary>Whether the local side uses the accent fill instead of the neutral bubble.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Whether the local side uses the accent fill instead of the neutral bubble.")]
        public bool UseAccent
        {
            get { return _useAccent; }
            set { _useAccent = value; Invalidate(); }
        }

        /// <summary>Widest the bubble grows before text wraps, in device-independent pixels.</summary>
        [DefaultValue(320)]
        [Category("Fluent")]
        [Description("Widest the bubble grows before text wraps, in device-independent pixels.")]
        public int MaxContentWidth
        {
            get { return _maxContentWidth; }
            set
            {
                _maxContentWidth = Math.Max(80, value);
                SizeToContent();
                Invalidate();
            }
        }

        [Description("Message text wrapped inside the bubble.")]
        public override string Text
        {
            get { return base.Text; }
            set
            {
                if (base.Text != value)
                {
                    base.Text = value;
                    SizeToContent();
                    Invalidate();
                }
            }
        }

        private bool Mine
        {
            get { return _placement == FluentChatPlacement.Right; }
        }

        /// <summary>Resizes the bubble to its content; <see cref="Control.PreferredSize"/> relies on it.</summary>
        public void SizeToContent()
        {
            Size = MeasureCore();
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            return MeasureCore();
        }

        private Size MeasureCore()
        {
            if (IsHandleCreated)
            {
                using (Graphics g = CreateGraphics())
                {
                    return BuildLayout(g).Total;
                }
            }

            using (var canvas = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(canvas))
            {
                return BuildLayout(g).Total;
            }
        }

        private struct BubbleLayout
        {
            public Size Total;
            public RectangleF Bubble;
            public RectangleF Avatar;
            public RectangleF Header;
            public RectangleF Image;
            public RectangleF Content;
        }

        private BubbleLayout BuildLayout(Graphics g)
        {
            int pad = Scale(BubblePadding);
            int contentMax = Scale(_maxContentWidth);

            int imageWidth = 0;
            int imageHeight = 0;
            if (_image != null && _image.Width > 0 && _image.Height > 0)
            {
                imageWidth = Math.Min(contentMax, _image.Width);
                imageHeight = Math.Max(1, (int)Math.Round((double)_image.Height * imageWidth / _image.Width));
                if (imageHeight > contentMax)
                {
                    imageHeight = contentMax;
                    imageWidth = Math.Max(1, (int)Math.Round((double)_image.Width * imageHeight / _image.Height));
                }
            }

            int textWidth = 0;
            int textHeight = 0;
            if (!string.IsNullOrEmpty(Text))
            {
                Size measured = TextRenderer.MeasureText(g, Text, FluentTypography.Body,
                    new Size(contentMax, int.MaxValue), TextFormatFlags.WordBreak);
                textWidth = Math.Min(contentMax, measured.Width);
                textHeight = measured.Height;
            }

            int inner = Math.Max(Math.Max(imageWidth, textWidth), 1);
            int bubbleWidth = inner + pad * 2;

            int headerHeight = 0;
            int headerText = 0;
            if (!string.IsNullOrEmpty(_header))
            {
                headerText = TextRenderer.MeasureText(g, _header, FluentTypography.Caption,
                    new Size(contentMax, int.MaxValue), TextFormatFlags.WordBreak).Height;
                headerHeight = headerText + Scale(HeaderGap);
            }

            int bubbleHeight = pad * 2 + headerHeight;
            if (imageHeight > 0)
            {
                bubbleHeight += imageHeight + (textHeight > 0 ? Scale(ImageGap) : 0);
            }

            bubbleHeight += textHeight;

            int tail = _showTail ? Scale(TailWidth) : 0;
            int avatarBox = _showAvatar ? Scale(AvatarBox) : 0;
            int avatarGap = _showAvatar ? Scale(AvatarGap) : 0;
            bool mine = _placement == FluentChatPlacement.Right;

            int leftInset = mine ? tail : Math.Max(tail, avatarBox + avatarGap);
            int rightInset = mine ? Math.Max(tail, avatarBox + avatarGap) : 0;
            int totalWidth = leftInset + bubbleWidth + rightInset;

            var layout = new BubbleLayout();
            layout.Total = new Size(totalWidth, Math.Max(bubbleHeight, avatarBox));
            layout.Bubble = new RectangleF(leftInset, 0, bubbleWidth, bubbleHeight);
            layout.Avatar = avatarBox > 0
                ? new RectangleF(mine ? leftInset + bubbleWidth + avatarGap : leftInset - avatarBox - avatarGap,
                    0, avatarBox, avatarBox)
                : RectangleF.Empty;

            float cursor = pad;
            if (headerText > 0)
            {
                layout.Header = new RectangleF(layout.Bubble.X + pad, cursor, inner, headerText);
                cursor += headerHeight;
            }

            if (imageHeight > 0)
            {
                layout.Image = new RectangleF(layout.Bubble.X + pad, cursor, imageWidth, imageHeight);
                cursor += imageHeight + (textHeight > 0 ? Scale(ImageGap) : 0);
            }

            if (textHeight > 0)
            {
                layout.Content = new RectangleF(layout.Bubble.X + pad, cursor, inner, textHeight);
            }

            return layout;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);

            BubbleLayout layout = BuildLayout(g);
            bool accent = Mine && _useAccent;
            Color fill = accent
                ? ControlHelper.GetFill(this, ControlAppearance.Primary, FluentVisualState.Normal, true)
                : ControlHelper.BlendOverParent(this, Palette.ControlFillDefault);
            Color textColor = accent ? Palette.TextOnAccentPrimary : Palette.TextFillPrimary;
            Color headerColor = accent ? Palette.TextOnAccentSecondary : Palette.TextFillSecondary;
            if (!Enabled)
            {
                Color washed = ControlHelper.GetEffectiveBackground(this);
                fill = AccentColor.Blend(Color.FromArgb(120, fill), washed);
                textColor = accent ? Palette.TextOnAccentDisabled : Palette.TextFillDisabled;
                headerColor = textColor;
            }

            if (_showAvatar)
            {
                PaintAvatar(g, layout.Avatar, accent);
            }

            float radius = ScaleF(Radius);
            float flat = Math.Max(1f, radius * 0.35f);
            RectangleF bubble = layout.Bubble;
            float topLeft = radius;
            float topRight = radius;
            float bottomRight = Mine ? flat : radius;
            float bottomLeft = Mine ? radius : flat;

            using (var path = new GraphicsPath())
            {
                AddBubble(path, bubble, topLeft, topRight, bottomRight, bottomLeft);
                if (_showTail)
                {
                    path.AddPolygon(TailPoints(bubble, ScaleF(TailWidth), ScaleF(TailHeight)));
                }

                using (var brush = new SolidBrush(fill))
                {
                    g.FillPath(brush, path);
                }
            }

            if (!accent)
            {
                using (var pen = new Pen(ControlHelper.BlendOverParent(this, Palette.CardStrokeDefaultSolid), 1f))
                using (var path = new GraphicsPath())
                {
                    var edge = new RectangleF(bubble.X + pen.Width / 2f, bubble.Y + pen.Width / 2f,
                        Math.Max(1f, bubble.Width - pen.Width), Math.Max(1f, bubble.Height - pen.Width));
                    AddBubble(path, edge, topLeft, topRight, bottomRight, bottomLeft);
                    g.DrawPath(pen, path);
                }
            }

            using (var format = new StringFormat())
            {
                if (!layout.Header.IsEmpty)
                {
                    FluentGraphics.DrawText(g, _header, FluentTypography.Caption, headerColor, layout.Header, format);
                }

                if (!layout.Content.IsEmpty)
                {
                    FluentGraphics.DrawText(g, Text, FluentTypography.Body, textColor, layout.Content, format);
                }
            }

            if (!layout.Image.IsEmpty && _image != null)
            {
                g.DrawImage(_image, layout.Image.X, layout.Image.Y, layout.Image.Width, layout.Image.Height);
            }
        }

        private PointF[] TailPoints(RectangleF bubble, float tailWidth, float tailHeight)
        {
            float yBase = Math.Max(bubble.Top, bubble.Bottom - 1f);
            return Mine
                ? new[]
                {
                    new PointF(bubble.Right + tailWidth, yBase - tailHeight * 0.2f),
                    new PointF(bubble.Right - 1f, yBase - tailHeight),
                    new PointF(bubble.Right - 1f, yBase)
                }
                : new[]
                {
                    new PointF(bubble.X - tailWidth, yBase - tailHeight * 0.2f),
                    new PointF(bubble.X + 1f, yBase - tailHeight),
                    new PointF(bubble.X + 1f, yBase)
                };
        }

        private void PaintAvatar(Graphics g, RectangleF disc, bool accent)
        {
            if (disc.Width <= 0f)
            {
                return;
            }

            Color back = ControlHelper.GetEffectiveBackground(this);
            Color discColor = AccentColor.Blend(Color.FromArgb(accent ? 190 : 96, Palette.AccentFillDefault), back);
            using (var brush = new SolidBrush(discColor))
            {
                g.FillEllipse(brush, disc.X, disc.Y, disc.Width, disc.Height);
            }

            if (_avatarGlyph == SymbolRegular.Empty)
            {
                return;
            }

            float box = disc.Width * 0.62f;
            var glyphRect = new RectangleF(disc.X + (disc.Width - box) / 2f, disc.Y + (disc.Height - box) / 2f, box, box);
            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)_avatarGlyph), FluentTypography.IconRegular(box * 0.7f),
                Enabled ? Palette.AccentTextFillPrimary : Palette.TextFillDisabled, glyphRect);
        }

        /// <summary>Traces a rounded rectangle whose corners can differ, so the tail corner sits flat.</summary>
        private static void AddBubble(GraphicsPath path, RectangleF r, float topLeft, float topRight,
            float bottomRight, float bottomLeft)
        {
            float tl = Math.Max(0.01f, topLeft);
            float tr = Math.Max(0.01f, topRight);
            float br = Math.Max(0.01f, bottomRight);
            float bl = Math.Max(0.01f, bottomLeft);

            path.StartFigure();
            path.AddArc(r.X, r.Y, tl * 2f, tl * 2f, 180f, 90f);
            path.AddLine(r.X + tl, r.Y, r.Right - tr, r.Y);
            path.AddArc(r.Right - tr * 2f, r.Y, tr * 2f, tr * 2f, 270f, 90f);
            path.AddLine(r.Right, r.Y + tr, r.Right, r.Bottom - br);
            path.AddArc(r.Right - br * 2f, r.Bottom - br * 2f, br * 2f, br * 2f, 0f, 90f);
            path.AddLine(r.Right - br, r.Bottom, r.X + bl, r.Bottom);
            path.AddArc(r.X, r.Bottom - bl * 2f, bl * 2f, bl * 2f, 90f, 90f);
            path.AddLine(r.X, r.Bottom - bl, r.X, r.Y + tl);
            path.CloseFigure();
        }
    }
}

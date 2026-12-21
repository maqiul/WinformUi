using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Empty-state placeholder: one large glyph (or a bitmap), a title, a description and a row of
    /// actions, which replaces the blank area of an empty list, grid or search result.
    /// <para>
    /// Child controls are the action row: drop the buttons in and they are centered under the text,
    /// leave the box empty and only the picture and the words show. Any segment without content
    /// collapses its whole row, so a title alone reads fine.
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Title")]
    [Description("Empty-state placeholder: glyph, title, description and an action row.")]
    public class FluentEmptyState : Panel
    {
        /// <summary>The placeholder keeps its own title and actions reachable as the children of a pane.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.Pane);
        }

        /// <summary>Upper bound of <see cref="GlyphSize"/>, in DIP.</summary>
        public const int MaxGlyphSize = 512;

        /// <summary>Upper bound of <see cref="TextMaxWidth"/>, in DIP.</summary>
        public const int MaxTextWidth = 4096;

        private const int DefaultGlyphSize = 48;
        private const int DefaultTextMaxWidth = 320;
        private const int GlyphBottomGap = 14;
        private const int DescriptionTopGap = 6;
        private const int ActionTopGap = 16;
        private const int ActionGap = 8;
        private const byte DisabledAlpha = 115;

        private ThemeSubscription _themeSubscription;
        private string _title = string.Empty;
        private string _description = string.Empty;
        private SymbolRegular _glyph = SymbolRegular.Box24;
        private int _glyphSize = DefaultGlyphSize;
        private Image _image;
        private int _textMaxWidth = DefaultTextMaxWidth;
        private bool _arranging;
        private bool _pendingArrange;

        protected override void OnPaintBackground(PaintEventArgs e) => ControlHelper.PaintFullBackground(this, e.Graphics);

        /// <summary>Creates an empty state with the default box glyph.</summary>
        public FluentEmptyState()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            Font = FluentTypography.Body;
            BackColor = Color.Transparent;
            Size = new Size(320, 180);
            TabStop = false;
        }

        /// <summary>Head line, for example <c>No tickets yet</c>. Empty hides the line.</summary>
        [DefaultValue("")]
        [Category("Fluent")]
        [Localizable(true)]
        [Description("Head line of the placeholder; empty collapses the row.")]
        public string Title
        {
            get { return _title; }
            set
            {
                string text = value ?? string.Empty;
                if (_title == text)
                {
                    return;
                }

                _title = text;
                Arrange();
                Invalidate();
            }
        }

        /// <summary>Quieter body line under the title, wrapped. Empty hides the line.</summary>
        [DefaultValue("")]
        [Category("Fluent")]
        [Localizable(true)]
        [Description("Body line under the title; empty collapses the row.")]
        public string Description
        {
            get { return _description; }
            set
            {
                string text = value ?? string.Empty;
                if (_description == text)
                {
                    return;
                }

                _description = text;
                Arrange();
                Invalidate();
            }
        }

        /// <summary>Glyph drawn for the picture; ignored while <see cref="Image"/> carries a bitmap.</summary>
        [DefaultValue(SymbolRegular.Box24)]
        [Category("Fluent")]
        [Description("Glyph drawn for the picture.")]
        public SymbolRegular Glyph
        {
            get { return _glyph; }
            set
            {
                if (_glyph == value)
                {
                    return;
                }

                _glyph = value;
                Invalidate();
            }
        }

        /// <summary>Side of the glyph / picture square in DIP, clamped into [1, <see cref="MaxGlyphSize"/>].</summary>
        [DefaultValue(DefaultGlyphSize)]
        [Category("Fluent")]
        [Description("Side of the glyph or picture square in DIP.")]
        public int GlyphSize
        {
            get { return _glyphSize; }
            set
            {
                _glyphSize = Math.Max(1, Math.Min(value, MaxGlyphSize));
                Arrange();
                Invalidate();
            }
        }

        /// <summary>
        /// Bitmap shown in place of the glyph; null shows <see cref="Glyph"/>. A bitmap wins, the two
        /// never stack. Scaled to fit the <see cref="GlyphSize"/> square with the proportion kept.
        /// </summary>
        [DefaultValue(null)]
        [Category("Fluent")]
        [Localizable(false)]
        [Description("Bitmap that replaces the glyph.")]
        public Image Image
        {
            get { return _image; }
            set
            {
                if (_image == value)
                {
                    return;
                }

                _image = value;
                Arrange();
                Invalidate();
            }
        }

        /// <summary>Widest the title and description may run, in DIP, clamped into [1, <see cref="MaxTextWidth"/>].</summary>
        [DefaultValue(DefaultTextMaxWidth)]
        [Category("Fluent")]
        [Description("Widest the title and description may run in DIP.")]
        public int TextMaxWidth
        {
            get { return _textMaxWidth; }
            set
            {
                _textMaxWidth = Math.Max(1, Math.Min(value, MaxTextWidth));
                Arrange();
                Invalidate();
            }
        }

        protected FluentPalette Palette => ApplicationThemeManager.Palette;

        private int Scale(int value)
        {
            return ControlHelper.Scale(this, value);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_themeSubscription == null)
            {
                _themeSubscription = new ThemeSubscription(this, () => { Arrange(); Invalidate(); });
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            Arrange();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            Arrange();
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            Arrange();
        }

        protected override void OnControlRemoved(ControlEventArgs e)
        {
            base.OnControlRemoved(e);
            Arrange();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            Arrange();
            Invalidate();
        }

        /// <summary>Height in pixels the whole block needs at the current width.</summary>
        public override Size GetPreferredSize(Size proposedSize)
        {
            int width = proposedSize.Width > 0 ? proposedSize.Width : Width;
            return new Size(width, MeasureBlocks(width).Total);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _themeSubscription?.Dispose();
                _themeSubscription = null;
            }

            base.Dispose(disposing);
        }

        /// <summary>Centers the action row under the text block and grows the box when it is too short.</summary>
        private void Arrange()
        {
            if (Width <= 0)
            {
                return;
            }

            if (_arranging)
            {
                // A child that resizes itself while we are placing it (an AutoSize button) lands inside
                // this pass, so remember the request and settle in a second round instead of losing it.
                _pendingArrange = true;
                return;
            }

            _arranging = true;
            try
            {
                do
                {
                    _pendingArrange = false;
                    ArrangeRow();
                }
                while (_pendingArrange);
            }
            finally
            {
                _arranging = false;
                _pendingArrange = false;
            }
        }

        private void ArrangeRow()
        {
            Blocks blocks = MeasureBlocks(Width);
            Control[] actions = ActionChildren();
            if (actions.Length == 0)
            {
                return;
            }

            int gap = Scale(ActionGap);
            int total = gap * (actions.Length - 1);
            var sizes = new Size[actions.Length];
            for (int i = 0; i < actions.Length; i++)
            {
                sizes[i] = ActionSize(actions[i]);
                total += sizes[i].Width;
            }

            int x = Math.Max(0, (Width - total) / 2);
            int tallest = 0;
            for (int i = 0; i < actions.Length; i++)
            {
                tallest = Math.Max(tallest, sizes[i].Height);
            }

            for (int i = 0; i < actions.Length; i++)
            {
                int y = blocks.ActionTop + blocks.Offset + Math.Max(0, (tallest - sizes[i].Height) / 2);
                if (actions[i].Left != x || actions[i].Top != y)
                {
                    actions[i].Location = new Point(x, y);
                }

                x += sizes[i].Width + gap;
            }

            if (blocks.Total > Height)
            {
                Height = blocks.Total;
            }
        }

        /// <summary>
        /// The box an action really occupies. An AutoSize child grows only (the WinForms default), so a
        /// button that starts at its design size keeps it even when the text would fit in less.
        /// </summary>
        private static Size ActionSize(Control action)
        {
            Size prefer = action.GetPreferredSize(Size.Empty);
            Size now = action.Size;
            if (!action.AutoSize)
            {
                return now.Width > 0 ? now : prefer;
            }

            return new Size(Math.Max(prefer.Width, now.Width), Math.Max(prefer.Height, now.Height));
        }

        /// <summary>The action row is the visible children only: a hidden button must not hold a gap.</summary>
        private Control[] ActionChildren()
        {
            var list = new List<Control>();
            foreach (Control child in Controls)
            {
                if (child.Visible)
                {
                    list.Add(child);
                }
            }

            return list.ToArray();
        }

        private Blocks MeasureBlocks(int width)
        {
            int side = Scale(_glyphSize);
            int textWidth = Math.Max(1, Math.Min(width, Scale(_textMaxWidth)));
            var result = new Blocks();
            result.GlyphTop = 0;
            result.GlyphSide = side;
            int top = side;

            if (_title.Length > 0)
            {
                top += Scale(GlyphBottomGap);
                result.TitleTop = top;
                result.TitleHeight = Measure(_title, FluentTypography.Get("EmptyStateTitle", 13.5f, FontStyle.Bold), textWidth);
                top += result.TitleHeight;
            }

            if (_description.Length > 0)
            {
                top += _title.Length > 0 ? Scale(DescriptionTopGap) : Scale(GlyphBottomGap);
                result.DescriptionTop = top;
                result.DescriptionHeight = Measure(_description, FluentTypography.Body, textWidth);
                top += result.DescriptionHeight;
            }

            Control[] actions = ActionChildren();
            result.HasActions = actions.Length > 0;
            if (result.HasActions)
            {
                top += Scale(ActionTopGap);
                result.ActionTop = top;
                int tallest = 0;
                for (int i = 0; i < actions.Length; i++)
                {
                    tallest = Math.Max(tallest, actions[i].GetPreferredSize(Size.Empty).Height);
                    tallest = Math.Max(tallest, actions[i].Height);
                }

                top += tallest;
            }

            result.Total = top;
            result.TextWidth = textWidth;
            // The block is centered in the box the same way the picture panel is, so a placeholder
            // given more room than it needs does not cling to the top edge.
            result.Offset = Math.Max(0, (Height - top) / 2);
            return result;
        }

        private static int Measure(string text, Font font, int width)
        {
            return TextRenderer.MeasureText(text, font, new Size(width, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            Blocks blocks = MeasureBlocks(Width);
            FluentPalette palette = Palette;

            var square = new RectangleF((Width - blocks.GlyphSide) / 2f, blocks.GlyphTop + blocks.Offset,
                blocks.GlyphSide, blocks.GlyphSide);
            if (_image != null)
            {
                RectangleF target = FitAspect(_image.Size, square);
                DrawImage(g, _image, Rectangle.Round(target));
            }
            else
            {
                float side = Math.Max(square.Width, 1f);
                Font font = FluentTypography.IconRegular(side / Math.Max(0.5f, ControlHelper.DpiOf(this) / 96f) * 0.92f);
                FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)_glyph), font,
                    Fade(palette.TextFillSecondary), square);
            }

            using (var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Near
            })
            {
                if (blocks.TitleHeight > 0)
                {
                    FluentGraphics.DrawText(g, _title, FluentTypography.Get("EmptyStateTitle", 13.5f, FontStyle.Bold),
                        Fade(palette.TextFillPrimary),
                        new RectangleF((Width - blocks.TextWidth) / 2f, blocks.TitleTop + blocks.Offset, blocks.TextWidth, blocks.TitleHeight),
                        format);
                }

                if (blocks.DescriptionHeight > 0)
                {
                    FluentGraphics.DrawText(g, _description, FluentTypography.Body, Fade(palette.TextFillSecondary),
                        new RectangleF((Width - blocks.TextWidth) / 2f, blocks.DescriptionTop + blocks.Offset, blocks.TextWidth, blocks.DescriptionHeight),
                        format);
                }
            }
        }

        private Color Fade(Color color)
        {
            if (Enabled || color.A < 255)
            {
                return color;
            }

            return AccentColor.Blend(Color.FromArgb(DisabledAlpha, color), ControlHelper.GetEffectiveBackground(this));
        }

        /// <summary>
        /// Draws the picture at its fitted rectangle. A disabled placeholder cannot dim a bitmap by
        /// lowering a brush, so the whole bitmap goes through an alpha color matrix instead.
        /// </summary>
        private void DrawImage(Graphics g, Image image, Rectangle target)
        {
            if (Enabled)
            {
                g.DrawImage(image, target);
                return;
            }

            var matrix = new System.Drawing.Imaging.ColorMatrix { Matrix33 = DisabledAlpha / 255f };
            using (var attributes = new System.Drawing.Imaging.ImageAttributes())
            {
                attributes.SetColorMatrix(matrix, System.Drawing.Imaging.ColorMatrixFlag.Default,
                    System.Drawing.Imaging.ColorAdjustType.Bitmap);
                g.DrawImage(image, target, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
            }
        }

        /// <summary>Inside corner to inside corner of a bitmap kept at its own proportion.</summary>
        private static RectangleF FitAspect(Size source, RectangleF target)
        {
            if (source.Width <= 0 || source.Height <= 0)
            {
                return target;
            }

            float scale = Math.Min(target.Width / source.Width, target.Height / source.Height);
            float width = source.Width * scale;
            float height = source.Height * scale;
            return new RectangleF(target.X + (target.Width - width) / 2f, target.Y + (target.Height - height) / 2f,
                width, height);
        }

        private struct Blocks
        {
            public int GlyphTop;
            public int GlyphSide;
            public int TitleTop;
            public int TitleHeight;
            public int DescriptionTop;
            public int DescriptionHeight;
            public int ActionTop;
            public bool HasActions;
            public int Total;
            public int TextWidth;
            public int Offset;
        }
    }
}

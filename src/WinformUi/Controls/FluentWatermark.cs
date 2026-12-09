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
    /// Repeating rotated text painted behind a panel's children, used to brand or
    /// mark a surface as draft (the reference Watermark).
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Text")]
    public class FluentWatermark : Panel
    {
        private ThemeSubscription _themeSubscription;
        private string _text = "Watermark";
        private float _angle = -30f;
        private double _opacity = 0.12;
        private int _tileWidth = 200;
        private int _tileHeight = 140;
        private bool _tile = true;
        private Color _color = Color.Empty;
        private float _fontSize = 20f;

        public FluentWatermark()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(360, 240);
            BackColor = Color.Transparent;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_themeSubscription == null)
            {
                _themeSubscription = new ThemeSubscription(this, () => Invalidate());
            }

            Invalidate();
        }

        [Category("Fluent")]
        [DefaultValue("Watermark")]
        [Localizable(true)]
        public override string Text
        {
            get { return _text; }
            set { _text = value ?? string.Empty; Invalidate(); }
        }

        /// <summary>Rotation of each mark in degrees.</summary>
        [Category("Fluent")]
        [DefaultValue(-30f)]
        public float Angle
        {
            get { return _angle; }
            set { _angle = value; Invalidate(); }
        }

        /// <summary>Mark strength from 0 (invisible) to 1 (solid).</summary>
        [Category("Fluent")]
        [DefaultValue(0.12d)]
        public double Opacity
        {
            get { return _opacity; }
            set { _opacity = Math.Max(0, Math.Min(1, value)); Invalidate(); }
        }

        /// <summary>Repeats the mark across the surface instead of centering a single one.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        public bool Tile
        {
            get { return _tile; }
            set { _tile = value; Invalidate(); }
        }

        [Category("Layout")]
        [DefaultValue(200)]
        public int TileWidth
        {
            get { return _tileWidth; }
            set { _tileWidth = Math.Max(16, value); Invalidate(); }
        }

        [Category("Layout")]
        [DefaultValue(140)]
        public int TileHeight
        {
            get { return _tileHeight; }
            set { _tileHeight = Math.Max(16, value); Invalidate(); }
        }

        /// <summary>Mark color; <see cref="Color.Empty"/> follows the theme text color.</summary>
        [Category("Fluent")]
        [DefaultValue(typeof(Color), "")]
        public Color WatermarkColor
        {
            get { return _color; }
            set { _color = value; Invalidate(); }
        }

        /// <summary>Mark glyph size in pixels at 96 dpi.</summary>
        [Category("Fluent")]
        [DefaultValue(20f)]
        public float FontSize
        {
            get { return _fontSize; }
            set { _fontSize = Math.Max(6f, value); Invalidate(); }
        }

        private Font CreateFont()
        {
            float scale = ControlHelper.DpiOf(this) / 96f;
            return new Font(FluentTypography.BodyStrong.FontFamily, _fontSize * scale, FontStyle.Bold, GraphicsUnit.Pixel);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            if (_text.Length == 0 || _opacity <= 0)
            {
                return;
            }

            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            Color baseColor = _color.IsEmpty ? ApplicationThemeManager.Palette.TextFillSecondary : _color;
            byte alpha = (byte)Math.Round(baseColor.A * _opacity);
            using (var font = CreateFont())
            using (var brush = new SolidBrush(Color.FromArgb(alpha, baseColor.R, baseColor.G, baseColor.B)))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                if (_tile)
                {
                    int columns = Width / _tileWidth + 2;
                    int rows = Height / _tileHeight + 2;
                    for (int r = -1; r < rows; r++)
                    {
                        for (int c = -1; c < columns; c++)
                        {
                            DrawMark(g, font, brush, format, c * _tileWidth + _tileWidth / 2f, r * _tileHeight + _tileHeight / 2f, _tileWidth, _tileHeight);
                        }
                    }
                }
                else
                {
                    DrawMark(g, font, brush, format, Width / 2f, Height / 2f, Width, Height / 2f);
                }
            }
        }

        private void DrawMark(Graphics g, Font font, Brush brush, StringFormat format, float centerX, float centerY, float cellWidth, float cellHeight)
        {
            // Save/Restore, not ResetTransform: the caller's viewport offset must survive.
            GraphicsState state = g.Save();
            g.TranslateTransform(centerX, centerY);
            g.RotateTransform(_angle);
            var cell = new RectangleF(-cellWidth / 2f, -cellHeight / 2f, cellWidth, cellHeight);
            g.DrawString(_text, font, brush, cell, format);
            g.Restore(state);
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
    }
}

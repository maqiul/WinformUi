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
    /// Animated image host: plays GIF frames inside a rounded, optionally bordered surface and
    /// can be paused.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("Image")]
    public class FluentGifImage : FluentControlBase
    {
        /// <summary>An animated picture is a graphic; there is no text here for a reader to speak.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.Graphic; }
        }

        private Image _image;
        private bool _playing;
        private bool _autoPlay = true;
        private int _frameIndex;
        private EventHandler _frameHandler;
        private PictureBoxSizeMode _sizeMode = PictureBoxSizeMode.Zoom;
        private int _cornerRadius = 4;
        private bool _showBorder = true;

        public FluentGifImage()
        {
            Size = new Size(160, 160);
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
        }

        /// <summary>Picture to display; animated formats play frame by frame.</summary>
        [DefaultValue(null)]
        [RefreshProperties(RefreshProperties.Repaint)]
        [Localizable(true)]
        [Category("Appearance")]
        [Description("Picture to display; animated formats play frame by frame.")]
        public Image Image
        {
            get { return _image; }
            set
            {
                if (ReferenceEquals(_image, value))
                {
                    return;
                }

                StopAnimate();
                _image = value;
                _frameIndex = 0;
                if (_autoPlay)
                {
                    StartAnimate();
                }

                Invalidate();
            }
        }

        /// <summary>How the picture is fitted into the surface.</summary>
        [DefaultValue(PictureBoxSizeMode.Zoom)]
        [Category("Layout")]
        [Description("How the picture is fitted into the surface.")]
        public PictureBoxSizeMode SizeMode
        {
            get { return _sizeMode; }
            set { _sizeMode = value; Invalidate(); }
        }

        /// <summary>Corner radius of the clipped surface; 0 keeps the picture square.</summary>
        [DefaultValue(4)]
        [Category("Fluent")]
        [Description("Corner radius of the clipped surface; 0 keeps the picture square.")]
        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = Math.Max(0, value); Invalidate(); }
        }

        /// <summary>Draws the Fluent elevation border around the surface.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Draws the Fluent elevation border around the surface.")]
        public bool ShowBorder
        {
            get { return _showBorder; }
            set { _showBorder = value; Invalidate(); }
        }

        /// <summary>Starts playing as soon as an animated picture is assigned.</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Starts playing as soon as an animated picture is assigned.")]
        public bool AutoPlay
        {
            get { return _autoPlay; }
            set
            {
                _autoPlay = value;
                if (!_autoPlay)
                {
                    StopAnimate();
                }
                else
                {
                    StartAnimate();
                }
            }
        }

        /// <summary>Whether frames are currently being advanced.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsPlaying
        {
            get { return _playing; }
        }

        /// <summary>Whether the assigned picture carries more than one frame.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool CanAnimate
        {
            get { return _image != null && ImageAnimator.CanAnimate(_image); }
        }

        /// <summary>Frame ticks delivered since the picture was assigned; zero for a static picture.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int FrameIndex
        {
            get { return _frameIndex; }
        }

        /// <summary>Begins advancing frames.</summary>
        public void Play()
        {
            _autoPlay = true;
            StartAnimate();
            Invalidate();
        }

        /// <summary>Freezes the picture on the frame currently shown.</summary>
        public void Pause()
        {
            StopAnimate();
            Invalidate();
        }

        private void StartAnimate()
        {
            if (_playing || !CanAnimate)
            {
                return;
            }

            if (_frameHandler == null)
            {
                _frameHandler = OnFrameChanged;
            }

            ImageAnimator.Animate(_image, _frameHandler);
            _playing = true;
        }

        private void StopAnimate()
        {
            if (!_playing)
            {
                return;
            }

            ImageAnimator.StopAnimate(_image, _frameHandler);
            _playing = false;
        }

        private void OnFrameChanged(object sender, EventArgs e)
        {
            if (IsDisposed)
            {
                return;
            }

            _frameIndex++;
            try
            {
                if (IsHandleCreated)
                {
                    BeginInvoke(new Action(Invalidate));
                }
                else
                {
                    Invalidate();
                }
            }
            catch (InvalidOperationException)
            {
                // The window went away between the check and the marshal; the frame is simply lost.
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            var surface = new RectangleF(0f, 0f, Width, Height);
            GraphicsState state = g.Save();
            if (CornerRadius > 0)
            {
                using (GraphicsPath path = FluentGraphics.RoundedRect(surface, CornerRadius))
                {
                    g.SetClip(path);
                }
            }

            if (_image != null)
            {
                if (_playing)
                {
                    ImageAnimator.UpdateFrames(_image);
                }

                g.DrawImage(_image, FitBounds(g));
            }

            g.Restore(state);
            if (ShowBorder && CornerRadius > 0)
            {
                FluentGraphics.DrawElevationBorder(g, RectangleF.Inflate(surface, -0.5f, -0.5f), CornerRadius, Palette);
            }
            else if (ShowBorder)
            {
                using (var pen = new Pen(ControlHelper.BlendOverParent(this, Palette.ControlStrokeDefault), 1f))
                {
                    g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                }
            }
        }

        private Rectangle FitBounds(Graphics g)
        {
            if (_image == null)
            {
                return Rectangle.Empty;
            }

            switch (SizeMode)
            {
                case PictureBoxSizeMode.Normal:
                    return new Rectangle(Padding.Left, Padding.Top, _image.Width, _image.Height);
                case PictureBoxSizeMode.CenterImage:
                    return new Rectangle((Width - _image.Width) / 2, (Height - _image.Height) / 2, _image.Width, _image.Height);
                case PictureBoxSizeMode.StretchImage:
                    return new Rectangle(Padding.Left, Padding.Top, Math.Max(0, Width - Padding.Horizontal), Math.Max(0, Height - Padding.Vertical));
                default:
                    return ZoomBounds(g);
            }
        }

        private Rectangle ZoomBounds(Graphics g)
        {
            int areaWidth = Math.Max(1, Width - Padding.Horizontal);
            int areaHeight = Math.Max(1, Height - Padding.Vertical);
            if (_image.Width <= 0 || _image.Height <= 0)
            {
                return new Rectangle(Padding.Left, Padding.Top, areaWidth, areaHeight);
            }

            double scale = Math.Min((double)areaWidth / _image.Width, (double)areaHeight / _image.Height);
            int width = Math.Max(1, (int)Math.Round(_image.Width * scale));
            int height = Math.Max(1, (int)Math.Round(_image.Height * scale));
            return new Rectangle(Padding.Left + (areaWidth - width) / 2, Padding.Top + (areaHeight - height) / 2, width, height);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopAnimate();
            }

            base.Dispose(disposing);
        }
    }
}

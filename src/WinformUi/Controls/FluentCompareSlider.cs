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
    /// Before/after image comparison with a draggable divider.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("ValueChanged")]
    public class FluentCompareSlider : FluentControlBase
    {
        /// <summary>The draggable divider is one value held between two images.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.Slider; }
        }

        private const float DividerWidth = 2f;
        private const float HandleDiameter = 30f;

        private Image _beforeImage;
        private Image _afterImage;
        private double _value = 50;
        private bool _dragging;
        private PictureBoxSizeMode _imageLayout = PictureBoxSizeMode.Zoom;
        private float _cornerRadius = FluentGraphics.ControlCornerRadius;

        public event EventHandler ValueChanged;

        public FluentCompareSlider()
        {
            Size = new Size(320, 200);
            Cursor = Cursors.SizeWE;
        }

        [Category("Data")]
        [DefaultValue(null)]
        [Localizable(false)]
        [Description("Picture revealed to the left of the divider.")]
        public Image BeforeImage
        {
            get { return _beforeImage; }
            set { _beforeImage = value; Invalidate(); }
        }

        [Category("Data")]
        [DefaultValue(null)]
        [Localizable(false)]
        [Description("Picture shown to the right of the divider.")]
        public Image AfterImage
        {
            get { return _afterImage; }
            set { _afterImage = value; Invalidate(); }
        }

        /// <summary>Divider position as a percentage of the width.</summary>
        [DefaultValue(50d)]
        [Category("Fluent")]
        [Description("Divider position as a percentage of the width.")]
        public double Value
        {
            get { return _value; }
            set
            {
                double clamped = Math.Max(0, Math.Min(100, value));
                if (_value != clamped)
                {
                    _value = clamped;
                    OnValueChanged(EventArgs.Empty);
                    Invalidate();
                }
            }
        }

        [DefaultValue(PictureBoxSizeMode.Zoom)]
        [Category("Fluent")]
        [Description("How both pictures are fitted into the surface.")]
        public PictureBoxSizeMode ImageLayout
        {
            get { return _imageLayout; }
            set { _imageLayout = value; Invalidate(); }
        }

        [DefaultValue(FluentGraphics.ControlCornerRadius)]
        [Category("Fluent")]
        [Description("Roundness of the slider surface, in device-independent pixels.")]
        public float CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = Math.Max(0f, value); Invalidate(); }
        }

        protected virtual void OnValueChanged(EventArgs e)
        {
            ValueChanged?.Invoke(this, e);
        }

        private float DividerX
        {
            get { return (float)(_value / 100d * Width); }
        }

        private void SetValueFromPoint(int x)
        {
            Value = Width <= 0 ? 0 : Math.Max(0, Math.Min(100, x * 100d / Width));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                Capture = true;
                _dragging = true;
                SetValueFromPoint(e.X);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                SetValueFromPoint(e.X);
            }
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
            if (!_dragging)
            {
                return;
            }

            _dragging = false;
            Capture = false;
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Home:
                case Keys.End:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            double step = ModifierKeys == Keys.Shift ? 10 : 1;
            switch (e.KeyCode)
            {
                case Keys.Left:
                    Value = _value - step;
                    e.Handled = true;
                    break;
                case Keys.Right:
                    Value = _value + step;
                    e.Handled = true;
                    break;
                case Keys.Home:
                    Value = 0;
                    e.Handled = true;
                    break;
                case Keys.End:
                    Value = 100;
                    e.Handled = true;
                    break;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);

            var area = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float divider = DividerX;

            var state = g.Save();
            using (var path = FluentGraphics.RoundedRect(area, _cornerRadius))
            {
                g.SetClip(path);
                g.Clear(ControlHelper.BlendOverParent(this, Palette.ControlAltFillQuarternary));

                if (_beforeImage != null)
                {
                    // Intersect, or the rectangular half replaces the rounded frame and the
                    // picture squares off at the corners. Each half starts from the rounded clip,
                    // otherwise the second half would intersect the first and draw nothing.
                    GraphicsState half = g.Save();
                    g.IntersectClip(new RectangleF(0, 0, Math.Max(0, divider), Height));
                    DrawImage(g, _beforeImage, area);
                    g.Restore(half);
                }

                if (_afterImage != null)
                {
                    GraphicsState half = g.Save();
                    g.IntersectClip(new RectangleF(divider, 0, Math.Max(0, Width - divider), Height));
                    DrawImage(g, _afterImage, area);
                    g.Restore(half);
                }
            }

            g.Restore(state);

            using (var pen = new Pen(Palette.TextOnAccentPrimary, DividerWidth))
            {
                g.DrawLine(pen, divider, 0, divider, Height);
            }

            var handle = new RectangleF(divider - HandleDiameter / 2f, (Height - HandleDiameter) / 2f, HandleDiameter, HandleDiameter);
            using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, Palette.AcrylicBackgroundFillDefault)))
            {
                g.FillEllipse(brush, handle);
            }

            using (var pen = new Pen(Palette.TextOnAccentPrimary, 1f))
            {
                g.DrawEllipse(pen, handle);
            }

            Color glyph = Palette.TextFillPrimary;
            float glyphSize = 12f;
            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)SymbolRegular.ChevronLeft24), FluentTypography.IconRegular(glyphSize * 0.6f), glyph,
                new RectangleF(handle.X + 3, handle.Y + (handle.Height - glyphSize) / 2f, glyphSize, glyphSize));
            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)SymbolRegular.ChevronRight24), FluentTypography.IconRegular(glyphSize * 0.6f), glyph,
                new RectangleF(handle.Right - 3 - glyphSize, handle.Y + (handle.Height - glyphSize) / 2f, glyphSize, glyphSize));

            if (!Enabled)
            {
                using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, Palette.ControlAltFillSecondary)))
                {
                    g.FillRectangle(brush, ClientRectangle);
                }
            }

            if (Focused && ShowFocusCues)
            {
                FluentGraphics.DrawFocusVisual(g, area, _cornerRadius, Palette);
            }
        }

        private void DrawImage(Graphics g, Image image, RectangleF area)
        {
            RectangleF target = FitRect(image, area);
            if (_imageLayout == PictureBoxSizeMode.StretchImage)
            {
                target = area;
            }
            else if (_imageLayout == PictureBoxSizeMode.CenterImage)
            {
                target = new RectangleF(area.X + (area.Width - image.Width) / 2f, area.Y + (area.Height - image.Height) / 2f, image.Width, image.Height);
            }

            g.DrawImage(image, target);
        }

        private static RectangleF FitRect(Image image, RectangleF area)
        {
            if (image.Width <= 0 || image.Height <= 0 || area.Width <= 0 || area.Height <= 0)
            {
                return RectangleF.Empty;
            }

            float scale = Math.Min(area.Width / image.Width, area.Height / image.Height);
            float width = image.Width * scale;
            float height = image.Height * scale;
            return new RectangleF(area.X + (area.Width - width) / 2f, area.Y + (area.Height - height) / 2f, width, height);
        }
    }

    /// <summary>
    /// Scrub slider over an image: while dragging, a floating thumbnail shows the frame
    /// under the thumb, either from a provider or from a horizontal frame strip.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("ValueChanged")]
    public class FluentPreviewSlider : FluentControlBase
    {
        /// <summary>Scrubbing a frame strip moves a value along a track.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.Slider; }
        }

        private const float ThumbSize = 14f;
        private const float TrackHeight = 4f;
        private const float TrackStripHeight = 28f;

        private Image _image;
        private Func<double, Image> _frameProvider;
        private int _frameCount = 1;
        private double _minimum;
        private double _maximum = 100;
        private double _value;
        private bool _dragging;
        private int _previewWidth = 160;
        private int _previewHeight = 90;
        private FluentPopupForm _popup;
        private PictureBox _previewBox;
        private bool _previewOwned;

        public event EventHandler ValueChanged;
        public event EventHandler DragStarted;
        public event EventHandler DragCompleted;

        public FluentPreviewSlider()
        {
            Size = new Size(320, 200);
            Cursor = Cursors.Hand;
        }

        [Category("Data")]
        [DefaultValue(null)]
        [Description("Picture the thumb drags across, taken as the whole sheet when FrameCount is 1.")]
        public Image Image
        {
            get { return _image; }
            set { _image = value; Invalidate(); }
        }

        /// <summary>Returns the frame shown in the preview for a value; wins over <see cref="FrameCount"/>.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<double, Image> FrameProvider
        {
            get { return _frameProvider; }
            set { _frameProvider = value; }
        }

        /// <summary>Frames laid out horizontally inside <see cref="Image"/>; 1 previews the whole image.</summary>
        [DefaultValue(1)]
        [Category("Fluent")]
        [Description("Frames laid out horizontally inside Image; 1 previews the whole image.")]
        public int FrameCount
        {
            get { return _frameCount; }
            set { _frameCount = Math.Max(1, value); Invalidate(); }
        }

        [DefaultValue(0d)]
        [Category("Fluent")]
        [Description("Value read at the near end of the track.")]
        public double Minimum
        {
            get { return _minimum; }
            set { _minimum = value; Value = _value; Invalidate(); }
        }

        [DefaultValue(100d)]
        [Category("Fluent")]
        [Description("Value read at the far end of the track.")]
        public double Maximum
        {
            get { return _maximum; }
            set { _maximum = value; Value = _value; Invalidate(); }
        }

        [DefaultValue(0d)]
        [Category("Fluent")]
        [Description("Position of the thumb along the track, clamped to the range.")]
        public double Value
        {
            get { return _value; }
            set
            {
                double clamped = Math.Max(_minimum, Math.Min(_maximum, value));
                if (_value != clamped)
                {
                    _value = clamped;
                    OnValueChanged(EventArgs.Empty);
                    if (_dragging)
                    {
                        ShowPreview();
                    }

                    Invalidate();
                }
            }
        }

        [DefaultValue(160)]
        [Category("Fluent")]
        [Description("Width of the frame drawn while the thumb is held, in pixels.")]
        public int PreviewWidth
        {
            get { return _previewWidth; }
            set { _previewWidth = Math.Max(32, value); }
        }

        [DefaultValue(90)]
        [Category("Fluent")]
        [Description("Height of the frame drawn while the thumb is held, in pixels.")]
        public int PreviewHeight
        {
            get { return _previewHeight; }
            set { _previewHeight = Math.Max(24, value); }
        }

        protected virtual void OnValueChanged(EventArgs e)
        {
            ValueChanged?.Invoke(this, e);
        }

        private float TrackLeft
        {
            get { return ThumbSize / 2f + 2f; }
        }

        private float TrackRight
        {
            get { return Width - ThumbSize / 2f - 2f; }
        }

        private float TrackY
        {
            get { return Height - TrackStripHeight / 2f; }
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

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled)
            {
                return;
            }

            Capture = true;
            _dragging = true;
            Value = XToValue(e.X);
            DragStarted?.Invoke(this, EventArgs.Empty);
            ShowPreview();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                Value = XToValue(e.X);
            }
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
            if (!_dragging)
            {
                return;
            }

            _dragging = false;
            Capture = false;
            HidePreview();
            DragCompleted?.Invoke(this, EventArgs.Empty);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Home:
                case Keys.End:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            double step = (_maximum - _minimum) / 100d;
            switch (e.KeyCode)
            {
                case Keys.Left:
                    Value = _value - step;
                    e.Handled = true;
                    break;
                case Keys.Right:
                    Value = _value + step;
                    e.Handled = true;
                    break;
                case Keys.Home:
                    Value = _minimum;
                    e.Handled = true;
                    break;
                case Keys.End:
                    Value = _maximum;
                    e.Handled = true;
                    break;
            }
        }

        private void EnsurePopup()
        {
            if (_popup != null && !_popup.IsDisposed)
            {
                return;
            }

            _popup = new FluentPopupForm { NoActivate = true };
            _previewBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };
            _popup.Controls.Add(_previewBox);
        }

        private void ShowPreview()
        {
            Image frame = FrameAt(_value);
            if (frame == null)
            {
                return;
            }

            if (FindForm() == null)
            {
                // A frame cut from the strip belongs to this control, and nothing else will ever
                // reach it again once there is no window to show it in.
                if (_frameProvider == null && _frameCount > 1 && !ReferenceEquals(frame, _image))
                {
                    frame.Dispose();
                }

                return;
            }

            EnsurePopup();
            Image previous = _previewBox.Image;
            bool previousOwned = _previewOwned;
            _previewBox.Image = frame;

            // Only the strips cut from Image here are ours to release. A frame handed back by the
            // application's provider stays alive on the caller's side, even after the preview closes.
            _previewOwned = _frameProvider == null && _frameCount > 1;
            if (previousOwned && !ReferenceEquals(previous, frame) && !ReferenceEquals(previous, _image))
            {
                previous?.Dispose();
            }

            _popup.ClientSize = new Size(_previewWidth, _previewHeight);

            Point anchor = PointToScreen(new Point((int)ValueToX(_value), 0));
            var bounds = new Rectangle(anchor.X - _previewWidth / 2, anchor.Y - _previewHeight - 10, _previewWidth, _previewHeight);
            Rectangle work = Screen.FromControl(this).WorkingArea;
            bounds.X = Math.Max(work.Left, Math.Min(work.Right - bounds.Width, bounds.X));
            if (bounds.Top < work.Top)
            {
                bounds.Y = PointToScreen(new Point(0, Height)).Y + 6;
            }

            _popup.Bounds = bounds;
            if (!_popup.Visible)
            {
                _popup.Show(FindForm());
            }
        }

        private void HidePreview()
        {
            if (_popup != null && !_popup.IsDisposed && _popup.Visible)
            {
                _popup.Hide();
            }

            if (_previewBox != null && !_previewBox.IsDisposed)
            {
                Image shown = _previewBox.Image;
                bool owned = _previewOwned;
                _previewOwned = false;
                _previewBox.Image = null;
                if (owned && !ReferenceEquals(shown, _image))
                {
                    shown?.Dispose();
                }
            }
        }

        private Image FrameAt(double value)
        {
            if (_frameProvider != null)
            {
                return _frameProvider(value);
            }

            if (_image == null)
            {
                return null;
            }

            if (_frameCount <= 1)
            {
                return _image;
            }

            double range = _maximum - _minimum;
            float fraction = range <= 0 ? 0 : (float)((value - _minimum) / range);
            int index = Math.Max(0, Math.Min(_frameCount - 1, (int)Math.Round(fraction * (_frameCount - 1))));
            int width = Math.Max(1, _image.Width / _frameCount);
            var target = new Rectangle(0, 0, width, _image.Height);
            var source = new Rectangle(index * width, 0, width, _image.Height);

            var frame = new Bitmap(width, _image.Height);
            using (Graphics g = Graphics.FromImage(frame))
            {
                g.DrawImage(_image, target, source, GraphicsUnit.Pixel);
            }

            return frame;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);

            var area = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            var state = g.Save();
            using (var path = FluentGraphics.RoundedRect(area, FluentGraphics.ControlCornerRadius))
            {
                g.SetClip(path);
                g.Clear(ControlHelper.BlendOverParent(this, Palette.ControlAltFillQuarternary));
                if (_image != null)
                {
                    var content = new RectangleF(0, 0, Width, Height - TrackStripHeight);
                    g.DrawImage(_image, FitRect(_image, content));
                }
            }

            g.Restore(state);

            float centerY = TrackY;
            float thumbX = ValueToX(_value);
            bool disabled = !Enabled;

            var track = new RectangleF(TrackLeft, centerY - TrackHeight / 2f, TrackRight - TrackLeft, TrackHeight);
            Color trackColor = disabled
                ? ControlHelper.BlendOverParent(this, Palette.ControlStrongFillDisabled)
                : ControlHelper.BlendOverParent(this, Palette.ControlStrongFillDefault);
            using (var brush = new SolidBrush(trackColor))
            {
                FluentGraphics.FillRoundedRect(g, brush, track, TrackHeight / 2f);
            }

            float fillWidth = thumbX - TrackLeft;
            if (fillWidth > 0.5f)
            {
                Color fillColor = disabled ? Palette.AccentFillDisabled : Palette.SystemAccentColorPrimary;
                using (var brush = new SolidBrush(fillColor))
                {
                    FluentGraphics.FillRoundedRect(g, brush, new RectangleF(TrackLeft, centerY - TrackHeight / 2f, fillWidth, TrackHeight), TrackHeight / 2f);
                }
            }

            var thumb = new RectangleF(thumbX - ThumbSize / 2f, centerY - ThumbSize / 2f, ThumbSize, ThumbSize);
            using (var brush = new SolidBrush(disabled ? Palette.ControlFillDisabled : Palette.ControlSolidFillDefault))
            {
                g.FillEllipse(brush, thumb);
            }

            using (var pen = new Pen(disabled ? Palette.AccentFillDisabled : Palette.SystemAccentColorPrimary, 2f))
            {
                g.DrawEllipse(pen, thumb);
            }

            if (Focused && ShowFocusCues)
            {
                FluentGraphics.DrawFocusVisual(g, RectangleF.Inflate(thumb, 2f, 2f), ThumbSize / 2f, Palette);
            }
        }

        private static RectangleF FitRect(Image image, RectangleF area)
        {
            if (image.Width <= 0 || image.Height <= 0 || area.Width <= 0 || area.Height <= 0)
            {
                return RectangleF.Empty;
            }

            float scale = Math.Min(area.Width / image.Width, area.Height / image.Height);
            float width = image.Width * scale;
            float height = image.Height * scale;
            return new RectangleF(area.X + (area.Width - width) / 2f, area.Y + (area.Height - height) / 2f, width, height);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                HidePreview();
                _popup?.Dispose();
                _popup = null;
                _previewBox = null;
            }

            base.Dispose(disposing);
        }
    }
}

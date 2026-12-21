using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Cancelable event raised before a tag is removed.</summary>
    public class FluentTagCancelEventArgs : CancelEventArgs
    {
        public FluentTagCancelEventArgs(FluentTag tag)
        {
            Tag = tag;
        }

        [Description("The chip whose removal is about to happen.")]
        public FluentTag Tag { get; private set; }
    }

    /// <summary>
    /// Fluent tag: a small rounded chip with an optional glyph and a remove button,
    /// the visual unit of a chip list. Usually hosted by
    /// <see cref="FluentTagContainer"/>, but can be dropped on any container.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("TagClicked")]
    public class FluentTag : FluentControlBase
    {
        /// <summary>A chip is one entry of a chip list, and its Text is the caption.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.ListItem; }
        }

        private const int CloseZoneWidth = 18;
        private const int GlyphSize = 14;
        private const int TextHorizontalMargin = 10;

        private SymbolRegular _icon = SymbolRegular.Empty;
        private ControlAppearance _appearance = ControlAppearance.Secondary;
        private bool _canRemove = true;
        private bool _canRemoveExplicit;
        private bool _closeHovered;
        private float _cornerRadius = FluentGraphics.ControlCornerRadius;

        public event EventHandler TagClicked;
        public event EventHandler<FluentTagCancelEventArgs> Removing;
        public event EventHandler Removed;

        public FluentTag()
        {
            Height = 26;
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
            AutoSize = true;
            SizeToContent();
        }

        [DefaultValue(SymbolRegular.Empty)]
        [Category("Fluent")]
        [Description("Symbol drawn before the caption.")]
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

        [DefaultValue(ControlAppearance.Secondary)]
        [Category("Fluent")]
        [Description("Fill and text colour of the chip.")]
        public ControlAppearance Appearance
        {
            get { return _appearance; }
            set { _appearance = value; Invalidate(); }
        }

        /// <summary>Whether the trailing remove button is shown.</summary>
        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Whether the trailing remove button is shown.")]
        public bool CanRemove
        {
            get { return _canRemove; }
            set
            {
                _canRemoveExplicit = true;
                SetRemovePolicy(value);
            }
        }

        /// <summary>Applies a host policy without marking the chip as individually configured.</summary>
        internal void SetRemovePolicy(bool canRemove)
        {
            _canRemove = canRemove;
            SizeToContent();
            Invalidate();
        }

        /// <summary>True once <see cref="CanRemove"/> was assigned, so a host keeps that choice.</summary>
        internal bool CanRemoveExplicit
        {
            get { return _canRemoveExplicit; }
        }

        [DefaultValue(FluentGraphics.ControlCornerRadius)]
        [Category("Fluent")]
        [Description("Roundness of the chip, in device-independent pixels.")]
        public float CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = Math.Max(0f, value); Invalidate(); }
        }

        [Description("Caption drawn on the chip.")]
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

        private Rectangle CloseBounds
        {
            get
            {
                if (!_canRemove)
                {
                    return Rectangle.Empty;
                }

                return new Rectangle(Width - CloseZoneWidth, 0, CloseZoneWidth, Height);
            }
        }

        /// <summary>Resizes the chip to its content; the container relies on this through <see cref="Control.PreferredSize"/>.</summary>
        public void SizeToContent()
        {
            if (!AutoSize)
            {
                return;
            }

            int width = TextHorizontalMargin * 2;
            if (_icon != SymbolRegular.Empty)
            {
                width += GlyphSize + 4;
            }

            width += TextRenderer.MeasureText(Text ?? string.Empty, Font).Width;
            if (_canRemove)
            {
                width += CloseZoneWidth;
            }

            Size = new Size(Math.Max(24, width + 2), Math.Max(22, Font.Height + 10));
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int width = TextHorizontalMargin * 2;
            if (_icon != SymbolRegular.Empty)
            {
                width += GlyphSize + 4;
            }

            width += TextRenderer.MeasureText(Text ?? string.Empty, Font).Width;
            if (_canRemove)
            {
                width += CloseZoneWidth;
            }

            return new Size(Math.Max(24, width + 2), Math.Max(22, Font.Height + 10));
        }

        /// <summary>Raises <see cref="Removing"/> and removes the tag from its host when not canceled.</summary>
        public void RequestRemove()
        {
            var args = new FluentTagCancelEventArgs(this);
            Removing?.Invoke(this, args);
            if (args.Cancel)
            {
                return;
            }

            Control parent = Parent;
            FluentTagContainer container = parent as FluentTagContainer;
            if (container != null)
            {
                // The container detaches, notifies and disposes the chip.
                container.RemoveTag(this);
                return;
            }

            if (parent != null)
            {
                parent.Controls.Remove(this);
                parent.PerformLayout();
            }

            Removed?.Invoke(this, EventArgs.Empty);
            Dispose();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !Enabled)
            {
                return;
            }

            if (_canRemove && CloseBounds.Contains(e.Location))
            {
                RequestRemove();
                return;
            }

            TagClicked?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hovered = _canRemove && CloseBounds.Contains(e.Location);
            if (hovered != _closeHovered)
            {
                _closeHovered = hovered;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_closeHovered)
            {
                _closeHovered = false;
                Invalidate();
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Delete || keyData == Keys.Back || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if ((e.KeyCode == Keys.Delete || e.KeyCode == Keys.Back) && _canRemove)
            {
                RequestRemove();
                e.Handled = true;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);

            FluentVisualState state = VisualState;
            bool onAccent = _appearance == ControlAppearance.Primary;
            Color fill = onAccent
                ? ControlHelper.GetFill(this, _appearance, state, true)
                : ControlHelper.BlendOverParent(this, AltFill(state));

            var bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (var brush = new SolidBrush(fill))
            {
                FluentGraphics.FillRoundedRect(g, brush, bounds, _cornerRadius);
            }

            if (!onAccent)
            {
                using (var pen = new Pen(ControlHelper.BlendOverParent(this, Palette.CardStrokeDefaultSolid), 1f))
                {
                    FluentGraphics.DrawRoundedRect(g, pen, bounds, _cornerRadius);
                }
            }

            Color fore = onAccent
                ? ControlHelper.GetForeground(ControlAppearance.Primary, state, true)
                : Enabled ? Palette.TextFillPrimary : Palette.TextFillDisabled;

            float x = TextHorizontalMargin;
            if (_icon != SymbolRegular.Empty)
            {
                var iconRect = new RectangleF(x, (Height - GlyphSize) / 2f, GlyphSize, GlyphSize);
                FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph((int)_icon), FluentTypography.IconRegular(GlyphSize * 0.7f), fore, iconRect);
                x += GlyphSize + 4;
            }

            int reserve = _canRemove ? CloseZoneWidth : TextHorizontalMargin;
            using (var format = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                FluentGraphics.DrawText(g, Text, Font, fore, new RectangleF(x, 0, Math.Max(0, Width - reserve - x), Height), format);
            }

            if (_canRemove)
            {
                Color rest = !Enabled
                    ? (onAccent ? Palette.TextOnAccentDisabled : Palette.TextFillDisabled)
                    : onAccent ? Palette.TextOnAccentSecondary : Palette.TextFillSecondary;
                Color glyphColor = _closeHovered ? fore : rest;
                Rectangle close = CloseBounds;
                FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph(0xE711), FluentTypography.Icon(7f), glyphColor,
                    new RectangleF(close.X + (close.Width - 12) / 2f, (Height - 12) / 2f, 12, 12));
            }

            if (Focused && ShowFocusCues)
            {
                FluentGraphics.DrawFocusVisual(g, FluentGraphics.Deflate(bounds, 1f), _cornerRadius, Palette);
            }
        }

        private Color AltFill(FluentVisualState state)
        {
            switch (state)
            {
                case FluentVisualState.Disabled: return Palette.ControlAltFillDisabled;
                case FluentVisualState.Pressed: return Palette.ControlAltFillQuarternary;
                case FluentVisualState.Hover: return Palette.ControlAltFillTertiary;
                default: return Palette.ControlAltFillSecondary;
            }
        }
    }

    /// <summary>
    /// Wrapping host for <see cref="FluentTag"/> chips with an optional row cap that collapses
    /// the rest behind a "+N" chip.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("TagRemoved")]
    public class FluentTagContainer : Panel
    {
        /// <summary>The chips it hosts are the items of one collection.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new FluentAccessibleObject(this, AccessibleRole.List);
        }

        private readonly List<FluentTag> _tags = new List<FluentTag>();
        private ThemeSubscription _themeSubscription;
        private Rectangle _overflowBounds = Rectangle.Empty;
        private bool _overflowHovered;
        private int _hiddenCount;
        private int _gap = 6;
        private int _maxRows;
        private bool _canRemoveTags = true;

        public event EventHandler<FluentTagEventArgs> TagAdded;
        public event EventHandler<FluentTagEventArgs> TagRemoved;
        public event EventHandler OverflowClicked;

        public FluentTagContainer()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Padding = new Padding(6);
            Size = new Size(320, 90);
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

        /// <summary>Pixel distance between chips, both directions.</summary>
        [Category("Layout")]
        [DefaultValue(6)]
        [Description("Pixel distance between chips, both directions.")]
        public int Gap
        {
            get { return _gap; }
            set { _gap = Math.Max(0, value); PerformLayout(); Invalidate(); }
        }

        /// <summary>Row cap before the remainder collapses into a "+N" chip; 0 shows every tag.</summary>
        [Category("Layout")]
        [DefaultValue(0)]
        [Description("Row cap before the remaining chips collapse into an overflow chip; 0 shows every tag.")]
        public int MaxRows
        {
            get { return _maxRows; }
            set { _maxRows = Math.Max(0, value); PerformLayout(); Invalidate(); }
        }

        /// <summary>Container-wide remove policy, applied to every chip that does not set <see cref="FluentTag.CanRemove"/> itself.</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Container-wide remove policy, applied to every chip that does not set FluentTag.CanRemove itself.")]
        public bool CanRemoveTags
        {
            get { return _canRemoveTags; }
            set
            {
                _canRemoveTags = value;
                foreach (FluentTag tag in Tags)
                {
                    if (!tag.CanRemoveExplicit)
                    {
                        tag.SetRemovePolicy(value);
                    }
                }
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IList<FluentTag> Tags => new ReadOnlyCollection<FluentTag>(_tags);

        /// <summary>Number of tags hidden behind the "+N" chip.</summary>
        [Browsable(false)]
        public int HiddenCount => _hiddenCount;

        public FluentTag AddTag(string text)
        {
            return AddTag(new FluentTag { Text = text });
        }

        public FluentTag AddTag(FluentTag tag)
        {
            if (tag == null)
            {
                throw new ArgumentNullException(nameof(tag));
            }

            if (!tag.CanRemoveExplicit)
            {
                tag.SetRemovePolicy(_canRemoveTags);
            }

            _tags.Add(tag);
            Controls.Add(tag);
            PerformLayout();
            Invalidate();
            TagAdded?.Invoke(this, new FluentTagEventArgs(tag));
            return tag;
        }

        public void RemoveTag(FluentTag tag)
        {
            if (tag == null || !_tags.Contains(tag))
            {
                return;
            }

            // The bookkeeping lives in OnControlRemoved, so both removal paths share one route and
            // cannot drift apart.
            Controls.Remove(tag);
            tag.Dispose();
        }

        public void ClearTags()
        {
            foreach (FluentTag tag in _tags.ToArray())
            {
                RemoveTag(tag);
            }
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            FluentTag tag = e.Control as FluentTag;
            if (tag == null || _tags.Contains(tag))
            {
                return;
            }

            // A chip dropped straight into Controls is adopted rather than ignored, so it takes part
            // in the wrapping layout and the container policy like any AddTag chip.
            if (!tag.CanRemoveExplicit)
            {
                tag.SetRemovePolicy(_canRemoveTags);
            }

            _tags.Add(tag);
            PerformLayout();
            Invalidate();
            TagAdded?.Invoke(this, new FluentTagEventArgs(tag));
        }

        protected override void OnControlRemoved(ControlEventArgs e)
        {
            base.OnControlRemoved(e);
            FluentTag tag = e.Control as FluentTag;
            int index = tag == null ? -1 : _tags.IndexOf(tag);
            if (index < 0 || IsDisposed)
            {
                return;
            }

            _tags.RemoveAt(index);
            PerformLayout();
            Invalidate();
            TagRemoved?.Invoke(this, new FluentTagEventArgs(tag));
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            _overflowBounds = Rectangle.Empty;
            _hiddenCount = 0;

            if (_tags.Count == 0)
            {
                return;
            }

            int right = Math.Max(Padding.Left, Width - Padding.Right);
            int x = Padding.Left;
            int y = Padding.Top;
            int row = 1;
            int rowHeight = 0;

            for (int i = 0; i < _tags.Count; i++)
            {
                FluentTag tag = _tags[i];
                Size preferred = tag.GetPreferredSize(Size.Empty);
                if (x > Padding.Left && x + preferred.Width > right)
                {
                    if (_maxRows > 0 && row >= _maxRows)
                    {
                        int chipWidth = Math.Max(34, TextRenderer.MeasureText("+9", Font).Width + 12);
                        int chipHeight = Math.Max(22, rowHeight);
                        if (x + chipWidth <= right)
                        {
                            _overflowBounds = new Rectangle(x, y, chipWidth, chipHeight);
                        }
                        else if (i > 0)
                        {
                            // The chip needs a slot of its own and no further line is allowed,
                            // so the last tag already placed gives up its bounds to it.
                            FluentTag last = _tags[i - 1];
                            _overflowBounds = new Rectangle(last.Left, last.Top,
                                Math.Min(chipWidth, Math.Max(1, right - last.Left)), chipHeight);
                            i--;
                        }
                        else
                        {
                            _overflowBounds = new Rectangle(Padding.Left, y, chipWidth, chipHeight);
                        }

                        _hiddenCount = _tags.Count - i;
                        for (int hidden = i; hidden < _tags.Count; hidden++)
                        {
                            _tags[hidden].Visible = false;
                        }

                        return;
                    }

                    row++;
                    x = Padding.Left;
                    y += rowHeight + _gap;
                    rowHeight = 0;
                }

                rowHeight = Math.Max(rowHeight, preferred.Height);
                tag.Visible = true;
                tag.Bounds = new Rectangle(x, y, preferred.Width, rowHeight);
                x += preferred.Width + _gap;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
            if (_hiddenCount == 0 || _overflowBounds.IsEmpty)
            {
                return;
            }

            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            var bounds = new RectangleF(_overflowBounds.X + 0.5f, _overflowBounds.Y + 0.5f, _overflowBounds.Width - 1f, _overflowBounds.Height - 1f);
            Color fill = ControlHelper.BlendOverParent(this, _overflowHovered ? Palette.ControlAltFillTertiary : Palette.ControlAltFillSecondary);
            using (var brush = new SolidBrush(fill))
            {
                FluentGraphics.FillRoundedRect(g, brush, bounds, FluentGraphics.ControlCornerRadius);
            }

            using (var pen = new Pen(ControlHelper.BlendOverParent(this, Palette.CardStrokeDefaultSolid), 1f))
            {
                FluentGraphics.DrawRoundedRect(g, pen, bounds, FluentGraphics.ControlCornerRadius);
            }

            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                FluentGraphics.DrawText(g, "+" + _hiddenCount, Font, Palette.TextFillSecondary, bounds, format);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && _hiddenCount > 0 && _overflowBounds.Contains(e.Location))
            {
                OverflowClicked?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hovered = _hiddenCount > 0 && _overflowBounds.Contains(e.Location);
            if (hovered != _overflowHovered)
            {
                _overflowHovered = hovered;
                Invalidate(_overflowBounds);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_overflowHovered)
            {
                _overflowHovered = false;
                Invalidate(_overflowBounds);
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            ControlHelper.PaintFullBackground(this, e.Graphics);
        }

        private static FluentPalette Palette
        {
            get { return ApplicationThemeManager.Palette; }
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

    /// <summary>Event payload for tag add/remove notifications.</summary>
    public class FluentTagEventArgs : EventArgs
    {
        public FluentTagEventArgs(FluentTag tag)
        {
            Tag = tag;
        }

        [Description("The chip the event names.")]
        public FluentTag Tag { get; private set; }
    }
}

using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>When a <see cref="FluentSearchBar"/> raises <see cref="FluentSearchBar.SearchInvoked"/>.</summary>
    public enum FluentSearchMode
    {
        /// <summary>Only Enter (or the search button) invokes the search.</summary>
        EnterKey,
        /// <summary>Every pause in typing invokes the search after <see cref="FluentSearchBar.SuggestDelay"/>.</summary>
        Suggest
    }

    /// <summary>Carries the keyword of a <see cref="FluentSearchBar.SearchInvoked"/> event.</summary>
    public class FluentSearchEventArgs : EventArgs
    {
        public FluentSearchEventArgs(string keyword)
        {
            Keyword = keyword ?? string.Empty;
        }

        /// <summary>The text to search for.</summary>
        [Description("The text to search for.")]
        public string Keyword { get; private set; }
    }

    /// <summary>
    /// Search box: text input with a leading magnifier glyph, a trailing clear button and
    /// either Enter-key or debounced suggestions driving a single SearchInvoked event.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SearchInvoked")]
    public class FluentSearchBar : FluentTextInputBase
    {
        private const int ClearButtonWidth = 28;

        private readonly Timer _debounce;
        private bool _clearHovered;
        private bool _showClearButton = true;
        private FluentSearchMode _searchMode = FluentSearchMode.EnterKey;
        private int _suggestDelay = 300;

        public event EventHandler<FluentSearchEventArgs> SearchInvoked;
        public event EventHandler SearchCleared;

        public FluentSearchBar()
        {
            Icon = SymbolRegular.Search24;
            PlaceholderText = "Search";
            _debounce = new Timer { Interval = _suggestDelay };
            _debounce.Tick += (s, e) =>
            {
                // The timer repeats, so one shot per text change keeps a single suggestion.
                _debounce.Stop();
                RaiseSearch();
            };
        }

        /// <summary>Whether a clear (dismiss) button appears while the box holds text.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Whether a clear (dismiss) button appears while the box holds text.")]
        public bool ShowClearButton
        {
            get { return _showClearButton; }
            set
            {
                _showClearButton = value;
                // The hosted edit is sized by the reserved strip, so the toggle has to re-run the
                // layout: invalidating alone leaves the text under the glyph or 28 pixels idle.
                LayoutInner();
                Invalidate();
            }
        }

        [DefaultValue(FluentSearchMode.EnterKey)]
        [Category("Behavior")]
        [Description("What invokes the search: Enter only, or every pause in typing.")]
        public FluentSearchMode SearchMode
        {
            get { return _searchMode; }
            set
            {
                _searchMode = value;
                if (value != FluentSearchMode.Suggest)
                {
                    _debounce.Stop();
                }
            }
        }

        /// <summary>Milliseconds of typing silence before Suggest mode invokes the search.</summary>
        [DefaultValue(300)]
        [Category("Behavior")]
        [Description("Milliseconds of typing silence before Suggest mode invokes the search.")]
        public int SuggestDelay
        {
            get { return _suggestDelay; }
            set
            {
                _suggestDelay = Math.Max(50, value);
                _debounce.Interval = _suggestDelay;
            }
        }

        protected override int ReservedRight => _showClearButton ? ClearButtonWidth : 0;

        public void ClearText()
        {
            _debounce.Stop();
            Text = string.Empty;
            SearchCleared?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
            if (_searchMode == FluentSearchMode.Suggest)
            {
                _debounce.Stop();
                if (Text.Length > 0)
                {
                    _debounce.Start();
                }
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape && Text.Length > 0 && _showClearButton)
            {
                ClearText();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter && _searchMode == FluentSearchMode.EnterKey)
            {
                _debounce.Stop();
                RaiseSearch();
                e.Handled = true;
            }
        }

        private void RaiseSearch()
        {
            SearchInvoked?.Invoke(this, new FluentSearchEventArgs(Text));
        }

        private Rectangle ClearButtonBounds => new Rectangle(Width - ClearButtonWidth, 0, ClearButtonWidth, Height);

        private bool ClearButtonVisible
        {
            // A disabled box is not editable, so the clear affordance has nothing to do: it used to
            // stay drawn and keep wiping the text on click.
            get { return _showClearButton && Enabled && !ReadOnly && Text.Length > 0; }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && ClearButtonVisible && ClearButtonBounds.Contains(e.Location))
            {
                ClearText();
                Focus();
                return;
            }

            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hovered = ClearButtonVisible && ClearButtonBounds.Contains(e.Location);
            if (hovered != _clearHovered)
            {
                _clearHovered = hovered;
                Invalidate(ClearButtonBounds);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_clearHovered)
            {
                _clearHovered = false;
                Invalidate(ClearButtonBounds);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!ClearButtonVisible)
            {
                return;
            }

            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            Rectangle bounds = ClearButtonBounds;

            if (_clearHovered)
            {
                var pill = new RectangleF(bounds.X + 2, (Height - 20) / 2f, 20, 20);
                using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, Palette.SubtleFillSecondary)))
                {
                    FluentGraphics.FillRoundedRect(g, brush, pill, FluentGraphics.ControlCornerRadius);
                }
            }

            Color glyph = Enabled
                ? _clearHovered ? Palette.TextFillPrimary : Palette.TextFillSecondary
                : Palette.TextFillDisabled;
            FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph(0xE711), FluentTypography.Icon(8f), glyph, new RectangleF(bounds.X + (bounds.Width - 16) / 2f, (Height - 16) / 2f, 16, 16));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _debounce.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

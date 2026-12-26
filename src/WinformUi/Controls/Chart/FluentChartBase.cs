using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Interop;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Shared surface of the chart family: title, legend, tooltip, entrance animation, export,
    /// hit-test plumbing and accessible summary. Charts paint from a cached layout and never throw
    /// out of <c>OnPaint</c>.
    /// </summary>
    public abstract class FluentChartBase : FluentControlBase
    {
        private const int MinExportSide = 32;
        private const int MaxExportSide = 16384;
        private const int AnimationTickMs = 15;

        internal const TextFormatFlags MeasureFlags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

        private string _title = string.Empty;
        private bool? _showLegend;
        private FluentChartLegendPosition? _legendPosition;
        private bool _enableToolTip = true;
        private bool _showToolTipBorder = true;
        private bool _showToolTipShadow = true;
        private bool _showFocusVisual = true;
        private bool _showHoverVisual = true;
        private bool _enableAnimation = true;
        private int _animationDurationMs = 240;
        private string _emptyText;

        private IEnumerable _itemsSource;
        private string _valuePath = string.Empty;
        private string _labelPath = string.Empty;
        private string _xValuePath = string.Empty;

        private Graphics _measure;
        private ChartLayout _layout;
        private int _dataVersion;
        private int _layoutDataVersion = -1;
        private float _layoutWidth = -1f;
        private float _layoutHeight = -1f;
        private float _layoutScale = -1f;

        private ChartHit _hoverHit = new ChartHit();
        private ChartHit _keyHit = new ChartHit();
        private ChartHit _pressHit = new ChartHit();
        private int _hoverLegend = -1;
        private int _keySlot = -1;

        private Timer _timer;
        private bool _animatePending = true;
        private bool _animating;
        private int _animStartTick;
        private int _animDuration = 1;

        private ChartToolTipPopup _toolTip;

        /// <summary>Raised when a data point is clicked.</summary>
        public event EventHandler<FluentChartPointEventArgs> PointClicked;

        /// <summary>Raised when the pointer moves onto another point, or onto none.</summary>
        public event EventHandler<FluentChartPointEventArgs> PointHoverChanged;

        /// <summary>Raised before a legend entry toggles; set <see cref="FluentChartLegendItemEventArgs.Cancel"/> to keep it.</summary>
        public event EventHandler<FluentChartLegendItemEventArgs> LegendItemClicked;

        /// <summary>Raised after the legend changed the visibility of a series or slice.</summary>
        public event EventHandler<FluentChartSeriesVisibilityEventArgs> SeriesVisibilityChanged;

        /// <summary>Creates the chart surface.</summary>
        protected FluentChartBase()
        {
            TabStop = true;
            AccessibleRole = AccessibleRole.Default;
        }

        /// <summary>Reports as a chart.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.Chart; }
        }

        /// <summary>Creates the accessible object that reports the summary as its value.</summary>
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new ChartAccessibleObject(this);
        }

        /// <summary>Heading drawn above the plot; empty takes no space.</summary>
        [Category("Fluent")]
        [DefaultValue("")]
        [Localizable(true)]
        [Description("Heading drawn above the plot; empty takes no space.")]
        public string Title
        {
            get { return _title; }
            set
            {
                string wanted = value ?? string.Empty;
                if (_title == wanted)
                {
                    return;
                }

                _title = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Shows the legend; on by default when the chart carries more than one series or slice.</summary>
        [Category("Fluent")]
        [DefaultValue(false)]
        [Description("Shows the legend; on by default when the chart carries more than one series or slice.")]
        public bool ShowLegend
        {
            get { return _showLegend ?? LegendItemCountDefault > 1; }
            set
            {
                if (_showLegend == value)
                {
                    return;
                }

                _showLegend = value;
                InvalidateChart();
            }
        }

        internal virtual int LegendItemCountDefault
        {
            get { return 0; }
        }

        /// <summary>Side of the chart the legend sits on.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartLegendPosition.Top)]
        [Description("Side of the chart the legend sits on.")]
        public FluentChartLegendPosition LegendPosition
        {
            get { return _legendPosition ?? LegendPositionDefault; }
            set
            {
                if ((_legendPosition ?? LegendPositionDefault) == value)
                {
                    _legendPosition = null;
                    return;
                }

                _legendPosition = value;
                InvalidateChart();
            }
        }

        internal virtual FluentChartLegendPosition LegendPositionDefault
        {
            get { return FluentChartLegendPosition.Top; }
        }

        /// <summary>Shows the floating detail panel beside the pointer.</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Shows the floating detail panel beside the pointer.")]
        public bool EnableToolTip
        {
            get { return _enableToolTip; }
            set
            {
                if (_enableToolTip == value)
                {
                    return;
                }

                _enableToolTip = value;
                if (!value)
                {
                    HideToolTip();
                }
                else
                {
                    InvalidateChart();
                }
            }
        }

        /// <summary>Draws the 1px rounded stroke around the hover detail popup.</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Draws the 1px rounded stroke around the hover detail popup.")]
        public bool ShowToolTipBorder
        {
            get { return _showToolTipBorder; }
            set
            {
                if (_showToolTipBorder == value)
                {
                    return;
                }

                _showToolTipBorder = value;
                if (_toolTip != null && !_toolTip.IsDisposed)
                {
                    _toolTip.ShowBorder = value;
                }
            }
        }

        /// <summary>Adds the system drop shadow under the hover detail popup.</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Adds the system drop shadow under the hover detail popup.")]
        public bool ShowToolTipShadow
        {
            get { return _showToolTipShadow; }
            set
            {
                if (_showToolTipShadow == value)
                {
                    return;
                }

                _showToolTipShadow = value;
                if (_toolTip != null && !_toolTip.IsDisposed)
                {
                    _toolTip.ShowShadow = value;
                }
            }
        }

        /// <summary>Draws the focus frame around the whole chart while the control has keyboard focus and the system shows focus cues.</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Draws the focus frame around the whole chart while the control has keyboard focus and the system shows focus cues.")]
        public bool ShowFocusVisual
        {
            get { return _showFocusVisual; }
            set
            {
                if (_showFocusVisual == value)
                {
                    return;
                }

                _showFocusVisual = value;
                if (Focused)
                {
                    Invalidate();
                }
            }
        }

        /// <summary>Highlights the hovered element with an outline or enlarged marker while the pointer is over the plot.</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Highlights the hovered element with an outline or enlarged marker while the pointer is over the plot.")]
        public bool ShowHoverVisual
        {
            get { return _showHoverVisual; }
            set
            {
                if (_showHoverVisual == value)
                {
                    return;
                }

                _showHoverVisual = value;
                Invalidate();
            }
        }

        /// <summary>Plays the entrance animation; also needs system animations switched on.</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Plays the entrance animation; also needs system animations switched on.")]
        public bool EnableAnimation
        {
            get { return _enableAnimation; }
            set
            {
                if (_enableAnimation == value)
                {
                    return;
                }

                _enableAnimation = value;
                if (!value)
                {
                    StopAnimation();
                    Invalidate();
                }
            }
        }

        /// <summary>Length of the entrance animation in milliseconds, clamped to 0..2000.</summary>
        [Category("Behavior")]
        [DefaultValue(240)]
        [Description("Length of the entrance animation in milliseconds, clamped to 0..2000.")]
        public int AnimationDurationMs
        {
            get { return _animationDurationMs; }
            set
            {
                int clamped = ChartMath.CoerceInt(value, 0, 2000);
                if (_animationDurationMs == clamped)
                {
                    return;
                }

                _animationDurationMs = clamped;
                if (clamped == 0)
                {
                    StopAnimation();
                    Invalidate();
                }
            }
        }

        /// <summary>Text drawn when there is nothing visible to plot.</summary>
        [Category("Fluent")]
        [Localizable(true)]
        [Description("Text drawn when there is nothing visible to plot.")]
        public string EmptyText
        {
            get { return string.IsNullOrEmpty(_emptyText) ? Localized("暂无数据", "No data") : _emptyText; }
            set
            {
                string wanted = value ?? string.Empty;
                if (_emptyText == wanted)
                {
                    return;
                }

                _emptyText = wanted;
                InvalidateChart();
            }
        }

        /// <summary>True once the empty text was set by hand.</summary>
        public bool ShouldSerializeEmptyText()
        {
            return !string.IsNullOrEmpty(_emptyText);
        }

        /// <summary>The numbers to plot for the single-series shorthand; ignored once Series is filled.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("The numbers to plot for the single-series shorthand.")]
        public IEnumerable ItemsSource
        {
            get { return _itemsSource; }
            set
            {
                if (ReferenceEquals(_itemsSource, value))
                {
                    return;
                }

                _itemsSource = value;
                InvalidateChart();
            }
        }

        /// <summary>Dotted path to the numeric member of each entry; empty reads the entry itself.</summary>
        [Category("Data")]
        [DefaultValue("")]
        [Description("Dotted path to the numeric member of each entry; empty reads the entry itself.")]
        public string ValuePath
        {
            get { return _valuePath; }
            set
            {
                string wanted = value ?? string.Empty;
                if (_valuePath == wanted)
                {
                    return;
                }

                _valuePath = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Dotted path to the category label of each entry.</summary>
        [Category("Data")]
        [DefaultValue("")]
        [Description("Dotted path to the category label of each entry.")]
        public string LabelPath
        {
            get { return _labelPath; }
            set
            {
                string wanted = value ?? string.Empty;
                if (_labelPath == wanted)
                {
                    return;
                }

                _labelPath = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Dotted path to the numeric x of each entry.</summary>
        [Category("Data")]
        [DefaultValue("")]
        [Description("Dotted path to the numeric x of each entry.")]
        public string XValuePath
        {
            get { return _xValuePath; }
            set
            {
                string wanted = value ?? string.Empty;
                if (_xValuePath == wanted)
                {
                    return;
                }

                _xValuePath = wanted;
                InvalidateChart();
            }
        }

        // ---------------------------------------------------------------- protected / internal surface for charts

        internal bool IsChineseUi
        {
            get { return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh"; }
        }

        internal static string Localized(string chinese, string english)
        {
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? chinese : english;
        }

        internal static Size Measure(Graphics g, string text, Font font)
        {
            if (string.IsNullOrEmpty(text))
            {
                return Size.Empty;
            }

            return TextRenderer.MeasureText(g, text, font, Size.Empty, MeasureFlags);
        }

        internal static string FitText(Graphics g, string text, Font font, float maxWidth)
        {
            if (string.IsNullOrEmpty(text) || maxWidth <= 0f)
            {
                return string.Empty;
            }

            if (Measure(g, text, font).Width <= maxWidth)
            {
                return text;
            }

            const string ellipsis = "\u2026";
            string trimmed = text.TrimEnd();
            for (int len = trimmed.Length - 1; len >= 1; len--)
            {
                string candidate = trimmed.Substring(0, len).TrimEnd() + ellipsis;
                if (Measure(g, candidate, font).Width <= maxWidth)
                {
                    return candidate;
                }
            }

            return Measure(g, ellipsis, font).Width <= maxWidth ? ellipsis : string.Empty;
        }

        internal ChartHit HoverHit
        {
            get { return _hoverHit; }
        }

        internal ChartHit ActiveHit
        {
            get { return !_hoverHit.IsEmpty ? _hoverHit : _keyHit; }
        }

        internal ChartHit KeyHit
        {
            get { return _keyHit; }
        }

        internal int HoverLegendIndex
        {
            get { return _hoverLegend; }
        }

        internal bool HasTopLevelData
        {
            get { return _itemsSource != null; }
        }

        internal SeriesPoints ReadTopSeries(int limit)
        {
            if (_itemsSource == null)
            {
                return new SeriesPoints { Values = new double[0], Xs = new double[0], Labels = new string[0] };
            }

            var series = new FluentChartSeries
            {
                ItemsSource = _itemsSource,
                ValuePath = _valuePath,
                LabelPath = _labelPath,
                XValuePath = _xValuePath
            };
            return ChartData.ReadSeries(series, limit);
        }

        internal Brush SurfaceBrush()
        {
            return new SolidBrush(EffectiveSurface());
        }

        internal Color EffectiveSurface()
        {
            return ControlHelper.GetEffectiveBackground(this);
        }

        internal Color SeriesColor(int index)
        {
            FluentPalette p = Palette;
            switch (((index % 8) + 8) % 8)
            {
                case 0: return p.ChartSeries1;
                case 1: return p.ChartSeries2;
                case 2: return p.ChartSeries3;
                case 3: return p.ChartSeries4;
                case 4: return p.ChartSeries5;
                case 5: return p.ChartSeries6;
                case 6: return p.ChartSeries7;
                default: return p.ChartSeries8;
            }
        }

        internal static DashStyle SeriesDash(int index, DashStyle requested)
        {
            if (requested != DashStyle.Solid)
            {
                return requested;
            }

            if (index < 8)
            {
                return DashStyle.Solid;
            }

            switch ((index - 8) % 3)
            {
                case 0: return DashStyle.Dash;
                case 1: return DashStyle.DashDot;
                default: return DashStyle.Dot;
            }
        }

        internal Color[] RampStops(FluentChartColorRamp ramp, Color[] custom)
        {
            FluentPalette p = Palette;
            switch (ramp)
            {
                case FluentChartColorRamp.SequentialLight:
                    return p.ChartRampSequentialLight;
                case FluentChartColorRamp.Diverging:
                    return p.ChartRampDiverging;
                case FluentChartColorRamp.Custom:
                    return custom != null && custom.Length >= 2 ? custom : p.ChartRampSequential;
                default:
                    return p.ChartRampSequential;
            }
        }

        internal void InvalidateChart()
        {
            _dataVersion++;
            _hoverHit = new ChartHit();
            _keyHit = new ChartHit();
            _keySlot = -1;
            _pressHit = new ChartHit();
            HideToolTip();
            Invalidate();
        }

        internal void RaiseSeriesVisibility(int index, string name, bool visible)
        {
            EventHandler<FluentChartSeriesVisibilityEventArgs> handler = SeriesVisibilityChanged;
            if (handler != null)
            {
                handler(this, new FluentChartSeriesVisibilityEventArgs
                {
                    SeriesIndex = index,
                    SeriesName = name ?? string.Empty,
                    Visible = visible
                });
            }
        }

        internal void ToggleSeriesLegend(FluentChartSeriesCollection series, int index)
        {
            if (series == null || index < 0 || index >= series.Count)
            {
                return;
            }

            FluentChartSeries item = series[index];
            item.Visible = !item.Visible;
            RaiseSeriesVisibility(index, item.Name, item.Visible);
        }

        internal virtual void ToggleLegendItem(int index, ChartLayout layout)
        {
        }

        internal virtual FluentChartPointEventArgs DescribeHit(ChartHit hit, ChartLayout layout)
        {
            return new FluentChartPointEventArgs
            {
                SeriesIndex = hit.SeriesIndex,
                PointIndex = hit.PointIndex
            };
        }

        internal void RaisePointClicked(ChartHit hit, ChartLayout layout)
        {
            if (hit == null || hit.IsEmpty)
            {
                return;
            }

            EventHandler<FluentChartPointEventArgs> handler = PointClicked;
            if (handler != null)
            {
                handler(this, DescribeHit(hit, layout));
            }
        }

        /// <summary>Lays out title and legend around the plot; charts call it with their legend items filled.</summary>
        internal void LayoutChrome(Graphics g, ChartLayout layout, float scale)
        {
            float pad = ChromePadding * scale;
            float x = pad;
            float y = pad;
            float w = Math.Max(0f, layout.Width - pad * 2f);
            float h = Math.Max(0f, layout.Height - pad * 2f);

            if (!string.IsNullOrEmpty(_title) && w > 0f && h > 0f)
            {
                float titleHeight = Measure(g, _title, FluentTypography.BodyStrong).Height + 4f * scale;
                titleHeight = Math.Min(titleHeight, h);
                layout.TitleRect = new RectangleF(x, y, w, titleHeight);
                layout.HasTitle = true;
                y += titleHeight;
                h -= titleHeight;
            }

            if (ShowLegend && layout.LegendItems.Count > 0 && w > 0f && h > 0f)
            {
                Font font = FluentTypography.Caption;
                float lineHeight = Measure(g, "Ag", font).Height;
                float swatch = 8f * scale;
                float swatchGap = 6f * scale;
                float itemGap = 12f * scale;
                float rowHeight = lineHeight + 4f * scale;
                float colPad = 16f * scale;
                int count = layout.LegendItems.Count;
                var itemWidths = new float[count];
                for (int i = 0; i < count; i++)
                {
                    string text = layout.LegendItems[i].Text ?? string.Empty;
                    itemWidths[i] = swatch + swatchGap + Measure(g, text, font).Width;
                }

                layout.HasLegend = true;
                layout.LegendRects = new RectangleF[count];
                if (LegendPosition == FluentChartLegendPosition.Left || LegendPosition == FluentChartLegendPosition.Right)
                {
                    float maxWidth = 0f;
                    for (int i = 0; i < count; i++)
                    {
                        if (itemWidths[i] > maxWidth)
                        {
                            maxWidth = itemWidths[i];
                        }
                    }

                    float columnWidth = Math.Min(maxWidth + colPad, w);
                    float lx = LegendPosition == FluentChartLegendPosition.Left ? x : x + w - columnWidth;
                    float ly = y;
                    for (int i = 0; i < count; i++)
                    {
                        if (ly + rowHeight > y + h + 0.01f)
                        {
                            break;
                        }

                        layout.LegendRects[i] = new RectangleF(lx + colPad / 2f, ly, Math.Max(0f, columnWidth - colPad), rowHeight);
                        ly += rowHeight;
                    }

                    layout.LegendRect = new RectangleF(lx, y, columnWidth, Math.Min(h, ly - y));
                    if (LegendPosition == FluentChartLegendPosition.Left)
                    {
                        x += columnWidth;
                        w -= columnWidth;
                    }
                    else
                    {
                        w -= columnWidth;
                    }
                }
                else
                {
                    float cx = x;
                    float cy = y;
                    for (int i = 0; i < count; i++)
                    {
                        float width = itemWidths[i];
                        if (cx > x && cx + width > x + w)
                        {
                            cx = x;
                            cy += rowHeight;
                        }

                        layout.LegendRects[i] = new RectangleF(cx, cy, Math.Min(width, w), rowHeight);
                        cx += width + itemGap;
                    }

                    float totalHeight = Math.Min(h, cy + rowHeight - y);
                    if (LegendPosition == FluentChartLegendPosition.Top)
                    {
                        layout.LegendRect = new RectangleF(x, y, w, totalHeight);
                        y += totalHeight;
                        h -= totalHeight;
                    }
                    else
                    {
                        float top = y + h - totalHeight;
                        float shift = top - y;
                        for (int i = 0; i < count; i++)
                        {
                            RectangleF r = layout.LegendRects[i];
                            r.Y += shift;
                            layout.LegendRects[i] = r;
                        }

                        layout.LegendRect = new RectangleF(x, top, w, totalHeight);
                        h -= totalHeight;
                    }
                }
            }

            layout.Content = new RectangleF(x, y, Math.Max(0f, w), Math.Max(0f, h));
        }

        internal const float ChromePadding = 4f;

        internal void PaintTitleAndLegend(Graphics g, ChartLayout layout)
        {
            FluentPalette p = Palette;
            float scale = layout.Scale;
            if (layout.HasTitle)
            {
                Font font = FluentTypography.BodyStrong;
                Size size = Measure(g, _title, font);
                RectangleF r = layout.TitleRect;
                int tx = (int)Math.Round(r.X + Math.Max(0f, (r.Width - size.Width) / 2f));
                int ty = (int)Math.Round(r.Y + Math.Max(0f, (r.Height - size.Height) / 2f));
                FluentGraphics.DrawText(g, _title, font, p.TextFillPrimary, new Point(tx, ty));
            }

            if (layout.HasLegend && layout.LegendItems.Count > 0)
            {
                GraphicsState state = g.Save();
                g.SetClip(layout.LegendRect);
                Font font = FluentTypography.Caption;
                Color surface = EffectiveSurface();
                int count = layout.LegendItems.Count;
                for (int i = 0; i < count && i < layout.LegendRects.Length; i++)
                {
                    RectangleF r = layout.LegendRects[i];
                    if (r.Width <= 0f)
                    {
                        continue;
                    }

                    ChartLegendItem item = layout.LegendItems[i];
                    if (item.Interactive && i == _hoverLegend)
                    {
                        using (var brush = new SolidBrush(AccentColor.Blend(p.SubtleFillSecondary, surface)))
                        {
                            FluentGraphics.FillRoundedRect(g, brush, r, 4f * scale);
                        }
                    }

                    float swatch = 8f * scale;
                    float sx = r.X + 2f * scale;
                    float sy = r.Y + (r.Height - swatch) / 2f;
                    Color swatchColor = item.Visible ? item.Color : Color.FromArgb(70, item.Color);
                    using (var brush = new SolidBrush(AccentColor.Blend(swatchColor, surface)))
                    {
                        FluentGraphics.FillRoundedRect(g, brush, new RectangleF(sx, sy, swatch, swatch), 2f * scale);
                    }

                    Size textSize = Measure(g, item.Text, font);
                    int tx = (int)Math.Round(sx + swatch + 6f * scale);
                    int ty = (int)Math.Round(r.Y + (r.Height - textSize.Height) / 2f);
                    Color ink = item.Visible ? p.TextFillPrimary : p.TextFillDisabled;
                    FluentGraphics.DrawText(g, item.Text, font, ink, new Point(tx, ty));
                }

                g.Restore(state);
            }
        }

        internal void PaintEmptyText(Graphics g, ChartLayout layout)
        {
            string text = EmptyText;
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            RectangleF area = layout.TooSmall
                ? new RectangleF(0f, 0f, layout.Width, layout.Height)
                : (layout.Plot.Width > 0f && layout.Plot.Height > 0f ? layout.Plot : layout.Content);
            if (area.Width <= 0f || area.Height <= 0f)
            {
                return;
            }

            Font font = FluentTypography.Body;
            Size size = Measure(g, text, font);
            int x = (int)Math.Round(area.X + Math.Max(0f, (area.Width - size.Width) / 2f));
            int y = (int)Math.Round(area.Y + Math.Max(0f, (area.Height - size.Height) / 2f));
            FluentGraphics.DrawText(g, text, font, Palette.TextFillSecondary, new Point(x, y));
        }

        // ---------------------------------------------------------------- layout plumbing

        internal abstract ChartLayout BuildLayout(Graphics g, float width, float height, float scale);

        internal abstract void PaintChart(Graphics g, ChartLayout layout, float progress);

        internal abstract ChartHit HitTestCore(PointF point, ChartLayout layout);

        internal virtual List<ChartToolTipLine> BuildToolTip(ChartHit hit, ChartLayout layout)
        {
            return null;
        }

        internal virtual int SelectionSlotCount(ChartLayout layout)
        {
            return 0;
        }

        internal virtual ChartHit HitForSlot(ChartLayout layout, int slot)
        {
            return new ChartHit();
        }

        internal ChartLayout CurrentLayout
        {
            get
            {
                if (Width <= 0 || Height <= 0)
                {
                    return null;
                }

                return EnsureLayout(null, Width, Height, DpiScale);
            }
        }

        internal ChartLayout DebugLayout
        {
            get
            {
                if (Width <= 0 || Height <= 0)
                {
                    return null;
                }

                return EnsureLayout(null, Width, Height, DpiScale);
            }
        }

        internal ChartHit HitTestFor(PointF dip)
        {
            ChartLayout layout = DebugLayout;
            if (layout == null || layout.Empty || layout.TooSmall)
            {
                return new ChartHit();
            }

            return HitTestCore(new PointF(dip.X * layout.Scale, dip.Y * layout.Scale), layout);
        }

        private ChartLayout EnsureLayout(Graphics g, float width, float height, float scale)
        {
            if (_layout != null && _layoutDataVersion == _dataVersion && _layoutWidth == width
                && _layoutHeight == height && _layoutScale == scale)
            {
                return _layout;
            }

            Graphics measure = g ?? MeasureSurface();
            ChartLayout built = BuildLayout(measure, width, height, scale);
            _layout = built;
            _layoutDataVersion = _dataVersion;
            _layoutWidth = width;
            _layoutHeight = height;
            _layoutScale = scale;
            return built;
        }

        private Graphics MeasureSurface()
        {
            if (_measure == null)
            {
                _measure = IsHandleCreated ? CreateGraphics() : Graphics.FromHwnd(IntPtr.Zero);
            }

            return _measure;
        }

        private void DisposeMeasure()
        {
            if (_measure != null)
            {
                _measure.Dispose();
                _measure = null;
            }
        }

        // ---------------------------------------------------------------- public methods

        /// <summary>Re-reads every source and rebuilds the layout; the entrance animation replays when enabled.</summary>
        [Description("Re-reads every source and rebuilds the layout; the entrance animation replays when enabled.")]
        public void RefreshData()
        {
            _dataVersion++;
            _animatePending = true;
            _hoverHit = new ChartHit();
            _keyHit = new ChartHit();
            _keySlot = -1;
            _pressHit = new ChartHit();
            HideToolTip();
            Invalidate();
        }

        /// <summary>Renders the chart at 96 DPI at the given size, honouring the current zoom window and without tooltip or focus ring.</summary>
        [Description("Renders the chart off screen at the given size, honouring the current zoom window and without tooltip or focus ring.")]
        public Bitmap ToBitmap(int width, int height)
        {
            int w = ChartMath.CoerceInt(width, MinExportSide, MaxExportSide);
            int h = ChartMath.CoerceInt(height, MinExportSide, MaxExportSide);
            var bitmap = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            Color background = ExportBackground();
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.Clear(background);
                FluentGraphics.SetupGraphics(g);
                ChartLayout layout = BuildLayout(g, w, h, 1f);
                if (layout != null)
                {
                    if (layout.TooSmall || layout.Empty)
                    {
                        PaintTitleAndLegend(g, layout);
                        PaintEmptyText(g, layout);
                    }
                    else
                    {
                        PaintChart(g, layout, 1f);
                        PaintTitleAndLegend(g, layout);
                    }
                }

                if (!Enabled)
                {
                    PaintDisabledWash(g, background, w, h);
                }

                FluentGraphics.RepairTextAlpha(g, new Rectangle(0, 0, w, h), background);
            }

            return bitmap;
        }

        /// <summary>Saves <see cref="ToBitmap"/> as PNG; sides are clamped to 32..16384 and a bad path throws.</summary>
        [Description("Saves the chart as PNG; sides are clamped to 32..16384 and a bad path throws ArgumentException.")]
        public void SavePng(string path, int width, int height)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A file path is required.", nameof(path));
            }

            string full;
            try
            {
                full = System.IO.Path.GetFullPath(path);
            }
            catch (ArgumentException ex)
            {
                throw new ArgumentException("The path is not a valid file path.", nameof(path), ex);
            }
            catch (NotSupportedException ex)
            {
                throw new ArgumentException("The path is not a valid file path.", nameof(path), ex);
            }
            catch (PathTooLongException ex)
            {
                throw new ArgumentException("The path is too long.", nameof(path), ex);
            }
            catch (System.Security.SecurityException ex)
            {
                throw new ArgumentException("The path cannot be resolved.", nameof(path), ex);
            }

            string directory = System.IO.Path.GetDirectoryName(full);
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory) || Directory.Exists(full))
            {
                throw new ArgumentException("The folder does not exist.", nameof(path));
            }

            int w = ChartMath.CoerceInt(width, MinExportSide, MaxExportSide);
            int h = ChartMath.CoerceInt(height, MinExportSide, MaxExportSide);
            using (Bitmap bitmap = ToBitmap(w, h))
            {
                bitmap.Save(full, ImageFormat.Png);
            }
        }

        /// <summary>One-line spoken summary of what the chart shows.</summary>
        [Description("One-line spoken summary of what the chart shows.")]
        public abstract string GetAccessibleSummary();

        internal Color ExportBackground()
        {
            Color own = BackColor;
            Form form = FindForm();
            bool backdrop = form is FluentWindow && ((FluentWindow)form).IsBackdropApplied;
            if (own.A == 255 && own != Color.Transparent && !(backdrop && own == Color.Black))
            {
                return own;
            }

            return ControlHelper.GetEffectiveBackground(this);
        }

        private void PaintDisabledWash(Graphics g, Color background, int width, int height)
        {
            float keep = Palette.TextFillDisabled.A / 255f;
            int alpha = (int)Math.Round(255f * (1f - keep));
            if (alpha <= 0)
            {
                return;
            }

            using (var brush = new SolidBrush(Color.FromArgb(alpha, background)))
            {
                g.FillRectangle(brush, 0, 0, width, height);
            }
        }

        // ---------------------------------------------------------------- animation

        private bool CanAnimate
        {
            get
            {
                return _enableAnimation && _animationDurationMs > 0 && !DesignMode && NativeMethods.ClientAreaAnimation;
            }
        }

        internal float DebugProgress
        {
            get { return CurrentProgress(); }
        }

        private void StartAnimation()
        {
            _animatePending = false;
            if (!CanAnimate)
            {
                _animating = false;
                return;
            }

            _animDuration = Math.Max(1, _animationDurationMs);
            _animStartTick = Environment.TickCount;
            _animating = true;
            if (_timer == null)
            {
                _timer = new Timer();
                _timer.Interval = AnimationTickMs;
                _timer.Tick += OnAnimationTick;
            }

            _timer.Start();
        }

        private void StopAnimation()
        {
            _animating = false;
            _animatePending = false;
            if (_timer != null)
            {
                _timer.Stop();
            }
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            if (!_animating)
            {
                if (_timer != null)
                {
                    _timer.Stop();
                }

                return;
            }

            float progress = CurrentProgress();
            if (progress >= 1f)
            {
                _animating = false;
                if (_timer != null)
                {
                    _timer.Stop();
                }
            }

            Invalidate();
        }

        private float CurrentProgress()
        {
            if (!_animating)
            {
                return 1f;
            }

            int elapsed = unchecked(Environment.TickCount - _animStartTick);
            if (elapsed < 0)
            {
                elapsed = 0;
            }

            double t = elapsed / (double)_animDuration;
            if (t >= 1d)
            {
                _animating = false;
                if (_timer != null)
                {
                    _timer.Stop();
                }

                return 1f;
            }

            return (float)ChartMath.EaseOutCubic(t);
        }

        // ---------------------------------------------------------------- tooltip

        private void ShowToolTip(List<ChartToolTipLine> lines, Point clientAnchor)
        {
            if (DesignMode || !IsHandleCreated || lines == null || lines.Count == 0)
            {
                HideToolTip();
                return;
            }

            float scale = DpiScale;
            if (_toolTip == null || _toolTip.IsDisposed)
            {
                _toolTip = new ChartToolTipPopup();
                _toolTip.NoActivate = true;
                _toolTip.ShowBorder = _showToolTipBorder;
                _toolTip.ShowShadow = _showToolTipShadow;
            }

            _toolTip.Lines = lines;
            _toolTip.UiScale = scale;
            Size size = _toolTip.MeasureLines();
            Point screen = PointToScreen(clientAnchor);
            Rectangle work = Screen.FromPoint(screen).WorkingArea;
            int offset = (int)Math.Round(12f * scale);
            _toolTip.Bounds = PlaceToolTip(work, screen, size, offset);
            if (!_toolTip.Visible)
            {
                Form owner = FindForm();
                if (owner != null && owner.Visible)
                {
                    _toolTip.Show(owner);
                }
                else
                {
                    _toolTip.Show();
                }

                // A top-level window cannot shrink below the system track size, so re-place with the size it really took.
                _toolTip.Bounds = PlaceToolTip(work, screen, _toolTip.Size, offset);
            }

            _toolTip.Invalidate();
        }

        internal void HideToolTip()
        {
            if (_toolTip != null && !_toolTip.IsDisposed && _toolTip.Visible)
            {
                _toolTip.Hide();
            }
        }

        /// <summary>Places the tip 12 DIP right/below the cursor, flipping and clamping inside the work area.</summary>
        internal static Rectangle PlaceToolTip(Rectangle work, Point anchor, Size size, int offset)
        {
            int width = Math.Min(size.Width, Math.Max(1, work.Width));
            int height = Math.Min(size.Height, Math.Max(1, work.Height));
            int x = anchor.X + offset;
            int y = anchor.Y + offset;
            if (x + width > work.Right)
            {
                x = anchor.X - offset - width;
            }

            if (y + height > work.Bottom)
            {
                y = anchor.Y - offset - height;
            }

            x = Math.Max(work.Left, Math.Min(x, work.Right - width));
            y = Math.Max(work.Top, Math.Min(y, work.Bottom - height));
            return new Rectangle(x, y, width, height);
        }

        // ---------------------------------------------------------------- pointer & keyboard

        internal virtual bool ChartMouseDown(PointF device, MouseEventArgs e)
        {
            return false;
        }

        internal virtual bool ChartMouseMove(PointF device, MouseEventArgs e)
        {
            return false;
        }

        internal virtual bool ChartMouseUp(PointF device, MouseEventArgs e)
        {
            return false;
        }

        internal virtual void ChartMouseDoubleClick(PointF device, MouseEventArgs e)
        {
        }

        internal virtual bool ChartMouseWheel(PointF device, MouseEventArgs e)
        {
            return false;
        }

        internal virtual void ChartCaptureLost()
        {
        }

        internal virtual void ChartKeyDown(KeyEventArgs e)
        {
            if (e.Control)
            {
                return;
            }

            int count = SelectionSlotCount(CurrentLayout);
            if (count <= 0)
            {
                return;
            }

            ChartLayout layout = CurrentLayout;
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right)
            {
                int next = _keySlot < 0 ? (e.KeyCode == Keys.Right ? 0 : count - 1) : _keySlot + (e.KeyCode == Keys.Right ? 1 : -1);
                _keySlot = ChartMath.CoerceInt(next, 0, count - 1);
                _keyHit = HitForSlot(layout, _keySlot);
                HideToolTip();
                Invalidate();
                RaiseHoverChanged(_keyHit, layout);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Home || e.KeyCode == Keys.End)
            {
                _keySlot = e.KeyCode == Keys.Home ? 0 : count - 1;
                _keyHit = HitForSlot(layout, _keySlot);
                HideToolTip();
                Invalidate();
                RaiseHoverChanged(_keyHit, layout);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                ChartHit target = !_keyHit.IsEmpty ? _keyHit : _hoverHit;
                if (!target.IsEmpty)
                {
                    RaisePointClicked(target, layout);
                    e.Handled = true;
                }
            }
            else if (e.KeyCode == Keys.Escape)
            {
                if (!_keyHit.IsEmpty || _keySlot >= 0 || !_hoverHit.IsEmpty)
                {
                    _keyHit = new ChartHit();
                    _keySlot = -1;
                    _hoverHit = new ChartHit();
                    HideToolTip();
                    Invalidate();
                    e.Handled = true;
                }
            }
        }

        private int HitLegend(ChartLayout layout, PointF device)
        {
            if (!layout.HasLegend || layout.LegendRects == null)
            {
                return -1;
            }

            for (int i = 0; i < layout.LegendRects.Length && i < layout.LegendItems.Count; i++)
            {
                if (layout.LegendItems[i].Interactive && layout.LegendRects[i].Contains(device))
                {
                    return i;
                }
            }

            return -1;
        }

        private void HandleLegendClick(int index, ChartLayout layout)
        {
            if (index < 0 || index >= layout.LegendItems.Count)
            {
                return;
            }

            ChartLegendItem item = layout.LegendItems[index];
            var args = new FluentChartLegendItemEventArgs { Index = index, Text = item.Text, Visible = item.Visible };
            EventHandler<FluentChartLegendItemEventArgs> handler = LegendItemClicked;
            if (handler != null)
            {
                handler(this, args);
            }

            if (args.Cancel)
            {
                return;
            }

            ToggleLegendItem(index, layout);
            InvalidateChart();
        }

        private void UpdateHover(ChartHit hit, int legend, Point clientPoint, ChartLayout layout)
        {
            bool hitChanged = !_hoverHit.SameTarget(hit);
            bool legendChanged = _hoverLegend != legend;
            if (!hitChanged && !legendChanged)
            {
                return;
            }

            _hoverHit = hit ?? new ChartHit();
            _hoverLegend = legend;
            if (!_hoverHit.IsEmpty || legend >= 0)
            {
                _keyHit = new ChartHit();
                _keySlot = -1;
            }

            if (!_hoverHit.IsEmpty && _enableToolTip)
            {
                List<ChartToolTipLine> lines = BuildToolTip(_hoverHit, layout);
                if (lines != null && lines.Count > 0)
                {
                    ShowToolTip(lines, clientPoint);
                }
                else
                {
                    HideToolTip();
                }
            }
            else
            {
                HideToolTip();
            }

            if (!_hoverHit.IsEmpty && legend < 0)
            {
                Cursor = Cursors.Default;
            }

            Invalidate();
            if (hitChanged)
            {
                RaiseHoverChanged(_hoverHit, layout);
            }
        }

        private void RaiseHoverChanged(ChartHit hit, ChartLayout layout)
        {
            EventHandler<FluentChartPointEventArgs> handler = PointHoverChanged;
            if (handler == null)
            {
                return;
            }

            if (hit == null || hit.IsEmpty || layout == null)
            {
                handler(this, new FluentChartPointEventArgs());
                return;
            }

            handler(this, DescribeHit(hit, layout));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            ChartLayout layout = CurrentLayout;
            if (layout == null)
            {
                return;
            }

            PointF device = new PointF(e.X, e.Y);
            int legend = HitLegend(layout, device);
            if (legend >= 0)
            {
                HandleLegendClick(legend, layout);
                return;
            }

            _pressHit = layout.Empty || layout.TooSmall ? new ChartHit() : HitTestCore(device, layout);
            ChartMouseDown(device, e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            ChartLayout layout = CurrentLayout;
            if (layout == null)
            {
                return;
            }

            PointF device = new PointF(e.X, e.Y);
            if (ChartMouseMove(device, e))
            {
                UpdateHover(new ChartHit(), -1, e.Location, layout);
                return;
            }

            int legend = HitLegend(layout, device);
            if (legend >= 0)
            {
                UpdateHover(new ChartHit(), legend, e.Location, layout);
                return;
            }

            ChartHit hit = layout.Empty || layout.TooSmall ? new ChartHit() : HitTestCore(device, layout);
            UpdateHover(hit, -1, e.Location, layout);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            ChartLayout layout = CurrentLayout;
            if (layout == null)
            {
                return;
            }

            PointF device = new PointF(e.X, e.Y);
            if (ChartMouseUp(device, e))
            {
                _pressHit = new ChartHit();
                return;
            }

            if (e.Button == MouseButtons.Left && !_pressHit.IsEmpty && !layout.Empty && !layout.TooSmall)
            {
                ChartHit now = HitTestCore(device, layout);
                if (!now.IsEmpty && _pressHit.SameTarget(now))
                {
                    RaisePointClicked(_pressHit, layout);
                }
            }

            _pressHit = new ChartHit();
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left)
            {
                ChartMouseDoubleClick(new PointF(e.X, e.Y), e);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            ChartMouseWheel(new PointF(e.X, e.Y), e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            ChartLayout layout = _layout;
            if (_hoverHit.IsEmpty && _hoverLegend < 0)
            {
                return;
            }

            bool hadHit = !_hoverHit.IsEmpty;
            _hoverHit = new ChartHit();
            _hoverLegend = -1;
            HideToolTip();
            Invalidate();
            if (hadHit)
            {
                RaiseHoverChanged(new ChartHit(), layout);
            }
        }

        protected override void OnCaptureLost()
        {
            base.OnCaptureLost();
            _pressHit = new ChartHit();
            ChartCaptureLost();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!e.Handled)
            {
                ChartKeyDown(e);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible)
            {
                HideToolTip();
            }
        }

        // ---------------------------------------------------------------- lifecycle & painting

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DisposeMeasure();
            _dataVersion++;
            Invalidate();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            base.OnHandleDestroyed(e);
            DisposeMeasure();
            HideToolTip();
        }

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            _dataVersion++;
            DisposeMeasure();
            HideToolTip();
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopAnimation();
                if (_timer != null)
                {
                    _timer.Tick -= OnAnimationTick;
                    _timer.Dispose();
                    _timer = null;
                }

                if (_toolTip != null)
                {
                    _toolTip.Dispose();
                    _toolTip = null;
                }

                DisposeMeasure();
            }

            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            ControlHelper.PaintFullBackground(this, g);
            int w = Width;
            int h = Height;
            if (w <= 1 || h <= 1)
            {
                return;
            }

            float scale = DpiScale;
            if (_animatePending)
            {
                StartAnimation();
            }

            float progress = CurrentProgress();
            ChartLayout layout = EnsureLayout(g, w, h, scale);
            if (layout != null)
            {
                if (layout.TooSmall || layout.Empty)
                {
                    PaintTitleAndLegend(g, layout);
                    PaintEmptyText(g, layout);
                }
                else
                {
                    PaintChart(g, layout, progress);
                    PaintTitleAndLegend(g, layout);
                }
            }

            if (Focused && _showFocusVisual && ShowFocusCues)
            {
                FluentGraphics.DrawFocusVisual(g, new RectangleF(1.5f, 1.5f, w - 3f, h - 3f), FluentGraphics.ControlCornerRadius, Palette);
            }

            if (!Enabled)
            {
                PaintDisabledWash(g, EffectiveSurface(), w, h);
            }

            FluentGraphics.RepairTextAlpha(g, new Rectangle(0, 0, w, h), EffectiveSurface());
        }

        internal static string CompactNumber(double value)
        {
            if (Math.Abs(value) < 1e-12)
            {
                return "0";
            }

            return value.ToString("0.##", CultureInfo.CurrentCulture);
        }

        internal static string SummarizeSeries(int visibleCount, int points, string maxLabel, double maxValue, string minLabel, double minValue)
        {
            if (visibleCount == 0 || points == 0)
            {
                return Localized("0 条可见序列，暂无数据", "0 visible series, no data");
            }

            string maxText = CompactNumber(maxValue);
            string minText = CompactNumber(minValue);
            return Localized(
                visibleCount + " 条序列 / " + points + " 个点，最大 " + maxLabel + "=" + maxText + "，最小 " + minLabel + "=" + minText,
                visibleCount + " series / " + points + " points, max " + maxLabel + "=" + maxText + ", min " + minLabel + "=" + minText);
        }

        // ---------------------------------------------------------------- tooltip popup & accessibility

        private sealed class ChartToolTipPopup : FluentPopupForm
        {
            internal List<ChartToolTipLine> Lines = new List<ChartToolTipLine>();
            internal float UiScale = 1f;

            internal Size MeasureLines()
            {
                Font font = FluentTypography.Caption;
                Font strong = FluentTypography.BodyStrong;
                float scale = UiScale;
                int padX = (int)Math.Round(10f * scale);
                int padY = (int)Math.Round(8f * scale);
                int swatch = (int)Math.Round(8f * scale);
                int swatchGap = (int)Math.Round(6f * scale);
                int rowGap = (int)Math.Round(2f * scale);
                int maxWidth = 0;
                int totalHeight = 0;
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    for (int i = 0; i < Lines.Count; i++)
                    {
                        ChartToolTipLine line = Lines[i];
                        Size size = TextRenderer.MeasureText(g, line.Text, line.Strong ? strong : font, Size.Empty, MeasureFlags);
                        int width = size.Width + (line.HasSwatch ? swatch + swatchGap : 0);
                        if (width > maxWidth)
                        {
                            maxWidth = width;
                        }

                        totalHeight += size.Height + rowGap;
                    }
                }

                if (Lines.Count > 0)
                {
                    totalHeight -= rowGap;
                }

                return new Size(Math.Max(40, maxWidth + padX * 2), Math.Max(24, totalHeight + padY * 2));
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                FluentGraphics.SetupGraphics(g);
                FluentPalette p = ApplicationThemeManager.Palette;
                Color surface = ControlHelper.GetEffectiveBackground(this);
                float scale = ControlHelper.DpiOf(this) / 96f;
                int padX = (int)Math.Round(10f * scale);
                int padY = (int)Math.Round(8f * scale);
                int swatch = (int)Math.Round(8f * scale);
                int swatchGap = (int)Math.Round(6f * scale);
                float rowGap = 2f * scale;
                Font font = FluentTypography.Caption;
                Font strong = FluentTypography.BodyStrong;
                float y = padY;
                for (int i = 0; i < Lines.Count; i++)
                {
                    ChartToolTipLine line = Lines[i];
                    Font useFont = line.Strong ? strong : font;
                    Size size = Measure(g, line.Text, useFont);
                    float x = padX;
                    if (line.HasSwatch)
                    {
                        float sy = y + (size.Height - swatch) / 2f;
                        using (var brush = new SolidBrush(AccentColor.Blend(line.Swatch, surface)))
                        {
                            FluentGraphics.FillRoundedRect(g, brush, new RectangleF(x, sy, swatch, swatch), 2f * scale);
                        }

                        x += swatch + swatchGap;
                    }

                    FluentGraphics.DrawText(g, line.Text, useFont, p.TextFillPrimary, new Point((int)Math.Round(x), (int)Math.Round(y)));
                    y += size.Height + rowGap;
                }

                FluentGraphics.RepairTextAlpha(g, new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height)), surface);
            }
        }

        private sealed class ChartAccessibleObject : FluentAccessibleObject
        {
            private readonly FluentChartBase _chart;

            internal ChartAccessibleObject(FluentChartBase chart)
                : base(chart, AccessibleRole.Chart)
            {
                _chart = chart;
            }

            public override string Name
            {
                get
                {
                    string name = _chart.AccessibleName;
                    if (!string.IsNullOrEmpty(name))
                    {
                        return name;
                    }

                    if (!string.IsNullOrEmpty(_chart.Title))
                    {
                        return _chart.Title;
                    }

                    return _chart.GetType().Name + (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? " 图表" : " chart");
                }
                set { base.Name = value; }
            }

            public override string Value
            {
                get { return _chart.GetAccessibleSummary(); }
                set { base.Value = value; }
            }

            public override string Description
            {
                get
                {
                    string summary = _chart.GetAccessibleSummary();
                    return string.IsNullOrEmpty(summary) ? base.Description : summary;
                }
            }
        }
    }

    /// <summary>
    /// Base of the Cartesian charts: zoom window with wheel/drag/keyboard control, tick label format
    /// and shared axis helpers. The public zoom properties live here so the five Cartesian charts carry
    /// them with the same names and defaults.
    /// </summary>
    public abstract class FluentChartZoomBase : FluentChartBase
    {
        private bool _enableZoom = true;
        private double _zoomStart;
        private double _zoomEnd = 1d;
        private string _axisTickLabelFormat = "{}";
        private string _xAxisTitle = string.Empty;
        private string _yAxisTitle = string.Empty;
        private double _leftAxisMin = double.NaN;
        private double _leftAxisMax = double.NaN;
        private double _rightAxisMin = double.NaN;
        private double _rightAxisMax = double.NaN;
        private bool _dragPending;
        private bool _dragging;
        private int _dragStartX;
        private double _dragStartZoom;
        private double _dragSpan;
        private float _dragPlotWidth = 1f;

        /// <summary>Allows wheel, drag, double click and Ctrl +/- to change the zoom window.</summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Allows wheel, drag, double click and Ctrl +/- to change the zoom window.")]
        public bool EnableZoom
        {
            get { return _enableZoom; }
            set
            {
                if (_enableZoom == value)
                {
                    return;
                }

                _enableZoom = value;
                if (!value)
                {
                    EndDrag();
                }

                InvalidateChart();
            }
        }

        /// <summary>Left edge of the zoom window as a fraction of the data range, 0..1.</summary>
        [Category("Behavior")]
        [DefaultValue(0d)]
        [Description("Left edge of the zoom window as a fraction of the data range, 0..1.")]
        public double ZoomStart
        {
            get { return _zoomStart; }
            set
            {
                double start = ChartMath.Coerce(value, _zoomStart, 0d, 1d);
                if (start > _zoomEnd - 0.02d)
                {
                    start = Math.Max(0d, _zoomEnd - 0.02d);
                }

                SetZoomWindow(start, _zoomEnd);
            }
        }

        /// <summary>Right edge of the zoom window as a fraction of the data range, 0..1.</summary>
        [Category("Behavior")]
        [DefaultValue(1d)]
        [Description("Right edge of the zoom window as a fraction of the data range, 0..1.")]
        public double ZoomEnd
        {
            get { return _zoomEnd; }
            set
            {
                double end = ChartMath.Coerce(value, _zoomEnd, 0d, 1d);
                if (end < _zoomStart + 0.02d)
                {
                    end = Math.Min(1d, _zoomStart + 0.02d);
                }

                SetZoomWindow(_zoomStart, end);
            }
        }

        /// <summary>Template applied to tick labels; "{}" is replaced by the number, anything else goes to string.Format.</summary>
        [Category("Fluent")]
        [DefaultValue("{}")]
        [Description("Template applied to tick labels; {} is replaced by the number, anything else goes to string.Format.")]
        public string AxisTickLabelFormat
        {
            get { return _axisTickLabelFormat; }
            set
            {
                string wanted = value ?? string.Empty;
                if (wanted.Length == 0)
                {
                    wanted = "{}";
                }

                if (_axisTickLabelFormat == wanted)
                {
                    return;
                }

                _axisTickLabelFormat = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Caption drawn below the horizontal axis; empty takes no row.</summary>
        [Category("Fluent")]
        [DefaultValue("")]
        [Localizable(true)]
        [Description("Caption drawn below the horizontal axis; empty takes no row.")]
        public string XAxisTitle
        {
            get { return _xAxisTitle; }
            set
            {
                string wanted = value ?? string.Empty;
                if (_xAxisTitle == wanted)
                {
                    return;
                }

                _xAxisTitle = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Caption drawn above the left axis; empty takes no row.</summary>
        [Category("Fluent")]
        [DefaultValue("")]
        [Localizable(true)]
        [Description("Caption drawn above the left axis; empty takes no row.")]
        public string YAxisTitle
        {
            get { return _yAxisTitle; }
            set
            {
                string wanted = value ?? string.Empty;
                if (_yAxisTitle == wanted)
                {
                    return;
                }

                _yAxisTitle = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Pins the minimum of the left axis; NaN lets the data decide. Nice ticks only expand outward.</summary>
        [Category("Fluent")]
        [DefaultValue(double.NaN)]
        [Description("Pins the minimum of the left axis; NaN lets the data decide. Nice ticks only expand outward.")]
        public double LeftAxisMin
        {
            get { return _leftAxisMin; }
            set
            {
                double wanted = double.IsInfinity(value) ? double.NaN : value;
                if (double.IsNaN(_leftAxisMin) && double.IsNaN(wanted))
                {
                    return;
                }

                if (_leftAxisMin == wanted)
                {
                    return;
                }

                _leftAxisMin = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Pins the maximum of the left axis; NaN lets the data decide. Nice ticks only expand outward.</summary>
        [Category("Fluent")]
        [DefaultValue(double.NaN)]
        [Description("Pins the maximum of the left axis; NaN lets the data decide. Nice ticks only expand outward.")]
        public double LeftAxisMax
        {
            get { return _leftAxisMax; }
            set
            {
                double wanted = double.IsInfinity(value) ? double.NaN : value;
                if (double.IsNaN(_leftAxisMax) && double.IsNaN(wanted))
                {
                    return;
                }

                if (_leftAxisMax == wanted)
                {
                    return;
                }

                _leftAxisMax = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Pins the minimum of the right axis; NaN lets the data decide.</summary>
        [Category("Fluent")]
        [DefaultValue(double.NaN)]
        [Description("Pins the minimum of the right axis; NaN lets the data decide.")]
        public double RightAxisMin
        {
            get { return _rightAxisMin; }
            set
            {
                double wanted = double.IsInfinity(value) ? double.NaN : value;
                if (double.IsNaN(_rightAxisMin) && double.IsNaN(wanted))
                {
                    return;
                }

                if (_rightAxisMin == wanted)
                {
                    return;
                }

                _rightAxisMin = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Pins the maximum of the right axis; NaN lets the data decide.</summary>
        [Category("Fluent")]
        [DefaultValue(double.NaN)]
        [Description("Pins the maximum of the right axis; NaN lets the data decide.")]
        public double RightAxisMax
        {
            get { return _rightAxisMax; }
            set
            {
                double wanted = double.IsInfinity(value) ? double.NaN : value;
                if (double.IsNaN(_rightAxisMax) && double.IsNaN(wanted))
                {
                    return;
                }

                if (_rightAxisMax == wanted)
                {
                    return;
                }

                _rightAxisMax = wanted;
                InvalidateChart();
            }
        }

        internal double ZoomLo
        {
            get { return _zoomStart; }
        }

        internal double ZoomHi
        {
            get { return _zoomEnd; }
        }

        internal string FormatTick(double value, double step)
        {
            return ChartMath.FormatValue(value, step, _axisTickLabelFormat);
        }

        /// <summary>Sets the zoom window; both edges are coerced to a legal window of at least 0.02.</summary>
        [Description("Sets the zoom window; both edges are coerced to a legal window of at least 0.02.")]
        public void ZoomTo(double start, double end)
        {
            SetZoomWindow(start, end);
        }

        /// <summary>Restores the full data range.</summary>
        [Description("Restores the full data range.")]
        public void ResetZoom()
        {
            SetZoomWindow(0d, 1d);
        }

        internal void SetZoomWindow(double start, double end)
        {
            double s = ChartMath.Coerce(start, 0d, 0d, 1d);
            double e = ChartMath.Coerce(end, 1d, 0d, 1d);
            if (e < s)
            {
                double swap = s;
                s = e;
                e = swap;
            }

            if (e - s < 0.02d)
            {
                if (s + 0.02d <= 1d)
                {
                    e = s + 0.02d;
                }
                else
                {
                    e = 1d;
                    s = 0.98d;
                }
            }

            if (Math.Abs(s - _zoomStart) < 1e-9 && Math.Abs(e - _zoomEnd) < 1e-9)
            {
                return;
            }

            _zoomStart = s;
            _zoomEnd = e;
            OnZoomChanged();
            InvalidateChart();
        }

        internal virtual void OnZoomChanged()
        {
        }

        internal override bool ChartMouseDown(PointF device, MouseEventArgs e)
        {
            if (!_enableZoom)
            {
                return false;
            }

            ChartLayout layout = CurrentLayout;
            if (layout == null || layout.Empty || layout.TooSmall || !layout.Plot.Contains(device))
            {
                return false;
            }

            _dragPending = true;
            _dragging = false;
            _dragStartX = (int)device.X;
            _dragStartZoom = _zoomStart;
            _dragSpan = _zoomEnd - _zoomStart;
            _dragPlotWidth = Math.Max(1f, layout.Plot.Width);
            Capture = true;
            return true;
        }

        internal override bool ChartMouseMove(PointF device, MouseEventArgs e)
        {
            if (!_dragPending)
            {
                return false;
            }

            int dx = (int)device.X - _dragStartX;
            if (!_dragging && Math.Abs(dx) >= 3)
            {
                _dragging = true;
                Cursor = Cursors.SizeWE;
                HideToolTip();
            }

            if (!_dragging)
            {
                return false;
            }

            double shift = -dx / (double)_dragPlotWidth * _dragSpan;
            double start = _dragStartZoom + shift;
            if (start < 0d)
            {
                start = 0d;
            }

            if (start > 1d - _dragSpan)
            {
                start = 1d - _dragSpan;
            }

            SetZoomWindow(start, start + _dragSpan);
            return true;
        }

        internal override bool ChartMouseUp(PointF device, MouseEventArgs e)
        {
            if (!_dragPending)
            {
                return false;
            }

            bool wasDragging = _dragging;
            EndDrag();
            return wasDragging;
        }

        internal override void ChartCaptureLost()
        {
            EndDrag();
        }

        internal override bool ChartMouseWheel(PointF device, MouseEventArgs e)
        {
            if (!_enableZoom)
            {
                return false;
            }

            ChartLayout layout = CurrentLayout;
            if (layout == null || layout.Empty || layout.TooSmall)
            {
                return false;
            }

            if (device.X < layout.Plot.Left || device.X > layout.Plot.Right)
            {
                return false;
            }

            double anchor = ChartMath.Clamp((device.X - layout.Plot.Left) / Math.Max(1f, layout.Plot.Width), 0d, 1d);
            double factor = e.Delta > 0 ? 1d / 1.1d : 1.1d;
            ZoomAt(anchor, factor);
            return true;
        }

        internal override void ChartMouseDoubleClick(PointF device, MouseEventArgs e)
        {
            if (!_enableZoom)
            {
                return;
            }

            ChartLayout layout = CurrentLayout;
            if (layout != null && !layout.Empty && !layout.TooSmall && layout.Plot.Contains(device))
            {
                ResetZoom();
            }
        }

        internal override void ChartKeyDown(KeyEventArgs e)
        {
            if (e.Control)
            {
                if (e.KeyCode == Keys.D0 || e.KeyCode == Keys.NumPad0)
                {
                    if (_enableZoom)
                    {
                        ResetZoom();
                        e.Handled = true;
                    }

                    return;
                }

                if (e.KeyCode == Keys.Oemplus || e.KeyCode == Keys.Add)
                {
                    if (_enableZoom)
                    {
                        ZoomAt(0.5d, 1.1d);
                        e.Handled = true;
                    }

                    return;
                }

                if (e.KeyCode == Keys.OemMinus || e.KeyCode == Keys.Subtract)
                {
                    if (_enableZoom)
                    {
                        ZoomAt(0.5d, 1d / 1.1d);
                        e.Handled = true;
                    }

                    return;
                }
            }

            base.ChartKeyDown(e);
        }

        private void ZoomAt(double anchor, double factor)
        {
            double span = _zoomEnd - _zoomStart;
            double next = ChartMath.Clamp(span * factor, 0.02d, 1d);
            double anchorValue = _zoomStart + span * anchor;
            double start = anchorValue - next * anchor;
            if (start < 0d)
            {
                start = 0d;
            }

            if (start + next > 1d)
            {
                start = 1d - next;
            }

            SetZoomWindow(start, start + next);
        }

        private void EndDrag()
        {
            _dragPending = false;
            _dragging = false;
            if (Cursor == Cursors.SizeWE)
            {
                Cursor = Cursors.Default;
            }

            if (Capture && IsHandleCreated)
            {
                Capture = false;
            }
        }

    }
}

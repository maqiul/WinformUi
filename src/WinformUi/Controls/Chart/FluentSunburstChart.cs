using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Drawing.Drawing2D;
using System.Globalization;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Radial hierarchy over the shared hierarchy model: every ring's angles sum to 360 degrees, a
    /// parent's angle equals the sum of its children (conservation holds across all levels), and the
    /// remaining radius is split evenly across rings unless RingWidthRatio overrides it.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PointClicked")]
    [DefaultProperty("Root")]
    [Description("Radial hierarchy with conserved angles per level, hover focus and centre text.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentChartControlDesigner))]
    public class FluentSunburstChart : FluentChartBase
    {
        private FluentChartHierarchyNode _root;
        private double _innerRadiusRatio = 0.15d;
        private double _ringWidthRatio = double.NaN;
        private double _startAngle = -90d;
        private FluentChartValueAngleRule _valueAngleRule = FluentChartValueAngleRule.ByValue;
        private bool _showLabel = true;
        private FluentChartSunburstLabelMode _labelMode = FluentChartSunburstLabelMode.Auto;
        private bool _focusOnHover = true;
        private string _centerText = string.Empty;
        private readonly HashSet<int> _hiddenTop = new HashSet<int>();
        private int _topCount;

        /// <summary>Hierarchy to lay out; null draws the empty text.</summary>
        [Category("Data")]
        [DefaultValue(null)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Description("Hierarchy to lay out; null draws the empty text.")]
        public FluentChartHierarchyNode Root
        {
            get { return _root; }
            set
            {
                if (ReferenceEquals(_root, value))
                {
                    return;
                }

                if (_root != null)
                {
                    Unhook(_root);
                }

                _root = value;
                if (_root != null)
                {
                    Hook(_root);
                }

                InvalidateChart();
            }
        }

        /// <summary>Inner hole radius as a fraction of the outer radius, 0..0.9.</summary>
        [Category("Fluent")]
        [DefaultValue(0.15d)]
        [Description("Inner hole radius as a fraction of the outer radius, 0..0.9.")]
        public double InnerRadiusRatio
        {
            get { return _innerRadiusRatio; }
            set
            {
                double wanted = ChartMath.Coerce(value, 0.15d, 0d, 0.9d);
                if (Math.Abs(_innerRadiusRatio - wanted) < 1e-12)
                {
                    return;
                }

                _innerRadiusRatio = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Ring width as a fraction of the outer radius, 0.02..0.5; NaN splits the remaining radius evenly.</summary>
        [Category("Fluent")]
        [DefaultValue(typeof(double), "NaN")]
        [Description("Ring width as a fraction of the outer radius, 0.02..0.5; NaN splits the remaining radius evenly.")]
        public double RingWidthRatio
        {
            get { return _ringWidthRatio; }
            set
            {
                double wanted = double.IsNaN(value) ? double.NaN : ChartMath.Coerce(value, double.NaN, 0.02d, 0.5d);
                if (double.IsNaN(wanted) && double.IsNaN(_ringWidthRatio))
                {
                    return;
                }

                if (!double.IsNaN(wanted) && !double.IsNaN(_ringWidthRatio) && Math.Abs(_ringWidthRatio - wanted) < 1e-12)
                {
                    return;
                }

                _ringWidthRatio = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Angle of the first ring in degrees; -90 puts the seam at the top.</summary>
        [Category("Fluent")]
        [DefaultValue(-90d)]
        [Description("Angle of the first ring in degrees; -90 puts the seam at the top.")]
        public double StartAngle
        {
            get { return _startAngle; }
            set
            {
                double wanted = ChartMath.Coerce(value, -90d, -360d, 360d);
                if (Math.Abs(_startAngle - wanted) < 1e-12)
                {
                    return;
                }

                _startAngle = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Angle rule per level: ByValue shares the parent angle by value, EqualSlices splits it evenly.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartValueAngleRule.ByValue)]
        [Description("Angle rule per level: ByValue shares the parent angle by value, EqualSlices splits it evenly.")]
        public FluentChartValueAngleRule ValueAngleRule
        {
            get { return _valueAngleRule; }
            set
            {
                if (_valueAngleRule == value)
                {
                    return;
                }

                _valueAngleRule = value;
                InvalidateChart();
            }
        }

        /// <summary>Draw labels inside ring segments.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draw labels inside ring segments.")]
        public bool ShowLabel
        {
            get { return _showLabel; }
            set
            {
                if (_showLabel == value)
                {
                    return;
                }

                _showLabel = value;
                InvalidateChart();
            }
        }

        /// <summary>Label direction; Auto picks tangential when the arc fits, otherwise radial.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartSunburstLabelMode.Auto)]
        [Description("Label direction; Auto picks tangential when the arc fits, otherwise radial.")]
        public FluentChartSunburstLabelMode LabelMode
        {
            get { return _labelMode; }
            set
            {
                if (_labelMode == value)
                {
                    return;
                }

                _labelMode = value;
                InvalidateChart();
            }
        }

        /// <summary>Dim nodes outside the hovered node's ancestor and descendant chain to 35% alpha.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Dim nodes outside the hovered node's ancestor and descendant chain to 35% alpha.")]
        public bool FocusOnHover
        {
            get { return _focusOnHover; }
            set
            {
                if (_focusOnHover == value)
                {
                    return;
                }

                _focusOnHover = value;
                InvalidateChart();
            }
        }

        /// <summary>Text in the centre hole; empty shows the hovered node name.</summary>
        [Category("Fluent")]
        [DefaultValue("")]
        [Description("Text in the centre hole; empty shows the hovered node name.")]
        public string CenterText
        {
            get { return _centerText ?? string.Empty; }
            set
            {
                string wanted = value ?? string.Empty;
                if (_centerText == wanted)
                {
                    return;
                }

                _centerText = wanted;
                InvalidateChart();
            }
        }

        internal override int LegendItemCountDefault
        {
            get { return _topCount; }
        }

        internal override FluentChartLegendPosition LegendPositionDefault
        {
            get { return FluentChartLegendPosition.Right; }
        }

        private void Hook(FluentChartHierarchyNode node)
        {
            if (node == null)
            {
                return;
            }

            node.Children.Changed += OnHierarchyChanged;
            for (int i = 0; i < node.Children.Count; i++)
            {
                Hook(node.Children[i]);
            }
        }

        private void Unhook(FluentChartHierarchyNode node)
        {
            if (node == null)
            {
                return;
            }

            node.Children.Changed -= OnHierarchyChanged;
            for (int i = 0; i < node.Children.Count; i++)
            {
                Unhook(node.Children[i]);
            }
        }

        private void OnHierarchyChanged(object sender, EventArgs e)
        {
            if (_root != null)
            {
                Unhook(_root);
                Hook(_root);
            }

            InvalidateChart();
        }

        // ---------------------------------------------------------------- layout

        private sealed class SunNode
        {
            public int Id;
            public int ParentId = -1;
            public int Level;
            public int TopIndex;
            public string Label;
            public string Path;
            public double Value;
            public double StartRel;
            public double SpanAngle;
            public float InnerR;
            public float OuterR;
            public Color Color;
            public bool HasChildren;
            public FluentChartHierarchyNode Node;
        }

        private sealed class SunLayout : ChartLayout
        {
            public List<SunNode> Nodes = new List<SunNode>();
            public PointF Center;
            public float Radius;
            public float InnerRadius;
            public float RingWidth;
            public int Depth;
            public double RootValue;
            public string RootLabel;
        }

        private static double EffectiveValue(FluentChartHierarchyNode node, int[] budget)
        {
            if (node == null || budget[0] <= 0)
            {
                return 0d;
            }

            budget[0]--;
            double sum = 0d;
            for (int i = 0; i < node.Children.Count; i++)
            {
                FluentChartHierarchyNode child = node.Children[i];
                if (child == null)
                {
                    continue;
                }

                double v = EffectiveValue(child, budget);
                if (v > 0d)
                {
                    sum += v;
                }
            }

            if (sum > 0d)
            {
                return sum;
            }

            return ChartMath.IsFinite(node.Value) && node.Value > 0d ? node.Value : 0d;
        }

        private static string NodeLabel(FluentChartHierarchyNode node, int fallback)
        {
            return node != null && !string.IsNullOrEmpty(node.Label) ? node.Label : "#" + fallback.ToString(CultureInfo.CurrentCulture);
        }

        private static Color Shade(Color color, int level)
        {
            double factor = Math.Max(0.55d, 1d - 0.14d * Math.Max(0, level - 1));
            int r = (int)Math.Round(color.R * factor);
            int g = (int)Math.Round(color.G * factor);
            int b = (int)Math.Round(color.B * factor);
            return Color.FromArgb(255, Math.Max(0, Math.Min(255, r)), Math.Max(0, Math.Min(255, g)), Math.Max(0, Math.Min(255, b)));
        }

        internal override ChartLayout BuildLayout(Graphics g, float width, float height, float scale)
        {
            var l = new SunLayout { Width = width, Height = height, Scale = scale };
            l.RootLabel = _root != null && !string.IsNullOrEmpty(_root.Label) ? _root.Label : Localized("全部", "All");
            l.Plot = l.Content;
            LayoutChrome(g, l, scale);
            l.Plot = l.Content;
            float minW = FluentChartLimits.DefaultMinWidth * scale;
            float minH = FluentChartLimits.DefaultMinHeight * scale;
            if (l.Content.Width < minW || l.Content.Height < minH || _root == null)
            {
                l.Empty = _root == null;
                l.TooSmall = _root != null;
                return l;
            }

            int rawTop = _root.Children.Count;
            if (rawTop != _topCount)
            {
                _hiddenTop.Clear();
                _topCount = rawTop;
            }

            if (_topCount <= 0)
            {
                l.Empty = true;
                return l;
            }

            int[] budget = new[] { FluentChartLimits.MaxTreeNodes };
            var tops = new List<KeyValuePair<FluentChartHierarchyNode, double>>();
            double total = 0d;
            for (int i = 0; i < _root.Children.Count && l.Nodes.Count < FluentChartLimits.MaxTreeNodes; i++)
            {
                FluentChartHierarchyNode child = _root.Children[i];
                double v = EffectiveValue(child, budget);
                bool valid = v > 0d;
                bool drawn = valid && !_hiddenTop.Contains(i);
                Color color = SeriesColor(i);
                l.LegendItems.Add(new ChartLegendItem
                {
                    Text = NodeLabel(child, i + 1),
                    Color = color,
                    Visible = drawn,
                    Interactive = valid,
                    Index = i,
                    Tag = child
                });

                if (drawn)
                {
                    tops.Add(new KeyValuePair<FluentChartHierarchyNode, double>(child, v));
                    total += v;
                }
            }

            if (tops.Count == 0 || total <= 0d)
            {
                l.Empty = true;
                return l;
            }

            l.RootValue = total;
            l.Center = new PointF(l.Content.X + l.Content.Width / 2f, l.Content.Y + l.Content.Height / 2f);
            l.Radius = Math.Max(1f, Math.Min(l.Content.Width, l.Content.Height) / 2f - 4f * scale);
            l.InnerRadius = l.Radius * (float)_innerRadiusRatio;

            int[] counter = new[] { 0 };
            var pending = new List<SunNode>();
            int validTop = 0;
            for (int t = 0; t < tops.Count; t++)
            {
                FluentChartHierarchyNode child = tops[t].Key;
                double v = tops[t].Value;
                validTop++;
                int originalIndex = OriginalTopIndex(l, child);
                string label = NodeLabel(child, originalIndex + 1);
                var topNode = new SunNode
                {
                    Level = 1,
                    TopIndex = originalIndex,
                    Label = label,
                    Path = label,
                    Value = v,
                    Node = child,
                    Color = SeriesColor(originalIndex),
                    ParentId = -1
                };
                pending.Add(topNode);
            }

            l.Depth = 0;
            BuildSpans(l, pending, 360d, 0d, true, counter);
            if (l.Nodes.Count == 0)
            {
                l.Empty = true;
                return l;
            }

            // depth is the number of rings that actually carry angle
            int depth = 0;
            for (int i = 0; i < l.Nodes.Count; i++)
            {
                if (l.Nodes[i].Level > depth)
                {
                    depth = l.Nodes[i].Level;
                }
            }

            l.Depth = depth;
            float available = Math.Max(0f, l.Radius - l.InnerRadius);
            float ringWidth = depth > 0 ? available / depth : available;
            if (!double.IsNaN(_ringWidthRatio))
            {
                float wanted = l.Radius * (float)_ringWidthRatio;
                if (wanted > 0f && l.InnerRadius + wanted * depth <= l.Radius + 0.5f)
                {
                    ringWidth = wanted;
                }
            }

            l.RingWidth = ringWidth;
            Color surface = EffectiveSurface();
            for (int i = 0; i < l.Nodes.Count; i++)
            {
                SunNode node = l.Nodes[i];
                node.InnerR = l.InnerRadius + ringWidth * (node.Level - 1);
                node.OuterR = Math.Min(l.Radius, l.InnerRadius + ringWidth * node.Level);
                if (node.Level > 1 && node.Node != null && !node.Node.Color.IsEmpty)
                {
                    node.Color = AccentColor.Blend(node.Node.Color, surface);
                }
                else
                {
                    node.Color = AccentColor.Blend(Shade(node.Color, node.Level), surface);
                }
            }

            return l;
        }

        private static int OriginalTopIndex(SunLayout l, FluentChartHierarchyNode child)
        {
            for (int i = 0; i < l.LegendItems.Count; i++)
            {
                if (ReferenceEquals(l.LegendItems[i].Tag, child))
                {
                    return l.LegendItems[i].Index;
                }
            }

            return 0;
        }

        private void BuildSpans(SunLayout l, List<SunNode> siblings, double parentSpan, double parentStart, bool isRoot, int[] counter)
        {
            if (siblings.Count == 0 || parentSpan <= 0d)
            {
                return;
            }

            double sum = 0d;
            for (int i = 0; i < siblings.Count; i++)
            {
                sum += siblings[i].Value;
            }

            if (sum <= 0d)
            {
                return;
            }

            bool equal = _valueAngleRule == FluentChartValueAngleRule.EqualSlices;
            double cursor = parentStart;
            for (int i = 0; i < siblings.Count; i++)
            {
                SunNode node = siblings[i];
                double span = i == siblings.Count - 1
                    ? parentSpan - (cursor - parentStart)
                    : (equal ? parentSpan / siblings.Count : node.Value / sum * parentSpan);
                if (span < 0d)
                {
                    span = 0d;
                }

                node.StartRel = cursor;
                node.SpanAngle = span;
                node.Id = counter[0]++;
                if (node.Id >= FluentChartLimits.MaxTreeNodes)
                {
                    return;
                }

                l.Nodes.Add(node);
                cursor += span;

                if (node.Node != null && node.Node.Children.Count > 0 && node.Level < 32)
                {
                    var children = new List<SunNode>();
                    for (int c = 0; c < node.Node.Children.Count && children.Count < FluentChartLimits.MaxTreeNodes; c++)
                    {
                        FluentChartHierarchyNode child = node.Node.Children[c];
                        double v = EffectiveValue(child, new[] { FluentChartLimits.MaxTreeNodes });
                        if (!(v > 0d))
                        {
                            continue;
                        }

                        string label = NodeLabel(child, c + 1);
                        children.Add(new SunNode
                        {
                            ParentId = node.Id,
                            Level = node.Level + 1,
                            TopIndex = node.TopIndex,
                            Label = label,
                            Path = node.Path + " \u203a " + label,
                            Value = v,
                            Node = child,
                            Color = node.Color
                        });
                    }

                    if (children.Count > 0)
                    {
                        node.HasChildren = true;
                        BuildSpans(l, children, span, cursor - span, false, counter);
                    }
                }
            }
        }

        // ---------------------------------------------------------------- paint

        internal override void PaintChart(Graphics g, ChartLayout layout, float progress)
        {
            var l = (SunLayout)layout;
            FluentPalette p = Palette;
            float s = l.Scale;
            float t = ChartMath.ClampF(progress, 0f, 1f);
            ChartHit active = ActiveHit;
            int hover = active != null && !active.IsEmpty ? active.NodeId : -1;

            bool[] focus = null;
            if (_focusOnHover && hover >= 0)
            {
                focus = BuildFocus(l, hover);
            }

            SunNode hovered = null;
            for (int i = 0; i < l.Nodes.Count; i++)
            {
                SunNode node = l.Nodes[i];
                float thickness = node.OuterR - node.InnerR;
                if (thickness < 0.5f || node.SpanAngle <= 0d)
                {
                    continue;
                }

                float trim = node.SpanAngle > 2.5d ? 0.4f : 0f;
                double span = Math.Max(0.01d, (node.SpanAngle - trim * 2d) * t);
                float start = (float)(_startAngle + node.StartRel + trim);
                if (node.Id == hover)
                {
                    hovered = node;
                }

                int alpha = 255;
                if (focus != null && (node.Id < focus.Length && !focus[node.Id]))
                {
                    alpha = 89;
                }

                Color fill = Color.FromArgb(alpha, node.Color);
                using (GraphicsPath path = ChartDraw.SectorPath(l.Center.X, l.Center.Y, node.OuterR, node.InnerR, start, (float)span))
                {
                    if (path != null)
                    {
                        using (var brush = new SolidBrush(fill))
                        {
                            g.FillPath(brush, path);
                        }

                        if (node.Id == hover && ShowHoverVisual)
                        {
                            using (var pen = new Pen(Color.FromArgb(alpha, p.TextFillPrimary), Math.Max(1f, 1.5f * s)))
                            {
                                g.DrawPath(pen, path);
                            }
                        }
                    }
                }
            }

            if (t < 0.999f)
            {
                return;
            }

            if (_showLabel && _labelMode != FluentChartSunburstLabelMode.None)
            {
                float minArc = (float)(12d * Math.PI / 180d);
                for (int i = 0; i < l.Nodes.Count; i++)
                {
                    SunNode node = l.Nodes[i];
                    float thickness = node.OuterR - node.InnerR;
                    if (thickness < 14f * s || node.SpanAngle * Math.PI / 180d < minArc)
                    {
                        continue;
                    }

                    int alpha = focus != null && node.Id < focus.Length && !focus[node.Id] ? 89 : 255;
                    PaintNodeLabel(g, l, node, p, s, alpha);
                }
            }

            PaintCenter(g, l, p, s, hovered);
        }

        private static bool[] BuildFocus(SunLayout l, int hoverId)
        {
            var focus = new bool[l.Nodes.Count];
            if (hoverId < 0 || hoverId >= l.Nodes.Count)
            {
                return focus;
            }

            // ancestors
            int current = hoverId;
            while (current >= 0 && current < l.Nodes.Count)
            {
                focus[current] = true;
                current = l.Nodes[current].ParentId;
            }

            // descendants via level + start range containment
            SunNode hovered = l.Nodes[hoverId];
            double from = hovered.StartRel;
            double to = hovered.StartRel + hovered.SpanAngle;
            for (int i = 0; i < l.Nodes.Count; i++)
            {
                SunNode node = l.Nodes[i];
                if (node.Level > hovered.Level && node.StartRel >= from - 1e-9 && node.StartRel + node.SpanAngle <= to + 1e-9)
                {
                    focus[i] = true;
                }
            }

            return focus;
        }

        private void PaintNodeLabel(Graphics g, SunLayout l, SunNode node, FluentPalette p, float s, int alpha)
        {
            float rMid = (node.InnerR + node.OuterR) / 2f;
            double mid = _startAngle + node.StartRel + node.SpanAngle / 2d;
            double midRad = mid * Math.PI / 180d;
            float cx = l.Center.X + (float)(Math.Cos(midRad) * rMid);
            float cy = l.Center.Y + (float)(Math.Sin(midRad) * rMid);
            float thickness = node.OuterR - node.InnerR;
            float arcLen = (float)(rMid * node.SpanAngle * Math.PI / 180d);

            Font font = FluentTypography.Caption;
            Size sz = Measure(g, node.Label, font);
            if (sz.Width <= 0)
            {
                return;
            }

            FluentChartSunburstLabelMode mode = _labelMode;
            if (mode == FluentChartSunburstLabelMode.Auto)
            {
                if (arcLen >= sz.Width + 6f * s)
                {
                    mode = FluentChartSunburstLabelMode.Tangential;
                }
                else if (thickness >= sz.Width + 4f * s && arcLen >= sz.Height + 4f * s)
                {
                    mode = FluentChartSunburstLabelMode.Radial;
                }
                else
                {
                    return;
                }
            }

            float capacity = mode == FluentChartSunburstLabelMode.Tangential ? arcLen - 4f * s : thickness - 4f * s;
            string text = FitText(g, node.Label, font, capacity);
            if (text.Length == 0)
            {
                return;
            }

            Size fit = Measure(g, text, font);
            float rotate = (float)mid;
            if (mode == FluentChartSunburstLabelMode.Tangential)
            {
                rotate += 90f;
            }

            while (rotate <= -180f)
            {
                rotate += 360f;
            }

            while (rotate > 180f)
            {
                rotate -= 360f;
            }

            if (rotate > 90f || rotate < -90f)
            {
                rotate += 180f;
                if (rotate > 180f)
                {
                    rotate -= 360f;
                }
            }

            Color ink = ChartMath.InkFor(p, node.Color);
            Color color = Color.FromArgb(alpha, ink.R, ink.G, ink.B);
            GraphicsState state = g.Save();
            try
            {
                g.TranslateTransform(cx, cy);
                g.RotateTransform(rotate);
                using (var brush = new SolidBrush(color))
                using (var format = new StringFormat(StringFormat.GenericTypographic))
                {
                    format.Alignment = StringAlignment.Center;
                    format.LineAlignment = StringAlignment.Center;
                    format.FormatFlags |= StringFormatFlags.NoWrap;
                    g.DrawString(text, font, brush, 0f, 0f, format);
                }
            }
            finally
            {
                g.Restore(state);
            }
        }

        private void PaintCenter(Graphics g, SunLayout l, FluentPalette p, float s, SunNode hovered)
        {
            float inner = l.InnerRadius;
            if (inner < 10f * s)
            {
                return;
            }

            string primary = !string.IsNullOrEmpty(_centerText)
                ? _centerText
                : (hovered != null ? hovered.Label : string.Empty);
            if (primary.Length == 0)
            {
                return;
            }

            string secondary = hovered != null && string.IsNullOrEmpty(_centerText) ? CompactNumber(hovered.Value) : string.Empty;
            float diameter = inner * 2f - 8f * s;
            if (diameter <= 8f)
            {
                return;
            }

            Font font = hovered != null ? FluentTypography.BodyStrong : FluentTypography.Caption;
            string fit = FitText(g, primary, font, diameter);
            if (fit.Length == 0)
            {
                return;
            }

            Size sz = Measure(g, fit, font);
            bool hasSecondary = secondary.Length > 0;
            Size sz2 = hasSecondary ? Measure(g, secondary, FluentTypography.Caption) : Size.Empty;
            float total = sz.Height + (hasSecondary ? sz2.Height : 0f);
            float top = l.Center.Y - total / 2f;
            FluentGraphics.DrawText(g, fit, font, p.TextFillPrimary,
                new Point((int)Math.Round(l.Center.X - sz.Width / 2f), (int)Math.Round(top)));
            if (hasSecondary)
            {
                string fit2 = FitText(g, secondary, FluentTypography.Caption, diameter);
                Size s2 = Measure(g, fit2, FluentTypography.Caption);
                FluentGraphics.DrawText(g, fit2, FluentTypography.Caption, p.ChartAxisText,
                    new Point((int)Math.Round(l.Center.X - s2.Width / 2f), (int)Math.Round(top + sz.Height)));
            }
        }

        // ---------------------------------------------------------------- hit, tooltip, summary

        internal override ChartHit HitTestCore(PointF point, ChartLayout layout)
        {
            var l = layout as SunLayout;
            if (l == null || l.Nodes.Count == 0)
            {
                return new ChartHit();
            }

            float dx = point.X - l.Center.X;
            float dy = point.Y - l.Center.Y;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (dist < l.InnerRadius - 2f * l.Scale || dist > l.Radius + 2f * l.Scale)
            {
                return new ChartHit();
            }

            double deg = Math.Atan2(dy, dx) * 180d / Math.PI;
            double rel = deg - _startAngle;
            while (rel < 0d)
            {
                rel += 360d;
            }

            while (rel >= 360d)
            {
                rel -= 360d;
            }

            for (int i = l.Nodes.Count - 1; i >= 0; i--)
            {
                SunNode node = l.Nodes[i];
                if (dist < node.InnerR - 1f || dist > node.OuterR + 1f)
                {
                    continue;
                }

                if (rel >= node.StartRel - 1e-9 && rel <= node.StartRel + node.SpanAngle + 1e-9)
                {
                    return new ChartHit { SeriesIndex = 0, PointIndex = node.Id, SlotIndex = node.Id, NodeId = node.Id };
                }
            }

            return new ChartHit();
        }

        internal override int SelectionSlotCount(ChartLayout layout)
        {
            var l = layout as SunLayout;
            return l == null ? 0 : l.Nodes.Count;
        }

        internal override ChartHit HitForSlot(ChartLayout layout, int slot)
        {
            var l = layout as SunLayout;
            if (l == null || slot < 0 || slot >= l.Nodes.Count)
            {
                return new ChartHit();
            }

            return new ChartHit { SeriesIndex = 0, PointIndex = slot, SlotIndex = slot, NodeId = slot };
        }

        internal override void ToggleLegendItem(int index, ChartLayout layout)
        {
            var l = layout as SunLayout;
            if (l == null || index < 0 || index >= l.LegendItems.Count || !l.LegendItems[index].Interactive)
            {
                return;
            }

            bool visible = _hiddenTop.Contains(index);
            if (visible)
            {
                _hiddenTop.Remove(index);
            }
            else
            {
                _hiddenTop.Add(index);
            }

            RaiseSeriesVisibility(index, l.LegendItems[index].Text, visible);
            InvalidateChart();
        }

        internal override FluentChartPointEventArgs DescribeHit(ChartHit hit, ChartLayout layout)
        {
            FluentChartPointEventArgs args = base.DescribeHit(hit, layout);
            var l = layout as SunLayout;
            SunNode node = NodeAt(l, hit);
            if (node == null)
            {
                return args;
            }

            args.SeriesName = Localized("旭日图", "Sunburst");
            args.X = node.Level;
            args.Y = node.Value;
            args.Label = node.Path;
            return args;
        }

        private static SunNode NodeAt(SunLayout l, ChartHit hit)
        {
            if (l == null || hit == null || hit.NodeId < 0 || hit.NodeId >= l.Nodes.Count)
            {
                return null;
            }

            return l.Nodes[hit.NodeId];
        }

        internal override List<ChartToolTipLine> BuildToolTip(ChartHit hit, ChartLayout layout)
        {
            var l = layout as SunLayout;
            SunNode node = NodeAt(l, hit);
            if (node == null)
            {
                return null;
            }

            double parentValue;
            if (node.ParentId >= 0 && node.ParentId < l.Nodes.Count)
            {
                parentValue = l.Nodes[node.ParentId].Value;
            }
            else
            {
                parentValue = l.RootValue;
            }

            double pct = parentValue > 0d ? node.Value / parentValue * 100d : 0d;
            var lines = new List<ChartToolTipLine>();
            lines.Add(new ChartToolTipLine(node.Path, true));
            lines.Add(new ChartToolTipLine(node.Color, node.Label + " = " + CompactNumber(node.Value) + " (" + pct.ToString("0.#", CultureInfo.InvariantCulture) + "%)"));
            if (node.Level > 1 && l.RootValue > 0d)
            {
                double totalPct = node.Value / l.RootValue * 100d;
                lines.Add(new ChartToolTipLine(Localized("占总量 ", "Of total ") + totalPct.ToString("0.#", CultureInfo.InvariantCulture) + "%"));
            }

            return lines;
        }

        /// <summary>One-line spoken summary: top-level count with the largest and smallest leaf.</summary>
        public override string GetAccessibleSummary()
        {
            if (_root == null)
            {
                return SummarizeSeries(0, 0, string.Empty, double.NaN, string.Empty, double.NaN);
            }

            int points = 0;
            double maxValue = double.NaN;
            double minValue = double.NaN;
            string maxLabel = string.Empty;
            string minLabel = string.Empty;
            int topVisible = 0;
            for (int i = 0; i < _root.Children.Count && topVisible < FluentChartLimits.MaxTreeNodes; i++)
            {
                if (_hiddenTop.Contains(i))
                {
                    continue;
                }

                FluentChartHierarchyNode child = _root.Children[i];
                double v = EffectiveValue(child, new[] { FluentChartLimits.MaxTreeNodes });
                if (!(v > 0d))
                {
                    continue;
                }

                topVisible++;
                WalkLeaves(child, 2, NodeLabel(child, i + 1), ref points, ref maxValue, ref maxLabel, ref minValue, ref minLabel, new[] { FluentChartLimits.MaxTreeNodes });
            }

            return SummarizeSeries(topVisible, points, maxLabel, maxValue, minLabel, minValue);
        }

        private static void WalkLeaves(FluentChartHierarchyNode node, int level, string path, ref int points, ref double maxValue, ref string maxLabel,
            ref double minValue, ref string minLabel, int[] budget)
        {
            if (node == null || budget[0] <= 0)
            {
                return;
            }

            budget[0]--;
            bool hasChild = false;
            if (node.Children.Count > 0 && level < 32)
            {
                for (int i = 0; i < node.Children.Count; i++)
                {
                    FluentChartHierarchyNode child = node.Children[i];
                    if (child == null)
                    {
                        continue;
                    }

                    double cv = EffectiveValue(child, new[] { FluentChartLimits.MaxTreeNodes });
                    if (!(cv > 0d))
                    {
                        continue;
                    }

                    hasChild = true;
                    WalkLeaves(child, level + 1, path + " \u203a " + NodeLabel(child, i + 1), ref points, ref maxValue, ref maxLabel, ref minValue, ref minLabel, budget);
                }
            }

            if (hasChild)
            {
                return;
            }

            double v = EffectiveValue(node, new[] { FluentChartLimits.MaxTreeNodes });
            if (!(v > 0d))
            {
                return;
            }

            points++;
            if (double.IsNaN(maxValue) || v > maxValue)
            {
                maxValue = v;
                maxLabel = path;
            }

            if (double.IsNaN(minValue) || v < minValue)
            {
                minValue = v;
                minLabel = path;
            }
        }

        internal void ApplyDemoData()
        {
            string rootLabel = Localized("组织", "Organization");
            var root = new FluentChartHierarchyNode { Label = rootLabel };
            string[] groups = IsChineseUi ? new[] { "研发", "市场", "运营" } : new[] { "Engineering", "Marketing", "Operations" };
            string[][] leaves = IsChineseUi
                ? new[] { new[] { "平台", "应用", "测试" }, new[] { "品牌", "增长" }, new[] { "客服", "内容", "活动" } }
                : new[] { new[] { "Platform", "Apps", "QA" }, new[] { "Brand", "Growth" }, new[] { "Support", "Content", "Events" } };
            double[][] values = new[]
            {
                new[] { 34d, 22d, 12d },
                new[] { 18d, 14d },
                new[] { 12d, 9d, 7d }
            };

            for (int g = 0; g < groups.Length; g++)
            {
                var group = new FluentChartHierarchyNode { Label = groups[g] };
                for (int k = 0; k < leaves[g].Length; k++)
                {
                    group.Children.Add(new FluentChartHierarchyNode(leaves[g][k], values[g][k]));
                }

                root.Children.Add(group);
            }

            CenterText = string.Empty;
            Root = root;
            RefreshData();
        }
    }
}

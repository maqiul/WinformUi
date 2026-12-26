using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Globalization;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>
    /// Squarified treemap over the shared hierarchy model: the first Depth layers become nested
    /// tiles, leaves are tinted by value, parents use a darker shade of the same hue, tiles smaller
    /// than 48x24 DIP drop their labels in Auto mode, and an optional breadcrumb shows the hovered path.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PointClicked")]
    [DefaultProperty("Root")]
    [Description("Squarified treemap over a hierarchy with value-tinted leaves and optional breadcrumb.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentChartControlDesigner))]
    public class FluentTreeMapChart : FluentChartBase
    {
        private FluentChartHierarchyNode _root;
        private double _nodeGap = 2d;
        private double _cornerRadius = 3d;
        private int _depth = 2;
        private FluentChartColorRamp _colorRamp = FluentChartColorRamp.SequentialLight;
        private Color[] _customRamp = new Color[0];
        private bool _leafTint = true;
        private FluentChartLabelMode _labelMode = FluentChartLabelMode.Auto;
        private double _breadcrumbHeight;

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

        /// <summary>Gap between neighbouring tiles in DIP, 0..16.</summary>
        [Category("Fluent")]
        [DefaultValue(2d)]
        [Description("Gap between neighbouring tiles in DIP, 0..16.")]
        public double NodeGap
        {
            get { return _nodeGap; }
            set
            {
                double wanted = ChartMath.Coerce(value, 2d, 0d, 16d);
                if (Math.Abs(_nodeGap - wanted) < 1e-12)
                {
                    return;
                }

                _nodeGap = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Corner radius of tiles in DIP, 0..16.</summary>
        [Category("Fluent")]
        [DefaultValue(3d)]
        [Description("Corner radius of tiles in DIP, 0..16.")]
        public double CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                double wanted = ChartMath.Coerce(value, 3d, 0d, 16d);
                if (Math.Abs(_cornerRadius - wanted) < 1e-12)
                {
                    return;
                }

                _cornerRadius = wanted;
                InvalidateChart();
            }
        }

        /// <summary>How many layers become tiles, 1..4; deeper nodes fold into their parent value and colour.</summary>
        [Category("Fluent")]
        [DefaultValue(2)]
        [Description("How many layers become tiles, 1..4; deeper nodes fold into their parent value and colour.")]
        public int Depth
        {
            get { return _depth; }
            set
            {
                int wanted = ChartMath.CoerceInt(value, 1, 4);
                if (_depth == wanted)
                {
                    return;
                }

                _depth = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Colour ramp for leaf tints; Custom reads CustomRamp.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartColorRamp.SequentialLight)]
        [Description("Colour ramp for leaf tints; Custom reads CustomRamp.")]
        public FluentChartColorRamp ColorRamp
        {
            get { return _colorRamp; }
            set
            {
                if (_colorRamp == value)
                {
                    return;
                }

                _colorRamp = value;
                InvalidateChart();
            }
        }

        /// <summary>Stops of the custom ramp, at least two; used when ColorRamp is Custom.</summary>
        [Category("Fluent")]
        [Description("Stops of the custom ramp, at least two; used when ColorRamp is Custom.")]
        public Color[] CustomRamp
        {
            get { return _customRamp; }
            set
            {
                _customRamp = value ?? new Color[0];
                InvalidateChart();
            }
        }

        /// <summary>True once a custom ramp was supplied.</summary>
        public bool ShouldSerializeCustomRamp()
        {
            return _customRamp != null && _customRamp.Length > 0;
        }

        /// <summary>Leaves take ramp colours by value; parents reuse the hue darkened.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Leaves take ramp colours by value; parents reuse the hue darkened.")]
        public bool LeafTint
        {
            get { return _leafTint; }
            set
            {
                if (_leafTint == value)
                {
                    return;
                }

                _leafTint = value;
                InvalidateChart();
            }
        }

        /// <summary>Label placement; Auto hides labels on tiles smaller than 48x24 DIP.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartLabelMode.Auto)]
        [Description("Label placement; Auto hides labels on tiles smaller than 48x24 DIP.")]
        public FluentChartLabelMode LabelMode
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

        /// <summary>Height of the read-only breadcrumb strip above the tiles in DIP; 0 hides it, 0..200.</summary>
        [Category("Fluent")]
        [DefaultValue(0d)]
        [Description("Height of the read-only breadcrumb strip above the tiles in DIP; 0 hides it, 0..200.")]
        public double BreadcrumbHeight
        {
            get { return _breadcrumbHeight; }
            set
            {
                double wanted = ChartMath.Coerce(value, 0d, 0d, 200d);
                if (Math.Abs(_breadcrumbHeight - wanted) < 1e-12)
                {
                    return;
                }

                _breadcrumbHeight = wanted;
                InvalidateChart();
            }
        }

        internal override int LegendItemCountDefault
        {
            get { return 0; }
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

        private sealed class TreeTile
        {
            public FluentChartHierarchyNode Node;
            public int Id;
            public int Level;
            public string Label;
            public string Path;
            public double Value;
            public RectangleF Rect;
            public RectangleF PaintRect;
            public Color Color;
            public bool Leaf;
            public bool HasChildren;
            public float Header;
        }

        private sealed class TreeLayout : ChartLayout
        {
            public List<TreeTile> Tiles = new List<TreeTile>();
            public RectangleF BreadcrumbRect;
            public FluentChartHierarchyNode Root;
        }

        private sealed class SquarifyItem
        {
            public TreeTile Tile;
            public double Value;
            public string Label;
            public int Order;
            public float Area;
            public RectangleF Rect;
        }

        private static double EffectiveValue(FluentChartHierarchyNode node, int[] budget)
        {
            if (node == null || budget[0] <= 0)
            {
                return 0d;
            }

            budget[0]--;
            double sum = 0d;
            bool anyChild = false;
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
                    anyChild = true;
                }
            }

            if (anyChild && sum > 0d)
            {
                return sum;
            }

            return ChartMath.IsFinite(node.Value) && node.Value > 0d ? node.Value : 0d;
        }

        private static string NodeLabel(FluentChartHierarchyNode node, int fallback)
        {
            return node != null && !string.IsNullOrEmpty(node.Label) ? node.Label : "#" + fallback.ToString(CultureInfo.CurrentCulture);
        }

        internal override ChartLayout BuildLayout(Graphics g, float width, float height, float scale)
        {
            var l = new TreeLayout { Width = width, Height = height, Scale = scale, Root = _root };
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

            string rootLabel = !string.IsNullOrEmpty(_root.Label) ? _root.Label : Localized("全部", "All");
            RectangleF area = l.Content;
            if (_breadcrumbHeight > 0d)
            {
                float bh = Math.Min(area.Height * 0.4f, (float)_breadcrumbHeight * scale);
                l.BreadcrumbRect = new RectangleF(area.X, area.Y, area.Width, bh);
                area = new RectangleF(area.X, area.Y + bh + 2f * scale, area.Width, Math.Max(1f, area.Height - bh - 2f * scale));
            }

            int[] budget = new[] { FluentChartLimits.MaxTreeNodes };
            var items = new List<SquarifyItem>();
            double total = 0d;
            for (int i = 0; i < _root.Children.Count && items.Count < FluentChartLimits.MaxTreeNodes; i++)
            {
                FluentChartHierarchyNode child = _root.Children[i];
                double v = EffectiveValue(child, budget);
                if (!(v > 0d))
                {
                    continue;
                }

                var tile = new TreeTile
                {
                    Node = child,
                    Level = 1,
                    Label = NodeLabel(child, i + 1),
                    Path = rootLabel + " \u203a " + NodeLabel(child, i + 1),
                    Value = v
                };
                items.Add(new SquarifyItem { Tile = tile, Value = v, Label = tile.Label, Order = i });
                total += v;
            }

            if (items.Count == 0 || total <= 0d)
            {
                l.Empty = true;
                return l;
            }

            float headerH = Measure(g, "0", FluentTypography.Caption).Height + 2f * scale;
            LayoutLevel(l, items, area, rootLabel, scale, headerH, budget);
            if (l.Tiles.Count == 0)
            {
                l.Empty = true;
                return l;
            }

            double minValue = double.PositiveInfinity;
            double maxValue = double.NegativeInfinity;
            for (int i = 0; i < l.Tiles.Count; i++)
            {
                if (l.Tiles[i].Leaf)
                {
                    if (l.Tiles[i].Value < minValue)
                    {
                        minValue = l.Tiles[i].Value;
                    }

                    if (l.Tiles[i].Value > maxValue)
                    {
                        maxValue = l.Tiles[i].Value;
                    }
                }
            }

            if (double.IsInfinity(minValue) || double.IsInfinity(maxValue))
            {
                minValue = 0d;
                maxValue = 1d;
            }

            Color[] stops = RampStops(_colorRamp, _customRamp);
            Color surface = EffectiveSurface();
            int leafOrdinal = 0;
            for (int i = 0; i < l.Tiles.Count; i++)
            {
                TreeTile tile = l.Tiles[i];
                float inset = (float)_nodeGap * scale / 2f;
                RectangleF painted = tile.Rect;
                painted.Inflate(-inset, -inset);
                if (painted.Width < 1f)
                {
                    painted.Width = 1f;
                }

                if (painted.Height < 1f)
                {
                    painted.Height = 1f;
                }

                tile.PaintRect = painted;
                Color baseColor;
                if (tile.Node != null && !tile.Node.Color.IsEmpty)
                {
                    baseColor = tile.Node.Color;
                }
                else if (tile.Leaf && _leafTint)
                {
                    double span = maxValue - minValue;
                    double t = span <= 1e-12 ? 0.5d : (tile.Value - minValue) / span;
                    baseColor = ChartMath.RampColor(stops, t);
                }
                else
                {
                    baseColor = SeriesColor(leafOrdinal);
                }

                if (tile.Leaf)
                {
                    leafOrdinal++;
                    tile.Color = AccentColor.Blend(baseColor, surface);
                }
                else
                {
                    tile.Color = AccentColor.Blend(Darken(baseColor, 0.78d), surface);
                }
            }

            return l;
        }

        private void LayoutLevel(TreeLayout l, List<SquarifyItem> items, RectangleF area, string parentPath, float scale, float headerH, int[] budget)
        {
            if (items.Count == 0 || area.Width <= 0f || area.Height <= 0f)
            {
                return;
            }

            items.Sort(delegate (SquarifyItem a, SquarifyItem b)
            {
                int cmp = b.Value.CompareTo(a.Value);
                if (cmp != 0)
                {
                    return cmp;
                }

                cmp = string.CompareOrdinal(a.Label ?? string.Empty, b.Label ?? string.Empty);
                return cmp != 0 ? cmp : a.Order.CompareTo(b.Order);
            });

            double sum = 0d;
            for (int i = 0; i < items.Count; i++)
            {
                sum += items[i].Value;
            }

            if (sum <= 0d)
            {
                return;
            }

            double scaleArea = (double)area.Width * area.Height / sum;
            for (int i = 0; i < items.Count; i++)
            {
                items[i].Area = (float)(items[i].Value * scaleArea);
            }

            Squarify(items, area);

            var nextLevel = new List<KeyValuePair<TreeTile, List<SquarifyItem>>>();
            int id = l.Tiles.Count;
            for (int i = 0; i < items.Count; i++)
            {
                TreeTile tile = items[i].Tile;
                tile.Id = id++;
                tile.Rect = items[i].Rect;
                l.Tiles.Add(tile);
                bool hasVisibleChildren = tile.Level < _depth && tile.Node != null && tile.Node.Children.Count > 0;
                tile.HasChildren = hasVisibleChildren;
                var children = new List<SquarifyItem>();
                if (hasVisibleChildren)
                {
                    RectangleF inner = ChildArea(tile, scale, headerH);
                    if (inner.Width > 2f && inner.Height > 2f)
                    {
                        for (int c = 0; c < tile.Node.Children.Count && children.Count < FluentChartLimits.MaxTreeNodes; c++)
                        {
                            FluentChartHierarchyNode child = tile.Node.Children[c];
                            double v = EffectiveValue(child, budget);
                            if (!(v > 0d))
                            {
                                continue;
                            }

                            string label = NodeLabel(child, c + 1);
                            var childTile = new TreeTile
                            {
                                Node = child,
                                Level = tile.Level + 1,
                                Label = label,
                                Path = tile.Path + " \u203a " + label,
                                Value = v
                            };
                            children.Add(new SquarifyItem { Tile = childTile, Value = v, Label = label, Order = c });
                        }
                    }
                }

                if (children.Count > 0)
                {
                    nextLevel.Add(new KeyValuePair<TreeTile, List<SquarifyItem>>(tile, children));
                }
                else
                {
                    tile.Leaf = true;
                }
            }

            // deeper nodes fold into the tile's value and colour
            for (int i = 0; i < items.Count; i++)
            {
                TreeTile tile = items[i].Tile;
                if (!tile.HasChildren)
                {
                    tile.Leaf = true;
                }
            }

            for (int i = 0; i < nextLevel.Count; i++)
            {
                TreeTile parent = nextLevel[i].Key;
                RectangleF inner = ChildArea(parent, scale, headerH);
                if (inner.Width <= 2f || inner.Height <= 2f)
                {
                    for (int c = 0; c < nextLevel[i].Value.Count; c++)
                    {
                        TreeTile child = nextLevel[i].Value[c].Tile;
                        child.Rect = parent.Rect;
                        child.HasChildren = false;
                        child.Leaf = true;
                        child.Id = l.Tiles.Count;
                        l.Tiles.Add(child);
                    }

                    continue;
                }

                LayoutLevel(l, nextLevel[i].Value, inner, parent.Path, scale, headerH, budget);
            }
        }

        private RectangleF ChildArea(TreeTile tile, float scale, float headerH)
        {
            float inset = (float)_nodeGap * scale;
            RectangleF inner = tile.Rect;
            inner.Inflate(-inset, -inset);
            if (inner.Width <= 2f || inner.Height <= 2f)
            {
                return inner;
            }

            tile.Header = headerH < inner.Height - 8f * scale ? headerH : 0f;
            return new RectangleF(inner.X, inner.Y + tile.Header, inner.Width, Math.Max(0f, inner.Height - tile.Header));
        }

        private static void Squarify(List<SquarifyItem> items, RectangleF area)
        {
            float x = area.X;
            float y = area.Y;
            float w = area.Width;
            float h = area.Height;
            var row = new List<SquarifyItem>();
            int index = 0;
            while (index < items.Count)
            {
                SquarifyItem next = items[index];
                if (row.Count == 0)
                {
                    row.Add(next);
                    index++;
                    continue;
                }

                float side = Math.Min(w, h);
                float currentWorst = Worst(row, side);
                row.Add(next);
                float withNext = Worst(row, side);
                if (withNext <= currentWorst + 1e-6f)
                {
                    index++;
                    continue;
                }

                row.RemoveAt(row.Count - 1);
                LayoutRow(row, ref x, ref y, ref w, ref h);
                row.Clear();
            }

            if (row.Count > 0)
            {
                LayoutRow(row, ref x, ref y, ref w, ref h);
            }
        }

        private static float Worst(List<SquarifyItem> row, float side)
        {
            if (row.Count == 0 || side <= 0f)
            {
                return float.MaxValue;
            }

            float sum = 0f;
            float max = 0f;
            float min = float.MaxValue;
            for (int i = 0; i < row.Count; i++)
            {
                float a = row[i].Area;
                sum += a;
                if (a > max)
                {
                    max = a;
                }

                if (a < min)
                {
                    min = a;
                }
            }

            if (sum <= 0f || min <= 0f)
            {
                return float.MaxValue;
            }

            float s2 = side * side;
            return Math.Max(s2 * max / (sum * sum), (sum * sum) / (s2 * min));
        }

        private static void LayoutRow(List<SquarifyItem> row, ref float x, ref float y, ref float w, ref float h)
        {
            float sum = 0f;
            for (int i = 0; i < row.Count; i++)
            {
                sum += row[i].Area;
            }

            if (sum <= 0f || w <= 0f || h <= 0f)
            {
                return;
            }

            if (w >= h)
            {
                float rowW = Math.Min(w, sum / h);
                float cy = y;
                for (int i = 0; i < row.Count; i++)
                {
                    float ih = rowW > 0f ? row[i].Area / rowW : 0f;
                    if (i == row.Count - 1)
                    {
                        ih = Math.Max(0f, y + h - cy);
                    }

                    row[i].Rect = new RectangleF(x, cy, rowW, ih);
                    cy += ih;
                }

                x += rowW;
                w = Math.Max(0f, w - rowW);
            }
            else
            {
                float rowH = Math.Min(h, sum / w);
                float cx = x;
                for (int i = 0; i < row.Count; i++)
                {
                    float iw = rowH > 0f ? row[i].Area / rowH : 0f;
                    if (i == row.Count - 1)
                    {
                        iw = Math.Max(0f, x + w - cx);
                    }

                    row[i].Rect = new RectangleF(cx, y, iw, rowH);
                    cx += iw;
                }

                y += rowH;
                h = Math.Max(0f, h - rowH);
            }
        }

        private static Color Darken(Color color, double factor)
        {
            int r = (int)Math.Round(color.R * factor);
            int g = (int)Math.Round(color.G * factor);
            int b = (int)Math.Round(color.B * factor);
            return Color.FromArgb(255, Math.Max(0, Math.Min(255, r)), Math.Max(0, Math.Min(255, g)), Math.Max(0, Math.Min(255, b)));
        }

        // ---------------------------------------------------------------- paint

        internal override void PaintChart(Graphics g, ChartLayout layout, float progress)
        {
            var l = (TreeLayout)layout;
            FluentPalette p = Palette;
            float s = l.Scale;
            float t = ChartMath.ClampF(progress, 0f, 1f);
            ChartHit active = ActiveHit;
            int hover = active != null && !active.IsEmpty ? active.NodeId : -1;
            TreeTile hovered = null;
            for (int i = 0; i < l.Tiles.Count; i++)
            {
                TreeTile tile = l.Tiles[i];
                RectangleF r = Shrink(tile.PaintRect, t);
                using (var brush = new SolidBrush(tile.Color))
                {
                    float radius = Math.Min((float)_cornerRadius * s, Math.Min(r.Width, r.Height) / 2f);
                    FluentGraphics.FillRoundedRect(g, brush, r, radius);
                }

                if (tile.Id == hover)
                {
                    hovered = tile;
                    if (ShowHoverVisual)
                    {
                        using (var pen = new Pen(p.TextFillPrimary, Math.Max(1f, 1.5f * s)))
                        {
                            g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
                        }
                    }
                }
            }

            if (t >= 0.999f)
            {
                PaintLabels(g, l, p, s, hover);
                if (_breadcrumbHeight > 0d)
                {
                    string text = hovered != null ? hovered.Path : (!string.IsNullOrEmpty(_root.Label) ? _root.Label : Localized("全部", "All"));
                    Font font = FluentTypography.Caption;
                    string fit = FitText(g, text, font, l.BreadcrumbRect.Width - 4f * s);
                    Size sz = Measure(g, fit, font);
                    float ty = l.BreadcrumbRect.Y + Math.Max(0f, (l.BreadcrumbRect.Height - sz.Height) / 2f);
                    FluentGraphics.DrawText(g, fit, font, p.TextFillSecondary, new Point((int)Math.Round(l.BreadcrumbRect.X + 2f * s), (int)Math.Round(ty)));
                }
            }
        }

        private static RectangleF Shrink(RectangleF rect, float t)
        {
            if (t >= 0.999f)
            {
                return rect;
            }

            float w = rect.Width * t;
            float h = rect.Height * t;
            return new RectangleF(rect.X + (rect.Width - w) / 2f, rect.Y + (rect.Height - h) / 2f, w, h);
        }

        private void PaintLabels(Graphics g, TreeLayout l, FluentPalette p, float scale, int hover)
        {
            if (_labelMode == FluentChartLabelMode.None)
            {
                return;
            }

            Font font = FluentTypography.Caption;
            float minW = 48f * scale;
            float minH = 24f * scale;
            for (int i = 0; i < l.Tiles.Count; i++)
            {
                TreeTile tile = l.Tiles[i];
                RectangleF r = tile.PaintRect;
                if (_labelMode == FluentChartLabelMode.Auto && (r.Width < minW || r.Height < minH))
                {
                    continue;
                }

                string text = tile.Label;
                if (_labelMode == FluentChartLabelMode.Outside)
                {
                    Size full = Measure(g, text, font);
                    float lx = tile.Rect.Right + 4f * scale;
                    float ly = tile.Rect.Y;
                    if (lx + full.Width <= l.Width)
                    {
                        FluentGraphics.DrawText(g, text, font, p.TextFillPrimary, new Point((int)Math.Round(lx), (int)Math.Round(ly)));
                        continue;
                    }
                }

                string fit = FitText(g, text, font, r.Width - 4f * scale);
                if (fit.Length == 0)
                {
                    continue;
                }

                Size sz = Measure(g, fit, font);
                if (sz.Width > r.Width - 2f * scale || sz.Height > r.Height - 2f * scale)
                {
                    continue;
                }

                Color ink = ChartMath.InkFor(p, tile.Color);
                if (tile.HasChildren && tile.Header > 0.5f)
                {
                    Size full = Measure(g, text, font);
                    float inset = (float)_nodeGap * scale;
                    float avail = r.Width - 2f * inset - 4f * scale;
                    if (full.Width > avail || full.Height > tile.Header)
                    {
                        continue;
                    }

                    float hx = tile.Rect.X + inset + 3f * scale;
                    float hy = tile.Rect.Y + inset + (tile.Header - full.Height) / 2f;
                    FluentGraphics.DrawText(g, text, font, ink, new Point((int)Math.Round(hx), (int)Math.Round(hy)));
                    continue;
                }

                float tx = r.X + (r.Width - sz.Width) / 2f;
                float ty = r.Y + (r.Height - sz.Height) / 2f;
                FluentGraphics.DrawText(g, fit, font, ink, new Point((int)Math.Round(tx), (int)Math.Round(ty)));
            }
        }

        // ---------------------------------------------------------------- hit, tooltip, summary

        internal override ChartHit HitTestCore(PointF point, ChartLayout layout)
        {
            var l = layout as TreeLayout;
            if (l == null || l.Tiles.Count == 0)
            {
                return new ChartHit();
            }

            TreeTile best = null;
            for (int i = 0; i < l.Tiles.Count; i++)
            {
                TreeTile tile = l.Tiles[i];
                if (!tile.Rect.Contains(point))
                {
                    continue;
                }

                if (best == null || tile.Level > best.Level || (tile.Level == best.Level && tile.Leaf && !best.Leaf))
                {
                    best = tile;
                }
            }

            if (best == null)
            {
                return new ChartHit();
            }

            return new ChartHit { SeriesIndex = 0, PointIndex = best.Id, SlotIndex = best.Id, NodeId = best.Id };
        }

        internal override int SelectionSlotCount(ChartLayout layout)
        {
            var l = layout as TreeLayout;
            if (l == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < l.Tiles.Count; i++)
            {
                if (l.Tiles[i].Leaf)
                {
                    count++;
                }
            }

            return count;
        }

        internal override ChartHit HitForSlot(ChartLayout layout, int slot)
        {
            var l = layout as TreeLayout;
            if (l == null || slot < 0)
            {
                return new ChartHit();
            }

            int seen = -1;
            for (int i = 0; i < l.Tiles.Count; i++)
            {
                if (!l.Tiles[i].Leaf)
                {
                    continue;
                }

                seen++;
                if (seen == slot)
                {
                    return new ChartHit { SeriesIndex = 0, PointIndex = i, SlotIndex = i, NodeId = i };
                }
            }

            return new ChartHit();
        }

        private TreeTile TileAt(TreeLayout l, int id)
        {
            if (l == null || id < 0 || id >= l.Tiles.Count)
            {
                return null;
            }

            return l.Tiles[id];
        }

        internal override FluentChartPointEventArgs DescribeHit(ChartHit hit, ChartLayout layout)
        {
            FluentChartPointEventArgs args = base.DescribeHit(hit, layout);
            var l = layout as TreeLayout;
            TreeTile tile = l != null && hit != null ? TileAt(l, hit.NodeId) : null;
            if (tile == null)
            {
                return args;
            }

            args.SeriesName = Localized("矩形树图", "Treemap");
            args.X = tile.Level;
            args.Y = tile.Value;
            args.Label = tile.Path;
            return args;
        }

        internal override List<ChartToolTipLine> BuildToolTip(ChartHit hit, ChartLayout layout)
        {
            var l = layout as TreeLayout;
            TreeTile tile = l != null && hit != null ? TileAt(l, hit.NodeId) : null;
            if (tile == null)
            {
                return null;
            }

            var lines = new List<ChartToolTipLine>();
            lines.Add(new ChartToolTipLine(tile.Path, true));
            lines.Add(new ChartToolTipLine(tile.Color, Localized("值 = ", "Value = ") + CompactNumber(tile.Value)));
            return lines;
        }

        /// <summary>One-line spoken summary: leaf count with the largest and smallest leaves.</summary>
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
            WalkLeaves(_root, 1, _root.Label ?? string.Empty, ref points, ref maxValue, ref maxLabel, ref minValue, ref minLabel, new[] { FluentChartLimits.MaxTreeNodes });
            return SummarizeSeries(points > 0 ? 1 : 0, points, maxLabel, maxValue, minLabel, minValue);
        }

        private void WalkLeaves(FluentChartHierarchyNode node, int level, string path, ref int points, ref double maxValue, ref string maxLabel,
            ref double minValue, ref string minLabel, int[] budget)
        {
            if (node == null || budget[0] <= 0)
            {
                return;
            }

            budget[0]--;
            bool hasChild = false;
            if (level <= _depth && node.Children.Count > 0)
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
                    string label = NodeLabel(child, i + 1);
                    string childPath = level == 1 && string.IsNullOrEmpty(path) ? label : path + " \u203a " + label;
                    WalkLeaves(child, level + 1, childPath, ref points, ref maxValue, ref maxLabel, ref minValue, ref minLabel, budget);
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
            string rootLabel = Localized("产品线", "Product Line");
            var root = new FluentChartHierarchyNode { Label = rootLabel };
            string g1 = Localized("硬件", "Hardware");
            string g2 = Localized("软件", "Software");
            var groups = new List<KeyValuePair<string, double[]>>
            {
                new KeyValuePair<string, double[]>(g1, new[] { 42d, 28d, 18d }),
                new KeyValuePair<string, double[]>(g2, new[] { 36d, 30d, 12d })
            };
            string[] leafNames = IsChineseUi
                ? new[] { "服务器", "终端", "配件", "桌面套件", "云服务", "插件" }
                : new[] { "Servers", "Devices", "Parts", "Desktop", "Cloud", "Add-ons" };
            int li = 0;
            for (int g = 0; g < groups.Count; g++)
            {
                var group = new FluentChartHierarchyNode { Label = groups[g].Key };
                for (int k = 0; k < groups[g].Value.Length; k++)
                {
                    group.Children.Add(new FluentChartHierarchyNode(leafNames[li], groups[g].Value[k]));
                    li++;
                }

                root.Children.Add(group);
            }

            Depth = 2;
            Root = root;
            RefreshData();
        }
    }
}

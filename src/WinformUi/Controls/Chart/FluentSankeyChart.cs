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
    /// Sankey flow diagram: layers use longest incoming paths, bands are cubic beziers whose widths
    /// conserve flow at both ends, cycles and oversized graphs throw <see cref="InvalidOperationException"/>.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("PointClicked")]
    [DefaultProperty("Nodes")]
    [Description("Sankey flow diagram with longest-path layering, bezier bands and cycle detection.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentChartControlDesigner))]
    public class FluentSankeyChart : FluentChartBase
    {
        private readonly FluentChartSankeyNodeCollection _nodes = new FluentChartSankeyNodeCollection();
        private readonly FluentChartSankeyLinkCollection _links = new FluentChartSankeyLinkCollection();
        private double _nodeWidth = 12d;
        private double _nodeGap = 8d;
        private byte _linkOpacity = 110;
        private FluentChartSankeyOrient _orient = FluentChartSankeyOrient.LeftToRight;
        private FluentChartSankeySort _nodeSort = FluentChartSankeySort.Auto;
        private bool _showValues = true;

        /// <summary>Creates the chart and hooks both collections.</summary>
        public FluentSankeyChart()
        {
            _nodes.Changed += OnDataChanged;
            _links.Changed += OnDataChanged;
        }

        /// <summary>Nodes of the diagram.</summary>
        [Editor(typeof(WinformUi.Design.FluentChartSankeyNodeCollectionEditor), typeof(UITypeEditor))]
        [Category("Data")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Description("Nodes of the diagram.")]
        public FluentChartSankeyNodeCollection Nodes
        {
            get { return _nodes; }
        }

        /// <summary>Weighted links between nodes; Source and Target take a node name or index.</summary>
        [Editor(typeof(WinformUi.Design.FluentChartSankeyLinkCollectionEditor), typeof(UITypeEditor))]
        [Category("Data")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Description("Weighted links between nodes; Source and Target take a node name or index.")]
        public FluentChartSankeyLinkCollection Links
        {
            get { return _links; }
        }

        /// <summary>Node band thickness in DIP along the flow axis, 4..48.</summary>
        [Category("Fluent")]
        [DefaultValue(12d)]
        [Description("Node band thickness in DIP along the flow axis, 4..48.")]
        public double NodeWidth
        {
            get { return _nodeWidth; }
            set
            {
                double wanted = ChartMath.Coerce(value, 12d, 4d, 48d);
                if (Math.Abs(_nodeWidth - wanted) < 1e-12)
                {
                    return;
                }

                _nodeWidth = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Gap between nodes inside a layer in DIP, 0..48.</summary>
        [Category("Fluent")]
        [DefaultValue(8d)]
        [Description("Gap between nodes inside a layer in DIP, 0..48.")]
        public double NodeGap
        {
            get { return _nodeGap; }
            set
            {
                double wanted = ChartMath.Coerce(value, 8d, 0d, 48d);
                if (Math.Abs(_nodeGap - wanted) < 1e-12)
                {
                    return;
                }

                _nodeGap = wanted;
                InvalidateChart();
            }
        }

        /// <summary>Alpha of link bands, 0..255.</summary>
        [Category("Fluent")]
        [DefaultValue(typeof(byte), "110")]
        [Description("Alpha of link bands, 0..255.")]
        public byte LinkOpacity
        {
            get { return _linkOpacity; }
            set
            {
                if (_linkOpacity == value)
                {
                    return;
                }

                _linkOpacity = value;
                InvalidateChart();
            }
        }

        /// <summary>Flow direction.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartSankeyOrient.LeftToRight)]
        [Description("Flow direction.")]
        public FluentChartSankeyOrient Orient
        {
            get { return _orient; }
            set
            {
                if (_orient == value)
                {
                    return;
                }

                _orient = value;
                InvalidateChart();
            }
        }

        /// <summary>Node order inside a layer: Auto and Value sort by value descending, None keeps declaration order.</summary>
        [Category("Fluent")]
        [DefaultValue(FluentChartSankeySort.Auto)]
        [Description("Node order inside a layer: Auto and Value sort by value descending, None keeps declaration order.")]
        public FluentChartSankeySort NodeSort
        {
            get { return _nodeSort; }
            set
            {
                if (_nodeSort == value)
                {
                    return;
                }

                _nodeSort = value;
                InvalidateChart();
            }
        }

        /// <summary>Draw each node's in and out totals beside it.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Draw each node's in and out totals beside it.")]
        public bool ShowValues
        {
            get { return _showValues; }
            set
            {
                if (_showValues == value)
                {
                    return;
                }

                _showValues = value;
                InvalidateChart();
            }
        }

        internal override int LegendItemCountDefault
        {
            get { return 0; }
        }

        private void OnDataChanged(object sender, EventArgs e)
        {
            InvalidateChart();
        }

        // ---------------------------------------------------------------- analysis

        private sealed class SankeyEdge
        {
            public int Index;
            public int Source;
            public int Target;
            public double Value;
        }

        private sealed class SankeyNodeInfo
        {
            public int Id;
            public string Name;
            public string Label;
            public Color Color;
            public int Layer;
            public double In;
            public double Out;
            public double Value;
            public RectangleF Rect;
            public float CrossStart;
            public float CrossEnd;
            public float CrossSize;
            public float CrossCenter;
            public float FlowPos;
            public float LayerScale;
        }

        private sealed class SankeyLinkInfo
        {
            public int Index;
            public SankeyNodeInfo Source;
            public SankeyNodeInfo Target;
            public double Value;
            public float SourceWidth;
            public float TargetWidth;
            public float SourceStart;
            public float TargetStart;
            public PointF[] Polygon;
            public RectangleF Bounds;
            public Color Color;
        }

        private sealed class SankeyLayout : ChartLayout
        {
            public List<SankeyNodeInfo> Nodes = new List<SankeyNodeInfo>();
            public List<SankeyLinkInfo> Links = new List<SankeyLinkInfo>();
            public int LayerCount;
            public bool Vertical;
            public float NodeWidthPx;
            public float LabelBlockHeight;
            public float FlowBase;
            public float CrossBase;
            public float FlowExtent;
            public float CrossExtent;
            public float LeftGutter;
            public float RightGutter;
            public float TopPad;
            public float BottomPad;
            public float LeftPad;
        }

        private static int ResolveNode(FluentChartSankeyNodeCollection nodes, object key)
        {
            if (key == null)
            {
                return -1;
            }

            string name = key as string;
            if (name != null)
            {
                for (int i = 0; i < nodes.Count; i++)
                {
                    if (string.Equals(nodes[i].Name, name, StringComparison.Ordinal))
                    {
                        return i;
                    }
                }

                return -1;
            }

            int index;
            if (key is int)
            {
                index = (int)key;
            }
            else
            {
                try
                {
                    index = Convert.ToInt32(key, CultureInfo.InvariantCulture);
                }
                catch (Exception)
                {
                    return -1;
                }
            }

            return index >= 0 && index < nodes.Count ? index : -1;
        }

        private static List<SankeyEdge> ResolveEdges(FluentChartSankeyNodeCollection nodes, FluentChartSankeyLinkCollection links)
        {
            var edges = new List<SankeyEdge>();
            for (int i = 0; i < links.Count; i++)
            {
                FluentChartSankeyLink link = links[i];
                if (link == null || !ChartMath.IsFinite(link.Value) || link.Value <= 0d)
                {
                    continue;
                }

                int s = ResolveNode(nodes, link.Source);
                int t = ResolveNode(nodes, link.Target);
                if (s < 0 || t < 0)
                {
                    continue;
                }

                edges.Add(new SankeyEdge { Index = i, Source = s, Target = t, Value = link.Value });
            }

            return edges;
        }

        private static void ComputeLayers(int nodeCount, List<SankeyEdge> edges, out int[] layers, out int[] order)
        {
            var adjacency = new List<int>[nodeCount];
            var indegree = new int[nodeCount];
            for (int i = 0; i < nodeCount; i++)
            {
                adjacency[i] = new List<int>();
            }

            for (int i = 0; i < edges.Count; i++)
            {
                adjacency[edges[i].Source].Add(edges[i].Target);
                indegree[edges[i].Target]++;
            }

            var queue = new Queue<int>();
            for (int i = 0; i < nodeCount; i++)
            {
                if (indegree[i] == 0)
                {
                    queue.Enqueue(i);
                }
            }

            var topo = new List<int>(nodeCount);
            while (queue.Count > 0)
            {
                int u = queue.Dequeue();
                topo.Add(u);
                List<int> next = adjacency[u];
                for (int i = 0; i < next.Count; i++)
                {
                    int v = next[i];
                    indegree[v]--;
                    if (indegree[v] == 0)
                    {
                        queue.Enqueue(v);
                    }
                }
            }

            if (topo.Count < nodeCount)
            {
                throw new InvalidOperationException("FluentSankeyChart: a cycle was detected in Links; the diagram cannot be layered.");
            }

            layers = new int[nodeCount];
            for (int i = 0; i < topo.Count; i++)
            {
                int u = topo[i];
                List<int> next = adjacency[u];
                for (int k = 0; k < next.Count; k++)
                {
                    int v = next[k];
                    if (layers[u] + 1 > layers[v])
                    {
                        layers[v] = layers[u] + 1;
                    }
                }
            }

            order = topo.ToArray();
        }

        // ---------------------------------------------------------------- layout

        internal override ChartLayout BuildLayout(Graphics g, float width, float height, float scale)
        {
            var l = new SankeyLayout { Width = width, Height = height, Scale = scale, Vertical = _orient == FluentChartSankeyOrient.TopToBottom };
            l.Plot = l.Content;
            LayoutChrome(g, l, scale);
            l.Plot = l.Content;

            if (_nodes.Count > FluentChartLimits.MaxSankeyNodes || _links.Count > FluentChartLimits.MaxSankeyLinks)
            {
                throw new InvalidOperationException("FluentSankeyChart: Nodes exceed " + FluentChartLimits.MaxSankeyNodes.ToString(CultureInfo.InvariantCulture)
                    + " or Links exceed " + FluentChartLimits.MaxSankeyLinks.ToString(CultureInfo.InvariantCulture) + ".");
            }

            if (_nodes.Count == 0)
            {
                l.Empty = true;
                return l;
            }

            if (l.Content.Width < FluentChartLimits.SankeyMinWidth * scale || l.Content.Height < FluentChartLimits.SankeyMinHeight * scale)
            {
                l.TooSmall = true;
                return l;
            }

            List<SankeyEdge> edges = ResolveEdges(_nodes, _links);
            if (edges.Count == 0)
            {
                l.Empty = true;
                return l;
            }

            var active = new bool[_nodes.Count];
            var inSum = new double[_nodes.Count];
            var outSum = new double[_nodes.Count];
            for (int i = 0; i < edges.Count; i++)
            {
                SankeyEdge e = edges[i];
                active[e.Source] = true;
                active[e.Target] = true;
                outSum[e.Source] += e.Value;
                inSum[e.Target] += e.Value;
            }

            int[] layers;
            int[] topo;
            ComputeLayers(_nodes.Count, edges, out layers, out topo);

            Color surface = EffectiveSurface();
            var infos = new List<SankeyNodeInfo>();
            var byId = new SankeyNodeInfo[_nodes.Count];
            int layerCount = 0;
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (!active[i])
                {
                    continue;
                }

                FluentChartSankeyNode model = _nodes[i];
                Color baseColor = !model.Color.IsEmpty ? model.Color : SeriesColor(i);
                var info = new SankeyNodeInfo
                {
                    Id = i,
                    Name = model.Name ?? string.Empty,
                    Label = string.IsNullOrEmpty(model.Label) ? (string.IsNullOrEmpty(model.Name) ? "#" + (i + 1).ToString(CultureInfo.CurrentCulture) : model.Name) : model.Label,
                    Color = AccentColor.Blend(baseColor, surface),
                    Layer = layers[i],
                    In = inSum[i],
                    Out = outSum[i],
                    Value = Math.Max(inSum[i], outSum[i])
                };
                infos.Add(info);
                byId[i] = info;
                if (info.Layer + 1 > layerCount)
                {
                    layerCount = info.Layer + 1;
                }
            }

            l.LayerCount = layerCount;
            l.NodeWidthPx = (float)_nodeWidth * scale;

            // measure label gutters
            Font font = FluentTypography.Caption;
            int lineH = Measure(g, "0", font).Height;
            bool hasValueLine = _showValues && HasAnyValueText(infos);
            float blockH = hasValueLine ? lineH * 2f + 2f * scale : lineH;
            l.LabelBlockHeight = blockH;
            bool hasMiddle = layerCount > 2;
            float gap = (float)_nodeGap * scale;

            if (!l.Vertical)
            {
                float leftMax = 0f;
                float rightMax = 0f;
                for (int i = 0; i < infos.Count; i++)
                {
                    SankeyNodeInfo n = infos[i];
                    float w = Math.Max(Measure(g, n.Label, font).Width, hasValueLine ? Measure(g, ValueText(n), font).Width : 0);
                    if (n.Layer == 0 && w > leftMax)
                    {
                        leftMax = w;
                    }

                    if (n.Layer == layerCount - 1 && w > rightMax)
                    {
                        rightMax = w;
                    }
                }

                l.LeftGutter = leftMax > 0f ? leftMax + 10f * scale : 0f;
                l.RightGutter = rightMax > 0f ? rightMax + 10f * scale : 0f;
                l.TopPad = hasMiddle ? blockH + 4f * scale : 0f;
                l.FlowBase = l.Content.X + l.LeftGutter;
                l.CrossBase = l.Content.Y + l.TopPad;
                l.FlowExtent = l.Content.Width - l.LeftGutter - l.RightGutter - l.NodeWidthPx;
                l.CrossExtent = l.Content.Height - l.TopPad - l.BottomPad;
            }
            else
            {
                float leftMax = 0f;
                l.LeftPad = 0f;
                float topMax = blockH;
                float bottomMax = blockH;
                if (hasMiddle)
                {
                    for (int i = 0; i < infos.Count; i++)
                    {
                        SankeyNodeInfo n = infos[i];
                        if (n.Layer > 0 && n.Layer < layerCount - 1)
                        {
                            float w = Math.Max(Measure(g, n.Label, font).Width, hasValueLine ? Measure(g, ValueText(n), font).Width : 0);
                            if (w > leftMax)
                            {
                                leftMax = w;
                            }
                        }
                    }

                    l.LeftPad = leftMax > 0f ? leftMax + 8f * scale : 0f;
                }

                l.TopPad = topMax + 6f * scale;
                l.BottomPad = bottomMax + 6f * scale;
                l.FlowBase = l.Content.Y + l.TopPad;
                l.CrossBase = l.Content.X + l.LeftPad;
                l.FlowExtent = l.Content.Height - l.TopPad - l.BottomPad - l.NodeWidthPx;
                l.CrossExtent = l.Content.Width - l.LeftPad;
            }

            if (l.FlowExtent < FluentChartLimits.MinPlotSize * scale || l.CrossExtent < FluentChartLimits.MinPlotSize * scale)
            {
                l.TooSmall = true;
                return l;
            }

            // group by layer
            var layerNodes = new List<SankeyNodeInfo>[layerCount];
            var layerTotal = new double[layerCount];
            for (int i = 0; i < layerCount; i++)
            {
                layerNodes[i] = new List<SankeyNodeInfo>();
            }

            for (int i = 0; i < infos.Count; i++)
            {
                SankeyNodeInfo n = infos[i];
                layerNodes[n.Layer].Add(n);
                layerTotal[n.Layer] += n.Value;
            }

            for (int li = 0; li < layerCount; li++)
            {
                List<SankeyNodeInfo> list = layerNodes[li];
                if (_nodeSort != FluentChartSankeySort.None)
                {
                    list.Sort(delegate (SankeyNodeInfo a, SankeyNodeInfo b)
                    {
                        int cmp = b.Value.CompareTo(a.Value);
                        return cmp != 0 ? cmp : a.Id.CompareTo(b.Id);
                    });
                }

                float avail = l.CrossExtent - gap * Math.Max(0, list.Count - 1);
                float layerScale = layerTotal[li] > 0d ? (float)(avail / layerTotal[li]) : 0f;
                float cursor = 0f;
                for (int k = 0; k < list.Count; k++)
                {
                    SankeyNodeInfo n = list[k];
                    n.LayerScale = layerScale;
                    n.CrossStart = cursor;
                    n.CrossSize = Math.Max(0f, (float)(n.Value * layerScale));
                    n.CrossEnd = n.CrossStart + n.CrossSize;
                    n.CrossCenter = n.CrossStart + n.CrossSize / 2f;
                    cursor = n.CrossEnd + gap;
                }
            }

            // flow positions
            float layerStep = layerCount > 1 ? l.FlowExtent / (layerCount - 1) : 0f;
            for (int i = 0; i < infos.Count; i++)
            {
                SankeyNodeInfo n = infos[i];
                n.FlowPos = layerCount > 1 ? n.Layer * layerStep : l.FlowExtent / 2f;
                n.Rect = MapRect(l, n.FlowPos, n.CrossStart, n.FlowPos + l.NodeWidthPx, n.CrossEnd);
                l.Nodes.Add(n);
            }

            // links
            var outgoing = new List<SankeyLinkInfo>[infos.Count];
            var incoming = new List<SankeyLinkInfo>[infos.Count];
            for (int i = 0; i < infos.Count; i++)
            {
                outgoing[i] = new List<SankeyLinkInfo>();
                incoming[i] = new List<SankeyLinkInfo>();
            }

            var linkInfos = new List<SankeyLinkInfo>();
            for (int i = 0; i < edges.Count; i++)
            {
                SankeyEdge e = edges[i];
                SankeyNodeInfo src = byId[e.Source];
                SankeyNodeInfo tgt = byId[e.Target];
                if (src == null || tgt == null)
                {
                    continue;
                }

                var link = new SankeyLinkInfo
                {
                    Index = e.Index,
                    Source = src,
                    Target = tgt,
                    Value = e.Value,
                    SourceWidth = (float)(e.Value * src.LayerScale),
                    TargetWidth = (float)(e.Value * tgt.LayerScale),
                    Color = src.Color
                };
                linkInfos.Add(link);
                outgoing[src.Id].Add(link);
                incoming[tgt.Id].Add(link);
            }

            for (int i = 0; i < infos.Count; i++)
            {
                SankeyNodeInfo n = byId[i];
                if (n == null)
                {
                    continue;
                }

                List<SankeyLinkInfo> outs = outgoing[i];
                outs.Sort(delegate (SankeyLinkInfo a, SankeyLinkInfo b)
                {
                    int cmp = a.Target.CrossCenter.CompareTo(b.Target.CrossCenter);
                    return cmp != 0 ? cmp : a.Index.CompareTo(b.Index);
                });
                float cursor = n.CrossStart;
                for (int k = 0; k < outs.Count; k++)
                {
                    outs[k].SourceStart = cursor;
                    cursor += outs[k].SourceWidth;
                }

                List<SankeyLinkInfo> ins = incoming[i];
                ins.Sort(delegate (SankeyLinkInfo a, SankeyLinkInfo b)
                {
                    int cmp = a.Source.CrossCenter.CompareTo(b.Source.CrossCenter);
                    return cmp != 0 ? cmp : a.Index.CompareTo(b.Index);
                });
                cursor = n.CrossStart;
                for (int k = 0; k < ins.Count; k++)
                {
                    ins[k].TargetStart = cursor;
                    cursor += ins[k].TargetWidth;
                }
            }

            for (int i = 0; i < linkInfos.Count; i++)
            {
                SankeyLinkInfo link = linkInfos[i];
                link.Polygon = BuildBand(l, link);
                link.Bounds = BoundsOf(link.Polygon);
                l.Links.Add(link);
            }

            return l;
        }

        private static bool HasAnyValueText(List<SankeyNodeInfo> nodes)
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].In > 0d || nodes[i].Out > 0d)
                {
                    return true;
                }
            }

            return false;
        }

        private string ValueText(SankeyNodeInfo node)
        {
            if (node.In > 0d && node.Out > 0d)
            {
                return Localized("入 ", "In ") + CompactNumber(node.In) + Localized(" · 出 ", " · Out ") + CompactNumber(node.Out);
            }

            if (node.Out > 0d)
            {
                return Localized("出 ", "Out ") + CompactNumber(node.Out);
            }

            return Localized("入 ", "In ") + CompactNumber(node.In);
        }

        private static PointF MapPoint(SankeyLayout l, float flow, float cross)
        {
            return l.Vertical
                ? new PointF(l.CrossBase + cross, l.FlowBase + flow)
                : new PointF(l.FlowBase + flow, l.CrossBase + cross);
        }

        private static RectangleF MapRect(SankeyLayout l, float flow0, float cross0, float flow1, float cross1)
        {
            PointF a = MapPoint(l, flow0, cross0);
            PointF b = MapPoint(l, flow1, cross1);
            return new RectangleF(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
        }

        private static PointF Cubic(float t, float p0, float p1, float p2, float p3)
        {
            float u = 1f - t;
            return new PointF(
                u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3,
                0f);
        }

        private static float Cubic1(float t, float p0, float p1, float p2, float p3)
        {
            float u = 1f - t;
            return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
        }

        private static PointF[] BuildBand(SankeyLayout l, SankeyLinkInfo link)
        {
            const int segments = 24;
            float flow0 = link.Source.FlowPos + l.NodeWidthPx;
            float flow3 = link.Target.FlowPos;
            float flowMid = (flow0 + flow3) / 2f;
            float sTop = link.SourceStart;
            float sBottom = link.SourceStart + link.SourceWidth;
            float tTop = link.TargetStart;
            float tBottom = link.TargetStart + link.TargetWidth;
            var points = new List<PointF>((segments + 1) * 2);
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float flow = Cubic1(u, flow0, flowMid, flowMid, flow3);
                float cross = Cubic1(u, sTop, sTop, tTop, tTop);
                points.Add(MapPoint(l, flow, cross));
            }

            for (int i = segments; i >= 0; i--)
            {
                float u = i / (float)segments;
                float flow = Cubic1(u, flow0, flowMid, flowMid, flow3);
                float cross = Cubic1(u, sBottom, sBottom, tBottom, tBottom);
                points.Add(MapPoint(l, flow, cross));
            }

            return points.ToArray();
        }

        private static RectangleF BoundsOf(PointF[] points)
        {
            if (points == null || points.Length == 0)
            {
                return RectangleF.Empty;
            }

            float minX = points[0].X;
            float maxX = points[0].X;
            float minY = points[0].Y;
            float maxY = points[0].Y;
            for (int i = 1; i < points.Length; i++)
            {
                if (points[i].X < minX)
                {
                    minX = points[i].X;
                }

                if (points[i].X > maxX)
                {
                    maxX = points[i].X;
                }

                if (points[i].Y < minY)
                {
                    minY = points[i].Y;
                }

                if (points[i].Y > maxY)
                {
                    maxY = points[i].Y;
                }
            }

            return new RectangleF(minX, minY, maxX - minX, maxY - minY);
        }

        private static bool PointInPolygon(PointF[] polygon, PointF point)
        {
            if (polygon == null || polygon.Length < 3)
            {
                return false;
            }

            bool inside = false;
            int count = polygon.Length;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                PointF a = polygon[i];
                PointF b = polygon[j];
                bool crosses = ((a.Y > point.Y) != (b.Y > point.Y))
                    && (point.X < (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X);
                if (crosses)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        // ---------------------------------------------------------------- paint

        internal override void PaintChart(Graphics g, ChartLayout layout, float progress)
        {
            var l = (SankeyLayout)layout;
            FluentPalette p = Palette;
            float s = l.Scale;
            float t = ChartMath.ClampF(progress, 0f, 1f);
            ChartHit active = ActiveHit;
            int hoverLink = active != null && !active.IsEmpty ? active.LinkIndex : -1;
            int hoverNode = active != null && !active.IsEmpty ? active.NodeId : -1;

            for (int i = 0; i < l.Links.Count; i++)
            {
                SankeyLinkInfo link = l.Links[i];
                int alpha = (int)Math.Round(_linkOpacity * t);
                bool hot = link.Index == hoverLink && ShowHoverVisual;
                if (hot)
                {
                    alpha = Math.Min(255, (int)Math.Round(_linkOpacity * t) + 90);
                }

                using (var path = new GraphicsPath(FillMode.Winding))
                {
                    path.AddPolygon(link.Polygon);
                    using (var brush = new SolidBrush(Color.FromArgb(alpha, link.Color)))
                    {
                        g.FillPath(brush, path);
                    }

                    if (hot)
                    {
                        using (var pen = new Pen(p.TextFillPrimary, Math.Max(1f, 1.5f * s)))
                        {
                            g.DrawPath(pen, path);
                        }
                    }
                }
            }

            for (int i = 0; i < l.Nodes.Count; i++)
            {
                SankeyNodeInfo node = l.Nodes[i];
                RectangleF r = node.Rect;
                using (var brush = new SolidBrush(Color.FromArgb((int)Math.Round(255 * t), node.Color)))
                {
                    FluentGraphics.FillRoundedRect(g, brush, r, Math.Min(2f * s, Math.Min(r.Width, r.Height) / 2f));
                }

                if (node.Id == hoverNode && ShowHoverVisual)
                {
                    using (var pen = new Pen(p.TextFillPrimary, Math.Max(1f, 1.5f * s)))
                    {
                        g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
                    }
                }
            }

            if (t < 0.999f)
            {
                return;
            }

            Font font = FluentTypography.Caption;
            for (int i = 0; i < l.Nodes.Count; i++)
            {
                SankeyNodeInfo node = l.Nodes[i];
                string value = _showValues ? ValueText(node) : string.Empty;
                bool first = node.Layer == 0;
                bool last = node.Layer == l.LayerCount - 1;
                if (!l.Vertical)
                {
                    if (first)
                    {
                        PaintLabelBlock(g, p, font, node.Label, value, l.LeftGutter - 8f * s,
                            new RectangleF(l.Content.X, node.Rect.Y + node.Rect.Height / 2f - l.LabelBlockHeight / 2f, l.LeftGutter - 8f * s, l.LabelBlockHeight), true);
                    }
                    else if (!last)
                    {
                        float layerStep = l.FlowExtent / Math.Max(1, l.LayerCount - 1);
                        float slotW = Math.Min(160f * s, Math.Max(node.Rect.Width + 40f * s, layerStep - l.NodeWidthPx - 16f * s));
                        slotW = Math.Min(slotW, Math.Max(20f * s, l.Content.Width));
                        float slotX = node.Rect.X + node.Rect.Width / 2f - slotW / 2f;
                        slotX = Math.Max(l.Content.X, Math.Min(l.Content.Right - slotW, slotX));
                        PaintLabelBlock(g, p, font, node.Label, value, slotW,
                            new RectangleF(slotX, node.Rect.Y - l.LabelBlockHeight - 2f * s, slotW, l.LabelBlockHeight), false);
                    }
                    else
                    {
                        PaintLabelBlock(g, p, font, node.Label, value, l.RightGutter - 8f * s,
                            new RectangleF(node.Rect.Right + 8f * s, node.Rect.Y + node.Rect.Height / 2f - l.LabelBlockHeight / 2f, l.RightGutter - 8f * s, l.LabelBlockHeight), false);
                    }
                }
                else
                {
                    float maxW = first || last ? node.Rect.Width + 60f * s : Math.Max(60f * s, l.LeftPad - 6f * s);
                    if (first)
                    {
                        PaintLabelBlock(g, p, font, node.Label, value, maxW,
                            new RectangleF(node.Rect.X - 30f * s, node.Rect.Y - l.LabelBlockHeight - 2f * s, maxW, l.LabelBlockHeight), false);
                    }
                    else if (last)
                    {
                        PaintLabelBlock(g, p, font, node.Label, value, maxW,
                            new RectangleF(node.Rect.X - 30f * s, node.Rect.Bottom + 2f * s, maxW, l.LabelBlockHeight), false);
                    }
                    else
                    {
                        float w = l.LeftPad - 6f * s;
                        PaintLabelBlock(g, p, font, node.Label, value, Math.Max(10f * s, w),
                            new RectangleF(node.Rect.X - 6f * s - w, node.Rect.Y + node.Rect.Height / 2f - l.LabelBlockHeight / 2f, w, l.LabelBlockHeight), true);
                    }
                }
            }
        }

        private static void PaintLabelBlock(Graphics g, FluentPalette p, Font font, string name, string value, float maxWidth, RectangleF slot, bool alignRight)
        {
            float width = Math.Max(10f, maxWidth);
            int lineH = Measure(g, "0", font).Height;
            float y = slot.Y;
            bool twoLines = !string.IsNullOrEmpty(value);
            float total = twoLines ? lineH * 2f : lineH;
            if (slot.Height > 0f && total < slot.Height)
            {
                y = slot.Y + (slot.Height - total) / 2f;
            }

            string fitName = FitText(g, name, font, width);
            if (fitName.Length > 0)
            {
                Size sz = Measure(g, fitName, font);
                float x = alignRight ? slot.Right - sz.Width : slot.X;
                FluentGraphics.DrawText(g, fitName, font, p.TextFillPrimary, new Point((int)Math.Round(x), (int)Math.Round(y)));
            }

            if (twoLines)
            {
                string fitValue = FitText(g, value, font, width);
                if (fitValue.Length > 0)
                {
                    Size sz = Measure(g, fitValue, font);
                    float x = alignRight ? slot.Right - sz.Width : slot.X;
                    FluentGraphics.DrawText(g, fitValue, font, p.ChartAxisText, new Point((int)Math.Round(x), (int)Math.Round(y + lineH)));
                }
            }
        }

        // ---------------------------------------------------------------- hit, tooltip, summary

        internal override ChartHit HitTestCore(PointF point, ChartLayout layout)
        {
            var l = layout as SankeyLayout;
            if (l == null)
            {
                return new ChartHit();
            }

            for (int i = l.Nodes.Count - 1; i >= 0; i--)
            {
                SankeyNodeInfo node = l.Nodes[i];
                RectangleF r = node.Rect;
                r.Inflate(2f * l.Scale, 2f * l.Scale);
                if (r.Contains(point))
                {
                    return new ChartHit { SeriesIndex = 0, PointIndex = node.Id, SlotIndex = node.Id, NodeId = node.Id };
                }
            }

            for (int i = l.Links.Count - 1; i >= 0; i--)
            {
                SankeyLinkInfo link = l.Links[i];
                if (!link.Bounds.Contains(point))
                {
                    continue;
                }

                if (PointInPolygon(link.Polygon, point))
                {
                    return new ChartHit { SeriesIndex = 0, PointIndex = link.Index, SlotIndex = l.Nodes.Count + i, LinkIndex = link.Index };
                }
            }

            return new ChartHit();
        }

        internal override int SelectionSlotCount(ChartLayout layout)
        {
            var l = layout as SankeyLayout;
            return l == null ? 0 : l.Nodes.Count + l.Links.Count;
        }

        internal override ChartHit HitForSlot(ChartLayout layout, int slot)
        {
            var l = layout as SankeyLayout;
            if (l == null || slot < 0)
            {
                return new ChartHit();
            }

            if (slot < l.Nodes.Count)
            {
                SankeyNodeInfo node = l.Nodes[slot];
                return new ChartHit { SeriesIndex = 0, PointIndex = node.Id, SlotIndex = slot, NodeId = node.Id };
            }

            int linkSlot = slot - l.Nodes.Count;
            if (linkSlot < l.Links.Count)
            {
                SankeyLinkInfo link = l.Links[linkSlot];
                return new ChartHit { SeriesIndex = 0, PointIndex = link.Index, SlotIndex = slot, LinkIndex = link.Index };
            }

            return new ChartHit();
        }

        internal override FluentChartPointEventArgs DescribeHit(ChartHit hit, ChartLayout layout)
        {
            FluentChartPointEventArgs args = base.DescribeHit(hit, layout);
            var l = layout as SankeyLayout;
            if (l == null || hit == null || hit.IsEmpty)
            {
                return args;
            }

            if (hit.LinkIndex >= 0)
            {
                SankeyLinkInfo link = null;
                for (int i = 0; i < l.Links.Count; i++)
                {
                    if (l.Links[i].Index == hit.LinkIndex)
                    {
                        link = l.Links[i];
                        break;
                    }
                }

                if (link != null)
                {
                    args.SeriesName = Localized("链路", "Link");
                    args.X = link.Index;
                    args.Y = link.Value;
                    args.Label = link.Source.Label + " \u2192 " + link.Target.Label;
                }
            }
            else if (hit.NodeId >= 0)
            {
                SankeyNodeInfo node = null;
                for (int i = 0; i < l.Nodes.Count; i++)
                {
                    if (l.Nodes[i].Id == hit.NodeId)
                    {
                        node = l.Nodes[i];
                        break;
                    }
                }

                if (node != null)
                {
                    args.SeriesName = Localized("节点", "Node");
                    args.X = node.Layer;
                    args.Y = node.Value;
                    args.Label = node.Label;
                }
            }

            return args;
        }

        internal override List<ChartToolTipLine> BuildToolTip(ChartHit hit, ChartLayout layout)
        {
            var l = layout as SankeyLayout;
            if (l == null || hit == null || hit.IsEmpty)
            {
                return null;
            }

            var lines = new List<ChartToolTipLine>();
            if (hit.LinkIndex >= 0)
            {
                for (int i = 0; i < l.Links.Count; i++)
                {
                    SankeyLinkInfo link = l.Links[i];
                    if (link.Index != hit.LinkIndex)
                    {
                        continue;
                    }

                    double pct = link.Source.Out > 0d ? link.Value / link.Source.Out * 100d : 0d;
                    lines.Add(new ChartToolTipLine(link.Source.Label + " \u2192 " + link.Target.Label, true));
                    lines.Add(new ChartToolTipLine(link.Color,
                        link.Source.Label + " \u2192 " + link.Target.Label + " = " + CompactNumber(link.Value)
                        + " (" + pct.ToString("0.#", CultureInfo.InvariantCulture) + "%)"));
                    return lines;
                }

                return null;
            }

            if (hit.NodeId >= 0)
            {
                for (int i = 0; i < l.Nodes.Count; i++)
                {
                    SankeyNodeInfo node = l.Nodes[i];
                    if (node.Id != hit.NodeId)
                    {
                        continue;
                    }

                    lines.Add(new ChartToolTipLine(node.Label, true));
                    lines.Add(new ChartToolTipLine(node.Color, Localized("入 = ", "In = ") + CompactNumber(node.In)));
                    lines.Add(new ChartToolTipLine(Localized("出 = ", "Out = ") + CompactNumber(node.Out)));
                    return lines;
                }
            }

            return null;
        }

        /// <summary>One-line spoken summary: node and link counts with the total flow.</summary>
        public override string GetAccessibleSummary()
        {
            List<SankeyEdge> edges = ResolveEdges(_nodes, _links);
            if (_nodes.Count == 0 || edges.Count == 0)
            {
                return Localized("0 节点 / 0 链路，暂无数据", "0 nodes / 0 links, no data");
            }

            try
            {
                int[] layers;
                int[] topo;
                ComputeLayers(_nodes.Count, edges, out layers, out topo);
            }
            catch (InvalidOperationException)
            {
                return Localized("Sankey 数据存在环，无法汇总", "Sankey data contains a cycle");
            }

            var hasIn = new bool[_nodes.Count];
            for (int i = 0; i < edges.Count; i++)
            {
                hasIn[edges[i].Target] = true;
            }

            double total = 0d;
            bool anySource = false;
            for (int i = 0; i < edges.Count; i++)
            {
                if (!hasIn[edges[i].Source])
                {
                    total += edges[i].Value;
                    anySource = true;
                }
            }

            if (!anySource)
            {
                for (int i = 0; i < edges.Count; i++)
                {
                    total += edges[i].Value;
                }
            }

            string format = IsChineseUi ? "{0} 节点 / {1} 链路，总量 {2}" : "{0} nodes / {1} links, total {2}";
            return string.Format(CultureInfo.CurrentCulture, format,
                _nodes.Count.ToString(CultureInfo.InvariantCulture),
                edges.Count.ToString(CultureInfo.InvariantCulture),
                CompactNumber(total));
        }

        internal void ApplyDemoData()
        {
            _nodes.Clear();
            _links.Clear();
            string[] names = IsChineseUi
                ? new[] { "流量", "搜索", "社交", "注册", "回访" }
                : new[] { "Traffic", "Search", "Social", "Sign-up", "Return" };
            for (int i = 0; i < names.Length; i++)
            {
                _nodes.Add(new FluentChartSankeyNode(names[i]) { Label = names[i] });
            }

            AddLink(0, 1, 450d);
            AddLink(0, 2, 450d);
            AddLink(0, 3, 150d);
            AddLink(0, 4, 150d);
            AddLink(1, 3, 250d);
            AddLink(1, 4, 200d);
            AddLink(2, 3, 250d);
            AddLink(2, 4, 200d);
            RefreshData();
        }

        private void AddLink(int source, int target, double value)
        {
            _links.Add(new FluentChartSankeyLink { Source = source, Target = target, Value = value });
        }
    }
}

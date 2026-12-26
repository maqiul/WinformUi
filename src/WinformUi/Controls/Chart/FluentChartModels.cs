using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Drawing.Drawing2D;

namespace WinformUi.Controls
{
    /// <summary>What an axis measures.</summary>
    public enum FluentChartAxisKind
    {
        /// <summary>Rows are labels: one slot per point (the default).</summary>
        Category,

        /// <summary>Rows are numbers placed on a continuous scale.</summary>
        Value,

        /// <summary>Reserved for a future time axis; assigning it throws.</summary>
        Time,

        /// <summary>Reserved for a future logarithmic axis; assigning it throws.</summary>
        Log
    }

    /// <summary>Which side of the plot an axis is read from.</summary>
    public enum FluentChartAxisPosition
    {
        /// <summary>Bottom for the horizontal axis, left for a vertical one.</summary>
        Near,

        /// <summary>Top for the horizontal axis, right for a vertical one.</summary>
        Far
    }

    /// <summary>Where the legend sits around the plot.</summary>
    public enum FluentChartLegendPosition
    {
        Top,
        Bottom,
        Left,
        Right
    }

    /// <summary>How line series stack on top of each other.</summary>
    public enum FluentChartStackMode
    {
        None,
        Value,
        Percent
    }

    /// <summary>How bar series share a category slot.</summary>
    public enum FluentChartGroupMode
    {
        SideBySide,
        Stack,
        Percent
    }

    /// <summary>Direction bars grow in.</summary>
    public enum FluentChartOrientation
    {
        Vertical,
        Horizontal
    }

    /// <summary>Marker shape for scatter points and pictographic bars.</summary>
    public enum FluentChartSymbolKind
    {
        Circle,
        Square,
        Triangle,
        Diamond,
        Cross,
        None
    }

    /// <summary>How a histogram picks its bin count.</summary>
    public enum FluentChartHistogramRule
    {
        Auto,
        Fd,
        Sturges
    }

    /// <summary>How the scatter trend overlay is fitted.</summary>
    public enum FluentChartTrendLineMode
    {
        Linear,
        MovingAverage
    }

    /// <summary>How candlestick bars are grouped before plotting.</summary>
    public enum FluentChartPeriodAggregation
    {
        None,
        Week,
        Month
    }

    /// <summary>Quartile interpolation rule of a box plot.</summary>
    public enum FluentChartQuartileMethod
    {
        Inclusive,
        Exclusive
    }

    /// <summary>Built-in colour ramps of the heat map.</summary>
    public enum FluentChartColorRamp
    {
        Sequential,
        SequentialLight,
        Diverging,
        Custom
    }

    /// <summary>How a pie chart turns values into sectors.</summary>
    public enum FluentChartSectorSizing
    {
        EqualAngle,
        ValueAngle,
        ValueRadius
    }

    /// <summary>Where sector labels are placed.</summary>
    public enum FluentChartLabelStyle
    {
        Outside,
        Inside,
        None
    }

    /// <summary>Grid outline of a radar chart.</summary>
    public enum FluentChartRadarShape
    {
        Polygon,
        Circle
    }

    /// <summary>What marks the value on a gauge.</summary>
    public enum FluentChartPointerType
    {
        Needle,
        Arc,
        None
    }

    /// <summary>Order funnel layers are drawn in.</summary>
    public enum FluentChartFunnelSort
    {
        Descending,
        Ascending,
        None
    }

    /// <summary>Outline of a funnel layer.</summary>
    public enum FluentChartFunnelShape
    {
        Trapezoid,
        Rectangle
    }

    /// <summary>Treemap label placement; <see cref="Auto"/> hides labels on tiles smaller than 48x24 DIP.</summary>
    public enum FluentChartLabelMode
    {
        Auto,
        Inside,
        Outside,
        None
    }

    /// <summary>Sunburst label orientation.</summary>
    public enum FluentChartSunburstLabelMode
    {
        Auto,
        Radial,
        Tangential,
        None
    }

    /// <summary>How a sunburst layer splits its angle.</summary>
    public enum FluentChartValueAngleRule
    {
        ByValue,
        EqualSlices
    }

    /// <summary>Direction sankey flow moves in.</summary>
    public enum FluentChartSankeyOrient
    {
        LeftToRight,
        TopToBottom
    }

    /// <summary>Order of nodes inside a sankey layer.</summary>
    public enum FluentChartSankeySort
    {
        Auto,
        Value,
        None
    }

    /// <summary>Reserved for a future calendar heat map; only the matrix layout exists today.</summary>
    public enum FluentChartCalendarLayout
    {
        RowsColumns
    }

    /// <summary>Hard ceilings shared by the chart family.</summary>
    public static class FluentChartLimits
    {
        /// <summary>Series beyond this are ignored: not drawn, not in the legend, not in the scale.</summary>
        public const int MaxSeries = 32;

        /// <summary>Points read from one series; later entries are ignored.</summary>
        public const int MaxPointCount = 65536;

        /// <summary>Category slots a chart reads.</summary>
        public const int MaxCategoryCount = 20000;

        /// <summary>Heat cells a chart reads.</summary>
        public const int MaxHeatCells = 200000;

        /// <summary>Nodes a hierarchy read walks.</summary>
        public const int MaxTreeNodes = 20000;

        /// <summary>Sankey nodes beyond this throw rather than drawing a wrong layout.</summary>
        public const int MaxSankeyNodes = 512;

        /// <summary>Sankey links beyond this throw rather than drawing a wrong layout.</summary>
        public const int MaxSankeyLinks = 4096;

        /// <summary>Below this plot size (DIP) the chart draws its empty text instead of axes.</summary>
        public const float MinPlotSize = 16f;

        /// <summary>Default preferred width of a cartesian or flow chart (DIP).</summary>
        public const float DefaultMinWidth = 200f;

        /// <summary>Default preferred height of a cartesian or flow chart (DIP).</summary>
        public const float DefaultMinHeight = 120f;

        /// <summary>Preferred size of a square chart such as pie, radar or gauge (DIP).</summary>
        public const float SquareMinSize = 160f;

        /// <summary>Preferred width of a sankey chart (DIP).</summary>
        public const float SankeyMinWidth = 280f;

        /// <summary>Preferred height of a sankey chart (DIP).</summary>
        public const float SankeyMinHeight = 160f;

        /// <summary>Above this element budget in one paint the decoration is dropped: markers, cell values.</summary>
        public const int MaxDrawElements = 20000;
    }

    /// <summary>
    /// One named run of data. Put numbers straight into <see cref="ItemsSource"/>, or objects together
    /// with the paths that point at their members. A point whose value cannot be read stays in its slot
    /// with a hole: lines break there, bars leave a gap, scatter drops the point.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class FluentChartSeries
    {
        private string _name = string.Empty;
        private IEnumerable _itemsSource;
        private string _valuePath = string.Empty;
        private string _labelPath = string.Empty;
        private string _xValuePath = string.Empty;
        private Color _color = Color.Empty;
        private DashStyle _dashStyle = DashStyle.Solid;
        private bool _visible = true;
        private string _stackGroup = string.Empty;
        private int _axisId;
        private FluentChartSymbolKind? _symbolKind;
        private object _tag;

        /// <summary>Name shown in the legend and the tooltip.</summary>
        [Category("Data")]
        [DefaultValue("")]
        [Description("Name shown in the legend and the tooltip.")]
        public string Name
        {
            get { return _name; }
            set { _name = value ?? string.Empty; }
        }

        /// <summary>The numbers to plot, or the objects the paths read them from.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("The numbers to plot, or the objects the paths read them from.")]
        public IEnumerable ItemsSource
        {
            get { return _itemsSource; }
            set { _itemsSource = value; }
        }

        /// <summary>Dotted path to the numeric member of each entry; empty reads the entry itself.</summary>
        [Category("Data")]
        [DefaultValue("")]
        [Description("Dotted path to the numeric member of each entry; empty reads the entry itself.")]
        public string ValuePath
        {
            get { return _valuePath; }
            set { _valuePath = value ?? string.Empty; }
        }

        /// <summary>Dotted path to the category label of each entry.</summary>
        [Category("Data")]
        [DefaultValue("")]
        [Description("Dotted path to the category label of each entry.")]
        public string LabelPath
        {
            get { return _labelPath; }
            set { _labelPath = value ?? string.Empty; }
        }

        /// <summary>Dotted path to the numeric x of each entry, for value and scatter axes.</summary>
        [Category("Data")]
        [DefaultValue("")]
        [Description("Dotted path to the numeric x of each entry.")]
        public string XValuePath
        {
            get { return _xValuePath; }
            set { _xValuePath = value ?? string.Empty; }
        }

        /// <summary>Series colour; <see cref="Color.Empty"/> takes the next slot of the chart palette.</summary>
        [Category("Fluent")]
        [DefaultValue(typeof(Color), "")]
        [Description("Series colour; Empty takes the next slot of the chart palette.")]
        public Color Color
        {
            get { return _color; }
            set { _color = value; }
        }

        /// <summary>Stroke dash pattern of lines and markers.</summary>
        [Category("Fluent")]
        [DefaultValue(DashStyle.Solid)]
        [Description("Stroke dash pattern of lines and markers.")]
        public DashStyle DashStyle
        {
            get { return _dashStyle; }
            set { _dashStyle = value; }
        }

        /// <summary>Unchecked series stay in the legend greyed out; they take no part in the scale or the pointer.</summary>
        [Category("Fluent")]
        [DefaultValue(true)]
        [Description("Unchecked series stay in the legend greyed out and leave the scale and the pointer.")]
        public bool Visible
        {
            get { return _visible; }
            set { _visible = value; }
        }

        /// <summary>Name of the stack this series joins; series with different names stack apart.</summary>
        [Category("Fluent")]
        [DefaultValue("")]
        [Description("Name of the stack this series joins; series with different names stack apart.")]
        public string StackGroup
        {
            get { return _stackGroup; }
            set { _stackGroup = value ?? string.Empty; }
        }

        /// <summary>0 for the left axis, 1 for the right axis.</summary>
        [Category("Fluent")]
        [DefaultValue(0)]
        [Description("0 for the left axis, 1 for the right axis.")]
        public int AxisId
        {
            get { return _axisId; }
            set
            {
                if (value != 0 && value != 1)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), "AxisId must be 0 (left) or 1 (right).");
                }

                _axisId = value;
            }
        }

        /// <summary>Marker shape overriding the chart-wide symbol; null inherits.</summary>
        [Category("Fluent")]
        [DefaultValue(null)]
        [Description("Marker shape overriding the chart-wide symbol; null inherits.")]
        public FluentChartSymbolKind? SymbolKind
        {
            get { return _symbolKind; }
            set { _symbolKind = value; }
        }

        /// <summary>Arbitrary caller data, never read by the chart.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object Tag
        {
            get { return _tag; }
            set { _tag = value; }
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return string.IsNullOrEmpty(_name) ? base.ToString() : _name;
        }
    }

    /// <summary>A collection of series that tells its owner when rows come and go.</summary>
    public class FluentChartSeriesCollection : Collection<FluentChartSeries>
    {
        /// <summary>Raised after the collection changed; the owning chart listens to refresh.</summary>
        public event EventHandler Changed;

        /// <inheritdoc/>
        protected override void InsertItem(int index, FluentChartSeries item)
        {
            base.InsertItem(index, item);
            OnChanged();
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, FluentChartSeries item)
        {
            base.SetItem(index, item);
            OnChanged();
        }

        /// <inheritdoc/>
        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            OnChanged();
        }

        /// <inheritdoc/>
        protected override void ClearItems()
        {
            base.ClearItems();
            OnChanged();
        }

        private void OnChanged()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>Open/high/low/close series with an optional volume column, for <see cref="FluentCandlestickChart"/>.</summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class FluentChartIntervalSeries : FluentChartSeries
    {
        private string _openPath = string.Empty;
        private string _highPath = string.Empty;
        private string _lowPath = string.Empty;
        private string _closePath = string.Empty;
        private string _volumePath = string.Empty;

        [Category("Data")]
        [DefaultValue("")]
        public string OpenPath { get { return _openPath; } set { _openPath = value ?? string.Empty; } }

        [Category("Data")]
        [DefaultValue("")]
        public string HighPath { get { return _highPath; } set { _highPath = value ?? string.Empty; } }

        [Category("Data")]
        [DefaultValue("")]
        public string LowPath { get { return _lowPath; } set { _lowPath = value ?? string.Empty; } }

        [Category("Data")]
        [DefaultValue("")]
        public string ClosePath { get { return _closePath; } set { _closePath = value ?? string.Empty; } }

        [Category("Data")]
        [DefaultValue("")]
        public string VolumePath { get { return _volumePath; } set { _volumePath = value ?? string.Empty; } }
    }

    /// <summary>Pre-computed five-number summary series with optional outliers, for <see cref="FluentBoxplotChart"/>.</summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class FluentChartBoxSeries : FluentChartSeries
    {
        private string _minPath = string.Empty;
        private string _q1Path = string.Empty;
        private string _medianPath = string.Empty;
        private string _q3Path = string.Empty;
        private string _maxPath = string.Empty;
        private string _outlierPath = string.Empty;

        [Category("Data")]
        [DefaultValue("")]
        public string MinPath { get { return _minPath; } set { _minPath = value ?? string.Empty; } }

        [Category("Data")]
        [DefaultValue("")]
        public string Q1Path { get { return _q1Path; } set { _q1Path = value ?? string.Empty; } }

        [Category("Data")]
        [DefaultValue("")]
        public string MedianPath { get { return _medianPath; } set { _medianPath = value ?? string.Empty; } }

        [Category("Data")]
        [DefaultValue("")]
        public string Q3Path { get { return _q3Path; } set { _q3Path = value ?? string.Empty; } }

        [Category("Data")]
        [DefaultValue("")]
        public string MaxPath { get { return _maxPath; } set { _maxPath = value ?? string.Empty; } }

        /// <summary>Property that yields an enumerable of outlier numbers for the entry.</summary>
        [Category("Data")]
        [DefaultValue("")]
        public string OutlierPath { get { return _outlierPath; } set { _outlierPath = value ?? string.Empty; } }
    }

    /// <summary>One matrix cell of a <see cref="FluentHeatmapChart"/>; <see cref="Value"/> may be NaN for an empty cell.</summary>
    public class FluentChartHeatCell
    {
        /// <summary>Creates an empty cell at row 0, column 0.</summary>
        public FluentChartHeatCell()
            : this(0, 0, double.NaN)
        {
        }

        /// <summary>Creates a cell at the given row, column and value.</summary>
        public FluentChartHeatCell(int row, int column, double value)
        {
            Row = row;
            Column = column;
            Value = value;
        }

        [Category("Data")]
        [DefaultValue(0)]
        public int Row { get; set; }

        [Category("Data")]
        [DefaultValue(0)]
        public int Column { get; set; }

        [Category("Data")]
        [DefaultValue(double.NaN)]
        public double Value { get; set; }

        /// <inheritdoc/>
        public override string ToString()
        {
            return "[" + Row + "," + Column + "] = " + Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    /// <summary>A node of the hierarchy shared by the treemap and the sunburst.</summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class FluentChartHierarchyNode
    {
        private string _label = string.Empty;
        private double _value;
        private Color _color = Color.Empty;
        private FluentChartHierarchyNodeCollection _children;

        /// <summary>Creates an empty leaf node.</summary>
        public FluentChartHierarchyNode()
        {
        }

        /// <summary>Creates a leaf node with a label and value.</summary>
        public FluentChartHierarchyNode(string label, double value)
        {
            _label = label ?? string.Empty;
            _value = value;
        }

        [Category("Data")]
        [DefaultValue("")]
        public string Label
        {
            get { return _label; }
            set { _label = value ?? string.Empty; }
        }

        [Category("Data")]
        [DefaultValue(0d)]
        public double Value
        {
            get { return _value; }
            set { _value = value; }
        }

        /// <summary>Colour override; empty inherits from the parent or the ramp.</summary>
        [Category("Fluent")]
        [DefaultValue(typeof(Color), "")]
        public Color Color
        {
            get { return _color; }
            set { _color = value; }
        }

        /// <summary>Child nodes; a node without children is a leaf.</summary>
        [Category("Data")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Editor(typeof(WinformUi.Design.FluentChartHierarchyNodeCollectionEditor), typeof(UITypeEditor))]
        public FluentChartHierarchyNodeCollection Children
        {
            get
            {
                if (_children == null)
                {
                    _children = new FluentChartHierarchyNodeCollection();
                    _children.Changed += delegate { Rebind(); };
                }

                return _children;
            }
        }

        /// <summary>Back link filled while a chart walks the tree; reserved for drill-down.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentChartHierarchyNode Parent { get; internal set; }

        /// <summary>Depth from the root, filled while a chart walks the tree; reserved for drill-down.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Depth { get; internal set; }

        private void Rebind()
        {
            if (_children == null)
            {
                return;
            }

            for (int i = 0; i < _children.Count; i++)
            {
                if (_children[i] != null)
                {
                    _children[i].Parent = this;
                    _children[i].Depth = Depth + 1;
                }
            }
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return string.IsNullOrEmpty(_label) ? base.ToString() : _label;
        }
    }

    /// <summary>A collection of hierarchy nodes.</summary>
    public class FluentChartHierarchyNodeCollection : Collection<FluentChartHierarchyNode>
    {
        /// <summary>Raised after the collection changed.</summary>
        public event EventHandler Changed;

        /// <inheritdoc/>
        protected override void InsertItem(int index, FluentChartHierarchyNode item)
        {
            base.InsertItem(index, item);
            Raise();
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, FluentChartHierarchyNode item)
        {
            base.SetItem(index, item);
            Raise();
        }

        /// <inheritdoc/>
        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            Raise();
        }

        /// <inheritdoc/>
        protected override void ClearItems()
        {
            base.ClearItems();
            Raise();
        }

        private void Raise()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>A node of a <see cref="FluentSankeyChart"/>.</summary>
    public class FluentChartSankeyNode
    {
        private string _name = string.Empty;
        private string _label = string.Empty;

        /// <summary>Creates a node without a name.</summary>
        public FluentChartSankeyNode()
        {
        }

        /// <summary>Creates a node with a name.</summary>
        public FluentChartSankeyNode(string name)
        {
            _name = name ?? string.Empty;
        }

        /// <summary>Key links refer to.</summary>
        [Category("Data")]
        [DefaultValue("")]
        public string Name
        {
            get { return _name; }
            set { _name = value ?? string.Empty; }
        }

        /// <summary>Text drawn beside the node; empty falls back to <see cref="Name"/>.</summary>
        [Category("Data")]
        [DefaultValue("")]
        public string Label
        {
            get { return _label; }
            set { _label = value ?? string.Empty; }
        }

        /// <summary>Colour override.</summary>
        [Category("Fluent")]
        [DefaultValue(typeof(Color), "")]
        public Color Color { get; set; }

        /// <inheritdoc/>
        public override string ToString()
        {
            return string.IsNullOrEmpty(_name) ? base.ToString() : _name;
        }
    }

    /// <summary>A weighted flow between two sankey nodes; source and target take a name or an index.</summary>
    public class FluentChartSankeyLink
    {
        /// <summary>Source node: its name or its zero-based index.</summary>
        [Category("Data")]
        public object Source { get; set; }

        /// <summary>Target node: its name or its zero-based index.</summary>
        [Category("Data")]
        public object Target { get; set; }

        /// <summary>Flow amount; negative values are dropped.</summary>
        [Category("Data")]
        [DefaultValue(0d)]
        public double Value { get; set; }
    }

    /// <summary>A collection of sankey nodes.</summary>
    public class FluentChartSankeyNodeCollection : Collection<FluentChartSankeyNode>
    {
        /// <summary>Raised after the collection changed.</summary>
        public event EventHandler Changed;

        /// <inheritdoc/>
        protected override void InsertItem(int index, FluentChartSankeyNode item)
        {
            base.InsertItem(index, item);
            Raise();
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, FluentChartSankeyNode item)
        {
            base.SetItem(index, item);
            Raise();
        }

        /// <inheritdoc/>
        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            Raise();
        }

        /// <inheritdoc/>
        protected override void ClearItems()
        {
            base.ClearItems();
            Raise();
        }

        private void Raise()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>A collection of sankey links.</summary>
    public class FluentChartSankeyLinkCollection : Collection<FluentChartSankeyLink>
    {
        /// <summary>Raised after the collection changed.</summary>
        public event EventHandler Changed;

        /// <inheritdoc/>
        protected override void InsertItem(int index, FluentChartSankeyLink item)
        {
            base.InsertItem(index, item);
            Raise();
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, FluentChartSankeyLink item)
        {
            base.SetItem(index, item);
            Raise();
        }

        /// <inheritdoc/>
        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            Raise();
        }

        /// <inheritdoc/>
        protected override void ClearItems()
        {
            base.ClearItems();
            Raise();
        }

        private void Raise()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>One axis of a <see cref="FluentRadarChart"/>.</summary>
    public class FluentChartRadarIndicator
    {
        private string _name = string.Empty;

        /// <summary>Creates an indicator with an automatic range.</summary>
        public FluentChartRadarIndicator()
        {
            Minimum = double.NaN;
            Maximum = double.NaN;
        }

        /// <summary>Creates a named indicator with an automatic range.</summary>
        public FluentChartRadarIndicator(string name)
            : this()
        {
            _name = name ?? string.Empty;
        }

        [Category("Data")]
        [DefaultValue("")]
        public string Name
        {
            get { return _name; }
            set { _name = value ?? string.Empty; }
        }

        /// <summary>Lower bound; NaN takes the data minimum of this column.</summary>
        [Category("Data")]
        [DefaultValue(double.NaN)]
        public double Minimum { get; set; }

        /// <summary>Upper bound; NaN takes the data maximum of this column.</summary>
        [Category("Data")]
        [DefaultValue(double.NaN)]
        public double Maximum { get; set; }

        /// <inheritdoc/>
        public override string ToString()
        {
            return string.IsNullOrEmpty(_name) ? base.ToString() : _name;
        }
    }

    /// <summary>A collection of radar indicators.</summary>
    public class FluentChartRadarIndicatorCollection : Collection<FluentChartRadarIndicator>
    {
        /// <summary>Raised after the collection changed.</summary>
        public event EventHandler Changed;

        /// <inheritdoc/>
        protected override void InsertItem(int index, FluentChartRadarIndicator item)
        {
            base.InsertItem(index, item);
            Raise();
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, FluentChartRadarIndicator item)
        {
            base.SetItem(index, item);
            Raise();
        }

        /// <inheritdoc/>
        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            Raise();
        }

        /// <inheritdoc/>
        protected override void ClearItems()
        {
            base.ClearItems();
            Raise();
        }

        private void Raise()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>One dial of a <see cref="FluentGaugeChart"/>.</summary>
    public class FluentGaugeIndicator
    {
        private string _name = string.Empty;
        private double _value;
        private double _minimum;
        private double _maximum = 100d;
        private Color _color = Color.Empty;
        private double _radiusRatio = 1d;

        /// <summary>Creates a dial on the default 0..100 range.</summary>
        public FluentGaugeIndicator()
        {
            Minimum = 0d;
            Maximum = 100d;
            RadiusRatio = 1d;
        }

        /// <summary>Creates a named dial on the default 0..100 range.</summary>
        public FluentGaugeIndicator(string name, double value)
            : this()
        {
            _name = name ?? string.Empty;
            _value = value;
        }

        [Category("Data")]
        [DefaultValue("")]
        public string Name
        {
            get { return _name; }
            set { _name = value ?? string.Empty; }
        }

        [Category("Data")]
        [DefaultValue(0d)]
        public double Value
        {
            get { return _value; }
            set { _value = value; }
        }

        [Category("Data")]
        [DefaultValue(0d)]
        public double Minimum
        {
            get { return _minimum; }
            set { _minimum = value; }
        }

        [Category("Data")]
        [DefaultValue(100d)]
        public double Maximum
        {
            get { return _maximum; }
            set { _maximum = value; }
        }

        /// <summary>Dial colour; empty takes the slot of this indicator in the chart palette.</summary>
        [Category("Fluent")]
        [DefaultValue(typeof(Color), "")]
        public Color Color
        {
            get { return _color; }
            set { _color = value; }
        }

        /// <summary>Scale of the dial radius relative to the largest dial, 0.2..1.</summary>
        [Category("Fluent")]
        [DefaultValue(1d)]
        public double RadiusRatio
        {
            get { return _radiusRatio; }
            set { _radiusRatio = ChartMath.Coerce(value, 1d, 0.2d, 1d); }
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return string.IsNullOrEmpty(_name) ? base.ToString() : _name;
        }
    }

    /// <summary>A collection of gauge dials.</summary>
    public class FluentGaugeIndicatorCollection : Collection<FluentGaugeIndicator>
    {
        /// <summary>Raised after the collection changed.</summary>
        public event EventHandler Changed;

        /// <inheritdoc/>
        protected override void InsertItem(int index, FluentGaugeIndicator item)
        {
            base.InsertItem(index, item);
            Raise();
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, FluentGaugeIndicator item)
        {
            base.SetItem(index, item);
            Raise();
        }

        /// <inheritdoc/>
        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            Raise();
        }

        /// <inheritdoc/>
        protected override void ClearItems()
        {
            base.ClearItems();
            Raise();
        }

        private void Raise()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>A colour stop on the gauge ring; <see cref="Offset"/> runs from 0 to 1 over the dial.</summary>
    public class FluentGaugeStop
    {
        private double _offset;
        private Color _color = Color.Empty;

        /// <summary>Creates a stop at 0.</summary>
        public FluentGaugeStop()
        {
        }

        /// <summary>Creates a stop at the given offset.</summary>
        public FluentGaugeStop(double offset, Color color)
        {
            _offset = offset;
            _color = color;
        }

        [Category("Fluent")]
        [DefaultValue(0d)]
        public double Offset
        {
            get { return _offset; }
            set { _offset = value; }
        }

        [Category("Fluent")]
        [DefaultValue(typeof(Color), "")]
        public Color Color
        {
            get { return _color; }
            set { _color = value; }
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return Offset.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    /// <summary>A collection of gauge stops; offsets are sorted ascending when read.</summary>
    public class FluentGaugeStopCollection : Collection<FluentGaugeStop>
    {
        /// <summary>Raised after the collection changed.</summary>
        public event EventHandler Changed;

        /// <inheritdoc/>
        protected override void InsertItem(int index, FluentGaugeStop item)
        {
            base.InsertItem(index, item);
            Raise();
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, FluentGaugeStop item)
        {
            base.SetItem(index, item);
            Raise();
        }

        /// <inheritdoc/>
        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            Raise();
        }

        /// <inheritdoc/>
        protected override void ClearItems()
        {
            base.ClearItems();
            Raise();
        }

        private void Raise()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}

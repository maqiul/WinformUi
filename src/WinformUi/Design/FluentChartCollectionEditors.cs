using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Design;
using WinformUi.Controls;

namespace WinformUi.Design
{
    /// <summary>Collection editor for chart series rows; a new row is a plain series.</summary>
    public sealed class FluentChartSeriesCollectionEditor : FluentCollectionEditor
    {
        /// <summary>The type a new row is built as.</summary>
        protected override Type ItemType
        {
            get { return typeof(FluentChartSeries); }
        }

        /// <summary>Window title in the running language.</summary>
        protected override string Caption()
        {
            return FluentDesignSupport.Text("Series", "序列");
        }

        /// <summary>Builds a new series.</summary>
        protected override object CreateItem()
        {
            return new FluentChartSeries();
        }
    }

    /// <summary>Collection editor for radar indicators.</summary>
    public sealed class FluentChartRadarIndicatorCollectionEditor : FluentCollectionEditor
    {
        /// <summary>The type a new row is built as.</summary>
        protected override Type ItemType
        {
            get { return typeof(FluentChartRadarIndicator); }
        }

        /// <summary>Window title in the running language.</summary>
        protected override string Caption()
        {
            return FluentDesignSupport.Text("Radar Indicators", "雷达指标");
        }

        /// <summary>Builds a new indicator.</summary>
        protected override object CreateItem()
        {
            return new FluentChartRadarIndicator();
        }
    }

    /// <summary>Collection editor for gauge dials.</summary>
    public sealed class FluentChartGaugeIndicatorCollectionEditor : FluentCollectionEditor
    {
        /// <summary>The type a new row is built as.</summary>
        protected override Type ItemType
        {
            get { return typeof(FluentGaugeIndicator); }
        }

        /// <summary>Window title in the running language.</summary>
        protected override string Caption()
        {
            return FluentDesignSupport.Text("Gauge Dials", "仪表盘面");
        }

        /// <summary>Builds a new dial.</summary>
        protected override object CreateItem()
        {
            return new FluentGaugeIndicator();
        }
    }

    /// <summary>Collection editor for gauge colour stops.</summary>
    public sealed class FluentChartGaugeStopCollectionEditor : FluentCollectionEditor
    {
        /// <summary>The type a new row is built as.</summary>
        protected override Type ItemType
        {
            get { return typeof(FluentGaugeStop); }
        }

        /// <summary>Window title in the running language.</summary>
        protected override string Caption()
        {
            return FluentDesignSupport.Text("Colour Stops", "颜色停靠点");
        }

        /// <summary>Builds a new stop.</summary>
        protected override object CreateItem()
        {
            return new FluentGaugeStop();
        }
    }

    /// <summary>Collection editor for sankey nodes.</summary>
    public sealed class FluentChartSankeyNodeCollectionEditor : FluentCollectionEditor
    {
        /// <summary>The type a new row is built as.</summary>
        protected override Type ItemType
        {
            get { return typeof(FluentChartSankeyNode); }
        }

        /// <summary>Window title in the running language.</summary>
        protected override string Caption()
        {
            return FluentDesignSupport.Text("Sankey Nodes", "桑基节点");
        }

        /// <summary>Builds a new node.</summary>
        protected override object CreateItem()
        {
            return new FluentChartSankeyNode();
        }
    }

    /// <summary>Collection editor for sankey links.</summary>
    public sealed class FluentChartSankeyLinkCollectionEditor : FluentCollectionEditor
    {
        /// <summary>The type a new row is built as.</summary>
        protected override Type ItemType
        {
            get { return typeof(FluentChartSankeyLink); }
        }

        /// <summary>Window title in the running language.</summary>
        protected override string Caption()
        {
            return FluentDesignSupport.Text("Sankey Links", "桑基链路");
        }

        /// <summary>Builds a new link.</summary>
        protected override object CreateItem()
        {
            return new FluentChartSankeyLink();
        }
    }

    /// <summary>Collection editor for heat map cells stored as a list of cell rows.</summary>
    public sealed class FluentChartHeatCellCollectionEditor : FluentCollectionEditor
    {
        /// <summary>The type a new row is built as.</summary>
        protected override Type ItemType
        {
            get { return typeof(FluentChartHeatCell); }
        }

        /// <summary>Window title in the running language.</summary>
        protected override string Caption()
        {
            return FluentDesignSupport.Text("Heat Cells", "热力单元格");
        }

        /// <summary>Builds a new cell.</summary>
        protected override object CreateItem()
        {
            return new FluentChartHeatCell();
        }

        /// <summary>Only cell lists are edited; matrix and jagged arrays keep the default behaviour.</summary>
        protected override bool CanEdit(IList list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && !(list[i] is FluentChartHeatCell))
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>Collection editor for hierarchy children; a new row is a leaf node.</summary>
    public sealed class FluentChartHierarchyNodeCollectionEditor : FluentCollectionEditor
    {
        /// <summary>The type a new row is built as.</summary>
        protected override Type ItemType
        {
            get { return typeof(FluentChartHierarchyNode); }
        }

        /// <summary>Window title in the running language.</summary>
        protected override string Caption()
        {
            return FluentDesignSupport.Text("Hierarchy Nodes", "层级节点");
        }

        /// <summary>Builds a new leaf node.</summary>
        protected override object CreateItem()
        {
            return new FluentChartHierarchyNode();
        }
    }
}

using System;
using System.ComponentModel;
using System.IO;
using System.Windows.Forms;
#if NETFRAMEWORK
using System.ComponentModel.Design;
using System.Drawing.Design;
using System.Windows.Forms.Design;
#else
using Microsoft.DotNet.DesignTools.Designers;
using Microsoft.DotNet.DesignTools.Designers.Actions;
#endif

namespace WinformUi.Design
{
    /// <summary>
    /// Smart tags shared by the chart family: edit the collection that feeds the chart, fill it with
    /// demo data, reset the zoom window on Cartesian charts and export the current picture as PNG.
    /// </summary>
    public class FluentChartControlDesigner : ControlDesigner
    {
        private DesignerActionListCollection _lists;

        /// <summary>The list matching the chart on the surface, built once and kept.</summary>
        public override DesignerActionListCollection ActionLists
        {
            get
            {
                if (_lists == null)
                {
                    _lists = new DesignerActionListCollection();
                    _lists.AddRange(base.ActionLists);
                    if (Component is Controls.FluentChartBase)
                    {
                        _lists.Add(new FluentChartActionList(this, Component));
                    }
                }

                return _lists;
            }
        }
    }

    /// <summary>Smart tags of a chart control.</summary>
    public class FluentChartActionList : DesignerActionList
    {
        private readonly FluentChartControlDesigner _designer;

        public FluentChartActionList(FluentChartControlDesigner designer, IComponent component)
            : base(component)
        {
            _designer = designer;
        }

        private string DataPropertyName
        {
            get
            {
                object c = Component;
                if (c is Controls.FluentLineChart || c is Controls.FluentBarChart || c is Controls.FluentScatterChart || c is Controls.FluentRadarChart)
                {
                    return "Series";
                }

                if (c is Controls.FluentGaugeChart)
                {
                    return "Indicators";
                }

                if (c is Controls.FluentSankeyChart)
                {
                    return "Nodes";
                }

                if (c is Controls.FluentHeatmapChart)
                {
                    return "Cells";
                }

                return string.Empty;
            }
        }

        private bool IsZoomChart
        {
            get { return Component is Controls.FluentChartZoomBase; }
        }

        /// <summary>Opens the collection editor that feeds the chart.</summary>
        public void InvokeDataDialog()
        {
            string name = DataPropertyName;
            if (name.Length > 0)
            {
                FluentDesignSupport.InvokeEditor(_designer, Component, name);
            }
        }

        /// <summary>Opens the sankey links editor.</summary>
        public void InvokeLinksDialog()
        {
            if (Component is Controls.FluentSankeyChart)
            {
                FluentDesignSupport.InvokeEditor(_designer, Component, "Links");
            }
        }

        /// <summary>Fills the chart with its built-in demo rows.</summary>
        public void InvokeApplyDemoData()
        {
            var chart = Component as Controls.FluentChartBase;
            if (chart == null)
            {
                return;
            }

            System.Reflection.MethodInfo method = chart.GetType().GetMethod("ApplyDemoData",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (method != null)
            {
                method.Invoke(chart, null);
            }

            chart.Refresh();
        }

        /// <summary>Restores the full zoom window.</summary>
        public void InvokeResetZoom()
        {
            var zoom = Component as Controls.FluentChartZoomBase;
            if (zoom != null)
            {
                zoom.ResetZoom();
            }
        }

        /// <summary>Exports the chart as a PNG file.</summary>
        public void InvokeExportPng()
        {
            var chart = Component as Controls.FluentChartBase;
            if (chart == null)
            {
                return;
            }

            using (var dialog = new SaveFileDialog())
            {
                dialog.Filter = "PNG|*.png";
                dialog.FileName = "chart.png";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    int w = Math.Max(320, chart.Width);
                    int h = Math.Max(200, chart.Height);
                    chart.SavePng(dialog.FileName, w, h);
                }
            }
        }

        /// <summary>The rows the tag shows.</summary>
        public override DesignerActionItemCollection GetSortedActionItems()
        {
            var items = new DesignerActionItemCollection();
            string data = FluentDesignSupport.Text("Data", "数据");
            items.Add(new DesignerActionHeaderItem(data));
            string prop = DataPropertyName;
            if (prop == "Series")
            {
                items.Add(new DesignerActionMethodItem(this, "InvokeDataDialog",
                    FluentDesignSupport.Text("Edit Series…", "编辑序列…"), data,
                    FluentDesignSupport.Text("Opens the series collection editor.", "打开序列集合编辑器。"), true));
            }
            else if (prop == "Indicators")
            {
                items.Add(new DesignerActionMethodItem(this, "InvokeDataDialog",
                    FluentDesignSupport.Text("Edit Dials…", "编辑盘面…"), data,
                    FluentDesignSupport.Text("Opens the dial collection editor.", "打开盘面集合编辑器。"), true));
            }
            else if (prop == "Nodes")
            {
                items.Add(new DesignerActionMethodItem(this, "InvokeDataDialog",
                    FluentDesignSupport.Text("Edit Nodes…", "编辑节点…"), data,
                    FluentDesignSupport.Text("Opens the node collection editor.", "打开节点集合编辑器。"), true));
                items.Add(new DesignerActionMethodItem(this, "InvokeLinksDialog",
                    FluentDesignSupport.Text("Edit Links…", "编辑链路…"), data,
                    FluentDesignSupport.Text("Opens the link collection editor.", "打开链路集合编辑器。"), true));
            }
            else if (prop == "Cells")
            {
                items.Add(new DesignerActionMethodItem(this, "InvokeDataDialog",
                    FluentDesignSupport.Text("Edit Cells…", "编辑单元格…"), data,
                    FluentDesignSupport.Text("Opens the cell collection editor when Cells holds a cell list.", "当 Cells 为单元格列表时打开集合编辑器。"), true));
            }

            items.Add(new DesignerActionMethodItem(this, "InvokeApplyDemoData",
                FluentDesignSupport.Text("Apply Demo Data", "套用演示数据"), data,
                FluentDesignSupport.Text("Fills the chart with its built-in demo rows.", "填入内置演示数据。"), true));

            string view = FluentDesignSupport.Text("View", "视图");
            items.Add(new DesignerActionHeaderItem(view));
            if (IsZoomChart)
            {
                items.Add(new DesignerActionMethodItem(this, "InvokeResetZoom",
                    FluentDesignSupport.Text("Reset Zoom", "重置缩放"), view,
                    FluentDesignSupport.Text("Restores the full zoom window.", "恢复完整缩放窗口。"), true));
            }

            items.Add(new DesignerActionMethodItem(this, "InvokeExportPng",
                FluentDesignSupport.Text("Export PNG…", "导出 PNG…"), view,
                FluentDesignSupport.Text("Saves the current chart picture as a PNG file.", "将当前图表保存为 PNG 文件。"), true));
            return items;
        }
    }
}

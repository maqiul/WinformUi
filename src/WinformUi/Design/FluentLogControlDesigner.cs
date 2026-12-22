using System;
using System.ComponentModel;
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
    /// Smart tags for the two log controls: the ledger offers its entry collection, its colour overrides
    /// and the strip switches, the window offers its colours and its own behaviour. Both reach the same
    /// collection editors the property grid does.
    /// </summary>
    public class FluentLogControlDesigner : ControlDesigner
    {
        private DesignerActionListCollection _lists;

        /// <summary>The list matching the control on the surface, built once and kept.</summary>
        public override DesignerActionListCollection ActionLists
        {
            get
            {
                if (_lists == null)
                {
                    _lists = new DesignerActionListCollection();
                    _lists.AddRange(base.ActionLists);
                    if (Component is Controls.FluentLogView)
                    {
                        _lists.Add(new FluentLogViewActionList(this, Component));
                    }
                    else if (Component is Controls.FluentConsole)
                    {
                        _lists.Add(new FluentConsoleActionList(this, Component));
                    }
                }

                return _lists;
            }
        }
    }

    /// <summary>Smart tags of the ledger.</summary>
    public class FluentLogViewActionList : DesignerActionList
    {
        private bool _boundMode;
        private readonly FluentLogControlDesigner _designer;

        public FluentLogViewActionList(FluentLogControlDesigner designer, IComponent component)
            : base(component)
        {
            _designer = designer;
            _boundMode = FluentDesignSupport.HasValue(component, "DataSource");
        }

        /// <summary>Whether the rows come from a collection on the form rather than from the ledger itself.</summary>
        public bool BoundMode
        {
            get { return _boundMode || FluentDesignSupport.HasValue(Component, "DataSource"); }
            set
            {
                _boundMode = value;
                if (!value)
                {
                    FluentDesignSupport.SetValue(Component, "DataSource", null);
                }
            }
        }

        /// <summary>The bound collection.</summary>
        [AttributeProvider(typeof(IListSource))]
        [TypeConverter(typeof(DataSourceReferenceConverter))]
        public object DataSource
        {
            get { return FluentDesignSupport.GetValue(Component, "DataSource"); }
            set { FluentDesignSupport.SetValue(Component, "DataSource", value); }
        }

        /// <summary>Shows the strip of editors above the rows.</summary>
        public bool ShowToolbar
        {
            get { return (bool)FluentDesignSupport.GetValue(Component, "ShowToolbar"); }
            set { FluentDesignSupport.SetValue(Component, "ShowToolbar", value); }
        }

        /// <summary>Keeps the newest entry on screen.</summary>
        public bool FollowTail
        {
            get { return (bool)FluentDesignSupport.GetValue(Component, "IsAutoScroll"); }
            set { FluentDesignSupport.SetValue(Component, "IsAutoScroll", value); }
        }

        /// <summary>Opens the entry collection editor.</summary>
        public void InvokeEntriesDialog()
        {
            FluentDesignSupport.InvokeEditor(_designer, Component, "Entries");
        }

        /// <summary>Opens the per-severity colour editor.</summary>
        public void InvokeLevelColorsDialog()
        {
            FluentDesignSupport.InvokeEditor(_designer, Component, "LevelColors");
        }

        /// <summary>The rows the tag shows.</summary>
        public override DesignerActionItemCollection GetSortedActionItems()
        {
            var items = new DesignerActionItemCollection();
            items.Add(new DesignerActionPropertyItem("BoundMode",
                FluentDesignSupport.Text("Use Data Bound Entries", "使用数据绑定条目"), string.Empty,
                FluentDesignSupport.Text("Switch between a bound source and the entries this ledger keeps.", "在绑定数据源与台账自持条目之间切换。")));
            string cat = BoundMode
                ? FluentDesignSupport.Text("Bound Mode", "绑定模式")
                : FluentDesignSupport.Text("Unbound Mode", "未绑定模式");
            items.Add(new DesignerActionHeaderItem(cat));
            if (BoundMode)
            {
                items.Add(new DesignerActionPropertyItem("DataSource",
                    FluentDesignSupport.Text("Choose Data Source", "选择数据源"), cat,
                    FluentDesignSupport.Text("A collection of entries on this form (BindingSource, a List…).", "本窗体上的条目集合(BindingSource、List 等)。")));
            }
            else
            {
                items.Add(new DesignerActionMethodItem(this, "InvokeEntriesDialog",
                    FluentDesignSupport.Text("Edit Entries…", "编辑条目…"), cat,
                    FluentDesignSupport.Text("Opens the entry collection editor.", "打开条目集合编辑器。"), true));
            }

            string look = FluentDesignSupport.Text("Appearance", "外观");
            items.Add(new DesignerActionHeaderItem(look));
            items.Add(new DesignerActionMethodItem(this, "InvokeLevelColorsDialog",
                FluentDesignSupport.Text("Edit Level Colours…", "编辑级别配色…"), look,
                FluentDesignSupport.Text("Overrides the colours severities are drawn in.", "覆盖各级别绘制所用的颜色。"), true));
            items.Add(new DesignerActionPropertyItem("ShowToolbar",
                FluentDesignSupport.Text("Show Toolbar", "显示工具条"), look,
                FluentDesignSupport.Text("The strip with the filter, the levels and the commands.", "带筛选、级别与命令的条。")));
            items.Add(new DesignerActionPropertyItem("FollowTail",
                FluentDesignSupport.Text("Follow the Tail", "跟随最新"), look,
                FluentDesignSupport.Text("Keeps the newest entry on screen until the reader scrolls away.", "保持显示最新条目，直到阅读者向上滚动。")));
            return items;
        }
    }

    /// <summary>Smart tags of the streaming window.</summary>
    public class FluentConsoleActionList : DesignerActionList
    {
        private readonly FluentLogControlDesigner _designer;

        public FluentConsoleActionList(FluentLogControlDesigner designer, IComponent component)
            : base(component)
        {
            _designer = designer;
        }

        /// <summary>Puts a timestamp in front of every line.</summary>
        public bool ShowTimestamp
        {
            get { return (bool)FluentDesignSupport.GetValue(Component, "ShowTimestamp"); }
            set { FluentDesignSupport.SetValue(Component, "ShowTimestamp", value); }
        }

        /// <summary>Keeps the newest line on screen.</summary>
        public bool FollowTail
        {
            get { return (bool)FluentDesignSupport.GetValue(Component, "IsAutoScroll"); }
            set { FluentDesignSupport.SetValue(Component, "IsAutoScroll", value); }
        }

        /// <summary>How escape sequences in the text are treated.</summary>
        public Controls.FluentAnsiRendering AnsiRendering
        {
            get { return (Controls.FluentAnsiRendering)FluentDesignSupport.GetValue(Component, "AnsiRendering"); }
            set { FluentDesignSupport.SetValue(Component, "AnsiRendering", value); }
        }

        /// <summary>Opens the per-severity colour editor.</summary>
        public void InvokeLevelColorsDialog()
        {
            FluentDesignSupport.InvokeEditor(_designer, Component, "LevelColors");
        }

        /// <summary>The rows the tag shows.</summary>
        public override DesignerActionItemCollection GetSortedActionItems()
        {
            var items = new DesignerActionItemCollection();
            string cat = FluentDesignSupport.Text("Window", "窗口");
            items.Add(new DesignerActionHeaderItem(cat));
            items.Add(new DesignerActionMethodItem(this, "InvokeLevelColorsDialog",
                FluentDesignSupport.Text("Edit Level Colours…", "编辑级别配色…"), cat,
                FluentDesignSupport.Text("Overrides the colours severities are written in, history included.", "覆盖各级别写入所用的颜色，含已有历史。"), true));
            items.Add(new DesignerActionPropertyItem("ShowTimestamp",
                FluentDesignSupport.Text("Show Timestamp", "显示时间戳"), cat,
                FluentDesignSupport.Text("Prefixes every line with the time it arrived.", "每行前加上到达时间。")));
            items.Add(new DesignerActionPropertyItem("AnsiRendering",
                FluentDesignSupport.Text("ANSI Handling", "ANSI 处理"), cat,
                FluentDesignSupport.Text("Off ignores, Strip removes and Parse honours escape sequences.", "Off 忽略、Strip 去除、Parse 解析转义序列。")));
            items.Add(new DesignerActionPropertyItem("FollowTail",
                FluentDesignSupport.Text("Follow the Tail", "跟随最新"), cat,
                FluentDesignSupport.Text("Keeps the newest line on screen until the reader scrolls away.", "保持显示最新行，直到阅读者向上滚动。")));
            return items;
        }
    }

    /// <summary>
    /// The handful of moves both log tags make: read and write a property through its descriptor, and
    /// open that property's editor in whichever designer is hosting the surface.
    /// </summary>
    internal static class FluentDesignSupport
    {
        /// <summary>The wording for the culture the interface is running in.</summary>
        public static string Text(string english, string chinese)
        {
            return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? chinese : english;
        }

        public static object GetValue(object component, string name)
        {
            PropertyDescriptor pd = TypeDescriptor.GetProperties(component)[name];
            return pd != null ? pd.GetValue(component) : null;
        }

        public static void SetValue(object component, string name, object value)
        {
            PropertyDescriptor pd = TypeDescriptor.GetProperties(component)[name];
            if (pd != null)
            {
                pd.SetValue(component, value);
            }
        }

        public static bool HasValue(object component, string name)
        {
            return GetValue(component, name) != null;
        }

        /// <summary>
        /// Opens a property's editor. The in-process designer hands the value to the editor itself; the
        /// out-of-process one cannot build a System.Design editor here, so the request goes to the client,
        /// which shows the same dialog the property grid's button would.
        /// </summary>
#if NETFRAMEWORK
        public static void InvokeEditor(ComponentDesigner designer, object component, string name)
        {
            PropertyDescriptor pd = TypeDescriptor.GetProperties(component)[name];
            if (pd == null)
            {
                return;
            }

            UITypeEditor editor = pd.GetEditor(typeof(UITypeEditor)) as UITypeEditor;
            if (editor != null)
            {
                editor.EditValue(new EditorContext((IComponent)component, pd), ((IComponent)component).Site, pd.GetValue(component));
            }
        }
#else
        public static void InvokeEditor(ComponentDesigner designer, object component, string name)
        {
            if (designer != null)
            {
                designer.InvokePropertyEditor(name);
            }
        }
#endif

#if NETFRAMEWORK
        /// <summary>The context a property editor asks for when the smart tag opens it by hand.</summary>
        private sealed class EditorContext : ITypeDescriptorContext
        {
            private readonly IComponent _component;
            private readonly PropertyDescriptor _pd;

            public EditorContext(IComponent component, PropertyDescriptor pd)
            {
                _component = component;
                _pd = pd;
            }

            public IContainer Container
            {
                get { return _component.Site != null ? _component.Site.Container : null; }
            }

            public object Instance
            {
                get { return _component; }
            }

            public PropertyDescriptor PropertyDescriptor
            {
                get { return _pd; }
            }

            public object GetService(Type serviceType)
            {
                return _component.Site != null ? _component.Site.GetService(serviceType) : null;
            }

            public bool OnComponentChanging()
            {
                return true;
            }

            public void OnComponentChanged()
            {
            }
        }
#endif
    }
}

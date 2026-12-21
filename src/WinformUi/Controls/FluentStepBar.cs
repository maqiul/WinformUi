using System;
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>State painted onto the current step of a <see cref="FluentStepBar"/>.</summary>
    public enum FluentStepStatus
    {
        /// <summary>The step is in progress.</summary>
        Progress,

        /// <summary>The whole walk finished successfully.</summary>
        Success,

        /// <summary>The current step failed.</summary>
        Error
    }

    /// <summary>Direction a <see cref="FluentStepBar"/> walks its steps in.</summary>
    public enum FluentStepBarOrientation
    {
        /// <summary>Steps run left to right, captions under each marker.</summary>
        Horizontal,

        /// <summary>Steps run top to bottom, captions right of each marker.</summary>
        Vertical
    }

    /// <summary>
    /// Caption or description list of a <see cref="FluentStepBar"/>. Mutating it through the members
    /// declared here repaints the owner, so steps can be filled in at run time without calling
    /// <see cref="Control.Invalidate()"/> yourself.
    /// </summary>
    public sealed class FluentStepCollection : StringCollection, IList
    {
        private readonly Action _changed;

        internal FluentStepCollection(Action changed)
        {
            _changed = changed;
        }

        /// <summary>Appends one entry.</summary>
        public new int Add(string value)
        {
            int index = base.Add(value);
            Raise();
            return index;
        }

        /// <summary>Appends several entries and repaints once.</summary>
        public new void AddRange(string[] value)
        {
            base.AddRange(value);
            Raise();
        }

        /// <summary>Inserts an entry at the given position.</summary>
        public new void Insert(int index, string value)
        {
            base.Insert(index, value);
            Raise();
        }

        /// <summary>Removes the first matching entry.</summary>
        public new void Remove(string value)
        {
            base.Remove(value);
            Raise();
        }

        /// <summary>Removes the entry at the given position.</summary>
        public new void RemoveAt(int index)
        {
            base.RemoveAt(index);
            Raise();
        }

        /// <summary>Empties the list.</summary>
        public new void Clear()
        {
            base.Clear();
            Raise();
        }

        /// <summary>Reads or replaces one entry.</summary>
        public new string this[int index]
        {
            get { return base[index]; }
            set
            {
                base[index] = value;
                Raise();
            }
        }

        private void Raise()
        {
            if (_changed != null)
            {
                _changed();
            }
        }

        // StringCollection carries an explicit non-generic IList that the hiding members above do
        // not touch, and the designer's collection editor drives the list through exactly that
        // interface. Re-implementing it here routes both paths through the notifying members.
        int IList.Add(object value)
        {
            return Add(Cast(value));
        }

        void IList.Clear()
        {
            Clear();
        }

        bool IList.Contains(object value)
        {
            string text = value as string;
            return text != null && Contains(text);
        }

        void ICollection.CopyTo(Array array, int index)
        {
            string[] items = new string[Count];
            CopyTo(items, 0);
            for (int i = 0; i < items.Length; i++)
            {
                array.SetValue(items[i], index + i);
            }
        }

        int IList.IndexOf(object value)
        {
            string text = value as string;
            return text == null ? -1 : IndexOf(text);
        }

        void IList.Insert(int index, object value)
        {
            Insert(index, Cast(value));
        }

        bool IList.IsFixedSize
        {
            get { return false; }
        }

        bool IList.IsReadOnly
        {
            get { return false; }
        }

        object IList.this[int index]
        {
            get { return this[index]; }
            set { this[index] = Cast(value); }
        }

        void IList.Remove(object value)
        {
            Remove(Cast(value));
        }

        void IList.RemoveAt(int index)
        {
            RemoveAt(index);
        }

        int ICollection.Count
        {
            get { return Count; }
        }

        bool ICollection.IsSynchronized
        {
            get { return false; }
        }

        object ICollection.SyncRoot
        {
            get { return this; }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            // Casting to IEnumerable would land back on this method: re-implementing the interface
            // redirects the whole map to this type. The public StringEnumerator is a struct that
            // does not implement the interface on every target, so a snapshot is handed out.
            string[] items = new string[Count];
            CopyTo(items, 0);
            return items.GetEnumerator();
        }

        private static string Cast(object value)
        {
            if (value == null)
            {
                return null;
            }

            string text = value as string;
            if (text == null)
            {
                throw new ArgumentException("A step entry has to be a string.", "value");
            }

            return text;
        }
    }

    /// <summary>
    /// Wizard-style progress strip: numbered markers joined by a line, with a caption and
    /// optional description per step.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultProperty("StepIndex")]
    public class FluentStepBar : FluentControlBase
    {
        /// <summary>The walk reads as a group of steps; the markers themselves are drawn.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.Grouping; }
        }

        private const int MarkerSize = 28;
        private const float MarkerFontSize = 11f;

        private readonly FluentStepCollection _steps;
        private readonly FluentStepCollection _descriptions;
        private int _stepIndex;
        private FluentStepStatus _status = FluentStepStatus.Progress;
        private FluentStepBarOrientation _orientation = FluentStepBarOrientation.Horizontal;
        private bool _showDescriptions = true;

        public FluentStepBar()
        {
            Size = new Size(520, 92);
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
            _steps = new FluentStepCollection(OnStepListChanged);
            _descriptions = new FluentStepCollection(OnStepListChanged);
        }

        /// <summary>Caption of every step, in order.</summary>
        [Category("Data")]
        [Description("Caption of every step, in order.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Editor("System.Windows.Forms.Design.ListControlStringCollectionEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor")]
        public FluentStepCollection Steps
        {
            get { return _steps; }
        }

        /// <summary>Optional second line under each step caption.</summary>
        [Category("Data")]
        [Description("Optional second line under each step caption.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Editor("System.Windows.Forms.Design.ListControlStringCollectionEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor")]
        public FluentStepCollection Descriptions
        {
            get { return _descriptions; }
        }

        /// <summary>
        /// Zero-based index of the current step; earlier steps read as finished. Assigning a negative
        /// value stores 0, and a value past the last step paints the last step rather than marking the
        /// whole walk as finished.
        /// </summary>
        [DefaultValue(0)]
        [Category("Data")]
        [Description("Zero-based index of the current step; earlier steps read as finished.")]
        public int StepIndex
        {
            get { return _stepIndex; }
            set
            {
                _stepIndex = Math.Max(0, value);
                Invalidate();
            }
        }

        /// <summary>How the current step is marked.</summary>
        [DefaultValue(FluentStepStatus.Progress)]
        [Category("Fluent")]
        [Description("How the current step is marked.")]
        public FluentStepStatus Status
        {
            get { return _status; }
            set { _status = value; Invalidate(); }
        }

        [DefaultValue(FluentStepBarOrientation.Horizontal)]
        [Category("Fluent")]
        [Description("Whether the steps run sideways or top to bottom.")]
        public FluentStepBarOrientation Orientation
        {
            get { return _orientation; }
            set { _orientation = value; Invalidate(); }
        }

        /// <summary>Paints the description line where one was supplied.</summary>
        [DefaultValue(true)]
        [Category("Fluent")]
        [Description("Paints the description line where one was supplied.")]
        public bool ShowDescriptions
        {
            get { return _showDescriptions; }
            set { _showDescriptions = value; Invalidate(); }
        }

        private int Count
        {
            get { return Math.Max(1, _steps.Count); }
        }

        /// <summary>The step the paint paths treat as current, held to the last step that exists.</summary>
        private int CurrentStep
        {
            get { return Math.Min(_stepIndex, Math.Max(0, _steps.Count - 1)); }
        }

        private void OnStepListChanged()
        {
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            if (_steps.Count == 0)
            {
                return;
            }

            if (_orientation == FluentStepBarOrientation.Horizontal)
            {
                PaintHorizontal(g);
            }
            else
            {
                PaintVertical(g);
            }
        }

        private void PaintHorizontal(Graphics g)
        {
            int count = Count;
            int marker = Scale(MarkerSize);
            int centerY = marker / 2 + Scale(4);
            int first = Width / (count * 2);
            int step = count > 1 ? (Width - first * 2) / (count - 1) : 0;

            using (var pen = new Pen(ControlHelper.BlendOverParent(this, Palette.DividerStrokeDefault), ScaleF(2f)))
            {
                for (int i = 0; i < count - 1; i++)
                {
                    int x = first + i * step + marker / 2;
                    int to = first + (i + 1) * step - marker / 2;
                    if (i < CurrentStep || _status == FluentStepStatus.Success)
                    {
                        pen.Color = ControlHelper.BlendOverParent(this, Palette.SystemAccentColorPrimary);
                    }
                    else
                    {
                        pen.Color = ControlHelper.BlendOverParent(this, Palette.DividerStrokeDefault);
                    }

                    g.DrawLine(pen, x, centerY, Math.Max(x, to), centerY);
                }
            }

            for (int i = 0; i < count; i++)
            {
                Point center = new Point(first + i * step, centerY);
                PaintMarker(g, center, i);
                int textWidth = step > 0 ? Math.Max(60, step - Scale(8)) : Width / count;
                var caption = new RectangleF(center.X - textWidth / 2f, centerY + marker / 2f + Scale(6), textWidth, Scale(18));
                PaintCaption(g, i, caption, textWidth, centerY + marker / 2f + Scale(6));
            }
        }

        private void PaintVertical(Graphics g)
        {
            int count = Count;
            int marker = Scale(MarkerSize);
            int first = Height / (count * 2);
            int step = count > 1 ? (Height - first * 2) / (count - 1) : 0;
            int x = marker / 2 + Scale(4);

            using (var pen = new Pen(ControlHelper.BlendOverParent(this, Palette.DividerStrokeDefault), ScaleF(2f)))
            {
                for (int i = 0; i < count - 1; i++)
                {
                    int y = first + i * step + marker / 2;
                    int to = first + (i + 1) * step - marker / 2;
                    pen.Color = i < CurrentStep || _status == FluentStepStatus.Success
                        ? ControlHelper.BlendOverParent(this, Palette.SystemAccentColorPrimary)
                        : ControlHelper.BlendOverParent(this, Palette.DividerStrokeDefault);
                    g.DrawLine(pen, x, y, x, Math.Max(y, to));
                }
            }

            for (int i = 0; i < count; i++)
            {
                Point center = new Point(x, first + i * step);
                PaintMarker(g, center, i);
                int textWidth = Math.Max(60, Width - x - marker);
                var caption = new RectangleF(x + marker / 2f + Scale(10), center.Y - Scale(10), textWidth, Scale(18));
                PaintCaption(g, i, caption, textWidth, center.Y - Scale(10));
            }
        }

        private void PaintMarker(Graphics g, Point center, int index)
        {
            int marker = Scale(MarkerSize);
            var bounds = new RectangleF(center.X - marker / 2f, center.Y - marker / 2f, marker, marker);
            bool done = index < CurrentStep || _status == FluentStepStatus.Success;
            bool current = index == CurrentStep && _status != FluentStepStatus.Success;
            bool failed = current && _status == FluentStepStatus.Error;

            Color fill;
            Color content;
            if (failed)
            {
                fill = Palette.SystemFillCritical;
                content = Color.White;
            }
            else if (done || current)
            {
                fill = Palette.SystemAccentColorPrimary;
                content = Palette.TextOnAccentPrimary;
            }
            else
            {
                fill = ControlHelper.BlendOverParent(this, Palette.ControlFillSecondary);
                content = Enabled ? Palette.TextFillSecondary : Palette.TextFillDisabled;
            }

            using (var brush = new SolidBrush(ControlHelper.BlendOverParent(this, fill)))
            {
                g.FillEllipse(brush, bounds);
            }

            if (!done && !current)
            {
                using (var pen = new Pen(ControlHelper.BlendOverParent(this, Palette.ControlStrokeDefault), 1f))
                {
                    g.DrawEllipse(pen, RectangleF.Inflate(bounds, -0.5f, -0.5f));
                }
            }

            string glyph = done && !current
                ? FluentGraphics.Glyph((int)SymbolRegular.Checkmark24)
                : (index + 1).ToString();
            Font font = done && !current ? FluentTypography.IconRegular(MarkerFontSize * 0.75f) : FluentTypography.BodyStrong;
            if (done && !current)
            {
                FluentGraphics.DrawGlyph(g, glyph, font, content, bounds);
            }
            else
            {
                using (var brush = new SolidBrush(content))
                using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.DrawString(glyph, font, brush, bounds, format);
                }
            }
        }

        private void PaintCaption(Graphics g, int index, RectangleF caption, int textWidth, float top)
        {
            bool reached = index <= CurrentStep || _status == FluentStepStatus.Success;
            Color titleColor = !Enabled
                ? Palette.TextFillDisabled
                : reached ? Palette.TextFillPrimary : Palette.TextFillSecondary;
            string title = index < _steps.Count ? _steps[index] : string.Empty;
            using (var format = new StringFormat { Alignment = _orientation == FluentStepBarOrientation.Horizontal ? StringAlignment.Center : StringAlignment.Near, LineAlignment = StringAlignment.Near, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                FluentGraphics.DrawText(g, title, FluentTypography.BodyStrong, titleColor, caption, format);
            }

            if (!_showDescriptions || index >= _descriptions.Count)
            {
                return;
            }

            var detail = new RectangleF(caption.X, top + Scale(18), textWidth, Scale(16));
            using (var format = new StringFormat { Alignment = _orientation == FluentStepBarOrientation.Horizontal ? StringAlignment.Center : StringAlignment.Near, LineAlignment = StringAlignment.Near, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                FluentGraphics.DrawText(g, _descriptions[index], FluentTypography.Caption, Palette.TextFillSecondary, detail, format);
            }
        }
    }
}

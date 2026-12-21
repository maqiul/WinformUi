using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Fluent list box with per-item checked, unchecked and indeterminate states.</summary>
    [System.ComponentModel.ToolboxItem(true)]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentListControlDesigner))]
    public class FluentCheckedListBox : FluentListBox
    {
        // The states ride along in a positional list rather than a dictionary keyed by index: an
        // index key silently re-labels every row below an insertion point, which moves the checks
        // onto the wrong items. The snapshot of the items lets the realignment tell an insertion
        // from a removal even though the base only reports "the list changed".
        private readonly List<CheckState> _states = new List<CheckState>();
        private readonly List<object> _tracked = new List<object>();
        private IList _lastItems;
        private bool _checkOnClick = true;
        private bool _threeState;

        public event ItemCheckEventHandler ItemCheck;

        public FluentCheckedListBox()
        {
            _lastItems = Items;
        }

        [DefaultValue(true)]
        [Category("Behavior")]
        [Description("Whether clicking a row ticks its check box at once.")]
        public bool CheckOnClick
        {
            get { return _checkOnClick; }
            set { _checkOnClick = value; }
        }

        [DefaultValue(false)]
        [Category("Behavior")]
        [Description("Whether rows can also sit in the indeterminate state.")]
        public bool ThreeState
        {
            get { return _threeState; }
            set { _threeState = value; }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IList CheckedItems
        {
            get
            {
                var result = new List<object>();
                for (int i = 0; i < Items.Count; i++)
                {
                    if (GetItemChecked(i))
                    {
                        result.Add(Items[i]);
                    }
                }

                return result;
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IEnumerable<int> CheckedIndices
        {
            get
            {
                var result = new List<int>();
                for (int i = 0; i < Items.Count; i++)
                {
                    if (GetItemChecked(i))
                    {
                        result.Add(i);
                    }
                }

                return result;
            }
        }

        [Description("The rows listed; assigning a list clears the check states.")]
        public override IList Items
        {
            get { return base.Items; }
            set
            {
                base.Items = value;
                ResetStates();
                _lastItems = Items;
            }
        }

        protected override void OnBindingListChanged(object sender, EventArgs e)
        {
            IList before = _lastItems;
            base.OnBindingListChanged(sender, e);
            if (!ReferenceEquals(before, Items))
            {
                ResetStates();
            }
            else
            {
                RealignStates();
            }

            _lastItems = Items;
        }

        private void ResetStates()
        {
            _states.Clear();
            _tracked.Clear();
            for (int i = 0; i < Items.Count; i++)
            {
                _states.Add(CheckState.Unchecked);
                _tracked.Add(Items[i]);
            }
        }

        /// <summary>
        /// Carries the states over onto the new item order. Each row keeps the state of the entry it
        /// still points at, matched forward from where the previous match was found, so an insertion
        /// shifts the tail instead of re-labelling it and repeated entries stay in their own order.
        /// </summary>
        private void RealignStates()
        {
            var nextStates = new List<CheckState>(Items.Count);
            var nextTracked = new List<object>(Items.Count);
            int cursor = 0;
            for (int i = 0; i < Items.Count; i++)
            {
                object item = Items[i];
                CheckState state = CheckState.Unchecked;
                for (int j = cursor; j < _tracked.Count; j++)
                {
                    if (Equals(_tracked[j], item))
                    {
                        state = _states[j];
                        cursor = j + 1;
                        break;
                    }
                }

                nextStates.Add(state);
                nextTracked.Add(item);
            }

            _states.Clear();
            _states.AddRange(nextStates);
            _tracked.Clear();
            _tracked.AddRange(nextTracked);
        }

        public bool GetItemChecked(int index)
        {
            return GetItemCheckState(index) != CheckState.Unchecked;
        }

        public void SetItemChecked(int index, bool value)
        {
            SetItemCheckState(index, value ? CheckState.Checked : CheckState.Unchecked);
        }

        public CheckState GetItemCheckState(int index)
        {
            ValidateIndex(index);
            return _states[index];
        }

        public void SetItemCheckState(int index, CheckState value)
        {
            ValidateIndex(index);
            if (value < CheckState.Unchecked || value > CheckState.Indeterminate)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            CheckState current = GetItemCheckState(index);
            if (current == value)
            {
                return;
            }

            var args = new ItemCheckEventArgs(index, value, current);
            OnItemCheck(args);
            value = args.NewValue;
            if (value < CheckState.Unchecked || value > CheckState.Indeterminate)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            if (current == value)
            {
                return;
            }

            if (value == CheckState.Unchecked)
            {
                _states[index] = CheckState.Unchecked;
            }
            else
            {
                _states[index] = value;
            }

            Invalidate();
        }

        protected virtual void OnItemCheck(ItemCheckEventArgs e)
        {
            ItemCheck?.Invoke(this, e);
        }

        private void ValidateIndex(int index)
        {
            if (_states.Count != Items.Count)
            {
                // A collection swapped in behind the binding events still has to be answered from
                // the state row that matches it, not from a stale one.
                ResetStates();
            }

            if (index < 0 || index >= Items.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        private void ToggleItem(int index)
        {
            if (!Enabled || index < 0 || index >= Items.Count)
            {
                return;
            }

            CheckState current = GetItemCheckState(index);
            CheckState next;
            if (_threeState)
            {
                next = current == CheckState.Unchecked ? CheckState.Checked
                    : current == CheckState.Checked ? CheckState.Indeterminate
                    : CheckState.Unchecked;
            }
            else
            {
                next = current == CheckState.Unchecked ? CheckState.Checked : CheckState.Unchecked;
            }

            SetItemCheckState(index, next);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            int index = IndexAt(e.Location);
            bool onCheck = index >= 0 && e.X >= 8 && e.X < 30;
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && _checkOnClick && onCheck)
            {
                ToggleItem(index);
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Space || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space && !e.Handled)
            {
                ToggleItem(SelectedIndex);
                e.Handled = true;
            }
        }

        protected override void PaintItem(Graphics g, int index, RectangleF rect)
        {
            FluentVisualState state = Enabled ? FluentVisualState.Normal : FluentVisualState.Disabled;
            CheckState checkState = GetItemCheckState(index);
            bool checkedState = checkState != CheckState.Unchecked;
            float y = rect.Y + (rect.Height - 18f) / 2f;
            var box = new RectangleF(rect.X + 8f, y + 0.5f, 17f, 17f);

            Color fill = checkedState
                ? state == FluentVisualState.Disabled ? Palette.AccentFillDisabled : Palette.AccentFillDefault
                : ControlHelper.BlendOverParent(this, state == FluentVisualState.Disabled ? Palette.ControlAltFillDisabled : Palette.ControlAltFillSecondary);
            Color stroke = checkedState ? Color.Transparent
                : state == FluentVisualState.Disabled ? Palette.ControlStrongStrokeDisabled : Palette.ControlStrongStrokeDefault;

            using (var brush = new SolidBrush(fill))
            {
                FluentGraphics.FillRoundedRect(g, brush, box, FluentGraphics.ControlCornerRadius);
            }

            if (stroke.A > 0)
            {
                using (var pen = new Pen(stroke, 1f))
                {
                    FluentGraphics.DrawRoundedRect(g, pen, box, FluentGraphics.ControlCornerRadius);
                }
            }

            if (checkedState)
            {
                Color glyphColor = Enabled ? Palette.TextOnAccentPrimary : Palette.TextOnAccentDisabled;
                if (checkState == CheckState.Indeterminate)
                {
                    using (var brush = new SolidBrush(glyphColor))
                    {
                        g.FillRectangle(brush, box.X + 4f, box.Y + box.Height / 2f - 1f, box.Width - 8f, 2f);
                    }
                }
                else
                {
                    FluentGraphics.DrawGlyph(g, FluentGraphics.Glyph(0xE73E), FluentTypography.Icon(10f), glyphColor, box);
                }
            }

            using (var format = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                FluentGraphics.DrawText(g, GetItemText(Items[index]), Font,
                    Enabled ? Palette.TextFillPrimary : Palette.TextFillDisabled,
                    new RectangleF(rect.X + 34, rect.Y, rect.Width - 40, rect.Height), format);
            }
        }
    }
}

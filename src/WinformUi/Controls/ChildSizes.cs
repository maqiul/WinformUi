using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace WinformUi.Controls
{
    /// <summary>
    /// Remembers the size each child was designed at, so a panel that stretches children into cells,
    /// lines or tracks never reads its own arrangement back as the child's preference on the next pass.
    /// An auto-sizing child is asked directly; a fixed one is tracked from the moment it is added.
    /// </summary>
    internal sealed class ChildSizes : IDisposable
    {
        private readonly Dictionary<Control, Size> _natural = new Dictionary<Control, Size>();
        private readonly HashSet<Control> _watched = new HashSet<Control>();
        private int _depth;

        /// <summary>The size to measure a child at: its own preference, or the size it arrived with.</summary>
        public Size Preferred(Control child)
        {
            if (child.AutoSize)
            {
                Size measured = child.GetPreferredSize(Size.Empty);
                return new Size(Math.Max(1, measured.Width), Math.Max(1, measured.Height));
            }

            Size natural;
            if (!_natural.TryGetValue(child, out natural))
            {
                natural = child.Size;
            }

            return new Size(Math.Max(1, natural.Width), Math.Max(1, natural.Height));
        }

        /// <summary>
        /// Start watching a child, recording the size it is added with. A child that left and came
        /// back keeps the size it arrived with the first time: the panel it stayed away from had
        /// already stretched it, and reading that back would make its own cell its preference.
        /// </summary>
        public void Track(Control child)
        {
            if (!_watched.Add(child))
            {
                return;
            }

            if (!_natural.ContainsKey(child))
            {
                _natural[child] = child.Size;
            }

            child.SizeChanged += OnChildSizeChanged;
        }

        /// <summary>
        /// Starts watching every child not tracked yet, called at the top of a layout pass. Adding a
        /// control lays the panel out before its own added-notification reaches the tracker, so a pass
        /// would otherwise measure a child at the size that very pass gave it.
        /// </summary>
        public void Adopt(Control owner)
        {
            foreach (Control child in owner.Controls)
            {
                Track(child);
            }
        }

        /// <summary>Stop watching a child that left the panel, keeping the size it was designed at.</summary>
        public void Untrack(Control child)
        {
            if (_watched.Remove(child))
            {
                child.SizeChanged -= OnChildSizeChanged;
            }
        }

        /// <summary>
        /// Marks the start of a layout pass, whose own bounds writes must not be mistaken for the user's.
        /// Counted because writing a child's bounds can re-enter the panel's layout before the pass ends.
        /// </summary>
        public void Begin()
        {
            _depth++;
        }

        public void End()
        {
            if (_depth > 0)
            {
                _depth--;
            }
        }

        /// <summary>Forget children that were disposed without raising a removal.</summary>
        public void Prune()
        {
            if (_natural.Count == 0)
            {
                return;
            }

            var stale = new List<Control>();
            foreach (KeyValuePair<Control, Size> entry in _natural)
            {
                if (entry.Key.IsDisposed)
                {
                    stale.Add(entry.Key);
                }
            }

            foreach (Control child in stale)
            {
                Untrack(child);
                _natural.Remove(child);
            }
        }

        private void OnChildSizeChanged(object sender, EventArgs e)
        {
            if (_depth > 0)
            {
                return;
            }

            Control child = sender as Control;
            if (child != null)
            {
                _natural[child] = child.Size;
            }
        }

        public void Dispose()
        {
            foreach (Control child in new List<Control>(_natural.Keys))
            {
                Untrack(child);
            }

            _natural.Clear();
        }
    }
}

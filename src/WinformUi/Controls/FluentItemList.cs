using System;
using System.Collections;
using System.Collections.Generic;

namespace WinformUi.Controls
{
    /// <summary>
    /// The item list the items controls hand out while unbound. It behaves as an
    /// <see cref="IList" />, but every edit reports back to the owning control, which is what lets
    /// a runtime <c>Items.Add</c> repaint and drop a selection the shrinking list took away.
    /// Assigning a different list to <c>Items</c> cannot be observed, so call the control's
    /// <c>RefreshItems</c> after editing that list in place.
    /// </summary>
    public sealed class FluentItemList : IList
    {
        private readonly List<object> _items;
        private readonly Action _changed;

        internal FluentItemList(Action onChanged)
        {
            _items = new List<object>();
            _changed = onChanged;
        }

        internal FluentItemList(IEnumerable source, Action onChanged)
        {
            _items = new List<object>();
            foreach (object item in source)
            {
                _items.Add(item);
            }

            _changed = onChanged;
        }

        private void Report()
        {
            _changed?.Invoke();
        }

        public int Count => _items.Count;

        public bool IsReadOnly => false;

        public bool IsFixedSize => false;

        public bool IsSynchronized => false;

        public object SyncRoot => ((ICollection)_items).SyncRoot;

        public object this[int index]
        {
            get { return _items[index]; }
            set
            {
                if (!Equals(_items[index], value))
                {
                    _items[index] = value;
                    Report();
                }
            }
        }

        public int Add(object value)
        {
            _items.Add(value);
            Report();
            return _items.Count - 1;
        }

        /// <summary>Appends a group of items with a single report, so a bulk fill repaints once.</summary>
        public void AddRange(object[] items)
        {
            if (items == null || items.Length == 0)
            {
                return;
            }

            _items.AddRange(items);
            Report();
        }

        /// <summary>Appends a group of items with a single report, so a bulk fill repaints once.</summary>
        public void AddRange(IEnumerable items)
        {
            if (items == null)
            {
                return;
            }

            int added = 0;
            foreach (object item in items)
            {
                _items.Add(item);
                added++;
            }

            if (added > 0)
            {
                Report();
            }
        }

        public void Clear()
        {
            if (_items.Count == 0)
            {
                return;
            }

            _items.Clear();
            Report();
        }

        public bool Contains(object value)
        {
            return _items.Contains(value);
        }

        public void CopyTo(Array array, int index)
        {
            ((ICollection)_items).CopyTo(array, index);
        }

        public IEnumerator GetEnumerator()
        {
            return _items.GetEnumerator();
        }

        public int IndexOf(object value)
        {
            return _items.IndexOf(value);
        }

        public void Insert(int index, object value)
        {
            _items.Insert(index, value);
            Report();
        }

        /// <summary>Inserts a group of items at one position with a single report.</summary>
        public void InsertRange(int index, IEnumerable items)
        {
            if (items == null)
            {
                return;
            }

            var incoming = new List<object>();
            foreach (object item in items)
            {
                incoming.Add(item);
            }

            if (incoming.Count == 0)
            {
                return;
            }

            _items.InsertRange(index, incoming);
            Report();
        }

        public void Remove(object value)
        {
            if (_items.Remove(value))
            {
                Report();
            }
        }

        public void RemoveAt(int index)
        {
            _items.RemoveAt(index);
            Report();
        }

        public void RemoveRange(int index, int count)
        {
            if (count <= 0)
            {
                return;
            }

            _items.RemoveRange(index, count);
            Report();
        }

        /// <summary>
        /// Orders the items with the default comparer. Selection is tracked by position, so the
        /// highlighted row follows the position rather than the item; clear it first when that
        /// matters.
        /// </summary>
        public void Sort()
        {
            _items.Sort();
            Report();
        }

        public void Sort(IComparer comparer)
        {
            if (comparer == null)
            {
                _items.Sort();
            }
            else
            {
                _items.Sort((a, b) => comparer.Compare(a, b));
            }

            Report();
        }
    }
}

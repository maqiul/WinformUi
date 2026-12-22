using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Drawing;
using System.Globalization;
using System.Reflection;

namespace WinformUi.Controls
{
    /// <summary>
    /// The colours one severity is drawn with, overriding the theme tokens it would otherwise read.
    /// A field left as <see cref="Color.Empty"/> keeps following the palette, so an override set for one
    /// level does not freeze the others against the current theme.
    /// </summary>
    [TypeConverter(typeof(FluentLogLevelColorConverter))]
    public sealed class FluentLogLevelColor : INotifyPropertyChanged
    {
        private FluentLogLevel _level;
        private Color _foreground;
        private Color _bar;

        /// <summary>Creates an override for <see cref="FluentLogLevel.Info"/> with both colours unset.</summary>
        public FluentLogLevelColor()
            : this(FluentLogLevel.Info)
        {
        }

        /// <summary>Creates an override for one severity, following the palette for both colours.</summary>
        public FluentLogLevelColor(FluentLogLevel level)
        {
            Level = level;
            Foreground = Color.Empty;
            Bar = Color.Empty;
        }

        /// <summary>Creates an override carrying both colours.</summary>
        public FluentLogLevelColor(FluentLogLevel level, Color foreground, Color bar)
            : this(level)
        {
            Foreground = foreground;
            Bar = bar;
        }

        /// <summary>
        /// Raised when one of the colours changes. The collection of the control being configured listens,
        /// so a shade chosen in the editor shows up in the rows while the reader is still picking it.
        /// </summary>
        [Browsable(false)]
        [Description("Raised when the severity or either colour is changed.")]
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>The severity these colours belong to; one severity is configured once.</summary>
        [Category("Appearance")]
        [Description("The severity these colours belong to. One severity is configured once.")]
        public FluentLogLevel Level
        {
            get { return _level; }
            set
            {
                if (_level != value)
                {
                    _level = value;
                    RaiseChanged("Level");
                }
            }
        }

        /// <summary>
        /// Message and level tag colour. <see cref="Color.Empty"/> keeps the palette token the level maps
        /// to, which is what lets an override survive a light and dark switch.
        /// </summary>
        [Category("Appearance")]
        [Description("Text colour for this level. Empty keeps the palette token.")]
        public Color Foreground
        {
            get { return _foreground; }
            set
            {
                if (_foreground != value)
                {
                    _foreground = value;
                    RaiseChanged("Foreground");
                }
            }
        }

        /// <summary>Colour of the bar at the left edge of the row; empty keeps the text colour.</summary>
        [Category("Appearance")]
        [Description("Colour of the bar at the left edge of the row. Empty keeps the text colour.")]
        public Color Bar
        {
            get { return _bar; }
            set
            {
                if (_bar != value)
                {
                    _bar = value;
                    RaiseChanged("Bar");
                }
            }
        }

        private void RaiseChanged(string name)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(name));
            }
        }

        /// <summary>The severity name, which is what the collection editor lists the row under.</summary>
        public override string ToString()
        {
            return Level.ToString();
        }
    }

    /// <summary>
    /// Serializes a colour override as the constructor call that rebuilds it, so an override typed into
    /// the collection editor survives the round trip through generated designer code.
    /// </summary>
    public sealed class FluentLogLevelColorConverter : ExpandableObjectConverter
    {
        /// <summary>Reports the constructor form, which is the one the designer needs.</summary>
        public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
        {
            if (destinationType == typeof(InstanceDescriptor))
            {
                return true;
            }

            return base.CanConvertTo(context, destinationType);
        }

        /// <summary>Hands over <c>new FluentLogLevelColor(level, foreground, bar)</c>.</summary>
        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            FluentLogLevelColor color = value as FluentLogLevelColor;
            if (destinationType == typeof(InstanceDescriptor) && color != null)
            {
                ConstructorInfo ctor = typeof(FluentLogLevelColor).GetConstructor(
                    new[] { typeof(FluentLogLevel), typeof(Color), typeof(Color) });
                if (ctor != null)
                {
                    return new InstanceDescriptor(ctor, new object[] { color.Level, color.Foreground, color.Bar });
                }
            }

            return base.ConvertTo(context, culture, value, destinationType);
        }
    }

    /// <summary>
    /// The per-level colour overrides of one control. Every severity is listed at most once: adding an
    /// override for a level that already has one replaces it, which keeps the editor from offering two
    /// answers to the same question.
    /// </summary>
    public sealed class FluentLogLevelColorCollection : IList<FluentLogLevelColor>, IList
    {
        private readonly List<FluentLogLevelColor> _items = new List<FluentLogLevelColor>();
        private readonly List<FluentLogLevelColor> _watched = new List<FluentLogLevelColor>();
        private readonly Action _changed;

        internal FluentLogLevelColorCollection(Action changed)
        {
            _changed = changed;
        }

        /// <summary>Override configured for one severity, or null when that level follows the palette.</summary>
        [Description("Override configured for one severity, or null when that level follows the palette.")]
        public FluentLogLevelColor this[FluentLogLevel level]
        {
            get { return Find(level); }
        }

        /// <summary>Override stored at <paramref name="index"/>. Setting it keeps the list free of duplicates.</summary>
        public FluentLogLevelColor this[int index]
        {
            get { return _items[index]; }
            set
            {
                if (value == null)
                {
                    throw new ArgumentException("An entry cannot be null.", "value");
                }

                int existing = IndexOfLevel(value.Level);
                if (existing >= 0 && existing != index)
                {
                    _items[existing] = value;
                }
                else
                {
                    _items[index] = value;
                }

                Report();
            }
        }

        /// <summary>How many severities are overridden.</summary>
        public int Count
        {
            get { return _items.Count; }
        }

        /// <summary>The collection is always writable; it belongs to one control and nothing else.</summary>
        public bool IsReadOnly
        {
            get { return false; }
        }

        /// <summary>Adds an override, replacing the one already configured for that severity.</summary>
        public void Add(FluentLogLevelColor item)
        {
            if (item == null)
            {
                throw new ArgumentException("An entry cannot be null.", "item");
            }

            int existing = IndexOfLevel(item.Level);
            if (existing >= 0)
            {
                _items[existing] = item;
            }
            else
            {
                _items.Add(item);
            }

            Report();
        }

        /// <summary>Adds the override for one severity and returns it, so a caller can fill in the colours.</summary>
        [Description("Adds or returns the override of one severity.")]
        public FluentLogLevelColor Add(FluentLogLevel level)
        {
            FluentLogLevelColor existing = Find(level);
            if (existing != null)
            {
                return existing;
            }

            var item = new FluentLogLevelColor(level);
            _items.Add(item);
            Report();
            return item;
        }

        /// <summary>Removes every override; all severities follow the palette again.</summary>
        public void Clear()
        {
            if (_items.Count == 0)
            {
                return;
            }

            _items.Clear();
            Report();
        }

        /// <summary>True while one severity has an override stored.</summary>
        public bool Contains(FluentLogLevelColor item)
        {
            return _items.Contains(item);
        }

        /// <summary>Copies the overrides out in list order.</summary>
        public void CopyTo(FluentLogLevelColor[] array, int arrayIndex)
        {
            _items.CopyTo(array, arrayIndex);
        }

        /// <summary>Enumerates the overrides in list order.</summary>
        public IEnumerator<FluentLogLevelColor> GetEnumerator()
        {
            return _items.GetEnumerator();
        }

        /// <summary>Position of one override within the list, or -1 when it is not stored here.</summary>
        public int IndexOf(FluentLogLevelColor item)
        {
            return _items.IndexOf(item);
        }

        /// <summary>Inserts an override; the list order only decides how the editor shows them.</summary>
        public void Insert(int index, FluentLogLevelColor item)
        {
            if (item == null)
            {
                throw new ArgumentException("An entry cannot be null.", "item");
            }

            int existing = IndexOfLevel(item.Level);
            if (existing >= 0)
            {
                _items.RemoveAt(existing);
                if (existing < index)
                {
                    index--;
                }
            }

            _items.Insert(index, item);
            Report();
        }

        /// <summary>Removes one override object.</summary>
        public bool Remove(FluentLogLevelColor item)
        {
            bool removed = _items.Remove(item);
            if (removed)
            {
                Report();
            }

            return removed;
        }

        /// <summary>Removes the override at a position.</summary>
        public void RemoveAt(int index)
        {
            _items.RemoveAt(index);
            Report();
        }

        /// <summary>Removes the override of one severity, reporting whether there was one.</summary>
        [Description("Removes the override of one severity.")]
        public bool Remove(FluentLogLevel level)
        {
            int existing = IndexOfLevel(level);
            if (existing < 0)
            {
                return false;
            }

            _items.RemoveAt(existing);
            Report();
            return true;
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _items.GetEnumerator();
        }

        // The designer's collection serializer works off the non-generic list, so the same members are
        // offered through that face as well; both write paths report the change exactly once.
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
            get { return _items[index]; }
            set { this[index] = value as FluentLogLevelColor; }
        }

        int IList.Add(object value)
        {
            FluentLogLevelColor item = value as FluentLogLevelColor;
            if (item == null)
            {
                throw new ArgumentException("Only a FluentLogLevelColor belongs in this collection.", "value");
            }

            Add(item);
            return _items.IndexOf(item);
        }

        bool IList.Contains(object value)
        {
            return Contains(value as FluentLogLevelColor);
        }

        void IList.Clear()
        {
            Clear();
        }

        int IList.IndexOf(object value)
        {
            return IndexOf(value as FluentLogLevelColor);
        }

        void IList.Insert(int index, object value)
        {
            FluentLogLevelColor item = value as FluentLogLevelColor;
            if (item == null)
            {
                throw new ArgumentException("Only a FluentLogLevelColor belongs in this collection.", "value");
            }

            Insert(index, item);
        }

        void IList.Remove(object value)
        {
            Remove(value as FluentLogLevelColor);
        }

        void IList.RemoveAt(int index)
        {
            RemoveAt(index);
        }

        bool ICollection.IsSynchronized
        {
            get { return false; }
        }

        object ICollection.SyncRoot
        {
            get { return ((ICollection)_items).SyncRoot; }
        }

        void ICollection.CopyTo(Array array, int index)
        {
            ((ICollection)_items).CopyTo(array, index);
        }

        /// <summary>Configured override of one severity, or null.</summary>
        internal FluentLogLevelColor Find(FluentLogLevel level)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i] != null && _items[i].Level == level)
                {
                    return _items[i];
                }
            }

            return null;
        }

        /// <summary>Text colour of one level, when an override declares one.</summary>
        internal bool TryForeground(FluentLogLevel level, out Color color)
        {
            FluentLogLevelColor item = Find(level);
            color = item == null ? Color.Empty : item.Foreground;
            return color != Color.Empty && color.A != 0;
        }

        /// <summary>Bar colour of one level, only when the override declares one of its own.</summary>
        internal bool TryBar(FluentLogLevel level, out Color color)
        {
            FluentLogLevelColor item = Find(level);
            color = item == null ? Color.Empty : item.Bar;
            return color != Color.Empty && color.A != 0;
        }

        private int IndexOfLevel(FluentLogLevel level)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i] != null && _items[i].Level == level)
                {
                    return i;
                }
            }

            return -1;
        }

        private void Report()
        {
            KeepWatching();
            if (_changed != null)
            {
                _changed();
            }
        }

        /// <summary>
        /// Listens to whatever the list holds now and lets go of what it no longer holds, which keeps a row
        /// repainting the control from the moment it is added until the moment it is removed.
        /// </summary>
        private void KeepWatching()
        {
            for (int i = _watched.Count - 1; i >= 0; i--)
            {
                if (!_items.Contains(_watched[i]))
                {
                    _watched[i].PropertyChanged -= OnItemChanged;
                    _watched.RemoveAt(i);
                }
            }

            for (int i = 0; i < _items.Count; i++)
            {
                FluentLogLevelColor item = _items[i];
                if (item != null && !_watched.Contains(item))
                {
                    _watched.Add(item);
                    item.PropertyChanged += OnItemChanged;
                }
            }
        }

        private void OnItemChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_changed != null)
            {
                _changed();
            }
        }
    }

    /// <summary>
    /// Serializes a log entry as the three argument constructor that rebuilds its text, severity and
    /// source. A timestamp and a stack trace are runtime data, so they stay out of generated code.
    /// </summary>
    public sealed class FluentLogEntryConverter : ExpandableObjectConverter
    {
        /// <summary>Reports the constructor form, which is the one the designer needs.</summary>
        public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
        {
            if (destinationType == typeof(InstanceDescriptor))
            {
                return true;
            }

            return base.CanConvertTo(context, destinationType);
        }

        /// <summary>Hands over <c>new FluentLogEntry(message, level, source)</c>.</summary>
        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            FluentLogEntry entry = value as FluentLogEntry;
            if (destinationType == typeof(InstanceDescriptor) && entry != null)
            {
                ConstructorInfo ctor = typeof(FluentLogEntry).GetConstructor(
                    new[] { typeof(string), typeof(FluentLogLevel), typeof(string) });
                if (ctor != null)
                {
                    return new InstanceDescriptor(ctor, new object[] { entry.Message, entry.Level, entry.Source });
                }
            }

            return base.ConvertTo(context, culture, value, destinationType);
        }
    }

    /// <summary>
    /// The ledger of a <see cref="FluentLogView"/>, seen through the collection the designer edits.
    /// Reads answer from the rows the view actually holds and writes go through the view, so an entry
    /// added here is numbered, trimmed and re-listed exactly like one handed over by
    /// <see cref="FluentLogView.Append(FluentLogEntry)"/>. While a <see cref="FluentLogView.DataSource"/>
    /// is set the ledger belongs to the caller's collection and every write throws, the way a bound
    /// <c>ListBox.Items</c> does.
    /// </summary>
    public sealed class FluentLogEntryCollection : IList<FluentLogEntry>, IList
    {
        private readonly FluentLogView _owner;

        internal FluentLogEntryCollection(FluentLogView owner)
        {
            _owner = owner;
        }

        /// <summary>Entry at a position, oldest first. Setting one replaces it in place.</summary>
        public FluentLogEntry this[int index]
        {
            get { return _owner.Store[index]; }
            set
            {
                _owner.EntriesWrite();
                if (value == null)
                {
                    throw new ArgumentException("An entry cannot be null.", "value");
                }

                _owner.Store[index] = value;
                _owner.EntriesChanged();
            }
        }

        /// <summary>How many entries the ledger holds, filtered rows included.</summary>
        public int Count
        {
            get { return _owner.Store.Count; }
        }

        /// <summary>True while a data source owns the ledger, which is when writes are refused.</summary>
        [Description("True while a data source owns the ledger, which is when writes are refused.")]
        public bool IsBound
        {
            get { return _owner.Bound; }
        }

        /// <summary>A bound ledger is read-only, as it is with the native list controls.</summary>
        public bool IsReadOnly
        {
            get { return _owner.Bound; }
        }

        /// <summary>Appends one entry through the view, so it is numbered and listed like any other.</summary>
        public void Add(FluentLogEntry item)
        {
            _owner.EntriesWrite();
            if (item == null)
            {
                throw new ArgumentException("An entry cannot be null.", "item");
            }

            _owner.Store.Add(item);
            _owner.EntriesChanged();
            _owner.RaiseEntryAdded(item);
        }

        /// <summary>Appends several entries as one re-listing.</summary>
        [Description("Appends several entries as one re-listing.")]
        public void AddRange(IEnumerable<FluentLogEntry> items)
        {
            _owner.EntriesWrite();
            if (items == null)
            {
                return;
            }

            var added = new List<FluentLogEntry>();
            foreach (FluentLogEntry item in items)
            {
                if (item == null)
                {
                    continue;
                }

                _owner.Store.Add(item);
                added.Add(item);
            }

            if (added.Count == 0)
            {
                return;
            }

            _owner.EntriesChanged();
            for (int i = 0; i < added.Count; i++)
            {
                _owner.RaiseEntryAdded(added[i]);
            }
        }

        /// <summary>Empties the ledger and resets the counters the view reports.</summary>
        public void Clear()
        {
            _owner.EntriesWrite();
            _owner.Clear();
        }

        /// <summary>True when one entry object is in the ledger.</summary>
        public bool Contains(FluentLogEntry item)
        {
            return _owner.Store.Contains(item);
        }

        /// <summary>Copies the ledger out, oldest first.</summary>
        public void CopyTo(FluentLogEntry[] array, int arrayIndex)
        {
            _owner.Store.CopyTo(array, arrayIndex);
        }

        /// <summary>Enumerates the ledger oldest first.</summary>
        public IEnumerator<FluentLogEntry> GetEnumerator()
        {
            return _owner.Store.GetEnumerator();
        }

        /// <summary>Position of one entry object, or -1 when the ledger does not hold it.</summary>
        public int IndexOf(FluentLogEntry item)
        {
            return _owner.Store.IndexOf(item);
        }

        /// <summary>
        /// Puts an entry at a position. Rows are keyed to their order, so the numbering of every entry
        /// behind it moves along, which is why an insert costs a full re-listing.
        /// </summary>
        public void Insert(int index, FluentLogEntry item)
        {
            _owner.EntriesWrite();
            if (item == null)
            {
                throw new ArgumentException("An entry cannot be null.", "item");
            }

            _owner.Store.Insert(index, item);
            _owner.EntriesChanged();
            _owner.RaiseEntryAdded(item);
        }

        /// <summary>Removes one entry object, reporting whether the ledger held it.</summary>
        public bool Remove(FluentLogEntry item)
        {
            _owner.EntriesWrite();
            int index = _owner.Store.IndexOf(item);
            if (index < 0)
            {
                return false;
            }

            _owner.Store.RemoveAt(index);
            _owner.EntriesChanged();
            return true;
        }

        /// <summary>Removes the entry at a position.</summary>
        public void RemoveAt(int index)
        {
            _owner.EntriesWrite();
            _owner.Store.RemoveAt(index);
            _owner.EntriesChanged();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _owner.Store.GetEnumerator();
        }

        // Same reason as the colour collection: the designer's serializer reads a collection through the
        // non-generic list, and every write still goes through the view so numbering and trimming hold.
        bool IList.IsFixedSize
        {
            get { return false; }
        }

        bool IList.IsReadOnly
        {
            get { return _owner.Bound; }
        }

        object IList.this[int index]
        {
            get { return _owner.Store[index]; }
            set
            {
                FluentLogEntry entry = value as FluentLogEntry;
                if (entry == null)
                {
                    throw new ArgumentException("Only a FluentLogEntry belongs in this collection.", "value");
                }

                this[index] = entry;
            }
        }

        int IList.Add(object value)
        {
            FluentLogEntry entry = value as FluentLogEntry;
            if (entry == null)
            {
                throw new ArgumentException("Only a FluentLogEntry belongs in this collection.", "value");
            }

            int index = _owner.Store.Count;
            Add(entry);
            return index;
        }

        bool IList.Contains(object value)
        {
            return Contains(value as FluentLogEntry);
        }

        void IList.Clear()
        {
            Clear();
        }

        int IList.IndexOf(object value)
        {
            return IndexOf(value as FluentLogEntry);
        }

        void IList.Insert(int index, object value)
        {
            FluentLogEntry entry = value as FluentLogEntry;
            if (entry == null)
            {
                throw new ArgumentException("Only a FluentLogEntry belongs in this collection.", "value");
            }

            Insert(index, entry);
        }

        void IList.Remove(object value)
        {
            Remove(value as FluentLogEntry);
        }

        void IList.RemoveAt(int index)
        {
            RemoveAt(index);
        }

        bool ICollection.IsSynchronized
        {
            get { return false; }
        }

        object ICollection.SyncRoot
        {
            get { return ((ICollection)_owner.Store).SyncRoot; }
        }

        void ICollection.CopyTo(Array array, int index)
        {
            ((ICollection)_owner.Store).CopyTo(array, index);
        }
    }
}

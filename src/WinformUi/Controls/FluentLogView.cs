using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using WinformUi.Drawing;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>Severity of a log entry, ordered from quietest to loudest.</summary>
    public enum FluentLogLevel
    {
        /// <summary>Step by step tracing, usually filtered out of a working view.</summary>
        Trace,

        /// <summary>Developer detail still worth keeping on screen.</summary>
        Debug,

        /// <summary>Ordinary progress reporting.</summary>
        Info,

        /// <summary>Something unexpected that the process recovered from.</summary>
        Warn,

        /// <summary>Something failed.</summary>
        Error,

        /// <summary>The process cannot continue.</summary>
        Fatal
    }

    /// <summary>Set of levels accepted by <see cref="FluentLogView.VisibleLevels"/>.</summary>
    [Flags]
    public enum FluentLogLevels
    {
        /// <summary>Nothing passes the level filter.</summary>
        None = 0,

        /// <summary>Trace entries pass.</summary>
        Trace = 1,

        /// <summary>Debug entries pass.</summary>
        Debug = 2,

        /// <summary>Info entries pass.</summary>
        Info = 4,

        /// <summary>Warn entries pass.</summary>
        Warn = 8,

        /// <summary>Error entries pass.</summary>
        Error = 16,

        /// <summary>Fatal entries pass.</summary>
        Fatal = 32,

        /// <summary>Every level passes.</summary>
        All = Trace | Debug | Info | Warn | Error | Fatal
    }

    /// <summary>Fields that <see cref="FluentLogView.SearchText"/> is matched against.</summary>
    [Flags]
    public enum FluentLogSearchIn
    {
        /// <summary>Match the message body.</summary>
        Message = 1,

        /// <summary>Match the source column.</summary>
        Source = 2,

        /// <summary>Match either field.</summary>
        All = Message | Source
    }

    /// <summary>
    /// One entry of a <see cref="FluentLogView"/>. A message with embedded newlines occupies one row
    /// per line, so a caller never has to split a report before handing it over, and
    /// <see cref="ExceptionText"/> rides along folded until the reader asks for it.
    /// </summary>
    [TypeConverter(typeof(FluentLogEntryConverter))]
    public sealed class FluentLogEntry : INotifyPropertyChanged
    {
        /// <summary>Creates an information entry stamped with the current local time.</summary>
        public FluentLogEntry()
        {
            Timestamp = DateTime.Now;
            Level = FluentLogLevel.Info;
            Message = string.Empty;
            Source = string.Empty;
            ExceptionText = string.Empty;
        }

        /// <summary>Creates an information entry carrying <paramref name="message"/>.</summary>
        public FluentLogEntry(string message)
            : this()
        {
            Message = message ?? string.Empty;
        }

        /// <summary>Creates an entry of one severity.</summary>
        public FluentLogEntry(string message, FluentLogLevel level)
            : this(message)
        {
            Level = level;
        }

        /// <summary>Creates an entry of one severity coming from one named source.</summary>
        public FluentLogEntry(string message, FluentLogLevel level, string source)
            : this(message, level)
        {
            Source = source ?? string.Empty;
        }

        private DateTime _timestamp;
        private string _source;
        private string _message;
        private FluentLogLevel _level;
        private string _exceptionText;
        private bool _expanded;

        /// <summary>
        /// Raised when a setting the ledger paints is changed. A view listens while it lists the entry, so
        /// an edit made in the collection editor shows up without the caller having to refresh anything.
        /// </summary>
        [Browsable(false)]
        [Description("Raised when the message, level, source, timestamp, payload or expansion is changed.")]
        public event PropertyChangedEventHandler PropertyChanged;

        private void RaiseChanged(string name)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(name));
            }
        }

        /// <summary>
        /// Row identity inside a view: the view hands a message and its stack trace over as several
        /// rows, and a selection has to keep pointing at the same text while rows ahead of it are
        /// filtered out or trimmed away. Owned by whichever view last took the entry.
        /// </summary>
        internal long Sequence { get; set; }

        /// <summary>When the event happened; drives the timestamp column.</summary>
        [Description("When the event happened; the timestamp column shows it in the view's format.")]
        public DateTime Timestamp
        {
            get { return _timestamp; }
            set
            {
                if (_timestamp != value)
                {
                    _timestamp = value;
                    RaiseChanged("Timestamp");
                }
            }
        }

        /// <summary>Where the entry came from: a module, a category, a service name.</summary>
        [Description("Where the entry came from: a module, a category or a service name.")]
        public string Source
        {
            get { return _source; }
            set
            {
                if (!string.Equals(_source, value, StringComparison.Ordinal))
                {
                    _source = value;
                    RaiseChanged("Source");
                }
            }
        }

        /// <summary>The log body. Embedded newlines split the entry over several rows.</summary>
        [Description("The log body. Embedded newlines split the entry over several rows.")]
        public string Message
        {
            get { return _message; }
            set
            {
                if (!string.Equals(_message, value, StringComparison.Ordinal))
                {
                    _message = value;
                    RaiseChanged("Message");
                }
            }
        }

        /// <summary>Severity, which decides the row colour, the level tag and the filter.</summary>
        [Description("Severity, which decides the row colour, the level tag and the filter.")]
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
        /// Stack trace or any long payload attached to the entry. While <see cref="Expanded"/> is false
        /// it stays hidden behind the type name shown at the end of the last message row.
        /// </summary>
        [Description("Stack trace or long payload, folded behind the type name until Expanded is set.")]
        public string ExceptionText
        {
            get { return _exceptionText; }
            set
            {
                if (!string.Equals(_exceptionText, value, StringComparison.Ordinal))
                {
                    _exceptionText = value;
                    RaiseChanged("ExceptionText");
                }
            }
        }

        /// <summary>Shows the lines of <see cref="ExceptionText"/> under the entry.</summary>
        [Description("Shows the lines of ExceptionText under the entry.")]
        public bool Expanded
        {
            get { return _expanded; }
            set
            {
                if (_expanded != value)
                {
                    _expanded = value;
                    RaiseChanged("Expanded");
                }
            }
        }

        /// <summary>Anything the host wants back when the entry is activated, such as a file and line.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("Anything the host wants back when the entry is activated, such as a file and line.")]
        public object Tag { get; set; }

        /// <summary>First non-empty line of <see cref="ExceptionText"/>, which is the exception type.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("First non-empty line of ExceptionText, which is the exception type.")]
        public string ExceptionType
        {
            get
            {
                if (string.IsNullOrEmpty(ExceptionText))
                {
                    return string.Empty;
                }

                string[] lines = ExceptionText.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string trimmed = lines[i].Trim();
                    if (trimmed.Length == 0)
                    {
                        continue;
                    }

                    // A runtime writes the headline as "TypeName: the message", and the tag at the end
                    // of a folded row wants the name alone. A stack frame line never reaches here,
                    // because the caller's ExceptionText starts with the headline.
                    int colon = trimmed.IndexOf(':');
                    if (colon > 0)
                    {
                        trimmed = trimmed.Substring(0, colon).TrimEnd();
                    }

                    return trimmed;
                }

                return string.Empty;
            }
        }

        /// <summary>
        /// Severity, source and the first line of the message, which is what a collection editor has room
        /// to list one entry under.
        /// </summary>
        public override string ToString()
        {
            string message = Message ?? string.Empty;
            int breakAt = message.IndexOf('\n');
            if (breakAt >= 0)
            {
                message = message.Substring(0, breakAt).TrimEnd() + " …";
            }

            if (message.Length > 48)
            {
                message = message.Substring(0, 45) + "…";
            }

            if (string.IsNullOrEmpty(Source))
            {
                return "[" + Level + "] " + message;
            }

            return "[" + Level + "] " + Source + " · " + message;
        }
    }

    /// <summary>Carries the entry behind an activated or freshly added row.</summary>
    public sealed class FluentLogEntryEventArgs : EventArgs
    {
        /// <summary>Wraps <paramref name="entry"/>, which may be null for an empty place.</summary>
        public FluentLogEntryEventArgs(FluentLogEntry entry)
        {
            Entry = entry;
        }

        /// <summary>The entry the event is about.</summary>
        [Description("The entry the event is about.")]
        public FluentLogEntry Entry { get; private set; }
    }

    /// <summary>
    /// Log ledger: a virtualised, self-drawn list of timestamped entries with a fixed ceiling, level
    /// and text filtering, tail following with an unread count, and selection down to the character, so
    /// a copy yields exactly the text the reader highlighted.
    /// <para>
    /// Entries live in a ring, so the control holds <see cref="MaxEntries"/> of them however long the
    /// process runs; only the rows inside the viewport are composed and painted. Appending marshals
    /// itself onto the UI thread and coalesces, so a producer can log from a background thread without
    /// touching the control or paying one invalidation per line.
    /// </para>
    /// <para>
    /// For unstructured streaming, where output arrives as characters rather than records and ANSI
    /// colour has to be honoured, use <see cref="FluentConsole"/> instead: this control is the ledger
    /// that keeps everything, that one is the window that shows what just happened.
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("EntryActivated")]
    [DefaultProperty("MaxEntries")]
    [Description("Virtualised log ledger with level colours, filtering, tail following and character-level copy.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentLogControlDesigner))]
    public class FluentLogView : FluentControlBase, IFluentAccessibleState
    {
        /// <summary>A scrollable text surface is announced as a document.</summary>
        protected override AccessibleRole DefaultAccessibleRole
        {
            get { return AccessibleRole.Document; }
        }

        /// <summary>A reader is told the text can be selected and is not editable here.</summary>
        AccessibleStates IFluentAccessibleState.AccessibleStateExtras
        {
            get
            {
                AccessibleStates states = AccessibleStates.ReadOnly;
                if (_lines.Count > 0)
                {
                    states |= AccessibleStates.Selectable;
                }

                return states;
            }
        }

        private const int DefaultMaxEntries = 5000;
        private const int DefaultSourceChars = 12;
        private const int LevelTagChars = 7;
        private const int LevelBarWidth = 3;
        private const int LevelBarGap = 5;
        private const int ColumnGap = 2;
        private const int ToolbarHeight = 40;
        private const int BadgeHeight = 24;
        private const int WheelRows = 3;
        private const string ExpandGlyph = ">> ";
        private const string CollapseGlyph = "<< ";
        private const int GlyphChars = 2;
        private const string ExceptionIndent = "     ";

        private readonly List<Line> _lines = new List<Line>();
        private readonly List<FluentLogEntry> _entries = new List<FluentLogEntry>();
        private readonly List<FluentLogEntry> _queued = new List<FluentLogEntry>();
        private readonly object _gate = new object();

        private long _headSequence;
        private long _nextSequence;
        private int _trimmed;
        private int _pendingEntries;
        private int _offsetY;
        private int _offsetX;
        private int _contentWidth;
        private int _visibleEntries;
        private int _rowHeight;
        private int _textHeight;
        private int _cellWidth;
        private bool _dragging;
        private bool _queuedPosted;
        private bool _levelsSyncing;

        private Endpoint _selFrom = Endpoint.None;
        private Endpoint _selTo = Endpoint.None;
        private long _activeSequence = -1;

        private FluentLogLevels _visibleLevels = FluentLogLevels.All;
        private FluentLogSearchIn _searchIn = FluentLogSearchIn.All;
        private string _searchText = string.Empty;
        private int _maxEntries = DefaultMaxEntries;
        private int _sourceChars = DefaultSourceChars;
        private string _timestampFormat = "HH:mm:ss";
        private bool _showTimestamp = true;
        private bool _showLevelTags = true;
        private bool _showSource = true;
        private bool _showToolbar = true;
        private bool _autoScroll = true;
        private string _newEntriesFormat = "{0} new";
        private string _filterHint;
        private string _levelsHint;
        private string _followOnText;
        private string _followOffText;
        private string _copyText;
        private string _clearText;
        private string _exportText;
        private FluentLogEntryCollection _entryCollection;
        private FluentLogLevelColorCollection _levelColors;
        private object _dataSource;

        private INotifyCollectionChanged _source;
        private Graphics _measure;

        private FluentSearchBar _search;
        private FluentCheckComboBox _levels;
        private FluentToggleSwitch _follow;
        private FluentButton _copy;
        private FluentButton _clear;
        private FluentButton _export;
        private FluentScrollBar _bar;

        /// <summary>Raised when the highlighted range changes, including when it is cleared.</summary>
        [Description("Raised when the highlighted range changes, including when it is cleared.")]
        public event EventHandler SelectionChanged;

        /// <summary>Raised when a double click or Enter activates the entry under the row.</summary>
        [Description("Raised when a double click or Enter activates the entry under the row.")]
        public event EventHandler<FluentLogEntryEventArgs> EntryActivated;

        /// <summary>Raised each time an entry joins the ledger.</summary>
        [Description("Raised each time an entry joins the ledger.")]
        public event EventHandler<FluentLogEntryEventArgs> EntryAdded;

        /// <summary>Raised when the ceiling drops entries.</summary>
        [Description("Raised when the ceiling drops entries.")]
        public event EventHandler EntriesTrimmed;

        /// <summary>Builds an empty ledger, monospaced and with the tool strip switched on.</summary>
        public FluentLogView()
        {
            // An owner-drawn control only hears the double click when it asks for the standard
            // handling, and EntryActivated is the activation path the host expects.
            SetStyle(ControlStyles.StandardDoubleClick, true);
            Font = FluentTypography.Mono(9f);
            Size = new Size(560, 300);
            MinimumSize = new Size(160, 60);
            Cursor = Cursors.IBeam;
            _entryCollection = new FluentLogEntryCollection(this);
            _levelColors = new FluentLogLevelColorCollection(new Action(OnLevelColorsChanged));
            BuildToolbar();
        }

        // ------------------------------------------------------------------ public surface

        /// <summary>
        /// The entries listed, oldest first. This is the ledger the control owns: adding to it, removing
        /// from it or clearing it re-lists the rows exactly as <see cref="Append(FluentLogEntry)"/> does,
        /// and the designer edits it through the collection editor behind the smart tag. While a
        /// <see cref="DataSource"/> is set the entries belong to the caller and every write throws.
        /// </summary>
        [Browsable(false)]
        [Category("Data")]
        [MergableProperty(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Editor(typeof(WinformUi.Design.FluentLogEntryCollectionEditor), typeof(UITypeEditor))]
        [Description("The entries listed, oldest first. Edit them here while unbound, or set DataSource.")]
        public FluentLogEntryCollection Entries
        {
            get { return _entryCollection; }
        }

        /// <summary>Generated code carries the ledger only while nothing else owns it.</summary>
        public bool ShouldSerializeEntries()
        {
            return _dataSource == null && _entries.Count > 0;
        }

        /// <summary>
        /// The caller's collection of entries to list. Assigning it is the binding path: whatever it holds
        /// now is taken over, and when it notifies of changes every later change is re-read and re-filtered,
        /// so an ObservableCollection needs nothing further from the host. Setting it back to null releases
        /// the source and leaves the ledger empty, because those entries belong to the caller.
        /// </summary>
        [Category("Data")]
        [DefaultValue(null)]
        [RefreshProperties(RefreshProperties.All)]
        [AttributeProvider(typeof(IListSource))]
        [Description("A collection of entries on the form or in the caller: an array, a List, a BindingSource or an ObservableCollection.")]
        public object DataSource
        {
            get { return _dataSource; }
            set
            {
                // Read the whole source before anything is given up, so a collection that holds something
                // else leaves the ledger exactly as it stood.
                List<FluentLogEntry> taken = ReadSource(value);
                DetachSource();
                _dataSource = value;
                ResetLedger();
                Adopt(taken);

                _source = value as INotifyCollectionChanged;
                if (_source == null)
                {
                    _source = SourceOf(value) as INotifyCollectionChanged;
                }

                if (_source != null)
                {
                    _source.CollectionChanged += OnSourceChanged;
                }

                Rebuild();
                if (_autoScroll)
                {
                    _offsetY = MaxOffsetY;
                }

                Invalidate();
            }
        }

        /// <summary>
        /// Takes over what the bound collection holds now, in order, and applies the ceiling. A value that
        /// is not an entry is refused the same way here as it is when the collection changes later.
        /// </summary>
        private static List<FluentLogEntry> ReadSource(object source)
        {
            var taken = new List<FluentLogEntry>();
            IEnumerable sequence = SourceOf(source);
            if (sequence == null)
            {
                return taken;
            }

            foreach (object item in sequence)
            {
                FluentLogEntry entry = item as FluentLogEntry;
                if (entry == null)
                {
                    throw new ArgumentException("Only FluentLogEntry values can be bound to a FluentLogView.", "value");
                }

                taken.Add(entry);
            }

            return taken;
        }

        /// <summary>Lists what the source held, under the ceiling the ledger keeps.</summary>
        private void Adopt(List<FluentLogEntry> taken)
        {
            for (int i = 0; i < taken.Count; i++)
            {
                taken[i].Sequence = _headSequence + _entries.Count;
                _entries.Add(taken[i]);
            }

            _nextSequence = _headSequence + _entries.Count;
            while (_entries.Count > _maxEntries)
            {
                DropOldest();
            }
        }

        /// <summary>Forgets the ledger without touching what the caller still owns.</summary>
        private void ResetLedger()
        {
            _entries.Clear();
            _lines.Clear();
            _headSequence = 0;
            _nextSequence = 0;
            _trimmed = 0;
            _pendingEntries = 0;
            _activeSequence = -1;
            SetSelection(Endpoint.None, Endpoint.None);
            ResetScroll();
        }

        /// <summary>The bound collection, kept for the designer.</summary>
        public bool ShouldSerializeDataSource()
        {
            return _dataSource != null;
        }

        /// <summary>
        /// Colours the severities are drawn with, in place of the theme tokens each level would read. A
        /// colour left unset keeps following the palette, so an override does not freeze that level
        /// against the current theme. The smart tag opens the editor.
        /// </summary>
        [Browsable(false)]
        [Category("Appearance")]
        [MergableProperty(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Editor(typeof(WinformUi.Design.FluentLogLevelColorCollectionEditor), typeof(UITypeEditor))]
        [Description("Per-severity overrides of the text and row bar colours; an unset colour keeps following the theme.")]
        public FluentLogLevelColorCollection LevelColors
        {
            get { return _levelColors; }
        }

        /// <summary>Generated code carries the overrides only when there are any.</summary>
        public bool ShouldSerializeLevelColors()
        {
            return _levelColors != null && _levelColors.Count > 0;
        }

        /// <summary>
        /// A BindingSource, a DataSet table or a plain collection all describe a list the same way, and the
        /// ledger only wants the entries inside it.
        /// </summary>
        private static IEnumerable SourceOf(object source)
        {
            if (source == null)
            {
                return null;
            }

            IListSource listSource = source as IListSource;
            if (listSource != null)
            {
                return listSource.GetList();
            }

            IEnumerable sequence = source as IEnumerable;
            if (sequence == null)
            {
                throw new ArgumentException("A FluentLogView data source has to be a collection or a list provider.", "value");
            }

            return sequence;
        }

        // ------------------------------------------------------------------ ledger writes from the collection

        internal List<FluentLogEntry> Store
        {
            get { return _entries; }
        }

        internal bool Bound
        {
            get { return _dataSource != null; }
        }

        /// <summary>The guard every write path of the ledger collection passes through.</summary>
        internal void EntriesWrite()
        {
            if (Bound)
            {
                throw new InvalidOperationException("Entries collection cannot be modified when the DataSource property is set.");
            }
        }

        /// <summary>
        /// Adopts whatever the collection put into the list. Rows are keyed to their order, so the whole
        /// ledger is renumbered rather than only the changed tail, and the ceiling is applied afterwards.
        /// </summary>
        internal void EntriesChanged()
        {
            EnsureMetrics();
            for (int i = 0; i < _entries.Count; i++)
            {
                _entries[i].Sequence = _headSequence + i;
            }

            _nextSequence = _headSequence + _entries.Count;
            int dropped = 0;
            while (_entries.Count > _maxEntries)
            {
                DropOldest();
                dropped++;
            }

            Rebuild();
            if (_autoScroll)
            {
                _offsetY = MaxOffsetY;
                _offsetX = 0;
            }

            if (dropped > 0)
            {
                RaiseTrimmed();
            }

            InvalidateToolbarCount();
        }

        internal void RaiseEntryAdded(FluentLogEntry entry)
        {
            EventHandler<FluentLogEntryEventArgs> added = EntryAdded;
            if (added != null)
            {
                added(this, new FluentLogEntryEventArgs(entry));
            }
        }

        /// <summary>Entries kept at most; the oldest are dropped as new ones arrive.</summary>
        [Category("Behavior")]
        [DefaultValue(DefaultMaxEntries)]
        [Description("Entries kept at most; the oldest are dropped as new ones arrive.")]
        public int MaxEntries
        {
            get { return _maxEntries; }
            set
            {
                int wanted = value < 1 ? 1 : value;
                if (_maxEntries == wanted)
                {
                    return;
                }

                _maxEntries = wanted;
                int dropped = 0;
                while (_entries.Count > _maxEntries)
                {
                    DropOldest();
                    dropped++;
                }

                Rebuild();
                if (dropped > 0)
                {
                    RaiseTrimmed();
                }
            }
        }

        /// <summary>Entries the ceiling has dropped since the ledger was filled or cleared.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("Entries the ceiling has dropped since the ledger was filled or cleared.")]
        public int TrimmedCount
        {
            get { return _trimmed; }
        }

        /// <summary>Entries that arrived while the view was not pinned to the bottom.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("Entries that arrived while the view was not pinned to the bottom.")]
        public int PendingCount
        {
            get { return _pendingEntries; }
        }

        /// <summary>Entries currently listed, after filtering.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("Entries currently listed, after filtering.")]
        public int VisibleEntryCount
        {
            get { return _visibleEntries; }
        }

        /// <summary>Rows currently listed, after filtering and expansion.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("Rows currently listed, after filtering and expansion.")]
        public int RowCount
        {
            get { return _lines.Count; }
        }

        /// <summary>
        /// Whether the view keeps itself at the newest entry. Scrolling away from the bottom releases
        /// the tail and the unread badge counts what arrived meanwhile; reaching the bottom again takes
        /// it up. Setting it true scrolls to the newest entry.
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Keeps the newest entry on screen. Scrolling up releases it; reaching the bottom re-engages it.")]
        public bool IsAutoScroll
        {
            get { return _autoScroll; }
            set
            {
                if (_autoScroll == value)
                {
                    return;
                }

                _autoScroll = value;
                if (value)
                {
                    _pendingEntries = 0;
                    ScrollToEnd();
                }

                SyncFollowSwitch();
                Invalidate();
            }
        }

        /// <summary>Levels the view lists; entries of any other level are filtered out.</summary>
        [Category("Filter")]
        [DefaultValue(FluentLogLevels.All)]
        [Description("Levels the view lists; entries of any other level are filtered out.")]
        public FluentLogLevels VisibleLevels
        {
            get { return _visibleLevels; }
            set
            {
                if (_visibleLevels == value)
                {
                    return;
                }

                _visibleLevels = value;
                SyncLevelChecks();
                Rebuild();
            }
        }

        /// <summary>Case-insensitive substring an entry must contain to be listed; empty lists everything.</summary>
        [Category("Filter")]
        [DefaultValue("")]
        [Localizable(true)]
        [Description("Case-insensitive substring an entry must contain to be listed; empty lists everything.")]
        public string SearchText
        {
            get { return _searchText; }
            set
            {
                string wanted = value ?? string.Empty;
                if (_searchText == wanted)
                {
                    return;
                }

                _searchText = wanted;
                if (_search != null && _search.Text != wanted)
                {
                    _search.Text = wanted;
                }

                Rebuild();
            }
        }

        /// <summary>Fields that <see cref="SearchText"/> is matched against.</summary>
        [Category("Filter")]
        [DefaultValue(FluentLogSearchIn.All)]
        [Description("Fields that SearchText is matched against.")]
        public FluentLogSearchIn SearchIn
        {
            get { return _searchIn; }
            set
            {
                if (_searchIn == value)
                {
                    return;
                }

                _searchIn = value;
                Rebuild();
            }
        }

        /// <summary>Draws the timestamp column.</summary>
        [Category("Appearance")]
        [DefaultValue(true)]
        [Description("Draws the timestamp column.")]
        public bool ShowTimestamp
        {
            get { return _showTimestamp; }
            set
            {
                if (_showTimestamp == value)
                {
                    return;
                }

                _showTimestamp = value;
                Rebuild();
            }
        }

        /// <summary><see cref="DateTime.ToString(string, IFormatProvider)"/> pattern for the timestamp column.</summary>
        [Category("Appearance")]
        [DefaultValue("HH:mm:ss")]
        [Localizable(true)]
        [Description("DateTime.ToString pattern for the timestamp column.")]
        public string TimestampFormat
        {
            get { return _timestampFormat; }
            set
            {
                string wanted = string.IsNullOrEmpty(value) ? "HH:mm:ss" : value;
                if (_timestampFormat == wanted)
                {
                    return;
                }

                _timestampFormat = wanted;
                Rebuild();
            }
        }

        /// <summary>Draws the bracketed level tag between the source and the message.</summary>
        [Category("Appearance")]
        [DefaultValue(true)]
        [Description("Draws the bracketed level tag between the source and the message.")]
        public bool ShowLevelTags
        {
            get { return _showLevelTags; }
            set
            {
                if (_showLevelTags == value)
                {
                    return;
                }

                _showLevelTags = value;
                Rebuild();
            }
        }

        /// <summary>Draws the source column before the level tag.</summary>
        [Category("Appearance")]
        [DefaultValue(true)]
        [Description("Draws the source column before the level tag.")]
        public bool ShowSource
        {
            get { return _showSource; }
            set
            {
                if (_showSource == value)
                {
                    return;
                }

                _showSource = value;
                Rebuild();
            }
        }

        /// <summary>Width of the source column in characters; a longer name is cut with a dot.</summary>
        [Category("Appearance")]
        [DefaultValue(DefaultSourceChars)]
        [Description("Width of the source column in characters; a longer name is cut with a dot.")]
        public int SourceChars
        {
            get { return _sourceChars; }
            set
            {
                int wanted = value < 1 ? 1 : (value > 48 ? 48 : value);
                if (_sourceChars == wanted)
                {
                    return;
                }

                _sourceChars = wanted;
                Rebuild();
            }
        }

        /// <summary>Shows the strip of editors above the rows: filter, levels, follow, copy, clear, export.</summary>
        [Category("Appearance")]
        [DefaultValue(true)]
        [Description("Shows the strip of editors above the rows: filter, levels, follow, copy, clear, export.")]
        public bool ShowToolbar
        {
            get { return _showToolbar; }
            set
            {
                if (_showToolbar == value)
                {
                    return;
                }

                _showToolbar = value;
                ApplyToolbarVisibility();
                LayoutToolbar();
                Invalidate();
            }
        }

        /// <summary>Format of the unread badge, where <c>{0}</c> is how many entries were missed.</summary>
        [Category("Appearance")]
        [DefaultValue("{0} new")]
        [Localizable(true)]
        [Description("Format of the unread badge, where {0} is how many entries were missed.")]
        public string NewEntriesFormat
        {
            get { return _newEntriesFormat; }
            set
            {
                string wanted = string.IsNullOrEmpty(value) ? "{0}" : value;
                if (_newEntriesFormat == wanted)
                {
                    return;
                }

                _newEntriesFormat = wanted;
                Invalidate();
            }
        }

        /// <summary>
        /// Caption inside the filter box. Left unset it follows the user interface culture, which is how
        /// the strip reads in Chinese and in English without the host writing anything.
        /// </summary>
        [Category("Localization")]
        [Localizable(true)]
        [Description("Caption inside the filter box; unset follows the UI culture.")]
        public string FilterHint
        {
            get { return _filterHint ?? DefaultText("filter", "筛选"); }
            set
            {
                if (_filterHint == value)
                {
                    return;
                }

                _filterHint = value;
                ApplyCaptions();
            }
        }

        /// <summary>True once the filter caption was set by hand.</summary>
        public bool ShouldSerializeFilterHint()
        {
            return _filterHint != null;
        }

        /// <summary>Caption inside the level picker.</summary>
        [Category("Localization")]
        [Localizable(true)]
        [Description("Caption inside the level picker; unset follows the UI culture.")]
        public string LevelsHint
        {
            get { return _levelsHint ?? DefaultText("levels", "级别"); }
            set
            {
                if (_levelsHint == value)
                {
                    return;
                }

                _levelsHint = value;
                ApplyCaptions();
            }
        }

        /// <summary>True once the level picker caption was set by hand.</summary>
        public bool ShouldSerializeLevelsHint()
        {
            return _levelsHint != null;
        }

        /// <summary>Caption of the follow switch while it keeps the newest entry on screen.</summary>
        [Category("Localization")]
        [Localizable(true)]
        [Description("Caption of the follow switch while it keeps the newest entry on screen.")]
        public string FollowOnText
        {
            get { return _followOnText ?? DefaultText("follow", "跟随"); }
            set
            {
                if (_followOnText == value)
                {
                    return;
                }

                _followOnText = value;
                ApplyCaptions();
            }
        }

        /// <summary>True once the follow caption was set by hand.</summary>
        public bool ShouldSerializeFollowOnText()
        {
            return _followOnText != null;
        }

        /// <summary>Caption of the follow switch while the tail is released.</summary>
        [Category("Localization")]
        [Localizable(true)]
        [Description("Caption of the follow switch while the tail is released.")]
        public string FollowOffText
        {
            get { return _followOffText ?? DefaultText("paused", "已暂停"); }
            set
            {
                if (_followOffText == value)
                {
                    return;
                }

                _followOffText = value;
                ApplyCaptions();
            }
        }

        /// <summary>True once the paused caption was set by hand.</summary>
        public bool ShouldSerializeFollowOffText()
        {
            return _followOffText != null;
        }

        /// <summary>Caption of the button that copies the highlighted range.</summary>
        [Category("Localization")]
        [Localizable(true)]
        [Description("Caption of the button that copies the highlighted range.")]
        public string CopyText
        {
            get { return _copyText ?? DefaultText("Copy", "复制"); }
            set
            {
                if (_copyText == value)
                {
                    return;
                }

                _copyText = value;
                ApplyCaptions();
            }
        }

        /// <summary>True once the copy caption was set by hand.</summary>
        public bool ShouldSerializeCopyText()
        {
            return _copyText != null;
        }

        /// <summary>Caption of the button that empties the ledger.</summary>
        [Category("Localization")]
        [Localizable(true)]
        [Description("Caption of the button that empties the ledger.")]
        public string ClearText
        {
            get { return _clearText ?? DefaultText("Clear", "清空"); }
            set
            {
                if (_clearText == value)
                {
                    return;
                }

                _clearText = value;
                ApplyCaptions();
            }
        }

        /// <summary>True once the clear caption was set by hand.</summary>
        public bool ShouldSerializeClearText()
        {
            return _clearText != null;
        }

        /// <summary>Caption of the button that writes the listed view to a file.</summary>
        [Category("Localization")]
        [Localizable(true)]
        [Description("Caption of the button that writes the listed view to a file.")]
        public string ExportText
        {
            get { return _exportText ?? DefaultText("Export", "导出"); }
            set
            {
                if (_exportText == value)
                {
                    return;
                }

                _exportText = value;
                ApplyCaptions();
            }
        }

        /// <summary>True once the export caption was set by hand.</summary>
        public bool ShouldSerializeExportText()
        {
            return _exportText != null;
        }

        /// <summary>Pushes every caption into the strip and gives the buttons their room back.</summary>
        private void ApplyCaptions()
        {
            if (_search != null)
            {
                _search.PlaceholderText = FilterHint;
            }

            if (_levels != null)
            {
                _levels.PlaceholderText = LevelsHint;
            }

            if (_follow != null)
            {
                _follow.OnContent = FollowOnText;
                _follow.OffContent = FollowOffText;
            }

            if (_copy != null)
            {
                _copy.Text = CopyText;
            }

            if (_clear != null)
            {
                _clear.Text = ClearText;
            }

            if (_export != null)
            {
                _export.Text = ExportText;
            }

            LayoutToolbar();
            Invalidate();
        }

        /// <summary>
        /// The wording a control of this family defaults to, chosen from the culture the interface is
        /// running in. A host that sets the caption owns it, whatever the culture says.
        /// </summary>
        private static string DefaultText(string english, string chinese)
        {
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? chinese : english;
        }

        /// <summary>Text of the highlighted range, rows separated as they are on screen.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("Text of the highlighted range, rows separated as they are on screen.")]
        public string SelectedText
        {
            get { return BuildText(_selFrom, _selTo, false); }
        }

        /// <summary>True while a non-empty range is highlighted.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("True while a non-empty range is highlighted.")]
        public bool HasSelection
        {
            get
            {
                Endpoint first;
                Endpoint last;
                if (!TryOrder(_selFrom, _selTo, out first, out last))
                {
                    return false;
                }

                return first.Sequence != last.Sequence || first.Part != last.Part || first.Char != last.Char;
            }
        }

        /// <summary>The entry the rows are currently keyed to, or null when the view is empty.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("The entry the rows are currently keyed to, or null when the view is empty.")]
        public FluentLogEntry ActiveEntry
        {
            get { return EntryOf(_activeSequence); }
        }

        // ------------------------------------------------------------------ appending

        /// <summary>Appends a Trace entry.</summary>
        [Description("Appends a Trace entry.")]
        public void Trace(string message)
        {
            Add(message, FluentLogLevel.Trace, null, null);
        }

        /// <summary>Appends a Debug entry.</summary>
        [Description("Appends a Debug entry.")]
        public void Debug(string message)
        {
            Add(message, FluentLogLevel.Debug, null, null);
        }

        /// <summary>Appends an Info entry.</summary>
        [Description("Appends an Info entry.")]
        public void Info(string message)
        {
            Add(message, FluentLogLevel.Info, null, null);
        }

        /// <summary>Appends a Warn entry.</summary>
        [Description("Appends a Warn entry.")]
        public void Warn(string message)
        {
            Add(message, FluentLogLevel.Warn, null, null);
        }

        /// <summary>Appends an Error entry.</summary>
        [Description("Appends an Error entry.")]
        public void Error(string message)
        {
            Add(message, FluentLogLevel.Error, null, null);
        }

        /// <summary>Appends a Fatal entry.</summary>
        [Description("Appends a Fatal entry.")]
        public void Fatal(string message)
        {
            Add(message, FluentLogLevel.Fatal, null, null);
        }

        /// <summary>Appends a Trace entry coming from a named source.</summary>
        /// <param name="message">Body of the entry.</param>
        /// <param name="source">Value shown in the source column.</param>
        [Description("Appends a Trace entry from a named source.")]
        public void Trace(string message, string source)
        {
            Add(message, FluentLogLevel.Trace, source, null);
        }

        /// <summary>Appends a Debug entry coming from a named source.</summary>
        /// <param name="message">Body of the entry.</param>
        /// <param name="source">Value shown in the source column.</param>
        [Description("Appends a Debug entry from a named source.")]
        public void Debug(string message, string source)
        {
            Add(message, FluentLogLevel.Debug, source, null);
        }

        /// <summary>Appends an Info entry coming from a named source.</summary>
        /// <param name="message">Body of the entry.</param>
        /// <param name="source">Value shown in the source column.</param>
        [Description("Appends an Info entry from a named source.")]
        public void Info(string message, string source)
        {
            Add(message, FluentLogLevel.Info, source, null);
        }

        /// <summary>Appends a Warn entry coming from a named source.</summary>
        /// <param name="message">Body of the entry.</param>
        /// <param name="source">Value shown in the source column.</param>
        [Description("Appends a Warn entry from a named source.")]
        public void Warn(string message, string source)
        {
            Add(message, FluentLogLevel.Warn, source, null);
        }

        /// <summary>Appends an Error entry coming from a named source.</summary>
        /// <param name="message">Body of the entry.</param>
        /// <param name="source">Value shown in the source column.</param>
        [Description("Appends an Error entry from a named source.")]
        public void Error(string message, string source)
        {
            Add(message, FluentLogLevel.Error, source, null);
        }

        /// <summary>Appends a Fatal entry coming from a named source.</summary>
        /// <param name="message">Body of the entry.</param>
        /// <param name="source">Value shown in the source column.</param>
        [Description("Appends a Fatal entry from a named source.")]
        public void Fatal(string message, string source)
        {
            Add(message, FluentLogLevel.Fatal, source, null);
        }

        /// <summary>Appends an entry of one severity coming from a named source.</summary>
        /// <param name="message">Body of the entry.</param>
        /// <param name="level">Severity, which decides the colour and the tag.</param>
        /// <param name="source">Value shown in the source column.</param>
        [Description("Appends an entry of one severity coming from a named source.")]
        public void Append(string message, FluentLogLevel level, string source)
        {
            Add(message, level, source, null);
        }

        /// <summary>Appends an error with its exception attached, folded behind the type name.</summary>
        /// <param name="message">Body of the entry.</param>
        /// <param name="source">Value shown in the source column.</param>
        /// <param name="exception">Reported through <see cref="FluentLogEntry.ExceptionText"/>.</param>
        [Description("Appends an error with its exception attached, folded behind the type name.")]
        public void Append(string message, string source, Exception exception)
        {
            Add(message, FluentLogLevel.Error, source, exception == null ? null : exception.ToString());
        }

        /// <summary>Appends one entry.</summary>
        [Description("Appends one entry.")]
        public void Append(FluentLogEntry entry)
        {
            if (entry != null)
            {
                Submit(new List<FluentLogEntry> { entry });
            }
        }

        /// <summary>Appends several entries as one repaint.</summary>
        [Description("Appends several entries as one repaint.")]
        public void AppendLines(IEnumerable<FluentLogEntry> entries)
        {
            if (entries == null)
            {
                return;
            }

            var batch = new List<FluentLogEntry>();
            foreach (FluentLogEntry entry in entries)
            {
                if (entry != null)
                {
                    batch.Add(entry);
                }
            }

            if (batch.Count > 0)
            {
                Submit(batch);
            }
        }

        /// <summary>Appends several messages of one severity as one repaint.</summary>
        [Description("Appends several messages of one severity as one repaint.")]
        public void AppendLines(IEnumerable<string> messages, FluentLogLevel level)
        {
            if (messages == null)
            {
                return;
            }

            var batch = new List<FluentLogEntry>();
            foreach (string message in messages)
            {
                batch.Add(new FluentLogEntry(message, level));
            }

            if (batch.Count > 0)
            {
                Submit(batch);
            }
        }

        private void Add(string message, FluentLogLevel level, string source, string exceptionText)
        {
            var entry = new FluentLogEntry(message ?? string.Empty, level);
            if (source != null)
            {
                entry.Source = source;
            }

            if (exceptionText != null)
            {
                entry.ExceptionText = exceptionText;
            }

            Submit(new List<FluentLogEntry> { entry });
        }

        /// <summary>
        /// Puts a batch on the UI thread. Several calls made before the thread returns to its message
        /// queue are applied together, which is what keeps a producer logging in a tight loop from
        /// costing an invalidation per line. Before the handle exists the batch is applied directly,
        /// so entries queued up during start-up are already there on the first paint.
        /// </summary>
        private void Submit(List<FluentLogEntry> batch)
        {
            if (!IsHandleCreated)
            {
                Apply(batch);
                return;
            }

            if (!InvokeRequired)
            {
                Apply(batch);
                return;
            }

            bool post;
            lock (_gate)
            {
                _queued.AddRange(batch);
                post = !_queuedPosted;
                if (post)
                {
                    _queuedPosted = true;
                }
            }

            if (post)
            {
                BeginInvoke(new Action(Flush));
            }
        }

        private void Flush()
        {
            List<FluentLogEntry> batch;
            lock (_gate)
            {
                _queuedPosted = false;
                if (_queued.Count == 0)
                {
                    return;
                }

                batch = new List<FluentLogEntry>(_queued);
                _queued.Clear();
            }

            Apply(batch);
        }

        private void Apply(List<FluentLogEntry> batch)
        {
            EnsureMetrics();
            int dropped = 0;
            int listed = 0;
            foreach (FluentLogEntry entry in batch)
            {
                entry.Sequence = _nextSequence++;
                _entries.Add(entry);
                if (_entries.Count > _maxEntries)
                {
                    DropOldest();
                    dropped++;
                }

                if (Passes(entry))
                {
                    AddRows(_lines, entry);
                    listed++;
                }

                EventHandler<FluentLogEntryEventArgs> added = EntryAdded;
                if (added != null)
                {
                    added(this, new FluentLogEntryEventArgs(entry));
                }
            }

            PruneHead();
            RecomputeWidth();
            TrimSelection();

            if (_autoScroll)
            {
                _offsetY = MaxOffsetY;
                _offsetX = 0;
            }
            else
            {
                _pendingEntries += listed;
                ClampScroll();
            }

            if (dropped > 0)
            {
                RaiseTrimmed();
            }

            Invalidate();
            InvalidateToolbarCount();
        }

        private void RaiseTrimmed()
        {
            EventHandler handler = EntriesTrimmed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void DropOldest()
        {
            if (_entries.Count == 0)
            {
                return;
            }

            _entries[0].Sequence = -1;
            _entries.RemoveAt(0);
            _headSequence++;
            _trimmed++;
        }

        /// <summary>
        /// A <see cref="TextWriter"/> view of the ledger for <c>Console.SetOut</c> or
        /// <c>process.StandardOutput</c>. Text is split into lines on the newline and a half line waits
        /// for its rest, so a producer that writes in pieces still produces whole entries.
        /// </summary>
        [Description("Returns a TextWriter that turns streamed text into entries.")]
        public TextWriter AsTextWriter()
        {
            return AsTextWriter(string.Empty, FluentLogLevel.Info);
        }

        /// <summary>A <see cref="TextWriter"/> view that stamps a source and a default severity.</summary>
        /// <param name="source">Value for the source column of everything written through it.</param>
        /// <param name="level">Severity assumed when a line does not declare one.</param>
        [Description("Returns a TextWriter that stamps a source and a default severity on each entry.")]
        public TextWriter AsTextWriter(string source, FluentLogLevel level)
        {
            var writer = new FluentLogTextWriter(
                delegate(string text, FluentLogLevel detected, string named)
                {
                    Add(text, detected, named, null);
                },
                level,
                false);
            writer.Source = source ?? string.Empty;
            return writer;
        }

        /// <summary>
        /// A <see cref="System.Diagnostics.TraceListener"/> that puts <c>Trace</c> output into this
        /// ledger, honouring the severity of structured trace events.
        /// </summary>
        [Description("Returns a TraceListener that puts Trace output into this ledger.")]
        public FluentLogTraceListener AsTraceListener()
        {
            return new FluentLogTraceListener(this);
        }

        /// <summary>Empties the ledger and resets the counters.</summary>
        [Description("Empties the ledger and resets the counters.")]
        public void Clear()
        {
            if (IsHandleCreated && InvokeRequired)
            {
                BeginInvoke(new Action(Clear));
                return;
            }

            DetachSource();
            _entries.Clear();
            _lines.Clear();
            _headSequence = 0;
            _nextSequence = 0;
            _trimmed = 0;
            _pendingEntries = 0;
            _contentWidth = 0;
            _visibleEntries = 0;
            _activeSequence = -1;
            lock (_gate)
            {
                _queued.Clear();
            }

            SetSelection(Endpoint.None, Endpoint.None);
            ResetScroll();
            Invalidate();
            InvalidateToolbarCount();
        }

        private void DetachSource()
        {
            if (_source != null)
            {
                _source.CollectionChanged -= OnSourceChanged;
                _source = null;
            }
        }

        private void OnSourceChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            // A bound source is re-read whole: following individual moves and replacements costs more
            // than one pass over a list the ceiling keeps to a few thousand entries.
            List<FluentLogEntry> taken = ReadSource(_dataSource);
            int trimmedBefore = _trimmed;
            _entries.Clear();
            _lines.Clear();
            _activeSequence = -1;
            SetSelection(Endpoint.None, Endpoint.None);
            Adopt(taken);
            Rebuild();
            if (_trimmed != trimmedBefore)
            {
                RaiseTrimmed();
            }
            if (_autoScroll)
            {
                _offsetY = MaxOffsetY;
            }

            InvalidateToolbarCount();
        }

        // ------------------------------------------------------------------ rows

        private sealed class Line
        {
            public long Sequence;
            public int Part;
            public bool ExceptionLine;
            public string Text = string.Empty;
            public int SourceStart;
            public int TagStart;
            public int BodyStart;
            public int ContentLength;
            public int HintLength;
            public int HintStart;
            public int HintX;
            public int HintRight;
            public bool CompactHint;
            public int Width;
            public bool Plain = true;
            public FluentLogLevel Level;
        }

        private struct Endpoint
        {
            public long Sequence;
            public int Part;
            public int Char;

            public static readonly Endpoint None = new Endpoint { Sequence = -1, Part = 0, Char = 0 };

            public static Endpoint Of(Line line, int character)
            {
                return new Endpoint { Sequence = line.Sequence, Part = line.Part, Char = character };
            }
        }

        private static bool Before(Endpoint a, Endpoint b)
        {
            if (a.Sequence != b.Sequence)
            {
                return a.Sequence < b.Sequence;
            }

            if (a.Part != b.Part)
            {
                return a.Part < b.Part;
            }

            return a.Char < b.Char;
        }

        private static bool TryOrder(Endpoint a, Endpoint b, out Endpoint first, out Endpoint last)
        {
            if (a.Sequence < 0 || b.Sequence < 0)
            {
                first = Endpoint.None;
                last = Endpoint.None;
                return false;
            }

            if (Before(b, a))
            {
                first = b;
                last = a;
            }
            else
            {
                first = a;
                last = b;
            }

            return true;
        }

        private bool Passes(FluentLogEntry entry)
        {
            if (((int)_visibleLevels & (1 << (int)entry.Level)) == 0)
            {
                return false;
            }

            // A search field that is not in scope any more still carries its text, so the filter has to
            // look at the fields the caller asked for rather than assume both are live.
            if (_searchText.Length != 0)
            {
                bool inMessage = (_searchIn & FluentLogSearchIn.Message) == FluentLogSearchIn.Message
                    && entry.Message != null
                    && entry.Message.IndexOf(_searchText, StringComparison.OrdinalIgnoreCase) >= 0;
                bool inSource = (_searchIn & FluentLogSearchIn.Source) == FluentLogSearchIn.Source
                    && entry.Source != null
                    && entry.Source.IndexOf(_searchText, StringComparison.OrdinalIgnoreCase) >= 0;
                if (!inMessage && !inSource)
                {
                    return false;
                }
            }

            return true;
        }

        private static string[] LinesOf(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return new string[] { string.Empty };
            }

            return text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        }

        private static string LevelName(FluentLogLevel level)
        {
            switch (level)
            {
                case FluentLogLevel.Trace:
                    return "TRACE";
                case FluentLogLevel.Debug:
                    return "DEBUG";
                case FluentLogLevel.Warn:
                    return "WARN";
                case FluentLogLevel.Error:
                    return "ERROR";
                case FluentLogLevel.Fatal:
                    return "FATAL";
                default:
                    return "INFO";
            }
        }

        /// <summary>
        /// Builds the columns ahead of a body: timestamp, source and level tag, each in a field of a
        /// fixed width so messages start at the same character on every row. The prefix is made of
        /// spaces when a column is switched off, which keeps the message column where it was.
        /// </summary>
        private string PrefixOf(FluentLogEntry entry, out int sourceStart, out int tagStart, out int bodyStart)
        {
            var builder = new StringBuilder();
            sourceStart = 0;
            tagStart = 0;

            if (_showTimestamp)
            {
                builder.Append(entry.Timestamp.ToString(_timestampFormat, CultureInfo.InvariantCulture));
                builder.Append(' ', ColumnGap);
            }

            sourceStart = builder.Length;
            if (_showSource)
            {
                string source = entry.Source ?? string.Empty;
                builder.Append(source.Length > _sourceChars
                    ? source.Substring(0, _sourceChars - 1).PadRight(_sourceChars, '.')
                    : source.PadRight(_sourceChars));
                builder.Append(' ', ColumnGap);
            }

            tagStart = builder.Length;
            if (_showLevelTags)
            {
                builder.Append(('[' + LevelName(entry.Level) + ']').PadRight(LevelTagChars));
            }
            else
            {
                builder.Append(' ', LevelTagChars);
            }

            builder.Append(' ');
            bodyStart = builder.Length;
            return builder.ToString();
        }

        private Line Compose(FluentLogEntry entry, int part, string body, bool exceptionLine, string hint)
        {
            int sourceStart;
            int tagStart;
            int bodyStart;
            string prefix = PrefixOf(entry, out sourceStart, out tagStart, out bodyStart);

            string text;
            if (exceptionLine)
            {
                // Trace lines hang under the message column, so the fold still reads as one entry.
                bodyStart = prefix.Length + ExceptionIndent.Length;
                text = prefix + ExceptionIndent + body;
            }
            else
            {
                text = prefix + body;
            }

            int content = text.Length;
            int hintLength = 0;
            int hintStart = 0;
            if (!string.IsNullOrEmpty(hint))
            {
                hintLength = hint.Length;
                hintStart = content + ColumnGap;
                text = text + new string(' ', ColumnGap) + hint;
            }

            bool plain = true;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < 32 || text[i] > 126)
                {
                    plain = false;
                    break;
                }
            }

            var line = new Line
            {
                Sequence = entry.Sequence,
                Part = part,
                ExceptionLine = exceptionLine,
                Text = text,
                SourceStart = sourceStart,
                TagStart = tagStart,
                BodyStart = bodyStart,
                HintLength = hintLength,
                HintStart = hintStart,
                ContentLength = content,
                Plain = plain,
                Level = entry.Level
            };

            line.Width = plain ? text.Length * _cellWidth : MeasureTextWidth(line, text.Length);
            return line;
        }

        private void AddRows(List<Line> target, FluentLogEntry entry)
        {
            string[] message = LinesOf(entry.Message);
            bool hasException = !string.IsNullOrEmpty(entry.ExceptionText);
            // The marker stays in place once the trace is open so the same click folds it back.
            string hint = hasException
                ? (entry.Expanded ? CollapseGlyph + entry.ExceptionType : ExpandGlyph + entry.ExceptionType)
                : null;

            for (int i = 0; i < message.Length; i++)
            {
                target.Add(Compose(entry, i, message[i], false, i == message.Length - 1 ? hint : null));
            }

            if (!hasException || !entry.Expanded)
            {
                return;
            }

            string[] trace = LinesOf(entry.ExceptionText);
            for (int i = 0; i < trace.Length; i++)
            {
                if (i == trace.Length - 1 && trace[i].Length == 0)
                {
                    continue;
                }

                target.Add(Compose(entry, message.Length + i, trace[i], true, null));
            }
        }

        private void PruneHead()
        {
            int cut = 0;
            while (cut < _lines.Count && _lines[cut].Sequence < _headSequence)
            {
                cut++;
            }

            if (cut > 0)
            {
                _lines.RemoveRange(0, cut);
            }
        }

        /// <summary>Rebuilds the listed rows from the ledger, applying the level and text filters.</summary>
        private void Rebuild()
        {
            EnsureMetrics();
            _lines.Clear();
            for (int i = 0; i < _entries.Count; i++)
            {
                if (Passes(_entries[i]))
                {
                    AddRows(_lines, _entries[i]);
                }
            }

            RecomputeWidth();
            TrimSelection();
            ClampScroll();
            Invalidate();
            InvalidateToolbarCount();
        }

        /// <summary>
        /// Re-composes every listed row. An entry already in the ledger is copied into the rows, so
        /// changing its message, level, source or expansion after the fact needs this call, or the
        /// cheaper <see cref="SetExpanded"/> for the expansion alone.
        /// </summary>
        [Description("Re-composes every listed row, for entries changed after they were appended.")]
        public void RefreshEntries()
        {
            Rebuild();
        }

        private void RecomputeWidth()
        {
            _contentWidth = 0;
            _visibleEntries = 0;
            long counted = -1;
            for (int i = 0; i < _lines.Count; i++)
            {
                Line line = _lines[i];
                if (line.Width > _contentWidth)
                {
                    _contentWidth = line.Width;
                }

                if (line.Sequence != counted)
                {
                    counted = line.Sequence;
                    _visibleEntries++;
                }
            }
        }

        private int RowIndexOf(long sequence, int part)
        {
            int index = _lines.BinarySearch(new Line { Sequence = sequence, Part = part }, LineOrder.Shared);
            if (index >= 0)
            {
                return index;
            }

            // Rows of the same entry are contiguous, so the row just before where an exact match would
            // sit is the closest one that still belongs to the same text.
            int before = ~index - 1;
            return before < 0 ? -1 : before;
        }

        /// <summary>Compares rows by entry order first, then by the row within that entry.</summary>
        private sealed class LineOrder : IComparer<Line>
        {
            public static readonly LineOrder Shared = new LineOrder();

            public int Compare(Line a, Line b)
            {
                if (a.Sequence != b.Sequence)
                {
                    return a.Sequence < b.Sequence ? -1 : 1;
                }

                return a.Part - b.Part;
            }
        }

        private int IndexOf(Endpoint endpoint)
        {
            if (endpoint.Sequence < _headSequence)
            {
                return -1;
            }

            int index = RowIndexOf(endpoint.Sequence, endpoint.Part);
            if (index < 0)
            {
                return -1;
            }

            Line line = _lines[index];
            return line.Sequence == endpoint.Sequence && line.Part == endpoint.Part ? index : -1;
        }

        private void TrimSelection()
        {
            if (_selFrom.Sequence >= 0 && IndexOf(_selFrom) < 0)
            {
                _selFrom = Endpoint.None;
            }

            if (_selTo.Sequence >= 0 && IndexOf(_selTo) < 0)
            {
                _selTo = Endpoint.None;
            }

            if (_selFrom.Sequence < 0 || _selTo.Sequence < 0)
            {
                _selFrom = Endpoint.None;
                _selTo = Endpoint.None;
            }
        }

        private FluentLogEntry EntryOf(long sequence)
        {
            if (sequence < _headSequence)
            {
                return null;
            }

            int index = (int)(sequence - _headSequence);
            return index >= 0 && index < _entries.Count ? _entries[index] : null;
        }

        // ------------------------------------------------------------------ metrics

        private void EnsureMetrics()
        {
            if (_cellWidth > 0 && _rowHeight > 0)
            {
                return;
            }

            Graphics g = MeasureSurface();
            Size cell = TextRenderer.MeasureText(g, "M", Font, Size.Empty, TextFlags);
            Size block = TextRenderer.MeasureText(g, "Mg", Font, Size.Empty, TextFlags);
            _cellWidth = Math.Max(1, cell.Width);
            _textHeight = Math.Max(1, block.Height);
            _rowHeight = Math.Max(_textHeight + Scale(3), Scale(17));
        }

        private static TextFormatFlags TextFlags
        {
            get { return TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine; }
        }

        /// <summary>
        /// A drawing surface for measuring only. Rows are composed while the ledger changes, which can
        /// be before the control has ever been shown, and a screen device context measures a font
        /// exactly as the control will draw it at the same point size.
        /// </summary>
        private Graphics MeasureSurface()
        {
            if (_measure == null)
            {
                _measure = IsHandleCreated ? CreateGraphics() : Graphics.FromHwnd(IntPtr.Zero);
            }

            return _measure;
        }

        private int MeasureTextWidth(Line line, int length)
        {
            if (length <= 0)
            {
                return 0;
            }

            return Math.Max(0, TextRenderer.MeasureText(MeasureSurface(), line.Text.Substring(0, length), Font, Size.Empty, TextFlags).Width);
        }

        /// <summary>Pixel offset of a character inside a row, from the text origin.</summary>
        private int CharToX(Line line, int character)
        {
            if (character <= 0)
            {
                return 0;
            }

            if (line.Plain || character >= line.Text.Length)
            {
                return character >= line.Text.Length ? line.Width : character * _cellWidth;
            }

            return MeasureTextWidth(line, character);
        }

        /// <summary>Character under a pixel offset inside a row.</summary>
        private int CharAtX(Line line, int x)
        {
            if (x <= 0)
            {
                return 0;
            }

            if (line.Plain)
            {
                return Math.Min(line.ContentLength, (x + _cellWidth / 2) / _cellWidth);
            }

            int low = 0;
            int high = line.ContentLength;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (MeasureTextWidth(line, middle) <= x)
                {
                    low = middle;
                }
                else
                {
                    high = middle - 1;
                }
            }

            return low;
        }

        private int TextLeft
        {
            get { return Scale(LevelBarWidth + LevelBarGap); }
        }

        private int RowsTop
        {
            get { return _showToolbar ? Scale(ToolbarHeight) : 0; }
        }

        private int ViewportHeight
        {
            get { return Math.Max(0, Height - RowsTop); }
        }

        private int MaxOffsetY
        {
            get { return Math.Max(0, _lines.Count * _rowHeight - ViewportHeight); }
        }

        private int MaxOffsetX
        {
            get { return Math.Max(0, TextLeft + _contentWidth + Scale(8) - Width); }
        }

        private void ClampScroll()
        {
            int maxY = MaxOffsetY;
            if (_offsetY > maxY)
            {
                _offsetY = maxY;
            }

            if (_offsetY < 0)
            {
                _offsetY = 0;
            }

            int maxX = MaxOffsetX;
            if (_offsetX > maxX)
            {
                _offsetX = maxX;
            }

            if (_offsetX < 0)
            {
                _offsetX = 0;
            }
        }

        private void ResetScroll()
        {
            _offsetY = 0;
            _offsetX = 0;
            UpdateBar();
        }

        /// <summary>Scrolls so the newest entry is on screen, following it from then on.</summary>
        [Description("Scrolls so the newest entry is on screen, following it from then on.")]
        public void ScrollToEnd()
        {
            EnsureMetrics();
            _offsetY = MaxOffsetY;
            _pendingEntries = 0;
            _autoScroll = true;
            if (_lines.Count > 0)
            {
                _activeSequence = _lines[_lines.Count - 1].Sequence;
            }

            SyncFollowSwitch();
            Invalidate();
            UpdateBar();
        }

        /// <summary>Scrolls an entry's first row into view and makes it the active one.</summary>
        [Description("Scrolls an entry's first row into view and makes it the active one.")]
        public void ScrollToEntry(FluentLogEntry entry)
        {
            if (entry == null)
            {
                return;
            }

            EnsureMetrics();
            int index = RowIndexOf(entry.Sequence, 0);
            if (index < 0)
            {
                return;
            }

            _activeSequence = entry.Sequence;
            EnsureRowVisible(index);
            Invalidate();
        }

        /// <summary>Expands or folds the stack trace of one entry and repaints the rows around it.</summary>
        [Description("Expands or folds the stack trace of one entry and repaints the rows around it.")]
        public void SetExpanded(FluentLogEntry entry, bool expanded)
        {
            if (entry == null || entry.Expanded == expanded)
            {
                return;
            }

            entry.Expanded = expanded;
            Rebuild();
        }

        // ------------------------------------------------------------------ selection

        private void SetSelection(Endpoint from, Endpoint to)
        {
            _selFrom = from;
            _selTo = to;
            EventHandler handler = SelectionChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>Clears the highlighted range.</summary>
        [Description("Clears the highlighted range.")]
        public void ClearSelection()
        {
            if (_selFrom.Sequence >= 0 || _selTo.Sequence >= 0)
            {
                SetSelection(Endpoint.None, Endpoint.None);
                Invalidate();
            }
        }

        /// <summary>Highlights every listed row, which is what Ctrl+A does.</summary>
        [Description("Highlights every listed row, which is what Ctrl+A does.")]
        public void SelectAll()
        {
            if (_lines.Count == 0)
            {
                return;
            }

            EnsureMetrics();
            SetSelection(Endpoint.Of(_lines[0], 0), Endpoint.Of(_lines[_lines.Count - 1], _lines[_lines.Count - 1].ContentLength));
            Invalidate();
        }

        private Endpoint EndpointAt(int x, int y)
        {
            if (_lines.Count == 0)
            {
                return Endpoint.None;
            }

            int index = RowIndexAt(y);
            Line line = _lines[index];
            return Endpoint.Of(line, CharAtX(line, x - TextLeft + _offsetX));
        }

        private int RowIndexAt(int y)
        {
            int index = (y - RowsTop + _offsetY) / Math.Max(1, _rowHeight);
            if (index < 0)
            {
                index = 0;
            }

            if (index > _lines.Count - 1)
            {
                index = _lines.Count - 1;
            }

            return index;
        }

        private string BuildText(Endpoint a, Endpoint b, bool whole)
        {
            if (_lines.Count == 0)
            {
                return string.Empty;
            }

            Endpoint first;
            Endpoint last;
            if (whole)
            {
                first = Endpoint.Of(_lines[0], 0);
                last = Endpoint.Of(_lines[_lines.Count - 1], _lines[_lines.Count - 1].ContentLength);
            }
            else if (!TryOrder(a, b, out first, out last))
            {
                return string.Empty;
            }

            int from = RowIndexOf(first.Sequence, first.Part);
            int to = RowIndexOf(last.Sequence, last.Part);
            if (from < 0 || to < from)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            for (int i = from; i <= to && i < _lines.Count; i++)
            {
                Line line = _lines[i];
                int start = i == from ? Math.Min(first.Char, line.ContentLength) : 0;
                int end = i == to ? Math.Min(last.Char, line.ContentLength) : line.ContentLength;
                if (end < start)
                {
                    end = start;
                }

                if (builder.Length > 0)
                {
                    builder.Append(Environment.NewLine);
                }

                builder.Append(line.Text.Substring(start, end - start));
            }

            return builder.ToString();
        }

        /// <summary>Copies the highlighted text to the clipboard; false when nothing is selected.</summary>
        [Description("Copies the highlighted text to the clipboard; false when nothing is selected.")]
        public bool CopySelected()
        {
            return PutOnClipboard(BuildText(_selFrom, _selTo, false));
        }

        /// <summary>
        /// Copies the whole listed view, columns included, to the clipboard. The filter applies, so this
        /// is what the reader is looking at rather than the whole ledger.
        /// </summary>
        [Description("Copies the whole listed view, columns included, honouring the current filter.")]
        public bool CopyAll()
        {
            return PutOnClipboard(BuildText(Endpoint.None, Endpoint.None, true));
        }

        private bool PutOnClipboard(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            try
            {
                Clipboard.SetText(text);
                return true;
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                // Another process is holding the clipboard open. The highlight stays put so the reader
                // can try again instead of losing the range to an exception.
                return false;
            }
        }

        /// <summary>
        /// Writes the listed entries to a file as tab separated columns, an attached stack trace
        /// indented under its entry. The filter applies, so the export matches what is on screen.
        /// </summary>
        [Description("Writes the listed entries to a file as tab separated columns, honouring the filter.")]
        public void ExportTo(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("A file name is required.", "path");
            }

            var builder = new StringBuilder();
            for (int i = 0; i < _entries.Count; i++)
            {
                FluentLogEntry entry = _entries[i];
                if (!Passes(entry))
                {
                    continue;
                }

                builder.Append(entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture))
                    .Append('\t').Append(LevelName(entry.Level))
                    .Append('\t').Append(entry.Source ?? string.Empty)
                    .Append('\t').Append((entry.Message ?? string.Empty).Replace('\r', ' ').Replace('\n', ' '))
                    .Append(Environment.NewLine);

                foreach (string raw in LinesOf(entry.ExceptionText))
                {
                    if (raw.Length == 0)
                    {
                        continue;
                    }

                    builder.Append(ExceptionIndent).Append(raw).Append(Environment.NewLine);
                }
            }

            File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));
        }

        // ------------------------------------------------------------------ painting

        /// <summary>The rows, selection, badge and focus cue are all drawn here.</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            FluentGraphics.SetupGraphics(g);
            EnsureMetrics();

            FluentPalette p = Palette;
            Color surface = ControlHelper.GetEffectiveBackground(this);
            if (_showToolbar)
            {
                using (var pen = new Pen(AccentColor.Blend(p.ControlAltFillTertiary, surface)))
                {
                    int rule = RowsTop - 1;
                    g.DrawLine(pen, 0, rule, Width, rule);
                }
            }

            PaintCount(g, p);

            Endpoint first;
            Endpoint last;
            bool selecting = TryOrder(_selFrom, _selTo, out first, out last);
            int selFrom = selecting ? RowIndexOf(first.Sequence, first.Part) : -1;
            int selTo = selecting ? RowIndexOf(last.Sequence, last.Part) : -1;
            int from = Math.Max(0, _offsetY / Math.Max(1, _rowHeight));
            // A row is painted while its top edge sits above the bottom of the viewport, so the offset
            // adds to the visible span rather than subtracting from it.
            int to = Math.Min(_lines.Count - 1, Math.Max(0, ViewportHeight + _offsetY - 1) / Math.Max(1, _rowHeight));

            for (int i = from; i <= to; i++)
            {
                PaintRow(g, i, selFrom, selTo, first, last, p, surface);
            }

            if (_pendingEntries > 0 && !_autoScroll)
            {
                PaintBadge(g, p, surface);
            }

            if (Focused && ShowFocusCues && _activeSequence >= 0)
            {
                // A ring around the whole control would enclose the toolbar too, which reads as the
                // panel itself being selected. The list and the tree mark the row they are on; so here.
                int active = RowIndexOf(_activeSequence, 0);
                if (active >= from && active <= to)
                {
                    int y = RowsTop + active * _rowHeight - _offsetY;
                    // The ring starts after the severity bar, which is what tells the row apart at a
                    // glance; a ring laid over it would hide the one thing the row is being read for.
                    int left = Scale(LevelBarWidth) + 1;
                    FluentGraphics.DrawFocusVisual(g, new RectangleF(left, y + 2, Width - left - 2, _rowHeight - 4),
                        FluentGraphics.ControlCornerRadius, p);
                }
            }

            // GDI writes a zero alpha wherever it lays a glyph, which a translucent backdrop reads as
            // a hole. One pass over the painted surface costs less than repairing each row.
            FluentGraphics.RepairTextAlpha(g, new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height)), surface);
        }

        private void PaintRow(Graphics g, int index, int selFrom, int selTo, Endpoint first, Endpoint last,
            FluentPalette p, Color surface)
        {
            Line line = _lines[index];
            int y = RowsTop + index * _rowHeight - _offsetY;
            int top = y + Math.Max(0, (_rowHeight - _textHeight) / 2);
            int x = TextLeft - _offsetX;
            Color ink = InkOf(line.Level, p, line.ExceptionLine);

            if (index >= selFrom && index <= selTo)
            {
                int start = index == selFrom ? Math.Min(first.Char, line.ContentLength) : 0;
                int end = index == selTo ? Math.Min(last.Char, line.ContentLength) : line.ContentLength;
                int x0 = x + CharToX(line, start);
                int x1 = x + CharToX(line, end);
                if (x1 > x0)
                {
                    // An unfocused view keeps the range visible without competing with the window's own
                    // accent, which is what a reader expects from a list that lost focus.
                    Color band = Focused
                        ? AccentColor.Blend(p.AccentFillSelectedTextBackground, surface)
                        : AccentColor.Blend(p.ControlAltFillQuarternary, surface);
                    using (var brush = new SolidBrush(band))
                    {
                        g.FillRectangle(brush, x0, y, x1 - x0, _rowHeight);
                    }
                }
            }
            else if (line.Sequence == _activeSequence && !Focused)
            {
                using (var brush = new SolidBrush(AccentColor.Blend(p.SubtleFillSecondary, surface)))
                {
                    g.FillRectangle(brush, 0, y, Width, _rowHeight);
                }
            }

            // The timestamp and the source share the quiet ink; the level tag onwards belongs to the row.
            int leading = line.ExceptionLine ? line.BodyStart : line.TagStart;
            if (leading > 0)
            {
                FluentGraphics.DrawText(g, Slice(line, 0, leading), Font, p.TextFillTertiary, new Point(x, top));
            }

            if (!line.ExceptionLine && line.BodyStart > line.TagStart)
            {
                FluentGraphics.DrawText(g, Slice(line, line.TagStart, line.BodyStart - line.TagStart), Font, ink,
                    new Point(x + CharToX(line, line.TagStart), top));
            }

            int body = line.ContentLength - line.BodyStart;
            if (body > 0)
            {
                FluentGraphics.DrawText(g, Slice(line, line.BodyStart, body), Font, ink,
                    new Point(x + CharToX(line, line.BodyStart), top));
            }

            if (line.HintLength > 0)
            {
                PlaceHint(line);
                if (line.CompactHint)
                {
                    // The pinned arrow sits over whatever text is there, so it gets its own piece of the pane.
                    using (var back = new SolidBrush(surface))
                    {
                        g.FillRectangle(back, line.HintX - Scale(4), y, line.HintRight - line.HintX + Scale(8), _rowHeight);
                    }
                }

                int shown = line.CompactHint ? GlyphChars : line.HintLength;
                FluentGraphics.DrawText(g, Slice(line, line.HintStart, shown), Font, p.TextFillSecondary,
                    new Point(line.HintX, top));
            }

            using (var brush = new SolidBrush(BarInkOf(line.Level, p, line.ExceptionLine, ink)))
            {
                g.FillRectangle(brush, 0, y, Scale(LevelBarWidth), _rowHeight);
            }
        }

        /// <summary>
        /// Where one row's fold marker is drawn. It follows the message, but a row wider than the pane
        /// would push it out of reach, so the marker shrinks to its arrow and is pinned to the right
        /// edge, where it stays clickable; scrolling sideways still shows the full type name.
        /// </summary>
        private void PlaceHint(Line line)
        {
            int baseX = TextLeft - _offsetX;
            int natural = baseX + CharToX(line, line.HintStart);
            int edge = Width - (_bar != null && _bar.Visible ? Scale(15) : 0) - Scale(6);
            line.CompactHint = false;
            line.HintX = natural;
            line.HintRight = baseX + CharToX(line, line.Text.Length);
            if (line.HintRight <= edge)
            {
                return;
            }

            int arrow = CharToX(line, line.HintStart + GlyphChars) - CharToX(line, line.HintStart);
            line.CompactHint = true;
            line.HintX = Math.Max(baseX, edge - arrow);
            line.HintRight = line.HintX + arrow;
        }

        /// <summary>
        /// Colour one row is drawn in. The level decides it, except that a folded trace belongs to a
        /// failure and reads as one even when the message above it was only a warning. An override of the
        /// level wins over the token it would have read, and only over that level.
        /// </summary>
        private Color InkOf(FluentLogLevel level, FluentPalette p, bool exceptionLine)
        {
            if (exceptionLine)
            {
                return p.SystemFillCritical;
            }

            Color wanted;
            if (_levelColors != null && _levelColors.TryForeground(level, out wanted))
            {
                return wanted;
            }

            switch (level)
            {
                case FluentLogLevel.Trace:
                    return p.TextFillTertiary;
                case FluentLogLevel.Debug:
                    return p.TextFillSecondary;
                case FluentLogLevel.Warn:
                    return p.SystemFillCaution;
                case FluentLogLevel.Error:
                case FluentLogLevel.Fatal:
                    return p.SystemFillCritical;
                default:
                    return p.TextFillPrimary;
            }
        }

        /// <summary>The bar beside a row takes its own override, and the row colour when it has none.</summary>
        private Color BarInkOf(FluentLogLevel level, FluentPalette p, bool exceptionLine, Color ink)
        {
            if (exceptionLine)
            {
                return ink;
            }

            Color wanted;
            if (_levelColors != null && _levelColors.TryBar(level, out wanted))
            {
                return wanted;
            }

            return ink;
        }

        /// <summary>Overrides are read while painting, so a change only needs a repaint.</summary>
        private void OnLevelColorsChanged()
        {
            Invalidate();
        }

        private static string Slice(Line line, int start, int length)
        {
            if (start < 0 || length <= 0 || start >= line.Text.Length)
            {
                return string.Empty;
            }

            if (start + length > line.Text.Length)
            {
                length = line.Text.Length - start;
            }

            return line.Text.Substring(start, length);
        }

        private Rectangle BadgeBounds()
        {
            EnsureMetrics();
            string text = string.Format(CultureInfo.InvariantCulture, _newEntriesFormat, _pendingEntries);
            int width = TextRenderer.MeasureText(MeasureSurface(), text, Font, Size.Empty, TextFlags).Width + Scale(16);
            int height = Scale(BadgeHeight);
            // Kept clear of the scroll bar that overlays the right edge, so a click always reaches the
            // badge rather than the thumb underneath it.
            int right = Width - Scale(24);
            int bottom = Height - Scale(8);
            return new Rectangle(right - width, bottom - height, width, height);
        }

        private void PaintBadge(Graphics g, FluentPalette p, Color surface)
        {
            Rectangle bounds = BadgeBounds();
            Color fill = p.AccentFillSelectedTextBackground;
            using (var brush = new SolidBrush(fill))
            {
                FluentGraphics.FillRoundedRect(g, brush, new RectangleF(bounds.X, bounds.Y, bounds.Width, bounds.Height),
                    FluentGraphics.ControlCornerRadius);
            }

            using (var pen = new Pen(AccentColor.Blend(p.ControlAltFillQuarternary, surface)))
            {
                FluentGraphics.DrawRoundedRect(g, pen, new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1f, bounds.Height - 1f),
                    FluentGraphics.ControlCornerRadius);
            }

            string text = string.Format(CultureInfo.InvariantCulture, _newEntriesFormat, _pendingEntries);
            var origin = new Point(bounds.X + Scale(8), bounds.Y + Math.Max(0, (bounds.Height - _textHeight) / 2));
            FluentGraphics.DrawText(g, text, Font, p.TextOnAccentSelectedText, origin);
        }

        private void PaintCount(Graphics g, FluentPalette p)
        {
            if (!_showToolbar)
            {
                return;
            }

            string text = _visibleEntries == _entries.Count
                ? _visibleEntries.ToString(CultureInfo.InvariantCulture)
                : _visibleEntries + " / " + _entries.Count;
            Font font = FluentTypography.Caption;
            Size measured = TextRenderer.MeasureText(g, text, font, Size.Empty,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            var origin = new Point(Scale(8), Math.Max(0, (RowsTop - measured.Height) / 2));
            FluentGraphics.DrawText(g, text, font, Enabled ? p.TextFillSecondary : p.TextFillDisabled, origin);
        }

        private void InvalidateToolbarCount()
        {
            if (_showToolbar && IsHandleCreated)
            {
                Invalidate(new Rectangle(0, 0, Width, RowsTop));
            }
        }

        // ------------------------------------------------------------------ tool strip

        private void BuildToolbar()
        {
            _search = new FluentSearchBar
            {
                SearchMode = FluentSearchMode.Suggest,
                TabStop = true
            };
            _search.SearchInvoked += OnToolbarSearch;
            _search.SearchCleared += OnToolbarSearchCleared;

            // Six level names never fit the shell, and a truncated "TRA…" says nothing. The first one
            // plus the count of the rest is what the strip has room for.
            _levels = new FluentCheckComboBox
            {
                Separator = " ",
                MaxSelectedItemsDisplay = 1
            };
            for (int i = 0; i <= (int)FluentLogLevel.Fatal; i++)
            {
                _levels.Items.Add(LevelName((FluentLogLevel)i));
            }

            _levels.CheckedItemsChanged += OnToolbarLevelsChanged;

            _follow = new FluentToggleSwitch { Checked = true };
            _follow.CheckedChanged += OnToolbarFollowChanged;

            _copy = new FluentButton { AutoSize = false };
            _copy.Click += OnToolbarCopy;
            _clear = new FluentButton { AutoSize = false };
            _clear.Click += OnToolbarClear;
            _export = new FluentButton { AutoSize = false };
            _export.Click += OnToolbarExport;

            _bar = new FluentScrollBar { Orientation = Orientation.Vertical, Dynamic = true, TabStop = false };
            _bar.ValueChanged += OnBarValueChanged;

            Controls.Add(_search);
            Controls.Add(_levels);
            Controls.Add(_follow);
            Controls.Add(_copy);
            Controls.Add(_clear);
            Controls.Add(_export);
            Controls.Add(_bar);
            ApplyCaptions();
            SyncLevelChecks();
            ApplyToolbarVisibility();
        }

        private void ApplyToolbarVisibility()
        {
            if (_search == null)
            {
                return;
            }

            _search.Visible = _showToolbar;
            _levels.Visible = _showToolbar;
            _follow.Visible = _showToolbar;
            _copy.Visible = _showToolbar;
            _clear.Visible = _showToolbar;
            _export.Visible = _showToolbar;
            LayoutToolbar();
        }

        /// <summary>
        /// Splits the strip into the counter, the filter box and the commands. A log view is often
        /// parked in a narrow side panel, so the widgets give way from the least important one: the
        /// follow switch, then the level picker, then the clear button. The filter box and the commands
        /// that move text out of the control stay.
        /// </summary>
        private void LayoutToolbar()
        {
            if (_search == null)
            {
                return;
            }

            int barWidth = Scale(14);
            _bar.SetBounds(Width - barWidth - 1, RowsTop + 1, barWidth, Math.Max(0, Height - RowsTop - 2));
            UpdateBar();

            if (!_showToolbar)
            {
                return;
            }

            int edge = Scale(8);
            int gap = Scale(6);
            int height = Scale(28);
            int top = Math.Max(gap, (Scale(ToolbarHeight) - height) / 2);
            int button = Scale(56);
            int exportButton = Scale(64);
            int combo = Scale(116);
            int toggle = Scale(78);
            int countWidth = TextRenderer.MeasureText(MeasureSurface(), "00000 / 00000", FluentTypography.Caption,
                Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            int left = edge + countWidth + gap;
            int minSearch = Scale(72);

            bool showFollow = true;
            bool showLevels = true;
            bool showClear = true;
            int demand = gap + exportButton + gap + button + gap + button + gap + toggle + gap + combo;
            while (showFollow || showLevels || showClear)
            {
                if (Width - edge - left - demand >= minSearch + gap)
                {
                    break;
                }

                if (showFollow)
                {
                    showFollow = false;
                    demand -= gap + toggle;
                }
                else if (showLevels)
                {
                    showLevels = false;
                    demand -= gap + combo;
                }
                else
                {
                    showClear = false;
                    demand -= gap + button;
                }
            }

            _follow.Visible = showFollow;
            _levels.Visible = showLevels;
            _clear.Visible = showClear;

            int right = Width - edge;
            _export.SetBounds(right - exportButton, top, exportButton, height);
            right -= exportButton + gap;
            if (showClear)
            {
                _clear.SetBounds(right - button, top, button, height);
                right -= button + gap;
            }

            _copy.SetBounds(right - button, top, button, height);
            right -= button + gap;
            if (showLevels)
            {
                _levels.SetBounds(right - combo, top, combo, height);
                right -= combo + gap;
            }

            if (showFollow)
            {
                _follow.SetBounds(right - toggle, top, toggle, height);
                right -= toggle + gap;
            }

            _search.SetBounds(left, top, Math.Max(minSearch, right - left), height);
        }

        private void UpdateBar()
        {
            if (_bar == null)
            {
                return;
            }

            // The bar runs in the same pixels the view scrolls in, which makes the thumb length the
            // share of the ledger the viewport shows rather than a row count that would round away.
            int content = _lines.Count * Math.Max(1, _rowHeight);
            int max = MaxOffsetY;
            _bar.Minimum = 0;
            _bar.LargeChange = Math.Max(1, ViewportHeight);
            _bar.SmallChange = Math.Max(1, _rowHeight);
            _bar.Maximum = Math.Max(_bar.LargeChange, content);
            _bar.Visible = max > 0;
            if (_bar.Value != _offsetY)
            {
                _bar.Value = _offsetY;
            }
        }

        private void OnBarValueChanged(object sender, EventArgs e)
        {
            if (_bar != null)
            {
                SetScrollY(_bar.Value);
            }
        }

        private void SetScrollY(int offset)
        {
            int max = MaxOffsetY;
            _offsetY = Math.Max(0, Math.Min(max, offset));
            bool atBottom = _offsetY >= max;
            if (atBottom && _pendingEntries > 0)
            {
                _pendingEntries = 0;
                SyncFollowSwitch();
            }

            _autoScroll = atBottom;
            Invalidate();
            UpdateBar();
        }

        private void SyncFollowSwitch()
        {
            if (_follow != null && _follow.Checked != _autoScroll)
            {
                _follow.Checked = _autoScroll;
            }
        }

        private void SyncLevelChecks()
        {
            if (_levels == null)
            {
                return;
            }

            // Each check reports itself through CheckedItemsChanged, and the handler reads the whole
            // set back into VisibleLevels. Without the guard the second item is compared against a
            // mask the first item already narrowed, so an "all levels" view ends up showing TRACE only.
            _levelsSyncing = true;
            try
            {
                for (int i = 0; i <= (int)FluentLogLevel.Fatal; i++)
                {
                    _levels.SetItemChecked(i, (_visibleLevels & (FluentLogLevels)(1 << i)) != 0);
                }
            }
            finally
            {
                _levelsSyncing = false;
            }
        }

        private void OnToolbarSearch(object sender, FluentSearchEventArgs e)
        {
            SearchText = e == null ? string.Empty : e.Keyword;
        }

        private void OnToolbarSearchCleared(object sender, EventArgs e)
        {
            SearchText = string.Empty;
        }

        private void OnToolbarLevelsChanged(object sender, EventArgs e)
        {
            if (_levels == null || _levelsSyncing)
            {
                return;
            }

            var mask = FluentLogLevels.None;
            foreach (int index in _levels.CheckedIndices)
            {
                if (index >= 0 && index <= (int)FluentLogLevel.Fatal)
                {
                    mask |= (FluentLogLevels)(1 << index);
                }
            }

            _visibleLevels = mask;
            Rebuild();
        }

        private void OnToolbarFollowChanged(object sender, EventArgs e)
        {
            if (_follow != null)
            {
                IsAutoScroll = _follow.Checked;
            }
        }

        private void OnToolbarCopy(object sender, EventArgs e)
        {
            if (!CopySelected())
            {
                CopyAll();
            }
        }

        private void OnToolbarClear(object sender, EventArgs e)
        {
            Clear();
        }

        private void OnToolbarExport(object sender, EventArgs e)
        {
            using (var dialog = new SaveFileDialog
            {
                Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
                FileName = "log.txt"
            })
            {
                Form owner = FindForm();
                if (dialog.ShowDialog(owner == null ? this : owner) == DialogResult.OK)
                {
                    ExportTo(dialog.FileName);
                }
            }
        }

        // ------------------------------------------------------------------ input

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Up:
                case Keys.Down:
                case Keys.Left:
                case Keys.Right:
                case Keys.Home:
                case Keys.End:
                case Keys.PageUp:
                case Keys.PageDown:
                case Keys.Enter:
                case Keys.Escape:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        /// <summary>Copy and select all are taken before the form's own menu shortcuts see them.</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.C) && HasSelection)
            {
                CopySelected();
                return true;
            }

            if (keyData == (Keys.Control | Keys.A))
            {
                SelectAll();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            EnsureMetrics();
            bool extend = (e.Modifiers & Keys.Shift) == Keys.Shift;
            int page = Math.Max(1, ViewportHeight / Math.Max(1, _rowHeight) - 1);
            switch (e.KeyCode)
            {
                case Keys.Down:
                    MoveActive(1, extend);
                    e.Handled = true;
                    break;
                case Keys.Up:
                    MoveActive(-1, extend);
                    e.Handled = true;
                    break;
                case Keys.PageDown:
                    MoveActive(page, extend);
                    e.Handled = true;
                    break;
                case Keys.PageUp:
                    MoveActive(-page, extend);
                    e.Handled = true;
                    break;
                case Keys.Home:
                    MoveActiveTo(0, extend);
                    e.Handled = true;
                    break;
                case Keys.End:
                    MoveActiveTo(_lines.Count - 1, extend);
                    e.Handled = true;
                    break;
                case Keys.Left:
                    SetScrollX(_offsetX - Scale(32));
                    e.Handled = true;
                    break;
                case Keys.Right:
                    SetScrollX(_offsetX + Scale(32));
                    e.Handled = true;
                    break;
                case Keys.Enter:
                    RaiseActivated();
                    e.Handled = true;
                    break;
                case Keys.Escape:
                    ClearSelection();
                    e.Handled = true;
                    break;
            }
        }

        private void SetScrollX(int offset)
        {
            int max = MaxOffsetX;
            int value = Math.Max(0, Math.Min(max, offset));
            if (value == _offsetX)
            {
                return;
            }

            _offsetX = value;
            Invalidate();
        }

        private void MoveActive(int delta, bool extend)
        {
            MoveActiveTo(ActiveRowIndex() + delta, extend);
        }

        private void MoveActiveTo(int index, bool extend)
        {
            if (_lines.Count == 0)
            {
                return;
            }

            if (index < 0)
            {
                index = 0;
            }

            if (index > _lines.Count - 1)
            {
                index = _lines.Count - 1;
            }

            Line line = _lines[index];
            _activeSequence = line.Sequence;
            EnsureRowVisible(index);
            if (extend && _selFrom.Sequence >= 0)
            {
                SetSelection(_selFrom, Endpoint.Of(line, line.ContentLength));
            }
            else
            {
                SetSelection(Endpoint.Of(line, 0), Endpoint.Of(line, line.ContentLength));
            }

            Invalidate();
        }

        private int ActiveRowIndex()
        {
            int index = RowIndexOf(_activeSequence, 0);
            return index < 0 ? 0 : index;
        }

        private void EnsureRowVisible(int index)
        {
            int top = index * _rowHeight - _offsetY;
            if (top < 0)
            {
                _offsetY += top;
            }
            else if (top + _rowHeight > ViewportHeight)
            {
                _offsetY += top + _rowHeight - ViewportHeight;
            }

            int max = MaxOffsetY;
            if (_offsetY > max)
            {
                _offsetY = max;
            }

            _autoScroll = _offsetY >= max;
            if (_autoScroll)
            {
                _pendingEntries = 0;
                SyncFollowSwitch();
            }

            UpdateBar();
        }

        private void RaiseActivated()
        {
            EventHandler<FluentLogEntryEventArgs> handler = EntryActivated;
            if (handler != null)
            {
                handler(this, new FluentLogEntryEventArgs(EntryOf(_activeSequence)));
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            EnsureMetrics();
            if (_pendingEntries > 0 && !_autoScroll && BadgeBounds().Contains(e.Location))
            {
                ScrollToEnd();
                return;
            }

            if (_lines.Count == 0 || e.Y < RowsTop)
            {
                return;
            }

            int index = RowIndexAt(e.Y);
            Line line = _lines[index];
            if (line.HintLength > 0 && HintHit(line, e.X))
            {
                FluentLogEntry entry = EntryOf(line.Sequence);
                SetExpanded(entry, entry != null && !entry.Expanded);
                return;
            }

            _dragging = true;
            Endpoint at = EndpointAt(e.X, e.Y);
            _activeSequence = at.Sequence;
            if ((ModifierKeys & Keys.Shift) == Keys.Shift && _selFrom.Sequence >= 0)
            {
                SetSelection(_selFrom, at);
            }
            else
            {
                SetSelection(at, at);
            }

            Invalidate();
        }

        private bool HintHit(Line line, int x)
        {
            PlaceHint(line);
            return x >= line.HintX - Scale(4) && x <= line.HintRight + Scale(4);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_dragging || _lines.Count == 0)
            {
                return;
            }

            Endpoint at = EndpointAt(e.X, e.Y);
            if (e.Y < RowsTop + Scale(4))
            {
                // Walking past an edge extends the range as the view scrolls, so a selection longer
                // than the viewport stays reachable.
                SetScrollY(_offsetY - _rowHeight);
                if (_offsetY <= 0)
                {
                    at = Endpoint.Of(_lines[0], 0);
                }
            }
            else if (e.Y > Height - Scale(4))
            {
                SetScrollY(_offsetY + _rowHeight);
                if (_offsetY >= MaxOffsetY)
                {
                    at = Endpoint.Of(_lines[_lines.Count - 1], _lines[_lines.Count - 1].ContentLength);
                }
            }

            if (e.X < Scale(4) && _offsetX > 0)
            {
                SetScrollX(_offsetX - Scale(24));
            }
            else if (e.X > Width - Scale(4) && _offsetX < MaxOffsetX)
            {
                SetScrollX(_offsetX + Scale(24));
            }

            SetSelection(_selFrom, at);
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                _dragging = false;
            }
        }

        /// <summary>A capture taken elsewhere ends the drag instead of leaving it following the cursor.</summary>
        protected override void OnCaptureLost()
        {
            _dragging = false;
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Y >= RowsTop)
            {
                if (_lines.Count > 0)
                {
                    _activeSequence = _lines[RowIndexAt(e.Y)].Sequence;
                }

                RaiseActivated();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            EnsureMetrics();
            int notches = Math.Abs(e.Delta) / 120;
            if (notches < 1)
            {
                notches = 1;
            }

            if ((ModifierKeys & Keys.Shift) == Keys.Shift)
            {
                SetScrollX(_offsetX + (e.Delta > 0 ? -_rowHeight : _rowHeight) * notches);
                return;
            }

            SetScrollY(_offsetY + (e.Delta > 0 ? -WheelRows : WheelRows) * _rowHeight * notches);
        }

        // ------------------------------------------------------------------ lifetime

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_measure != null)
            {
                // Rows composed before the window existed were measured against the screen device
                // context; a per-monitor window can resolve the same point size to a different cell.
                _measure.Dispose();
                _measure = null;
            }

            _cellWidth = 0;
            _rowHeight = 0;
            EnsureMetrics();
            Rebuild();
            if (_autoScroll)
            {
                _offsetY = MaxOffsetY;
            }

            LayoutToolbar();
            SyncLevelChecks();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            base.OnHandleDestroyed(e);
            if (_measure != null)
            {
                _measure.Dispose();
                _measure = null;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutToolbar();
            EnsureMetrics();
            if (_autoScroll)
            {
                _offsetY = MaxOffsetY;
            }

            ClampScroll();
            Invalidate();
        }

        /// <summary>Rows are laid out on the font's cell, so a font change re-composes them all.</summary>
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            _cellWidth = 0;
            _rowHeight = 0;
            Rebuild();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            _dragging = false;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DetachSource();
                if (_measure != null)
                {
                    _measure.Dispose();
                    _measure = null;
                }

                if (_search != null)
                {
                    _search.SearchInvoked -= OnToolbarSearch;
                    _search.SearchCleared -= OnToolbarSearchCleared;
                }

                if (_levels != null)
                {
                    _levels.CheckedItemsChanged -= OnToolbarLevelsChanged;
                }

                if (_follow != null)
                {
                    _follow.CheckedChanged -= OnToolbarFollowChanged;
                }

                if (_bar != null)
                {
                    _bar.ValueChanged -= OnBarValueChanged;
                }
            }

            base.Dispose(disposing);
        }
    }
}

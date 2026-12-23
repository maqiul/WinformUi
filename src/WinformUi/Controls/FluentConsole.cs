using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using WinformUi.Theming;

namespace WinformUi.Controls
{
    /// <summary>How <see cref="FluentConsole"/> treats ANSI escape sequences in the text it is given.</summary>
    public enum FluentAnsiRendering
    {
        /// <summary>Print the escape characters like any other text.</summary>
        Off,

        /// <summary>Remove the sequences and keep the console's own colours.</summary>
        Strip,

        /// <summary>Colour the text the way the sequence asks for.</summary>
        Parse
    }

    /// <summary>
    /// Console pane: a streaming text surface for process output and unstructured logs, where lines
    /// arrive one after another and the interesting part is what was just printed rather than the whole
    /// history. Honours ANSI colour, trims itself to <see cref="MaxLines"/>, and follows the tail the
    /// same way <see cref="FluentLogView"/> does.
    /// <para>
    /// It is the window, not the ledger. The text box underneath keeps every character it was given in
    /// one document, so a few thousand lines are comfortable and a hundred thousand are not. Once the
    /// requirement is "keep the last 20000 records, filter them by level and copy a range", use
    /// <see cref="FluentLogView"/>, which only composes the rows it can actually show.
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("LineWritten")]
    [DefaultProperty("MaxLines")]
    [Description("Streaming console pane with ANSI colour, line trimming and tail following.")]
    [System.ComponentModel.Designer(typeof(WinformUi.Design.FluentLogControlDesigner))]
    public class FluentConsole : FluentRichTextBox
    {
        private const int WmSetRedraw = 0x000B;
        private const int EmGetFirstVisibleLine = 0x00CE;
        private const int DefaultMaxLines = 2000;

        private readonly StringBuilder _lineText = new StringBuilder();
        private int _lineCount;
        private int _maxLines = DefaultMaxLines;
        private bool _autoScroll = true;
        private bool _resolved;
        private FluentLogLevel _pendingLevel = FluentLogLevel.Info;
        private bool _atLineStart = true;
        private bool _boldApplied;
        private bool _showTimestamp;
        private string _timestampFormat = "HH:mm:ss";
        private FluentAnsiRendering _ansiRendering = FluentAnsiRendering.Parse;
        private FluentLogLevel _level = FluentLogLevel.Info;
        private FluentLogLevel _currentLevel = FluentLogLevel.Info;
        private bool _autoDetectLevel;
        private Font _boldFont;
        private string _before = string.Empty;
        private readonly List<ConsoleRecord> _records = new List<ConsoleRecord>();
        private readonly StringBuilder _rawLine = new StringBuilder();
        private FluentLogLevel _rawLevel = FluentLogLevel.Info;
        private DateTime _rawStamp = DateTime.Now;
        private bool _replaying;
        private bool _backApplied;
        private FluentLogLevelColorCollection _levelColors;

        /// <summary>One finished line as it was handed to the pane, before any escape was read.</summary>
        private struct ConsoleRecord
        {
            public string Text;
            public FluentLogLevel Level;
            public DateTime Stamp;
        }

        /// <summary>Replays whatever was written before the pane had a window.</summary>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_before.Length > 0)
            {
                string pending = _before;
                _before = string.Empty;
                Write(pending, _level);
            }
        }

        /// <summary>
        /// Colours are written into the document, not looked up at paint time, so a theme change has to
        /// rewrite the pane. The lines are kept as they arrived for exactly that pass.
        /// </summary>
        protected internal override void ApplyTheme()
        {
            base.ApplyTheme();
            Replay();
        }

        private void Replay()
        {
            if (_replaying || !IsHandleCreated || (_records.Count == 0 && _rawLine.Length == 0))
            {
                return;
            }

            RichTextBox inner = InnerRichTextBox;
            bool pinned = _autoScroll && IsAtBottom();
            _replaying = true;
            SendMessage(inner.Handle, WmSetRedraw, IntPtr.Zero, IntPtr.Zero);
            try
            {
                inner.Clear();
                _lineCount = 0;
                _lineText.Clear();
                _atLineStart = true;
                _resolved = false;
                _boldApplied = false;
                _backApplied = false;
                ConsoleRecord[] kept = _records.ToArray();
                for (int i = 0; i < kept.Length; i++)
                {
                    ConsoleRecord record = kept[i];
                    _rawStamp = record.Stamp;
                    Write(record.Text + "\n", record.Level);
                }

                if (_rawLine.Length > 0)
                {
                    Write(_rawLine.ToString(), _rawLevel);
                }
            }
            finally
            {
                SendMessage(inner.Handle, WmSetRedraw, new IntPtr(1), IntPtr.Zero);
                inner.Invalidate();
                _replaying = false;
            }

            if (_autoScroll && pinned)
            {
                ScrollToEnd();
            }
        }

        /// <summary>Raised once for each completed line, with the escape sequences removed.</summary>
        [Description("Raised once for each completed line, with the escape sequences removed.")]
        public event EventHandler<FluentConsoleLineEventArgs> LineWritten;

        /// <summary>Builds an empty, read-only, monospaced pane that follows its own tail.</summary>
        public FluentConsole()
        {
            _levelColors = new FluentLogLevelColorCollection(new Action(OnLevelColorsChanged));
            IsTextSelectionEnabled = true;
            ReadOnly = true;
            WordWrap = false;
            DetectUrls = false;
            Size = new Size(560, 260);
            Font = FluentTypography.Mono(9f);
            RichTextBox inner = InnerRichTextBox;
            inner.MouseWheel += OnInnerScrolled;
            inner.MouseUp += OnInnerScrolled;
            inner.KeyUp += OnInnerScrolled;
        }

        /// <summary>
        /// Whether the pane keeps the newest line on screen. Scrolling up releases it; returning to the
        /// bottom picks it up again.
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Keeps the newest line on screen. Scrolling up releases it; reaching the bottom re-engages it.")]
        public bool IsAutoScroll
        {
            get { return _autoScroll; }
            set
            {
                _autoScroll = value;
                if (value)
                {
                    ScrollToEnd();
                }
            }
        }

        /// <summary>Lines kept at most; the oldest are cut once enough have piled up. Zero keeps everything.</summary>
        [Category("Behavior")]
        [DefaultValue(DefaultMaxLines)]
        [Description("Lines kept at most; the oldest are cut once enough have piled up. Zero keeps everything.")]
        public int MaxLines
        {
            get { return _maxLines; }
            set
            {
                _maxLines = value < 0 ? 0 : value;
                TrimIfNeeded(true);
            }
        }

        /// <summary>
        /// Colours the severities are written in, in place of the theme tokens each level would read. Only
        /// <see cref="FluentLogLevelColor.Foreground"/> means anything here: the pane has no row bar. Lines
        /// already on screen are rewritten from the records the window keeps, so an override reaches the
        /// whole history rather than only what arrives next.
        /// </summary>
        [Browsable(false)]
        [Category("Appearance")]
        [MergableProperty(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [System.ComponentModel.Editor(typeof(WinformUi.Design.FluentLogLevelColorCollectionEditor), typeof(System.Drawing.Design.UITypeEditor))]
        [Description("Per-severity overrides of the line colours; an unset colour keeps following the theme.")]
        public FluentLogLevelColorCollection LevelColors
        {
            get { return _levelColors; }
        }

        /// <summary>Generated code carries the overrides only when there are any.</summary>
        public bool ShouldSerializeLevelColors()
        {
            return _levelColors != null && _levelColors.Count > 0;
        }

        /// <summary>Puts a timestamp in front of every line.</summary>
        [Category("Appearance")]
        [DefaultValue(false)]
        [Description("Puts a timestamp in front of every line.")]
        public bool ShowTimestamp
        {
            get { return _showTimestamp; }
            set { _showTimestamp = value; }
        }

        /// <summary>Format of the timestamp prefix.</summary>
        [Category("Appearance")]
        [DefaultValue("HH:mm:ss")]
        [Localizable(true)]
        [Description("Format of the timestamp prefix.")]
        public string TimestampFormat
        {
            get { return _timestampFormat; }
            set { _timestampFormat = string.IsNullOrEmpty(value) ? "HH:mm:ss" : value; }
        }

        /// <summary>What the pane does with ANSI escape sequences.</summary>
        [Category("Behavior")]
        [DefaultValue(FluentAnsiRendering.Parse)]
        [Description("What the pane does with ANSI escape sequences: print them, remove them, or honour them.")]
        public FluentAnsiRendering AnsiRendering
        {
            get { return _ansiRendering; }
            set { _ansiRendering = value; }
        }

        /// <summary>Severity that plain output is coloured with.</summary>
        [Category("Behavior")]
        [DefaultValue(FluentLogLevel.Info)]
        [Description("Severity that plain output is coloured with.")]
        public FluentLogLevel Level
        {
            get { return _level; }
            set
            {
                _level = value;
                _currentLevel = value;
            }
        }

        /// <summary>
        /// Classify a line by the word it starts with, so output that already says INFO, WARN, ERROR or
        /// EXCEPTION arrives coloured correctly without the caller restating it.
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(false)]
        [Description("Classify a line by the word it starts with: INFO, WARN, ERROR, FATAL, DEBUG, TRACE or EXCEPTION.")]
        public bool AutoDetectLevel
        {
            get { return _autoDetectLevel; }
            set { _autoDetectLevel = value; }
        }

        /// <summary>Lines the pane currently holds, counting the unfinished one.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Description("Lines the pane currently holds, counting the unfinished one.")]
        public int LineCount
        {
            get { return _lineCount; }
        }

        /// <summary>Appends text; a newline inside it closes the line, and text without one stays open.</summary>
        [Description("Appends text. A newline inside it closes the line; text without one stays open on screen.")]
        public void Write(string text)
        {
            Write(text, _level);
        }

        /// <summary>Appends text of one severity, splitting it into lines on every newline.</summary>
        [Description("Appends text of one severity, splitting it into lines on every newline.")]
        public void Write(string text, FluentLogLevel level)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            if (!IsHandleCreated)
            {
                // Nothing can be coloured before the text box has a window, and a character written
                // then would be lost. The opening lines wait here and go in on the first paint.
                _before += text;
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke(new Action<string, FluentLogLevel>(Write), text, level);
                return;
            }

            RichTextBox inner = InnerRichTextBox;
            bool pinned = _autoScroll && IsAtBottom();
            bool hadHandle = inner.IsHandleCreated;
            if (hadHandle)
            {
                SendMessage(inner.Handle, WmSetRedraw, IntPtr.Zero, IntPtr.Zero);
            }

            try
            {
                int start = 0;
                while (start <= text.Length)
                {
                    int newline = text.IndexOf('\n', start);
                    string piece = newline < 0 ? text.Substring(start) : text.Substring(start, newline - start);
                    if (piece.Length > 0)
                    {
                        // The line is opened by its first character, not by the call that happens to
                        // carry it. A write ending in a newline would otherwise leave an empty line
                        // holding the old severity, and the next call would be coloured with that.
                        BeginLine(level);
                        if (!_replaying)
                        {
                            if (_rawLine.Length == 0)
                            {
                                _rawLevel = level;
                                _rawStamp = DateTime.Now;
                            }

                            _rawLine.Append(piece);
                        }

                        Emit(piece);
                    }

                    if (newline < 0)
                    {
                        break;
                    }

                    if (!_replaying)
                    {
                        _records.Add(new ConsoleRecord
                        {
                            Text = _rawLine.ToString(),
                            Level = _rawLevel,
                            Stamp = _rawStamp
                        });
                        _rawLine.Clear();
                    }

                    EndLine();
                    start = newline + 1;
                }
            }
            finally
            {
                if (hadHandle)
                {
                    SendMessage(inner.Handle, WmSetRedraw, new IntPtr(1), IntPtr.Zero);
                    inner.Invalidate();
                }
            }

            TrimIfNeeded(false);
            if (_autoScroll && pinned)
            {
                ScrollToEnd();
            }

        }

        /// <summary>Appends one line of the current severity.</summary>
        [Description("Appends one line of the current severity.")]
        public void WriteLine(string text)
        {
            Write((text ?? string.Empty) + "\n", _level);
        }

        /// <summary>Appends one line of one severity.</summary>
        [Description("Appends one line of one severity.")]
        public void WriteLine(FluentLogLevel level, string text)
        {
            Write((text ?? string.Empty) + "\n", level);
        }

        /// <summary>
        /// Closes an unfinished line, for a caller that streamed a prompt and wants the pane to start a
        /// fresh row without any text of its own.
        /// </summary>
        [Description("Closes an unfinished line so the next write starts on a fresh row.")]
        public void Newline()
        {
            Write("\n", _level);
        }

        /// <summary>
        /// Marks the start of a line and remembers the severity it was written at. The severity is not
        /// settled here: a classifier needs the first characters, which may arrive on a later call.
        /// </summary>
        private void BeginLine(FluentLogLevel level)
        {
            if (!_atLineStart)
            {
                return;
            }

            _atLineStart = false;
            _resolved = false;
            _pendingLevel = level;
        }

        private void Emit(string piece)
        {
            if (!_resolved)
            {
                _resolved = true;
                _currentLevel = _autoDetectLevel
                    ? FluentLogLevelRouter.Detect(piece, _pendingLevel)
                    : _pendingLevel;
                if (_showTimestamp)
                {
                    ApplyRaw(null, false, true);
                    DateTime when = _replaying ? _rawStamp : DateTime.Now;
                    Append(when.ToString(_timestampFormat, CultureInfo.InvariantCulture) + " ");
                }
            }

            if (_ansiRendering == FluentAnsiRendering.Off)
            {
                ApplyRaw(null, false, false);
                Append(piece);
                _lineText.Append(piece);
                return;
            }

            List<Segment> segments;
            AnsiText.Parse(piece, out segments);
            for (int i = 0; i < segments.Count; i++)
            {
                Segment segment = segments[i];
                if (segment.Text.Length == 0)
                {
                    continue;
                }

                Color ink = ConsoleInk(_currentLevel);
                if (_ansiRendering == FluentAnsiRendering.Strip)
                {
                    ApplyRaw(null, false, false);
                }
                else
                {
                    Color? back = segment.Style.HasBack ? segment.Style.Back : (Color?)null;
                    Color fore = segment.Style.HasFore ? segment.Style.Fore : ink;
                    ApplyRaw(back, segment.Style.Bold, false, fore);
                }

                Append(segment.Text);
                _lineText.Append(segment.Text);
            }
        }

        private void EndLine()
        {
            ApplyRaw(null, false, false);
            Append(Environment.NewLine);
            _lineCount++;
            _atLineStart = true;
            string text = _lineText.ToString();
            _lineText.Clear();
            if (_replaying)
            {
                return;
            }

            EventHandler<FluentConsoleLineEventArgs> handler = LineWritten;
            if (handler != null)
            {
                handler(this, new FluentConsoleLineEventArgs(text, _currentLevel));
            }
        }

        private void Append(string text)
        {
            InnerRichTextBox.AppendText(text);
        }

        private void ApplyRaw(Color? back, bool bold, bool dim)
        {
            ApplyRaw(back, bold, dim, dim ? Palette.TextFillTertiary : ConsoleInk(_currentLevel));
        }

        private void ApplyRaw(Color? back, bool bold, bool dim, Color fore)
        {
            RichTextBox inner = InnerRichTextBox;
            inner.SelectionStart = inner.TextLength;
            inner.SelectionLength = 0;
            inner.SelectionColor = fore;
            if (back.HasValue)
            {
                inner.SelectionBackColor = back.Value;
                _backApplied = true;
            }
            else if (_backApplied)
            {
                // A coloured run leaves its background at the caret, so the next one has to be pushed
                // back to the shell. Until that happens the document carries no background of its own,
                // which is what lets it follow the shell through hover and theme changes.
                inner.SelectionBackColor = inner.BackColor;
                _backApplied = false;
            }

            if (bold == _boldApplied)
            {
                return;
            }

            // A bold run needs a different font handle, and asking the text box for SelectionFont on
            // every run builds a new one each time, so the pane remembers which face is in effect.
            _boldApplied = bold;
            Font wanted = bold ? _boldFont ?? (_boldFont = new Font(Font, FontStyle.Bold)) : Font;
            inner.SelectionFont = wanted;
        }

        /// <summary>The colour one severity is written in: its override, or the active theme's token.</summary>
        private Color ConsoleInk(FluentLogLevel level)
        {
            Color wanted;
            if (_levelColors != null && _levelColors.TryForeground(level, out wanted))
            {
                return wanted;
            }

            FluentPalette p = Palette;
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

        /// <summary>
        /// Colour is written into the document rather than looked up at paint time, so an override only
        /// reaches the lines already on screen by replaying them, the same pass a theme change takes.
        /// </summary>
        private void OnLevelColorsChanged()
        {
            Replay();
        }

        private void TrimIfNeeded(bool force)
        {
            if (_maxLines <= 0 || _lineCount <= _maxLines)
            {
                return;
            }

            RichTextBox inner = InnerRichTextBox;
            // Deleting one line per arrival would move the whole document every time, so the pane lets
            // the overflow build up and cuts it off in a single pass.
            int overflow = _lineCount - _maxLines;
            if (!force && overflow < Math.Max(16, _maxLines / 8))
            {
                return;
            }

            int index = inner.GetFirstCharIndexFromLine(overflow);
            if (index <= 0)
            {
                return;
            }

            inner.Select(0, index);
            // The pane is read-only to the keyboard, and a read-only RichTextBox quietly refuses a
            // SelectedText assignment, so the ceiling lifts the flag for the cut and puts it back.
            bool editable = inner.ReadOnly;
            inner.ReadOnly = false;
            try
            {
                inner.SelectedText = string.Empty;
            }
            finally
            {
                inner.ReadOnly = editable;
            }

            inner.SelectionStart = inner.TextLength;
            inner.SelectionLength = 0;
            _lineCount -= overflow;
            int cut = Math.Min(overflow, _records.Count);
            if (cut > 0)
            {
                _records.RemoveRange(0, cut);
            }
        }

        private void OnInnerScrolled(object sender, EventArgs e)
        {
            // The scroll position only settles once the message has been handled, so the viewport is
            // read a turn later instead of at the stale position.
            if (!IsHandleCreated)
            {
                return;
            }

            BeginInvoke(new Action(delegate
            {
                bool atBottom = IsAtBottom();
                _autoScroll = atBottom;
            }));
        }

        private bool IsAtBottom()
        {
            RichTextBox inner = InnerRichTextBox;
            if (!inner.IsHandleCreated || inner.TextLength == 0)
            {
                return true;
            }

            int firstVisible = (int)SendMessage(inner.Handle, EmGetFirstVisibleLine, IntPtr.Zero, IntPtr.Zero);
            int bottomLine = inner.GetLineFromCharIndex(inner.GetCharIndexFromPosition(
                new Point(2, Math.Max(2, inner.ClientSize.Height - 2))));
            int lastLine = inner.GetLineFromCharIndex(Math.Max(0, inner.TextLength - 1));
            return lastLine <= Math.Max(firstVisible, bottomLine);
        }

        /// <summary>Scrolls to the newest line.</summary>
        [Description("Scrolls to the newest line.")]
        public void ScrollToEnd()
        {
            RichTextBox inner = InnerRichTextBox;
            inner.SelectionStart = inner.TextLength;
            inner.SelectionLength = 0;
            try
            {
                inner.ScrollToCaret();
            }
            catch (ExternalException)
            {
                // Rich edit answers the caret scroll with E_FAIL while its document is still being
                // laid out, which is common the moment a pane is created with text already queued.
                // The scroll is cosmetic and the next write repeats it, so losing one is cheaper
                // than taking down the host with it.
            }
        }

        /// <summary>Empties the pane and its counters.</summary>
        [Description("Empties the pane and its counters.")]
        public new void Clear()
        {
            base.Clear();
            _lineText.Clear();
            _lineCount = 0;
            _atLineStart = true;
            _resolved = false;
            _boldApplied = false;
            _backApplied = false;
            _records.Clear();
            _rawLine.Clear();
        }

        /// <summary>Copies everything the pane holds to the clipboard.</summary>
        [Description("Copies everything the pane holds to the clipboard.")]
        public bool CopyAll()
        {
            string text = InnerRichTextBox.Text;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            try
            {
                Clipboard.SetText(text);
                return true;
            }
            catch (ExternalException)
            {
                return false;
            }
        }

        /// <summary>
        /// A <see cref="TextWriter"/> view of the pane for <c>process.StandardOutput</c> or
        /// <c>Console.SetOut</c>. Output that never finishes its line still appears, because the pane
        /// writes what arrives rather than waiting for a newline.
        /// </summary>
        [Description("Returns a TextWriter for process output or Console.SetOut.")]
        public TextWriter AsTextWriter()
        {
            return new FluentLogTextWriter(WriteConsoleLine, _level, _autoDetectLevel);
        }

        private void WriteConsoleLine(string text, FluentLogLevel level, string source)
        {
            WriteLine(level, string.IsNullOrEmpty(source) ? text : source + " " + text);
        }

        /// <summary>
        /// A <see cref="System.Diagnostics.TraceListener"/> that puts <c>Trace</c> output into this
        /// pane, honouring the severity of structured trace events.
        /// </summary>
        [Description("Returns a TraceListener that puts Trace output into this pane.")]
        public FluentLogTraceListener AsTraceListener()
        {
            return new FluentLogTraceListener(this);
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        /// <summary>One run of text carrying the style an escape sequence asked for.</summary>
        private struct Segment
        {
            public string Text;
            public AnsiStyle Style;
        }

        /// <summary>Style state carried between runs while a line is parsed.</summary>
        private struct AnsiStyle
        {
            public bool HasFore;
            public Color Fore;
            public bool HasBack;
            public Color Back;
            public bool Bold;
        }

        /// <summary>
        /// Splits a string on ANSI escape sequences and turns the colour codes into runs. Anything that
        /// is not a colour code is dropped rather than drawn: a cursor movement or a charset designator
        /// means nothing in a text box, and its raw characters would only litter the line.
        /// </summary>
        private static class AnsiText
        {
            public static void Parse(string text, out List<Segment> segments)
            {
                segments = new List<Segment>();
                var style = new AnsiStyle();
                var builder = new StringBuilder();
                int i = 0;
                while (i < text.Length)
                {
                    char c = text[i];
                    if (c == '\x1b' && i + 1 < text.Length && text[i + 1] == '[')
                    {
                        int end = i + 2;
                        while (end < text.Length && (text[end] < '@' || text[end] > '~'))
                        {
                            end++;
                        }

                        char final = end < text.Length ? text[end] : '\0';
                        if (final == 'm')
                        {
                            Push(segments, builder, style);
                            ApplySgr(text.Substring(i + 2, end - (i + 2)), ref style);
                        }

                        i = end + 1;
                        continue;
                    }

                    if (c == '\x1b' && i + 1 < text.Length && text[i + 1] == ']')
                    {
                        int end = i + 2;
                        while (end < text.Length && text[end] != '\a'
                            && !(text[end] == '\x1b' && end + 1 < text.Length && text[end + 1] == '\\'))
                        {
                            end++;
                        }

                        i = end < text.Length ? (text[end] == '\a' ? end + 1 : end + 2) : text.Length;
                        continue;
                    }

                    if (c == '\x1b')
                    {
                        i += 2;
                        continue;
                    }

                    if (c == '\r')
                    {
                        // A bare carriage return restarts a progress line. The pane appends instead of
                        // overwriting, so the control character is dropped and the text still reads.
                        i++;
                        continue;
                    }

                    builder.Append(c);
                    i++;
                }

                Push(segments, builder, style);
            }

            private static void Push(List<Segment> segments, StringBuilder builder, AnsiStyle style)
            {
                if (builder.Length == 0)
                {
                    return;
                }

                segments.Add(new Segment { Text = builder.ToString(), Style = style });
                builder.Clear();
            }

            private static void ApplySgr(string parameters, ref AnsiStyle style)
            {
                if (parameters.Length == 0)
                {
                    style = new AnsiStyle();
                    return;
                }

                string[] parts = parameters.Split(';');
                for (int i = 0; i < parts.Length; i++)
                {
                    int code;
                    if (!int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out code))
                    {
                        code = 0;
                    }

                    if (code == 0)
                    {
                        style = new AnsiStyle();
                        continue;
                    }

                    if (code == 1)
                    {
                        style.Bold = true;
                        continue;
                    }

                    if (code == 22)
                    {
                        style.Bold = false;
                        continue;
                    }

                    if (code == 39)
                    {
                        style.HasFore = false;
                        continue;
                    }

                    if (code == 49)
                    {
                        style.HasBack = false;
                        continue;
                    }

                    if ((code == 38 || code == 48) && i + 1 < parts.Length)
                    {
                        int mode;
                        if (!int.TryParse(parts[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out mode))
                        {
                            continue;
                        }

                        if (mode == 5 && i + 2 < parts.Length)
                        {
                            int index;
                            if (int.TryParse(parts[i + 2], NumberStyles.Integer, CultureInfo.InvariantCulture, out index))
                            {
                                SetPalette(ref style, code == 38, index);
                            }

                            i += 2;
                            continue;
                        }

                        if (mode == 2 && i + 4 < parts.Length)
                        {
                            int r;
                            int g;
                            int b;
                            if (int.TryParse(parts[i + 2], NumberStyles.Integer, CultureInfo.InvariantCulture, out r)
                                && int.TryParse(parts[i + 3], NumberStyles.Integer, CultureInfo.InvariantCulture, out g)
                                && int.TryParse(parts[i + 4], NumberStyles.Integer, CultureInfo.InvariantCulture, out b))
                            {
                                Color color = Color.FromArgb(Clamp(r), Clamp(g), Clamp(b));
                                if (code == 38)
                                {
                                    style.HasFore = true;
                                    style.Fore = color;
                                }
                                else
                                {
                                    style.HasBack = true;
                                    style.Back = color;
                                }
                            }

                            i += 4;
                            continue;
                        }
                    }

                    if (code >= 30 && code <= 37)
                    {
                        style.HasFore = true;
                        style.Fore = Base16[code - 30];
                        continue;
                    }

                    if (code >= 90 && code <= 97)
                    {
                        style.HasFore = true;
                        style.Fore = Base16[code - 90 + 8];
                        continue;
                    }

                    if (code >= 40 && code <= 47)
                    {
                        style.HasBack = true;
                        style.Back = Base16[code - 40];
                        continue;
                    }

                    if (code >= 100 && code <= 107)
                    {
                        style.HasBack = true;
                        style.Back = Base16[code - 100 + 8];
                    }
                }
            }

            private static int Clamp(int value)
            {
                return value < 0 ? 0 : (value > 255 ? 255 : value);
            }

            private static void SetPalette(ref AnsiStyle style, bool foreground, int index)
            {
                Color color = PaletteColor(index);
                if (foreground)
                {
                    style.HasFore = true;
                    style.Fore = color;
                }
                else
                {
                    style.HasBack = true;
                    style.Back = color;
                }
            }

            /// <summary>
            /// Colour for a palette index. The first sixteen follow the terminal convention of a dim and
            /// a bright row; sixteen to two hundred and thirty-one are the six by six by six cube; the
            /// rest is a grey ramp. The named system colours are avoided on purpose: a program that asks
            /// for white means the light end of the palette, not the reader's background.
            /// </summary>
            private static Color PaletteColor(int index)
            {
                if (index < 0)
                {
                    index = 0;
                }

                if (index < 16)
                {
                    return Base16[index];
                }

                if (index < 232)
                {
                    int value = index - 16;
                    return Color.FromArgb(Steps[value / 36], Steps[value / 6 % 6], Steps[value % 6]);
                }

                if (index < 256)
                {
                    int grey = 8 + (index - 232) * 10;
                    return Color.FromArgb(grey, grey, grey);
                }

                return Base16[index % 16];
            }

            private static readonly int[] Steps = { 0, 95, 135, 175, 215, 255 };

            private static readonly Color[] Base16 =
            {
                Color.FromArgb(0, 0, 0),
                Color.FromArgb(205, 49, 49),
                Color.FromArgb(13, 188, 121),
                Color.FromArgb(229, 229, 16),
                Color.FromArgb(36, 114, 200),
                Color.FromArgb(188, 63, 188),
                Color.FromArgb(17, 168, 205),
                Color.FromArgb(229, 229, 229),
                Color.FromArgb(102, 102, 102),
                Color.FromArgb(241, 76, 76),
                Color.FromArgb(35, 209, 139),
                Color.FromArgb(245, 245, 67),
                Color.FromArgb(59, 142, 234),
                Color.FromArgb(207, 106, 207),
                Color.FromArgb(49, 194, 234),
                Color.FromArgb(255, 255, 255)
            };
        }
    }

    /// <summary>Carries the line a <see cref="FluentConsole"/> finished writing.</summary>
    public sealed class FluentConsoleLineEventArgs : EventArgs
    {
        /// <summary>Wraps one completed line.</summary>
        public FluentConsoleLineEventArgs(string text, FluentLogLevel level)
        {
            Text = text ?? string.Empty;
            Level = level;
        }

        /// <summary>The line as it appears, escape sequences removed.</summary>
        [Description("The line as it appears, escape sequences removed.")]
        public string Text { get; private set; }

        /// <summary>Severity the line was coloured with.</summary>
        [Description("Severity the line was coloured with.")]
        public FluentLogLevel Level { get; private set; }
    }
}

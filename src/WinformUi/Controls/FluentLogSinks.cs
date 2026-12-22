using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace WinformUi.Controls
{
    /// <summary>
    /// Reads the severity a line of plain text declares for itself. Output from an existing program
    /// already says what it is, and a bridge that ignores that word would colour every line the same.
    /// </summary>
    internal static class FluentLogLevelRouter
    {
        /// <summary>
        /// Classifies <paramref name="text"/> by the word it opens with. Leading brackets, dashes and
        /// spaces are skipped, because "[ERROR]" and "- Error -" are both common in real output.
        /// </summary>
        public static FluentLogLevel Detect(string text, FluentLogLevel fallback)
        {
            if (string.IsNullOrEmpty(text))
            {
                return fallback;
            }

            int i = 0;
            while (i < text.Length && (text[i] == ' ' || text[i] == '[' || text[i] == '(' || text[i] == '-' || text[i] == '|'))
            {
                i++;
            }

            int rest = text.Length - i;
            if (rest < 3)
            {
                return fallback;
            }

            string head = text.Substring(i, Math.Min(rest, 9)).ToUpperInvariant();
            if (head.StartsWith("FATAL", StringComparison.Ordinal) || head.StartsWith("CRIT", StringComparison.Ordinal))
            {
                return FluentLogLevel.Fatal;
            }

            if (head.StartsWith("ERROR", StringComparison.Ordinal) || head.StartsWith("EXCEPT", StringComparison.Ordinal))
            {
                return FluentLogLevel.Error;
            }

            if (head.StartsWith("WARN", StringComparison.Ordinal))
            {
                return FluentLogLevel.Warn;
            }

            if (head.StartsWith("INFO", StringComparison.Ordinal))
            {
                return FluentLogLevel.Info;
            }

            if (head.StartsWith("DEBUG", StringComparison.Ordinal))
            {
                return FluentLogLevel.Debug;
            }

            if (head.StartsWith("TRACE", StringComparison.Ordinal))
            {
                return FluentLogLevel.Trace;
            }

            return fallback;
        }

        /// <summary>Severity of a <see cref="TraceEventType"/>, mapped onto the levels the controls draw.</summary>
        public static FluentLogLevel FromTraceEvent(TraceEventType eventType)
        {
            switch (eventType)
            {
                case TraceEventType.Critical:
                    return FluentLogLevel.Fatal;
                case TraceEventType.Error:
                    return FluentLogLevel.Error;
                case TraceEventType.Warning:
                    return FluentLogLevel.Warn;
                case TraceEventType.Information:
                    return FluentLogLevel.Info;
                case TraceEventType.Verbose:
                    return FluentLogLevel.Debug;
                default:
                    return FluentLogLevel.Trace;
            }
        }
    }

    /// <summary>
    /// Turns a character stream into log lines: <see cref="FluentLogView.AsTextWriter()"/> and
    /// <see cref="FluentConsole.AsTextWriter()"/> hand one of these back for <c>Console.SetOut</c> or
    /// <c>process.StandardOutput</c>.
    /// <para>
    /// Text is split on <c>\n</c> and a fragment without a newline is held until the rest arrives, so a
    /// producer writing half a line does not push a partial record through. <see cref="Flush"/> hands
    /// whatever is held over, which is what makes a prompt without a trailing newline appear.
    /// </para>
    /// </summary>
    public sealed class FluentLogTextWriter : TextWriter
    {
        private readonly Action<string, FluentLogLevel, string> _sink;
        private readonly StringBuilder _buffer = new StringBuilder();
        private readonly object _gate = new object();
        private FluentLogLevel _level = FluentLogLevel.Info;
        private bool _autoDetectLevel;
        private string _source = string.Empty;

        /// <summary>Wraps a sink that takes one completed line and its severity.</summary>
        /// <param name="sink">Receives each finished line.</param>
        /// <param name="level">Severity assumed when the line does not declare one.</param>
        /// <param name="autoDetectLevel">Classify each line by the word it opens with.</param>
        public FluentLogTextWriter(Action<string, FluentLogLevel, string> sink, FluentLogLevel level, bool autoDetectLevel)
        {
            if (sink == null)
            {
                throw new ArgumentNullException("sink");
            }

            _sink = sink;
            _level = level;
            _autoDetectLevel = autoDetectLevel;
            CoreNewLine = new char[] { '\n' };
        }

        /// <summary>Text written through this writer is reported as UTF-8.</summary>
        public override Encoding Encoding
        {
            get { return Encoding.UTF8; }
        }

        /// <summary>Severity given to a line that does not declare one.</summary>
        public FluentLogLevel Level
        {
            get { return _level; }
            set { _level = value; }
        }

        /// <summary>Whether the leading word of a line decides its severity.</summary>
        public bool AutoDetectLevel
        {
            get { return _autoDetectLevel; }
            set { _autoDetectLevel = value; }
        }

        /// <summary>Source stamped on the lines, for a view that shows a source column.</summary>
        public string Source
        {
            get { return _source; }
            set { _source = value ?? string.Empty; }
        }

        /// <summary>Appends text, delivering every line the text completes.</summary>
        public override void Write(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            List<string> completed = null;
            lock (_gate)
            {
                for (int i = 0; i < value.Length; i++)
                {
                    char c = value[i];
                    if (c == '\n')
                    {
                        if (completed == null)
                        {
                            completed = new List<string>();
                        }

                        completed.Add(Take());
                        continue;
                    }

                    if (c != '\r')
                    {
                        _buffer.Append(c);
                    }
                }
            }

            if (completed != null)
            {
                Deliver(completed);
            }
        }

        /// <summary>Appends one character, delivering the line it completes.</summary>
        public override void Write(char value)
        {
            if (value == '\n')
            {
                string line;
                lock (_gate)
                {
                    line = Take();
                }

                var single = new List<string> { line };
                Deliver(single);
                return;
            }

            if (value != '\r')
            {
                Write(value.ToString());
            }
        }

        /// <summary>Writes an empty line.</summary>
        public override void WriteLine()
        {
            Write("\n");
        }

        /// <summary>Writes <paramref name="value"/> and closes the line.</summary>
        public override void WriteLine(string value)
        {
            Write((value ?? string.Empty) + "\n");
        }

        /// <summary>Hands over a line that never received its newline.</summary>
        public override void Flush()
        {
            string tail;
            lock (_gate)
            {
                if (_buffer.Length == 0)
                {
                    return;
                }

                tail = Take();
            }

            var single = new List<string> { tail };
            Deliver(single);
        }

        private string Take()
        {
            string text = _buffer.ToString();
            _buffer.Clear();
            return text;
        }

        private void Deliver(List<string> lines)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                string text = lines[i];
                FluentLogLevel level = _autoDetectLevel
                    ? FluentLogLevelRouter.Detect(text, _level)
                    : _level;
                _sink(text, level, _source);
            }
        }
    }

    /// <summary>
    /// Bridges <c>System.Diagnostics.Trace</c> into one of the log controls, so an application that
    /// already traces gets its output on screen without changing its calls. Works on every framework
    /// this library targets, because it only needs <see cref="TraceListener"/>.
    /// </summary>
    /// <example>
    /// <code>
    /// var view = new FluentLogView();
    /// var listener = new FluentLogTraceListener(view) { AutoDetectLevel = true };
    /// Trace.Listeners.Add(listener);
    /// Trace.WriteLine("WARN disk is almost full");
    /// </code>
    /// </example>
    public sealed class FluentLogTraceListener : TraceListener
    {
        private readonly FluentLogTextWriter _writer;
        private readonly FluentLogView _view;
        private readonly FluentConsole _console;
        private readonly Action<string, FluentLogLevel> _sink;

        /// <summary>Sends trace output to a log view.</summary>
        /// <param name="view">The control that lists the lines.</param>
        public FluentLogTraceListener(FluentLogView view)
            : this(view, null, null)
        {
        }

        /// <summary>Sends trace output to a console pane.</summary>
        /// <param name="console">The control that shows the lines.</param>
        public FluentLogTraceListener(FluentConsole console)
            : this(null, console, null)
        {
        }

        /// <summary>Sends trace output wherever the caller wants it.</summary>
        /// <param name="sink">Receives each line with the severity the trace event carried.</param>
        public FluentLogTraceListener(Action<string, FluentLogLevel> sink)
            : this(null, null, sink)
        {
        }

        private FluentLogTraceListener(FluentLogView view, FluentConsole console, Action<string, FluentLogLevel> sink)
        {
            _view = view;
            _console = console;
            _sink = sink ?? delegate { };
            _writer = new FluentLogTextWriter(Route, FluentLogLevel.Info, false);
        }

        /// <summary>Whether the leading word of a message decides its severity.</summary>
        public bool AutoDetectLevel
        {
            get { return _writer.AutoDetectLevel; }
            set { _writer.AutoDetectLevel = value; }
        }

        /// <summary>Severity of a message that carries no event type and declares nothing.</summary>
        public FluentLogLevel Level
        {
            get { return _writer.Level; }
            set { _writer.Level = value; }
        }

        /// <summary>Source stamped on the lines, matching the view's source column.</summary>
        public string Source
        {
            get { return _writer.Source; }
            set { _writer.Source = value; }
        }

        /// <summary>Writes text; a message containing a newline is split there.</summary>
        public override void Write(string message)
        {
            _writer.Write(message);
        }

        /// <summary>Writes one line.</summary>
        public override void WriteLine(string message)
        {
            _writer.WriteLine(message);
        }

        /// <summary>Routes a plain trace event, keeping the severity the event declared.</summary>
        public override void TraceEvent(TraceEventCache eventCache, string source, TraceEventType eventType, int id, string message)
        {
            Write(message, eventType, source);
        }

        /// <summary>
        /// Routes a formatted trace event, keeping the severity the event declared. <c>Trace.Warning</c>
        /// and its siblings arrive here, so without this the colour would be lost in the format string.
        /// </summary>
        public override void TraceEvent(TraceEventCache eventCache, string source, TraceEventType eventType, int id, string format, params object[] args)
        {
            Write(Format(format, args), eventType, source);
        }

        /// <summary>Formats a message, or hands the pattern back when its braces do not line up.</summary>
        private static string Format(string format, object[] args)
        {
            if (string.IsNullOrEmpty(format) || args == null || args.Length == 0)
            {
                return format ?? string.Empty;
            }

            try
            {
                return string.Format(System.Globalization.CultureInfo.InvariantCulture, format, args);
            }
            catch (FormatException)
            {
                return format;
            }
        }

        /// <summary>Routes a structured trace event, keeping the severity the event declared.</summary>
        public override void TraceData(TraceEventCache eventCache, string source, TraceEventType eventType, int id, object data)
        {
            Write(data == null ? string.Empty : data.ToString(), eventType, source);
        }

        /// <summary>Routes a formatted trace event, keeping the severity the event declared.</summary>
        public override void TraceData(TraceEventCache eventCache, string source, TraceEventType eventType, int id, params object[] data)
        {
            var builder = new StringBuilder();
            for (int i = 0; i < data.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(' ');
                }

                builder.Append(data[i]);
            }

            Write(builder.ToString(), eventType, source);
        }

        /// <summary>Reports a failed assertion as an error.</summary>
        public override void Fail(string message)
        {
            Emit(message ?? string.Empty, FluentLogLevel.Error, null);
        }

        /// <summary>Reports a failed assertion with its detail text.</summary>
        public override void Fail(string message, string detailMessage)
        {
            Emit((message ?? string.Empty) + (string.IsNullOrEmpty(detailMessage) ? string.Empty : " | " + detailMessage),
                FluentLogLevel.Error, null);
        }

        private void Route(string text, FluentLogLevel level, string source)
        {
            Emit(text, level, source);
        }

        private void Write(string text, TraceEventType eventType, string source)
        {
            Emit(text ?? string.Empty, FluentLogLevelRouter.FromTraceEvent(eventType), source);
        }

        private void Emit(string text, FluentLogLevel level, string source)
        {
            if (_view != null)
            {
                _view.Append(text, level, string.IsNullOrEmpty(source) ? _writer.Source : source);
                return;
            }

            if (_console != null)
            {
                _console.WriteLine(level, text);
                return;
            }

            _sink(text, level);
        }
    }
}

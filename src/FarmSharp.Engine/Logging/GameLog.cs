using System.Diagnostics;

namespace FarmSharp.Engine.Logging;

/// <summary>How loud a log line is.</summary>
public enum LogLevel
{
    /// <summary>Something the game did.</summary>
    Info,

    /// <summary>Something the player wrote with <c>Log(...)</c>.</summary>
    Script,

    /// <summary>Something went well.</summary>
    Success,

    /// <summary>Something did not go as intended but the game carried on.</summary>
    Warning,

    /// <summary>A compiler or gate error, or an uncaught exception.</summary>
    Error,
}

/// <summary>One line in the log panel.</summary>
/// <param name="Level">How loud it is.</param>
/// <param name="Text">What it says.</param>
public readonly record struct LogEntry(LogLevel Level, string Text);

/// <summary>
/// The log panel's backing store. Every thread writes to it, so it is the one place in the engine
/// with a lock. Output is rate limited: a script in a tight loop cannot drown the display.
/// </summary>
public sealed class GameLog
{
    private const int Capacity = 500;
    private const int MaxLinesPerSecond = 40;

    private readonly Lock _gate = new();
    private readonly Queue<LogEntry> _entries = new(Capacity);
    private readonly Dictionary<string, long> _lastSeenMs = [];
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    private long _windowStartMs;
    private int _windowCount;
    private int _suppressed;
    private long _revision;

    /// <summary>Bumped on every change, so a renderer can tell whether anything moved.</summary>
    public long Revision => Interlocked.Read(ref _revision);

    /// <summary>Adds a line.</summary>
    /// <param name="level">How loud it is.</param>
    /// <param name="text">What it says.</param>
    public void Write(LogLevel level, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        lock (_gate)
        {
            var now = _clock.ElapsedMilliseconds;
            if (now - _windowStartMs >= 1000)
            {
                if (_suppressed > 0)
                {
                    Append(new LogEntry(LogLevel.Warning, $"... {_suppressed} more line(s) suppressed."));
                    _suppressed = 0;
                }

                _windowStartMs = now;
                _windowCount = 0;
            }

            if (_windowCount >= MaxLinesPerSecond)
            {
                _suppressed++;
                return;
            }

            _windowCount++;
            Append(new LogEntry(level, text));
        }
    }

    /// <summary>
    /// Adds a line at most once every couple of seconds for a given key. Used for the friendly
    /// "nothing to harvest here" nudges, which a loop would otherwise print thousands of times.
    /// </summary>
    /// <param name="key">Groups repeats together.</param>
    /// <param name="level">How loud it is.</param>
    /// <param name="text">What it says.</param>
    public void WriteThrottled(string key, LogLevel level, string text)
    {
        ArgumentNullException.ThrowIfNull(key);
        lock (_gate)
        {
            var now = _clock.ElapsedMilliseconds;
            if (_lastSeenMs.TryGetValue(key, out var last) && now - last < 2000)
            {
                return;
            }

            _lastSeenMs[key] = now;
        }

        Write(level, text);
    }

    /// <summary>Empties the panel.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _entries.Clear();
            _lastSeenMs.Clear();
            _suppressed = 0;
            Interlocked.Increment(ref _revision);
        }
    }

    /// <summary>The most recent lines, oldest first.</summary>
    /// <param name="count">How many to take.</param>
    public LogEntry[] Tail(int count)
    {
        lock (_gate)
        {
            if (count >= _entries.Count)
            {
                return [.. _entries];
            }

            var result = new LogEntry[count];
            var skip = _entries.Count - count;
            var i = 0;
            foreach (var entry in _entries)
            {
                if (i >= skip)
                {
                    result[i - skip] = entry;
                }

                i++;
            }

            return result;
        }
    }

    private void Append(LogEntry entry)
    {
        _entries.Enqueue(entry);
        while (_entries.Count > Capacity)
        {
            _entries.Dequeue();
        }

        Interlocked.Increment(ref _revision);
    }
}

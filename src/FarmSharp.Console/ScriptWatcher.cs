namespace FarmSharp.Console;

/// <summary>
/// Watches the player's scripts folder and reports a change once the writes have settled. Editors
/// routinely save a file twice, so the debounce matters.
/// </summary>
internal sealed class ScriptWatcher : IDisposable
{
    private const int DebounceMilliseconds = 150;

    private readonly FileSystemWatcher? _watcher;

    private long _lastEventAt;
    private volatile bool _pending;

    internal ScriptWatcher(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return;
        }

        _watcher = new FileSystemWatcher(directory, "*.cs")
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
            EnableRaisingEvents = true,
        };

        _watcher.Changed += OnChanged;
        _watcher.Created += OnChanged;
        _watcher.Deleted += OnChanged;
        _watcher.Renamed += OnChanged;
    }

    /// <summary>
    /// Whether a change has happened and then stayed quiet for long enough to act on.
    /// </summary>
    internal bool TryConsumeChange()
    {
        if (!_pending)
        {
            return false;
        }

        if (Environment.TickCount64 - Interlocked.Read(ref _lastEventAt) < DebounceMilliseconds)
        {
            return false;
        }

        _pending = false;
        return true;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_watcher is null)
        {
            return;
        }

        _watcher.EnableRaisingEvents = false;
        _watcher.Dispose();
    }

    private void OnChanged(object sender, FileSystemEventArgs e)
    {
        Interlocked.Exchange(ref _lastEventAt, Environment.TickCount64);
        _pending = true;
    }
}

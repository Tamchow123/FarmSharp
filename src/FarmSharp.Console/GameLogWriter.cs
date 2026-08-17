using System.Text;
using FarmSharp.Engine.Logging;

namespace FarmSharp.Console;

/// <summary>
/// Sends anything written to <see cref="System.Console"/> into the game log instead. Installed by
/// the host once the renderer has taken a reference to the real standard output, so a stray
/// <c>Console.WriteLine</c> in a player's script cannot scribble over the live display.
/// </summary>
internal sealed class GameLogWriter : TextWriter
{
    private readonly GameLog _log;
    private readonly LogLevel _level;
    private readonly StringBuilder _pending = new();
    private readonly Lock _gate = new();

    internal GameLogWriter(GameLog log, LogLevel level)
    {
        _log = log;
        _level = level;
    }

    /// <inheritdoc />
    public override Encoding Encoding => Encoding.UTF8;

    /// <inheritdoc />
    public override void Write(char value)
    {
        lock (_gate)
        {
            if (value is '\n')
            {
                Flush(_pending.ToString().TrimEnd('\r'));
                _pending.Clear();
                return;
            }

            _pending.Append(value);

            if (_pending.Length > 1000)
            {
                Flush(_pending.ToString());
                _pending.Clear();
            }
        }
    }

    /// <inheritdoc />
    public override void Write(string? value)
    {
        if (value is null)
        {
            return;
        }

        foreach (var character in value)
        {
            Write(character);
        }
    }

    /// <inheritdoc />
    public override void WriteLine(string? value)
    {
        Write(value);
        Write('\n');
    }

    private void Flush(string line) => _log.Write(_level, line);
}

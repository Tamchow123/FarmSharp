using System.Collections.Concurrent;

namespace FarmSharp.Console.Input;

/// <summary>
/// Reads the keyboard on its own thread so the render loop never blocks on input.
/// </summary>
internal sealed class KeyPump : IDisposable
{
    private readonly ConcurrentQueue<ConsoleKeyInfo> _keys = new();
    private readonly Thread _thread;

    private volatile bool _running = true;

    internal KeyPump()
    {
        _thread = new Thread(Loop)
        {
            Name = "FarmSharp keys",
            IsBackground = true,
        };

        _thread.Start();
    }

    /// <summary>Takes the next key press, if there is one.</summary>
    /// <param name="key">The key that was pressed.</param>
    internal bool TryDequeue(out ConsoleKeyInfo key) => _keys.TryDequeue(out key);

    /// <inheritdoc />
    public void Dispose() => _running = false;

    private void Loop()
    {
        while (_running)
        {
            try
            {
                _keys.Enqueue(System.Console.ReadKey(intercept: true));
            }
            catch (InvalidOperationException)
            {
                // No console attached, or input redirected. There will be no keys.
                Thread.Sleep(250);
            }
        }
    }
}

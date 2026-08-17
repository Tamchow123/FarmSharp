using System.Diagnostics;
using System.Reflection;
using FarmSharp.Engine.Logging;
using FarmSharp.Sdk.Runtime;

namespace FarmSharp.Engine.Scripting;

/// <summary>
/// Runs one compiled script at a time on its own thread, and stops it again without ever resorting
/// to <c>Thread.Abort</c>.
/// </summary>
public sealed class ScriptHost : IDisposable
{
    private const int StackSizeBytes = 4 * 1024 * 1024;

    private readonly GameLog _log;
    private readonly string _scriptsDirectory;

    private Run? _run;

    /// <summary>Creates a host.</summary>
    /// <param name="log">Where output and failures go.</param>
    /// <param name="scriptsDirectory">Used to pick the player's own frames out of a stack trace.</param>
    public ScriptHost(GameLog log, string scriptsDirectory)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _scriptsDirectory = scriptsDirectory ?? throw new ArgumentNullException(nameof(scriptsDirectory));
    }

    /// <summary>Whether a script is executing.</summary>
    public bool IsRunning => _run is { IsAlive: true };

    /// <summary>
    /// Loads and starts a compiled script.
    /// </summary>
    /// <param name="compiled">The result of a successful compile.</param>
    /// <param name="cancellation">Cancelled when the run is stopped; blocking calls observe it.</param>
    /// <param name="onThreadStart">Runs on the script thread before the player's code.</param>
    /// <param name="onFinished">Runs on the script thread when the player's code stops.</param>
    public void Start(
        CompileOutcome compiled,
        CancellationTokenSource cancellation,
        Action onThreadStart,
        Action<Exception?> onFinished)
    {
        ArgumentNullException.ThrowIfNull(compiled);
        ArgumentNullException.ThrowIfNull(cancellation);
        ArgumentNullException.ThrowIfNull(onThreadStart);
        ArgumentNullException.ThrowIfNull(onFinished);

        if (compiled.Assembly is null)
        {
            throw new InvalidOperationException("Cannot start a script that did not compile.");
        }

        Stop();

        var context = new ScriptAssemblyContext(compiled.AssemblyName);
        Assembly assembly;

        try
        {
            using var peStream = new MemoryStream(compiled.Assembly, writable: false);
            using var pdbStream = compiled.Pdb is null ? null : new MemoryStream(compiled.Pdb, writable: false);
            assembly = context.LoadFromStream(peStream, pdbStream);
        }
        catch (Exception ex)
        {
            context.Unload();
            _log.Write(LogLevel.Error, $"Could not load the compiled script: {ex.Message}");
            onFinished(ex);
            return;
        }

        var generation = ScriptGuard.BeginRun();
        var run = new Run(context, cancellation);

        run.Thread = new Thread(
            () =>
            {
                Exception? failure = null;

                try
                {
                    ScriptGuard.Enter(generation);
                    onThreadStart();
                    Invoke(assembly);
                }
                catch (Exception ex) when (IsStop(ex))
                {
                    // A deliberate stop. Nothing to report.
                }
                catch (Exception ex)
                {
                    failure = Unwrap(ex);
                    if (!IsStop(failure))
                    {
                        Report(failure);
                    }
                    else
                    {
                        failure = null;
                    }
                }
                finally
                {
                    run.Finished = true;

                    // Only the run that is still current may report itself finished. A run that was
                    // abandoned because it would not stop must not tear down the one that replaced
                    // it - Stop has already done that run's cleanup.
                    if (ReferenceEquals(Volatile.Read(ref _run), run))
                    {
                        onFinished(failure);
                    }
                }
            },
            StackSizeBytes)
        {
            Name = "FarmSharp script",
            IsBackground = true,
        };

        _run = run;
        run.Thread.Start();
    }

    /// <summary>Stops the running script and unloads its assembly.</summary>
    public void Stop()
    {
        var run = Interlocked.Exchange(ref _run, null);
        if (run is null)
        {
            return;
        }

        ScriptGuard.EndRun();
        run.Cancellation.Cancel();

        if (run.Thread is not null && !run.Thread.Join(TimeSpan.FromSeconds(2)))
        {
            // Somebody caught our stop exception and carried on. Leave the thread alone rather than
            // tearing it down: it will unwind at its next farm call, and the process is short lived.
            _log.Write(
                LogLevel.Warning,
                "The script did not stop when asked. If it caught the exception, rethrow it.");
            return;
        }

        run.Cancellation.Dispose();

        try
        {
            run.Context.Unload();
        }
        catch (InvalidOperationException)
        {
            // Already unloaded.
        }
    }

    /// <inheritdoc />
    public void Dispose() => Stop();

    private static void Invoke(Assembly assembly)
    {
        var entry = assembly.EntryPoint
            ?? throw new InvalidOperationException(
                $"No entry point. Put your code in {ScriptFile.EntryFileName} as top-level statements.");

        var arguments = entry.GetParameters().Length == 1 ? new object?[] { Array.Empty<string>() } : null;
        var result = entry.Invoke(null, arguments);

        switch (result)
        {
            case Task task:
                task.GetAwaiter().GetResult();
                break;
            default:
                break;
        }
    }

    private static Exception Unwrap(Exception exception) =>
        exception is TargetInvocationException { InnerException: { } inner } ? inner : exception;

    private static bool IsStop(Exception exception) =>
        Unwrap(exception) is OperationCanceledException;

    private void Report(Exception exception)
    {
        var where = LocateInPlayerCode(exception);
        var prefix = where is null ? string.Empty : $"{where}: ";
        _log.Write(LogLevel.Error, $"{prefix}{exception.GetType().Name}: {exception.Message}");
    }

    private string? LocateInPlayerCode(Exception exception)
    {
        var trace = new StackTrace(exception, fNeedFileInfo: true);

        foreach (var frame in trace.GetFrames())
        {
            var file = frame.GetFileName();
            if (string.IsNullOrEmpty(file))
            {
                continue;
            }

            if (file.StartsWith(_scriptsDirectory, StringComparison.OrdinalIgnoreCase))
            {
                return $"{Path.GetFileName(file)}({frame.GetFileLineNumber()})";
            }
        }

        return null;
    }

    private sealed class Run
    {
        internal Run(ScriptAssemblyContext context, CancellationTokenSource cancellation)
        {
            Context = context;
            Cancellation = cancellation;
        }

        internal ScriptAssemblyContext Context { get; }

        internal CancellationTokenSource Cancellation { get; }

        internal Thread? Thread { get; set; }

        internal volatile bool Finished;

        internal bool IsAlive => !Finished && Thread is { IsAlive: true };
    }
}

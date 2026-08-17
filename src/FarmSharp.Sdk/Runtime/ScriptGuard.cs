using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FarmSharp.Sdk.Runtime;

/// <summary>
/// Infrastructure. The game injects a call to <see cref="Tick"/> at the top of every loop body and
/// method body before it compiles your code, so that pressing <c>X</c> can stop even a
/// <c>while (true) { }</c> that never calls the farm. You never need to call it yourself.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ScriptGuard
{
    // Membership flows across await and Task.Run, so work started by a script belongs to that
    // script. Anything else - including a thread left over from a previous run - fails the check
    // and unwinds.
    private static readonly AsyncLocal<int> Membership = new();

    private static int _current;

    /// <summary>Infrastructure. Throws if the caller does not belong to the current script run.</summary>
    /// <exception cref="ScriptStoppedException">The run was stopped, or has been replaced.</exception>
    [EditorBrowsable(EditorBrowsableState.Never)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Tick()
    {
        if (Membership.Value != Volatile.Read(ref _current))
        {
            throw new ScriptStoppedException();
        }
    }

    /// <summary>Whether the caller belongs to the current run.</summary>
    internal static bool InCurrentRun => Membership.Value == Volatile.Read(ref _current);

    /// <summary>Starts a new run and returns its generation.</summary>
    internal static int BeginRun() => Interlocked.Increment(ref _current);

    /// <summary>Joins the calling thread to a run. Called at the top of every script thread.</summary>
    internal static void Enter(int generation) => Membership.Value = generation;

    /// <summary>Ends the current run. Everything still executing inside it unwinds.</summary>
    internal static void EndRun() => Interlocked.Increment(ref _current);
}

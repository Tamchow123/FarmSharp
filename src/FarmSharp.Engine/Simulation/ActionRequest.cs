namespace FarmSharp.Engine.Simulation;

/// <summary>The kinds of work a drone can be asked to do.</summary>
public enum ActionKind
{
    /// <summary>Harvest the current tile.</summary>
    Harvest,

    /// <summary>Step one tile.</summary>
    Move,

    /// <summary>Turn grassland into soil, or back.</summary>
    Till,

    /// <summary>Sow a crop.</summary>
    Plant,

    /// <summary>Pour water on the current tile.</summary>
    Water,

    /// <summary>Swap places with a neighbouring tile.</summary>
    Swap,

    /// <summary>Use an item on the current tile.</summary>
    UseItem,

    /// <summary>Do a flip.</summary>
    Flip,

    /// <summary>Stand still for a while.</summary>
    Wait,
}

/// <summary>
/// One action in flight. The script thread creates it and blocks on <see cref="Wait"/>; the
/// simulation thread fills in the result and then sets the event, so the hand-off is a plain
/// release/acquire pair with no lock.
/// </summary>
internal sealed class ActionRequest
{
    private readonly ManualResetEventSlim _done = new(initialState: false);

    internal ActionRequest(ActionKind kind, int argument)
    {
        Kind = kind;
        Argument = argument;
    }

    internal ActionKind Kind { get; }

    internal int Argument { get; }

    /// <summary>Written by the simulation thread before <see cref="Complete"/>.</summary>
    internal bool BoolResult { get; set; }

    /// <summary>Released by the simulation thread once the action has been applied.</summary>
    internal void Complete() => _done.Set();

    /// <summary>Blocks the calling script thread until the action has happened.</summary>
    /// <param name="token">Cancelled when the run is stopped.</param>
    internal void Wait(CancellationToken token) => _done.Wait(token);
}

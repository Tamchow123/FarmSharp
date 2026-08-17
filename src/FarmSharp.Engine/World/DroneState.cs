using FarmSharp.Engine.Simulation;

namespace FarmSharp.Engine.World;

/// <summary>Where a drone is and what it is in the middle of doing.</summary>
public sealed class DroneState
{
    /// <summary>Creates a drone at the given position.</summary>
    /// <param name="id">The drone's number; the one you start with is zero.</param>
    /// <param name="x">Column.</param>
    /// <param name="y">Row.</param>
    public DroneState(int id, int x, int y)
    {
        Id = id;
        X = x;
        Y = y;
    }

    /// <summary>The drone's number.</summary>
    public int Id { get; }

    /// <summary>Column, counting east from zero.</summary>
    public int X { get; internal set; }

    /// <summary>Row, counting north from zero.</summary>
    public int Y { get; internal set; }

    /// <summary>The action waiting to start. Written by a script thread, read by the simulation.</summary>
    internal ActionRequest? Pending;

    /// <summary>The action being worked on right now. Simulation thread only.</summary>
    internal ActionRequest? Current;

    /// <summary>Time units still owed on <see cref="Current"/>.</summary>
    internal int RemainingUnits;

    /// <summary>Leftover time units from a finished action, spendable on the next one.</summary>
    internal int CreditUnits;

    /// <summary>Consecutive ticks with nothing to do. Used to expire stale credit.</summary>
    internal int IdleTicks;

    /// <summary>Whether the drone is mid-action or has one queued.</summary>
    internal bool HasWork => Current is not null || Volatile.Read(ref Pending) is not null;

    /// <summary>Drops any queued or in-flight work, used when a run stops.</summary>
    internal void ClearWork()
    {
        Volatile.Write(ref Pending, null);
        Current = null;
        RemainingUnits = 0;
        CreditUnits = 0;
        IdleTicks = 0;
    }
}

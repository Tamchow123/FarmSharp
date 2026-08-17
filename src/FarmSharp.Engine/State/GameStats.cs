using FarmSharp.Sdk;

namespace FarmSharp.Engine.State;

/// <summary>Running totals, kept across new worlds. Simulation thread only.</summary>
public sealed class GameStats
{
    /// <summary>Ticks simulated since the save was first created.</summary>
    public long TotalTicks { get; set; }

    /// <summary>Successful harvests over the lifetime of the save.</summary>
    public long Harvests { get; set; }

    /// <summary>Items collected over the lifetime of the save.</summary>
    public Dictionary<Item, long> Collected { get; } = [];

    /// <summary>Unlocks bought over the lifetime of the save.</summary>
    public long Purchases { get; set; }

    /// <summary>The tick the current script run began on, or <c>-1</c> when nothing is running.</summary>
    public long RunStartTick { get; set; } = -1;

    /// <summary>Items collected during the current script run.</summary>
    public Dictionary<Item, long> RunCollected { get; } = [];

    /// <summary>Notes a collection against both the lifetime and current-run totals.</summary>
    /// <param name="item">What was collected.</param>
    /// <param name="amount">How much.</param>
    public void Collect(Item item, int amount)
    {
        Collected[item] = Collected.GetValueOrDefault(item) + amount;
        RunCollected[item] = RunCollected.GetValueOrDefault(item) + amount;
    }

    /// <summary>Starts a fresh set of per-run counters.</summary>
    /// <param name="tick">The tick the run starts on.</param>
    public void BeginRun(long tick)
    {
        RunCollected.Clear();
        RunStartTick = tick;
    }

    /// <summary>Stops counting the current run.</summary>
    public void EndRun() => RunStartTick = -1;
}

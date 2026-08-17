using FarmSharp.Engine.Simulation;

namespace FarmSharp.Engine;

/// <summary>How to start the game. Mostly a typed version of the command line.</summary>
public sealed record GameOptions
{
    /// <summary>Which save slot to use.</summary>
    public int Slot { get; init; } = 1;

    /// <summary>Start from scratch, ignoring whatever is in the slot.</summary>
    public bool NewGame { get; init; }

    /// <summary>Turn the gate off: write any C# you like.</summary>
    public bool FreePlay { get; init; }

    /// <summary>Grant every unlock currently for sale and a pile of items, for testing.</summary>
    public bool Dev { get; init; }

    /// <summary>Draw with plain ASCII only.</summary>
    public bool Ascii { get; init; }

    /// <summary>Override the starting pace.</summary>
    public int? TicksPerSecond { get; init; }

    /// <summary>Use a different folder for the player's scripts.</summary>
    public string? ScriptsPath { get; init; }

    /// <summary>Override the folder saves are written to.</summary>
    public string? SavesPath { get; init; }

    /// <summary>Seed for a new world. Zero means "pick one".</summary>
    public ulong Seed { get; init; }

    /// <summary>How the simulation paces itself.</summary>
    public SimulationMode Mode { get; init; } = SimulationMode.RealTime;

    /// <summary>Whether to load the slot at start-up.</summary>
    public bool LoadOnStart { get; init; } = true;

    /// <summary>Whether autosave is wanted.</summary>
    public bool Autosave { get; init; } = true;
}

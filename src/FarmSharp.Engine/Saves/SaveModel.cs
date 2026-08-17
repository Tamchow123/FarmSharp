using FarmSharp.Sdk;

namespace FarmSharp.Engine.Saves;

/// <summary>
/// The shape of a save file. Unlock and item names are stored as plain strings rather than enums,
/// so renaming or removing a member later degrades to "that entry is ignored" instead of "the save
/// will not load".
/// </summary>
public sealed class SaveModel
{
    /// <summary>The format this file was written in.</summary>
    public int Version { get; set; } = SaveFormat.Current;

    /// <summary>The seed the world was created with.</summary>
    public ulong Seed { get; set; }

    /// <summary>The generator's state, so the sequence carries on exactly where it left off.</summary>
    public ulong RandomState { get; set; }

    /// <summary>How many ticks the farm had run.</summary>
    public long Tick { get; set; }

    // Everything below is nullable on purpose: a hand-edited or truncated file can put JSON null
    // anywhere, and System.Text.Json writes that straight over a property initialiser. The reader
    // treats missing as default rather than failing.

    /// <summary>The grid.</summary>
    public WorldSave? World { get; set; } = new();

    /// <summary>Every drone.</summary>
    public List<DroneSave>? Drones { get; set; } = [];

    /// <summary>Item counts by <see cref="Item"/> name.</summary>
    public Dictionary<string, int>? Inventory { get; set; } = [];

    /// <summary>Unlock levels by <see cref="Tech"/> name.</summary>
    public Dictionary<string, int>? Techs { get; set; } = [];

    /// <summary>Running totals.</summary>
    public StatsSave? Stats { get; set; } = new();

    /// <summary>Preferences.</summary>
    public SettingsSave? Settings { get; set; } = new();
}

/// <summary>The saved grid.</summary>
public sealed class WorldSave
{
    /// <summary>Width and height in tiles.</summary>
    public int Size { get; set; } = 3;

    /// <summary>Every tile, row-major, exactly <c>Size * Size</c> of them.</summary>
    public List<TileSave?>? Tiles { get; set; } = [];
}

/// <summary>One saved tile.</summary>
public sealed class TileSave
{
    /// <summary>What the tile is made of.</summary>
    public string Ground { get; set; } = nameof(Sdk.Ground.Grassland);

    /// <summary>What is standing on it.</summary>
    public string Entity { get; set; } = nameof(Sdk.Entity.None);

    /// <summary>Growth accumulated, in time units.</summary>
    public int Growth { get; set; }

    /// <summary>Water, on the tile's 0..1000 scale.</summary>
    public int Water { get; set; }

    /// <summary>Petals or size.</summary>
    public int Data { get; set; }
}

/// <summary>One saved drone.</summary>
public sealed class DroneSave
{
    /// <summary>The drone's number.</summary>
    public int Id { get; set; }

    /// <summary>Column.</summary>
    public int X { get; set; }

    /// <summary>Row.</summary>
    public int Y { get; set; }
}

/// <summary>Saved running totals.</summary>
public sealed class StatsSave
{
    /// <summary>Ticks simulated over the life of the save.</summary>
    public long TotalTicks { get; set; }

    /// <summary>Successful harvests over the life of the save.</summary>
    public long Harvests { get; set; }

    /// <summary>Unlocks bought over the life of the save.</summary>
    public long Purchases { get; set; }

    /// <summary>Items collected over the life of the save, by <see cref="Item"/> name.</summary>
    public Dictionary<string, long>? Collected { get; set; } = [];
}

/// <summary>Saved preferences.</summary>
public sealed class SettingsSave
{
    /// <summary>The pace of the simulation.</summary>
    public int TicksPerSecond { get; set; } = 10;

    /// <summary>Whether saving a script restarts the run.</summary>
    public bool AutoRestart { get; set; } = true;

    /// <summary>Whether to draw with plain ASCII.</summary>
    public bool Ascii { get; set; }
}

/// <summary>Which save format the game writes today.</summary>
public static class SaveFormat
{
    /// <summary>The version written by this build.</summary>
    public const int Current = 1;
}

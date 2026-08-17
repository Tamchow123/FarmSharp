using FarmSharp.Engine.World;
using FarmSharp.Sdk;

namespace FarmSharp.Engine.Simulation;

/// <summary>One tile, frozen.</summary>
/// <param name="Ground">What the tile is made of.</param>
/// <param name="Entity">What is standing on it.</param>
/// <param name="Ripe">Whether harvesting it would pay.</param>
/// <param name="Growth">Growth accumulated, in time units.</param>
/// <param name="GrowthNeeded">Growth required to ripen, in time units.</param>
/// <param name="Water">Water, on the tile's 0..1000 scale.</param>
/// <param name="Measure">Petals or size, or <c>-1</c>.</param>
public readonly record struct TileView(
    Ground Ground,
    Entity Entity,
    bool Ripe,
    int Growth,
    int GrowthNeeded,
    int Water,
    int Measure)
{
    /// <summary>Water as a fraction from zero to one.</summary>
    public double WaterFraction => Water / (double)FarmWorld.MaxWater;

    /// <summary>How far along growth is, from zero to one.</summary>
    public double Progress => GrowthNeeded is <= 0 or int.MaxValue
        ? 0
        : Math.Clamp(Growth / (double)GrowthNeeded, 0, 1);
}

/// <summary>One drone, frozen.</summary>
/// <param name="Id">The drone's number.</param>
/// <param name="X">Column.</param>
/// <param name="Y">Row.</param>
/// <param name="Busy">Whether it is mid-action.</param>
public readonly record struct DroneView(int Id, int X, int Y, bool Busy);

/// <summary>
/// Everything a renderer or a sense needs, as it stood at the end of one tick. Immutable, published
/// by a single reference swap, so readers never take a lock and never see a half-written world.
/// </summary>
public sealed class WorldSnapshot
{
    /// <summary>What the world looks like before anything has been simulated.</summary>
    public static WorldSnapshot Empty { get; } = new()
    {
        Tick = 0,
        Size = 0,
        Tiles = [],
        Drones = [],
        Items = new int[Enum.GetValues<Item>().Length],
        TechLevels = new int[Enum.GetValues<Tech>().Length],
    };

    /// <summary>How many ticks the farm has run.</summary>
    public required long Tick { get; init; }

    /// <summary>Width and height of the farm.</summary>
    public required int Size { get; init; }

    /// <summary>Every tile, row-major, index <c>y * Size + x</c>.</summary>
    public required TileView[] Tiles { get; init; }

    /// <summary>Every drone.</summary>
    public required DroneView[] Drones { get; init; }

    /// <summary>Item counts, indexed by <c>(int)</c><see cref="Item"/>.</summary>
    public required int[] Items { get; init; }

    /// <summary>Unlock levels, indexed by <c>(int)</c><see cref="Tech"/>.</summary>
    public required int[] TechLevels { get; init; }

    /// <summary>The tile at a position.</summary>
    /// <param name="x">Column.</param>
    /// <param name="y">Row.</param>
    public TileView TileAt(int x, int y) => Tiles[(y * Size) + x];

    /// <summary>How many of an item is held.</summary>
    /// <param name="item">The item to count.</param>
    public int Count(Item item) => Items[(int)item];

    /// <summary>How many levels of an unlock are owned.</summary>
    /// <param name="tech">The unlock to look up.</param>
    public int Level(Tech tech) => TechLevels[(int)tech];
}

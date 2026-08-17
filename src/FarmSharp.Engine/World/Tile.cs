using FarmSharp.Sdk;

namespace FarmSharp.Engine.World;

/// <summary>One square of the farm. A mutable struct held in a flat array; the simulation thread
/// is the only thing that writes to it.</summary>
public struct Tile
{
    /// <summary>What the tile is made of.</summary>
    public Ground Ground;

    /// <summary>What is standing on it.</summary>
    public Entity Entity;

    /// <summary>Growth accumulated so far, in time units.</summary>
    public int Growth;

    /// <summary>Water level, 0 (dry) to <see cref="FarmWorld.MaxWater"/> (soaked).</summary>
    public int Water;

    /// <summary>Per-entity extra: sunflower petals, cactus size.</summary>
    public int Data;

    /// <summary>An empty patch of grassland.</summary>
    public static Tile Grassland => new() { Ground = Ground.Grassland, Entity = Entity.None };
}

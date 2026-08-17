using FarmSharp.Sdk;

namespace FarmSharp.Engine.World;

/// <summary>Everything the simulation needs to know about what grows where, and what it pays.</summary>
public static class CropRules
{
    /// <summary>Used for entities that never ripen, such as hedges.</summary>
    public const int NeverRipe = -1;

    /// <summary>How long an entity takes to ripen, in ticks at default speed.</summary>
    /// <param name="entity">The entity to ask about.</param>
    public static int GrowTicks(Entity entity) => entity switch
    {
        Entity.Grass => 10,
        Entity.Bush => 40,
        Entity.Carrot => 30,
        Entity.Sunflower => 50,
        Entity.Cactus => 50,
        Entity.Pumpkin => 60,
        Entity.Tree => 100,
        Entity.Treasure => 0,
        Entity.Apple => 0,
        Entity.Hedge => NeverRipe,
        _ => NeverRipe,
    };

    /// <summary>How much growth an entity needs before it is ripe, in time units.</summary>
    /// <param name="entity">The entity to ask about.</param>
    public static int GrowthNeeded(Entity entity)
    {
        var ticks = GrowTicks(entity);
        return ticks == NeverRipe ? int.MaxValue : ticks * TimeUnits.PerTick;
    }

    /// <summary>Whether a tile is ready to harvest.</summary>
    /// <param name="tile">The tile to test.</param>
    public static bool IsRipe(in Tile tile) =>
        tile.Entity is not Entity.None && tile.Growth >= GrowthNeeded(tile.Entity);

    /// <summary>The entity a crop turns into once sown.</summary>
    /// <param name="crop">The crop being sown.</param>
    public static Entity EntityFor(Crop crop) => crop switch
    {
        Crop.Bush => Entity.Bush,
        Crop.Carrot => Entity.Carrot,
        Crop.Pumpkin => Entity.Pumpkin,
        Crop.Sunflower => Entity.Sunflower,
        Crop.Cactus => Entity.Cactus,
        Crop.Tree => Entity.Tree,
        _ => Entity.None,
    };

    /// <summary>The ground a crop insists on.</summary>
    /// <param name="crop">The crop being sown.</param>
    public static Ground GroundFor(Crop crop) => crop switch
    {
        Crop.Bush or Crop.Tree => Ground.Grassland,
        _ => Ground.Soil,
    };

    /// <summary>What harvesting a ripe entity pays, or <see langword="null"/> for nothing.</summary>
    /// <param name="entity">The entity being harvested.</param>
    public static (Item Item, int Amount)? Yield(Entity entity) => entity switch
    {
        Entity.Grass => (Item.Hay, 1),
        Entity.Bush => (Item.Wood, 1),
        Entity.Tree => (Item.Wood, 4),
        Entity.Carrot => (Item.Carrot, 1),
        Entity.Pumpkin => (Item.Pumpkin, 1),
        Entity.Sunflower => (Item.Power, 1),
        Entity.Cactus => (Item.Cactus, 1),
        Entity.Treasure => (Item.Gold, 1),
        _ => null,
    };

    /// <summary>The measurable value of an entity, or <c>-1</c> when there is nothing to measure.</summary>
    /// <param name="tile">The tile to measure.</param>
    public static int Measure(in Tile tile) => tile.Entity switch
    {
        Entity.Sunflower or Entity.Cactus => tile.Data,
        _ => -1,
    };

    /// <summary>The starting <see cref="Tile.Data"/> for a freshly sown crop.</summary>
    /// <param name="crop">The crop being sown.</param>
    /// <param name="random">The world's generator.</param>
    public static int InitialData(Crop crop, DeterministicRandom random) => crop switch
    {
        Crop.Sunflower => random.Next(7, 16),
        Crop.Cactus => random.Next(0, 10),
        _ => 0,
    };
}

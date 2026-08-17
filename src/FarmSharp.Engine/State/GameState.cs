using FarmSharp.Engine.Techs;
using FarmSharp.Engine.World;
using FarmSharp.Sdk;

namespace FarmSharp.Engine.State;

/// <summary>
/// Everything a saved game is made of. Owned by the simulation thread; anything else reads it
/// through a <see cref="Simulation.WorldSnapshot"/>.
/// </summary>
public sealed class GameState
{
    /// <summary>Creates a fresh game.</summary>
    /// <param name="seed">Seeds the world's generator.</param>
    public GameState(ulong seed)
    {
        Seed = seed;
        Random = new DeterministicRandom(seed);
        World = new FarmWorld(FarmWorld.MinSize, Random);
        Drones = [new DroneState(0, 0, 0)];
    }

    /// <summary>The seed the world was created with.</summary>
    public ulong Seed { get; }

    /// <summary>The world's generator.</summary>
    public DeterministicRandom Random { get; }

    /// <summary>The grid.</summary>
    public FarmWorld World { get; }

    /// <summary>Every drone, indexed by id.</summary>
    public List<DroneState> Drones { get; }

    /// <summary>What you are carrying.</summary>
    public Inventory Inventory { get; } = new();

    /// <summary>What you have unlocked.</summary>
    public TechState Techs { get; } = new();

    /// <summary>Running totals.</summary>
    public GameStats Stats { get; } = new();

    /// <summary>Preferences that survive a restart.</summary>
    public GameSettings Settings { get; } = new();

    /// <summary>The size the farm should be, given how much Expand has been bought.</summary>
    public int IntendedSize => Math.Clamp(FarmWorld.MinSize + Techs[Tech.Expand], FarmWorld.MinSize, FarmWorld.MaxSize);

    /// <summary>
    /// Starts a new world at the size the unlocks allow, keeping inventory, unlocks and statistics.
    /// </summary>
    public void NewWorld()
    {
        World.Resize(IntendedSize);
        World.Reset();
        Drones.Clear();
        Drones.Add(new DroneState(0, 0, 0));
    }
}

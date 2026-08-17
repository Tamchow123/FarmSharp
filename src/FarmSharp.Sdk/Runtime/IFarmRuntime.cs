using FarmSharp.Sdk;

namespace FarmSharp.Sdk.Runtime;

/// <summary>
/// Everything <see cref="Farm"/> forwards to. Implemented by the game engine and bound once at
/// start-up; deliberately not part of the player-facing surface.
/// </summary>
internal interface IFarmRuntime
{
    bool Harvest();

    bool Move(Direction direction);

    void Log(object? value);

    void ClearLog();

    void DoAFlip();

    int X { get; }

    int Y { get; }

    int WorldSize { get; }

    bool CanHarvest();

    Entity EntityHere { get; }

    Ground GroundHere { get; }

    int ItemCount(Item item);

    bool Till();

    bool Plant(Crop crop);

    bool Water();

    double WaterHere { get; }

    long Ticks { get; }

    void Wait(int ticks);

    int Measure();

    bool Swap(Direction direction);

    bool Unlock(Tech tech);

    bool CanUnlock(Tech tech);

    IReadOnlyDictionary<Item, int> CostOf(Tech tech);

    int LevelOf(Tech tech);

    IReadOnlyList<TileInfo> Survey();

    bool UseItem(Item item);

    (Crop Crop, int X, int Y)? Companion();

    DroneHandle Spawn(Action program);

    DroneHandle Spawn(Func<Task> program);

    void WaitFor(DroneHandle handle);

    int MaxDrones { get; }
}

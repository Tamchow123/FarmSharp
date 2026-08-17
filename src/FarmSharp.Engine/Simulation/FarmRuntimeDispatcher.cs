using FarmSharp.Sdk;
using FarmSharp.Sdk.Runtime;

namespace FarmSharp.Engine.Simulation;

/// <summary>
/// The single object <see cref="Farm"/> is bound to for the life of the process. It works out which
/// drone is calling - the one flowing in <see cref="DroneContext"/>, or the primary drone of the
/// current run - and forwards. Binding once means the collectible load context that holds the
/// player's assembly never has to be reached into.
/// </summary>
internal sealed class FarmRuntimeDispatcher : IFarmRuntime
{
    private DroneRuntime? _primary;

    internal void SetPrimary(DroneRuntime? runtime) => Volatile.Write(ref _primary, runtime);

    private IFarmRuntime Target =>
        DroneContext.Current
        ?? Volatile.Read(ref _primary)
        ?? throw new FarmException("No script is running, so there is no drone to command.");

    public bool Harvest() => Target.Harvest();

    public bool Move(Direction direction) => Target.Move(direction);

    public void Log(object? value) => Target.Log(value);

    public void ClearLog() => Target.ClearLog();

    public void DoAFlip() => Target.DoAFlip();

    public int X => Target.X;

    public int Y => Target.Y;

    public int WorldSize => Target.WorldSize;

    public bool CanHarvest() => Target.CanHarvest();

    public Entity EntityHere => Target.EntityHere;

    public Ground GroundHere => Target.GroundHere;

    public int ItemCount(Item item) => Target.ItemCount(item);

    public bool Till() => Target.Till();

    public bool Plant(Crop crop) => Target.Plant(crop);

    public bool Water() => Target.Water();

    public double WaterHere => Target.WaterHere;

    public long Ticks => Target.Ticks;

    public void Wait(int ticks) => Target.Wait(ticks);

    public int Measure() => Target.Measure();

    public bool Swap(Direction direction) => Target.Swap(direction);

    public bool Unlock(Tech tech) => Target.Unlock(tech);

    public bool CanUnlock(Tech tech) => Target.CanUnlock(tech);

    public IReadOnlyDictionary<Item, int> CostOf(Tech tech) => Target.CostOf(tech);

    public int LevelOf(Tech tech) => Target.LevelOf(tech);

    public IReadOnlyList<TileInfo> Survey() => Target.Survey();

    public bool UseItem(Item item) => Target.UseItem(item);

    public (Crop Crop, int X, int Y)? Companion() => Target.Companion();

    public DroneHandle Spawn(Action program) => Target.Spawn(program);

    public DroneHandle Spawn(Func<Task> program) => Target.Spawn(program);

    public void WaitFor(DroneHandle handle) => Target.WaitFor(handle);

    public int MaxDrones => Target.MaxDrones;
}

/// <summary>
/// Which drone the calling code belongs to. <see cref="AsyncLocal{T}"/> rather than
/// <c>[ThreadStatic]</c> so it survives <c>await</c> and <c>Task.Run</c>, which matters once the
/// Drone Bay arrives.
/// </summary>
internal static class DroneContext
{
    private static readonly AsyncLocal<DroneRuntime?> Value = new();

    internal static DroneRuntime? Current
    {
        get => Value.Value;
        set => Value.Value = value;
    }
}

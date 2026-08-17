using FarmSharp.Engine.Logging;
using FarmSharp.Engine.Techs;
using FarmSharp.Engine.World;
using FarmSharp.Sdk;
using FarmSharp.Sdk.Runtime;

namespace FarmSharp.Engine.Simulation;

/// <summary>
/// One drone's view of the farm, as seen from a script thread. Actions are handed to the simulation
/// and block; senses read the latest published snapshot and never block.
/// </summary>
internal sealed class DroneRuntime : IFarmRuntime
{
    private readonly Simulation _simulation;
    private readonly DroneState _drone;
    private readonly GameLog _log;
    private readonly ITechShop _shop;
    private readonly CancellationToken _token;

    internal DroneRuntime(
        Simulation simulation,
        DroneState drone,
        GameLog log,
        ITechShop shop,
        CancellationToken token)
    {
        _simulation = simulation;
        _drone = drone;
        _log = log;
        _shop = shop;
        _token = token;
    }

    // -------------------------------------------------------------- actions

    public bool Harvest() => Submit(ActionKind.Harvest, 0);

    public bool Move(Direction direction) => Submit(ActionKind.Move, (int)direction);

    public bool Till() => Submit(ActionKind.Till, 0);

    public bool Plant(Crop crop) => Submit(ActionKind.Plant, (int)crop);

    public bool Water() => Submit(ActionKind.Water, 0);

    public bool Swap(Direction direction) => Submit(ActionKind.Swap, (int)direction);

    public bool UseItem(Item item) => Submit(ActionKind.UseItem, (int)item);

    public void DoAFlip() => Submit(ActionKind.Flip, 0);

    public void Wait(int ticks)
    {
        if (ticks <= 0)
        {
            ScriptGuard.Tick();
            return;
        }

        Submit(ActionKind.Wait, ticks);
    }

    // --------------------------------------------------------------- senses

    public int X => Position().X;

    public int Y => Position().Y;

    public int WorldSize => _simulation.Snapshot.Size;

    public bool CanHarvest() => TileHere().Ripe;

    public Entity EntityHere => TileHere().Entity;

    public Ground GroundHere => TileHere().Ground;

    public double WaterHere => TileHere().WaterFraction;

    public int Measure() => TileHere().Measure;

    public long Ticks => _simulation.Snapshot.Tick;

    public int ItemCount(Item item) => _simulation.Snapshot.Count(item);

    public IReadOnlyList<TileInfo> Survey()
    {
        var snapshot = _simulation.Snapshot;
        var tiles = new TileInfo[snapshot.Tiles.Length];

        for (var y = 0; y < snapshot.Size; y++)
        {
            for (var x = 0; x < snapshot.Size; x++)
            {
                var tile = snapshot.TileAt(x, y);
                tiles[(y * snapshot.Size) + x] =
                    new TileInfo(x, y, tile.Entity, tile.Ground, tile.Ripe, tile.WaterFraction, tile.Measure);
            }
        }

        return tiles;
    }

    // ------------------------------------------------------------- the rest

    public void Log(object? value) => _log.Write(LogLevel.Script, value?.ToString() ?? "null");

    public void ClearLog() => _log.Clear();

    public bool Unlock(Tech tech) => _shop.Buy(tech);

    public bool CanUnlock(Tech tech) => _shop.CanBuy(tech);

    public IReadOnlyDictionary<Item, int> CostOf(Tech tech) => _shop.CostOf(tech);

    public int LevelOf(Tech tech) => _shop.LevelOf(tech);

    public (Crop Crop, int X, int Y)? Companion()
    {
        _log.WriteThrottled("companion", LogLevel.Warning, "Companion planting is not in the game yet.");
        return null;
    }

    public DroneHandle Spawn(Action program)
    {
        ArgumentNullException.ThrowIfNull(program);
        _log.WriteThrottled("spawn", LogLevel.Warning, "The Drone Bay is not in the game yet.");
        return new DroneHandle(_drone.Id);
    }

    public DroneHandle Spawn(Func<Task> program)
    {
        ArgumentNullException.ThrowIfNull(program);
        _log.WriteThrottled("spawn", LogLevel.Warning, "The Drone Bay is not in the game yet.");
        return new DroneHandle(_drone.Id);
    }

    public void WaitFor(DroneHandle handle) =>
        _log.WriteThrottled("wait-drone", LogLevel.Warning, "The Drone Bay is not in the game yet.");

    public int MaxDrones => 1 + _simulation.Snapshot.Level(Tech.DroneBay);

    // ------------------------------------------------------------- plumbing

    private bool Submit(ActionKind kind, int argument)
    {
        ScriptGuard.Tick();
        _token.ThrowIfCancellationRequested();

        var request = new ActionRequest(kind, argument);
        _simulation.Enqueue(_drone, request);
        request.Wait(_token);

        return request.BoolResult;
    }

    /// <summary>
    /// The drone's position as of the latest snapshot. Reading position and tile from the same
    /// snapshot keeps the two consistent even while the world is ticking.
    /// </summary>
    private (WorldSnapshot Snapshot, int X, int Y) Position()
    {
        var snapshot = _simulation.Snapshot;
        if (snapshot.Size <= 0)
        {
            return (snapshot, 0, 0);
        }

        var view = _drone.Id < snapshot.Drones.Length
            ? snapshot.Drones[_drone.Id]
            : new DroneView(_drone.Id, _drone.X, _drone.Y, false);

        var last = snapshot.Size - 1;
        return (snapshot, Math.Clamp(view.X, 0, last), Math.Clamp(view.Y, 0, last));
    }

    private TileView TileHere()
    {
        var (snapshot, x, y) = Position();
        return snapshot.Size <= 0
            ? new TileView(Ground.Grassland, Entity.None, false, 0, 0, 0, -1)
            : snapshot.TileAt(x, y);
    }
}

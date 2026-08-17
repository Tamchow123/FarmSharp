using System.Collections.Concurrent;
using System.Diagnostics;
using FarmSharp.Engine.Logging;
using FarmSharp.Engine.State;
using FarmSharp.Engine.Techs;
using FarmSharp.Engine.World;
using FarmSharp.Sdk;

namespace FarmSharp.Engine.Simulation;

/// <summary>How the simulation decides when to tick.</summary>
public enum SimulationMode
{
    /// <summary>Tick to a wall clock. The farm keeps growing whether or not a script is running.</summary>
    RealTime,

    /// <summary>
    /// Only tick when a drone has work. Used by tests and headless runs so that a given seed and
    /// sequence of actions always produces exactly the same world.
    /// </summary>
    Lockstep,
}

/// <summary>
/// The one thread that owns the world. Scripts hand it actions and block; renderers read the
/// snapshot it publishes. It never blocks on anything else.
/// </summary>
public sealed class Simulation : IDisposable
{
    /// <summary>How often water trickles in once Watering is unlocked, in ticks.</summary>
    public const int WaterIncomeIntervalTicks = 10;

    private readonly GameState _state;
    private readonly GameLog _log;
    private readonly ConcurrentQueue<Action> _commands = new();
    private readonly ManualResetEventSlim _work = new(initialState: false);

    private WorldSnapshot _snapshot = WorldSnapshot.Empty;
    private Thread? _thread;
    private volatile bool _running;
    private volatile bool _turbo;

    /// <summary>Creates a simulation over a game state.</summary>
    /// <param name="state">The world to run.</param>
    /// <param name="log">Where friendly nudges go.</param>
    public Simulation(GameState state, GameLog log)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _log = log ?? throw new ArgumentNullException(nameof(log));
        PublishSnapshot();
    }

    /// <summary>How the simulation paces itself.</summary>
    public SimulationMode Mode { get; init; } = SimulationMode.RealTime;

    /// <summary>Whether to run flat out.</summary>
    public bool Turbo
    {
        get => _turbo;
        set
        {
            _turbo = value;
            _work.Set();
        }
    }

    /// <summary>The most recent published state of the world. Never null, never torn.</summary>
    public WorldSnapshot Snapshot => Volatile.Read(ref _snapshot);

    /// <summary>Whether the simulation thread is running.</summary>
    public bool IsRunning => _running;

    /// <summary>Starts the simulation thread.</summary>
    public void Start()
    {
        if (_running)
        {
            return;
        }

        _running = true;
        _thread = new Thread(Loop)
        {
            Name = "FarmSharp simulation",
            IsBackground = true,
        };
        _thread.Start();
    }

    /// <summary>Stops the simulation thread and waits briefly for it to finish the current tick.</summary>
    public void Stop()
    {
        if (!_running)
        {
            return;
        }

        _running = false;
        _work.Set();
        _thread?.Join(TimeSpan.FromSeconds(2));
        _thread = null;
    }

    /// <summary>
    /// Runs work on the simulation thread and waits for it. Everything that changes the world from
    /// outside - buying an unlock, loading a save, granting dev items - comes through here, which is
    /// why the engine needs no locks around the world.
    /// </summary>
    /// <typeparam name="T">What the work produces.</typeparam>
    /// <param name="work">What to do on the simulation thread.</param>
    /// <returns>Whatever <paramref name="work"/> returned.</returns>
    public T Invoke<T>(Func<T> work)
    {
        ArgumentNullException.ThrowIfNull(work);

        if (!_running || Thread.CurrentThread == _thread)
        {
            var inline = work();
            PublishSnapshot();
            return inline;
        }

        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _commands.Enqueue(() =>
        {
            T result;

            try
            {
                result = work();
            }
            catch (Exception ex)
            {
                PublishSnapshot();
                completion.TrySetException(ex);
                return;
            }

            // Publish before releasing the caller. A command may have bought an unlock or loaded a
            // save, and the caller will read the snapshot the moment this returns - in lockstep mode
            // the next tick might never come.
            PublishSnapshot();
            completion.TrySetResult(result);
        });
        _work.Set();

        if (!completion.Task.Wait(TimeSpan.FromSeconds(5)))
        {
            throw new TimeoutException("The simulation thread did not respond.");
        }

        return completion.Task.GetAwaiter().GetResult();
    }

    /// <summary>Runs work on the simulation thread and waits for it.</summary>
    /// <param name="work">What to do on the simulation thread.</param>
    public void Invoke(Action work)
    {
        ArgumentNullException.ThrowIfNull(work);
        Invoke<bool>(() =>
        {
            work();
            return true;
        });
    }

    /// <summary>Advances the world by exactly one tick. For tests and headless runs.</summary>
    public void TickOnceForTesting() => TickOnce();

    /// <summary>Hands an action to a drone and wakes the simulation.</summary>
    /// <param name="drone">Which drone.</param>
    /// <param name="request">What to do.</param>
    internal void Enqueue(DroneState drone, ActionRequest request)
    {
        Volatile.Write(ref drone.Pending, request);
        _work.Set();
    }

    /// <summary>Drops any in-flight work, used when a script run ends.</summary>
    internal void ClearDroneWork()
    {
        foreach (var drone in _state.Drones)
        {
            drone.ClearWork();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Stop();
        _work.Dispose();
    }

    // ----------------------------------------------------------------- loop

    private void Loop()
    {
        var clock = Stopwatch.StartNew();
        var nextTickMs = 0.0;

        while (_running)
        {
            DrainCommands();
            if (!_running)
            {
                break;
            }

            if (Mode is SimulationMode.Lockstep)
            {
                if (AnyDroneHasWork())
                {
                    TickOnce();
                }
                else
                {
                    _work.Reset();
                    if (!AnyDroneHasWork() && _commands.IsEmpty)
                    {
                        _work.Wait(20);
                    }
                }

                continue;
            }

            TickOnce();

            var ticksPerSecond = _turbo ? GameSettings.TurboTicksPerSecond : _state.Settings.TicksPerSecond;
            nextTickMs += 1000.0 / ticksPerSecond;

            var delayMs = nextTickMs - clock.Elapsed.TotalMilliseconds;
            if (delayMs < -250.0)
            {
                // A stall, a speed change or a long collection. Do not try to catch up.
                nextTickMs = clock.Elapsed.TotalMilliseconds;
                continue;
            }

            // Sleep to the deadline, but wake early for commands so the UI stays responsive. An
            // early wake must not turn into an early tick, hence the loop.
            while (_running && delayMs > 1.0)
            {
                _work.Reset();
                if (_commands.IsEmpty)
                {
                    _work.Wait((int)delayMs);
                }

                DrainCommands();
                delayMs = nextTickMs - clock.Elapsed.TotalMilliseconds;
            }
        }
    }

    private void DrainCommands()
    {
        while (_commands.TryDequeue(out var command))
        {
            try
            {
                command();
            }
            catch (Exception ex)
            {
                _log.Write(LogLevel.Error, $"Internal error while applying a command: {ex.Message}");
            }
        }
    }

    private bool AnyDroneHasWork()
    {
        foreach (var drone in _state.Drones)
        {
            if (drone.HasWork)
            {
                return true;
            }
        }

        return false;
    }

    private void TickOnce()
    {
        _state.World.Advance();
        _state.Stats.TotalTicks++;
        ApplyPassiveIncome();

        List<ActionRequest>? finished = null;
        foreach (var drone in _state.Drones)
        {
            AdvanceDrone(drone, ref finished);
        }

        // Publish before releasing script threads, so a script waking from Move() already sees its
        // new position.
        PublishSnapshot();

        if (finished is null)
        {
            return;
        }

        foreach (var request in finished)
        {
            request.Complete();
        }
    }

    private void ApplyPassiveIncome()
    {
        if (!_state.Techs.Owns(Tech.Watering))
        {
            return;
        }

        if (_state.World.Tick % WaterIncomeIntervalTicks == 0)
        {
            _state.Inventory.Add(Item.Water, 1 + _state.Techs[Tech.WaterTank]);
        }
    }

    private void AdvanceDrone(DroneState drone, ref List<ActionRequest>? finished)
    {
        if (!drone.HasWork)
        {
            // Leftover time from a finished action survives one idle tick - long enough for the
            // script thread to wake and submit the next one - and is then dropped, so standing
            // about never buys the drone a cheaper action later.
            if (drone.IdleTicks++ >= 1)
            {
                drone.CreditUnits = 0;
            }

            return;
        }

        drone.IdleTicks = 0;

        var budget = TimeUnits.PerTick + drone.CreditUnits;
        drone.CreditUnits = 0;

        while (budget > 0)
        {
            if (drone.Current is null)
            {
                var pending = Interlocked.Exchange(ref drone.Pending, null);
                if (pending is null)
                {
                    // Finished early. Bank the remainder, capped at one tick, so fractional action
                    // costs are genuinely fractional rather than rounding up every time.
                    drone.CreditUnits = Math.Min(budget, TimeUnits.PerTick);
                    return;
                }

                drone.Current = pending;
                drone.RemainingUnits = ActionCosts.Cost(pending.Kind, pending.Argument, _state.Techs[Tech.Speed]);
            }

            var spend = Math.Min(budget, drone.RemainingUnits);
            drone.RemainingUnits -= spend;
            budget -= spend;

            if (drone.RemainingUnits > 0)
            {
                return;
            }

            var request = drone.Current;
            drone.Current = null;
            Apply(drone, request);
            (finished ??= []).Add(request);
        }
    }

    private void PublishSnapshot()
    {
        var world = _state.World;
        var size = world.Size;
        var tiles = new TileView[size * size];
        var source = world.Tiles;

        for (var i = 0; i < tiles.Length; i++)
        {
            ref readonly var tile = ref source[i];
            tiles[i] = new TileView(
                tile.Ground,
                tile.Entity,
                CropRules.IsRipe(tile),
                tile.Growth,
                CropRules.GrowthNeeded(tile.Entity),
                tile.Water,
                CropRules.Measure(tile));
        }

        var drones = new DroneView[_state.Drones.Count];
        for (var i = 0; i < drones.Length; i++)
        {
            var drone = _state.Drones[i];
            drones[i] = new DroneView(drone.Id, drone.X, drone.Y, drone.Current is not null);
        }

        Volatile.Write(ref _snapshot, new WorldSnapshot
        {
            Tick = world.Tick,
            Size = size,
            Tiles = tiles,
            Drones = drones,
            Items = _state.Inventory.ToArray(),
            TechLevels = _state.Techs.ToArray(),
        });
    }

    // -------------------------------------------------------------- actions

    private void Apply(DroneState drone, ActionRequest request)
    {
        switch (request.Kind)
        {
            case ActionKind.Harvest:
                request.BoolResult = DoHarvest(drone);
                break;
            case ActionKind.Move:
                request.BoolResult = DoMove(drone, (Direction)request.Argument);
                break;
            case ActionKind.Till:
                request.BoolResult = DoTill(drone);
                break;
            case ActionKind.Plant:
                request.BoolResult = DoPlant(drone, (Crop)request.Argument);
                break;
            case ActionKind.Water:
                request.BoolResult = DoWater(drone);
                break;
            case ActionKind.Swap:
                request.BoolResult = DoSwap(drone, (Direction)request.Argument);
                break;
            case ActionKind.UseItem:
                request.BoolResult = DoUseItem((Item)request.Argument);
                break;
            case ActionKind.Flip:
                _log.WriteThrottled("flip", LogLevel.Info, "The drone does a flip. Magnificent.");
                request.BoolResult = true;
                break;
            case ActionKind.Wait:
                request.BoolResult = true;
                break;
            default:
                request.BoolResult = false;
                break;
        }
    }

    private bool DoHarvest(DroneState drone)
    {
        ref var tile = ref _state.World.At(drone.X, drone.Y);

        if (tile.Entity is Entity.None)
        {
            _log.WriteThrottled("harvest-empty", LogLevel.Warning, "There is nothing here to harvest.");
            return false;
        }

        var ripe = CropRules.IsRipe(tile);

        if (tile.Entity is Entity.Grass)
        {
            tile.Growth = 0;
            if (!ripe)
            {
                _log.WriteThrottled(
                    "harvest-unripe",
                    LogLevel.Warning,
                    "That grass was not ready. It has started growing again, and paid nothing.");
                return false;
            }

            Collect(Item.Hay, 1);
            return true;
        }

        var yield = CropRules.Yield(tile.Entity);
        var was = tile.Entity;

        tile.Entity = Entity.None;
        tile.Growth = 0;
        tile.Data = 0;

        if (!ripe || yield is null)
        {
            _log.WriteThrottled(
                "harvest-unripe",
                LogLevel.Warning,
                $"That {Describe(was)} was not ripe. It is gone, and paid nothing.");
            return false;
        }

        Collect(yield.Value.Item, yield.Value.Amount);
        return true;
    }

    private bool DoMove(DroneState drone, Direction direction)
    {
        var (dx, dy) = Delta(direction);
        var world = _state.World;
        var x = world.Wrap(drone.X + dx);
        var y = world.Wrap(drone.Y + dy);

        if (world.At(x, y).Entity is Entity.Hedge)
        {
            _log.WriteThrottled("move-blocked", LogLevel.Warning, "A hedge is in the way.");
            return false;
        }

        drone.X = x;
        drone.Y = y;
        return true;
    }

    private bool DoTill(DroneState drone)
    {
        if (!_state.Techs.Owns(Tech.Carrots))
        {
            _log.WriteThrottled("till-locked", LogLevel.Warning, Locked(Tech.Carrots, "Tilling"));
            return false;
        }

        ref var tile = ref _state.World.At(drone.X, drone.Y);
        tile.Ground = tile.Ground is Ground.Grassland ? Ground.Soil : Ground.Grassland;
        tile.Entity = Entity.None;
        tile.Growth = 0;
        tile.Data = 0;
        return true;
    }

    private bool DoPlant(DroneState drone, Crop crop)
    {
        var required = TechRequirements.ForCrop(crop);
        if (!_state.Techs.Owns(required))
        {
            _log.WriteThrottled(
                $"plant-locked-{crop}",
                LogLevel.Warning,
                Locked(required, $"Planting {Describe(crop)}"));
            return false;
        }

        var wanted = CropRules.GroundFor(crop);
        ref var tile = ref _state.World.At(drone.X, drone.Y);

        if (tile.Ground != wanted)
        {
            _log.WriteThrottled(
                $"plant-ground-{crop}",
                LogLevel.Warning,
                wanted is Ground.Soil
                    ? $"{Capitalise(Describe(crop))} need soil. Till the tile first."
                    : $"{Capitalise(Describe(crop))} want grassland, not soil.");
            return false;
        }

        if (tile.Entity is not (Entity.None or Entity.Grass))
        {
            _log.WriteThrottled("plant-occupied", LogLevel.Warning, "Something is already growing here.");
            return false;
        }

        tile.Entity = CropRules.EntityFor(crop);
        tile.Growth = 0;
        tile.Data = CropRules.InitialData(crop, _state.Random);
        return true;
    }

    private bool DoWater(DroneState drone)
    {
        if (!_state.Techs.Owns(Tech.Watering))
        {
            _log.WriteThrottled("water-locked", LogLevel.Warning, Locked(Tech.Watering, "Watering"));
            return false;
        }

        if (_state.Inventory[Item.Water] <= 0)
        {
            _log.WriteThrottled("water-empty", LogLevel.Warning, "The tank is empty. Water trickles in over time.");
            return false;
        }

        _state.Inventory.Add(Item.Water, -1);
        _state.World.At(drone.X, drone.Y).Water = FarmWorld.MaxWater;
        return true;
    }

    private bool DoSwap(DroneState drone, Direction direction)
    {
        if (!_state.Techs.Owns(Tech.Cactus))
        {
            _log.WriteThrottled("swap-locked", LogLevel.Warning, Locked(Tech.Cactus, "Swapping"));
            return false;
        }

        var (dx, dy) = Delta(direction);
        var world = _state.World;
        var x = world.Wrap(drone.X + dx);
        var y = world.Wrap(drone.Y + dy);

        if (world.At(x, y).Entity is Entity.Hedge || world.At(drone.X, drone.Y).Entity is Entity.Hedge)
        {
            return false;
        }

        var here = world.At(drone.X, drone.Y);
        var there = world.At(x, y);
        world.At(drone.X, drone.Y) = there;
        world.At(x, y) = here;

        drone.X = x;
        drone.Y = y;
        return true;
    }

    private bool DoUseItem(Item item)
    {
        _log.WriteThrottled(
            $"use-{item}",
            LogLevel.Warning,
            Locked(TechRequirements.ForItem(item), $"Using {item}"));
        return false;
    }

    private void Collect(Item item, int amount)
    {
        _state.Inventory.Add(item, amount);
        _state.Stats.Collect(item, amount);
        _state.Stats.Harvests++;
    }

    private static (int Dx, int Dy) Delta(Direction direction) => direction switch
    {
        Direction.North => (0, 1),
        Direction.East => (1, 0),
        Direction.South => (0, -1),
        Direction.West => (-1, 0),
        _ => (0, 0),
    };

    /// <summary>
    /// Why an action was refused. Only points at the shop for unlocks the shop actually sells;
    /// telling the player to press U for something that is not there yet would be worse than
    /// saying nothing.
    /// </summary>
    private static string Locked(Tech tech, string what)
    {
        var name = TechCatalogue.DisplayName(tech);

        return TechCatalogue.Find(tech) is null
            ? $"{what} needs the {name} unlock, which is not in the game yet."
            : $"{what} needs the {name} unlock. Press U to buy it.";
    }

    private static string Describe(Entity entity) => entity switch
    {
        Entity.Grass => "grass",
        Entity.Bush => "bush",
        Entity.Tree => "tree",
        Entity.Carrot => "carrot",
        Entity.Pumpkin => "pumpkin",
        Entity.Sunflower => "sunflower",
        Entity.Cactus => "cactus",
        _ => "plant",
    };

    private static string Describe(Crop crop) => crop switch
    {
        Crop.Bush => "bushes",
        Crop.Carrot => "carrots",
        Crop.Pumpkin => "pumpkins",
        Crop.Sunflower => "sunflowers",
        Crop.Cactus => "cacti",
        Crop.Tree => "trees",
        _ => "crops",
    };

    private static string Capitalise(string text) =>
        text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
}

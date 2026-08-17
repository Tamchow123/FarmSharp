using FarmSharp.Engine.State;
using FarmSharp.Engine.World;
using FarmSharp.Sdk;

namespace FarmSharp.Engine.Saves;

/// <summary>Converts between the live game and the save file.</summary>
public static class SaveMapper
{
    /// <summary>Captures the current game.</summary>
    /// <param name="state">What to capture.</param>
    public static SaveModel ToSave(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        var tiles = new List<TileSave?>(state.World.Size * state.World.Size);
        foreach (var tile in state.World.Tiles)
        {
            tiles.Add(new TileSave
            {
                Ground = tile.Ground.ToString(),
                Entity = tile.Entity.ToString(),
                Growth = tile.Growth,
                Water = tile.Water,
                Data = tile.Data,
            });
        }

        return new SaveModel
        {
            Version = SaveFormat.Current,
            Seed = state.Seed,
            RandomState = state.Random.State,
            Tick = state.World.Tick,
            World = new WorldSave { Size = state.World.Size, Tiles = tiles },
            Drones = [.. state.Drones.Select(static d => new DroneSave { Id = d.Id, X = d.X, Y = d.Y })],
            Inventory = state.Inventory.NonEmpty().ToDictionary(static e => e.Key.ToString(), static e => e.Value),
            Techs = state.Techs.Owned().ToDictionary(static e => e.Key.ToString(), static e => e.Value),
            Stats = new StatsSave
            {
                TotalTicks = state.Stats.TotalTicks,
                Harvests = state.Stats.Harvests,
                Purchases = state.Stats.Purchases,
                Collected = state.Stats.Collected.ToDictionary(static e => e.Key.ToString(), static e => e.Value),
            },
            Settings = new SettingsSave
            {
                TicksPerSecond = state.Settings.TicksPerSecond,
                AutoRestart = state.Settings.AutoRestart,
                Ascii = state.Settings.Ascii,
            },
        };
    }

    /// <summary>
    /// Restores a save into a live game. Entries naming things this build does not know about are
    /// skipped rather than treated as an error.
    /// </summary>
    /// <param name="state">The game to overwrite.</param>
    /// <param name="save">What to restore.</param>
    public static void FromSave(GameState state, SaveModel save)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(save);

        // Every sub-object can arrive as JSON null, which System.Text.Json writes straight over the
        // property initialisers. A save must never stop loading, so treat missing as default.
        var world = save.World ?? new WorldSave();
        var savedTiles = world.Tiles ?? [];
        var stats = save.Stats ?? new StatsSave();
        var settings = save.Settings ?? new SettingsSave();
        var drones = save.Drones ?? [];

        var size = Math.Clamp(world.Size, FarmWorld.MinSize, FarmWorld.MaxSize);
        var tiles = new Tile[size * size];

        for (var i = 0; i < tiles.Length; i++)
        {
            if (i < savedTiles.Count && savedTiles[i] is { } saved)
            {
                tiles[i] = new Tile
                {
                    Ground = Parse(saved.Ground, Ground.Grassland),
                    Entity = Parse(saved.Entity, Entity.None),
                    Growth = Math.Max(0, saved.Growth),
                    Water = Math.Clamp(saved.Water, 0, FarmWorld.MaxWater),
                    Data = saved.Data,
                };
            }
            else
            {
                tiles[i] = Tile.Grassland;
            }
        }

        state.World.Restore(size, tiles);
        state.World.Tick = Math.Max(0, save.Tick);
        state.Random.State = save.RandomState;

        state.Inventory.Restore(ToEnumMap<Item>(save.Inventory));
        state.Techs.Restore(ToEnumMap<Tech>(save.Techs));

        state.Drones.Clear();
        var last = size - 1;
        foreach (var drone in drones.Where(static d => d is not null).OrderBy(static d => d.Id))
        {
            state.Drones.Add(new DroneState(
                state.Drones.Count,
                Math.Clamp(drone.X, 0, last),
                Math.Clamp(drone.Y, 0, last)));
        }

        if (state.Drones.Count == 0)
        {
            state.Drones.Add(new DroneState(0, 0, 0));
        }

        state.Stats.TotalTicks = Math.Max(0, stats.TotalTicks);
        state.Stats.Harvests = Math.Max(0, stats.Harvests);
        state.Stats.Purchases = Math.Max(0, stats.Purchases);
        state.Stats.Collected.Clear();
        foreach (var (name, amount) in stats.Collected ?? [])
        {
            if (TryParseMember<Item>(name, out var item))
            {
                state.Stats.Collected[item] = amount;
            }
        }

        state.Settings.TicksPerSecond = settings.TicksPerSecond;
        state.Settings.AutoRestart = settings.AutoRestart;
        state.Settings.Ascii = settings.Ascii;
    }

    private static Dictionary<TEnum, int> ToEnumMap<TEnum>(Dictionary<string, int>? source)
        where TEnum : struct, Enum
    {
        var result = new Dictionary<TEnum, int>();
        if (source is null)
        {
            return result;
        }

        foreach (var (name, value) in source)
        {
            if (TryParseMember<TEnum>(name, out var parsed))
            {
                result[parsed] = value;
            }
        }

        return result;
    }

    private static TEnum Parse<TEnum>(string? name, TEnum fallback)
        where TEnum : struct, Enum =>
        TryParseMember<TEnum>(name, out var parsed) ? parsed : fallback;

    /// <summary>
    /// Parses a member by name only. <see cref="Enum.TryParse{TEnum}(string, bool, out TEnum)"/> also
    /// accepts numbers, so a save saying <c>"99"</c> would otherwise produce an out-of-range value
    /// and index straight off the end of the counts array.
    /// </summary>
    private static bool TryParseMember<TEnum>(string? name, out TEnum parsed)
        where TEnum : struct, Enum
    {
        parsed = default;

        return !string.IsNullOrWhiteSpace(name)
            && Enum.TryParse(name, ignoreCase: true, out parsed)
            && Enum.IsDefined(parsed);
    }
}

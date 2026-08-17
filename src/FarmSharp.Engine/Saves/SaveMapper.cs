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

        var tiles = new List<TileSave>(state.World.Size * state.World.Size);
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

        var size = Math.Clamp(save.World.Size, FarmWorld.MinSize, FarmWorld.MaxSize);
        var tiles = new Tile[size * size];

        for (var i = 0; i < tiles.Length; i++)
        {
            if (i < save.World.Tiles.Count)
            {
                var saved = save.World.Tiles[i];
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
        if (save.Drones.Count == 0)
        {
            state.Drones.Add(new DroneState(0, 0, 0));
        }
        else
        {
            var last = size - 1;
            foreach (var drone in save.Drones.OrderBy(static d => d.Id))
            {
                state.Drones.Add(new DroneState(
                    state.Drones.Count,
                    Math.Clamp(drone.X, 0, last),
                    Math.Clamp(drone.Y, 0, last)));
            }
        }

        state.Stats.TotalTicks = save.Stats.TotalTicks;
        state.Stats.Harvests = save.Stats.Harvests;
        state.Stats.Purchases = save.Stats.Purchases;
        state.Stats.Collected.Clear();
        foreach (var (name, amount) in save.Stats.Collected)
        {
            if (Enum.TryParse<Item>(name, ignoreCase: true, out var item))
            {
                state.Stats.Collected[item] = amount;
            }
        }

        state.Settings.TicksPerSecond = save.Settings.TicksPerSecond;
        state.Settings.AutoRestart = save.Settings.AutoRestart;
        state.Settings.Ascii = save.Settings.Ascii;
    }

    private static Dictionary<TEnum, int> ToEnumMap<TEnum>(Dictionary<string, int> source)
        where TEnum : struct, Enum
    {
        var result = new Dictionary<TEnum, int>();
        foreach (var (name, value) in source)
        {
            if (Enum.TryParse<TEnum>(name, ignoreCase: true, out var parsed))
            {
                result[parsed] = value;
            }
        }

        return result;
    }

    private static TEnum Parse<TEnum>(string name, TEnum fallback)
        where TEnum : struct, Enum =>
        Enum.TryParse<TEnum>(name, ignoreCase: true, out var parsed) ? parsed : fallback;
}

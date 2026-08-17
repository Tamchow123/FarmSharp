using System.Text.Json;
using System.Text.Json.Nodes;
using FarmSharp.Engine.Saves;
using FarmSharp.Engine.State;
using FarmSharp.Engine.World;
using FarmSharp.Sdk;
using Xunit;

namespace FarmSharp.Engine.Tests;

public class SaveTests : IDisposable
{
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), "farmsharp-saves", Guid.NewGuid().ToString("N"));

    [Fact]
    public void A_saved_game_comes_back_exactly_as_it_went_in()
    {
        var original = Populated();
        var store = new SaveStore(_directory);

        store.Save(1, SaveMapper.ToSave(original));

        Assert.True(store.TryLoad(1, out var model, out var error, out var migratedFrom), error);
        Assert.Equal(SaveFormat.Current, migratedFrom);

        var restored = new GameState(seed: 999);
        SaveMapper.FromSave(restored, model!);

        Assert.Equal(original.World.Size, restored.World.Size);
        Assert.Equal(original.World.Tick, restored.World.Tick);
        Assert.Equal(original.Random.State, restored.Random.State);
        Assert.Equal(original.Inventory[Item.Hay], restored.Inventory[Item.Hay]);
        Assert.Equal(original.Inventory[Item.Carrot], restored.Inventory[Item.Carrot]);
        Assert.Equal(original.Techs[Tech.Speed], restored.Techs[Tech.Speed]);
        Assert.Equal(original.Techs[Tech.Carrots], restored.Techs[Tech.Carrots]);
        Assert.Equal(original.Stats.Harvests, restored.Stats.Harvests);
        Assert.Equal(original.Settings.TicksPerSecond, restored.Settings.TicksPerSecond);
        Assert.Equal(original.Drones[0].X, restored.Drones[0].X);
        Assert.Equal(original.Drones[0].Y, restored.Drones[0].Y);

        for (var i = 0; i < original.World.Size * original.World.Size; i++)
        {
            Assert.Equal(original.World.Tiles[i].Entity, restored.World.Tiles[i].Entity);
            Assert.Equal(original.World.Tiles[i].Ground, restored.World.Tiles[i].Ground);
            Assert.Equal(original.World.Tiles[i].Growth, restored.World.Tiles[i].Growth);
            Assert.Equal(original.World.Tiles[i].Water, restored.World.Tiles[i].Water);
        }
    }

    [Fact]
    public void Saving_is_atomic_and_leaves_no_temporary_file_behind()
    {
        var store = new SaveStore(_directory);
        store.Save(2, SaveMapper.ToSave(Populated()));

        Assert.True(File.Exists(store.PathForSlot(2)));
        Assert.False(File.Exists(store.PathForSlot(2) + ".tmp"));
    }

    [Fact]
    public void A_file_with_no_version_migrates_forward_rather_than_failing()
    {
        Directory.CreateDirectory(_directory);
        var store = new SaveStore(_directory);

        File.WriteAllText(
            store.PathForSlot(3),
            """
            {
              "Seed": 5,
              "RandomState": 12345,
              "Tick": 90
            }
            """);

        Assert.True(store.TryLoad(3, out var model, out var error, out var migratedFrom), error);
        Assert.Equal(0, migratedFrom);
        Assert.Equal(SaveFormat.Current, model!.Version);
        Assert.Equal(90, model.Tick);
        Assert.Equal(10, model.Settings.TicksPerSecond);
        Assert.True(model.Settings.AutoRestart);
        Assert.NotNull(model.World);
        Assert.NotNull(model.Drones);
    }

    [Fact]
    public void A_migrated_file_restores_into_a_playable_world()
    {
        Directory.CreateDirectory(_directory);
        var store = new SaveStore(_directory);

        File.WriteAllText(store.PathForSlot(4), """{ "Seed": 5, "Tick": 12 }""");

        Assert.True(store.TryLoad(4, out var model, out var error, out _), error);

        var state = new GameState(seed: 1);
        SaveMapper.FromSave(state, model!);

        Assert.Equal(FarmWorld.MinSize, state.World.Size);
        Assert.Single(state.Drones);
        Assert.Equal(12, state.World.Tick);
    }

    [Fact]
    public void A_save_from_a_newer_build_is_refused_politely()
    {
        Directory.CreateDirectory(_directory);
        var store = new SaveStore(_directory);

        File.WriteAllText(store.PathForSlot(5), $$"""{ "Version": {{SaveFormat.Current + 5}} }""");

        Assert.False(store.TryLoad(5, out _, out var error, out _));
        Assert.Contains("only understands up to", error!, StringComparison.Ordinal);
    }

    [Fact]
    public void Unknown_item_and_unlock_names_are_skipped_rather_than_fatal()
    {
        var save = SaveMapper.ToSave(Populated());
        save.Inventory["Unobtainium"] = 12;
        save.Techs["TimeTravel"] = 3;

        var state = new GameState(seed: 1);
        SaveMapper.FromSave(state, save);

        Assert.Equal(120, state.Inventory[Item.Hay]);
        Assert.Equal(2, state.Techs[Tech.Speed]);
    }

    [Fact]
    public void The_migrator_refuses_to_guess_at_a_version_it_has_no_step_for()
    {
        var migrator = new SaveMigrator([]);
        var root = JsonNode.Parse("""{ "Version": 0 }""")!.AsObject();

        Assert.Throws<NotSupportedException>(() => migrator.Migrate(root));
    }

    [Fact]
    public void The_written_file_is_readable_json_with_a_version_at_the_top_level()
    {
        var store = new SaveStore(_directory);
        store.Save(6, SaveMapper.ToSave(Populated()));

        using var document = JsonDocument.Parse(File.ReadAllText(store.PathForSlot(6)));

        Assert.Equal(SaveFormat.Current, document.RootElement.GetProperty("Version").GetInt32());
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
        catch (IOException)
        {
            // Not worth failing a test over.
        }

        GC.SuppressFinalize(this);
    }

    private static GameState Populated()
    {
        var state = new GameState(seed: 4242);

        state.Techs[Tech.Expand] = 2;
        state.World.Resize(state.IntendedSize);
        state.World.Tick = 4213;
        state.Random.NextULong();

        state.World.At(1, 1).Ground = Ground.Soil;
        state.World.At(1, 1).Entity = Entity.Carrot;
        state.World.At(1, 1).Growth = 96;
        state.World.At(2, 0).Water = 500;

        state.Inventory.Add(Item.Hay, 120);
        state.Inventory.Add(Item.Carrot, 7);

        state.Techs[Tech.Speed] = 2;
        state.Techs[Tech.Carrots] = 1;

        state.Stats.Harvests = 400;
        state.Stats.Collect(Item.Hay, 120);
        state.Settings.TicksPerSecond = 20;
        state.Settings.AutoRestart = false;

        state.Drones[0].X = 2;
        state.Drones[0].Y = 1;

        return state;
    }
}

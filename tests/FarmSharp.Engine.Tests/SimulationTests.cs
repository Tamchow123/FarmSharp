using FarmSharp.Engine.Logging;
using FarmSharp.Engine.Simulation;
using FarmSharp.Engine.State;
using FarmSharp.Engine.World;
using FarmSharp.Sdk;
using Xunit;
using Sim = FarmSharp.Engine.Simulation.Simulation;

namespace FarmSharp.Engine.Tests;

public class SimulationTests
{
    [Fact]
    public void Grass_appears_on_bare_grassland_and_ripens_on_schedule()
    {
        var (state, simulation) = Fresh();

        simulation.TickOnceForTesting();
        Assert.Equal(Entity.Grass, simulation.Snapshot.TileAt(0, 0).Entity);

        // Growth starts the tick after the grass appears, so ten ticks of growth land on tick 11.
        for (var tick = 2; tick <= 10; tick++)
        {
            simulation.TickOnceForTesting();
        }

        Assert.False(simulation.Snapshot.TileAt(0, 0).Ripe);

        simulation.TickOnceForTesting();
        Assert.True(simulation.Snapshot.TileAt(0, 0).Ripe);
        Assert.Equal(11, state.World.Tick);
    }

    [Fact]
    public void Water_doubles_the_growth_rate_and_evaporates()
    {
        var (state, dry) = Fresh();
        var (wetState, wet) = Fresh();

        dry.TickOnceForTesting();
        wet.TickOnceForTesting();
        wetState.World.At(0, 0).Water = FarmWorld.MaxWater;

        for (var tick = 0; tick < 5; tick++)
        {
            dry.TickOnceForTesting();
            wet.TickOnceForTesting();
        }

        var dryGrowth = dry.Snapshot.TileAt(0, 0).Growth;
        var wetGrowth = wet.Snapshot.TileAt(0, 0).Growth;

        Assert.True(wetGrowth > dryGrowth, $"wet {wetGrowth} should beat dry {dryGrowth}");
        Assert.True(wetState.World.At(0, 0).Water < FarmWorld.MaxWater, "water should evaporate");
        Assert.Equal(FarmWorld.MaxWater - (5 * FarmWorld.EvaporationPerTick), wetState.World.At(0, 0).Water);
    }

    [Fact]
    public void Moving_off_an_edge_wraps_round_to_the_other_side()
    {
        using var harness = TestGame.Create("Move(Direction.West); Move(Direction.South);");
        harness.RunToCompletion();

        var drone = harness.Game.Snapshot.Drones[0];
        Assert.Equal(FarmWorld.MinSize - 1, drone.X);
        Assert.Equal(FarmWorld.MinSize - 1, drone.Y);
    }

    [Fact]
    public void Harvesting_ripe_grass_pays_one_hay_and_resets_the_tile()
    {
        using var harness = TestGame.Create("Wait(20); Harvest();");
        harness.RunToCompletion();

        Assert.Equal(1, harness.Game.Snapshot.Count(Item.Hay));
        Assert.False(harness.Game.Snapshot.TileAt(0, 0).Ripe);
        Assert.Equal(Entity.Grass, harness.Game.Snapshot.TileAt(0, 0).Entity);
    }

    [Fact]
    public void Harvesting_unripe_grass_pays_nothing_and_starts_it_again()
    {
        using var harness = TestGame.Create("Harvest(); Harvest();");
        harness.RunToCompletion();

        Assert.Equal(0, harness.Game.Snapshot.Count(Item.Hay));
        Assert.Equal(Entity.Grass, harness.Game.Snapshot.TileAt(0, 0).Entity);
    }

    [Fact]
    public void Harvesting_an_unripe_carrot_destroys_it()
    {
        using var harness = TestGame.Create(
            """
            Till();
            Plant(Crop.Carrot);
            Harvest();
            """);

        harness.Grant(Tech.Carrots);
        harness.RunToCompletion();

        Assert.Equal(0, harness.Game.Snapshot.Count(Item.Carrot));
        Assert.Equal(Entity.None, harness.Game.Snapshot.TileAt(0, 0).Entity);
        Assert.Equal(Ground.Soil, harness.Game.Snapshot.TileAt(0, 0).Ground);
    }

    [Fact]
    public void A_carrot_left_to_ripen_pays_a_carrot()
    {
        using var harness = TestGame.Create(
            """
            Till();
            Plant(Crop.Carrot);
            Wait(40);
            Harvest();
            """);

        harness.Grant(Tech.Carrots);
        harness.RunToCompletion();

        Assert.Equal(1, harness.Game.Snapshot.Count(Item.Carrot));
    }

    [Fact]
    public void Carrots_refuse_grassland_and_bushes_refuse_soil()
    {
        using var harness = TestGame.Create(
            """
            Log($"carrot on grass: {Plant(Crop.Carrot)}");
            Till();
            Log($"bush on soil: {Plant(Crop.Bush)}");
            Log($"carrot on soil: {Plant(Crop.Carrot)}");
            """);

        harness.Grant(Tech.Carrots, Tech.Woodcutting);
        harness.RunToCompletion();

        var log = string.Join('\n', harness.Game.Log.Tail(50).Select(static entry => entry.Text));
        Assert.Contains("carrot on grass: False", log, StringComparison.Ordinal);
        Assert.Contains("bush on soil: False", log, StringComparison.Ordinal);
        Assert.Contains("carrot on soil: True", log, StringComparison.Ordinal);
    }

    [Fact]
    public void Actions_cost_the_ticks_they_say_they_do()
    {
        using var harness = TestGame.Create("Move(Direction.East); Harvest();");
        harness.RunToCompletion();

        // Move is four ticks, Harvest is two.
        Assert.Equal(6, harness.Game.Snapshot.Tick);
    }

    [Theory]
    [InlineData(ActionKind.Move, 0, 0, 64)]
    [InlineData(ActionKind.Harvest, 0, 0, 32)]
    [InlineData(ActionKind.Till, 0, 0, 64)]
    [InlineData(ActionKind.Move, 0, 1, 54)]
    [InlineData(ActionKind.Move, 0, 2, 46)]
    [InlineData(ActionKind.Move, 0, 20, 2)]
    [InlineData(ActionKind.Harvest, 0, 40, 1)]
    public void Speed_shaves_time_off_every_action_but_never_below_one_unit(
        ActionKind kind,
        int argument,
        int speedLevel,
        int expected) =>
        Assert.Equal(expected, ActionCosts.Cost(kind, argument, speedLevel));

    [Fact]
    public void Fractional_action_costs_are_genuinely_fractional()
    {
        // A move at Speed level 1 costs 54 time units, which is 3.375 ticks. Ten of them must take
        // meaningfully fewer than the forty ticks they cost at level 0: leftover time from one
        // action is banked towards the next, so the fraction is not silently rounded up each time.
        using var harness = TestGame.Create("for (var i = 0; i < 10; i++) { Move(Direction.East); }");

        harness.Grant(Tech.Speed);
        harness.RunToCompletion();

        Assert.Equal(34, harness.Game.Snapshot.Tick);
    }

    [Fact]
    public void Speed_bottoms_out_at_one_tick_per_action()
    {
        // Ten levels take every action under one tick. The drone cannot go faster than that,
        // because your script has to run between one action and the next - raise the pace instead.
        using var harness = TestGame.Create("for (var i = 0; i < 10; i++) { Move(Direction.East); }");

        for (var level = 0; level < 10; level++)
        {
            harness.Grant(Tech.Speed);
        }

        harness.RunToCompletion();

        Assert.Equal(10, harness.Game.Snapshot.Tick);
    }

    [Fact]
    public void Waiting_is_exactly_the_ticks_asked_for_however_much_speed_you_own()
    {
        Assert.Equal(10 * TimeUnits.PerTick, ActionCosts.Cost(ActionKind.Wait, 10, 0));
        Assert.Equal(10 * TimeUnits.PerTick, ActionCosts.Cost(ActionKind.Wait, 10, 12));
    }

    [Fact]
    public void The_world_keeps_ticking_with_no_script_running()
    {
        var (_, simulation) = Fresh();

        for (var tick = 0; tick < 25; tick++)
        {
            simulation.TickOnceForTesting();
        }

        Assert.Equal(25, simulation.Snapshot.Tick);
    }

    [Fact]
    public void Expanding_keeps_what_is_already_growing()
    {
        var (state, simulation) = Fresh();

        for (var tick = 0; tick < 12; tick++)
        {
            simulation.TickOnceForTesting();
        }

        var before = simulation.Snapshot.TileAt(1, 1).Growth;
        state.World.Resize(5);
        simulation.TickOnceForTesting();

        Assert.Equal(5, simulation.Snapshot.Size);
        Assert.True(simulation.Snapshot.TileAt(1, 1).Growth >= before);
        Assert.Equal(Entity.Grass, simulation.Snapshot.TileAt(4, 4).Entity);
    }

    private static (GameState State, Sim Simulation) Fresh()
    {
        var state = new GameState(seed: 7);
        return (state, new Sim(state, new GameLog()));
    }
}

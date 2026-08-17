using FarmSharp.Sdk;
using Xunit;

namespace FarmSharp.Engine.Tests;

public class HeadlessRunTests
{
    [Fact]
    public void A_script_that_harvests_a_lap_collects_hay()
    {
        using var harness = TestGame.Create(
            """
            for (var i = 0; i < 80; i++)
            {
                if (CanHarvest())
                {
                    Harvest();
                }

                Move(Direction.East);
            }
            """);

        harness.RunToCompletion();

        Assert.True(harness.Game.Snapshot.Count(Item.Hay) > 0, "the drone should have collected some hay");
    }

    [Fact]
    public void The_same_seed_and_script_produce_the_same_world()
    {
        const string Script = """
            for (var i = 0; i < 40; i++)
            {
                Harvest();
                Move(Direction.North);
            }
            """;

        using var first = TestGame.Create(Script);
        using var second = TestGame.Create(Script);

        first.RunToCompletion();
        second.RunToCompletion();

        Assert.Equal(first.Game.Snapshot.Tick, second.Game.Snapshot.Tick);
        Assert.Equal(first.Game.Snapshot.Count(Item.Hay), second.Game.Snapshot.Count(Item.Hay));
        Assert.Equal(first.Game.Snapshot.Tiles, second.Game.Snapshot.Tiles);
    }

    [Fact]
    public void An_endless_loop_with_no_farm_calls_can_still_be_stopped()
    {
        using var harness = TestGame.Create(
            """
            var spins = 0;
            while (true)
            {
                spins++;
            }
            """);

        harness.Game.RunScript();
        Assert.True(SpinUntil(() => harness.Game.IsScriptRunning, TimeSpan.FromSeconds(5)));

        harness.Game.StopScript();

        Assert.False(harness.Game.IsScriptRunning);
    }

    [Fact]
    public void An_uncaught_exception_is_reported_with_the_players_line_number()
    {
        using var harness = TestGame.Create(
            """
            Harvest();
            throw new InvalidOperationException("boom");
            """);

        harness.RunToCompletion();

        var log = string.Join('\n', harness.Game.Log.Tail(50).Select(static e => e.Text));
        Assert.Contains("InvalidOperationException: boom", log, StringComparison.Ordinal);
        Assert.Contains("Main.cs(2)", log, StringComparison.Ordinal);
    }

    private static bool SpinUntil(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (condition())
            {
                return true;
            }

            Thread.Sleep(5);
        }

        return condition();
    }
}

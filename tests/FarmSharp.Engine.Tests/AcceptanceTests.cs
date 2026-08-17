using System.Diagnostics;
using FarmSharp.Engine.Simulation;
using FarmSharp.Engine.State;
using FarmSharp.Engine.Techs;
using FarmSharp.Sdk;
using Xunit;

namespace FarmSharp.Engine.Tests;

/// <summary>
/// The first fifteen minutes, walked end to end against the real starter script: open the game,
/// harvest, hit the gate, buy the tier 1 ladder, grow carrots, quit and come back. If this passes,
/// the game is playable.
/// </summary>
public class AcceptanceTests : IDisposable
{
    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "farmsharp-acceptance", Guid.NewGuid().ToString("N"));

    private readonly string _scripts;
    private readonly string _saves;

    public AcceptanceTests()
    {
        _scripts = Path.Combine(_root, "Scripts");
        _saves = Path.Combine(_root, "saves");

        Directory.CreateDirectory(_scripts);
        Directory.CreateDirectory(_saves);

        // The genuine article, not a stand-in.
        File.Copy(
            Path.Combine(GamePaths.Discover().Root, "player", "Scripts", "Main.cs"),
            Path.Combine(_scripts, "Main.cs"));
    }

    [Fact]
    public void The_first_fifteen_minutes()
    {
        using (var game = NewGame(fresh: true))
        {
            game.Start();

            // 1. A three by three field of grass, the drone at the bottom left, and a log that says
            //    what to do next.
            Assert.True(game.StartedFresh);
            Assert.Equal(World.FarmWorld.MinSize, game.Snapshot.Size);
            Assert.Equal(0, game.Snapshot.Drones[0].X);
            Assert.Equal(0, game.Snapshot.Drones[0].Y);
            Assert.Contains(
                game.Log.Tail(20),
                entry => entry.Text.Contains("player/Scripts/Main.cs", StringComparison.Ordinal));

            // 2. The starter script compiles at tier 0 and pays out once the grass is ripe.
            game.CompileScript();
            Assert.True(game.LastCompile!.Success, string.Join("; ", game.LastCompile.Errors));

            game.TickForTesting(12);
            Run(game);
            Assert.True(game.Snapshot.Count(Item.Hay) > 0, "the starter script should have paid out");

            // 3. Reaching for CanHarvest() before owning either unlock names both, with a price and
            //    a place to buy it.
            Write("if (CanHarvest())\n{\n    Harvest();\n}\n");
            game.CompileScript();

            var gate = game.LastCompile!.Gate;
            var senses = Assert.Single(gate, diagnostic => diagnostic.Tech == Tech.Senses);
            var conditionals = Assert.Single(gate, diagnostic => diagnostic.Tech == Tech.Conditionals);

            Assert.Equal("Main.cs", senses.File);
            Assert.Equal(1, conditionals.Line);
            Assert.Contains("25 Hay", senses.Message, StringComparison.Ordinal);
            Assert.Contains("Press U", conditionals.Message, StringComparison.Ordinal);

            // 4. Buy Loops, read its card, and set the drone going for ever.
            Earn(game, Item.Hay, 10);
            Assert.True(game.Buy(Tech.Loops));
            Assert.Equal(1, game.LevelOf(Tech.Loops));

            var card = game.Concepts.For(Tech.Loops);
            Assert.NotNull(card);
            Assert.Equal("Loops", card.Title);
            Assert.NotEmpty(card.Body);

            Write("while (true)\n{\n    Harvest();\n    Move(Direction.East);\n}\n");
            var before = game.Snapshot.Count(Item.Hay);
            game.RunScript();
            Assert.True(game.LastCompile!.Success, string.Join("; ", game.LastCompile.Gate.Select(d => d.ToString())));

            WaitUntil(() => game.Snapshot.Count(Item.Hay) >= before + 2, "hay should keep coming");
            game.StopScript();
            Assert.False(game.IsScriptRunning);

            // 5. The rest of tier 1. Expand makes the farm bigger straight away.
            foreach (var tech in (Tech[])
                     [Tech.Speed, Tech.Expand, Tech.VariablesAndOperators, Tech.Senses, Tech.Conditionals])
            {
                Afford(game, tech);
                Assert.True(game.Buy(tech), $"should have bought {tech}");
            }

            Assert.Equal(World.FarmWorld.MinSize + 1, game.Snapshot.Size);

            // 6. And now the guard, which stops the drone destroying grass that was nearly ready.
            Write(
                """
                while (true)
                {
                    if (CanHarvest())
                    {
                        Harvest();
                    }

                    Move(Direction.East);
                }
                """);

            game.CompileScript();
            Assert.Empty(game.LastCompile!.Gate);
            Assert.True(game.LastCompile.Success);

            // 7. Carrots: till a tile, sow it, and wait for it.
            Afford(game, Tech.Carrots);
            Assert.True(game.Buy(Tech.Carrots));

            Write(
                """
                while (true)
                {
                    if (GroundHere != Ground.Soil)
                    {
                        Till();
                    }
                    else if (CanHarvest())
                    {
                        Harvest();
                    }
                    else if (EntityHere == Entity.None)
                    {
                        Plant(Crop.Carrot);
                    }

                    Move(Direction.East);
                }
                """);

            game.RunScript();
            Assert.True(game.LastCompile!.Success, string.Join("; ", game.LastCompile.Gate.Select(d => d.ToString())));

            WaitUntil(() => game.Snapshot.Count(Item.Carrot) > 0, "a carrot should have been lifted");
            game.StopScript();

            // 8. Quit, which saves.
            game.SaveGame();
        }

        // 9. Come back to exactly what was left behind.
        using var reopened = NewGame(fresh: false);
        reopened.Start();

        Assert.False(reopened.StartedFresh);
        Assert.Equal(1, reopened.LevelOf(Tech.Loops));
        Assert.Equal(1, reopened.LevelOf(Tech.Carrots));
        Assert.Equal(1, reopened.LevelOf(Tech.Senses));
        Assert.Equal(World.FarmWorld.MinSize + 1, reopened.Snapshot.Size);
        Assert.True(reopened.Snapshot.Count(Item.Carrot) > 0);
    }

    [Fact]
    public void A_script_that_does_not_compile_leaves_the_game_perfectly_usable()
    {
        using var game = NewGame(fresh: true);
        game.Start();

        Write("Harvest(\n");
        game.CompileScript();

        Assert.False(game.LastCompile!.Success);
        Assert.NotEmpty(game.LastCompile.Errors);
        Assert.False(game.IsScriptRunning);

        // The world carries on, and fixing the file fixes the game.
        game.TickForTesting(5);
        Assert.Equal(5, game.Snapshot.Tick);

        Write("Harvest();\n");
        game.CompileScript();
        Assert.True(game.LastCompile!.Success);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // Not worth failing a test over.
        }

        GC.SuppressFinalize(this);
    }

    private Game NewGame(bool fresh) => new(new GameOptions
    {
        Slot = 1,
        NewGame = fresh,
        ScriptsPath = _scripts,
        SavesPath = _saves,
        Seed = 20260817,
        Mode = SimulationMode.Lockstep,
        Autosave = false,
    });

    private void Write(string source) => File.WriteAllText(Path.Combine(_scripts, "Main.cs"), source);

    private static void Earn(Game game, Item item, int amount) =>
        game.Invoke(state => state.Inventory.Add(item, amount));

    private static void Afford(Game game, Tech tech)
    {
        var definition = TechCatalogue.Require(tech);

        game.Invoke(state =>
        {
            foreach (var line in definition.CostAt(state.Techs[tech]))
            {
                var shortfall = line.Amount - state.Inventory[line.Item];
                if (shortfall > 0)
                {
                    state.Inventory.Add(line.Item, shortfall);
                }
            }
        });
    }

    private static void Run(Game game)
    {
        game.RunScript();
        WaitUntil(() => !game.IsScriptRunning, "the script should have finished");
    }

    private static void WaitUntil(Func<bool> condition, string because)
    {
        var clock = Stopwatch.StartNew();

        while (clock.Elapsed < TimeSpan.FromSeconds(30))
        {
            if (condition())
            {
                return;
            }

            Thread.Sleep(5);
        }

        Assert.Fail(because);
    }
}

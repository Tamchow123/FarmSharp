using FarmSharp.Console;
using FarmSharp.Engine;
using FarmSharp.Engine.Simulation;
using FarmSharp.Engine.State;
using FarmSharp.Sdk;
using Xunit;

namespace FarmSharp.Engine.Tests;

/// <summary>
/// The keys, driven through the same handler the key thread uses. Nothing here needs a terminal.
/// </summary>
public class KeyHandlingTests : IDisposable
{
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), "farmsharp-keys", Guid.NewGuid().ToString("N"));

    private readonly Game _game;
    private readonly App _app;

    public KeyHandlingTests()
    {
        var scripts = Path.Combine(_directory, "Scripts");
        Directory.CreateDirectory(scripts);
        File.WriteAllText(Path.Combine(scripts, "Main.cs"), "Harvest();\n");

        _game = new Game(new GameOptions
        {
            NewGame = true,
            ScriptsPath = scripts,
            SavesPath = Path.Combine(_directory, "saves"),
            Seed = 3,
            Mode = SimulationMode.Lockstep,
            Autosave = false,
        });

        _game.Start();
        _app = new App(_game);

        // Dismiss the first-run welcome.
        Press(ConsoleKey.Spacebar);
    }

    [Fact]
    public void The_welcome_card_goes_away_on_any_key()
    {
        Assert.Equal(UiMode.Farm, _app.Mode);
    }

    [Fact]
    public void U_opens_the_shop_and_Escape_closes_it()
    {
        Press('u');
        Assert.Equal(UiMode.Shop, _app.Mode);

        Press(ConsoleKey.Escape);
        Assert.Equal(UiMode.Farm, _app.Mode);
    }

    [Fact]
    public void H_opens_help_and_Escape_closes_it()
    {
        Press('h');
        Assert.Equal(UiMode.Help, _app.Mode);

        Press(ConsoleKey.Escape);
        Assert.Equal(UiMode.Farm, _app.Mode);
    }

    [Fact]
    public void Buying_from_the_shop_shows_the_concept_card_and_then_returns_to_the_shop()
    {
        _game.Invoke(state => state.Inventory.Add(Item.Hay, 500));

        Press('u');

        // Loops is the cheapest tier 1 unlock and sorts first alphabetically after Conditionals and
        // Expand; walk to it rather than assuming a position.
        for (var attempt = 0; attempt < 10 && _game.LevelOf(Tech.Loops) == 0; attempt++)
        {
            Press(ConsoleKey.Enter);
            if (_app.Mode is UiMode.Concept)
            {
                break;
            }

            Press(ConsoleKey.DownArrow);
        }

        Assert.Equal(UiMode.Concept, _app.Mode);
        Assert.NotNull(_app.OpenCard);

        Press(ConsoleKey.Escape);
        Assert.Equal(UiMode.Shop, _app.Mode);
    }

    [Fact]
    public void Question_mark_toggles_the_shop_details_without_buying_anything()
    {
        _game.Invoke(state => state.Inventory.Add(Item.Hay, 500));

        Press('u');
        Press('?');

        Assert.Equal(UiMode.Shop, _app.Mode);
        Assert.Equal(0, _game.LevelOf(Tech.Loops));
    }

    [Fact]
    public void Plus_and_minus_step_through_the_paces()
    {
        Assert.Equal(GameSettings.DefaultTicksPerSecond, _game.Settings.TicksPerSecond);

        Press('+');
        Assert.True(_game.Settings.TicksPerSecond > GameSettings.DefaultTicksPerSecond);

        Press('-');
        Press('-');
        Assert.True(_game.Settings.TicksPerSecond < GameSettings.DefaultTicksPerSecond);
    }

    [Fact]
    public void T_toggles_turbo_and_changing_the_pace_turns_it_off_again()
    {
        Press('t');
        Assert.True(_game.Turbo);

        Press('-');
        Assert.False(_game.Turbo);
    }

    [Fact]
    public void A_toggles_whether_saving_restarts_the_script()
    {
        Assert.True(_game.Settings.AutoRestart);

        Press('a');
        Assert.False(_game.Settings.AutoRestart);

        Press('a');
        Assert.True(_game.Settings.AutoRestart);
    }

    [Fact]
    public void R_runs_and_X_stops()
    {
        Press('r');
        Press('x');

        Assert.False(_game.IsScriptRunning);
        Assert.NotNull(_game.LastCompile);
        Assert.True(_game.LastCompile!.Success);
    }

    [Fact]
    public void N_starts_a_fresh_farm_but_keeps_the_unlocks()
    {
        _game.Invoke(state =>
        {
            state.Techs.Grant(Tech.Loops);
            state.Inventory.Add(Item.Hay, 42);
        });

        _game.TickForTesting(30);
        Assert.True(_game.Snapshot.Tick > 0);

        Press('n');

        Assert.Equal(1, _game.LevelOf(Tech.Loops));
        Assert.Equal(42, _game.Snapshot.Count(Item.Hay));
        Assert.Equal(0, _game.Snapshot.Tick);
    }

    [Fact]
    public void S_writes_a_save_and_Q_asks_to_quit()
    {
        Press('s');
        Assert.True(File.Exists(Path.Combine(_directory, "saves", "slot-1.json")));

        Press('q');
        Assert.True(_app.QuitRequested);
    }

    [Fact]
    public void Keys_meant_for_another_view_do_nothing_harmful()
    {
        Press('u');

        // Arrow keys in the shop must not leak through to the farm's speed controls.
        Press(ConsoleKey.UpArrow);
        Press(ConsoleKey.PageDown);

        Assert.Equal(UiMode.Shop, _app.Mode);
        Assert.Equal(GameSettings.DefaultTicksPerSecond, _game.Settings.TicksPerSecond);
        Assert.False(_app.QuitRequested);
    }

    public void Dispose()
    {
        _app.Dispose();
        _game.Dispose();

        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch (IOException)
        {
            // Not worth failing a test over.
        }

        GC.SuppressFinalize(this);
    }

    private void Press(char character) =>
        _app.PressForTesting(new ConsoleKeyInfo(character, ConsoleKey.None, false, false, false));

    private void Press(ConsoleKey key) =>
        _app.PressForTesting(new ConsoleKeyInfo('\0', key, false, false, false));
}

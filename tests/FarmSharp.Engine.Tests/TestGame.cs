using System.Diagnostics;
using FarmSharp.Engine;
using FarmSharp.Engine.Simulation;

namespace FarmSharp.Engine.Tests;

/// <summary>
/// A game in a throwaway folder, running in lockstep so that a seed and a script always produce
/// exactly the same world.
/// </summary>
internal sealed class TestGame : IDisposable
{
    private readonly string _root;

    private TestGame(string root, Game game)
    {
        _root = root;
        Game = game;
    }

    internal Game Game { get; }

    internal static TestGame Create(string script, Action<GameOptionsBuilder>? configure = null)
    {
        var root = Path.Combine(Path.GetTempPath(), "farmsharp-tests", Guid.NewGuid().ToString("N"));
        var scripts = Path.Combine(root, "Scripts");
        var saves = Path.Combine(root, "saves");

        Directory.CreateDirectory(scripts);
        Directory.CreateDirectory(saves);
        File.WriteAllText(Path.Combine(scripts, "Main.cs"), script);

        var builder = new GameOptionsBuilder
        {
            Options = new GameOptions
            {
                Slot = 1,
                NewGame = true,
                FreePlay = true,
                ScriptsPath = scripts,
                SavesPath = saves,
                Seed = 42,
                Mode = SimulationMode.Lockstep,
                LoadOnStart = false,
                Autosave = false,
            },
        };

        configure?.Invoke(builder);

        var game = new Game(builder.Options);
        game.Start();
        return new TestGame(root, game);
    }

    /// <summary>Adds another file to the scripts folder.</summary>
    internal void AddScript(string name, string text) =>
        File.WriteAllText(Path.Combine(Game.Paths.Scripts, name), text);

    /// <summary>Grants unlocks without paying for them and without granting any items.</summary>
    internal void Grant(params Sdk.Tech[] techs) =>
        Game.Invoke(state =>
        {
            foreach (var tech in techs)
            {
                state.Techs.Grant(tech);
            }
        });

    /// <summary>Runs the script and waits for it to finish.</summary>
    internal void RunToCompletion(TimeSpan? timeout = null)
    {
        Game.RunScript();
        WaitForScript(timeout);
    }

    /// <summary>Waits until nothing is running.</summary>
    internal void WaitForScript(TimeSpan? timeout = null)
    {
        var limit = timeout ?? TimeSpan.FromSeconds(30);
        var clock = Stopwatch.StartNew();

        while (Game.IsScriptRunning && clock.Elapsed < limit)
        {
            Thread.Sleep(5);
        }

        if (Game.IsScriptRunning)
        {
            throw new TimeoutException("The script did not finish in time.");
        }
    }

    public void Dispose()
    {
        Game.Dispose();

        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // A leftover temporary folder is not worth failing a test over.
        }
    }

    internal sealed class GameOptionsBuilder
    {
        internal GameOptions Options { get; set; } = new();
    }
}

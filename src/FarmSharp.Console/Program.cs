using FarmSharp.Console;
using FarmSharp.Engine;
using FarmSharp.Engine.Logging;
using Spectre.Console;

var parsed = CommandLine.Parse(args);

if (parsed.Help)
{
    System.Console.WriteLine(CommandLine.Usage);
    return 0;
}

if (parsed.Error is not null)
{
    System.Console.Error.WriteLine(parsed.Error);
    System.Console.Error.WriteLine();
    System.Console.Error.WriteLine(CommandLine.Usage);
    return 2;
}

if (parsed.Docs)
{
    foreach (var written in FarmSharp.Engine.Docs.DocsGenerator.WriteAll(GamePaths.Discover().Docs))
    {
        System.Console.WriteLine($"wrote {written}");
    }

    return 0;
}

// Touch the console once so Spectre creates it around the real standard output. Everything written
// to System.Console after this point goes to the game log instead, which is what keeps a stray
// Console.WriteLine in a player's script from scribbling over the live display.
_ = AnsiConsole.Profile.Width;

using var game = new Game(parsed.Game);

System.Console.SetOut(new GameLogWriter(game.Log, LogLevel.Script));
System.Console.SetError(new GameLogWriter(game.Log, LogLevel.Error));

using var app = new App(game);

if (parsed.Smoke)
{
    // A redirected stdout reports 80x24, which would only ever exercise the "too small" path.
    AnsiConsole.Profile.Width = 120;
    AnsiConsole.Profile.Height = 40;

    game.Start();
    game.CompileScript();

    foreach (var frame in app.SmokeFrames())
    {
        AnsiConsole.Write(frame);
    }

    return 0;
}

app.Run();
return 0;

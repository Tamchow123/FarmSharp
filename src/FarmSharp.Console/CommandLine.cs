using System.Globalization;
using FarmSharp.Engine;

namespace FarmSharp.Console;

/// <summary>What the command line asked for.</summary>
internal sealed record CliOptions
{
    /// <summary>How to start the game.</summary>
    internal GameOptions Game { get; init; } = new();

    /// <summary>Render one frame and exit, for tests and for checking a terminal.</summary>
    internal bool Smoke { get; init; }

    /// <summary>Regenerate the documentation that is derived from the code, then exit.</summary>
    internal bool Docs { get; init; }

    /// <summary>Print usage and exit.</summary>
    internal bool Help { get; init; }

    /// <summary>What was wrong with the arguments, if anything.</summary>
    internal string? Error { get; init; }
}

/// <summary>Parses the command line. Small enough not to want a library.</summary>
internal static class CommandLine
{
    /// <summary>The usage text.</summary>
    internal const string Usage = """
        The Farmer Was Refactored - learn C# by automating a farm.

          dotnet run --project src/FarmSharp.Console -- [options]

          --slot <n>          which save slot to use (default 1)
          --new               start a fresh game, ignoring the slot
          --free-play         turn the unlock gate off: write any C# you like
          --dev               grant every unlock for sale and a pile of items
          --ascii             draw with the plainest possible characters
          --tps <n>           ticks per second at start-up (1-200, default 10)
          --scripts <path>    use a different folder for your .cs files
          --saves <path>      use a different folder for save slots
          --smoke             render one frame, then exit
          --docs              regenerate docs/UNLOCKS.md and docs/API.md, then exit
          --help              show this
        """;

    /// <summary>Reads the arguments.</summary>
    /// <param name="args">The raw command line.</param>
    internal static CliOptions Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var options = new GameOptions();
        var smoke = false;
        var docs = false;

        for (var i = 0; i < args.Length; i++)
        {
            var argument = args[i];

            switch (argument)
            {
                case "--help" or "-h" or "-?":
                    return new CliOptions { Help = true };

                case "--new":
                    options = options with { NewGame = true };
                    break;

                case "--free-play":
                    options = options with { FreePlay = true };
                    break;

                case "--dev":
                    options = options with { Dev = true };
                    break;

                case "--ascii":
                    options = options with { Ascii = true };
                    break;

                case "--smoke":
                    smoke = true;
                    break;

                case "--docs":
                    docs = true;
                    break;

                case "--slot":
                    if (!TryTakeInt(args, ref i, out var slot) || slot < 1)
                    {
                        return Fail("--slot needs a number of 1 or more.");
                    }

                    options = options with { Slot = slot };
                    break;

                case "--tps":
                    if (!TryTakeInt(args, ref i, out var tps))
                    {
                        return Fail("--tps needs a number.");
                    }

                    options = options with { TicksPerSecond = tps };
                    break;

                case "--scripts":
                    if (!TryTakeString(args, ref i, out var scripts))
                    {
                        return Fail("--scripts needs a folder.");
                    }

                    options = options with { ScriptsPath = scripts };
                    break;

                case "--saves":
                    if (!TryTakeString(args, ref i, out var saves))
                    {
                        return Fail("--saves needs a folder.");
                    }

                    options = options with { SavesPath = saves };
                    break;

                default:
                    return Fail($"Unrecognised option '{argument}'.");
            }
        }

        return new CliOptions { Game = options, Smoke = smoke, Docs = docs };
    }

    private static CliOptions Fail(string message) => new() { Error = message };

    private static bool TryTakeString(string[] args, ref int index, out string value)
    {
        value = string.Empty;
        if (index + 1 >= args.Length)
        {
            return false;
        }

        value = args[++index];
        return !string.IsNullOrWhiteSpace(value);
    }

    private static bool TryTakeInt(string[] args, ref int index, out int value)
    {
        value = 0;
        return TryTakeString(args, ref index, out var text)
            && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }
}

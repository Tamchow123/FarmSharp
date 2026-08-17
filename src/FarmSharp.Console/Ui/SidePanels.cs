using FarmSharp.Engine;
using FarmSharp.Engine.Simulation;
using FarmSharp.Engine.State;
using FarmSharp.Sdk;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace FarmSharp.Console.Ui;

/// <summary>The inventory, status and key-hint panels down the right-hand side.</summary>
internal static class SidePanels
{
    /// <summary>What the player is carrying.</summary>
    /// <param name="snapshot">The current world.</param>
    /// <param name="theme">Glyphs and colours.</param>
    internal static IRenderable Inventory(WorldSnapshot snapshot, Theme theme)
    {
        var grid = new Grid();
        grid.AddColumn(new GridColumn().NoWrap());
        grid.AddColumn(new GridColumn().NoWrap().RightAligned());

        var any = false;
        foreach (var item in Engine.State.Inventory.Items)
        {
            var count = snapshot.Count(item);
            if (count <= 0)
            {
                continue;
            }

            any = true;
            grid.AddRow(new Markup($"[white]{item}[/]"), new Markup($"[bold yellow]{count:N0}[/]"));
        }

        if (!any)
        {
            grid.AddRow(new Markup("[grey54]nothing yet[/]"), new Markup(string.Empty));
        }

        return new Panel(grid).Header("Inventory").Border(theme.Border).BorderColor(Color.Grey35).Expand();
    }

    /// <summary>How the game and the current script are doing.</summary>
    /// <param name="game">The game.</param>
    /// <param name="snapshot">The current world.</param>
    /// <param name="theme">Glyphs and colours.</param>
    internal static IRenderable Status(Game game, WorldSnapshot snapshot, Theme theme)
    {
        var grid = new Grid();
        grid.AddColumn(new GridColumn().NoWrap());
        grid.AddColumn(new GridColumn());

        var script = game.IsScriptRunning
            ? "[bold lime]running[/]"
            : "[grey54]stopped[/]";

        var compile = game.LastCompile is { } outcome
            ? outcome.Success ? $"[green]{outcome.Summary}[/]" : $"[red]{outcome.Summary}[/]"
            : "[grey54]not compiled yet[/]";

        var pace = game.Turbo
            ? "[bold fuchsia]turbo[/]"
            : $"{game.Settings.TicksPerSecond} tps";

        Add(grid, "Script", script);
        Add(grid, "Compile", compile);
        Add(grid, "Tick", $"[white]{snapshot.Tick:N0}[/]");
        Add(grid, "Pace", pace);
        Add(grid, "Speed", $"level {snapshot.Level(Tech.Speed)}");
        Add(grid, "Farm", $"{snapshot.Size}x{snapshot.Size}");
        Add(grid, "File", $"[grey54]{ShortPath(game.Paths.Scripts)}[/]");
        Add(grid, "Slot", $"{game.Slot}");
        Add(grid, "On save", game.Settings.AutoRestart ? "[green]restart[/]" : "[grey54]compile only[/]");

        if (game.FreePlay)
        {
            Add(grid, "Mode", "[bold aqua]free play[/]");
        }

        return new Panel(grid).Header("Status").Border(theme.Border).BorderColor(Color.Grey35).Expand();
    }

    /// <summary>The key reminders shown under the status panel.</summary>
    /// <param name="theme">Glyphs and colours.</param>
    internal static IRenderable Keys(Theme theme)
    {
        var lines = string.Join(
            Environment.NewLine,
            "[bold]R[/] run/restart   [bold]X[/] stop",
            "[bold]U[/] shop          [bold]H[/] help",
            "[bold]+[/]/[bold]-[/] speed     [bold]T[/] turbo",
            "[bold]A[/] auto-restart  [bold]N[/] new world",
            "[bold]S[/] save          [bold]L[/] load",
            "[bold]Q[/] quit (saves first)");

        return new Panel(new Markup(lines))
            .Header("Keys")
            .Border(theme.Border)
            .BorderColor(Color.Grey35)
            .Expand();
    }

    /// <summary>Formats a price, dimming the lines the player cannot pay.</summary>
    /// <param name="cost">What is being charged.</param>
    /// <param name="snapshot">The current world, for what is held.</param>
    internal static string FormatCost(IReadOnlyList<ItemAmount> cost, WorldSnapshot snapshot)
    {
        if (cost.Count == 0)
        {
            return "[grey54]-[/]";
        }

        return string.Join(
            " + ",
            cost.Select(line =>
            {
                var enough = snapshot.Count(line.Item) >= line.Amount;
                var colour = enough ? "green" : "red";
                return $"[{colour}]{line.Amount:N0} {line.Item}[/]";
            }));
    }

    private static void Add(Grid grid, string label, string value) =>
        grid.AddRow(new Markup($"[grey54]{label}[/]"), new Markup(value));

    private static string ShortPath(string path)
    {
        var parts = path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return parts.Length <= 2 ? path : string.Join('/', parts[^2..]);
    }
}

using System.Text;
using FarmSharp.Engine.Simulation;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace FarmSharp.Console.Ui;

/// <summary>Draws the grid, its axes and its legend.</summary>
internal static class FarmView
{
    /// <summary>Builds the farm panel from a snapshot.</summary>
    /// <param name="snapshot">What to draw.</param>
    /// <param name="theme">Glyphs and colours.</param>
    internal static IRenderable Build(WorldSnapshot snapshot, Theme theme)
    {
        if (snapshot.Size <= 0)
        {
            return new Panel(new Markup("[grey]waiting for the first tick[/]"))
                .Header("Farm")
                .Border(theme.Border);
        }

        var drones = new HashSet<(int X, int Y)>();
        foreach (var drone in snapshot.Drones)
        {
            drones.Add((drone.X, drone.Y));
        }

        var lines = new List<string>(snapshot.Size + 3);
        var row = new StringBuilder();

        for (var y = snapshot.Size - 1; y >= 0; y--)
        {
            row.Clear();
            row.Append($"[grey54]{y,2}[/] ");

            for (var x = 0; x < snapshot.Size; x++)
            {
                row.Append(theme.Cell(snapshot.TileAt(x, y), drones.Contains((x, y))));
            }

            lines.Add(row.ToString());
        }

        row.Clear();
        row.Append("   ");
        for (var x = 0; x < snapshot.Size; x++)
        {
            row.Append($"[grey54]{x % 10}[/] ");
        }

        lines.Add(row.ToString());
        lines.Add(string.Empty);
        lines.Add(Legend());

        var content = new Markup(string.Join(Environment.NewLine, lines));

        return new Panel(content)
            .Header($"Farm  [grey54]{snapshot.Size}x{snapshot.Size}[/]")
            .Border(theme.Border)
            .BorderColor(Color.Grey35)
            .Expand();
    }

    private static string Legend() =>
        "[grey54]" + string.Join("  ", Theme.Legend.Select(static e => $"{e.Glyph} {e.Label}")) + "[/]";
}

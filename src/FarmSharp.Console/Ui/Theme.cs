using FarmSharp.Engine.Simulation;
using FarmSharp.Sdk;
using Spectre.Console;

namespace FarmSharp.Console.Ui;

/// <summary>
/// Glyphs and colours for the farm grid. Two characters per tile, all of them plain ASCII, so the
/// grid looks the same in Windows Terminal, iTerm and a bare TTY.
/// </summary>
internal sealed class Theme
{
    private const string SoilBackground = "#2b2118";
    private const string GrassBackground = "#101a10";
    private const string DampBackground = "#16283a";
    private const string WetBackground = "#14384f";

    internal Theme(bool ascii) => Ascii = ascii;

    /// <summary>Whether to keep to the plainest possible drawing.</summary>
    internal bool Ascii { get; }

    /// <summary>The border style for panels.</summary>
    internal BoxBorder Border => Ascii ? BoxBorder.Ascii : BoxBorder.Rounded;

    /// <summary>The border style for tables.</summary>
    internal TableBorder TableBorder => Ascii ? TableBorder.Ascii : TableBorder.Rounded;

    /// <summary>Renders one tile as exactly two characters of markup.</summary>
    /// <param name="tile">The tile to draw.</param>
    /// <param name="hasDrone">Whether the drone is standing on it.</param>
    internal string Cell(in TileView tile, bool hasDrone)
    {
        var (glyph, colour) = Glyph(tile);
        var background = Background(tile);

        return hasDrone
            ? $"[bold #ffffff on {background}]@[/][{colour} on {background}]{glyph}[/]"
            : $"[{colour} on {background}]{glyph} [/]";
    }

    /// <summary>What the glyphs mean, for the legend under the grid.</summary>
    internal static IReadOnlyList<(string Glyph, string Label)> Legend =>
    [
        ("@", "drone"),
        (", \"", "grass"),
        ("b B", "bush"),
        ("c C", "carrot"),
        ("t T", "tree"),
        (".", "soil"),
    ];

    private static (char Glyph, string Colour) Glyph(in TileView tile) => tile.Entity switch
    {
        Entity.Grass => tile.Ripe ? ('"', "#7cff5a") : (',', "#2e7d32"),
        Entity.Bush => tile.Ripe ? ('B', "#61c261") : ('b', "#2e6b2e"),
        Entity.Tree => tile.Ripe ? ('T', "#43a047") : ('t', "#1b5e20"),
        Entity.Carrot => tile.Ripe ? ('C', "#ff9800") : ('c', "#8a5a2b"),
        Entity.Pumpkin => tile.Ripe ? ('O', "#ff7043") : ('o', "#8a5a2b"),
        Entity.Sunflower => tile.Ripe ? ('S', "#ffd54f") : ('s', "#8a7a2b"),
        Entity.Cactus => tile.Ripe ? ('X', "#9ccc65") : ('x', "#33691e"),
        Entity.Hedge => ('#', "#1b5e20"),
        Entity.Treasure => ('$', "#ffd700"),
        Entity.Apple => ('a', "#e53935"),
        _ => tile.Ground is Ground.Soil ? ('.', "#6b5136") : (' ', "#101a10"),
    };

    private static string Background(in TileView tile)
    {
        var water = tile.WaterFraction;

        if (water > 0.5)
        {
            return WetBackground;
        }

        if (water > 0.05)
        {
            return DampBackground;
        }

        return tile.Ground is Ground.Soil ? SoilBackground : GrassBackground;
    }
}

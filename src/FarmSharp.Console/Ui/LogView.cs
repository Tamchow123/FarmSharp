using FarmSharp.Engine.Logging;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace FarmSharp.Console.Ui;

/// <summary>The log strip along the bottom.</summary>
internal static class LogView
{
    /// <summary>Builds the log panel.</summary>
    /// <param name="log">Where the lines come from.</param>
    /// <param name="lines">How many to show.</param>
    /// <param name="theme">Glyphs and colours.</param>
    internal static IRenderable Build(GameLog log, int lines, Theme theme)
    {
        var entries = log.Tail(lines);

        var text = entries.Length == 0
            ? "[grey54]nothing logged yet[/]"
            : string.Join(
                Environment.NewLine,
                entries.Select(static entry => $"[{Colour(entry.Level)}]{Markup.Escape(entry.Text)}[/]"));

        return new Panel(new Markup(text))
            .Header("Log")
            .Border(theme.Border)
            .BorderColor(Color.Grey35)
            .Expand();
    }

    private static string Colour(LogLevel level) => level switch
    {
        LogLevel.Error => "red",
        LogLevel.Warning => "yellow",
        LogLevel.Success => "lime",
        LogLevel.Script => "aqua",
        _ => "grey70",
    };
}

using FarmSharp.Engine;
using FarmSharp.Engine.Concepts;
using FarmSharp.Engine.Techs;
using FarmSharp.Sdk;
using Spectre.Console;

namespace FarmSharp.Console.Ui;

/// <summary>
/// Help and the index of concept cards you have earned. Both produce plain lines of markup rather
/// than a finished panel, so the host can show a window of them and scroll - a card is longer than
/// most terminals are tall.
/// </summary>
internal static class HelpView
{
    /// <summary>The cards the player has bought, in shop order.</summary>
    /// <param name="game">The game.</param>
    internal static IReadOnlyList<Tech> UnlockedCards(Game game)
    {
        ArgumentNullException.ThrowIfNull(game);
        var snapshot = game.Snapshot;

        return [.. game.Concepts.Available.Where(tech => game.FreePlay || snapshot.Level(tech) > 0)];
    }

    /// <summary>
    /// The help page: the card index first, because that is the part you steer, then the reference.
    /// </summary>
    /// <param name="game">The game.</param>
    /// <param name="selected">Which card is highlighted.</param>
    internal static IReadOnlyList<string> Lines(Game game, int selected)
    {
        ArgumentNullException.ThrowIfNull(game);

        var lines = new List<string>
        {
            "[bold underline white]Concept cards[/]  [grey54]up and down to choose, Enter to open[/]",
            string.Empty,
        };

        var cards = UnlockedCards(game);

        if (cards.Count == 0)
        {
            lines.Add("[grey54]  buy an unlock to earn your first card[/]");
        }
        else
        {
            for (var i = 0; i < cards.Count; i++)
            {
                var marker = i == selected ? ">" : " ";
                var colour = i == selected ? "bold white" : "grey70";
                lines.Add($"[{colour}]{marker} {Markup.Escape(TechCatalogue.DisplayName(cards[i]))}[/]");
            }
        }

        lines.AddRange(
        [
            string.Empty,
            "[bold underline white]How this works[/]",
            string.Empty,
            $"  Your drone runs the C# in [aqua]{Markup.Escape(game.Paths.Scripts)}[/].",
            "  Edit [aqua]Main.cs[/] and save it; the game recompiles and reruns it.",
            "  Every action costs time. The farm keeps growing while the drone works.",
            "  Harvesting pays items. Items buy unlocks. Unlocks give you more C# and more farm.",
            string.Empty,
            "[bold underline white]Keys[/]",
            string.Empty,
            "  [bold]R[/] run or restart       [bold]X[/] stop the script",
            "  [bold]A[/] auto-restart on save [bold]U[/] unlock shop",
            "  [bold]+[/] / [bold]-[/] change pace      [bold]T[/] turbo",
            "  [bold]S[/] save                 [bold]L[/] load",
            "  [bold]N[/] new farm, same unlocks",
            "  [bold]Q[/] quit, saving first   [bold]Esc[/] close this",
            string.Empty,
            "[bold underline white]If nothing happens when you save[/]",
            string.Empty,
            "  Check the log for a gate message or a compiler error, and press [bold]R[/].",
            "  If auto-restart is off, saving only compiles.",
            "  Some editors write the file twice; the game waits and takes the last one.",
            string.Empty,
            "  Reference: [aqua]docs/API.md[/], [aqua]docs/UNLOCKS.md[/], [aqua]player/README.md[/]",
        ]);

        return lines;
    }

    /// <summary>A concept card, rendered to lines of markup and reflowed to the width on offer.</summary>
    /// <param name="card">The card to show.</param>
    /// <param name="theme">Glyphs and colours.</param>
    /// <param name="width">How many columns the text may use.</param>
    internal static IReadOnlyList<string> CardLines(ConceptCard card, Theme theme, int width)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(theme);

        return [.. MarkdownView.Render(card.Body, theme.Ascii, width).Split(Environment.NewLine)];
    }
}

using FarmSharp.Engine;
using FarmSharp.Engine.Concepts;
using FarmSharp.Engine.Techs;
using FarmSharp.Sdk;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace FarmSharp.Console.Ui;

/// <summary>Help, and the index of concept cards you have unlocked.</summary>
internal static class HelpView
{
    /// <summary>The cards the player has bought, in shop order.</summary>
    /// <param name="game">The game.</param>
    internal static IReadOnlyList<Tech> UnlockedCards(Game game)
    {
        ArgumentNullException.ThrowIfNull(game);
        var snapshot = game.Snapshot;

        return
        [
            .. game.Concepts.Available.Where(tech => game.FreePlay || snapshot.Level(tech) > 0),
        ];
    }

    /// <summary>Builds the help panel.</summary>
    /// <param name="game">The game.</param>
    /// <param name="selected">Which card is highlighted.</param>
    /// <param name="theme">Glyphs and colours.</param>
    internal static IRenderable Build(Game game, int selected, Theme theme)
    {
        var help = string.Join(
            Environment.NewLine,
            "[bold underline white]How this works[/]",
            string.Empty,
            $"  Your drone runs the C# in [aqua]{Markup.Escape(game.Paths.Scripts)}[/].",
            "  Edit [aqua]Main.cs[/] in your editor and save it; the game recompiles and reruns it.",
            "  Every action costs time. The farm keeps growing while the drone works.",
            "  Harvesting pays items. Items buy unlocks. Unlocks give you more C# and more farm.",
            string.Empty,
            "[bold underline white]Keys[/]",
            string.Empty,
            "  [bold]R[/] run or restart      [bold]X[/] stop the script",
            "  [bold]A[/] auto-restart on save [bold]U[/] unlock shop",
            "  [bold]+[/] / [bold]-[/] change pace     [bold]T[/] turbo",
            "  [bold]S[/] save                [bold]L[/] load",
            "  [bold]N[/] new farm, same unlocks",
            "  [bold]Q[/] quit, saving first  [bold]Esc[/] close this",
            string.Empty,
            "[bold underline white]If nothing happens when you save[/]",
            string.Empty,
            "  Check the log for a gate message or a compiler error, and press [bold]R[/].",
            "  Some editors write the file twice; the game waits a moment and takes the last one.",
            string.Empty,
            "  Reference: [aqua]docs/API.md[/], [aqua]docs/UNLOCKS.md[/], [aqua]player/README.md[/]");

        var cards = UnlockedCards(game);
        var index = new List<string>
        {
            "[bold underline white]Concept cards[/]",
            string.Empty,
        };

        if (cards.Count == 0)
        {
            index.Add("[grey54]buy an unlock to earn your first card[/]");
        }
        else
        {
            for (var i = 0; i < cards.Count; i++)
            {
                var marker = i == selected ? ">" : " ";
                var colour = i == selected ? "bold white" : "grey70";
                index.Add($"[{colour}]{marker} {Markup.Escape(TechCatalogue.DisplayName(cards[i]))}[/]");
            }

            index.Add(string.Empty);
            index.Add("[grey54]arrows move, Enter opens[/]");
        }

        var columns = new Grid();
        columns.AddColumn(new GridColumn());
        columns.AddColumn(new GridColumn().Width(34));
        columns.AddRow(new Markup(help), new Markup(string.Join(Environment.NewLine, index)));

        return new Panel(columns)
            .Header("Help")
            .Border(theme.Border)
            .BorderColor(Color.Aqua)
            .Expand();
    }

    /// <summary>Builds a concept card panel.</summary>
    /// <param name="card">The card to show.</param>
    /// <param name="theme">Glyphs and colours.</param>
    internal static IRenderable Card(ConceptCard card, Theme theme)
    {
        ArgumentNullException.ThrowIfNull(card);

        var body = MarkdownView.Render(card.Body, theme.Ascii);
        var content = string.Join(
            Environment.NewLine,
            body,
            string.Empty,
            "[grey54]Esc or Enter closes this card[/]");

        return new Panel(new Markup(content))
            .Header($"[bold]{Markup.Escape(card.Title)}[/]")
            .Border(theme.Border)
            .BorderColor(Color.Yellow)
            .Expand();
    }
}

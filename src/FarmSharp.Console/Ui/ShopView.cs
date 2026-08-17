using FarmSharp.Engine;
using FarmSharp.Engine.Simulation;
using FarmSharp.Engine.Techs;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace FarmSharp.Console.Ui;

/// <summary>Where the cursor is in the shop, and whether the details box is open.</summary>
internal sealed class ShopState
{
    /// <summary>The highlighted row.</summary>
    internal int Index { get; private set; }

    /// <summary>Whether to show what the highlighted unlock grants.</summary>
    internal bool ShowDetails { get; private set; }

    /// <summary>Moves the cursor, clamped to the list.</summary>
    /// <param name="delta">How far to move.</param>
    /// <param name="count">How many rows there are.</param>
    internal void Move(int delta, int count)
    {
        if (count == 0)
        {
            Index = 0;
            return;
        }

        Index = Math.Clamp(Index + delta, 0, count - 1);
    }

    /// <summary>Opens or closes the details box.</summary>
    internal void ToggleDetails() => ShowDetails = !ShowDetails;

    /// <summary>Keeps the cursor inside the list after it changes shape.</summary>
    /// <param name="count">How many rows there are.</param>
    internal void Clamp(int count) => Index = count == 0 ? 0 : Math.Clamp(Index, 0, count - 1);
}

/// <summary>Draws the unlock shop.</summary>
internal static class ShopView
{
    /// <summary>The unlocks the player can see right now, in tier then price order.</summary>
    /// <param name="game">The game.</param>
    internal static IReadOnlyList<TechDefinition> Visible(Game game)
    {
        ArgumentNullException.ThrowIfNull(game);
        var snapshot = game.Snapshot;

        return
        [
            .. TechCatalogue.All
                .Where(game.IsVisible)
                .Where(d => snapshot.Level(d.Tech) < d.MaxLevel || d.Repeatable),
        ];
    }

    /// <summary>Builds the shop panel, showing only as many offers as there is room for.</summary>
    /// <param name="game">The game.</param>
    /// <param name="state">Where the cursor is.</param>
    /// <param name="theme">Glyphs and colours.</param>
    /// <param name="availableLines">How many lines the panel may occupy, borders included.</param>
    internal static IRenderable Build(Game game, ShopState state, Theme theme, int availableLines)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(state);

        var snapshot = game.Snapshot;
        var offers = Visible(game);
        state.Clamp(offers.Count);

        // Two lines an offer, plus a tier heading here and there, plus the footer and the borders.
        var budget = Math.Max(6, availableLines - (state.ShowDetails ? 12 : 4));
        var window = Math.Clamp(budget / 2, 2, Math.Max(2, offers.Count));
        var first = Math.Clamp(state.Index - (window / 2), 0, Math.Max(0, offers.Count - window));

        var rows = new List<IRenderable>();
        var tier = -1;

        if (first > 0)
        {
            rows.Add(new Markup($"[grey42]... {first} more above[/]"));
        }

        for (var i = first; i < Math.Min(offers.Count, first + window); i++)
        {
            var definition = offers[i];

            if (definition.Tier != tier)
            {
                tier = definition.Tier;
                rows.Add(new Markup($"[grey42]tier {tier}[/]"));
            }

            rows.Add(new Markup(Row(game, snapshot, definition, selected: i == state.Index)));
        }

        if (offers.Count == 0)
        {
            rows.Add(new Markup("[grey54]nothing available yet[/]"));
        }
        else if (first + window < offers.Count)
        {
            rows.Add(new Markup($"[grey42]... {offers.Count - first - window} more below[/]"));
        }

        rows.Add(new Markup(
            state.ShowDetails
                ? "[grey54]arrows move  Enter buys  ? hides details  Esc closes[/]"
                : "[grey54]arrows move  Enter buys  ? shows details  Esc closes[/]"));

        if (state.ShowDetails && offers.Count > 0)
        {
            rows.Add(Details(offers[state.Index], theme));
        }

        return new Panel(new Rows(rows))
            .Header("Shop")
            .Border(theme.Border)
            .BorderColor(Color.Aqua)
            .Expand();
    }

    private static string Row(Game game, WorldSnapshot snapshot, TechDefinition definition, bool selected)
    {
        var level = snapshot.Level(definition.Tech);
        var maxed = level >= definition.MaxLevel;
        var cost = game.NextCost(definition);
        var affordable = !maxed && cost.All(line => snapshot.Count(line.Item) >= line.Amount);

        var marker = selected ? ">" : " ";
        var name = definition.Repeatable && level > 0
            ? $"{definition.Name} [grey54]lvl {level}[/]"
            : definition.Name;

        if (maxed)
        {
            return $"[grey37]{marker} {name}  (maxed out)[/]";
        }

        var nameColour = selected ? "bold white" : affordable ? "white" : "grey46";
        var price = affordable
            ? SidePanels.FormatCost(cost, snapshot)
            : $"[grey46]{Shortfall(cost, snapshot)}[/]";

        return $"[{nameColour}]{marker} {name}[/]{Environment.NewLine}    {price}";
    }

    private static string Shortfall(IReadOnlyList<Engine.State.ItemAmount> cost, WorldSnapshot snapshot)
    {
        var missing = cost
            .Select(line => (line.Item, Short: line.Amount - snapshot.Count(line.Item)))
            .Where(static entry => entry.Short > 0)
            .Select(static entry => $"{entry.Short:N0} more {entry.Item}");

        return "need " + string.Join(", ", missing);
    }

    private static IRenderable Details(TechDefinition definition, Theme theme)
    {
        var lines = new List<string> { $"[italic grey70]{Markup.Escape(definition.Summary)}[/]" };

        if (definition.GameGrants.Count > 0)
        {
            lines.Add(string.Empty);
            lines.Add("[bold]On the farm[/]");
            lines.AddRange(definition.GameGrants.Select(g => $"  - {Markup.Escape(g)}"));
        }

        if (definition.LanguageGrants.Count > 0)
        {
            lines.Add(string.Empty);
            lines.Add("[bold]In C#[/]");
            lines.AddRange(definition.LanguageGrants.Select(g => $"  - {Markup.Escape(g)}"));
        }

        return new Panel(new Markup(string.Join(Environment.NewLine, lines)))
            .Header(definition.Name)
            .Border(theme.Border)
            .BorderColor(Color.Grey35)
            .Expand();
    }
}

using FarmSharp.Engine.State;
using FarmSharp.Sdk;

namespace FarmSharp.Engine.Techs;

/// <summary>
/// One entry in the unlock tree, entirely as data. Adding an unlock means adding one of these
/// (plus a concept card, gate entries and whatever the simulation needs) - never surgery on the
/// shop, the gate or the save format.
/// </summary>
public sealed record TechDefinition
{
    /// <summary>Which unlock this describes.</summary>
    public required Tech Tech { get; init; }

    /// <summary>Which rung of the ladder it sits on.</summary>
    public required int Tier { get; init; }

    /// <summary>Its name in the shop.</summary>
    public required string Name { get; init; }

    /// <summary>One line, shown under the name.</summary>
    public required string Summary { get; init; }

    /// <summary>The price of the first level.</summary>
    public IReadOnlyList<ItemAmount> BaseCost { get; init; } = [];

    /// <summary>How much dearer each further level is. Ignored when <see cref="MaxLevel"/> is one.</summary>
    public double CostGrowth { get; init; } = 1.0;

    /// <summary>How many times it can be bought.</summary>
    public int MaxLevel { get; init; } = 1;

    /// <summary>Unlocks that must be owned before this one appears in the shop.</summary>
    public IReadOnlyList<Tech> Requires { get; init; } = [];

    /// <summary>What it gives you on the farm.</summary>
    public IReadOnlyList<string> GameGrants { get; init; } = [];

    /// <summary>What it gives you in the language.</summary>
    public IReadOnlyList<string> LanguageGrants { get; init; } = [];

    /// <summary>The concept card to show when it is bought, relative to <c>docs/</c>.</summary>
    public string? ConceptCard { get; init; }

    /// <summary>Whether it can be bought more than once.</summary>
    public bool Repeatable => MaxLevel > 1;

    /// <summary>
    /// What the next level costs, given how many you already own. Empty when it cannot be bought
    /// again.
    /// </summary>
    /// <param name="currentLevel">Levels already owned.</param>
    public IReadOnlyList<ItemAmount> CostAt(int currentLevel)
    {
        if (currentLevel >= MaxLevel)
        {
            return [];
        }

        if (currentLevel == 0 || CostGrowth == 1.0)
        {
            return BaseCost;
        }

        var factor = Math.Pow(CostGrowth, currentLevel);
        var scaled = new ItemAmount[BaseCost.Count];
        for (var i = 0; i < BaseCost.Count; i++)
        {
            var line = BaseCost[i];
            scaled[i] = line with { Amount = Math.Max(1, (int)Math.Round(line.Amount * factor, MidpointRounding.AwayFromZero)) };
        }

        return scaled;
    }
}

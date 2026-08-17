using FarmSharp.Sdk;

namespace FarmSharp.Engine.Techs;

/// <summary>Buying unlocks, from the shop panel or - once Automation is owned - from a script.</summary>
public interface ITechShop
{
    /// <summary>Buys the next level of an unlock.</summary>
    /// <param name="tech">What to buy.</param>
    /// <returns><see langword="true"/> if it was bought.</returns>
    bool Buy(Tech tech);

    /// <summary>Whether an unlock is for sale, unblocked and affordable.</summary>
    /// <param name="tech">What to price.</param>
    bool CanBuy(Tech tech);

    /// <summary>What the next level of an unlock costs, or empty when it cannot be bought.</summary>
    /// <param name="tech">What to price.</param>
    IReadOnlyDictionary<Item, int> CostOf(Tech tech);

    /// <summary>How many levels of an unlock are owned.</summary>
    /// <param name="tech">What to look up.</param>
    int LevelOf(Tech tech);
}

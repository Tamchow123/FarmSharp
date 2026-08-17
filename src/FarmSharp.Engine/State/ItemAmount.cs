using FarmSharp.Sdk;

namespace FarmSharp.Engine.State;

/// <summary>So many of one item: one line of a price.</summary>
/// <param name="Item">Which item.</param>
/// <param name="Amount">How many.</param>
public readonly record struct ItemAmount(Item Item, int Amount);

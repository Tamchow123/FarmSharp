using FarmSharp.Sdk;

namespace FarmSharp.Engine.State;

/// <summary>What you are carrying. Written only by the simulation thread.</summary>
public sealed class Inventory
{
    private static readonly Item[] AllItems = Enum.GetValues<Item>();

    private readonly int[] _counts = new int[AllItems.Length];

    /// <summary>Every item the game knows about.</summary>
    public static ReadOnlySpan<Item> Items => AllItems;

    /// <summary>How many of an item you are holding.</summary>
    /// <param name="item">The item to look up.</param>
    public int this[Item item]
    {
        get => _counts[(int)item];
        set => _counts[(int)item] = Math.Max(0, value);
    }

    /// <summary>Adds to a stack, never dropping below zero.</summary>
    /// <param name="item">The item to change.</param>
    /// <param name="amount">How many to add; may be negative.</param>
    public void Add(Item item, int amount) => this[item] = _counts[(int)item] + amount;

    /// <summary>Whether every entry in a cost can be paid.</summary>
    /// <param name="cost">What is being charged.</param>
    public bool CanAfford(IReadOnlyList<ItemAmount> cost)
    {
        ArgumentNullException.ThrowIfNull(cost);
        for (var i = 0; i < cost.Count; i++)
        {
            if (this[cost[i].Item] < cost[i].Amount)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Pays a cost, all or nothing.</summary>
    /// <param name="cost">What is being charged.</param>
    /// <returns><see langword="true"/> if it was paid.</returns>
    public bool TrySpend(IReadOnlyList<ItemAmount> cost)
    {
        if (!CanAfford(cost))
        {
            return false;
        }

        for (var i = 0; i < cost.Count; i++)
        {
            Add(cost[i].Item, -cost[i].Amount);
        }

        return true;
    }

    /// <summary>A copy of the counts, indexed by <c>(int)</c><see cref="Item"/>.</summary>
    public int[] ToArray() => (int[])_counts.Clone();

    /// <summary>Replaces every count.</summary>
    /// <param name="counts">Counts indexed by <c>(int)</c><see cref="Item"/>; extra entries are ignored.</param>
    public void Restore(IReadOnlyDictionary<Item, int> counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        Array.Clear(_counts);
        foreach (var (item, amount) in counts)
        {
            this[item] = amount;
        }
    }

    /// <summary>Everything you hold at least one of.</summary>
    public Dictionary<Item, int> NonEmpty()
    {
        var result = new Dictionary<Item, int>();
        foreach (var item in AllItems)
        {
            if (_counts[(int)item] > 0)
            {
                result[item] = _counts[(int)item];
            }
        }

        return result;
    }
}

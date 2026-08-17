using FarmSharp.Sdk;
using Microsoft.CodeAnalysis;

namespace FarmSharp.Engine.Gating;

/// <summary>
/// Which unlock each member of <see cref="Farm"/> belongs to. The SDK ships as one assembly so that
/// IntelliSense shows the whole game, and this map is what stops you calling the parts you have not
/// bought yet.
/// </summary>
/// <remarks>
/// A member mapped to an empty list is always available. A member mapped to several unlocks needs
/// any one of them.
/// </remarks>
public static class FarmMemberTechMap
{
    private static readonly Dictionary<string, Tech[]> Map = new(StringComparer.Ordinal)
    {
        // Tier 0: yours from the start.
        ["Harvest"] = [],
        ["Move"] = [],
        ["Log"] = [],
        ["DoAFlip"] = [],

        // Senses.
        ["X"] = [Tech.Senses],
        ["Y"] = [Tech.Senses],
        ["WorldSize"] = [Tech.Senses],
        ["CanHarvest"] = [Tech.Senses],
        ["EntityHere"] = [Tech.Senses],
        ["GroundHere"] = [Tech.Senses],
        ["ItemCount"] = [Tech.Senses],

        // Farming.
        ["Till"] = [Tech.Carrots],
        ["Plant"] = [Tech.Carrots, Tech.Woodcutting, Tech.Pumpkins, Tech.Sunflowers, Tech.Cactus, Tech.Trees],
        ["Water"] = [Tech.Watering],
        ["WaterHere"] = [Tech.Watering],

        // Debug & timing.
        ["Ticks"] = [Tech.DebugAndTiming],
        ["ClearLog"] = [Tech.DebugAndTiming],

        // Measure & swap.
        ["Measure"] = [Tech.Sunflowers, Tech.Cactus],
        ["Swap"] = [Tech.Cactus],

        // Automation.
        ["Unlock"] = [Tech.Automation],
        ["CanUnlock"] = [Tech.Automation],
        ["CostOf"] = [Tech.Automation],
        ["LevelOf"] = [Tech.Automation],

        // The rest.
        ["Survey"] = [Tech.Survey],
        ["UseItem"] = [Tech.Mazes, Tech.Dinosaurs, Tech.Fertiliser],
        ["Companion"] = [Tech.Polyculture],
        ["Spawn"] = [Tech.DroneBay],
        ["MaxDrones"] = [Tech.DroneBay],
    };

    /// <summary>Every member name the map knows about, for tests.</summary>
    public static IReadOnlyCollection<string> KnownMembers => Map.Keys;

    /// <summary>
    /// The unlocks that would allow a member, by name. Used by the documentation generator, which
    /// works from reflection rather than from a compilation.
    /// </summary>
    /// <param name="name">The member's name.</param>
    public static IReadOnlyList<Tech> RequiredByName(string name) => Map.GetValueOrDefault(name, []);

    /// <summary>
    /// The unlocks that would allow a call to a <see cref="Farm"/> member. Empty means it is always
    /// allowed; more than one means any of them will do.
    /// </summary>
    /// <param name="symbol">The resolved member.</param>
    public static IReadOnlyList<Tech> Required(ISymbol symbol)
    {
        ArgumentNullException.ThrowIfNull(symbol);

        // Wait is two different things: Wait(int) is Debug & Timing, Wait(DroneHandle) is the
        // Drone Bay.
        if (symbol is IMethodSymbol { Name: "Wait" } wait)
        {
            return wait.Parameters.Length == 1 && wait.Parameters[0].Type.Name == nameof(DroneHandle)
                ? [Tech.DroneBay]
                : [Tech.DebugAndTiming];
        }

        return Map.TryGetValue(symbol.Name, out var techs) ? techs : [];
    }

    /// <summary>Whether a symbol is a member of <see cref="Farm"/>.</summary>
    /// <param name="symbol">The resolved symbol.</param>
    public static bool IsFarmMember(ISymbol? symbol) =>
        symbol?.ContainingType is { Name: "Farm" } type
        && type.ContainingNamespace?.ToDisplayString() == "FarmSharp.Sdk";
}

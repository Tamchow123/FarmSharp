using FarmSharp.Engine.State;
using FarmSharp.Sdk;

namespace FarmSharp.Engine.Techs;

/// <summary>
/// Every unlock the game can currently sell. Later tiers exist in <see cref="Tech"/> and in the
/// gate so that the game can name them ("that needs the Cactus unlock"), but they are not listed
/// here until the simulation can actually deliver them.
/// </summary>
public static class TechCatalogue
{
    private static readonly TechDefinition[] Definitions =
    [
        // ---- tier 1: the language basics, and making the farm bigger and faster --------------
        new()
        {
            Tech = Tech.Loops,
            Tier = 1,
            Name = "Loops",
            Summary = "Do it again, and again, without writing it again.",
            BaseCost = [new(Item.Hay, 10)],
            LanguageGrants = ["while", "for", "do", "break", "continue"],
            ConceptCard = "concepts/loops.md",
        },
        new()
        {
            Tech = Tech.VariablesAndOperators,
            Tier = 1,
            Name = "Variables & Operators",
            Summary = "Remember things, count things, do sums.",
            BaseCost = [new(Item.Hay, 15)],
            LanguageGrants =
            [
                "int, bool, string, double, var",
                "arithmetic including %, ++ and +=",
                "comparisons",
                "string interpolation",
            ],
            ConceptCard = "concepts/variables-and-operators.md",
        },
        new()
        {
            Tech = Tech.Senses,
            Tier = 1,
            Name = "Senses",
            Summary = "The drone learns to look before it leaps.",
            BaseCost = [new(Item.Hay, 25)],
            GameGrants = ["X, Y and WorldSize", "CanHarvest()", "EntityHere and GroundHere", "ItemCount(item)"],
            ConceptCard = "concepts/senses.md",
        },
        new()
        {
            Tech = Tech.Conditionals,
            Tier = 1,
            Name = "Conditionals",
            Summary = "Decide what to do rather than always doing the same thing.",
            BaseCost = [new(Item.Hay, 25)],
            LanguageGrants = ["if and else", "&&, || and !", "the ?: conditional operator"],
            ConceptCard = "concepts/conditionals.md",
        },
        new()
        {
            Tech = Tech.Speed,
            Tier = 1,
            Name = "Speed",
            Summary = "Every action takes about 15% less time. Buy it again and again.",
            BaseCost = [new(Item.Hay, 20)],
            CostGrowth = 1.7,
            // Ten levels takes the slowest action to one tick, which is the floor: the drone can
            // only finish one action per tick because your script has to run in between.
            MaxLevel = 10,
            GameGrants = ["-15% action time per level, compounding, down to one tick per action"],
            ConceptCard = "concepts/speed.md",
        },
        new()
        {
            Tech = Tech.Expand,
            Tier = 1,
            Name = "Expand",
            Summary = "One more row and one more column of farm. Buy it again and again.",
            BaseCost = [new(Item.Hay, 30)],
            CostGrowth = 1.8,
            MaxLevel = 9,
            GameGrants = ["+1 to the width and height of the farm, up to 12"],
            ConceptCard = "concepts/expand.md",
        },

        // ---- tier 2: soil, wood, water, and the shapes to organise them ----------------------
        new()
        {
            Tech = Tech.Carrots,
            Tier = 2,
            Name = "Carrots",
            Summary = "Break ground and grow something worth more than hay.",
            BaseCost = [new(Item.Hay, 50)],
            GameGrants = ["Till() to turn grassland into soil and back", "Plant(Crop.Carrot)"],
            ConceptCard = "concepts/carrots.md",
        },
        new()
        {
            Tech = Tech.Woodcutting,
            Tier = 2,
            Name = "Woodcutting",
            Summary = "Bushes on grassland, and the wood they leave behind.",
            BaseCost = [new(Item.Hay, 40), new(Item.Carrot, 10)],
            Requires = [Tech.Carrots],
            GameGrants = ["Plant(Crop.Bush), which yields wood"],
            ConceptCard = "concepts/woodcutting.md",
        },
        new()
        {
            Tech = Tech.Methods,
            Tier = 2,
            Name = "Methods",
            Summary = "Name a piece of work once and call it everywhere.",
            BaseCost = [new(Item.Hay, 40), new(Item.Wood, 10)],
            Requires = [Tech.Woodcutting],
            LanguageGrants = ["methods and local functions", "parameters and return values", "recursion"],
            ConceptCard = "concepts/methods.md",
        },
        new()
        {
            Tech = Tech.Collections,
            Tier = 2,
            Name = "Arrays, Lists & foreach",
            Summary = "Hold many things at once and walk over them.",
            BaseCost = [new(Item.Wood, 30), new(Item.Carrot, 30)],
            Requires = [Tech.Woodcutting],
            LanguageGrants = ["T[] and List<T>", "foreach", "indexing, Count and Length", "collection expressions"],
            ConceptCard = "concepts/collections.md",
        },
        new()
        {
            Tech = Tech.Watering,
            Tier = 2,
            Name = "Watering",
            Summary = "Wet crops grow up to twice as fast. Water trickles in by itself.",
            BaseCost = [new(Item.Carrot, 60), new(Item.Wood, 20)],
            Requires = [Tech.Woodcutting],
            GameGrants = ["Water() and WaterHere", "water income of one unit every ten ticks"],
            ConceptCard = "concepts/watering.md",
        },
        new()
        {
            Tech = Tech.WaterTank,
            Tier = 2,
            Name = "Water Tank",
            Summary = "A bigger tank fills faster. Buy it again and again.",
            BaseCost = [new(Item.Carrot, 40), new(Item.Wood, 20)],
            CostGrowth = 1.6,
            MaxLevel = 10,
            Requires = [Tech.Watering],
            GameGrants = ["+1 water per income tick, per level"],
            ConceptCard = "concepts/water-tank.md",
        },
    ];

    private static readonly Dictionary<Tech, TechDefinition> ByTech =
        Definitions.ToDictionary(static d => d.Tech);

    /// <summary>Every unlock that can be bought today, in tier then price order.</summary>
    public static IReadOnlyList<TechDefinition> All { get; } =
        [.. Definitions.OrderBy(static d => d.Tier).ThenBy(static d => d.Name, StringComparer.Ordinal)];

    /// <summary>Looks up an unlock, or <see langword="null"/> if it is not for sale yet.</summary>
    /// <param name="tech">The unlock wanted.</param>
    public static TechDefinition? Find(Tech tech) => ByTech.GetValueOrDefault(tech);

    /// <summary>Looks up an unlock and complains if it does not exist.</summary>
    /// <param name="tech">The unlock wanted.</param>
    public static TechDefinition Require(Tech tech) =>
        Find(tech) ?? throw new KeyNotFoundException($"No definition for {tech}.");

    /// <summary>A readable name for any unlock, even ones that are not for sale yet.</summary>
    /// <param name="tech">The unlock to name.</param>
    public static string DisplayName(Tech tech) => Find(tech)?.Name ?? PrettyName(tech);

    private static string PrettyName(Tech tech) => tech switch
    {
        Tech.VariablesAndOperators => "Variables & Operators",
        Tech.KeyedCollections => "Dictionaries, Sets, Queues & Stacks",
        Tech.Collections => "Arrays, Lists & foreach",
        Tech.PatternsAndTuples => "Tuples, Switch & Patterns",
        Tech.Types => "Classes, Records & Structs",
        Tech.Interfaces => "Interfaces & Polymorphism",
        Tech.FilesAndNamespaces => "Files & Namespaces",
        Tech.LambdasAndLinq => "Lambdas & LINQ",
        Tech.ModernCSharp => "Nullable & Modern C#",
        Tech.DebugAndTiming => "Debug & Timing",
        Tech.DroneBay => "Async, Concurrency & Drone Bay",
        Tech.WaterTank => "Water Tank",
        _ => tech.ToString(),
    };
}

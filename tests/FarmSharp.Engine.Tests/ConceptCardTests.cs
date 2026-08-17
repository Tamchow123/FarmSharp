using FarmSharp.Engine.Scripting;
using FarmSharp.Engine.Techs;
using FarmSharp.Sdk;
using Xunit;

namespace FarmSharp.Engine.Tests;

/// <summary>
/// A concept card that shows code the game would then refuse to run is worse than no card. Every
/// worked example is compiled against exactly the unlocks its reader owns.
/// </summary>
public class ConceptCardTests
{
    private static readonly Tech[] Tier1 =
        [Tech.Loops, Tech.VariablesAndOperators, Tech.Senses, Tech.Conditionals];

    private static readonly Dictionary<Tech, Tech[]> OwnedWhenShown = new()
    {
        [Tech.Loops] = [Tech.Loops],
        [Tech.VariablesAndOperators] = [Tech.Loops, Tech.VariablesAndOperators],
        [Tech.Senses] = [Tech.Loops, Tech.VariablesAndOperators, Tech.Senses],
        [Tech.Conditionals] = Tier1,
        [Tech.Speed] = [.. Tier1, Tech.Speed],
        [Tech.Expand] = [.. Tier1, Tech.Expand],
        [Tech.Carrots] = [.. Tier1, Tech.Carrots],
        [Tech.Woodcutting] = [.. Tier1, Tech.Carrots, Tech.Woodcutting],
        [Tech.Methods] = [.. Tier1, Tech.Carrots, Tech.Woodcutting, Tech.Methods],
        [Tech.Collections] = [.. Tier1, Tech.Carrots, Tech.Woodcutting, Tech.Methods, Tech.Collections],
        [Tech.Watering] =
            [.. Tier1, Tech.Carrots, Tech.Woodcutting, Tech.Methods, Tech.Collections, Tech.Watering],
        [Tech.WaterTank] =
        [
            .. Tier1, Tech.Carrots, Tech.Woodcutting, Tech.Methods, Tech.Collections, Tech.Watering,
            Tech.WaterTank,
        ],
    };

    public static TheoryData<Tech> EverySellableUnlock =>
        [.. TechCatalogue.All.Select(static definition => definition.Tech)];

    [Theory]
    [MemberData(nameof(EverySellableUnlock))]
    public void A_card_has_every_section_it_is_supposed_to(Tech tech)
    {
        var text = Read(tech);

        Assert.StartsWith("# ", text, StringComparison.Ordinal);

        foreach (var heading in (string[])["## The shape of it", "## On the farm", "## The usual trip-up", "## Try this", "## Read more"])
        {
            Assert.Contains(heading, text, StringComparison.Ordinal);
        }

        Assert.Contains("learn.microsoft.com", text, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(EverySellableUnlock))]
    public void The_worked_example_compiles_with_exactly_the_unlocks_its_reader_owns(Tech tech)
    {
        var example = FarmExample(Read(tech));
        Assert.False(string.IsNullOrWhiteSpace(example), $"no 'On the farm' example in the {tech} card");

        var techs = new TechState();
        foreach (var granted in OwnedWhenShown[tech])
        {
            techs.Grant(granted);
        }

        var outcome = new ScriptCompiler().Compile(
            [new ScriptFile("Main.cs", "Main.cs", example)],
            techs);

        Assert.True(
            outcome.Gate.Count == 0,
            $"the {tech} card uses something its reader has not bought: "
            + string.Join(" | ", outcome.Gate.Select(static d => d.ToString())));

        Assert.True(
            outcome.Errors.Count == 0,
            $"the {tech} card does not compile: {string.Join(" | ", outcome.Errors)}");
    }

    [Theory]
    [MemberData(nameof(EverySellableUnlock))]
    public void A_card_is_written_in_british_english(Tech tech)
    {
        var text = Read(tech);

        foreach (var americanism in (string[])
                 ["behavior", "initialize", "recognize", "color", "favor", "organize", "analyze", "fertilizer"])
        {
            Assert.DoesNotContain(americanism, text, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// The cards whose worked example is a farming loop. Compiling is not enough: an example that
    /// runs for ever and collects nothing teaches the wrong thing, and only running it finds that
    /// out.
    /// </summary>
    public static TheoryData<Tech, Item> ExamplesThatMustPay =>
        new()
        {
            { Tech.Conditionals, Item.Hay },
            { Tech.Speed, Item.Hay },
            { Tech.Expand, Item.Hay },
            { Tech.Carrots, Item.Carrot },
            { Tech.Woodcutting, Item.Wood },
            { Tech.Methods, Item.Hay },
            { Tech.Collections, Item.Hay },
        };

    [Theory]
    [MemberData(nameof(ExamplesThatMustPay))]
    public void The_worked_example_actually_farms(Tech tech, Item expected)
    {
        using var harness = TestGame.Create(FarmExample(Read(tech)));

        harness.Grant(OwnedWhenShown[tech]);

        var paid = harness.RunUntil(
            () => harness.Game.Snapshot.Count(expected) > 0,
            TimeSpan.FromSeconds(20));

        Assert.True(
            harness.Game.LastCompile?.Success ?? false,
            $"the {tech} card did not compile: {string.Join("; ", harness.Game.LastCompile?.Errors ?? [])}");

        Assert.True(
            paid,
            $"the {tech} card's example ran for {harness.Game.Snapshot.Tick} ticks without collecting any {expected}");
    }

    private static string Read(Tech tech)
    {
        var definition = TechCatalogue.Require(tech);
        var path = Path.Combine(GamePaths.Discover().Docs, definition.ConceptCard!);

        Assert.True(File.Exists(path), $"missing card: docs/{definition.ConceptCard}");
        return File.ReadAllText(path);
    }

    private static string FarmExample(string card)
    {
        var lines = card.Split('\n').Select(static line => line.TrimEnd('\r')).ToArray();

        var section = Array.FindIndex(lines, static line => line.StartsWith("## On the farm", StringComparison.Ordinal));
        if (section < 0)
        {
            return string.Empty;
        }

        var open = Array.FindIndex(lines, section, static line => line.TrimStart().StartsWith("```", StringComparison.Ordinal));
        if (open < 0)
        {
            return string.Empty;
        }

        var close = Array.FindIndex(lines, open + 1, static line => line.TrimStart().StartsWith("```", StringComparison.Ordinal));
        if (close < 0)
        {
            return string.Empty;
        }

        return string.Join('\n', lines[(open + 1)..close]);
    }
}

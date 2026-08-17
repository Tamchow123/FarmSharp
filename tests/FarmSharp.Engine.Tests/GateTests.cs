using FarmSharp.Engine.Scripting;
using FarmSharp.Engine.Techs;
using FarmSharp.Sdk;
using Xunit;

namespace FarmSharp.Engine.Tests;

/// <summary>
/// The accept/reject matrix. For every sample script: with exactly the unlocks it needs, the gate
/// must say nothing at all; with any one of them missing, it must complain and name that unlock.
/// </summary>
public class GateTests
{
    private static readonly string ScriptsRoot =
        Path.Combine(GamePaths.Discover().Root, "tests", "scripts");

    public static TheoryData<string, Tech[]> Accepted =>
        new()
        {
            { "tier0-basics.cs", [] },
            { "tier1-loops.cs", [Tech.Loops] },
            { "tier1-variables.cs", [Tech.Loops, Tech.VariablesAndOperators] },
            { "tier1-senses.cs", [Tech.Loops, Tech.VariablesAndOperators, Tech.Senses] },
            { "tier1-conditionals.cs", [Tech.Loops, Tech.Senses, Tech.Conditionals] },
            {
                "tier2-carrots.cs",
                [Tech.Loops, Tech.VariablesAndOperators, Tech.Senses, Tech.Conditionals, Tech.Carrots]
            },
            {
                "tier2-woodcutting.cs",
                [Tech.Loops, Tech.VariablesAndOperators, Tech.Senses, Tech.Conditionals, Tech.Woodcutting]
            },
            { "tier2-methods.cs", [Tech.Loops, Tech.Senses, Tech.Conditionals, Tech.Methods] },
            {
                "tier2-collections.cs",
                [Tech.Loops, Tech.VariablesAndOperators, Tech.Senses, Tech.Conditionals, Tech.Collections]
            },
            {
                "tier2-watering.cs",
                [Tech.Loops, Tech.VariablesAndOperators, Tech.Senses, Tech.Conditionals, Tech.Watering]
            },
        };

    public static TheoryData<string, Tech> Rejected =>
        new()
        {
            { "reject-linq.cs", Tech.LambdasAndLinq },
            { "reject-types.cs", Tech.Types },
            { "reject-dictionary.cs", Tech.KeyedCollections },
            { "reject-switch.cs", Tech.PatternsAndTuples },
            { "reject-survey.cs", Tech.Survey },
            { "reject-locked-crop.cs", Tech.Pumpkins },
        };

    [Theory]
    [MemberData(nameof(Accepted))]
    public void A_script_passes_with_exactly_the_unlocks_it_needs(string file, Tech[] required)
    {
        var outcome = Compile(file, required);

        Assert.Empty(outcome.Gate);
        Assert.Empty(outcome.Errors);
        Assert.True(outcome.Success, $"{file} should have compiled");
    }

    [Theory]
    [MemberData(nameof(Accepted))]
    public void A_script_names_the_missing_unlock(string file, Tech[] required)
    {
        foreach (var missing in required)
        {
            var granted = required.Where(tech => tech != missing).ToArray();
            var outcome = Compile(file, granted);

            Assert.False(outcome.Success, $"{file} should not compile without {missing}");
            Assert.Contains(outcome.Gate, diagnostic => diagnostic.Tech == missing);
        }
    }

    [Theory]
    [MemberData(nameof(Rejected))]
    public void A_script_beyond_tier_two_names_the_unlock_it_needs(string file, Tech expected)
    {
        var outcome = Compile(file, [.. TechCatalogue.All.Select(static d => d.Tech)]);

        Assert.False(outcome.Success);
        Assert.Contains(outcome.Gate, diagnostic => diagnostic.Tech == expected);
    }

    [Fact]
    public void The_message_names_the_unlock_its_cost_and_where_to_buy_it()
    {
        var outcome = Compile("tier1-loops.cs", []);
        var diagnostic = Assert.Single(outcome.Gate);

        Assert.Equal(Tech.Loops, diagnostic.Tech);
        Assert.Equal("tier1-loops.cs", diagnostic.File);
        Assert.Equal(3, diagnostic.Line);
        Assert.Contains("'while'", diagnostic.Message, StringComparison.Ordinal);
        Assert.Contains("Loops unlock", diagnostic.Message, StringComparison.Ordinal);
        Assert.Contains("10 Hay", diagnostic.Message, StringComparison.Ordinal);
        Assert.Contains("Press U", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Conditionals_and_senses_are_both_named_when_both_are_missing()
    {
        var outcome = Compile("tier1-conditionals.cs", [Tech.Loops]);

        Assert.Contains(outcome.Gate, diagnostic => diagnostic.Tech == Tech.Senses);
        Assert.Contains(outcome.Gate, diagnostic => diagnostic.Tech == Tech.Conditionals);
    }

    [Theory]
    [InlineData("int.TryParse(\"3\", out var parsed);\nLog(parsed);\n")]
    [InlineData("var text = \"3\";\nif (int.TryParse(text, out int number)) { Log(number); }\n")]
    public void An_out_variable_is_not_mistaken_for_pattern_matching(string source)
    {
        // 'out var x' and tuple deconstruction share a syntax kind. Gating that kind rejected code
        // anyone who can call a method is entitled to write, and named an unlock that is not even
        // for sale.
        var techs = new TechState();
        foreach (var tech in (Tech[])[Tech.Loops, Tech.VariablesAndOperators, Tech.Conditionals, Tech.Methods])
        {
            techs.Grant(tech);
        }

        var outcome = new ScriptCompiler().Compile(
            [new ScriptFile("Main.cs", "Main.cs", source)],
            techs);

        Assert.Empty(outcome.Gate);
    }

    [Fact]
    public void Deconstruction_still_needs_the_patterns_unlock()
    {
        var techs = new TechState();
        techs.Grant(Tech.VariablesAndOperators);

        var outcome = new ScriptCompiler().Compile(
            [new ScriptFile("Main.cs", "Main.cs", "var pair = (1, 2);\nvar (a, b) = pair;\nLog(a + b);\n")],
            techs);

        Assert.Contains(outcome.Gate, diagnostic => diagnostic.Tech == Tech.PatternsAndTuples);
    }

    [Fact]
    public void Free_play_lets_anything_through()
    {
        var techs = new TechState { FreePlay = true };
        var outcome = Compile("reject-linq.cs", techs);

        Assert.Empty(outcome.Gate);
    }

    [Fact]
    public void An_unlock_that_is_not_in_the_game_yet_says_so()
    {
        var outcome = Compile("reject-survey.cs", [.. TechCatalogue.All.Select(static d => d.Tech)]);
        var diagnostic = Assert.Single(outcome.Gate, d => d.Tech == Tech.Survey);

        Assert.Contains("later version", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_second_file_needs_the_files_and_namespaces_unlock()
    {
        var techs = new TechState();
        techs.Grant(Tech.Loops);

        var outcome = new ScriptCompiler().Compile(
            [
                new ScriptFile("Main.cs", "Main.cs", "Harvest();"),
                new ScriptFile("Helpers.cs", "Helpers.cs", "// nothing much"),
            ],
            techs);

        var diagnostic = Assert.Single(outcome.Gate);
        Assert.Equal(Tech.FilesAndNamespaces, diagnostic.Tech);
        Assert.Equal("Helpers.cs", diagnostic.File);
    }

    private static CompileOutcome Compile(string file, IEnumerable<Tech> granted)
    {
        var techs = new TechState();
        foreach (var tech in granted)
        {
            techs.Grant(tech);
        }

        return Compile(file, techs);
    }

    private static CompileOutcome Compile(string file, TechState techs)
    {
        var path = Path.Combine(ScriptsRoot, file);
        var source = new ScriptFile(path, file, File.ReadAllText(path));

        return new ScriptCompiler().Compile([source], techs);
    }
}

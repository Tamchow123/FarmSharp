using FarmSharp.Engine.Docs;
using FarmSharp.Engine.Techs;
using Xunit;

namespace FarmSharp.Engine.Tests;

/// <summary>
/// UNLOCKS.md and API.md are generated from the unlock data and the SDK's own XML comments. If this
/// fails, run <c>dotnet run --project src/FarmSharp.Console -- --docs</c>.
/// </summary>
public class DocsTests
{
    private static readonly string Docs = GamePaths.Discover().Docs;

    [Fact]
    public void The_unlock_reference_matches_the_catalogue()
    {
        Assert.Equal(
            Normalise(DocsGenerator.Unlocks()),
            Normalise(File.ReadAllText(Path.Combine(Docs, "UNLOCKS.md"))));
    }

    [Fact]
    public void The_api_reference_matches_the_sdk()
    {
        Assert.Equal(
            Normalise(DocsGenerator.Api()),
            Normalise(File.ReadAllText(Path.Combine(Docs, "API.md"))));
    }

    [Fact]
    public void The_api_reference_covers_every_member_of_Farm()
    {
        var api = DocsGenerator.Api();

        foreach (var name in FarmMemberNames())
        {
            Assert.Contains(name, api, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_unlock_reference_links_to_every_concept_card()
    {
        var unlocks = DocsGenerator.Unlocks();

        foreach (var definition in TechCatalogue.All)
        {
            Assert.Contains($"({definition.ConceptCard})", unlocks, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Every_document_the_brief_asks_for_exists()
    {
        foreach (var file in (string[])
                 ["DESIGN.md", "DECISIONS.md", "ROADMAP.md", "UNLOCKS.md", "API.md", "PROMPTS.md"])
        {
            Assert.True(File.Exists(Path.Combine(Docs, file)), $"docs/{file} is missing");
        }

        var root = GamePaths.Discover().Root;
        foreach (var file in (string[]) ["README.md", "CLAUDE.md"])
        {
            Assert.True(File.Exists(Path.Combine(root, file)), $"{file} is missing");
        }

        Assert.True(File.Exists(Path.Combine(root, "player", "README.md")), "player/README.md is missing");
    }

    private static IEnumerable<string> FarmMemberNames() =>
        typeof(Sdk.Farm)
            .GetMembers(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(static member => member.DeclaringType == typeof(Sdk.Farm))
            .Where(static member => member is not System.Reflection.MethodInfo { IsSpecialName: true })
            .Select(static member => member.Name)
            .Distinct();

    private static string Normalise(string text) =>
        text.ReplaceLineEndings("\n").TrimEnd();
}

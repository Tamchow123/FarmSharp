using System.Text.RegularExpressions;
using Xunit;

namespace FarmSharp.Engine.Tests;

/// <summary>
/// The one architectural rule that must not rot: the engine knows nothing about how it is drawn.
/// </summary>
public partial class ArchitectureTests
{
    private static readonly string Root = GamePaths.Discover().Root;

    [Fact]
    public void The_engine_does_not_reference_the_renderer_or_its_library()
    {
        var referenced = typeof(Game).Assembly
            .GetReferencedAssemblies()
            .Select(static name => name.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain(referenced, static name => name.Contains("Spectre", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(referenced, static name => name.Contains("FarmSharp.Console", StringComparison.Ordinal));
    }

    [Fact]
    public void No_engine_source_file_writes_to_the_console()
    {
        var offenders = new List<string>();

        foreach (var file in SourceFiles(Path.Combine(Root, "src", "FarmSharp.Engine")))
        {
            if (ConsoleUse().IsMatch(WithoutComments(File.ReadAllText(file))))
            {
                offenders.Add(Path.GetRelativePath(Root, file));
            }
        }

        Assert.True(
            offenders.Count == 0,
            $"the engine must not touch System.Console: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void No_sdk_source_file_writes_to_the_console()
    {
        var offenders = new List<string>();

        foreach (var file in SourceFiles(Path.Combine(Root, "src", "FarmSharp.Sdk")))
        {
            if (ConsoleUse().IsMatch(WithoutComments(File.ReadAllText(file))))
            {
                offenders.Add(Path.GetRelativePath(Root, file));
            }
        }

        Assert.True(
            offenders.Count == 0,
            $"the SDK must not touch System.Console: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void The_sdk_has_no_package_dependencies_at_all()
    {
        var project = File.ReadAllText(
            Path.Combine(Root, "src", "FarmSharp.Sdk", "FarmSharp.Sdk.csproj"));

        Assert.DoesNotContain("PackageReference", project, StringComparison.Ordinal);
        Assert.DoesNotContain("ProjectReference", project, StringComparison.Ordinal);
    }

    [Fact]
    public void The_players_global_usings_match_the_ones_the_game_injects()
    {
        var players = File.ReadAllLines(Path.Combine(Root, "player", "GlobalUsings.cs"))
            .Select(static line => line.Trim())
            .Where(static line => line.StartsWith("global using", StringComparison.Ordinal))
            .OrderBy(static line => line, StringComparer.Ordinal);

        var injected = Scripting.ScriptCompiler.InjectedGlobalUsings
            .Split('\n')
            .Select(static line => line.Trim())
            .Where(static line => line.StartsWith("global using", StringComparison.Ordinal))
            .OrderBy(static line => line, StringComparer.Ordinal);

        Assert.Equal(injected, players);
    }

    /// <summary>
    /// Comments are allowed to mention the console - the doc comment on <c>Log</c> compares it to
    /// <c>Console.WriteLine</c> on purpose. Only real code counts.
    /// </summary>
    private static string WithoutComments(string source) =>
        string.Join(
            '\n',
            source.Split('\n').Where(static line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));

    private static IEnumerable<string> SourceFiles(string directory) =>
        Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
            .Where(static path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(static path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    [GeneratedRegex(@"\bConsole\s*\.\s*(Write|Read|Out|Error|In|Set)")]
    private static partial Regex ConsoleUse();
}

namespace FarmSharp.Engine;

/// <summary>
/// Where the repository's folders are. Worked out by walking up from the running assembly (and then
/// the working directory) looking for the solution file, so the game behaves the same whether it is
/// started from the repository root, from an IDE, or from a test host.
/// </summary>
public sealed class GamePaths
{
    private static readonly string[] RootMarkers = ["FarmSharp.sln", "FarmSharp.slnx"];

    private GamePaths(string root, string scripts)
    {
        Root = root;
        Scripts = scripts;
        Saves = Path.Combine(root, "saves");
        Docs = Path.Combine(root, "docs");
        Concepts = Path.Combine(Docs, "concepts");
    }

    /// <summary>The repository root.</summary>
    public string Root { get; }

    /// <summary>Where the player's <c>.cs</c> files live.</summary>
    public string Scripts { get; }

    /// <summary>Where save slots live.</summary>
    public string Saves { get; }

    /// <summary>Where the documentation lives.</summary>
    public string Docs { get; }

    /// <summary>Where the concept cards live.</summary>
    public string Concepts { get; }

    /// <summary>Finds the repository folders.</summary>
    /// <param name="scriptsOverride">Use this folder for scripts instead of <c>player/Scripts</c>.</param>
    public static GamePaths Discover(string? scriptsOverride = null)
    {
        var root = FindRoot(AppContext.BaseDirectory)
            ?? FindRoot(Environment.CurrentDirectory)
            ?? Environment.CurrentDirectory;

        var scripts = string.IsNullOrWhiteSpace(scriptsOverride)
            ? Path.Combine(root, "player", "Scripts")
            : Path.GetFullPath(scriptsOverride);

        return new GamePaths(root, scripts);
    }

    /// <summary>Builds a set of paths explicitly, for tests.</summary>
    /// <param name="root">The folder to treat as the repository root.</param>
    /// <param name="scripts">Where the player's files are.</param>
    public static GamePaths For(string root, string scripts) => new(root, scripts);

    private static string? FindRoot(string startingAt)
    {
        var directory = new DirectoryInfo(startingAt);

        while (directory is not null)
        {
            foreach (var marker in RootMarkers)
            {
                if (File.Exists(Path.Combine(directory.FullName, marker)))
                {
                    return directory.FullName;
                }
            }

            directory = directory.Parent;
        }

        return null;
    }
}

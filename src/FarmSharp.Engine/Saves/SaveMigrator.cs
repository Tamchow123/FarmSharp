using System.Text.Json.Nodes;

namespace FarmSharp.Engine.Saves;

/// <summary>One step from one save version to the next.</summary>
public interface ISaveMigration
{
    /// <summary>The version this step reads.</summary>
    int FromVersion { get; }

    /// <summary>Rewrites the document in place so it matches <c>FromVersion + 1</c>.</summary>
    /// <param name="root">The parsed save file.</param>
    void Apply(JsonObject root);
}

/// <summary>
/// Walks a save file forward, one version at a time, until it matches what this build reads.
/// A save must never stop loading; adding a field means adding a migration, not changing the
/// reader.
/// </summary>
public sealed class SaveMigrator
{
    private readonly List<ISaveMigration> _migrations;

    /// <summary>Creates a migrator with the built-in chain.</summary>
    public SaveMigrator()
        : this([new AddVersionAndDefaults()])
    {
    }

    /// <summary>Creates a migrator with a specific chain, for tests.</summary>
    /// <param name="migrations">The steps to use, in any order.</param>
    public SaveMigrator(IEnumerable<ISaveMigration> migrations)
    {
        ArgumentNullException.ThrowIfNull(migrations);
        _migrations = [.. migrations.OrderBy(static m => m.FromVersion)];
    }

    /// <summary>The version of a parsed document, treating a missing field as zero.</summary>
    /// <param name="root">The parsed save file.</param>
    public static int VersionOf(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);

        // A hand-edited file can hold a string, a fraction or a boolean here. Anything that is not
        // a whole number reads as "before versions existed", which the chain knows how to fix up.
        return root.TryGetPropertyValue("Version", out var node)
            && node is JsonValue value
            && value.TryGetValue<int>(out var version)
            ? version
            : 0;
    }

    /// <summary>
    /// Brings a document up to <see cref="SaveFormat.Current"/>.
    /// </summary>
    /// <param name="root">The parsed save file, rewritten in place.</param>
    /// <returns>The version it started at.</returns>
    /// <exception cref="NotSupportedException">The file was written by a newer build.</exception>
    public int Migrate(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);

        var from = VersionOf(root);
        if (from > SaveFormat.Current)
        {
            throw new NotSupportedException(
                $"This save is version {from}, but this build only understands up to {SaveFormat.Current}.");
        }

        var version = from;
        while (version < SaveFormat.Current)
        {
            var step = _migrations.FirstOrDefault(m => m.FromVersion == version)
                ?? throw new NotSupportedException($"No migration from save version {version}.");

            step.Apply(root);
            version++;
            root["Version"] = version;
        }

        return from;
    }
}

/// <summary>
/// Version 0 is anything written before the format was numbered - in practice a hand-edited file
/// with pieces missing. Fill in what a version 1 reader insists on.
/// </summary>
internal sealed class AddVersionAndDefaults : ISaveMigration
{
    public int FromVersion => 0;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);

        root["World"] ??= new JsonObject { ["Size"] = 3, ["Tiles"] = new JsonArray() };
        root["Drones"] ??= new JsonArray(new JsonObject { ["Id"] = 0, ["X"] = 0, ["Y"] = 0 });
        root["Inventory"] ??= new JsonObject();
        root["Techs"] ??= new JsonObject();
        root["Stats"] ??= new JsonObject();
        root["Settings"] ??= new JsonObject
        {
            ["TicksPerSecond"] = 10,
            ["AutoRestart"] = true,
            ["Ascii"] = false,
        };
    }
}

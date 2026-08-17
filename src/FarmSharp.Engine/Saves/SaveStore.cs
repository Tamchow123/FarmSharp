using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace FarmSharp.Engine.Saves;

/// <summary>Reads and writes save slots on disk.</summary>
public sealed class SaveStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        PropertyNameCaseInsensitive = true,
    };

    private readonly SaveMigrator _migrator = new();

    /// <summary>Creates a store over a directory, creating it if need be.</summary>
    /// <param name="directory">Where slot files live.</param>
    public SaveStore(string directory)
    {
        Directory = directory ?? throw new ArgumentNullException(nameof(directory));
        System.IO.Directory.CreateDirectory(directory);
    }

    /// <summary>Where slot files live.</summary>
    public string Directory { get; }

    /// <summary>The file a slot is written to.</summary>
    /// <param name="slot">The slot number.</param>
    public string PathForSlot(int slot) => Path.Combine(Directory, $"slot-{slot}.json");

    /// <summary>Whether a slot has been saved.</summary>
    /// <param name="slot">The slot number.</param>
    public bool Exists(int slot) => File.Exists(PathForSlot(slot));

    /// <summary>
    /// Writes a slot. The file is built beside the target and moved into place, so an interrupted
    /// save can never leave a half-written game behind.
    /// </summary>
    /// <param name="slot">The slot number.</param>
    /// <param name="model">What to write.</param>
    public void Save(int slot, SaveModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var path = PathForSlot(slot);
        var temporary = path + ".tmp";

        File.WriteAllText(temporary, JsonSerializer.Serialize(model, Options));
        File.Move(temporary, path, overwrite: true);
    }

    /// <summary>Reads a slot, migrating it forward if it was written by an older build.</summary>
    /// <param name="slot">The slot number.</param>
    /// <param name="model">The loaded game, when this returns true.</param>
    /// <param name="error">Why it could not be read, when this returns false.</param>
    /// <param name="migratedFrom">The version on disk, which may be older than the current one.</param>
    public bool TryLoad(int slot, out SaveModel? model, out string? error, out int migratedFrom)
    {
        model = null;
        error = null;
        migratedFrom = SaveFormat.Current;

        var path = PathForSlot(slot);
        if (!File.Exists(path))
        {
            error = $"There is no save in slot {slot}.";
            return false;
        }

        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path)) as JsonObject
                ?? throw new InvalidDataException("The save file is not a JSON object.");

            migratedFrom = _migrator.Migrate(root);
            model = root.Deserialize<SaveModel>(Options)
                ?? throw new InvalidDataException("The save file could not be read.");

            return true;
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or NotSupportedException or IOException)
        {
            error = $"Could not read slot {slot}: {ex.Message}";
            return false;
        }
    }
}

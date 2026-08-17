namespace FarmSharp.Engine.Scripting;

/// <summary>One of the player's source files.</summary>
/// <param name="Path">Its full path on disk.</param>
/// <param name="Name">Its file name, as shown in diagnostics.</param>
/// <param name="Text">Its contents.</param>
public sealed record ScriptFile(string Path, string Name, string Text)
{
    /// <summary>The file the game treats as the entry point.</summary>
    public const string EntryFileName = "Main.cs";

    /// <summary>Whether this is the entry point.</summary>
    public bool IsEntryPoint => string.Equals(Name, EntryFileName, StringComparison.OrdinalIgnoreCase);
}

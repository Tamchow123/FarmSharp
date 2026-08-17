using FarmSharp.Engine.Gating;

namespace FarmSharp.Engine.Scripting;

/// <summary>What came out of a compile: bytes to run, or things to tell the player.</summary>
public sealed record CompileOutcome
{
    /// <summary>Whether there is something to run.</summary>
    public bool Success => Assembly is not null;

    /// <summary>The emitted assembly, or <see langword="null"/> when the compile failed.</summary>
    public byte[]? Assembly { get; init; }

    /// <summary>The matching portable PDB, so exceptions carry the player's line numbers.</summary>
    public byte[]? Pdb { get; init; }

    /// <summary>The name given to the emitted assembly; unique per compile.</summary>
    public string AssemblyName { get; init; } = "PlayerScript";

    /// <summary>Unlocks the player has not bought yet.</summary>
    public IReadOnlyList<GateDiagnostic> Gate { get; init; } = [];

    /// <summary>Compiler errors, already formatted.</summary>
    public IReadOnlyList<string> Errors { get; init; } = [];

    /// <summary>Compiler warnings, already formatted.</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>A one-line summary for the status panel.</summary>
    public string Summary =>
        Success
            ? Warnings.Count == 0 ? "compiled" : $"compiled with {Warnings.Count} warning(s)"
            : Gate.Count > 0 ? $"{Gate.Count} thing(s) not unlocked yet" : $"{Errors.Count} error(s)";
}

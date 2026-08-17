using FarmSharp.Sdk;

namespace FarmSharp.Engine.Gating;

/// <summary>
/// One thing the player wrote that they have not unlocked yet, reported in the same shape as a
/// compiler error so it reads naturally in the log.
/// </summary>
/// <param name="File">The file it was written in, without a directory.</param>
/// <param name="Line">One-based line.</param>
/// <param name="Column">One-based column.</param>
/// <param name="Tech">The unlock that would allow it.</param>
/// <param name="Message">The friendly explanation.</param>
public sealed record GateDiagnostic(string File, int Line, int Column, Tech Tech, string Message)
{
    /// <summary>Renders as <c>Main.cs(4,1): 'while' needs the Loops unlock (10 Hay).</c></summary>
    public override string ToString() => $"{File}({Line},{Column}): {Message}";
}

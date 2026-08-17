using System.ComponentModel;

namespace FarmSharp.Sdk.Runtime;

/// <summary>
/// Infrastructure. Raised inside your script when the run is stopped (<c>X</c>, a restart, or
/// quitting). It derives from <see cref="OperationCanceledException"/>, so a bare
/// <c>catch (Exception)</c> will swallow it - if you do that, rethrow.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ScriptStoppedException : OperationCanceledException
{
    /// <summary>Creates a new <see cref="ScriptStoppedException"/>.</summary>
    public ScriptStoppedException() : base("The script was stopped.")
    {
    }
}

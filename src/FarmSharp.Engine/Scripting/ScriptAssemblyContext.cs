using System.Reflection;
using System.Runtime.Loader;

namespace FarmSharp.Engine.Scripting;

/// <summary>
/// A collectible context for one compiled script, so that recompiling a hundred times does not
/// leak a hundred assemblies.
/// </summary>
/// <remarks>
/// <see cref="Load"/> deliberately returns <see langword="null"/>: every dependency, and
/// <c>FarmSharp.Sdk</c> in particular, resolves from the default context. That is what lets the
/// player's <c>Harvest()</c> reach the same <c>Farm</c> statics the engine bound at start-up.
/// </remarks>
internal sealed class ScriptAssemblyContext : AssemblyLoadContext
{
    internal ScriptAssemblyContext(string name)
        : base(name, isCollectible: true)
    {
    }

    protected override Assembly? Load(AssemblyName assemblyName) => null;
}

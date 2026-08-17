namespace FarmSharp.Sdk.Runtime;

/// <summary>
/// Holds the one live <see cref="IFarmRuntime"/>. The engine binds it at start-up; the player's
/// assembly is loaded into a collectible context that resolves this assembly from the default
/// context, so both sides see the same static.
/// </summary>
internal static class FarmRuntimeBinding
{
    private static IFarmRuntime? _runtime;

    internal static IFarmRuntime Current =>
        Volatile.Read(ref _runtime) ?? throw new FarmException(FarmException.OutsideGameMessage);

    internal static bool IsBound => Volatile.Read(ref _runtime) is not null;

    internal static void Bind(IFarmRuntime runtime) =>
        Volatile.Write(ref _runtime, runtime ?? throw new ArgumentNullException(nameof(runtime)));

    internal static void Unbind() => Volatile.Write(ref _runtime, null);
}

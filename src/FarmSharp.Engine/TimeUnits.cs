namespace FarmSharp.Engine;

/// <summary>
/// The simulation counts time in units finer than a tick so that repeatable Speed levels keep
/// mattering. Everything is integer arithmetic, which is what makes runs reproducible.
/// </summary>
public static class TimeUnits
{
    /// <summary>How many time units make up one tick.</summary>
    public const int PerTick = 16;

    /// <summary>No action may ever cost less than this, however much Speed you have bought.</summary>
    public const int MinimumActionCost = 1;

    /// <summary>Converts whole ticks to time units.</summary>
    public static int FromTicks(int ticks) => ticks * PerTick;
}

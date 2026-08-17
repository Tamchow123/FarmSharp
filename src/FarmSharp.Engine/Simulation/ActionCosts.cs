namespace FarmSharp.Engine.Simulation;

/// <summary>What each action costs before Speed is taken into account, in ticks.</summary>
public static class ActionCosts
{
    /// <summary>How much each Speed level shaves off, compounding.</summary>
    public const double SpeedFactorPerLevel = 0.85;

    /// <summary>The base cost of an action, in ticks at Speed level zero.</summary>
    /// <param name="kind">The action to price.</param>
    public static int BaseTicks(ActionKind kind) => kind switch
    {
        ActionKind.Move => 4,
        ActionKind.Till => 4,
        ActionKind.Swap => 4,
        ActionKind.Flip => 3,
        ActionKind.Harvest => 2,
        ActionKind.Plant => 2,
        ActionKind.Water => 2,
        ActionKind.UseItem => 2,
        ActionKind.Wait => 1,
        _ => 1,
    };

    /// <summary>
    /// What an action costs in time units at a given Speed level. Waiting is deliberately exempt:
    /// <c>Wait(10)</c> always means ten ticks.
    /// </summary>
    /// <param name="kind">The action to price.</param>
    /// <param name="argument">The action's argument; the number of ticks for a wait.</param>
    /// <param name="speedLevel">How many levels of Speed are owned.</param>
    public static int Cost(ActionKind kind, int argument, int speedLevel)
    {
        if (kind is ActionKind.Wait)
        {
            // Clamped, because Wait(int.MaxValue) would otherwise overflow into a negative cost and
            // the drone would finish the wait immediately.
            return Math.Clamp(argument, 1, int.MaxValue / TimeUnits.PerTick) * TimeUnits.PerTick;
        }

        var units = TimeUnits.FromTicks(BaseTicks(kind));
        if (speedLevel <= 0)
        {
            return units;
        }

        var scaled = (int)Math.Round(
            units * Math.Pow(SpeedFactorPerLevel, speedLevel),
            MidpointRounding.AwayFromZero);

        return Math.Max(TimeUnits.MinimumActionCost, scaled);
    }
}

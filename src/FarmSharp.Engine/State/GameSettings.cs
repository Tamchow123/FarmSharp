namespace FarmSharp.Engine.State;

/// <summary>Player preferences that survive a restart.</summary>
public sealed class GameSettings
{
    /// <summary>The default pace of the simulation.</summary>
    public const int DefaultTicksPerSecond = 10;

    /// <summary>The slowest the simulation will run.</summary>
    public const int MinTicksPerSecond = 1;

    /// <summary>The fastest the simulation will run without turbo.</summary>
    public const int MaxTicksPerSecond = 200;

    /// <summary>How fast turbo runs. Fast enough to feel instant, slow enough to leave the box usable.</summary>
    public const int TurboTicksPerSecond = 1000;

    private int _ticksPerSecond = DefaultTicksPerSecond;

    /// <summary>How many ticks a second the simulation aims for.</summary>
    public int TicksPerSecond
    {
        get => _ticksPerSecond;
        set => _ticksPerSecond = Math.Clamp(value, MinTicksPerSecond, MaxTicksPerSecond);
    }

    /// <summary>Whether saving a script file restarts the run automatically.</summary>
    public bool AutoRestart { get; set; } = true;

    /// <summary>Whether to draw with plain ASCII only.</summary>
    public bool Ascii { get; set; }
}

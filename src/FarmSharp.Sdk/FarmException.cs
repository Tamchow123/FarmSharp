namespace FarmSharp.Sdk;

/// <summary>
/// Thrown when the farm cannot do what was asked at all - almost always because
/// <see cref="Farm"/> was called from outside the game.
/// </summary>
/// <remarks>
/// Ordinary gameplay failures never throw. Harvesting bare ground, planting a crop you have not
/// unlocked or watering with an empty tank simply write a line to the log and return
/// <see langword="false"/>.
/// </remarks>
public sealed class FarmException : Exception
{
    /// <summary>What to do when you have run the player project instead of the game.</summary>
    public const string OutsideGameMessage =
        "Run this from the game: dotnet run --project src/FarmSharp.Console";

    /// <summary>Creates a new <see cref="FarmException"/>.</summary>
    /// <param name="message">What went wrong.</param>
    public FarmException(string message) : base(message)
    {
    }

    /// <summary>Creates a new <see cref="FarmException"/>.</summary>
    /// <param name="message">What went wrong.</param>
    /// <param name="innerException">The underlying cause.</param>
    public FarmException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

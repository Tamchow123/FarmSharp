namespace FarmSharp.Engine;

/// <summary>
/// A tiny splitmix64 generator. Its whole state is one <see cref="ulong"/>, which goes straight
/// into the save file, so a loaded game carries on the same sequence. <see cref="System.Random"/>
/// would have meant replaying every draw to restore it.
/// </summary>
/// <remarks>Only ever touched from the simulation thread.</remarks>
public sealed class DeterministicRandom
{
    private ulong _state;

    /// <summary>Creates a generator from a seed.</summary>
    /// <param name="seed">Any value; the same seed always gives the same sequence.</param>
    public DeterministicRandom(ulong seed) => _state = seed;

    /// <summary>The generator's entire state, for saving and restoring.</summary>
    public ulong State
    {
        get => _state;
        set => _state = value;
    }

    /// <summary>Draws the next 64-bit value.</summary>
    public ulong NextULong()
    {
        _state += 0x9E3779B97F4A7C15UL;
        var z = _state;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>Draws a value in <c>[0, exclusiveMax)</c>.</summary>
    /// <param name="exclusiveMax">One past the largest value wanted; must be positive.</param>
    public int Next(int exclusiveMax)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(exclusiveMax);
        return (int)(NextULong() % (ulong)exclusiveMax);
    }

    /// <summary>Draws a value in <c>[inclusiveMin, exclusiveMax)</c>.</summary>
    /// <param name="inclusiveMin">Smallest value wanted.</param>
    /// <param name="exclusiveMax">One past the largest value wanted.</param>
    public int Next(int inclusiveMin, int exclusiveMax)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(inclusiveMin, exclusiveMax);
        return inclusiveMin + Next(exclusiveMax - inclusiveMin);
    }

    /// <summary>Returns <see langword="true"/> with probability <c>1 / oneIn</c>.</summary>
    /// <param name="oneIn">The odds denominator; must be positive.</param>
    public bool Chance(int oneIn) => Next(oneIn) == 0;
}

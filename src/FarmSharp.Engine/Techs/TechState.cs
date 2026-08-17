using FarmSharp.Sdk;

namespace FarmSharp.Engine.Techs;

/// <summary>How many levels of each unlock you own.</summary>
public sealed class TechState
{
    private static readonly Tech[] AllTechs = Enum.GetValues<Tech>();

    private readonly int[] _levels = new int[AllTechs.Length];

    /// <summary>Every unlock the game knows about, including ones not yet for sale.</summary>
    public static ReadOnlySpan<Tech> Techs => AllTechs;

    /// <summary>Whether the gate is switched off, as with <c>--free-play</c>.</summary>
    public bool FreePlay { get; set; }

    /// <summary>How many levels of an unlock are owned.</summary>
    /// <param name="tech">The unlock to look up.</param>
    public int this[Tech tech]
    {
        get => _levels[(int)tech];
        set => _levels[(int)tech] = Math.Max(0, value);
    }

    /// <summary>Whether the unlock is owned at all. Always true in free play.</summary>
    /// <param name="tech">The unlock to test.</param>
    public bool Has(Tech tech) => FreePlay || _levels[(int)tech] > 0;

    /// <summary>Whether the unlock is genuinely owned, ignoring free play.</summary>
    /// <param name="tech">The unlock to test.</param>
    public bool Owns(Tech tech) => _levels[(int)tech] > 0;

    /// <summary>Adds a level.</summary>
    /// <param name="tech">The unlock bought.</param>
    public void Grant(Tech tech) => _levels[(int)tech]++;

    /// <summary>Whether every prerequisite of an unlock is owned.</summary>
    /// <param name="definition">The unlock to test.</param>
    public bool PrerequisitesMet(TechDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        foreach (var required in definition.Requires)
        {
            if (!Owns(required))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>A copy of the levels, indexed by <c>(int)</c><see cref="Tech"/>.</summary>
    public int[] ToArray() => (int[])_levels.Clone();

    /// <summary>Everything owned, by name.</summary>
    public Dictionary<Tech, int> Owned()
    {
        var result = new Dictionary<Tech, int>();
        foreach (var tech in AllTechs)
        {
            if (_levels[(int)tech] > 0)
            {
                result[tech] = _levels[(int)tech];
            }
        }

        return result;
    }

    /// <summary>Replaces every level.</summary>
    /// <param name="levels">Levels by unlock; anything absent is set to zero.</param>
    public void Restore(IReadOnlyDictionary<Tech, int> levels)
    {
        ArgumentNullException.ThrowIfNull(levels);
        Array.Clear(_levels);
        foreach (var (tech, level) in levels)
        {
            this[tech] = level;
        }
    }

    /// <summary>Grants every unlock currently for sale, for <c>--dev</c>.</summary>
    public void GrantEverythingForSale()
    {
        foreach (var definition in TechCatalogue.All)
        {
            if (_levels[(int)definition.Tech] == 0)
            {
                _levels[(int)definition.Tech] = 1;
            }
        }
    }
}

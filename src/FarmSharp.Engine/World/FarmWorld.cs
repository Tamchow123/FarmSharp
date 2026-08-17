using FarmSharp.Sdk;

namespace FarmSharp.Engine.World;

/// <summary>
/// The grid itself. Owned outright by the simulation thread; nothing else may write to it.
/// </summary>
public sealed class FarmWorld
{
    /// <summary>Full water, on the tile's 0..1000 scale.</summary>
    public const int MaxWater = 1000;

    /// <summary>How much water a tile loses each tick.</summary>
    public const int EvaporationPerTick = 2;

    /// <summary>The smallest farm the game will make.</summary>
    public const int MinSize = 3;

    /// <summary>The largest farm the terminal renderer can draw comfortably.</summary>
    public const int MaxSize = 12;

    private Tile[] _tiles;

    /// <summary>Creates a farm of the given size, entirely grassland.</summary>
    /// <param name="size">Width and height in tiles.</param>
    /// <param name="random">The world's generator.</param>
    public FarmWorld(int size, DeterministicRandom random)
    {
        Size = Math.Clamp(size, MinSize, MaxSize);
        Random = random;
        _tiles = new Tile[Size * Size];
        Array.Fill(_tiles, Tile.Grassland);
    }

    /// <summary>Width and height of the farm, in tiles.</summary>
    public int Size { get; private set; }

    /// <summary>The world's generator. Simulation thread only.</summary>
    public DeterministicRandom Random { get; }

    /// <summary>How many ticks the farm has been running.</summary>
    public long Tick { get; internal set; }

    /// <summary>All tiles, row-major, index <c>y * Size + x</c>.</summary>
    public ReadOnlySpan<Tile> Tiles => _tiles;

    /// <summary>The tile at a position, by reference so callers can change it.</summary>
    /// <param name="x">Column.</param>
    /// <param name="y">Row.</param>
    public ref Tile At(int x, int y) => ref _tiles[(y * Size) + x];

    /// <summary>Whether a position is on the farm.</summary>
    /// <param name="x">Column.</param>
    /// <param name="y">Row.</param>
    public bool Contains(int x, int y) => x >= 0 && y >= 0 && x < Size && y < Size;

    /// <summary>Wraps a coordinate around the edge of the farm.</summary>
    /// <param name="value">The coordinate to wrap.</param>
    public int Wrap(int value)
    {
        var wrapped = value % Size;
        return wrapped < 0 ? wrapped + Size : wrapped;
    }

    /// <summary>
    /// Grows the farm by one tile in each direction, keeping what is already planted. New tiles are
    /// grassland.
    /// </summary>
    /// <param name="newSize">The size wanted; clamped to the allowed range.</param>
    public void Resize(int newSize)
    {
        newSize = Math.Clamp(newSize, MinSize, MaxSize);
        if (newSize == Size)
        {
            return;
        }

        var grown = new Tile[newSize * newSize];
        Array.Fill(grown, Tile.Grassland);

        var copy = Math.Min(Size, newSize);
        for (var y = 0; y < copy; y++)
        {
            for (var x = 0; x < copy; x++)
            {
                grown[(y * newSize) + x] = _tiles[(y * Size) + x];
            }
        }

        _tiles = grown;
        Size = newSize;
    }

    /// <summary>Replaces every tile, used when loading a save.</summary>
    /// <param name="size">The saved size.</param>
    /// <param name="tiles">Exactly <c>size * size</c> tiles, row-major.</param>
    public void Restore(int size, Tile[] tiles)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        if (tiles.Length != size * size)
        {
            throw new ArgumentException($"Expected {size * size} tiles but got {tiles.Length}.", nameof(tiles));
        }

        Size = size;
        _tiles = tiles;
    }

    /// <summary>Clears the farm back to plain grassland at the current size.</summary>
    public void Reset()
    {
        Array.Fill(_tiles, Tile.Grassland);
        Tick = 0;
    }

    /// <summary>
    /// Advances every tile by one tick: growth (faster when wet), evaporation, and grass creeping
    /// back onto bare grassland.
    /// </summary>
    public void Advance()
    {
        Tick++;

        for (var i = 0; i < _tiles.Length; i++)
        {
            ref var tile = ref _tiles[i];

            if (tile.Entity is Entity.None)
            {
                if (tile.Ground is Ground.Grassland)
                {
                    tile.Entity = Entity.Grass;
                    tile.Growth = 0;
                }
            }
            else
            {
                var needed = CropRules.GrowthNeeded(tile.Entity);
                if (tile.Growth < needed)
                {
                    // Full water doubles the rate; dry ground grows at exactly one unit per unit.
                    tile.Growth += TimeUnits.PerTick + (TimeUnits.PerTick * tile.Water / MaxWater);
                    if (tile.Growth > needed)
                    {
                        tile.Growth = needed;
                    }
                }
            }

            if (tile.Water > 0)
            {
                tile.Water = Math.Max(0, tile.Water - EvaporationPerTick);
            }
        }
    }
}

namespace FarmSharp.Sdk;

/// <summary>
/// A read-only snapshot of one tile, as returned by <see cref="Farm.Survey"/>. It is a copy: the
/// farm keeps ticking, so treat it as "how things looked a moment ago".
/// </summary>
/// <param name="X">Column, counting east from zero.</param>
/// <param name="Y">Row, counting north from zero.</param>
/// <param name="Entity">What is standing on the tile.</param>
/// <param name="Ground">What the tile is made of.</param>
/// <param name="Ripe">Whether the entity is ready to harvest.</param>
/// <param name="Water">Water level, from 0.0 (bone dry) to 1.0 (soaked).</param>
/// <param name="Measure">
/// The measurable value of the entity - sunflower petals, cactus size - or <c>-1</c> when there is
/// nothing to measure.
/// </param>
public sealed record TileInfo(
    int X,
    int Y,
    Entity Entity,
    Ground Ground,
    bool Ripe,
    double Water,
    int Measure);

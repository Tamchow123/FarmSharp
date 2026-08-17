using FarmSharp.Sdk.Runtime;

namespace FarmSharp.Sdk;

/// <summary>
/// Everything your drone can do. Your scripts get <c>global using static FarmSharp.Sdk.Farm;</c>
/// for free, so you write <c>Harvest();</c> rather than <c>Farm.Harvest();</c>.
/// </summary>
/// <remarks>
/// <para>
/// Actions cost time. The farm keeps growing while your drone is busy, so a script that walks
/// somewhere useful beats one that thrashes about. Actions return <see langword="bool"/> meaning
/// "it happened"; when something was not possible the farm writes a line to the log and returns
/// <see langword="false"/> rather than throwing.
/// </para>
/// <para>
/// Members you have not unlocked yet are still visible here - that is deliberate, so you can see
/// what is coming - but calling one is reported before your script runs, naming the unlock you
/// need.
/// </para>
/// </remarks>
public static class Farm
{
    private static IFarmRuntime Runtime => FarmRuntimeBinding.Current;

    // ---------------------------------------------------------------- start

    /// <summary>
    /// Harvests whatever is on the current tile.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> if something ripe was collected, otherwise <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// Harvesting an unripe crop destroys it and pays nothing (grass simply starts again), so it is
    /// worth asking <see cref="CanHarvest"/> first once you have the Senses unlock.
    /// </remarks>
    /// <example>
    /// <code>
    /// Harvest();
    /// </code>
    /// </example>
    public static bool Harvest() => Runtime.Harvest();

    /// <summary>
    /// Moves the drone one tile in the given direction. The farm wraps around: walking east off the
    /// right-hand edge brings you back on the left.
    /// </summary>
    /// <param name="direction">Where to go.</param>
    /// <returns>
    /// <see langword="true"/> if the drone moved, or <see langword="false"/> if something (a maze
    /// hedge, say) was in the way.
    /// </returns>
    /// <example>
    /// <code>
    /// Move(Direction.East);
    /// </code>
    /// </example>
    public static bool Move(Direction direction) => Runtime.Move(direction);

    /// <summary>
    /// Writes a line to the game's log panel. This is your <c>Console.WriteLine</c>.
    /// </summary>
    /// <param name="value">Anything at all; <see langword="null"/> prints as <c>null</c>.</param>
    /// <example>
    /// <code>
    /// Log("starting a lap");
    /// </code>
    /// </example>
    public static void Log(object? value) => Runtime.Log(value);

    /// <summary>
    /// Does a flip. Costs a little time, achieves nothing, worth it.
    /// </summary>
    public static void DoAFlip() => Runtime.DoAFlip();

    // --------------------------------------------------------------- senses

    /// <summary>The drone's column, counting east from zero.</summary>
    /// <remarks>Free: reading a sense costs no time at all.</remarks>
    public static int X => Runtime.X;

    /// <summary>The drone's row, counting north from zero.</summary>
    /// <remarks>Free: reading a sense costs no time at all.</remarks>
    public static int Y => Runtime.Y;

    /// <summary>The width and height of the farm. Tiles run from <c>0</c> to <c>WorldSize - 1</c>.</summary>
    public static int WorldSize => Runtime.WorldSize;

    /// <summary>
    /// Whether the thing on the current tile is ripe and would pay out.
    /// </summary>
    /// <returns><see langword="true"/> when <see cref="Harvest"/> would yield something.</returns>
    /// <example>
    /// <code>
    /// if (CanHarvest())
    /// {
    ///     Harvest();
    /// }
    /// </code>
    /// </example>
    public static bool CanHarvest() => Runtime.CanHarvest();

    /// <summary>What is standing on the drone's tile.</summary>
    public static Entity EntityHere => Runtime.EntityHere;

    /// <summary>What the drone's tile is made of.</summary>
    public static Ground GroundHere => Runtime.GroundHere;

    /// <summary>How many of an item you are holding.</summary>
    /// <param name="item">The item to count.</param>
    /// <returns>The amount in your inventory, or zero.</returns>
    public static int ItemCount(Item item) => Runtime.ItemCount(item);

    // -------------------------------------------------------------- farming

    /// <summary>
    /// Turns grassland into soil, or soil back into grassland. Either way it clears the tile, so
    /// anything growing there is lost.
    /// </summary>
    /// <returns><see langword="true"/> if the ground changed.</returns>
    public static bool Till() => Runtime.Till();

    /// <summary>
    /// Plants a crop on the current tile. Carrots, pumpkins, sunflowers and cacti need soil; bushes
    /// and trees want grassland.
    /// </summary>
    /// <param name="crop">What to sow.</param>
    /// <returns>
    /// <see langword="true"/> if it was planted, or <see langword="false"/> if the ground was wrong
    /// or the tile was occupied.
    /// </returns>
    /// <example>
    /// <code>
    /// Till();
    /// Plant(Crop.Carrot);
    /// </code>
    /// </example>
    public static bool Plant(Crop crop) => Runtime.Plant(crop);

    /// <summary>
    /// Empties a unit of water onto the current tile. Wet ground grows crops up to twice as fast,
    /// and dries out again over time.
    /// </summary>
    /// <returns><see langword="true"/> if there was water to pour.</returns>
    public static bool Water() => Runtime.Water();

    /// <summary>How wet the current tile is, from <c>0.0</c> (bone dry) to <c>1.0</c> (soaked).</summary>
    public static double WaterHere => Runtime.WaterHere;

    // ------------------------------------------------------- debug &amp; timing

    /// <summary>How many ticks the farm has been running for.</summary>
    public static long Ticks => Runtime.Ticks;

    /// <summary>
    /// Does nothing for the given number of ticks. Useful for letting a crop finish growing without
    /// spinning the processor.
    /// </summary>
    /// <param name="ticks">How long to wait. Zero or less returns immediately.</param>
    public static void Wait(int ticks) => Runtime.Wait(ticks);

    /// <summary>Clears the log panel.</summary>
    public static void ClearLog() => Runtime.ClearLog();

    // ------------------------------------------------------ measure &amp; swap

    /// <summary>
    /// Measures whatever is on the current tile: petals on a sunflower, size of a cactus.
    /// </summary>
    /// <returns>The measurement, or <c>-1</c> when there is nothing measurable here.</returns>
    public static int Measure() => Runtime.Measure();

    /// <summary>
    /// Swaps the contents of the current tile with its neighbour, and steps onto that neighbour.
    /// </summary>
    /// <param name="direction">Which neighbour to swap with.</param>
    /// <returns><see langword="true"/> if the swap happened.</returns>
    public static bool Swap(Direction direction) => Runtime.Swap(direction);

    // ----------------------------------------------------------- automation

    /// <summary>Buys an unlock, if you can afford it.</summary>
    /// <param name="tech">The unlock to buy.</param>
    /// <returns><see langword="true"/> if it was bought.</returns>
    public static bool Unlock(Tech tech) => Runtime.Unlock(tech);

    /// <summary>Whether an unlock is available and affordable right now.</summary>
    /// <param name="tech">The unlock to test.</param>
    /// <returns><see langword="true"/> if <see cref="Unlock(Tech)"/> would succeed.</returns>
    public static bool CanUnlock(Tech tech) => Runtime.CanUnlock(tech);

    /// <summary>What the next level of an unlock would cost.</summary>
    /// <param name="tech">The unlock to price.</param>
    /// <returns>Item amounts, or an empty dictionary when it cannot be bought again.</returns>
    public static IReadOnlyDictionary<Item, int> CostOf(Tech tech) => Runtime.CostOf(tech);

    /// <summary>How many levels of an unlock you own. Zero means you do not have it.</summary>
    /// <param name="tech">The unlock to check.</param>
    /// <returns>The level.</returns>
    public static int LevelOf(Tech tech) => Runtime.LevelOf(tech);

    // --------------------------------------------------------------- survey

    /// <summary>
    /// A read-only snapshot of every tile on the farm, row by row.
    /// </summary>
    /// <returns>One <see cref="TileInfo"/> per tile.</returns>
    /// <remarks>Free, but it is a copy - the farm carries on growing while you read it.</remarks>
    public static IReadOnlyList<TileInfo> Survey() => Runtime.Survey();

    // ---------------------------------------------------------------- items

    /// <summary>
    /// Uses an item on the current tile: weird substance on a bush, fertiliser on a crop, an egg on
    /// yourself.
    /// </summary>
    /// <param name="item">What to use.</param>
    /// <returns><see langword="true"/> if the item was used.</returns>
    public static bool UseItem(Item item) => Runtime.UseItem(item);

    /// <summary>
    /// The crop the farm would like planted next, and where, for a yield bonus.
    /// </summary>
    /// <returns>The suggestion, or <see langword="null"/> when there is nothing on offer.</returns>
    public static (Crop Crop, int X, int Y)? Companion() => Runtime.Companion();

    // ------------------------------------------------------------ drone bay

    /// <summary>Starts another drone running the given program.</summary>
    /// <param name="program">What the new drone should do.</param>
    /// <returns>A handle you can pass to <see cref="Wait(DroneHandle)"/>.</returns>
    public static DroneHandle Spawn(Action program) => Runtime.Spawn(program);

    /// <summary>Starts another drone running the given asynchronous program.</summary>
    /// <param name="program">What the new drone should do.</param>
    /// <returns>A handle you can pass to <see cref="Wait(DroneHandle)"/>.</returns>
    public static DroneHandle Spawn(Func<Task> program) => Runtime.Spawn(program);

    /// <summary>Blocks until the given drone's program has finished.</summary>
    /// <param name="handle">The drone to wait for.</param>
    public static void Wait(DroneHandle handle) => Runtime.WaitFor(handle);

    /// <summary>How many drones you may have running at once.</summary>
    public static int MaxDrones => Runtime.MaxDrones;
}

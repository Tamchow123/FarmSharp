namespace FarmSharp.Sdk;

/// <summary>A compass direction. North is up the screen, east is to the right.</summary>
public enum Direction
{
    /// <summary>Up the screen. Increases <see cref="Farm.Y"/>.</summary>
    North,

    /// <summary>To the right. Increases <see cref="Farm.X"/>.</summary>
    East,

    /// <summary>Down the screen. Decreases <see cref="Farm.Y"/>.</summary>
    South,

    /// <summary>To the left. Decreases <see cref="Farm.X"/>.</summary>
    West,
}

/// <summary>Something you can sow with <see cref="Farm.Plant(Crop)"/>.</summary>
public enum Crop
{
    /// <summary>A bush. Grows on grassland and yields wood.</summary>
    Bush,

    /// <summary>A carrot. Needs soil, so till the tile first.</summary>
    Carrot,

    /// <summary>A pumpkin. Needs soil. Harvest a whole ripe square at once for a much bigger yield.</summary>
    Pumpkin,

    /// <summary>A sunflower. Needs soil. <see cref="Farm.Measure"/> counts its petals.</summary>
    Sunflower,

    /// <summary>A cactus. Needs soil. Sort the field with <see cref="Farm.Swap(Direction)"/> before harvesting.</summary>
    Cactus,

    /// <summary>A tree. Grows on grassland and yields plenty of wood, but dislikes neighbouring trees.</summary>
    Tree,
}

/// <summary>Whatever is standing on a tile.</summary>
public enum Entity
{
    /// <summary>Bare tile. Nothing is growing here.</summary>
    None,

    /// <summary>Grass. Regrows by itself on grassland.</summary>
    Grass,

    /// <summary>A bush, which yields wood.</summary>
    Bush,

    /// <summary>A tree, which yields a lot of wood.</summary>
    Tree,

    /// <summary>A carrot.</summary>
    Carrot,

    /// <summary>A pumpkin.</summary>
    Pumpkin,

    /// <summary>A sunflower.</summary>
    Sunflower,

    /// <summary>A cactus.</summary>
    Cactus,

    /// <summary>A maze hedge. You cannot move through it.</summary>
    Hedge,

    /// <summary>Treasure hidden in a maze.</summary>
    Treasure,

    /// <summary>An apple. Dinosaurs like apples.</summary>
    Apple,
}

/// <summary>What a tile is made of.</summary>
public enum Ground
{
    /// <summary>Grassland. Grass regrows here on its own; bushes and trees can be planted here.</summary>
    Grassland,

    /// <summary>Tilled soil. Carrots, pumpkins, sunflowers and cacti need this.</summary>
    Soil,
}

/// <summary>Something you can collect and spend.</summary>
public enum Item
{
    /// <summary>Hay, from harvesting ripe grass. Your first currency.</summary>
    Hay,

    /// <summary>Wood, from bushes and trees.</summary>
    Wood,

    /// <summary>Carrots.</summary>
    Carrot,

    /// <summary>Pumpkins.</summary>
    Pumpkin,

    /// <summary>Power, from harvesting the tallest sunflower in a crop.</summary>
    Power,

    /// <summary>Cactus, from harvesting a fully sorted cactus field.</summary>
    Cactus,

    /// <summary>Water. Trickles in by itself once you have the Watering unlock.</summary>
    Water,

    /// <summary>Fertiliser. Advances growth instantly.</summary>
    Fertiliser,

    /// <summary>A weird substance. Grows hedge mazes when used on a bush.</summary>
    WeirdSubstance,

    /// <summary>Bone, paid out at the end of a dinosaur run.</summary>
    Bone,

    /// <summary>Gold, found in mazes.</summary>
    Gold,

    /// <summary>An egg. Use it to become a dinosaur.</summary>
    Egg,
}

/// <summary>
/// One entry in the unlock tree. Buy them in the shop (press <c>U</c>) or, once you own
/// <see cref="Tech.Automation"/>, from your own code with <see cref="Farm.Unlock(Tech)"/>.
/// </summary>
public enum Tech
{
    /// <summary><c>while</c>, <c>for</c>, <c>do</c>, <c>break</c> and <c>continue</c>.</summary>
    Loops,

    /// <summary>Repeatable. Every drone action takes less time.</summary>
    Speed,

    /// <summary>Repeatable. Makes the farm one tile bigger in each direction.</summary>
    Expand,

    /// <summary>Variables, arithmetic, comparisons and string interpolation.</summary>
    VariablesAndOperators,

    /// <summary>The drone learns to look around: position, tile contents, inventory counts.</summary>
    Senses,

    /// <summary><c>if</c>/<c>else</c>, <c>&amp;&amp;</c>, <c>||</c>, <c>!</c> and <c>?:</c>.</summary>
    Conditionals,

    /// <summary>Tilling soil and planting carrots.</summary>
    Carrots,

    /// <summary>Planting bushes for wood.</summary>
    Woodcutting,

    /// <summary>Methods and local functions: parameters, return values, recursion.</summary>
    Methods,

    /// <summary>Watering. Wet crops grow up to twice as fast.</summary>
    Watering,

    /// <summary>Repeatable. A bigger tank means water trickles in faster.</summary>
    WaterTank,

    /// <summary>Arrays, <c>List&lt;T&gt;</c> and <c>foreach</c>.</summary>
    Collections,

    /// <summary>Pumpkins, which pay out enormously when harvested as a full square.</summary>
    Pumpkins,

    /// <summary><c>Dictionary</c>, <c>HashSet</c>, <c>Queue</c> and <c>Stack</c>.</summary>
    KeyedCollections,

    /// <summary>Sunflowers, and <see cref="Farm.Measure"/> to count their petals.</summary>
    Sunflowers,

    /// <summary>Tick counters, <see cref="Farm.Wait(int)"/> and a throughput panel.</summary>
    DebugAndTiming,

    /// <summary>Trees, which resent their orthogonal neighbours.</summary>
    Trees,

    /// <summary>Tuples, <c>switch</c> expressions and pattern matching.</summary>
    PatternsAndTuples,

    /// <summary>Cacti, and <see cref="Farm.Swap(Direction)"/> to sort them.</summary>
    Cactus,

    /// <summary><c>class</c>, <c>record</c>, <c>struct</c>, properties and your own enums.</summary>
    Types,

    /// <summary><c>interface</c>, <c>abstract</c>, <c>virtual</c>/<c>override</c> and inheritance.</summary>
    Interfaces,

    /// <summary>More than one file in <c>player/Scripts</c>, plus namespaces and access modifiers.</summary>
    FilesAndNamespaces,

    /// <summary><c>try</c>/<c>catch</c>/<c>finally</c>, <c>throw</c> and your own exception types.</summary>
    Exceptions,

    /// <summary>Buying unlocks from code.</summary>
    Automation,

    /// <summary><see cref="Farm.Survey"/>: read the whole farm in one go.</summary>
    Survey,

    /// <summary>Lambdas, <c>Func</c>/<c>Action</c> and the whole of <c>System.Linq</c>.</summary>
    LambdasAndLinq,

    /// <summary>Generic methods and types, with constraints.</summary>
    Generics,

    /// <summary>Hedge mazes, and the treasure inside them.</summary>
    Mazes,

    /// <summary>Dinosaurs. Long ones.</summary>
    Dinosaurs,

    /// <summary>Nullable reference types, <c>?.</c>, <c>??</c>, <c>required</c>, <c>init</c> and <c>with</c>.</summary>
    ModernCSharp,

    /// <summary>Companion planting for a yield bonus.</summary>
    Polyculture,

    /// <summary>Fertiliser, which advances growth on the spot.</summary>
    Fertiliser,

    /// <summary>Repeatable. More drones, and the <c>async</c>/<c>await</c> to drive them.</summary>
    DroneBay,

    /// <summary>Timed challenges from a fresh world, with personal bests.</summary>
    Records,

    /// <summary>A test project of your own, and xUnit to fill it with.</summary>
    Testing,
}

# The farm API

<!-- Generated from the code. Run: dotnet run --project src/FarmSharp.Console -- --docs -->

Everything your scripts can call. `global using static FarmSharp.Sdk.Farm;` is injected
for you, so write `Harvest();` rather than `Farm.Harvest();`.

Members you have not unlocked yet are still visible in IntelliSense - that is deliberate,
so you can see what is coming - but calling one is reported before your script runs,
naming the unlock you need.

Actions cost time and block your script until they have happened. Senses cost nothing and
return immediately.

## Yours from the start

### `void DoAFlip()`

Does a flip. Costs a little time, achieves nothing, worth it.

### `bool Harvest()`

Harvests whatever is on the current tile.

Harvesting an unripe crop destroys it and pays nothing (grass simply starts again), so it is worth asking `CanHarvest` first once you have the Senses unlock.

### `void Log(object? value)`

Writes a line to the game's log panel. This is your `Console.WriteLine`.

### `bool Move(Direction direction)`

Moves the drone one tile in the given direction. The farm wraps around: walking east off the right-hand edge brings you back on the left.

## Senses

### `bool CanHarvest()`

Whether the thing on the current tile is ripe and would pay out.

### `Entity EntityHere { get; }`

What is standing on the drone's tile.

### `Ground GroundHere { get; }`

What the drone's tile is made of.

### `int ItemCount(Item item)`

How many of an item you are holding.

### `int WorldSize { get; }`

The width and height of the farm. Tiles run from `0` to `WorldSize - 1`.

### `int X { get; }`

The drone's column, counting east from zero.

Free: reading a sense costs no time at all.

### `int Y { get; }`

The drone's row, counting north from zero.

Free: reading a sense costs no time at all.

## Carrots

### `bool Till()`

Turns grassland into soil, or soil back into grassland. Either way it clears the tile, so anything growing there is lost.

## Any of Carrots, Woodcutting, Pumpkins, Sunflowers, Cactus, Trees

### `bool Plant(Crop crop)`

Plants a crop on the current tile. Carrots, pumpkins, sunflowers and cacti need soil; bushes and trees want grassland.

## Watering

### `bool Water()`

Empties a unit of water onto the current tile. Wet ground grows crops up to twice as fast, and dries out again over time.

### `double WaterHere { get; }`

How wet the current tile is, from `0.0` (bone dry) to `1.0` (soaked).

## Debug & Timing

### `void ClearLog()`

Clears the log panel.

### `long Ticks { get; }`

How many ticks the farm has been running for.

### `void Wait(int ticks)`

Does nothing for the given number of ticks. Useful for letting a crop finish growing without spinning the processor.

## Any of Sunflowers, Cactus

### `int Measure()`

Measures whatever is on the current tile: petals on a sunflower, size of a cactus.

## Cactus

### `bool Swap(Direction direction)`

Swaps the contents of the current tile with its neighbour, and steps onto that neighbour.

## Automation

### `bool CanUnlock(Tech tech)`

Whether an unlock is available and affordable right now.

### `IReadOnlyDictionary<Item, int> CostOf(Tech tech)`

What the next level of an unlock would cost.

### `int LevelOf(Tech tech)`

How many levels of an unlock you own. Zero means you do not have it.

### `bool Unlock(Tech tech)`

Buys an unlock, if you can afford it.

## Survey

### `IReadOnlyList<TileInfo> Survey()`

A read-only snapshot of every tile on the farm, row by row.

Free, but it is a copy - the farm carries on growing while you read it.

## Any of Mazes, Dinosaurs, Fertiliser

### `bool UseItem(Item item)`

Uses an item on the current tile: weird substance on a bush, fertiliser on a crop, an egg on yourself.

## Polyculture

### `ValueTuple<Crop, int, int>? Companion()`

The crop the farm would like planted next, and where, for a yield bonus.

## Async, Concurrency & Drone Bay

### `int MaxDrones { get; }`

How many drones you may have running at once.

### `DroneHandle Spawn(Action program)`

Starts another drone running the given program.

### `DroneHandle Spawn(Func<Task> program)`

Starts another drone running the given asynchronous program.

### `void Wait(DroneHandle handle)`

Blocks until the given drone's program has finished.

## Types

`Direction`: `North`, `East`, `South`, `West`

`Crop`: `Bush`, `Carrot`, `Pumpkin`, `Sunflower`, `Cactus`, `Tree`

`Entity`: `None`, `Grass`, `Bush`, `Tree`, `Carrot`, `Pumpkin`, `Sunflower`, `Cactus`, `Hedge`, `Treasure`, `Apple`

`Ground`: `Grassland`, `Soil`

`Item`: `Hay`, `Wood`, `Carrot`, `Pumpkin`, `Power`, `Cactus`, `Water`, `Fertiliser`, `WeirdSubstance`, `Bone`, `Gold`, `Egg`

`TileInfo` is a record of `X`, `Y`, `Entity`, `Ground`, `Ripe`, `Water` and `Measure`.
`DroneHandle` names a drone you have spawned. `FarmException` is thrown only when the
farm is unreachable - ordinary gameplay failures return `false` and write to the log.

`Tech` has one value per unlock: `Loops`, `Speed`, `Expand`, `VariablesAndOperators`, `Senses`, `Conditionals`, `Carrots`, `Woodcutting`, `Methods`, `Watering`, `WaterTank`, `Collections`, `Pumpkins`, `KeyedCollections`, `Sunflowers`, `DebugAndTiming`, `Trees`, `PatternsAndTuples`, `Cactus`, `Types`, `Interfaces`, `FilesAndNamespaces`, `Exceptions`, `Automation`, `Survey`, `LambdasAndLinq`, `Generics`, `Mazes`, `Dinosaurs`, `ModernCSharp`, `Polyculture`, `Fertiliser`, `DroneBay`, `Records`, `Testing`.


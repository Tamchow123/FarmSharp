# Arrays, Lists & foreach

A collection holds several values under one name, and `foreach` walks them in order without you ever
touching an index. On this farm that means a route stops being four hard-coded `Move` calls and
becomes data you can build, log, extend and reuse. An array has a fixed length decided when you
initialise it; a `List<T>` grows and shrinks as the drone's plan changes.

## The shape of it

```csharp
int[] numbers = [1, 2, 3];
List<int> more = [4, 5];
more.Add(6);

foreach (int n in numbers)
{
    Log(n);
}
```

## On the farm

```csharp
Direction[] lap = [Direction.North, Direction.East, Direction.South, Direction.West];

List<Direction> route = [];
foreach (Direction side in lap)
{
    route.Add(side);
    route.Add(side);
}

foreach (Direction step in route)
{
    Move(step);
    if (CanHarvest()) Harvest();
}
Log($"{lap.Length} sides, {route.Count} steps");
```

The array is the plan's fixed skeleton — four sides, never three, never five — so an array is the
honest choice. The list is the plan as actually flown, which doubles each side, so it needs `Add`
and therefore `List<Direction>`. The collection expression `[...]` is the modern idiom because the
element type is already stated on the left; repeating `new Direction[] { ... }` only adds noise.

## The usual trip-up

Calling `route.Add(...)` or `route.Remove(...)` inside a `foreach` over `route` throws at runtime:
the enumerator refuses to continue over a collection that moved beneath it. Build one list, then
iterate it, or iterate with `for (int i = 0; i < route.Count; i++)` if you must mutate as you go.
The other classic is `route[route.Count]`, which is always out of range — the last element is at
`Count - 1`, and `Length` on an array behaves the same way.

## Try this

Build a `List<Direction>` that walks one full edge of the farm using `WorldSize` and a `for` loop,
log its `Count` before setting off, then follow it with `foreach`, harvesting whenever `CanHarvest()`
is true. Confirm the drone's `X` and `Y` end where you predicted.

## Read more

[Arrays - C# reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/arrays)

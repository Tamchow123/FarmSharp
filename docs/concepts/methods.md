# Methods

A method is a name for a piece of work, written once and called from anywhere. On this farm the same
three or four actions recur on every tile, and copying them into every branch of a loop is how a
script becomes unreadable and, worse, how it quietly starts paying for the same tick twice.

## The shape of it

```csharp
Tidy();

void Tidy()
{
    Harvest();
    Plant(Crop.Carrot);
}
```

## On the farm

```csharp
while (true)
{
    WorkThisTile();
    Move(Direction.East);
}

void WorkThisTile()
{
    if (CanHarvest()) { Harvest(); }
    if (!Sow(Crop.Carrot)) { Log($"no carrot at {X},{Y}"); }
}

bool Sow(Crop crop)
{
    return (GroundHere == Ground.Soil || Till()) && Plant(crop);
}
```

The drone walks east forever, and each tile is handled by one named routine. `Sow` takes the crop as
a parameter and answers a question — did it plant? — rather than assigning to some `plantedOk`
variable that the caller must remember to read; a `bool` return puts the answer where the reader is
already looking. In a top-level file these are local functions: they sit in the same file, see the
same variables, and may be declared after the code that calls them, so the interesting part stays at
the top.

## The usual trip-up

Helpers hide their cost. If `WorkThisTile` harvests and the loop body also calls `Harvest()` "just in
case", you pay two ticks and the second call rips out the seedling you just planted for nothing. The
same trap applies to movement: a helper that peeks at the tile to the north must move back, or the
loop's own `Move` will drift the drone off its row within a few passes. Before you call a method,
recognise that its ticks are your ticks — read its body once and know what it spends.

## Try this

Write `bool AtEdge(Direction heading)` that returns whether the next step in that direction would
wrap the drone around the world, using `X`, `Y` and `WorldSize`. Then use it to till exactly one row,
turn south once, and till the next row back — no counters, no duplicated `Till()` calls.

## Read more

[Local functions (C# Programming Guide)](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/local-functions)

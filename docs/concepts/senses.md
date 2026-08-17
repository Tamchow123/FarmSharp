# Senses

A sense is a read of the world as it stands right now: where the drone is, what is under it, what is in the bags. Every sense is free and instant — it costs zero ticks and never blocks — whilst every action costs time the farm spends growing without you. The drone can finally look before it leaps, which is the whole difference between a script and a routine.

## The shape of it

```csharp
Log(X);
Log(WorldSize);
Log(EntityHere);
Log(GroundHere);
Log(CanHarvest());
int hay = ItemCount(Item.Hay);
```

## On the farm

```csharp
int startHay = ItemCount(Item.Hay);
Log($"Lap begins at ({X}, {Y}) on a {WorldSize}x{WorldSize} farm, holding {startHay} hay.");

for (int step = 0; step < WorldSize; step++)
{
    Log($"({X}, {Y}): {EntityHere} on {GroundHere}, ripe = {CanHarvest()}");
    Harvest();
    Move(Direction.East);
}

int gained = ItemCount(Item.Hay) - startHay;
Log($"Back at ({X}, {Y}). The lap cost {WorldSize * 6} ticks and gained {gained} hay.");
```

This walks one full row east, wrapping back to where it started, and prints a running commentary of the tile beneath the drone before harvesting it. Reading the position and the item count into interpolated strings is the idiomatic way to instrument C# code: the values are formatted at the point of use, so there is nothing to keep in step by hand. Note that `CanHarvest()` is only reported here, never obeyed — the drone still harvests blindly. Acting on what you sense needs the Conditionals unlock, which is the natural next purchase.

## The usual trip-up

Senses are live reads, not values you own. Capturing `var here = EntityHere;` at the top of a loop and consulting it after a `Move` gives you the previous tile's contents, confidently and wrongly, because the drone has since walked away from the tile that answer described. Read the sense at the moment you need it; since it costs nothing, there is no thrift to be had in caching it. The only sensible thing to hold in a variable is a deliberate before-and-after snapshot, such as `startHay` above.

## Try this

Walk a full lap north instead of east and log `X` and `Y` at every step, then confirm from the output that the coordinates wrap round to their starting values after exactly `WorldSize` moves. Extend it to a second lap and use a variable to report the hay gained by each lap separately, so you can recognise how much the field regrew whilst you were walking it.

## Read more

[Properties (C# Programming Guide)](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/properties)

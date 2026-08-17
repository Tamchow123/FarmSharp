# Watering

A watered tile grows at up to twice its normal rate, and `WaterHere` reports how soaked the ground under the drone is, as a `double` from `0.0` to `1.0`. Water is an item like any other: it trickles into the tank at one unit every ten ticks, and each `Water()` call spends two ticks and one unit. So the interesting question is never "can I water this" but "is this the tile where that unit pays for itself".

## The shape of it

```csharp
if (WaterHere < 0.3 && ItemCount(Item.Water) > 0)
{
    Water();
}

Log(WaterHere);
```

## On the farm

```csharp
const double Dry = 0.3;

void TopUp()
{
    if (EntityHere == Entity.None) return;
    if (WaterHere >= Dry) return;
    if (ItemCount(Item.Water) == 0) return;
    Water();
}

while (true)
{
    TopUp();
    Move(Direction.North);
}
```

The drone walks a column and tops up only tiles that are both planted and genuinely drying out, and only whilst there is water in the tank. The guard clauses read as a list of reasons to walk away, which is the idiomatic C# shape for a method whose real job is deciding not to act; the alternative is three levels of nested `if` saying the same thing less clearly. Note that `&&` in the sketch short-circuits, so `ItemCount` is never consulted on a tile that is already wet.

## The usual trip-up

The tempting version is `if (ItemCount(Item.Water) > 0) Water();` on every tile of every lap. That drains a tank replenished at one unit per ten ticks in a handful of moves, and because saturation only decays over roughly five hundred ticks you spend most of those units topping up tiles that were at `0.9` anyway. Worse, watering bare grassland or a freshly harvested tile buys nothing at all: there is no crop there to grow faster. A threshold such as `0.3` concentrates a scarce resource on the tiles that have actually dried out, and leaves a reserve for the next lap.

## Try this

Plant a column of carrots, then run two laps with `Dry` set to `0.2` and two with it set to `0.8`, logging `ItemCount(Item.Water)` once per lap. Keep an eye on how quickly the tank empties in each case, and on how many carrots you actually bring in. Then try skipping bushes entirely with a check on `EntityHere` and see whether the carrots do better for it.

## Read more

[Boolean logical operators - C# reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/boolean-logical-operators)

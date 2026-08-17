# Speed

Speed buys no new syntax. It shortens every action the drone performs by roughly fifteen percent, and each level compounds on the last, so the same route simply finishes sooner. That makes it the one unlock you cannot reason about without knowing your tick budget: what a lap costs, and how much of that cost is doing nothing useful.

## The shape of it

```csharp
// Senses are free and instant:
CanHarvest();            //  0 ticks
GroundHere;              //  0 ticks
// Actions are not:
Harvest();               //  2 ticks
Move(Direction.East);    //  4 ticks
// A ten-tile lap harvesting every tile: 10 * (4 + 2) = 60 ticks.
// Grass ripens in 10, so it is ready long before the drone returns.
```

## On the farm

```csharp
int laps = 0;
while (true)
{
    for (int step = 0; step < WorldSize; step++)
    {
        if (CanHarvest())
        {
            Harvest();
        }
        Move(Direction.East);
    }
    laps++;
    Log($"Lap {laps}: {ItemCount(Item.Hay)} hay");
}
```

The drone walks one row for ever, paying the two ticks for a harvest only when the tile actually has something ripe on it. Guarding an action with a free sense is the idiomatic shape here because `CanHarvest()` costs nothing to ask and the answer is always current: there is no cheaper way to decide, and no reason to cache it. The `while (true)` loop is deliberate too, since the farm keeps growing whether or not your script is running.

## The usual trip-up

Speed has a floor. Your script has to run between one action and the next, so the drone can never
finish more than one action per tick — by about level ten every action already costs a single tick
and further levels change nothing. Past that the lever is the pace itself: `+` and turbo.

The other tempting reading is that Speed makes crops grow faster. It does not; it makes the drone quicker, and growth ticks along at its own rate regardless. The related mistake is buying Speed whilst still calling `Harvest()` unconditionally on every tile, which destroys unripe carrots and bushes for nothing and merely lets you waste ticks at fifteen percent better cadence. Fix the route and the guards first, then buy Speed to multiply a route that was already worth running.

## Try this

Count your own lap. Add an `int cost` variable that you increment by four on each `Move` and by two on each `Harvest`, log it at the end of every lap, and compare that number against `WorldSize * 6`. The gap between the two is what your conditionals are saving you, and it is the number Speed multiplies.

## Read more

[Iteration statements - for, foreach, do, and while](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/iteration-statements)

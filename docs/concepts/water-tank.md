# Water Tank

The tank grants no new C# at all. Each level adds one unit of water to your income every ten ticks, and you may buy it as many times as you can afford. The only question it asks is a numerical one: how many tiles can you keep wet at once, and your code can answer that from `ItemCount(Item.Water)`.

## The shape of it

```csharp
int stock = ItemCount(Item.Water);
double threshold = stock > 100 ? 0.75 : 0.25;

if (WaterHere < threshold)
{
    Water();
}
```

## On the farm

```csharp
double Threshold()
{
    int stock = ItemCount(Item.Water);
    if (stock > 200) return 0.9;
    if (stock > 50) return 0.4;
    return 0.0;
}

while (true)
{
    for (int i = 0; i < WorldSize; i++)
    {
        if (WaterHere < Threshold())
        {
            Water();
        }

        Move(Direction.North);
    }
}
```

The drone walks a column forever and tops up only the tiles that fall below a threshold it recomputes each time. When the tank is flush the threshold rises and every tile is held near saturation; when stock runs low it drops to zero and the drone spends nothing, letting the reserve rebuild. Reading the limit from a method rather than hard-coding `0.5` means the same script stays correct after every further tank purchase.

## The usual trip-up

Buying more tank than the drone has ticks to spend. A tile costs 2 ticks to water and 4 to walk away from, so a drone touring tiles consumes roughly one unit per six ticks: two or three levels already outpace it. Beyond that, stock climbs, the surplus does nothing, and the items would have bought a faster route or another crop unlock instead. Watch `ItemCount(Item.Water)` over a full lap before buying again — if it is still rising, you have enough.

## Try this

Log `ItemCount(Item.Water)` once per lap of your column and run for several laps. If the number grows every lap, shorten the lap or raise the top threshold to 1.0; if it falls to zero, you have found the level your current route can actually sustain.

## Read more

[Selection statements - if, if-else, and switch](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/selection-statements)

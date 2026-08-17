# Woodcutting

Bushes are the farm's second income: harvest a ripe one and you get Wood, but the tile is left bare and wants replanting. They grow on grassland, not on soil, and they take forty ticks — four times as long as grass — so a bush is a slow, deliberate investment rather than something you sweep up on every pass.

## The shape of it

```csharp
if (GroundHere == Ground.Grassland && EntityHere == Entity.None)
{
    Plant(Crop.Bush);
}
```

## On the farm

```csharp
while (true)
{
    if (GroundHere == Ground.Soil)
    {
        Till();
    }
    else if (CanHarvest())
    {
        Harvest();
    }
    else if (EntityHere == Entity.Grass || EntityHere == Entity.None)
    {
        Plant(Crop.Bush);
    }

    Move(Direction.North);
}
```

The loop keeps a whole column of grassland permanently stocked. Soil gets turned back to grass, anything ripe gets lifted — hay from grass, wood from a bush — and any tile now carrying nothing but grass gets a bush put on it. Each branch handles exactly one state of the tile, in the order that decides the others: ground first, then ripeness, then what is standing there. That flat, one-condition-per-branch shape is how C# reads best once the states multiply.

## The usual trip-up

The reflex carried over from carrots is to `Till()` first, and then `Plant(Crop.Bush)` quietly returns `false` for ever after: tilling converts grassland into soil, and soil is exactly what a bush will not accept. `Till()` is a toggle, so a second call turns it back — but it clears the tile as it goes, so a growing bush is the price.

The subtler one is waiting for `EntityHere == Entity.None` before planting. Bare grassland grows grass again the very next tick, so on grassland that condition is essentially never true; plant over the grass instead. And harvesting a bush that is not ripe destroys it and pays nothing, so always let `CanHarvest()` decide, never a tick count you guessed at.

## Try this

Pick a row and walk it with a loop, planting a bush on every grassland tile that is empty, using `X` and `WorldSize` to recognise when you have come all the way round. Then keep circling: by the time you return to the first bush, roughly `WorldSize` moves later, some of them will be ripe. Log `ItemCount(Item.Wood)` once per lap and watch how the yield settles.

## Read more

[Selection statements - if, if-else, and switch](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/selection-statements)

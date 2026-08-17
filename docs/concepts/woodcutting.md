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
        Log("Soil here. Bushes want grassland.");
        break;
    }

    if (EntityHere == Entity.None)
    {
        Plant(Crop.Bush);
    }
    else if (CanHarvest())
    {
        Harvest();
        Log($"Wood: {ItemCount(Item.Wood)}");
    }
    else
    {
        Move(Direction.North);
        Move(Direction.South);
    }
}
```

The loop keeps one grassland tile permanently stocked: plant when the tile is bare, harvest when the bush is ripe, and otherwise take a short walk so the drone is not spinning on an empty branch. Each branch handles exactly one state of the tile, and the guard clause at the top leaves early rather than nesting the rest of the body inside an `else` — that flat, one-condition-per-branch shape is how C# reads best once the states multiply.

## The usual trip-up

The reflex carried over from carrots is to `Till()` first, and then `Plant(Crop.Bush)` quietly returns `false` for ever after: tilling converts grassland into soil, and soil is exactly what a bush will not accept. Choose the ground before you plant, because nothing in your kit turns soil back. The other tax is impatience — harvesting a bush that is not ripe destroys it and pays nothing, so always let `CanHarvest()` decide, never a tick count you guessed at.

## Try this

Pick a row and walk it with a loop, planting a bush on every grassland tile that is empty, using `X` and `WorldSize` to recognise when you have come all the way round. Then keep circling: by the time you return to the first bush, roughly `WorldSize` moves later, some of them will be ripe. Log `ItemCount(Item.Wood)` once per lap and watch how the yield settles.

## Read more

[Selection statements - if, if-else, and switch](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/selection-statements)

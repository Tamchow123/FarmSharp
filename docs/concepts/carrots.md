# Carrots

Grass and bushes grow whether you turn up or not; carrots are the first crop that exists only because you put it there. A carrot needs soil beneath it, so you till the tile first, and a ripe carrot pays one carrot and leaves the ground bare, so you must replant. That turns the drone's job into a proper cycle rather than a walk with a scythe.

## The shape of it

```csharp
if (GroundHere == Ground.Grassland)
{
    Till();             // grassland -> soil, and clears whatever stood here
}

Plant(Crop.Carrot);     // refuses unless the ground is already soil
```

## On the farm

```csharp
while (true)
{
    if (CanHarvest()) Harvest();

    if (EntityHere == Entity.None)
    {
        if (GroundHere == Ground.Grassland) Till();
        Plant(Crop.Carrot);
    }

    Move(Direction.North);
}
```

Each pass over a tile does at most one useful thing: lift a ripe carrot, then, if the tile is now bare, prepare it and sow it. Tilling and planting are guarded by senses rather than attempted blindly, which is the idiomatic shape here — `GroundHere` and `EntityHere` are enum values you compare with `==`, they cost nothing to read, and every action you skip is ticks the rest of the farm spends growing.

## The usual trip-up

The two failures are mirror images. Calling `Plant(Crop.Carrot)` on grassland does nothing except burn two ticks, because carrots will not take root without soil; and calling `Till()` at the top of every loop wipes the half-grown carrot standing on that tile, then flips the soil back to grassland for good measure. `Till()` is a toggle *and* a clearance, so only reach for it when `GroundHere == Ground.Grassland` and the tile is bare.

## Try this

Plant a full row rather than a single tile: hold the drone's starting column in a variable, then loop until `X` comes back round to it, harvesting and replanting as you go. Movement wraps, so `WorldSize` steps east returns you home. Log `ItemCount(Item.Carrot)` once per lap and watch the number climb.

## Read more

[Enumeration types (C# reference)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/enum)

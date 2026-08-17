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
    if (GroundHere == Ground.Grassland)
    {
        Till();
    }
    else if (CanHarvest())
    {
        Harvest();
    }
    else if (EntityHere == Entity.None)
    {
        Plant(Crop.Carrot);
    }

    Move(Direction.North);
}
```

Each pass over a tile does at most one useful thing: break the ground the first time, lift a ripe carrot when there is one, and otherwise sow the bare soil. Note the order — the ground question comes first, because it is the one that decides whether the other two make sense. Tilling and planting are guarded by senses rather than attempted blindly, which is the idiomatic shape here: `GroundHere` and `EntityHere` are enum values you compare with `==`, they cost nothing to read, and every action you skip is ticks the rest of the farm spends growing.

## The usual trip-up

Reaching for `EntityHere == Entity.None` to decide whether to till. On grassland that is never true, because grass creeps back onto bare ground the very next tick — so the loop walks the field for ever without breaking a single clod. Ask `GroundHere` when the question is about the ground and `EntityHere` when it is about the crop.

The other two failures are mirror images. Calling `Plant(Crop.Carrot)` on grassland does nothing except burn two ticks, because carrots will not take root without soil; and calling `Till()` unconditionally wipes the half-grown carrot standing on that tile, then flips the soil back to grassland for good measure. `Till()` is a toggle *and* a clearance.

## Try this

Plant a full row rather than a single tile: hold the drone's starting column in a variable, then loop until `X` comes back round to it, harvesting and replanting as you go. Movement wraps, so `WorldSize` steps east returns you home. Log `ItemCount(Item.Carrot)` once per lap and watch the number climb.

## Read more

[Enumeration types (C# reference)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/enum)

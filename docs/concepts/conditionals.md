# Conditionals

A conditional runs a block only when a boolean expression is true. On this farm that boolean is
usually a sense: `CanHarvest()` costs nothing and tells you whether the tile under the drone is
worth the two ticks. Without a guard, an endless harvest loop spends its life destroying grass that
was three ticks from ripe.

## The shape of it

```csharp
if (!CanHarvest())
{
    Move(Direction.East);
}
else
{
    Harvest();
}
```

## On the farm

```csharp
int picked = 0;
int skipped = 0;

while (true)
{
    if (!CanHarvest())
    {
        skipped++;
        Move(Direction.East);
        continue;
    }

    Harvest();
    picked++;
    string mood = picked > skipped ? "ahead" : "behind";
    Log($"({X}, {Y}) picked {picked}, skipped {skipped} - {mood}");
    Move(Direction.East);
}
```

The drone circles one row forever, harvesting only ripe tiles and stepping over the rest. The early
`if (!CanHarvest())` is a guard clause: it deals with the uninteresting case and leaves the loop
body flat, so the thing you actually came here to do sits at the outer indentation level rather than
buried two braces deep. Note what `?:` is doing - choosing a *value* for `mood`, nothing more.

## The usual trip-up

Because `Harvest()` and `Move()` both return `bool`, a line like
`bool done = CanHarvest() ? Harvest() : Move(Direction.East);` compiles cleanly, and people write it
to look clever. It is not an expression that computes anything; it is two actions wearing a
disguise, and the discarded `bool` proves it. Reserve `?:` for picking between two values and use
`if`/`else` when the branches perform work.

## Try this

Walk the whole farm - `Move(Direction.East)` wraps at `X == WorldSize - 1`, so drop south one row
each time `X` comes back to `0` - and harvest only where `CanHarvest()` is true. Then tighten the
guard with `&&` so you skip any tile where `EntityHere == Entity.Bush`, and log `ItemCount(Item.Hay)`
once per lap to see whether the run is paying.

## Read more

[Selection statements - if, if-else, and switch](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/selection-statements)

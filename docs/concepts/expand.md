# Expand

Expand buys land, not language: each purchase adds one row and one column, up to twelve by twelve, and you may buy it again and again. Nothing about your syntax changes, but every routine that assumed a three by three farm quietly becomes wrong. The defence is to write code that asks the farm how big it is instead of remembering.

## The shape of it

```csharp
var size = WorldSize;      // 3 today, 12 if you keep buying

for (var i = 0; i < size; i++)
{
    Move(Direction.East);  // the edge wraps, so this ends where it began
}
```

## On the farm

```csharp
var before = ItemCount(Item.Hay);

for (var row = 0; row < WorldSize; row++)
{
    for (var step = 0; step < WorldSize; step++)
    {
        if (CanHarvest())
        {
            Harvest();
        }
        Move(Direction.East);
    }
    Move(Direction.North);
}

Log(ItemCount(Item.Hay) - before);
```

Moving east `WorldSize` times wraps the drone back to the column it started in, so one extra step north lands it cleanly on the next row; repeat that `WorldSize` times and every tile has been stood on exactly once, ending where you began. Reading the bound from `WorldSize` rather than a literal is the idiomatic choice here for the same reason you would write `array.Length` instead of `10`: the bound belongs to the data, not to your memory of it.

## The usual trip-up

The obvious mistake is `for (var i = 0; i < 3; i++)`, which works beautifully until the moment you buy Expand and then stops covering the last column, drifting a little further out of alignment on every lap. The subtler one is timing: a lap on a four by four farm is nearly twice the ticks of a three by three, so each tile is revisited far less often and grass may have been ripe and waiting for a long while. Guard the harvest with `CanHarvest()` rather than assuming ripeness, and expect your yield per lap to rise whilst your yield per tick does not.

## Try this

Run the lap above on your current farm and note the number it logs. Buy one Expand, run exactly the same script again without editing a character, and compare: the count should grow, and the drone should still finish on its starting tile. If it does not, something in your script still believes the farm is three wide.

## Read more

[Iteration statements - for, foreach, do, and while](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/iteration-statements)

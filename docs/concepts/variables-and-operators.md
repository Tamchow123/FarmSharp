# Variables & Operators

A variable is a named box with a fixed type; an operator is the arithmetic you do to what is in it.
On this farm they are how you keep score whilst the drone is busy: how many tiles you have worked,
how many ticks that cost, how far through a lap you are. Nothing here senses the world — this is
pure bookkeeping, which is exactly why it is cheap and instant.

## The shape of it

```csharp
int laps = 0;              // explicit type, when you want to be plain about it
var side = "north";        // var: the right-hand side already says "string"
laps++;                    // increment by one
laps += 3;                 // compound assignment
var isDone = laps >= 4;    // a comparison is just a bool value you can store
Log($"{side}: {laps} laps, done = {isDone}");
```

## On the farm

```csharp
var side = 8;
var steps = 0;
var ticks = 0;

for (var i = 0; i < side; i++)
{
    Harvest();
    Move(Direction.North);
    steps++;
    ticks += 6;                        // Harvest costs 2 ticks, Move costs 4
    var atColumnEnd = steps % side == 0;
    Log($"step {steps}/{side} - {ticks} ticks spent, wrapped = {atColumnEnd}");
}

Log($"Column done in {ticks} ticks, {(double)ticks / steps} ticks per tile.");
```

The drone harvests a tile, walks north, and records what that cost, one line of commentary per step.
`var` is idiomatic here because `0` and `steps % side == 0` already announce `int` and `bool`; repeating
the type buys nothing and reads as noise. Interpolation with `$"..."` keeps the values inline where a
reader expects them, rather than scattered through concatenation.

## The usual trip-up

`var ticks = 0;` makes an `int`, so `ticks / steps` is integer division: 27 ticks over 8 tiles reports 3,
not 3.375, and it truncates silently rather than complaining. Force one side to floating point —
`(double)ticks / steps` — before you divide, not after, because casting the already-truncated result
just preserves the wrong answer. `var` is inference, not weak typing: the type is chosen once at the
declaration and never changes.

## Try this

Walk a full lap of an eight-by-eight farm as thirty-two single steps with a counter, harvesting each
tile as you go. Log `steps % 8` every step and watch it cycle 1..7,0 — that zero is the moment you would
want to turn, which is the hinge every routing routine you write later will swing on.

## Read more

[Arithmetic operators (C# reference)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/arithmetic-operators)

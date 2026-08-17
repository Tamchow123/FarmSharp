# Loops

A loop repeats a block of statements without you writing them out again. On this farm that is the
difference between a script that harvests one tile and clocks off, and a drone that works a shift:
the crops keep growing whether or not your code is running, so the useful script is the one that
never finishes.

## The shape of it

```csharp
while (true)              // keep going until something stops us
{
    Harvest();
    Move(Direction.East);
    // continue; would jump straight to the next lap
    // break;    would walk out of the loop for good
}
```

## On the farm

```csharp
while (true)
{
    Harvest();
    Move(Direction.North);
    Harvest();
    Move(Direction.East);
    Harvest();
    Move(Direction.South);
    Harvest();
    Move(Direction.West);
    Log("lap complete");
}
```

Each pass harvests the four tiles of a two-by-two block and returns the drone to where it started,
so the next pass finds the grass regrown. Writing `while (true)` here is not sloppiness: an endless
shift is the honest shape of the problem, and saying so plainly beats inventing a condition that is
never false anyway. Anything written after such a loop is unreachable, and the compiler will say so.
Press X when you want the shift to end.

## The usual trip-up

Dropping the braces. `while (true)` followed by two indented statements binds only the *first* one
as the body, so the drone harvests the same tile forever and never moves — the indentation lies
about the behaviour. Brace every loop body, even a single statement, and the mistake cannot happen.
A stray semicolon, `while (true);`, is the same trap wearing a different hat.

## Try this

Start with a loop that only calls `Harvest()` and `Move(Direction.East)` and let it run. The drone
walks off the eastern edge, wraps round to the western one, and keeps sweeping the same row —
confirm that with a `DoAFlip()` in the body so each step is unmistakable. Counting laps needs a
counter, which is why `for` loops arrive properly with Variables & Operators.

## Read more

[Iteration statements - for, foreach, do, and while](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/iteration-statements)

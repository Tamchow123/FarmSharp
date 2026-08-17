// Loops, Senses, Conditionals, Methods. A local function is the idiomatic helper in a
// top-level-statements file, and it may be declared after the code that calls it.

while (true)
{
    WorkThisTile();
    Move(Direction.East);
}

void WorkThisTile()
{
    if (CanHarvest())
    {
        Harvest();
    }
}

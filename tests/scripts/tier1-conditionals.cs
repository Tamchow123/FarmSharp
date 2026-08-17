// Loops, Senses, Conditionals. The first script that stops destroying unripe grass.

while (true)
{
    if (CanHarvest())
    {
        Harvest();
    }

    Move(Direction.East);
}

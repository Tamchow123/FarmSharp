// Loops, Variables & Operators, Senses, Conditionals, Arrays, Lists & foreach.

Direction[] lap = [Direction.East, Direction.East, Direction.North];

while (true)
{
    foreach (var step in lap)
    {
        if (CanHarvest())
        {
            Harvest();
        }

        Move(step);
    }
}

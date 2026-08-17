// Loops, Variables & Operators, Senses, Conditionals, Woodcutting.

while (true)
{
    if (CanHarvest())
    {
        Harvest();
    }

    if (EntityHere == Entity.Grass)
    {
        Plant(Crop.Bush);
    }

    Move(Direction.East);
}

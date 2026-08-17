// Loops, Variables & Operators, Senses, Conditionals, Carrots.

while (true)
{
    if (GroundHere != Ground.Soil)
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

    Move(Direction.East);
}

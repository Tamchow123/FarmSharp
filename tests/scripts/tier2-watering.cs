// Loops, Variables & Operators, Senses, Conditionals, Watering.

while (true)
{
    if (CanHarvest())
    {
        Harvest();
    }

    if (WaterHere < 0.3 && ItemCount(Item.Water) > 0)
    {
        Water();
    }

    Move(Direction.East);
}

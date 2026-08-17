// Loops, Variables & Operators, Senses. Reading is free; acting on what you read comes next.

var steps = 0;

while (steps < WorldSize)
{
    Log($"({X}, {Y}) holds {EntityHere} on {GroundHere}");
    Harvest();
    Move(Direction.East);
    steps++;
}

Log($"hay so far: {ItemCount(Item.Hay)}, ripe here: {CanHarvest()}");

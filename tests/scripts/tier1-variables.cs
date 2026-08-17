// Loops plus Variables & Operators.

var laps = 0;

while (laps < 20)
{
    Harvest();
    Move(Direction.East);
    laps++;

    Log($"lap {laps}");
}

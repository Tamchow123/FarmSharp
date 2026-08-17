// Rejected even at tier 2: switch and patterns are the Tuples, Switch & Patterns unlock.

switch (EntityHere)
{
    case Entity.Grass:
        Harvest();
        break;
    default:
        Move(Direction.East);
        break;
}

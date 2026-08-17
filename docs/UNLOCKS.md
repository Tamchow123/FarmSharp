# Unlocks

<!-- Generated from the code. Run: dotnet run --project src/FarmSharp.Console -- --docs -->

Everything the shop sells today. Press `U` in game to buy, `?` to see what an
unlock grants before you spend. Later tiers are in [ROADMAP.md](ROADMAP.md); the game
already knows their names, so writing C# from a later tier tells you which unlock it
belongs to.

## Tier 1

| Unlock | Cost | Repeats | On the farm | In C# |
| --- | --- | --- | --- | --- |
| [Conditionals](concepts/conditionals.md) | 25 Hay | no | - | if and else; &&, \|\| and !; the ?: conditional operator |
| [Expand](concepts/expand.md) | 30 Hay | yes, to level 9 (x1.8 each) | +1 to the width and height of the farm, up to 12 | - |
| [Loops](concepts/loops.md) | 10 Hay | no | - | while; for; do; break; continue |
| [Senses](concepts/senses.md) | 25 Hay | no | X, Y and WorldSize; CanHarvest(); EntityHere and GroundHere; ItemCount(item) | - |
| [Speed](concepts/speed.md) | 20 Hay | yes, to level 10 (x1.7 each) | -15% action time per level, compounding, down to one tick per action | - |
| [Variables & Operators](concepts/variables-and-operators.md) | 15 Hay | no | - | int, bool, string, double, var; arithmetic including %, ++ and +=; comparisons; string interpolation |

## Tier 2

| Unlock | Cost | Repeats | On the farm | In C# |
| --- | --- | --- | --- | --- |
| [Arrays, Lists & foreach](concepts/collections.md) | 30 Wood + 30 Carrot | no | - | T[] and List<T>; foreach; indexing, Count and Length; collection expressions |
| [Carrots](concepts/carrots.md) | 50 Hay | no | Till() to turn grassland into soil and back; Plant(Crop.Carrot) | - |
| [Methods](concepts/methods.md) | 40 Hay + 10 Wood | no | - | methods and local functions; parameters and return values; recursion |
| [Water Tank](concepts/water-tank.md) | 40 Carrot + 20 Wood | yes, to level 10 (x1.6 each) | +1 water per income tick, per level | - |
| [Watering](concepts/watering.md) | 60 Carrot + 20 Wood | no | Water() and WaterHere; water income of one unit every ten ticks | - |
| [Woodcutting](concepts/woodcutting.md) | 40 Hay + 10 Carrot | no | Plant(Crop.Bush), which yields wood | - |

Repeatable unlocks are priced at `round(base * growth^level)`, so each level costs more
than the last. The cost shown above is the first level.


# The Farmer Was Refactored

An offline terminal game that teaches you idiomatic C# by making you automate a farm with real C#
code. A drone works a grid; you write the program it runs; harvesting pays items; items buy unlocks;
unlocks give you more farm and more language, one idea at a time.

You write in your own editor. The game compiles your ordinary `.cs` files with Roslyn and runs them.
There is no in-game editor, no scripting dialect and no `.csx` — the point is that the text your IDE
understands is the text the game runs.

```
╭─Farm  5x5───────────────────────────╮ ╭─Inventory────────────╮
│  4 , , , , ,                        │ │ Hay              137 │
│  3 , " , , ,                        │ │ Carrot            12 │
│  2 . c . C .                        │ ╰──────────────────────╯
│  1 . . C . .                        │ ╭─Status───────────────╮
│  0 @, , " , ,                       │ │ Script       running │
│    0 1 2 3 4                        │ │ Compile     compiled │
│                                     │ │ Tick           4,213 │
│ @ drone  , " grass  c C carrot      │ │ Pace          10 tps │
╰─────────────────────────────────────╯ ╰──────────────────────╯
```

## Running it

You need the .NET 10 SDK (or newer). On Windows, use Windows Terminal rather than the legacy console
host — the old one mangles colour and resizing.

```powershell
dotnet run --project src/FarmSharp.Console
```

or `.\run.ps1` on Windows, `./run.sh` on macOS and Linux. Both pass any extra arguments straight
through.

| Flag | What it does |
| --- | --- |
| `--slot <n>` | which save slot to use (default 1) |
| `--new` | start a fresh game, ignoring the slot |
| `--free-play` | turn the unlock gate off: write any C# you like |
| `--dev` | grant every unlock for sale and a pile of items |
| `--ascii` | draw with the plainest possible characters |
| `--tps <n>` | ticks per second at start-up |
| `--scripts <path>` | use a different folder for your `.cs` files |
| `--saves <path>` | use a different folder for save slots |
| `--smoke` | render one frame of every view, then exit |
| `--docs` | regenerate `docs/UNLOCKS.md` and `docs/API.md` |

## Playing it

1. The game opens on a 3×3 field of grass with the drone at the bottom left.
2. Open `player/Scripts/Main.cs` in your editor. It already contains three statements.
3. Change it and save. The game recompiles and reruns it within a moment.
4. Press `U` to spend what you have harvested. Each unlock shows a short concept card explaining the
   idea, one idiomatic way to use it, the usual trip-up, and something to try.
5. Keep going. The ladder runs from `while` loops to LINQ, generics, pattern matching and async.

Keys: `R` run/restart · `X` stop · `A` auto-restart on save · `U` shop · `H` help and concept cards ·
`+`/`-` speed · `T` turbo · `S` save · `L` load · `N` new farm (keeps unlocks) · `Q` quit (saves).

Actions cost ticks; senses are free. The farm keeps growing whether or not your script is running.
Harvesting something unripe destroys it and pays nothing — which is exactly why the Senses unlock is
worth buying.

## Layout

```
src/FarmSharp.Sdk/       the API you code against; zero dependencies
src/FarmSharp.Engine/    simulation, unlocks, gate, compiler, saves; knows nothing about drawing
src/FarmSharp.Console/   the Spectre.Console host: rendering, keys, file watching
player/                  your project. Your code lives in player/Scripts
tests/                   xUnit, plus the sample scripts the gate is tested against
docs/                    design, decisions, roadmap, unlock and API references, concept cards
saves/                   JSON save slots (gitignored)
```

The one rule that matters: **the engine never references Spectre.Console or `System.Console`.** It
publishes an immutable `WorldSnapshot` once per tick; the console project is a thin renderer over
that. A test enforces it, so a browser or GUI front end could be added later without touching the
engine.

## Extending it

Read [`CLAUDE.md`](CLAUDE.md) first — it has the "adding an unlock" checklist and the conventions.
[`docs/DESIGN.md`](docs/DESIGN.md) covers the architecture, threading, tick model, save format and
gating approach. [`docs/ROADMAP.md`](docs/ROADMAP.md) is the ordered list of what comes next.
[`docs/PROMPTS.md`](docs/PROMPTS.md) has ready-made prompts for later sessions.

```powershell
dotnet build FarmSharp.sln
dotnet test tests/FarmSharp.Engine.Tests
```

## Provenance

This is an homage to *The Farmer Was Replaced*, which is where the shape of the idea comes from: a
drone, a grid, code you write yourself, and unlocks that hand you one new concept at a time. Every
line of text, every mechanic's detail and every balance number here is original. Nothing is copied.

# Your farm

This folder is yours. The game compiles everything in `Scripts/` and runs it.

## Getting going

From the repository root:

```powershell
dotnet run --project src/FarmSharp.Console
```

or `.\run.ps1` on Windows, `./run.sh` elsewhere.

Then open `Scripts/Main.cs` in VS Code, Visual Studio or Rider and change something. Save it. The
game notices within about a fifth of a second, recompiles, and — unless you have turned that off
with `A` — restarts your drone.

`Player.csproj` exists so your editor understands the farm API: IntelliSense, go-to-definition, red
squiggles as you type. The game never builds it. Running it on its own just tells you to start the
game instead.

## The workflow

1. Edit `Scripts/Main.cs`. It uses top-level statements, so there is no `class` and no `Main` — just
   write the statements you want the drone to run.
2. Save.
3. Watch the log along the bottom of the game. It shows compiler errors, gate messages, whatever you
   pass to `Log(...)`, and anything the farm wants to tell you.
4. Press `U` when you have harvested enough to buy something.

You never write `using` directives or `Farm.` — `GlobalUsings.cs` mirrors exactly what the game
injects, including `global using static FarmSharp.Sdk.Farm;`.

## Keys

| Key | What it does |
| --- | --- |
| `R` | run or restart your script |
| `X` | stop it |
| `A` | toggle whether saving a file restarts the script |
| `U` | the unlock shop (arrows, `Enter` to buy, `?` for details, `Esc` to close) |
| `H` | help, and the concept cards you have earned |
| `+` / `-` | change the pace |
| `T` | turbo |
| `S` / `L` | save / load |
| `N` | a fresh farm, keeping your unlocks and inventory |
| `Q` | quit, saving first |

## Things that will bite you once

- **Harvesting something unripe destroys it and pays nothing.** Grass just starts growing again;
  a carrot is simply gone. This is why the Senses unlock and `CanHarvest()` are worth buying early.
- **Actions cost time and senses do not.** `Move` is four ticks, `Harvest` and `Plant` are two,
  `Till` is four. `CanHarvest()`, `X`, `EntityHere` and the rest are free and instant. Always ask
  before acting.
- **The farm keeps growing whether or not your script is running.** A script that stops is a drone
  standing still in a field that carries on without it.
- **Movement wraps.** Walking east off the right-hand edge brings you back on the left.
- **`Till()` clears the tile.** It is a toggle *and* a clearance, so tilling a growing carrot
  destroys it.

## Unlocks and the gate

Everything in `Farm` is visible in IntelliSense from the start, so you can see what is coming. If
you use something you have not bought yet, the game tells you before it compiles:

```
Main.cs(4,5): 'CanHarvest()' needs the Senses unlock (25 Hay). Press U to buy it.
```

That is a nudge rather than a sandbox — `--free-play` turns it off entirely if you would rather just
write C#.

## Flags

| Flag | What it does |
| --- | --- |
| `--free-play` | no gate: write any C# you like |
| `--dev` | every unlock currently for sale, and a pile of items |
| `--new` | start again from scratch |
| `--slot <n>` | a different save slot |
| `--ascii` | the plainest possible drawing |
| `--tps <n>` | a different starting pace |

Saves live in `saves/slot-<n>.json` at the repository root. They are gitignored, autosaved every
thirty seconds and on quit, and written atomically, so a crash cannot leave you half a farm. Your
code is **not** in the save — it lives here, where you can put it under version control yourself.

## When nothing happens after you save

- Look at the log. A gate message or a compiler error will be sitting there.
- Check `A` — if auto-restart is off, saving only compiles. Press `R` to run.
- Some editors write the file twice. The game waits for the writes to settle and takes the last one.
- If the display looks mangled on Windows, use Windows Terminal rather than the legacy console host,
  or pass `--ascii`.
- If the window is too small the game says so rather than drawing over itself. Make it bigger and it
  carries on.

## Where to look things up

- [`docs/API.md`](../docs/API.md) — every member of `Farm`, generated from the same comments your
  IntelliSense shows
- [`docs/UNLOCKS.md`](../docs/UNLOCKS.md) — the shop, with costs and what each unlock grants
- [`docs/concepts/`](../docs/concepts/) — the concept cards, also browsable in game with `H`

# FarmSharp — Design

*The Farmer Was Refactored* — an offline terminal game that teaches idiomatic C# by making you
automate a farm with real C# code, compiled and run by the game with Roslyn.

This document is deliberately short. It records the architecture, the threading and tick models,
the save format and the gating approach. Rationale for individual judgement calls lives in
[DECISIONS.md](DECISIONS.md).

---

## 1. Architecture

Four assemblies plus the player's own project.

```
FarmSharp.Sdk       zero dependencies. The public API the player codes against.
FarmSharp.Engine    simulation, unlocks, gate, compiler, script host, saves. References Sdk + Roslyn.
FarmSharp.Console   Spectre.Console host: rendering, keys, file watcher, CLI. References Engine.
Player              the player's project. References Sdk only. Never built by the game.
```

**Architecture rule (hard).** `FarmSharp.Engine` never references `Spectre.Console` or
`System.Console`. The engine publishes an immutable `WorldSnapshot` once per tick and accepts
commands; the console project is a thin renderer and input layer over that. A different renderer
(browser, GUI) can be added later without touching the engine. A unit test asserts the engine
assembly has no reference to Spectre.Console and that no engine source file writes to
`System.Console`.

### Dependency direction

```
Console ──▶ Engine ──▶ Sdk
                 └───▶ Microsoft.CodeAnalysis.CSharp
Player  ──────────────▶ Sdk
```

### How the player's code reaches the engine

The Sdk exposes `static class Farm` with every game verb. `Farm` holds a process-wide
`IFarmRuntime` binding, set by the engine through `FarmRuntimeBinding.Bind(...)`. Every `Farm`
member forwards to that runtime; if nothing is bound it throws `FarmException` telling the reader
to run the game instead.

The player's compiled assembly is loaded into a *collectible* `AssemblyLoadContext` whose `Load`
returns `null`, so `FarmSharp.Sdk` resolves from the default context. That means the script and the
engine share the same `Farm` statics — which is the whole trick that makes `Harvest()` work with no
boilerplate.

Which drone is calling is resolved by the engine, not the Sdk: `DroneContext.Current` is an
`AsyncLocal<DroneRuntime>` so it flows across `await` as well as plain threads.

---

## 2. Tick model

The simulation advances in **ticks**. Default 10 ticks per second, adjustable at runtime; turbo mode
runs ticks as fast as the machine allows with rendering throttled to ~10 fps.

Internally the engine counts **time units**, 16 to a tick (`TimeUnits.PerTick`). All costs, growth
and water are integer arithmetic in these units, so the simulation is exactly reproducible — no
floating-point drift.

### Action costs (base, in ticks)

| Action | Ticks | Units |
| --- | --- | --- |
| `Move` | 4 | 64 |
| `Till` | 4 | 64 |
| `Swap` | 4 | 64 |
| `DoAFlip` | 3 | 48 |
| `Harvest` | 2 | 32 |
| `Plant` | 2 | 32 |
| `Water` | 2 | 32 |
| `UseItem` | 2 | 32 |

Senses (`X`, `CanHarvest()`, `Measure()`, `Survey()`, `ItemCount()`, …) are free and never block.

The repeatable **Speed** unlock multiplies every action cost by `0.85^level`, rounded to the nearest
time unit and floored at one unit.

A drone receives sixteen units of budget each tick and *banks* whatever is left over when an action
finishes, capped at one tick's worth. That is what the fine resolution buys: a move costing 54 units
genuinely averages 3.375 ticks rather than rounding up to four every single time. Ten such moves take
34 ticks, not 40, and a test asserts exactly that.

The floor is one action per tick, and it is not the rounding — it is the round trip. The script
thread is released only after the tick that completed its action, so it cannot submit twice within
one tick however cheap the action is. Speed therefore stops helping once the slowest action costs
sixteen units or fewer, which happens at level 10; that is why `MaxLevel` is 10 and not 20. Past
that point the lever is the tick rate itself (`+` and turbo), not the drone.

`Wait(n)` is exactly `n` ticks and is not affected by Speed.

### Growth

Every growing tile accumulates growth units each tick:

```
gain = PerTick + PerTick * water / WaterScale      // 16..32 units, i.e. up to x2 at full water
```

Water is stored as an integer 0..1000 and evaporates by a fixed amount per tick. Ripeness is
`growth >= ticksToGrow * PerTick`.

Growth times at default speed (ticks): grass 10, bush 40, carrot 30, sunflower 50, cactus 50,
pumpkin 60, tree 100.

### Tick order (matters)

Within one tick the simulation does, in order:

1. advance the world — growth, water evaporation, grass regrowth, passive income;
2. advance each drone — spend time units, apply the effect of any action that finished;
3. publish the new `WorldSnapshot`;
4. release the script threads whose actions finished.

Step 3 before step 4 guarantees that a script waking up from `Move(...)` immediately sees its new
`X`/`Y` in the snapshot.

### Determinism

Randomness comes from one injectable `DeterministicRandom` (xoshiro-style, 64-bit state) per world,
used only on the simulation thread. Its state is a single `ulong` that goes straight into the save
file, so a loaded game continues the same sequence. Given a seed and a sequence of actions, the
world is exactly reproducible — which is what the tests rely on.

`SimulationMode.Lockstep` (used by tests and headless runs) only advances a tick when some drone is
busy or has work pending, which removes the last source of timing variance.

---

## 3. Threading model

Three kinds of thread. All world mutation happens on exactly one of them.

| Thread | Owns | Blocks? |
| --- | --- | --- |
| Simulation | the entire `World`, `Inventory`, tech levels | never |
| Script (one per drone) | nothing; only submits requests | yes, on its own action |
| Render / input (console host) | terminal | never on the engine |

An action from a script becomes an `ActionRequest`, is handed to the drone's single-slot mailbox,
and the script thread blocks on that request's `ManualResetEventSlim` until the simulation has spent
the ticks and applied the effect. The result (`bool`, `int`, …) is written by the simulation thread
before the event is set, so the hand-off is a clean release/acquire pair.

Senses never block: they read the latest published `WorldSnapshot` through a single volatile
reference swap.

### Stopping a script

Every run gets a `CancellationTokenSource`. Blocking calls wait with the token. In addition, a
`CSharpSyntaxRewriter` injects `ScriptGuard.Tick()` at the top of every loop body, method body and
local-function body before compiling, so `while (true) { }` with no API calls at all still stops
promptly. `ScriptGuard.Tick()` is a single volatile bool read that throws `ScriptStoppedException`
(an `OperationCanceledException`). `Thread.Abort` is never used; a script that ignores cancellation
simply keeps its thread until the process exits, and the host reports it.

To keep diagnostics exact, the engine compiles **twice**: once from the original trees to collect
diagnostics the player sees, and — only if that succeeded — once from the rewritten trees to emit.
The rewriter never inserts a newline, so line numbers match in both.

---

## 4. Script pipeline

```
player/Scripts/*.cs
      │  FileSystemWatcher, 150 ms debounce (editors save twice)
      ▼
  read files ──▶ SyntaxGate  ──▶ friendly gate diagnostics ("'while' needs the Loops unlock")
      │                │
      │                ▼ (clean)
      ├──▶ CSharpCompilation over original trees ──▶ compiler diagnostics + friendly hints
      │                │
      │                ▼ (no errors)
      ├──▶ CancellationRewriter ──▶ CSharpCompilation ──▶ Emit to MemoryStream (+ portable PDB)
      │
      ▼
  collectible AssemblyLoadContext ──▶ Assembly.EntryPoint ──▶ dedicated background thread
```

* Ordinary `.cs` files, top-level statements in `Main.cs`. **No** Roslyn Scripting API, no `.csx` —
  the point is that a real IDE understands the code.
* `OutputKind.ConsoleApplication`, `LangVersion.Latest`, nullable enabled, warnings surfaced but not
  errors, `OptimizationLevel.Debug` with a portable PDB so exceptions carry player line numbers.
* References: every assembly in `AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")`, plus
  `FarmSharp.Sdk`.
* A generated syntax tree injects the same global usings the IDE sees (`System`,
  `System.Collections.Generic`, `System.Linq`, `System.Threading.Tasks`, `FarmSharp.Sdk`,
  `static FarmSharp.Sdk.Farm`) so `player/GlobalUsings.cs` and the game agree.
* Entry points supported: `void`, `int`, `Task`, `Task<int>`.
* Before the *Files & Namespaces* unlock only `Main.cs` compiles; other files produce a friendly
  gate diagnostic rather than a wall of compiler errors.
* `Console.Out`/`Console.Error` are redirected to the game log by the **console host** (not the
  engine), so a stray `Console.WriteLine` in player code cannot corrupt the live display.
* Log output is rate limited per message key.

---

## 5. Unlocks and the gate

Unlocks are **data**. One `TechDefinition` per unlock carries: id, tier, display name, one-line
summary, prerequisites, a cost curve, the game grants, and the path of its concept card.
`TechCatalogue` is the single list. Adding an unlock is a checklist (see `CLAUDE.md`), not surgery.

Cost curves are `Cost(level) = round(base * growth^level)` per item, so repeatable unlocks escalate
without special-casing.

### The gate

`SyntaxGate` runs before compilation and produces `Main.cs(4,1): 'while' needs the Loops unlock
(10 Hay). Press U to buy it.`

Two mechanisms:

1. **Syntax.** A map `SyntaxKind → Tech` (`SyntaxTechMap`). Kinds absent from the map are always
   allowed. This is the safe inversion of an allowlist: forgetting to list a kind produces a
   permissive gate, never a false positive on legal code. A few modifier keywords (`abstract`,
   `virtual`, `override`, `async`, `required`, `partial`) are mapped the same way.
2. **Semantics.** A `SemanticModel` catches what syntax cannot: calls to `Farm` members the player
   does not own yet (`CanHarvest()` before *Senses*), the `System.Linq` namespace, and which
   collection types are permitted. `Plant(Crop.Carrot)` also checks the *argument* — planting a bush
   names *Woodcutting*, planting a carrot names *Carrots*.

The gate is a nudge, not a sandbox. When unsure, allow. `--free-play` turns it off entirely.
A test matrix runs every script in `tests/scripts/` against every tier and asserts both the
acceptances and the exact unlock named in each rejection.

### Concept cards

Buying an unlock shows a card from `docs/concepts/<id>.md`: what the concept is, minimal syntax, a
farm-flavoured example, a common mistake, a "try this", and a link to learn.microsoft.com. `H`
browses them all later. Cards are plain Markdown read from disk at runtime, so they can be edited
without rebuilding.

---

## 6. Saves

`saves/slot-<n>.json`, `System.Text.Json`, enums written as strings so new enum members never break
an old file.

```jsonc
{
  "Version": 1,
  "Tick": 4213,
  "RandomState": 10917248716239812,
  "World": { "Size": 4, "Tiles": [ { "G": "Grassland", "E": "Grass", "Grow": 96, "Water": 0 } ] },
  "Drones": [ { "X": 2, "Y": 1 } ],
  "Inventory": { "Hay": 137, "Carrot": 12 },
  "Techs": { "Loops": 1, "Speed": 3 },
  "Stats": { "TotalTicks": 92100, "Harvests": 4120 },
  "Settings": { "TicksPerSecond": 10, "AutoRestart": true, "Ascii": false }
}
```

* Tiles are stored row-major, `Size * Size` of them, with short property names.
* Atomic write: serialise to `slot-n.json.tmp`, then `File.Move(..., overwrite: true)`.
* Autosave every 30 seconds and on quit; `S` saves manually; multiple slots via `--slot n`.
* **Saves must never break.** `SaveMigrator` holds an ordered chain of `ISaveMigration` steps; the
  loader applies every step from the file's version up to `SaveFormat.Current`. A missing `Version`
  is treated as 0. Each migration gets a round-trip test. Player code is *not* in the save — it
  lives in `player/Scripts`.
* `N` (new world) resets the grid and drone but keeps unlocks and statistics.

---

## 7. Terminal UI

Spectre.Console, one `Live` display, rebuilt from a `WorldSnapshot` at 15 fps. The render loop never
blocks the simulation and the simulation never waits for the renderer.

```
┌───────────────────────────┬──────────────────┐
│                           │ Inventory        │
│        the farm           ├──────────────────┤
│      (grid + legend)      │ Status           │
│                           ├──────────────────┤
│                           │ Shop / Help      │
├───────────────────────────┴──────────────────┤
│ Log                                          │
└──────────────────────────────────────────────┘
```

Cells are two characters wide: a glyph plus colour, with young/ripe variants (`,`/`"` grass, `c`/`C`
carrot, `b`/`B` bush …), a dotted background for Soil, a blue tint when watered, and the drone drawn
as a bright `@` over the top. Axis coordinates and a legend are always visible.

Modal views (shop, help, concept card) are rendered *inside* the same live layout rather than with
Spectre prompts, so nothing ever fights over the terminal. Keys are read on their own thread into a
queue and drained once per frame.

If the terminal is smaller than 96×30 the host says so plainly instead of corrupting the layout.

Keys: `R` run/restart · `X` stop · `A` auto-restart · `U` shop · `H` help · `+`/`-` speed ·
`T` turbo · `S` save · `L` load · `N` new world · `Q` quit.

CLI: `--slot n` `--new` `--free-play` `--dev` `--ascii` `--tps n` `--scripts <path>` `--smoke`.

---

## 8. Testing strategy

xUnit, `tests/FarmSharp.Engine.Tests`, all deterministic through seeds and lockstep mode.

* growth, ripeness and yields; water multiplier; grass regrowth
* movement wrap-around; hedges later
* action costs and Speed scaling
* unlock purchase, affordability and cost escalation
* the gate accept/reject matrix over `tests/scripts/*.cs`
* save round-trip and every migration
* headless integration: compile a sample script, run N ticks in lockstep, assert the inventory
* architecture guard: engine references neither Spectre.Console nor `System.Console`
* `--smoke` starts the host, renders one frame and exits 0

---

## 9. Deliberate non-goals

No in-game editor. No Roslyn Scripting or `.csx`. No web server, TypeScript or game engine. No
network access and no telemetry. No `Thread.Abort`. No game logic in the console project. Nothing
outside the renderer writes to the console.

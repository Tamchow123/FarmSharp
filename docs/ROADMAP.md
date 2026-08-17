# Roadmap

Ordered. Each phase is done when the build and tests are green on a clean clone, saves still load,
`UNLOCKS.md`, `API.md`, the concept cards and this file are up to date, and there is a changelog
entry at the bottom.

The `Tech` enum, the gate and `TechCatalogue.DisplayName` already know about every unlock below, so
writing C# from a later tier gets a message naming the unlock it belongs to rather than a wall of
compiler errors. Delivering a tier means filling in the simulation, the catalogue entry, the concept
card and the tests.

## Phase 0 — the whole spine, tiers 0–2 (done)

- [x] Solution, four projects, warnings-as-errors for `src/` and `tests/` only
- [x] SDK: full `Farm` surface with XML docs, enums, `TileInfo`, `DroneHandle`, `FarmException`
- [x] Simulation: time units, deterministic RNG, blocking action requests, per-tick snapshot
- [x] Grass, bushes, carrots; till, plant, water; wrap-around movement
- [x] Data-driven unlock tree with cost curves and prerequisites
- [x] Gate: syntax map, semantic checks, friendly diagnostics naming the unlock and its cost
- [x] Roslyn pipeline: in-memory compile, collectible load context, cancellation rewriter
- [x] Versioned JSON saves, atomic writes, migration chain, autosave, slots
- [x] Spectre.Console host: grid, inventory, status, shop, help, concept cards, log
- [x] File watcher with debounce, auto-restart, CLI flags, `--smoke`
- [x] Concept cards for every tier 0–2 unlock
- [x] 180 tests including the gate accept/reject matrix and an architecture guard
- [x] `README`, `CLAUDE.md`, `DESIGN`, `DECISIONS`, `ROADMAP`, generated `UNLOCKS`/`API`, `PROMPTS`

## Phase 1 — tier 3

- [ ] **Pumpkins** (`Plant(Crop.Pumpkin)`): ripe pumpkins occasionally rot and need replanting;
      harvesting an *n*×*n* square of ripe pumpkins pays roughly *n*³, which rewards checking the
      whole square before touching any of it
- [ ] **Dictionaries, Sets, Queues & Stacks**: `Dictionary`, `HashSet`, `Queue`, `Stack`,
      `TryGetValue`, `KeyValuePair` — gate entries exist, needs catalogue entry and card
- [ ] **Sunflowers** (`Plant(Crop.Sunflower)`, `Measure()` = petals 7–15): harvesting the sunflower
      with the most petals among those grown pays Power; any other pays very little
- [ ] **Debug & Timing** (`Ticks`, `Wait()`, `ClearLog()`): plus a per-run statistics panel showing
      items per thousand ticks; `GameStats` already tracks the run, the panel is not drawn yet
- [ ] **Trees** (`Plant(Crop.Tree)`): more wood than a bush but slower with orthogonally adjacent
      trees, which invites checkerboard planting with `%`
- [ ] **Tuples, Switch & Patterns**: tuples and deconstruction, `switch` statement and expression,
      `is`, relational and property patterns — gate entries exist
- [ ] Later Speed levels also cost Power; later Expand levels also cost Wood and Carrots

## Phase 2 — tier 4

- [ ] **Cactus** (`Plant(Crop.Cactus)`, `Measure()` = size 0–9, `Swap()`): harvesting a cactus while
      the whole field is sorted — each cactus no larger than its north and east neighbours —
      harvests them all. `Swap()` is already implemented in the simulation
- [ ] **Classes, Records & Structs**, **Interfaces & Polymorphism**, **Files & Namespaces**,
      **Exceptions**: gate entries and multi-file compilation exist; each needs a catalogue entry,
      a concept card and a sample script
- [ ] **Automation** (`Unlock()`, `CanUnlock()`, `CostOf()`, `LevelOf()`): the shop from code. The
      SDK members and the `ITechShop` plumbing exist; `Unlock` must become a simulation command so a
      script cannot buy mid-tick
- [ ] Richer uncaught-exception reporting once Exceptions is owned

## Phase 3 — tier 5

- [ ] **Survey** (`Survey()`): already implemented, needs a catalogue entry and a card
- [ ] **Lambdas & LINQ**, **Generics**, **Nullable & Modern C#**: gate entries exist
- [ ] **Mazes**: `UseItem(Item.WeirdSubstance)` on a bush grows a hedge maze with treasure in it;
      hedges block movement (`Move` already returns `false` for them); reaching the treasure pays
      Gold; using the substance on the treasure relocates it for more
- [ ] **Dinosaurs**: `UseItem(Item.Egg)` turns the drone into a dinosaur head, apples spawn, each
      apple eaten lengthens the tail, moving into your own tail ends the run and pays Bones
      proportional to length²

## Phase 4 — tiers 6–7 and polish

- [ ] **Polyculture** (`Companion()`), **Fertiliser** (`UseItem(Item.Fertiliser)`)
- [ ] **Async, Concurrency & Drone Bay** (repeatable): `Spawn()`, `Wait(handle)`, `MaxDrones`.
      `DroneContext` is already an `AsyncLocal` and the simulation already advances a list of
      drones, so this is mostly the host and the shared-state teaching
- [ ] **Records**: timed challenges from a fresh world, personal bests saved
- [ ] **Testing** (stretch): scaffold a `player/Tests` project and teach xUnit
- [ ] Emoji glyph theme behind a setting, off by default
- [ ] Shop paging and search once there are forty unlocks
- [ ] A statistics view: items per thousand ticks, time to each unlock, a history graph
- [ ] An optional browser renderer over `WorldSnapshot`, to prove the architecture rule pays

## Changelog

- **Phase 0** — the whole spine: SDK, simulation, gate, Roslyn pipeline, saves, terminal UI, tiers
  0–2 with their concept cards, 180 tests, and the documentation set. Closed with a review pass
  that hardened the save path against files it cannot read, stopped the gate from rejecting
  `out var`, made the long views scroll rather than crop at 82x24, and put a test behind every
  concept card's worked example so none of them can quietly stop farming.

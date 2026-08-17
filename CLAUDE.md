# CLAUDE.md

Working notes for anyone — human or model — changing this repository.

## What this is

An offline terminal game that teaches idiomatic C# by making the player automate a farm with real
C# code. The player writes ordinary `.cs` files in their own editor; the game compiles them in
memory with Roslyn and runs them against a tiny SDK. Harvesting pays items, items buy unlocks, and
unlocks hand out farm abilities and language features one at a time.

The player is a computer science graduate with about a year of professional C#. Not a beginner, but
he wants the full ladder from the basics — so early unlocks are cheap and the ladder climbs all the
way to LINQ, generics, pattern matching and async.

## The architecture rule

**`FarmSharp.Engine` never references `Spectre.Console` or `System.Console`.**

The engine publishes an immutable `WorldSnapshot` once per tick and accepts commands. The console
project is a thin renderer and input layer over that, and holds no game rules. `ArchitectureTests`
enforces both halves of this, including a source scan for console writes. If you need to say
something to the player from the engine, write to `GameLog`.

## Running and testing

```powershell
dotnet build FarmSharp.sln
dotnet test tests/FarmSharp.Engine.Tests
dotnet run --project src/FarmSharp.Console                 # play
dotnet run --project src/FarmSharp.Console -- --dev --new  # play with everything unlocked
dotnet run --project src/FarmSharp.Console -- --smoke      # render every view once, exit 0
dotnet run --project src/FarmSharp.Console -- --docs       # regenerate UNLOCKS.md and API.md
```

`docs/UNLOCKS.md` and `docs/API.md` are generated. Editing them by hand is pointless: `DocsTests`
compares them against the generator and fails if they drift.

## Adding an unlock

This is a checklist, not surgery. In order:

1. **Enum.** Add a value to `Tech` in `src/FarmSharp.Sdk/Enums.cs` if it is not already there, with
   an XML doc comment. Never remove or renumber existing values — saves store names, but the enum is
   part of the player-facing API.
2. **Definition.** Add a `TechDefinition` to `TechCatalogue`: tier, name, one-line summary, base
   cost, `CostGrowth` and `MaxLevel` if repeatable, `Requires` for progressive disclosure, the game
   and language grants (these appear in the shop's `?` panel and in `UNLOCKS.md`), and the concept
   card path.
3. **Game grant.** If it changes the simulation, add the rule where it belongs — `CropRules` for
   what grows and what it pays, `Simulation` for what an action does, `ActionCosts` for what it
   costs. Enforce ownership in the simulation with `_state.Techs.Owns(...)` and a friendly throttled
   log line; gameplay never throws.
4. **SDK surface.** If it adds a `Farm` member, add it to `Farm`, `IFarmRuntime`,
   `DroneRuntime` and `FarmRuntimeDispatcher`, with XML docs on the public member. `TechTests`
   fails if a public `Farm` member has no entry in `FarmMemberTechMap`.
5. **Gate.** Map the syntax kinds to the unlock in `SyntaxTechMap`, the SDK members in
   `FarmMemberTechMap`, and anything semantic (collection types, namespaces) in `SyntaxGate`. Add a
   readable name to `SyntaxTechMap.Names` for anything a player will actually type. Remember the map
   is a *required-tech* map: kinds that are absent are permitted, which is the safe direction.
6. **Concept card.** Write `docs/concepts/<id>.md` with the standard sections: title, "The shape of
   it", "On the farm", "The usual trip-up", "Try this", "Read more". British English, original
   writing, a real learn.microsoft.com link. `ConceptCardTests` compiles the "On the farm" example
   against exactly the unlocks its reader owns — a card that shows code the game would reject fails
   the build.
7. **Sample script.** Add `tests/scripts/tierN-<name>.cs` and its row in `GateTests.Accepted`, so
   both the acceptance and the "names the missing unlock" direction are covered.
8. **Tests.** Simulation rules get deterministic tests in lockstep mode. Anything with a number in
   it gets a test with that number in it.
9. **Docs.** Run `--docs`. Tick the item in `docs/ROADMAP.md`. Add a line to the changelog at the
   bottom of the roadmap.
10. **Saves.** If the save shape changed, bump `SaveFormat.Current`, add an `ISaveMigration` to the
    chain in `SaveMigrator`, and add a test that an old file still loads.

## Conventions

- **British English everywhere** — UI text, docs, comments, and user-facing identifiers
  (`Item.Fertiliser`, `Colour` in prose). `ConceptCardTests` checks the cards.
- **No console writes outside the renderer.** See the architecture rule.
- **No breaking SDK changes.** The player's code must keep compiling. If a member has to change,
  keep the old one working — an obsolete overload that forwards is better than a broken save file's
  worth of scripts.
- **Saves never break.** Bump the version, add a migration, test it. A player who cannot load their
  farm has lost the game, not a feature.
- **Gameplay failures do not throw.** They log a friendly, rate-limited line and return `false`.
  `FarmException` is only for "you are not in the game".
- **Keep files small.** One idea per file. No god objects. If a class is growing a second
  responsibility, split it before adding the third.
- **Minimal dependencies.** Spectre.Console, Microsoft.CodeAnalysis.CSharp and xUnit. Nothing else,
  and nothing at all in the SDK.
- **No `Thread.Abort`.** Cancellation is cooperative: a token on every blocking call, plus the
  `ScriptGuard.Tick()` the `CancellationRewriter` injects into loop and method bodies.
- **Determinism.** One seeded `DeterministicRandom` per world, used only on the simulation thread.
  All time and growth arithmetic is integer. Tests run in `SimulationMode.Lockstep`.
- **Comments earn their place.** Say why, not what. The code says what.

## Definition of done for a phase

- `dotnet build FarmSharp.sln` and `dotnet test` green on a clean clone.
- A save written by the previous build still loads, with a migration if the format changed.
- `UNLOCKS.md` and `API.md` regenerated; concept cards written; `ROADMAP.md` ticked.
- A short changelog entry at the bottom of `ROADMAP.md`.
- The first-run experience still works: fresh clone, `dotnet run`, edit `Main.cs`, save, watch it go.

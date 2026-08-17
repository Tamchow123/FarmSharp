# Decisions

Judgement calls that are not obvious from the code, and would otherwise be re-litigated every
session. Anything here is changeable — it is written down so that changing it is a decision rather
than an accident.

## Platform

**Target `net10.0`.** Both .NET 9 and .NET 10 SDKs are installed; 10 is the newest LTS. Roslyn is
pinned to `Microsoft.CodeAnalysis.CSharp` 5.0.0, which is the version that understands the C# the
.NET 10 compiler does, so `LanguageVersion.Latest` means the same thing in the game as in the IDE.

**A classic `.sln`, not `.slnx`.** The .NET 10 SDK now defaults to `.slnx`; the brief asked for
`FarmSharp.sln`, and tooling support for the old format is still broader. `GamePaths` looks for
either when it hunts for the repository root.

## Time and determinism

**Sixteen time units to a tick, and a drone banks its leftovers.** The brief said Speed must never
take an action below one tick, and also that fractional costs should keep Speed meaningful. Counting
in whole ticks makes the second impossible: a four-tick move at −15% would round to either three
ticks or four, so half the levels would do nothing at all. Counting in sixteenths, and carrying the
remainder of a finished action into the next one, makes the fraction real — a 54-unit move averages
3.375 ticks, and ten of them take 34 ticks rather than 40. `SimulationTests` asserts that number.

**Speed's real ceiling is the round trip, not the rounding, and `MaxLevel` is 10 because of it.**
The script thread is released only after the tick in which its action completed, so it cannot submit
two actions inside one tick however cheap they are. Once the slowest action costs sixteen units or
fewer — level 10 — buying more Speed changes nothing, and a test pins that floor down. Beyond it the
lever is the tick rate (`+`, or turbo), not the drone. An earlier draft of this document claimed
Speed stayed useful for twenty levels; measuring it showed otherwise.

**Banked credit expires after one idle tick.** The carry is capped at one tick's worth so a drone
cannot bank a fortune and then burst, and it is dropped once the drone has stood still for two ticks
running, so a pause between scripts never buys the next action a discount. One idle tick is
tolerated because that is the window the script thread needs to wake up and ask for the next thing.

**splitmix64 rather than `System.Random`.** The whole generator state is one `ulong`, which goes
straight into the save file. Restoring a seeded `System.Random` would have meant replaying every
draw ever made.

**Turbo is capped at 1000 ticks per second, not unbounded.** Truly unbounded ticking is pointless
here: the script thread has to wake, run and submit the next action between ticks, so past a few
hundred ticks per second the simulation just spins while the world races ahead of the drone. A
hundredfold speed-up feels instant and leaves the machine usable.

**`SimulationMode.Lockstep`.** In real time the world ticks whether or not a script is running,
which is right for play and useless for tests. In lockstep the simulation only advances when a drone
is busy or has work queued, which removes the last source of timing variance. Every test uses it.

## The gate

**A required-tech map, not a per-tier allowlist.** The brief describes an allowlist of syntax kinds
per unlock. Implemented literally, forgetting a kind blocks legal code — a false positive, which is
the worst failure this feature has. Inverted, `SyntaxTechMap` maps only the kinds that *need* an
unlock, and everything absent is permitted. Forgetting an entry makes the gate more permissive,
never less. The brief's own instruction, "when unsure, allow", says the same thing.

**One complaint per unlock.** A script using `if` five times should say "you need Conditionals"
once, at the earliest place, not five times. Capped at six complaints overall.

**`Plant` is gated on its argument.** `Plant(Crop.Bush)` names Woodcutting and `Plant(Crop.Carrot)`
names Carrots, because the member alone cannot tell you which. A non-constant argument is allowed
through; the simulation then refuses politely at run time.

**`return` is not gated.** It belongs to Methods on paper, but `return;` inside `if` at the top
level of a script is natural and correct, and reporting it would be a false positive on code the
player is entitled to write.

## The script pipeline

**Two compilations.** Diagnostics come from the player's untouched syntax trees, so every line and
column is exactly what they wrote. Only once that is clean does the cancellation rewrite happen and
a second compilation emit. The rewrite inserts no newlines either, so runtime stack traces line up
too — but the two-pass approach means correctness does not depend on that.

**Cancellation is a generation number in an `AsyncLocal`, not a `bool`.** A plain flag has a hole: a
script that swallows the stop exception keeps a thread alive, and starting the next run clears the
flag, so the zombie carries on burning a core. `ScriptGuard` compares the caller's generation with
the current one instead, so anything left over from a previous run unwinds at its next guard.
`AsyncLocal` rather than `[ThreadStatic]` so membership flows across `await` and `Task.Run`, which
the Drone Bay will need.

**`IFarmRuntime` is internal; a dispatcher resolves the drone.** `Farm` is bound once, for the life
of the process, to a `FarmRuntimeDispatcher` that works out which drone is calling — the one flowing
in `DroneContext`, or the primary drone of the current run. Binding once means the collectible load
context holding the player's assembly is never reached into, and the player's IntelliSense is not
cluttered with plumbing.

**The load context's `Load` returns `null`.** Everything, `FarmSharp.Sdk` in particular, resolves
from the default context. That is what makes the player's `Harvest()` reach the same statics the
engine bound at start-up.

## The host

**`Console.Out` is redirected by the console project, after Spectre has been created.** Reading
`AnsiConsole.Profile.Width` once forces Spectre to capture the real standard output; only then is
`Console.Out` pointed at the game log. Doing the redirection in the engine would have broken the
architecture rule, and doing it before Spectre initialised would have sent the display into the log.

**Modal views are rendered inside the live layout.** Shop, help and concept cards are just different
renderables in the same `Live` display, not Spectre prompts. Nothing ever fights over the terminal
and the simulation is never blocked waiting for input.

**A cell is two characters: the tile glyph plus a space, or `@` plus the tile glyph when the drone
is there.** Both are exactly two columns wide, so the grid never shifts, and you can still see what
the drone is standing on. All glyphs are plain ASCII by default; `--ascii` additionally switches the
panel borders to ASCII.

**Running `player/Player.csproj` directly prints the signpost and then throws.** The brief asked for
both: a `FarmException` with a specific message from any `Farm` member outside the game, and a plain
message when the project is run. A `[ModuleInitializer]` in `player/Bootstrap.cs` prints the message
before `Main` runs; the exception follows. Putting the initializer in the player's project rather
than the SDK keeps the SDK free of any console use at all.

## Content and balance

**A `Water Tank` unlock exists.** The brief mentions it inside the Watering row; it is a separate
repeatable `Tech` so the shop, the cost curve and the save format all handle it without
special-casing.

**Water income is one unit every ten ticks, plus one per tank level.** Enough that watering is a
real choice about where to spend it, not enough to water everything.

**Repeatable costs grow ×1.7 (Speed), ×1.8 (Expand) and ×1.6 (Water Tank).** Hay income scales with
the area of the farm, so Expand partly pays for itself; it is priced highest for that reason.

**`--dev` grants only Hay, Wood, Carrot and Water.** Ten thousand of every item made the inventory
panel taller than the farm.

## Documentation

**`UNLOCKS.md` and `API.md` are generated and tested.** `DocsGenerator` builds them from
`TechCatalogue` and from the SDK's own XML comments; `DocsTests` fails if the checked-in files have
drifted. Two sources of truth for the same table is how a reference goes stale.

**Concept cards are Markdown read from disk at runtime.** They can be edited and reread — the file
watcher clears the cache — without rebuilding the game. The cards were drafted in parallel against a
shared template and then verified mechanically: `ConceptCardTests` compiles each card's "On the
farm" example against exactly the unlocks its reader owns, so a card can never show code the game
would refuse to run.

## Testing

**Test parallelisation is disabled for the whole assembly.** `Farm` binds to one runtime per
process, so two games must never run at once.

**The `--smoke` path renders every view, not one.** A single frame only ever exercised whichever
view happened to be open. `RenderingTests` drives the same code at four terminal sizes, including
one that is deliberately too small.

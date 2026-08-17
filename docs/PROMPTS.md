# Prompts

Paste one of these at the start of a later session. They assume the repository is the working
directory and that the model can read files and run `dotnet`.

---

## 1. The next roadmap item

> Read `CLAUDE.md`, `docs/ROADMAP.md` and `docs/DESIGN.md`. Implement the next unchecked item(s):
> **&lt;name&gt;**. Follow the "adding an unlock" checklist in `CLAUDE.md` exactly — enum, catalogue
> definition, simulation rule, SDK surface, gate entries, concept card, sample script in
> `tests/scripts` plus its row in `GateTests.Accepted`, tests, `--docs`, roadmap tick. Keep saves
> loading: if the save shape changes, bump `SaveFormat.Current`, add a migration and test it. Do not
> break the SDK for scripts I have already written. Finish with a summary of what changed, how to
> try it in game, and anything you had to decide (record those in `docs/DECISIONS.md`).

---

## 2. A bug or a feel report

> While playing I hit this: **&lt;describe what you did and what happened&gt;**. Reproduce it with a
> headless test first — `TestGame` in `tests/FarmSharp.Engine.Tests` runs a script in lockstep mode,
> which is deterministic. If you cannot reproduce it headlessly, say so and reason from the code
> instead of guessing. Then fix it, add the regression test, run the whole suite, and tell me what
> actually caused it rather than what you changed.

---

## 3. A balance pass

> Play-test tiers **&lt;X&gt;** to **&lt;Y&gt;** with headless runs at the default pace. Write a
> throwaway test or script that starts a fresh game, runs a plausible player script for each tier,
> and reports the ticks and wall-clock seconds to afford each unlock in turn. Report the table.
> Then adjust `BaseCost`, `CostGrowth` and the growth times in `CropRules` so that an experienced
> programmer is never grinding for more than a couple of minutes per unlock, and reaching Carrots
> from a fresh save takes about ten minutes including reading the cards. Update the numbers in
> `docs/DECISIONS.md` if the reasoning changes, regenerate the docs, and keep the tests green.

---

## 4. A new content idea

> Add **&lt;mechanic&gt;** as a new unlock at tier **&lt;N&gt;**. Design it in `docs/DESIGN.md`
> first: what it grants on the farm, what it grants in C#, how it interacts with what already
> exists, and which existing unlock it should require. Say briefly why that pairing teaches the
> concept rather than merely gating it. Wait for me to agree with the design, then implement it
> following the "adding an unlock" checklist in `CLAUDE.md`.

---

## 5. A review pass

> Review this repository for problems, and do not add features. Cover, in order: threading and race
> conditions around `Simulation`, `ScriptHost` and the snapshot hand-off; the save format, including
> whether every migration still applies cleanly and whether anything writes a field the reader
> ignores; gate false positives — compile every script in `tests/scripts` and every "On the farm"
> example in `docs/concepts` against the unlocks their reader owns and report anything the gate
> would wrongly reject; and the first-run experience on a clean clone, including a terminal that is
> too small and a `player/Scripts/Main.cs` that does not compile. Fix what you find, add regression
> tests, and report what was actually broken rather than what you tidied.

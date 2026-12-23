# CLAUDE.md — Working Agreement

You are helping build a ground-up, generational village-builder / survival sim (a spiritual successor to *Banished*). This file is your standing instructions for **how** to work. The **what** lives in `DESIGN.md`; the engineering **standards** live in `METHODOLOGY.md`.

## Before anything
1. **Read `DESIGN.md` §0–§5 in full at the start of every session** — what this is, the
   Non-Negotiables, the pillars, the architecture, the build order, the open decisions. That is
   the design, and it is short enough to actually read.
   - **Then §6 (Progress Tracker)** for where the project is — one line an item — and **§7 (Decisions Log)**, the
     newest entries, ten a lane, for how it got there lately.
   - **⚠️ The log's history is in `docs/decisions/`, verbatim — 1,478 entries when D1069 moved it out of a DESIGN.md
     grown to 3.6 MB — and is meant to be *searched*, not read front to back** (D159 — the old instruction said "in
     full", and the doc outgrew it months ago). When you touch a system, grep the log for it —
     `grep -rn "D737" DESIGN.md docs/decisions`: the reasoning behind almost every number in this game is in there,
     and re-deriving it from scratch is how a decision gets quietly reversed. **"§7" anywhere means the live section
     and that folder together.**
2. **Read `METHODOLOGY.md`** — it governs phasing, spec-first work, testing/QA, error logging, versioning, and CI. Follow it.
3. **`§4` is the live roadmap and `§6` is the live status.** If they disagree, that is a bug in
   the docs — say so. They disagreed for six weeks before D159 noticed.
4. For any non-trivial system, read (or write) its spec in `specs/` before coding — spec first, then tests, then implementation (METHODOLOGY §2).
   - **⚠️ Check the spec's status line against the suite, not just against itself.** Five specs
     claimed "not started" or "in progress" for systems that had shipped, one of them for the
     slice merged that morning (D159). A spec that lies about its own status is worse than no
     spec, because it is read at exactly the moment a session is trying to orient.

## Two tracks — systems and art (D710, Joe's: *"1 systems track and 1 art track"*)
On 2026-11-07 six branches were in flight at once: two answered the same open call without knowing it, and three
decisions were numbered D700. These rules exist so that cannot happen again.

| | **Systems** | **Art** |
|---|---|---|
| **Where** | the main checkout, `D:\Projects\bclone` | the standing worktree `.claude/worktrees/art` — never a new one |
| **Branch** | one `slice/<thing>` at a time, cut from `main` | `art`, forever |
| **Numbers** | `Dnnn` in DESIGN §7, archived in `docs/decisions/` | `Annn` in DESIGN §7, archived in `docs/decisions/` (A1–A11 are the terrain shader) |
| **Files** | everything except the art lane's | only the table in HANDOFF's 🅿️ ART section |
| **Merges** | `--no-ff` into `main` at Joe's word, then the branch is deleted | `--no-ff` into `main` when Joe approves a piece, then `git merge main` into `art` at once |

- ⛔ **One session per track at a time.** A bug Joe finds while a slice is open goes onto that slice's branch as its
  own commit. No new worktree or side session for it. If a second systems session is truly needed, it waits.
- ⛔ **Claim an open call before building it.** Your first commit writes *"🔨 being built on `<branch>`"* on its
  ⏸️ line in HANDOFF. Read the ⏸️ list for that marker before you start anything.
- ⛔ **Never a placeholder number.** Take the next free D (or A) when you write the entry. The tracks cannot collide,
  and inside a track only one branch is open.
- **Systems merge first** when both are waiting. Before cutting a new slice, check `git branch --no-merged main`.
  Anything other than `art` and the slice you are about to finish is a mess to raise with Joe, not to work around.

## Everything you see is painted (A561, Joe, 2026-12-21: *"yeah dawg, we gotta paint everything ... it should go into the process to always paint a new element once mocks are approved"*; this wording approved with *"Yes, that rule"*)
> **Everything you see is painted.** Any new thing on the map or in the windows (a building, an animal, an object, an icon) isn't
> finished until it's painted as watercolour in Photoshop. The order is always: the art lane mocks it, you approve the mock, then
> it's painted. Systems may put in a plain stand-in so a feature can work and be played before its painting is ready. But that
> thing stays on the open list, marked "awaiting paint", until the painting is in the game. Nothing is ever called done while
> it's still drawn in code.

- What stays drawn (tools, not the world): selection outlines, range rings, the brush preview, text.
- It binds both lanes. What is still drawn in code is listed in `specs/art-inventory.md`.

## The prime directive
The game has six **Non-Negotiables** (DESIGN.md §1) — legibility, meditative pace, no combat, people-not-spreadsheet stories, generational time as core loop, traceable-over-clever. **These are constraints on every feature.**

If a request — from Joe or your own inference — would violate a Non-Negotiable, **stop and flag it before implementing.** Example: implementing a Civ-style abstract-research-points tech tree would violate legibility/diegesis; the correct design is the knowledge-based tree in DESIGN.md §2.7. When in doubt, ask.

## How to build
- **Respect the build order (DESIGN.md §4).** Do NOT build pillars in parallel. Phase 0 is a single-villager vertical slice, and it must pass its success test before Phase 1 begins. Resist the urge to scaffold everything at once.
- **Determinism is architectural, not optional.** Fixed-timestep tick loop, sim fully decoupled from rendering, no wall-clock time in sim logic, seeded RNG only, no uncontrolled float nondeterminism in sim-critical paths. Write a determinism test early (same seed + same inputs ⇒ identical state) and keep it green.
- **Data-driven from day one.** No hardcoded content — buildings, resources, jobs, recipes, biomes, and tech nodes live in data files. Assume a modder will want to touch them.
- **One shared cost field** for pathfinding and labor catchment (DESIGN.md §2.6). Do not build two competing travel-cost systems.
- **Test sim logic** (METHODOLOGY §3). Sim code is pure and deterministic — prefer TDD: failing test from the spec, then implement. The determinism test stays green forever; a regression there is a P0 bug. No phase merges without its Definition of Done met.
- **Log richly** (METHODOLOGY §4). Structured, leveled, tick-stamped. Never swallow exceptions — catch, log with context, then handle or fail loudly.
- **Keep it legible in code, too.** Favor clear, inspectable systems over clever ones, matching the game's own philosophy. Small reviewable changes over giant diffs.
- **⛔ NOTHING DERIVABLE INCREMENTALLY MAY BE REBUILT PER TICK OR PER FRAME. Keep the index and
  maintain it where the state changes.** *Joe's rule, 2026-09-10.* This is the one that would have
  caught **every** performance regression this project has had, and each was found by accident:
  `Footprint.Covers` building the whole tile list to answer about one tile (**suite 4m55s → 9m**,
  D329); `IsHarvest` scanning 9,600 tiles inside a per-trip loop (**six minutes to eleven**, D179);
  the zone wash stepping every visible quarter-tile when a byte per tile already said whether there
  was anything there (**80% of the frame**, D338). ⭐ The shape to copy is already here three
  times: `ZoneMap._groundByOwner` / `_tilesByOwner`, `ZoneMap.Edits`, and `SimWorld.TerrainGeneration`
  — *a monotonic counter is the cheapest honest answer to "has this changed since I last
  looked?"* ⚠️ **A derived index is never hashed** (D335): it restates the state, it is not
  a second fact about the village. ⚠️ **This is not a zero-allocation rule and must not be
  read as one.** The sim ticks at `target_ticks_per_second: 0.75`; GC pressure has never been the
  problem here and pooled buffers shared across ticks are a determinism hazard, which is a far worse
  bug than the one they would prevent.

## Verification — before saying anything is done

⛔ **All four, every time. "The tests passed" is not a verdict on this project.**
⭐ **One written exception, for the suite only (D846, Joe: *"yes, edit claude.md for the suite rule"*; ⭐ amended at D1378 —
asked *"should the suite also run whenever the game's view code changes (src/Kith.Game/*.cs)? Painting-only changes would still
skip it"*, Joe answered *"yes"*, then *"Yes, write it"*):** it runs when

```bash
git diff --quiet <last-green> HEAD -- src/Kith.Sim tests data Directory.Build.props Kith.sln VERSION .editorconfig 'src/Kith.Game/*.cs'
```

exits **1**. When it exits **0**, the suite is skipped and the record says so — *"suite skipped: no sim, data, test or view-code
file differs from `<last-green>` (its suite N / 0 / 5)"* — never silently, never on a guess. `<last-green>` is the commit named in
the last §7 entry that ran the suite; on a merge of `art` into `main`, it is `main`'s tip. The determinism test is never
exempted by hand: it is skipped only when that diff is empty. The view build, the probe and the goldens grep still run
every time. ⚠️ **A `data/` edit is not art** — a palette or icon row there runs the suite. ⚠️ **Nor is a view `.cs` edit**
(D1378): four test files read the game's code (`BrushPreviewTests`, `FamilySigilTests`, `LegibilityTests`, `WordsTests`), and
CI on `main` went red at `b1f31e73`, four pushes running, because an art commit skipped the suite under the old list. Keep the quotes:
git's `*` crosses folders, so `'src/Kith.Game/*.cs'` takes every view file, a subfolder's too, and a painting none.

```bash
dotnet test Kith.sln -c Release --nologo -v q   # the suite, including determinism, in Release as CI runs it
dotnet build src/Kith.Game/Kith.Game.csproj
KITH_PROBE_WIDTHS=1 "$GODOT" --headless --path src/Kith.Game
grep -rn "[0-9]\{15,\}" tests/Kith.Sim.Tests/*.cs   # the goldens, before and after
```

- ⭐ **The suite runs in Release, as CI does** (`.github/workflows/ci.yml`; D1309, Joe: *"switch the local tests to release"*).
  Proven before the switch on one commit (`ea1d6224`): 3,218 / 0 / 5 in both, the ten determinism tests green in both, no
  golden moved — Release 12m35s, Debug 17m33s. ⚠️ A `--no-build` run after it needs `-c Release` too, or it runs the last
  Debug DLL. The view build and the probe are unchanged: they are their own commands.
- ⛔ **`dotnet build Kith.sln` does NOT compile the game** (D11), and `dotnet test` already builds
  the solution — so the second line is the one that matters and it is not optional.
- ⚠️ **READ the view's build output; do not trust its silence.** `src/Kith.Game` sets
  `TreatWarningsAsErrors=false` deliberately, because Godot's generators emit code nobody controls
  (METHODOLOGY §5a) — **it reports and does not fail.** A `CS0414` warned there for months unseen.
  Everything else in the repo fails the build on a warning, and `.editorconfig` promotes dead code
  (`IDE0051`, `IDE0052`, `IDE0005`, `IDE0060`) with it. *Do not restate those as prose rules; the
  build already enforces them. Do delete dead code outright rather than commenting it out.*
- ⛔ **Do not run `test.bat`.** It ends in `pause` and will block until the session times out. It is
  a convenience wrapper around the first line above.
- ⚠️ **The probe is the only view verification that exists** (D11, D160). Read all its lines —
  `bar height` must stay **110** (104 at D879, its words in the heading face; 110 since D883 in the body face) — the tool bar's one row since D879 (`hud.md §8`: the tabs, the *Show:* row, Cancel and the hint line
  went, the flyouts are floaters of their own), and **the probe asserts the number now**, not only a spread (183 from A120 to D879, when Joe's font pair — Metamorphous for the bar's main row, Grenze Gotisch below it — took taller lines; 177 from A112 to A119, when Joe's condensed font, Archivo Narrow, fitted the build bar in fewer rows; 151 until A112, when the painted icons went above the build bar's labels — Joe: *"Yes to both"*; 161 until D475, when the hint line lost *"g ground ·"* with the soil
  and stopped wrapping at 1280 — proven by putting the words back: 161 again), `tile centres` must
  stay ✅, `new game:` must stay ✅ (the new-game screen, measured and then founding the config's own
  valley — D479), and **if `done.` is missing a headless
  Godot is still running**: `taskkill //PID n //F`, then confirm with `tasklist`.
- **"No golden moved" is a `git diff`, not a passing suite.** A golden is a 19-to-20-digit number
  however it is spelled — `const`, `InlineData`, or an argument.
- ⛔ **Red-check every new guard, and count the reds** (D326). Verify the break landed where you
  aimed it — by line number, `grep -c` the changed text — before believing a green. **A guard that
  scores zero is kept and the zero is written down**, never quietly presented as evidence.

☁️ **In a cloud session** (Linux, `CLAUDE_CODE_REMOTE=true`), `.claude/hooks/cloud-setup.sh` installs the
.NET 8 SDK and Godot 4.7.1 (.NET, Linux) at session start and exports `$GODOT`, so all four lines
above run there too. If its last line says `MISSING`, the network blocked a download — **say which
of the four could not run; never report it as passed.** Joe plays on Windows: anything about how the
game *looks or feels* still waits for him (`run.bat`).

⚠️ **The suite's own wall-clock is an instrument.** It went 4m55s → 9m in one commit with everything
green (D329), and nothing but the clock reported it. If it moves a lot, find out why before
committing.

## Update protocol (do this — it's load-bearing)
- After each meaningful chunk of work, **update DESIGN.md §6 (Progress Tracker)**: the item's one line — its state and its D range — and the current phase. No banners: the story is its §7 entry's (D1069; the banners §6 held until then are in `docs/progress-archive.md`).
- When you resolve an Open Decision (§5) or make a significant architectural choice, **append a one-line entry to DESIGN.md §7 (Decisions Log)** with the rationale, so future sessions inherit the reasoning — where §7's head says your lane writes, rolling your lane's oldest live entry into `docs/decisions/` as it says (D1069).
- If you discover a new pillar-level idea or a design tension, add it to DESIGN.md rather than only mentioning it in chat — chat is ephemeral, the doc is not.
- **⛔ DOCS MOVE IN THE SAME COMMIT AS THE CODE.** If a mechanic, a data structure or a JSON schema
  changes, `specs/`, `DESIGN.md` and `data/` change with it — not in a follow-up. **And a spec's
  status line must be true when you write it** (D159): five specs claimed *"not started"* for
  systems that had shipped, one of them for the slice merged that morning. *A spec that lies about
  its own status is worse than no spec, because it is read at the moment a session is orienting.*
- **⛔ LOG DEBT AND TRAPS IN `HANDOFF.md` BEFORE FINISHING.** *(Upper case — that is the tracked name; Windows
  forgives `handoff.md`, a Linux cloud session does not.)* ⭐ **Amended at Joe's word (D1069, 2026-12-05): asked
  *"May the HANDOFF trap list move verbatim to an archive, with a short digest left in its place?"*, he answered
  *"Yes, archive the traps"*.** The full trap list — every trap a session paid for, word for word — is in
  `docs/traps-archive.md`; `HANDOFF.md` keeps **a digest of the traps that still bite, one line each with its
  number**. ⚠️ **Neither is a to-do list, and neither may be "resolved" or rewritten.** Each entry is a lesson a
  session paid for; clearing them drops that knowledge silently, which happened on 2026-08-22 and cost an hour and
  three quarters. **Add a digest line, under your lane, for what this session learned; its full account goes in
  your §7 entry.** A digest line is never reworded or removed but at Joe's word. The list that *is* actionable is the
  separate **⏸️ OPEN, AND JOE'S TO CALL** section — and it is his, not yours.
- **⛔ A FINISHED OPEN ITEM LEAVES THE LIST** (D1203, Joe, 2026-12-13: *"Yes, add the rule"*, to this wording — the list
  had grown to 317 KB, most of it finished work, before D1202 swept it). When an item here is pushed and nothing in it is
  left open, move it word for word to `docs/open-archive.md` in the same commit, and run `tools/docs/check_habits.py`
  with the other docs checks. *(A partly done item is cut to what is still open, with a pointer back, and the move is
  proven by `tools/docs/prove_open_archive.py` — D1202 shows how.)*

## Before large moves
- **The stack is settled** (D1): C# (.NET 8) + Godot 4, with the sim in a Godot-free class library. Anything that would couple `Kith.Sim` to the engine is a design change, not a detail — raise it.
- Flag any architecture deviation from DESIGN.md §3 before committing to it.

## Working with Joe
- Joe is technical (marketing/data engineering background — GA4/BigQuery/GTM, works with developers) but is **not assumed to be a professional systems/game programmer.** Explain systems-level and language-specific choices when they matter; don't assume deep prior knowledge of the engine internals. Keep him in the loop on load-bearing decisions rather than burying them.
- Casual, grounded, direct tone is welcome. Push back honestly when a design choice is wrong — that's more useful than agreement.

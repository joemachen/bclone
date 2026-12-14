# Spec: Gridless — free placement, real facings, and paths that bend

> Status: ▶️ **OPTION C CHOSEN BY JOE (2026-09-06). SLICES 1–4 ARE ALL BUILT AND GREEN** (D317–D331, D354, D356) *(and slices 5 and 6 since — clock B and steady pace, D361 and D463, below; D1220, Phase 6's gate)* —
> `Fixed` (Q32.32) and `Angle` (16-bit BAM) with deterministic trigonometry. **No behaviour in
> either.** Buildings have a footprint, a facing and a free `Point`; **villagers hold a `Point`, stand on what they walk to (D354), and walk straight lines across the tile route on the route's own clock (D356).**
> **Desire paths (§2.6) are built (D358, `specs/desire-paths.md`) — worn ground is cheaper and a leg's ticks follow it — and clock B, the real-clock rebalance, is a later slice of its own, to be measured against D358's outcomes.**
> **Clock B is built (D361, slice 5). ✅ Slice 6, steady pace — the stutter — is built (D463), played by Joe, its price accepted, merged and pushed (D464).**
> **✅ Slice 7, the skip — DONE: PLAYED (*"looks good"*), MERGED AND PUSHED (D530, 2026-10-08).** The crowd fan glides
> (D525, view only); the whole frame is on the debug line and was clean (D528); the all-at-once stop was the founders'
> meals landing on one tick (Joe: *"stop and go - they were eating"*), fixed by spreading their first meals (D529,
> `skills-catalog.md §3.5a`) — all four never stop together now.**
> ⚠️ **§2 is an AUDIT taken on 2026-09-06 and is deliberately left as it was written** — §2.2 says
> *"there is no `Fixed` type"*, which was true that morning and is the finding that justified the
> slice. *A spec that edits its own audit to look current stops being evidence of anything.*
> Every number in it was measured against the code, not read out of `DESIGN.md`.
> · Owner: Joe + Claude Code
>
> **⭐ His answer, and the reasoning he gave for it:** *"Things stop being locked to squares.
> In game development and engine architecture, 'gridless' describes gameplay space and entity
> interaction, not how terrain data or engine memory is organized under the hood."* Terrain
> heightmaps and spatial partitioning stay gridded; **continuous placement, free rotation and
> agent-driven navigation are what change.** That closes §10.2 as well: terrain stays tiled under
> the hood **on purpose**, permanently, and it is not a compromise to be revisited.
>
> ⚠️ **One translation, and it is not a disagreement.** He described continuous coordinates as
> *floating-point* `(x, y, z)`, which is the standard formulation everywhere except here: this sim
> bans floats in state (D2), because determinism is *same seed ⇒ byte-identical state* and float
> rounding breaks it. **Q32.32 gives the same continuous behaviour with exact reproducibility.**
> The game is also 2D, and pathing reuses the one shared cost field rather than growing a second
> NavMesh (`CLAUDE.md`).
> Format per `METHODOLOGY.md §2`. Implements `DESIGN.md §4`'s *"two directions Joe set on
> 2026-08-16"*, direction 1.

> **⭐ Joe, 2026-08-16:** *"ultimately i want this game to be 'gridless' in that buildings can be
> placed facing any direction, there isn't a grid map, paths aren't straight lines unless
> appropriate."*
>
> **▶️ Joe, 2026-09-06:** *"let's do gridless after the UI work is complete"* — then, the UI work
> done: ***"lets go!"***

---

## 1. ⛔ THE ONE THING THAT MUST BE SETTLED FIRST — AND IT IS NOT MINE TO SETTLE

`DESIGN.md §4` names it and then stops, correctly: *"the first question is whether the sim goes
continuous or stays discrete under a continuous **presentation** — those are very different costs
and only the first is what Joe described."*

**That question is §7 of this document and it is the gate.** Everything else here is the audit
that makes answering it possible. **I have a recommendation (§7.4) and it is not option A or B.**

---

## 2. ⭐⭐ WHAT THE AUDIT ACTUALLY FOUND — five facts, and three of them change the plan

### 2.1 ✅ The sim has NO floating point in it at all. D2 is genuinely held.

Fifteen `float`/`double` occurrences exist in `Kith.Sim`, and **every one is in
`FixedTimestepDriver` or `TargetTicksPerSecond`** — wall-clock pacing, deliberately outside sim
state. **Sim logic is integer end to end.**

⭐ *This is better news than the design doc assumes.* There is no float creep to clean up first;
the question is purely what to introduce.

### 2.2 ⛔⛔ THERE IS NO `Fixed` TYPE. IT EXISTS IN THE DESIGN AND NOWHERE ELSE.

`DESIGN.md §4` says *"Fixed-point `Fixed` (Q32.32) **already exists in the design** for exactly
this kind of need — that is the door, and it was left open deliberately."* **That sentence is
true as written and is very easy to read as "the type is in the codebase."** It is not: the only
match for `fixed` in `src/Kith.Sim` is `FixedTimestepDriver`, which is the tick loop and
unrelated.

⚠️ **So "the door was left open" means a decision was recorded, not that work was banked.**
Whoever takes this builds Q32.32 from nothing, with its own guards. *Budget it.*

### 2.3 ⛔⛔ A BUILDING IS ONE TILE, WITH NO EXTENT AND NO ROTATION — SO "FACING" IS NEW STATE

> **⚠️ Historical since D319/D322 and finished by D382 (2026-09-16):** every building has an extent and a facing, and the extents are typed per kind in `specs/footprints.md §2` — a granary is 2×2, the town hall 3×2. An even extent anchors on a tile *corner* (`SimWorld.AnchorOn`), because the centre rule's inclusive edge would otherwise claim a 3×3 for a 2×2. The audit below is kept as the record of where this started.

`Rotation`, `Facing` and `Orientation` return **zero hits** across the entire sim. A building is a
single `Position` (`GridPos`), and there is no footprint, no width, no height, no angle.

⭐⭐ **This inverts the framing.** Gridless is usually imagined as *removing* a constraint. Half of
what Joe asked for — *"buildings can be placed facing any direction"* — is **adding a property
buildings have never had**, and it is additive work that does not depend on removing the grid at
all. *A building could gain an extent and a facing tomorrow, on the grid, and it would already
look like the thing he described.*

### 2.4 The grid's actual footprint in the sim

| Surface | Size | What it does |
|---|---|---|
| `GridPos(int X, int Y)` | **253 references** | the coordinate, everywhere |
| `GeneratedMap` | 509 lines | terrain, soil, crops, saplings as **linear-indexed tile arrays** |
| `TravelCostField` | 168 lines | `Dictionary<GridPos, TerrainCostField>`, `BaseTileCost = 10` |
| `ZoneMap` | 374 lines | residential / work / harvest paint, three tile layers |
| `StateHash` | 714 lines | `MixMap` walks the tile arrays **by index**; ~12 sites mix `(uint)X, (uint)Y` |
| Economy | 19 tile-keyed config entries | `MaxHomeToWorkTiles`, `WorkGroundTilesPerWorker`, `FieldTilesOneFarmerKeeps`, the gatherer's ring |
| `VillageMap` (view) | 39 tile references | drawing and the brush |

### 2.5 ⭐ `BaseTileCost = 10` is already a fixed-point foothold

Travel costs are integers **scaled by ten** — a tile is 10, not 1. *The cost field is already
doing arithmetic in fractional units without calling it that*, which means finer movement
granularity does not need the cost model rewritten, only re-scaled.

---

## 3. Which pillars this serves, and the one it endangers

- **§2.6 Desire-path roads is the pillar that GAINS.** A path that bends where people actually
  walk is the whole idea, and a grid forces it into staircases. This is the strongest argument
  for doing it at all.
- **§1.1 Legibility** cuts **both ways** and that is the crux of §7. A valley that looks like a
  place rather than a spreadsheet is more legible. **A view that draws something the sim does not
  believe is less legible**, and this project has a name for that failure: D80's *two panels, one
  screen, and the overview was wrong.*
- **⛔ §3 Determinism is what makes this hard rather than merely large.** *Same seed + same inputs
  ⇒ identical state* is the contract. Integer-only state is how it is currently guaranteed
  (D2). **Anything continuous must be fixed-point, never float**, and must enter the hash in a
  stated order.

---

## 4. What "gridless" actually means, unbundled

Joe's sentence contains **three separate asks**, and the audit says they have very different
costs. *Unbundling them is the most useful thing this document does.*

| # | The ask | Depends on removing the grid? | Cost |
|---|---|---|---|
| **A** | *"buildings can be placed facing any direction"* | **No** — §2.3, buildings have no facing today either way | **Low.** Additive: an extent and an angle. |
| **B** | *"paths aren't straight lines unless appropriate"* | **No** — the cost field can stay tiled while agents walk real lines between waypoints | **Medium.** Sub-tile positions + string-pulling. |
| **C** | *"there isn't a grid map"* | **Yes, by definition** | **Very high.** Terrain, soil, zones, hash, economy, goldens. |

⭐⭐ **A and B are what the player SEES. C is what the data structure IS.** A valley delivering A
and B reads as gridless to anyone playing it, and C is invisible except through A and B.

---

## 5. Data model, if it goes ahead

- **`Fixed` (Q32.32)** — a `readonly record struct` over `long`, integer-only ops, no `float`
  anywhere in it, its own determinism guards. **Written from nothing** (§2.2).
- **`Point`** — `Fixed X, Fixed Y`, replacing `GridPos` for *things that move and things that are
  placed*. `GridPos` **survives as the index into terrain**, which is what §7.4 turns on.
- **`Facing`** — ✅ **BUILT (D318): a 16-bit binary angle, `Core/Angle.cs`.** 0–65,535 maps linearly
  to 0°–360°, so a step is **0.0054931640625°** — two bytes, exactly hashable, no float drift, and
  continuous to the eye.
  ⛔ **THIS BULLET USED TO RECOMMEND A 16-STEP COMPASS AND JOE OVERRULED IT, CORRECTLY.** The
  compass reasoning was *"sixteen steps is enough to look free and is exactly hashable; a continuous
  angle is neither"* — the second half of which is a **false dichotomy**. A `ushort` binary angle is
  *both*: it is exactly hashable **and** free enough that no player will find its edges. Sixteen
  poses is not *"placed facing any direction"*; 65,536 is.
  ⭐ And it is better than the compass in a way neither of us argued for at the time: **wraparound
  is the type's own arithmetic.** A `ushort` rolling over at 65536 *is* a circle closing at 360°, so
  there is no normalisation step anywhere — the whole `if (angle > 2π)` class of bug does not exist.
- **`Extent`** — a building's footprint in fixed-point units. Required by A, and **it is the piece
  that makes placement collision real** rather than "is this tile taken".
- **Hash:** positions mix as their **RAW** fixed-point bits, all sixty-four, in a stated order —
  `StateHash.MixFixed`.
  ⛔⛔ **THIS BULLET USED TO SAY "QUANTISED" AND THAT WOULD HAVE BEEN A DETERMINISM BUG.** The word
  came from D303, which is right *about a different hash*: the map generator uses a hash as a
  **pseudo-random source**, where quantising is the whole point because nearby queries must land in
  one bucket so terrain is stable under a small movement. **`StateHash` is the opposite kind of
  thing — a fingerprint** — and its entire contract is that any differing state byte differs the
  hash. A quantising mixer would let two worlds whose villagers stand a fraction of a tile apart
  hash *identically*, so **the determinism suite would go green across a genuine divergence.**
  *Two jobs, two functions, never one.* Guarded by
  `FixedTests.TheHashDistinguishesValuesThatDifferOnlyInTheirFraction` and
  `AngleTests.TheHashDistinguishesAdjacentAngles`.
  ⚠️ **AND THE SAME POINT ARRIVED FROM THE OTHER DIRECTION, SO IT IS WORTH SETTLING ONCE.** Joe,
  2026-09-06: *"Quantize for the Hash, not for the State."* **That is correct — for a BUCKETING
  hash**: draw-call batching, spatial hash keys, sprite-facing lookup, and D303's map generator all
  *want* nearby values to collide, because collision is the feature. **`StateHash` is the other
  kind — a fingerprint — where collision is the failure.** Both rules are right; they are about
  different hashes, and conflating them is the bug.

---

## 6. Edge cases and failure modes — named before they are stepped in

- **⛔⛔ THE GOLDENS ALL MOVE, AND THEY MOVE ONCE.** D152's rule: goldens go last, one commit, one
  stated reason. **This is the largest golden move the project will ever make**, and the
  byte-identical trick used in D211 (*restore the old arrangement, prove nothing else changed*)
  **is not available** if coordinates change type.
- **⚠️ The economy is stated in TILES in nineteen config keys.** Re-deriving them in distance
  units is not arithmetic, it is a re-balance — and D122 *"froze nineteen people the last time
  that chain moved, by one tile."* **This is the single biggest risk in option C** and the reason
  §7.4 exists.
- **⚠️ Pathing must not regress into two cost systems.** `CLAUDE.md`: *one shared cost field for
  pathfinding and labor catchment. Do not build two competing travel-cost systems.* A continuous
  navmesh beside the tile field would be exactly that.
- **⚠️ A brush that paints regions is a different tool from one that paints tiles.** `ZoneMap` is
  three tile layers and the brush is square (D221). Free-form zones are their own slice.
- **⛔ Determinism first, not last.** The determinism test stays green throughout or the slice is
  wrong. A fixed-point regression is a P0 (`CLAUDE.md`).

---

## 7. ⛔ THE DECISION — three options, with what each actually buys

### 7.1 Option A — continuous sim (what Joe literally described)

Positions, buildings and paths all become fixed-point. The grid is gone from the model.

- ✅ Delivers all three asks, honestly, with no gap between what is drawn and what is believed.
- ⛔ **Touches every row of §2.4**, re-derives the economy, moves every golden, and rebuilds
  pathfinding. **This is the re-founding `DESIGN.md §4` warns about**, and it is a *v2-shaped*
  amount of work — plausibly larger than Phases 3 and 4 combined.

### 7.2 Option B — discrete sim, continuous presentation (cheapest)

The sim keeps the grid; the view draws buildings rotated and paths smoothed.

- ✅ Nearly free. Determinism and every golden survive untouched.
- ⛔⛔ **I do not recommend it, and the reason is a Non-Negotiable.** If the sim still snaps a
  building to a tile, placement is *still gridded* and only the picture lies. **A view that draws
  a building at 30° while the sim believes it is an axis-aligned tile is D80 at architectural
  scale** — and §1.6 is *traceable over clever*. *A facade is the one thing this project has
  consistently refused.*

### 7.3 Option C — **the grid becomes an index, not a constraint** ⭐ RECOMMENDED

**Keep the tile grid as the terrain and cost substrate. Make positions, footprints and facings
fixed-point.**

- Terrain, soil, crops, saplings and `TravelCostField` stay tile-indexed — so **§2.4's three
  biggest rows do not move**, and the nineteen economy keys keep meaning what they mean.
- Buildings gain an `Extent` and a `Facing` and are placed at a `Point`. **Collision becomes
  geometry rather than tile occupancy.**
- Villagers hold a `Point` and walk **real lines between waypoints**, taking the route from the
  existing tile cost field and then string-pulling it straight. **That is ask B, and it is where
  desire paths become possible.**

**Why this is the honest one rather than the convenient one:** the sim genuinely believes the
building is where it is drawn and at the angle it is drawn — **there is no facade** — while the
question *"how expensive is this ground to cross?"* stays answered by the one shared cost field
`CLAUDE.md` insists on. The grid stops being *where things are* and becomes *what the ground is
like*, which is the only job it was ever actually good at.

⚠️ **What C does not deliver:** terrain itself stays square, so a coastline or a forest edge is
still tiled at the finest zoom. **That is a real limit and it should be shown to Joe rather than
argued away** — it may be exactly what he means by *"there isn't a grid map."*

### 7.4 ⛔ THE QUESTION FOR JOE

**Does *"there isn't a grid map"* mean the terrain itself must stop being square (A), or that
things stop being locked to squares (C)?**

*I read his sentence — placement, facing, paths — as three statements about **objects and
movement**, none about terrain. But that is an inference about intent, and it is the single most
expensive inference in this project.*

---

## 8. Slices, if C is chosen

1. **`Fixed` (Q32.32) and its guards.** No behaviour. Determinism test extended to fixed-point
   arithmetic. *Nothing else starts until this is green.*
2a. ✅ **`Angle` (16-bit BAM) and deterministic trigonometry — BUILT (D318).** No behaviour. The
   sim had no trig at all and may not borrow the runtime's, so this is a checked-in sine table.
2b. **Buildings gain `Extent` and `Facing`.** Placement becomes geometry: the sim stores the true
   rotated rectangle and **derives which tiles it covers** (Joe's call), so terrain, clearing and
   pathing stay tile-indexed and there is no second collision system.
   ⚠️ **The spec used to promise "goldens move once, here" and that is now in doubt** — building
   positions are not hashed today, and if extent and facing mix **sparsely** then a village where
   nothing is rotated hashes byte-identically. *Treat a moved golden in 2b as a defect to explain,
   not a number to re-take.*
   ⛔ **Known cost, recorded so it is not discovered mid-slice:** occupancy is a list scan repeated
   in SIX places — `SomethingStandsAt` walks five collections comparing `Position ==` exactly, and
   `WhatStandsAt`, `NameOfWhatStandsAt`, `StoreAt`, `HouseholdAt` and `PullDownWhatStandsAt` are
   five more with the same shape. Every one becomes extent-aware.
2c. ▶️ **Buildings are placed at a `Point`.** ⛔⛔ **THIS SLICE WAS MISSING FROM THIS LIST AND THE
   OMISSION MATTERED** (D329). §7.3 says option C is *"buildings gain an Extent and a Facing **and
   are placed at a Point**"* — and 2b delivered the first two while leaving the anchor a `GridPos`.
   `Point.cs` said so in as many words: *"A building's `Position` is still a `GridPos`."* **So the
   list said the next slice was villagers when half of the previous one was unbuilt**, and the
   handoff meanwhile called free placement "slice 3". *Renumbered rather than argued about: two
   documents disagreeing about what comes next is how a session picks the wrong thing.*

3. ✅ **Villagers hold a `Point` — BUILT (D354, 2026-09-11).** `Villager.Position` is a `Point`,
   `Villager.Tile` is derived (a floor), and every tile-keyed question in the sim — the cost field,
   the zones, the ground, *"is anybody at this site?"* — asks `Tile`. **Arrival stands where the
   thing IS**: a worker at a free-placed hut stands on the hut, not on its anchor tile's centre half
   a tile away (`Travel(…, Point)` for buildings walked to by reference;
   `SimWorld.StandingPlaceAt` for errand tiles — a site, a door, a store — asked once at arrival).
   The hash mixes the raw bits (`MixFixed × 2`); **six goldens moved once, proved the D211 way
   first** (tile still mixed → 1,091 guards byte-identical).
   ⛔ **What this slice deliberately did NOT do: a fraction of a tile a tick.** The line above used
   to promise *"movement interpolates in fixed-point"*, and building it showed why it belongs to
   slice 4: a fractional walk must know which way it is going mid-leg, and **the tile a villager is
   on cannot say whether they are leaving it or arriving at it** — that is a waypoint, and a
   waypoint is slice 4's state. Adding it here would have been two movement systems in one slice,
   the thing Joe kept 2c to buildings to avoid. So at every tick boundary a villager is on a tile
   centre, the walk is the tile stepping it always was (`travel_ticks_per_unit > 1` still steps
   and waits, and `VillagerPointTests` pins the arrival ticks — 20 and 41 — measured before the
   change), and the view lerps within the tick as before. The only off-centre position is standing
   on a free-placed building.
4. ✅ **String-pulled paths — BUILT (D356, 2026-09-11), on the tile route's clock (Joe: "A for
   now").** The route is still the cost field's staircase (`TravelCostField.RouteFrom` is
   `StepToward` repeated — one cost system, never two); a **leg** runs from where the villager is
   to the furthest route tile visible in a straight line (`LineOfSight`: an exact grid raycast in
   fixed-point rationals compared in `Int128`, conservative at corners so nobody squeezes between
   two ponds) and is walked in **exactly as many ticks as the staircase would have taken to reach
   that tile**. A diagonal ambles, a row walks, and nothing derived from ticks per tile moves.
   The leg — `LegFrom`, `LegTo`, `LegTarget`, `LegSteps`, `LegStep` — is the waypoint slice 3
   refused to fake, and it is hashed. ⛔ **A change of mind mid-leg re-plans from the staircase's
   tile, not the line's** (`ClockTile`): the geometric tile can be a step ahead, and charging from
   it leaked clock B through re-targeting — measured before it was written (a hungry village's
   forager rose 721 → 768 per hour worked; with the clock tile, byte-identical to slice 3). ⛔
   **Setting `Position` from outside the walk drops the leg** (`WalkTo` is the walk's own door): a
   stale leg marched a teleported fisher back to where the line began. **Desire paths (§2.6) are
   writable for the first time — next.** ⭐ **A leg onto a bridge aims at the deck's end *points*,
   not its tiles' centres (D705, 2026-11-07, `bridges.md §3.1`):** on a slanted deck the line to a
   tile's centre has the wrong slope, grazes the water beside the one-wide deck and is refused, so
   the walk broke into axis-aligned jogs — Joe's *"staircase"*; the segment between the bridge's two
   points is the deck itself, so `AimAlongTheDeck` runs the leg end to end.
5. ✅ **Clock B — the real clock (D361, 2026-09-12; Joe: *"clock b"*). BUILT; unplayed by Joe.** A leg costs the
   distance it actually is: **ticks = straight length × (the route's average entry cost ⁄
   `BaseTileCost`)**, rounded to nearest, never below one. The straight length is
   `Point.DistanceTo` — `Fixed.Sqrt`, the square root this spec said *"arrives in the slice that
   needs it, with the guard that needs it"* — measured from where the villager stands to the
   waypoint. The second factor is desire paths' (D358): on grass it is 1 and a row leg costs
   exactly its tiles, so **the Phase 0 pins (20, 41) hold by geometry** — that world is one row —
   and a diagonal of *k* tiles costs *k√2* ticks in place of the staircase's *2k*. The route is
   still the one cost field's; only the clock changed. ⛔ **The economy's budgets are NOT re-derived
   here, and that is a finding, not an omission:** `RoundTripTicks` budgets the worst walk the
   village will ASK for (`MaxHomeToWorkTiles × TravelTicksPerUnit`, a Manhattan promise), and a
   straight walk is never longer than its staircase, so every budget stays a true upper bound.
   What clock B changes is how much slack sits under those budgets — measured, and Joe's to spend
   (§9 slice 5). D122's rule holds: a price is not changed quietly.
6. ✅ **Steady pace — the stutter (D463, 2026-10-03; Joe: *"A: steady pace"*). BUILT, PLAYED
   (*"that looks so much better"*), price accepted, merged (D464).** ⛔ **Measured before it was designed:** on the shipped village and a played
   opening, **17–21 % of walking ticks moved a villager more than √2 tiles** — the view's teleport
   line (`VillageMap.DrawnCentre`), so they were drawn as a hop and a freeze. Two causes, both this
   section's: *(a)* **slice 5's rounding** — a leg took `round(length × cost)` ticks, never below one,
   so a short leg strode anything from **0.55 to 2.8 tiles a tick** where the ground allows at most
   1.25 (packed, 8 of 10); *(b)* **slice 3's arrival** — the last step landed on the tile centre and
   arrival put the villager on the building's point (0.5 or 0.71 away) **in the same tick**, the
   *"fraction of a tile a tick"* this section deferred. **The rule:**
   - **A walker spends one tick of pace a tick, and the leftover carries.** A leg costs
     `length × the route's average cost ⁄ base` ticks as a `Fixed` — **unrounded** — and the walk
     advances one tick of it; a leg that ends mid-tick hands the rest of the tick to the next leg,
     planned there and then. So every walking tick covers exactly the ground's stride (1, 1.11 or
     1.25 tiles), turning at a waypoint where it falls inside the tick. `LegSteps`/`LegStep` (ints)
     become **`LegTicks`/`LegWalked`** (`Fixed`), hashed as raw bits; *no leg* is `LegTicks == 0`.
   - **The last leg ends where the villager will stand** — the building's point (`standAt`, else
     `StandingPlaceAt`), if it is on the target tile and in sight; otherwise the tile centre, and a
     short leg inside the tile from there. Arrival moves nobody; it only changes what they do.
   - **The clock:** a journey takes the rounded-UP sum of its legs, where it took the sum of each leg
     rounded to nearest. Unbiased up to that last part-tick; measured (§9 slice 6), not assumed.
   - ⚠️ Unchanged: `travel_ticks_per_unit > 1` still moves then waits; a change of mind re-plans from
     where they stand; treading is the footprints of every segment walked, waypoint to waypoint.
   - ⛔ **Found by the unrounded clock, and fixed with it:** a leg is priced from **its own route
     tiles' entry costs**, not `cost[from] − cost[waypoint]` — the field prices a building's tile as
     its cheapest neighbour (`StepOff`, D383), so the step off a door cost nothing and a leg out of a
     house strode two tiles; and **one tick's walk is the villager's** (`PacedOnTick`/`PaceLeft`, not
     hashed — it never outlives its tick), because an arrival can begin the next errand in the same
     tick and a second `Travel` handed a fresh tick of pace strode two tiles at once.

⚠️ **Each slice ships playable** (`DESIGN.md §4`). ⛔ **Slice 1 is not a spike** — if Q32.32 is not
provably deterministic the whole direction is wrong and it is worth learning in week one.

---

## 9. Definition of Done

### Slice 7c — ✅ BUILT (D531), PLAYED (*"ah, i do see it. cool!"*), MERGED AND PUSHED (D532, 2026-10-08): a meal on the road is seen

Joe, asked whether a meal on the road should be shown: *"yes"*; of the two forms offered, **both**; and the mark
**a fixed half second**. D529 left every villager still stopping a tick to eat (a meal costs its tick, D10) — one at a
time now, but with nothing on screen to say why a dot paused.

1. **The card already says it.** `Villager.DescribeState` reads *"stopping to eat"* for the tick `JustAte` holds —
   nothing to build; noted so nobody builds it twice.
2. **A mark on the dot**: a small bowl drawn just above the villager for **half a second of real time** from the frame
   that sees the meal's tick, fading out. Real time, not ticks, because a tick is 1.3 s at 1× and a seventh of a
   second at 10×: the mark must be readable at every speed (Joe's call). It reads `JustAte` and nothing else — **every
   meal, wherever it is eaten**; at home it marks a dot that was not walking, which is still true.
3. **Kept where it changes** (CLAUDE.md): `VillageMap` holds a *shown until* time per villager, written once a tick
   in `AdvanceInterpolation` from who ate (`MarkTheMeals`, pure) and read by the draw; the clock is the map's own sum
   of frame deltas, view only. The dead are pruned with the glide record. ⚠️ Paused, the clock still runs, so a mark
   fades while the village is stopped — the card still says *"stopping to eat"* until the next tick.
4. **Guarded by the probe** (`meal:`): a posed meal is marked and a posed non-meal is not; at a quarter second the
   mark is half faded; at the half second it is gone; a dead villager's mark is pruned. **4 mutants, 3 red**; ⛔ the
   fourth — the live map never handing its eaters to `MarkTheMeals` — **scores ZERO, written down (D326)**: the probe
   poses the pure rule, and only a running village reaches that call. Joe's eye is its check.

### Slice 7b — ✅ MEASURED (D528), FIXED (D529), PLAYED AND MERGED (D530): everyone stopped together to eat

Joe, playing slice 7: *"slice/movement-skip still has skipping. all 4 founders skip at the same time it seems."* A
skip that moves every dot in one instant cannot be any one villager's, so the frame was measured first.

**1. The frame — cleared on Joe's machine.** `FrameWatch` (view, `src/Kith.Game/FrameWatch.cs`) charges each
gap between two `_Process` calls to the frame **before** it — its ticks, step, `Refresh()`, raw draw, collections
and tick of the day — because the debug line D403 read timed the sim step alone, and the map's draw passes are
smoothed nine-tenths old so one long frame vanishes from them. It is the debug line's second row, and every frame
over 33 ms prints `[frame] long: …`. `KITH_FRAME_SAMPLE=<seconds>` (`_SPEED=<x>`) founds the config's valley in a
real window, runs, prints the summary and quits, writing no save and no settings. **Sixty seconds each at 1×, 4×
and 10× (44, 176 and 442 ticks), ~160 fps with vsync: no frame over 33 ms, the longest 8–12 ms, and a frame that
stepped a tick no longer than one that did not (6.0 against 6.1 ms).** ⚠️ The sample's founding is unattended,
and unattended founders do not walk (`ZzLockstep`'s `unattended` arm: no move in 120 days), so it times a quiet
village; a long frame in a busy one would print in Joe's play.

**2. The motion — the founders eat on the same tick.** `tools/harness/ZzLockstep.cs`, the played opening, six
valleys: a walker **stalls** (moved over half a tile, then nothing, same errand) **113–130 times per 1,000 walking
ticks** in the first 120 days — about one walking tick in eight, nearly all of it a meal on the road (D10: a meal
costs a tick, by design). **65–91 % of those stalls share their tick with another villager's, and almost every
shared one is a meal.** Seed 5's table: at t22 all four founders, three walking home and one hauling, eat and
stand; at t23 all four walk on. At 1× that is every dot stopping for 1.3 s at once; at 4×, a third of a second.

**Why — the stagger's units.** D190 starts each villager's hunger at their `Rhythm`, 0–3 — a count of **ticks**
(§3.5 of `skills-catalog.md`) — as hunger **points**, and hunger rises 7 a tick (`hunger_per_tick`). An offset under
one tick's worth moves nobody's meal off the tick: offsets 0, 1 and 2 all reach the threshold (80) on tick 12, and
after one meal each all four eat on tick 23. A meal takes exactly 80 off, so two villagers' hunger differs by the
same amount for ever; under 7 apart, they mostly eat together. D190's own guard asked whether hunger was
*identical* (100 % → 0 %), which it is not, and never whether meals share a tick. Births copy the same line
(`HouseholdSystem`).

| Arm (posted at t0 by the harness; no sim change) | Stalls in a group of 2+ | Ticks where 3+ stall together |
|---|---|---|
| shipped, 120 days | **65–91 %** | 12–29 a valley |
| `+ticks` — `Hunger = Rhythm × hunger_per_tick` | 5–57 % | 0–1 |
| `+spread` — founders evenly over a meal's cycle (`i × eat_threshold / n`) | **9–15 %** | 0–1 |
| shipped, ten years | 52–58 % (living valleys) | 29–44 a valley |
| `+spread`, ten years | **8–18 %** | 0–2 |

How often each villager stops is the same in every arm: the spread does not take the meal's tick away, it stops
everyone taking it at the same moment.

**🔨 Built (D529), at Joe's word** (*"stop and go - they were eating"* / *"Yes"*) — `skills-catalog.md §3.5a`: the
founders' first hunger is **held off** for their place on one meal interval (never started hungrier; that was tried
and starved founders in bare-store openings), a child starts at a hashed place on the cycle. On the real code, played
opening, six valleys, 120 days: shared stops **7–17 %**, three or more together **0–2** a valley, **all four never**.

### Slice 7 — ✅ BUILT (2026-10-07, D525), played and merged with 7b (D530): the skip was the crowd fan

Joe, 2026-10-06: *"there are definitely still skips. frequently."* D403 had ruled out the frame driver and the
interpolation and filed two sim-side suspects — the arrival snap and short legs — with one rule: **measure the
per-tick distance distribution first.** `tools/harness/ZzSkip.cs` did, over the shipped played opening, nine
valleys × twenty years (five lived), per villager per tick:

| Per 1,000 villager-ticks | What the eye sees | Measured |
|---|---|---|
| A position move of more than √2 tiles | `DrawnCentre` teleports | **0** — never; the worst tick is 1.25 tiles (a walk on a packed path) |
| A walker standing a tick mid-journey | a pause | 10–16, **about two-thirds a meal on the road** (eating pre-empts everything, D10 — by design) |
| **The crowd fan moving more than 0.15 of a tile** | **an instant jump — the fan was never interpolated** | **108–135**: 70 % of 0.15–0.3 of a tile, 17 % of 0.3–0.45, **12 % of over 0.45 (up to 0.6)** |

⭐ **Neither filed suspect was it.** The fan (`VillageMap.FanOffset`) ranked **everyone alive on a tile** —
walkers included — and was recomputed every frame and added unglided. So a walker crossing a busy tile (a
doorstep, the market) was shoved 0.3 of a tile off their line for that tick, **and everyone standing there
re-ranked round the ring at once**; when they left, everyone jumped back. In a village of nine that is about
one instant jump on screen every tick.

**The rule now (view only, no sim or golden change):**
1. **Only the standing are fanned** — a villager whose position did not move this tick. A walker keeps their
   line and does not count toward the ring of the people they pass.
2. **The fan glides** — worked out once a tick in `AdvanceInterpolation` (`VillageMap.FanTargets`, pure) and
   carried in the per-villager glide record beside the position; drawn as `FanDrawn(previous, current, alpha)`,
   and snapped with the position when that teleports.
3. **Once a tick, not every frame** — the per-frame `GroupByTile` and `FanOffset` are deleted (CLAUDE.md).

Measured under the rule: **no instant fan jumps**; a standing group still re-ranks when someone joins or leaves —
59–68 glides per 1,000 villager-ticks, each a slide over one tick. ⏸️ If that still reads as busy, *stable
slots* (a person keeps one place on the ring whoever else is there) is the next step, and it is Joe's eye's call.
⚠️ The remaining third of the stutters (~4 per 1,000) is unexplained and small; not chased.

**Guarded by the probe** (the view has no tests, D11): `crowd:` poses three standing at a door and a walker
crossing — the walker unfanned, nobody standing moved — and a fourth stopping, drawn half way through the tick
at half way. **2 mutants, 2 red** (walkers fanned again; no glide). Probe green, bar height 151; view 0 warnings.

### Slice 6 — ✅ MET (2026-10-03, D463; played and merged D464): steady pace, the stutter

| # | Item | State |
|---|---|---|
| 1 | No walking tick strides further than the ground allows (1.25 tiles, packed), arrival included | ✅ `NoWalkingTickStridesFurtherThanTheGroundAllows` — twenty years of the shipped village, longest 1.25; the census read 0 over 1.25 in four villages × 20–30 years, against 17–23 % of walking ticks over √2 before |
| 2 | A walk to a building ends standing on its point, glided onto, never jumped | ✅ the last leg ends on `PlaceToStand`; `Arrive` deleted; `AVillagerStandsOnTheBuildingTheyArriveAt`, `AVillagerAtHomeStandsOnTheDoorstep` hold |
| 3 | The leg is still hashed (`LegTicks`, `LegWalked`) | ✅ `TheLegIsHashed` (red with `LegWalked` unhashed) |
| 4 | The first-gather pins | ⛔ **moved, for the clock, deliberately**: 37 / 91 → 39 / 100 — traced, the founder's walks to and from the 2×2 store are a tick longer each way (the half-tile onto its corner and the doorstep is walked); the valley pin 52 trips → 51 |
| 5 | Journey times and the villages measured before and after; goldens move once | ✅ walking 1.3–2.5 points more of villager time; D420's 55 villages 469 → 390 alive at fifty, 100 more shipped seeds 528 → 488 (76 villages alive in both); six goldens moved once — **the price accepted by Joe** (D464: *"accept the cost"*) |
| 6 | Red checks | ✅ eight mutants, all red (D463); the stride guard scored zero against a fresh pace per call at five years and was lengthened to twenty |
| 7 | The view needed nothing | ✅ every stride is under `DrawnCentre`'s √2 snap — *(true until W9: cobbles stride 1.67, and the line follows `SimWorld.LongestStride` since D1029)* |

### Slice 5 — ✅ MET (2026-09-12, D361): clock B, a leg costs the distance it is

| # | Item | State |
|---|---|---|
| 1 | `Fixed.Sqrt` — floor, exact on squares, monotonic, deterministic | ✅ `TheSquareRootIsFlooredExactOnSquaresAndMonotonic` — the floor contract asserted in exact 128-bit arithmetic on both sides; √2 = 6,074,000,999 raw |
| 2 | `Point.DistanceTo` | ✅ 3-4-5 is exactly 5; a diagonal is √2 |
| 3 | A leg's ticks = straight length × route's average cost ⁄ base, rounded, ≥ 1 | ✅ `PlanLeg`; `ADiagonalLegCostsItsLengthNotItsStaircase` — 95 legs in the fixture's first year, 77 with a diagonal, all 77 shorter than their staircase; `ClockTile` deleted (a re-plan charges the distance from where they stand) |
| 4 | Phase 0 pins 20 / 41 hold — by geometry, the row | ✅ unchanged |
| 5 | The valley pin re-pinned **deliberately**, second time | ✅ `TheValleyWalksOnThePinnedClock` — 51 trips, the 1st/10th/50th at **15**/259/1973 (was 17/247/1974): the first number moved for the first time |
| 6 | Desire paths still shorten a walk under B | ✅ the route's average cost is the second factor; fixture villagers spend 7,693 ticks moving against 8,977 (D360) and 9,629 (no paths) |
| 7 | **The twelve-seed arm, measured before anything was re-derived** | ✅ twelve shipped seeds × fifty years: **281 people against 274, food +2%**; six played openings 92 against 96. ⛔ **Three things the arm shook loose, none of them the clock's fault and all of them fixed:** *(a)* the farm's high-water mark could not rise on its own — the probe (`crops-and-orchards.md §5`); *(b)* a cart full of firewood starved thirteen — the food room (`storage-and-distribution.md §7`); *(c)* the food ladder re-levelled (fish 280, meat 900). **No economy key was re-derived**: every budget is a Manhattan promise and a straight walk is never longer than its staircase |
| 8 | Goldens move once, proved by outcomes | ✅ six numbers; the two 50-year hashes are identical before and after the farm probe, the food room and the yields — those villages have no farm, no crowded roof, no fishery |
| 9 | The view needed nothing | ✅ probe `villagers:` ✅ |
| 10 | Red checks | ✅ clock A left in (red ×2); truncation instead of rounding (red ×2); length from the tile centre instead of the point — **zero** (legs plan from centres in the first year; the rounding hides a half-tile); no probe (red ×3); no retreat / no latch (red); no food room (red ×2) |

### Slice 4 — ✅ MET (2026-09-11, D356): string-pulled paths, on the tile route's clock

| # | Item | State |
|---|---|---|
| 1 | The route is the cost field's, and only the cost field's | ✅ `RouteFrom` is `StepToward` repeated over the cached flow field; no second cost system |
| 2 | A leg is a straight line to the furthest visible route tile | ✅ `LineOfSight` — exact rationals in `Int128`, conservative at corners (`LineOfSightTests`, 6 guards) |
| 3 | **Clock A: a leg costs its route steps, not its straight length** | ✅ Phase 0 pins 20/41 held; **the valley pin** — 50 gathering trips in 2,000 ticks, the 1st/10th/50th at 17/247/1963 — held, and reddens on a leg charged its straight length. ⚠️ *The Phase 0 pins could not see clock B (that world is one row); the valley pin was added because a red check said so* |
| 4 | A change of mind re-plans from the staircase's tile | ✅ `ClockTile`; the fishing measurement is byte-identical to slice 3 (830 vs 768 per hour worked) |
| 5 | The leg is sim state and is hashed | ✅ `MixFixed × 4`, `MixUInt32 × 4`; `TheLegIsHashed` |
| 6 | A leg lands exactly on its waypoint | ✅ by arithmetic (`delta × steps ⁄ steps`); the belt-and-braces assignment scored zero on its red check and was deleted |
| 7 | Nobody stands on water | ✅ `NobodyEverStandsOnWater`, 3,000 ticks of the river valley. ⚠️ Scored zero on the "raycast ignores water" red check — the unit guards caught it; this one is a ratchet |
| 8 | Goldens move once, and the move is explained | ✅ six numbers; **outcomes, not bytes, are the proof this time**: sixty shipped years, population within ±1 at every decade, mean food 2164 → 2116 (−2%); fixture 1606 → 1612 |
| 9 | The view needed nothing | ✅ `DrawnCentre` lerps `Point` to `Point`; probe `villagers:` ✅ |
| 10 | Red checks | ✅ five run: straight-length clock (red), no pulling (red), LOS ignores water (red at the unit guards), target change ignored (red), last-step assignment (zero, deleted) |
| 11 | Suite green | ✅ 1103 / 0 / 2 of 1105, 2m50s |

### Slice 3 — ✅ MET (2026-09-11, D354): villagers hold a `Point`, and stand on what they walk to

| # | Item | State |
|---|---|---|
| 1 | `Villager.Position` is a `Point`; `GridPos` survives as the derived `Tile` | ✅ 57 sim readers and 7 view readers ask `Tile`; the compiler enumerated every one |
| 2 | The tile-indexed world and the cost field are untouched | ✅ the route is still `TravelCost.StepToward`, tile to tile, 4-connected; no config key moved |
| 3 | The walk's timing is unchanged | ✅ first-gather ticks pinned at 20 (shipped pace) and 41 (`travel_ticks_per_unit = 3`), measured on the old code, green on the new |
| 4 | Arrival stands where the thing is | ✅ `AVillagerStandsOnTheBuildingTheyArriveAt`, `AVillagerAtHomeStandsOnTheDoorstep`; never across a tile boundary |
| 5 | Positions enter the hash as raw bits | ✅ `MixFixed × 2`, never quantised |
| 6 | **Goldens move ONCE, proved the D211 way first** | ✅ tile mixed as before → **1,091 guards byte-identical**; then six numbers re-taken in one commit |
| 7 | The view draws a villager where they stand | ✅ probe line `villagers:` — red-checked at 33.94px, the half-tile seam |
| 8 | Red checks | ✅ four run, four red (arrival ignoring the place; arrival a tick early at pace 3; `ToTile` truncating; the view's half-tile) |
| 9 | Determinism and suite green | ✅ 1091 / 0 / 2 of 1093, ~3m (machine, measured against `HEAD`) |
| ⏸ | A fraction of a tile a tick | **Deferred to slice 4 with the waypoint**, stated in §8 rather than half-built here |

### Slice 2c — ✅ MET (2026-09-07): the anchor became a `Point`, and the hash learned it

| # | Item | State |
|---|---|---|
| 1 | Every building anchor is a `Point`; `GridPos` survives as the derived `Tile` | ✅ workplaces, stores, libraries, the hall, homes and `Footprint.Origin` |
| 2 | The tile-indexed world is untouched | ✅ terrain, soil, zones and `TravelCostField` all still keyed by `GridPos`; **not one of the 19 tile-keyed economy config entries moved** |
| 3 | Positions and facings enter the hash | ✅ `MixFixed` × 2 + `MixAngle` per building, raw bits, never quantised |
| 4 | **The goldens move ONCE, with the reason stated** (D152) | ✅ six moved; `GoldenMapHash` and all three terrain fingerprints **held**, which is what says the map did not move |
| 5 | ⛔ **The move is proved to be the fingerprint and not the village, the D211 way** | ✅ new mixes deleted → **all 80 golden and determinism guards byte-identical**; only then re-taken |
| 6 | Sim-placed things stay on tile centres (Joe's call) | ✅ `Point.CentreOf` at every sim-side placement |
| 7 | Determinism green throughout | ✅ |
| 8 | Suite green | ✅ 1037 / 0 / 2 of 1039, **2m02s** (was 4m55s) |

### Slice 2c, second half — ✅ MET (2026-09-07): the view lets go

| # | Item | State |
|---|---|---|
| 1 | The ghost stands where the cursor is, and the building lands there | ✅ `WhereItWouldStand` is the one door |
| 2 | ⛔ **No float ever becomes sim state** | ✅ the cursor becomes an exact rational — `Fixed.FromRatio(round(tiles × 4096), 4096)` — at one boundary |
| 3 | Snap on by default, off = the true cursor point (Joe's call) | ✅ a Settings toggle; **input-layer, so the sim believes what it is told** |
| 4 | The ghost shows the tiles it will claim (Joe's call) | ✅ tinted under the rectangle — D319's rule made visible at the moment it stops being obvious |
| 5 | ⛔ The half-tile seam is crossed in **one place each way** | ✅ `ToScreen(Point)` out, `PointUnderTheCursor` in; the probe asserts they are inverses |
| 6 | **No golden moves** | ✅ view only; `git diff` over `tests/` shows no 15-digit number changed |
| 7 | Bar height 161, no sentence wraps | ✅ **and the probe caught one that would have** — see below |
| 8 | Suite green | ✅ 1037 / 0 / 2 of 1039 |

⛔⛔ **THE PROBE EARNED ITS KEEP TWICE IN ONE SLICE.** It poses **both** placement sentences now,
because snapping starts ON and measuring once would have measured the short one: the free-placement
line came back at **1348 of 1280 — it would have wrapped**, growing the bar past the single line
`PinTheBarHeight` reserves. *D242's rule, enforced by the tool built for it: every look anybody
takes at the UI is a look at the default state.*

### Slice 1 — ✅ MET (2026-09-06)

| # | Item | State |
|---|---|---|
| 1 | `Fixed` (Q32.32) exists, integer-only, **no `float`/`double` in its API at all** | ✅ `src/Kith.Sim/Core/Fixed.cs` |
| 2 | Rounding is one stated rule, asserted on **both sides of zero** | ✅ floor; −1.5 → −2 |
| 3 | Overflow fails loudly, with both operands in the message | ✅ throws; anti-vacuity guard that fitting arithmetic does not |
| 4 | Determinism extended to fixed-point arithmetic | ✅ scripted replay folded through `MixFixed`, pinned |
| 5 | **No golden moved** | ✅ *stated as a `git diff` over the five golden files, not as "the tests passed"* |
| 6 | Every guard red-checked, **and the reds counted** | ✅ 5 of 6 red; **one scored zero and is recorded** (§10.3) |
| 7 | Suite green | ✅ 954 / 0 / 2 of 956 (was 928) |

⛔ **Slices 2–4 each owe their own DoD, and slice 2 owes the one-commit golden move** (D152) —
buildings gaining an extent and a facing is the change that moves them, with one stated reason.

---

## 10. Open

1. ~~**§7.4 — A or C.**~~ ✅ **CLOSED 2026-09-06: C.** ⚠️ And it turned out **slice 1 was never
   actually gated by it** — `Fixed` is required identically under A and C, so the one slice that
   could have started before the answer was the one the spec said could not. *Recorded so the next
   dependency claim gets checked rather than inherited.*
2. ~~**Does terrain stay tiled forever under C?**~~ ✅ **CLOSED 2026-09-06 by Joe, and it is a
   deliberate architecture rather than a compromise:** terrain heightmaps and spatial partitioning
   are gridded in essentially every gridless game. **Not to be re-litigated.**
3. ⛔⛔ **THE CENTRE RULE ALONE CAN CLAIM NOTHING, AND FREE PLACEMENT MADE IT REACHABLE IN A DAY**
   (D331, found by Joe playing). §7.3's *"a building covers the tiles whose CENTRES it stands on"* is
   what makes ownership legible — but **a unit square reliably contains a point of a unit lattice
   only while it is axis-aligned.** Turned 45° its axis-aligned reach falls to 1/√2 ≈ 0.707, so a
   1×1 between tile centres slips past all four and `CoveredTiles` came back **empty**: the building
   could not be selected and **no builder could ever raise it**, because `SiteAt` reads the site from
   the tile the builder is standing on (D108). ⭐ **The rule gained a floor** — *a building always
   stands on at least the tile its centre is in* — and **collision became real geometry**, a
   separating-axis test over the two rectangles, which is what §7.3 promised in as many words and
   what tile occupancy could not do once two buildings could straddle one boundary. ⚠️ **Touching is
   apart (`>=`), and that is load-bearing**: two 1×1s on adjacent tile centres are exactly one apart
   with radii summing to exactly one, so a strict test would refuse every neighbouring pair in every
   village.

4. ⭐⭐ **THE CENTRE RULE ANSWERS "WHOSE GROUND?" AND THE RECTANGLE ANSWERS "WHAT DID I
   CLICK?" — TWO QUESTIONS, AND THEY NEEDED TWO ANSWERS** (D339, found by Joe playing):
   *"there are areas of a building in which clicking selects a non-building tile even though part
   of the building looks like it is in that spot."* ⛔ **This does NOT reopen §7.3.** The
   centre rule is untouched and is still what the sim believes about ground; it is what makes
   ownership predictable by eye. **A turned building is simply DRAWN over tiles it does not claim**,
   and the click was rounded to a tile before anything was asked about buildings. ⭐
   `Footprint.Covers(Point)` is `StandsOn`'s body factored out — one copy of the
   arithmetic, because `Fixed` multiplication is not associative — and
   `SimWorld.WhatStandsUnder(Point)` answers with an **anchor tile**, so every tile-keyed
   finder resolves it unchanged. ⚠️
   **The view falls back to the rounded tile when nothing is under the point, and that is
   load-bearing:** a true-rect test alone would lose D331's anchor forgiveness for a small turned
   building. *Asking the rectangle first and the tile second can only add a hit.*
   - ⭐ **AND BETWEEN TWO DRAWINGS, THE NEARER** (D1022, Joe: *"i couldn't demolish the well by the smithy - it chose the
     smithy when i clicked on the well."*). The fallback rounded a click in the gap between a turned smithy and the well beside
     it to the smithy's tile — the smithy's ground by the centre rule, but its drawing further off than the well's. **A click
     on no drawing that rounds to a building's tile now goes to the building drawn nearest it** (`SimWorld.WhatStandsNearest`,
     `Footprint.GapSquared`, one copy of the rotation with `Covers`); bare ground stays bare ground, and D331's anchor
     forgiveness stands, since a building is always within reach of its own anchor. Guarded by
     `AClickBetweenTwoDrawingsMeansTheNearer` (his pose) and the probe's `demolish between:` line.
   - ⛔ **AND THE HIGHLIGHT HAD TO LEARN THE SAME THING, ONE COMMIT LATER** (D341, Joe again): *"it looks off visually, because the building's square is outlined, which doesn't align with the building itself."* **Teaching the click and not the outline left the mismatch on screen**, which is worse than not fixing either. *When a rule about geometry changes, every reader of that geometry changes with it — the click, the highlight, and whatever asks next.*

6. ✅ **A DEMOLITION OR A MOVE PUTS BACK THE BUILDING THAT STOOD, AT ITS ANGLE (D325, guarded D455).**
   The site records the facing read while the building stood, so nothing after needs it. ⛔ The
   guard's first run found the KIND wrong: a store was asked for its building through its store
   kind, which answers the first row — a longhouse being pulled down was a 2×2 warehouse site, and a
   moved one went back a warehouse. A store now records what it was raised as
   (`StoreBuilding.RaisedAs`, read through `SimWorld.BuildingKindOf`; hashed sparsely, only when it
   is not its kind's own row). `FootprintTests`: the demolition, the move, the fingerprint.

5. ⛔ **The locale guard scored ZERO on its red check and is kept anyway — knowingly.**
   `FixedTests.TheLocaleCannotChangeWhatAFixedLooksLike` stays green when every
   `InvariantCulture` in `Fixed.ToString` is swapped for `CurrentCulture`, because the
   implementation is culture-proof *by construction*: it formats two integers with no specifier and
   joins them with a literal `'.'`. **It guards nothing today.** It is kept as a ratchet — it fires
   the day somebody reformats the fraction through a `decimal` or an `"F6"` — and the zero is
   written down so nobody reads it as evidence the risk was faced.
6. **`Fixed` has no `Sqrt`, deliberately.** Nothing calls it until real distances arrive; it lands
   in the slice that needs it, with the guard that needs it.
7. ~~**What the game should DO when a tick throws**~~ ✅ **Answered, D364 (`tick-loop.md §5d`):**
   `SimLoop.Fault` remembers the throw and re-throws it on every later step, running nothing; the
   game pauses, refuses the speed keys, writes one sentence in the death colour with the system,
   the calendar, the cause, the log path and the seed, and keeps drawing the last state. Not a
   recovery — save/load will want the same door for a corrupt file.

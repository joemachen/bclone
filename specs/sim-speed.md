# The sim's speed — indexes and holds for what Phase 7 made dear

**Status:** ⭐ merged into `main` under Joe's overnight word (2026-12-17 23:35) — built D1284, merged `3b445231` (D1285). Not pushed. *(Read "🔨 built on `slice/review-speed`… Not merged" until D1285.)*

**Why this exists:** the code review of 2026-12-17 (`review-code-upkeep.md`, findings 2 and 5–12) measured the village sim at
about twice Dec 15's cost per tick. Phase 7 took the goods from 22 to 54, and many everyday loops run over every good. CLAUDE.md's
rule applies: *nothing derivable incrementally may be rebuilt per tick or per frame.* Every change here keeps the answer exactly
as it was. No golden may move, and none did.

## 1. How it was measured

- **No profiler is installed**, and fetching one would be a download. So:
  - a throwaway harness timed each `ISimSystem` on the clean playthrough;
  - a throwaway script put a timer at the top of every method in `BehaviorSystem*`, `SimWorld*`, `LabourQuota` and
    `StoreBuilding`.
  
  Both were removed after use. The instrumented numbers rank the costs; they are not real times, because tiny methods carry the
  timer's own weight.
- **The timings:** Release, three tests, each run twice back to back, the machine otherwise idle.
  - the review's bisect test: `CleanPlaythroughTests.AFullVillageRunsForACenturyAndAHalf…`;
  - two of the heaviest village runs in its table: `MarketTests.ADeadFamilysLarderDoesNotStayStranded` and
    `PhaseSixGoldenTests.EveryPhaseSixSystemTurnsOver`.

## 2. What it found

The review's candidates were not where the time went:

- **The clean playthrough:** 85 % of the behaviour system's time was the marketer's restock plan.
  - `OfferMarketRestock` asks `CounterShortOf` of every good of every market.
  - That asks the market's room for the good (`StoreBuilding.Keeps`).
  - That asks `KnowsOf` of every good.
  - Each `KnowsOf` builds the unlock sentences (`WhyNotYet`, `WhyCannotGrow`) only to test them for null, and builds a `Batch`
    per batch row only to read its output.
  - Result: about 15,000 `KnowsOf` per decision, 25 million in the run, and 159 million batches built.
- **The Phase Six golden run:** a third of the run was the house chooser asking `BesideAWell` 3.5 million times, at nine
  `Covers` per well.
- **The review's own candidates, measured:**
  - `GoodWorthClearing`: 0.6 s of 16 s;
  - `LabourQuota.For`: 0.5 s;
  - `TheVillageWantsMoreFood`: 0.2 s.
  
  They are fixed too, being cheap and exact, but they were not the cost.

## 3. The changes

| # | What | Where | How it stays exact |
|---|---|---|---|
| 3.1 | **What the village knows, held still for one planning pass** | `SimWorld.HoldWhatTheVillageKnows` and `KnowsOf(Goods)`; held in `OfferMarketRestock`, `LoadForTheMarket` (its reading loop), `CounterWantsStocking`, `LabourQuota.MarketersWanted` | Each good is asked once inside a hold. A hold may only wrap a pass that changes nothing the village knows. `CheckHeldKnowledge` re-asks every held answer and throws on a difference. `SpeedIndexTests` runs a village 30 years with it on. |
| 3.2 | **A row's own output read off the row** | `KnowsOf` | `BatchFrom(row, choose: false)` for a row not `FromTheProduct` always builds a batch whose output is `row.Output`, so the row is read instead. The carpenter's row still builds its batch. |
| 3.3 | **The wells' rings as a set** | `SimWorld.BesideAWell` | Laid from the wells' footprints and checked against them at every ask, so a well raised, moved or pulled down lays them afresh. `BesideAWellByScan` is the rule itself; the test holds the two equal on every tile at four points of a run with wells raised and pulled down. |
| 3.4 | **Id lookups through a self-checking index** | `IdIndex<T>`, used by `FindWorkplace`, `FindVillager`, `FindHousehold` and `HouseholdOf` | A hit is believed only if the list still holds that id at that place. Anything else walks the list as before and rebuilds the index, so the answer is the scan's: the first with that id. |
| 3.5 | **Living members counted once, not per ask** | `SimWorld.LivingMembersOf` | One count per household, kept until a villager's `Alive` or `HouseholdId` is set (their setters raise `Villager.MembershipEdits`) or the list grows. The counter is static and `Interlocked`, so another world's edit only makes this one count again. |
| 3.6 | **Every good's held total in one sweep** | `SimWorld.HeldOfEveryGood`, read by the harvest's limit check | Integer sums, so the order changes nothing. A good with no limit is never "met", so it isn't summed. |
| 3.7 | **Nothing held is never short** | `AStandingShopIsShortOf` | Every batch takes at least one of its input (refused at load otherwise), so `held <= 0` returns false before walking the shops. |
| 3.8 | **The village's food need asked only where it's read** | `BehaviorSystem.Decide` | Computed at the same place, only for the hunter, the fisher and the forager, the three branches that read it. Every other decision computed it and never looked at it. |
| 3.9 | **The 24 valleys four at a time** | `MapGenerationTests.MostSeedsProduceAValleyAVillageCanLiveIn` | Each valley is its own world, read back in seed order, with every assertion as it was. *Passed over:* four classes of six seeds, which would need a count shared across classes for the test's bar. |

⛔ **Derived, never hashed** (D335), like every other index in the sim.

## 4. Timings (Release, each test run twice back to back)

| Test | Before | After |
|---|---:|---:|
| `AFullVillageRunsForACenturyAndAHalf…` | 22 s, 21 s | 8 s, 9 s |
| `ADeadFamilysLarderDoesNotStayStranded` | 43 s, 42 s | 23 s, 23 s |
| `EveryPhaseSixSystemTurnsOver` | 44 s, 43 s | 19 s, 19 s |

## 5. Left, measured, for later

None of these was large enough on its own for tonight:

- **Route planning** (`Travel` → `PlanLeg`): the largest share left, and real work.
- **A market's room for each good** (`StoreBuilding.Keeps` / `SetLimitsBut`): still O(goods) per ask inside a hold. A per-hold
  table would end it.
- **The house chooser's free-ground sweeps** (`WhatThisWouldWallOff`, `TheFreeGroundAfter`): the next third of the Phase Six
  run.
- **`TryFetchPaper`** → `HouseholdIsWriting` / `HasASpareBed`.
- **The view's costs** (findings 3, 4, 9): `Main.Refresh`'s quota every frame, `IdleNote` per workplace per frame, the heap
  chips. The suite cannot see these; they need a played frame.

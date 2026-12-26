# The labour plan, made once

> Status: **✅ built, measured and merged into `main` (`efe50788`) at Joe's *"Merge it"*, not pushed** (D1403). The report that found it: `big-village-report.md` §3 (D1400).
> Joe, 2026-12-26: *"yes to all"* to the order (D1401), and *"Yes, start it"*.
> Owner: Joe + Claude Code. The village itself does not change: no golden may move.

## 1. The goal

A workplace standing empty costs the picture nothing extra. Every badge and card says what it says today, at the moment it says it today, paused or not.
Serves Non-Negotiable 2, and the rule that nothing derivable is rebuilt every frame (`CLAUDE.md`).

## 2. What is wrong

The village's **labour plan** (`LabourQuota.For`) says how many hands each trade should have. It reads every villager, home, workplace and store, some of them many times over.
A building with nobody in it wears a badge only if the plan wants hands there, so `SimWorld.IdleReasonOf` makes a whole plan to answer for one building. The view asks:

| Who asks | How often, before |
|---|---|
| `VillageMap.DrawTheBadges` | every frame, for each building in sight |
| `YardStateOf`, and the materials' and kitchens' yards | every frame again, for each that shows its work |
| a workplace's card, the trading post's window | each time the panels' words are read (`view-speed.md` 3.11), up to four plans a card |
| the Professions panel (`Main.Refresh`) | each time the panels' words are read, one plan |

About 23 plans a drawn frame at 207 people.

## 3. The rule

**The screen's questions share one kept plan. The village's own never see it.**

- `SimWorld.KeptPlan` (`KeptLabourPlan`) makes a plan when first asked, hands the same one back until something it reads may have changed, and then makes another.
- `IdleReasonOf`, `IdleNote`, `NobodyPostedNote` and `LabourQuota.WhyTheVillageWantsNone` / `MakesDo` take it as a choice. **Left out, they make a fresh plan, as before.** The view passes it; `LabourAllocator` and
  `LabourSystem` do not.

## 4. When a kept plan is out of date

What the plan reads: who is alive, old enough and well enough; who works where, their tools and coats; every home's larder, woodpile and cart; every workplace's seats, staffing number, choice of good,
ground, buffer, herd and building site; every store's goods, limits and settings; the village's limits and numbers by trade; the painted zones and the ground; the season; what is known; the trade orders, the boat and the region.

All of it changes in only two ways, so those are what is watched, not each thing.

1. **A tick.** Everything the village does for itself happens inside one. A plan made at another tick is out of date.
2. **The player's hand, between ticks,** paused or not. The view cannot reach inside the sim (`InternalsVisibleTo` is the tests' alone), so a change comes in through a public method: about fifty of them, *doors* below.
   - Each door calls `ChangedOutsideTheTick()`, which moves one counter.
   - The brushes and the two sets of numbers are counted by what they change: `ZoneMap.Edits` and `TerrainGeneration` were there, and `JobLimits` and `StockLimits` gain an `Edits` of the same shape. These move only on
     a real change, so a brush held still costs nothing. `StandingGeneration` is not watched: a door covers every building that goes up or down, and that counter also moves for houses only being tried.
   - Three switches the screen flips with no method between (letters, nomads, who shares out the work) are not in the plan. A test holds the list to those three.
   - A forester's hut told to plant only was set straight on the building. It has a door now, `SetWorkMode`, and the screen can no longer write it.
   - A tick that throws half-runs and leaves the clock where it was, so `SimLoop` moves the counter there too.

A kept plan is used only while the tick and all of these stand where they stood when it was made. Another village (a save opened) is another `SimWorld` with a kept plan of its own.

**Why a counter and not a comparison of the state:** comparing would walk most of what the plan walks, every frame. **Why not simply once a frame:** that is the rule broken more slowly; at 306 people a plan is over 2 ms of an 11 ms budget.

**A forgotten door** would leave a paused badge wrong until the next tick. Two guards against it: §6's first and third.

## 5. Determinism

`LabourAllocator` and `LabourSystem` ask part-way through a tick, while people are being moved, and a door may run the allocator between ticks (D396). There a kept plan would be wrong, and worse, whether one had been made would
depend on whether anybody was looking. So the sim never takes it. The kept plan, its counters and its count are not hashed and not saved (D335).

## 6. Tests

`KeptLabourPlanTests`, in the sim's suite:

1. **Equal after every kind of change.** A paused village and 31 things done by hand, each in a village of its own: after each, the plan was made again, it is the fresh plan trade by trade, and every building's sentence is
   the fresh sentence. Also over a year of ticks, and after a tick that throws half way.
2. **The count.** A paused village with a dozen empty buildings asked about sixty frames running makes one plan; one tick later, one more; with more people asked for than there are, one more.
3. **No door forgotten.** Every method the view's code calls on the village that can change it is either a door that moves a counter or is on a short list of those that change nothing the plan reads, with the reason. A new one fails until it is put in one.
4. **Nobody takes the wrong one.** The view's code never makes a plan or asks for a sentence without the kept plan; the sim's code never reads the kept plan; a village looked at every tick ends identical to its twin nobody looked at.

The probe's `labour plan:` line: the real map and the panels are asked for ten frames of a paused village, and one plan is made; then four numbers are put to nought by hand, and each is in the very next badge as a fresh plan says it.

Every guard was broken on purpose, in throwaway copies: 24 breaks in the sim's suite and three in the probe, 27 red. Five of the 24 scored nothing at first (a throwing tick, the two asked again when the numbers ask for more people
than there are, and copying either set of numbers over), so two tests were strengthened and two cases added until each went red.

## 7. Definition of done

Before and after timed at 1× on the poses of 109, 207 and 306 and on copies of Elderwood and Willowdale; badges and cards compared, old code and new, on all of them; the four checks; Joe has a summary in plain words.

## 8. What it did

Windowed, 2560 × 1440, 1×, zoom 24, panels closed, the wait for the screen off, the build `run.bat` plays, 22 s a run, one at a time on a quiet PC, two runs each. Before is `main` at `c1d15756`, after is this branch with it taken in.

| Village | Frames a second, before → after | Ordinary frame, middle | Nineteen in twenty under |
|---|---|---|---|
| 207 people, posed | 16, 16 → **41, 41** | 61, 59 → 23, 23 ms | 75, 70 → 28, 28 ms |
| 306, posed | 19, 18 → **32, 32** | 50, 51 → 29, 29 ms | 59, 59 → 35, 35 ms |
| Elderwood, 75, real | 44, 43 → **77, 79** | 21.6, 21.8 → 11.8, 11.8 ms | 27, 27 → 17, 16 ms |
| 109, posed | 78, 76 → **85, 83** | 11.8, 12.1 → 10.8, 11.1 ms | 16.6, 17.3 → 14.8, 15.1 ms |
| Willowdale, 137, real | 79, 79 → **80, 79** | 11.4, 11.5 → 11.5, 11.6 ms | 16.2, 16.5 → 15.4, 15.7 ms |

- The gain is where the empty workplaces are, as D1400's trial said (44, 34, 88 and no change for Willowdale).
- An earlier set, before the painted workshops came in, said the same: 207 people 16 to 38 and 43, 306 19 to 33 and 31, Elderwood 43 and 41 to 81. Five of its runs were thrown out, other sessions' games or tests under them.
- **What is left at 207 and 306 people is over the budget** (11 ms, at 150): the fences are the next cost, and Joe's to call.

**The words.** On eight saves of the five villages, run on for 45 s each with a number changed by hand every fifth tick: 22,290 looks at every building's three sentences and every trade's numbers, the kept plan against a
fresh one, which is how it was always asked. **None differed.** Each village ended with the same hash as a twin given the same changes and never looked at.

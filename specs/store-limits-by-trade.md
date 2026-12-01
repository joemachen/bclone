# Spec: The store limits, trade by trade

> **Status: ✍️ SPECCED (D1003, 2026-11-30) ON `slice/store-limits`; ✅ JOE'S TWO CALLS AS RECOMMENDED (D1004, *"Both as
> recommended"*); ✅ BUILT (D1004), red-checked; ✅ PLAYED, APPROVED AND MERGED INTO `main` AT HIS WORD (D1005, `a6f8ddc1`).** *(Read "⏸️ UNPLAYED" until D1005.)* *(Read "NOTHING BUILT. ⏸️
> TWO CALLS JOE'S" until D1004.)* His rule (D999) and his eight calls (D1000, *"all as
> recommended"*) are §1 and §3. Owner: Joe + Claude Code. Format per `METHODOLOGY.md §2`.

## 0. Joe's words

> *"hunters: should stop hunting for meat at whatever the store limit is set it. but they should still hunt for leather and
> discard the meat if the leather cap isn't reached."*
>
> *"all professions should do their job until the store limit is met. that is what the player says they should stop at - its
> the player's decision. we might have some nuances, like farmers will still sow fields if the store limit is met, they will not
> harvest ripe fields if the limit is met. … Some professions may have nuances like the hunter and the farmer examples. we'll
> have to iron those out, so ask me before proceeding."*

and to the eight calls put to him: *"all as recommended"*.

## 1. Goal

**A stock row is the player's word for where a trade stops — and nothing else stops it sooner or keeps it going later.**
Where a trade does something under a met row, it is because the row asks one thing and the trade has a second job the row
says nothing about (the forester's planting, the farmer's sowing, the hunter's hides), and the card says so.

## 2. Pillars served

- **Legibility (§1):** one number per good, set by the player, read the same way by every trade. Today the hunter breaks it —
  the hides keep the hunters out until the meat is **twice** the row (D714), a number the player never typed and no card shows.
- **Traceable over clever:** a carcass in the woods shows the waste the player's rule makes; meat that vanished would be a
  number going nowhere.
- **People, not a spreadsheet:** a hunter who takes the hide and leaves the meat is a choice a village could make and a player
  can see.

## 3. Today, trade by trade — read off the code (D1003)

| Trade | At its row, today | Joe's call (D1000) | Change |
|---|---|---|---|
| Forager, fisher, woodcutter, quarrier, miner, herdsman | stands down | the same | — |
| Miller, baker, tailor, carpenter, brewer | the workshop stops at its output's row | the same | — |
| Smith | stops when every smithy's chosen kind is at its row | the same | — |
| Forester | stops felling; plants bare ground (D146) | (5) keep planting | — |
| **Farmer** | **sows whatever the stock; does not reap a ripe field while its crop's row is met; a crop standing at winter is lost** (`SimWorld.MayReap`, Joe 2026-09-05) | (4) exactly this | ⚠️ none — see the correction below; one gap closed (§5) |
| **Hunter** | stops hunting for meat; **hunts on for hides until the meat is twice its row** (D708, D714), and **keeps the meat** | no cap; the meat of a hide-hunt left in the woods to rot (1); no leather row, no hide hunt (2) | **§4** |
| Herbalist | gathers herbs to their row; always tends the sick | (6) as today | — |
| Builder, marketer, merchant, teacher, tavern keeper, groundskeeper | keep no row, never stand down | (7) as today | — |

⛔ **A correction (D1003): D999 and the table put to Joe said the farmer *"stops sowing at a met limit and still harvests a
standing crop (the reverse of his example)"*. That was wrong** — read off stale comments (`LabourQuota.cs` naming a
`SimWorld.MaySow` that no longer exists, and that method's orphaned doc in `SimWorld.cs`). The code has done what Joe asked
since 2026-09-05 (`MayReap`, *"farmers should plant in spring whether or not the food limit is met — they just shouldn't gather
it"*), pinned by `FarmDemandTests.AMetFoodLimitStopsTheReapingAndNotTheSowing` and `BarleyTests`. His call (4) is today's
behaviour, and this slice changes the farm only where §5 says.

## 4. The hunter

### 4.1 The rule

- **Meat under its row:** the hunter hunts as today; the kill's meat and hide go to the lodge.
- **Meat at its row, leather under its row** (both rows set): the hunter **hunts for the hide**. The kill's hide goes into his
  arms and to the lodge as today; **the meat stays where the animal fell, as a carcass** (§4.2). **No cap**: D714's
  *twice the meat row* goes — `second_good_cap_percent`, `PastTheSecondGoodCap` and `SecondGoodCapNote` are deleted.
- **Meat at its row and leather at its row, or no leather row:** the hunters stand down, as today (call 2: a hide hunt needs a
  number to hunt to).
- **Meat already in the lodge over the row:** carried in, as today (call 3; D683's carriers).
- `KeptWorkingForItsSecondGood` asks *room for the second good* (`SomewhereToPut(leather)`), not the first — a hide hunt needs
  somewhere for hides, not meat.

### 4.2 The carcass

- **A new world record, `Carcass`:** tile, meat, the tick it rots. Not a `GroundStack` — a heap counts against its row
  (`OnTheGround`, §4.5 of `stock-limits-and-laborers.md`) and is fetched by whoever is spare; a carcass is neither. **It is not
  food, not counted, not fetched.**
- **It rots** at its tick and is gone (§9 call b: how long). One per kill, where the hunter stood when the hunt finished.
- **Seen:** drawn on the map as a small dark mark where it lies (a stand-in; 🎨 the art lane's to paint), and named on the
  tile's card — *"a carcass, left for its hide — rots in N days"*. The village log says it once a season, not per kill:
  *"The hunters left 4 carcasses in the woods this summer — the village had its meat, and wanted the hides."*
- **Saved as two optional keys** (`carcasses`, `carcasses_left_this_season`) — ⛔ *not* a format bump, which the draft said: a
  bump refuses every save of another format (D507), Joe's Ashbourne included; an older save reads with none (D1004). **Hashed
  only when there is one** (`DestroyTiles`' shape, behind its own tag), so a world with no carcass hashes as before and no golden
  moves (§7).

### 4.3 The card (call 8)

The lodge's card says why its hunters are doing what they do, ahead of the swollen-buffer sentence:

- hunting for hides: *"The village has its 2,500 meat — the hunters hunt on for the 200 leather it asked for (79 held), and
  leave the meat in the woods."*
- both met: *"The village has its meat and its leather — the hunters wait."*
- the swollen-buffer sentence as today when the meat row is met and they are carrying.

## 5. The farmer — one gap closed

The reap gate is read when a farmer **chooses** a field (`NextFieldToWork`, `FarmerSeatsWithGroundToWork`) but not when he
**arrives** (`BehaviorSystem.ArriveInTheField`) or **finishes** the reap — a farmer already walking out reaps one more field
after the row is met. **He re-asks `MayReap` on arrival** and turns back with nothing, as a quarrier does at a met stone row.
The stale comments (`LabourQuota.cs`, two; `SimWorld.cs`'s orphaned `MaySow` doc) are corrected.

## 6. What does not change

Every other row in §3. The quota's shape (`StoppedByAStockLimit`), D683's carriers, D146's planting, the herbalist's tending.

## 7. Tests (sim) and goldens

- **Hunter:** `LodgeCarriersTests` — `PastTwiceTheMeatRowTheHidesWait` **deleted** (the cap is gone) and replaced by
  `FarPastTheMeatRowTheHidesAreStillHunted`; `AMetMeatLimitKeepsTheHuntersOutForTheHidesWhileLeatherIsShort` gains: the
  kill's meat is a carcass, the lodge gains no meat, the village's meat does not rise. New: a carcass rots at its tick; a
  carcass is not fetched and not counted (`HeldAgainstItsLimit` unchanged); no leather row ⇒ no hunt; a save round-trips a
  carcass; an older save reads with none.
- **Farmer:** a farmer walking out when the row is met turns back with nothing.
- **Goldens:** no golden poses a hunting lodge (D1003's survey) — none should move through the hunt. The farm gap reaches
  only a golden with a farm under a **met** wheat row: `PhaseFiveGoldenTests` holds a wheat row of 2,000 — **measured when
  built**, and if it moves, by ablation (D990's trap).

## 8. View

The carcass's mark and its tile line (§4.2); the lodge's sentences (§4.3). Probe line `carcass:` — a posed carcass is drawn
on its tile and named on the tile's card; the lodge card's hide sentence is posed and fits.

## 9. ⏸️ Joe's calls

**(a) A crop held back by his row, and the farm's memory.** ✅ *As recommended (D1004).* A farm learns each autumn how much it can bring in
(`LearnFromTheAutumn`): a crop it did not reap counts against it, and the farm sows less next year. Today **a crop held
back by the row counts the same as one the hands could not reach**, so a full granary teaches the farm to sow less —
which reads as the farmer stopping sowing at the limit, the thing Joe's rule says he must not do.
*Recommended:* a crop held back by the row does not count against the farm's memory — it sows the same next spring.

**(b) How long a carcass lies.** ✅ *As recommended (D1004).* *Recommended:* **10 days** (`carcass_rot_days` in `data/sim.config.json`) — long enough to
be seen at the village's pace, short enough not to litter the woods.

## 10. Definition of done

1. §4–§5 built, the docs in the same commits; `hunting.md` §6b's D708/D714 lines annotated.
2. Every new guard red-checked and its reds counted (D326).
3. The four checks; the suite runs (sim files change).
4. Joe plays a village whose meat row is met and leather is short.

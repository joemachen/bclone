# Spec: 7D — The fields and the kitchen garden: rye, and a garden in every cottage's yard

> Status: **📝 SPECCED on `slice/fields-garden` (D1241) — ✅ JOE'S SEVEN CALLS ANSWERED, ALL AS RECOMMENDED (§0); ⭐ BUILT — RYE (D1242), THE KITCHEN GARDEN (D1243) — AND MERGED INTO `main` (`e9267b24`, D1244), PUSHED; ITS YIELD AND WHO WORKS IT PUT BACK TO JOE (§6). ⭐ TWO BEDS OF 24, NOT FOUR OF 12 (§5.2a, D1386), built on `slice/beds-and-sites`, NOT MERGED.** Started at Joe's
> *"Start 7C's pictures and 7D, fields and kitchen garden, together."* (typed in the coordinator's session, 2026-12-15). The
> same slice carries the word before pulling down an orchard or a field (D1240, `pull-down-word.md`), built first.
>
> Neighbours: `phase7-content.md` §4 (7D's job and rows), §8.1 and §8.8 (each row's home), §9 call 4 (the vegetables are forage,
> peas and beans one row, *beans*); `orchards-bees.md` (7C, the model: rows in the file and in C#, a latch, `ShippedRowsTests`);
> `barley.md` (a crop as a row, a farm's *Grows*); `drought.md` (a dry year withers unwatered ripe tiles, call 8: *"barley
> withers half as often"*, not in that piece); `fire-and-blight.md`; `health.md` §5 (the five food groups, the meal rule);
> `organic-housing.md` §3 and `fences-as-walls.md` §9 (the plot, the yard, its one gate); `house-tiers.md` §4.6 (the kitchen
> garden in the perk table: *cottage and manor, later, its own slice*); `storage-and-distribution.md` (D385, D399: every load
> to a store, nobody produces food for their own larder).
>
> *(Read "not pushed" until D1282: every commit above is on `origin/main`, which reached `9d170821` on 2026-12-17.)*

---

## 0. ✅ Joe's calls — in plain words, each with a recommendation

> ✅ **Answered in this session, 2026-12-15 (D1241): all seven as recommended** — rye learned at the first dry year's warning
> and eaten as grain; gardens on cottages and manors, tended by someone with no job, the lift to a store, 12 a bed; turnips
> not fodder in 7D. Each was put to him with the words he would see, in two sets.

**Rye**

1. **How rye is learned.** What you would see: a farm's *Grows:* offers rye beside wheat and barley; the card says *"Rye —
   it stands a dry year better: half as many tiles wither."* **Recommended: (A) learned when your first dry year is
   told** — the warning at the thaw (*"the old ones say this summer will be dry"*; a season sooner with a schooled reader of
   the year) also says *"The old farmers remember rye: it stands a dry summer better than wheat or barley."* The answer
   arrives with the trouble, in time to sow it that spring. **(B)** Learned after the first dry year withers a field — learned by losing a harvest, so the first dry
   year always bites. **(C)** A forager's find at a number, barley's route — but nothing about foraging says *rye*.
2. **What rye is for.** **Recommended: (A) eaten as grain, like barley, not milled** — wheat stays the bread crop, barley
   the ale crop, rye the safe crop. Same yield as wheat (67 a tile); half the withering in a dry year (25 % of unwatered
   tiles against 50 %). **(B)** The mill grinds rye too, the brewery's *Brews* shape (*Grinds: wheat / rye*) — rye bread,
   bigger: the mill, its card and its batch row all learn a choice; better with the kitchen (7G).

**The kitchen garden**

3. **Which homes have one.** What you would see: the back of a home's fenced yard dug into beds, a household member walking
   out through the gate to sow in spring and lift in autumn, the home's card saying *"The garden: onions this year — ready
   to lift."* **Recommended: (A) cottages and manors** — the house-tiers table already says so (*"later, its own slice"*):
   a cabin's family is busy surviving, and it gives the cottage one more reason. In your villages that is nearly every home by
   Year 35 (Ashbourne 37 of 38 homes, Elderwood 24 of 24, Ravenscar 14 of 14 and 21 of 21, Willowdale 39 of 39; Fernhollow
   at Year 29 has none yet). **(B)** Every home, cabins too, from the start.
4. **Who tends it.** **Recommended: (A) a household member with no seat** — a laborer, or anyone whose trade has nothing for
   them today — as *fallback work*, DESIGN's own words for it (D357): it never takes a hand from a workplace. A household
   with no spare hand leaves its garden unsown that year, and the card says so. **(B)** Anybody in the household as a rest
   spell begins, the water trip's shape — more gardens tended, but a farmer walking home to sow beans.
5. **Where its food goes.** **Recommended: (A) to the nearest store with room, like every other load** — your own rule twice
   (D385 *"go with (b)"*, every load to a store; D399, nobody produces food for their own larder), so the village's counts,
   the market and the limits all see it. **(B)** Into the household's own larder — reads more like a kitchen garden, but it
   reverses D399 and is food no count in the village can see.
6. **What it grows, and how much.** **Recommended:** the garden is **the back of the yard, up to 4 tiles** (*"four yard tiles
   is a kitchen garden's worth"*, `organic-housing.md`); a smaller yard has a smaller garden. It grows **one vegetable a
   year, in turn** — cabbage, onions, carrots, turnips, beans — each household starting at a different one, so the village
   sees all five. **12 a bed a year**: a full garden lifts 48, about a third of what one person eats in a year (your villages
   eat 120–145 a person). In Ashbourne that is about 1,700 a year from 37 gardens — some 13 % of what the village eats, a
   little over half what its foragers bring. **Lower: 6 a bed** (a garnish). **Higher: 20** (a real food source, more than
   the foragers'). All five are **forage** in the diet (your call 4, D1033). *(Two beds of 24 since D1386, your "Yes, two beds": §5.2a.)*
7. **Turnips as winter fodder.** **Recommended: not in 7D** — turnips are a garden vegetable here, eaten like the rest. Feeding
   them to the herd is code in about ten places (hay is the one fodder, named by hand), and the farmyard (7F) is where the
   herd gets its next look. **The other way:** in 7D, the herd eating turnips from the barn when its hay runs out.

**Not a call, a note — the lane in front of a gate is already settled.** The tracker's *"a building on the lane in front of a
gate"* was refused at your word in September (D448, built D456: *"That is the lane in front of the Thatchers' gate — it would
shut their yard"*). The garden is the first thing anybody walks through a gate for, and that refusal is what keeps the way in
open. Nothing to build; §8.8's row is closed by this spec.

**Said honestly, from the measurement (§6):** none of your villages is short of woods (2,700–3,500 forest tiles left) and
plain diets are rare (0–17 people, mostly *nothing but fish*), so the garden's *diet* job — forage at home in a valley whose
woods are gone — is not a pressure your villages meet today. Its draw in them is people visibly working their own yards,
and food from hands that had none to do. Rye's job is real: in six years stepped on from your saves, a dry year withered
**11, 12, 12, 6 and 12** field tiles in four of eight villages, and **5 to 98** of each village's field tiles lie beyond any
well's or the river's reach.

## 1. Goal

Two answers to pressures the village already has (`phase7-content.md §4`): **rye**, the hardy grain — a second answer to
drought, for fields far from a well; and **the kitchen garden** — a household's own beds in its own yard, tended by whoever
has no other work, its lift counted as forage.

## 2. Pillars and non-negotiables

- **§1.1 legibility.** Rye's half-withering is said on the farm's *Grows* row, the dry year's card line and the tile; a
  garden's vegetable, its state and who tends it are on the home's card; nothing is an unseen multiplier.
- **§1.2 meditative pace.** No new control. A garden is not placed or set: a cottage has one. Rye is one more choice on a
  card that already has one.
- **§1.4 people.** *"Hester lifted the Ashford onions"* — a household working its own yard is a person's story.
- **§2.2 smart labour.** A garden takes nobody from a workplace (call 4); the seats are untouched.
- **D385 / D399.** Every load to a store (call 5).
- **D357.** Not a yard *module* with passive home ticks: a person walks out, works, and carries the lift.

## 3. What exists today, read off the code (`ffa84317`)

- **Crops are rows** (`CropRow`: `id`, `name`, `yields`, `bears_after_years`; wheat 1, barley 2, apples 3, pears 4, cherries
  5). A farm's *Grows:* lists every non-tree row (`Main.Cards.cs`), so a sixth row shows there with no view code. Yield is
  one global key, `crop_yield_per_tile` 67.
- **A dry year** (`SimWorld.Drought.cs`) withers an unwatered `Ripe` tile when a per-tile hash falls under
  `drought_withers_percent` (50). The tile's crop is in hand there, so a per-crop rate is one line. Rye's withered tiles are a
  subset of the same draw.
- **Learning by latch** — `BarleyLearned`, `OrchardLearned`: a hashed bool, a save key, a tech node whose condition reads it.
  `TechCondition.ForageGathered` *is* barley's latch, so rye needs a condition of its own.
- **Every home has a fenced yard** with one gate (D388, D404, D411): `Household.FencedTiles`, fixed when the house is marked,
  hashed. Measured: 2–12 tiles, mean 5.4–7.7, no home without one (§6). Nothing walks into a yard today.
  *(⚠️ Wrong as written — those counts include the house's own tiles, which the fence also holds. Beyond the walls: 0–10 tiles,
  mean 3.4–5.7, and 36 of 183 homes have none. See §6's correction, D1243.)*
- **Nobody produces food for their own larder** (D399), and every load goes to a store (D385).
- **The five food groups** are a column on the good (`food_group`); a vegetable is `Forage` with no diet code.
- **A good no crop row yields is known from the founding** (`KnowsOf`, D825): the five vegetables need the same hiding rows
  give, or every market sets their room aside from Year 1.
- **Fodder is hay, by hand** (`Goods.Hay` in about ten places).
- **Nothing is built on the lane in front of a gate** (D448, D456; `FencesAsWallsTests.NothingIsBuiltOnTheLaneInFrontOfAGate`).

## 4. What the player sees — in order (as recommended)

1. **The first dry year's warning** (at the thaw, or the winter before from a schooled reader) says the old farmers remember
   rye; the moment names it once. A
   farm's *Grows:* now offers rye, its row saying *"stands a dry year better — half as many tiles wither"*.
2. **A dry year**: the farm's line counts rye apart — *"Of 14 tiles beyond a well's reach, 6 are rye: they wither half as
   often."* The withered tiles brown as ever.
3. **A cottage stands**: its yard's back tiles are dug into beds the next spring; someone with no seat walks out through the
   gate, sows, walks home. The card: *"The garden: 2 beds of onions — 1 sown so far."*
4. **Autumn**: they lift it and carry it to the granary: *"Hester Ashford lifted 48 onions from the Ashford garden."* (the
   log, once a garden). The beds lie bare over winter.
5. **No spare hand that spring**: *"The garden lies unsown this year — nobody in the house is free to dig it."*

## 5. The shape

### 5.1 Rye — crop 6 (calls 1, 2) — ⚙️ built at D1242

- A crop row `{ "id": 6, "name": "rye", "yields": "Rye", "withers_percent": 25 }`; `withers_percent` is new on `CropRow`
  (absent = `drought_withers_percent`), read by the dry year's draw for the tile's crop.
- A good, `Rye` (29): `"food_group": "Grain"`, nutrition 1, stored as wheat and barley are.
- Learned by a latch, `RyeLearned`, set where a dry year is told — both doors, `AtTheThaw` and the graduate's at the frost
  (call 1 A); a tech node `rye`, `unlocks_crop` 6, on a new condition `DryYearTold`. Saved `rye_learned`, hashed sparsely (a
  tag byte when set). An older save that has been told a dry year before learns it at the next telling.
- Not milled, not brewed (call 2 A). Blight can strike it as any crop.
- ⚙️ **As built (D1242):** `SimWorld.Rye.cs`. The latch is set at the telling whatever the data holds; the sentence names the crop
  the first `DryYearTold` node unlocks (none in a modder's data: no sentence). The farm's *Grows* row says *"It stands a dry year
  better: 25% of it beyond water withers, not 50%."*; the dry-year line adds *"— 4 of them rye, of which 25% wither, not 50%"*.
  Rye is not traded by the neighbours (7C's rule: a good joins trade the day it is wanted there).

### 5.2 The kitchen garden (calls 3–6) — ⚙️ built at D1243

- **Whose:** a household whose home is a cottage or a manor (call 3 A), once the garden is learned. ⚙️ *Learned with the
  cottage* — the first cottage standing is the latch (`GardenLearned`); a village with none has no garden.
- **Where:** the household's `FencedTiles`, the back first (furthest from the house), up to `garden_beds` (2; 4 until D1386). Held as the
  household's, not as terrain: a `Garden` record (the beds, this year's vegetable, its state: *bare / sown / ready*), hashed
  sparsely and saved. ⚠️ **Not field terrain** — the field year, the dry year and blight sweep `Sown`/`Ripe` tiles whoever
  owns them (7C's lesson, D1235), and a garden is none of theirs.
- **The year:** in spring a household member with no seat (call 4 A) walks out through the gate and sows (`sow_ticks` a bed);
  the beds are *ready* at autumn; they lift them (`reap_ticks` a bed) and carry the lift to the nearest store with room
  (call 5 A); unlifted at winter, it is lost, said once. Hand-watered: never a dry year's or blight's.
- **What:** one vegetable a year (call 6): the five in turn, the household's start set by its id. 24 a bed (`garden_yield_per_bed`; 12 until D1386).
- **The goods:** cabbage, onions, carrots, turnips, beans (30–34), all `Forage`, nutrition 1, hidden until the garden is
  learned (their limits set then, 7C's way). Turnips are not fodder (call 7).
- ⚙️ **As built (D1243):** `World/Garden.cs`, `Core/SimWorld.Garden.cs`, `Systems/BehaviorSystem.Garden.cs`.
  - *Learned* at the first spring a household lives in a standing cottage or manor (a moment, not a pause: *"A kitchen garden"*).
  - *Beds* are the fenced tiles off the plot's house, furthest from the home tile first, ties by row then column; re-laid each
    spring, so a home rebuilt or moved has the right ones. A home that is no longer a garden home loses its garden that spring.
  - *Who:* the errand sits in the idle ladder after the swollen-buffer carry and before helping with the harvest — after every
    trade has declined, so it never takes a seat-holder from their work (D357). One member at a time holds the claim
    (`TendedBy`); a claimant who is dead or doing something else frees it.
  - *The lift* is `garden_yield_per_bed` × vigour ÷ 100 a bed, into the lifter's arms, then to a store (`HaulOrSetDown`); they go
    on to the next bed while their arms have room. **A met limit leaves it in the ground**, as a farm's reap (D348): a limit
    that stopped nothing would lie.
  - *Winter:* the unlifted beds are said lost (*"The frost took 2 beds of onions in the Ashford garden…"*) and the beds bare.
  - *Card:* the home card's garden line (`GardenLineFor`), with a spring gone by unsown said plainly.

#### 5.2a Two beds, each giving twice as much (D1386)

Joe, on the crowded yards: *"does every home need to produce every vegetable? why not a max of 2 each, chosen at random? (or however
many makes sense)"*. Asked *"Two beds a home at most, each giving twice as much food?"*, with one vegetable a year in turn as now:
**"Yes, two beds"** (2026-12-24, relayed by the coordinator).

- `garden_beds` 4 → 2 and `garden_yield_per_bed` 12 → 24, in the file and in the code's defaults. Nothing else changes: the two
  tiles furthest from the house, the five vegetables in turn. A full garden still lifts 48, in one armful, for half the sowing and
  lifting; a yard of one or two tiles gives twice what it did.
- **A village already saved** changes over at its next spring, when every garden is laid out again. Until then it keeps the three or
  four beds it has dug, and none of that year's crop is lost. ⚠️ Each of them gives 24, so a garden dug at four lifts up to twice
  its old food that one autumn. Left so: it happens once, and nothing is lost by it.
- **Measured** (`tools/harness/ZzGarden.cs`, `ZZ_BEDS` and `ZZ_BED_YIELD`) on copies of his newest saves, two years on, the same
  save each way. The first autumn is the one above; the second is how it stays:

| Village | Garden homes, sown | Lifted in the second autumn, 4 of 12 | 2 of 24 | In the first autumn, 4 of 12 | 2 of 24 |
|---|---|---|---|---|---|
| Ashbourne, Y81–82 | 29, 17 | 606 | 632 | 555 | 1,081 |
| Elderwood, Y82–83 | 15, 4 | 164 | 162 | 220 | 440 |
| Hollowmere, Y27–28 | 6, 4 | 128 | 143 | 99 | 193 |

- **So the food is about what it was**, and gardens are still 2–5 % of what these villages eat. The homes sown are the same homes: it is
  whether anybody is free that decides (call 4), not how long the beds take. That is still his to answer (§6).

## 6. The numbers — measured, his to overrule

`tools/harness/ZzGarden.cs` (new, README'd) on a copy of his eight newest played villages — Ashbourne Y73, Elderwood Y51,
Fernhollow Y29, Hollowmere Y93, Millbrook Y43, Ravenscar (two, Y35 and Y46), Willowdale Y66 — read off the save, then six years
stepped on:

| Village | Year | Alive | Homes (kind) | Yard tiles mean (min–max) | Forest tiles | Field tiles beyond water | Eaten a year | Forage made a year | Dry years withered |
|---|---|---|---|---|---|---|---|---|---|
| Ashbourne | 73 | 90 | 38 (37 cottages) | 6.3 (2–12) | 2,782 | 49 of 128 | 12,700–13,400 | 2,500–3,300 | 11 (wheat) |
| Elderwood | 51 | 89 | 24 (24 cottages) | 6.1 (2–12) | 3,050 | 5 of 154 | 11,600–13,800 | 1,900–3,000 | 0 |
| Fernhollow | 29 | 31 | 9 (9 cabins) | 7.7 (2–12) | 3,061 | 19 of 76 | 4,600–5,300 | 1,250–2,770 | 0 |
| Hollowmere | 93 | 76 | 24 (17 manors, 6 cabins) | 6.8 (2–12) | 3,462 | 86 of 86 | 9,950–10,560 | 2,350–4,000 | 12, 12 (wheat) |
| Millbrook | 43 | 41 | 14 (13 cottages) | 6.1 (2–12) | 2,977 | 69 of 112 | 5,480–6,270 | 1,200–2,030 | 6 (barley) |
| Ravenscar (kinggreen) | 35 | 51 | 14 (14 cottages) | 6.3 (2–12) | 2,700 | 36 of 185 | 6,700–8,640 | 1,350–2,270 | 0 |
| Ravenscar (sloe-vale) | 46 | 75 | 21 (21 cottages) | 7.3 (2–12) | 3,044 | 98 of 114 | 9,900–10,200 | 2,500–3,120 | 12 (3 wheat, 9 barley) |
| Willowdale | 66 | 137 | 39 (28 cottages, 11 manors) | 5.4 (2–12) | 2,826 | 47 of 138 | 17,300–18,400 | 2,960–4,280 | 0 |

- **Eaten a person a year:** 120–145.
- **Plain diets at the save:** Willowdale 17 (fish), Hollowmere 6 fish and 1 forage, Ravenscar sloe-vale 2 meat; the rest none.
- **A garden of four beds at 12 lifts 48 a year.** Yards of four or more tiles: 29 of 38 homes in Ashbourne, 18 of 24 in
  Elderwood, 27 of 39 in Willowdale.

⚠️ **CORRECTION (D1243): the yard columns above counted the house's own tiles.** `Household.FencedTiles` holds the whole plot —
the house and the yard round it (D388) — and D1241's harness counted all of it. The garden digs only the tiles the house does not
stand on (`PlotFor(...).House` taken out), so the yard it can use is smaller. Re-measured on the same eight saves, read only
(`tools/harness/ZzGarden.cs`, now counting both):

| Village | Fenced mean (as above) | Yard beyond the walls, mean (min–max) | Homes with none | Four or more | Garden beds, cottages and manors | Their lift a year at 12 |
|---|---|---|---|---|---|---|
| Ashbourne | 6.3 | 4.3 (0–10) | 8 of 38 | 26 | 113 | 1,356 |
| Elderwood | 6.1 | 4.1 (0–10) | 4 of 24 | 17 | 72 | 864 |
| Fernhollow | 7.7 | 5.7 (0–10) | 1 of 9 | 8 | 0 (cabins) | 0 |
| Hollowmere | 6.8 | 4.8 (0–10) | 5 of 24 | 19 | 64 | 768 |
| Millbrook | 6.1 | 3.6 (0–10) | 5 of 14 | 8 | 33 | 396 |
| Ravenscar (kinggreen) | 6.3 | 4.3 (0–10) | 2 of 14 | 10 | 43 | 516 |
| Ravenscar (sloe-vale) | 7.3 | 5.3 (0–10) | 1 of 21 | 19 | 79 | 948 |
| Willowdale | 5.4 | 3.4 (0–10) | 10 of 39 | 21 | 103 | 1,236 |

- **So a garden home averages about three beds, not four, and one in five has no garden at all.** At 12 a bed a village's
  gardens lift some 400–1,350 a year — about 7–10% of what it eats, against forage's fifth or so. Joe's call 6 (*"12 a bed"*) was
  answered on the larger picture; the build keeps 12 and says this to him plainly, for him to raise it if he wants.

⚠️ **AND PLAYED ON HIS SAVE (D1243): most gardens go unsown.** A copy of his Ravenscar (kinggreen, Year 35, autumn), opened in a window
and stepped a year on the build: the garden learned that spring at the first cottage, twelve garden homes laid out — and **three
sown**. In the other nine, every able member already holds a seat, and call 4 gives the garden only to someone with nothing else
to do. One of the three (a household of one) was not lifted and the frost took it. The two lifted gave **32 and 36** — a bed's 12
scaled by the lifter's vigour (about 70% here) — so the village's gardens made **68 food in a year against 6,700–8,600 eaten (§6's table):
about 1%**. As built, the garden is a sight and a story more than a larder. Whether that is right — or a garden should take a
member off work for a few days a season, or lift more — is **his call**, put to him at D1243; nothing here is changed without it. *(The beds are two of 24 since D1386, at his word: §5.2a; who works them is still open.)*

## 7. Determinism, the hash, saves, goldens

- New state: `RyeLearned`, `GardenLearned` (tag bytes when set), each household's garden (sparse: only a household that has
  one). Saved under new keys; an older save reads none and learns as §5 says.
- Six new goods appended (29–34) and crop 6: the modded tests' ids move (D836's trap: `ModdedGoodTests`, `WorkshopTests`).
- ⚠️ **Goldens will move** where a pinned village builds a cottage or is told a dry year; each proven by ablation, 7C's way
  (the latch off gives every old number).

## 8. For the art lane (D774) — a request, not drawn here

Stand-ins until painted: **rye** in four stages (sown, growing, ripe, withered — today barley's look tinted); **the garden's
beds** (dug rows in the yard's back tiles: bare, sown, ready, and one look a vegetable); **the five vegetables' icons and
carried looks** (`GoodsPalette` stand-ins); *in the garden* (a figure stooped at a bed). Every name on the probe's
`ArtAwaited`.

## 9. Edge cases

- **A home rebuilt as a cottage mid-year** — its garden begins the next spring.
- **A yard clipped to fewer than `garden_beds` tiles** (two since D1386) — a smaller garden; a yard of none, no garden.
- **A household that moves or dies out** — its garden goes with it; the beds are grass.
- **No store with room** — the lift is set down at the gate (D96), as any load.
- **An older save** — no garden or rye; learned as §5.

## 10. Testing

TDD from §5, every guard red-checked and its reds counted (D326): rye's half rate (a posed dry year, rye against wheat on the
same draw); rye learned at the first telling and not before; a cottage's garden sown by a seatless member and not by a
seat-holder; lifted to a store; lost at winter unlifted; never touched by a dry year or blight; the rows in `ShippedRowsTests`;
the save round trip; the hash sparse.

## 11. Build order

His calls answered (D1241): the rows and rye (one commit), then the garden (one commit), then the view and the probe — each with its
docs.

# Spec: The two gifts — the fountain and the Shining Rock — W12

> **Status: ⭐ MERGED INTO `main` AT HIS WORD (D1118, `46f61743`); ⬆️ PUSHED (D1119).** ✅ **§14, no sapling under any building (his call, D1126): built on `slice/old-and-saplings` (D1127); ⏸️ his play and the merge at his word.** *(Read "specced, not built" until D1127.)* ✅ **§14 merged into `main` at his word (D1128) and pushed (D1129).** *(Read "⏸️ his play and the merge at his word" until D1220, Phase 6's gate.)* ✅ BUILT (D1115) ON `slice/w12-gifts` (claimed D1112, cut from `main` at `c482e15c`) — his yes to the say-back
> (*"Yes, as recommended"*: the master miner, a reach of 20, every home); the four checks green; ⏸️ HIS PLAY OF THREE LABELLED
> SAVES AND THE MERGE AT HIS WORD.** As built, and where it differs from §5, in §11. ⭐ **D1116, from his play: the fountain on a
> paved square — a 2×2 basin in a 4×4 footprint whose ring is walked and stood on — the midsummer crowd round it, and a premium
> stand-in (§12).** ⭐ **D1117: the square keeps a tile of open ground from every yard (§13).** *(Read "⏸️ THE SAY-BACK AND THREE NUMBERS HIS
> (§9), NOTHING BUILT" until D1115; "⏸️ SIX CALLS JOE'S" until D1114; D1113's design is kept in §10.)* Spec first (`METHODOLOGY.md §2`); the instruments are
> `tools/harness/ZzShiningRock.cs` (§4) and `tools/harness/ZzGifts.cs` (§4.2).
> ⭐ **Joe's walk of 2026-12-14 (D1223): a site called off gives back its gift and its clearing — built on `slice/phase-6-gate`, unmerged (§15).**
>
> Neighbours: `systems-complete.md` (W12's row; his call 7, D789), `town-hall.md §4–§5` (the one gift mechanism; the collections,
> which grant nothing), `tools-and-the-smith.md §9.1` (the smithy gift, iron dug by hand), `iron-mine.md` (the mine's face),
> `water-need.md` (the well and its errand), `drought.md` (a well's watered ring), `tech-tree-map.md` (Lore's nodes),
> `skills-for-every-trade.md §7a` (the great library, the newest gift).

## 0. Joe's words

- **The fountain**, D395 (2026-09-19, his QA pass at 2×): *"a city-centre fountain as a gift that `Home` recentres on."*
- **The Shining Rock**, D362 (2026-09-12) and `DESIGN.md §5`: *"an unlockable gift like the library and the town hall — a tribute to
  Shining Rock Software, Banished's creator. Found after mining some volume of ore; what it does for the village is undecided."*
- **D789, his call 7** (*"All as recommended"*): *"the Shining Rock is a monument found after some ore is mined, listed in the
  collections, with no effect on the economy; the fountain is in (W12); the bell tower stays parked."* W12 comes before W13
  *"so the collections list them"*.

- **2026-12-08, on D1113's six calls** (typed in this session): *"i like everything, but want to see if we can come up with more
  innovative and novel triggers for the fountain and shining rock unlock. and the benefits of each gift. these should be when
  multiple conditions are met, as a 2nd tier of unlocks (we'll add more of them later, but we'll start with these two)"* — then
  *"Yes, the picks"* to F-A, R-A, the midsummer gathering and word on the roads (§9).

## 1. Goal

Two buildings the village is **given**, not bought, in the shape every gift already has (the library, the town hall, the smithy,
the great library): something the village did is noticed, the game stops and says so, the materials are free, the player chooses
the spot, the builders still raise it, and there is exactly one.

**And the first two of a second tier of unlocks** (his words, §0): gifts earned when **several things are true at once**, each
shown as a checklist on Lore.

- **The fountain** is the village's middle, given when the village has **found one** — the hall, the market and the tavern close
  together, and a town of fifty with water at every door. It is a well, it holds a **midsummer gathering** once a year, and
  **Home** brings the view back to it.
- **The Shining Rock** is a stone a **master miner** strikes, once the village has dug its iron and raised its hall — a tribute to
  Banished's makers with the finder's name on it. **Word of it travels**: the carter comes to see it, and bands come more often.

## 2. Pillars, and what would break them

- **§1.1 legible** — each gift says what earned it, in the moment and on its Lore node, with how far the village has got.
- **§1.4 people** — the Shining Rock is found by **a person**: the miner whose dig turned it up is named in the moment, on its card
  and in the record W13's collections will read. A monument with nobody's name on it is a spreadsheet's trophy.
- **§2.7 / `town-hall.md §5`** — ⛔ **the collections grant nothing**: what each gift does, it does as a standing building, never
  as a listed entry. *(Read "and the Rock is the purest case: no seat, no store, no water, no contentment, no unlock" until D1114.)*
- **§2.1 knowledge in a person** — the Rock waits for a master miner: twenty years at the face, the skill pillar's own measure.
- **Contentment never touches work** (`morale.md §3.3`) — midsummer is a comfort earned by a walk, never a speed.
- **§1.2 meditative** — a gift waits for ever; placing it is never urgent (the library's rule).
- **Determinism** — both gifts are latches set where a counter crosses (the workshop's shape, D678); the latch is hashed, the
  counter beside it is a statistic unless the gate reads it.
- **One gift mechanism, not two** (`town-hall.md §4`) — the owed flag, the ★ on the button, the spend at the first one marked.

## 3. What is already true (read off the code, `main` at `c482e15c`)

- **Gifts.** Five owed flags (`AFreeLibraryIsOwed`, `AFreeSmithyIsOwed`, `AFreeGreatLibraryIsOwed`, `AFreeCemeteryIsOwed`,
  `ATownHallIsOwed`), each with a `The…GiftCovers(kind)` in `SimWorld.BuildCards.cs` (materials zeroed) and a spend in
  `SimWorld.BuildQueue.cs`; saved; the view's button carries a ★ and the owed tint. ⚠️ `TheTownHallGiftCovers` asks the row's
  `Civic` flag, and `Raising` turns **any** `Civic` row into `SimWorld.TownHall` — so neither gift may be a `Civic` row.
- **Ore is iron.** The valley has stone and iron seams; nothing else is dug. Iron comes **by hand** (a seam tile cleared by the
  harvest brush, `IronEverDug`, the smithy's gift at 50) and **at a mine's face** (`BehaviorSystem.Complete`, `Mining`: 5 a dig, 2
  seats, a face never runs out). ⛔ **Iron a mine digs is counted nowhere** — no tally, no log line above Debug.
- **The mine stops at the iron row.** `WhyTheFaceIsIdle` idles the face once the village holds its iron limit, so a mine digs only
  as fast as the smith uses iron (four to an iron tool) — the ore a village mines is paced by its tools.
- **Home** (`Main.cs`, `Key.Home`; the bar's *Centre*, `Main.WindowsColumn.cs`) calls `VillageMap.CentreOnTheVillage`, which frames
  the living households' homes.
- **A well** is a `DrawsWater` row: raised into `SimWorld.Wells` with its `Kind`, where the water errand (`home_well_reach_tiles`)
  and a dry year's watered ring (`drought_well_reach_tiles` 12) find it. A row with the flag is a well whatever it is called.
- **Lore** (`TechTree.cs`) has a node per learned building, with a `TechCondition` and a sentence; `VillageSize` (the most people
  ever alive at once, `MostEverAlive`) already gates the wooden bridge at 10 and the cottage/manor rungs at 20 and 45.
- **The collections** are W13's (`town-hall.md §5`, slice 2) — not built. W12 keeps the record they will read.

## 4. Measured — `tools/harness/ZzShiningRock.cs` (D1113)

**On a copy of his saves folder** (236 folders, copied first): every save his build can open — **395 of 620; the other 225 are
older formats it refuses** — read without stepping (`ZZS`), then the newest save of each folder with a mine stepped five years on,
counting what the mine's hands dug (`ZZM`).

**Iron a village has had out of the ground.** The mine's iron is tallied nowhere (§3), so the reading is *what the save can still
show*: the larger of the hand count and **iron in the stores + four for every iron tool forged** — a floor (iron sold to a boat or
lying on the ground is missed). Over his villages:

| Village (his saves) | year: iron had out of the ground |
|---|---|
| Ravenscar | y20 121 · y25 241 · y32 369 · y36 401 · y43 475 · **y46 515** |
| Hollowmere | y29 298 · y44 458 · **y63 510** · y72 550 · y82 582 · y95 606 |
| Oakhaven | y25 240 · y26 360 · y35 405 · y41 453 |
| Millbrook | y36 357 · y41 400 |
| Elderwood | y27 352 · y34 400 |
| Thornfield | y27 352 · y41 384 |
| Fernhollow | y28 362 · y38 394 |
| Ashbourne | y25 56 · **y71 675** |

- **The shape: a fast fill, then a slow creep.** The first ~200 come in the years after the mine is sunk — the stores filling to
  his iron row (200) — and the rest only as fast as the smith turns iron into tools: about **5–10 a year**. **400 is reached around
  years 30–40; 500 around years 45–65; 600 around 75–95.**
- **The mine is paced by the iron row, not by its miners.** Stepped five years on, a mine with one or two hands dug **0 to 88 iron
  in five years** (`ZZM`: Ashbourne 88, Hollowmere 32, Elderwood 48, Fernhollow 32); four of the eight dug nothing at all — the
  stores were full. *A player who raises the iron row in Stores makes the mine dig at once* — so the count is one the player can
  push, legibly.
- **Iron dug by hand stops at the mine.** His villages' hand count is 56–192 and never moves after the mine is sunk — so a count of
  hand-dug iron alone would never reach a few hundred. **The Rock must count the mine's iron**, which means a new tally (§5.2).

**People.** The most-alive reading (`MostEverAlive`) in the same saves: **40 people around years 34–43; 50 around years 38–65**
(Fernhollow 56 at y38, Oakhaven 51 at y41, Ravenscar 70 at y43, Hollowmere 51 at y65, Ashbourne 81 by y69); 80 only past year 69;
no save of his has reached 100. His town halls stand from about year 40 to 70.

**Where the two would land on the milestone map** (`DESIGN.md §4`): the town hall at 30–60, the fountain at 50 people around
40–65, the Shining Rock at 500 iron around 45–65, the great library about 89. *(D1113's one-condition design; his tier-2 picks land later — §4.2.)*

### 4.2 The tier-2 conditions — `tools/harness/ZzGifts.cs` (D1114)

The same 395 saves, read (`ZZG`); the newest save of each folder with a mine stepped ten years on (`ZZP`); and the walk from each
lived-in home to the town hall in every save with a hall (a one-off reading, not kept).

**The town square** — the walk between the town hall, the nearest market and the nearest tavern:

| Village | hall–market | hall–tavern | market–tavern | widest |
|---|---|---|---|---|
| Ashbourne (y69–71) | 8 | 7 | 10 | **10** |
| Hollowmere (y89–95) | 19 | 30 | 19 | **30** |
| Hollowmere (y62–85), Ravenscar, Oakhaven… | hall or tavern missing | | | — |

Only Ashbourne has all three close together; Hollowmere's tavern stands 30 tiles from its hall. Market and tavern alone sit 5–19
tiles apart in his villages. **12 tiles** (the tavern's own reach) passes Ashbourne and asks Hollowmere for a tavern nearer its hall.

**Water for every home** — homes with a well in reach, out of all lived-in homes: small villages are usually all served
(7/7, 9/9, 12/12 around years 27–36) — ⚠️ **so a box for it alone would tick in the first years and mean nothing**; big ones
almost never are: Ashbourne **29–30 of 34–35**, Hollowmere 26 of 29, 21 of 24, 17 of 20. A town of fifty all within a well's
reach is a real piece of planning: Ashbourne needs a well or two for its outlying five.

**A master miner** — ⛔ **none in any of his saves, up to year 104.** The best is Ravenscar's at 88% of mastery (years 43–53,
then the miner died and the best fell to 52%); Ashbourne's two at 69% (year 69). Stepped ten years on:
- **A miner who works gains 5–6% of mastery a year** (Hollowmere 5 → 58% in nine years; Millbrook 5 → 54%; Oakhaven 5 → 53%) —
  about **18 years from the first dig**, the "twenty years on the task" mastery was built to mean (D174).
- **A miner at an idle mine gains nothing**: Ashbourne's two stood at 69% for eight years (the stores held the iron row; the mine
  idled), then moved again when iron was drawn down; Millbrook's stood at 18% for ten years with nobody at the face.
- So a master miner comes **around years 85–110** in his villages as he plays them, and only where the mine keeps working — later
  than the great library (about 89). Raising the iron row in Stores keeps the face worked and the miner learning.

**How far homes are from the town hall** (the fountain will stand near it):

| Village | homes | within 12 | within 16 | within 20 | within 25 | farthest |
|---|---|---|---|---|---|---|
| Ashbourne y71 | 34 | 8 | 15 | 19 | 25 | 60 |
| Hollowmere y69 | 16 | 1 | 5 | 12 | 15 | 30 |
| Hollowmere y85 | 20 | 3 | 5 | 9 | 12 | 32 |
| Hollowmere y94 | 29 | 3 | 4 | 7 | 13 | 41 |

⚠️ **A tile is about a tick and a day four ticks** (HANDOFF's digest): a home 20 tiles out walks ~5 days there and ~5 back. *The
gathering's cost is the walk, and the walk is the distance* — the reach (§5.3) is what bounds it.

## 5. The design — his picks (D1114): F-A, R-A, the midsummer gathering, word on the roads

### 5.0 The second tier — a gift earned by several things at once

- **A tier-2 gift has a checklist** — two or three boxes, each a sentence the player can read with a count where there is one.
  ⭐ **A box ticks the first time it holds and never unticks** — nothing slips back, so nothing must be kept up (§1.2, §0.1's no
  anxiety). The gift comes the tick the last box ticks. A box that would tick trivially in a small village is written as one
  box with its size in it (*"a town of 50, every home with water"*), never two (§4.2).
- **Lore gets a band of its own, *Gifts*,** where each tier-2 card lists its boxes, ticked or with how far (*"50 people — 43
  now"*, *"5 homes have no well in reach"*). Later tier-2 gifts are more cards there: `TechNodeRow` gains `All`, a list of
  conditions (a tier-1 node keeps its one `Condition`); the condition kinds stay an enum.
- **State:** a bit a box on the world (`GiftTicks`, one int a gift), set where the box is noticed, hashed sparsely and saved; the
  gift's latch (`FountainLearned`, `ShiningRockFound`) beside it.
- **When a box is asked:** once a season, in `CivicSystem` (the town hall gift's watcher) — the square is three `TravelCost`
  reads, the water box one `NearestWell` a home — except the Rock's last box, which is a moment, asked at the dig. Nothing is
  rebuilt per tick (CLAUDE.md's rule).

### 5.1 The fountain — "the village finds its middle" (F-A)

**Two boxes:**
1. **The town square** — the town hall, a market and a tavern each within **12 tiles' walk** of the other two (the one cost
   field; the nearest of each kind; `fountain_square_tiles`). The card says the widest of the three walks now.
2. **A town, and water for every home** — at one season's turn, **50 people alive** (`fountain_town_people`) **and every lived-in
   home with a well in reach** (`NearestWell`, the water errand's own answer). The card names how many homes are short.

The moment: *"The hall, the market and the tavern stand within a short walk of each other, and fifty people live here with water
at every door. The village has found its middle. They have cut stone for a fountain — put it at the heart of the square, or
wherever you like, and it will cost you nothing."*

**What it does:**
- **It is a well** — a `DrawsWater` row: households in reach fetch there; a dry year's ring is watered; it wears and is mended.
- ⭐ **The midsummer gathering** (§5.3).
- **Home and *Centre* centre the view on it** once it stands; before, they frame the homes as today.

2 × 2 *(4 × 4 since D1116: a 2 × 2 basin on a paved ring a tile wide, §12)*; stone and a little wood; the gifts' shape — free materials, the work owed, the player's spot, one ever; demolished, not
given again; moved freely.

### 5.2 The Shining Rock — "the master's eye" (R-A)

**Three boxes:**
1. **500 iron out of the ground** — by hand and at the mine (`IronEverMined`, a new tally; `IronEverDug` stays the smithy's).
2. **The town hall stands.**
3. **A master miner's dig** — once the first two are ticked, **the first dig by a master miner** (a living miner whose mining is
   mastered) strikes the Rock. *"Only a miner who knows the iron can see the stone that isn't."* Until then the card says where
   the village's best miner stands and, when the mine is idle, why: *"Hal Wright is 69% of the way to master — the mine stands
   idle while the stores hold the iron row."*

The moment names the master: *"Hal Wright, master miner, has struck a stone in the iron mine that is not iron. It shines like
nothing in the valley. The village will raise it wherever you like, and it will cost you nothing."*

**What it does — word on the roads:**
- **Tobin hears of it** — a new call, `CarterCall.ShiningRock`, heard the season the Rock is raised; he comes as to any call
  (never twice in eight years; a call heard sooner waits), and his greeting names it.
- **Bands come more often while it stands** — the nomads' gap floor falls from the hall's 4 years
  (`nomads_hall_years_between_floor`) to **3** (`nomads_rock_years_between_floor`), said on a band's arrival (*"word of the
  Shining Rock brought them up the valley"*) and on the Rock's card.
- **The finder's name is cut into it** — on its card, in the log at the strike and the raising, and in the record W13's
  collections read.
- ⛔ Nothing else: no seat, store, water, warmth, work or yield.

1 × 1; a little stone and work; one ever, the gifts' shape.

### 5.3 The midsummer gathering

- **When:** the **midsummer days**, the middle ten of summer (days 11–20; `midsummer_first_day`, `midsummer_days`), every year a
  fountain stands. *(As built, D1115: the middle third of summer, derived from `days_per_season` — days 11–20 of thirty, 6–10 of
  fifteen — so no knob can fall outside a shorter season; `SimConfig.IsMidsummerDay`.)*
- **Who:** every adult (contentment is an adult's, D802) whose home is within **`midsummer_reach_tiles`** of the fountain
  (⏸️ his call, §9: **20** recommended), not ill, not yet been this midsummer, at the end of a stint of work — the tavern's offer,
  made where they would turn for home. Children walk with a parent who goes (drawn, no comfort). *(As built, D1115: children stay
  home — no child errand exists to follow a parent with; the crowd is the adults. Asked where a rest at home begins, as the grave
  visit and the tavern are.)*
- **What:** they walk to the fountain and stand about it **a day** (`midsummer_stay_ticks` 4), then go home as from work. A new
  state, `AtTheGathering`; the crowd round the basin is the village, gathered.
- **What it costs:** the walk there and back and a day there, once a year — for a home 20 tiles out, about **eleven days** of a
  person's 120-day year; for a home by the square, a day and a half. Said on the fountain's card.
- **What it gives:** a comfort, `MidsummerAtTheFountain`, for **a year** (the four season reads after it; `at` 1, `eases` 1), on
  the person's card: *"easier for midsummer at the fountain"*. The tavern's rule: it takes off only a cause held, never banks,
  never makes anyone more than content.
- **A home beyond reach** does not go, and the card says so (*"lives too far from the fountain for midsummer"*) — living near the
  square is the answer.

### 5.4 The record (for W13's collections)

Saved and hashed: each gift's ticks and its latch's tick; the Rock's finder, tick, iron count and tile; each gift's raised tick
on its building. W12 shows them on the cards and in the village log; W13 lists them. *(As built, D1115: the Rock's finder and the
tick he struck it — the count is `IronEverMined` and the tile is the Rock's own, so neither is kept twice; each gift's raised tick
is on its well or monument.)*

### 5.5 Old saves

Every box is checked when a save opens, against what it holds. *(As built, D1115: at the next season's turn after it opens, by the
same ask every village gets — a season at most, and no second path to keep in step.)* `IronEverMined` is seeded from what the save can show (the larger
of the hand count and the stores plus four for every iron tool forged, §4). A save whose fountain boxes hold gets the fountain at
once; the Rock still waits for a master's dig.

### 5.6 What it must not do

- Neither gift is `Civic` (the town hall's flag).
- **The collections still grant nothing** (`town-hall.md §5`): the benefits are the buildings', not the list's.
- Contentment never touches work (`morale.md §3.3`): midsummer is a comfort and a walk, nothing more.
- No golden moves until a posed village earns a gift; the tally is a statistic, the ticks and latches are state. *(Wrong on
  both counts, D1115: a box is state, so the Phase Five village's posed hall ticks the Rock's hall box and moves its golden; and
  two appended kinds lengthened the carter's record, moving two more with nothing changed — §11.)*

## 6. Tests (TDD, each red-checked, D326)

1. **Tier 2:** a box ticks the first time it holds and stays ticked when it stops; the gift comes the tick the last box ticks and
   not before; a gift's boxes are saved and hashed.
2. **The square:** hall, market and tavern within 12 tiles tick it; a tavern at 13 does not.
3. **A town with water:** 50 alive with one home out of a well's reach does not tick; the well raised, it does; 49 alive does not.
4. **The fountain gift:** owed at the last box, free materials, work owed, one ever, the moment raised once; a raised fountain is a
   well (a home in reach fetches there; a dry year's ring watered).
5. **Home's target:** the sim's answer to *where is the middle* is the fountain once it stands (a reader the view calls).
6. **Midsummer:** in the days, an adult in reach at a stint's end goes, stands a day, goes home, holds the comfort four reads;
   one beyond reach does not go and the card says why; outside the days nobody goes; a child goes only with a parent.
7. **The iron tally:** a seam cleared by hand and a mine's dig both add to `IronEverMined`; `IronEverDug` moves only by hand.
8. **The Rock:** with 500 iron and the hall, a journeyman's dig strikes nothing and a master's dig strikes it, named; without the
   hall, a master's dig strikes nothing; the card's sentence when the mine is idle.
9. **Word on the roads:** the Rock raised hears `CarterCall.ShiningRock`; the nomads' floor is 3 while it stands, 4 after it is
   demolished.
10. **Saves and old saves** (`SaveLoadTests` with them, D1059): every field round-trips; an old save is checked on load; its tally
    seeded.
11. **Lore:** the *Gifts* band lists both, each box ticked or with how far.
12. **The determinism test; no golden moves** (no golden village earns a gift) — the grep before and after. *(Three moved, each
    proven by ablation — §11.)*

## 7. Build order (one step a commit) — after his yes

1. Tier 2 itself: `TechNodeRow.All`, `GiftTicks`, the season's ask in `CivicSystem`, saves and hash; tests 1, 10 (part).
2. The rows and knobs: `BuildingKind.Fountain` 42 and `ShiningRock` 43 appended (the modded tests' ids grepped first, D836),
   `Monument` on the row, the knobs in `data/sim.config.json`.
3. The fountain: its two boxes, the gift, the moment, the well, Home's target; tests 2–5.
4. Midsummer: the state, the errand, the comfort, the card's sentences; test 6.
5. The Rock: `IronEverMined`, its boxes, the strike, the gift, the record; tests 7–8.
6. Word on the roads: the carter's call, the nomads' floor; test 9. Old saves; test 10. Lore's band; test 11.
7. The view: the build buttons with their ★, the cards, Home and *Centre*, the *Gifts* band, the gathering drawn, stand-ins (§8);
   a probe line (`gifts:`).
8. Joe's labelled save (Ashbourne, stepped to the fountain), the docs, the four checks.

## 8. ⭐ What the art lane will draw (D774)

Stand-ins ship with the slice, drawn as the map already draws their kin (D1108): the fountain as a well's stone ring at 2 × 2
with water in it *(since D1116 its own drawing on its square, §12)*, the Rock as a seam's grey stone with a pale highlight, the gathering as villagers standing (the talk pose).

| Piece | Where it shows | Note |
|---|---|---|
| **The fountain on the map** | 4 × 4 (D1116): a 2 × 2 basin on a paved square, the village's middle | a stone basin and water on its square of setts, as `VillageMap.Fountain.cs` draws it (§12) — the dry-year and worn states a well has, the midsummer garlands  ✅ **Painted (A436):** ten paintings in `textures/buildings/fountain/` drawn by `VillageMap.FountainPainted.cs` with the watercolour on — the setts in rings, the moulded coping, yews in planters, the upper bowl and gilded knop; the water moving (spills, rings, light) on the people's clock; worn dulled, fallen in dry, garlands at midsummer; the stand-in with the watercolour off |
| **The Shining Rock on the map** | 1 × 1 | a standing stone that catches the light; it must read as *not iron* beside a seam  ✅ **Painted (A439, Joe's R1):** three paintings in `textures/buildings/rock/` drawn by `VillageMap.RockPainted.cs` with the watercolour on — a tall pale stone, silver-blue and veined with gold, its long shadow to the lower right, set stones round a trodden foot, cut marks across its top; a soft light breathing round it and three glints blooming on it one at a time, slowly, on the people's clock; cool white and gold, so never a stone seam (warm grey) or iron (rust); the stand-in with the watercolour off |
| **The midsummer gathering** | villagers about the basin | a new pose or two for `AtTheGathering`; garlands or ribbons on the fountain in the midsummer days |
| **Two card pictures** | `ui/cards/fountain.png`, `ui/cards/shining-rock.png` | the build card's portrait  ✅ **Painted (A439):** the fountain's basin, upper bowl, two spills and yews in planters on a paved square (its knop a pointed finial, never a disc that could read as the owed medal); the Rock veined with gold in its ring of set stones, glints on it, the master miner's pick leaning on it |
| **Two build icons and their owed marks** | `ui/icons/buildings/fountain(-owed).png`, `shining-rock(-owed).png` | the Civic row's ★  ✅ **Painted (A439)** in the woodcut house style, the owed medal on each; both names off `ArtAwaited` the day their files landed |
| **Three moment pictures** | `ui/icons/moments/fountain.png`, `shining-rock.png`, `midsummer.png` | the stops |
| **The *Gifts* band on Lore** | the tech map | a card frame for a checklist |

## 9. ✅ Joe's picks (D1114) and his three numbers (D1115) — *"Yes, as recommended"*

*(Read "— ⏸️ the say-back and three numbers his" until D1115.)* **His answer to the say-back, typed in this session: *"Yes, as
recommended"*** — the master miner kept, midsummer's reach 20 tiles, every home with water.

**His picks, typed in this session:** *"i like everything, but want to see if we can come up with more innovative and novel
triggers for the fountain and shining rock unlock. and the benefits of each gift. these should be when multiple conditions are
met, as a 2nd tier of unlocks (we'll add more of them later, but we'll start with these two)"* — then, to F-A, R-A, the midsummer
gathering and word on the roads: *"Yes, the picks"*. D1113's calls 2, 4 and 6 (a well; placed by the player; old saves checked)
stand under his *"i like everything"*; calls 1 and 3 are replaced by F-A and R-A, call 5 by the *Gifts* band.

**⏸️ Three numbers the measurement (§4.2) makes his:**
1. **The master miner.** None of his villages has one by year 104; a working miner takes ~18 years, and an idle mine stops him. ⭐
   **Keep the master** — the Rock lands around years 85–110, a late gift like the great library, and the card says what stalls
   it. *Or: a journeyman (halfway) — around years 45–75.*
2. **Midsummer's reach.** ⭐ **20 tiles** — 19 of Ashbourne's 34 homes, the farthest about eleven days' time a year. *Or: 12 (8
   homes, the tavern's reach); 25 (25 homes, about two weeks for the farthest).*
3. **Water for every home.** ⭐ **Every home**, named on the card — Ashbourne needs a well or two for its outlying five. *Or: nine
   homes in ten.*

## 11. ✅ As built (D1115)

**Where it differs from §5** (each a build-time call, his to overrule):
- **Old saves are checked at the next season's turn**, by the ask every village gets, not on load (§5.5) — a season at most.
- **Children do not walk to midsummer** (§5.3): no child errand exists to follow a parent with; the crowd is the adults.
- **The midsummer days are the middle third of summer**, derived from the season's length (`SimConfig.IsMidsummerDay`: 11–20 of
  thirty), not two knobs — two knobs could fall outside the default 15-day season and failed its validation.
- **The Rock's record is its finder and the tick he struck it** (§5.4); the count is `IronEverMined`, the tile the Rock's own.
- **The Rock is a `Monument`** (`World/Monument.cs`, `SimWorld.Monuments`): a row that does nothing is refused at load, so the
  row carries `monument` and the world files it beside the wells — it does not wear, has no seat, and pulled down is gone (not
  given again).
- **Lore's band shows each checklist on one line** (*"Square: done · Water: 43 of 50 people, 2 homes dry"*): the Rock's three
  full sentences wanted 185 of the band's 96. The sentences are `TechTree.BoxOf`'s, for a card or a tooltip later.

**What it is, in the code:** `SimWorld.Gifts.cs` (the boxes, asked in `CivicSystem` at a season's turn; the strike, asked at a
miner's dig in `BehaviorSystem.Complete.cs` and by hand in `SimWorld.Clearing.cs`), the rows and knobs in `SimConfig` and
`data/sim.config.json`, `TryGoToMidsummer` in `BehaviorSystem.Civic.cs` (offered where a rest at home begins, first), the comfort
in `ContentmentSystem`, `CarterCall.ShiningRock`, the nomads' floor in `NextKnockYearAfter`, `TechNodeRow.All` and the *Gifts*
trunk. The view: the two Civic cards with their ★ (`RefreshATierTwoButton`), the fountain's card (who keeps midsummer) and the
Rock's (`ShowMonument`), Home and *Centre* on the fountain (zoomed to keep every home), Lore's band, stand-ins (the fountain the
well's painted look at 2 × 2 — *its own drawing on a 4 × 4 square since D1116, §12*; the Rock a grey stone with a fleck of ore; two glyphs), `ArtAwaited` naming the four icons.

**Goldens — three moved, each proven by ablation:** `StockLimitTests` (shipped) and `SkillTests` (shipped) moved only because
the carter's record keeps a count per `BuildingKind` in arrays as long as the enum, and two appended kinds lengthened them — with
the dense mix cut to the 42 kinds before W12, both give back exactly their old values. The record is now mixed **sparsely, by
kind**, so the next appended kind moves nothing (`AKindAppendedDoesNotMoveTheCartersRecord`). The Phase Five village moved for
that and because its posed hall ticks the Rock's hall box at a season's turn (iron 216 of 500, no fountain box) — with both
ablated, both its hashes come back exactly. The determinism test green throughout.

**Guards red-checked (D326), 10 reds over 9 mutants:** a box unticking (2), any miner striking (2), midsummer twice (1), a child
going (1 — ⚠️ **0 at first**: the founding has no child, so the guard refused nobody until `LibraryBorrowingTests.AChildIn`
posed one), the Rock's floor (1), the comfort's year (1 — ⚠️ a first mutant, `LastMidsummerDay >= 0`, scored **0**: at year one
`Today` is within a year of day 0 either way; the window mutant goes red), the old save's seed (1), the record by kind (1).

**For Joe** (in his saves folder, made on a copy of `ashbourne-larch-heath-28`, by `tools/harness/ZzGiftSaves.cs`): *Ashbourne — Fall, Year 71 · w12-fountain-coming*, *Ashbourne — Summer, Year 72 · w12-midsummer* and *Ashbourne — Fall, Year 71 · w12-the-rock*.
The first has **two wells posed** beside his five dry homes and stops two days before Winter's turn, where the fountain is given
(the square is 10 tiles; 81 alive). The second has the fountain raised at the square's middle and stops two days before
midsummer (21 households within 20 tiles; in a windowed run up to 20 were on their way at once and 6 stood about the basin at once). The
third has his best miner, Ulreach, **posed a master** (26% in the save, his mine idle) and the iron row raised in Stores; the
boxes tick at the turn and he strikes the Rock about 33 days on.

## 12. ⭐ The fountain's square (D1116) — Joe, from play

**His words:** *"for midsummer, its a little weird that they center on the fountain. they should gather around it - we may need to make the fountain "space" bigger than the building footprint to allow for a walkable border - lets make it look nice and fancy - a premium fountain gift (as per medieval standards). otherwise fountain and shining rock look good"*

**What changed:**
- **The fountain is 4 × 4: a 2 × 2 basin on a paved ring a tile wide** — a new row column, `walkable_border` (1 for the fountain;
  validated to a well's row, and to leave a basin). The ring is the fountain's ground — a click on it is the fountain, nothing may
  be built, sited, paved or planted there (`OnAWellsRing`, asked in `SomethingStandsAt` with a bridge's ends, D546) — but **not
  an obstacle**: the occupancy index files the basin alone (`Well.Basin`), so the ring is walked across and stood on.
- **The midsummer crowd stands round it** (`SimWorld.PlaceAt`): each adult on the ring, a golden angle's turn a villager at one of
  two depths, so nobody stands on the basin and no two pick one spot. On his Ashbourne up to ten stood at once and all 26 who set
  out arrived. **Water is drawn from the rim the same way** — the walk to a plain well still ends at its middle, as ever.
- **No forester plants on the fountain's square** (`OnABorderedWell`, asked by `Plant`, `HasGroundToPlant` and the planting
  chooser). Found here: a forester's ground the fountain was raised on was planted on its paving and in its basin. ⚠️ **Not the
  fountain's alone, and left so:** a forester's work ground can be painted under any building, and he plants there unseen, the
  saplings growing into trees under the roof. Refusing that everywhere moved two goldens (`SkillTests` shipped and Phase Five) —
  ⭐ proven: with it off, both come back exactly — so it is Joe's to call (HANDOFF ⏸️), not this change's.
- **The stand-in** (`VillageMap.Fountain.cs`, drawn, not painted): a dressed kerb round setts laid in rings about the basin, a
  clipped yew in a stone planter at each corner, an eight-sided basin with a moulded rim and carved points, a column carrying a
  smaller bowl that spills at four lips, a gilded knop; in the midsummer days green garlands with flowers hung round the rim. Worn
  dulls it; fallen in, the basin is dry and the jets still. 🎨 The art lane's picture replaces it (§8). *(✅ A436: painted with the watercolour on, `VillageMap.FountainPainted.cs`; this drawing with it off.)*

**⚠️ A fountain raised before D1116 keeps its 2 × 2** (a well's extent is saved with it) and has no ring — only possible on this
slice, never on `main`; his newest Ashbourne autosave, played before it, holds one. **The three labelled saves are made again.**

**Checks:** the suite 2850 / 0 / 5 (D1115: 2845; the five new — the ring, the border's three refusals, the forester on the square) in 24m43s, against 18m01s — ⚠️ Joe was converting a video on the machine at the time; the same subset ran 142s and 244s on unchanged code; the view builds clean; the probe green (bar height 110, tile centres ✅, new game ✅, no ⛔, `done.`);
the goldens grep — no number differs from the commit before. **Guards red-checked (D326), 16 reds over 11 mutants and one pair:**
the ring left an obstacle (2), the ring free to build (1), everybody at the middle (2), one spot for all (2), the border unvalidated
(3), planting on the square (1), the basin left out of the square (1), the seat count counting it (1), the chooser sending a
forester to it (1 — ⚠️ **0 at first**: the free tile was nearer and the test ended before the chooser reached the square; an
assertion that it then offers nothing added), the water walk re-planned to the middle (1). ⚠️ **The departure's water walk alone
scores 0** and is written down: the walk re-plans its end through `PlaceAt` at the next step; with both broken it goes red.

## 13. ⛔ The square keeps off every yard (D1117) — Joe, from play

**His words**, of the square set down flush against the Bakers' yard on his Ashbourne (the labelled `w12-midsummer`, the
fountain at (6, 6)), its fence running under the kerb: *"it shouldn't be able to overlap with the home's fence. please review and fix."*

**Why it could:** placement refuses a building *on* a yard tile (D404) and nothing *beside* one. A yard marked after a well
already keeps a tile off it — `BesideAWell` asks the well's whole footprint (D604), so the fountain's 4 × 4 is covered — but
the fountain set down after the yard was asked nothing. The Bakers' bottom row was flush with the square's top-left ring tile.

**The rule:** a building whose row has a `walkable_border` (the fountain) is refused where a yard lies on one of the eight round
any tile of its footprint — *"That is against the Bakers' yard — the square needs a tile of open ground round it."*
(`SimWorld.YardBeside`, asked in `CanBuildAt`, so a move is asked it too). **A plain well is left as it was:** a well beside a
fence is no overlap, and D604's ring was always the yard's to keep. Guarded by `GiftsTests.TheFountainsSquareKeepsOffEveryYard`
(every spot round the founders' yards: 18 refused for a yard beside, 13 allowed a tile apart, 33 plain wells beside a yard
still allowed); red with the refusal off (1 red).

**The labelled saves are made again:** the harness walks out from the square's middle to the nearest ground allowed, and the
fountain stands at (7, 7) now, a row of grass between it and the Bakers' fence.

**Checks:** the suite 2851 / 0 / 5 (D1116: 2850; the one new is the guard) in 24m48s, as D1116's 24m43s — Joe asked whether the machine was busy (his rule, 2026-12-09), not chased; the view builds clean, 0 warnings; the probe green (bar height 110, tile centres ✅, new game ✅, no ⛔, `done.`); the goldens grep: no number differs from `405a6861`.

## 14. ⛔ No forester plants under any building (D1126) — Joe's call

**His words** (2026-12-10, typed in the coordinator's session, answering the ⏸️ call §12 raised): *"yes stop saplings from
growing under buildings"*. Said back in this session and his yes: *"Yes, build both"*.

**The rule:** a forester plants on no tile where something stands — a building's footprint, a bridge's ends and deck, the
fountain's ring and basin. `Plant`, `HasGroundToPlant` and the planting chooser (`NextGroundToWork`) ask
`SomethingStandsAt`, **the question regrowth already asks** (`RegrowthSystem`), so neither door puts a sapling where a building
stands. D1116's `OnABorderedWell` asked the same of the fountain alone; its only three callers are these, so it goes.

**Unchanged:** a forester's ground may still be painted under a building (the paint is the player's; the tile is simply not
ground to plant); **felling** is untouched — a tree already standing under a building in an older save is felled as ever, and
no sapling follows it. A hut whose only bare ground is under buildings has *no ground to plant* (`HasGroundToPlant`), so its
seat count and its note say so as they do for a hut whose ground is all wooded or rock.

**What moves:** two goldens, as D1116 measured — the shipped fifty-year village (`SkillTests`) and Phase Five
(`PhaseFiveGoldenTests`): their foresters had planted under a roof. Each is re-measured here and **proven by ablation** (with
the rule back to the fountain alone, both hashes come back exactly). Nothing else in the village changes.

**Tests (red-checked, D326):** in `ForesterHutTests` — a forester's ground under a home: `Plant` refuses every covered tile,
`HasGroundToPlant` is false when that is the hut's only grass, and the chooser never sends him there while open grass is
offered; and a bridge's end the same. The fountain's square guards (§12) stay as they are.

**✅ As built (D1127):** `Plant`, `HasGroundToPlant` and `NextGroundToWork` ask `SomethingStandsAt`; `OnABorderedWell` deleted.
`AForesterNeverPlantsUnderABuilding` (14 bare tiles under the hut and the founders' buildings by it; one open tile, planted)
and `AForesterNeverPlantsOnABridgesEnd` (its ends stand in the wood, so they are laid bare first). ⚠️ **Two older guards leaned
on ground under a roof and were re-posed:** `RockAndSaplingsAreNotGroundToPlant` took `owned[0]`, a founding building's tile, as
its bare tile (now the first owned tile nothing stands on), and `NoPlantingSeatsAreWantedInWinter`'s autumn seat was held open
only by the grass under its own hut, which nobody could walk to — its open ground was planted out by autumn (now fresh ground is
painted at autumn). **Goldens, as D1116 measured — and no third:** the shipped fifty-year village (`SkillTests`,
12504825853321701948 → 5977848034155358008) and Phase Five (12830024350984046900 → 16918423107415108998; ignoring skills
12994270772567710419 → 6475853733215985588) — ⭐ **proven by ablation:** with the refusal put back to the fountain's square
alone, all three come back exactly. **Red-checks:** four mutants, 9 reds (Plant asking nothing 3, the seat count 2, the chooser
2, Plant asking buildings only — bridges let through — 2).

## 10. D1113's design, kept for its reasoning

D1113 recommended one condition each — the fountain at 50 people, the Rock at 500 iron — and the Rock with no effect, as D789's
call 7 had it. His picks (D1114) made both tier-2 gifts with benefits; **D789 call 7's *"no effect on the economy"* is reversed for
the Rock at his word** — its effects are on the roads (the carter, the bands), not on any yield.

## 15. ⭐ A site called off gives back its gift and its clearing (D1223) — Joe, from his walk

Joe: *"in run A, i started to build a library and then demolished it before it was built, but the outline is still on the
map"*. Read off his log (a new Elderwood, `Kith-20261214-185850.log`): his first library was marked free at t7892 and called
off at t7917; his second cost full price. Two faults, one cause each:

1. **The outline was the site's clearing mark.** A marked site paints harvest on its footprint's trees (D100,
   `AskForTheGroundUnder`) — a standing order (D127) retired only when the building stands (D344). `CancelConstruction` never
   took it back, so the woodcutters went on felling that patch for good. Now the site keeps the tiles it asked for
   (`ConstructionSite.ClearingAsked`, saved) — only tiles that carried no harvest paint before, so ground the player painted
   stays painted — and a site called off unmarks them.
2. **The free library was spent.** `Mark` spends a gift's owed flag when the site goes down. Now the site keeps which gift it
   spent (`ConstructionSite.Gift`, saved), and a site called off before it stands owes it again: *"What the village gathered
   for {Name} is kept for the next one marked. {Season, Year}."* Every gift: the library, the great library, the smithy, the
   cemetery, the town hall, the fountain and the Shining Rock.

Homes and a relocation keep their clearing the same way; neither carries a gift. **Guard:**
`PlacementTests.ASiteCalledOffTakesBackItsClearingAndItsGift` (the smithy's gift — the library needs literacy and the cemetery
a death before either can be marked — with a save round-trip between the mark and the cancel). **Goldens:** the two fifty-year
villages (`StockLimitTests.AVillagePlayedWithoutLimitsIsTheVillageThatCameBefore`, `SkillTests.FiftyYearsOfVillageAndOnlyTheCountersMoved`)
call a site off somewhere in their fifty years, and its trees now stand — proven by ablation, the unmark and barley's 14,000
both off, they return; 8,000 alone does not (the unmark alone untried).

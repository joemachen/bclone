# Spec: The wandering carter and his cart road — W11

> **Status: ✅ W11 DONE — BUILT, PLAYED, MERGED INTO `main` (D1110) AND PUSHED (D1111).** *(Read "📏📝 MEASURED AND SPECCED"
> as this line's head, with no push, until D1220, Phase 6's gate.)* **History:** 📏📝 MEASURED AND SPECCED (D1103), THEN RE-SHAPED AT JOE'S WORD (D1104, 2026-12-07) ON `slice/w11-caravan`
> (claimed D1102, cut from `main` at `82c05891`) — ✅ HIS YES TO THE SAY-BACK, THE HISTORIAN ADDED AND THE NAME FIXED (D1105); ✅ BUILT AND SWITCHED ON IN THE DATA (D1106, §7 steps 1–6); ✅ HIS PLAY'S TWO FINDS FIXED IN THE VIEW (D1107: the drive smoothed; D1108–D1109: his track painted as a path, and seen to show) — ⭐ MERGED INTO `main` AT HIS WORD (D1110, *"Looks right, merge"*, `928da10a`).** *(Read "⏸️ HIS REPLAY OF THE LABELLED SAVE AND THE MERGE AT HIS WORD" until D1110.)* *(Read "⏸️ HIS PLAY OF A LABELLED SAVE" until D1107.)* *(Read "🔨 BEING BUILT" until D1106.)* W11 was *"the
> overland caravan"*: a second trader on the boat's shape (D1103's six calls). His answers made it something else — **a single
> ageless carter who comes once in a blue moon, or when the village has done something that calls him, with wares only he can
> bring** (§0, §9). *(Read "the overland caravan … six calls Joe's" until D1104; D1103's design is kept in §10 for its
> reasoning.)* Spec first (`METHODOLOGY.md §2`); the instrument is `tools/harness/ZzCaravan.cs` (§4).
> ⭐ **Joe's walk of 2026-12-14 (D1223): beasts bought of Tobin and waiting for a barn are shown — built on `slice/phase-6-gate`, unmerged (§11).**
>
> Neighbours: `trade.md` (the region, the boat, the post — §4.7 is this item as first designed, D587 call 8),
> `systems-complete.md §5.1` (W11's row, in at his call 4, D789), `caravan-art.md` on `art` (the look, A422–A423 — in `main` since the band's wave
> merged, `f22b7f6a`; *read "not merged into `main`" until D1110*), `nomads.md §4.3c` (D1101: a walk at the sim's pace, waiting to be
> greeted), `tech-tree.md` and `skills-for-every-trade.md` (the techniques), `barley.md` (the latch), `livestock.md` (the barn),
> `tavern.md`, `PathWear` and `paving.md` (the one wear field, the stone), `RegrowthSystem` (the wood creeping back),
> `phase7-content.md` (the species his wares will carry later).

## 0. Joe's words

- D586 (`trade.md §3.1`): *"another wheeled caravan type-trader should show up from off-map, and connect a major cart path from
  off-map leading to the town hall."* D587 call 8: *"one pass in a direction by a cart makes a path. so the trading cart drives in
  from off screen and makes a path as it goes."* D789 call 4: in, as W11.
- A423, the look, all four as recommended: **C1** a covered wagon, two oxen, a carter, its tilt rolled back while it stands so the
  load shows; **K2** the oxen out of the pole and grazing; **R2** a cart track — two wheel ruts and a grass crown; **K4** paved like
  any path.
- **2026-12-07, on D1103's six calls** (typed in this session): *"1. it drives on to the post 2. your recommendation 3. your
  recommendation 4. i feel like its going to be too much trade at that rate for both the boat and the cart. how can we
  differentiate them so they provide unique value? … 5. i think it should always come and go from a different direction, so it is
  travelling around from town to town, not that it is from one town in particular. it can go back the same way it came or it can go
  in a completely new direction, but the cart wheel path track would fade before the next time the cart came 'round - and
  eventually we're going to need to give that cart guy some personality - he lives through all generations. he has to be a bit
  more rare and special."*
- Then, on the options put to him: *"The idea for the wandering cart guy is that he comes once in a blue moon or when certain
  conditions are met. and he brings something that only he can bring. special advantages or exotic beasts and seeds. i dont know
  what "once in a blue moon" means or what "certain conditions" should be met - just that it should feel like a bit of an event
  for the player when this fella arrives with his special wares from off the map"* — and of *"a bit of folk tale … the one constant
  who remembers everyone"*, quoting it back as his pick.
- Then: *"yes to all three, carter is right"* — to: the readings of 1, 2, 3 and 5; the carter as put (his wares, a blue moon and
  word reaching the road, three wares and one to take); coats and handcarts onto the river towns.

## 1. Goal

Once or twice a generation a cart comes up the valley that no boat could bring: **one man, ageless, who has been on the roads
longer than anyone can remember**, with a few wares nobody else carries — beasts long before the town hall, seed ahead of its
time, a technique the village has not worked out (or has lost). The game stops for him; he waits by the post until he is greeted;
he lays out three wares and the village may take one, paid in its own goods; he leaves by another road. **The wheels of his cart
cut a track behind him**, through the woods if it must, that fades before he comes round again. **The boat stays the village's
trade; the carter is its event.**

## 2. Pillars, and what would break them

- **§1.1 legible** — every visit traces to a cause the player can read: *"word of the tavern reached the roads"*, or the long years
  since he last came. Every ware says what it does and what it costs before it is taken.
- **§1.2 meditative, §0.1 no anxiety** — he waits until greeted, however long; stepping away never costs a visit. A visit is a
  gift, never a test.
- **§1.4 people** — a named person, the one who remembers everyone; his visits are kept (who he sold what to), the seam his
  personality will grow from (§5.8).
- **§2.7 knowledge** — ⚠️ *"a technique is not a node the player picks"* (`Technique.cs`, the refused research menu). A technique
  bought from a man who knows it is not research: it is **knowledge carried in by a person**, the pillar's own mechanism, and it
  lands in a person (a knower) — so it can be lost again like any other.
- **§2.6 one cost field** — his road is the one field's route and wear in the one wear field; nothing prices the ground for wheels
  alone. A tree on his route is felled, never routed round (§5.4).
- **Determinism** — his years, sides and wares by hash of the seed and his visit count, never a draw (D344); his route kept as
  state from the tick it is taken.
- **The boat is unchanged** (*"too much trade"*): he trades no standing orders and no bulk.

## 3. What is already true (read off the code, `main` at `82c05891`)

- **The overland neighbour** (`SimConfig.Neighbours[2]`, `NeighbourDirection.Overland`): makes meat 125, leather 100, hay
  400, iron tools 12, clothing 25, handcarts 10 and 6 cattle; wants firewood, bread, wheat, barley and stone. Its stock steps
  every season turn with the others once the region wakes (`RegionSystem`) — so it is stocked today, and nobody trades with it.
- **The boat** (`SimWorld.Boat.cs`): always the next boat once the region is awake; `NextBoat` picks the year (2 + 0–1 after
  the last one went), the day (the visit finishes before winter) and the river neighbour by `NameHash.BoatRoll`. Three ticks:
  appears, docks (the orders settle — `SettleTheOrders`), leaves; sails off `trade_boat_sail_days` later. *Send the boat on*;
  the goods and beasts left aboard (D1051, D1054) for the hand trade (`SimWorld.HandTrade.cs`, D1074–D1082).
- **Words that wait for this item:** `NoBoatBrings` (*"… so no boat will bring it — the order waits for carts."*), the region
  panel, `Region.cs`'s *"its caravan waits for carts"*.
- **Carts:** the workshop is learned at 1,500 logs felled (`WorkshopLearned`); the carpenter makes handcarts. A handcart's pass
  treads each tile to `path_worn_at` (`BehaviorSystem.Travel`, `handcart.md §7`) — drawn at the next season's sweep, priced at
  the next re-pricing. Nothing marks a tile as made by wheels.
- **A walk at the sim's pace along the sim's route** (D1101): `EdgeNearest(goal)` (the edge tile the one field reaches `goal`
  from most cheaply), `TravelCost.RouteFrom`, a tick a plain tile (`TravelCostField.BaseTileCost`).
- **Trees cost what grass costs** to walk (`TravelCostField`), so the one field's routes go through woods as through meadow.
  The wood creeps back onto any cleared tile beside it within a year — except a paved or staked road, a farm, a building, a
  home's ground, or ground the destroy brush laid bare (`RegrowthSystem.CanGrowHere`).

## 4. Measured — `tools/harness/ZzCaravan.cs` (D1103)

**His saves** (a copy of all 235 folders, newest save of each, never stepped): 20 of the folders his build can read have a
town hall standing — three villages between them (Hollowmere, Years 69–94; two Ashbournes, Years 69–71) — every one with a
trading post and the workshop known. The cheapest edge to the hall's doorstep (`ZZC`):

| village | edge | tiles | days at a walker's pace | trees on it | already a path |
|---|---|---|---|---|---|
| Hollowmere (12 saves) | north | 43 | 11 | 18 | 7 packed |
| Ashbourne larch-heath (8 saves) | south | 33 | 10 | 12 | 1–2 worn |
| Hollowmere rook-hare | south | 34 | 12 | 14 | 0 |

**Fresh valleys** (seeds 1–60, the founding site's centre standing in for the hall, `ZZV`): the map is 120 × 80, so the
cheapest edge is always north or south. Route **39 tiles** (p10–p90 36–41), **11 days** at a walker's pace; **trees crossed:
median 8, p10 0, p90 18**.

**Choosing the edge for fewest trees** (every edge tile within 125 % of the cheapest cost, his saves): Hollowmere 18 → 12–14
trees for 2–3 more tiles; Ashbourne 12 → 5 for 7 more. **It does not keep the wagon out of the woods** — it halves them at
best — so it is not offered (§5.4).

*Not measured, and why:* his played villages are three; the fresh valleys are bare of a village's clearing, so their tree
counts are a ceiling. What his wares are worth to a village at Years 15–30 (his prices, §5.5) is measured on the build.

## 5. The design — his answers (§0), the say-back of §9, his yes and the historian (D1105)

### 5.1 Who he is

- **One carter for the whole game, ageless** (*"he lives through all generations"*; *"a bit of folk tale … the one constant who
  remembers everyone"*). ⭐ **The same name in every seed** (*"i think he should have a consistent name across all seeds"*, D1105): **Tobin**, typed once in the data (`carter_name`), so it is changed in one place. He never ages, never dies, is
  never in the roster: not a villager, a visitor.
- **He is remembered, and he remembers** — kept as state: how many times he has come, and each visit's line (the year, the ware
  taken and by whom). The first visit's words call him *a stranger with a cart*; every later one *old* *<name>*, and say when he last
  came and what he left (*"Old Tobin's cart is on the north road again — the first time since the spring Bram Hale bought barley
  seed off him, nineteen years ago."*). His personality (*"eventually"*) grows from this record; W11 builds the record and these
  plain lines, nothing more.

### 5.1a The historian (D1105)

His words: *"BUild it with your details plus this: The game keeps a record of every visit: the year, what he sold and who to. On later visits he's "old Tobin" (or whatever his name is) and recalls the last time. That record is where his personality can grow later. He should also remember the population, what had just been built at his last arrival "i was here before that 3rd library was built..." or "last time i was here, this place only had near 20 villagers" "the bridge was still under construction" "Steve was the village elder back then.... '78 was it?" ... he's the unofficial historian"*.

- **What he takes down, each visit, the tick he reaches his stand** — the record, state, saved and hashed sparsely (a fact of the run, not derived from anything else):
  - **the year**;
  - **the souls living**;
  - **the village elder** — the oldest living villager, kept **by name** (the elder may be long dead when he recalls them);
  - **what stands** — a count of each kind of building standing;
  - **what was going up** — each kind with a site under construction;
  - and, when the village takes a ware, **what he sold and to whom** (by name).
- **What he recalls, on a later visit** — in his arrival's words and at the head of his wares, from the last visit's record, only what is true now, up to three lines, picked by hash, always beginning *"Last time I came through …"*:
  - **the souls**, rounded to the nearest five — *"this place only had near 20 souls"* (or *"… near 40 souls. Fewer now."* when the village has shrunk);
  - **a kind standing in greater number now** — *"I was here before your third library went up"* (the ordinal of the one after the count then; a first one: *"… before you had a mill at all"*, or *"an insulated manor"*: `WithArticle`, D1390);
  - **a site going up then that stands now** — *"the bridge was still going up"*;
  - **the elder then**, with the year — *"Steve Hale was the village elder back then … year 78, was it?"*;
  - **what he sold and to whom** — *"I sold Bram Hale barley seed, that time."*
- **Not in W11:** recalling visits before the last, opinions, a book of them in a window. The whole record is kept so they can come (§5.8).

### 5.2 When he comes — once in a blue moon, or when word reaches the road

- ⭐ **Once in a blue moon:** a year by hash, **15 to 25 years** after the founding or after his last visit. Roughly once a
  generation.
  - ✅ **Not before Year 25 (D1353; Joe's Larkspur, 2026-12-21: *"tobin should not arrive before year 25"*, then *"All as
    recommended"*).** `carter_first_year` (25): no visit of any kind before it — a call heard sooner (a tavern, one crop, a lost
    technique, the Rock) is kept and waits — and the **first** blue moon's floor is raised to it: **24 to 34 years** after the
    founding, the seed's roll unchanged. Later blue moons stay 15 to 25 years after his last visit (or a visit that was not). In
    Larkspur his first visit had come in Year 16. Tested (`TheFirstBlueMoonIsTwentyFourToThirtyFourYearsOnByTheSeed`,
    `ACallHeardBeforeYearTwentyFiveWaitsForIt`); 1 turns it off.
- ⭐ **When word reaches the road** — things the village does, **each able to call him once in a run**, and each bringing the ware
  that answers it (it is always among the three, §5.5):
  - **a tavern stands** — *"a bed and a beer on the road"*: his first visit, often (`tavern.md`, W3);
  - **the fields have grown one crop for years** — wheat alone for 6 summers while barley is unknown → barley seed;
  - **knowledge was lost** — a technique's last knower died → that technique, which he remembers.
- ⭐ **Never twice within 8 years**, whatever calls him: a call that comes sooner is kept, and he comes when the 8 years are up.
- **The day:** spring to autumn, so the drive in, the wait and the drive out are done before winter (the boat's rule). **Never on
  the map while a boat is** — a visit that would meet one comes the next year on the same day. *(As built, D1106: the next free day of that spring or summer, else the next year's — and the same for a call heard after his day.)*
- **Nothing on offer, nothing to come for:** a blue-moon visit with no ware the village can use (§5.5) does not happen; the clock
  rolls on.
- ⚠️ **Not a condition, said so:** *pasture painted and no beasts* (put to him in passing) cannot happen before the town hall — the
  barn waits for the hall — so it is not on the list; beasts come among his blue-moon and tavern wares instead.

### 5.3 Where he stands

- **The trading post** (his call 1, *"it drives on to the post"*); with no post standing — most visits will come long before the
  hall — **the town hall's doorstep**; with neither, **by the founders' cart, where bands camp** (`BandCamp`).
  - ✅ **Beside the cart, never on it (D1349; Joe's Larkspur, 2026-12-21: his wagon drawn on top of the founders' cart — *"revise"*).**
    With no post and no hall he draws up on the nearest tile within three of the founders' cart (`BesideTheCart`: nearest by
    distance, row order between equals) that is on the map, passable, has nothing standing on it, and is no plot, lane, doorstep,
    fenced pasture or bridge's approach; with none such, the cart's own tile, as before. With no founders' cart, `BandCamp` as before.
    `WhereTheCarterStands` still says *"by the cart"*. Tested (`CarterTests.WithNoPostOrHallHeDrawsUpBesideTheFoundersCartNeverOnIt`).
  - **If the post or the hall is moved while he is on his way in, he turns for where it stands now** (D1388, `move-revamp.md §6`).
    Moved or pulled down after he has drawn up, he stays where he is until he leaves, and is said to stand *"by the roadside"* —
    not *"by the cart"*, unless he is within three tiles of it.

### 5.4 His road

- ⭐ **In by one side, out by another** (his call 5): each visit picks the side he comes in by — never the one he came in by last
  time — and the side he leaves by, which may be the same as he came in by or any other, both by hash. On a side, the edge tile the
  one field reaches his stand from most cheaply (`EdgeNearest`'s rule, on one side). He is going from town to town, not coming
  from one.
- **The route** each way is the one field's, taken the tick he sets off on it and **kept as state** (saved, hashed) until he is off
  the map. His pace is a tile of plain ground a tick (D1101's) — about 11 days across a valley (§4).
- ⭐ **The carters cut their way** (his call 2): a tree or a sapling on a tile his cart reaches is felled as he passes (the timber
  goes with him — nothing gained, nothing lost from the stores), said once a drive (*"… cut 9 trees to make his way through the
  wood."*). The wood does not creep back onto his track while it is one.
- **One pass makes a path** (D587 call 8): each tile reached is trodden to the wear ceiling and **marked as made by wheels** — a
  byte a tile in `PathWear`, state, saved, hashed sparsely; ⭐ **only his cart marks it** (his call 3) — the village's handcarts go
  on wearing ordinary paths.
- ⭐ **It fades before he is back** (his call 5): the wheels mark is lifted at the sweep that finds the tile **no longer packed** —
  about **three and a half years** unwalked (wear 130 falling 4 a season under packed's 100 less 24 of grace). Under it the path
  fades as any path (about eight years to grass, less where nobody walks it); where the village walks it, it stays the village's
  path, without the ruts. With 8 years at least between visits, every visit lays a fresh track.
- **Paving** (K4): the village may pave any of it; the stone covers the ruts.

### 5.5 His wares

- ⭐ **Three laid out; the village may take one** — the ware his call answers first (§5.2), the rest by hash from what the village
  can use; fewer when fewer can. **Rows in the data**, so a modder adds one, and so Phase 7's new species arrive through him first
  (*"exotic beasts and seeds"* — `phase7-content.md` 7C–7F hang their first seed and beast on him).
- **What W11 ships — each from a system already built:**
  1. **A pair of cattle** or **a pair of sheep**, with **the know-how to keep them**: the barn learned before the town hall, and the
     pair given to the first barn with room. ⛔ The build bar offers the barn on the sim's `IsUnlocked(Barn)` itself since D1160 — it read
     the trading post's latch until then, so the barn the carter taught was never on the bar (Joe's Willowdale, note 9). Not offered once the village keeps that kind.
     ⭐ **The holding pen (`holding-pen.md`, D1344):** the pen is learned with the barn, so his pair teaches both; the beasts owed
     go to the first barn of their kind *or pen* with room, the day it has room (call 9 — an old save's owed beasts go to the first
     pen built); and once the village keeps beasts, he offers a pair only when a barn or pen has room for it (W9).
  2. **Barley seed**: barley learned at once (`BarleyLearned`'s latch). Not offered once known.
  3. **A technique** the village does not know — or has lost — **taught to the most skilled living worker of its trade**, who then
     knows it as a master who worked it out would (`KnowledgeState.Known`: lost again when the last knower dies). Not offered for a
     trade nobody works.
- **His price:** each ware's worth on the goods' `trade_worth` scale (a pair of cattle two head's, 600), paid **from the stores,
  made goods first** (ale, bread, coats, tools — what he pays best for), said in full on the ware before it is taken (*"for 40
  ale, 60 bread and 20 iron tools"*). A ware the stores cannot pay for is shown, greyed, with what is short. ⚠️ The worths of
  barley seed and a technique are measured before typed (what a village holds at Years 15–30 in his saves and the harness).
  ⭐ **Four times since D1360** (`trade-economy.md §3`): the goods he takes went to four times their worth with Joe's scale, so
  his wares did too — a pair of cattle 2,400, a pair of sheep 800, barley seed 400, a technique 1,000 — and what he asks
  **in goods** is unchanged (`TradeValuesTests`).

### 5.6 The visit — an event

- **He comes onto the map: the game stops** (a moment, as the nomads' settling) with a banner of his own — *"A stranger's cart is on
  the north road"*, or *"Old Tobin's cart …"* — and the cause: *"Word of the tavern at Ashbourne has reached the roads."*
- **He drives in**, cutting his track, and **stands at the post** (§5.3), the oxen out of the pole, **waiting to be greeted** — a
  click on him or a chip, the band's way (D1101) — **however long**. Nothing else stops; no other visit comes while he waits.
  ⭐ The chip brings the camera to him first (D1165, Joe's Willowdale note 6, *"hard to see"*) — `WhereTheCarterIs`; a click on him
  leaves the camera be. The probe's `carter:` asks it from the far corner.
- **Greeted, he lays out his wares** (a window: the three, what each does, its price, what the stores hold). The village takes one
  or none. **He stays 5 days, then leaves** by his road out, and the log keeps the visit (*"Old Tobin left by the west road. He sold
  Mabel Hale the secret of good hay."*).

### 5.7 The overland town and the boats (*"yes"* to the knock-on)

- **Coats and handcarts move onto a river town's row** (the one that does not want them), so the boats can bring them; the order's
  warning *"… the order waits for carts"* goes. **The overland town keeps its row and its stock** — the hill country the carter
  passes through — and the region panel says no trader of its own comes, its goods reaching the village by the river towns.
  ⚠️ This moves the boats' cargo rolls in any golden with a post (§5.9).

### 5.8 Kept for his personality (the seam, not built)

His record (§5.1) is the seam. Not in W11: dialogue, opinions of the village, rates that warm with friendship, people riding with
him (an unsettled family leaving with him, a skilled traveller staying — put to Joe as *"later"* and left there).

### 5.9 The switch, the hash, saves, goldens

- **`carter_comes`: off in the code, on in the shipped data** (D955's rule, `nomads_walk_in`'s).
- **New state, saved, hashed sparsely** (a village he never visits hashes as before): the carter (name, visits, his record), the
  visit under way (its cause, sides, routes and each tile's tick, the three wares, greeted, taken), the calls heard and spent, the
  next blue-moon year, the wheels mark. Optional save keys only.
- ⚠️ **Goldens:** a golden that runs a shipped village long enough for him to come, or to a post (the boats' new cargo, §5.7), moves
  — each proven by ablation (the switch off / the old rows: the old value passes) before it is retyped, as D1099–D1101 did.

### 5.10 What it must not do

- ⛔ No standing orders, no bulk, no coin. ⛔ No second travel cost; no re-price per pass; no per-tick walk over the map.
- ⛔ Never cut a building, a crop, a stone or a bridge — only a tree or a sapling on his route.
- ⛔ Never punish absence: he waits; a visit missed cannot happen.

## 6. Tests (TDD, each red-checked, D326)

1. **The clock:** the blue moon 15–25 years on, by the seed; each call heard once, and kept until the 8 years are up; never with a
   boat; no visit with nothing to offer.
2. **The road:** the in-side never last visit's; routes kept through a re-pricing; each tile trodden and marked as reached, not
   before; only his cart marks; the mark lifted when the tile is no longer packed; the wood kept off a marked tile, back once it is
   gone; a tree on the route felled, nowhere else.
3. **The wares:** the called-for ware among the three; nothing offered the village already has; each ware's effect (the barn and the
   pair, the latch, the knower); the price taken from the stores, made goods first, every unit conserved; refused when short.
4. **The visit:** stops on coming; waits ungreeted for ever; greeted, the wares; 5 days, then out by his road; the record kept.
5. **The boats:** coats and handcarts on a river row; `NoBoatBrings` no longer says carts; the guard that the three make every good.
6. **Saves and the hash:** round-trip mid-drive, waiting, and after; a save from before W11 loads and hears its calls afresh.
7. **The determinism test** green; moved goldens proven by ablation.
8. **The probe:** a posed carter on his road and at the post; the wares window whole; the wheels mark read.
9. **The historian:** the record taken at his stand, the sale added when a ware is taken; a later visit recalls what is true now and nothing else (a kind no more numerous than then is not recalled; an elder kept by name though dead); the name read from the data in every seed.

## 7. Build order (one step a commit) — after his yes

1. The carter and his clock — the record, the blue moon, the calls, the 8 years, never with a boat (switch off in code).
2. His road — the sides, the routes kept, the tread and the mark, the trees, regrowth, the fade.
3. His wares — the rows, the three, the price, the three effects; the visit (stop, wait, greet, take, leave) and its words.
4. The boats' new goods (§5.7).
5. The view — his wares window, the chip, a stand-in drawing on the road and at the post (two of the game's cattle at a handcart's
   pole, a carter at their heads — the art mock's own painters, until the art lane's C1); the probe.
6. The switch on in the data; the moved goldens, each proven by ablation; the four checks.
7. A labelled save of Joe's with the carter on his way.

## 8. ⭐ What the art lane will draw (D774)

The look is A423's (C1, K2, R2, K4). The seams (`caravan-art.md §4`), answered:

| seam | answered by |
|---|---|
| S1 the edge | a different side in each visit; out by any side (§5.4) — `SimWorld.CarterVisit` holds both routes |
| S2 the woods | his carters fell what stands on the route; the wood stays off his track (§5.4) |
| S3 how many, how often, where, how long | one cart; once in a blue moon or called, never twice in 8 years; at the post, else the hall, else the camp; until greeted, then 5 days |
| S4 made by wheels | `PathWear.WheeledAt(tile)` / `WheeledAt(index)` — R2's mark; drawn until R2 as a packed lane of the village's own paths (D1108, below) |
| S5 fading | the ruts gone when the tile is no longer packed (~3½ years unwalked); the path under them as any path |
| S6 walking on it | a packed path from the next re-pricing |
| S7 the neighbour's colour | none — he is nobody's; the stripe is the art lane's |

**New for the art lane:** **the carter himself** — one person, ageless, seen once a generation (a face worth painting); **his wares
laid out** at the wagon's tail while he stands (three: a pair of beasts, a sack of seed, a bundle — a book or tools — for a
technique); and **his banner's picture**. The stand-in is the systems lane's and is replaced.

⭐ **Two stand-ins from Joe's play (D1107; his: *"there were no cart tracks and tobin walked in "staircase" fashion"*).** *(The ruts as first drawn, D1107, void — D1108: Joe, of them, *"it looks so... ugly"*.)* ~~**The ruts** (`VillageMap.Ruts.cs`): two dark wheel lines, a fifth of a tile either side of the track's middle, along every wheeled tile — each tile's lines laid along the main axis of the wheeled tiles within two of it and through the mean of those beside it, so a four-connected staircase draws as one straight track; laid as he reaches each tile, gone when the sim lifts the mark. Until D1107 the view drew nothing for them, and the trodden ground under them shows only at the next season's sweep — a whole visit passed unmarked.~~ **His track (D1108, his pick of three):** ground his wheels have marked is a packed lane of the village's own paths (`VillageMap.TrailGradeOf`) — painted into the ground as every worn path is, re-collected at most once an in-game day while he drives, each new stretch faded in over that day, so it shows behind him and never waits for the season's turn; no rut lines. *(As D1108 first built it his track never showed — Joe's replay: *"now no tracks show"*: the sim's `Wheel` moved `PathWear.Generation`, so the trails re-collected a tile a tick, each restarting the paths' 60-tick fade; `Wheel` moves only `WheeledTiles` now and a fade his wheels begin runs a day, D1109.)* **The drive** (`VillageMap.Carter.cs`): his road smoothed by `SmoothedPath` as the band's walk is (D573), the wagon's heading read across the points either side, and tiles the sim reaches in one tick spread across it — until D1107 he was drawn tile centre to tile centre, a quarter turn a tile on a diagonal. Both view only: nothing in the sim, the hash or the save moves. R2 puts its ruts on the track; C1 keeps the drive's pose.

⭐ **Laid along his heading (D1354; Joe's Larkspur, 2026-12-21: Tobin over the water by a bridge — *"do we need a 360 animated turning setup for him?"*, then *"All as recommended"*).** His road keeps to the deck (on the Year 59 save, 0 wet tiles on stone bridge 1); the side-on picture did not — about 2½ tiles long and drawn level, on a bridge set at 45–60° it hung over the water. Now, driving side-on, the wagon, both oxen and the pole are turned by the heading's lean (`TobinTiltFor`: the angle from the way he faces to his heading, held within `TobinTiltAtMost`, about 66°, just past where he turns end-on), the pose's pieces turned about the wagon's feet (`TiltedAbout`) and each squeezed piece turned after its squeeze; the tilt eases as his turn does, and is nought end-on and at his stand. Tobin walks upright where the turned pose puts him. Probed (`TobinsTiltFaults`); seen windowed on a copy of `w11-tobin-coming`. View only. ⏳ **The art lane's four three-quarter views** (eight facings in all) are the lasting answer, passed on by the coordinator; this holds until they land.

## 9. ✅ Joe's calls — answered (D1104); ✅ the say-back — his yes, with the historian (D1105)

| # | D1103's call | his answer | so |
|---|---|---|---|
| 1 | where it trades | *"it drives on to the post"* | he stands at the post (§5.3) — with no post, the hall, else the camp |
| 2 | the woods | as recommended | the carters cut their way (§5.4) |
| 3 | ruts from handcarts | as recommended | only his cart (§5.4) |
| 4 | the clock with the boat | *"too much trade … differentiate them"* | the boat unchanged; he is no trader of orders — an event (§1, §5) |
| 5 | the same road | *"always come and go from a different direction … fade before the next time … he lives through all generations … more rare and special"* | a different side in each visit (§5.4); one ageless carter (§5.1); the track gone before he is back |
| 6 | fading | settled by 5 | §5.4 |
| — | his shape | *"once in a blue moon or when certain conditions are met … something that only he can bring … exotic beasts and seeds … an event"*; *"yes to all three, carter is right"* | §5.2, §5.5, §5.6; coats and handcarts to the boats (§5.7) |

**The say-back awaiting his yes — the details filled in to his shape, each his to overrule:** the blue moon **15–25 years**; the
three calls (**tavern, one crop for 6 summers, a technique lost**) and **never twice in 8 years**; W11's three wares (**a pair of
beasts with the barn before the hall; barley seed; a technique taught to the trade's best**) with the exotic species to come
through him in Phase 7; **paid from the stores, made goods first**; **the game stops when he comes, he waits until greeted, then 5
days**; the ruts gone in about **three and a half years**; the overland town kept, its traders none. And one correction: *pasture
and no beasts* cannot call him before the hall, so it is off the list (§5.2).

**✅ His yes (D1105), typed in this session:** *"BUild it with your details plus this: The game keeps a record of every visit: the year, what he sold and who to. On later visits he's "old Tobin" (or whatever his name is) and recalls the last time. That record is where his personality can grow later. He should also remember the population, what had just been built at his last arrival "i was here before that 3rd library was built..." or "last time i was here, this place only had near 20 villagers" "the bridge was still under construction" "Steve was the village elder back then.... '78 was it?" ... he's the unofficial historian"* — so §5.1a; and, mid-build, *"i think he should have a consistent name across all seeds"* — so **Tobin** in every seed, one key in the data (§5.1).

## 10. D1103's design, kept for its reasoning

D1103 specced the caravan as the overland neighbour's second trader: its own 2–3-year clock, standing orders through the post, one
edge kept for a road that deepens, fading as any path. Joe's answer to call 4 — *"too much trade at that rate for both the boat and
the cart"* — is why it is not this design. What survives: the measurement (§4), one pass making a path, the wheels mark, the trees
cut and kept off, the refusal of a cart-only price for trees.

## 11. ⭐ Beasts bought and waiting are shown (D1223) — Joe's walk

Joe: *"i cant recall whether i have sheep or cattle available - where in the UI should I see that? - how many unhoused beasts
are there?"* The beasts the carter owes (`_carterOwed`, landed at a season's turn) were said nowhere. Now:

- the purchase says them in the log when they wait: *"2 sheep bought of Tobin wait for room in a barn's pasture — they come to
  the first barn that keeps them, at a season's turn."* (`BeastsWaitingForABarn`);
- the barn's build card ends with the same line while any wait, and an empty barn's card says them first;
- the landing line says when nobody is seated at the barn: *"— nobody is seated at the barn yet: put a herdsman there to cut
  their hay before winter."* (`livestock.md §14` is the fall warning that follows it).

**Guard:** `CarterTests.BeastsBoughtTeachTheBarnBeforeTheHall` (the log, the barn's card and not the granary's). ⏸️ The beasts
in tow behind the cart, a holding pen when there is no barn, and beasts walking to the pasture are Phase 7 calls (HANDOFF ⏸️).

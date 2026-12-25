# Spec: the holding pen: beasts with no barn wait in a pen, and beasts walk on the map

> Status: **✅ BUILT AND MERGED INTO `main` at Joe's word (*"Merge the holding pen"*, D1347), and pushed (*"Push main"*, D1348): slice A (D1344) — the
> pen, its winter, the feed errand, the barn's lost herd fixed; slice B (D1345) — the drove, beasts walking on the map (§5.8).**
> Still open: the art lane's pictures (§5.10). (Cut from `main` at
> `47305a88` after the pig change merged, D1341.)
> ✅ **Joe answered on 2026-12-21: *"All as recommended"*** — the walking calls W1–W10 (§2), my picks P1–P10 (§3), and the two
> slices built in order, A then B (§9) (D1343). Everything in §1 is his, in his words.
>
> Neighbours: `livestock.md` (the barn, the pasture, the hay chain, the cull; §0.2.3 the fence and its gate; §14 the autumn
> warning, D1223); `farmyard.md` (7F: every herd number read off the animal's row; pigs on any pasture since D1339);
> `caravan.md §5.5` (Tobin's beasts, `_carterOwed`); `trade.md §4.6` (the post's order for beasts, refused with no room);
> `pull-down-word.md` (the question before pulling down, D1240, which this extends to a barn with a herd); `laborers-day.md`
> (what a laborer sets out for); `warm-clothing.md §5.1` (a barn keeps one kind).

---

## 0. Why

Joe, Stonebridge, 2026-12-20: *"there needs to be a holding pen for animals that dont yet have a barn. how can we manage that
and what are all of the different scenarios"*.

Today a herd is only a count on a barn (`Workplace.HerdHead`). Beasts that have nowhere to go wait in one of three ways, and
none of them is visible:

- **Tobin's beasts with no barn room** wait unseen in `_carterOwed` (`SimWorld.Carter.cs`). They land only at a season's turn,
  or at the moment of the sale. That is what cost Joe's sheep their hay time at Stonebridge (D1334): they landed late in autumn
  and starved on the first two days of winter.
- **The boat** refuses the order outright (`SetTradeBuyHead` → `WhyNoBarnTakes`).
- **A barn pulled down loses its whole herd without a word.** This is a bug, found while the pen was being designed.
  `RetireWorkplace` (`SimWorld.MoveAndDemolish.cs`) drops the fence and the workers but never `HerdHead`, so the beasts leave
  the world when the barn's `Workplace` leaves the list. Pulling down a barn with forty sheep says only *"Barn 1 was pulled
  down — 20 logs recovered."* It breaks §1.1 whether or not a pen exists, so it is fixed in this slice (§5.5).

## 1. Joe's calls, settled (2026-12-20, *"yes agree with all"*, then *"Grain as a fallback"*)

1. **A pen the player places**, small and cheap, built of logs.
2. **About 10 head**, kinds mixed.
3. **Penned beasts graze round the pen from spring to autumn and eat only in winter.**
   - **Hay first**: carried from a barn's stores, or bought from the overland neighbour (400 of it).
   - **If there is no hay, barley or wheat** from the granary, and the log says so (*"The pigs in the pen ate barley — there
     was no hay"*). Joe: *"Grain as a fallback"*. Passed over: hay only (a young village has none), and a meadow cut at the
     pen (a seated job, which he ruled out).
   - **If there is neither, they starve**, after a warning in autumn.
4. **No breeding and no yield in a pen.**
5. **A barn takes them the day it has room**, not at a season's turn.
6. **A barn pulled down sends its herd to a pen with room.** When there is no room, the barn's removal warns first.
7. **The boat can sell into a pen.**
8. **Nobody is seated at a pen.** Laborers carry the feed.
9. **In old saves, beasts waiting on Tobin go to the first pen built.**
10. **Beasts walk on the map** (his own note): *"animals walk on the map: from the boat/trading post -> holding pen/barn. if in
    the holding pen and barn space opens up, they walk from the holding pen -> barn's pasture. when a barn pulled down with its
    herd, and the herd is too large for the existing pens, the extra animals walk off the map. if a pen is built for them
    before they make it X distance, then they will come back to the pen, else they are lost for good."*

## 2. ✅ The walking calls: Joe, 2026-12-21, *"All as recommended"* (D1343)

Each one is said the way he would see it in the game. The first option is my recommendation.

- **W1. Who moves them.** Recommended: **the beasts walk on their own; nobody drives them.** You would see a little file of
  sheep crossing the valley from the post to the barn, and every beast in it drawn. Passed over: a laborer walks in front (a
  hand taken off other work each time, and a drove stuck until somebody is free).
- **W2. Where bought beasts go.** Recommended: **to a barn of their kind with room first (the lowest-numbered barn), then to the
  nearest pen with room.** You would see the boat's sheep head for Barn 1 even when a pen is closer. Passed over: nearest
  first (a pen would fill while a barn stood empty, and the beasts would only walk on again the next day).
- **W3. A drove whose destination goes** (the barn pulled down, the pen full or gone). Recommended: **it turns to the next place
  with room. If there is none, it walks off the map** (W4). You would see the file change course partway, and the log say why.
- **W4. Joe's "X distance".** Recommended: **the map's edge.** A drove walking away heads for the nearest edge it can reach. If
  a pen or barn with room appears before it gets there, it turns back. Once it reaches the edge, it is gone for good, and the
  log says so. Passed over: a fixed number of tiles (a number nobody can see on the map).
- **W5. A barn that falls in** (worn to *closed*, D555). Recommended: **its herd stays put**, as today. A fallen-in barn takes
  nothing new, but its own beasts stay, and the builders mend it.
- **W6. A pasture painted smaller than its herd.** Recommended: **with nobody seated at the barn, the extra beasts walk to a pen
  with room** (today they starve on the overgrazed ground, one a day). **With a herder seated, he culls them, as now**, for the
  meat and leather. With no pen room and no herder, they starve on the overgrazed ground, as now.
- **W7. A pen nobody can walk to** (across water, walled in). Recommended: **it counts as having no room.** No drove sets out
  for it, and its card says why.
- **W8. Eating on the road.** Recommended: **no.** A drove is never on the road long enough to matter (a valley is crossed
  inside a day), so the beasts neither eat nor starve while walking.
  ⚠️ **The reason was wrong — found building slice B (D1345), and put back to Joe.** A drove walks as Tobin's cart does, a
  tile a tick, and a day is 4 ticks (`ticks_per_day`): **a drove crossing a 60-tile valley takes about 15 days, not part of
  one.** The answer is kept as built (they neither eat nor starve on the road) until Joe says otherwise; what is his to call
  is whether two weeks on the road with no grass or hay is all right.
  ✅ **Joe, 2026-12-21, told the crossing takes about 15 days: *"Keep as built"*** (D1346). They neither eat nor starve on the
  road, however long it is.
- **W9. Tobin's beasts.** Recommended: **Tobin sells beasts only when there is room for them somewhere, in a barn or a pen**,
  as the post already does. His card's refusal says what is missing. With this, `_carterOwed` never grows again, and only old
  saves drain it (§1 call 9).
- **W10. Saving mid-walk.** Recommended: **a drove is saved where it is, mid-walk**, and carries on when the game is loaded.

## 3. My picks inside his calls: ✅ Joe, *"All as recommended"* (D1343)

Each one says what he would see.

- **P1. The pen's size and cost.** It is 2 × 2 tiles, costs 10 logs and 10 ticks of a builder's work, and holds **10 head**
  (`pen_head` in the data). It wears and is mended the way the pasture fence does (8 / 12 / 20 years). It does not burn (a few
  hurdles). A fallen-in pen keeps its beasts and takes no new ones, like a fallen-in barn. *You would see:* the pen on the build
  bar beside the barn, at about a well's cost. Passed over: a pen the size of the barn (not small), and a pen that takes as many
  as you have room for (Joe said about 10).
- **P2. When it is learned.** With the barn: once the town hall stands, or once Tobin has taught the village to keep beasts
  (`CarterTaughtTheBarn`). *You would see:* the pen appear on the bar the same day the barn does.
- **P3. Grazing.** Spring to autumn a penned beast eats nothing anyone carries, and **no ground is painted for it**. *You would
  see:* the beasts drawn wandering a few steps round the pen. Passed over: a little pasture of its own to paint (which is a
  barn).
- **P4. How much a pen wants for the winter.** The whole winter for the beasts in it: each head's `hay_per_head_per_winter_day`
  × `days_per_season`. Laborers carry it **from the first day of autumn**, and through winter if it is still short. Nothing is
  carried in spring or summer. What is left over in spring stays in the pen for next winter. This is the woodpile's shape.
- **P5. Where the hay comes from.** The nearest store holding hay, whichever is closer: the trading post (bought hay), or a
  barn's store, **but only the hay a barn holds above its own winter** (`WinterHayWanted`). A pen never takes the hay a barn's
  own herd needs. *You would see:* a laborer walk from Barn 1 to the pen with an armful in autumn, and Barn 1's card still
  showing its winter covered.
- **P6. The grain.** Only when there is no hay to be had anywhere: **barley first, then wheat** (barley is the fodder grain; wheat
  is bread). **One unit of grain stands in for one of hay.** **A laborer takes grain for a pen only from what the village holds
  above its own winter's food** (`VillageEconomy`'s floor, the number the stock limits already warn against), so beasts never
  eat the people's bread. *You would see:* *"The sheep in Pen 1 ate barley — there was no hay. Winter, Year 52."* and, in a
  hungry year, a pen that starves before a family does.
- **P7. Which beast starves in a mixed pen.** On a winter day with too little feed, the beasts eat everything in the pen, and
  **one beast of the kind with the most head starves** (the lower id if two kinds tie). This is the barn's rule (one beast a
  short day, `FeedTheHerd`) made to fit a pen of several kinds.
- **P8. The autumn warning.** On the first day of autumn, a pen with beasts says what its winter needs and where that is to
  come from. It warns only if it will starve: not enough hay in the pen plus all the village could carry to it, and not enough
  spare grain either. *"The 6 sheep in Pen 1 need 180 hay for the winter and there is none to be had, nor barley or wheat to
  spare. Buy hay at the post, or build a barn with a pasture. Autumn, Year 52."* If grain will cover it, the log says so too,
  as news rather than a warning (*"…the pen will feed them barley"*). ⭐ Before a trading post can be built — Tobin's beasts in a
  village with no town hall — it says only *"Build a barn with a pasture."* (D1381).
- **P9. A pen pulled down.** Its beasts go to another pen or barn with room. The rest walk off the map (W4). There is a
  question first when any would be lost, as for a barn (§5.5). Its feed is set on the ground where the pen stood
  (`SetDown`, D162's rule), and logistics carries it to a store.
- **P10. Pens take any kind, barns their own.** Bought beasts pick a pen's room as any kind. A barn never picked takes the
  first kind that walks in, as Tobin's beasts do today (`LandWhatTheCarterOwes`).

## 4. What exists today, read off the code (`47305a88`)

- **The herd** is `Workplace.HerdHead` / `HerdKind` / `HerdGrowth` / `HayPutOut` on the barn's workplace. A barn is two
  objects on one tile: a `StoreBuilding` (`StoreKind.Barn`, its hay) and a `Workplace` (`JobKind.Herdsman`).
  `SimWorld.TendTheHerds` runs once a day, on the day's first tick: it grazes and grows the herd, feeds it in winter, warns at
  autumn (D1223), lays eggs and does the slaughter. Room is `PastureFor(barn)` = grazed tiles ÷ `PastureTilesPerHead`.
- **Bought beasts** land at once: from the boat in `LandTheBeasts` (`SimWorld.Boat.cs`), barn by barn in id order, never past
  the pasture's room; from Tobin in `LandWhatTheCarterOwes` (`SimWorld.Carter.cs`), with the rest held in `_carterOwed`, saved
  and hashed, and landed at a season's turn.
- **Hay** is `stored_by: ["Barn"]` only. The herdsman cuts it into the barn's store and puts it out on the pasture
  (`HayPutOut`). The overland neighbour sells it through the post (`makes` … `Hay 400`).
- **Walking on the map without being a villager** already has one model: **Tobin's cart** (`SetTheCarterOnHisRoad`,
  `DriveTheCarter`). His route is taken once from `TravelCost.RouteFrom`, the one shared cost field. Each tile's tick is
  worked out when he sets off, then kept, and a cursor advances along it each tick. No path is ever re-asked per tick. The
  nearest edge is found by `CheapestEdgeOn`. A drove is this shape a second time.
- **The question before pulling down** is `SimWorld.WhatPullingDownLoses(GridPos)` (`SimWorld.PullDown.cs`, D1240). When it
  returns a sentence, the view asks with Move's box. Today it covers farms and orchards only.
- **A building with no seats and its own list** is the well's shape (`Wells`, `Well.cs`, `SimWorld.Raising.cs` makes one when its
  site finishes).

## 5. The shape

### 5.1 The pen

- **A row**: `BuildingKind.Pen = 54`, the next free id, in `data/sim.config.json` and in the C# copy (`SimConfig`), held equal by
  `ShippedRowsTests` (7A's way). It has `materials: Logs 10`, `work_ticks: 10`, `extent_width: 2`, `extent_height: 2`, the
  fence's wear years, does not burn, and has no store. ✅ *As built (D1344):* the head it holds is the row's own `holds_head: 10`,
  a role flag like `draws_water` — a row with it is a pen, and a mod can make a bigger one — not a config value.
- **A class**: `World/Pen.cs`, in a list of its own, `SimWorld.Pens`, as the wells are. Its fields:
  - `Id`, `Position`, the footprint, and its condition stamps (the well's)
  - `Head`: an `int[]` by animal, saved and hashed
  - `Feed`: hay, barley and wheat put in it, three counters, saved and hashed. This is the barn's `HayPutOut` again: feed put
    out, not a store, so no logistics rule can ever move it again, and no store total counts it.
- `HeadIn(pen)` = the sum of `Head`. `RoomIn(pen)` = `pen_head − HeadIn − head walking to it` (§5.8), and **0 while the pen is
  closed (fallen in) or unreachable** (W7).
- **Placed** from the build bar beside the barn, and learned with the barn (P2). It is built by builders like any site.

### 5.2 Grazing and the winter

All of this happens in `TendTheHerds`' daily beat, on the day's first tick, so nothing new runs per tick:

- **Spring to autumn**: nothing. No growth (Joe's call 4: no breeding, no yield). No slaughter, no eggs, no milk, no wool.
- **Winter**: each pen eats `Σ Head[k] × hay_per_head_per_winter_day[k]`.
  - It eats hay first, then barley, then wheat, from `Feed`.
  - On the first day it eats grain, the log says so once a winter, per pen (call 3's line).
  - If the feed runs short, the pen eats everything it has, and **one beast starves** (P7). The log says which, and why:
    *"One of the sheep in Pen 1 starved — there was no hay, nor barley or wheat to spare. 5 left. Winter, Year 52."*
- **Autumn, day 1**: the warning (P8).

### 5.3 The feed errand: laborers carry it

- A new laborer errand, `TryCarryFeedToAPen` (✅ built in `BehaviorSystem.Pens.cs`, D1344), after a hut's full buffer and before
  the garden and tidying the ground. Two new states, `FetchingFeed` and `CarryingFeed`, appended; the claim is the villager's
  `FeedPenId`, saved and hashed sparsely.
- It runs from the first day of autumn through winter, when a pen with beasts holds less than its winter (P4) and nobody else
  is already carrying to it for that shortfall. *"Spoken for"* comes from `laborers-day.md §3.1`: nobody sets out for what is
  already spoken for.
- The laborer walks to the source (P5: the post's hay, or a barn's hay above its winter; P6: grain above the village's own
  winter, only when no hay is to be had), takes an armful (`carry_capacity`), walks to the pen, and puts it in `Feed`.
- **Which source** is decided when the laborer sets out, and judged again at the store, as a builder judges a site (D108). The
  hay may be gone by then.
- **No index is rebuilt per tick.** ✅ *As built (D1344):* "is any pen short?" is asked only when a laborer decides, only from
  autumn's first day through winter, and only while a pen stands — a walk of the pens (a handful) and, for each, of the villagers
  carrying for it, the way `CarriersAt` already asks of a hut's carriers. No count was kept: a walk that runs only when a free
  laborer decides, only half the year, only with a pen standing, is cheaper to trust than a counter kept in step at every place
  feed and head change. "Is there spare hay?" walks the stores, as the barn's own autumn warning does.

### 5.4 A barn takes from a pen the day it has room

- **Once a day** (`TendTheHerds`' beat): pens in id order, kinds in id order. A barn that keeps the kind (or a barn never
  picked and empty, which then takes the kind, P10), in id order, with room, takes as many as fit.
- **With walking (§5.8)** that is a drove from the pen to the barn's pasture gate (`livestock.md §0.2.3`). Until then
  (slice A, §9) the beasts move at once, as today's landing does.
- The log: *"The 4 sheep in Pen 1 went to Barn 2's pasture."* Barn 2's card says so as well, with D1223's line if nobody is
  seated.

### 5.5 A barn pulled down (the bug, and Joe's call 6)

- **The bug, fixed in `RetireWorkplace`**: a herdsman's workplace with `HerdHead > 0` sends its herd away before it leaves the
  list (`SendTheHerdAway`).
  - First to barns of its kind with room, then to pens with room, the nearest first (W2's order).
  - Whatever no place can take walks off the map (W4). In slice A, before walking, it is lost on the spot.
  - **Every case says so**: *"Barn 1 was pulled down — its 12 sheep went to Pen 1, and 2 had nowhere to go and were driven off
    the valley."*
- **The question first** (call 6): `WhatPullingDownLoses` returns a sentence for a standing barn whose herd is bigger than
  all the room it could go to. *"Pull down Barn 1?"* — *"Its 12 sheep have room for only 10 — 2 will wander off the valley.
  Build a pen first to keep them."* With no room at all: *"Its 12 sheep have nowhere to go and will wander off the valley —
  build a pen first to keep them."* When every beast has room, there is no question, because nothing is lost (`pull-down-word.md`
  call 2); the log says where they went.
- **The barn's store** (its hay) is lost with it, as any store's goods are today (`Demolish(StoreBuilding)`, D43). That is
  unchanged and already said in the log.
- **A pen pulled down** is the same, by P9.

### 5.6 The boat and Tobin

- **The post's order** (`SetTradeBuyHead`): room is the barns' room for the kind **plus every pen's room**. The refusal in
  `WhyNoBarnTakes` adds *"— or build a pen to hold them"* where it names no room.
- **`LandTheBeasts`**: barns first, then pens (W2). With walking, a drove sets out from the post's doorstep (§5.8). Before it,
  the beasts land at once.
- ⛔ *Found building slice B (D1345), a slice A gap:* the order took a pen's room, but **the boat bought only for a barn's
  pasture** (`PastureHeadRoom`), so with a pen alone the order stood and nothing ever came. Now what the boat buys is
  `order − HeadKept`, up to the pastures' room **plus the pens'**; and `HeadKept` counts every head of the kind the village
  holds — its herds, **its pens, and the droves walking to a barn or pen** — so the order is a cap on them all and a second boat
  never buys again what the first's are walking in with. Tobin's "none of the kind kept" reads the same count. A pasture's
  room counts the head walking to it (§5.8).
- **Tobin** (W9): his beasts ware is offered only when there is room somewhere. `HandOverTheWare` sends them the same way.
  With walking, they set out from where he stands.

### 5.7 Old saves

- A save with `_carterOwed` non-zero: **the first pen to finish takes them** (call 9), up to its room, any kind. A barn with room
  still takes them at a season's turn, as today, if one comes first. Whichever comes first, the old rule is not taken away.
- **No new key** is needed for the reading. The owed head is already saved, and pens and droves are new keys, written only when
  any exist (§6).

### 5.8 The drove: beasts walking on the map (slice B; §2 answered, D1343)

- **A class**: `World/Drove.cs`, in `SimWorld.Droves`. Its fields, all saved and hashed:
  - `Id`, `Animal`, `Head`
  - `From`: words for where it set out, for the log
  - `Goal`: Barn / Pen / Edge, and its id
  - `Route`, `ReachedAt`, `Reached`: **Tobin's cart's shape**, taken once from `TravelCost.RouteFrom`, the one shared field
- **Each tick**, the cursor advances past the tiles whose tick has come. That is the carter's `while` loop: nothing is
  re-asked and no path is re-found.
- **On arrival**: `Head` is added to the barn's `HerdHead`, or to the pen's `Head[Animal]`. A drove reaching the edge is gone
  and said (W4).
- **Room is reserved**: a barn's or a pen's room counts the head walking to it, so two droves never fill one place twice.
  ⚠️ *As built (D1345):* not a kept count but a walk of the droves (`WalkingTo`) when room is asked — a handful of droves, and
  room is asked on set-out, arrival and the daily beat, never per tick. A count kept beside them would be a second fact to
  keep true through saves and re-routes, for nothing.
- **A never-picked empty barn** takes the kind **the day a drove sets out for it** (P10), not the day it arrives, so no other
  kind sets out for it while they walk.
- **When a goal is moved** by the builders (D1388), its droves turn from the tile they have reached to where it stands now. Until
  then they walked to the old ground and were counted in from there.
- **When a goal goes** (pulled down, closed, painted smaller, made unreachable), the drove is re-routed **from the tile it has
  reached** to the next place with room, or to the nearest edge (W3). The ways a goal can go are events the sim already raises
  (`StandingChanged`, `Zones.Edits`, `WallGeneration`), so the re-route is asked when one of their counters has moved. That is
  the fold's guard (`ShearingFold`), not a per-tick check.
  ⚠️ *As built (D1345):* the guard watches `BuildingGeneration` and `Zones.Edits`; a barn or pen falling in moves neither, so
  goals are also judged once a day on the herd's beat (with the edge's turn-back, below). Judging is idempotent — a goal still
  good is left alone — so the guard's counters are neither saved nor hashed (D335). A barn goal is good while it stands, is
  not a site or fallen in, and keeps the drove's kind; a pen goal while it stands, is not fallen in, and can be walked to (W7).
- **Arriving to too little room** (a pen filled by hand, a pasture painted smaller while they walked): as many land as there
  is room for, and the rest walk on through the one door from where they stand, said.
- **Turning back from the edge** (W4): an off-map drove is re-routed when room appears (a pen or barn finished, a herd shrunk,
  a pasture painted). It is judged once a day in the herd's beat, which is cheap: a handful of droves against a handful of
  pens.
- **Droves wear no path.** Only people trample (`PathWearSystem`). I put this to Joe as part of W1.
- **The view** draws each head of a drove along its route between the reached tile and the next, at its `ReachedAt` ticks,
  as a loose file a head apart. It uses the painted beasts (`DrawThePaintedBeast`), so nothing new is painted for walking.
  ⚠️ *As built (D1345):* `VillageMap.Droves.cs` draws the **stand-in discs** the pen draws (and a sheep's fleece), the leader
  where `DroveProgress` puts it and each after it 0.55 tiles behind and a little to one side; the painted beasts walking are
  the art lane's, with the pen's own picture. The probe's `drove:` line checks the file (§8).

### 5.9 The words, in one place

- The pen's card: *"Pen 1 — 4 sheep and 2 pigs. They graze round it till winter. 120 of the 360 hay their winter needs carried;
  barley will do if there is no hay. Barn 2 takes sheep when its pasture has room."*
- An empty pen: *"Pen 1 — empty. Beasts bought with no barn to go to wait here, 10 at most."*
- A closed or unreachable pen: *"…fallen in — the builders will mend it; it takes no new beasts till then."* / *"…nobody can walk
  to it, so no beasts can be brought here."*
- The log lines in §5.2–§5.6. Every line names the pen or barn, the kind, the count and the season (§1.1).

### 5.10 The view, and the art lane

- **The systems lane** draws stand-ins (✅ `VillageMap.Pens.cs`, D1344): the pen as a ring of hurdles in the fold's wattle colours
  (A413's `Wattle` and `HurdleStake`; A555's fence is the art lane's),
  penned beasts scattered inside the footprint and one tile round it (P3), and a drove (§5.8). There is a new probe line,
  `pen:`, which checks the pen is drawn, its beasts are inside it, and there is a build-bar entry.
- **For the art lane (D774), a request, not drawn here:** the pen painted (hurdles, in the barn rail's or the wattle's family,
  A555 / A557), a build-card picture, and the bar's icon.

## 6. Determinism, the hash, saves, goldens

- **New state, all saved and hashed**: `Pens` (id, place, condition stamps, `Head[]`, `Feed[3]`), and `Droves` (§5.8).
  - Each is written to the save only when the list is non-empty (as `null` otherwise, the monuments' way), and folded into
    `StateHash` behind its own tag (`0xC3` for the pens) only then.
    **So an old save and every golden posed with no pen hash exactly as before.**
- **Derived and never hashed** (D335): the "pens short of feed" count, the reserved room, and the re-route guard's counters.
- **Goldens**:
  - **Slice A** (no walking) moves none: no golden places a pen. I check whether any golden pulls down a barn with a herd. If
    one does, its number moves because the herd now goes somewhere, and that is said and explained.
  - **Slice B** (walking) **will move every golden that buys beasts**, because the herd now arrives a walk later than it did.
    Each move is listed by test and explained in its entry. None is moved silently. *"No golden moved"* stays a `git diff`.
    ✅ *As built (D1345):* **four moved, in two tests** — `PhaseFiveGoldenTests` and `PhaseSixGoldenTests`, each its golden and
    its *before anybody got better* twin; both posed villages order four cattle at the post. **Proven by ablation:** with the
    drove landing at once and taking no id, all four old values pass. No other golden moved (479 before, 479 after).

## 7. Edge cases

- **A pen with beasts of a kind no barn keeps**: they wait in the pen, eating in winter, until a barn picks the kind. The card
  says *"no barn keeps pigs — pick pigs on a barn's card"*.
- **A config with no animals**: pens never take anything, and the row stays placeable. ⚠️ *Corrected while building (D1344):* a
  mod's config may **not** drop the pen row — id 54 is a built-in, and every built-in id must be in a catalogue (the load check
  D571 named), so the modded fixtures carry it as they carry the kiln.
- **A pen whose beasts are all gone**: it stays, empty, and its leftover feed stays.
- **Several pens**: each is judged on its own, in id order. A laborer carries to the shortest, measured in winter days of feed.
- **Winter's last day with feed left**: it stays for next winter (P4).
- **A drove on a tile that becomes water or wall mid-walk** (a bridge pulled down): re-routed from where it stands by §5.8. If
  nothing is reachable from there, it walks off by the nearest reachable edge. If no edge can be reached either, it stays as a
  pen of nowhere, and the log says so. I don't expect this in practice, but it is guarded.
  ⚠️ *As built (D1345), narrower:* a drove walks the road it took at set-out — a route is a fact, like Tobin's — and only a
  **pen** goal cut off is judged lost (W7's `PenIsReachable`), so a drove to a barn whose bridge falls behind it still walks
  its road. And beasts with **no edge to be reached at all** (walled in on every side) are not set off: the one door's words
  say they are walking off the valley and they are gone at once. Both are left for Joe to call if he ever sees one.

## 8. Tests, written first, every new guard red-checked and counted (D326)

New file `tests/Kith.Sim.Tests/HoldingPenTests.cs`:

- `ABarnPulledDownWithItsHerdSaysWhereTheyWent`: the bug. Today the herd vanishes and the log names only the logs. Red on
  `main`.
- `ABarnPulledDownSendsItsHerdToAPenWithRoom`
- `PullingDownABarnWhoseHerdHasNoRoomAsksFirst`, with `WhatPullingDownLoses`' words. No question when all fit.
- `APenHoldsTenHeadOfAnyKind`: the room, and kinds mixed.
- `PennedBeastsEatNothingFromSpringToAutumnAndNeitherBreedNorYield`
- `PennedBeastsEatHayFirstThenBarleyThenWheatAndTheLogSaysSo`
- `APenTakesOnlyTheHayABarnHasAboveItsOwnWinter` (P5)
- `APenNeverTakesThePeoplesWintersGrain` (P6)
- `APenWithNoFeedWarnsInAutumnAndStarvesOneBeastAShortDay` (P7, P8)
- `ABarnTakesFromAPenTheDayItHasRoom`, including the never-picked barn taking the kind
- `TheBoatSellsIntoAPenWhenNoBarnHasRoom`, with the post's order no longer refused
- `TobinsOwedBeastsGoToTheFirstPenBuilt`: an old save (its JSON has `_carterOwed`, no pens)
- `APenAndItsFeedAreSavedAndHashed` (every feed counter poked alone); `ASaveWithNoPenWritesNoPen` — and *hashes as before* is
  the goldens: 479 on `main`, 479 after, not one line changed (D1344)
- ✅ *Also written while building (D1344):* `ABarnPulledDownSendsItsHerdToABarnOfTheirKindFirst`, `APenIsLearnedWithTheBarn`,
  `LaborersCarryAPensWinterThroughAutumn`, `ABarnNeverPickedTakesTheKindFromAPen`, `AShrunkPasturesExtraGoesToAPenWithNobodySeated`
  (W6), `APenPulledDownSetsItsFeedDownAndSendsItsBeastsOn` (P9), `AFallenInPenKeepsItsBeastsAndTakesNoneNew` (P1),
  `APenSaysWhenNoBarnKeepsItsKind` (§7)
- `TheFeedErrandIsSpokenForOnce`: two laborers never carry the same shortfall — every tick of 25 autumn days, what the pen holds
  and what is on its way never passes its winter by a whole armful
- **Slice B**: `ADroveWalksFromThePostToTheBarn`, `ADroveIsSavedMidWalk`, `ADroveWhoseBarnIsPulledDownTurnsToAPen`,
  `ADroveDrivenOffTurnsBackWhenAPenIsBuilt`, `ADroveReachingTheEdgeIsGoneAndSaid`,
  `ADroveRouteIsTakenOnceNotPerTick` (a counter, the fold's way), `RoomCountsTheHeadOnTheirWay` — ✅ all in
  `tests/Kith.Sim.Tests/DroveTests.cs` (D1345), with three written while building: `ADroveIsHashed` (each field poked alone),
  `ADroveFindingTooLittleRoomLandsWhatFits`, `ABarnNeverPickedIsClaimedByTheFirstDroveToSetOut`. Slice A's tests now let the
  beasts walk in (`WalkThemIn`) where they were set off, and put them straight into a pen where only the pen's rules are tested.

The determinism tests stay green, and the probe gets `pen:` (and `drove:` in slice B).

## 9. Build order: two slices, with Joe's word for each

- **Slice A: the pen, with no walking.**
  - §5.1–§5.7 and §5.9–§5.10, with beasts moving at once as they do today, and the barn's bug fixed with the log's word and
    the question.
  - It answers Stonebridge's case: beasts with no barn now wait somewhere visible and are fed.
- **Slice B: the drove** (§5.8), once §2 is answered. It turns every "at once" in slice A into a walk.

*Why two:* slice A is useful on its own and is what slice B needs underneath. ✅ Joe, *"All as recommended"* (D1343): A, then B,
on this branch.

## 10. Definition of done (each slice)

- Every test in §8 for the slice, written first and red-checked, with the reds counted.
- All four checks run: the suite (Release), the view build read, the probe all ✅ with `pen:`, and the goldens grep before and
  after.
- `livestock.md`, `caravan.md §5.5`, `trade.md §4.6` and `pull-down-word.md` each say what changed. DESIGN §6 and §7, and the
  HANDOFF item, move in the same commit as the code.
- Merged only at Joe's word.

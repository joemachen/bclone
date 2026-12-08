# Spec: The overland caravan and the cart road — W11

> **Status: 📏📝 MEASURED AND SPECCED (D1103, 2026-12-07) ON `slice/w11-caravan` (claimed D1102, cut from `main` at
> `82c05891`); ⏸️ SIX CALLS JOE'S (§9), EACH WITH A RECOMMENDATION — NOTHING BUILT.** Spec first (`METHODOLOGY.md §2`); the
> instrument is `tools/harness/ZzCaravan.cs` (§4), run on copies of his saves and on fresh valleys.
>
> Neighbours: `trade.md` (the region, the boat, the post, standing orders — §4.7 is this item as first designed, D587 call 8),
> `trade-window.md` (the post's window and the hand trade, D1057), `systems-complete.md §5.1` (W11's row, in at his call 4,
> D789), `caravan-art.md` on `art` (the look, A422–A423 — **not merged into `main`; read with `git show art:specs/caravan-art.md`**),
> `desire-paths.md` and `PathWear` (the one wear field), `paving.md` (W9's stone), `handcart.md §7` (a cart's pass makes a
> path), `nomads.md §4.3c` (D1101: a walk at the sim's pace along the sim's own route, from `EdgeNearest`), `RegrowthSystem`
> (the wood creeping back).

## 0. Joe's words

- D586 (`trade.md §3.1`, the unlock): *"once carts exist (the workshop + carpenter + hammer slice), another wheeled caravan
  type-trader should show up from off-map, and connect a major cart path from off-map leading to the town hall."*
- D587 call 8: *"carts will eventually automatically create pathways as they are used (like 100% immediate heatmap pathing vs.
  whatever the villagers have) so one pass in a direction by a cart makes a path. so the trading cart drives in from off screen
  and makes a path as it goes."* Asked when it speeds walking: **drawn at once, faster at the next re-pricing** (D358's rule).
- D789 call 4: the caravan **in**, as W11 — *"All as recommended"*.
- A423, the look, all four as recommended: **C1** a covered wagon, two oxen, a carter, its tilt rolled back at the hall so the
  load shows; **K2** the oxen out of the pole and grazing while it stands; **R2** a cart track — wider than a path, two wheel
  ruts and a grass crown; **K4** the village may pave it like any path.

## 1. Goal

The third neighbour, the overland one, has been in the region since D590 with nothing to carry its goods: its coats and
handcarts are *"by cart only"* and a buy order for them says *"the order waits for carts"*. W11 sends its caravan: a wagon that
drives in from the map's edge to the town hall now and then, trades by the same standing orders as a boat, and **lays a cart
road behind it on its first pass** — one road, the same every visit, that the village can walk and pave.

## 2. Pillars, and what would break them

- **§2.4 living region** — the last of its three neighbours given its traders. ⛔ Not a vending machine: the caravan carries
  what its neighbour has plenty of, at its rates, by the seed (`trade.md §4.3`).
- **§2.6 desire paths** — ⛔ **one cost field.** The caravan drives the route the one field gives, and its road is wear in the
  one wear field. No second travel-cost system for wheels (CLAUDE.md, §3) — so *"keep to open ground"* by a cart-only price
  for trees is refused (§5.3).
- **§1.1 legible** — the road on the map is where the wagon went; the log says what it cut, what it took and what it left.
- **§1.2 meditative** — nothing to attend to; an unattended village's orders settle as a boat's do. Nothing stops for it.
- **Determinism** — a clock by hash, never a draw (D344); the route is kept as state from the moment it is taken; nothing
  stepped per tick that can be derived.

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
best — so it is not offered (§5.3).

*Not measured, and why:* his played villages are three; the fresh valleys are bare of a village's clearing, so their tree
counts are a ceiling. The full economy's effect (what the caravan buys and sells over decades) is measured on the build, with
the goldens it moves (§6.4).

## 5. The design — as recommended (each choice that is his is a call in §9)

### 5.1 When it comes (call 4)

- **Once the region is awake and carts are known** (`trade.md §4.7`): a trading post has stood (the region woke) and the
  village has learned the workshop. Measured, every village of his with a hall knew the workshop long before (§4) — so in play
  the caravan's clock starts with the boat's.
- ⭐ **Its own clock, the boat's shape**: always the next caravan once it may come; the year `caravan_gap_years_floor` (2) plus
  0–`caravan_gap_years_spread` (1) after the last one went; the day in spring to autumn so the visit — the drive in, the stand,
  the drive out, priced at the edge's cost when it is set — ends before winter; all by `NameHash` of the seed and the caravan's
  own visit count (a salt of its own), never a draw. The first comes 2–3 years after it may.
- ⭐ **One trader at the post at a time.** A visit whose days would find the other trader (a boat, or the caravan) on the map
  comes a year later on the same day. Rare (two clocks of 2–3 years) and legible, and it keeps one *"the trader at the post"*
  for the orders, the window and the hand trade.
- A save from before W11 with a post standing schedules its first caravan at the next season turn — 2–3 years on.

### 5.2 The road it takes (call 5)

- ⭐ **Its edge is chosen at its first visit and kept** (saved, hashed): the edge tile the one field reaches the hall's doorstep
  from most cheaply (`EdgeNearest`, the band's rule). Every visit after comes from the same edge, so it is **one road** that
  wears deeper, not a new one each time. Chosen again only if it can no longer reach the hall (a bridge taken down to an island).
- **Each visit's route** is the one field's route from that edge to where it stands, taken the tick it comes onto the map and
  **kept as state** until it has gone (saved, hashed — a later re-pricing cannot be replayed onto it). Once its road is a path,
  the field prices it cheaper, so later visits keep to it: the road reinforces itself, as §2.6 says a path does.
- **Where it stands:** the town hall's doorstep (his *"leading to the town hall"*); with no hall standing, the trading post's.
- **Its pace:** a tile of plain ground a tick, the cost field's, as the band's (D1101) — about 11 days across a valley each way.
  It leaves back along the same road, off the same edge.

### 5.3 The woods (call 2)

The one field's route crosses a median of 8 trees and up to 18 (§4); a wagon and a road drawn under the canopy are hidden
(the art lane's finding, `caravan-art.md §1`).

- ⭐ **The carters cut their way.** A tree or a sapling standing on a tile the wagon reaches is felled as it passes (the timber
  goes on with them — the village gains none and loses no stock), said once a visit in the log (*"The caravan from Highmoor cut
  9 trees to make its road through the wood."*). **And the wood does not creep back over a cart road while it is one** — the
  paved road's rule (`CanGrowHere`), for the same reason: a road the village had to re-cut would be a chore, not a road.
- Refused, not offered: **round the woods by a cart-only price for trees** — a second travel-cost system (§2). **Choosing the
  edge for fewest trees** — measured, it halves the trees at best (§4).

### 5.4 The road it leaves (calls 3 and 6)

- **One pass makes a path, at once** (D587 call 8): each tile the wagon reaches is trodden to the wear ceiling
  (`path_wear_ceiling`, past packed) — as heavy as a path gets. It is a packed path for every walker from the next re-pricing
  (the season's sweep, D358), never a re-price per pass. Nothing else about walking it is new (`caravan-art.md` S6).
- ⭐ **The tile is marked as made by wheels** — a byte a tile beside the wear and the stone in `PathWear`, set as the wagon
  reaches it: state, saved, hashed sparsely. **This is the seam R2 needs** (`caravan-art.md` S4): the view reads it to draw the
  cart track (two ruts, a grass crown) where it would draw a path; until the art lane paints R2 the road draws as an ordinary
  packed path.
- ⭐ **Only the caravan marks it** (call 3). The village's own handcarts go on wearing ordinary paths (`handcart.md §7`), so
  ruts mean *the road from away*, not every barrow's lane.
- ⭐ **It fades as any path does** (call 6): the wear decays each season; the mark is lifted at the sweep that finds the tile
  fallen back to grass. Visited every 2–3 years it never fades (unwalked, a tile at the ceiling stays packed about three and a
  half years — wear 130 falling 4 a season under packed's 100 less the 24 of grace — and a path about eight, to under 6); a village whose post comes down watches its road grow back over in about eight years —
  the wood too, once the mark is gone.
- **Paving it** (his K4): any path may be paved, so this one may; the stone covers the ruts (the view draws the stone first, as
  it does over wear). The mark stays under the stone, so a road lifted again is a cart track.

### 5.5 The visit and the trade (call 1)

- **Told:** a passing banner and its log line when it comes onto the map (*"A caravan from Highmoor is coming over the hills to
  the town hall, with meat, hay and two oxen aboard."* — the boat's sentence and its *aboard by chance*), nothing stops; a log
  line when it stands at the hall, when it leaves, and the cut trees once.
- ⭐ **It trades through the trading post, as a boat does.** The day it reaches the hall the standing orders settle against the
  post's store at its neighbour's rates — `SettleTheOrders`, the barter as built (`trade.md §4.5`): goods at the post with a
  keep order are the credit, buy orders are met from its cargo — and what it brings lands at the post for the merchant to carry
  home; bought beasts go to the herds as a boat's do. **The hand trade** works while it stands, as with a tied-up boat; **Send
  it on** too. Its hold is `caravan_hold` (400, the boat's).
- **Its cargo** is the boat's roll (`CargoOf`: a share of what its neighbour has plenty of, by the seed and its visit count) —
  so coats, handcarts, hay and cattle can come at last. `NoBoatBrings` becomes *"… no boat will bring it — only the caravan
  from Highmoor, overland."* and the region panel says the overland neighbour comes by road.
- Nothing is lost if there is no post: it says it came and found nobody to trade with (the boat's line), and leaves.

### 5.6 The switch, the hash, saves, goldens

- **`caravan_comes`: off in the code, on in the shipped data** (D955's rule, as `nomads_walk_in`, D1101) — so the fixtures and
  every test built on the code's defaults keep today's region.
- **New state, all saved; hashed sparsely so a village with no caravan hashes as it did:** the caravan (neighbour, edge, where it
  stands, its ticks, its route and each tile's tick, what is left aboard), the kept edge, the caravans ever come, the wheels mark.
  The save format moves only by optional keys (a save from before reads as it was).
- ⚠️ **Goldens:** any golden that runs a shipped village to a standing post will move — the caravan trades, treads and fells.
  Each moved hash **proven by ablation** (the switch off: the old value passes) before it is retyped, as D1099–D1101 did.

### 5.7 What it must not do

- ⛔ No second travel cost; no re-price per pass; no per-tick walk over the map (the route is a list of ~40 tiles, read only
  while it drives).
- ⛔ No road site, no stockpile, no new building. ⛔ No coin.
- ⛔ Never cut a building, a field's crop, a stone or a bridge — only a tree or a sapling standing on the route (the route never
  crosses a building; a field is crossed as a walker crosses it).

## 6. Tests (TDD, each red-checked, D326)

1. **The clock:** none before the region wakes or before the workshop is known; then always the next; the same seed brings the
   same caravans; never on the map while a boat is (and the reverse: a boat a year later).
2. **The road:** the edge kept across visits; the route taken at the appear tick and kept through a re-pricing; each tile trodden
   to the ceiling and marked as the wagon reaches it, not before; the mark lifted at the sweep that finds grass; only the
   caravan marks (a handcart's pass does not).
3. **The woods:** a tree on the route felled as it is reached, nowhere else; the wood never creeps onto a marked tile; it does
   once the mark is gone.
4. **The trade:** the orders settle the day it stands, every unit conserved; the hand trade and *Send it on* act on it; with no
   post it trades nothing.
5. **Saves and the hash:** round-trip mid-drive and while it stands; a save from before W11 loads and schedules one; the hash
   unchanged for a village that never had a caravan.
6. **Words:** the banner, the lines, `NoBoatBrings`, the region panel, the post's window *(when it is due)*.
7. **The determinism test** green throughout; the goldens that move proven by ablation (§5.6).
8. **The probe:** a posed caravan — drawn on the road at the right tile mid-drive, at the hall while it stands; the wheels mark
   read by the view.

## 7. Build order (one step a commit) — after his answers

1. The state and the clock (`caravan_comes` and its numbers; the record; the schedule; one trader at a time) — no golden moves
   (the switch is off in code).
2. The drive: the route kept, the tread, the mark, the trees, the regrowth rule, the fade.
3. The trade: settling, the hand trade, *Send it on*, the words.
4. The view: the post's window and the Trade tab for the caravan; a stand-in drawing on the road and at the hall (two of the
   game's cattle walking a handcart, a carter at their heads — the art mock's own painters, until the art lane's C1); the probe.
5. The switch on in the shipped data; the goldens it moves, each proven by ablation; the four checks.
6. A labelled save of his with a caravan on its way.

## 8. ⭐ What the art lane will draw (D774)

Its look is decided (A423); its seams are these (`caravan-art.md §4`, answered):

| seam | answered by |
|---|---|
| S1 the edge | one edge, kept from the first visit (§5.2); the view reads `SimWorld.Caravan.Edge` |
| S2 the woods | the carters fell what stands on the route, and the wood stays off a cart road (§5.3) — the road is open ground |
| S3 how many, how often, where, how long | one wagon; every 2–3 years, spring to autumn, never with a boat; at the hall's doorstep (the post's with no hall); `caravan_stand_days` (10) |
| S4 made by wheels | `PathWear.WheeledAt(tile)` / `WheeledAt(index)` — the R2 track's mark (§5.4) |
| S5 fading | as any path; the mark lifted when the tile is grass again (§5.4) |
| S6 walking on it | a packed path from the next re-pricing — unchanged |
| S7 the neighbour's colour | no colour in the sim; the stripe is the art lane's choice |

**Where the wagon is:** the route and each tile's tick are sim state (`Caravan.Route`, `Caravan.RouteTicks`), so the view places
the wagon between two tiles from the tick — in, standing (unhitched: K2), out. The stand-in (§7 step 4) is the systems lane's
and is replaced by the art lane's C1; the R2 track and its paving are the art lane's files (`PaintedPaths`, the terrain
shader).

## 9. ⏸️ Joe's calls — in plain words, each with a recommendation

1. **Where it trades.** The wagon stands at the town hall, as you asked — but the village's goods for sale sit at the trading
   post on the river. ⭐ **Recommended: it trades through the post, as a boat does** — your standing orders settle the day it
   reaches the hall, what it brings is set down at the post for the merchant to carry home, and the Trade tab and *Send it on*
   work while it stands. *(Or: it drives on from the hall to the post and stands there instead — the goods and the wagon in one
   place, but the road ends at the river, not the hall.)*
2. **The woods.** Its road from the edge to the hall goes through about 8 trees in a typical valley (up to 18). ⭐
   **Recommended: the carters cut their way** — those trees are felled as the wagon passes (the timber goes with them), and the
   wood does not grow back over the road while it is a road, as with a paved one. You'd see a clear lane through the wood.
   *(Or: it drives under the trees as they stand, and the road is mostly hidden in the wood.)*
3. **Ruts from the village's own handcarts?** ⭐ **Recommended: no — only the caravan's road gets the cart track's ruts.** The
   village's carts keep wearing ordinary paths, so the ruts mean *the road from away*. *(Or: every handcart route rutted too.)*
4. **How often, and with the boat.** ⭐ **Recommended: its own clock, every 2–3 years like the boat, spring to autumn, never on
   the map while a boat is** (whichever would come second waits a year), staying 10 days, driving in at a walking pace (about 11
   days across the valley). *(Or: the boat and the caravan share one clock — one trader every 2–3 years, so boats come about a
   third less often.)*
5. **The same road every time.** ⭐ **Recommended: it picks its edge on its first visit — the one nearest the hall — and keeps
   it**, so it is one road that deepens and is worth paving. *(Or: it picks the nearest edge afresh each visit, so a moved hall
   or a new bridge can send it a new way.)*
6. **If it stops coming.** ⭐ **Recommended: the road fades like any path** — kept fresh while the caravan comes every 2–3 years,
   grown back over in about eight years if it stops. *(Or: once made, a cart road never fades.)*

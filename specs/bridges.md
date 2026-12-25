# Spec: Bridges — wooden, then stone

**Decision:** D40 (2026-07-27: *"water is impassable until the village learns to bridge it — a technology, then a
building. Wood bridges first, stone upgrades later"*), D546 (Joe's calls, 2026-10-10), D547 (measured), D548 (built),
D549 (placed by drag, at any angle — Joe, after playing it), D1196–D1198 (the card's *Rebuild in stone* and the question
before it — Joe's Willowdale notes 3 and 4, §5.3a).
**Status:** ✅ **§4 item 9, a tile between a bridge and a home's yard, built (D1391), merged into `main` and pushed (`bb7dff1f`)**; ✅ **§4.2, the way on and off kept clear, built (D1312) and merged into `main` (D1315, `0e7a3493`), not played**; ✅ **built, played and merged (D546–D551)**; 🔨 **§5.3a, the card's *Rebuild in stone* and the question before it,
built on `slice/bridge-upgrade` (D1198), view only, not yet played or merged** — ✅ **played, merged into `main` and pushed at his word (D1199–D1200)** *(read "not yet played or merged" until D1220, Phase 6's gate)* — — sim and view; Joe played both the first placement (D548) and the
drag (D549: *"everything is good except let bridges be longer than 8 tiles. 12 max."*, D550). `BridgeTests` (16) green and red-checked — 25 mutants, 37 reds, no zeros (§11); the probe's `bridge:` line
red-checked (3 of 3). No golden moved. Slice 3 of
`seeded-map-generation.md §11`; the *"Slice 3 — bridges — is a separate spec"* that `pathfinding-and-water.md §10`
promised.

---

## 1. Why this exists

Joe, 2026-10-10: *"I want to add bridges to the game (basic/wooden -> stone) so villagers can cross water."*

Water has been impassable since D41, and the river has been **enforced scenery** ever since
(`pathfinding-and-water.md §12.3`): the founding chooses the biggest land mass, so nothing the village needs is
ever across it. D543 then put stone and iron across the whole valley, *"seams across the river kept — we'll
eventually add bridges"*. **Measured (§8.1): across the river lies 37–42 % of every valley's land, woods, rock and
iron, in every river course.** It is the largest piece of the map the player cannot use, and a bridge is the one
decision that opens it.

**Pillars.** D40 named four and they still hold: §2.5 *terrain dictates viability* (the river is a wall until you
answer it); §2.7 *the tech tree attaches to something you can point at* (a village learns to bridge, then learns
stone); §2.6 *desire paths get a genuine funnel* (every crossing runs through one deck); and placement (D38) whose
value the player can see before committing. §1.1: *"they live on the wrong side of the water"* stays a sentence the
game can say, and now *"…and the bridge is how they get home"* is one too.

---

## 2. Joe's calls (D546, 2026-10-10)

| # | Question | Joe's answer |
|---|---|---|
| 1 | What unlocks the wooden bridge? | **Village size** (SCALE — `tech-tree.md §9.6`'s own row) |
| 2 | What does stone give over wood? | **A quicker deck, and it lasts where wood wears** (same spans) — rebuilt in place |
| 3 | What unlocks stone? | **Crossings walked** over wooden bridges (DOING) |
| 4 | Can people cross while wood is rebuilt in stone? | **Yes — it stays open** |
| 5 | Wear needs building decay, which does not exist | **Bridges first, wear later** — with Phase 5's maintenance slice (✍️ specced D552, `building-condition.md §4.4`: a failing wooden deck's leg takes 150 %, a ruined deck closes, stone is a row that never wears) |
| 6 | When wear lands, an unrepaired wooden deck… | **Slows, then closes** — warned and drawn worn well ahead; never closes with anybody on it |

⚠️ Call 1 resolves a contradiction between two docs: `tech-tree.md` said SCALE and `buildings-plan.md` said *"by
knowledge"*. Both now say SCALE.

**Mine, stated so Joe can overrule:**
- **One tile wide.** D40's funnel: *every crossing runs through one tile*.
- ~~**Quarter turns only**~~ and ~~**the player clicks on the water; the sim stretches the deck bank to bank**~~ —
  ⛔ **overruled by Joe in play (D549)**: *"i hate it"*. See the table below and §4.

### 2.1 Joe's calls on placement (D549, 2026-10-10, after playing D548)

| # | Question | Joe's answer |
|---|---|---|
| 7 | How is a bridge placed? | **Press on the tile where it begins, drag to where it ends, release — a straight line in ANY direction** |
| 8 | Pressed or released back from the water's edge? | **Exactly as dragged** — both ends on dry land, priced per tile of its whole length |
| 9 | How long may it be? | ~~**8 tiles end to end**~~ → **12** (D550, after playing it: *"let bridges be longer than 8 tiles. 12 max."*) |
| 10 | Rebuilding a wooden bridge in stone? | **A plain click on it with the stone bridge in hand** — a drag draws a new stone one |

Settled without asking: the ends follow the Snap setting (tile centres, or free); R does nothing to a bridge; Esc or a
right-click lets go of a drag.

---

## 3. What a bridge is

> ⭐ **A deck over the water — not a new kind of ground, and not an obstacle.**

- **The tiles stay `Terrain.Water`.** The fishery still touches water, the valley still draws its river, the
  hash's terrain bytes do not move, and the generator's `StepsToWater` is untouched. Three things were possible
  (a terrain value, a building footprint, an overlay); only the overlay changes nothing it does not mean to.
  - A terrain value would re-bake the valley, move the terrain bytes and make every `== Terrain.Water` check in the
    sim a question about bridges.
  - A building footprint is closed to walkers since D383 (`Block`), and a bridge is the one structure whose whole
    point is to be walked across.
- **A finished bridge is a `Bridge`**, its own kind of standing thing, like a well (`World/Well.cs`): two ends (the
  **abutments**, land tiles on either bank), the water between them (the **deck**), a material (wood or stone), a
  name, the tick it was raised and how many crossings it has carried.
- **The deck index**: one byte per tile — what a step onto its deck costs, 0 where there is none — rebuilt from the
  bridges when the standing generation moves, never per tick (CLAUDE.md), **never hashed** (D335: it restates the
  bridges, it is not a second fact). ⭐ *As built:* **a deck change is a standing change** — finishing, rebuilding or
  pulling down a bridge calls `StandingChanged`, so the cost field forgets its routes and the wall-off sweep re-runs
  exactly as they do when a hut goes up. The `DeckGeneration` this line first proposed would have been a second
  counter every caller had to remember; the cost field asks `IObstacles.DeckOn` and nothing else.
- **Walkable = dry ground, or a deck.** One rule (`SimWorld.IsWalkable`), read by everything that asks *can a
  villager stand here?*. Everything that asks *what ground is this?* still sees water (§6).

### 3.1 Walking a deck

- A deck tile costs **`bridge_wood_tile_cost` 10** (grass) for wood and **`bridge_stone_tile_cost` 8** (packed
  ground) for stone, **fixed**. The deck takes **no path wear** and draws no trail: a bridge is already a road. ⭐ **Since D555 the wooden bridge itself wears** (`building-condition.md §4.4`): failing, its deck is walked at 150 % of the ticks (the route unchanged — the byte is already the dial's maximum); a ruin closes it, never with anybody on it and never when it is the only way somewhere; the builders mend it from the near bank for a quarter of its logs. Stone never wears.
  Both stay inside Dial's 1..10 (`TerrainCostField.Refill` throws otherwise).
- **Crossings**: a walker whose step goes from land onto a deck has crossed. Counted on the bridge (the card) and
  in the village's `BridgeCrossings` (the unlock, §5.2). Hashed once non-zero, so it is zero in every golden today.
- ⭐ **A leg across a deck runs end to end** (2026-11-07, D705 — Joe, after playing: *"when villagers cross a diagonal
  bridge, they clearly walk in a 'staircase' pattern"*). A slanted deck is a one-wide, edge-joined staircase of water
  tiles made walkable, and the leg planner (`BehaviorSystem.PlanLeg`, `gridless.md` slice 4) aims at route tiles'
  **centres**: the line from the walker to a deck tile's centre has a different slope from the bridge's own line, so it
  grazes the water beside the deck, `LineOfSight.Clear` refuses it, and the walk breaks into axis-aligned jogs — the
  staircase Joe saw. **The line between the bridge's two end *points* is the deck by construction** (`Bridge.TilesUnder`
  is `LineOfSight.TilesCrossed` of that very segment), so when the greedy string-pull stops on a bridge's tile having come
  onto it along the bridge, `AimAlongTheDeck` aims at those instead: standing exactly on one end, the leg runs to the
  other end exactly, where the route reaches its tile; otherwise it runs to the end the route passed last — the point,
  not its tile's centre — so the walker stands exactly on the end and plans again from there, where the first case
  applies. `Clear` is asked of the end-to-end segment anyway (a fence laid across an abutment would keep today's leg);
  a re-plan from mid-deck fits neither case and keeps today's behaviour. Clock B and `WalkedOver` read the leg's route
  index unchanged, the deck still takes no wear, and `CrossedOnto` still fires once at the step from land onto the
  deck. ⚠️ `Bridge.Near`/`Far` are the raw drag points — tile centres under Snap, anything under free placement — which
  is why the leg aims at the *points*: the centres of the end tiles lie on a different line (the off-centre guard, §11).
- ⭐ **A deck is boarded and left only at its two ends** (2026-11-22, D858 — Joe, playing Millbrook: *"villagers "Stairstep"
  across the diagonal wooden bridge."*). D705's aim fires only for a route that passes an end, and the routing let a walker
  step onto any deck tile from any land tile beside it: where a bank runs alongside a slanted deck (his wooden bridge 1),
  walkers boarded and left mid-span, passed neither end, and every leg went tile centre to tile centre — 38 of 44 crossings
  on a copy of his save, up to 0.7 of a tile off the deck (the art lane's diagnosis, `ZzBridgeWalk`, confirmed). **The rule
  is walls**, derived with the deck index (`SimWorld.DeckWallsOn`, read into `WallsOn`): every edge between a water deck tile
  and a tile its bridge does not hold is walled on both sides, so the routing, the leg (`LineOfSight`) and every step's wall
  guard read it as they read a fence — no new reader, the way a door is walls on a building's other edges (D623). A bridge
  begins and ends on dry land, so its end tiles are its own and the bank meets it there and nowhere else. **After, same save,
  same 1,500 ticks:** 44 crossings, every one NEAR→FAR in one leg on the deck (the three flagged are builders at the near
  end tile, not crossings). ⚠️ What it costs: a walker beside a mid-span deck walks to the end to board — a tile or two on
  his bridge 1. ⚠️ Dry tiles a bridge holds mid-span (an island) are not walled, so it may be boarded there too.
  *(⚠️ "the bank meets it there and nowhere else" holds only for a bridge whose end tiles touch the water — D1009 below.)*
- ⭐ **A bridge dragged past its banks lands where its line leaves the bank** (2026-11-30, D1009 — Joe, playing Ashbourne:
  *"villagers still definitely staircase walk on the bridge"*). His stone bridge's two points lie two tiles inland of the
  water at each end, so the bridge holds dry tiles between each end and the river; the walls (D858) are on water tiles only,
  so walkers came onto those dry tiles from beside them, passed neither end point, and D705's aim never fired — **every one
  of 529 crossings in 1,500 ticks of his quicksave went tile centre to tile centre**, up to 0.9 of a tile off the line
  (`ZzBridgeWalk` on copies of his four saves; the bridge being stone, rebuilt over wood, was not the cause). **The rule:
  the ends D705 aims at are the bridge's LANDINGS** (`SimWorld.LandingsOf`): the end point itself where the end tile meets
  the water, otherwise the middle of the line's chord through the last dry tile before the water — on the line, inside that
  tile, derived per leg, never stored. On such a bridge every leg reaching its water is aimed, clear or not (a straight line
  to a deck tile's centre can be clear and still half a tile off the drawn deck); a walker standing in a landing's tile
  steps to its point first; one re-planning over the water walks to the landing the route reaches next. **A bridge whose
  ends meet the water is walked exactly as D705 and D858 left it.** **After, his four saves, 1,500 ticks each:** 1,381
  crossings over the water, **0 staircased after the first 8 ticks** (5 in them — legs already in flight in the save,
  planned by the old rule).

---

## 4. Placing one — press, drag, release (Joe, D549)

> ⛔ **REWRITTEN BY D549.** The first build clicked on the water, stretched the deck bank to bank along a facing and
> turned it by quarters with R. Joe played it: *"the bridge works as expected, but i want to change how it is placed.
> presently it is a straight line and only 'R' changes the orientation. i hate it. user should click and hold on one
> tile where they want the bridge to begin - then drag where they want the bridge to end, and release. it should
> work as a straight line in ANY direction, wherever the ending is placed."*

**`SimWorld.BridgeLineFrom(kind, Point from, Point to)` is the one rule**, read by `CanBridge` (the ghost's verdict
while dragging), `MarkBridge` (the release) and the probe, so the ghost can never show a bridge the sim would not build.
The two points are where the press and the release land, snapped to tile centres or free as the Snap setting says.

1. **A click — press and release on one tile** — is not a bridge. With the stone bridge in hand over a standing wooden
   one, it **rebuilds that bridge in stone**, same line (Joe, D549 call 3). Otherwise: *"Press on one bank and drag to
   the other."*
2. **Both ends on dry land**: *"A bridge begins and ends on dry land."*
3. **Water somewhere under the line**: *"A bridge has to cross water — drag from one bank to the other."*
4. **At most `bridge_max_length_tiles` 12 end to end** (Joe: 8 in D549, **12 in D550** after playing it): *"That is N
   tiles end to end — a bridge can be 12 at most."* Every valley has a square-across crossing of 4 water tiles or fewer
   (D547), a bridge of 5 at most, and an angle only adds choices — so the cap is how far a bridge may run, never whether
   a valley can be crossed.
5. **Nothing under the line** — not a building, a yard, the lane in front of a gate, or another bridge or bridge site
   — each said with its name (*"It would run through the Ashfords' yard."*). Land under the middle is otherwise
   allowed: it is walkable already. Trees and rock refuse nothing; a bridge never asks for clearing.
6. **The near end is the one the village walks to more cheaply**, whichever way it was dragged, and the far end need not
   be reachable at all; neither reachable is *"There is no route to there from the village."*
7. Nothing else may be built or sited on a bridge's ground while it stands or is planned (`SomethingStandsAt` answers
   true there, and `CanBuildAt` says *"A bridge lands there — it would close the crossing."*). ⚠️ Painting is not
   refused: a field, a forest or a quarry face is still walkable ground, so it cannot close the crossing.
8. **Nor against a wall** (D1312): an end whose only ways off are built across is refused — *"Nobody can step off its end — the
   Green house is in the way."* One open side is a way off.

9. **Nor against a home's yard** (D1391): a yard on any of the eight tiles round any tile under the line is refused — *"It would run
   against the Ashfords' yard — leave a tile of open ground between them."* The deck is up to 0.84 of a tile wide and lies wherever it was
   dragged, so beside a fence it reached over it. A click (a wooden bridge set in stone) is not asked, nor is a bridge going up.

**Any angle, because the tiles are the line's** (D549): a bridge covers `LineOfSight.TilesCrossed` of its segment — the
exact grid walk that at a grid corner lists *both* tiles beside it — so its tiles always join edge to edge and the
4-connected cost field walks a deck at 23° as well as at 0°. That was D412's trap, and the reason for the quarter turns
it replaces. The deck is the water among those tiles; `LineOfSight.Clear` asks about the same tiles, so villagers walk a
deck at an angle in a straight line.

**Priced per tile of length**, end to end and rounded up (Joe, D549 call 1: *exactly as dragged*), so a long land
approach costs more and the narrows are still worth looking for. `Bridge.LengthOf` is exact in integers (D2).

| | per tile of length | a bridge 5 tiles long | compare |
|---|---|---|---|
| wooden bridge | **8 logs, 10 ticks** | 40 logs, 50 ticks | a hut: 25 logs + 9 stone, 40 ticks |
| stone bridge | **12 stone + 4 logs, 15 ticks** | 60 stone + 20 logs, 75 ticks | a smithy: 25 logs + 36 stone, 40 ticks |

*(Starting numbers, written down so they can be argued with; nothing in the survival floor depends on them.)*

### 4.2 The way on and off is kept clear (D1312)

Joe, playing Elderwood: *"how can we prevent houses from being built in front of bridges like in the screenshot? (the bridge was
there first)"*. Item 7 kept only the bridge's own tiles. His stone bridge 1 lands on a spit three tiles wide, the chooser put the
Greens' house on the one tile its end led onto, and **nobody had crossed it since it was set in stone** (0 crossings to bridge 2's
6,491; homes on that bank stood 50 to 57 tiles from their work). Pulled down on a copy of his save, the bridge carried 104 in the
next year.

- **The ground:** three tiles wide — the bridge's line and one each side — from the end tile's own row to **`bridge_approach_tiles`
  (2)** beyond it, at both ends and at any angle, on dry land. Kept for a bridge standing, fallen in or only marked out.
- **Who keeps off it:** a house and its fence (the chooser refuses the house's tiles and clips the yard, `TilesClippedOff` and
  `FencedTilesFor` agreeing); the player's own placing and moving — *"That is the way onto stone bridge 1 — it would stand in front
  of it."* — as a doorstep and the lane at a gate already refuse him; and a pasture's fence.
- **A yard keeps a tile off its sides too** (D1391, `ABridgeKeepsYardsOff`): a home's house and yard are laid on none of the eight round any
  tile a bridge lies on, standing or marked out, whatever the dial. Homes only: a fishery, a well or a pasture may lie beside a deck.
- **What stays as it was:** it is open ground. People walk it, and it may be painted, paved, planted and felled.
- **A building already standing there is left**, and the bridge's card says it in red while an end is shut by it (`WhatShuts`):
  *"Nobody can step off its end — the Green house is in the way."* *Move* or *Remove* the building and it opens.
- **Derived, never hashed:** one flag a tile, laid with the deck index when something is built or pulled down, never per tick.

*Passed over, each Joe's to overrule:* **pulling down or moving a house that already stands there by itself** (a family's home goes
only at the player's word); **letting the player build there with a warning** (the refusal is the doorstep's, and a village that will
not build there itself should not be handed the same trap); **a wider or deeper square** (a fence line one tile further out still
leaves a lane to turn in; the dial is one number); **keeping a path open all the way to the village** (the chooser already prices a
house that bends the daily walks, and this is about the bridge's mouth).

---

## 5. Building, unlocking and rebuilding

### 5.1 The site

A bridge is raised by builders from the builder's hut like anything else (D108, D110). **The site stands on the
near abutment** — a one-tile site on dry ground, where builders deliver and work — and carries the planned span
(`ConstructionSite.BridgeTo`). ⛔ **Nobody stands on the water to build it**, and the deck opens only when the bridge
is finished: a crossing half-built is a crossing not yet there. The site reserves its far abutment and deck (§4.7).
- ⭐ *As built:* **a bridge's site is not an obstacle** (`StandingShapes` and `SomethingOverlaps` skip it). Every other
  site closes its tiles (D383); this one stands on the bank it is built from, and closing it would close the crossing
  while a wooden deck is rebuilt in stone — the exact thing Joe's call 4 forbids.
- ⭐ *As built:* **a bridge's site never waits on clearing** (`FirstTileStandingUnder`): trees and rock are walkable, so
  nobody is ever asked to clear an abutment, and a wooded bank would otherwise hold its builders for ever.

### 5.2 Unlocks

Both are latched, saved, and hashed only once they are set, so no golden moves until a village earns them.

- **The wooden bridge: the village has held `bridge_unlock_population` 10 people.** ⭐ *As built, not a latch:*
  `SimWorld.MostEverAlive` is **derived from the villagers' own arrivals and deaths** (a founder from the first tick,
  everybody else from birth), so it is neither saved nor hashed and a village that shrinks back cannot forget — the
  history it is read from is already state. Recomputed only when somebody is added. A stop (*"The village learned to
  bridge water"*), `WhyNotYet` while locked (*"Nobody here has bridged water yet — the village has held N people, and
  learns it once it has held 10."*). Tech node `bridging` (SCALE).
  - ⭐ **When a band's arrival is what teaches it, the nomads' moment says it and the bridge raises none (D576).**
    Joe played it and got two stops at once — the bridge's and the nomads'. The number stays **10** (he asked for 15;
    measured first, §8.2a, 15 would not have parted them and would have put the bridge off a decade or more). `Settle`
    returns `LearnedToBridgeJustNow` and `Knock` adds a second paragraph to its body, marked with the bridge
    (D577, Joe: *"break it into 2 paragraphs … a bridge icon and a nomad icon"*) and crediting the bridge to the
    band: *"On the long road here they learned to lay timber across running water. The village can build wooden
    bridges now, and the far bank is within reach."* A birth that teaches it still raises *"The village learned to
    bridge water"*, now marked with the bridge too. Moments are not hashed: no golden moved.
  - ⚠️ **Its stop is `RaiseMoment`, not `LearnedByDoing`**: it is learned by the village's size, not by anybody's
    hands, so it does not introduce the tech-tree map — the library's and the town hall's rule (D440). Through
    `LearnedByDoing` it set the hashed `ShownTheTechTree` in every village that reached ten first and **moved four
    goldens for a popup**; with it switched off they were byte-identical, which is how the cause was proven.
- **The stone bridge: `stone_bridge_unlock_crossings` 1000 crossings walked over the bridges** (§8.3; 150 until
  2026-11-07 — Joe's call after playing, his village at 1,511 crossings: about forty years of one bridge). Tech node
  `stone-arch` (DOING, `LearnedByDoing` — it *is* learned with the feet), hangs from `bridging`. *"Feet have crossed
  the village's bridges N times, and somebody has worked out how to set a span in stone."* A crossing is a step from
  land onto a deck (`BehaviorSystem.Travel`), so one walk across is one crossing however long the span.

### 5.3 Rebuilding in stone

- **Stone is a second row** (`BuildingKind.StoneBridge`), not a mechanism: the house ladder's shape (`Building.cs`,
  *"three rows … and no new mechanism"*) and Phase 7's (*rows, not enums*).
- It may be dragged fresh like a wooden one, or **clicked on a standing wooden bridge** (D549), which raises a site
  carrying `RebuildsBridge` (the relocation's shape, `MovingFrom`). **The wooden deck carries traffic until the stone one
  is finished** (Joe, call 4); then the deck's byte flips to stone and the routes re-price. The wood is not
  refunded — it is what the stone was set on.
- **And it takes a stone name** (Joe, 2026-11-07, after playing: a bridge set in stone still titled *"wooden bridge 1"*):
  `RaiseTheBridge`'s rebuild branch gives it the next name off the stone row's counter (`NameFor`), the same way a
  fresh stone bridge is named — *not* a word swapped in the old name, because a stone bridge dragged fresh elsewhere may
  already be *"stone bridge 1"* and bridges cannot be renamed, so the counter is what keeps the names apart. Said in the
  log: *"Wooden bridge 1 is set in stone now and is stone bridge 1 from here — the wooden bridge carried the village
  across while it was rebuilt, and the crossing is quicker for it."* The site keeps *"wooden bridge 1, in stone"* while it
  is built. `_buildingsNamed` is saved and not hashed, the name a string the save already carries: no golden, no format.

### 5.3a The card's *Rebuild in stone*, and the question before it (Joe, 2026-12-12; D1196–D1198)

> Joe, in his Willowdale notes: *"wooden bridge should have an 'upgrade to stone' button once stone bridge becomes available
> presently when the player clicks on stone bridge and then clicks on an existing wooden bridge, it begins the upgrade
> process - add an 'are you sure yo uwant to upgrade' window/prompt that the player has to accept"*. His four calls, all as
> recommended (D1197, *"All as recommended"*, then *"Yes, build it"* typed in the slice's session after they were said
> back):

1. **The button says *Rebuild in stone*** — not *Upgrade to stone*: the game never says *upgrade* on screen; it says a house
   is *rebuilt as a stone cottage* and a bridge is *set in stone* (D704's progress line, the log's *"is set in stone now"*).
2. **No cost on the button.** The card is 268 wide and a 12-tile bridge's *48 logs, 144 stone* would clip as the sentence
   it replaces did; the cost is the button's tooltip and the question's first sentence.
3. **Only a rebuild asks.** A fresh stone bridge dragged over open water is a new build like a granary and is marked at
   once — a question every time would be the babysitting §1.2 refuses. A rebuild asks because what is carried to it is
   spent and the old timber is not kept.
4. **The button is not D723's click farm.** D723 refused a per-house *rebuild this one* because a village has dozens of
   houses and the village-wide *Build homes as* already does it; a village has a few bridges, the rebuild was already one
   deliberate click (D549 call 3), and the button is a second way to the same click — easier to find than *hold the Stone
   bridge and click the bridge*.

**What it is, as built (view only; no sim, data or test file changes, no golden, no save format):**
- **The card** (`Main.Cards.ShowBridge`): on a wooden bridge, once stone is learned and no rebuild is queued, the card's
  one button (the hall's *View records*, the post's window — D397, D597) reads ***Rebuild in stone*** where the clipped
  *"It can be rebuilt in stone where it stands, and stays open while it is."* sat in the caption. It is offered only when
  the sim would mark the click (`CanBridge(StoneBridge, near, near)`), else the caption carries the sim's reason. The
  writer offers it and a settle step shows it only on a change (D947 and D1124: a button hidden and shown each refresh
  loses its click); its tooltip — *"28 logs and 84 stone, and about 27 days of one builder's work — it stays open
  meanwhile. You are asked before anything is marked."* — rides the same way (`Card.RecordsTip`).
- **The question** (`VillageMap.BridgeRebuild.cs`): Move's box (D947, `Main.MoveQuestion.cs`), beside the bridge's middle,
  the game running under it — ***Rebuild wooden bridge 2 in stone?*** / *"28 logs and 84 stone, and about 27 days of one
  builder's work. It stays open while they work; the old timber isn't kept."* / **Rebuild it** · **Not now**. The figures
  are `BridgeRecipe`'s for the bridge's length, never typed; the days round up at one tick of work a builder a tick (a
  builder with a hammer is a third quicker, D617 — so *about*). The sim's warning, if any (no builders), is a line under it.
- **Both ways in ask:** the card's button, and the Stone bridge clicked on a wooden bridge (`VillageMap.ReleaseABridgeAt`,
  which marked at once until now). **Enter** is *Rebuild it*; **Esc, a right-click or a click on the map** is *Not now*
  — the Stone bridge, if that is how it was asked, stays in hand (Move's *Not here*). Esc closes the question before a
  tool or *What's here*, because the card's way in has nothing in hand. Picking up any tool closes it. The card's button lets go of the keyboard before it asks, so Enter answers only the question; the box opens over every window (both seen in the window, D1198).
- **The answer is judged again:** *Rebuild it* calls `MarkBridge`, the one door, so a bridge rebuilt or pulled down under
  the question is refused in words and nothing is marked.

### 5.4 Pulling one down

Instant, like a well, with the usual share of materials back — but **refused in words** when:
- somebody is on the deck: *"Somebody is on the bridge."*
- it would cut off a standing building or home from the village (the wall-off sweep, `WhatThisWouldWallOff`'s
  question asked with the deck removed): *"Pulling it down would cut off the Ashfords' house across the water."*

---

## 6. What changes meaning — every water and passability check, classified

| Where | Asks | Becomes |
|---|---|---|
| `TerrainCostField.Scratch.Block` | can a villager stand here? | **walkable** (deck reads true) |
| `TerrainCostField.Build` (static, no obstacles) | — | unchanged: the pure field, no world |
| `LineOfSight.Clear` / `ClearOfWalls` | can a straight leg cross here? | **walkable** |
| `SweepTheFreeGround`, `TheFreeGroundAfter` (wall-off) | is this ground the village can walk? | **walkable** |
| `GateOpensAt` (lane in front of a gate) | can the lane be walked? | **walkable** |
| `CanBuildAt` anchor / covered tiles in water | can a building stand here? | unchanged (a deck is water) |
| residential and work-ground paint | can this be painted? | unchanged, and an abutment refuses too |
| starter zone, candidate searches, `Household` siting | can a house stand here? | unchanged, and an abutment refuses too |
| fishery `MustTouch` | is water beside it? | unchanged — a fishery may stand by a bridge |
| `SetTerrain`'s `routeAffecting` | did passability change? | unchanged (terrain under a deck is never edited) |
| `MapGenerator` (founding, woodland, components) | the generated valley | unchanged — no bridges at generation |

---

## 7. Saved, hashed, drawn, told

- **Save**: `"bridges"` (each bridge's two end points, material, name, raised-at, crossings) and `"bridge_crossings"`.
  A site's far end rides on its `ConstructionSite`. **`SaveGame.Format` 2 → 3 (D548) → 4 (D549**, when the ends became
  points — a save from the branch's first build is refused rather than misread). No migrations before v1. The deck index
  is rebuilt on load.
- **Hash**: the bridges sparsely (none → today's hash), their ends as `Fixed` raw bits; the crossings once set.
- **The view** (D549): with a bridge in hand a mark shows where it would begin; **press on a bank, drag, release** — the
  ghost is the line from the press to the cursor, coloured by the sim's verdict, and its sentence is the sim's reason.
  R, Shift+R and the middle-drag do nothing to a bridge. A deck is drawn over the baked river along its line — planks
  for wood, joints for stone — and a site as the planned line filling from its builders' end.
  The button sits on the Works shelf, hidden until learned, lit gold when it is. A bridge card: material, span, the
  crossings this year and in all, and on wood *"The village learns stone after N crossings (k so far)."* The river's
  ground sentence loses *"Nobody can cross it"*. A probe line `bridge:`.
- **The card while a rebuild is queued** (2026-11-07, D704 — Joe, after playing: *"review what the 'upgrade queued'
  look/feel is for a building's card and model — there should be note of the transition and its progress"*): the
  wooden bridge's card went on saying *"It can be rebuilt in stone where it stands"* while its stone site already stood
  at the near bank; the site's own card (clicked at the bank) and the map's band along the span knew, the bridge's card
  did not. Now, with a rebuild site at its near end (`BridgeSiteAt`, `RebuildsBridge`), the card's status carries one more
  sentence in words — *"Being set in stone — 2nd in the queue, 12 of 36 logs and 0 of 12 stone delivered, 31 % done."*
  (`Main.Cards.BridgeRebuildSentence`: `QueuePositionOf`, each material's `Delivered` of its amount, and **the same
  fraction the map's band fills by**, delivered plus work over materials plus work, so card and band agree) — and the
  caption under the picture reads *"being set in stone — 31 % done"* with the whole sentence as its tooltip. ⚠️ The
  sentence rides on the status line because it wraps; the caption is one clipped line of about forty-five characters.
  View only; a third `WriteBridgeCard` pose in the `cards:` probe (the longest such line: a queue in the teens, two
  materials in the thousands) inside the width. No sim change, no golden.

---

## 8. Measured (D547)

### 8.1 What lies across the river — `tools/harness/ZzBridges.cs`, `Valley`, 100 valleys × 4 courses, shipped config

The founding's land is a flood fill from the founding site; "across" is every other land tile.

| course | land across (median, p10–p90) | woods across | rock across | iron across | narrowest crossing | crossings ≤ 4 / ≤ 6 (median) |
|---|---|---|---|---|---|---|
| we | 37 % (22–48) | 36 % | 34 % | 35 % | 3 | 122 / 126 |
| ns | 37 % (27–48) | 38 % | 29 % | 31 % | 3 | 82 / 84 |
| nwse | 42 % (30–49) | 41 % | 42 % | 39 % | 2 | 69 / 119 |
| swne | 42 % (30–49) | 40 % | 39 % | 41 % | 2 | 72 / 120 |

- **Every valley of the 400 has a crossing of 4 or fewer.** A straight river is 3–4 tiles across (`river_width_tiles`
  3 + a wander of 0–1); a diagonal one crossed square-on is 2–6. The longest straight runs (up to 46) are runs
  *along* the river, which the cap of 6 refuses.

### 8.2 When a village holds 10 — `ZzBridges.Growth` and Joe's own saves

| | first year at 10 people | at 12 | at 15 |
|---|---|---|---|
| Joe's saves (three played villages, 22–59 years) | **11, 12, 11** | 27, 27, — | 31, 33, — |
| harness `every` (13 valleys, unattended) | 9–14 (10 of 13) | 20–26 | 28–33 |
| harness `shipped` (30 valleys, unattended) | 8–13 (5 of 30) | 24–27 | 29–31 |

- **10 lands at Year 11–12 in play**, the D546 target window (years 8–12). 12 would be Year 27: the second
  generation's children, a long wait. ⚠️ A harness is not a player (D447); Joe's saves are the number, the harness
  the floor under it.

### 8.2a With nomads on — `ZzBridgeKnock`, the same 43 villages, fifty years (D576)

The first year each village held N people, and whether that tick was a knock (a band's arrival carried it over):

| | reached 10 | on a knock | reached 15 | on a knock | first year at 15 |
|---|---|---|---|---|---|
| `shipped` (30, unattended) | 25 | **24** | 16 | **16** | 17–45, median ~25 |
| `every` (13) | 11 | 6 | 11 | **11** | 13–23 |

- **A band adds about four people in one tick, so whatever the number, a band is what crosses it** — 27 of 27 at 15.
  Raising the number moves the double stop later; it does not part it. Hence one stop (§5.2), not a bigger number.
- 14 of 30 shipped valleys never hold 15 in fifty years. ⚠️ Unattended, and a harness is not a player (D447) — Joe's
  pre-nomad saves held 15 at Years 31–33 (§8.2).

### 8.3 Crossings a year — `ZzBridges.Crossings`, 43 villages (30 shipped, 13 `every`), Years 5–35

A played opening, a wooden bridge raised free at Year 5 at the crossing nearest the founding, a forager's hut marked on
the far bank, and an 8×8 patch beyond it painted for homes.

- **Median 23 crossings a year** (the quiet villages 12, the busy 60); 36 of 43 crossed at all (the rest never staffed
  the hut — a village of four).
- ⚠️ **Without the hut, every village crossed zero times in thirty years**: the unattended chooser never sites a home
  across while near-side paint is left. A bridge nothing needs is an idle bridge, not a measurement.
- **`stone_bridge_unlock_crossings` = 150** *(as measured)*: about six to seven years of one bridge in real use (2–3 for a busy one,
  about 12 for a quiet one). The placeholder it replaced, 2,000, would have been ninety years.
  - ⚠️ **1000 since 2026-11-07, Joe's call after playing** (his village stood at 1,511 crossings with the stone bridge long
    learned): about forty years of one bridge at the median, a generation or two of feet — 17 for a busy one, about
    eighty for a quiet one. The measurement above stands; the number it set was his to move.

---

## 9. Edge cases and failure modes

- **Somebody on undecked water** — the regression the whole of D41 exists to prevent. Asserted every tick in a long
  run with a bridge built and pulled down.
- **A route through a site** — a half-built bridge must not route anybody, and a builder must not step onto water.
- **A deck pulled down under a walker** — refused (§5.4).
- **A village stranded by its own demolition** — refused (§5.4).
- **A house sited on an abutment** — closes the crossing it stands on. Refused (§4.7).
- **A house sited in front of one** — closes it as surely. Refused, its yard too (§4.2, D1312).
- **Stale routes** — the deck changes only through `DeckGeneration`, the way a wall does; no caller has to remember
  to forget.
- **Determinism** — the index is derived from the hashed bridges in a stated order; the crossings counter moves on
  the sim tick only.
- **The suite's clock** — a deck change drops every flow field, but only when a bridge is finished, rebuilt or
  pulled down: a few times a run, not a tick.

---

## 10. Testing (TDD; every guard red-checked and its reds counted, D326)

`BridgeTests`, posed on a shipped valley with the river crossing it:
1. **Nothing changes without a bridge** — costs across the valley byte for byte as today (the anti-vacuity twin).
2. A finished wooden bridge makes the far bank reachable, and the cost across falls from unreachable to the walk.
3. Nobody ever stands on undecked water — every tick of a run in which a bridge is built, walked and pulled down.
4. The drag's rule (D549): a line at any angle is edge-joined, through an exact corner too; lengths round up exactly;
   an end on water, no water crossed, over the cap and a click on bare ground are each refused in words; dragged
   either way the near end is the village's; a building or another bridge under the line is refused.
5. A site routes nobody across, and its builders work from the bank.
6. Other buildings and homes refuse an abutment.
7. The unlock latches at 10 and stays latched when the village shrinks; `WhyNotYet` says so before.
8. Crossings are counted; stone unlocks at its number.
9. A click with stone on a wooden bridge rebuilds it, open throughout, and the crossing then costs less; a stone drag
   elsewhere is a new bridge. One walk across a bridge at an angle is one crossing, walked straight along it.
10. Demolition is refused with a walker on the deck, and when it would strand a home.
11. Save → load → hash == live, and a year on matches a village that never stopped.
12. *(§5.3a, the probe's `bridge upgrade:`, view only)* a wooden bridge's card, with stone learned, offers *Rebuild in stone*
    and holds it still over six refreshes, its tooltip the recipe's figures for its length; one press asks and marks
    nothing; *Not now* and a click on the map mark nothing; *Rebuild it* marks the rebuild and the button goes; the Stone
    bridge clicked on the bridge asks too, a step back keeps the tool, and the yes marks it; a fresh stone bridge dragged
    over open water is marked without asking.

13. *(§4.2, `BridgeApproachTests`)* a far bank painted and filled with families puts no house and no yard in front of the bridge,
    square or slanted — with the dial at 0 as the twin, where somebody does; the ground is three by three at each end and given
    back with the bridge; the player's placing is refused by the bridge's name, a marked one's too; a yard stops short and is
    counted short; an end built across is said and not bridged to; a pasture is not fenced across it.
14. *(§4 item 9 and §4.2, `BridgeApproachTests`, D1391)* a yard on each tile round the line in turn refuses it, both kinds, both ways it is
    dragged, and one a tile further off does not; a bridge already against a yard is finished and set in stone; no house or yard is laid
    against one standing or marked out; the tile is given back with the bridge.

---

## 11. What has landed

- ✍️ This spec and its measurements (D546, D547).
- 🔨 **Built (D548), sim and view, on `slice/bridges`:** `BuildingKind.Bridge` 21 and `StoneBridge` 22 as rows
  (`spans_water`, `deck_tile_cost`, `rebuilds`); `World/Bridge.cs`; `Core/SimWorld.Bridges.cs` (the span rule, the deck
  index, the site, the rebuild, the pulling-down, the two unlocks, the crossings); the cost field, the leg planner and
  the wall-off sweeps read `IsWalkable`; the hash, the save (format 3) and the tech tree. The view: the button on the
  Works shelf, the ghost bank to bank, R a quarter, decks drawn over the river, a bridge site drawn along its span, a
  bridge card, the river's sentence, the demolish tool, and the probe's `bridge:` line.
- **Guards** — `BridgeTests` (16). Red-checked (D326): 15 mutants, 14 caught, **21 reds**:

  | mutant | reds |
  |---|---|
  | the cost field ignores decks | 7 |
  | a crossing counted on every deck step | 1 |
  | the route prices ignore decks (stone no quicker) | 1 |
  | a bridge's site is an obstacle | 2 |
  | a bridge's ends are not "something stands" | 1 |
  | `CanBuildAt` ignores a bridge's ends | 1 |
  | the walker-on-the-deck refusal gone | 1 |
  | the stranding refusal gone | 1 |
  | the peak is today's population, not history | 1 |
  | the size stop through `LearnedByDoing` | 1 |
  | a bridge's kind not hashed | 1 |
  | bridges not saved | 1 |
  | the deck wears | 1 |
  | a bridge's site waits on a wooded bank | 1 |
  | **the leg planner ignores decks** | **0** |

  ⚠️ **The zero, written down:** a deck is a straight one-wide line, so a pulled string along it and a walk tile by tile
  are the same walk — no guard can tell them apart, and none needs to. The rule stays so the routing and the leg read
  one rule (D404's lesson for walls).
- 🔨 **Re-placed by drag (D549)**, sim and view, on `slice/bridges`: `Bridge` holds two `Point`s and derives its tiles
  (`TilesUnder`) and length (`LengthOf`); `BridgeLineFrom` / `CanBridge` / `MarkBridge` replace the span rule;
  `ConstructionSite.BridgeTo` is a point; save format 4; `bridge_max_span_tiles` 6 → `bridge_max_length_tiles` 8; the
  view's press / drag / release (`VillageMap.PressABridgeAt` / `DragABridgeTo` / `ReleaseABridgeAt`), the ghost as the
  line, R inert for bridges. **Guards** — `BridgeTests` (16, rewritten around points; two angled poses). Red-checked:
  **25 mutants, all caught, 37 reds** — the fifteen above re-run (22 reds; **the zero is gone**: on an angled deck a
  tile-by-tile walk strays off the line and `OneWalkAcrossIsOneStraightCrossing…` sees it) and ten new:

  | mutant (D549) | reds |
  |---|---|
  | the line's tiles joined at corners only | 1 |
  | length rounded down | 1 |
  | a click never rebuilds | 2 |
  | an end on water allowed | 1 |
  | no water needed | 1 |
  | no length cap | 1 |
  | nothing checked under the line | 1 |
  | the near end is always the press | 5 |
  | the deck laid on land too | 1 |
  | priced by water, not length | 1 |

  The probe's `bridge:` line, 3 of 3 (the drag does not follow the cursor; R turns a bridge; putting the tool down
  leaves a drag). ⚠️ **Its first form was vacuous twice over** and the probe itself showed it: at the founding the
  village has not learned bridges, so the ghost's verdict and the sim's were *both the lock sentence* — equal, and
  proving nothing about the drag. It now asks the drag's own rule of the sim (`BridgeLineFrom`) as well.
- ⚠️ **Not posed:** a span with neither end reachable (the shipped valley has one river, so every crossing has the
  village on one side). It is `CanBuildAt`'s shared first refusal, *"There is no route to there from the village."*
- **Found while building:** `CanBuildAt` let a well be marked on a bridge site's bank tile — the general placement path
  never asked about bridge ends (`NothingStandsOnABridgesEnd` caught it); and a bridge site on a wooded bank would have
  waited for ever on clearing nobody was asked to do (`ABridgeOnAWoodedBankIsNotHeldForClearing`).
- 🔨 **The rebuilt bridge's name (2026-11-07, D703 — Joe, after playing: a stone bridge still titled *"wooden bridge 1"*):**
  `RaiseTheBridge`'s rebuild branch takes the next name off the stone row's counter (§5.3). **Guards** —
  `AClickRebuildsInStoneOpenThroughoutAndQuicker` extended (the name and the log line) and
  `ARebuiltBridgeTakesTheNextStoneNameNotAWordSwap` (a fresh stone bridge first, then a wooden one rebuilt: the names
  differ). Red before the fix, 2 of 2. Red-checked: **2 mutants, 3 reds** — the assignment dropped **2**; a word swap
  (*wooden* → *stone* in the old name) **1**, the second fact only, which is why it exists. No golden moved.
- 🔨 **The card while a rebuild is queued (2026-11-07, D704; §7):** view only. The `cards:` probe's third `WriteBridgeCard`
  pose (the longest rebuild line) inside the width and on the status line. Red-checked: **2 mutants, 1 red, one zero
  written down** — the status drops the sentence **1** (*"a queued rebuild's progress is not on the bridge card's status
  line"*); the sentence put on the caption with `ClipText` off **0**: a label whose overrun is *trim with ellipsis* never
  demands its full width, so the card's minimum cannot see a caption overflow — the width check is kept for the title
  and the numbers it has always measured, and the status-line check is the one with teeth. The probe stays at 106
  `[widths]` lines, 70 ✅, 0 ⛔, bar 151, `done.`; no golden.
- 🔨 **The straight deck (2026-11-07, D705; §3.1):** `BehaviorSystem.AimAlongTheDeck`, asked where `PlanLeg`'s greedy
  loop breaks on a bridge's tile. **Guards** — `OneWalkAcrossIsOneStraightCrossingAndTheDeckTakesNoWear` tightened
  (slant 3, stray under 0.25 of a tile measured until the far tile, **exactly one leg from one of the bridge's points to
  the other**; the first form allowed 0.5 at slant 2 and was green with the staircase) and
  `ABridgeDraggedOffCentreIsWalkedAlongItsOwnLine` (both ends nudged 0.3 of a tile off their centres). **Red before the
  fix, 2 of 2**: 0 end-to-end legs on both, strays 0.411 and 0.602. After: 1 leg each, stray 0.000 on both (5 and 6
  ticks). Red-checked: **2 mutants, 3 reds, no zeros** — the end-point case skipped (a walk from mid-bank falls back to
  the staircase) **2**, strays 0.411 / 0.602 again; the end *tiles'* centres aimed at instead of the points **1**, the
  off-centre pose only (the line to the far tile's centre was clear, so the leg went there, 0 end-to-end legs, stray
  0.188), which is why that pose exists. `PhaseFiveGoldenTests`' bridge is slant 0 and its two hashes did not move; no
  golden moved.
- 🔨 **The card's *Rebuild in stone* and the question before it (2026-12-13, D1196–D1198; §5.3a):** view only, on `slice/bridge-upgrade`, not merged. The probe's `bridge upgrade:` line (§10 test 12). Red-checked: **17 mutants, 24 reds, no zeros** (each listed in D1198). Seen in a window on a copy of Joe's Willowdale, which found the box drawn under *What's here* and the card's button answering Enter a second time — both fixed and guarded. No sim, data or test file; no golden moved.

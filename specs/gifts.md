# Spec: The two gifts — the fountain and the Shining Rock — W12

> **Status: 📏📝 MEASURED AND SPECCED (D1113) ON `slice/w12-gifts` (claimed D1112, cut from `main` at `c482e15c`) — ⏸️ SIX CALLS
> JOE'S (§9), NOTHING BUILT.** Spec first (`METHODOLOGY.md §2`); the instrument is `tools/harness/ZzShiningRock.cs` (§4).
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

Nothing else has ever been said about either. **What earns the fountain, and whether it does anything but stand there and be come
home to, has never been decided** — those are §9's first calls.

## 1. Goal

Two buildings the village is **given**, not bought, in the shape every gift already has (the library, the town hall, the smithy,
the great library): something the village did is noticed, the game stops and says so, the materials are free, the player chooses
the spot, the builders still raise it, and there is exactly one.

- **The fountain** is the village's middle. Once it stands, **Home** (and the bar's *Centre* word) brings the view back to it rather
  than to the middle of the homes.
- **The Shining Rock** is a stone the miners strike while digging iron — a tribute, with a name on it (whoever struck it), that the
  village sets up somewhere and keeps. It does nothing. It is listed.

## 2. Pillars, and what would break them

- **§1.1 legible** — each gift says what earned it, in the moment and on its Lore node, with how far the village has got.
- **§1.4 people** — the Shining Rock is found by **a person**: the miner whose dig turned it up is named in the moment, on its card
  and in the record W13's collections will read. A monument with nobody's name on it is a spreadsheet's trophy.
- **§2.7 / `town-hall.md §5`** — ⛔ **the collections grant nothing**, and the Rock is the purest case: no seat, no store, no water,
  no contentment, no unlock. Nothing in the sim reads it but its own card and the record.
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
40–65, the Shining Rock at 500 iron around 45–65, the great library about 89.

## 5. The design — recommended, for his calls (§9)

### 5.1 The fountain

- **Earned by the village's size** (call 1): the first time the village has held `fountain_unlock_population` people at once
  (`MostEverAlive`, the bridge's and the cottage's reading). *"The village has grown into a town — {n} people — and it wants a
  middle. They have gathered stone for a fountain; put it wherever you like, and it will cost you nothing."* A stop, the gifts'
  moment.
- **Given in the gifts' shape** — the materials free, the work owed, the spot the player's, one ever (a singleton, refused with the
  town hall's sentence's kin). Demolished, it is not given again; moved, it is the same fountain.
- **It is a well** (call 2): a `DrawsWater` row, so households within reach fetch water there and a dry year's fields within its
  ring are watered, exactly as at a well; it wears and is mended as a well is. *It does what a fountain is for.*
- **Home recentres on it** (call 6): once it stands, **Home** and *Centre* centre the view on the fountain at the zoom the player
  has; before it stands, Home frames the homes as today. A moved fountain moves home with it.
- 2 × 2, stone and a little wood; its card says when it was raised.

### 5.2 The Shining Rock

- **Found by mining ore** (call 3): the first dig that takes the village's **iron ever dug — by hand and at the mine** — to
  `shining_rock_iron`. A new tally, `IronEverMined`, counts both (the hand count `IronEverDug` stays the smithy's); the latch
  `ShiningRockFound` is set where it crosses, and is what is hashed.
- **Struck by somebody**: the hand whose dig crossed it. *"Corin Wright, digging at the iron mine, struck a stone that is not iron —
  it shines like nothing in the valley. The village has dug {n} iron since it came here. They will set it up wherever you like,
  and it will cost you nothing."* Stops the game. The finder's id, the tick, and the count are kept (§5.3).
- **Placed by the player** (call 4), in the gifts' shape: free, a little work (raising a stone), one ever. 1 × 1.
- **Does nothing** — no row flag beyond `Monument`: no seat, store, shelf, water, warmth or contentment; nothing reads it but its
  card (*"The Shining Rock. Struck by Corin Wright at the iron mine, spring of year 64."*) and the record.
- **On Lore** (call 5): fogged until found — a node with no name, *"Something in the iron."*, then named once struck.

### 5.3 The record (for W13's collections)

Hashed and saved: `FountainLearnedTick`, `ShiningRockFoundTick`, `ShiningRockFinderId`, `ShiningRockFoundAtIron`; each gift's
raised tick is on its building. W13 lists them; W12 shows them on the two cards and in the village log.

### 5.4 What it must not do

- Neither gift is `Civic` (the town hall's flag) — the hall's gift would cover them and `Raising` would file them as the hall.
- The Rock moves no number the economy reads. The fountain moves only what any well would.
- No golden moves until a posed village earns a gift; the new tally is a statistic, unhashed, as `LogsEverFelled` beside the
  workshop's latch (D678).

## 6. Tests (TDD, each red-checked, D326) — as recommended; rewritten if a call changes

1. A posed village that reaches `fountain_unlock_population` alive at once learns the fountain, is owed it, and stops (one moment);
   one short of it does not.
2. The fountain owed: marked, its materials are free and the work is owed; a second is refused; the owed flag is spent by the first.
3. A raised fountain is a well: a household within reach fetches water there; a dry year waters the fields within its ring.
4. Every iron dug — a seam cleared by hand and a mine's dig — adds to `IronEverMined`; the hand count `IronEverDug` moves only for
   the hand (the smithy's gift unchanged).
5. The dig that takes `IronEverMined` to `shining_rock_iron` sets `ShiningRockFound`, names its digger in the moment and the
   record, and owes the Rock; the dig before it does not.
6. The Rock raised: nothing reads it — a posed village with the Rock and one without, stepped a year, hash alike but for the Rock
   itself (the anti-effect guard).
7. Neither gift is `Civic`; the town hall's gift covers neither; a hall owed and a fountain owed are two gifts.
8. Saves: every new field round-trips (`SaveLoadTests.EveryFieldIsSavedOrNamed` with them, D1059); an old save past 50 people
   learns the fountain on load; an old save's `IronEverMined` is seeded from what it can show (§5.5).
9. Lore: the fountain's node reads the most ever alive against the knob; the Rock's node is fogged until found, then named.
10. The determinism test, and the goldens: none moves (no golden village reaches 50 people or 500 iron) — proven by the grep.

## 7. Build order (one step a commit) — after his yes

1. The rows and the knobs (`BuildingKind.Fountain` 42, `ShiningRock` 43, appended — the modded tests' ids grepped first, D836),
   `Monument` on the row, the two knobs in `data/sim.config.json`; nothing learns them yet.
2. The fountain: the latch at the most ever alive, the gift, the moment, the well it is; tests 1–3, 7.
3. The Rock: `IronEverMined`, the latch at the dig, the finder, the gift, the monument; tests 4–6.
4. Saves and old saves; tests 8. Lore's two nodes; test 9.
5. The view: the two build buttons with their ★, the cards' sentences, Home and *Centre* to the fountain, stand-in drawings (§8);
   a probe line (`gifts:`).
6. The labelled save for Joe (§9), the docs, the four checks.

## 8. ⭐ What the art lane will draw (D774)

Stand-ins ship with the slice, drawn as the map already draws their kin (D1108's trap): the fountain as a well's stone ring at
2 × 2 with water in it, the Rock as a seam's grey stone with a pale highlight. The art lane's list:

| Piece | Where it shows | Note |
|---|---|---|
| **The fountain on the map** | 2 × 2, the village's middle | stone basin and water, a building of the well's family; the dry-year and worn states a well has |
| **The Shining Rock on the map** | 1 × 1 | a standing stone that catches the light; it must read as *not iron* beside a seam |
| **Two card pictures** | `ui/cards/fountain.png`, `ui/cards/shining-rock.png` | the build card's portrait |
| **Two build icons and their owed marks** | `ui/icons/buildings/fountain(-owed).png`, `shining-rock(-owed).png` | the Civic row's ★ |
| **Two moment pictures** | `ui/icons/moments/fountain.png`, `shining-rock.png` | the stop when each is given |
| **The Rock's fogged Lore card** | the tech map | only if call 5 keeps it hidden |

No villager state is new (the fountain's drawers are the well's).

## 9. ⏸️ Joe's calls — six, each with a recommendation

1. **What earns the fountain?** ⭐ **When the village first has 50 people alive at once** — *"the village has grown into a town and
   wants a middle"*. In his saves that is around years 40–65, beside the town hall. *Others: when the town hall is raised (two gifts
   arriving close together); or 40 people (around years 34–43).*
2. **Does the fountain give water?** ⭐ **Yes — it works as a well**: families near it fetch water there, and in a dry year it waters
   the fields around it as a well does. *Or: an ornament only, and Home is all it does.*
3. **How much ore finds the Shining Rock?** ⭐ **500 iron, counting what the mine digs as well as what is dug by hand** — around
   years 45–65 in his villages; raising the iron row in Stores brings it sooner. *Others: 400 (around years 30–40, close behind the
   first mine); 700 (past year 90 in most of his villages). Hand-dug iron alone would never reach it — digging by hand stops once a
   mine is sunk.*
4. **Where does the Rock go?** ⭐ **The player places it, like every gift** — free, a little work to raise it, anywhere. *Or: it
   stands by itself beside the mine or seam where it was struck, with no choice.*
5. **Does Lore show the Rock before it is found?** ⭐ **Hidden until found** — a fogged card, *"Something in the iron."*, named once
   struck: a tribute should be a surprise. *Or: shown like every other node, with its count.*
6. **Old saves.** ⭐ **Both are checked when a save opens**: a village already past 50 people is given the fountain at once; the
   iron count is taken from what the save can show (iron held, and four for every iron tool forged), and the Rock is struck at the
   next iron dug. *Or: old saves start the count at zero.*

**Not calls (the gifts' shape, unless he says otherwise):** materials free and the work owed, one of each ever, demolished not
given again, moved freely; Home frames the homes until the fountain stands; the Rock does nothing and moves no number.

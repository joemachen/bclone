# Spec: Paving — gravel and cobble over the paths the village wore (W9)

> **Status: ✅ BUILT (D1026, 2026-12-02), overnight while Joe slept; played and ⭐ MERGED INTO `main` at his word (D1027,
> *"merge for now, it looks okay. ill need to see it with art."*), pushed (D1028). 🎨 **The art lane's pictures built (A391) and ⭐ merged into `main` at his word (A392, *"Merge"*), ⬆️ pushed (A393)** (`paving-art.md §6`).** Joe's already: the look and the builders laying it (A337, `paving-art.md §4.1`), the unlocks (A336).
> **Every other call here was *assumed overnight, his to overrule*** (§6) — nothing in this spec is his word unless it
> quotes him. ✅ **At Phase 6's close he approved them all — *"all are approved"* (D1225).** The roads are painted (A391) and the two road cards and *Take up road* have their icons; with the watercolour
> tick off they draw as W9's flat squares and pegged string.
> **§11, roads in the Lore tree and cobbles a library keeps: 🔨 being built on `slice/lore-roads` (D1210)** — ✅ **built (D1211), merged into `main` at his word (D1212, `17a89135`) and pushed inside `232fffef` (D1213)** *(read "🔨 being built" until D1220, Phase 6's gate)* — Joe's *"Go with A"* and *"Yes, library keeps it"*; cobble now waits on the builder's technique *setting cobbles*, not on a living master alone.
> Neighbours: `desire-paths.md` (wear, the cost table this extends), `painted-paths.md`, `paving-art.md` (the pictures,
> its seams S1–S8 answered in §10), `systems-complete.md` (W9).

---

## 1. What this is

`DESIGN.md §2.6`: the village wears its paths in where it actually walks; **the player** upgrades the ones it proved it
walks — dirt → gravel → cobble — spending stone; a paved road **stops fading** (the fossil), and its discount is capped so
a road that no longer goes where people go is walked round, not obeyed. This is the player's half of desire paths. *Auto-pave*
(the village paving its own busiest lanes) stays a later policy (`systems-complete.md` W9).

**Pillars served:** legibility (a road says where the village goes, and the player can read why it is there — they paved
what the feet already showed them); meditative pace (paving is a small improvement, never a crisis); traceable over clever
(a road is one byte a tile, one cost in one field, laid by the same builders who raise everything else).

## 2. Joe's own words on it

- ✅ **The unlocks (A336):** *"gravel unlocked once a quarry exists"*; *"cobble once the village has a master builder"*.
- ✅ **Roads in Lore, and cobble kept (D1210, §11):** *"Go with A."* — two Lore nodes; and to *"Build A with cobble as a builder technique that a library can keep for good?"*, *"Yes, library keeps it."*
- ✅ **The look and the laying (A337, *"All as recommended"*):** gravel a fine pale grit; cobbles to the edge; a clean join;
  **a stretch being paved staked out with string and pegs and a heap of stone at its front, each tile turning to stone as
  it is laid**; an unused road that ages but never goes; **the builders lay it as a site its stone is hauled to**.
- ✅ **The fossil and the ageing (A336, *"yes, i love all of this"*):** a paved road stays; the capped discount means people
  wear new dirt beside it when it no longer goes where they go; an unused road ages, never goes.
- ✅ **For this slice:** *"proceed as planned. im going to sleep, so make some assumptions to power through and ill test in
  the morning."* — so every call below that is not in this list is **assumed overnight, his to overrule** (§6).

## 3. The rules, as built

1. **The paving brush.** On the Build bar's *Works* flyout, two cards: **gravel road** and **cobbled road**. Each picks up
   a brush (`VillageMap.MapTool.Paving`): drag along a path to **stake it out**; right-drag pulls stakes up. A drag over
   mixed ground skips what it cannot take, with one sentence for the stroke (the harvest brush's shape, D42/D92).
2. **What may be staked** (A4): a tile with a **worn or packed path** on it (wear class ≥ 1 — the class the routes
   price), on **open grass**, not a field's ground, with **nothing standing** and no bridge landing on it — or a tile
   already gravelled, for cobble over it. Never unworn grass: the player paves what the village proved matters.
3. **The unlocks (Joe's):** gravel while **a quarry stands** (read live off the workplaces — a quarry pulled down takes
   gravel with it, A2); cobble while **a master builder lives** (the `building` skill mastered by a living villager —
   knowledge in a person, §2.7; with none left, no new cobble is staked, and what is laid stays). **Since D1210 (§11)
   cobble waits on the technique *setting cobbles*** — worked out by a master builder of the village's own, kept while one
   lives, and for good once a library writes it down. Refused in words
   (`WhyNotYet`); the bar shows each card as the sim unlocks it, lit until the first stretch is staked.
4. **Stretches (A5).** Once a day (`PathWearSystem`, on the day's turn) the stakes no site has taken are gathered into
   **stretches of at most `paving_tiles_per_site` (8)** — from the first in map order, the stakes of its grade it touches,
   breadth-first in a fixed order of the eight neighbours — and each stretch becomes **one builders' site**: priced per
   tile from its road's row (`gravel_road_stone_per_tile` 2, `cobbled_road_stone_per_tile` 5 stone; 4 and 8 ticks of work
   a tile), standing on the stretch's middle tile (the one nearest its mean, integers only), named *"gravel road (being
   laid)"*. Its stone is **hauled to it like any site's** (A337); with no builder's hut, the village says it will never be
   laid.
5. **A stretch is no shape on the ground.** It does not stand, block, take a door, need clearing, or move the standing
   generation — its builders walk the very path it lies on.
6. **Laying.** Each tile turns to stone as **its share of the work is done** (`ConstructionSite.TilesWorked`, after each
   builder's tick of work) — the order the stretch was gathered in. A laid tile is no longer staked.
7. **Finished,** the stretch's every tile is laid, its site is retired, the routes are told **today** (not at the season's
   turn — the road opens when it is done), and the village says *"A stretch of gravel road is laid — N tiles the village
   will walk quicker from today, and that will not grow back."*
8. **What a laid tile is.** It costs **what it is made of** to cross — gravel 7, cobble 6, against packed earth 8 and grass
   10, on its slope as any tile (A3); **it never fades** — its wear goes on counting and fading beneath it (S6), and decides
   nothing about its price; **no wood creeps onto it**, nor onto a stake.
9. **The order (A6).** A stretch **trails every building in the queue** (ranked behind them by id, ahead only of a house's
   rebuild) — the village improving its streets waits on what it needs — **unless the player moves it up**, which works as
   for any site.
10. **Calling it off (A7).** Erasing a stake no site has taken simply pulls it up. Erasing one a site has taken **calls the
    whole stretch off**: its laid tiles stay laid; its unlaid stakes come up; what was delivered for the unlaid share
    (delivered × unlaid ÷ tiles) goes back to store.
11. **Taking a road up (S7, A8).** *Take up road*, on the Removal flyout once a road can be staked or one is laid: drag
    over a road and each tile **comes up at once**, `demolition_returns_percent` (50 %) of one tile's stone going back to the
    nearest store; the tile is the track its own wear says; the routes are told today.
12. **Building over a road (S8).** Nothing is marked over a laid road or a stake — *"A road is laid there — take it up
    first."* — and the village's own house siting is refused there too (the same check).

## 4. The data model

### 4.1 Two layers beside the wear (S1)

`PathWear` keeps, beside its `ushort` wear and its price class, two byte layers the size of the valley:

| Layer | Values | Meaning |
|---|---|---|
| `_paved` | 0 none, 1 gravel (`PathWear.Gravel`), 2 cobble (`PathWear.Cobble`) | what is laid |
| `_staked` | the grade, plus `0x80` (`Claimed`) once a site has taken it | what the player has asked for and is not yet laid |

⭐ **A layer of its own, not wear classes 3 and 4** (A1): the wear goes on counting under the stone (S6, the art lane's
ageing needs it), `PriceClassAt` stays the wear's alone, and nothing that reads wear today changes meaning.

**Derived and kept where they change, never counted per tick** (CLAUDE.md): `PavedTiles`, `StakedTiles`,
`UnclaimedStakes` (counted again on load), and `StakesGeneration` (a monotonic counter beside `Generation`, for the view's
picture). Laying moves `Generation`; staking moves `StakesGeneration`. **Neither is hashed** (D335).

**Handing to the routes.** A tile laid or lifted marks the layer dirty; `HandPavingToTheRoutes` moves `RoutesGeneration`
(the one counter `TravelCostField` rebuilds its entry costs on). A finished stretch and *Take up road* hand over at once;
a stretch called off part-laid hands over at the next season's turn, with the wear (`Decay`).

### 4.2 The cost (A3)

`TravelCostField.WearCostToEnter` asks the paved layer **first**: cobble → `path_cobble_tile_cost` (6), gravel →
`path_gravel_tile_cost` (7), otherwise the wear's class as before. Validated `1 ≤ cobble ≤ gravel ≤ packed`. ⭐ **The cap
§2.6 asks for:** a cobbled detour is slower than the straight walk over grass once it is 10/6 = 1.67× longer, and than a
packed straight walk at 8/6 = 1.33× — so a road cannot lock a bad route for long, and a village whose feet moved on wears a
new track beside it. **One shared field still** (§2.6): movement, catchment and routing all read it.

🐞 **The stride (D1029).** A walking tick strides base ⁄ cost: gravel 1.43, cobbles 1.67 — past the √2 the view drew a move as a jump at, so until D1029 every walking tick on a road was a hop and a freeze (Joe: *"all kinds of villagers jumping around on the hollowmere save"*). `SimWorld.LongestStride` is base ⁄ the cheapest ground (cobbles, or a cheaper deck); the view snaps past it and an eighth (`VillageMap.SnapLine`, 1.79). The sim is untouched.

### 4.3 The config (`data/sim.config.json`, all assumed overnight)

| Key | Value | |
|---|---|---|
| `path_gravel_tile_cost` | 7 | packed 8, grass 10 |
| `path_cobble_tile_cost` | 6 | |
| `gravel_road_stone_per_tile` | 2 | a cottage is 30 stone; a stone bridge 12 a tile |
| `gravel_road_work_ticks_per_tile` | 4 | a day a tile for one builder |
| `cobbled_road_stone_per_tile` | 5 | |
| `cobbled_road_work_ticks_per_tile` | 8 | |
| `paving_tiles_per_site` | 8 | a stretch's most tiles |

### 4.4 The rows

Two building rows, `gravel road` (id 40, `BuildingKind.GravelRoad`) and `cobbled road` (41), each with `"paves": 1` / `2`,
one stone material and its work ticks, a one-sentence description (*"Gravel laid over a worn path, so the village walks it
quicker and it never grows back."* / *"Cobbles set over a worn path, the quickest ground in the valley to walk."*). A row
that paves is priced per tile on its card (*"a tile"*, as a bridge), has no door, is never marked by `Mark`
(*"A road is staked out along a worn path with the paving brush — drag it over the path."*), and never burns.

### 4.5 The site

A stretch is a `Workplace` of `Kind = Builder`, `Capacity 0`, its `ConstructionSite` carrying `PavesTiles` (the stretch,
in laying order) and a recipe priced for it. `SimWorld.IsAPavingSite` excludes it from everything that asks for a shape
(`StandingShapes`, `SomethingOverlaps`, the door list, `FirstTileStandingUnder`). `EffectiveQueueRank` ranks it
`int.MaxValue / 4 + Id` unless the player has moved it.

### 4.6 Save and hash — no save bump, no new game

Optional keys, written only once there is anything: `paths.paved`, `paths.staked`, `paths.paving_dirty`; a site's
`paves` (its tiles). A save from before W9 opens with no roads. Hashed sparsely behind `PavingTag` (`0x9A7E_0001`) only
once something is laid or staked — index, grade, stake (claimed bit included) — so **no golden moves** and a village nobody
paved hashes as it did.

## 5. The view (`VillageMap.Paving.cs`, systems lane; stand-ins)

- **The brush:** `BeginPaving(road, ±1)`, `BeginTakingUpRoad()`; `PaveAround` strokes each tile once however many quarters
  the brush covers; the preview colours each tile by the sim's own `CanPaintPaving`. Sentences: *"Drag along a worn path to
  stake out gravel for the builders to lay — …"* and *"Drag over a road to take it up — some of its stone comes back to
  store — …"*.
- **The bar:** the two road cards (catalogue rows, so their painting, *new* mark and lock come with them) pick up the brush
  instead of a building; shown as the sim unlocks them (`EarnedYet`, `RefreshALearnedButton`); *Take up road* on Removal
  (a new `ToolMark.TakeUpRoad`).
- **The flat map's picture** (`DrawPaving`, one mesh built when `Generation` or `StakesGeneration` moves, never a frame):
  a laid tile a flat square, gravel warm grey, cobble cool grey with four darker setts; a stake a pale-ochre string square
  with a peg at each corner. *(The stand-in until A391.)* **With the watercolour on, the art lane's painted roads instead**
  (A391, `paving-art.md §6`): grit, cobbles, the clean join, the string and the heap, the ageing — and a stretch's site
  box is not drawn; its stakes and heap are its picture.
- **The trail network** reads a laid tile as **packed** (`CollectTheTrailsIfTheyMoved`), so the painted lanes run on through
  a road however its wear has faded (`paving-art.md` S1's "at least packed").
- ⭐ **What's here names the road (D1162, Joe's Willowdale note 2, *"what's here ignores gravel"*):** `SimWorld.SayTheRoad(tile)` —
  *"A gravel road — the quarry's chippings, laid and rolled: …"*, *"A cobbled road — set stone, …"*, *"Staked out for a gravel road
  — waiting for the builders."* (or *"the builders have it in hand"* once a builder has claimed it), and a stake over a laid road
  after the road's own sentence. A laid tile's trail lines are left off: the wear beneath still counts (S6), but the tile is its
  road. *(Until D1162 a gravel tile said "A packed trail", read from the wear alone.)*
- **Probe:** `paving brush:` (the art lane's own `paving:` will be its shader's) — gravel and cobble shown exactly as the sim
  unlocks them; each card lights the brush with its sentence; *Take up road* on Removal; a cobbled tile and a stake posed are
  drawn (the generations moved) and gone again when taken away.

## 6. The assumptions — every one *assumed overnight, his to overrule*

| # | The call | Assumed | Why |
|---|---|---|---|
| A1 | How a road is stored (S1) | A layer of its own beside the wear, not wear classes 3/4 | The wear keeps counting under the stone (S6, the ageing); nothing that reads the class changes meaning |
| A2 | Gravel's unlock when the quarry goes | Read live: no quarry standing, no **new** gravel; what is laid stays | Joe's words were *"once a quarry exists"*; a live read is no new state and opens at once on his old saves |
| A3 | The costs | Gravel 7, cobble 6 (packed 8, grass 10) | One step a grade, the cap §2.6 asks for (§4.2); measured, §7 |
| A4 | What may be staked | Any worn or packed path tile (class ≥ 1) on open grass, nothing standing, not a field | §2.6's thesis — pave what the feet showed you; `paving-art.md`'s mock paved packed only, but a worn lane is just as walked, and A72's look draws it at the packed width once paved |
| A5 | How a staked run becomes work | Gathered once a day into stretches of ≤ 8, one builders' site each, at its middle tile, priced per tile | A337's *"a site its stone is hauled to"*; eight keeps a site's heap near its work and a long road several crews' worth |
| A6 | Where a stretch goes in the queue | Behind every building, unless he moves it up | Streets wait on what the village needs (the rebuild's rule, D721) |
| A7 | Erasing a stretch being laid | Calls the whole stretch off; laid tiles stay; the unlaid share of what was delivered comes back | A site is called off whole everywhere else; the laid stone is in the ground |
| A8 | Taking a road up (S7) | Yes, by its own tool on Removal, instantly, half the stone back (`demolition_returns_percent`) | S7's recommendation (*"yes, never on its own"*); a builder's job for it would be a second kind of site for a rare act |
| A9 | Building over a road (S8) | Refused until it is taken up — the player's marks and the village's own house siting | S8's recommendation (*"lifted first"*) |
| A10 | When the routes see a road | The day the stretch is finished (and the day one is taken up); a stretch called off part-laid, at the season's turn | The road *"opens when done"* — the player sees the walk change for what they paid |
| A11 | The prices and the work | 2 stone and 4 ticks a gravel tile; 5 and 8 a cobble tile | Measured affordable on his villages (§7); a cottage is 30 stone |
| A12 | The bar | Two cards on *Works* (beside the bridges); *Take up road* on Removal | The builder's work on the land (D546's group) |
| A13 | Nobody builds | Staked anyway; the village says *"nobody in the village builds — put up a builder's hut, or it will never be laid"* | The player learns why; nothing silent |

## 7. Measured on his villages (`tools/harness/ZzPaving.cs`, copies with `cp -rp`)

**What his villages hold** (`ZZ_STATIC=1`, the newest save of each folder, lived-in — Year 2+, 5 people+; 51 open, 70 older
formats refused as the game refuses them): median Year 20, 15 people; worn path tiles median 27, packed 97 (8–406); the brush
would take a median **70** tiles (59 of them packed); **35 of 51 have a quarry standing** (gravel open), **24 a living master
builder** (cobble open), 18 both; stone held median 379. Gravelling every packed tile the brush takes would cost a median
118 stone (cobble 295) — **32 of the 35 quarry villages hold that already**; none of them is without a builder.

**Five years on from each save** (`ZZ_ARM`, the four arms on the same 51):

| Arm | Alive | Starved | Froze | Dead | Walking (share of living villager-ticks on a leg) |
|---|---|---|---|---|---|
| base — as built | 1,717 | 5 | 0 | 94 | 36.7 % |
| gravel, posed on every packed tile the brush takes, free | 1,747 | 5 | 0 | 91 | 35.3 % |
| cobble, posed the same | 1,789 | 6 | 0 | 89 | 33.7 % |
| **real** — gravel staked with the brush where a quarry stands, left to the sim | 1,740 | 5 | 0 | 92 | 36.0 % |

The five starved are one village (`thornfield-burrow-lark-75`) that dies out in every arm, base included. On the 35 quarry
villages alone: walking 40.6 % → 39.5 % real (38.8 % posed gravel, 37.3 % cobble); alive 1,575 → 1,598. **The real code
laid 3,223 of 3,289 staked tiles in five years**; a village's whole network was laid in a median ~150 days (46–405) by its
own builders, behind everything else in the queue; three villages that held under 100 stone at the load still had stakes
(10, 26, 30 tiles) at the end — waiting on stone, not blocking anything ahead of them. **Paving harms nobody and buys a few
points of walking**; cobble is about twice gravel's gain. The costs stand as assumed (A3); the numbers are his to move.

## 8. Tests (`tests/Kith.Sim.Tests/PavingTests.cs`, 23)

The unlocks (gravel on a quarry; cobble on a **living** master); the brush's ground (unworn refused in words, worn enough,
water refused; cobble over gravel, never gravel over either); stretches (priced per tile, at most the cap — a 5 × 5 patch,
the smallest where the cap is not also the walk's own stop; claimed, so a second gathering raises nothing; the day's turn
does it); no obstacle (no standing change, no door, nothing stands); laid tile by tile and open the day it is finished (the
route's own cost, not the live one); never fades; quicker in ticks; called off (the unlaid share back, laid tiles kept);
an unclaimed stake comes up; taken up (half back, the route told); nothing built over a road or a stake; not marked like
a building; no wood creeps on; trails the queue until moved; **the builders lay a staked stretch in the shipped village,
seen half-laid**; in the fingerprint (sparse); survives a save; a save from before W9 opens with none; the costs validated.
**Red-checked (D326):** 21 sim mutants, every one red — the gravel unlock 1; the master must be living 1; the worn path only
19 (the pose itself breaks; its direct test among them); open ground only 1; no regrading down 1; the stretch's cap **0 on a
lane and on a 4 × 3 patch** — the walk's own stop caps them — **1 on a 5 × 5**, so the test poses that; claiming the stakes 8;
the finished stretch telling the routes 1; *Take up road* telling them 1; the unlaid share 1; building over a road 1 and over
a stake 1; the builders' work laying tiles 1; the day's gathering 2; the regrowth 1; the paved price 2; the queue rank 1; the
hash 1; counting what was laid before `Abandon` zeroes it 1 (**a real bug the test found first**); the cost validation 1.
**The probe's `paving brush:` line, red-checked:** three view mutants at once, each with its own fault text — gravel's card shown before the sim unlocks it (1 fault, and `categories:` ⛔ with it), the brush's sentence not naming a worn path (2, one a road), a stake left undrawn (1) — 4 faults, the line ⛔; restored by reverse replacement, the probe back to 1 ⛔ (`ui icons:`).

## 9. Done, and not

- 🐞 **The hop on a road (D1029):** fixed, merged into `main` at his word (D1030).
- ✅ The sim, the data, the brush, the bar, the stand-in picture, the probe line, the tests, the measurement.
- ⏸️ **His play** (the save `paving-hollowmere`, D1026) and **his word on every assumption in §6**.
- 🎨 **The art lane:** ✅ built (A391) and merged into `main` at his word (A392) — the road cards' and *Take up road*'s painted icons, and the
  pictures of `paving-art.md` §6 — grit, cobbles, the join, the stakes and heap, the ageing.
- ⏭️ **Auto-pave** (the village paving its own busiest lanes) stays a later policy.

## 10. `paving-art.md`'s seams, answered

| # | Answer (assumed overnight) |
|---|---|
| S1 | A layer of its own: `PathWear.PavedAt(tile)` / `PavedGradeAt(index)` → 0, `Gravel` 1, `Cobble` 2. The trail network reads a laid tile as packed |
| S2 | Yes: `PathWear.StakedAt(tile)` → the grade staked (claimed or not); `StakeIsClaimed` |
| S3 | A builders' site per stretch at its middle tile (`SimWorld.PavingSiteOver(tile)`; its `Workplace.Position`); its delivered stone is its heap |
| S4 | Worn or packed (class ≥ 1) |
| S5 | `PathWear.Generation` moves when a tile is laid or lifted; `PathWear.StakesGeneration` when a stake is put down or pulled up |
| S6 | Wear keeps counting and fading under the stone: `PathWear.At(tile)` / `PriceClassAt(index)` read the wear alone |
| S7 | Yes — *Take up road*, instant, half the stone back |
| S8 | Lifted first |

## 11. Roads in the Lore tree, and cobbles a library keeps (Joe's Willowdale note 5, D1210–)

> **Status: ✅ BUILT (D1211), MERGED INTO `main` AT HIS WORD (D1212, *"Merge it"*, `17a89135`) AND PUSHED INSIDE `232fffef` (D1213).** *(Read "🔨 being built on `slice/lore-roads` (D1210)" until D1220, Phase 6's gate.)* His question, round 2 of his Willowdale notes: *"remind me how
> cobblestone paths unlock? and should it be in the lore tree?"* Put to him as (A) two Lore nodes or (B) greyed cards —
> **his: *"Go with A."*** With it: *"is there a way for a village to know/remember cobblestone permanently?"* — the
> technique's way, put back to him as *"Build A with cobble as a builder technique that a library can keep for good?"* —
> **his: *"Yes, library keeps it."*** Everything below that is not those two answers is this slice's proposal, his to
> overrule when he looks.

### 11.1 Why

Until this slice a road's unlock lived nowhere the player could read it. Gravel waited on a standing quarry and cobble on a
living master builder (§3 item 3, A336), and neither was in Lore. When the last master builder died, the cobble card left
the bar (`Main.RefreshTheStrip`: an unearned card is not shown at all, D252), and the one sentence that explains it is the
brush's refusal — which cannot be read once the card is gone. **§1.1 failing quietly: a thing the village could do stopped,
and nothing said why.** And cobble was the one piece of knowledge in a person (`DESIGN.md §2.7`) that no library could
keep, though libraries exist to keep exactly that.

**Pillars:** legibility (the unlock is on the map of what the village knows, with who holds it); generational time
(§2.7's first mechanism, word for word: *"If she dies without apprenticing someone, the node re-locks"*); people, not
spreadsheets (the node names the builder).

### 11.2 *Setting cobbles* — a builder's technique

A thirteenth technique row (id **12**), in the shape every technique has (`tech-tree.md §3`, D225):

| Column | Value |
|---|---|
| `name` | *setting cobbles* |
| `skill` | 5 (*building*) |
| `unlocks` | **new column**: `CobbledRoad` — a building the village may build while it knows this technique |
| `recordable` | true — a library can write it down |
| bonuses | none: what it gives is the road |
| `discovery_line` | *"{0} has raised the village's walls long enough to set stone true underfoot. The village can lay cobbled roads now."* |
| `lost_line` | *"Nobody can set cobbles now. {0} was the last — the cobbles laid stay, but no more will be laid until somebody works it out again."* |

**Everything else is the technique machinery as it stands, nothing new:**
- **Worked out** by a master builder who mastered the trade **here** — the moment every technique has (*"{name} worked
  something out"*, the discovery line, and whether the village can keep it). A founding master does not work it out
  (D227's rule: *a founder brings the skill, not the moment*); **this is the one change to A336's reading**: a village whose only master builder came with the founding
  waits for one of its own.
- **Kept** while any living master builder carries it (`KnowledgeSystem`'s scan), or — W11 — whom the carter taught.
- **Written down at once** if a library has a shelf free (D204: no button, no project) → *established*: no funeral can
  take it. A full library says so by name, as for any technique.
- **Lost** with its last carrier if it was never written: the lost line, naming them; the carter hears of it (W11) and may
  bring it back. **The at-risk warning comes first**, as for every skill: *"X is 70 and the only soul in the village who has
  mastered building…"* (`KnowledgeAtRiskNote`, D195).
- **A record is a building** (`KnowledgeSystem`): pull down the last library holding it and the technique is worth exactly
  the people who still carry it.
- **Records' Knowledge tab** lists it under the builder's craft with its standing, its holders and its shelf — the tab reads
  the catalogue, so nothing there is new code.
- **The great library** now waits on thirteen techniques. A village that has learned it keeps it (the latch).

### 11.3 The gate

- **Cobble** may be staked while **any technique whose `unlocks` is `CobbledRoad` is known or established**
  (`SimWorld.CobbleKnown`, read off `KnowledgeStates`; no new state). Refused in words: *"Nobody here can set cobbles — a
  master builder works it out, and none living knows it and no library has it written down."* `HasAMasterBuilder` goes:
  its question is the technique's now.
- **Gravel** is unchanged: while a quarry stands (A2). A material, not knowledge.
- Cobbles laid, and stakes already down, are untouched by a loss (§3 item 3).
- ⚠️ **One tick behind a death, as every technique is:** the state is settled by `KnowledgeSystem` each tick, so the gate
  and Lore and Records always agree.

### 11.4 Two Lore nodes — the first that can go back

| Node | Lane | Hangs from | Condition | Known while | Its bar |
|---|---|---|---|---|---|
| **Gravel roads** | *Building and ground works*, beside the cobbles (`tech-tree.md §9.6` files paving there) | the quarry, a line across the lanes | `quarry_stands` (new) | a quarry stands — `SimWorld.GravelKnown`, the gate's own read | none: one or nought |
| **Cobbled roads** | *Building and ground works*, first in its chain | — | `knows_technique` (new): the technique whose `unlocks` is the node's own | that technique is known or established | the nearest living builder not yet a master: their work toward mastery (`SkillProgress.Work` of `MasteryWorkFor`), in words their years at the trade |

**The sentences** (one each, Lore's band holds it — `lore-panel.md §3.5`):
- *Gravel roads:* *"Once a quarry stands, its chippings can be laid over a worn path as gravel — for as long as one stands."*
- *Cobbled roads:* *"A master builder works out how to set cobbles; a library keeps it, or it goes with the last who knows."*

⚠️ **Not in the quarry's own lane, though it hangs from it:** there it branched the *Fire and materials* lane into a second
row, and Lore no longer fit the game's 1280 × 800 at the UI dial's 150 % (the probe's `tech tree:` — *"needs 1002×655 at 80%
against a room of 1078×489"*). Lore lays a lane's chains side by side, so in the building lane it costs width, which there was.

**Both can go from known back to not known**, and nothing in Lore could until now (every other condition is a count that
only rises, or a latch). The look follows the state each time it is asked — no latch in the view.

### 11.5 The new look: who holds it

A node on a technique (`knows_technique`) says who holds it, from one sim sentence (`TechTree.HoldingOf`), so Lore and
Records cannot disagree:

| State | The chip | The band's last line |
|---|---|---|
| **Written** (established) | known, its tick in the known ink | *"Known — written down at {library}. The village keeps it."* |
| **Known, in people only** | known, **its tick in the warning ink** (`UiLook.Warned`, *a warning, not yet a harm*) | *"Known to {names} — written down nowhere, so it goes with them."* (three or more: *"{first}, {second} and N others"*) |
| **Lost** (once known, now not) | not yet known / in progress, as any | *"Lost with {last knower}. A master builder can work it out again."* then how far |
| **Never known** | not yet known / in progress | *"The nearest: {name}, {N} years as a builder."* — or *"Nobody builds yet."* |

*Gravel roads*' band: known — *"Known — while a quarry stands. It is in the build menu."*; not — *"No quarry stands."*

### 11.6 Data, save and hash

- `TechniqueRow.unlocks` (a building, optional); validated: a building at most one technique unlocks. A catalogue with no
  technique for the cobbles loads (the tests that switch every technique off are one): nobody can set them, and the node
  stays in the fog.
- `TechNodeRow` gains no column: `knows_technique` finds its technique by the node's own `unlocks`.
- **No save bump.** A save from before this slice has one technique fewer; the loader takes a shorter list and the new one
  starts unknown — worked out on the first tick if a home-grown master builder lives (the moment fires then).
- **Hash:** the knowledge states are hashed sparsely (unknown mixes nothing), so a golden moves only where a run reaches a
  home-grown master builder within its horizon — and then because it should.

### 11.7 Tests

`tests/Kith.Sim.Tests/LoreRoadsTests.cs`, and `PavingTests`' cobble test rewritten to the technique:
cobble refused with no technique, allowed once it is known; worked out only by a master who mastered **here**; lost with
the last unwritten carrier (the lost line, cobble refused again, laid cobble stays); **kept through every funeral once a
library has it**; lost again when the last library holding it is pulled down and nobody carries it; the two nodes' states
— gravel known and back with the quarry, cobble known, written and lost; `HoldingOf`'s four sentences; the bar is the
nearest unmastered builder's; validation of the new column; a save without the row loads it unknown.
The probe's `tech tree:` line: both nodes placed in their lanes, one sentence each, and the warning tick drawn on a node
known only in people.

### 11.8 Done, and not

- 🔨 The technique, the gate, the two nodes, the look, the tests, the probe.
- ⏸️ **His look** on a copy of his Willowdale save, then his merge word.
- ⏭️ Not built: a greyed road card on the bar (his (B), not picked). Auto-pave (`tech-tree.md §9.6`) stays a later policy.

# Spec: 7H — Building materials: planks, cut stone and slate, clay fired to bricks and roof tiles, and the roof that answers fire

> Status: **✅ BUILT (D1255) AND MERGED INTO `main` (`6ed79bb3`, D1257, pushed), under Joe's overnight word — every call his to overrule.** 🎨 **Its pictures (§8) drawn on `art` (A511–A512, `materials-art.md`) and merged into `main` (A513, `04578d81`), pushed.** As built, six
> answers the first draft did not have: a stand-in priced by a **standing maker**, not a learned latch (§5.4); a house never gated
> (§5.4); a chapel's church rebuild asking only that the church is learned (§5.4); the kiln's firing **from the woodpile** (§5.3);
> a roof offered only while it is **made**, and a waiting roofing giving way to a repair (§5.5); the clay pit and the kiln **one
> Lore chip** (call 4). ⭐ **Amended on Joe's Ravenscar (D1266–D1267, his *"All five, as recommended"*, 2026-12-16), merged into
> `main` (D1268), pushed: the mason's yard is learned at **1,000 stone laid in buildings**, no longer a quarry into a spring
> (call 4, §5.2), and cut stone and slate start at **40 and 20** (call 11).** Phase 7's last
> pack (`phase7-content.md §4`, 7H). Owner: Joe + Claude. Format per `METHODOLOGY.md §2`.
>
> ⭐ **§13, fire, wear and warmth (Joe's Ravenscar queue, item 3, D1274) — BUILT, merged into `main` at his word (D1275), pushed;
> every number his to overrule:** slate a roof that never burns, roof tiles a roof that wears a third as fast, bricks a brick hearth that burns a third
> less firewood; and the forge's firing from the woodpile (§12 call 1, his *"yes, forge does burn firewood"*).
>
> ⭐ **§13.7, the oven fired from the woodpile too (the economy review's F1, D1282) — BUILT on `slice/review-quick-fixes`, not
> merged:** Ravenscar's bakery 96 then 0 loaves a year → 576 and 696.
>
> Neighbours: `multi-material-construction.md` (the recipe this prices in new goods; its §6 *"a cost nobody can ever pay"* is
> closed here for the new goods), `fire-and-blight.md §5.2` (what a roof now answers), `batch-trade.md` (the shape every new
> trade is), `tech-tree.md` (the four nodes), `kitchen.md` (7G, whose shape this copies).
>
> *(Read "not pushed" until D1282: every commit above is on `origin/main`, which reached `9d170821` on 2026-12-17.)*
> *(Read "not pushed" until D1308: every commit above is on `origin/main`, which reached `5195c89b` on 2026-12-18.)*

---

## 0. The calls — decided under Joe's overnight word, each with the option passed over

Joe, before bed (relayed by the coordinator): *"im going to bed now, but i want you to power through the rest of the content
packs with your best judgment. give me a clear write up when you're done and ill review in the morning and we can pick up
again."* — and, this morning, *"Yes, keep going"*. **Every call below is his to overrule.**

1. **Six goods: planks, cut stone, clay, bricks, roof tiles, slate** (ids 48–53, all materials, kept in a warehouse, a pile or
   the cart). **Thatch is a roof, not a good** — every cabin and granary is already thatched, from the reaping's straw, free,
   and it is the roof that burns. *Passed over:* thatch as a good the cabin is priced in — a growth gate on farming, the shape
   D1134 put to Joe before the cabin's 6 stone; thatch as the price of a house's repair — strands a village with no fields.
   ⚠️ A row he approved in §8 (D1033), folded by §2's bar (*no chain with no decision*); his to put back.
2. **Four buildings, four trades.** The **sawpit** (the sawyer saws 20 logs into 20 planks), the **mason's yard** (the mason
   dresses 20 stone into 20 cut stone, or splits it into 20 slate), the **clay pit** on the river bank (the clay digger digs 20
   clay a dig, from the bank — no input), the **kiln** (the potter fires 20 clay into 20 bricks or 20 roof tiles, burning 3
   firewood a stint). *Passed over:* the potter digging his own clay — a trade is seated at one building's batch (the clay
   digger is a fourth trade §8 did not list); slate dug at the quarry — one face giving two goods, a draw where none is (D449:
   a face's pace is one good's row); planks at the workshop, whose *Makes:* row was built to take them (D678) — §8 names a
   sawpit and a sawyer.
3. **The mason's yard and the kiln each make two goods, and choose for themselves: whichever the village holds fewer of**, and
   never one at its limit. The card says which and why: *"splitting slate — the village holds fewer of it than cut stone."*
   *Passed over:* a pick on the card (the smokehouse's) — two goods that are both always wanted would be a dropdown the player
   flips back and forth (§1.2); firing what an open site wants first — a second reason to read.
4. **Learned by doing — four Lore nodes, all on existing lanes:**
   - **the sawpit** (*Woods*) once the village has felled **3,000** logs (`sawpit_unlock_logs`; the workshop is 1,500);
   - **the mason's yard** (*Fire and materials* — the node fogged since D789 call 2 opens) ~~the first season a quarry stands~~
     ⭐ **once the village has laid 1,000 stone in buildings** (`masons_yard_unlock_stone`; D1266, Joe's *"All five, as
     recommended"* on Ravenscar): stone, cut stone and slate carried into every site that stands — a quarry alone taught
     Ravenscar the yard at Year 34 with 30 stone laid that year, and its masons dressed 200 of the 225 quarried while its cottage
     waited for stone. An older save is back-filled from the buildings standing (§5.2);
   - **the kiln and the clay pit** (*Fire and materials*) once the ovens have baked **2,000** bread (`kiln_unlock_bread`) — the
     clay at the oven's mouth baked hard. **One chip, *the kiln and the clay pit*** (as built, D1255: two chips took *Fire and
     materials* to seven columns and Lore past the probe's floor at 150 %, 1354 wide against 1078; hung under the quarry, a
     second row past its 611 high).
   *Passed over:* the mason's yard at a count of stone quarried — a quarry cuts only while stone is under its limit, and on
   his saves most quarries cut nothing for two years (§6); the kiln for every village — a village with no oven has slate (§5.4).
   *(D1266 passed over 750 — Years 29–34, a decade before anything needs cut stone — and 1,500 — Ashbourne Year 55, Willowdale
   57, with Elderwood, Ravenscar's sloe-vale and Hollowmere not there yet, and Hollowmere, which knows the manor and has the
   bread for a kiln, left waiting on cut stone; and learning it with the manor, one more thing gated on the family tree.)*
5. **The later buildings are priced in them — the church and the insulated manor**, and nothing else changes price:
   - **the church**: 20 planks, 40 cut stone, 20 slate (was 20 logs, 60 stone — the same timber and stone, dressed);
   - **the insulated manor**: 30 logs, 15 cut stone, 30 bricks (was 30 logs, 45 stone — *"built tight"*, in brick).
   *Passed over:* the town hall, the great library and the fountain — gifts, their materials free (D1223), so a price would
   move nothing but a fire's rebuild; the school, the infirmary and the chapel — known in every save of his, a price that moves
   under his feet; the cottage — the village's first stone house, and the tier most homes are rebuilt as.
6. **⭐ What the village can build follows what it has learned to make.** A building priced in a good the village does not make
   yet **waits in the build bar** with a sentence: *"The church is built of cut stone — nobody here dresses stone yet: the mason's
   yard comes once the village has built with more stone"* (D1266). One rule, read off the recipe (`WhyNotYet`), so a modder's building priced in planks
   waits on the sawpit with no line of code. ⭐ **And nothing can strand on it:** the sites the village raises itself — a home
   by the housing brush, a house's rebuild, a fire's rebuild, a chapel's church — ask the good's **raw stand-in** while it is
   not made (`until_made`: planks → logs, cut stone, bricks and slate → stone), so a village that chose manors before the kiln
   still houses its families. *Passed over:* the stand-in everywhere (learning would only add a trade's work to the same price —
   a perverse unlock); no stand-in (a burnt church in a village with no mason would wait for ever).
   **As built (D1255):** "not made" means *no workshop that makes it stands* — not "not learned" — and a house is never gated
   (it is never marked), so the manor waits in no bar (§5.4).
7. **⭐ The roof answers fire.** A standing building that can burn — a home, a workplace, a store, a library — can be **re-roofed
   in slate or roof tiles from its card**: a small site on it, worked by the builders as a repair is, costing **3 a tile of its
   footprint** (`reroof_per_tile`; a cabin 6, a bakery 12). Done, **it never burns again**: no fire starts there, none leaps to
   it, no dry summer marks it, and it is drawn in its new roof. The card: *"Thatched — it would burn in a dry summer. Roof it in:
   slate (6) · roof tiles (6)"*, then *"Roofed in slate — it will never burn."* A re-roof mends its wear too (a repair's finish).
   *Passed over:* a roof chosen when a building is marked (a second price on every card); the village re-roofing by itself (a
   cost the player did not choose); a roof for buildings that never burn.
8. **The potter's technique, *a better kiln*** (technique 17, the pottery skill's, at mastery): a fifth more out of a firing —
   24 from 20 — as *a better oven* (7G call 9). *Mortar* folds into the mason's yard (§7 of the content list): no good, no row.
   *Passed over:* a technique for the sawyer, the mason or the clay digger now.
9. **Four trades, four skills** — the sawyer (*sawing*, 26), the mason (*masonry*, 27), the clay digger (*digging clay*, 28), the
   potter (*pottery*, 29) — hired at every seat with work, after the smoker; **stood down in a famine** (no food in a plank).
10. **Neighbours neither sell nor want them.** *Passed over:* a neighbour who sells slate — a fireproof roof bought, not learned.
11. **Known with their building**, their starting limits set that day (300 planks and clay; 200 bricks and roof tiles; ⭐ **40 cut
    stone and 20 slate** — D1267, Joe's *"All five, as recommended"*: a church's worth, so a yard stops when nothing needs them;
    300 and 200 until then, and Ravenscar's masons dressed 200 of its 225 stone into them), never at the founding (a limit is
    hashed) — 7G's rule. A save that already holds the old limits keeps them: they are the player's, in Stores.

## 1. Goal

*"What the village can build follows what it has learned to make, and you can see it on the roofs"* (`phase7-content.md §4`).
Two pressures meet: the later buildings want dressed materials a village has to set up chains for, and a dry summer's fire has
a second answer beside the well — a roof that will not catch.

## 2. Pillars and non-negotiables

- **§1.1 legibility:** every wait names its good and its maker; every learned node says what taught it; a roof says whether it
  burns. Nothing is an invisible multiplier.
- **§1.2 meditative pace:** the two-good workshops choose for themselves; a re-roof is one click, once a building's life.
- **§0.1 recoverable:** the stand-in (call 6) — no flow the player does not drive can wait on a good nobody can make.
- **§2.7 knowledge:** four nodes learned by doing; one technique that can be lost with its master.

## 3. What exists today, read off the code (`ffe61ff1`)

- The recipe is a list of goods (`multi-material-construction.md §2`); a site's recipe is fixed at marking and **saved**, so a
  site already marked keeps its price. Repairs cost a share of **logs** only (`RepairRecipeOf`), so re-pricing moves no repair.
- Fire (`SimWorld.Fire.cs`): a building burns by its row's `burns`; a stone cottage, a manor, the church and the town hall never
  do. The view draws each kind's roof from a fixed table (`VillageMap.Roofs.cs`) — thatch, shingle, slate, tile, boards, turf,
  stone slab — **⚠️ and six kinds drawn in slate or tile burn** (the library, the great library, the smithy, the bakery, the
  tailor's shop, the trading post, the barn): the picture says *fireproof* where the sim says *burns*. Left to the art lane and
  Joe (§8); a re-roofed building is drawn in its true roof.
- The mason's node: `TechCondition.NotYet`, `requires: ["quarry"]`, no building.

## 4. What the player sees — in order

1. Lore gains *the sawpit*, *the clay pit* and *the kiln*, and *the mason's yard* comes out of the fog. Each is a moment when
   learned, as every building learned by doing.
2. The build bar's **Industry** tab offers the four as they are learned. *(As built: the sawpit and the mason's yard under
   **Resources** beside the woodcutter and the quarry, the clay pit and the kiln under **Works**. ⭐ Since D1296 the sawpit and the
   mason's yard are under **Works** too — Joe, the screens review's finding 20: *"use the rule for the sawpit and mason's yard, but
   leave the tailor where i put it"*. ⭐ Since D1302 the clay pit, which digs clay out of the bank with no input, is under
   **Resources** by the same rule — Joe: *"move it"*; the kiln stays under Works.)*
3. A sawpit near a woodpile turns logs to planks; a mason's yard near the stone turns it to cut stone and slate, by which is
   fewer; a clay pit on the bank digs clay; a kiln fires it, burning firewood.
4. The church waits in the bar until the village makes what it is built of, saying so. The manor is no button on the bar (the
   village raises homes), so it never waits: its homes are raised at the old price until a mason's yard and a kiln stand.
5. A building that burns gains a **Roof** row in its settings fold once the village makes slate or roof tiles. Clicked, a site
   stands on it; the builders carry the slate; finished, the card says it will never burn and the map draws it slated.

## 5. The shape

### 5.1 The rows (7A's way: the file and the C# copy, held equal by `ShippedRowsTests`)

| | Rows |
|---|---|
| Goods | 48 planks · 49 cut stone · 50 clay · 51 bricks · 52 roof tiles · 53 slate. New columns: `until_made` (a good a site asks in its place while this one is not made), `roof` (a roof this good lays — slate and roof tiles: never burns) |
| Buildings | 50 sawpit (30 logs, 6 stone) · 51 mason's yard (25 logs, 12 stone) · 52 clay pit (15 logs; `must_touch: Water`) · 53 kiln (20 logs, 20 cut stone — *a kiln of dressed stone*; burns, keeps a fire). The church and the manor re-priced (call 5) |
| Jobs | 26 sawyer · 27 mason · 28 clay digger · 29 potter |
| Batch rows | sawyer (logs → planks), mason (stone → cut stone, `or_output` slate), clay digger (`dug`: clay out of the ground), potter (clay → bricks, `or_output` roof tiles, `firing` 3). Every one 20 a batch, 4 ticks, 4 a stint, the stone band, every seat with work, stood down in a famine |
| Skills | 26 sawing · 27 masonry · 28 digging clay · 29 pottery |
| Techniques | 17 *a better kiln* (pottery, `yield_bonus_percent` 20); the great library's shelves 17 → 18 |
| Tech nodes | `sawpit` (woods), `mason` (opened: unlocks the mason's yard), `kiln` (fire — *the kiln and the clay pit*, one chip as built, D1255: two took Lore to 1354 wide against the 150 % floor's 1078) |
| Keys | `sawpit_unlock_logs` 3000 · `masons_yard_unlock_stone` 1000 (D1266) · `kiln_unlock_bread` 2000 · `reroof_per_tile` 3 · `reroof_work_ticks` 12 |
| Starting limits | clay 300; bricks 200; cut stone 40, slate 20 (D1267); ⭐ **planks 20, roof tiles 20 (D1292, D1267's rule: a church's 20 planks, three cabin roofs; 300 and 200 until then, `economy-review.md` F4)** — held back until known |

**Two new batch-row columns:** `or_output` — a second good the trade makes from the same input, chosen by the hut when the village
holds fewer of it than the row's own (call 3); `dug` — a batch that takes nothing: what it makes is dug out of the ground at the hut
(input 0, the output's own good named as its input so every reader stays whole).

### 5.2 Learning (call 4) — latches, saved and hashed sparsely

`SawpitLearned` (set where `LogsEverFelled` crosses the key, the workshop's shape), `MasonsYardLearned` (~~a season's turn with a
quarry standing~~ ⭐ set where `StoneEverLaid` crosses `masons_yard_unlock_stone`, D1266), `KilnLearned` (set where the bread the
village has ever made crosses the key — the clay pit and the kiln both read it). Each raises a moment (`LearnedByDoing`) and sets
its goods' starting limits.

⭐ **`StoneEverLaid` (D1266)** — the stone, cut stone and slate delivered to every site that stands, counted in `Complete` (a repair,
a rebuild and a bridge count; a road's stretch and a pulling-down do not). A statistic, unmixed, the workshop's shape: the latch is
the state. Saved always as `stone_ever_laid`, nought too, so a save **without** it is an older one: **back-filled at load** from
the buildings standing (`StoneInTheBuildingsStanding`: each one's stone, cut stone, slate, bricks and roof tiles by its row, for
what stood in for them was stone; the gifts free, D1223). A load raises no moment, so an older save past 1,000 learns the yard on
the next spring's first day (`CropSystem`) or at the next site to stand. Its chip reads *"n of 1,000 stone laid in buildings"*,
and the build bar *"Nobody here dresses stone yet — the village has built with n of the 1,000 stone it takes to learn."*

### 5.3 The two-good workshops (call 3)

`ChosenBatchAt` gains an arm before the coat's: a row with an `or_output` makes that good when the village holds fewer of it
(`InStores`) than the row's own and it is under its limit — or when the row's own is at its limit. Ties go to the row's own.
Asked per batch, so a hut moves to the other good as soon as the counts cross. The quota's *"every hut at its limit"* for the two
trades asks both goods (the smoker's shape).

⭐ **The kiln's firing comes from the nearest woodpile — `firing_from_the_woodpile`, found by the measure (D1255).** The clay pit's
clay is carried to the nearest pile or warehouse, and nothing carries firewood after it; the batch trades' rule (*both in one
store*, D522) was met only where the two happened to share a store — on copies of Joe's saves, three kilns of five never fired
beside 300 clay for two years while every test passed on a fixture that had put both in one store (7G's trap again). The row
now says the firing is fetched from the nearest woodpile wherever its input lies — the smokehouse's answer (7G), asked by the row
rather than the store's kind. **The forge keeps the old rule** (its row says nothing): whether it suffers the same in his
villages is not this pack's to change (§12).

### 5.4 Pricing and the stand-in (calls 5–6)

`WhyNotYet(kind)` is the old switch (`WhyNotYetLearned`), then **`WhyTheMaterialsAreNotMade(kind)`**: the first material of the
kind's recipe the village does not know of (`KnowsOf`), said with its maker's own reason — ⛔ **never for a house** (as built,
D1255): a home is raised by the village, never marked, so the manor's *Build homes as* stays a choice from the day the manor is
learned. **`PricedForTheVillage(recipe)`** swaps each material **no standing, open workshop makes** for its `until_made` (summing
where the raw good is already in the recipe) — used by a home's site, a house's rebuild, a fire's rebuild and a chapel's church
(whose *Rebuild as a church* asks only that the church is learned). **A building the player marks never needs it** (the bar
waits), so it is a net, never a price.

⛔ **A maker standing, not the good known — found building the tests (D1255).** The first draft swapped while the good was not
*known*; but the mason's yard is learned by itself the first spring a quarry stands, and from that day every house rebuild in a
village with no mason's yard would have asked cut stone — waiting on the player to build what nobody told them to. ⚠️ A site
keeps the price it was raised at: a maker pulled down after strands its sites until another stands (§9).

### 5.5 The roof (call 7)

- `SimWorld.Roofs` — the site tile of each re-roofed building and the good it was roofed in (the fire's key: a workplace's,
  store's or library's position, a house's footprint origin). Saved as `roofs`, hashed behind a tag when not empty.
- `RoofingFor(site)` — the goods a building on that site may be roofed in now: it burns by its row, it is not roofed, nothing
  else is being done to it (no site on it, no fire mark), and **a standing, open workshop makes the good** (as built, D1255 — "the
  village knows the good" in the first draft offered a roof the day the yard was learned, for slate nobody made). `ReroofCost(site)`; `Reroof(site, good)`
  raises a repair-shaped site (`ConstructionSite.RoofsIn`), its recipe that many of the good and `reroof_work_ticks`.
- Finished, the site mends the building (a repair's finish) and writes the roof. `WhatCouldBurn` leaves a roofed building out,
  so the fire's day, its leap and the risk marks never see it.
- Forgotten when the building comes down or is rebuilt (a house's tier, a chapel's church) — `ForgetTheRoofAt`; **carried** when it is
  moved (`CarryTheRoof`: a moved building is the same building).
- ⭐ **A roofing not yet begun gives way to the repair its building needs** (as built, D1255): a roofing is a repair's shape, so
  while it waited on a roof nobody made — the yard closed after the click, or nobody seated at it — the season raised no repair and
  the building wore on toward a ruin under a card that said it was being roofed. At the season's turn a worn building whose roofing
  has had nothing brought or done has it called off, in the log (*"… needs mending before it can be roofed in slate — nobody had
  brought any, so the roofing is called off and the repair raised"*), and the repair raised; the roof can be asked again.

### 5.6 The technique

*A better kiln* — the kiln's firing reads `YieldWithTechnique` as the mill's and the oven's (7G call 9).

## 6. The numbers — measured on Joe's villages, read only (`tools/harness/ZzMaterials.cs`)

Copies (`cp -rp`) of his eight newest save folders (2026-12-10 to 12-15), two years stepped:

| Village | Year · alive | Logs felled ever | Stone by hand · at the quarry ever | Bread ever | Quarry · bakery | Hearths with no well |
|---|---|---|---|---|---|---|
| Ashbourne | Y73 · 90 | 7,936 | 408 · 138 | 5,040 | ✓ · ✓ | 2 of 6 |
| Elderwood | Y51 · 89 | 5,266 | 240 · 1,961 | 5,720 | ✓ · ✓ | 0 of 5 |
| Hollowmere | Y93 · 76 | 7,076 | 336 · 0 | 9,500 | ✓ · ✓ | 2 of 2 |
| Ravenscar (kinggreen) | Y35 · 51 | 4,101 | 300 · 1,122 | 0 | ✓ · — | 0 of 4 |
| Willowdale | Y66 · 137 | 9,228 | 384 · 9 | 7,720 | ✓ · ✓ | 0 of 6 |
| Larkspur | Y7 · 6 | 840 | 240 · 0 | 0 | — · — | — |

*(Two more are founding saves with one or nobody alive.)* A year, the big villages fell 30–255 logs, quarry 0–286 stone (their
stone mostly at its limit — **Hollowmere's quarry cut none in two years**, which is why the mason's yard is learned by a quarry
standing, not by stone cut) and bake 100–800 bread. **So every village of his past Year 30 learns the sawpit and the mason's
yard at once, and all but Ravenscar the kiln.** None knows the church yet; nearly every home has a well within reach (36 of 37,
24 of 24, 23 of 24, 14 of 14, 38 of 39), so his fire risk is a handful of hearths — the roof's work is in the villages still
growing. *As built: §6.1.*

### 6.1 As built (`ZZ_POSE=1`)

The four raised (the test fixture's `RaiseA`) on copies of his nine newest save folders (`cp -rp`, 2026-12-10 to 12-16) and a
fresh village, the latches set and the starting limits with them, three hearths asked a slate roof; two years:

| Village | Alive | Sawpit · yard · clay pit · kiln made, year 1 | Held at the end | Roofs |
|---|---|---|---|---|
| Ashbourne | 90 → 88 → 88 | 300 · 500 · 700 · 400 | every good at its limit | — (every hearth had a well) |
| Elderwood | 89 → 94 → 98 | 300 · 500 · 700 · 400 | every good at its limit | — |
| Hollowmere | 76 → 78 → 79 | 300 · 520 · 620 · 340 | every good at its limit | **3 laid** |
| Ravenscar (kinggreen) | 51 → 52 → 52 | 300 · 500 · 700 · 400 | every good at its limit | — |
| Willowdale (sorrel) | 137 → 142 → 142 | 300 · 540 · 760 · 460 | at or near the limits | — |

- **Each chain fills its limits in the first year and stands down** (planks 300, cut stone 300, slate 200, bricks and tiles 200):
  nothing but the church and the manor asks for them, so the second year the four make 0–160. The limits are the brake, as for
  every good.
- **Nothing is gated and nothing strands** — in any village, posed or not, nor in a fresh one (`gated [] strandedSites 0` every
  year); homes keep being raised (Hollowmere 24 → 30, Willowdale 39 → 41).
- **Unposed**, every village of his past Year 30 learns the sawpit and the mason's yard at its first tick on this build, and all
  but Ravenscar the kiln (its ovens have baked nothing); his small ones learn nothing yet. Nothing else moves: the same alive,
  homes, logs and stone as on a run with the latches out.
- ⚠️ **The fixture's losses, not 7H's:** a fresh village and Joe's *thornfield-woodcutter-first* die of cold in year 1 with or
  without the pose (four founders, no player to build homes). Larkspur (6 people) dies out when a sawpit, a mason's yard or a kiln
  is dropped at (1, −5) — and identically when a **bakery** is dropped there (control: the same three gone, the same ticks); the
  clay pit, raised at (−11, 8), harms nobody. `RaiseA` places at the first free tile out from the founding site, in the heart of a
  small village.
- ⚠️ **Firewood held falls 200–500 in the first year with the kiln lit** (Ashbourne 1,298 → 772 against the run before the kiln
  fired), though a kiln burns 3 a stint — the hands the four new trades take, and the clay carried, more than the firing. No
  village went short (lowest 374, Elderwood's second winter).
- **The kiln fired nothing in three villages of five** on the first run — *both in one store* (§5.3) — and fires 340–460 in every
  one since `firing_from_the_woodpile`.
- **A roof waited** in Larkspur and the little Willowdale (one mason's yard, nobody to seat at it): two roofings stood two years,
  then one gave way to its repair at a season's turn (§5.5) — which is why a roofing yields.

## 7. Determinism, the hash, saves, goldens

- Integer only. The three latches mixed as tag bytes when set; `Roofs` behind its own tag when not empty, in site order; a site's
  `RoofsIn` in the workplace's construction mix when set. Saves: `sawpit_learned`, `masons_yard_learned`, `kiln_learned`, `roofs`,
  `roofs_in` — optional keys, no format bump (drought's shape, D1011); `stone_ever_laid` (D1266), always written, back-filled when absent.
- **Goldens:** a golden village that fells 3,000 logs, lays 1,000 stone (D1266; it was keeping a quarry a season) or bakes 2,000 bread learns a node and sets its
  goods' limits — its hash moves. Each moved golden is explained by ablation: with the latch that moved it never set, the old
  value comes back (§10).

## 8. For the art lane (D774) — ✅ drawn on `art` (A511–A512, `materials-art.md`)

> ✅ **Drawn** (A512): the four buildings with their yards, the six goods carried, piled and as icons, the four trades' tools and
> icons, the four build cards, and a re-roof in its roof's own colour. The trades work indoors, so their work is the building's
> look (`materials-art.md §2`). ⏸️ **The roofs' open call below is not decided there** — Joe's (§12).

- **Buildings:** the sawpit (a pit with a trestle and a long saw, the planks racked), the mason's yard (blocks and a banker, a
  slate stack), the clay pit (a wet cut in the bank), the kiln (a squat brick dome, smoke while it fires). Stand-ins until then.
- **Goods:** planks, cut stone, clay, bricks, roof tiles, slate — on the probe's list of pictures owed (`ArtAwaited`).
- **Trades:** the sawyer *sawing*, the mason *dressing stone*, the clay digger *digging*, the potter *firing*.
- **Roofs:** a re-roofed building draws its kind's look in slate or tile. ⚠️ **Joe's and the art lane's call:** six kinds are
  drawn slate or tile today though they burn (§3) — recommended: draw them shingle or thatch until re-roofed, so the map's
  roofs tell the truth about fire.

## 9. Edge cases

- A building with a site on it (a repair, a move, a demolition, a rebuild) offers no roof until the site is done.
- A burnt or scorched building offers no roof until it is mended — the rebuild comes first.
- A roof's site called off gives back what was delivered (a site's refund).
- A house a new family moves into keeps its roof (it is the house's, keyed by its tile).
- A modded good with `roof: true` is a roof; one with `until_made` names any good, and the stand-in is asked only while no
  workshop that makes the good stands (as built — "while not known" in the first draft, §5.4).
- ⚠️ A maker pulled down or closed after a village-raised site was priced in its good leaves that site waiting until another
  stands — the site keeps its price. Not answered: re-pricing waiting sites is a second fact about a site, for a rare case.
- A building moved keeps its roof (`CarryTheRoof`); a chapel rebuilt as a church, or a house rebuilt as a cottage or a manor,
  loses it (neither burns).
- An old save loads with no roofs and no latches; its counts teach it the nodes at their next crossing.

## 10. Testing

`MaterialsTests` (new) — the rows and their validation; each latch and its moment; the two-good choice (both ways, and at a
limit); the dug batch; the gate on the church and the manor, and the stand-in on a home's site; a re-roof raised, worked, finished,
mending the building and taking it out of the fire's reach (and its leap); the roof saved, loaded and hashed; forgotten when the
building is pulled down, carried when it is moved; a better kiln's 24; and, from the measure, the kiln firing from the woodpile
and a waiting roofing giving way to a repair. Every guard red-checked (D326): 25, all red at the last count (D1255).

## 11. Build order

The rows → the batch columns → the latches and Lore → the price gate and stand-in → the roof → the view (bar, Lore, card,
roofs, stand-ins, `ArtAwaited`) → the pinned tests and the goldens → the measure as built.

## 12. Left open — Joe's to call

1. ✅ **The forge's firing — answered** (Joe, *"yes, forge does burn firewood"*): measured and set, §13.4.
2. **What asks for the materials.** Only the church and the manor are priced in them (call 5), so each chain fills its limits
   in a year and stands down (§6.1). Pricing more buildings is his call — passed over in call 5 for the reasons it gives.
3. **The roofs drawn in slate or tile that burn** (§3, ⚠️): the library, the great library, the smithy, the bakery, the tailor's
   shop, the trading post and the barn — the art lane's and his (§8).
4. **A site keeps the price it was raised at** (§9): a maker pulled down strands its village-raised sites until another stands.

## 13. Fire, wear and warmth — each material its own job (Joe's Ravenscar queue, item 3, D1274)

Joe, through the coordinator: the kiln's roof tiles and the mason's slate did the same job — **slate a roof that never burns, roof
tiles a roof that wears much more slowly, bricks a brick hearth that cuts winter firewood; the manor keeps its bricks; cut stone
stays for the church, the manor and the kiln.** The numbers are mine, measured on copies of his saves (§13.5), his to overrule.

### 13.1 The roof's job is its good's row

Two columns on a good's row say what a roof laid in it does — **`roof_never_burns`** (fire leaves the building be: no fire starts
there, none leaps to it, no dry summer marks it) and **`roof_lasts_percent`** (the building wears this much more slowly: its wear is
counted at 100 / that, so 300 is worn at three times the years). **Slate** never burns; **roof tiles** last 300. A good with
`roof: true` must say one of the two, or the file is refused — a roof that does nothing is a mistake, not a choice.

- A tiled building **still burns**: the fire's day, its leap and the risk marks see it as thatch. Its card says so: *"Roofed in roof
  tiles — it wears a third as fast, but it would burn in a dry summer."* A slated one: *"Roofed in slate — it will never burn."*
- A roofed building may be **roofed again in the other good** (tiles to slate to stop the fire; slate to tiles to slow the wear) —
  `RoofingFor` offers every roof good that is made except the one laid.
- Offered on the same buildings as before: every building that could burn (the thatched ones).
- A tiled roof's wear reads through `WearTicksAt` for every building the roof map can hold (workplaces, stores, libraries, homes):
  the condition, the card's percentage and *"about N years"*, and the season's repair sweep. The roofing's finish is a repair's,
  so the slowed count starts from a mended building.
- ⚠️ **A roof of tiles laid before this** (his saves) now burns again and wears slowly. Nothing is said in the log; the card says it.

### 13.2 The brick hearth

A house may have **a brick hearth** built — **10 bricks** and **12 ticks** of a builder's work (`hearth_bricks`, `hearth_work_ticks`),
a repair-shaped site as a roofing is, so its finish mends the house too. Built, the household burns **a third less firewood a winter**
(`hearth_saves_percent` 33, floored: a cabin's 24 → 16, a cottage's 12 → 8), and the woodcutters' quota with it (it reads
`WinterFirewoodOf`). `hearth_saves_percent` must be under 100 and `hearth_bricks` at least 1.

- Offered on a home whose **own recipe holds no bricks** — **the manor keeps its bricks**: built of 30, it has its hearth, and burns 5.
  Offered once a standing, open workshop makes bricks (the roof's rule, §5.5), with no site on the house and no hearth already.
- Kept through a cabin's rebuild as a cottage; **gone** when the house comes down, or is rebuilt as a manor (its own bricks); a
  family that moves into a standing empty house takes the hearth with it, as *keep this house as it is* goes (`Household.BrickHearth`).
- A hearth not yet begun gives way to the repair its house needs, as a roofing does (§5.5).
- `Household.BrickHearth`, saved as `brick_hearth` and hashed only when set; the site's `builds_a_hearth`.
- The house card's *Hearth:* row: *"An open fire — 24 firewood a winter."* · *"A brick hearth — 16 firewood a winter."* · *"A brick
  hearth is being built — then 16 a winter."*, and *Build a brick hearth (10)*.

### 13.3 Cut stone

Unchanged: the church, the manor and the kiln are priced in it.

### 13.4 The forge's firing (§12 call 1)

A good's row may say **`firing_from_the_woodpile`** of its `forged_from` (iron tools do): the forge's iron is taken from the nearest
store holding it, and its firewood from the nearest woodpile — the kiln's answer, one row over. A row that says it must burn firewood
in its recipe. **Measured** (`tools/harness/ZzForge.cs`, copies of his ten newest save folders, two years): in his current Ravenscar
(`pine-timber-15`) the smithy stood cold **93 days of 120** in Y71 — every iron, 248, in a warehouse holding no firewood, 1,096
firewood in the others; in his other four villages with a smithy the iron's warehouse happened to keep firewood, and the forge was
cold only for its limit.

### 13.5 The numbers, measured (`tools/harness/ZzWarmth.cs`, `ZzForge.cs`)

Copies (`cp -rp`) of his ten newest save folders; his six with more than ten alive stepped two years, a clay pit and a kiln raised
where none stood, **every house asking a hearth the season it may** — against a control run with none:

| Village | Houses at the start | Hearths built (2 y) | Bricks fired (2 y), hearths · control | A winter's burn at the end, hearths · control | Alive, hearths · control |
|---|---|---|---|---|---|
| Ashbourne | 37 cottages | 37 | 580 · 200 | **308 · 456** | 90 · 93 |
| Elderwood | 24 cottages | 27 | 480 · 200 | **216 · 324** | 98 · 98 |
| Hollowmere | 17 manors, 1 cottage, 6 cabins | 12 | 320 · 200 | **293 · 385** | 81 · 82 |
| Ravenscar (kinggreen) | 14 cottages | 16 | 360 · 200 | **128 · 192** | 55 · 55 |
| Ravenscar (pine-timber, his current) | 10 manors, 12 cottages | 7 | 260 · 240 | **131 · 145** | 74 · 75 |
| Willowdale | 28 cottages, 11 manors | 24 | 580 · 420 | **277 · 359** | 142 · 142 |

- **The burn falls 24–33 %** where every house asks; the woodcutters' quota reads it, so the saving shows as logs not felled
  (Ashbourne 30 against 132 in two years), the firewood held staying near the control's. Nobody went short; the alive counts part
  by a birth or a death either way.
- **The kiln keeps up**: 10 bricks a hearth, the kiln's 200 limit refilled as the sites take them — the biggest village's 37 hearths
  done in two years, the others' in one. *(Pine-timber built 7: its cottages are rebuilt as manors as the two years run, and a manor
  has its hearth.)*
- **The forge, re-measured on this build:** pine-timber's smithy, cold 93 days of 120 in Y71 before, forged 5 iron tools that year
  and was cold only for its limit; the other four villages' smithies did as they did (their iron's warehouse kept firewood).
- **Tiles' wear** is proven by the suite (`ATiledRoofWearsAThirdAsFastAndStillBurns`: nine years on, sound where thatch is worn); two
  years on his saves would show nothing, the first repair being eight years off.

### 13.6 The calls, each his to overrule

1. **Slate never burns; tiles wear a third as fast and burn** (`roof_lasts_percent` 300). Passed over: tiles half as fast (200),
   which a repair at 16 years in place of 8 would barely show in a village's lifetime.
2. **A roofed building may be roofed again in the other good.** Passed over: one roof for ever — a tiled house in a dry summer would
   have had no way to slate.
3. **The hearth: 10 bricks, a third less firewood, on any house not built of bricks** (cabins and cottages). Passed over: cabins only
   — his villages past Year 30 are cottages, where the queue's words would have done nothing.
4. **The hearth mends the house as it is built**, as a roofing does: one repair-shaped site, one rule. Passed over: a site that
   mends nothing, a second shape for the builders.
5. **The forge's firing flag is on the good's row** (`firing_from_the_woodpile` on iron tools' `forged_from`), the forge having no
   batch row; the kiln's flag kept on its batch row.
6. ⚠️ **His saves' tiled roofs burn again**, without a word in the log; their cards say so.

### 13.7 The oven fired from the woodpile too (the economy review's F1, D1282)

The bakery was the last fired workshop still on the old rule, *the flour and the firewood in one store*. On a copy of Joe's
Ravenscar (`ravenscar-pine-timber-15`, Year 70, played layout, the review's `ZzEconomy` harness) it baked **96 loaves, then none**:
warehouse 2 held 203 flour and no firewood, warehouse 1 held 773 firewood and 13 flour, and with firewood at its limit no woodcutter
refilled warehouse 2. With `firing_from_the_woodpile` on the Baker's row (the file and the built-in copy, held equal by
`ShippedRowsTests`) the same two years baked **576 and 696**, the miller grinding 480 and 696 behind it. The oven's waiting sentence
now names whichever half is missing (*"has the 20 flour a bake takes"*, or *"the 1 firewood to light the oven"*), never "both" — the
kiln's sentence the same. Guard: `MaterialsTests.ABakeryFetchesItsFiringFromTheWoodpile`, red with the flag off both rows. Passed
over: a bakery that keeps a store of its own firewood — a second walk, and a second rule, where the kiln's already works.

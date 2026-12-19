# Spec: Fire and blight — W8, piece 2

> 🔨 **§5.1 (D1314, 2026-12-19): blights 16–24 years apart and never within four of a dry year, at Joe's word — on `slice/bad-years-rarer`, not merged.**
> **Status: ✅ BOTH BUILT, PLAYED, MERGED AND PUSHED — blight merged at D1018, fire at D1023, both pushed at D1024; §12 and the
> well's reach of 12 (D1096, D1099) merged with Joe's play notes of 2026-12-06 (`be28a095`).** *(Read "📏📝 MEASURED AND
> SPECCED" as this line's head, blight "not pushed", and §12 and the reach "not merged", until D1220, Phase 6's gate.)*
> **History:** 📏📝 MEASURED AND SPECCED (D1015, 2026-12-01) ON `slice/w8-fire-blight` (claimed D1014, cut from `main` at
> `2e471c0b`); ✅ JOE'S TWELVE CALLS ALL AS RECOMMENDED (D1016, 2026-12-01, *"All as recommended"*, typed in this
> session); ✅ A, BLIGHT, BUILT (D1017, §10) — the real code on his saves, nobody starves; ⭐ MERGED INTO `main` AT HIS WORD (D1018,
> 2026-12-02, *"merge"*, `a324a79b`), pushed; 🔨 B, FIRE, CLAIMED ON `slice/w8-fire` (D1020, *"proceed with fire"*); ✅ B, FIRE, BUILT (D1021, §11) — the real code on his
> saves, nobody dies of it; ✅ PLAYED, his two finds done (D1022); ⭐ MERGED INTO `main` AT HIS WORD (D1023, 2026-12-02,
> *"Merge"*, `d812d5d9`); ⬆️ PUSHED AT HIS WORD (D1024, *"Push"*). W8 IS DONE.** ✅ **§12 (D1096): What's here on a spoiled field — built on `slice/play-notes-1206`, not merged.** ⭐ **The well's reach 6 → 12 (D1099, `drought.md §5.3a`) — the same slice, not merged.** *(Read "▶️ HIS PLAY (`fire-hollowmere`, `fire-hollowmere-well`)" until D1023.)* *(Read "🔨 B, FIRE, CLAIMED" until D1021.)* *(Read "B, FIRE, NOT STARTED — on a new slice at his word" until D1020.)* *(Read "▶️ HIS PLAY
> (`blight-millbrook`); B, FIRE, NOT STARTED UNTIL A IS PLAYED AND MERGED" until D1018.)* *(Read "🔨 BUILDING A, BLIGHT, FIRST" until D1017.)* *(Read "⏸️ TWELVE
> CALLS JOE'S (§9); NOTHING BUILT" until D1016.)* Owner: Joe + Claude Code. Format per `METHODOLOGY.md §2`. The
> instrument is `tools/harness/ZzFire.cs` (§4), run on copies of his saves.
>
> Neighbours: `drought.md` (W8 piece 1 — its gate, its warning, its well ring and its ripening hook are reused here),
> `systems-complete.md §5.1` (W8's row), DESIGN §4 Phase 6 (*Fire and blight*; gate item 6), `barley.md` (W7 — *"blight waits
> for barley"*, §9.1), `building-condition.md` (the ruin, the repair site, *closed*), `house-tiers.md` (the stone cottage and
> manor), `tech-tree.md §5` (*"the library burns"*), `health.md §7.11` (W6's lesson), `school-and-education.md §11.4` B(ii).
>
> *(Read "not pushed" until D1282: every commit above is on `origin/main`, which reached `9d170821` on 2026-12-17.)*

## 0. Joe's words

> *"Both: paint + specs"* (2026-12-01, in the coordinator's session) — the systems lane specs fire and blight while the art lane
> paints drought's pictures.

And the words this piece is held to, older than it:

> D656: *"move drought, fire, blight, and beer to phase 6."* DESIGN §4: fire and blight are *"admissible only under §0.1's no
> unforeseeable punishment: **telegraphed, legible on the map, and answerable** (a well or firebreak; rotation against blight)."*
> `systems-complete.md`: *"blight on a one-crop village has one answer — not to be one-crop"* (W7). W6 (D989): health felt *"a
> little too difficult and complex at the beginning"* — so a pressure is held back, and hidden, until the village can meet it.

## 1. Goal

**Blight is a lesson in not sowing everything to one crop; fire is a lesson in where a hearth stands.** Each is told before it
comes, drawn on the map while it lasts, and answered by something the player builds or chooses: the other crop (and, late, crop
rotation) for blight; a well within reach, a gap between buildings and a stone house for fire. **Neither ever ends a village**
— measured (§4), a blight kills nobody, and the fire that would is refused by name (§5.2).

## 2. Pillars, and what would break them

- **Legibility (§1.1) and gate item 6.** Each warning sentence is in this spec (§5.1.3, §5.2.3) before any code. A blight names
  its crop and the farm card says how many tiles it will take; in a dry summer the card of every hearth with no well near says it
  could burn; a fire and its ruin stand on the map until the builders raise it again.
- **Meditative pace (§1.2), no combat (§1.3).** ⛔ **Not a firefighting minigame.** Nobody is sent, nothing is clicked while it
  burns: the outcome is decided by where the wells and the buildings already stand, the way drought's is decided by where the
  field lies. A blight is told a season before the sowing; a fire's risk is told a season before the summer.
- **§0.1, *no unforeseeable punishment*, and *recoverable by design*.** Measured: a fire allowed to run through the village's
  middle takes the log piles and the woodcutter's hut with it, is never mended, and kills a village of 81 (§4.3). So it does not
  run (call 9), it never comes to a village with no builder (call 7), and nobody dies of it (call 11).
- **§2.3, traceable to a decision.** What a blight takes is the crop the player kept sowing after being told; what a fire takes
  is a hearth the player put out of a well's reach, and what it stood touching.
- **§2.7.** Crop rotation — the village's own worked-out knowledge — becomes worth something more than 15 % (call 5); a library
  can burn, as `tech-tree.md §5` designed (call 12).

## 3. What is already true (read off the code, `main` at `2e471c0b`)

- **Drought (W8 piece 1, D1011)**: `HarvestsRipened` counts autumns in which a field ripened; at three the dry years start —
  one in about eight, hashed, foretold at Spring's first day (Winter's with a living graduate). `IsWatered(tile)` is the 6-tile
  reach of a standing well (2 of the river) — an index, never hashed. `WitheredTiles` lists a dry autumn's lost tiles until the
  frost; `LearnFromTheAutumn` learns nothing from a dry autumn. **All of it is reused.**
- **A farm sows one crop** (`Workplace.Grows`, W7), **read at the sowing** — so a change on the card before spring takes this
  year. Barley is learned when a forager finds it wild (`BarleyLearned`, D824); `barley.md §9.1`: *"W8 strikes a field only in a
  village that knows barley."*
- **Crop rotation** is technique 2 (+15 % crop yield, worked out by a master farmer after twenty years: *"has begun resting one
  field in three"*).
- **A ruin** (`building-condition.md`) is *closed* — a workplace takes no workers, a store takes nothing in (what is inside can
  still be fetched), a home shelters nobody and lights no fire — and stays on the map; the builders' repair site on it reopens it
  when finished (`Mend`). Condition is derived from two stamps (`RaisedAtTick`, `RepairedAtTick`).
- **Hearths**: homes burn firewood in winter (`HearthSystem`); the smithy, bakery, brewery, tavern and school are built round a
  hearth. **No building has a material**: the stone cottage and the manor are told apart only by their row (`HomeKind`).
- **A library's records** are the technique's *Established* state: burn them and a technique nobody living has mastered falls
  back to *Unknown* (`KnowledgeSystem`, the same path as a library pulled down).
- **There is no fire and no blight**, and nothing reads either word.

## 4. Measured — `tools/harness/ZzFire.cs` (D1015)

On copies of all 212 of his save folders (`%APPDATA%\Godot\app_userdata\bclone\saves`, copied to the scratchpad): **44
villages** by the newest save of each (the rest an older format `main` refuses), people p10 6 / median 12 / p90 72. **17 farm**
— those are the villages drought's gate opens for. Every fire and blight is posed from the test side (a building closed with a
repair raised on it — the ruin's machinery — and what it held emptied; ripe tiles set back to bare field), three or four years
stepped from the load against the same save undisturbed. ⚠️ The posed repair is the *repair* price, cheaper than a rebuild, and
gets no priority — so a real fire's mend would be slower than measured.

### 4.1 How his villages stand

| | all 44 | the 17 farming |
|---|---|---|
| Buildings that would burn (a roof, not a well/bridge/quarry/mine/fence/cemetery) | 1,048 | 685 |
| Homes that are stone (cottage or manor) | 222 of 331 (67 %) | 85 % |
| **Homes touching another building**, wall to wall or corner to corner | **26 of 331** | — |
| Homes with a well within 6 tiles (drought's ring) | 203 of 331 (median 59 %) | 182 of 260 (median 68 %) |
| **Other buildings with a well within 6 tiles** | — | **42 of 425** |
| The store holding the most food | median 27 % of the village's food (12 months of eating) | median 17 % (4 months) |
| A builder at work | 37 of 44 — **the 7 without are all founding villages of 5–10 people** | all 17 |

**What touches what.** Buildings *touching* (no gap) form tiny groups — the biggest in a village is 2–5, a granary beside a
fishing hut or a trading post on the bank, two log piles, a bakery by its granary. **With a one-tile gap counted as touching, the
village's middle becomes one block**: the biggest is a median 6 buildings, p90 21, max 30 — granaries, the warehouse, the
market, the log piles, the builder's hut, the smithy, the workshop, the library and the stone cottages round them. Homes stand
alone in both (a median home's block is itself).

### 4.2 Blight — posed at the first ripening, four years on

| The blight (posed) | Extra starved, the 17 farming | Food held after four years | Grain / bread lost |
|---|---|---|---|
| Every ripe tile of the main crop | **0** | median −3 % (p10 −11 %) | −11,802 / −2,680 |
| The same, **two years running** | **0** | median −3 % (p10 −16 %) | −25,672 / −3,820 |
| The same **in a dry year** (half the other crop's unwatered tiles too) | **0** | median −2 % | −12,447 / −3,180 |

254 of 345 ripe tiles were the main crop's. **Of the 17: 7 sow wheat only; 12 know barley, and of those only 2 still sow wheat
alone**; 5 do not know barley at all and would never meet a blight (`barley.md §9.1`). 7 villages know crop rotation. **A
blight, like a dry year, costs a harvest and the bread behind it, and kills nobody.** Grain is a median 10 % of all the food his farming
villages have ever produced, and they hold three years of food.

### 4.3 Fire — posed on the first day of summer (or winter), three years on

| The fire (posed) | Burnt | Extra dead, all 44 | In the 17 farming | Never mended |
|---|---|---|---|---|
| **Runs through one-tile gaps** from a hashed hearth, summer | 106, 61 of them homes | **+107** (92 cold, 19 starved) | +80 | 10 villages |
| — from the hearth whose block holds the most food | 343, 102 homes | **+547** (316 cold, 240 starved) | +465 | 24 |
| — the same, what was inside kept | 343 | +298 | +249 | 24 |
| **Leaps to touching buildings only**, from the food-richest hearth, summer | 59 | +34 — 30 of them in the 7 builderless villages | **+4** | 10 (7 builderless) |
| **One building only**, a hashed hearth, summer | 44 (42 homes) | +32 — **30 in the 7 builderless villages, +2 elsewhere** | **+4** net (7 starved, all from the burnt families) | 8 |
| One building only, **winter** | 44 | +59 — 27 builderless, **32 in 10 villages with builders** | +3 | 12 |
| The fullest store alone, its food lost, summer | 44 | −1 | 0 | 7 (builderless) |
| The fullest store alone, winter | 44 | +20 | +1 | 8 |

**So:**

- ⛔ **A fire that runs through the village's middle is a village-killer.** Ashbourne (81 people), the fire started at the hearth
  whose block held the most food, lost 34 buildings — 18 homes, its granaries, **both log piles and the woodcutter's hut** — and
  died to the last soul; with the food kept it died all the same, *8,247 food in its ruined stores*: with no logs left, not one
  of 34 repairs could start (31 still in ruins three years on), and 38 people slept in the open. That is the state §0.1 calls
  *"the one genuinely uncozy state this design can produce"*, made in one summer. **Refused** (call 9).
- ⛔ **A village with no builder cannot mend anything**, and a burnt home there is a family in the open for good: 30 of the 7
  founding villages' 47 people froze. **Refused** — fire never comes to a village with no builder at work (call 7).
- ⛔ **A home burnt going into winter kills even where there are builders** (32 dead in 10 villages, a burnt family outdoors
  until the mend, ~100 days). A summer fire is mended in a median 53 days (p90 111) — mostly before the frost. **Summer only.**
- ⛔ **A burnt family can starve beside full granaries** — its larder burnt and its home closed, it has nowhere to carry food to:
  after a one-building summer fire, 7 starved in four farming villages of 42–81 people, **every one of them from the family whose
  house burnt**. Nobody dies of a
  fire (call 11).
- ✅ **One building in summer, in a village with builders, costs about nobody** (+2 net in the 37, the starved all from the
  burnt families — call 11 closes it); a fire that leaps only to what *touches* it reaches 1.1–1.3 buildings on average. **The fullest granary burning costs a median 29 % of the food held
  and nobody's life** in summer. *That is the fire this spec builds: a building, its contents and a season of the builders' time
  — seen, mended, and remembered.*
- **The library** (`ZZ_ARM=library`): 15 villages hold 41 records, never two copies of one; burning the fullest library in each
  would send **10 techniques back to Unknown** across all of them (0–3 a village) — the ones nobody living has mastered.

## 5. The design — as recommended (each number a call in §9)

**Two builds in turn, one spec (call 1): blight first, then fire.** Blight is small — drought's gate, warning and ripening hook
with one new picture. Fire is the larger: a new way for a building to fall, the family's care, the library. Each is played and
merged before the next.

### 5.1 Blight (build A)

1. **When** (call 2): only in a village that **knows barley** (`barley.md §9.1`) and whose farms have ripened **three autumns**
   (drought's `HarvestsRipened`); nothing of blight shows before then. Then **about one year in twenty** (D1314; one in ten until then) — the first a hashed
   2–4 years after the gate, each next 16–24 after the last (8–12 until D1314); **never two running** (call 6) and **never within
   `bad_years_apart`, 4, of a dry year**, last or next (*never in a dry year* until D1314): the blight waits until it is four past it, before
   it is told, so three ordinary harvests stand between any two bad years and a told blight always comes. Decided by a hash
   of the seed and the year (`NameHash`), never an `Rng` draw. `SimWorld.NextBlightYear`, saved and hashed only when set.
2. **Which crop, how bad** (calls 4–5): the crop **most of the village's farms are set to grow** when it is told (ties to the
   lower crop id). At the ripening **every ripe tile of that crop blackens** — bare `Field` at once, its crop id kept, worth
   nothing — listed in `SimWorld.BlightedTiles` until Winter's turn so the view draws it. **Where crop rotation is known, half**
   (by hash): *"the rested fields held."* A blighted autumn teaches the farm nothing (drought's `ADryAutumn` rule).
3. **⭐ Foretold** (call 3) — **at Winter's first day**, a season before the sowing, with its moment: *"Word has come up the
   valley: there is rust in the lowland wheat, and the old ones say it will be in ours by harvest. Wheat sown this spring will
   blacken in the field; barley will stand."* **A season sooner — at the Fall turn — with a living graduate** (D753 B(ii)), as
   drought. Said again on every farm's card until the frost — *"Blight is coming to the wheat: 86 tiles of wheat here will blacken
   at the harvest. Set this farm to barley before spring and it will stand."* — and on the strip, a *Blight* chip. At the
   harvest: *"The blight blackened 52 tiles of wheat at the Brookfield farm; the barley at the Low farm stood."*
4. **The answer**: set a farm to the other crop on its card before the spring sowing (built, W7) — or keep two farms on two
   crops always, so one blight takes half; late in a village's life, crop rotation halves it as well.

### 5.2 Fire (build B)

1. **When** (call 7): **only in a dry year's summer** — the summer drought has already told — so the first fire cannot come
   before drought's gate, and **never in a village with no builder at work**. Nothing of fire shows before the first dry year.
2. **Where it starts, and the well** (call 8): **one fire each dry year**, on a hashed day of summer, at a hashed building that
   **keeps a fire** — a wooden home, the smithy, the bakery, the brewery, the tavern, the school. **If a standing well lies within
   12 tiles of it** (6 until D1099; drought's ring, the same `IsWatered` reach and the same number), the neighbours put it out: the building is
   **scorched** — worn, a repair raised, nothing inside lost. **If not, it burns down.**
3. **⭐ Foretold** — the dry year's spring warning gains a sentence: *"… and the thatch is dry as tinder. A hearth with no well
   within 12 tiles could burn this summer."* Through a dry spring and summer every building that keeps a fire and has no well in
   reach is **marked on the map** and its card says *"No well within 12 tiles — in this dry summer a spark here would burn it
   down."*; placing a well shows its 12-tile ring over the buildings as well as the fields (six and 6 until D1099,
   `drought.md §5.3a` — the words read the config). At the fire, a moment: *"Fire at the
   Brookfield smithy! It burned to the ground, and the warehouse against its wall caught too. The builders will raise them
   again."* / *"Sparks caught the thatch of the bakery, but the well was near and the neighbours put it out."*
4. **What burns, and what spreads** (call 9): a building that burns down is **fallen in at once** (closed, as a ruin), **what was
   inside it is lost** (a store's goods, a home's larder and firewood, a workshop's stock), and the builders **raise it again at
   its full price, ahead of all other mending**. **It leaps to any building touching it** — wall to wall or corner to corner —
   **unless that one has a well within reach**, and **no further**: one step, never a chain. **A one-tile gap is a firebreak.**
5. **Stone** (call 10): **a stone cottage or a manor does not burn** — a house tier's third payoff (after warmth and wear). As a
   data flag on the building row (`burns`), false also for the well, bridges, the quarry, the mine, fences and cemeteries.
   ⭐ **And the roof (7H, D1255, `materials.md §5.5`):** a building that would burn, re-roofed by the builders in **slate or roof
   tiles**, never burns again — no fire starts there, none leaps to it, and no dry spring marks it at risk. The second answer
   beside the well; *thatch* is every roof that has not been re-roofed. The roof is forgotten when the building comes down, and
   carried with it when it is moved. ⭐ **Since D1274 (`materials.md §13.1`) only slate never burns** (`roof_never_burns`): a roof
   of tiles wears a third as fast instead, and burns as thatch does.
6. **The family** (call 11): **nobody dies in a fire**, and a family whose house burns is **taken in by the nearest household
   with a bed free** — they eat from its larder and sleep under its roof — until their own is raised again; with no room
   anywhere, the village's stores feed them where they lie and the hearth beside them warms them. ⛔ Never cold, never hungry, for
   a fire.
7. **The library** (call 12): a library that burns **loses its records**, and a technique nobody living has mastered is
   forgotten (`tech-tree.md §5`: *"one bad night can undo three generations of recording"*). A library keeps no fire, so it burns
   only by touching a hearth that burns with no well near — which its card says in a dry year.

### 5.3 How they show (the art lane's — §8)

A blight's winter is a chip and a line on each farm's card; its harvest is **blackened tiles** among the gold. A dry summer
shows **a mark on every hearth at risk**; a fire is a building **burning** for its day, then **burnt** — its own ruin, not the
dashed edge of one fallen in by age — until raised again; a scorched building is **sooted**.

### 5.4 Determinism, the hash, saves, goldens

Every choice — which year, which crop, which building, which day, which tiles under rotation — is a hash of the seed, the year and
a salt (`NameHash`), never an `Rng` draw, so neither reshuffles anything else. New state (`NextBlightYear`, `BlightToldFor`,
`BlightCrop`, `BlightedTiles`, `FireDoneFor`, a burnt building's stamp, a household taken in) is saved as optional keys and
hashed behind its own tag only once set (drought's shape, D1011) — **no save format bump**. Derived (never hashed, D335): the
hearths at risk. **`blight_*` and `fire_*` off in code, on in the shipped data** (D955's rule), posed on in their own guards. A
shipped golden that farms fifty years may meet a blight or a fire and move once — proved and re-pinned in its own commit if so. *(Blight moved one — the Phase Five golden, both its hashes — re-pinned in the build commit itself so no commit is left red, as drought's was (D1011), and proved by ablation: `blight_after_harvests` 0 gives both old values back exactly — D1017.)*
**His saves load as they are; no new game is needed.**

### 5.5 What they must not do

Kill anybody, ever (a blight by hunger, a fire by flame, cold or a burnt larder); come to a village with no builder; burn in
winter; run through the village (more than one step); come unforetold; blight a crop the village was not told of; come in the
same year as each other twice-over (a blighted dry year is allowed only by call 6's answer); draw an `Rng` value; move a flow
field beyond what a closed building already does.

## 6. Tests (TDD, each red-checked, D326)

**Blight:** no blight before barley is known and three harvests ripened, the gate saved; the year is the hash's — never within
four years of a dry one, never two running, the spacing within 16–24 but for that wait (D1314; 8–12 and never in a dry year until then); told at Winter's first day (Fall's with a graduate), naming the crop most farms
grow, never without the year following; at the ripening every ripe tile of that crop blackens and none of the other's, half where
rotation is known; a blackened tile yields nothing, teaches nothing, and is bare `Field` with its crop kept at Winter's turn; save
→ load → hash equal through a told and a blighted year; the shipped valley farming fifty years — nobody starves for blight.

**Fire:** none outside a dry year's summer, none with no builder at work; one a dry year at a hashed hearth; within 6 tiles of a
well it is scorched (a repair, nothing lost), beyond it burns (closed, emptied, a rebuild at full price first in the queue); it
leaps to touching buildings only, not past a one-tile gap, not to one in a well's reach, never two steps; a stone cottage or manor
never burns; nobody dies of it — the family taken in, fed and warm, and back in its house when raised; a burnt library loses its
records and a technique nobody living knows; save → load → hash equal before, during and after a fire; the shipped valley fifty
years — nobody dies for fire.

## 7. Build order (one step a commit) — after his answers

**A. Blight** — 1 the gate and the year; 2 the warning (moment, log, the cards' line, the chip); 3 the ripening (blackened tiles,
rotation's half, the harvest's sentence); 4 the view's stand-ins; 5 measured again with the real code on his saves; 6 his play on
labelled saves (a village told of a blight, one farm on wheat and one on barley). **Merged at his word before B starts.**

**B. Fire** — 1 the `burns` flag and the burnt stamp (closed, emptied, rebuilt first); 2 the family taken in; 3 the fire's year,
day and building, the well's ring, scorched or burnt, the one-step leap; 4 the warning sentence, the at-risk mark and the cards;
5 the library; 6 the view's stand-ins; 7 measured again on his saves; 8 his play (a dry spring with a hearth at risk; one with a
well beside it).

## 8. ⭐ What the art lane will draw (D774)

**Blight (build A):** ✅ painted by the art lane (A380, `specs/blight-art.md`): the tile on the fields' layer, the face, the chip.
- **A blighted field tile** — rusted, blackened stalks among the ripe gold (wheat and barley), autumn of a blight year only —
  distinct at a glance from drought's brown *withered* tile (`SimWorld.BlightedTiles`, beside `WitheredTiles`).
- **The warning's moment face** (`MomentMark.Blight`, on `ArtAwaited` as `moments/blight`) and **the strip's *Blight* chip** icon.

**Fire (build B):** ✅ painted by the art lane (A385, `specs/fire-art.md §6`): burning in two phases with its light, burnt, scorched, the seal on a hearth at risk, the face.
- **A building burning** — fire and smoke over any burning footprint, the day it burns (one picture that fits every size and
  kind, not one per building).
- **A burnt building** — charred timbers on its footprint until it is raised again, readable as *burnt*, not as the dashed edge of
  a ruin fallen in by age (`building-condition.md §6`). One per footprint size is enough.
- **A scorched building** — soot on a building the well saved, until mended.
- **The at-risk mark** — a small sign on a hearth with no well within reach, in a dry spring and summer only; and the well's ring
  (drought's) drawn over buildings while a well is placed in a dry year. ⚠️ It must not read as a selection or a zone.
- **The fire's moment face** (`MomentMark.Fire`, `moments/fire`).
- **A family taken in** — no new figure; the household card says where they sleep.

**What the view will key on (names as specced; blight's final at D1017 — as below, plus `SimWorld.BlightLineFor(farm)`, and the
*Blight* chip is the dry year's own strip label, one chip for both since they never share a year):** `SimWorld.BlightNow`, `BlightForetold`, `BlightCrop`,
`BlightedTiles`; `SimWorld.FireAtRisk(building)` (derived: a dry spring or summer ∧ keeps a fire ∧ `burns` ∧ no standing well
within `drought_well_reach_tiles`); a building's `BurningOn` day and burnt / scorched stamps; `MomentMark.Blight` and `.Fire`.
**No new good, trade or villager state.** Mock blight on a farming save with a blight posed (§7 A6 hands one over); fire on a
dry-year save (`dry-year-hollowmere` already starts one).

## 9. ✅ Joe's calls — in plain words, each with a recommendation — ALL AS RECOMMENDED (D1016, *"All as recommended"*)

1. **Two builds, one spec.** **(A) Blight first, then fire, each played and merged before the next — recommended.** Blight is
   small and leans on drought's machinery; fire is bigger (a new way for a building to fall, a family's care, the library).
   **(B)** Fire first. **(C)** Both in one build.
2. **⭐ When the first blight can come (your W6 note).** **(A) Only once the village knows barley and its farms have brought in
   three harvests — and nothing about blight shows before then — recommended.** Barley's the answer, so a village without it is
   never asked (`barley.md` promised this); five of your 17 farming villages don't know it and would never meet one. **(B)** At the
   same gate as drought, barley or not — a village that can't answer it loses its wheat.
3. **How it's told.** **(A) At Winter's first day, a season before the spring sowing, naming the crop — and a season sooner with
   a living graduate — recommended.** You'd see the warning, every farm's card says how many tiles it'll lose, and you can switch
   a farm to barley before spring. **(B)** At Spring's first day — too late to switch this year; the answer is only for next time.
4. **Which crop and how bad.** **(A) The crop most of your farms grow; every ripe tile of it blackens and gives nothing —
   recommended.** Measured: kills nobody, even two years running or on top of a dry year; costs the harvest and the bread behind
   it (food held −3 % after four years). **(B)** Half of it.
5. **Crop rotation.** **(A) Where crop rotation is known (a master farmer of twenty years), a blight takes half — recommended.**
   It's the technique the row names, and it makes *"resting one field in three"* mean something. **(B)** No effect: one answer,
   the other crop.
6. **How often.** *(Chosen (A) at D1016; 16–24 apart, four clear of a dry year, since D1314.)* **(A) About one year in ten — 8 to 12 apart, never in a dry year, never two running — recommended.** One
   pressure a year, legible. **(B)** Rarer. **(C)** Allowed in a dry year too (measured harmless, but two warnings at once).
7. **⭐ When the first fire can come.** **(A) Only in a dry year's summer, and never in a village with no builder at work —
   recommended.** So fire waits for drought's gate (three harvests) and hides until then, comes when drought has already warned
   you, and never where nothing could rebuild. Measured why: in the seven founding villages with no builder, one burnt home froze
   30 of their 47 people. **(B)** Its own clock, any summer, once the village has a builder.
8. **Where it starts and what a well does.** **(A) One fire each dry year, at a building that keeps a fire (a wooden home, the
   smithy, bakery, brewery, tavern, school); with a well within 6 tiles it's put out and only scorched, without one it burns down —
   recommended.** Same 6 tiles as drought, so one ring answers both; today 68 % of your farming villages' homes have a well that
   near, but only 42 of their 425 other buildings — so the lesson is *a well by the workshops and the granaries*. **(B)** A well
   doesn't stop it starting, only spreading. **(C)** One fire in every *other* dry year.
9. **⛔ How far it spreads (the firebreak).** **(A) It leaps once to any building touching it — wall to wall or corner to corner —
   unless that one has a well near; never further. A one-tile gap is a firebreak — recommended.** Measured: allowed to run through
   one-tile gaps, a fire took Ashbourne's whole middle — 34 buildings, 18 homes, the log piles and the woodcutter's hut — with no
   logs left nothing was ever rebuilt, and all 81 died *with 8,000 food in the ruins*. Leaping only to touching buildings, it
   reaches 1.1–1.3 buildings.
   **(B)** It never spreads — then there's no firebreak to learn.
10. **Stone.** **(A) A stone cottage or manor doesn't burn — recommended**: the house tier's third payoff, and 85 % of your
    farming villages' homes are stone already, so fire falls on the workshops and the wooden homes. **(B)** Everything with a roof
    burns.
11. **⭐ Nobody dies of a fire.** **(A) A burnt-out family is taken in by the nearest household with a bed free — fed and warm —
    until its house is raised again, and the burnt building is rebuilt ahead of other mending — recommended.** Measured why:
    today a family whose house falls stays outdoors and can't fill a larder, so it freezes or starves (32 dead after a winter
    fire in villages *with* builders; after a summer one, the only deaths were burnt families going hungry). **(B)** Let it cost lives, as a hard winter can.
12. **The library.** **(A) A library that burns loses its records — a technique nobody living knows is forgotten — recommended**,
    as the tech tree was designed: on your saves a burnt library would lose 0–3 such techniques. It only burns if it stands
    touching a hearth with no well near. **(B)** The books are carried out; the building burns, the records don't.

**And, as drought: no new game** — your saves load as they are; I'll hand you labelled saves to watch each. *(Your flood idea,
D913, stays on the ideas list.)*

## 10. ✅ Build A, blight — as built (D1017)

**Built as §5.1 and §9 say, test first** (`BlightTests`, 15 facts). Names as they landed:

- **Data** (`sim.config.json`, all off in code, on in the shipped data — D955): `blight_after_harvests` 3 (drought's count,
  `HarvestsRipened`, now counted while either is on; the validator refuses it below `drought_after_harvests`, so a blight is never
  told for a year drought then makes dry), `blight_first_floor_years` 2 + `blight_first_spread_years` 2 (the first 2–4 years after
  the gate), `blight_years_between_floor` 16 + `blight_years_between_spread` 8 (16–24 apart; 8 + 4 until
  D1314), `bad_years_apart` 4 (D1314; dry years must stand at least twice it apart), `blight_rotation_spares_percent` 50.
- **State** (`SimWorld.Blight.cs`): `NextBlightYear`, `BlightToldFor`, `BlightCrop`, `BlightedTiles` — optional save keys
  (`next_blight_year`, `blight_told_for`, `blight_crop`, `blighted_tiles`) and hashed behind `BlightTag` only once the gate has
  opened, so every fixture and every village not yet knowing barley hashes as before. Derived: `BlightOn`, `BlightShown`,
  `BlightNow`, `BlightForetold`. Which year, and which tiles rotation holds, are `NameHash` (salts 18 and 19).
- **The gate** opens at the first ripening that finds barley known and three harvests counted. **Never in a dry year**: a blight
  about to be told for drought's year is put off one year *before* it is told (dry years are six apart), so a told blight always
  comes. Drought's hooks split so each runs on its own switch (`AtTheRipening` / `AtTheFrost` call both, drought first).
- **Told** at the frost (Winter's first day), or at the Fall turn with a living graduate (`TheGraduateWhoReadsTheYear`, drought's),
  naming `TheCropMostFarmsGrow()` (ties to the lower id): *"Word has come up the valley: there is rust in the lowland wheat, and
  the old ones say it will be in ours by harvest. Wheat sown this spring will blacken in the field; barley will stand."* — plus
  *"Where the fields are rested in turn, about half will hold."* where rotation is known. `MomentMark.Blight` (8).
- **The ripening** (after drought's): every ripe tile of the struck crop is bare `Field`, crop kept, listed — the rested fields'
  share held where rotation is known; the log says it farm by farm (*"The blight blackened 13 tiles of wheat at …"*, *"The barley
  at … stood."*). **A farm it struck learns nothing that autumn** (`ABlightedAutumnAt`, beside drought's rule); a farm it missed
  learns as ever. The frost clears the tiles and sets the next.
- **The view's stand-ins** (the art lane's to paint, §8): the farm card's line (`BlightLineFor` — before the sowing *"Blight is
  coming to the wheat: every tile of wheat this farm sows will blacken at the harvest. Set this farm to barley before spring and it
  will stand."*, once sown *"Blight is in the wheat: the 16 tiles of wheat here will blacken at the harvest."*, and on the other
  crop's farm *"…this farm's barley will stand."*). ⚠️ **Two false cards caught before they reached him**: a first draft counted
  the farm's whole ground — 47 tiles on his Millbrook, where the farm sowed 16 — so before the sowing the card now names no number
  it cannot know; and the farm's crop was read off its first standing tile (`CropStandingAt`), which would have called a field
  changed mid-sowing *barley* while its wheat blackened — it now counts the struck crop tile by tile; the strip's chip, *Blight coming* / *A blight year*, with the crop in its tooltip; the
  blackened tiles drawn rust-dark with black stalks; a rusted-field glyph for the moment, `moments/blight` on `ArtAwaited`. The
  probe's `blight:` line poses it.
- **Measured again with the real code** (`ZzFire`, arm `real` against `base` with `ZZ_NOBLIGHT=1`, four years, twice and
  byte-identical): on his 18 farming villages, the 13 that know barley — the warning unheeded, every farm left on its crop —
  **nobody starved and nobody froze**; three more died of other causes across the 13 as the runs drifted apart; food held a median
  ±0 % (−14 % to +18 %). The real code gives back D1015's posed blight to the unit on the same save (Millbrook: 16 tiles of 25,
  grain 4,292, food 13,266).
- **Red-checked** (D326): 18 mutants of the sim, 21 reds, every one at least one; three scored zero at first and their guards
  were mended — the harvest count (a guard with barley known from the founding,
  `BarleyKnownFromTheStartStillWaitsForTheThirdRipening`), the struck farm's lesson (the fixture's farms have no hands, so neither
  farm could learn either way; the autumn's record is now posed), and the card's crop check (the pose's farm held one crop; a tile
  of barley now sits in its wheat). The probe's `blight:` line: 1 mutant, 1 ⛔.
- **For his play:** `blight-millbrook` (the list shows *Millbrook — Fall, Year 41 · blight-millbrook*) in his saves folder — Millbrook three days before winter, one farm on wheat and one on barley, a blight
  due next year and not yet told. ⚠️ **No new game** — his saves open as they are; a village that knows barley and has ripened
  three autumns opens its gate at its next ripening and meets its first blight 2–4 years on.

## 11. ✅ Build B, fire — as built (D1021)

**Built as §5.2 and §9 say, test first** (`FireTests`, 18 facts). Names as they landed:

- **Data** (`sim.config.json`; off in code, on in the shipped data — D955): `fire_in_dry_summers` true. It needs drought's dry
  years (`FireOn` = the flag ∧ `DroughtOn`). Two flags on every building row, set by the shipped data (`WithTheShippedFire`):
  `burns` — everything but the stone cottage and manor (call 10), the well, both bridges, the quarry, the mine, the pasture fence,
  the three cemeteries, **the town hall, the builder's hut and the open stockpile** — and `keeps_a_fire` — a wooden home, the
  smithy, the bakery, the brewery, the tavern, the school.
- **State** (`SimWorld.Fire.cs`): `FireDoneFor` (the dry year whose fire has come, or was passed over), `FireMarks`
  (`FireMark(Site, AtTick, Scorched)` — a building burnt or scorched, until mended), `TakenIn` (a burnt-out household → its host),
  and a rebuild site's `ConstructionSite.AfterAFire`. Optional save keys (`fire_done_for`, `fire_marks`, `taken_in`,
  `after_a_fire`), hashed behind `FireTag` only once any is set — **no save bump, no new game**. Which day (`FireDayThisYear`)
  and which hearth are `NameHash` (salt 20). Derived, never hashed (D335): the hearths at risk and what touches them, an index
  rebuilt on `StandingGeneration` / `TerrainGeneration`.
- **When** (call 7): `FireAtTheHour`, from `ClockSystem` each tick with anybody alive — a dry year's summer, on its hashed day,
  once; **no builder at work** (a builder's hut standing, open, with a worker — `ABuilderAtWork`, asked once a tick) **and the
  summer passes with none**.
- **The well** (call 8): a standing well within drought's 12 tiles (6 until D1099, `drought.md §5.3a`; or the river within 2 — drought's own `IsWatered`) of any tile
  of the hearth — **put out**: a repair raised at the repair price, nothing inside lost, a sooted mark, the moment *"Fire put
  out"*. Otherwise **burnt down** (call 9): closed by the flag a ruin uses (`HomeClosed`, `Closed`), everything inside emptied,
  workers released, a repair already on it retired, and **raised again at full price ahead of all other mending**
  (`AfterAFire` sorts first in the queue). It leaps **once** to every building whose footprint touches the burning one's — wall to
  wall or corner to corner — unless that building has a well near; never on from those. The moment, `MomentMark.Fire` (9):
  *"Fire at the Forester household's house! It burned to the ground, and stockpile 2 against it caught too. The well kept the
  bakery from catching. The builders will raise them again before any other mending."*
- **The family** (call 11): taken in by the nearest household with a bed free (living + lodgers + them within its house's
  capacity) — **or, with none anywhere, the nearest, crowded in**. `HouseKeptBy` is where it sleeps, eats, fetches food to and
  carries food home; the host's larder target counts the lodgers; a family taken in asks no larder room and no firewood of its
  own. A household whose own guests it was hosting burns re-lodges them. `Mend` clears the mark and sends the family home
  (*"The Forester household are back under their own roof."*).
- **The library** (call 12): a burnt library loses every record, named in the moment.
- **Foretold**: the dry year's warning (both — the graduate's at the frost and the thaw's) gains *"And the thatch is dry as
  tinder: a hearth with no well within six tiles could burn this summer."* (12, the config's, since D1099) while a builder is at work. Through a dry spring and
  summer until the fire, `HearthsAtRisk` / `FireAtRisk(site)` and `FireCouldReach(site)` — a hearth with no well near, and a
  building touching one with none near itself.
- **The view's stand-ins** (the art lane's to paint, §8): the cards' line in the wear line's place, amber (`FireLineAt`, and the
  household card's `FireLineFor`) — *"No well within six tiles — in this dry summer a spark here would burn it down."* (12 since D1099), *"It
  stands touching a hearth with no well near — in this dry summer a fire there would take it too."* (a library's: *"…would take
  its records too."*), *"Burnt down in the fire — the builders will raise it again before any other mending."*, *"Scorched by a
  fire the neighbours put out — the builders will mend it."*, *"Burnt out of their house — taken in by the Bramble household
  until it is raised again."*; `VillageMap.DrawTheFire` — a small flame on every hearth at risk (`FireRisk` `#e8742a`), a
  building burning for its day (`FireBurning`), charcoal with a cross until raised (`FireBurnt` `#2a2420`), soot where a well saved
  it (`FireScorched`); `MomentGlyph`'s `Fire` case; `moments/fire` on `ArtAwaited`. ✅ **Painted since A385** (`fire-art.md §6`): the fire in each building's own place in the roof pass, the seal in `DrawTheFire`; the tile stand-ins stay only with the watercolour off; `moments/fire` off `ArtAwaited`. The probe's `fire:` line poses a household
  burnt out and taken in, and the store scorched.
- **Judgement calls not in §5.2, his to overrule:** (a) **the builder's hut does not burn** — burnt, nobody could raise it again;
  (b) **the town hall does not burn** — it has no closing; (c) **an open stockpile does not burn** — it has no thatch and costs
  nothing, so a burnt one could never be raised again: measured, one stood three years with nobody sent (wear already passes it
  by); (d) **"crowded in"** at the nearest house where §5.2.6 said *"the stores feed them where they lie"* — one rule for every
  family, and the house's hearth is a hearth; (e) a neighbour a well spares is **untouched**, not scorched; (f) a building's
  repair already under way burns with it and the rebuild takes its place; (g) **no well-placement ring over buildings** —
  drought already rings every standing well through a dry year, and the at-risk flame says which hearths lie outside them.
  *(void — since D1022 drought rings nothing by itself: the ring is Settings' **show well coverage** tick, off by default, Joe's
  call. The at-risk flame still says which hearths lie outside a well's reach.)*
- **Measured with the real code** (`ZzFire` arm `realfire` against the same with `ZZ_NOFIRE=1`, three years, on copies of his
  saves — 46 villages): a dry year posed told for the coming summer in every one. **39 fires** — the 7 others had nobody at work
  as a builder on the day, and their summer passed with none — **31 buildings burnt, 12 scorched; 16 families taken in, every one
  home again by the end. Starved 10 against 10, froze 0 against 0, dead 49 against 50**: the 4 dead of families taken in die in
  the run without fire too (a five-person founding village starving either way, and age). One building still marked at the end —
  a scorched house in that same starving village, its repair never reached. ⚠️ **Caught by the measurement: a burnt stockpile
  stood three years unraised** (Millbrook-brook-meadow) — a pile costs no work, so no builder was ever sent; **piles no longer
  burn**, and a guard says every row that burns costs work to raise again.
- **Red-checked** (D326): 35 mutants of the sim written, 34 built (one left `ClearTheFireAt` unused, refused by the build, and
  was replaced by two inside it). First pass: 22 red (31 reds), **11 zero**. Mended: the well that spares a neighbour (the guard
  returned early when no tile fitted — the bound asked for more than the reach; it must find one now), a workplace emptied (a
  new guard), the rebuild ahead of a site already queued (with no other site standing the rank guard read true of nothing), the
  lodgers counted, the risk in a dry autumn (a save from before fire, loaded then), the risk after the fire (posed come), fire
  needing drought, a burnt host's guests re-lodged, and the two halves of the mend (marks, home) — each now red. **Two zeros kept
  and written down:** *the roomiest before the nearest* (the fixture has two houses, so a burnt-out family has one possible host
  — the order needs three) and *eating from the host's larder* (no guard poses a taken-in family's meal; `HouseKeptBy` itself is
  guarded at the door, `HomePoint`, and in the larder's target). 32 of 34 red, 42 reds.
- **For his play:** two saves in his saves folder, both his Hollowmere (`dry-year-hollowmere`) three days before the dry year's
  spring — the list shows *Hollowmere — Winter, Year 84 · fire-hollowmere* and *· fire-hollowmere-well*. In `fire-hollowmere`
  the warning comes at Spring's first day with the tinder sentence, two hearths are flamed on the map (the smithy's card: *"No
  well within six tiles…"*), and on Day 26 of Summer **smithy 1 burns with workshop 1 against it**; both are raised again by
  Day 18 of Fall, nobody dies. In `fire-hollowmere-well` a well stands beside the smithy (raised the game's own way, nothing else
  touched): one hearth flamed, and the same day the smithy is **scorched, put out**, mended six days on. ⚠️ **No new game** — his
  saves open as they are; a village meets its first fire in its first dry summer with a builder at work.

## 12. ✅ What's here on a spoiled field (D1096, Joe 2026-12-06)

> *"the whats here window should say what's happening with spoiled crops"* — over a blackened tile in a blight year, What's here read
> *"Ploughed field, bare. It will be sown in spring."*

The field's sentence is the sim's, `SimWorld.SayTheField` (`SimWorld.FieldWords.cs`), read by `DescribeBareGround` for ploughed, sown and
ripe ground. It reads the state §10 and drought keep — never a list of its own:
- a tile in `BlightedTiles`: *"Blighted — the wheat here blackened in the field at the harvest and gave nothing. The frost will clear it,
  and it will be sown again in spring."*
- a tile in `WitheredTiles` (drought): *"Withered — the wheat here dried in the field in the dry year and gave nothing. The frost will
  clear it, and it will be sown again in spring. A field within 12 tiles of a well ripens whole in a dry year."* (the reach the config's);
- in spring and summer, a sown tile of the crop a told blight strikes: *"… But blight is in the wheat: it will blacken at the harvest."*
  (*"about half of it, where the fields are rested in turn"* where rotation is known);
- in spring and summer of a dry year, a field tile out of a well's and the river's reach: *"… A dry year, and this ground is not within
  12 tiles of a well or by the river: what grows here may wither before the harvest."*
- otherwise as before, a sown or ripe field naming its crop: *"A sown field of barley. It will stand ripe in autumn."*

Guards: `FieldWordsTests` (3); the probe's `blight:` line reads What's here on a posed blackened tile. 6 mutants, 6 red.

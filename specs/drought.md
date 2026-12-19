# Spec: Drought — W8, piece 1 (then fire and blight, piece 2)

> 🔨 **§5.1 (D1314, 2026-12-19): dry years 12–20 apart, 6–10 until then, at Joe's word — on `slice/bad-years-rarer`, not merged.**
> ⭐ **§5.3a (D1099, 2026-12-07): the well's reach 6 → 12, the homes' own, at Joe's word — on `slice/play-notes-1206`, not merged.**
> **Status: ✅ W8 DONE — DROUGHT BUILT, PLAYED, MERGED (D1012) AND PUSHED (D1013); FIRE AND BLIGHT, ITS PIECE 2, MERGED (D1018,
> D1023) AND PUSHED (D1024); THE WELL'S REACH 6 → 12 (D1099, §5.3a) MERGED WITH JOE'S PLAY NOTES OF 2026-12-06 (`be28a095`).**
> *(Read "📏📝 MEASURED AND SPECCED" as this line's head, and piece 2 "claimed", until D1220, Phase 6's gate.)* **History:**
> 📏📝 MEASURED AND SPECCED (D1008, 2026-11-30) ON `slice/w8-drought` (claimed D1007, cut from `main` at
> `cc7541f6`); ✅ JOE'S TEN CALLS ALL AS RECOMMENDED (D1010, 2026-11-30, *"All as recommended"*, typed in this session);
> ✅ BUILT (D1011): steps 1–4 — the gate and the year, the warning, the ripening, the view's stand-ins — and 📏 step 5, measured
> with the real code on his saves (§4.4); ✅ step 6, PLAYED AND ⭐ MERGED INTO `main` AT HIS WORD (D1012, 2026-12-01, `5289a99a`), ⬆️ pushed (D1013). Piece 2, fire and blight: 🔨 claimed on `slice/w8-fire-blight` (D1014), its own spec `fire-and-blight.md`.** *(Read "Piece 2 … not started" until D1014.)* *(Read "▶️ step 6, HIS PLAY" until D1012.)* *(Read "🔨 BUILDING, §7's order" until D1011.)* *(Read "⏸️ TEN CALLS JOE'S … NOTHING BUILT" until D1010.)* Owner: Joe + Claude Code. Format per
> `METHODOLOGY.md §2`. The instrument is `tools/harness/ZzDrought.cs` + `drought.py` (§4), run on copies of his saves.
>
> Neighbours: `systems-complete.md §5.1` (W8's row), DESIGN §4 Phase 6 (*Drought*, *Fire and blight*; gate item 6),
> `water-need.md` (the well and the jar), `crops-and-orchards.md` (the field's year), `barley.md` (W7, the second crop),
> `health.md §7.11` (W6's lesson: fever held until 15 people, every sign hidden until then), `school-and-education.md §11.4`
> B(ii) (graduates hear a pressure sooner), `library-borrowing.md §5.5` (the almanac, kept for W8), `store-limits-by-trade.md`.

## 0. Joe's words

> *"for systems, start w8"* (2026-11-30, in the coordinator's session).

And the words this piece is held to, older than it:

> D656: *"move drought, fire, blight, and beer to phase 6."* DESIGN §4: drought is *"a dry year **foretold in spring**, a crop
> yield modifier shown on the map … **answered** by a well or irrigation (this phase's well)."* W6 (D989): health felt *"a
> little too difficult and complex at the beginning"* — so fever was held until the village had held 15 people, and every
> health sign hidden until the first fever.

## 1. Goal

**A dry year is a lesson in where a field goes, never a famine you could not have seen.** It is told before it comes; it is
drawn on the fields while it lasts; and one thing the player builds — a well in the field — saves the harvest it would take.
It is the first of the late-game pressures (DESIGN §4, *What maturity looks like* 1: *"W8 (drought) starts it"*).

## 2. Pillars, and what would break them

- **Legibility (§1.1) and gate item 6.** The warning sentence is in this spec (§5.4) before any code; the player sees the dry
  year on the map (parched fields, the green round a well, the withered tiles at harvest) and in the log, and the card says how
  many of a farm's tiles a well reaches.
- **Meditative pace (§1.2).** Told a whole season or more ahead; the answer is one building placed at leisure; nothing to rush.
- **§0.1, *no unforeseeable punishment*.** Measured (§4): as the game is built, a dry year **kills nobody** in any of his
  villages — the cost is a smaller harvest and a dip in the stores. A drought that reached the woods would kill small
  founding villages, so it does not (call 1) and it does not come before a village farms (call 6).
- **§2.3, traceable to a decision.** What a dry year takes is the harvest of fields the player put out of a well's reach.
- **⛔ Not "river moisture"** (DESIGN §4): no water moves, no passability changes, no flow field is cleared.

## 3. What is already true (read off the code, `main` at `cc7541f6`)

- **The field's year** (`CropSystem`): sown in spring, ripened at the Fall turn (`Sown → Ripe`, every tile), reaped in autumn
  at `crop_yield_per_tile` (67) × tool × vigour × paint, rotted at Winter's turn (or a few days in, with W5's standing crop).
  The farm learns how much to sow from what was left standing (`LearnFromTheAutumn`).
- **The well** is buildable from the founding (no gate), 10 logs and 15 stone, 1×1, five days' work; households draw their jar
  at the nearer of a well within `home_well_reach_tiles` and the river bank (`water-need.md`). **It fits in a field**: on his
  saves a well can stand on the middle tile of 24 of 25 fields (`CanBuildAt`).
- **The forage, the fish, the hunt and the pasture** are each their own yield (`gather_yield`, `fish_yield`, `meat_yield`,
  `hay_per_tile`); none reads the weather. There is no weather.
- **Graduates** (D753 B(ii)) were promised *"a village with living graduates hears drought, fire and blight sooner"* — the size
  of *sooner* this spec's to set. **The almanac** (D864–D865) was kept for W8.

## 4. Measured — `tools/harness/ZzDrought.cs` (D1008)

On copies of all 211 of his save folders (`%APPDATA%\Godot\app_userdata\bclone\saves`, copied to the scratchpad; 202 lived-in
saves open on `main`, **46 villages** by the newest save of each folder; the rest are older formats `main` refuses). The dry
year is posed from the test side (a reflection swap of the config, or tiles withered at the ripening — never the game's way),
stepped four years from the load against an unchanged arm on the same save.

### 4.1 What his villages are made of

| | |
|---|---|
| Villages (newest save each) | **46** — people p10 5, median 13, p90 78; median Year 17 |
| With a farm | **18** — none before Year 12 (0 of 76 saves at Years 2–11); 15 % at 12–16, 27 % at 17–25, 82 % at 26–40, 98 % past 40 |
| First farm raised | median **Year 20** (p10 10, p90 63) |
| With a well | 30; first raised median **Year 4.5** — wells come early, for water |
| Food held | **median 36 months of a year's eating** (p10 13, p90 68) — three years in store |
| Grain in a year's food (farmed) | **7–31 %**, median ~19 % (this autumn's harvest against last year's food) |
| One-crop (wheat only), of the farmed | **6 of 18**; barley learned in 13 of the 18 (for piece 2, blight) |
| Herds | none in any newest save — the pasture cannot be measured |

### 4.2 Where his fields lie — what already answers a dry year

Of **2,322 field tiles** in his farmed villages: within 5 tiles of a well **0 %**, 8 tiles 2 %, 12 tiles 12 %; within 2 tiles
of the river 6 %. **Today nothing waters his fields** — his wells stand by the homes, 8–25 tiles from a field's middle (median
17). So the answer is something the player does, not something he already has.

A field is 42–121 tiles (median 86). **One well in a field's middle** waters, at a reach of 4 tiles, 60 % of its tiles; 5,
88 %; **6, 98 %** (17 of 25 fields whole); 8, all. *One well a field, at six tiles, is the answer's size.*

### 4.3 What a dry year does — four years on from each save, against the same save undisturbed

| The dry year (posed) | Extra starved, 44 villages | Food held next spring, the 15 farmed | Bread, four years |
|---|---|---|---|
| Every field at half | **0** | −0.6 % | −15 % |
| Half of every field withers | **0** | −3.2 % | −10 % |
| Every field fails | **0** | −5.7 % | −23 % |
| Every field fails, **three years running** | **0** | — | — |
| Fields at half, three years running | **0** | — | — |
| Fields **and the woods** at half | **0** | −8.0 % (the unfarmed −7.3 %) | — |
| Fields and woods at half, three years running | **12**, all in 2 villages of 5–10 people **with no farm** | — | — |
| Fields and woods at a quarter, three years | **46**, in 7 villages of 5–12 people living on forage | — | — |
| Fields and woods at nothing, two years | **49**, in the same 7 | — | — |

**So:**

- ⭐ **A dry year that touches the fields kills nobody, anywhere, however hard or long.** His villages hold three years of food
  and the harvest is a fifth of a year's eating (a reading, not traced: the stock rows likely keep other trades working until
  they are met, D999, which would refill part of the gap). What it costs is **a harvest, the bread behind it, and a dip in the granary** — seen, not suffered.
- ⛔ **A dry year that touches the woods kills founding villages** — and only those: every death in every arm is in a village of
  5–12 people living on forage — six with no farm, the seventh (Ashbourne, Year 17) a farm four years old that had brought in
  250 wheat in all. That is exactly the beginning W6 found too hard (D989).
- **A fresh village is the same** (`OnEvery`, 24 foundings with a farm raised free): a dry harvest at Year 3, 6 or 10 — at half
  or at nothing — starved nobody.
- **The answer works on the tiles it reaches**: with today's wells (6 tiles) and the river (2), 22 of 324 ripe tiles were
  watered — 7 %; with a well in each field, ~98 % (§4.2).

### 4.4 📏 Built, measured with the real code (D1011) — `ZzDrought.OnSavesReal`

His 44 lived-in villages, ten years from each newest save, the shipped data against `drought_after_harvests` 0: **15 farming
villages met 17 dry years, every one foretold**; 175 of 376 ripe tiles withered at those ripenings (46 %); **starved 10 against
10**, alive 1,272 against 1,270; grain reaped −3 %; food held at the end within the noise (+3 %). A village that farms meets its
first dry year 4–6 years after the load (three ripenings, then 1–3 years) and a second within the decade in two of the fifteen.

## 5. The design — piece 1, as recommended (each number a call in §9)

### 5.1 Which year is dry

- **Never before the village farms** (call 6): the first dry year can come only once the village's farms have brought in
  **three harvests** — built as **three autumns in which a field ripened** (`SimWorld.HarvestsRipened`, counted at the Fall
  turn while drought is on; D1011: a ripening is one fact at one moment, where *brought in* would want a snapshot of the reap
  saved across the autumn). Until then nothing about drought
  shows — no overlay, no card line, no moment (W6's *hidden until the first fever*, D990).
- **Then about one year in sixteen** (D1314; one in eight, 6–10 apart, from call 5 until then — *"they should be rarer"*): the first a
  hashed 1–3 years after the gate opens; each next one a hashed 12–20
  years after the last (the nomads' clock, D563), **never two running** in this piece. Decided by a hash of the seed and the
  year — ⛔ never an `Rng` draw, so a dry year reshuffles nothing else (D18).
- `SimWorld.NextDryYear` (saved, hashed only when set — the carcass's optional keys, D1004, so **no save format bump**).

### 5.2 What a dry year does (calls 1–3)

- **The fields only.** At the Fall turn of a dry year, every ripe tile **out of reach of water** withers on a hash with chance
  `drought_withers_percent` (**50**): it goes back to bare `Field` at once (its crop id kept, as the winter's rot leaves it) —
  unreaped, worth nothing — and is remembered in `SimWorld.WitheredTiles` until Winter's turn, so the view draws it brown.
  *(Specced as a new `Terrain.Withered`; built as the list (D1011), because 29 sites read the field's terrain and every one would
  have had to learn a fourth state that means "bare" to all of them.)* The rest ripen as ever. ⛔ The woods, the river, the hunt, the pasture and
  the household's water are untouched.
- **A dry autumn teaches the farm nothing** (the held crop's rule, D1004): `LearnFromTheAutumn` returns early in a dry year
  (`ADryAutumn`) — its withered tiles left the field early and would read as a field brought in with time to spare, so the farm
  would sow *more* for the drought.
- **Watered:** within **12 tiles** of a standing well (6 until D1099, §5.3a), centre to centre (`drought_well_reach_tiles`), or within **2 tiles** of
  the river (`drought_river_reach_tiles`). A well raised any time before the ripening counts. Derived, never stored.

### 5.3 The answer

**A well in the field.** The same building, the same price; placing one shows its ring (12 tiles since D1099) over the fields while a dry
year is foretold or under way. No new building, no new trade, no water carried (call 4).
⚠️ **Since D1022 the ring is the player's alone** (Joe: *"it should be off by default and only the user should toggle it
on"*): Settings' *On the map* tick **show well coverage**, off by default, rings every standing well in any year; the game
never draws it by itself, a dry year included.

### 5.3a ⭐ The well's reach is the homes' — 12 tiles (D1099)

Joe, 2026-12-06 (note 6 of his play notes): *"the well should cover a radius of 12 tiles, same as homes"*. Said back with what it
does (D1094) and confirmed, 2026-12-07 (*"i agree on all of your other recommendations"*, read back to him and *"correct read"*).
`drought_well_reach_tiles` **6 → 12**, in the data and the code's default together, so a well waters the homes, keeps the fields
whole in a dry year and puts out a fire over **one ring**. The river's **2** is unchanged — his note named the well only.

Measured before it was typed (D1094, `tools/harness/ZzWellReach.cs`, the real `IsWatered` and fire reach on his 63 villages):

| | at 6 | at 12 |
|---|---|---|
| ripe field tiles kept whole in a dry year (37 farmed villages) | 674 of 4,053 (17 %) | 1,248 (31 %) |
| buildings that keep a fire, with a well near enough to put it out | 504 of 1,333 (38 %) | 914 (69 %) |
| Fernhollow (his newest): fields / buildings | 4 of 76 / 24 of 29 | 57 of 76 / 29 of 29 |

A dry year still costs a village whose fields lie far from its wells; it costs one that built its wells among them almost nothing.
Everything that says the number reads the config — the warning sentence (§5.4), the fire's lines, the field's words
(`fire-and-blight.md §12`), the ring (`VillageMap.DryYear`), the fade — so the 12 is said wherever the 6 was. ⭐ **The Well's card**
says all three on its one line once dry years can come: *"Within 12 tiles: homes draw water here, and in a dry year fields ripen
whole and a fire is put out"* (both numbers when a modder parts `home_well_reach_tiles` from this one; the homes' alone while
`drought_after_harvests` is 0). ⚠️ The measured tables of §4 and D1008 stay as measured, at 6.

### 5.4 ⭐ Foretold — the warning sentence (gate item 6)

- **At Spring's first day of a dry year** a moment and its log line: *"The snows were thin and the springs are low — the old
  ones say this summer will be dry. A field within 12 tiles of a well will ripen whole; the rest will wither in patches."* (six
  until D1099: the number is the config's) *(The code's words since: "…this summer **in {Name}** will be dry. A field within
  twelve tiles…", and the fire's tinder sentence follows it when fire is on and a builder is at work —
  `SimWorld.Drought.cs` `AtTheThaw`, `SimWorld.Fire.cs` `FireWarningSentence`; noted at D1220, Phase 6's gate.)*
- **A season sooner with a living graduate** (D753 B(ii), call 7): at **Winter's** first day, *"Wren, who learned to read the
  year at school, says the summer coming will be dry …"* — a winter to cut the stone.
- **Said again where it is acted on:** the farm's card, while a dry year is foretold or under way — *"A dry year: 54 of this
  farm's 86 tiles lie beyond a well's reach."*; the strip a *Dry year* chip for its length.
- **At the harvest:** *"The dry summer withered 43 tiles of wheat at the Brookfield farm; the 30 by the well ripened whole."*

### 5.5 How it shows (the art lane's — §8)

Through a dry summer the unwatered fields are drawn **parched** (derived: dry year ∧ `Sown` ∧ not watered); the ground round
each well in a field **stays green** to its reach; at the Fall turn the withered tiles stand **brown** among the ripe ones.

### 5.6 Determinism, the hash, saves, goldens

`HarvestsRipened`, `NextDryYear`, `DryYearToldFor` and `WitheredTiles` are saved as optional keys and hashed behind their own
tag (`DroughtTag`) only once one is set (D1011). **`drought_every_years` 0 in code,
on in the shipped data** (D955's rule: a pressure whose answer the fixture never builds is off in the fixture, posed on in its
own guards). A shipped golden that farms for fifty years may meet a dry year and move once — proved and re-pinned in its own
commit if so. **His saves load as they are; no new game is needed**: an old village that has farmed three harvests meets its
first dry year 1–3 years after the load.

### 5.7 What it must not do

Kill a founding village (it cannot reach one: no farm, no drought); touch the woods, the water or the herd; come twice
running; come unforetold; move a flow field; draw an `Rng` value.

## 6. Tests (TDD, each red-checked, D326)

1. No dry year before the third harvest; the gate latches and is saved.
2. The year is the hash's: the same seed gives the same years; never two running; the spacing within 12–20 (6–10 until D1314).
3. The warning comes at Spring's first day, at Winter's with a living graduate, and never without the year following it.
4. At the ripening, a tile within the well's reach (12; 6 until D1099) / 2 of the river never withers; an unwatered tile withers on its hash, about
   half; a withered tile yields nothing and goes back to `Field` at Winter's turn, its crop kept.
5. A withered tile teaches the farm nothing.
6. Save → load → hash equal, through a foretold year and through a withered autumn; an old save loads.
7. `ShippedConfigTests`: the shipped valley with a farm, fifty years — nobody starves for drought.

## 7. Build order (one step a commit) — after his answers

1. The gate and the year (`NextDryYear`, the hash, the counter) → 2. the warning (moment, log, the chip, the farm's line) →
3. the ripening (`Terrain.Withered`, watered tiles, the harvest's sentence) → 4. the view's stand-ins (parched, green, brown) →
5. measured again with the real code on his saves (`ZzDrought`, `ZZ_ARM=real`) → 6. his play, on labelled saves (a village one
harvest short of the gate; one with a dry year foretold and no well in its field).

## 8. ⭐ What the art lane will draw (D774)

- **A parched field** — sown ground dried through a dry summer (the four crop stages' summer stage, dry), wheat and barley.
- **A withered field tile** — brown, broken stalks among the ripe gold, autumn of a dry year only (`SimWorld.WitheredTiles`).
- **The watered ring** — ground kept green round a well in a field, to its reach; and the reach drawn as a ring while a well
  is placed in a dry year.
- **The warning's moment face** (`MomentMark.DryYear`) and **the strip's *Dry year* chip** icon.
- No new building, good or villager state.

**What the view keys on:** `SimWorld.DryYearNow` (this year is dry, from its warning to Winter's turn) and
`SimWorld.DryYearForetold`; `SimWorld.IsWatered(tile)` (derived, an index rebuilt when the wells or the ground change);
`SimWorld.WitheredTiles`; `Terrain.Sown`/`Ripe` as today; `drought_well_reach_tiles` / `drought_river_reach_tiles` for the
ring's size; `MomentMark.DryYear`. **Painted since A373** (`VillageMap.DryYear.cs`, `drought-art.md`): the parched crop on
the fields' layer less a green circle at each standing well's reach, the withered tiles by the tile, a ring of drops while a
well is placed in a dry year, the warning's face and the chip — D1011's stand-ins (`DrawTheDryYear`) deleted with it. **And
the well-coverage ring** — a green ring at every standing well's reach, **only while the player's *show well coverage* tick
is on** (`VillageMap.WellRings`, D1022), never by the dry year itself; a stand-in colour the art lane may paint.

## 9. ✅ Joe's calls — in plain words, each with a recommendation — ALL AS RECOMMENDED (D1010, *"All as recommended"*)

1. **What a dry year touches.** **(A) The fields only — recommended.** You'd see wheat and barley wither in patches; the woods,
   fish and game carry on. Measured: kills nobody, costs a harvest and some bread. **(B)** The fields and the woods' berries
   at half — the granary dips about 8 % instead of 3 %, still nobody dies in one year, but three such years running starved 12
   people in two small forage villages. **(C)** The pasture's hay too — none of your villages keeps a herd, so it can't be
   measured yet.
2. **How a dry field shows and pays.** **(A) Half its unwatered tiles wither brown and give nothing; the rest ripen whole —
   recommended** (you can count the loss on the map). **(B)** Every unwatered tile ripens thin and gives half — same loss,
   harder to see.
3. **How bad.** **(A) Half the unwatered tiles — recommended.** **(B)** All of them (a dry year takes the whole unwatered
   harvest: −6 % of your stores, a quarter of the bread — still nobody dies). Pick (B) if you want it to sting more.
4. **The answer.** **(A) A well in the field waters 6 tiles round it, and the river waters 2 tiles from its bank —
   recommended.** One well in the middle of a field covers nearly all of it; none of your wells does today. **(B)** The well
   only, the river nothing. **(C)** Farmers carry water from the well to the field — you'd see it, but it is work to watch and
   to staff; not recommended.
5. **How often.** *(Chosen (A) at D1010; 12–20 apart since D1314.)* **(A) About one year in eight — 6 to 10 years apart, never two running — recommended.** **(B)** Rarer, one in
   twelve. **(C)** Runs of two or three dry years later in a long game (*"climate drift"*, §2.3) — measured harmless to a farming
   village, but it is a second idea; recommended as a later dial, not this piece.
6. **⭐ When the first can come (your W6 note).** **(A) Not until the village's farms have brought in three harvests, and
   nothing about drought shows before then — recommended.** In your games that is Year ~15–65 (no village of yours farmed
   before Year 12). A village with no farm cannot be hurt by a dry year, so a floor that reads the farm is the honest one.
   **(B)** At 15 people, like fever. **(C)** A fixed year (say 20).
7. **Told sooner.** **(A) A village with a living graduate hears it a season sooner (at Winter's first day) — recommended**;
   that is the promise the school made (D753). **(B)** The library's almanac does the same instead. **(C)** Both.
8. **Barley in a dry year.** Real barley stands drought better than wheat. **(A) Not in this piece — recommended**: one answer
   (the well), one picture; barley's turn is blight (piece 2), where a one-crop village (6 of your 18 farming villages) is
   the target. **(B)** Barley withers half as often — gives you a spring choice on the farm's card as well.
9. **Fire and blight after drought is played** — piece 2, specced then, as W6's pieces went. **Recommended: yes.** *(Your flood
   idea, D913, stays on the ideas list unless you want it in W8.)*
10. **No new game.** Your saves load as they are; a farming village meets its first dry year 1–3 years after you load it.
    I'll hand you two labelled saves to watch it. **Recommended: yes.**

## 10. Piece 2 — fire and blight (after drought is played)

> **Specced in its own file: `fire-and-blight.md` (D1015)** — measured on his saves, twelve calls his. What follows is what was
> known before it.

Specced after drought is played, on the same rule (gate item 6: telegraphed, legible on the map, answerable). Already known
for it: **6 of his 18 farming villages are one-crop** (wheat only) and barley is learned in 13 — blight's answer is *not to be
one-crop* (W7), rotation the technique; fire's answer a well or a firebreak. The art lane's row: a burning building and its
ruin, a blighted field.

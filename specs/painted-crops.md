# Spec: Painted crops — wheat first, in a shape every crop after it can take

**Status:** ✍️ **SPECCED (A59, 2026-11-11) — Joe's *"the wheat farm/crop - wheat will be the default available crop, but
more crops will be unlockable, so wheat won't be the only crop image we need to create - i just want to see it now"*;
✅ HIS FOUR CALLS ANSWERED, ALL AS RECOMMENDED (A60): ROWS EAST–WEST VALLEY-WIDE, FIVE STAGES, UNDER THE SNOW, A SOFT WASH AT THE EDGE. 🔨 BUILT (A61, §8). ⭐ APPROVED (A62, *"approved."*); MERGED INTO `main` AT HIS WORD (A63, `299517e`) AND PUSHED (A64).** Art lane, branch `art`.

**D1394 (2026-12-25, merged into `main` and pushed, `b9b0fbaf`): ✅ §13, every other painted ground at the river's edge — homes, woods, barns' ground, marks and the brush cut at the bank as it is drawn (Joe's Millbrook note).**

**A559 (2026-12-21, merged into `main` at A568 and pushed): ✅ §12, lines at the river's edge — a field's outline, headland and edge wash and a quarry's or mine's palisade and floor pulled onto the painted bank instead of following the tiles out over the water (Joe's Larkspur notes; the sim was right).**

**A554 (2026-12-21, merged in A558, pushed with D1348): ✅ §11, the field's headland — a band of turned earth painted along every field's edge, Joe's pick of four mocked edges (*"All but the cemetery"*).**

**A370–A371 (2026-11-30, on `art`): ✅ §10, fields at the river's edge — the crop pulled back from the bank by a narrow margin
of grass, its edge a smoothed offset of the bank; Joe's pick from the mock, built (A371), played and merged into `main` (A372).**

**A126 (2026-11-19, on `art`):** with the watercolour on, the painted fields — paintings, edge wash and snow, exactly as
below — are drawn on **their own layer behind the map** (`VillageMap.Watercolour.cs`, `valley_fields.gdshader`) so a worn
track can be cut out of the crop and the valley's painted track show through (`painted-paths.md §3.7`). Nothing about how
a crop is painted changed; tick off, the map draws the fields as ever, byte for byte.

**A162–A163 (2026-11-21, on `art`):** barley's three stages and its icon painted and mocked (§9); ✅ his calls *"All as
recommended"* (A163) and the files in. They are drawn once W7 (`slice/w7-barley`), whose data holds the crop, merges.

---

## 1. What this is, and what it is not

A farm's **field** is the ground its player painted, traced and filled along the paint's own curve (D342, D352,
`DrawWorkedGround`). It is split by stage, and each stage is a flat fill: ploughed `#b39874` (`Terrain.Field`), sown
`#a8b07a` (`Sown`), ripe `#d6b55c` (`Ripe`). Over the fill, drawn per tile and only on painted quarters (D351, D360), are
**three furrow lines** (ploughed), **5–7 short green shoots** (sown) or **10–12 golden stalks** (ripe), from 24 px a tile
up. The fills are drawn over the watercolour layer, so **in winter a field stays brown in a white valley**.

This spec paints the field: **a seamless watercolour texture per stage of the crop, laid world-anchored inside the
field's traced outline**, so it follows a round field's curve exactly as the fill does today, reads at every zoom, and
changes through the year. Wheat first; **every crop is a folder of the same stages** (§4), so a crop unlocked later is
painted, not coded.

**Not in this spec:** orchards (`crops-and-orchards.md §8`, deferred); blight (B11, no spec); the farmhouse and its store;
the other crops' paintings, which come with the crops. A trail worn through a field (D512) stays drawn over the crop.

## 2. What the sim says, and must keep saying

- **The calendar** (`crops-and-orchards.md §5`): spring `Field` → `Sown`; summer `Sown`, growing; autumn `Sown` → `Ripe` →
  reaped, back to `Field`; winter `Field`, stubble. A ripe field nobody reaps rots over winter (§5.1).
- **A sown tile carries a crop id** (`GeneratedMap.CropAt`, a byte; 0 bare), and the crop rows are data
  (`SimConfig.Crops`: `{ id, name, yields }`, D348). Wheat is id 1. The view picks the crop's paintings by its **name**.
- **The look is a function of the tile, its stage, its crop and the view's year clock** (`TheYearAt`, the clock the grass,
  snow and trees already share). No tick, no RNG; nothing hashed or saved.

## 3. The stages (call 2)

| stage | when (sim stage + the year) | wheat looks like |
|---|---|---|
| **ploughed** | `Field`, spring, before it is sown | dark turned earth in furrow lines |
| **young** | `Sown`, early: from sowing to mid-summer | fine rows of fresh green shoots, earth between |
| **growing** | `Sown`, mid-summer on | tall green rows, closing over the earth |
| **ripe** | `Ripe` | golden wheat, ears catching the light, rows still read |
| **stubble** | `Field`, from reaping through winter | pale cut stalks in rows on dry earth |

**Young turns to growing on the year clock**, as the grass turns: a crossfade over the same days. A field sown late still
shows young until the clock moves. **Winter** (call 3): stubble under the valley's snow. **A field rotting** (ripe, winter
come) is ripe greying to stubble as the snow comes; the log and the farm's ring say so (§5.1), and the picture only
agrees.

## 4. The paintings, and room for every crop

- **`textures/crops/<crop name>/`**: one seamless tile per stage, `ploughed.png`, `young.png`, `growing.png`, `ripe.png`,
  `stubble.png`. Each is 1024 × 1024 at **128 px a tile**, so a pattern repeats every 8 tiles. Painted to tile without a
  seam, as the ground textures were (`ground-textures.md`, A12).
- **A crop is a folder.** The view reads the crop's `name` from the config row and looks for `textures/crops/<name>/`. A
  crop with no folder (or a missing stage) keeps today's fill and stalks, so an unlocked crop never draws as nothing.
  **`ploughed` and `stubble` are shared** by default (`textures/crops/_ground/`), since turned earth is turned earth; a crop
  may paint its own.
- **Rows** (call 1): painted into each stage's texture, so the rows of every field line up the way the texture is laid.
- **Painted by script in Photoshop** (`D:\Projects\brushes\crops\build_crop_stages.jsx`, wheat first) and **measured
  before it is built on:** each stage seamless (its edges compared); its mean in the stage's hue family (`FieldColour`,
  `SownColour`, `RipeColour`, so the minimap still reads a field's stage); legibility: the mid-tone L\* ≥ 50 with dark marks
  under 20 %, so a farmer's dot reads in the wheat.

## 5. How the game draws them

- **The traced fill, textured:** `DrawWorkedGround` draws each stage's triangles with UVs from their world position (128
  px a tile, the texture repeating) and the stage's painting, in place of the flat colour. One draw a stage a crop; the
  triangles are the ones already cached (`_fieldFills`), never rebuilt a frame (D338).
- **While a stage turns** (young to growing), that stage is drawn twice, the outgoing painting then the incoming at the
  turn's share, as the trees cross seasons.
- **The per-tile furrows, shoots and stalks** are not drawn while the paintings are on (the painting has them), so a
  field costs fewer draws, not more.
- **Snow over the fields** (call 3): the field is drawn under the valley's snow pass, or given the snow's own share from
  the shader's year uniform. How is settled by measuring, not decided here.
- **Behind the watercolour tick** (on by default since A58). Off: today's fills, furrows, shoots and stalks, byte for byte.
- **Cost:** measured at 4K with a valley of fields, A/B, before it is called done.

## 6. Joe's calls (A59), in plain words, each with a recommendation

1. **Which way the rows run.** ⭐ **Recommended: one way across the whole valley** (east–west), so every field's rows are
   parallel. It reads as one farmed landscape, and it is simple and exact on any field shape. Or **each field its own
   way**, along its longest side, which is nicer on a long field but means working each field's direction out and a
   separate draw a field.
2. **How many stages.** ⭐ **Recommended: five** (§3): ploughed, young green, tall green, ripe gold, stubble, so a field
   visibly grows through the summer and shows it has been reaped. Or **three**, as today: ploughed, green, ripe.
3. **Fields in winter.** ⭐ **Recommended: under the snow**, like the rest of the valley, stubble showing through where
   the snow is thin. Today a field stays a brown patch in the white. Or **bare earth all winter**.
4. **A field's edge.** ⭐ **Recommended: no ink line, a soft darker wash at the edge** (pigment pooling, as A28 gave the
   ground). It matches *"the ground isn't outlined"* (A28), and the fence or hedge stays the farm's own. Or **a thin pen
   line round each field**, like the river bank's, so fields read as drawn shapes.

## 7. Verification

- **Tick off:** windowed renders at four zooms byte-identical to the build before, with a field of each stage on the map.
- **The probe:** each stage's painting imported lossless, mipmapped and repeating; a field of each stage drawing its
  stage's painting with world-anchored UVs (a tile's corner at 128 px steps); a crop with no folder keeping the fill and
  stalks; the year clock's young-to-growing turn at named moments; off, the fills and stalks as today. Red-checked, the
  reds counted (D326).
- **The paintings measured** (§4), the numbers to Joe if any falls outside.
- **Renders** of a farm through the year: spring, mid-summer, autumn ripe, after reaping, winter.
- **GPU:** `measure4k`, A/B, paired runs.
- **The four checks** in `CLAUDE.md`; Joe's eyes; merged only at his word.

## 8. As built (A61, 2026-11-11)

- **Painted in Python, not Photoshop** (`D:\Projects\brushes\crops\build_crop_stages.py`, seed 61): a tile must not show
  a seam, and Photoshop's Clouds and Add Noise are not periodic. Every noise field is filtered white noise in Fourier
  space and every mark wraps, so the paintings tile by construction. Measured: across, the step over each wrap is
  0.92–1.06× a typical neighbour step. Down, the wrap falls on a crop row's middle, so it is compared with the other row
  middles, and each matches its own (ploughed 0.97 against 0.97, young 1.53 against 1.46, growing 0.93 against 0.97, ripe
  0.83 against 0.87, stubble 1.37 against 1.37). The painted files:
  - `textures/crops/_ground/ploughed.png`, `stubble.png` and `snow.png` (shared);
  - `textures/crops/wheat/young.png`, `growing.png` and `ripe.png`.

  Each is 1024², 128 px a tile, with rows east–west four to a tile, imported lossless and mipmapped.
- **Measured** (§4): L\* p50 59–73, dark marks at most 15 %. The means sit in their fills' hue family, except **young**:
  its mean (89°) is between ploughed (77°) and sown (114°), because a young field is mostly earth with shoots in it,
  which is what it should look like. The first young and stubble were too faint at the closest zoom, so the shoots and
  stalks were made stronger. The fields' snow is white with a soft periodic alpha averaging 0.78. The first, at 0.63, made a
  winter field look like camouflage beside the valley's smooth white.
- **In the game:**
  - The farm's tracing splits sown and ripe ground **by crop** (`CropAt`), so a field of two crops is two sets. With one
    crop the sets are the stage's, cell for cell.
  - Each fill keeps its texture coordinates (`CropUvOf`, eight tiles a painting) and indices beside its triangles, built
    once with them.
  - `DrawWorkedGround` lays each Field, Sown or Ripe fill as its painting with `CanvasItemAddTriangleArray`, the next
    stage over it at the turn's share (`CropStageAt`: ploughed in spring and summer, stubble from autumn, crossfading as
    the season turns; young in spring, growing after; ripe).
  - Then come each field's edge as two soft dark polylines (pooling, no ink line) and, at the year's snow share, the
    snow painting over every field fill.
  - The per-tile furrows, shoots and stalks are not drawn while the paintings are on.
  - A crop's painting is `textures/crops/<row name>/<stage>.png`, falling back to `_ground`. A crop with neither keeps
    its flat fill.
- **The probe:** `painted crops:` checks:
  - the seven paintings asked for, each its file at 1024², mipmapped, repeating (wheat's ploughed falls back to
    `_ground`);
  - a crop with no row finding no young painting;
  - the year at nine named moments;
  - the mapping (eight tiles a painting);
  - on with the tick and off without it.

**Verified (A61):**
- **Watercolour off:** a demo farm was raised by a temporary hook (marked, stocked, worked and completed through the
  sim's own `Complete`, reached by reflection; the hook was removed before the commit). With it on the map, renders at
  three zooms are byte-identical to the build before. The opening zoom's off shot was taken before the script switched
  off, so it is on since A58.
- **Through a year at 20×, with the demo farm:**
  - spring shows ploughed, young and ripe strips;
  - summer turns young to tall green;
  - autumn ripens the sown strip and turns the ploughed to stubble;
  - winter lays the snow, stubble and gold showing faintly through it.
- **GPU:** not measured; Photoshop was holding the card in its slow state (A60). A field is at most two triangle draws,
  a snow draw and its edge, against the flat look's fill plus a line or 5–12 stalks per tile.
- **Red-check:** 8 mutants, 6 red (bare ground ploughed all year; sown ground never young; a painting every four tiles; the paintings not repeating; the crop's own folder never read; the crops never painted). **Two zeros, written down:** the fields drawn flat with the tick on, and no snow on the fields. Both are draw-time only (`_Draw`, never headless), and the year's renders are their evidence. The harness crashed once, on a Windows file lock mid-restore. It left C3's mutant in place, which was found by its anchor count and reversed by its own text; the harness now retries a locked write.

## 9. Barley (A162–A165, 2026-11-21) — ✅ APPROVED, *"All as recommended"*; IN `main` (A164); DRAWN SINCE W7 MERGED (D830); PROBED (A165); IN `main` (A166)

W7's request (`barley.md §7` on `slice/w7-barley`; D821, D825), at his *"Start barley art"*. Painted the way wheat was:
`D:\Projects\brushes\barley\build_barley_stages.py` imports wheat's painter (`build_crop_stages.py`, never re-run, so
wheat's files are untouched), seed 821, and writes `young.png`, `growing.png` and `ripe.png` — 1024², 128 px a tile,
seamless by construction, rows east–west four to a tile. Ploughed, stubble and snow stay `_ground`'s.

- **How it reads apart from wheat:** *young* — denser, broader blue-green blades, less earth between; *growing* — a bluer,
  greyer green, broad arching leaves; *ripe* — straw rows with the heads **nodding** (bent over, three ways) and long silver
  **awns** trailing from them, a bristled haze where wheat has upright gold ears.
- **Measured (§4, `measure.py`):** the step over each wrap across is 0.87–0.93× a typical step (wheat's 0.91–0.97), and down
  each wrap matches the other row periods; L\* p50 62, 62 and 75, no dark marks; mean hue 50°, 88° and 46° against wheat's
  42°, 72° and 42° — each stage in its own fill's family.
- ⚠️ **The pale ripe the brief asks for fades in the game.** Under the watercolour it is a cream barely apart from the grey
  ploughed ground beside it (his Hollowmere rook-hare, autumn), so a ripe field stops saying *ready to reap* — Non-Negotiable 1.
  A **warm** ripe keeps the silver awns and the nodding heads and deepens the straw toward wheat's value (mean `#c6b274`).
- **Mocks** (`D:\Projects\brushes\barley\`): `barley_vs_wheat.jpg` — each stage beside wheat's at 2×, 1:1 and a quarter,
  stubble below; `barley_in_game.jpg` — three of his farms rendered by the game with barley's paintings put in wheat's place
  (a scratch copy, `try\`, never this tree): young turning to growing, growing, and ripe; `ripe_three.jpg` — wheat, pale and
  warm ripe, close and at a village's zoom; `icon_sheet.png` — the icon beside wheat, hay and flour at 160 to 8 px.
- **The icon** (`textures/ui/icons/goods/barley.png`, 80², painted by `p3_icons.jsx`'s new `G["barley"]` with every other
  icon's pen, hatch and seed rule): wheat's sheaf and tie, but the heads **hang over its sides**, each trailing three awns, in
  the recommended straw — apart from wheat's upright fan of ears at 40 and 20 px.
- **The colour.** W7's stand-in `Color(0.81, 0.80, 0.62)` (`#cfcc9e`) is 9 ΔE from the parchment ground — closer than any
  good (flour, accepted, is 11) — and nothing on the map took it from a field. Wheat's colour *is* its ripe field's (D348).
  ⭐ **`#cbbb7c`**, taken from the warm ripe painting: 15 ΔE from parchment, 22 from wheat, apart from flour; the carried
  sheaf the same (PersonPainter's `#d2cc9c` is the stand-in's twin). Hay has no goods colour at all today (it falls to the
  mod grey) — not barley's to fix; the nearest hay will come is its icon's `#b3a05c`, 10 ΔE off.
- **Landing it, once `slice/w7-barley` merges** (a crop is a folder, §4 — nothing in the draw changes): the three files into
  `textures/crops/barley/` and the icon into `icons/goods/`, imported; `ThePaintedCropsHold` gains barley's three rows
  (crop 2 exists only with the slice's data, so the rows cannot land before it); `ui icons:` then finds `barley.png`. The
  colour is one line in `GoodsPalette.cs` and one in `PersonPainter.cs`, both the slice's — W7's to change on its branch, or
  the art lane's after the merge, at his word.

**His calls — ✅ answered *"All as recommended"* (A163):**
1. **Ripe barley — warm or pale?** Pale is the brief's silvery straw but fades into the ploughed ground under the
   watercolour; warm keeps the silver awns and nodding heads and reads as ripe. ⭐ **Warm.** ✅
2. **Barley's colour — `#cbbb7c` or keep the stand-in `#cfcc9e`?** The chip, the pile's sacks, the carried sheaf, the icon.
   ⭐ **`#cbbb7c`** — it matches the painted field as wheat's does, and stands further off the parchment. ✅
3. **The icon — heads hanging over the sides with awns?** ⭐ **Yes.** ✅

**As landed (A163):** `textures/crops/barley/young.png`, `growing.png`, `ripe.png` (the warm ripe) and
`textures/ui/icons/goods/barley.png` (`#cbbb7c`), each imported lossless with mipmaps as wheat's are (their `.import`
templated on wheat's; the import's 200 line-ending rewrites and 73 `.uid`s put back, trap 67). Nothing draws them yet: the
game has no barley crop or good until W7 merges. The colour's two lines (`GoodsPalette.cs`, `PersonPainter.cs`) are in on
`slice/w7-barley` (`a4bd596`, D829), put there by W7 at his words. ⏸️ **After both are in `main`:** barley's three rows in `ThePaintedCropsHold`
(crop 2), red-checked, and a look at a real barley field — ✅ done, A165 (below). Checks: probe 138 ✅ 0 ⛔ (`painted crops:` and `ui icons:` ✅ —
an icon for a good the game lacks is not asked for), view build 0 warnings, goldens unmoved, suite 2,182 passed, 5 skipped, 22 m 25 s (16 m 42 s at A159 — nothing compiled changed, only images and docs; W7 was working on the same machine).

**A165 (after W7's merge, D830):** `ThePaintedCropsHold` asks crop 2 for `barley/young`, `growing` and `ripe` and the
shared `stubble`, named from this section (trap 17); its ✅ line says *"wheat's and barley's young, growing and ripe their
own"*. **Red-check: 3 of 3 red**, each naming barley's row (`brushes\barley\redcheck165.py`, `red165.log`): the lookup sent
to wheat's folder, barley's young alone answered with wheat's, and barley's ripe missing. **Seen in the game:** copies of
three of his saves with half their wheat sown as barley (`half_barley.py`; his folder only read) rendered by `main`'s code —
`barley_real.jpg`: in spring the barley half a denser blue-green beside wheat's paler shoots; in summer the bluer growing;
in autumn the warm straw beside wheat's gold, apart and plainly ripe. Probe 139 ✅ 0 ⛔ (`ui icons:` 78, barley's among
them); view build 0 warnings; goldens unmoved; suite 2,204 passed, 5 skipped, 18 m 24 s (W7's 22 new tests among them).

## 10. Fields at the river's edge (A370, 2026-11-30) — ✅ BUILT (A371), MERGED (A372), Joe's pick: (a), painting only, the narrow margin

**Joe's play note:** *"it looks amateur-hour"* — a field's wash runs to the bank's every wiggle. The field is its painted
quarters traced and filled (D352), and water tiles are never field, so a field painted to the river follows the bank tile
for tile, notch for notch. **Mocked (A370)** by the game on copies of his Ashbourne larch-heath-28 and Millbrook
stone-dove-11 (`D:\Projects\brushes\river-edge\1_fields_edge.jpg`, `2_fields_year.jpg`): today; (a) painting only at a
third and at half a tile; (b) the sim refusing field tiles that touch water. His pick: *"a with narrow margin"*.

### 10.1 What it is

Where a field meets the river, **everything on the fields' layer** — the crop's paintings, its edge wash, its snow, the
tracks' cuts — is **pulled back from the drawn bank by a margin of grass**, and the crop's edge there is a **smoothed
offset of the bank**, so the bank's small notches round away instead of being traced. The cut edge pools a little darker,
as the fields' own edges and a track's cut do (A61, A126).

- **Painting only.** The sim, the field's tiles, the farmer's work, the field's card: unchanged. `git diff main -- src/Kith.Sim
  data tests` stays empty.
- **What shows in the margin is the bank's own grass:** the bake already paints worked ground as grass
  (`ValleyTexture.IsWorked`), so nothing new is painted under the cut.
- **Only near water.** A field nowhere near the river is drawn byte for byte as before.
- **Behind the watercolour tick** with the rest of the fields' layer; off, the flat map's fields are as ever.

### 10.2 The bank's distance — built once a world

- **A signed distance, in tiles, to the drawn bank**: where the valley's mix (`ValleyTexture.WeightsBytes`, its alpha the water
  share, 8 texels a tile) crosses a half — the line the bank's ink is drawn on. Exact (Felzenszwalb–Huttenlocher, both
  sides), then **blurred by a Gaussian of σ = `FieldBankSmoothingTiles`**: at a straight bank the blur changes nothing, at a
  notch it fills in, so a contour of the blurred field is the bank's line with its small wiggles rounded off.
- **A pure function of the mix**, in its own file (`BankDistance.cs`), so the probe can feed it a made-up bank.
- **Built once a world, never per frame** (CLAUDE.md): no `SetTerrain` makes or unmakes water (`river-drawn.md §2`), so the
  water's share of the mix does not change in play. Not hashed, not saved (D335): it restates the map.
- **An `Rf` texture** the size of the mix, handed to the fields' layer once.

### 10.3 The cut (`valley_fields.gdshader`)

`d` = the blurred distance at the pixel, wobbled by `FieldBankWobbleTiles` of value noise (a hand's line, not a ruler's):
the layer's alpha is 0 inside `FieldBankMarginTiles`, whole `FieldBankSoftTiles` past it (antialiased at the zoom), and
the crop just past the margin pools toward the fields' pool colour by `FieldBankPool` (x how much, y how far, tiles).

| value (`looks/valley_watercolour.tres`) | first value | what it is |
|---|---|---|
| `FieldBankMarginTiles` | 0.3 | grass kept between the drawn bank and the crop (Joe's *narrow*); **0 turns the cut off** |
| `FieldBankSmoothingTiles` | 0.5 | the blur's σ — how much of the bank's wiggle the edge ignores |
| `FieldBankSoftTiles` | 0.08 | how far the crop's edge feathers |
| `FieldBankWobbleTiles` | 0.05 | the edge's hand-drawn wander |
| `FieldBankPool` | (0.22, 0.10) | the cut edge's pooling, as A126's |

### 10.4 What it hides, said plainly

- The crop on the third of a tile nearest the water. The tile is still field and is still sown and reaped; a farmer working
  it can stand on the grass strip.
- The bank's bigger bends are still followed (the narrow margin and σ 0.5 round only the small notches) — Joe chose this
  having seen the wider margin beside it.

### 10.5 How it is proven

- **The probe, a `field bank:` line** (chained onto `river drawn:`, `VillageMap.Watercolour.cs`):
  - `BankDistance` on a made-up straight bank: water negative, land positive, a texel's distance within a twentieth of a
    tile of its true distance, unblurred; blurred, a straight bank unmoved within a tenth; a one-tile notch filled in
    (the blurred distance at the notch's mouth further from the water than unblurred);
  - the founding valley's field handed over once — a second hand-over keeps the same texture;
  - the shader declares the five new uniforms (art trap 6) and holds the look file's values;
  - margin 0 is off.
- **Red-checked**, the reds counted (D326).
- **Renders:** today against built, on his Ashbourne and Millbrook, closest and three out, and through the year (a sown copy).
- **Byte-identical where there is no water:** a render of a field away from the river, before and after.
- **GPU:** 4K A/B; the build's milliseconds once a world.
- **The four checks** (`CLAUDE.md`); Joe's eyes; merged only at his word.

**As built (A371):** the probe's `field bank:` ✅ — a straight bank exact within 0.000 tiles and unmoved by the blur, a one-tile notch rounded off (0.06 → 0.23 at its tip), built once (186 ms, debug) and handed over with the look's values, off at a margin of 0. Red-checked 10 mutants, 8 red; the zeros are the per-world cache (it answers the every-frame mutant anyway) and the cut drawn nowhere (draw-time). Built differs from today only at the bank (`brushes\river-edge\built\diff_*.png`).

## 11. The headland (A554, 2026-12-21) — ✅ BUILT (A554), MERGED INTO `main` (A558) AND PUSHED (D1348); Joe's pick of four mocks

**Joe's play note (Stonebridge, 2026-12-20):** *"can we look at the edges of farm land and add in some kind of cleaner, prettier edge?"*
Four edges were mocked over his autosave (`stonebridge-mocks/field_options_f42S48.jpg`, `field_headland_close.jpg` in the notes folder):
A, a ploughed headland; B, a grass margin; C, a hedge; D, a low bank. The recommendation, A, was in his *"All but the cemetery"*.

**What it is.** Where a plough turns at a field's end it leaves a band of turned earth along the edge. One strip, painted in Photoshop
(`D:/Projects/brushes/stonebridge/ps/ground.jsx`, `headland`): earth, the furrow ends curling round, clods, a few weeds at the lip,
1024 × 96, the inner edge at the top (`textures/ground/headland.png`, `VillageMap.Headland.cs`). Laid along every field's edge
(`_fieldEdges`, the same traced loops as A61's wash): **0.33 of a tile inside, 0.09 over** (the mock's 0.42 wide at −0.12), corners
mitred, the length fitted to a whole number of repeats round each edge so it closes with no seam. A field round a hole keeps its
headland on the field's side of the hole's edge (outer edges and holes wind opposite ways). On the fields' layer, over the crop and
under A61's wash; the winter's snow lies on it at the crop's share; a worn track cuts through it as through the crop (A126); the
river margin (§10) trims it. Built with the field's trace, when the ground changes (`KeepTheHeadlands`), never a frame. With the
painted crops off, none: the plain map is unchanged.

**Two things the mock did not show, found in the window:**
- **The strip did not repeat cleanly.** It was painted to tile, but its tone drifted from 140 to 92 along its length and the ends
  differed by 38 levels: a hard seam each repeat. `D:/Projects/brushes/stonebridge/seamless.py` cross-fades the ends with the strip
  rolled by half and evens the tone part way (ends 1.6 apart).
- **The game's grade cools the fields' layer** *(the cause, found at A556: not a grade — the fields' layer draws behind the map, and the work ground's wash, #4a9ba8 at 0.16, lies over it; the multiply below fits it closely for this brown, `pits-painted.md §2`)*. The ploughed earth's painting is 168,139,102 and shows at 147,140,109; the mock was
  laid on the finished screenshot and skipped that. The strip is warmed by the inverse (`seamless.py … graded`), so it shows the brown
  Joe picked.

**Verification.** The probe's `headland:` line: the painting, 1024 × 96, repeating; along a square wound either way every inner point
0.33 inside and every outer point 0.09 outside, mitred to the same reach; a whole number of repeats round, the inner edge in; a hole
wound either way keeps its headland in the field; a two-point edge has none. The retrace probe compares the headlands with the other
traced lists. Red-checked: four breaks (a missing painting, the field's side ignored, repeats not rounded, and the side again for the
hole) → five faults. Seen in a window on his autosave-2 copy: two fields at 48 and 96 by summer day, night and winter.

## 12. Lines at the river's edge (A559, 2026-12-21) — ✅ BUILT, merged into `main` (A568) and pushed; a fix, Joe's Larkspur notes

**Joe's play notes (Larkspur, 2026-12-21):** the quarry by the river, its stakes out over the water (shots 56, 57), and *"farmland on the
water's edge has a conflict and looks weird/sloppy - review and correct"* (shot 63).

**The sim was right.** Read off his four saves: the quarry's claim holds ten rock tiles, five beside water, in a diagonal staircase along
the shore; the waterside farm's 94 field tiles, eleven beside water; no work ground on water anywhere. **The view drew two banks.** The
painted river is a smooth level set (`ValleyTexture`), so on a diagonal shore it cuts the corners of the land tiles beside it, and §10
keeps the crop a margin off that line. But the claim's outline, the headland (§11), the edge wash and the quarry's palisade
(`pits-painted.md`) were laid along the tile staircase: the outline and the stakes over the painted water, no headland along the shore,
a strip of grass between the outline and the crop.

**What it is.** With the painted crops on and a margin set, those lines are **pulled onto the land along §10.2's distance** when they are
traced: a point nearer the bank than its reach moves straight away from the bank (the distance's slope, a few steps) until it is that far;
a point already that far keeps its exact value, so a line away from the water is byte for byte as before. The pull is the point's alone,
so a seam two claims share moves alike from both sides.

| what | kept this far from the drawn bank (tiles) | why |
|---|---|---|
| a field's outline, headland and edge wash | `FieldBankMarginTiles` + the headland's overlap (0.3 + 0.09) | the headland's outer edge meets the crop's cut there as it meets the tile edge elsewhere |
| a face's outline and palisade (quarry, mine) | the stakes' lean + 0.1 (0.31) | the stakes' tips stand just short of the water |
| a face's floor | 0.31 − half the lean (≈ 0.205) | §10's margin does not cut it (it is drawn with the map), so it is pulled to sit under the stakes |

The crop's fill itself is not pulled: §10's cut already trims it. **The numbers beside the texture:** `BankDistance` keeps the distances
it uploads, per world (a weak table, so a world let go takes them with it), read bilinearly between texel centres. **Built with the
trace, never a frame:** the trace runs again when the distance first arrives or the watercolour is switched (the field the lines were
traced against is kept and compared, as the dry state is). ⛔ View only.

**Verification.** The probe's `bank lines:` line (`VillageMap.OffTheBank.cs`), every expectation from this section: points on, inside and
in the water of a straight bank go straight out to the reach and not along it; a point past the reach is returned exactly; a diagonal bank
moves a point straight across it; a flat distance moves nothing; texels read between their centres. Seen in a window on copies of his
Larkspur quicksave: the field's headland along the shore with its outline on it and bank grass to the water; the quarry's stakes and floor
stopping on the bank (`larkspur-1221-art/1-…`, `2-…` in the notes folder).

## 13. Every other painted ground at the river's edge (D1394, 2026-12-25) — ✅ BUILT, merged into `main` and pushed (`b9b0fbaf`); a fix, Joe's Millbrook note

Joe: *"painting homes on riverbanks and the paint doesnt align - it has always been like this, i just havent mentioned it until now."*

**The cause is §12's: two banks.** The river is painted where the valley's mix is over half water (`ValleyTexture.WeightsBytes`, the
shader's `terrain_weights`), a smooth line; a painted ground was traced round its quarter-tiles, which stop at the edge of a water tile.
So the wash lay on the river where the smooth bank cuts a corner off a land tile, and stopped short where the bank swings out over a
water one. §12 moved the fields' and faces' lines and left the rest. The sim was right: which tiles are painted is not in question.

**What it is** (`DrawnBank`, `VillageMap.ToTheBank.cs`), in two steps when a ground is traced:

1. **Carried.** Each water quarter-tile within six of the land goes with the land quarter-tile nearest it. A painted ground takes the
   water cells whose land is its own, so its wash reaches the bank and goes no further along it than it was painted. Two grounds side by
   side are carried by one map of whose cell is whose, so they still meet on one seam.
2. **Cut.** The drawn water, traced from the mix at half, is taken out of the shape, islands put back. A piece holding no painted cell
   (the far bank of a narrow brook) is dropped. A loop the water does not reach is returned byte for byte.

**The dashed edge stops at the bank.** The bank's own ink is the edge there; a dash along it as well drew two lines side by side
(pictured both ways). A line within 0.15 of a quarter-tile of the bank is the bank's.

| ground | was it the same fault | now |
|---|---|---|
| homes; foresters' and barns' ground; harvest and pull-down marks | yes | §13 |
| the brush: its fill, its outline and the red of what is refused | yes | §13; the red is the drawn water |
| fields, quarries, mines | had §12's answer | §12, unchanged |
| a pasture's rail, a yard's fence | they stand on tile edges | unchanged |

**The ground kept dry under a building** (A524) is land here too, with the shader's own two noises. ⛔ **Kept, never per frame:** the bank
is made once a world and again only when that dry ground differs, and the zones are traced again when it does; the brush's shape is kept
until its cells, their answers or the bank change. With the watercolour off there is no drawn bank and the tiles' edge stands. View only.

**Verification.** The probe's `river bank:` line (`VillageMap.ToTheBankProbe.cs`), texel by texel against the mix, each expectation from
this section: a made-up river with a cove and a point, both banks painted, with the plain trace beside it to show the fault; a brook with
one bank painted; an island; a building at the bank, and the bank moved by one; two grounds meeting at the water; this valley's river under
homes, a wood, harvest and pull-down marks; the brush. 13 breaks, 13 red. Seen in a window on copies of his Millbrook, Hollowmere,
Elderwood, Larkspur and Willowdale; 60 of his valleys measured on copies.

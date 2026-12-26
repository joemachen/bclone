# 7C's pictures — the fruit trees, the orchard, the apiary, the beekeeper and their icons (A496)

> **Status: ✅ BUILT ON `art` (A497) AND MERGED INTO `main` (A498), NOT PUSHED — every pick the recommendation, made under Joe's overnight word (relayed by the
> coordinator, 2026-12-16: *"power through the rest of the content packs with your best judgment"*), his to overrule; mocked
> at A496, where he answered *"All as recommended"* before the night's word came.** Art lane (CLAUDE.md *Two tracks*), branch `art`. The request
> is `orchards-bees.md §8` (D1235–D1239), cut into HANDOFF's ⏸️ list at D1239. Started at Joe's *"Start 7C's pictures and
> 7D, fields and kitchen garden, together."* (typed in the coordinator's session) — the go-ahead to start, not a look. Mocks
> outside git: `D:/Projects/brushes/orchard/` (`orchard_looks.jpg` the sheet; `game/` a scratch copy of `art` at `4b47c00f`;
> `patch.py` the temporary hook; `render.gd` and `run.sh` the windowed render; `trees/` the fruit-tree atlas's Photoshop
> script; `icons/` and `card/` the icons' and cards' scripts and their PNGs).
> 🎨 **The orchard's ladder and fruit and the apiary's crocks and worn grass are painted since A653** (`VillageMap.TradeThings.cs`, `awaiting-paint.md §10`).

## 1. What is there today, read off the code (`4b47c00f`)

- **The fruit trees are not drawn.** An orchard's planted ground is a flat colour (`VillageMap.ColourOf`: `Orchard` a
  tended green `#6f9a46`, `Fruiting` russet `#a8743a`), laid like a field. The tile's sentence says what stands there and
  when it bears; nothing on the map shows a tree's age, its fruit or the season.
- **The orchard** is a farmer workplace (`SimWorld.IsOrchard`: a farm raised as an orchard), so it takes the farm's look —
  `RoofOf(JobKind.Farmer)`: a thatched farmhouse with a chimney and the farmhouse yard, in the farmer's orange — a farm with
  no field beside a ring of green.
- **The apiary** is the beekeeper's workplace under a plain thatched roof (`RoofOf(JobKind.Beekeeper)`) in the trade's
  amber: a little orange house.
- **Worn and ruined** come free with every workplace: the roof colour weathered by `Condition`, a ruin fallen in with dashed
  eaves.
- **The beekeeper** is `new(Rgb.Hex("#d8cfae"), Head.Chaperon, Tool.None, Length.Ankle)` in `PersonPainter.LookOf`: a pale
  smock and a red chaperon, nothing in hand.
- **Carried:** apples, pears, cherries and honey fall to the default (a grey oval); cider, perry and mead are ale's cask.
  **Piled** (`VillageMap.Piles.PileOf`): all seven fall to the default sacks.
- **The bees' reach** while an apiary is placed: the well's ring of dots in honey's colour (`VillageMap.DryYear.cs`).
- **Icons:** `buildings/orchard`, `buildings/apiary`, `trades/beekeeper` and the seven goods are on the probe's
  `ArtAwaited` (`Main.UiIconsProbe.cs`); their rows show glyphs. No build card: the cards fall back to a wash.
- ⚠️ **A bug found on the way, not the art lane's own:** `KeepTheGroundsFields` (`VillageMap.cs`) treats every farmer
  workplace as a farm. An orchard's ground holds no field stage, so its field fill is empty, and `LayTheCrop` hands Godot an
  empty triangle list — `ERROR: Condition "vertex_count == 0"` with a C# backtrace **every time the fields layer is laid**:
  2,601 times in Joe's own `logs/godot2026-12-15T22.02.29.log`, 47,000 in a fifteen-minute mock run (which crawled). The
  fix is one guard (`if (traced.Length == 0) return;` in `KeepTraced`).

## 2. The looks mocked (windowed, `--screen 1`, on a copy of his Ashbourne `larch-heath-28` autosave-1, Spring Y73)

His orchard (apples, 29 tiles) and his apiary as they stand; a pear and a cherry orchard (18 tiles each) and a second apiary
raised through the sim for the mock. Every orchard's ground planted a column an age — 1, 4, 9, 15, 22 and 34 years — so the
three sizes stand side by side; the season set by hand (`ShowTheSeason`), the fruiting ground set by hand.

- **The fruit trees (recommended):** painted in Photoshop as the forest's sprites are (`tree-sprites.md`: 256-px cells,
  the light from the upper left, the ink `#3a2d20`, a soft shadow to the lower right), into one atlas
  `textures/trees/fruit_trees.png` — 9 columns × 6 rows: apple, pear and cherry, two shapes each; the columns young, young
  bare, growing, growing bare, in leaf, in blossom, in fruit, turned, bare. **One tree a planted tile**, so an orchard is
  rows. Three sizes by age against the crop's *bears after* (`BearsAfterYears`): **young** (under a third of it — a small
  crown, a stake), **growing**, **bearing** (full size, a crown 0.92 of a tile). Bearing trees go **blossom** in spring
  (apple pink-white, pear white, cherry pink), **leaf** in summer, **in fruit** while the tile is `Fruiting` (red apples,
  yellow pears, dark-red cherries in clusters), **turned** in late autumn (apple ochre, pear russet, cherry red-orange) and
  **bare** in winter; young and growing trees leaf and go bare only. Seasons crossfade as the forest's do
  (`TreeSeasonAt`). A tile's size jitters a few percent by its position, so rows do not look stamped.
- **Over or under the ground's tint:** the painted ground's teal wash (`WorkGroundColour`, 0.16) is drawn over everything
  under it — crops and forest trees included. **A**: the fruit trees under it, muted; **B (recommended)**: over it, as
  buildings and people are — the trees are what the orchard is for.
- **The ground under the trees:** as today — grass, the orchard's painted outline and tint. *(The flat `Orchard`/`Fruiting`
  tile colours stay for the flat, non-watercolour map, which draws no trees.)*
- **The orchard's shed (recommended):** its own look, not the farm's — a small hipped roof in **shingle**, its own olive-grey
  `#87805e`, no chimney; its yard a picking ladder, crates and baskets of fruit by its stock, the fruit in its colour.
  Worn and ruined as every roof (weathered, then fallen in). **Alternative:** today's thatched farmhouse.
- **The apiary (recommended):** no roof at all — a trodden patch with clover round it; a plank bench across the back and
  **three straw skeps** on it (coiled domes, a knob, the mouth toward the door); **honey crocks** with a cloth tied over, one
  a level of its stock. **Worn:** the straw grey, one skep's crown fallen through, grass up through the patch, the bench
  darker. **Ruined:** the bench broken in two, the skeps over on their sides, the patch dashed.
- **The bees** — first mocked as **seven still bees** over the skeps, in the roof cache. **Joe, mid-mock** (typed in this
  session): *"is there an in-game representation of bees in-game? maybe at the 2 lowest zoom levels, there are bees flying in
  the air near the apiaries?"* — so mocked as he put it (**recommended**): **nine bees flying** about each apiary, each on a
  loop of its own out to a tile and a half, wings flicking; only at the **two closest zoom steps** (48 and 43 px a tile —
  *"lowest"* read as the most zoomed in), only while it is open and the hives are tended (spring and summer). Seen as a
  50-frame animation on the copy of his save (`7c_bees_flying.gif`). Drawn a frame, as people and the bell are: a few
  circles an apiary on screen.
- **The beekeeper (recommended):** the pale smock kept; the chaperon swapped for a **veiled straw hat** — a pale gauze from
  the brim to the shoulders, the face dim behind it; at work, a **smoker** in hand (a tin can with a spout, a breath of smoke).
  *Picking* stays the farmer's own pose at a tree (`orchards-bees.md §8`).
- **Carried:** apples, pears and cherries **in a basket** heaped with the fruit in its colour (cherries smaller, pears
  longer); honey **in a glazed crock**, a cloth tied over it with a red string; cider, perry and mead keep **ale's cask**
  (the request's own words).
- **Piled** in a store: the fruit in **baskets** (as produce and bread are), honey in **crocks**; the three drinks stay
  sacks, as ale's do today (a cask for every drink is its own piece).
- **The bees' reach** while placing: the well's ring of dots in honey's colour, **kept** — it reads, and it is the well's
  vocabulary for *"this far"*.
- **Icons** (Photoshop, the woodcut look on the 256 grid, `p3_icons.jsx`'s line): the orchard a shingled shed with an apple
  tree and a crate of apples; the apiary three skeps on a bench with two bees; their owed versions with the gold medallion;
  the beekeeper's trade the veiled hat with a bee; the goods two apples with a leaf, two pears, a pair of cherries on their
  stalks, a crock of honey with its run and a bee, cider a stoneware flagon with an apple, perry the flagon paler with a
  pear, mead a drinking horn brimming with a bee. **Build cards** for the orchard (rows of trees going back, the shed, the
  ladder and crates) and the apiary (the bench and skeps at the meadow's hedge, clover, bees), 264×336.

## 3. Joe's calls — ✅ all ten taken as recommended (A497; his *"All as recommended"*, then his overnight word)

1. **The trees** as painted — one a tile, three sizes, the five looks of the year.
2. **Over or under the ground's tint** — **B, over** (recommended), or A, under.
3. **The orchard's shed** — **its own shingled shed** (recommended), or the farmhouse as today.
4. **The apiary** — **the bench and skeps, open** (recommended); the bees **flying at the two closest zooms** (his idea,
   recommended) or still over the skeps.
5. **The beekeeper** — **the veiled hat and the smoker** (recommended), or the veiled hat with nothing in hand.
6. **Carried and piled** — fruit in baskets, honey in crocks, the drinks as ale's cask (recommended).
7. **The bees' reach** — the well's dots in honey's colour, kept.
8. **The icons and cards** as drawn.
9. **The empty-fill bug** (§1) — **fixed on `art` as its own commit** (recommended; one guard in `VillageMap.cs`, the
   systems lane told), or left for the systems lane.
10. **His OK for files outside the art table:** `VillageMap.cs` (the orchard shed's paint colour; the fruit trees' draw
    call after the painted ground; the bug's guard), `VillageMap.Roofs.cs` (`RoofForm.Apiary`, `RoofOf(Beekeeper)`, the
    drawing's case), `VillageMap.Yards.cs` (`YardKind.Orchard`, its layout and state), `VillageMap.Infirmary.cs` (the
    orchard's look in `WorkplaceLookOf`), `VillageMap.Piles.cs` (fruit and honey), `PersonPainter.cs` (the veiled hat, the
    smoker, fruit and honey carried), `Main.UiIconsProbe.cs` (the nine names off `ArtAwaited`); new files
    `VillageMap.Orchard.cs` (the fruit trees), `VillageMap.Apiary.cs` (the shed's look, the yard, the apiary) and a probe
    file.

## 4. The build (A497, as built)

- `VillageMap.Orchard.cs`: the fruit trees. **Which tiles hold a tree is an index rebuilt only when
  `world.TerrainGeneration` moves** (CLAUDE.md's rule — never a scan a frame); a frame draws the visible ones from the atlas,
  two cells crossfaded by the season. Each tile's look is pure: `AgeOf(years standing, bears after)` and
  `FruitTreeAt(age, season, fruiting)`.
- `VillageMap.Apiary.cs`: `OrchardLook` and the shed's colour; the orchard's yard and its state; the apiary's drawing into
  the roof cache (laid once a look, never a frame), its state carrying honey and *worn*. **The flying bees**: the apiaries
  an index rebuilt only when `world.BuildingGeneration` moves; a bee's place a pure function of its apiary, its number and
  the view's clock (`BeeAt`); drawn after the people, at the two closest zoom steps only.
- `PersonPainter`: `Head.Veiled`, `Tool.Smoker`, the beekeeper's look; fruit and honey carried.
- `textures/trees/fruit_trees.png` (mipmapped, as the forest's atlas); `textures/ui/icons/{buildings,trades,goods}/` and
  `textures/ui/cards/` (mipmapped, A354); the nine names off `ArtAwaited`.
- **Probe** `orchard and its bees:` (`VillageMap.OrchardProbe.cs`, on the painted buildings' line) — the shed shingled in its
  own olive, lighter than the farmer's dark and weathered; its ladder and crates, fruit only while held; the apiary roofless, a
  bench and three coiled skeps, a crock a level, worn holed and grassy, ruined with the bench in two and the skeps over, no bee
  in its picture; everything on its ground (the yards probe's rule); a tree young for a third of its wait, growing, then
  bearing; blossom, leaf, turned, bare and fruit, the young and growing only leaf and bare; the crossfade's shares; the atlas's
  rows and size; the bees at the two closest zooms only, within reach, moving, each on its own path; the beekeeper veiled with
  a smoker and nobody else; fruit piled in baskets, honey in crocks. ⚠️ The tree index's *not rebuilt while the terrain
  stands* and the two draw calls are not probeable (no probe draws a frame, D340) — the window is their proof.
- **The bug** (§1, call 9): fixed at its root, not with a guard — the fields' cache skips an orchard (`SimWorld.IsOrchard`),
  whose ground is grass and trees and never a field stage; its own commit.
- **Red-checks**: 14 mutants, 14 red (A497). **Seen** windowed on a copy of his Ashbourne: every season, the three fruits, the
  three stages, a film of the bees at 1× — it caught bees over a ruined apiary, which `BeesFlyAbout` now refuses (A497).

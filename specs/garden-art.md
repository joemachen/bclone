# 7D's pictures — rye in the field, the kitchen garden's beds, the gardener, the vegetables carried and piled, and their icons (A499)

> **Status: ✅ BUILT ON `art` (A500) AND MERGED INTO `main` (A501, `c3444885`), NOT PUSHED — every pick my own recommendation, made under Joe's overnight word (relayed by the
> coordinator, 2026-12-16: *"power through the rest of the content packs with your best judgment"*), his to overrule in the
> morning; mocked and built the same night, no sheet put to him first.** Art lane (CLAUDE.md *Two tracks*), branch `art`. The
> request is `fields-garden.md §8` (D1241–D1244). Started at Joe's *"Start 7C's pictures and 7D, fields and kitchen garden,
> together."* (typed in the coordinator's session) — the go-ahead to start, not a look. Mocks outside git:
> `D:/Projects/brushes/garden/` (`garden_looks.jpg` the sheet; `game/` a scratch copy of `art` at `4d7777e6`; `patch.py` and
> `VillageMap.LookGarden.cs` the temporary hook; `render.gd` and `run.sh` the windowed render; `rye/` the rye paintings' script;
> `icons/` the icons' Photoshop script and PNGs).

> ⭐ **A620 (2026-12-24): the beds of §2.2 are PAINTED** (`awaiting-paint.md §2`, Joe's *"Yes, A for all"*), in the same four stages, 0.8 of a tile over all;
> `GardenRow` and `GardenColours` are gone (`GardenCropColour` is the baskets'). §2.2 and §4's vector drawing are the record of A500.

## 1. What was there, read off the code (`4d7777e6`)

- **Rye** (crop 6, D1242) had no painting: its field drew the flat fill (barley's look tinted grey) at every stage, and its
  parched year the same. The dry-year probe's `CropPaintingsAwaited` owed it.
- **The garden's beds** (D1243) drew as a stand-in in `VillageMap.Yards.cs`: a dug square with three furrows and dots of the
  vegetable's colour, the same for sown, growing and ready.
- **The gardener** (`InTheGarden`, `WalkingToTheGarden`) was the plain walking figure of their own trade, the lift hugged in
  their arms between beds.
- **Carried:** the five vegetables fell to the default (a grey oval). **Piled:** all five as sacks. Rye was already on the
  shoulder and in sacks, as the grains are.
- **Icons:** `goods/rye` and the five vegetables on the probe's `ArtAwaited`; their rows showed glyphs.
- The pull-down word (D1240) needs no picture.

## 2. The looks (windowed, `--screen 1`, on a copy of his Ashbourne `larch-heath-28` autosave-1, Spring Y73)

The hook wakes the gardens (`TheGardensWake`: 30 garden homes), gives them the five vegetables in turn, sets every bed's stage
and the season by hand, poses up to six adults in the garden at their first bed, and sows his first farm in rye for the field's
shots. The dry year is set by hand too: the parched share follows the sim's clock, not the season shown.

### 2.1 Rye in the field (`textures/crops/rye/{young,growing,ripe,parched}.png`, 1024², mipmapped, repeating)

Painted with wheat's own brush (`build_crop_stages.py`) and the dry year's (`build_dry_stages.py`) at seed 1242: **young** a
thin grey-green drill; **growing** a taller blue-green than wheat's (rye's glaucous leaf); **ripe** a warm buff, the heads
longer and more nodding than wheat's; **parched** straw-coloured and the least broken of the three crops (rye withers a quarter
where wheat loses half, D1242). Ploughed, stubble and snow are the shared `_ground` paintings.
- **Ripe: warm buff (recommended)**, or a cold grey (passed over: it read as dead beside wheat's gold).
- **Parched: drawn least broken of the three (recommended)**, or wheat's parched tinted.

### 2.2 The garden's beds (`VillageMap.Garden.cs`, drawn into the roof cache with the yard)

A bed is **0.72 of a tile** (leaving a path between two that touch), dug earth `#7c5c3e` in a **woven wattle edge**, with
**three drills**:
- **bare** — the drills dark, nothing in them (spring before sowing, and winter);
- **sown** — a row of pale seedlings along each drill;
- **growing** — each vegetable in its own leaf;
- **ready** — the crop showing in its own colour: cabbage a pale heart, onions bulbs with their tops fallen, carrots orange
  shoulders under the ferns, turnips white roots with a purple crown, beans pods on canes.
- **Recommended:** the wattle bed in vector, in the yard's own style. Passed over: the stand-in's plain dug square, and a
  painted atlas per vegetable (the beds are a few pixels at play zoom, and the vector style matches the yard's things beside
  them).
- **Where the yard is all garden** (no tile left over): the washing line, privy and woodpile are drawn over the beds, as the
  stand-in did (recommended — there is no tile to move them to). Passed over: dropping the privy, or moving it to a corner.
  ⚠️ Seen in the window: a privy on a bed's corner looks crowded; his call. ⭐ **Overruled (A626): they stand clear of the beds, or are left off
  where there is no room** (`building-yards.md §4.2`).

### 2.3 The gardener, the lift carried and piled

- **The gardener holds the farmer's fork, whatever their trade** (an elder's stick laid by for it; a child gets none), at the
  bed and on the way out. At the bed they work the farmer's phrases: **sowing with the basket and the seed's toss in spring**,
  **the fork's lift in autumn**. The lift is set down beside them at the bed and carried in the arms to the store.
  Passed over: the plain walking figure, and hugging the basket between beds.
- **Carried:** a basket heaped with each vegetable's own shape — two cabbages, five onions, carrots with their tops, five
  turnips with purple crowns, a handful of pods. **Piled:** in baskets, as produce is, each heaped in its crop's colour.
  Rye is unchanged: a sheaf on the shoulder, sacks in the store.

### 2.4 The icons (`textures/ui/icons/goods/`, 80×80 masters, mipmapped)

Drawn by the woodcut Photoshop script the other goods use (`icons/p3_icons_garden.jsx`): **rye** a sheaf of long bearded
heads, paler and longer than wheat's; **cabbage** a round head in outer leaves; **onions** two bulbs; **carrots** two roots
with fern; **turnips** white with a purple crown; **beans** three pods on a stalk. Checked at master size and at 20 px.

## 3. The picks — ✅ all as recommended, under Joe's overnight word, his to overrule

1. Rye's ripe in **warm buff** (passed over: grey).
2. Rye's parched the **least broken** of the three crops.
3. The beds **wattle-edged, 0.72 of a tile, three drills**, four stages, vector in the yard's style (passed over: plain dug
   squares; a painted atlas).
4. **The fork in hand whatever the trade**, sowing in spring, lifting in autumn, the lift set down at the bed (passed over: the
   plain walking figure; hugging the basket).
5. The five **carried and piled in baskets**.
6. All-garden yards keep their things **over the beds** (passed over: drop or move the privy). *(Overruled by Joe's "Yes, move them", A626.)*
7. The six icons as drawn.
8. **Files outside the art table**, listed for his review:
   - `GoodsPalette.cs` (rye's colour);
   - `PersonPainter.cs` (`FigureKey.Garden`, the fork, the vegetables carried);
   - `VillageMap.People.cs` (the garden's key and its phrase);
   - `VillageMap.Piles.cs` (baskets);
   - `VillageMap.Yards.cs` (the call; the stand-in deleted);
   - `VillageMap.Watercolour.cs` (rye's paintings in the painted-crops list);
   - `VillageMap.Roofs.cs` (the probe line wired);
   - `VillageMap.DryYearProbe.cs` and `Main.UiIconsProbe.cs` (rye and the five taken off the owed lists);
   - new: `VillageMap.Garden.cs` and `VillageMap.GardenProbe.cs`.

## 4. The build (A500, as built)

- `VillageMap.Garden.cs`: `GardenBed` and `GardenRow`, drawn into the roof cache with the yard (laid once a look, never a
  frame); `GardenColours(veg)` gives each vegetable's leaf, light and crop colour.
- `VillageMap.People.cs`: `InTheGardensWork`, and `GardenWorkOf(state, season)` — the garden's work as the farmer's phrase,
  Sowing in spring and Reaping otherwise. `PersonKeyOf` sets `Garden` and drops the good at the bed.
- `PersonPainter.cs`: `FigureKey.Garden` → the fork; `CarriedVegetables`; the vegetables' and rye's colours.
- Rye's four paintings and the six icons, each `.import` set to mipmapped (the import's default is not).
- **Probe** `kitchen garden and rye:` (`VillageMap.GardenProbe.cs`, on the painted buildings' line). Every expectation is named
  here:
  - each vegetable growing in its own leaf with no crop showing, and ready with its crop part in its crop colour;
  - bare is earth, drills and wattle with nothing growing; sown has seedlings along the drills and no vegetable;
  - nothing of a bed but its shadow past 0.4 of a tile;
  - the five crop colours apart from the earth and from each other;
  - the fork at the bed and on the way, whatever the trade; none for a child or an idle adult; the lift set down at the bed
    and carried in the arms;
  - sowing in spring, the lift in autumn, nobody else touched;
  - a smith's hammer and an elder's stick laid by for the fork, and a farmer's own fork the same;
  - the five carried each its own, none as produce;
  - piled in baskets, never sacks; rye in sacks and on the shoulder.

  Rye's paintings are checked on `painted crops:` and `dry year art:`, the icons on `ui icons:`.
- **Red-checks** (D326): 15 mutants, 14 red, counted in A500. ⚠️ The garden's draw call and the season's look cannot be
  probed (no probe draws a frame, D340); the window is their proof.

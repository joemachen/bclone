# 7H's pictures — the sawpit, the mason's yard, the clay pit and the kiln, their four trades, the six goods, and the roof re-laid (A511)

> **Status: ✅ BUILT ON `art` (A512) AND MERGED INTO `main` (A513, `04578d81`), NOT PUSHED — every pick my own, made under Joe's overnight word (relayed by the coordinator, 2026-12-16:
> *"power through the rest of the content packs with your best judgment"*), his to overrule; mocked and built the same session, no
> sheet put to him first.** Art lane (CLAUDE.md *Two tracks*), branch `art`. The request is `materials.md §8` (D1255–D1257).
> Mocks outside git: `D:/Projects/brushes/materials/` (`game/` a scratch copy of `art` with the working files; `patch.py` and
> `VillageMap.LookMaterials.cs` the temporary hook; `render.gd`, `run.sh` and `shots*.json` the windowed render, `out1`–`out5` its
> shots; `icons/` the icons' Photoshop script and PNGs; `cards_materials.jsx` and `card/` the build cards; `red/` the red-checks).
> ⏸️ **Not decided here, Joe's (`materials.md §12`):** the seven kinds drawn in slate or tile that burn — left as they are (§6).
> 🎨 **What stands in the four yards (§2.1–§2.4) is painted since A653** (`VillageMap.TradeThings.cs`, `awaiting-paint.md §10`). What follows is how it was drawn.

## 1. What was there, read off the code (`281c11bd`, `main` merged into `art`)

- **The buildings:** the sawpit, the mason's yard, the clay pit and the kiln are batch trades (W1), each with a door
  (`SimWorld.HasADoor`). The view drew them with stand-in roofs over no yard of their own. The kiln's firing is a batch's (3
  firewood a firing), so A139's rule already notes its fire: a potter in `WorkingABatch` at a trade whose batch fires. **Batch
  workers are indoors** (A139): the sawyer, the mason, the clay digger and the potter are never seen at work.
- **Two goods from one hut:** the mason's yard makes cut stone or slate, the kiln bricks or roof tiles — whichever the village holds
  fewer of (`materials.md §5.3`); `world.BatchAt(hut)?.Output` says which, at the cost of counting the village's holding.
- **The roof:** a roof's colour is its trade's or kind's (`ColourOf`), its material only the texture — so a home re-roofed in slate
  was its own thatch gold over a slate texture, and read as thatch. `world.RoofAt(site, kind)` says what a building was re-roofed in.
- **Carried and piled:** the six goods had no shapes of their own — carried as the default bundle, piled as sacks.

## 2. The looks (windowed, `--screen 1`, on a copy of his Ashbourne `larch-heath-28` autosave-1)

All four are A86's yards, the roof on the door's end and **the yard the work** — their trades are indoors, so the work is drawn as
the building's own look (A199's, A508's precedent). A yard shows its working things whenever the building has no idle note.

### 2.1 The sawpit
A shingled saw shed (it burns, as its row says) in the woodcutter's layout, the yard half the ground: the dark pit across the yard,
a log over it on two cross-bearers; while it saws, the long pit saw down through the log with its tiller across the top and its box
at the foot, a plank sawn off beside it, sawdust heaped in the pit; planks stacked on bearers by the side (four courses at work,
two idle), a log or two waiting.

### 2.2 The mason's yard
An open lean-to in **slate** — it never burns, the one honest slate among the four — in the woodcutter's layout: the banker (a
squared stone bench); rough stone waiting by the gate; dressed blocks stacked, slates stood on edge in a rack. **What it is making
shows:** cutting stone, a block on the banker with a tooled face; making slate, a thick slab on the banker and three slates split
off it fanned to one side; the stack it is making the fuller. The mallet, the chisel and the chips only while it works.

### 2.3 The clay pit
A low **turf** shelter on the bank (it never burns) in the bakery's layout, the roof a small share of the ground: the wet cut into
the bank — a dark hollow, stepped where the spits were cut, water lying in its lowest corner. While it digs, the spade stood in the
clay, four cut blocks on the lip with a wet sheen, a plank across the wet; idle, the water stands wider and the lip is bare.
⭐ **The turf in turf's own green (`#76804e`)** — the digger's clay brown on a turf roof read as boards in the window.

### 2.4 The kiln
A shingled potter's shed (it burns at its timber roof, as its row says) **in weathered boards' brown (`#7d6650`)** — never the
potter's brick red, which on a roof reads as tile — and, in its yard, **the squat brick kiln**: a dome seen from above, its
courses and joints, its crown, its dark mouth; while it fires, the fire in the mouth and firewood by it, and **smoke from the
crown** — the crown's vent (`KilnVent`) is a flue as a chimney's mouth is (`FluesOf`), so A139's smoke rises from it. No chimney on
the shed. Green bricks drying in a hack, two rows on edge. **What it is making shows:** bricks in a square stack, or roof tiles in
rows.

### 2.5 A roof re-laid
A building re-roofed in slate or tiles (`materials.md §5.5`) is drawn in that roof's texture **and that roof's own colour** — slate
a dark grey barely blue (`#5d6267`), tiles fired terracotta (`#9a4528`) — whatever its kind's. Asked of `world.RoofAt` only while
the village has laid one (`RoofsLaid.Count`), so a village that never re-roofs draws exactly as before. A look that is no pitched
roof (a market, a stall) keeps its own.

## 3. The picks — ✅ all my own, under Joe's overnight word, his to overrule

| # | Pick | Passed over |
|---|---|---|
| 1 | The sawpit a shingled saw shed over the pit, the long saw upright through the log | the stand-in plain shed; a saw-horse (a carpenter's, not a sawyer's) |
| 2 | The mason's yard a slated lean-to over the banker | shingle (it never burns; slate is the honest roof, and the good it makes) |
| 3 | The clay pit a turf shelter in turf green over the wet cut | the clay brown (reads as boards); no shelter at all (no roof to click) |
| 4 | The kiln a boards-brown shingle shed and a brick dome in its yard, smoking from its crown | thatch with a chimney (reads as a cottage); the potter's red (reads as tile on a building that burns) |
| 5 | The mason's yard and the kiln show what they make now — slab or block, tiles or bricks | one look whatever it makes |
| 6 | The work drawn as the building's look (A199's way) | figures at work in a yard the sim never stands them in (A139: indoors) |
| 7 | A re-roof in its roof's own colour: slate `#5d6267`, tiles `#9a4528` | the kind's colour over the new texture (slate washed gold reads as thatch) |
| 8 | Tools: the sawyer's saw, the mason's mallet, the digger's spade, the potter none | the potter with a peel (too small to read) |
| 9 | Planks on the shoulder, bricks in a hod on it; cut stone, clay, tiles and slate in the arms | everything in the arms (planks too long to hold so) |
| 10 | Piled as boards on bearers, dressed blocks, wet lumps, brick stacks, tile rows, racked slates | sacks |
| 11 | Fourteen woodcut icons and four owed versions; four build cards | the stand-in glyphs and colours; the text card |

## 4. Carried and piled

**Carried** (`PersonPainter.LoadFront`): planks — two flat boards on the shoulder, their square pale ends; bricks — a hod on the
shoulder, five red bricks in it and its pole; cut stone — a dressed block in the arms, a top face and tooled lines (its colour
`#d2ccbf`, paler than stone's grey); clay — a wet lump, a cut face and a sheen; roof tiles — three curved tiles nested; slate — a
bundle of thin leaves tied with a cord. **Piled** (`VillageMap.Piles.cs`): planks a board stack on bearers; cut stone a stack of
dressed blocks; clay a grid of lumps with a cut face; bricks a grid of brick stacks; roof tiles rows of tiles; slate racks of slates.

## 5. Icons and cards

**Icons** (woodcut, A101's sizes, 80 px masters with mipmaps; `D:/Projects/brushes/materials/icons/`): goods — three sawn boards
stacked with pale ends (planks); a pale dressed block with its tooling and a chisel on it (cut stone, apart from stone's grey
blocks); a wet lump with a slab cut off it (clay); a bonded brick stack (bricks); curved tiles in courses (roof tiles); a fan of
three blue-grey slates with nail holes (slate). Buildings, each with its owed version — the shingled shed beside a log on trestles
with the saw upright (sawpit); the slated shed and the banker with a dressed block and mallet (mason's yard); the turf shelter, the
pit with water and cut clay blocks (clay pit); the brick dome with its glowing mouth and smoke from its crown, fired bricks by it
(kiln). Trades — the pit saw upright with its tiller and box (sawyer); the mallet and chisel over a dressed block (mason); the clay
spade in a wet lump (clay digger); the brick mould with clay struck in it, a brick and a tile before it (potter). **Cards** (264 ×
336, mipmapped; `cards_materials.jsx`): the saw shed and the pit with its log, saw and boards; the slated shed, the banker, blocks,
racked slates and chips; the turf shelter by the water, the stepped pit, cut clay and the spade; the brick kiln smoking, firewood,
the hack of green bricks under its roof, fired bricks and tiles.

## 6. The build (A512, as built)

- `VillageMap.Materials.cs` (new): the four looks; the kiln shed's and the clay pit's colours; `RoofPaintOf`, `RoofedColour`;
  `MakingOf` and `TwoGoodYardOf` — the sim's choice asked **once a sim tick per hut** and kept (CLAUDE.md: never per frame); the
  four yards; the stacks (`SawnStack`, `BlockStack`, `SlateRack`, `BrickStack`, `TileStack`); `KilnVent`.
- `VillageMap.Yards.cs`: `YardKind.Sawpit`, `MasonsYard`, `ClayPit`, `Kiln` (batch rows; the woodcutter's layout for the first two,
  the bakery's with a 0.4 roof for the others). `VillageMap.Roofs.cs`: the four looks by trade; `FluesOf` finds the kiln's vent.
  `VillageMap.cs`: `ColourOf` for the four trades; the roof colour through `RoofedColour` for the library, stores, workplaces and homes.
- `PersonPainter.cs`: the four trades' hats, tools and aprons; the six carried. `VillageMap.Piles.cs`: the six piles.
  `GoodsPalette.cs`: cut stone `#d2ccbf`. `TradeGlyph.cs`: a comment. `Main.UiIconsProbe.cs`: the fourteen off `ArtAwaited`.
  `VillageMap.YardsProbe.cs`: the four new yards in its table. `VillageMap.PeopleProbe.cs`: `materials:` after `kitchen:`.
- View files outside the art table, at the overnight word, listed for his review: `VillageMap.cs`, `VillageMap.Yards.cs`,
  `VillageMap.Roofs.cs`, `VillageMap.Piles.cs`, `VillageMap.YardsProbe.cs`, `VillageMap.PeopleProbe.cs`, `PersonPainter.cs`,
  `GoodsPalette.cs`, `TradeGlyph.cs`, `Main.UiIconsProbe.cs`; new `VillageMap.Materials.cs`, `VillageMap.MaterialsProbe.cs`.
- ⏸️ **Not touched — Joe's to call (`materials.md §12`):** the library, the great library, the smithy, the bakery, the tailor's shop,
  the trading post and the barn are still drawn in slate or tile though they burn. `materials.md §8` recommends drawing them
  shingle or thatch until re-roofed; that changes how seven known buildings look, so it waits for him.

## 7. Seams for the systems lane (not drawn here)

- The four trades work indoors, so no figure is ever seen sawing, dressing, digging or firing. Making the mason's yard and the clay
  pit doorless (outdoor work, as the quarry's) would be a systems change.
- The clay pit's cut lies on the yard's side of the building, not necessarily toward the water: the yard faces the door, and the
  site's water is not read.

## 8. The probe — `materials:` (`VillageMap.MaterialsProbe.cs`, on the people's line after `kitchen:`)

Every expectation named from this spec: the four looks' materials and yards; the clay pit's turf `#76804e` and the kiln's shed
`#7d6650`; the kiln one flue (its vent) and no chimney, the other three none; each yard working and idle as §2.1–§2.4 — the saw and
sawdust, the tooled block or the split slab and the mason's tools, the spade and cut blocks, the kiln's fire, bricks or tiles
stacked by what it makes; `MakingOf` 1, 2 and 0; `RoofPaintOf` slate `#5d6267`, tiles `#9a4528`, its own when never re-laid or no
pitched roof; planks and bricks on the shoulder and the rest in the arms; the six carried shapes apart from each other and from
logs, stone, firewood, iron, bread and cheese; the piles' parts and never a sack or a log. `building yards:` holds the four new
yards. `ui icons:` checks the fourteen icons, the build bar's line the four cards. **Red-checked** (A512): 25 mutant edits in four batches on a scratch copy refreshed from `art` each batch with the hook taken out (`red/`): the 24 guards every one seen red, none a zero, and the four new rows of `building yards:` with them. Nothing is
drawn headless (D340): the buildings, the smoke and a re-roofed home are the window's proof.

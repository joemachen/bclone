# W8's pictures — the dry year on the fields, the well's reach, the warning's face and the chip (A373)

> **Status: ✍️ SPECCED, JOE'S PICKS IN (A373, 2026-12-01, *"All as recommended"*, typed in the art session) — 🔨 being built on
> `art`.** Owner: Joe + Claude Code, the art lane (CLAUDE.md *Two tracks*), branch `art`. `drought.md §8` is the ask; the systems
> lane built drought with stand-ins (D1011) and merged it (D1012). Mocks: `D:\Projects\brushes\w8\dry-year\` (sheets `1_…`–`5_…jpg`;
> `game\` a scratch archive of `art` at `ea6629e6`; `VillageMap.DryMock.cs`, `Main.DryChipMock.cs`, `hook.py`, `hook2.py` the scratch
> hooks; `ZzDryPose.cs` the posed saves; `build_dry_stages.py` and `paint_faces.py` the paintings).

## 1. What is there today (D1011's stand-ins)

- `VillageMap.DrawTheDryYear`, called from `DrawHeaps` — **the heaps' layer, over the canopy and the roofs**: a green ring at the
  reach of **every** standing well while a dry year is told or under way; a tan square (`ParchedWash`) on every unwatered sown tile
  through a dry spring and summer; a brown square with three strokes on every withered tile in its autumn. ⛔ **Joe's play (D1012):**
  *"they spill past the field over trees and roofs"* — they did not (every square is a real sown tile), but squares drawn over the
  canopy read that way, and a round field's edge tiles poke past its curve.
- `MomentGlyph`'s `DryYear` case (a tan field and strokes), `moments/dry-year` on `ArtAwaited`.
- ⛔ **Found while mocking:** the warning (`MomentMark.DryYear`) is a *passing* moment — the small banner that fades — and that
  banner draws **no mark at all**. So the face would never have been seen, painted or not; only a waiting moment's paragraphs carry
  marks (`ShowTheParagraphs`).
- The strip's chip `_dryYearLabel`: the words *"·  A dry year"* (or *"… coming"*), muted, no picture.

## 2. Joe's picks (A373, *"All as recommended"*, from the five sheets)

1. **The parched summer field — painted, full strength.** Each crop's growing stage painted dry (`textures/crops/<crop>/parched.png`):
   thinner, broken straw-yellow rows, cracked earth between — laid over the sown crop on the **fields' layer** (A126), so under the
   canopy and the roofs, cut to the field's own traced edge. It creeps in through spring (0.6 × the turn of the season) and is whole
   through summer; gone at the Fall turn (the ripe tiles ripen gold, the withered go brown).
2. **The green round a well — a circle.** The parched painting is laid on the sown ground **less a circle of `drought_well_reach_tiles`
   + ½ round each standing well**, cut along the field's curve. ⚠️ The sim's rule is tile centres within 6 (`IsWatered`); the circle
   agrees with it to within half a tile at its rim (a watered tile's far corner may show dry, an unwatered tile's near corner green).
   The autumn tells exactly, tile by tile. The river's 2-tile strip stays green **by the tile** (`IsWatered` and no well within reach).
3. **Withered at the harvest — by the tile.** `textures/crops/_ground/withered.png` (brown broken stalks lying across the rows, a few
   snapped stubs, cracked earth — darker than the ripe gold and than the reaped stubble) on each tile of `SimWorld.WitheredTiles`, cut
   from the field's fill (its square inside, the field's curve at the fence), its edge pooled a little darker — countable.
4. **Placing a well — a ring of drops.** While a well is held to be placed **and** a dry year is told or under way: small blue drops,
   inked, round its reach (`reach + ½` tiles). **Nothing at rest**: the stand-in's rings round every standing well go.
5. **The warning's face — (A)**: a low sun over cracked earth, three stalks bowed over (`icons/moments/dry-year.png`, 104 master, the
   woodcut look of A100/A101). **And the passing banner learns its moment's mark** — the face beside its words, as a waiting moment's
   paragraphs have it (sheet 5's second row).
6. **The strip's chip — a small sun over a crack, then the words, muted** (`icons/alerts/dry-year.png`, 20 logical, 80 master):
   *"· [icon] A dry year"*.
7. **The files** — outside the lane's table, his OK: `VillageMap.cs` (the field builder's hook and its cache key; `DrawTheDryYear`
   and its call gone; the ghost's ring hook), `VillageMap.Watercolour.cs` (`LayTheFields`' hook), `Main.cs` (the passing banner's mark;
   the chip's dot and icon), `Main.Strip.cs` (the tallest-strip test's words), `Main.UiIconsProbe.cs` (`ArtAwaited`, the chip's
   check). New: `VillageMap.DryYear.cs`, the five pictures.

## 3. How it is built

- **`VillageMap.DryYear.cs`.** `KeepTheDryYear(field, traced)` — called by the field builder for each farm after its stages, and
  only while a dry year is under way or tiles lie withered: the parched triangles by crop (pick 2), the withered triangles and their
  traced edges (pick 3), in tile space, kept in `_dryFills` beside `_fieldFills`. `LayTheDryYear(canvas)` — on the fields' layer after
  the crops, before the edges and the snow, so the snow lies over it and the night tints it with the rest of the layer.
- ⛔ **Nothing derived per frame** (CLAUDE.md): the geometry is built where the field's is (`_outlinesTracedAt…`, rebuilt only when
  the zones, terrain, buildings, walls or standing change) and the cache learns one more key: the dry state
  (`DryYearNow`, the withered count). The circle cut is `Geometry2D.ClipPolygons` per fill triangle against the wells near the
  field, at that rebuild only. A frame adds one textured triangle array per crop's parched ground and one for the withered.
- **The ring of drops** — `DrawTheWellsReach()` at the head of `DrawTheGhost`, map layer, as the ghost itself is.
- **The banner's mark** — `BuildThePassingPanel` puts the body in a row with a mark slot; a moment with a mark shows `MarkFor(mark)`
  there, one without hides the slot and the body takes the whole width.
- **The chip** — a muted dot and an icon slot before `_dryYearLabel` (its words now *"A dry year"* / *"A dry year coming"*), shown
  and hidden with the label (its `VisibilityChanged`), so every place that sets the label's visibility keeps working.

## 4. Guards (the probe; red-checked, D326)

- `dry year art:` (map) — the three paintings load and are not the growing / stubble ones; a made-up round field with a well at its
  edge: the parched ground lies wholly inside the field, none of it within the circle, and its area is the field's less the
  circle's share within a few per cent; a made-up withered set: its area is its tiles' and inside the field; with no dry year, nothing
  is kept.
- `dry year:` (strip, extended) — the chip's icon shows with the words and hides with them.
- The passing banner: a marked moment shows its mark, an unmarked one none (`TheMomentSpeaksInParagraphs`'s neighbour).
- Draw-time only, written down as zeros if a probe cannot reach them: the drops' ring, the layer's order under the canopy.

## 5. Joe's play

`.\run.bat` from the art worktree, or once merged; his `dry-year-hollowmere` (Winter, Year 84) shows the warning in a few days, and
a labelled copy stepped to the dry summer is handed over with the build.

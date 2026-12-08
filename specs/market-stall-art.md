# Spec: the market stall on the map — mocked

> **Status: ✍️ MOCKED ON `art` (A428, 2026-12-08) — ⏸️ JOE'S PICK BY EYE (§3). NOTHING BUILT.** The art lane's second half of
> W14's request (`market-stand.md §8`): the stall's build-bar icon is in (A193–A195); this is its painted look on the map. Today,
> with the watercolour on, a stall is drawn as the full market's painting squeezed onto its 2 × 1 — three little awnings on a
> strip of ground. It should be a small stall: an awning over a counter, in the market's family, plainly smaller than a hall.

## 0. The seam

A stall is a store of the market's kind (`StoreKind.Market`, 2 × 1, `SimWorld`'s `BuildingKindOf(store)` says
`BuildingKind.MarketStall`). `VillageMap.DrawStores` asks `RoofOf(building.Kind)` — the store's kind — so the stall gets the
market's look, `RoofForm.Market`, and the market's yard. The painted stall is a look of its own, chosen where the store is
drawn by what it was built as. View only: nothing in the sim changes, nothing is saved or hashed, no golden moves. With the
watercolour off the stall keeps its glyph, as every building keeps its own.

## 1. How the mocks were made

In the game itself, not drawn: a scratch copy of `art` (`D:\Projects\brushes\stall\game`, never committed) with the stall
painted three ways behind a switch (`patch_game.py`, `patch2.py`), on a copy of his own Ashbourne (`ashbourne-larch-heath-28`,
autosave of 2026-12-06, tick 33,795) — two stalls and a full market, all standing. The watercolour on, 1600 × 1000, the camera
put on the stall and on the market at the closest zoom (48 px a tile), then at four wheel steps out (30.5 px a tile, a usual
play distance) with the stall and the market in one frame (`render.gd`, `run.sh`, `compose.py`). The second stall stands
under the trees' crowns and is not shown.

Sheets in `D:\Projects\brushes\stall\`:
- `stall_close.jpg` — the full market for scale, today's squeezed market, S1, S2, S3, at the closest zoom, the counter as
  the save has it (full);
- `stall_close_empty.jpg` — S1, S2, S3 with nothing on the counter;
- `stall_play.jpg` — the four at play distance, the stall top right, the market the square at left.

## 2. The three looks

Each stands on the market's own ground (its earth and its inked edge, at the stall's size), its counter on the stall's long
side nearest its door, and lays its goods on the counter by the stall's stock, in four levels, as the market's yard does —
two baskets, then two bolts of cloth, then a basket of greens, then one of grain; a bare counter when it holds nothing.

- **S1 — a striped lean-to awning over a counter (⭐).** The market's awning — cream with stripes in the market's colour, every
  0.13 of a tile — over the back half, sloping down to the front and lit as one face, a scalloped hem along its front edge
  and a post at each front corner; a plank counter in front of it. The closest to the brief, and the market's family at a
  glance: the same stripes, one awning instead of three.
- **S2 — a little timber booth.** A dark shingle roof over the back third, a striped flap let down from its eave over the
  counter. Reads as built, which it is (18 logs, 15 stone), and stands apart from the market most — but the roof makes it
  read as a small house first and a stall second.
- **S3 — a plain cloth canopy.** A cream canopy with a hem in the market's colour on four poles, over a long counter. The
  quietest; from four steps out it loses the stripes that say *market*.

What none of them changes: the store's stock bars (D419, his rule that every store shows what it holds) are drawn over every
store by `DrawStores` and still sit across the stall's awning, as they sit across the market's; the full-store ring; the door.

## 3. His calls

- **M1 — which look.** ⭐ **S1**, the striped lean-to: an awning over a counter in the market's stripes, plainly one stall of
  the market's kind. S2 reads as a hut; S3 drops the stripes that tie it to the market.
- **M2 — his OK for four view files outside the lane's table, asked by name** (all view only, no sim):
  `VillageMap.cs` (in `DrawStores`, the stall takes its own look where its store is drawn — a few lines);
  `VillageMap.Roofs.cs` (the stall's drawing, `RoofForm.Stall`, beside the market's); `VillageMap.YardsProbe.cs` (one
  line: the stall's probe line rides on `building yards:`'s return, as the tavern's does); a new
  `VillageMap.StallProbe.cs` (the probe's check). ⭐ Yes.

## 4. Planned, once he picks

- `RoofForm.Stall` and the picked drawing in `VillageMap.Roofs.cs`; `RoofOf(BuildingKind.MarketStall)` the stall's look with
  the market's yard read; `DrawStores` asking it for a store built as a stall.
- **The probe's line `market stall:`** — the stall's look is its own, not the market's; a store raised as a stall is drawn
  with it and the market is not; its pieces stay on its ground at four turns; its counter is on the door's side; its goods
  follow its stock, none at 0, more at each level; its awning in the market's colour. Red-checked with mutants, the reds
  counted (D326).

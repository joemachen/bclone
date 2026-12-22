# Spec: The quarry and the mine painted

**Status:** ✅ **BUILT on `art` (A556, 2026-12-21), MERGED INTO `main` (A558) AND PUSHED (D1348).** Joe's pick of the mocks, *"All but the cemetery"*. Probed
(`pits painted:`), seen in a window on his autosave-1 copy. **A559 (on `art`, not merged):** at the river's edge the palisade and the floor
are pulled onto the painted bank instead of standing out over the water (`painted-crops.md §12`).

## 1. Why

Joe's Stonebridge notes, 2026-12-20: *"what about the mining and quarry pits?"*. A worked face's floor (D461) was one flat colour, grey for
the quarry and pink-brown for the mine, and D613's palisade round a claim was the pen's line with a dot for each post. Mocked
(`stonebridge-mocks/pits48.jpg`, `pits96.jpg` in the notes folder): worked stone, rust-red spoil, a stake palisade.

## 2. What it is

- **The floors.** Two paintings from Photoshop (`D:/Projects/brushes/stonebridge/ps/ground.jsx`, `stone` and `spoil`), 512 square,
  repeating both ways: `textures/ground/floor_quarry.png` (Terrain.Rock) and `floor_mine.png` (Terrain.IronDeposit), mipmapped. Laid on
  D461's floor fill, its traced shape unchanged, with the crops' world-anchored UVs rescaled to one repeat per 1.78 tiles (the mock's 288
  pixels a tile), so a pan never slides them (`LayThePaintedFloor`, `VillageMap.Pits.cs`). Any other seam keeps its flat colour.
- **Under the wash.** The fields' layer draws behind the map, and the map's work-ground wash (#4a9ba8 at 0.16) lies over every floor.
  The mock was laid on a finished screenshot and skipped it, so the paintings are set to undo it exactly —
  (painted − wash × 0.16) / 0.84 (`D:/Projects/brushes/stonebridge/graded.py`) — and show as painted: the quarry's floor measured
  159,154,143 on screen against the mock's 162,158,147.
- **The palisade.** One strip (`ground.jsx`, `palisade`): sharpened stakes, their heads at the top, 1024 × 112
  (`textures/ground/palisade.png`, mipmapped). Laid along D613's line, unsmoothed, **0.05 of a tile inside and 0.21 outside** (the mock's 0.26
  wide, 0.08 out), the heads to the claim's side, a whole number of repeats round (one every 2.38 tiles). Drawn instead of the pen's line and
  its posts; a site's at 0.35, as before (`PalisadeStrips`, `DrawThePalisades`). With the ground, so under the leaves.
- **Re-made with the ground** (`RetraceTheGround` re-makes the palisades alone), never a frame. With the watercolour off, or a painting
  missing, the flat colour and the pen's line and posts as ever. Floors are not snowed on, as before.
- ⛔ **View only:** the claim and the face are the sim's.

## 3. Verification

The probe's `pits painted:` line, from the spec: both floors 512 square, repeating, mipmapped, each to its own seam, none to a field or
the grass; the palisade 1024 × 112, repeating, mipmapped; round a five-by-four claim, every stake's head nearer the claim's middle than its
foot, the strip between 0.26 and twice that across (mitred corners), whole repeats round. The retrace probe compares the strips.
Red-checked: four breaks (the quarry's floor missing, the quarry given the mine's floor, the heads outside, the palisade missing) → every
one caught, the first only when run again alone, because the second break handed the quarry a floor that exists.
Seen in a window (his autosave-1 copy, Stonebridge's quarry and mine; one screen on, nobody at the PC for nine minutes): 48 and 96 by
day, 48 by night and in winter.

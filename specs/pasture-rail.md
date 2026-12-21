# Spec: The barn's post and rail, smoothed through the tile steps

**Status:** ✅ **BUILT on `art` (A555, 2026-12-21), NOT MERGED, NOT PUSHED.** Joe's pick of the mocks, *"All but the cemetery"*. Probed
(`pasture rail:`), seen in a window on his autosave-1 copy.

## 1. Why

Joe's Stonebridge notes, 2026-12-20: *"any buildings that haven't [been painted] … barn fencing?"*, then *"why do the barn fences have
staircasing?"* and *"also we'll need to figure out how fences and tree canopies work together"*. A barn's pasture fence was the pen's thin
brown line along D610's trace: the fenced tiles traced in whole tiles and rounded, so a diagonal side made of tile steps showed as a wavy
line. Mocked (`stonebridge-mocks/fence_smooth48.jpg`, `fence_under_trees_48.jpg`, `fence_under_trees_96.jpg` in the notes folder): painted post
and rail, or wattle hurdles; laid along today's steps, or smoothed through them; and under the tree crowns. His pick: post and rail,
smoothed, under the trees.

## 2. What it is

- **The painting.** One strip from Photoshop (`D:/Projects/brushes/stonebridge/ps/ground.jsx`, `rail`): two rails, a post every 144
  pixels with its cap, a soft shadow below, 1152 × 96, repeating along its length (`textures/ground/rail.png`, mipmapped).
- **Where.** Along D610's line (`PastureFenceLines`' trace), smoothed: sampled every tenth of a tile and a running mean **1.6 tiles** long
  taken along it **twice** (`SmoothedAround`), then the gate cut out exactly as D610 cuts it (`CutAtTheGate`). **0.36 of a tile wide**,
  centred on the line, a whole number of repeats along each run (a post every 0.54 of a tile), the caps to the pasture's side
  (`PastureRails`, `VillageMap.PastureRail.cs`; the strip is the headland's builder, `StripAlong`, A554).
- **When.** With the watercolour on: the rail replaces the pen's line (the line stays in `_zoneOutlines`, skipped by the painted map, and
  drawn as before if the painting is missing). A fence still being built is drawn at 0.35, as the line was. Built with the trace, never a
  frame.
- **Under the leaves.** The fence is drawn with the ground (`DrawTheZoneOutlines`, inside `DrawValley`), before the painted canopy (A36),
  so a crown that overhangs it hides it. The mock had to put the crowns back because it was laid on a finished screenshot; the game
  already drew the line under them.
- ⛔ **View only.** The walls, the gate and where a beast or a walker is stopped are the sim's and unmoved. The smoothing moves the
  drawing up to 0.27 of a tile off D610's line on a round or square pasture (the probe measures it; the bound is half a tile).

## 3. Verification

The probe's `pasture rail:` line, from the spec and never the code: the painting 1152 × 96, repeating, mipmapped; a diagonal band's
staircase side run straight (its wobble off a straight diagonal 0.08 → 0.00 tiles); a round and a square pasture within half a tile of
D610's line (0.27); the square's gate one tile open (two open runs, nothing within 0.45 of its middle, each ending within 0.6); the caps
inside and a whole loop a whole number of repeats round. The retrace probe compares the strips with the other traced lists.
Red-checked: five breaks (a missing painting, no smoothing, no gate, the caps outside, a six-tile window) → five faults.
Seen in a window (`--screen 1`, his autosave-1 copy, Stonebridge's barn): at 48 and 96 by day, by night and in winter.

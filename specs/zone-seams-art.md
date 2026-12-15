# Spec: where two buildings' ground meets — one seam, and no staircase

> **Status: ✅ BUILT ON `art` (A454, 2026-12-12); note 7 reproduced and read (A455, §4); MERGED INTO `main` AT JOE'S WORD (A456, *"b1, turn looks right, merge art"*), PUSHED (inside D1156's push, A479); ✅ HIS LOOK APPROVED AT PHASE 6'S CLOSE — *"all are approved"* (D1225), the zone seams and note 7 among the look calls it answered.** *(Read "⏸️ HIS LOOK ON HIS OWN FIELDS AND WHETHER NOTE 7 WAS WHAT HE SAW — NOT YET SAID." until A489.)*

## 0. His words, and what this is

Joe's Willowdale note 5, relayed by the coordinator: where two zones meet, each traced its own outline, and D857 (a field drawn over a
quarry) kept every corner near somebody else's ground exactly where it was painted — *"which draws a staircase. Trace the shared
boundary once and have both shapes follow the same smoothed seam, so they still never cross."* On his Willowdale save (a copy, Year
47) the staircase was the forester's ring beside his farm's field.

## 1. What was there (read from his save, not guessed)

The owners of each quarter-tile round the farm (id 70) and the forester's hut (id 16), dumped from the copy: the two grounds **touch
along four quarter-tiles only**. Mostly they stand a quarter-tile or more apart, and the forester's ring runs away from the field on a
diagonal of quarter-tile steps. D857's pin reached two quarter-tiles (`RimReach`, the most any corner's rounding can move), so every
step of that diagonal near the field was pinned — the ring drawn as the staircase of its cells, although a quarter-tile step is cut at
its middle, half a quarter-tile, and could never have reached the field. Where two grounds DO touch, the shared edge is a staircase of
whole tiles (one owner a tile, `ZoneMap.SetWorkGround`), each shape pinned it, and each drew it alone.

## 2. What is built (`ZoneOutline.cs`; `VillageMap.cs` passes who owns each cell)

- **Each corner's own reach** (`Pinned` → `CutAt`, `Reaches`): a corner is pinned only where its own first cut — at most
  `CornerCutTiles`, at most half its longer side — could reach somebody else's cell. Everything that could cross is still pinned
  (D857's notch check is unchanged and green); everything that could not is rounded.
- **One seam where two grounds touch** (`Seams`, `Trace(..., seamWith:)`): a run of edges with the same neighbour across it is a seam;
  its corners are not pinned, the two ends where the neighbour changes are; and on the first pass its corners are cut at the middle of
  their runs, uncapped — the middles of an even staircase lie on its diagonal, and they are the same points walked from either end. So
  both shapes hand the rounding the same corners, the same ends and the same cuts, and their outlines lie on one curve: neither crosses
  the other and nothing opens between them.
- A seam corner whose middle cut could reach a THIRD owner's cell is no seam corner, and is kept as any other — the same answer from
  both shapes.
- Used for the work ground's outline and fill, the field's outline and the worked face (`VillageMap.TraceTheZonesIfTheyMoved`). The
  field's crops are still clipped to its cells (`ClipToCells`), as before.

## 3. Proof

- **Pictures** on a copy of his Willowdale save, the same frame before (`main`'s tip) and after:
  `D:\Projects\brushes\willowdale-notes\seam_before_after.png` (and `seam_corner_zoom.png`, where the field and the ring touch).
- **The probe's `zone outlines:` line**, three checks: (1) a square split on the diagonal in whole-tile steps between two owners —
  rounded alike, 0 overlapping and 0 uncovered sample points, the seam 0.00 cells off its diagonal (want 0.1 at most; the end bends
  into its kept corners are left out); (2) two staircases of quarter-tile steps a cell apart, each kept clear of the other — both
  rounded beside the gap, and no outline inside the other's cells; (3) D857's notch, unchanged.
- **Red-checked 5 of 5** (A454); the old-reach mutant first scored zero, until the count left out the ring's far side. ⚠️ The third-owner rule (§2) has no probe check: a guard that would score zero today, written down.

## 4. Note 7 — farmland painted beside a forester's ring looked odd while painting, then fine (A455)

Joe, relayed by the coordinator: farmland painted next to a painted forester zone *"looked odd while being painted, then fine"*.

- **Reproduced on a copy of his Willowdale save:** the farm's ground brush (farmhouse 70) dragged as a hand drags it — a press, forty
  motions with the button held, the release — along the edge where his field meets the forester's ring (16), shot every five
  motions and after the release. Sheet, before (`main`'s tip) and after A454: `D:\Projects\brushes\willowdale-notes\note7_stroke_before_after.png`.
- **What is odd only while painting:** two edges disagree over the same ground. The brush's red — the ground the sim refuses — is
  WHOLE TILES (a tile any of whose quarters another building holds is refused: one owner a tile, `ZoneMap.SetWorkGround`), traced and
  rounded on its own; under it the zones' outlines drew D857's staircase. So the red ran past the ring's drawn edge into the quarter-tiles
  between, and the stairs showed through it. Released, the red goes, and only the outlines are left — "then fine".
- **Ours, and fixed by A454:** the staircase under the red; after A454 the ring's edge is one smooth line there too.
- **Not changed, and not ours to change:** the red covering whole tiles. It is the sim's truth — those free quarters cannot be painted
  either — and drawing it to the quarters the forester holds would show ground as paintable that is not.
- **If what he saw was something else** (the field's furrows appearing, a flicker), this did not reproduce it; a screenshot or the save
  would settle it.

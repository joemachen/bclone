# The animals, painted (A550)

> **Status: 🔨 BEING BUILT ON `art`, A PIECE AT A TIME — the boar ✅ built (A550), not merged, not pushed; the rest of the animals next.**
> Art lane (CLAUDE.md *Two tracks*), branch `art`. Joe's Stonebridge play notes, 2026-12-20, relayed by the coordinator: *"compared to the
> other animals, those boars look awful haha. can we put all animals through the medieval watercolor treatment process?"*. Mocked on
> copies of his `stonebridge-hare-vale-27` saves (the notes folder's `stonebridge-picks.md`, pictures in `stonebridge-mocks/`), and he
> picked *"All but the cemetery"*. Paintings and their scripts outside git, in `D:/Projects/brushes/stonebridge/` (`ps/beasts.jsx`
> paints all eighteen kinds × three poses; `png/` holds them).

## 1. What was there

Every animal was drawn by code: a filled body and head, a pen line round them, stick legs that swing (`VillageMap.Beasts.cs`, A298
onward; the boar's crest, snout and tusk A503). The people, roofs, crops and trees had been painted since A85–A130, so the drawn
animals stood out, the boar most of all.

## 2. The look

Each kind is painted in Photoshop in the A537 watercolour hand (`wc.jsx`): a wash body with its shade underneath and light on top, a
broken pen line round it, the legs and head as their own layers. Three poses, side-on and facing right: a **step**, the **other step**,
and **grazing** (head down). The painted outline is heavier than a sheet would want (`INKK` 2.6), so it holds at play zoom beside the
people and trees: judged in the game, never on a sheet (A142).

| Kind | Built | Sheet |
|---|---|---|
| Boar | ✅ A550 | `textures/animals/boar.png`, 3 cells of 288 × 150 |

## 3. How it is drawn (`VillageMap.BeastsPainted.cs`)

- **One sheet a kind**, three cells across in pose order. Each cell is cut out once, again mirrored to face left, and kept as six
  textures. Missing sheet → `GD.PushError` once and the kind is drawn as before.
- **The feet** stand at `BeastFeetX` (139.2 px) across every cell and at the kind's `FeetY` down it. **One length** of the beast is
  `BeastPaintedUnit` (240) sheet pixels. Drawn length = the look's `Len` × the kind's `Length` × `BeastPaintedSize` (1.15).
- **The pose:** grazing → the third cell; walking → the step or the other step by the sign of the legs' phase (`PaintedPoseOf`).
- **Painted only:** watercolour off, every animal is drawn exactly as before.
- **Order:** the beasts are drawn inside the pen's pictures (one triangle array a batch, D1313). A texture drawn inside one would
  land under every pen stroke in it, so `PenGivesWay()` lays what the pen holds first. The shadow is the drawn beast's ellipse.
- **Night:** drawn × white, as the drawn animals' own colours were, so they darken with the valley.

## 4. The probe: `painted beasts:`, after `farmyard:`

Each painted kind's sheet loads at three cells of its row's size; the walking poses' lowest painted row is within 3 px of `FeetY`;
nothing painted touches a cell's edge; the left-facing pose is the right's mirror; the pose follows the gait; the kinds not yet
painted have no painting. Red-checked (A550): `FeetY` moved, the mirror left out, the boar's painting given to the sheep → 5 faults.

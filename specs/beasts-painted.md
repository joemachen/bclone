# The animals, painted (A550)

> **Status: ✅ BUILT ON `art` — the boar (A550), then every other animal but Tobin's two oxen (A552); not merged, not pushed.**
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

Sizes were matched by measure, not by the mock: the boar, which Joe saw and approved, came out about 1.1 × the drawn boar's
height-and-length (the square root of the two boxes' areas, at twice play zoom); every other kind's `Length` is set so it comes out
the same 1.1 × its drawn self. In the mock the deer and hart were 1.4 ×, the cow 1.27 ×, the sheep 1.04 ×, the rabbit 0.96 ×.

| Kind | Built | Sheet (3 cells of) | Feet (x, y) | Length | Drawn where |
|---|---|---|---|---|---|
| Boar | ✅ A550 | `boar.png` 288 × 150 | 139.2, 134.4 | 1.1 | `DrawTheLook` (the woods' edge) |
| Cow | ✅ A552 | `cow.png` 320 × 195 | 139.2, 177.6 | 1.04 | `DrawTheBeast` |
| Deer, hart (1 in 3 by seed) | ✅ A552 | `deer.png` 360 × 300, `hart.png` 384 × 350 | 139.2, 288 / 336 | 0.9 | `DrawTheBeast` |
| Sheep, shorn | ✅ A552 | `sheep.png`, `shorn.png` 288 × 160 | 139.2, 148.8 | 1.1 | `DrawTheLook` (pasture and fold) |
| Pig, spotted (1 in 3) | ✅ A552 | `pig.png`, `spotted.png` 288 × 150 | 139.2, 134.4 | 1.12 | `DrawTheLook`, the young smaller (`Young`) |
| Goat: tan, white, dark | ✅ A552 | `goat.png`, `goat_white.png`, `goat_dark.png` 288 × 200 | 139.2, 192 | 1.12 | `DrawTheLook`, by `GoatOf`'s coat |
| Hen: russet, white, grey | ✅ A552 | `hen.png`, `hen_white.png`, `hen_grey.png` 288 × 250 | 139.2, 244.8 | 0.93 | `DrawAHen`, grown ≥ `ChickBelow`; pecking three dips a stride |
| Rabbit | ✅ A552 | `rabbit.png` 352 × 235 | 168, 228 | 1.14 | `DrawARabbit`: sitting, or stretched mid-hop (lift > 0.15), lifted as the drawn one |
| Drake, duck | ✅ A552 | `drake.png`, `duck.png` 352 × 190 | 168, 148.8 (the waterline) | 1.03 | `DrawAFowl`, over its drawn reflection and ripples |
| Chick | drawn | — | — | — | a ball of down, too small to tell |
| Tobin's two oxen | drawn | — | — | — | the yoke, the pole and the horns are drawn on the drawn ox's head: painting them is painting his wagon with them (⏸️ Joe's) |
| The hunted deer's carcass | drawn | — | — | — | A442's pen and wash, rotting by the sim's days |

## 3. How it is drawn (`VillageMap.BeastsPainted.cs`)

- **One sheet a kind**, three cells across in pose order. Each cell is cut out once, again mirrored to face left, and kept as six
  textures. Missing sheet → `GD.PushError` once and the kind is drawn as before.
- **The feet** stand at the kind's `FeetX` across its cell (139.2 px, or 168 on the rabbit and the mallards, whose tails and hops need
  room behind) and at its `FeetY` down it. **One length** of the beast is
  `BeastPaintedUnit` (240) sheet pixels. Drawn length = the look's `Len` × the kind's `Length` × `BeastPaintedSize` (1.15).
- **The pose:** grazing → the third cell; walking → the step or the other step by the sign of the legs' phase (`PaintedPoseOf`).
- **Painted only:** watercolour off, every animal is drawn exactly as before.
- **Order:** the beasts are drawn inside the pen's pictures (one triangle array a batch, D1313). A texture drawn inside one would
  land under every pen stroke in it, so `PenGivesWay()` lays what the pen holds first. The shadow is the drawn beast's ellipse, put on the pen just before (a lone
  polygon would be a GPU buffer made and thrown away, D1313); the rabbit's shrinking shadow and the mallards' reflection are their own.
- **Night:** drawn × white, as the drawn animals' own colours were, so they darken with the valley.

## 4. The probe: `painted beasts:`, after `farmyard:`

Each painted kind's sheet loads at three cells of its row's size; the walking poses' lowest painted row is within 3 px of `FeetY`
(the rabbit's mid-hop pose excepted); nothing painted touches a cell's edge; the left-facing pose is the right's mirror; the pose
follows the gait, a grazing hen pecks three times a stride; each look is its own painting — the young as the grown, the three goat
coats and hen plumages each their own, a hart one deer in three; Tobin's oxen have none. Red-checked (A550): `FeetY` moved, the
mirror left out, the boar's painting given to the sheep → 5 faults.

⭐ The crow on foot and the chick joined them at A639 (`skies.md §2.5`).

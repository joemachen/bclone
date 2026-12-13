# The water pail, painted and in the hand (A473)

> **Status: ✅ BUILT (A473, 2026-12-13) on `art`, Joe's pick B (*"B, in the hand"*); ⭐ MERGED INTO `main` at his word (A474,
> *"Looks good, merge art"*, `232fffef`); ⬆️ pushed at his word (A475).** *(Read "not pushed" until A475.)* *(Read "⏸️ his look and the merge at his word" until A474.)*
> Art lane (CLAUDE.md *Two tracks*), branch `art`. View only: nothing in `src/Kith.Sim`, `data/` or `tests/` changes. Mocks and
> films: `D:\Projects\brushes\pail\` — `pail_options.png` (Now, A, B, C at 2×), `pail_options_actual_size.png`, `pail_now/a/b/c.gif`,
> and the build itself, `pail_built.png` / `pail_built.gif`, filmed on a copy of Joe's Ravenscar autosave.

## 1. What was asked

Joe, typed in the coordinator's session on 2026-12-13: *"art should take on a stand in"*. The art lane surveyed what was still
drawn in code as a stand-in (A473): the market stall's bar mark, W8's three moment faces and the cemetery's waiting dead were
painted long since (their comments are stale); the icons' *ArtAwaited* list was empty; the fountain's, the Rock's, the boat's
and the fire's code shapes draw only with the watercolour off. **The one true stand-in left was the water pail**
(`water-need.md §2e`, D781): an ink outline of a bucket with an arc for a handle, flat blue when full, hung beside the painted
people at the hip since D782. Put to him, *"Yes, paint the pail"*; mocked three ways on his save, *"B, in the hand"*.

## 2. The options mocked

- **A** — the painted pail at the hip, where the stand-in hung, about its size.
- **B** ✅ — the painted pail in the hand at arm's length, swinging with the step: bigger, empty and full read at a glance.
- **C** — out with one empty pail in the hand, home with a yoke and two full ones: charming, but twice as wide, busy at the well.

## 3. The paintings

`src/Kith.Game/textures/people/pail_empty.png`, `pail_full.png` — 96 × 128, mipmapped, painted with numpy/PIL in the people's
manner (A93): an inked edge, flat oak staves lit from the left and shaded to the right, the seams between them, two iron hoops
curving with the drum, the rim seen a little from above, and a raised iron handle (bail) on two ears. Empty: dark wood in the
mouth. Full: water in the mouth with two glints of light. Source: `D:\Projects\brushes\pail\paint_pail.py`; its handle's top is
1/16 down the painting, where the hand closes on it.

## 4. How it hangs (`VillageMap.Pail.cs`)

- **In the free hand**, the painter's own (`PersonPainter.ArmsOf`): (−0.185, −0.45) of a person's height from the front, (0.185,
  −0.45) from behind, 0.05 forward from the side (`PersonPainter.PaperSide`), mirrored walking left. The pail is drawn 0.30 of a
  person tall, handle to foot, so its foot stays off the ground.
- **The hand held still** on the handle (`FigureKey.Pail`, as paper is, A246): the arm does not swing with the step.
- **The pail swings** about the hand on the step: 6° either way empty, 2.5° full; still while they stand.
- **A busy hand** (a load in both arms, a tool, the cold, paper) takes no handle: the pail hangs at the hip, (0.27, −0.50), still.
- Drawn after the person, in their frame (lift, lean, squash), so it goes under the leaves with them and dims with them at night.
- ⛔ A missing painting is said once with `GD.PushError` and the D781 stand-in (`DrawThePail`) draws. The dots' look keeps it too.

## 5. The probe (`[widths] pail in hand:`, riding on `painted villagers:`)

The paintings at their size and mipmapped, water in the full one's mouth and wood in the empty one's; the arm held still on the
handle toward, away and from the side, and swinging without it (the box is the arm above the hand — the hem swings beside the
hand); a busy hand takes no handle (the picture with a load, paper, a tool or the cold is the same with the pail); where it hangs, its swing and the
hip, every way and both steps; its foot off the ground; a carrier's key holds the handle and nobody else's (`WithThePail`, the
draw's own call). ⚠️ No probe draws a frame (D340): the one draw call scores zero here — the film on his save is its proof.
Red-checked in A473, 7 / 7 (the painter's busy-hand rule scored zero until a tool side-on was asked).

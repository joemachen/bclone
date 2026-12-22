# Spec: Joe's Larkspur picks, painted

**Status:** 🔨 **IN PROGRESS on `art`, not merged** — §2 the felled trunk and the berry bush ✅ built (A560); §3–§7 to come, in
the order below. Each piece stops with before and after pictures for Joe; nothing merges or pushes without his word.

## 1. What this is

Joe's Larkspur play notes (2026-12-21) asked whether the felled trunks, the berries, the yard things and the villagers were painted,
and asked for Tobin's beasts, the walking drove and the holding pen, and the building sites to be painted. The answers and plans went
to him with mocks (A559; `larkspur-1221-art/NOTE-for-joe.md` and its sheets in the notes folder). His answer, relayed by the
coordinator: *"All as recommended"*. So, in this order (small things first, the art lane's call):

| § | piece | Joe's pick |
|---|---|---|
| 2 | the felled trunk and the berry bush | paint them first |
| 3 | Tobin's ox team and wagon | the Stonebridge ox fitted, the wagon painted to match, in four diagonal views too (so a slanted bridge does not hang them over the water); the systems lane tilts today's drawing as a stop-gap in its own files |
| 4 | the holding pen and the drove | painted hurdles (not the wattle), a painted build card and icon, the drove in the pasture's paintings |
| 5 | the yard things | painted, after the trunk and berries |
| 6 | the building sites | (a): a frame from each building's own footprint and roof shape, in five stages, from one painted set of timbers, posts and footing stones |
| 7 | the villagers | a plan of their own: two or three painted villagers mocked beside today's drawn ones, not painted in full |

Every painting is made in Photoshop in the medieval watercolour hand (`D:/Projects/brushes/bonfire/ps/wc.jsx`), by scripts under
`D:/Projects/brushes/larkspur/ps/` run through `run.ps1`. ⛔ View only throughout: nothing in the sim, the data or the tests changes.

## 2. The felled trunk and the berry bush (A560) — ✅ BUILT on `art`, not merged

**What was there.** A fall (A27, `tree-motion.md`) tips the tree's painted crown over with its trunk as two tapered strokes, ink and
bark, for about a second and a half; the logs then lie as drawn rounds (the yard kit, §5). A berry patch (A298,
`bushes-and-animals.md`) was three leafy discs with their shade and six berry discs, meshed with the woods' chunk. Both drawn in code.

**The paintings** (`things.jsx`):
- **The trunk**, 512 × 64 (painted at 1024 × 128): lying along its length, its sawn foot's pale face and rings at the left (its middle
  at 58 of 1024), rough dark bark with lengthwise furrows and knots, two lopped stubs near the top end (at 1000 of 1024), a soft shadow
  down and to the right. `textures/trees/trunk.png`, mipmapped.
- **The bush**, 256 square (painted at 512): a bramble from above, eight lobed leafy clumps in light greens, eleven big red berries
  with a white glint, a shadow down and to the right. The first two passes failed at play size: clumps like flat plates, then
  berries a pixel across and the greens too dark beside the drawn bush; the berries are painted large because the whole bush is about
  35 pixels on screen at the closest zoom. `textures/trees/berry_bush.png`, mipmapped.

**How they are drawn** (`VillageMap.TrunkAndBush.cs`), with the watercolour on and the painting there:
- **The trunk**: one quad a falling tree, from the foot the fall gives to its tip, stretched so the painting's foot lands on the foot
  and its top end on the tip; it lengthens as the tree tips over and lies under the falling crown. As wide as A27's trunk at the foot
  (its 96 pixels of 128 = 0.15 tiles, the quad 0.2). The fall's own alpha. Drawn where A27's strokes were.
- **The bush**: one sprite a patch, 0.72 of a tile across, nudged down and right as the clumps were, mirrored by the patch's own
  number; meshed with its chunk on the terrain counter beside the drawn ones (D366), never a frame. A bush whose wood is felled fades
  as itself (A433's departure keeps whether it was painted).
- With the watercolour off, or a painting missing (said once, loudly), the drawn ones exactly as before.
- **Still under the leaves**: a bush stands on a wooded tile, and the canopy is drawn over everything on the ground (A36, Joe's
  *"Everything under"*), so a bush shows at the wood's edge, through a gap, or once its tree is felled. Unchanged.

**Verification.** The probe's `trunk and bush:` line: both paintings there, their sizes, mipmapped (read off the image, as the pits'
probe does: the texture's own answer is not reliable); a trunk's quad puts the painting's foot on the foot and its top end on the tip,
the painting's width across; a trunk of no length lays none; a bush is one sprite. A433's `scenery fade:` line now wants the painted
bush (one sprite, marked painted) with the watercolour on. Seen in a window on a copy of his Larkspur quicksave at the closest zoom: a
tree with a bush felled, the fall and the bush left behind, drawn and painted side by side
(`larkspur-1221-art/6-trunk-and-berries-before-after.jpg`).

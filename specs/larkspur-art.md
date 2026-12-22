# Spec: Joe's Larkspur picks, painted

**Status:** 🔨 **IN PROGRESS on `art`, not merged** — §2 the felled trunk and the berry bush ✅ built (A560); §3 the yard things ✅
built (A562); §4–§7 to come, in the order below. Each piece stops with before and after pictures for Joe; nothing merges or pushes without his word.

## 1. What this is

Joe's Larkspur play notes (2026-12-21) asked whether the felled trunks, the berries, the yard things and the villagers were painted,
and asked for Tobin's beasts, the walking drove and the holding pen, and the building sites to be painted. The answers and plans went
to him with mocks (A559; `larkspur-1221-art/NOTE-for-joe.md` and its sheets in the notes folder). His answer, relayed by the
coordinator: *"All as recommended"*. So, in this order (small things first, the art lane's call):

| § | piece | Joe's pick |
|---|---|---|
| 2 | the felled trunk and the berry bush | paint them first |
| 3 | the yard things | painted, after the trunk and berries |
| 4 | Tobin's ox team and wagon | the Stonebridge ox fitted, the wagon painted to match, in four diagonal views too (so a slanted bridge does not hang them over the water); the systems lane tilts today's drawing as a stop-gap in its own files |
| 5 | the holding pen and the drove | painted hurdles (not the wattle), a painted build card and icon, the drove in the pasture's paintings |
| 6 | the building sites | (a): a frame from each building's own footprint and roof shape, in five stages, from one painted set of timbers, posts and footing stones |
| 7 | the villagers | a plan of their own: two or three painted villagers mocked beside today's drawn ones, not painted in full |

⭐ Joe's standing rule since A561, *"Everything you see is painted"* (`CLAUDE.md`), makes this list the start of every drawn thing's road,
not the end of it: what is still drawn in code is `art-inventory.md`'s.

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

## 3. The yard things (A562) — ✅ BUILT on `art`, not merged

**What was there.** Every building's yard (A86, `building-yards.md`) is made of a few dozen small helpers in
`VillageMap.Yards.cs` — a log, a log pile, firewood by level, a chopping block, a sawhorse, a stump, planks, stones, sacks, a barrel, a
crate, a ladder, a washing line — each flat colour inked in code, laid once with the building into its pieces (A85's runs).

**The painting** (`things.jsx`, piece `yard`; `textures/buildings/yard_things.png`, 1024 square, mipmapped): one sheet, each thing in its
own box seen from above, lit from the upper left, no cast shadow (each turns with its yard; the yard's own soft shade stays). Boxes, in
pixels: log 0,0 512×128 (its sawn end at the right); ladder 512,0 512×128; planks 0,128 512×192; firewood 512,128 512×192 (fifteen split
pieces side by side); sawhorse 0,320 512×256 (its legs, the log on it, the saw beside); chopping block 512,320 256 square (its axe in it);
stump 768,320; crate 0,576; barrel 256,576 (staves, a hoop, a lid); sack 512,576 (tied at the right); stone 0,832 192 square; a hung cloth
192,832. Each fills its box less 8 pixels a side, so the mipmaps never bleed. **The sack, the stone and the cloth are painted pale** and
tinted on the map by the colour the yard already gives them (a textured face is its colour × the painting), a little toward white.
The first sheet read washed out at play size, its pen thinning to nothing: **a yard thing shows at 20 to 60 pixels, so its pen is painted
about three times as thick as a big painting's, and its colours deeper.**

**How they are drawn** (`VillageMap.YardThings.cs`): `PaintedThing` lays one textured quad in the building's frame about where the thing
stood, its painted part the size the drawn thing was (the quad grown by the margin), turned with it, on a roof material of its own,
`RoofMaterial.YardThings`, so it rides the roofs' textured runs and is laid once with the building, never a frame. The helpers changed:
`Log` (so `LogPile` and the rest), `Firewood` (a short stack shows as many whole pieces as fit from the box's left; the full stack the
box), `ChoppingBlock` (A292's woodcutter still finds it: `BlockIn` takes a textured block too), `Sawhorse` (a soft shade under it now),
`Stump`, `Planks`, `Stones`, `Sack` (its drawn tie went with it), `Barrel` (an open barrel's contents, the goods' own colour, over the
painted lid), `Crate`, `Ladder`, and the washing line's cloths (the line and its posts stay strokes). The rest of the yard kit — boats,
racks, hay, troughs, coops, the handcart and the like — is still drawn, and stays on `art-inventory.md` until it is painted.

Yards are drawn only with the watercolour on, so there is no drawn twin to fall back to; a missing sheet is said once, loudly, as a
missing roof material is, and the quads draw flat.

**Verification.** The probe's `yard things:` line: the sheet there, 1024 square, mipmapped, the material that draws it; every box inside
the sheet and none over another; a crate one white textured quad on its box, square, where it stands; firewood whole pieces from the left
and the full stack the box; a sack and a stone tinted; an open barrel's contents over its lid, a lidded one the quad alone. Seen in a
window on a copy of his Larkspur quicksave, the woodcutter's, carpenter's, sawyer's, forester's, fisher's and the homes' yards drawn and
painted side by side (`larkspur-1221-art/7-yard-things-before-after.jpg`).

# Heap tags — goods on the ground under the leaves, and a tag over them that says what lies there (A514, A516)

> **Status: ✅ BUILT ON `art` (A516) AND MERGED INTO `main` AT JOE'S WORD (*"Merge B"*, A517, `69492802`), NOT PUSHED.
> ⭐ A518, MERGED INTO `main` AT JOE'S WORD (A519, `a60af082`) AND SINCE PUSHED: the Settings tick that turns every tag off (§6), on by
> default as he kept it, and no heap or cart drawn on the water (§7).** Art lane (CLAUDE.md *Two tracks*),
> branch `art`. View only: nothing in the sim, `data/` or `tests/` changes; nothing is kept, saved or hashed. His note from
> his Ravenscar play, verbatim: *"the forage on the ground should be below the canopies of trees - is there a better,
> different, novel, or innovative way we can tell the player that those goods are on the ground?"* Three options were mocked
> on a copy of his Ravenscar (A514: A, the piles glimpsed through the leaves; ⭐ B, a tag; C, a dashed outline); his answer,
> relayed by the coordinator: *"B, and merge ducks"* — the ducks merged (A515), B built here and not merged (his word covered
> the ducks). Scratch rig outside git: `D:/Projects/brushes/ravenscar/` (`VillageMap.LookRaven.cs` the temporary hook,
> `patch.py` run with `REAL_B=1`, `shots_breal*.json`, `mutate_b.py` and `redrun.sh` the red-checks).

## 1. What was there

- Since A159 (his call 4 in `stock-piles.md §10`, *"Draw ground heaps above the trees?"* — ✅ *Yes*) the ground's heaps were
  drawn **after** the painted canopy, so a full store's overflow could always be found — and so they lay **on** the leaves,
  which is what Joe saw at his forager's hut: 741 roots, 137 nuts and 216 forage drawn over the crowns.
- The marks drawn in the same pass (`DrawHeaps`): a carcass on the ground, the well's reach, the fire's seals.

## 2. The rule (A516)

- **With the painted canopy drawn, the piles are drawn under it**, with the buildings — `HeapsBeforeTheCanopy(true)` is
  *(piles first, marks after)*. The marks still wait for the canopy, as they did. **With no canopy** (painted trees off, or
  trees hidden) **everything is where it always was**, both passes before it.
- **The leaves may hide a pile** when a wooded tile's centre lies within **1.3 tiles** of the pile's centre (`LeavesReach`,
  `UnderTheLeaves`) — a painted crown reaches about 1.6 tiles off its tile (A462), most of its leaves well inside that. It is
  asked of each pile's drawn box, in tiles.
- **One tag a tile** whose piles the leaves may hide (`HeapTagsOf`): every good on the tile once, its heaps summed, in the
  piles' order; the tag hangs from the union of that tile's piles. **A tile the leaves leave open gets no tag** — its piles
  show for themselves.
- **A tag shows only while some of its piles are on screen** (`HeapTagShows`). The first window pinned the hut's tag to the
  view's top edge, over the river, for piles scrolled out of sight.

## 3. The tag

- A small parchment card **over the canopy**, in the greeting bubble's paper, ink and shadow (A464's `BubblePaper`,
  `BubbleInk`, `BubbleShadow`) — the interface, like the bubbles over the crowns, never the world.
  By night it is as bright as a building's badge (A645, `HeapTagInks`, Joe's *"Yes, brighten them"*); its shadow goes dark with the valley.
- One cell a good: its woodcut icon (`UiIcons.Find("goods", catalogue name)`, 22 px on screen at every zoom; a colour chip
  from `GoodsPalette` for a good with no icon) over its figure (`Amount.Grouped()`, 13 px, the theme's font). A cell is as
  wide as the icon or the figure, whichever is wider, plus a margin (`HeapTagCell`).
- **Beside its piles, never over them** (`HeapTagRect`): to the right with a 14 px gap, level with them; to the left where
  the right would run off the view; kept inside the view top and bottom.
- A string from the near side of the piles to the tag, knotted at the pile end.
- Grouped each frame from the piles that frame already lays out (`_pilesDrawn`, filled by `DrawHeaps` and
  `DrawPiledHeaps`) — screen boxes, which move with the camera every frame, so there is no slower-changing index to keep
  (CLAUDE.md's rule is about state rebuilt that has not changed).

## 4. The probe — `heap tags:` (on the people's line)

- The order: with the canopy the piles first and the marks after; with none, both first.
- The leaves: a pile beside a wood or on one is hidden; one two tiles out in the open, or diagonally two off, is not.
- The tags: two hidden tiles give two tags and the open one none; the hut's tag reads 750 roots then 137 nuts (two root
  heaps summed, the order kept); its box is the union of its three piles.
- The place: beside the piles and right of them; left at the right edge; inside the view at the top; a tag shows for piles
  part on screen and not for piles above or right of the view; a wider figure makes a wider cell.
- The icons Ravenscar's tag draws are there (forage, nuts, roots, fish), and `Goods.Produce` is named `forage`.
- ⚠️ **What it cannot see:** `_Draw`'s calls (no probe draws a frame, D340) — that the piles really go before the canopy,
  the string, the paper. The window on a copy of Ravenscar (A516) is that evidence.

## 5. As built (A516)

`VillageMap.HeapTags.cs` (new), `VillageMap.HeapTagsProbe.cs` (new), `VillageMap.cs` (`_Draw` asks `HeapsBeforeTheCanopy`;
`DrawHeaps(piles, marks)` draws either pass; the tags after the canopy), `VillageMap.Piles.cs` (the stockpile-sized piles
record their boxes), `VillageMap.PeopleProbe.cs` (the line). Rendered windowed on screen 1 on a copy of Ravenscar (Fall
Y36, tick 17048): the hut's piles under the leaves with the tag reading 741 · 137 · 216 over them; the fishery's 2,453 fish
by the river, in the open, with no tag.

## 6. The tick that turns them off (A518)

**Joe's note** (Ravenscar, round two): *"the 'on the ground' notifications need to be dismissable and have a hover message or
something. do we even need to call it out? oh! it's a settings toggle on/off for all of the 'resources on the ground' alerts.
yes, lets do that."*

- **One row in `PlayerTicks`** (`Main.Settings.cs`): key `heap_tags`, *"tag goods on the ground under the trees"*, under
  *On the map*. Its tick in the Settings window turns every tag on the map on or off at once; the title screen lists the
  same row. **A view preference**: kept in the player's settings file like every tick there (`_viewToggles`), never in the sim
  and never in a save.
- ⭐ **On by default** — A159's reason: a full store's overflow is goods lying out under the leaves, and the tag is how the player
  finds them. **That default is Joe's to overrule** (DESIGN §7, A518).
- The piles themselves are always drawn; only the tags go. Nothing is rebuilt: `HeapTagsToDraw` asks the same boxes as
  before, or answers an empty list when the tick is off.
- **The probe, `heap tags tick:`** — the row's default is on; the tick is built and the map on with it; pressing the tick
  off, on and off gives one posed hidden pile's tag, then none, then one, and the map follows; the settings file captures
  `heap_tags`; a settings file with it off reads off (the tick, the map, no tags), and applying the file back turns it on.

## 7. Nothing on the ground drawn on the water (A518)

**Joe's note:** *"cart and fish on the water in summer year 43 - review and correct"*. **The view's fault, not the sim's:**
in his save the 3,568 fish lie on the grass tile (−9, 11) and the fishing hut's cart stands at its door tile (−7, 11), and
both were drawn on the river. A heap is drawn at its tile's lower right (D370's chip, A159's piles), a parked cart a chip
below that — so on a shore whose water lies south or east of the tile, the view drew them past the bank.

- **The rule:** a heap's or a cart's place is mirrored about what it lies beside — the tile's centre, or the building at a
  door — to the **first side where neither its middle nor any of its four corners is on a water tile**: lower right as
  always where that is dry, then lower left, upper right, upper left. Where every side is wet, the side with the least
  water. `DrySpot` is pure; `KeptDry` asks the terrain for a handful of points a heap a frame and keeps nothing.
- **Where the goods lie is the sim's.** Only the drawing moves, and a click finds a heap where it is drawn (`HeapUnder` asks
  the same boxes).
- **The probe, `dry heaps:`** — made-up shores: water south and east sends the box to the upper left, water south to the
  upper right, no water leaves it as it was, all water still lands it on one of the four sides; and on the probe's valley,
  every land tile with water east and south and no building has its heap and its cart wholly dry wherever a dry side
  exists (a fault if the valley has no such tile to ask).
- **Seen** windowed on screen 1 on a copy of Ravenscar (Winter Y70, tick 33569): the fish now on the grass above the bank,
  the cart beside the hut on land (`art2-fish-and-cart-before-after.jpg` in the session's notes).

## 8. A click on a tag is the tag's (D1350, systems lane — Joe's Larkspur, 2026-12-21)

Joe: a click on a *resources on the ground* tag went through to the map — *"it should be the top layer"*. The tags are drawn over
everything but were not asked first: a left click asked the map's heaps, tiles and buildings under the pointer. Now each frame
keeps the boxes it drew (`_heapTagsDrawn`, cleared at the top of `_Draw`, never hashed — the view's own) and a click asks them
first, **the last drawn first**, so where two tags overlap the one on top is the one opened (`HeapTagUnder`); a left click on a tag
opens its piles (`HeapClicked`) and is accepted, a right click takes the tag before the heap. A pile asked by its tag (or its chip)
does not outline the store beside it: the map is told no tile while a heap is asked (`Main`'s `_heapAsked`). The probe's
`heap tags:` line poses two overlapping boxes and asks the top one, the overlap and a pixel outside; red-checked with the order
reversed (it opened the lower tag).

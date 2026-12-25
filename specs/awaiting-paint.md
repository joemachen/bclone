# The awaiting-paint register, painted batch by batch (A619)

> **Status: ✅ batches 1 and 2 PAINTED AND IN THE GAME, merged into `main` and pushed (`b11b51a9`, A623, 2026-12-24): the vegetable beds, the handcart, the privy and the work
> yards' ground (A620, Joe's *"Yes, A for all"*), then the woodshed, bench, sundial, water butt, doorstep and washing line (A621, his *"Yes to all"*).
> ✅ Batch 3, the goods lying in the open, PAINTED AND IN THE GAME, merged and pushed (`1b518d4f`, in `ada6b66c`; A631, his *"A for all"*; A634).
> 🔨 Batch 4, the windows' small parts, MOCKED (A637), waiting for his picks; nothing of it in the game.** Art lane, view only: nothing in the sim, `data/` or `tests/` changes.
> The list, its count and every batch: `art-inventory.md §17`. This file says what each batch's paintings are and how they will be built.

## 1. What Joe asked

*"Proceed with art: 1. 80 entries of things still drawn in code 2. villagers with tools and loads"* (2026-12-24). Item 1 is here; item 2 is
`villagers-painted.md`'s, a session of its own. "Proceed" is his go to start: each batch still goes mock → his pick → Photoshop → the game.
The solid squares of the oak look stay as they are (*"leave solid squares for now"*, A607), and so does everything the register marks ⚪.

## 2. Batch 1 — round every house

What stands about every home and is in view in every village: the thing itself painted, where it stands and how big it is unchanged.

| Thing | Today | Mocked |
|---|---|---|
| Vegetable bed | flat brown squares, a woven edge in code, dots and lines for plants | **A** a woven edge, as today · **B** plain dug earth, no edge |
| What grows in it | code | cabbages, onions, carrots, turnips, beans: seedlings, growing, ready |
| Handcart at the door | flat blue | **A** blue boards, as today · **B** plain wood |
| Privy | a grey square with a cross | **A** four boarded slopes · **B** thatch · **C** a plain two-sided roof |
| Woodshed, bench, sundial, water butt, washing-line posts, doorstep | code | one each |

**Sheets (sources outside git, `D:/Projects/brushes/awaiting/ps/`):** `beds` and `things`, 2048 painted and 1024 shown.

**Picked:** beds **A**, handcart **A**, privy **A** (A620); the small things, yes to all (A621).

**As built:** `garden_beds.png` (1024 square, four by four: the bed; seedlings; each vegetable growing and ready) laid by `VillageMap.Garden.cs` as the
bed and, over it, what grows, every other bed turned over; `home_things.png` (1024 square, nine things in the boxes of `HomeThingBox`) laid by `VillageMap.HomeThings.cs`. The cart is
one painting wherever a cart stands: at a door, in a store's pile, new in the carpenter's yard. One in somebody's hands is the villagers' (item 2) and
is still drawn. Yards are drawn only with the watercolour on, so the old drawing is deleted. The baskets keep each vegetable's colour (`GardenCropColour`).
The bench, the sundial and the step are the same painting at every building that has one; open water in a cask (`Barrel` with `YardWater`: the butt, a smith's
quench, a pail) is the butt's. The woodshed is 0.44 of a tile, a little under its mock, so it stays inside a manor's plot.

## 3. Batch 2 — the ground of every work yard

One painting under thirty-one yards, in place of three see-through washes and the pen's dots: **A** worn earth fading into the grass ·
**B** packed earth with a clear edge and a cart's ruts. Each yard keeps its own tint (the mason's pale, the kiln's red), laid over the painting,
and its size. **Picked (A620): A.** **As built** (`yard_ground.png`, 512 square; `YardGround` in `VillageMap.HomeThings.cs`): the painting at one scale along and across,
its ends whole, its middle walked out and back as often as the yard's length needs, so a fold meets itself and shows no seam (`YardGroundWalk`; stretched, a
long yard reads as a plank); turned over by its seed; a yard drawn faint before (the herbalist's, the infirmary's, the well's) lets more grass through.

**The art lane's advice, both batches:** A of everything — the woven edge keeps a bare bed a garden, the blue cart is easily found, a thatched
privy is a small granary's yellow, and worn earth sits in the grass as the paths do.

## 4. Batch 3 — goods lying in the open

Mocked on sheets 10 to 16 (2026-12-25), painted in Photoshop for the mocks themselves (`D:/Projects/brushes/goods/ps/goods.jsx`), and picked: *"A for all"*.

| | Picked | Passed over |
|---|---|---|
| Fruit, vegetables, bread, nuts | **A** round baskets | wooden crates · on sacking |
| Meat, fish, game | **A** on white cloth | boards · straw |
| Grain | **A** open sacks | sheaves |
| Drink | **A** casks, each with its mark | jugs |
| Everything else (sheet 13) | yes to all | — |
| Under a heap | **A** worn earth | nothing |
| The founders' cart | **A** its goods lying in it | set down round it |

**As built:** `stock-piles.md §12`.

## 5. Batch 4 — the windows' small parts

Mocked on sheets 19 to 30 (2026-12-25), painted in Photoshop for the mocks themselves (`D:/Projects/brushes/window-parts/ps/parts.jsx`), at his
*"mock up the next painting set"*. **Not picked yet; nothing of it is in the game.** The advice is A of everything.

| | A | B | C |
|---|---|---|---|
| Slider (21) | a carved oak groove, gold behind a bronze stud | a pen line and a lapis wax seal | a measuring stick and a peg |
| Text box, drop-down box (22) | an inked box on paler paper | a written line, no box | a box framed in oak |
| A list's marks (23) | the checkbox's ring and lapis seal | a tick beside the chosen one | — |
| ✕, −, +, grip, fold (24) | pen strokes, ink on paper and cream on wood | the five paintings that exist, with a cream twin | — |
| The people on the top board (25) | little figures | dabs of paint | — |
| A card's light (25) | the two beads that exist | a candle, lit or snuffed | — |
| Share bars, shelf bar, Lore's progress (26) | an inked trough with green paint | gold in the slider's groove | `bar-track` and `bar-fill`, tinted |
| Founder's ring and the Records' plates (27) | the portraits' penwork ring, a ruled plate | a plain ring, a torn slip | — |
| Behind a card's building (29) | aged paper | a patch of grass | — |

**One painting each:** the number box's arrows (23); everyone since, the shapes of things not met, the standing marks, the flourish and the hairlines (27);
Lore's ticks, rings, brackets and chosen box (28); a building site, pegged then rising (29); *Found a new village*, the title's rule, the pause bars, the
owed medallion, the new-valley paper (30). The rename pencil and a store's tick come with the ✕ as a quill and a painted tick.

**For the build:** a mark is one white master tinted by where it stands (ink, rubric pointed at, lapis held, faint off; cream on wood). A slider held looks
like one pointed at in Godot, so *held* wants a line of code. `UiLook.Bar` has to tint `bar-fill` if C is picked. The arrows typed inside words
(*Settings ▾*, *Trade ▾*) were left as they are in the mocks.

## 6. What has to hold

- Nothing moves: every thing stands where it stood, at the size it was.
- It reads at the game's own zooms: a thing here is 20–60 px across, so the ink is thick and the detail large.
- A household's card, the garden's words and what a click hits are unchanged.
- **Probe:** `goods painted:` (batch 3), `home things:` (`TheHomeThingsHold`) and `kitchen garden and rye:` (`VillageMap.GardenProbe.cs`), which read what each laid piece shows on its sheet.

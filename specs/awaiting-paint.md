# The awaiting-paint register, painted batch by batch (A619)

> **Status: 🎨 mocked, nothing in the game (A619, 2026-12-24). Batches 1 and 2 are on sheets for Joe's pick; no painting goes into
> `src/Kith.Game/` before it (A561).** Art lane, view only: nothing in the sim, `data/` or `tests/` changes.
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

**To build, once picked:** the two sheets beside `yard_things.png`, each thing a box on its sheet (`VillageMap.YardThings.cs`' way, A562); the
garden's stage picks the box as it picks the drawing now; the vegetable is the household's, as now. The old drawing goes with the watercolour
off only. A guard as `TheYardThingsHold`: both sheets there and mipmapped, every box inside and none over another, a bed at each stage its own
box. ⚠️ A cart in somebody's hands is the villagers' (item 2), so the parked cart's pick is that cart's colour too.

## 3. Batch 2 — the ground of every work yard

One painting under thirty-one yards, in place of three see-through washes and the pen's dots: **A** worn earth fading into the grass ·
**B** packed earth with a clear edge and a cart's ruts. Each yard keeps its own tint (the mason's pale, the kiln's red), laid over the painting,
and its size. *To build:* `YardGround` lays the painting with its ends true and its middle repeated to the yard's length (stretched, a long yard reads as a plank), flipped by its seed so two neighbours are not the same picture.

**The art lane's advice, both batches:** A of everything — the woven edge keeps a bare bed a garden, the blue cart is easily found, a thatched
privy is a small granary's yellow, and worn earth sits in the grass as the paths do.

## 4. What has to hold

- Nothing moves: every thing stands where it stood, at the size it was.
- It reads at the game's own zooms: a thing here is 20–60 px across, so the ink is thick and the detail large.
- A household's card, the garden's words and what a click hits are unchanged.

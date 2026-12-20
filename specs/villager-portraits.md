# Painted portraits for the villagers (A547)

> **Status: ✍️ mocked (A547, 2026-12-20); NOTHING BUILT IN THE GAME; ⏸️ waiting for Joe's six picks (§5).**
> Joe, 2026-12-20: *"perrin and tobin look better imo than villagers do. I think we should do portraits for villagers as
> well, which will show in their individual windows and maybe even on the family tree stuff?"*, and *"consider adding border
> flourish to the portrait borders/edges"*.
>
> Owner: Joe + Claude Code · art lane. Neighbours: `villager-art.md` (the map figure, whose picks a portrait copies),
> `family-sigils.md` (the shields on the same windows), `the-cards.md §2a` and `art-inventory.md` B12 (*no picture*, D431:
> stands until Joe picks, then this replaces it).

## 1. What it is

A person's portrait is put together by the view from painted parts, with the same picks as their map figure
(`PersonPainter`, `SkinTones`): skin tone, hair, trade, head covering, gown and sleeves, age. It always matches the figure,
changes with the trade, and is neither saved nor hashed. No sex is drawn; the sim has none.

## 2. The parts and the tint

- Painted in Photoshop by script in the hand of Tobin's and Perrin's portraits (A541, A542).
- A coloured part is painted **twice from one seed**, in greys `#505050` and `#d0d0d0`. Per pixel, colour = dark +
  (tint − `#50`) × (light − dark) / (`#d0` − `#50`), so the washes and the pen pass through any tint.
- Measured: one part painted twice differs by at most 4 of 255; a tinted part against the same part painted in that colour,
  at most 4 (a gown, a hood, the darkest face).
- 37 painted. Not painted, about 33: nine head coverings (red cap, coif cap, straw hat, kerchief, chaperon, scholar's cap
  and cape, veil, wool cap), about 14 tools, the cloak, the coat, the stole and the shoulder cloth, a resting pose, and five
  or so more faces and hair.

## 3. The borders

Pen-work round today's madder ring; beads and bars; ivy. They fill the corners a round picture leaves empty in its square,
so the portrait is no smaller. Each has a second, heavier drawing for the tree. They are separate pictures laid round a
portrait, so Tobin's and Perrin's paintings are not touched.

## 4. Where, as mocked (logical px)

| Window | Portrait | The family shield |
|---|---|---|
| The card | 92, beside the three lines | 30 × 36 on the portrait's lower left edge |
| The page of their life | 132, beside the life | in the title, as today |
| That page's tree, way A | a close-up face, 60, above the name; rows 140 apart (today 100) | on the left tail, as today |
| That page's tree, way B | a close-up face, 54, on the ribbon's left end; a person at least 138 wide (today 124) | on the right tail |

Way A's three rows are about 130 taller than way B's (two gaps of 40, and 48 over the top row); this page still scrolled at
640, and `PersonPageTallest` is 560. The dead: their last
portrait, colour drained, faded toward the parchment and solid, as their shield is.

## 5. ⏸️ Joe's picks

1. The look: painted parts, with more variety than the mock. *Recommended: yes.*
2. The border. *Recommended: pen-work.*
3. The same border round Tobin and Perrin. *Recommended: yes.*
4. Where they show. *Recommended: the card, the page and its tree; the town hall's tree later, it already scrolls sideways.*
5. On the tree, above the name (A) or on the ribbon's end (B). *Recommended: A.*
6. The dead. *Recommended: the last portrait, colour drained.*

## 6. For the build, if he says go

- A portrait is put together once and kept until one of its picks changes (never per frame); the cost is not measured yet.
- Guards to write: every trade and age has its parts; a portrait's picks equal the figure's; the page stands inside the
  smallest window.
- The frame that marks the person whose page it is goes round the face and the name together.
- The darkest faces need a lighter edge under a dark hood.

## 7. The mock

Outside git, `D:\Projects\brushes\portraits\`: `ps\` (the painters), `assemble.py`, `compose.py`, `sheets.py`, `rig\` (a
scratch copy of the view with the windows dressed). The two pictures and Joe's note are in the notes folder named in HANDOFF.

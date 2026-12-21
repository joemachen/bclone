# Painted portraits for the villagers (A547, A548)

> **Status: ✅ BUILT (A548, 2026-12-20), MERGED INTO `main` AND PUSHED AT JOE'S WORD (`b7ff1eba`, A549).** Mocked at A547; Joe's
> answer to *"Build the villager portraits as recommended?"*: ***"Build as recommended"***, all six picks (§5).
> Joe, 2026-12-20: *"perrin and tobin look better imo than villagers do. I think we should do portraits for villagers as
> well, which will show in their individual windows and maybe even on the family tree stuff?"*, and *"consider adding border
> flourish to the portrait borders/edges"*.
>
> Owner: Joe + Claude Code · art lane. Neighbours: `villager-art.md` (the map figure, whose picks a portrait copies),
> `family-sigils.md` (the shields on the same windows), `the-cards.md §2a` and `art-inventory.md` B12 (*no picture*, D431:
> replaced by this, A548).

## 1. What it is

A person's portrait is put together by the view from painted parts, with the same picks as their map figure
(`PersonPainter.DressOf`, `SkinTones`): skin tone, hair, trade, head covering, gown and sleeves, apron, tool, age. It always
matches the figure, follows their age and trade, and is neither saved nor hashed: it is worked out again from the same
things after a load, so it is the same. No sex is drawn; the sim has none. What the map cannot show falls from a hash of
the id, so a person keeps it for life: which of the faces, the hair's cut, a hood's cut and lining, a wisp of hair, how they
stand.

## 2. The parts and the tint

- **109 paintings** (`textures/people/portrait/`, about 2.5 MB), painted in Photoshop by script in the hand of Tobin's and
  Perrin's portraits (A541, A542); the scripts, outside git, in `D:\Projects\brushes\portraits\ps\`.
- A coloured part is painted **twice from one seed**, in greys `#505050` and `#d0d0d0`, side by side in one 768 × 384 file.
  Per pixel, colour = dark + (tint − `#50`) × (light − dark) / (`#d0` − `#50`), so the washes and the pen pass through any
  tint. A part in its own colours (a tool, the frame) is one 384 × 384 file.
- Imported as Godot `Image` resources (`importer="image"`): read on the CPU and never sent to the card as textures of their own.
- What there is: 4 adult faces and 1 child's; features 8 adult, 5 old, 4 child; 3 backs and 5 fronts of hair, as 6 pairs for
  adults and 4 for children; 3 hoods with 2 linings and 3 wisps; the coif, coif and cap, red cap, felt and straw hats, kerchief, chaperon,
  scholar's cap, red cape, veil, stole, cloth; 3 gowns and a child's; stances (hands on hips, at the waist, at the breast,
  folded, clasped, holding, three for children); every tool a trade carries, the smith's hammer and the builder's and
  mason's mallet apart.

## 3. The border

**Pen-work** round today's madder ring (Joe's pick), painted into each portrait with its ring (`frame`, `frame_line`, and a
heavier `frame_face` for the tree's small faces, the curls kept clear of the name under them); it fills the corners a round picture leaves empty in its square, so the portrait is
no smaller. **Tobin and Perrin** have the same pen-work, as one picture (`textures/people/portrait_penwork.png`), laid behind their paintings at 1.11 ×, their paintings untouched
and their windows no wider.

## 4. Where (logical px)

| Window | Portrait | The family shield |
|---|---|---|
| The card | 92, beside the three lines | on the portrait's lower left rim |
| The page of their life | 132, beside the life (14 apart) | in the title, as before |
| That page's tree | a close-up face, 60, above the name; rows 148 apart (100 before); the face clear of the name above it and under it | on the ribbon's left tail, as before |

Not the town hall's big tree (Joe's pick). The page may be 640 tall (560 before), and a big family scrolls inside it. The
frame that marks the person whose page it is, and a click, take in the face and the name together. **The dead:** their
last portrait (their last workplace's trade, else what they were known best for), 55% of its colour drained and then 45%
of the way to the parchment's grey, solid, as their shield is.

## 5. Joe's picks (A547 → A548)

1. Painted parts, with more variety than the mock — **yes**. 2. Pen-work — **yes**. 3. The same border round Tobin and
Perrin — **yes**. 4. The card, the page and its tree; not the town hall's — **yes**. 5. Above the name — **yes**. 6. The dead
as their last portrait, colour drained — **yes**. *"Build as recommended"*, 2026-12-20.

## 6. Speed

A portrait is put together once (13 ms on the probe's machine; a family of 14 faces, 53 ms) and kept (`VillagerPortraits`),
by its key: the person, their stage, trade, tone, whether gone, whether the close-up face. A new key is a new picture, so
an older person or a new trade is painted again once; nothing is rebuilt per frame. 32 portraits and 160 faces are kept,
the oldest let go past that. The parts are read once.

## 7. Guards — the probe's `villager portraits:`

Every trade and none, at every age, 240 ids: dressed as the figure (`DressOf`); every painting asked for is there, and none
is shipped unused; at least 60 different faces and heads of hair among 240; the two darkest tones' old faces over 70 of 255
off their hood's lining; the same person made twice is one picture, older or in another trade another; the dead duller than
55% and as solid; the card, the page and the tree show the person's own; a face in the tree never comes down onto the name
under it; refreshing the card and the page makes none again; the bound is kept; none missing. `carter:` and `fire and
minstrel:` ask that Tobin's and Perrin's pictures have pen-work round them. `person page:` keeps a couple with no parents
under 180 high. `windows fit:` holds the page and the card on 1280 × 800 at 100% and 150%. A548 broke them 18 ways, 18 red.

## 8. The tools

Outside git, `D:\Projects\brushes\portraits\`: `ps\` (the painters; `paint.sh <parts>`), `export.py`, `splice.py`, and
`rig\` (a scratch copy of the view that opens a copy of a save and photographs the windows). The pictures and Joe's note are
in the notes folder named in HANDOFF.

# The family tree's painted pieces (art lane, A448)

> **Status: ✅ painted and approved by Joe (A448, 2026-12-11, *"Yes, commit them"*), committed on `art`; ⏸️ the merge into
> `main` is his word. Nothing draws them yet:** the *Family tree* tab is the systems lane's (`specs/chronicle.md`,
> `slice/chronicle`), and it wires these files in when it builds the tab. No game code changed here.

## 1. What they are for

The town hall's Records window (W13, `town-hall.md §12`) gets a fifth tab, *Family tree*: the whole village as a house
chart. Joe picked **mock A, "the house chart"** (founders at the top, a row a generation, names on ribbons, couples joined
by a knot, children hanging from a vine, a banner over each line), and its pieces are painted ahead of the tab. The brief and his five reference pictures are in the coordinator's notes
(`family-tree-art-brief.md`, `tree-refs/`).

**How the look was chosen.** A first set, painted as flat shapes with a thin even pen line and washed-out ribbons, was
shown on mock A and refused: *"this looks really really bad"* — *"it looks like it was drawn with MS paint"*, the ribbons,
the vine, the colour, the knot and the banner all ticked. Three directions were then painted on the same cut of the Cooper
line (`D:\Projects\brushes\family-tree\dirs\family-tree-directions.jpg`): **A** painted, as his picture 3; **B** woodcut,
as the game's icons; **C** plaques and cords, as his picture 5. **Joe: *"B"*.** The pieces below are B: a heavy
near-black pen line (`#1e140c`), flat fills, the shade hatched — the look of the game's painted icons (A103, approved at A105).

## 2. The files — `src/Kith.Game/textures/ui/tree/`

Every file is a **2× master** (`ui-assets.md §1.5`): drawn at half its pixels. Godot's `StyleBoxTexture` draws texture
pixels 1 : 1, so the tab needs the small custom StyleBox `ui-assets.md §1.5` notes for every 2× nine-slice. Margins are in
master pixels. Ribbons and the banner are drawn at their own height and stretch along x only; their middle column is
painted periodic, so it may stretch or tile.

| File | Master | Nine-slice L / T / R / B | What it is |
|---|---|---|---|
| `ribbon-living.png` | 248 × 72 | 28 / 0 / 28 / 0 | A name's ribbon: a parchment band (`#f3e4bf`), the heavy pen line round it, its foot hatched. No colour. |
| `ribbon-ends.png` | 248 × 72 | 28 / 0 / 28 / 0 | The swallowtails and folds behind it, **neutral (white) for Modulate** with the line's colour; hatched, inked. |
| `ribbon-dead.png` | 248 × 72 | 28 / 0 / 28 / 0 | The same, faded: greyed paper (`#e2d9c4`), a brown-grey pen (`#7a6c5a`), lighter hatching. |
| `ribbon-ends-dead.png` | 248 × 72 | 28 / 0 / 28 / 0 | The ends faded, neutral (a touch below white): Modulate as in §3. |
| `knot-open.png` | 40 × 28 | — | The couple's knot: two linked rings on a cord running edge to edge, the loops pale. Children shown. |
| `knot-folded.png` | 40 × 28 | — | The same with the loops filled dark (`#4a3018`). Children hidden; the game prints *+N below* under it. |
| `bough.png` | 128 × 16 | tiles along x | The bough's bark for a `Line2D`: flat brown, the lit upper side, the lower part hatched. **No pen line in it** (§3). |
| `sprig-1.png` … `sprig-4.png` | 28 × 28 | — | Leaves to set along a bough: one leaf; a pair; three; a leaf with two red berries. Flat green, inked. |
| `banner.png` | 320 × 60 | 36 / 0 / 36 / 0 | A line's banner: a flat cloth with swallowtails and folds, the tails hatched, **neutral for Modulate**. |
| `bud.png` | 32 × 32 | — | A line with nobody left alive: a closed rose bud, its shade hatched, a stem and a leaf. Gentle, not mournful. |

No piece has text painted into it; the game letters every name, year and label.

## 3. How the game draws them (for the systems lane)

At 1× (half the master), in the layout the mock used (`tag` 124, the couple's gap 22, rows 100 apart):

- **A person's ribbon** — 124 × 36 at 1×, the band's middle at y 16.5 from its top. Draw `ribbon-ends` with
  `Modulate` = the line's colour, then `ribbon-living` over it (the ends have no pixels where the band or its line paint,
  so the order is free). The name sits on the band between x 14 and x 110 at the default width, its baseline about 1.5
  above the middle (Grenze Gotisch 13.5, weight ~600); the years about 9.5 below (10.5). A longer name stretches the
  middle column.
  **The dead:** `ribbon-dead` and `ribbon-ends-dead`, the ends' `Modulate` = the line's colour **lerped 75 % toward
  `#b4aa98`**, so a dead person's line still shows, faintly.
- **The couple's knot** — 20 × 14 at 1×, centred between the two ribbons on their middle; its cord meets their tails.
- **The boughs** — one `Line2D` from the knot (its centre, 7 below) to each child's ribbon top (12 above its middle; to a
  couple's knot when the child is paired): straight down 23, then a cubic curve, control points straight below the start
  (+28) and straight above the end (−42). **Draw every bough first as an ink line** (`#1e140c`, width + 1.6), **then
  every bough with `bough.png`** (`texture_mode` tile), width **5.4 at the knot tapering to 3.4** at the child
  (`width_curve`). Drawn so, boughs that branch from one knot join clean, as one tree, instead of each one's outline
  crossing the others'. A partner drawn small under their own parents (a *stub*) gets a dashed ink line, 1.4 wide at 70 %.
- **The sprigs** — each sprig's stem starts at (2, 12) of its 14 × 14 (1×) and points up and right (−45°). Set one every
  26–40 px along a bough from 22 px in, alternating sides, turned 50–70° off the bough, chosen by a seeded hash of the
  bough (never at random per frame).
- **A line's banner** — 30 high at 1×, over the line's founders, tinted with the line's colour; its label in Metamorphous
  12, `#f6ecd6`, the baseline 18.5 below the banner's top.
- **The family's shield** (D1318, `family-sigils.md`) — 32 × 38.4 over the banner's left end (13 out, 5 up), and 20 × 24 over each ribbon's
  left tail (6 out, centred on the band, 1 up), faded (solid, never see-through: D1321) when nobody
  of the line, or the person, is left.
- **The bud** — 16 × 16 at 1×, beside *+N, nobody left*.

The line colours the mock used — `#a33b2b #3b5a8a #4d6b3a #8a5a2b #7a4a7a #2f6f6f #6b6b1f #9a3f63` — all read on the
tinted parts with the label in `#f6ecd6`; the game picks its own palette. *(Since D1318 a line's colour is its shield's field, from
`family_sigils`: these eight with a near-black and a gold; a name with no row still has one hashed from its letters.)*

## 4. Where the work is

`D:\Projects\brushes\family-tree\`: `paint_b.py` paints the files (`python -X utf8 -I paint_b.py <out>`); `sheet_b.py`
draws the contact sheet on mock A's own layout (`layout.json`, dumped from the mock's page) exactly as §3 says;
`mock_dirs.py` the three directions; `paint_tree.py` and `build_sheet.py` the refused first set, kept as the record.
The sheets Joe saw: `sheet_b\b_sheet_2x.jpg`, `b_window_1x.png`, `b_whole_page_1x.png`.

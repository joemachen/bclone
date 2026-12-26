# The infirmary's pictures — its roof and yard, its beds, its icon and its card (A362)

> **Status: 🎨 BUILT (A364, 2026-11-29) — Joe: *"All as recommended"* (§5) — 🔀 MERGED INTO `main` AT HIS WORD (A365, *"Merge"*, `f71a6523`), PUSHED AT HIS WORD (A366). 🔌 HOOKED UP ON `art` (A367, 2026-11-30, §6) after `slice/w6-infirmary` reached `main` (D996); ✅ MERGED INTO `main` AT HIS WORD (A368, 2026-11-30, `926610df`); ⬆️ PUSHED AT HIS WORD (A369). ✅ §7, A BED AT THE INFIRMARY IS A ROOF, BUILT ON `art` (A445, Joe's I0), ⭐ MERGED INTO `main` AT HIS WORD (A446, `0c36dd91`), ⬆️ PUSHED AT HIS WORD (A447). *(Read "⏸️ ITS MERGE AT HIS WORD" until A446.)* Nothing shows in play until `slice/w6-infirmary` is in `main` and the three hook-up lines of §3 are added.** Mocked A363; claimed A362. Art lane (CLAUDE.md *Two
> tracks*), branch `art`. W6 piece 3's ask of the lane (`health.md §7.5`, §11; the brief
> `D:\Projects\brushes\infirmary\art-brief.md`). ⚠️ **The infirmary's code is on `slice/w6-infirmary` (D981–D989), not in `main`**:
> `BuildingKind.Infirmary`, `Workplace.RaisedAs`'s use for it, `SimWorld.InfirmaryBedOf`, `StockingTheBeds`. Mocks:
> `D:\Projects\brushes\infirmary\` (`infirmary_pick.jpg`; renders in `out\`; `game\` a scratch copy of the slice's tree, `mock.py` and
> `VillageMap.MockInf.cs` patch it; `p3_icons_inf.jsx`, `cards_inf.jsx` and `paint.ps1` the icon and card, scratch copies of the
> painters).

## 1. What is there today (on the slice)

- **The roof:** the view picks a workplace's roof by its trade (`VillageMap.cs`, `RoofOf(workplace.Kind)`), and the infirmary is a
  herbalist's workplace raised as an infirmary (`Workplace.RaisedAs`). So it is drawn as **the herbalist's hut** — lavender thatch, a
  chimney, the herb garden in front — stretched to 3 × 2. Since Joe's split (D987) the infirmary gathers and makes nothing, so the
  garden says the wrong thing.
- **Its patients:** drawn indoors (not seen); the slice's stand-in puts Joe's sick face over the infirmary while anyone lies there
  (`_infirmariesSick`, `VillageMap.SickMark.cs`), with the remedy jar beside it if any is tended — one face however many.
- **The bar:** no icon (`buildings/infirmary` is on `ArtAwaited` on the slice, so the bar shows `BuildingGlyph`'s fallback); no card
  painting (`build-cards.md`'s fallback).
- ⛔ **Found while mocking — the systems lane's, not this lane's:** every infirmary wears the blue *idle* ring, always.
  `SimWorld.IdleNote` asks a herbalist's workplace why its batch waits, and the hut's answer (*"Nothing to make — infirmary 1 holds 0
  herbs …"*) is true of an infirmary forever: it never holds herbs. Seen on his newest Ravenscar. Passed to the coordinator.

## 2. The mock

On a copy of **his newest save** (Ravenscar, `ravenscar-sloe-vale-56`, autosave of 18:57 today, winter), which already has his
infirmary standing (3 × 2, on the village's south edge) and Garren in one of its beds. Drawn by the slice's own game with the
map's own painter (`RoofDrawing`, its faces, pen and yards) in a scratch copy; the mock's patients, remedies and looks are switches
in that copy. The idle ring is hidden in the mock (§1).

**The building on the map** — the trade's lavender washes the roof, as every workplace's does (the hut's colour: the same trade).
Not thatch (that is the hut). The ward is long, along the 3, the yard a strip on the door's side:

- ⭐ **A — the long ward, the linen out.** A shingled hall with a louvre on its ridge (airing the ward) and the stove's chimney; in
  front, a bench by the door, the remedies on a shelf, and **a line of white sheets drying while anyone lies there** — the yard
  says *sick inside* from across the valley, and is bare when the beds are empty.
- **B — the ward with a porch.** A tiled hall with a lean-to porch of boards along its front, on posts (where the sick would sit
  out); a water butt at one end, the remedies at the other. At the middle zoom the porch reads as a second, grey building.
- **C — the quiet yard.** A slated hall with two chimneys; in front, a kept lawn in a clipped hedge, two benches facing, a stone
  basin, the remedies by the door. Green and square: the nearest of the three to the hut's garden at a glance.

**The remedies** (every look): plum jars on a shelf by the door, **one jar a remedy, to six — one a bed** (the hut's are two a
level; the infirmary stocks to its beds, D987). Empty, no shelf.

**The beds seen through the roof** — on A, with four patients and two beds free:

- ⭐ **Open — the roof taken off over the ward while anyone lies there.** The floor and its boards, the walls' rim in the roof's
  lavender, the stove at the far end, **six beds in two rows, heads to the long walls**; a taken bed has a sleeper's head on the
  pillow and the blanket up, a free bed is made with the blanket folded at the foot, and **a tended bed has the remedy jar on a
  stool by the pillow** (the jar beside the face, A345's rule, moved to the bed). Nobody in: the roof whole. *How many, how many
  free, who is tended*, at a glance — the free beds are what decides whether the next fevered walks here or home.
- **Faces — the roof whole, one sick face over the roof for each bed taken**, in the beds' two rows. The count reads; free beds and
  tended do not.
- **One face — as the slice draws it now:** one face however many lie there; the card counts them.

⚠️ **He turned down a bed seen through the roof once** (A311, a single bed in an oval washed in a cottage's roof: *"i dont like the
bed"*). The open ward is a different picture — the whole roof off, six beds, a building that *is* its beds — but it is the same idea,
so it is put to him plainly (call 2).

**Its icon** (`buildings/infirmary` and `-owed`), painted by the icons' own painter (a scratch copy), big and at the bar's 20 px
beside the hut's: ⭐ **A — the long ward with a bed made up before it** (where the hut has its raised bed of herbs — the pair reads
as a family); **B — a bed under a roof of its own**, open at the front.

**Its card's painting** (`textures/ui/cards/infirmary.png`, 264 × 336, as the other 37): the long ward from its side, its louvre and
smoking chimney, three windows, a bench, and two sheets drying on a line before it. Painted to go with A; it follows his pick.

## 3. What the build touches — and what waits for the slice

The icon and the card are **found by name** (`UiIcons.Slug`, the card by its row): they can land in `main` before the slice, harmless
(nothing looks for them until the row exists). ⚠️ The slice's `ArtAwaited` holds `buildings/infirmary`: whichever merges second takes
it off (if the icon is in `main` first, the slice drops the line when it takes `main`).

The map's picture keys on `BuildingKind.Infirmary`, which is the slice's. Built ahead on `art` as the hut was (A326): **a
`YardKind.Infirmary`** (its layout, its yard, its jars, the open ward and its beds, read from a `YardState` carrying the beds taken,
the beds tended and the remedies held), in a new `VillageMap.Infirmary.cs` with a probe line, hooked into `VillageMap.Yards.cs` and
`VillageMap.Roofs.cs` — nothing in it names the slice's kinds. **After the slice merges** the art lane adds the three lines that do:
the roof picked by `RaisedAs` (`VillageMap.cs`, at the workplace's draw), the yard state counted from `InfirmaryBedOf` (once a tick,
where the sick faces are noted, never per frame), and — on *open* or *faces* — the slice's one face over the infirmary dropped
(`VillageMap.SickMark.cs`).

Already drawn, nothing to add (the brief's optional item): the infirmary's herbalist walking back from a hut **carries what it
carries** — `PersonPainter` draws `Goods.Remedy` as the plum jar in both hands (A345) — and in at the hut's door the slice already
sends `StockingTheBeds`. Tending in its beds is a one-tick sitting indoors: the jar on the stool says it.

## 4. Calls — ⏸️ Joe's

1. **The building on the map:** ⭐ A (long ward, linen out), B (porch) or C (quiet yard).
2. **The beds:** ⭐ open (the roof off over the six beds while anyone lies there), faces (one per bed over the roof), or one face as now.
3. **The icon:** ⭐ A (the ward and a bed) or B (a bed under a roof).
4. **The card's painting:** as painted (⭐, to go with A), or what to change.
5. **His OK for the files outside the lane's table:** `VillageMap.Yards.cs` and `VillageMap.Roofs.cs` (the hooks), a new
   `VillageMap.Infirmary.cs` and its probe, now; after the slice merges, `VillageMap.cs` (one line, the roof by `RaisedAs`),
   `VillageMap.Smoke.cs` (the beds counted where the sick are noted) and `VillageMap.SickMark.cs` (the one face dropped on *open*).
   Nothing in `data/` or the sim, so the suite stays skipped by D846.
6. **When:** ⭐ the icon, the card and the yard now on `art` (merged at his word, harmless before the slice); the wiring after
   `slice/w6-infirmary` merges into `main` (systems first, D710).

## 5. Built (A364) — all six as recommended

His answer, typed in the art session: *"All as recommended"* — **the long ward with its sheets out (A), the beds open, icon A, the
card as painted, his OK for the files of call 5, and the icon, card and ward now with the hook-up after the slice.**

- **The pictures:** `textures/ui/icons/buildings/infirmary.png` and `-owed` (80 × 80, mipmapped; the owed medallion at (205, 210) on
  the 256 grid, by eye, inside the walls), painted by `D:/Projects/brushes/infirmary/p3_icons_inf.jsx` (a copy of `p3_icons_herb.jsx`
  with the ward's shapes; the shared painter untouched); `textures/ui/cards/infirmary.png` (264 × 336, mipmapped) by `cards_inf.jsx`.
  Found by name, so they wait harmlessly for the slice's row.
- **The ward:** `YardKind.Infirmary` (`VillageMap.Yards.cs`: the enum, `LayoutOf`'s case, `YardUnder`'s case, and `YardState.Tended`);
  everything else in the new `VillageMap.Infirmary.cs`, its over-the-roof part called from `RoofDrawing` (`VillageMap.Roofs.cs`, one
  hook). `InfirmaryLook` is the look the slice's workplace takes: shingle, no chimney of the table's — `InfirmaryOver` draws the stove's
  chimney at the ward's far end, so the smoke finds it as any chimney's (`FluesOf`). Its state: `Stock` the remedies held (a jar each, to
  six, on a shelf by the door), `Stock2` the beds taken (the sheets out and the roof off from one), `Tended` how many of those are
  tended (a jar on a stool by the pillow). Nobody in: the roof whole with its louvre.
- **The probe:** `infirmary:`, riding on `herbalist's hut:` after the herbalist's poses (trap 73): the ward behind and long, the yard in
  front, clear of it, at four doors; every count of beds taken (0–6) against every count tended — the floor, six beds, a sleeper each
  taken, the rest made, a jar each tended, the louvre only when nobody is in, four sheets only when somebody is, one flue; no herb
  garden; the remedies a jar each to six, the shelf only with a jar; at four turns a full ward's beds on its floor, apart and off the
  stove, the flue over the stove, everything on its 3 × 2 ground. Its first run found the beds' and sheets' shadows counted as beds and
  sheets (they are named shadows now). **Red-checked: 14 mutants, 14 red** (`D:/Projects/brushes/infirmary/redcheck364.log`).
- **Seen:** `D:/Projects/brushes/infirmary/infirmary_built.jpg` — the built code in a scratch copy of the slice on his Ravenscar, with a
  stand-in for §3's three lines (`built.py`): Garren in bed as his save stands (one bed, untended, five remedies), four in with two
  tended, nobody in, and the middle zoom.
- **What waits for `slice/w6-infirmary` in `main`** (§3, the art lane's, OK'd): the roof by `RaisedAs` in `VillageMap.cs`; the beds taken
  and tended counted once a tick where the sick are noted (`VillageMap.Smoke.cs`/`SickMark.cs`, never per frame) and the remedies read
  from its shelf; the slice's one face over the infirmary dropped. And the slice's `ArtAwaited` loses `buildings/infirmary` when it takes
  `main` with these pictures in it.

## 6. Hooked up (A367) — after the slice reached `main`

`slice/w6-infirmary` merged into `main` at Joe's word (D996, `8fa7d80c`); `art` took `main` (`dcf7241e`) and added §3's three lines, as
OK'd (call 5). The slice had already taken `buildings/infirmary` off `ArtAwaited` (D994) and fixed the idle ring (`IsAnInfirmary` in
`IdleNote`), so neither was left for this lane.

- **The look** (`VillageMap.cs`, the workplace's draw): `WorkplaceLookOf(workplace)` — `InfirmaryLook` for the herbalist's trade raised as
  an infirmary (`SimWorld.IsAnInfirmary`, the sim's own test), the trade's look otherwise (trap 111). The card's portrait paints from the
  map's cache, so it follows.
- **The ward's state:** `WardStateOf` — the remedies on its own shelf (`Store[Goods.Remedy]`), and the beds taken and tended as noted
  **once a tick** in `NoteTheSick` (`_infirmariesSick` now holds the two counts, `NoteAPatient`), never counted per frame. `WardState`
  holds each to six, tended to taken.
- **The one face dropped** (`VillageMap.SickMark.cs`): over an infirmary only where the buildings are not painted
  (`FaceOverTheInfirmary`) — painted, its beds show who lies there. `VillageMap.Smoke.cs` needed no change (it calls `NoteTheSick`).
- **Probe** `infirmary:` gains: the infirmary drawn in its look and the hut and the stall in theirs; the ward's state to six, tended to
  taken; three patients counted (3, 2); no face over a painted infirmary. **Red-checked: 9 mutants, 6 red; 3 zero, written down** — the
  three live call sites (the map asking the trade, the face always drawn, no remedies read) need a world with an infirmary, which the probe
  has not. Their evidence is the render: the art worktree's own build on a copy of his Ravenscar of 2026-11-30 16:43 draws infirmary 188 as
  the ward, Garren's bed taken, no face over it, five jars on its shelf (its five remedies), and no idle ring
  (`D:/Projects/brushes/infirmary/out/art367_z0.png`, `_z-3.png`).

## 7. A bed at the infirmary is a roof (A445, 2026-12-10)

The coordinator's brief, from Joe's *"Do school and infirmary in a new session"*, took `art-inventory.md §17`'s row — *"the sick in the
infirmary: their face drawn over the roof … a stand-in until the art lane's beds through the roof"* — as work still owed. **It was not:**
§5–§6 above had built and hooked up the beds (A364, A367), and with the buildings painted the face over the infirmary is never drawn
(`FaceOverTheInfirmary`). The row was copied at A442 from the comment on `_infirmariesSick` in `VillageMap.SickMark.cs`, which A367 left
saying *stand-in*; the comment is corrected (its old words kept in italics) and so is the inventory.

**What looking found instead — and Joe's I0 (*"Yes, S1 and I0"*):** a fevered villager with **no home of their own** can take a bed
(`SimWorld.AnInfirmaryBedFor` measures from where they stand), and the view asked only whether the patient's *household* had a home
(`ShownOnTheMap`, A321's `AsksForAHouse`). So such a patient was drawn twice — asleep in a ward's bed, and standing at its door with the
sick face over their head — and so was the herbalist tending them (A345 asks for the patient's home). **Now a bed at an infirmary is a
roof** (`UnderARoof(hasHome, inAnInfirmaryBed)`, `VillageMap.Indoors.cs`): both are inside it once at its door, and seen walking up to
it, as anyone going home is. A homeless patient with no bed, lying where they sleep, is still seen, with the face over their head
(A321). The optional refinement — each sleeper in their own hair and skin, a child smaller, an elder grey (P1) — was mocked and not
picked: it barely reads at the game's closest zoom. *(The skin since A544, so that a person in bed is the same person: `villager-art.md §3c`.)* Probe `school yard and the ward:` (its last four checks).

## 8. The ward and its yard painted (A651) — on `art`, not merged

Joe's *"A for all"* (`awaiting-paint.md §10`): the floor, beds, blankets, sleepers, stool and jar, sheets and shelf are paintings from `workshop_things.png`.
A blanket is painted grey and dyed; a face is white and tinted to its owner's skin. **The stove is no longer drawn** (§6 and the probe above speak of it): it stood
under its own chimney, which still marks its place and smokes. **The shelf and the bench moved** along the wall, to the side of the door with more room, because the
doorstep lay over the jars.

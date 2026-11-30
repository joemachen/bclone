# The cemetery's leftovers — the icons, the seasons and snow, the wear, the groundskeeper and the mourners (A351)

> **Status: ✅ BUILT (A354–A356), played and merged into `main` at Joe's word (A357, *"Played it, merge"*, `17ac455c`); pushed at his word (A358, *"Push main"*); 🔨 the lychgate moved to the door's wall (A359, *"Move the lychgate"*, §5), ✅ played and approved by Joe (*"both are approved"*, typed in the coordinator's session and relayed), merged into `main` at his word (A360, *"Merge"*, `b27a4be8`), pushed at his word (A361, *"Push main"*); Joe's calls answered (A353, 2026-11-29, typed in the art session: *"All as recommended"*); mocked A352.** Pieces: the icons and colour, the yard, the figures — each its own commit. Art lane (CLAUDE.md *Two tracks*), branch `art`.
> Joe, typed in the coordinator's session: *"cemetery leftovers for art, infirmary for systems"*. What `cemetery-art.md §4` left of
> W4's ask (`cemetery.md §11`). Mocked on a copy of his newest save, Ravenscar (`ravenscar-sloe-vale-56`, autosave-1, 29 Nov): its
> small cemetery 1 (4 × 5, four graves, Holret its keeper), at the closest zoom. Sheets in `D:\Projects\brushes\cemetery-leftovers\`:
> `icons_pick.jpg`, `seasons_pick.jpg`, `wear_pick.jpg`, `figures_pick.jpg`; the scratch beside them (`icons\`, `seasons\`, `figures\`).

## 1. What is there today

- **Icons:** the three cemeteries and the groundskeeper keep glyphs. The Professions table shows a grey square for the groundskeeper. The
  Buildings list shows no icon at all for a small cemetery. All four names are on `Main.UiIconsProbe.ArtAwaited`.
- **Seasons and snow:** the yard is the same flat green all year. In snow it is a green rectangle in a white valley. No building's roof
  takes snow, and neither does a pasture's fenced ground.
- **Wear:** worn is darker with a few tufts. Overgrown and wild look the same, because both use `CemeteryWild` and the tufts barely show.
- **The groundskeeper:** `PersonPainter`'s default (beige, bare head, no tool). Carrying the dead draws the cloth at their side at 0.7.
  The sim stands the digger on the cemetery's centre tile, not at the grave. The cloth stays at the digger's side through the whole dig
  (`CarryingTheDead` holds until the burial ends), though the spec has the dead lying by the gate while the grave is dug (D909).
- **Mourners** (`AtTheGrave`): the family stands as anyone stands, facing us.
- **The Lore picture:** the Lore panel (D976–D979, `lore-panel.md`) is chips (a painted card and the name) and a band at the foot (name,
  sentence, bar). No technique has a picture anywhere in it.

## 2. The mock

**The icons (`icons_pick.jpg`).** Painted by the Photoshop-by-script pipeline (`icons\p3_icons_cem.jsx`, `paint_mock.ps1`), owed versions with
the gold medallion (`medal.py`), shown big, at 20 px and 30 px, and in his Ravenscar's Professions table and Buildings list.
- ⭐ **B three pictures, as the three build cards paint them:** small — two round-topped stones and a wooden cross behind a hedge; cemetery —
  the lychgate with stones either side; large — the lychgate with a yew under it, two rows of stones, a stone wall. At 20 px they still
  read apart: no roof; a roof over hedge; a roof over grey stone.
- **A one picture at three sizes:** the cemetery's drawing at 62 %, 81 %, 100 %. At 20 px the small is a speck.
- **The groundskeeper:** a long diagonal spade, its haft and grip in the trade's colour (as the woodcutter's axe haft is his), a small
  posy at its foot. The colour, each measured against all 21 trade colours: ⭐ **yew `#3d584a`** (the churchyard's tree; ≥ 22 from every
  other), **dog-rose `#b07a86`** (≥ 25, soft and warm), **primrose `#c2ae5a`** (≥ 18, bright). The same colour dresses the figure.

**The seasons and snow (`seasons_pick.jpg`).** Today's four seasons rendered (`ShowTheSeason`), then painted over:
- spring — primroses and a daffodil at the stones, daisies; summer — as built, a few daisies; autumn — warmer grass, leaves drifted under
  the hedge, russet tips on it; winter — duller, the hedge darker.
- **Snow:** ⭐ **A as the land has it** — the ground white by the land's own lying amount, soft humps on the mounds with blue shadows, caps on
  the stones, a trodden path up the worn line with side paths to the graves; thinning as the land thaws. **B only a frost** — still reads as
  a hole in a white valley.

**The wear (`wear_pick.jpg`).** Today's four levels (posed by setting the stamps back), then painted: sound — as built; worn — the stripes
gone, dandelions; overgrown — long grass with seedheads, moss on the stones; wild ⭐ **A a meadow** (tall grass, wildflowers, the hedge
shaggy, stones leaning a little) or **B brambles and ivy** up the stones, darker. Every stone still reads, in snow too.

**The figures (`figures_pick.jpg`).** Painted by the game's own `PersonPainter` (a scratch copy and harness), big and at true size on
the Ravenscar render. Keyed on the sim's own states:

| State | The mock |
|---|---|
| the look (every state) | ⭐ **A** a calf-length gown in the trade colour, a dark felt hat, the spade; **B** a knee-length gown, leather apron, linen coif under a cap |
| `FetchingTheDead`, `CarryingTheDead` | ⭐ **B** a small two-wheeled hand-bier, pulled out empty and back with the linen on it; **A** the linen held across both arms |
| `Burying` | dig (drive, lift, toss on the heap) for the first 8 of its 12 days, then fill (scoop, tip back) — `action_ticks_remaining` reaches the view; the open grave and its heap drawn at the next free place |
| `KeepingTheCemetery` | ⭐ **C** raking; A shears (2–3 px of blade: does not read); B kneeling to set flowers (taken for a mourner). No scythe, on purpose |
| `WalkingToTheGrave`, `AtTheGrave` | ⭐ **B** standing still, hands clasped, head bowed, a little posy in the hands, and a posy drawn at the stone through the family's 30 days; **A** the same with no posy |

Each motion measured where it is seen (trap 60), screen pixels changed at true size: dig drive→lift 380, lift→toss 543, fill 442, rake
513, shears 59, carry A step 99, carry B step 163; the posy is a speck of colour (19).

## 3. Joe's calls — answered: Joe, 2026-11-29, *"All as recommended"* (A353)

Every ⭐ below: three pictures; yew; the seasons; snow as the land has it, the lychgate roof bare; wild as a meadow; the gown and felt hat; the hand-bier; dig then fill at the grave, the dead by the gate; the rake; mourners with a posy; the Lore picture dropped; his OK for the seven files.

1. **The building icons:** ⭐ B three pictures, as the cards; or A one picture at three sizes.
2. **The groundskeeper's colour** (icon and clothes): ⭐ yew; dog-rose; primrose.
3. **The seasons** as mocked (spring flowers, summer daisies, autumn leaves, a duller winter): ⭐ yes; or green all year as today.
4. **Snow:** ⭐ A as the land has it; or B a frost. The lychgate's little roof: ⭐ bare like every other roof in the village (the mock
   showed it snowed); roofs in snow would be a question of its own, for every building.
5. **The wear:** ⭐ as mocked, wild as A a meadow; or wild as B brambles and ivy.
6. **The groundskeeper's look:** ⭐ A the gown and felt hat; or B the apron and cap.
7. **Fetching and carrying the dead:** ⭐ B the hand-bier; or A in both arms.
8. **Burying:** ⭐ dig then fill at the grave, the open grave and heap drawn there, and the dead set down by the gate while it is dug, as
   W4's own spec says; or one digging pose for the whole of it.
9. **Tending:** ⭐ C the rake; A shears; B kneeling with flowers.
10. **The mourners:** ⭐ B with a posy, and a posy at the stone for the family's 30 days; or A hands clasped, no posy.
11. **The Lore picture:** ⭐ drop it — the Lore panel has no picture for any technique, and one for the cemetery alone would stand out;
    or a picture in the band at the foot for **every** technique (21 paintings, its own piece of work, and a systems file).
12. **His OK for files outside the lane's table:** `VillageMap.Cemetery.cs` (the systems lane's, D912: the seasons, snow, wear, the open
    grave and heap, the cloth by the gate, the posy, where the digger stands), `VillageMap.Yards.cs` (a season on `YardState`),
    `PersonPainter.cs` (the look, the rake, the beats, the bier, clasped hands, bowed head, the posy), `VillageMap.People.cs` (the work
    holds, the bier, the clasp, mourners turned to the stone), `VillageMap.Rhythm.cs` (the dig and rake phrases), `TradeGlyph.cs` (the
    colour), and `Main.UiIconsProbe.cs` (the four names off `ArtAwaited` as their files land). Plus a new probe for the poses and the yard.

## 4. For the build

- **Icons:** 80 × 80 RGBA PNGs, mipmaps on, each with its `.import`: `textures/ui/icons/buildings/{small-cemetery,cemetery,large-cemetery}{,-owed}.png`
  and `textures/ui/icons/trades/groundskeeper.png`. Rerun `icons\paint_mock.ps1 <set> all both`, pointed at the worktree. Each name off
  `ArtAwaited` in the same commit as its file.
  - ✅ **As built (A354):** B, three pictures as the cards, with their owed versions (the medallion at `medal.py`'s spot), and the spade in yew
    `#3d584a` — `icons\paint_final.ps1`; `TradeGlyph.ColourOf(JobKind.Groundskeeper)` yew; the four names off `ArtAwaited`. ⚠️ `--import` wrote
    `mipmaps/generate=false` for a new icon: set it `true` (as every neighbour) and import again, or the probe fails it.
- **The roof cache (CLAUDE.md: nothing derivable rebuilt per frame).** `CachedRoof` re-lays when its signature (which carries `YardState`)
  changes. The season goes in `YardState` as a byte, from `SeasonOnScreen` so the title's season override follows: one re-lay a season.
  **The snow must not** — `Lying` moves every frame during a fall. Its pieces are laid once into the cached roof as their own set (as the
  lamps are) and drawn each frame at `TheSnowNow().Lying`: no re-lays, and the thaw fades evenly (the mock's thaw is patchy; the build's
  will not be).
  - ✅ **As built (A355)** — `VillageMap.Cemetery.cs`, `VillageMap.Yards.cs` (`YardState.Season`, a byte), `VillageMap.Roofs.cs` (the snow's draw), at his OK:
    - **The seasons:** `CemeteryYardOf` passes `SeasonOnScreen` (the title's shown season follows). The ground is the season's — spring `#a6be76`,
      summer W4's `CemeteryGrass`, autumn `#b0b074`, winter `#a0aa86` — darkened by the wear as W4's colours step it. Spring: daisies, four primroses
      at each stone's foot and a daffodil at every other; summer: daisies; autumn: leaves along the hedge's inner edge and a few loose, a third of
      the hedge's light clumps russet; winter: the hedge darker. The mown stripes fade through the year.
    - **The wear, four distinct:** sound mown; worn W4's rough, no stripes, dandelions, a little long grass; overgrown a step between rough and
      wild (W4 drew overgrown and wild in the same colour), long grass with seedheads, moss on the stones; wild W4's wild, a meadow of tall grass
      and wildflowers, the hedge shaggy with sprigs out of line, the stones leaning a little. W4's tufts kept. Every stone drawn at every wear.
    - **The snow, never in the signature:** `SnowedYardOf(signature)` lays the yard as it lies under snow (white ground and faint drifts, the worn
      line trodden with footprints and a path off it to each grave, humps on the mounds with a blue shadow, a cap on every stone and a blue
      shadow beside it, long grass through it when overgrown or wild, the hedge dusted, the lychgate drawn last and bare) once, beside the roof, in
      autumn and winter only, into `RoofCache.Snowed`; `DrawTheSnowedYard` draws it over the runs each frame at `CemeterySnowShown`.
      ⚠️ **Not the raw `Lying`** (trap 108): the terrain shader's own curve at the yard's height — its frost (`SnowDust`), then its drift at the
      snow line (`SnowLand.x`, the high ground first), the rise read once from the map's heights as the roof is laid (`RoofCache.SnowRise`).
      Drawn at `Lying` it was white at winter's day 9 while the land round it showed a frost.
    - **Probe `cemetery:`** extended: four seasons lay four grounds and four wears four; the snow its own set (a snowed ground, a cap a stone,
      none in the drawing itself, none in spring or summer) shown at 0 for none lying, a dusting at 0.3, rising, whole at 1, and the high ground
      whiter than the low; the lychgate drawn after every snow piece in its own colours; four stones wild and four under snow, wildflowers wild
      and none overgrown. Red-checked: 6 mutants, 6 red.
    - Seen in the game on his Ravenscar: `D:\Projects\brushes\cemetery-leftovers\yard_built.jpg` (the mock above, the build below).
- **The figures:** the digger drawn at the next free place, not the sim's centre tile; the cloth off the digger's side once `Burying`
  begins, drawn by the gate; mourners turned to the stone (anyone standing still is painted facing us today); the bier drawn on the map
  rather than in the figure's canvas, which is too narrow for a person's length; an elder mourning without the stick.
  - ✅ **As built (A356)** — `PersonPainter.cs`, `VillageMap.People.cs`, `VillageMap.Rhythm.cs`, `VillageMap.Cemetery.cs`, at his OK, and the probe's
    new `VillageMap.GroundskeeperProbe.cs`:
    - **The look** (call 6 A): `LookOf(Groundskeeper)` — `GroundskeeperYew` to the calf, `Head.Felt`, the spade.
    - **The hand-bier** (call 7 B): `BierOf(state, carrying)` — empty while `FetchingTheDead`, laden while carried, none once `Burying` begins;
      `BierAt` lays it on the map half a tile behind the puller the way they last walked (`_bierHeadings`), a bed on two wheels, its shafts to
      the hands, the linen along it (`DrawTheCloth` takes a direction now); drawn before the person, or after them walking away.
    - **Burying** (call 8): `BurialOf` — the place by `NextPlaceOf` (`SimWorld.PlaceFor`'s rule, mirrored: it is internal to the sim) and the work's
      length by `WorkTicksFor`, once a burial; `CemeteryStandOf` stands the digger in the grave, mirrored (`DiggerFacesLeft`) at a grave right of the yard's middle, the heap on the inward side (`HeapFrom`);
      `GraveIsFilling` — the last `grave_fill_ticks` share; the dig's phrase (drive, lift with a clod, toss onto the heap) and the fill's
      (drive, scoop, tip in at their feet) in `VillageMap.Rhythm.cs`; `DrawTheOpenGrave` — the hole, its rim, the heap growing as it is dug and going back,
      the hole turning to fresh earth; the dead outside the lychgate (`ByTheGateLocal`, `LaidByTheGate`).
    - **Tending** (call 9 C): `KeepingTheCemetery` is at work; the rake (`Tool.Rake`, swapped in for the spade at `RakeReach` / `RakePull`), stood on
      the grass beside the worn line (`RakingLocal`) — the sim's tile is the door's, drawn at its step outside the hedge (`StoodByTheCemetery`).
    - **The family** (call 10 B): `FigureHold.Mourn` at the grave (the hands clasped round the posy, the head bowed by `BowDrop`, no stick);
      `FigureKey.Posy` on the way and there; stood side by side along the mound of their own one buried latest by their visit (`GraveMournedBy`,
      `MournerLocal`, once a visit), turned to its stone (`FacingToward`); `DrawThePosies` — a posy at each stone through `grave_visit_days`, laid once a day.
    - ⚠️ **Not done, outside his OK:** a click finds the digger and the family at the cemetery's centre, where the sim stands them
      (`DrawnCentre`, `VillageMap.cs`); they snap to the grave rather than walk. The view mirrors `PlaceFor`; a public one on the sim would
      end the mirror (the systems lane's, if wanted).
    - **Probe `groundskeeper:`**, riding on `cemetery:`. Red-checked: 23 of 23 red. Seen on his Ravenscar: `figures_built.jpg`.

## 5. The lychgate on the door's wall (A359, played and approved, merged A360)

Joe, after his play and the merge: the keeper took the dead in round the back — the sim's door opened through the cemetery's front, and
the lychgate (A287) stood on its back wall. Asked which moves, he typed *"Move the lychgate"*. **The sim is untouched.**

- A building's own front is its frame's local −y (`DoorInFrame`); A287 drew the gate at +y, which only the no-door default ever meant.
- `CemeteryTurns(door)` gives the quarter turns that put the cemetery's +y on the wall the door opens through — half round for a door on
  the front, a quarter more for a side a blocked front moved it to; `GateFrame` turns the frame and swaps the halves on a quarter turn.
  Every cemetery frame goes through it: the drawing (`RoofDrawing`), the snowed yard (`SnowedYardOf`), the figures' (`CemeteryFrameOf`).
  So the hedge's gap, the lychgate, the worn line and the snow's trodden path, the graves (row by row from the gate, as the sim lays
  them, `cemetery.md §5.2`), the dead by the gate, the digger, the rake and the mourners all turn together. A row holds the tiles along
  the gate's wall (`GraveRowOf`); `NextPlaceOf` keeps the sim's own width.
- ⚠️ On his Ravenscar the gate moved from the east wall to the west, toward the village, and his four graves with it, into the row by the gate.
- Probe `cemetery:` — a door on each of the four walls: the lychgate drawn, and under snow, within 0.45 tiles of that wall's middle.
  Red-checked: 4 mutants, 4 red (no turn — the old gate, which put it 4.7 tiles from the door; a quarter off; the halves not swapped;
  the snow not turned). Render: `D:\Projects\brushes\cemetery-leftovers\gate_moved.jpg`.

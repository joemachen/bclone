# Spec: Paving's pictures — gravel and cobble (W9, art lane)

> **Now (A481, 2026-12-15): ✅ A MADE ROAD (§6.3), BUILT ON `art` AT JOE'S PICK *"B, a made road"* — ⏸️ his look and the merge at his word.** A laid road is drawn wider than the path it was laid on, gravel a cool grey grit and cobbles slate grey with a firm ink edge at every zoom, a stretch being paved chalked pale between red strings at the road's coming width — so a staked or laid road reads apart from a worn path at a glance (his walk, D1223). Calls 1 and 4's colours (§4.1) amended by it.
>
> **Now (A464, 2026-12-12): §6.2 UNDONE AT JOE'S WORD — paving shows only on the worn lines, his rule (*"few thin lines, the paths
> you'd draw on a hand-sketched map - that is the only part of the map that should be 'upgraded'"*). The fault is the brush, which
> lets a tile off the lines be laid: systems' (DESIGN §4 *Joe's ideas* 7), with a *paved square* tool of its own for areas, later.
> The drawing is as built in §6.** *(Read "A LAID ROAD SHOWS WHERE IT WAS LAID (§6.2) … on `art`, ⏸️ his look" for A463 until A464.)*
>
> **Status: ✅ BUILT (A391, 2026-12-03) and ⭐ MERGED INTO `main` at Joe's word (A392, *"Merge"*), ⬆️ pushed at his word (A393); as built in §6. 🎨 **The heap and the string redrawn at his two finds (A394, §6.1) and ⭐ merged into `main` at his word (A395, *"Merge"*), ⬆️ pushed at his word (A396).** *(Read "…, on `art`, unmerged — ⏸️ his eyes" for A394 until A395; "…, not pushed" until A396.)* *(Read "…, not pushed" until A393; "BUILT ON `art`, UNMERGED" until A392; "✍️ MOCKED (A335 …), nothing built" until A391.)* ✅ **Joe: *"All as recommended"* (A337) — all six calls (§4.1) and the builders laying it (§3.1); the unlocks his (A336). The build waits for W9's code (§5). The spec merged into `main` at his word (A338, `f86ab73f`) and pushed (A339).** Claimed A334 at Joe's *"W9 paving"* (to
> the coordinator, asked what the art lane should mock ahead while the herbalist's poses wait on `slice/w6-fever`). W9's
> mechanic is **not specced or built** (`systems-complete.md` W9; `DESIGN.md §2.6`): everything here is the look, made ahead,
> with the seams the systems lane will need set out as **its** calls (§3), not decided. Art lane. Neighbours:
> `painted-paths.md` (the worn track this paves over; A72 kept cobbles for paving, §2 there), `desire-paths.md` (wear, the cost
> table paving will extend, §4.4 there), `path-crossfade.md`, `path-shapes.md`.

---

## 1. What exists, and what paving adds

- **Today** (`painted-paths.md`): a path is painted into the ground from the trail network — lightly worn ground a trampled trail,
  packed ground a footpath of pale dirt with a pen down each side, thinner snow on it in winter. The view reads one grade per tile
  (`VillageMap.TrailGradeAt`: 0 unworn, 1 worn, 2 packed), builds lanes (`TrailNetwork.Build`) and bakes the path field
  (`VillageMap.PathField`: R the edge distance, G the half-width, B packed) for `valley_terrain.gdshader`.
- **`DESIGN.md §2.6`:** the player upgrades a path the village has worn in, dirt → gravel → cobblestone, spending stone; a
  paved path stops fading. `systems-complete.md` W9: the player paints over a worn path to pave it, first gravel, then cobble;
  auto-pave later.
- ⛔ **A72 refused cobbles for today's tracks** because they would say the village laid stone when it had not
  (`painted-paths.md §2`): *"C's cobbles are paving's art when it comes."* This is that.

## 2. The mock (A335)

Rendered **in the game** — a scratch copy (`D:\Projects\brushes\paving\game`, never in the repo) whose path shader draws two
stone grades and a stretch being paved, from a second texture marking which tiles are gravel, cobble or ordered — on a copy of
Joe's **Hollowmere (honey-harrow)**, at the closest zoom (60 px a tile) and three clicks out, summer (season 1.5) and winter
(3.6). The square's ring cobbled, two lanes off it gravelled, one path half paved. Sheet:
`D:\Projects\brushes\paving\paving_pick.jpg`. Scripts: `shader_patch.py` (the shader), `VillageMap.MockPave.cs` (the marking
texture and a network dump), `render.gd`, `run.sh`, `compose.py`.

- **Only packed tracks are paved** in the mock, **at the width they wore to** (the packed half-width, 0.17 of a tile): the
  stone goes where the feet went. The pen down each side stays, as on every packed track.
- **Far out** (below ~34 px a tile) the stones fade to the cobbles' average grey and the grit to its wash, so nothing shimmers.

## 3. The seams — the systems lane's calls, for W9's slice (not decided here)

What the view needs, however W9 is built; each is the slice's to name.

| # | The question | What the view does with the answer |
|---|---|---|
| S1 | **How a paved tile is stored.** One grade table extended (0 unworn, 1 worn, 2 packed, **3 gravel, 4 cobble** — `desire-paths.md §4.4`: *"Paving will add classes to the same table, not a second one"*), or a paving layer of its own beside wear (none / gravel / cobble). | Reads the laid grade per tile where it reads wear today (`TrailGradeAt`, `VillageMap.cs`); a paved tile counts as **at least packed** for the network, whatever its wear, so a fossilised road never fades off the map. |
| S2 | **Whether a tile ordered but not yet laid is visible** — a per-tile *planned* mark with its target grade, cleared as each tile is laid. | §4 call 4 A (staked out) needs it; B does not. |
| S3 | **Where the stone waits**: a site or delivery point the paving draws from (as a construction site's materials do), or none. | The heap of stone at the work's front is drawn there; with none, no heap. |
| S4 | **Which tiles can be paved**: packed only, or any worn tile. | A lightly worn tile is drawn as a narrow trail; paved, it is drawn at the packed width. |
| S5 | **The change counter.** Paving a stretch and laying each tile move `PathWear.Generation` (or a counter beside it the view also watches). | The path field is rebaked once per change, never per frame (`CLAUDE.md`; `painted-paths.md §4`). |

| S6 | **How used a paved tile still is.** Recommended: wear keeps counting and fading under the stone — paving stops it **removing** the path, not stop it being measured — so the view ages a paved tile whose wear has faded (§4 call 6), and a road walked again comes back clean. No new data. | The ageing: grass in the joints, moss, the grit greening, the edges softened — never gone. |
| S7 | **Taking paving up**: whether the player can lift a stretch (some stone back), as a deliberate act. Recommended: yes, never on its own. | The stretch goes back to the worn track it was, by the crossfade (`path-crossfade.md`). |
| S8 | **Building over it**: whether a paved tile can be built on, or must be lifted first. Recommended: lifted first. | Nothing new: a lifted tile is a track again. |

The **grade names** the view will key on, whatever S1 says: *gravel*, *cobble*, and *planned* (S2).

### 3.1 Joe's answers on W9's design (A336) — for the slice, written here so they are not lost

Joe, asked how paving fits paths that change with the village: *"yes, i love all of this"* — the fossil rule as `DESIGN.md §2.6` has it (a paved road stays, and the cap on its discount means people still wear new dirt tracks beside it when it no longer goes where they go), the unused road ageing (§4 call 6), S6–S8 asked of the slice. Then on the unlock: ✅ **Joe: *"gravel unlocked once a quarry exists and cobble once the village has a master builder." approved*** — gravel is the quarry's chippings; laying cobbles is what a master builder knows (`DESIGN.md §2.7`, knowledge in a person: with no master builder left the village can still gravel, and the cobbles already laid stay), which also gives the builder's skill its first use (`skills-for-every-trade.md §6`). ✅ **Who lays it — the builders (Joe: *"All as recommended"*, A337)**, a paving order being a site along the path, its stone hauled to it like any site's (which is S3's answer: the heap is the site's stone).

## 4. The calls — Joe's

1. **Gravel** — ⭐ **A fine pale grit**, a step up from the dirt and a step down from the cobbles; or **B pebbles**, darker and
   coarser, which sit close to the cobbles (from across the map the two stone grades blur).
2. **Cobble** — ⭐ **A cobbles to the edge**, the pen down each side; or **B kerbed**, a row of larger darker stones along each
   side (subtle at the closest zoom, gone further out). Winter either way: **snow in the joints, the stones showing** — the
   network still reads, and a cobbled street reads as cobbled.
3. **Where one grade meets the next** — ⭐ **A clean**: the stones end in a line where the paving stops (dirt to gravel the same);
   or **B feathered**: stones and grit stray across the join, ragged by hand. A says exactly where the player paved to.
4. **Being paved** — ⭐ **A staked out**: the ordered stretch marked with pale string and pegs down both sides, a heap of stone at
   the work's front, each tile turning to stone as it is laid — as a building site shows its outline before it is built; or
   **B unmarked**: only the heap and a few strayed stones (needs neither S2 nor anything on the waiting stretch).
5. **The files, when built** (his OK): the art lane's `valley_terrain.gdshader`, `VillageMap.PaintedPaths.cs`,
   `ValleyWatercolourLook.cs` and `looks/valley_watercolour.tres`, a probe line; and in the systems lane's column,
   **`VillageMap.cs`'s trail grade read** (`TrailGradeAt` and the network's build) for S1–S2 (and S6's wear on paved tiles).
6. **A paved road nobody walks any more** (A336, sheet `D:\Projects\brushes\paving\paving_ageing.jpg`) — ⭐ **A it ages**:
   grass in the joints, then moss on some stones and the gravel greening in patches, the edges softened — at its oldest still
   plainly a road, half in the turf; or **B it stays as laid**, forever.

### 4.1 Joe's answer (A337)

> ⚠️ **Amended at his pick B (A481, §6.3):** the gravel is a cool grey grit, not *"a fine pale grit"* — pale, it was the dirt's own tone; the stakes' string is red, not pale. The rest of A337 stands. *(A337 is in the proven archive, `docs/decisions/A0300-A0399.md`, and is not edited.)*

*"All as recommended"*, said back: **gravel a fine pale grit; cobbles to the edge with the pen, snow in the joints in winter; a clean join where one grade meets the next; a stretch being paved staked out with string and pegs and a heap of stone at its front; an unused road that ages but never goes; his OK for the files in call 5, `VillageMap.cs`'s trail grade read among them; and the builders lay it, a paving order being a site its stone is hauled to.**

## 5. The build (after Joe's picks and W9's code)

As the mock, in the repo's own terms: the grade per tile (S1) and planned (S2) into the network's points (as `Grades` today),
a fourth channel in the path field (or a second field) carrying the laid grade and planned; the shader's gravel, cobble, seam,
stakes and heap with their values in the look file; tick off byte for byte as before; a probe line (`paving:`) on a made-up
network — a gravel lane, a cobbled lane, a planned stretch — red-checked; renders on Joe's save beside this mock. Nothing in
`Kith.Sim`, `tests/` or `data/` from the art lane.

## 6. As built (A391, 2026-12-03; merged into `main` at A392)

W9's code merged into `main` (D1027) and into `art`; its seams answered (`paving.md §10`). Every call is Joe's A337 pick; the
code is the mock's shader (`shader_patch.py`, `age_patch.py` as tuned) with the options he did not pick taken out.

- **The road field** (`VillageMap.PaintedRoads.cs`, `RoadField`): **a texel a tile**, RGBA — R gravel laid, G cobble laid, B
  staked (either grade, taken by a site or not), A the age. Read with linear filtering, so a grade's edge is the tile's edge at a
  half: the clean join (call 3 A) falls exactly where the paving stops. **Not a fourth channel in the path field** (§5 offered
  either): the path field is eight texels a tile and fades over half a season; the roads change tile by tile and fade at the
  buildings' pace. **Baked when `PathWear.Generation` or `StakesGeneration` moves, never a frame** (S5); a change **fades in**
  over `PaveFadeTicks` (2.25, the buildings' pace, A388) — each tile turning to stone as it is laid; a load or a new layer snaps.
- **Where it is drawn:** inside the painted path, at the width it wore to (a laid tile reads packed in the network, `paving.md
  §5`), the pen down each side kept. A stone is laid whole by where its middle is; gravel runs on under the cobbles, so a
  gravel–cobble join has no dirt between. Far out (below 16–34 px a tile) the stones fade to their average.
- **Winter:** snow lies in the cobbles' joints (`PaveSnow` x 0.9 of the untrodden snow), the stones clear (y 0.55); gravel
  thins the snow as any track does.
- **Being paved (call 4 A):** a staked tile not yet laid has the ground raked paler, a pale string down each side just inside
  the edge and dark pegs on it — cobbles staked over laid gravel keep the gravel under the string. ⭐ **The heap (S3):** each
  stretch being laid (`ConstructionSite.PavesTiles`) has its stone **beside its site's tile** — where the haulers bring it — on
  the side away from the road (the neighbour on land with no road, no stake and the least wear, a fixed order breaking ties),
  **its size the stone delivered less the laid tiles' share** (`RoadHeapLeft`; 0.12 + 0.05 √stone tiles, at most 0.4): a cone of
  grit for gravel, a pile of stones for cobbles, the snow only dusting it. No stone, no heap. At most 16 drawn at once
  (`MostRoadHeaps`); asked once a tick, handed over only when they change. ⚠️ *"At the work's front"* (call 4's words) is the
  site's middle tile here: a stretch is at most eight tiles, and the heap stands where the stone actually goes.
- ⭐ **The ageing (call 6 A, S6):** **the age is the wear under the stone** — `1 − wear ⁄ path_worn_at`, clamped: a road the
  village walks enough to keep even a trail is clean; one whose wear has fallen below that ages as it falls to nothing — about
  two years at the season's decay (4 a season from 30) — and a road walked again comes back clean at the next bake. No new state.
  The age is spread to the bare tiles round a road (the most of any laid neighbour's), so the texture's blend does not halve it
  where the road ends. ⚠️ A road on a busy lane sits at the wear's ceiling (130) and takes ~6 years unwalked to *start* ageing:
  the fossil's grace is the wear's own.
- **The site's box is not drawn** for a stretch being laid when the paths are painted (`IsAPaintedRoadSite`): its stakes and its
  heap are its picture. With the watercolour tick off, the flat map's roads as W9 drew them (`VillageMap.Paving.cs`).
- **The look file** (`looks/valley_watercolour.tres`): `PaveGravel`, `PaveCobble`, `PaveCobbleWarm`, `PaveCobbleFar`,
  `PaveJoint`, `PaveString`, `PavePeg`, `PaveMoss`, `PaveDetailPxPerTile`, `PaveCellTiles`, `PaveSnow`, `PaveFadeTicks`.
- **The icons:** `buildings/gravel-road`, `buildings/cobbled-road` (each with `-owed`) — the road running away up the icon through
  a patch of meadow, pale speckled grit or grey setts in courses, so the two part at 20 px by their marks; `tools/take-up-road` —
  setts in the ground, one prised up by a crowbar, the lifting's strikes in rubric (the demolish tool's sign). Painted by
  `D:\Projects\brushes\paving-build\icons\p3_icons_pave.jsx` (`paint.ps1`), 80 × 80, mipmapped.
- **Probe `paving:`** (`VillageMap.PaintedRoadsProbe.cs`): a gravel tile, a cobbled one and a stake posed and taken up — each in
  its channel, aged by the (unwalked) ground under them, the age on the bare tile beside; baked once for the change and not for
  a frame with none; faded in (0 at once, 1 after `PaveFadeTicks`); the heap 0 / 8 / 4 / 0 through a stretch's life and to one
  side of a straight road; the shader declares its uniforms. **Red-checked: 7 mutants at once, each by its own fault text,
  7 red** — gravel into cobble's channel, the age not spread, a bake every frame, the heap ignoring the laid share, a change
  snapping, the heap on the road, the shader without `pave_snow`; restored by reverse replacement, byte for byte.
- **Seen** on his `paving-hollowmere` (`D:\Projects\brushes\paving-build\paving_built.jpg`): the cobbles, the gravel half laid,
  the stakes and the heap, summer, winter and far out; and the ageing on a labelled copy, `paving-ageing` (the wear under the
  road set low by hand — `make_aged.py`), in his saves.

### 6.1 The heap and the string redrawn (A394; ⭐ merged into `main` at his word, A395)

Joe, on `paving-hollowmere` with the gravel half laid (to the systems session, sent on at his *"Yes, send them"*): *"what is that
circle that has gravel? that doesnt look like a path"* and *"what is the weird zebra pattern that is showing up on the path
edges?"* Both the look he picked (call 4 A), drawn badly; nothing in the sim.

- **The string is one unbroken line a side** (`valley_terrain.gdshader`, *BEING PAVED*): on the contour 0.05 tiles inside the
  path's edge, about a pixel wide, so it can never cross the path, even at a fork. ⛔ It was dashed four times a tile along a
  direction taken from the path field's gradient; at a fork the gradient swings, so the dashes and the pegs (twice a tile on
  the same direction) turned across the path and stacked into stripes — his zebra. **The pegs** sit where the string crosses a
  tile's middle line square to its run (the gradient picks only which of the two families of lines), so one a tile a side, and a
  peg is a dot of bounded size whatever the direction does.
- **The heap is a pile, not a disc** (`pave_heap_light`): a cone at gravel's slope with its crown rounded, lit from the upper
  left as the map is — the near flank light, the far one in shade; its outline lumpier (noise at half its radius); its foot
  darker and inked on the shaded side, as a tree's crown is; a few grains spilled round it; its shadow cast down and right, as
  long as the heap is wide (it was a 0.05-tile rim). The cobbles' heap takes the same light (it read flat too).
- **No new guard:** both are how it looks, seen on renders of his save (fall, winter, far out; the cobbles' heap on
  `make_aged.py`'s copy) — `D:\Projects\brushes\paving-build\roads_redrawn.jpg` (before, after, the cobbles' heap). The probe's
  `paving:` checks still hold.

### 6.2 A laid road shows where it was laid (A463, 2026-12-12) — ↩️ UNDONE AT JOE'S WORD (A464)

> **↩️ Undone (A464).** Asked in plain words, Joe: paving *"cements"* the worn lines — *"that is the only part of the map that
> should be 'upgraded' to gravel or cobblestone"*; drawing every laid tile reads *"like a parking lot"*. So §6's drawing (inside
> the lanes only) is the rule, and a laid tile drawn as grass is the brush's fault for laying it off a line — the systems lane's,
> with an area tool of its own for squares later (*"separate tool"*; DESIGN §4 *Joe's ideas* 7). The code below was put back to
> A462's bytes; it stays in history (`7c3d5975`) for that tool. What follows is A463's account as written.


**What was seen** (D1169, in passing, on Joe's Willowdale): two gravel tiles at (2, −1)–(3, −1), joined to the gravel cross only
corner to corner, painted mostly as grass. **Reproduced** on a copy of his newest Willowdale autosave (Year 65, stepped to spring of
Year 66 so the grit shows): the two tiles grass but for a corner, and the cross's right-hand column (0, 1)–(0, 3) grass beside its
lane too. Every tile round them is packed (wear 130, class 2) — not a faded path.

**Why:** the gravel and cobbles are painted only *inside the painted path* (§6, *"at the width it wore to"*), and the painted path
is the network's lanes — the worn ground thinned to its centre lines (`TrailNetwork`, D581). In a wide worn place, a road laid two
tiles wide, or a stub off a line, a laid tile no lane passes over was masked out: the stone the village laid, and *What's here*
names (D1162), drawn as grass — against call 3's *"says exactly where the player paved to"*.

**The fix** (`valley_terrain.gdshader`, view only, no new data): the laid and staked tiles join the painted path. Their edge is a
contour of the road field's laid mask, read with smoothed weights between tile centres (`pave_laid_s`, round where a plain linear
read is a pointed diamond), set so a straight road a tile wide is the packed lane's width — `pave_laid_half`, handed over as
`TrailHalfWidth` (0.17); 0, the default, joins nothing. The path's edge is the nearer of the lane's and the laid road's, so
everything that follows the edge — the grit and the cobbles, the pen, the halo, the rim, the snow cleared, the strings and pegs of a
stretch being paved, the ageing's creep — follows it; where the laid road is the nearer, the ground reads packed. Read through
`pave_at`, so a tile laid off the lanes comes in at the paving's own fade (`PaveFadeTicks`). **What changes on the map:** only
laid tiles the lanes left out, and a road laid wider than a tile now reads that wide; a road a tile wide on its lane looks as before.
A stub joined corner to corner stays so — a short road with grass at the corner, as laid.

**Probe** (`paving:`): the shader declares `pave_laid_half`, and the layer holds the packed lane's half-width in it. Red-checked
2 of 2, each run alone, restored byte for byte: the shader without the join (its old text) → *"declares no pave_laid_half"*; the
width not handed over → *"joins the path at a half-width of 0"*. ⚠️ A `ShaderMaterial` keeps a value set on a uniform the shader no
longer declares, so the second guard alone did not see the first mutant. The contour itself is seen on renders only (nothing is
drawn headless, D340).

**Seen:** `D:\Projects\brushes\crowns-gravel\gravel_before_after.png` (his two tiles close, and the cross further out); spring,
winter and far out in `gravel_close\`, `gravel_after\`, `gravel_after_winter\`.

### 6.3 A made road — a staked or laid road reads apart from a worn path (A481, Joe's pick B)

Joe, on his Phase 6 walk (D1223): *"i dont like the way path painting/upgrading looks ... its not clear which paths have been painting and which ahvent been painted"*. **Read** on a copy of his Run A Elderwood (Year 51), one lane posed laid in gravel, one staked for gravel, two rows staked for cobbles: the gravel was the packed dirt's own lightness and its grain faded below 34 px a tile; the cobbles faded to a mauve-grey 0.21 darker than the dirt and a footpath wide; a stake's pale string was a pixel on pale dirt, its pegs the fence posts' size and colour. Two looks put to him (`D:\Projects\brushes\road-reads\roads_pick.png`): **A** stone colours, **B** the same and wider. ✅ **His pick: B.**

- **Wider** (`pave_widen`, the look's `PaveWidenTiles`, 0.07 tiles a side): a laid tile pushes the path's edge out before anything follows it, so the stone, the pen, the halo, the snow cleared and the ageing's creep follow the road's own edge. Read through `pave_at`, so the widening tapers over half a tile where a road ends and fades in with the laying.
- **Its edge** (`pave_road_pen`, `PaveRoadPen` (1.5, 0.95)): the pen on a laid road 1.5× a footpath's width close in, 1× far out (where the pen is already most of a road), strength 0.95, and seen at every zoom — a footpath's pen fades out far out.
- **Its stone:** `PaveGravel` (0.70, 0.715, 0.72) a cool grey grit, its grains kept 70 % seen however far out; `PaveCobble` (0.52, 0.535, 0.56), `PaveCobbleWarm` (0.60, 0.585, 0.565), `PaveCobbleFar` (0.47, 0.48, 0.50) — slate, not mauve.
- **Being paved:** the ground chalked `PaveStakedGround` (0.93, 0.90, 0.82) over the road's coming width; the string (`PaveString` 0.70, 0.22, 0.14) at that edge — over laid gravel being cobbled, the road's own — 0.95 close in, 0.65 far out; the pegs at least 2 px. A dashed ink outline was tried for B's stakes and dropped: it read as the house plots' fences.
- **Not changed:** a laid tile no lane passes is still drawn as grass (§6.2, A464) — the brush's to refuse (HANDOFF ⏸️ *paving follows the lines*).
- **Probe `paving:`:** the shader declares `pave_widen`, `pave_road_pen`, `pave_staked_ground_srgb`; the layer holds the look's width (at least 0.03); the gravel's red less blue at most a third of the packed dirt's, the cobbles far out 0.23 darker than it or more, the string 0.25 apart in tone or more. Red-checked 5 of 5 at once, each by its own text. The look itself is seen on renders only (D340): `D:\Projects\brushes\road-reads\roads_built.png`.

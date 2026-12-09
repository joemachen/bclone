# Spec: stones mined out and berry bushes cleared — fading, not vanishing (art lane)

> **Status: ✅ F1 BUILT ON `art` (A433, 2026-12-08, Joe: *"Yes, all four"* — F1 and his OK for the files in §3); mocked three ways at
> A432. ⭐ Merged into `main` at his *"Merge"* (A434, `92b359b2`), ⬆️ pushed at his *"Push main"* (A435).** Art lane, branch `art`. The
> piece `field-fade.md §5` left: *"A deposit mined out, and berries going when a wood is cleared … the stones and bushes pop.
> Fading them needs a second, departing mesh per chunk."* Asked by Joe through the coordinator, second of three (the road cards,
> this, Tobin's wagon). View only: no sim, data or test file changes; nothing saved or hashed; no golden moves.

## 0. The seam

- **The painted deposits** (A60, `painted-deposits.md`) and **the berry bushes** (A298, `bushes-and-animals.md`) are drawn from the
  scenery's 8 × 8-tile chunk meshes (`VillageMap.Meshes.cs`, D366), re-meshed when `TerrainGeneration` moves and the shadow copy
  of the terrain says a tile changed. A seam tile mined out turns to grass; a wood tile felled turns to grass, and the bush the
  wood drew on it (one tile in sixteen, by hash) goes with it. The chunk re-meshes without them: **gone in a frame.**
- **The ground under them already fades** (A300, `ground-fade.md`): over `GroundFadeTicks`, 2.25 ticks of game time, eased.
  So today the grey seam floor melts into grass under rocks that blink out on its first frame.
- **The place to catch it is already there:** `RefreshTheScenery`'s diff loop sees every changed tile, with what it was
  (`was`) and what it is now — the same hand-off the trees' motion takes (A197).

## 1. How the mocks were made

In the game, not drawn: a scratch copy of `art` (`D:\Projects\brushes\fades\game`, never committed) with one scratch file
(`VillageMap.MockFade.cs`) and three one-line hooks, the look chosen by a switch. On a copy of his Ashbourne
(`ashbourne-larch-heath-28`, autosave of 2026-12-08), the watercolour on, 1600 × 1000: the camera put on a seam by the village
(48 px a tile) and on a berry bush at a wood's edge (72 px a tile); the stone tiles turned to grass by the sim's own
`SetTerrain` — three tiles of the seam a couple of seconds apart, as a quarry works it — and the bush's wood tile felled the same
way; then filmed at 1× (`render.gd`, `run.sh`, `compose.py`).

Sheets and clips in `D:\Projects\brushes\fades\`: `fades_sheet.jpg` (stills a fifth of a game day apart), `fades_stone.gif` and
`fades_bush.gif` (the four side by side, at the game's own pace).

## 2. The three ways (and today)

| Way | Stones | Bush |
|---|---|---|
| today | gone the frame the tile changes; the ground fades under where they were | gone with its tree |
| **F1 — fade with the ground** ⭐ | the rocks thin out over the ground's own 2.25 ticks, the grey floor going to grass under them — one change, one fade | the bush thins out with its tree's fall |
| F2 — sink and fade | as F1, each rock shrinking toward its foot as it goes — reads as *taken away* | the bush shrinks into its shade as it goes |
| F3 — one at a time | the tile's two or three rocks go one after another over about a game day — reads as *carted off* | the berries go first, the leaves after |

- **For F1:** it is the fade the ground, the fields and the buildings already make (A300, A387, A388): one clock, one curve, so the
  rocks and the floor under them arrive at grass together. Cheapest: each departing tile's rocks are a small mesh built **once**,
  at the change, and drawn with a fading alpha — nothing rebuilt per frame (CLAUDE.md).
- **F2** is a touch more *alive*, and costs a transform per rock per frame (still no re-mesh). **F3** tells a story the sim does
  not: a seam tile is mined out in one tick, so rocks leaving one by one would be the view inventing a pace — and at a quarry's
  real speed the tiles overlap and it reads as flicker.

## 3. His call — ✅ answered (A433): F1, and the files below

- **Which way — F1 ⭐, F2 or F3.**
- **His OK for the view files outside the lane's table, by name** (all view only):
  - `VillageMap.Meshes.cs` — one call in `RefreshTheScenery`'s diff loop hands each changed tile on (what it was, what it is), as
    the trees' motion's does; and the list forgotten on a fresh map (a load snaps, as the ground's fade does);
  - `VillageMap.Watercolour.cs` — one line in `DrawThePaintedNodes`: the departing rocks drawn after the chunks, in the same
    season's atlas;
  - `VillageMap.cs` — one line after the berries' chunks: the departing bushes;
  - `VillageMap.PeopleProbe.cs` — one line: the probe's check rides on `ground fade:`'s return, as the others there do;
  - two new files: `VillageMap.SceneryFade.cs` (the fade) and `VillageMap.SceneryFadeProbe.cs` (its probe line, `scenery fade:`).

## 4. What stays as it is

- **The inked look** (the watercolour off: `Lumps` and the crowns' discs) keeps its cut — no one plays that way (`field-fade.md
  §5` left trees off for the same reason).
- **A face being worked** draws one rock fewer (A60) the moment a quarry takes it; that step is the quarry's mark, not a departure.
- **A tile that comes back** mid-fade (a sapling where a bush was) is drawn new at once; the old one finishes fading over it.

## 5. Built (A433)

- **`VillageMap.SceneryFade.cs`.** `RefreshTheScenery`'s diff hands each changed tile to `NoteTheDeparture` (what it was, what it is,
  the berries' radius), before the faces are re-read, so a worked face leaves as a worked face. A seam kind with a band turning to one
  without (`_paintedNodes` on) lays the tile's rocks into a small `ArrayMesh` with the chunk's own painter, `PaintedNodes`; a wood
  tile felled where the woods' hash puts a bush lays it with `BerryPatch`. **Built once, at the change**; each frame draws it with
  `SceneryShownAfter` — `1 − GroundFadeAfter`, the ground's own eased 2.25 ticks on `_world.Tick + _alpha` — as its alpha: the rocks
  over the chunks with the season's atlas (and the next one over it at the turn's share), the bushes over the berries' chunks.
- **Meshes kept, never freed.** A mesh handed to the canvas must outlive the frame that drew it, so a finished departure's mesh goes
  to a free stack and the next departure reuses it. A fresh map (a load, a founding) forgets every departure, as the ground's fade snaps.
- **Kept only where it can be drawn:** with a window, or the probe's switch — a headless run keeps nothing, as the trees' motion.
- **The probe's `scenery fade:` line** (`VillageMap.SceneryFadeProbe.cs`, after `ground fade:`): the curve (whole, half at half, gone
  at 2.25); a seam mined out keeps one departure of the chunk's own vertices (12) and a felled bush one (432); a wood with no bush,
  the inked look's rocks and a headless run keep none; a tile come back leaves the old fading; let go at the end and not before, its
  mesh reused (none made); a fresh map snaps.

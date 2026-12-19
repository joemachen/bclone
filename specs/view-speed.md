# The map's speed — the season's turn and the frame rate

> **Status: ✅ built (D1313) and merged into `main` (D1315, `0e7a3493`); not played.** Joe, 2026-12-18: *"day 1 of a new season always
> hangs for a second ... any way we can review that and eliminate it?"* and *"in general them FPS is pretty bad - what can we do to
> improve"*. The sim's own speed is `sim-speed.md`.
> **The rule here:** the same picture. Nothing was drawn less, later or coarser to win a millisecond; §4 has the pixels compared.

## 1. How it was measured

- His save (`oak-ash-50`, Elderwood, Year 74) copied, in a window at 2560×1377 on the second screen, his zoom, 10×, 90 seconds a run:
  640 ticks, five season turns, one of them the year's. The game as `run.bat` runs it (the Debug build).
- First whole, then with a timer in every method of the view and, for the turns, the sim.
- ⚠️ The window's frames come in steps of the screen's refresh (165 Hz), so a part of *"other"* is waiting for it, not work.

## 2. What it found

**An ordinary frame (30 ms):** the map's draw about 24, the panels' words 4.4, the rest the engine and the wait for the screen. Parts with the
timers on, so a little high:

| Part of the draw | ms | Why |
|---|---:|---|
| markets, stalls, the trading post and the barn; parked carts and heaps | ~9 | each of the first is a workplace and a store in one place; the two threw each other out of the one roof slot, so every one was laid again, up to four deep, every frame; each cart and heap asked every building in the village what stands on its tile |
| animals and birds | 8.5 | one canvas command, and often one GPU buffer, a stroke; a duck is nine |
| the dashed housing edge | 2 | 2,743 dashes cut and sent one at a time |

**A season's turn (619 ms on average, 752 the worst):**

| Part | ms | Why |
|---|---:|---|
| the ground's picture | ~680 in three turns of five | fields going from sown to ripe to bare were repainted 25 tiles round each, though they are painted as grass: the same bytes |
| dry banks | ~172 | every point of every shore asked every building |
| the homes' yards | not timed apart | one family's fence laid all 39 homes again |
| the ground's colour | in the first row | painted each time, though nothing has sampled it since A489 |
| the title's picture, the year's turn only | ~400 | taken in the same frame as the turn, so it made every path, fence and shore a second time |
| the sim's step | 52–83 | every route priced again for the new season |

## 3. The changes

| # | What | Where | How it stays the same |
|---|---|---|---|
| 3.1 | A building its store draws takes no roof slot | `CachedRoof` | the workplace's look has no pieces. ⚠️ One visible effect: §4 |
| 3.2 | The bake compares ground **as it is painted** | `ValleyTexture.AsPainted` | worked ground is grass to every line of the bake. Each changed tile is painted once, across the cores |
| 3.3 | The bake's colour painted when asked for | `ValleyTexture.Texture` | the probe holds it to the colour painted at once; the map no longer binds `valley_colour` |
| 3.4 | The shore asks only the buildings near each point | `UnderADryBuildingNear` | the probe holds it to the old question, point by point round every building (its village has none on the shore) |
| 3.5 | A home's yard laid again when **its own** plot moves | `_plotVersions` | it was every edit to any zone |
| 3.6 | Kept pictures keyed on `SettledStandingGeneration` | dry banks, bridges, fire, the traces | the site chooser's trial houses moved the other counter and nothing on the ground |
| 3.7 | What is drawn over a tile is kept | `WhatIsDrawnOver` | dropped when anything stands, moves or goes. ⚠️ A family moving into a standing house raises nothing, so a holder with no house is looked up again |
| 3.8 | **The pen**: an animal's strokes gathered into one array | `VillageMap.Pen.cs` | Godot's own stroke geometry, measured: 260 random strokes, fills, circles and arcs, worst pixel 1 of 255 |
| 3.9 | The borders cut once for a trace and a zoom, as meshes | `TheZoneOutlinesCut` | a pan moves them and the night colours them |
| 3.10 | The paths' field and the mixes laid on every core | `PathField`, `LerpPathField` | bands of rows, each in the old order: the same bytes |
| 3.11 | The panels' words read when the village steps, for 20 frames after a click, key or drag, otherwise every fourth frame | `Main.TheWordsAreDue` | at 10× four frames in five step nothing |
| 3.12 | The title's picture waits for the map to draw the moment | `TitleSnapshot` | at most 30 frames; it also borrows the homes' and the shore's work |
| 3.13 | The route search's four ways written out | `TerrainCostField.Refill` | held to a plain search on five valleys of water, fences and uneven prices |

⛔ None of it is hashed, and no golden moved.

## 4. After

| 90 s at 10×, his Year 74 | Before | After |
|---|---:|---:|
| frames a second | 27.4 | 93.4 |
| a frame with no tick, median | 29.7 ms | 8.1 ms |
| a frame with a tick, median | 40.0 ms | 22.4 ms |
| the first frame of a day, worst in a hundred | 303 ms | 92 ms |
| a season's turn, average | 619 ms | 154 ms |
| a season's turn, worst (the year's) | 752 ms | 215 ms |

**Taken again on a quiet machine** (2026-12-19; GPU at 0–4 % and processor at 4 % before each pair, no game running; before and after back to
back, twice, 2560×1440): 26.3 and 27.8 → **86.8 and 85.6** a second; a season's turn 647 and 625 → **144 and 158 ms** on average, the worst
835 → 294. The load was not noted beside the table above.

**The optimised build (Godot's `ExportRelease` C#, in the same engine), same runs:** 26.9 a second before and **101.2** after; its season turns are no
shorter (1,049 and 179 ms on average). ⚠️ It is not an exported game — no export templates are installed — so the engine is the
same one. `run.bat` is unchanged: switching it is Joe's call, and it is worth about 8 %.

**The pixels:** ten moments (two season turns, the year's turn and the ticks round them) at four zooms, the old build against the new.
- As built, the only things that differ are the markets, stalls, trading post and barn, and, for four ticks after any fence or zone
  moves, the homes. The old build drew them over themselves: 3.1's slot and 3.5's counter both set off A388's crossfade, which lays
  the old look over the new. **A market's outline and shadow were a little too dark, and an empty house flickered darker when
  another family's fence moved. They now look like every other building.**
- With that crossfade switched off in both, **all 40 pictures match but for the fps counter.**

## 5. Left, measured

- **The turn's step, 41–70 ms:** about a hundred route fields priced again at once, and the doors. Spreading it over the season's first day would
  change who walks where, and so the sim's answers; not done.
- **The turn's draw, 52–97 ms:** the traces, the paths' field, the dry banks and the borders, 8 to 19 ms each, only when something moved.
- **The year's turn:** the title's picture, about 90 ms.
- `valley_terrain.gdshader` still declares `valley_colour`, which nothing sets or reads: the art lane's file.

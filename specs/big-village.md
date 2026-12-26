# Spec: The big village, a stress test

> Status: **🔨 the posed village and the measuring run are built, on `slice/big-village`, not merged; no timed run has been taken yet** (D1399)
> Owner: Joe + Claude Code. Measure only: nothing found by it is fixed in the slice that finds it.

## 1. The question

Joe wants to know what the whole frame costs in a village of about 300 people: dense homes and workplaces, a heavy path
network, big painted areas, full stores. Every measurement so far (`sim-speed.md`, `view-speed.md`) was taken on his own
villages, and the largest of those is 137 people. This asks what happens past them, what grows faster than the population,
and what a frame is allowed to cost.

Serves Non-Negotiable 2 (a calm pace is not a stuttering one) and 5 (generations are the core loop, so an old village has to
run as well as a young one).

## 2. The villages

**Sizes:** 50, 100, 150, 200 and 300 living people. **Ages:** *young* is Year 20 at every size. *Old* is Year 200, or the
oldest year the village honestly reaches, at one size, against a young one of the same headcount.

**Posed, not grown.** `tools/harness/ZzBigVillage.cs` founds an ordinary valley from a fixed new-game seed, teaches the village
what a village of that size has learned, raises its buildings through the game's own doors (`Mark`, then `Complete`), paints
the ground, houses the families where the game's own chooser puts them, and fills the stores to their limits. Then it
**runs the sim** to the year asked for, so the worn paths, the graves, the skills, the family trees and the log are real ones.
A steward does each season what a player would, so an unattended village does not fail (that would measure the harness's play and
not the game): food and fuel are topped up, more home land is painted when the families ask for it, the busiest paths are laid with
gravel, and the library, the graveyards and the chapel go up once they are learned. The village is founded at about half its size
(a quarter, for 50) and grows by its own births; families come in for whatever is still short in the last two years. So a size is a target: the
trial poses came out at 65, 109, 159, 207 and 305.

The shape (people a home, workplaces and stores for each hundred people, the mix of ages) is the one counted in Joe's own
saves. The buildings a real village has one of stay at one or two; homes, wells, stores, farms and shops grow with the people. The number
set to each trade is Larkspur's, scaled.

**What is painted.** Home land and work ground grow with the people (1,703 and 813 tiles at 300, against 344–834 and 222–535 in Joe's seven
villages of 48 to 137). Harvest paint does not stand: seven of his eight saves hold none and the eighth 49 tiles, because it is worked off. So a large
harvest area is measured as it is painted, in the painting condition, and not left lying in the pose.

**Checked against real ones.** Copies of Joe's saves near 50, 75, 110 and 137 people go through the same timings, and the gap
between a posed village and a real one of its size is reported beside the result. If the gap is large, the posed numbers are
a shape and not a forecast, and the report says so.

## 3. The conditions

Not every combination. At each size: an **ordinary baseline**, then **one change at a time**, then **the worst together**.

| | Baseline | The one change |
|---|---|---|
| Zoom | the whole valley's middle distance | farthest out; closest in |
| Speed | 1x | 10x, the player's top speed; 20x, the developer bar's, reported apart |
| Season | summer | winter, with snow lying |
| Panels | collapsed | the log and the main panels open |
| Painting | none | a large area being painted, a stroke each frame |

*Worst together:* whichever zoom was dearer, 10x, winter, panels open, painting.

**Hitches are counted apart from ordinary frames:** a season's turn, a year's turn, an autosave, a house being sited, a big
window opening. An ordinary frame is one with none of those in it.

**The build:** the Debug C# build `run.bat` runs, because that is what is played. The optimised build is measured at the
largest size only.

**The wait for the screen is not work.** Timed runs turn vsync off (`KITH_FRAME_SAMPLE_VSYNC=0`), so a frame is as long as its work.

## 4. What is recorded

- **The frame:** median, 95th, 99th and worst, and how many ran over 33 ms; split into the sim step, the panels' refresh, the map's
  draw, and the rest (the engine and the GPU). The engine's own CPU and GPU render times and its draw calls are beside it.
- **The tick:** the same four numbers without a window, by system, and the slowest tick with its date.
- **Counted work:** bytes allocated a tick. A count does not depend on the machine's speed, so it can be asked before a merge.
- **Memory:** the managed heap, the process's working set and the video memory.
- **Save and load:** the time and the file's size.

## 5. How a run is kept repeatable

- One seed text, one build order, no wall clock and no draw outside the sim's own: **the same pose gives the same state hash twice**,
  and the harness prints it. A result quotes the hash of the village it was taken on.
- A timed run opens a **save file by path**, so every condition starts from the same tick.
- Warm-up is not counted: the first eight seconds of a window that opened a save, the first season of a headless run, and the whole of a first
  village that run times once and throws away (a process that has just started is still compiling the sim).
- An alert slows the game and a gift stops it, and nobody is there to answer. The sample puts each down, counts its frame as a hitch, and holds
  the speed asked for.
- The baseline and the worst together are each run twice at every size, the single changes once, the headless timings three times. The report gives
  the spread and not the best, and a change smaller than the baseline's own spread is called no difference.
- **Nothing is written** to the player's saves or settings: a sample reads and writes neither (`NothingIsWritten`), the save it opens
  is a copy, and a timed run is given a private `APPDATA`. The one folder a sample saves to is the one it is given, and one inside anybody's Godot
  data is refused.
- The pictures are imported before a run (`--import`), or the game draws without some of its painted windows and is timed that way.
- The PC is quiet: no other session building, no game open. A number taken otherwise is thrown away.

## 6. How to run it

```bash
bash tools/harness/big_village.sh pose  <out-folder> 50 100 150 200 300   # headless: pose, run to Year 20, a summer and a winter save each
bash tools/harness/big_village.sh time  <out-folder>                      # headless: tick, allocation, save and load for every save there
bash tools/harness/big_village.sh frame <a-save> <out.csv> [NAME=value …] # needs a window: one frame sample
```

`YEAR=200` poses an older village; `TICKS=` is how long `time` runs (960, two years); `CONFIG=Debug` times the build `run.bat` plays, where
Release is the default. `frame` needs `GODOT` and `APPDATA_COPY` (a private folder) set, plays the view as it was last built, and takes `SCREEN=none`
for a trial without a window, whose numbers mean nothing.

The frame sample's settings, all optional, all read only when `KITH_FRAME_SAMPLE` is set:

| Setting | Means |
|---|---|
| `KITH_FRAME_SAMPLE` | seconds to sample for |
| `KITH_FRAME_SAMPLE_SPEED` | the speed, 1 if unset |
| `KITH_FRAME_SAMPLE_SAVE` | the save to open, by path; the config's own valley if unset |
| `KITH_FRAME_SAMPLE_ZOOM` | `out`, `in`, or pixels a tile |
| `KITH_FRAME_SAMPLE_PANELS` | `open` or `closed` |
| `KITH_FRAME_SAMPLE_PAINT` | `1` paints a large area through the brush's own door, a stroke a frame |
| `KITH_FRAME_SAMPLE_WINDOWS` | `1` opens the chronicle, the records, a person's page, the tree and the region, one a second from ten seconds in |
| `KITH_FRAME_SAMPLE_AUTOSAVE` | a scratch folder for real autosaves; unset, a sample never saves |
| `KITH_FRAME_SAMPLE_VSYNC` | `0` turns the wait for the screen off |
| `KITH_FRAME_SAMPLE_OUT` | a CSV with one row a frame |

The season is the save's: the poser writes a summer one and a winter one.

## 7. What it cannot say

It is one PC, and a fast one (i7-12700KF, RTX 3070). A time taken here is not a time on a modest PC, and scaling it by a benchmark
score would be a guess. What carries over is the counted work, how each cost grows with the village, and whether the CPU or the GPU
is the one waiting. A modest PC's own number needs the same sample run on one.

## 8. Tests

- The probe's `frames:` line asks the percentiles and the split of hitches from ordinary frames of a posed run of frames.
- The probe's `sample:` line asks that a village with no sample running reads none of its settings and keeps no frames, and that a sample is
  refused a folder in anybody's game data.
- No golden moves: nothing here is in `src/Kith.Sim`.

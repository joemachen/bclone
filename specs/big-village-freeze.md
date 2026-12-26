# The freeze in a very big village

> Status: **✅ built, checked and merged into `main` at Joe's *"Merge it"* and pushed at his *"Yes, push"*, 2026-12-26** (D1402). The report that found it: `big-village-report.md` §2 (D1400).
> Joe, 2026-12-26, *"yes to all"* (D1401): the freeze first, and 300 people *"never freezes"*.
> Owner: Joe + Claude Code. View only: nothing here touches the sim, so no golden can move.

## 1. The goal

A village never stops for seconds at a time, however big it is or however fast it is played. The picture on screen stays as it was. Serves Non-Negotiable 2.

## 2. The cause

**What is freed twice is the graphics engine's own record of a villager's painted picture.**

- Every look a villager wears (their trade, their pose, their load, their coat, each beat of a stroke) is painted once and kept as a picture of its own (A93, D1192). One not used for
  600 frames was dropped, for .NET to clear up whenever it next did.
- Godot's 2D renderer makes a small record for each picture it draws and has room for 4,096 unless told otherwise (`rendering/2d/batching/uniform_set_cache_size`). For one more it frees the record used
  longest ago. For a `CanvasTexture`, which is what a figure is, the picture keeps its own list of its records, and **nothing takes a freed one off that list**. So when
  the picture is freed, the record is freed again. Read in Godot 4.7.1's source: `RendererCanvasRenderRD::_before_evict` and `_canvas_texture_invalidation_callback`.
- Each second freeing writes an error with the whole C# call list, about 35 ms. At 20× a village of 159 kept 5,212 pictures. One clean-up then freed hundreds or thousands.
- That is why it takes a big village **and** speed: it needs more than about 4,096 pictures at once. **Willowdale (137 people) can just reach it at 20×:** of eight timed runs of the old game on a copy of it, one
  stopped for 1.1 s, with 29 errors, and seven were clean. The report had called it clean; it was close.

**It is not the meshes** `VillageMap.LetGo` holds, which the report suspected. **Nor the call the log named:** it was a different one in every run, whichever was drawing when the clean-up came.

### How it was proven

The 159-person pose at 20×, in scratch copies of the game, one run at a time. To not depend on the PC's speed, each dropped its figures once 4,800 were kept.

| Run | Figures dropped | Errors | Who the errors' call lists name |
|---|---:|---:|---|
| As it was | 3,497 | 268, one stall of 10.0 s | whatever was drawing |
| Freed by one named method, with no clean-up | 3,433 | 201, 7.6 s | that method, all 201, all among the first 1,000 (the oldest) |
| Freed as they were dropped | 3,231 | 188, 6.6 s | the drop, all 188 |
| As it was, but the engine given room for 32,768 | 3,444 | **0** | |

The third row says that freeing them promptly is not enough by itself: by then the oldest have lost their record already.

## 3. The fix

`VillageMap.PeopleKept.cs`.

1. **At most 3,072 figures are kept.** One too many, and the 256 out of use longest go. Nobody drawn in the last draw goes. A look worn again is painted again, off the main thread, and the person keeps the look they had meanwhile (D1192).
2. **A figure let go is freed by hand** at the next draw, not in the same one (A261's trap: the canvas may still be showing it).
3. **Only the map that painted a figure frees it.** The title's picture and the alert's borrow the live map's; one that has drawn a figure since holds the freeing back a draw, and a freed one is no longer handed out.
4. **A map that leaves frees its own:** another save opened, the title, a still picture done with.
5. **The engine's room is 8,192** (`project.godot`), so every picture file in the game (1,119) and every portrait kept (592) fit beside the people with room to spare.

**The first is the one that matters.** The fixed game with only the limit taken out, on the engine's 4,096, still froze: 8.1 s, 394 errors.

**Why 3,072:** 306 people at 10× wear up to about 2,200 looks in 60 frames. Sixty seconds each, the engine's room at 4,096:

| Most kept | An ordinary frame, middle | People a frame in an old look while theirs is painted (range over the run) |
|---|---:|---:|
| 2,048 | 108 ms | 22–87 |
| 3,072 | 97 ms | 16–70 |
| no limit | 98 ms | 11–68, and it freezes later |

Refused: more room for the engine and no limit (the pictures would go on piling up, and a bigger village would meet the same wall later); hiding the error or its call list.

**Found on the way:** Tobin's figure was dated by frames *drawn* and everybody else's by frames *run*. After a while minimised he would have looked long unseen, and freed by hand he could have gone while on screen. One clock now.

## 4. The runs that froze, again

The game as it ships, windowed on the second screen, each run with its own copy of the player's folder.

| Village | Before | Now | Now, the longest frame | Now, an ordinary frame, middle / 95th |
|---|---|---|---:|---:|
| 159 people, 20×, 70 s | 723 errors (some as it closed), one stall of 17.8 s | **0 errors** | 230 ms | 38 / 70 ms |
| the same, again | | **0** | 246 ms | 40 / 73 ms |
| the same, again | | **0** | 236 ms | 41 / 73 ms |
| 159 again, with the painted yards of `7d2943ee` taken in | | **0** | 624 ms, of which 570 a step of the sim, a build running beside it | not timed |
| 306 people, 10×, 250 s | froze in every long run, up to 86 s (D1400) | **0** | 626 ms, at a season's turn | 84 / 147 ms |

.NET did 127 to 129 full clean-ups in each of the first three and 477 in the last, where one was enough to freeze it before. The engine's log held no error of any kind, on closing too.

**Willowdale (137 people) is no slower.** Old and new taken in turn on a quiet PC, an ordinary frame's middle time, averaged over the runs:

| Speed | Old | New | |
|---|---:|---:|---|
| 20×, six runs each | 15.5 ms | 15.6 ms | no error in either |
| 1×, four runs each | 10.95 ms | 10.92 ms | a second copy of the new game, in another folder: 11.19 ms |

⚠️ An earlier six pairs at 1× read 11.4 and 11.7 ms. Two copies of the very same code differ by as much, so a difference under about 0.3 ms cannot be told from none.
Two more pairs were thrown out: another session's test suite was running under them.

## 5. Tests

- The probe's `people kept:` line: the limit is at most half the room the engine itself reports; the longest unused go first and nobody on screen; freed at the next draw and not before; a borrowed
  figure is never freed by its borrower; a leaving map frees its own. 13 mutants, each red, and the untouched copy green.
- ⚠️ Nothing is drawn headless, so the engine's error cannot appear in the probe: it takes a window. After a change to how pictures are kept, run §4's first row and count `Attempted to free invalid ID` in
  `godot.log`. It should be 0, on closing too.
- ⚠️ **The same trap waits for any `CanvasTexture` made over and over.** One made once and kept is safe. Plain `ImageTexture`s (the portraits, the shields) keep no such list.

## 6. Definition of done

The runs that froze are clean, Willowdale is no slower, the four checks pass, and Joe has the summary.

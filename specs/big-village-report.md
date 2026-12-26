# The big village: what the timed runs found

> 2026-12-26, overnight, on `slice/big-village` (D1400). How it was measured: `big-village.md`. **Measure only: nothing here was fixed in that slice. The freeze has been since: `big-village-freeze.md` (D1402); and the labour plan made for every empty workplace: `labour-plan-once.md` (D1403).**
> **Joe's answer, 2026-12-26, *"yes to all"* (D1401):** fix the freeze first, then the empty workplaces; 150 smooth, 200 comfortable, 300 never freezes; merge this. The fixes get their own branches.

## 1. The short version

**One fault matters more than any speed: a very big village, played fast, can freeze for 6 to 86 seconds.** The game is not dead, it comes back.
It happened at 159 people at 20x (three runs of three) and at 306 people at 10x (every long run). Your largest real village, Willowdale, did not: 15 minutes at 10x (14 village years) and 100 seconds at 20x, clean.

**Where it stops feeling smooth, at 1x:** 160 people still plays at about 60 frames a second. My village of 207 plays at 17, and so does nearly the 306
one (19). But headcount is not what makes the cliff. **It is workplaces standing empty that the village wants staffed.** Each one makes the game
re-plan the whole village's labour, every frame, just to choose the badge over its roof. Your Elderwood has 75 people and 8 such workplaces, and runs at
46 where your Willowdale, with 139 people and none, runs at 85.

| People (all posed) | Empty, wanted workplaces | 1x | 10x | Everything at once* | Same, 1x, labour re-planned once a tick (a trial) |
|---|---|---|---|---|---|
| 65 | 2 | 118 fps | 100 | 38 | not tried |
| 109 | 1 | 86 | 66 | 31 | not tried |
| 159 | 1 | 62 | 41 | 20 | 64 |
| 207 | 15 | **17** | 10 | 8 | **44** |
| 306 | 8 | **19** | 11 | 8 | **34** |

*Farthest out, 10x, winter, panels open, painting. Your real villages at 1x: Millbrook (48 people) 111, Elderwood (75) 46, Ashbourne (106) 79,
Larkspur (111) 88, Willowdale (139) 85. So a posed village runs about like a real one of its size, unless it has empty workplaces.

**The top three costs**
1. **Re-planning labour for the badges**, every frame. Done once a tick instead, in a scratch copy: 207 people went from 17 to 44 fps, 306 from 19 to 34, Elderwood from 47 to 88. Willowdale, which has none, did not change (87 and 86). ✅ **Fixed since (D1403, `labour-plan-once.md` §8).**
2. **Yard fences**, sent to the screen one stroke at a time every frame. With them also left out at 306 people: 34 to 59 fps.
3. **The winter cold check**, in the sim. For each person out of doors it searches every building in the village, so it grows with people *times* buildings. It is 45% of the tick at 306 people.

**What grows faster than the population** (65 to 306 people, 4.7 times as many): the time a tick takes, 12 times; the memory a tick churns through, 15 times.
Save files (3.3 times), opening a save (3 times, under a tenth of a second) and memory held do not.

**Suggested budget:** on this PC, at 1x, an ordinary frame of **11 ms**, nineteen in twenty under **16 ms**, for a village of 150. That leaves a PC three times slower at 30 frames
a second. A village of 109 meets it now (10.5 and 15); one of 159 does not (14.9 and 20).

**Before every merge:** compare the memory churned per tick on two posed villages. It repeats to about a thousandth of a percent whatever else the PC is doing. It cannot see costs 1 and 2 (§6).

**What this PC cannot tell us:** the real frame rate on anybody's modest PC, and anything about graphics built into a processor (§7).

## 2. The freeze

- **What happens.** The graphics engine is asked to free thousands of things it says it no longer has, and writes an error for each, with the full list of what the game was doing. Each takes about 35 ms, and
  the game waits for all of them. Three stalls' worth of errors divided by time gave 35.3, 35.3 and 35.2 ms each; a fourth 26, a fifth (the optimised build) 35.
- **When.** 13 stalls in 6 runs, 6 to 86 seconds, each in a frame where .NET did a full memory clean-up. Most clean-ups are harmless: the runs in the `run.bat` build held about 4,800 frames with one, and 7 of those stalled.
- **Not the build.** The optimised build froze as well: four times in one 250-second run, the longest 70 s.
- ✅ **Found since, and fixed (D1402, `big-village-freeze.md`): it is the villagers' painted pictures, not the shapes suspected below. And Willowdale can reach it at 20×: one of eight runs of the unfixed game stopped for 1.1 s.**
- **What I had not found: which things are freed twice.** The suspicion, no more, is shapes the map remakes as the village changes and leaves for .NET to clear up. The engine's log names the drawing call that was waiting, not the culprit.
- **Has it reached you?** Asked since, Joe said *"i dont think so?"* (2026-12-26): his recollection, not a firm no. The logs cannot say. The engine keeps only its last five logs, and the five on this PC that night were all headless probe runs, not your play. (An earlier version of this line called them yours.) It would look like the game hanging, then carrying on.

## 3. The map's drawing

The trial switched one suspect off at a time in a scratch copy of the game, in the build `run.bat` plays. The untouched runs came out as the night's originals had, so the comparison holds. It says **the most a fix could save**, not what one will.

| Village | As it is | Labour planned once a tick | and no fences | and no parked carts |
|---|---|---|---|---|
| 207 people | 17 fps (57 ms) | 44 (21 ms) | | |
| 306 people | 19 (48 ms) | 34 (26 ms) | 59 (15 ms) | 60 (15 ms) |
| Elderwood, 75, real | 47 (20 ms) | 88 (10 ms) | | |
| Willowdale, 139, real | 87 (10 ms) | 86 (10 ms) | | |

- **Where.** `SimWorld.IdleReasonOf` calls `LabourQuota.For` for a workplace with nobody in it, from `VillageMap.DrawTheBadges` and again from `YardStateOf`. The stopwatch counted about 23 plans a drawn frame at 207 people, 10 at 306, 10 in Elderwood and 1 at 109.
  It breaks the project's own rule that nothing derivable is rebuilt per frame. The fences are `VillageMap.DrawTheWattle`.
- **Zoom** hardly matters: closest in is cheaper (28 fps at 306), farthest out about the same. **Winter** and **open panels** are no dearer in ordinary frames.
- **Painting** a big area costs every size: 65 people falls from 118 to 43 fps, 306 from 19 to 10. The zones are traced again at each stroke.
- **The optimised build**, at 1x: 306 people 34 fps (from 19), 207 36 to 38 (from 17), Elderwood 86 (from 46), Willowdale 102 (from 85). `run.bat` plays the other one. At 306 with everything at once: 15 (from 8).

## 4. The tick, and the hitches

| People | Middle tick | 95th | 99th | Average | Churned a tick | Average, optimised |
|---|---|---|---|---|---|---|
| 65 | 0.9 ms | 3.9 | 13 | 1.7 | 0.5 MB | 0.4 ms |
| 109 | 2.5 | 9.4 | 16 | 4.2 | 1.5 | 1.0 |
| 159 | 3.7 | 17 | 29 | 6.7 | 2.4 | 1.6 |
| 207 | 5.3 | 32 | 65 | 11.9 | 4.8 | 2.7 |
| 306 | 8.6 | 57 | 105 | 20.7 | 8.2 | 4.8 |

- Three passes agreed within 3%, and every pass and both builds ended in the same village.
- At 306, the hearth's cold check averages 9.4 ms a tick, all of it in winter; what people decide and carry 9.1; labour 1.3. The check is `HearthSystem.ChillTheUnsheltered` asking `SimWorld.ShelterAt`.
- Real villages have worse slow ticks than posed ones: Willowdale's slowest was about 250 ms, a house being sited on the first day of spring.
- **Hitches in the window, worst seen:** a season's turn 592 ms at 306 people, 425 at 207, 213 at 159, 262 in Willowdale. A year's turn 370, or 467 with a house sited. An autosave 129 to 326. The records 358, a person's page 362, the chronicle 233.
- **Not explained:** a tick that takes 4 to 41 ms in every other run took 480 to 750 ms in one, four times over, never the same tick twice.
- **Memory:** 1.0 GB in use at 109 people, 1.1 GB at 306; video memory 0.8 and 1.2 GB.

## 5. Age, and whether 300 is the right number

**Age: mostly not answered.** The posed village at Year 200 ran at 20 fps against 86 at Year 20, but that is my pose's doing: 307 of its dead are unburied, and the game draws the 142 lying out of doors. The worst of the five saves of yours I copied has 6.
With the bodies left out it ran at 55, so age does seem to cost something, and I would not put a number on it. Its tick is half as dear again as the young one's (6.4 ms against 4.2) and its save file three times the size.

**Can a village reach 300?** The map can hold it: 112 homes and 86 workplaces fitted. But I had to feed it. Left to its own work, a village meant for 100 peaked near 128 and one meant for 200 near 163, then both shrank as births
dried up. Without new home land one stopped at 81. That is one valley each, so a first look. Your largest is 139.

**My suggestion:** make **150 smooth** (the budget), **200 comfortable**, and at **300 ask only that it never freezes**. 300 is a good stress test, but no village has got there by itself.

## 6. What to run before every merge

`big_village.sh pose` then `time`, at 100 and 300 people, comparing **memory churned a tick** with `main`'s: a rise over 5% needs a reason. It needs no window and no quiet PC, and takes a few minutes. Two honest limits: a slice that changes how villagers behave also changes the
villages, so it will move for good reasons; and **it cannot see the map**, where the two largest costs are. Catching those would take a count of labour plans and of draw calls per frame in the probe, which is a small change to the game and so not made here.
Frame times stay an occasional check, on a quiet PC.

## 7. A modest PC

- **Processor, measured:** held to this PC's four slower cores, frames took twice as long (306 people 19 to 10 fps, 109 people 85 to 42) and ticks 1.7 times.
- **The budget's "three times" is that measured two, times an assumed one and a half** for slower memory and less cache.
- **Graphics card:** 1920×1080 ran no faster than 2560×1440, so on this PC the processor is the limit. At 306 people the card ran at about a sixth of its speed, having so little to do, so its times read long. Allowing for that, I *estimate* 2 to 3 ms a frame at full speed.
- **Unknown until the same sample runs on one:** the frame rate on any real modest PC, graphics built into a processor, other makers' drivers, a laptop warming up, 8 GB of memory, a slow disk.

## 8. How far to trust this

- The PC: i7-12700KF, 32 GB, RTX 3070 (driver 621.47), Windows on its Balanced plan, one screen at 2560×1440, the wait for the screen turned off. Photoshop open and idle, nothing else running.
- About 100 window runs of 22 to 250 seconds and four headless passes. Repeated baselines agreed within 3%.
- One pose a size, so the exact figures for 207 and 306 depend on what I built, above all on how many workplaces stood empty.
- `SIZE=` in the runner does nothing at present: the game goes full screen as it starts. The 1080p runs resized the window from outside and the size was checked.
- One batch was thrown out as a trial: its switches had not compiled, so it had timed the optimised build unchanged. Its numbers are used only as that.

# Spec: the band's wave — nomads waiting to be greeted, mocked

> **Status: ⭐ MERGED INTO `main` AT HIS WORD (A426, *"Played it now, merge"*, `f22b7f6a`); not pushed.** *(Read the line below as it stood until A426.)* **✅ BUILT ON `art` (A425, 2026-12-07) — JOE'S PICK W1, AND HIS OK FOR THE FOUR VIEW FILES (*"W1, files OK"*, typed in the art session, to *"Build W1 (one arm, waved slowly) and OK the four view files?"*). ⏸️ HIS PLAY, THEN THE MERGE AT HIS WORD.** *(Read "✍️ MOCKED (A424) — ⏸️ JOE'S PICK BY EYE (§3). NOTHING BUILT." until A425.)* Asked by the coordinator from Joe's
> note of 2026-12-06 (*"i want them to walk to the center and wave at the camera or something until the player acknowledges
> their arrival"*). The systems half is built and in `main` (D1101, `nomads.md §4.3c`): the band walks in at its own pace and
> stands in a row at the camp, facing us, until he greets them. Today they stand in the talking pose, one palm raised, as a
> stand-in. This spec is the picture that replaces it.

## 0. The seam it fills (`nomads.md §4.3c`)

The waiting band is `SimWorld.BandWaiting`; each of them is one of the band's figures (`VillageMap.BandFigures`), standing,
idle, facing us, drawn with `FigureHold.Talk`. The wave is a new hold, **`FigureHold.Wave`**, painted by `PersonPainter`, used
for the band's figures while they wait, and nobody else. It is view only: nothing in the sim changes, nothing is saved or
hashed, no golden moves.

## 1. How the mocks were made

In the game itself, not drawn: a scratch copy of `art` (`D:\Projects\brushes\nomad-wave\game`, never committed) with
`FigureHold.Wave` painted three ways behind a switch (`patch_game.py`), on a copy of his `notes-1206-nomads` (Fernhollow,
Year 38, a band of 8 setting out up the valley). The game ran at 10× until all eight stood in their row at the founding site,
then at 1×, the watercolour on, 1600 × 1000, filmed at a fixed 30 frames a second, so the clips play at his own 1× pace.
Two zooms: the closest (a person about 35 px tall) and four steps out (about 20 px — a usual play distance).

Clips and stills in `D:\Projects\brushes\nomad-wave\`: `wave_close.gif` / `.mp4`, `wave_play_distance.gif` / `.mp4`,
`wave_close_still.jpg`. Each shows the four side by side: today's stand-in, W1, W2, W3.

## 2. The three waves

Every wave keeps the game's rule that nobody moves in time with anybody (D28): each person's wave starts at a point of its
own, so a row of eight ripples rather than drilling. The chevron over each head still bobs, as built.

- **W1 — one arm high, waved slowly side to side (⭐).** The right arm raised above the head, the hand open, swung out,
  upright, in and back over about a second and a half; the other arm at the side. Reads at once as *hello, we're here*, and
  still reads at play distance. Three painted poses.
- **W2 — both arms up, waved together.** Both arms in a V over the head, the hands swung one way and the other. The loudest
  from far off, but it reads as a cheer, or a call for help, more than a greeting.
- **W3 — a hail, then a rest.** The hand held high and still for about two seconds, then lowered to the side for one, then
  up again. The calmest; with the staggered starts, some hands are always up and some resting. Two painted poses (the rest
  is today's arms at the sides).

What none of them changes: a paused game stops them mid-wave, as it stops everyone (the people's clock, A130); below
16 px tall no pose is painted, so far out the arm is simply drawn raised (W1, W2) or raised for most of the beat (W3).

## 3. His calls

- **V1 — which wave.** ⭐ **W1**, one arm high, waved slowly. W2 is louder but reads as a cheer; W3 is calmer but half the
  row looks idle at any moment.
- **V2 — his OK for four view files outside the lane's table, asked by name** (all view only, no sim):
  `VillageMap.People.cs` (the one-line swap: the band's waiting figure gets `Wave` where it gets `Talk`),
  `VillageMap.PeopleMotion.cs` (the wave's beats, beside the talk's), `VillageMap.PeopleProbe.cs` (the probe's check that each
  pose paints a different picture, seen at the closest zoom), and the comment in `VillageMap.BandComing.cs` that calls the
  talk pose a stand-in — with `nomads.md §4.3c`'s seam line marked built. ⭐ Yes. `PersonPainter.cs` is the lane's own.

## 4. As built (A425)

`FigureHold.Wave` in `PersonPainter` — the left arm at the side, the right raised with the elbow at `WaveElbow` and the open hand at `WaveHand(beat)`: out (0.33, −1.03), upright (0.25, −1.09), in (0.17, −1.05), each over the head. `VillageMap.WaitingBandHold` swaps `Talk` for `Wave` for the band's figure while the band waits, where the people are drawn. `MotionOf` gives the beats: out, upright, in, upright over `WaveSeconds` (1.6), from a point of the person's own. The probe's line `the band's wave:` holds the list below.

As planned:

- `FigureHold.Wave` in `PersonPainter`, the picked look; the swap where the band is drawn; the beats in `MotionOf`.
- The probe's `people:` line: the wave's poses paint different pictures on the same canvas, and the change is seen at the
  closest zoom (as A131 holds the step); a band figure standing while the band waits gets `Wave`, the same figure on the road
  or after the greeting does not.
- Red-checked; the four checks; his play on a copy of `notes-1206-nomads`, then the merge at his word.

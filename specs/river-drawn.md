# Spec: The river drawn — echo lines, a darker channel, ripples that drift downstream

**Status:** ✍️ **SPECCED (A44, 2026-11-11) — JOE'S *"The river drawn"*; ✅ HIS FOUR CALLS ANSWERED, ALL AS RECOMMENDED (A45,
*"All as recommended"*); 🔨 BUILT (A45, §9): THE TABLE, THE CHANNEL, THE ECHO LINES, THE RIPPLES, THE CLOCK, THE *moving water*
TICK. 🔁 CALL 1 REVERSED AT HIS WORD (A46, *"Keep the game's speed"*, after a side-by-side trial): THE RIVER NOW RUNS AT THE
GAME'S SPEED. ⭐ APPROVED (A47, *"Approved"*); MERGED INTO `main` AT HIS WORD (A48, `56f44be`) AND PUSHED (A49, `79097c0`).** Art lane,
branch `art`. It is `terrain-shader.md §7` piece 3, and A26's brief is what it is judged against: *"Water drawn, not
filled — inked bank, two echo lines, a darker channel, flow strokes drifting downstream."* The inked bank is built
(A27–A28); this is the rest. Owner: Joe + Claude Code.

**A370–A371 (2026-11-30, on `art`): ✅ §10, the bridge in the stream — a pale crescent upstream of each post, a short wake of
moving dashes below it, the ripples cleared in its lee, the echo lines broken at the deck; Joe's pick (the light wake) from the
mock, built (A371), played and merged into `main` (A372).**

**A518 (2026-12-16; merged into `main` at Joe's word, A519, `a60af082`, since pushed): ⭐ §11, the water parts round the posts — the ripples bend round each post and none
passes through it, eddies shed below it by turns, the wake's straight arms kept short. Joe's note from his Ravenscar.**

**A526 (2026-12-17; merged into `main` under Joe's overnight word, A527, `4a26261c`, not pushed): ⭐ §12.2, the dry banks rebuilt only when a building or the water changes, not at
every crop and tree — the code review's finding, Joe's *"Yes, that order"*.**

**A524 (2026-12-17; merged into `main` at Joe's word, A525, `9d170821`, since pushed): ⭐ §12, no building on painted water — the bank drawn round a building that stands
beside the river, so a roof is never painted over water the sim never put under it. Joe's word, *"Yes, send it"*.**

---

## 1. What this is, and what it is not

Joe, A26: *"i would like the game to animate this in some way to show flowing water."* And his call 2 there: **the water
flows only while time runs — pause looks paused.**

Today, with the watercolour tick on, the river is a flat painted blue with lighter shallows along each bank and A28's pen
stroke on the bank. In the concept (`art/art-direction-2d-hand-drawn-color.jpg`) the water is drawn: short broken pen
marks just inside each bank that follow its turns, a few loose ripple arcs out in the stream, and the blue deeper down the
middle than at the edges. This spec draws those three things and sets the ripples moving downstream while the game runs.

- **Behind the watercolour tick**, like every §7 piece. With the tick off the map is byte for byte what it is today.
- **Rendering only.** `git diff main -- src/Kith.Sim data tests` stays empty; no golden can move.
- **Not in this spec:** relief (§7 piece 5, though §3's table is built so it can reuse it); calmer ground (piece 2);
  fish, boats, the fishing hut's water; a frozen river — **the river never freezes** (`fishing.md §10.3`), so the
  ripples run all year and stay off A41's icy rim.

## 2. What the sim says, and must keep saying

- **The river is its tiles.** `Terrain.Water` tiles, cut once by `MapGenerator.CarveRiver` along one of four courses:
  west to east, north to south, north-west to south-east, south-west to north-east (`river_course`, the new-game
  screen's *River runs*). **Each names which way is downstream**, so the drawing never has to guess.
- **No call to `SetTerrain` makes or unmakes water** (checked by grep, 2026-11-11): the river does not change in play.
  The drawing of it is built once, when the valley's mix is built, and never per frame (CLAUDE.md's rule).
- ⛔ **The bank stays where the villagers cannot cross** (D342). Nothing here moves the bank's contour or A28's stroke on it.
  Everything new lies inside the water.

## 3. The river's own coordinates — one small table, built once

To lay marks *along* a river that wanders, the shader needs to know, at any pixel, how far down the river it is and how
far from its middle. A carved river has one run of water per step along its course (that is how it is carved), so this is
a short table, **one row per step down the course**:

| column | what it is |
|---|---|
| centre | the middle of that step's water, across the course, in tiles (smoothed over ±4 steps, so a wander is a bend, not a stair) |
| half-width | half that step's water, in tiles (smoothed the same way; a diagonal's measured across, as the carve does) |
| distance down | how far the river has run to this step along its smoothed middle, in tiles |

- **Built by a pure function of the map's water tiles and the course** (`MapGenerator.CourseOf`, D477), so the same
  valley always gives the same table and the probe can feed it made-up rivers. A few hundred rows, a 1-D float texture
  of a few kilobytes beside the mix.
- **The shader reads one row a pixel**, only where water is drawn: it turns the pixel's tile into *down* (the distance
  down plus how far along the step) and *across* (from the centre, in tiles). Every mark below is drawn in those two
  numbers, so it bends with the river and never shears.
- **Not hashed, not saved** (D335): it restates the map.
- ⭐ **Relief can reuse it.** Piece 5 asks for *"height above the river"*; on land that is how far a tile is from the
  table's bank (`|across| − half-width`), so piece 5 does not need a second river field.

## 4. What is drawn

All in A28's ink (`#3a2d20`), over the wash, over the snow, under the paper's grain, the way the bank's stroke is. Every
value below is a first value in `looks/valley_watercolour.tres`, for Joe's eyes, and **nothing is approved until he says
so.** Each part is off at 0 strength, and with all three at 0 the river draws byte for byte as it does today.

### 4.1 Echo lines — two, still

The concept's broken marks just inside each bank. Two lines that follow the bank, **0.15 and 0.32 tiles** inside it,
drawn with the bank's own stroke (`valley_ink_stroke`: pressure, lifts, feathered edge) but **thinner (0.55 of the bank's
width) and lighter (0.55 strength)**, and **broken far more often**: the pen lifts over about half of each line, so they
read as dashes, not a second and third outline. Each line has its own noise, so their breaks do not line up.

- **Measured from the same raw weight as the bank and A41's icy rim** (the pixel's distance into the water). ⚠️ That
  weight's slope runs out somewhere inside the bank (HANDOFF art trap 22). The build measures how far in it holds. If 0.32
  tiles is past that, the echo lines take their distance from §3's table instead.
- **They hold still.** They are the bank's echo, not the current (call 3).
- **They fade out when zoomed out**, wherever an echo would lie closer than 3 screen pixels to the bank, so at the widest
  zoom the bank stays one clean stroke rather than a smudge three lines thick.

### 4.2 The darker channel

The blue deepens toward the middle of the river: the wash is multiplied darker by **0.12 at the middle**, easing to
nothing at the bank (`1 − |across| / half-width`, eased). This sits on top of the shallows that are already drawn. Those
change within half a tile of the bank, while the channel changes across the whole width, so in a wide reach the middle
reads as deep water.

- In winter, A41's 20 % darkening is applied on top, as it is today.
- At the widest zoom it is kept: it is a wash, so it reads at any size.

### 4.3 Ripples — the moving part

Short pen marks out in the stream, lying along the current, each one a slight arc like the concept's. They drift
downstream.

- **Where:** laid on a grid in the river's own coordinates, cells **1.6 tiles down × 0.6 across**. About **45 % of
  cells** hold a ripple (call 2), placed at random in its cell. Each ripple is **0.5–0.9 tiles long**, **1.1 screen px**
  thick at its middle, tapering to nothing at both ends, and bowed 0.06 tiles to one side or the other. Strength **0.5**.
- **They keep 0.35 tiles off each bank**, which puts them inside the echo lines and off the winter ice. So a river under
  about a tile across has echo lines but no ripples.
- **They drift downstream at 0.35 tiles a second**, about a tile every three seconds (call 1). The whole grid moves with
  the water.
- **They come and go.** Each ripple lives about **6 seconds**: it fades in over the first third and out over the last.
  It comes back drawn anew (a new place in its cell, a new length, a new bow). So the river never shows a conveyor belt
  of the same marks, and a ripple never pops on or off.
- **They fade out when zoomed out**, below about **12 px a tile**, where a ripple would be a few pixels long and read as
  noise. Zoomed out, the river is the bank, its echoes and the channel.

### 4.4 The clock

- **The ripples run on their own clock**, `flow_seconds`, kept by the map and handed to the shader each frame. It
  **advances only while the game is running**: paused, every ripple holds exactly where it is (A26 call 2). It is a
  *view* clock and never touches the sim, so determinism is untouched.
- ~~**By call 1 it advances at the same rate at every game speed**: at 1× and at 20× the water moves the same gentle
  amount. The other answer ties it to game time, so at 20× the ripples race.~~ *(void — call 1 reversed, A46.)*
- 🔁 **A46 — it keeps the game's speed** (Joe: *"Keep the game's speed"*, after seeing both as a trial tick): a real
  second gives the game's speed multiplier in flow seconds — one at 1×, twenty at 20×. `Main`'s refresh hands the map
  the speed every frame (`SetFlowPace`), and a pause still stops it by `Paused`. ⚠️ At 10× and 20× each ripple lives a
  fraction of a second (6 s ÷ the speed) and drifts 3.5–7 tiles a second, so it flickers more than it flows; Joe chose
  it having seen that. If it ever reads wrong, the middle way is a pace that follows the speed but tops out at 2–3×.
- **It wraps without a jump.** The pattern repeats along the river every few hundred tiles and over about twenty minutes,
  and the clock wraps with that period, so a long sitting never loses a float's precision. Wrapped this way, a frame
  after the wrap is the frame before it plus one step, which the probe checks.
- **At founding it is 0**, so a render paused at tick 0 (HANDOFF art trap 21) is the same picture in any build, ripples
  included. This is what lets the renders below compare byte for byte with the river on.

### 4.5 A Settings tick (call 4)

*Moving water*, on by default, beside *draw the trees*. With it off, the ripples are drawn but hold still, as if paused.
It is for a player who finds motion at the edge of their eye a distraction. One line in `Main.cs`'s view ticks, as the
trees' tick was (A36). ⛔ **Taken out of Settings at D995** (Joe: *"not needed"*): the water always moves;
`VillageMap.ShowMovingWater` stays for the probe (`settings-persistence.md §12`).

## 5. Cost

**One table read and one cell's worth of hashing per river pixel**, only where water is drawn; no extra frames (the map
already redraws every frame — the game has no low-processor mode). Measured in a 4K SubViewport, alternating rounds,
A/B against today in one sitting (traps 8, 21, 22). ⚠️ **§7's bar is the thing to watch:** A28 measured the watercolour
switch close to A23's 3.5 ms at 4K and said *"the cost split (§5.4 piece 3) comes before the river and winter add
more."* Winter added nothing measurable (A41). **If the river takes the switch over 3.5 ms, the cost split is built
first and the river waits on it.**

## 6. Joe's calls (A44), in plain words, each with a recommendation

✅ **Answered (A45): *"All as recommended"*** — ~~the same drift at every game speed~~ *(call 1 reversed, A46: the river
keeps the game's speed)*; sparse; the echo lines still; a
*moving water* tick, on by default.

1. **How fast the water moves.**
   - **(a) The same gentle drift at every game speed, about a tile every three seconds** *(recommended)*. At 20× the
     village rushes but the river does not. Water that speeds up with the clock reads as a clock, not as water.
   - (b) Faster with the game speed: at 20× the ripples race downstream.
2. **How busy the river is.**
   - **(a) Sparse, like the concept: a ripple every couple of tiles, the blue showing between them** *(recommended)*.
   - (b) Busy: ripples all over, about twice as many.
3. **The echo lines just inside the banks.**
   - **(a) They hold still; only the ripples out in the stream move** *(recommended)*. They are the bank drawn again,
     and a bank that slides reads as the land moving.
   - (b) They drift downstream too.
4. **A tick to stop the water moving.**
   - **(a) Yes: *Moving water* in Settings beside *draw the trees*, on by default** *(recommended)*. Steady motion at the
     edge of the eye bothers some players. With it off the river is still drawn, just still.
   - (b) No tick.

**Settled without asking:** the ripples run all year, because the river never freezes; zoomed out, the ripples fade and
the echo lines merge into the bank; the table is built once, from the tiles; everything new is behind the watercolour
tick and off at 0.

## 7. How it is proven

- **Tick off:** renders byte-identical to the build before, at four distinct zooms (art trap 25: the game opens at its
  closest, so check that the shots differ from each other).
- **Tick on, the three new strengths at 0:** byte-identical to the build before at the same four zooms, so the river's
  new code changes nothing until it is asked to.
- **Tick on, at the file's values:** the renders differ only on water pixels (the diff's mask lies inside the bake's
  water, within 1 px), and the river's land side is untouched, which proves the bank has not moved.
- **The probe, a `river drawn:` line:**
  - the table, from the founding valley: one row a step; every water tile inside its row's span; the centre and
    half-width within half a tile of the tiles before smoothing; the distance down only ever growing.
  - the table, from four made-up rivers, one a course: downstream is the course's way each time, named in the probe
    (trap 17), not read from the code's list.
  - the clock: still while paused; the same rate at 1× and at 20× (call 1a); a wrap that does not jump.
  - the new uniforms: declared by the compiled shader (trap 6), and the look file's values reaching the layer.
- **Red-check every guard and count the reds** (D326), each mutant scored on the line its guard writes (trap 28).
- **GPU** as in §5. **The four checks** for the commit.
- **Joe's eyes:** `.\run.bat`, tick the watercolour, watch the river at 1× and 20×, then pause.

## 8. Pieces

**One piece**: the table, the three marks and the clock together, because none of it reads as a river without the rest.
Built after Joe's four calls, then it stops for his eyes.

## 9. As built (A45, 2026-11-11)

**Where it lives.** `RiverTable.cs` (the table: `RiverTable.Of`, a pure function of the water tiles and the course, and
`ToTexture`, one RGBA-float texel a row); `VillageMap.Watercolour.cs` (`HandTheRiverOver`, once a world;
`TickTheFlowClock`; `BankWeightAt`; the probe's `river drawn:` line); `valley_terrain.gdshader` (`valley_pen`, the bank's
stroke made a function of its width, pressure, lifts and salt; `valley_ripples`; the channel, the echoes, the ripples);
eighteen values in `looks/valley_watercolour.tres`; the *moving water* tick in `Main.cs` beside *draw the trees*.

**Two things changed from §3–§4 on the way, both found by measuring:**
- ⚠️ **The ripples keep off the bank by the water's own weight, not by the table.** The table's middle is smoothed over
  nine steps, and at the founding valley's sharpest wander it rounds the bend **1.11 tiles** outside that step's water.
  Measured from the table, a ripple there could reach the bank. So the ripples keep to water weighed above what a
  straight bank weighs **0.35 tiles** in (`ripple_bank_level`, 0.93 by `BankWeightAt`). That follows the drawn bank step
  for step. The table now only steers them and darkens the channel. The probe holds the middle within **1.5 tiles** of its
  step's water (not §7's half a tile, which was written before the smoothing was measured).
- **The echo lines are contours of the raw water weight at the weight a straight bank has at their depths:** **0.675**
  at 0.15 tiles and **0.886** at 0.32. `BankWeightAt` reproduces the bake's kernel and averages along the bank. The weight
  still slopes there; it reaches 1 at about 0.42 tiles. Along a real bank the kernel's 3 × 3 sampling makes a contour
  wander about ±0.04 tiles a tile. That wander is the line's hand-drawn wobble.

**Measured, 2026-11-11.**

| | |
|---|---|
| tick off | byte-identical to the build before (`442ff69`) at four distinct zooms |
| tick on, the three strengths at 0 | byte-identical to the build before at the same four zooms — which also proves `valley_pen` draws the bank's stroke unchanged |
| tick on, the file's values | every changed pixel is water or the bank's own pen stroke (at most 4 levels on the stroke, where the drawn water share fades); the bank has not moved |
| the probe | `river drawn:` ✅ — the founding valley (`we`, 120 rows wet) one run a row, the middle within 1.11 tiles; four made-up rivers downstream east, south, south-east and north-east; the clock; the values. 105 ✅ 0 ⛔ |
| the motion | running, the ripples move **east** (downstream for this valley) about 0.28–0.29 tiles a second across the screen. The river's own length bends, so that is under the 0.35 down it. Paused through the game's own Space key, **0 pixels** change outside the debug readout, against 2,293 a second while running |
| GPU, 4K, the 3070, three states a round in order | the river **+0.04 ms** (the clean floors: 1.790 → 1.827 ms); the whole switch about 1.83 ms against the 3.5 ms bar, so the cost split is not needed. ⚠️ A noisy sitting: another project's Godot was rendering on the card, and mid-run the card fell into its twice-slower state (art trap 22), so only rounds paired in order were read, by their floors |
| red-check | **15 mutants, 13 red** (each scored on the line its guard writes: 14 on `river drawn:`, the shader's on `watercolour:`). **Two zeros, kept and written down:** R14, the founding valley's water read with its rows shifted — the probe reads the water through the same `TheWaterTiles` as the code, so it is blind to that reader; R15, no *moving water* tick in Settings — a Settings tick has no probe line, and it is Joe's eyes. The harness's first run hung: R1's off-by-one row threw out of the probe line, which then never reached `done.` and held a headless Godot for 15 minutes. The line now catches a table that throws and says what threw (HANDOFF trap 29) |

## 10. The bridge in the stream (A370, 2026-11-30) — ✅ BUILT (A371), MERGED (A372), Joe's pick: the light wake

**The open call** (HANDOFF ⏸️, after the store limits, D1000): whether the water should part round a bridge's piers —
the art lane's to propose. **Mocked (A370)** by the game on copies of his Millbrook stone-dove-11 (a wooden bridge, ten
piles in the water) and Ashbourne larch-heath-28 (a stone one, one pier): `D:\Projects\brushes\river-edge\3_bridge_stream.jpg`,
today, a light wake and a fuller one. His pick: *"light wake"*.

### 10.1 What is drawn

Round **each post a bridge stands on in the water** — the painted bridge's own piles and piers (`painted-bridges.md §3`):

1. **A pale crescent** just upstream, where the water meets the post: a thin arc in the foam's white, bowed toward the
   current, as wide as the post and a tenth of a tile more.
2. **A wake below it:** two arms of pen dashes in the ripples' ink, opening downstream from the post's sides at a slope
   that grows with the post's width (0.2 for a pile, 0.32 for a pier), **as long as `WakeLengthTiles` × (0.55 + the
   post's half-width)** — a pile's wake about a tile, a pier's a tile and a half — thinning and fading to nothing.
3. **The dashes slide downstream on the ripples' clock** (`flow_seconds × ripple_drift`): the game's speed, still when
   paused (A46).
4. **The ripples are cleared in the wake's lee** — between its arms, fading out down its length.
5. **The echo lines break at the deck**: within half a tile of the deck's line they fade out, so they stop at the bridge
   instead of running on under it.

All drawn **in the river's own coordinates** (§3): the post's *down* and *across* are read from the table exactly as the
pixel's are, so the wake bends with the river and never shears. In the ink, under the night's tint, faded out with the
ripples below `RippleFadePxPerTile`. Only on water (`weights.a > 0.5`), and over nothing the map draws — the jetty, the
boats and the bridge itself are drawn on the map above the valley.

| value (`looks/valley_watercolour.tres`) | first value | what it is |
|---|---|---|
| `WakeStrength` | 0.8 | the dashes' ink, 0 to 1; **0 turns the wake, the crescent and the lee off** |
| `WakeLengthTiles` | 1.8 | the wake's length before the post's own width scales it |
| `WakePillow` | 1 | the crescent's strength |
| `WakeLee` | 1 | how much of the ripples the lee clears |
| `WakeEchoBreak` | 1 | how much the echo lines fade at the deck |

### 10.2 The posts — handed over when a bridge changes, never per frame

- **Where the bridge draws them.** `BridgeDrawing` already lays every support across the water; its piles (wood) and its
  piers (stone, each two cutwaters) are read off its pieces, so a post is never drawn in one place and its wake in another.
- **Each post:** its centre, and its half-extent along and across the flow (the river table's `Along` and `Across`).
- **Each bridge:** a box round its posts grown by the wake's reach, its deck's two ends, and its posts' first index and count.
- **Two float textures** — posts, bridges — and a count. A water pixel asks only the bridges whose box holds it, and only
  their posts: no cap on how many bridges a valley has, and nothing asked away from a bridge.
- **Rebuilt** when a bridge is built, rebuilt in stone or comes down (`SimWorld.StandingGeneration`), or for a new world.
  A site has no posts yet; a fallen-in wooden bridge keeps the posts it is drawn with.

### 10.3 How it is proven

- **The probe, a `bridge wake:` line** (chained onto `river drawn:`):
  - a made-up bridge across a made-up river: its posts read off `BridgeDrawing` — a wooden span's two piles a bent, a stone
    span's piers — inside the water, in order, their boxes and deck ends as built;
  - none for a valley without bridges; the bridges' texture empty and the count 0;
  - the valley shader declares the new uniforms (art trap 6), and the look file's values reach the layer;
  - `WakeStrength` 0 is off.
- **Red-checked**, the reds counted (D326).
- **Renders** at his zooms and at night, today against built; **a render with no bridge in view byte-identical** to before.
- **GPU:** 4K A/B on Millbrook (ten posts).
- **The four checks** (`CLAUDE.md`); Joe's eyes, running at 1× and 20× and paused; merged only at his word.

**As built (A371):** the probe's `bridge wake:` ✅ — eight piles for a wooden span over five tiles of water, a stone span's pier longer along the flow, the two tables boxed and in corner space, this world handed over once, off at a strength of 0. Red-checked 11 mutants, 10 red; the zero is the wake drawn nowhere (draw-time). ⚠️ The founding world has no bridge, so the strength-0 guard asks that no table was built, not only that `wake_on` is false (HANDOFF art trap 113). Built differs from today only round the posts (`brushes\river-edge\built\diff_*.png`).

## 11. The water parts round the posts (A518, 2026-12-16) — ⭐ MERGED INTO `main` AT JOE'S WORD (A519, `a60af082`), SINCE PUSHED

**Joe's note** (Ravenscar, round two): *"where the bridge supports in the water make the currents change, we shouldn't see the
typical, normal flow currents - the 'physics' of the water flow should be respected - or at least be seen to be respected"*.
What he saw: §10's ripples ran right up to both sides of a pier, and its wake's two long straight arms of dashes read as
more of the river's own current lines.

### 11.1 What is drawn

1. **The ripples part round each post.** A ripple's *across* is replaced near a post by the stream function of flow past
   an ellipse a tenth of a tile larger than the post, ψ = da·(1 − r²^−0.6): a line that would have met the post is drawn
   along its flank, the lines beside it bow out and close up again below. The ripple keeps its width on screen where the
   lines are squeezed or spread (`gain`, the slope of ψ). Inside the ellipse nothing is drawn: no line passes through a
   post. Faded out well inside the wake's reach, so it never steps where the next post takes over.
2. **Eddies below each post** — four a post, shed off its two sides by turns, drifting down the wake a little slower than
   the ripples, spreading out and growing as they go; each a curl of ink, faint at its eye, the two sides winding and
   turning opposite ways. In over the first eighth of a life, out over its last half. On the ripples' clock, so still
   when paused.
3. **The wake's straight arms are kept short** — drawn only down the first `WakeArmShare` of the wake, where they read as the
   shear off the post's sides rolling up into the eddies, not as a current line.

Everything else of §10 stands: the crescent upstream, the lee, the echo break, the posts handed over only when a bridge
changes. Per pixel, only near a post: the same skip as §10 (a post farther than its reach is not asked).

| value (`looks/valley_watercolour.tres`) | value | what it is |
|---|---|---|
| `WakePart` | 1 | how far the ripples bend round a post, 0 (straight past, as §10) to 1 |
| `WakeEddies` | 0.6 | the eddies' ink, 0 none |
| `WakeArmShare` | 0.4 | the share of the wake its straight arms are drawn down (1 the whole wake, as §10) |

### 11.2 How it is proven

- **The probe's `bridge wake:` line** now also asks that the three values reach the layer, and that the look parts the
  water (above 0, at most 1), sheds eddies (the same) and keeps the arms short of the whole wake (below 1). The valley
  shader declares the new uniforms (`WatercolourUniforms`).
- **What the probe cannot see** (D340): the drawing itself. **Seen** windowed on screen 1 on a copy of Ravenscar (Winter
  Y70): before and after at the near bridge (`art2-piers-close-before-after.jpg`, `art2-piers-wide-before-above-after-below.jpg`),
  and the parting alone, `WakePart` 0 against 1 (`art2-piers-parting-off-on.jpg`) — the bend is gentle and shows only where a
  ripple happens to pass a post; the eddies and the short arms are the change the eye sees first.
- ⚠️ **No GPU A/B was run** for this change. The added cost is a `pow` a post and four short eddy tests a post, for water
  pixels within a post's reach only.

## 12. No building on painted water (A524, 2026-12-17) — ⭐ MERGED INTO `main` AT JOE'S WORD (A525, `9d170821`), SINCE PUSHED; §12.2 REBUILT LESS (A526) ⭐ MERGED UNDER HIS OVERNIGHT WORD (A527, `4a26261c`), NOT PUSHED

**What Joe saw** (his Ravenscar, `joe-r2-4-cart-fish-on-water-summer-y43.webp`; sent at his word, *"Yes, send it"*): the fishing hut
and the granary beside it drawn half over the river. **Found by the systems lane** (D1280's notes): both stand legally on
grass, the hut on (−7, 11) with water on three sides. The bank is the 0.5 contour of the bake's smoothed water weight
(D342), so it curves into a shore tile; and a free-placed building's rectangle can overhang the water tile beside its own
(the hut's, a sixth of a tile into (−8, 11); the granary's, an eighth into the row below). Nothing in the sim to change.

### 12.1 What is drawn

- **The ground under a building is drawn dry.** Where a building stands whose anchor tile is land, the water weight there
  goes to the land, so the bank, its ink, the shallows, the ripples and the echo lines all go round the building together —
  one weight, read once (`terrain_weights`).
- **Its rectangle, not its tile:** four points a tile, each marked when the sim's own shapes (`WhatStandsUnder`; a bridge's
  site is not one) have a dry-anchored building over it — so an overhang onto the water tile is dry too.
- **Softened:** each point the share of its 3 × 3 neighbours marked, and the mask read a fifth of a tile off true by value
  noise — so the new bank has rounded corners, runs a little past the building, and wanders as the bake's own bank does.
  Square, it went round a roof in straight lines and sharp corners (seen, then softened).
- **Only the building:** the hut's jetty and boat, drawn beside it, stay on the water; a building anchored on water is left
  on its water; bridges are untouched.
- `DryUnderBuildings` in `looks/valley_watercolour.tres`, **1** (0 is as before).

### 12.2 Kept, not rebuilt

The shore (every tile with a neighbour of the other kind) is listed when the water changes; the mask is rebuilt only when a
building appears, moves or goes (`SettledStandingGeneration`: not the site chooser's trial houses, D1313) or the water changes, and handed to the layer as one small texture.
The view's only: the sim's water is where it was. ⚠️ The plain (non-watercolour) map is not changed.

- ⚠️ **Not on `TerrainGeneration` alone** (A526, the code review's finding): every sowing, ripening and felling moves it,
  and A524 rebuilt on each. A move of it now only diffs a shadow of which tiles are water (`WaterMoved`, `ValleyTexture`'s
  shape: no new sim API, and it cannot miss a change). **A played year of Ravenscar** (Winter Y70 to Y71, one tick a frame):
  the ground moved on 80 ticks and the buildings on 11; **89 rebuilds before (50 s in all, the dearest 0.7 s), 11 after
  (0.9 s, the dearest 87 ms)**, the shore listed once; every picture, at the start and after the year, the same to the byte,
  and the mask too.
- **Only the shore tiles a building stands on or beside are asked** point by point (`StandsOn`, the sim's tile index; a
  rectangle reaching into a tile stands on one of the eight round it, D1163) — on Ravenscar 96 of 739, the same mask as
  asking all of them, 668 ms → 82 ms.

### 12.3 How it is proven

- **The probe, `dry banks:`** (on the river's line): a made-up shore and a hut whose rectangle overhangs a quarter into the
  water marked as it should be, softened to the values it should have, nothing marked where there is no water; a tile's
  sixteen points its own in the sim's space (tile T covers T to T + 1 — counted as the view counts, the first build put the
  land half a tile below and right of every roof); this world's mask agreeing point by point with the sim's buildings,
  handed once, the look's strength on the layer, off at 0.
- **Seen** windowed on screen 1 on a copy of Ravenscar (Winter Y70): `art3-hut-granary-close-before-after.jpg`, and the
  wider `art3-hut-granary-mid-…` and `art3-town-wide-…` (before above, after below) — the hut and the granary on land, the
  jetty and the boat on the water, the rest of the river unchanged.

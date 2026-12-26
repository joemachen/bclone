# Spec: The skies — birds by the season, fish jumping, rain, and a cloud frame at the farthest zoom

**Status:** ✅ **BUILT on `art` (A520, 2026-12-17). Joe's look (A521): *"birds & fish = yes"* — §2–§3 kept, and merged into `main`
at his word (`d3ccf902`, A522; pushed at his word, A523); *"clouds & rain - put on hold for now. not sure if i want to pursue."* — ⏸️ §4–§5 ON HOLD, taken out of the code
(whole at `32780d8c`, A520). The ducks flying (§2.4) ✅ BUILT (A538, 2026-12-20) and MERGED INTO `main` at Joe's word (`b8ed49c2`, A539) and pushed (A540). ✅ The birds PAINTED (§2.5, A639, 2026-12-25), merged into `main` and pushed (`2b98fb6c`).** Every look pick below is the art lane's, recorded with the option passed over, **his to overrule**. Art lane, view only: **no sim state, nothing saved, nothing hashed.**
Neighbours: `snowfall.md` (the snowfalls' schedule and layer, which the rain copies — Joe's call 2 there, *"Snow first, rain later"*),
`wild-art.md` (the people's clock, the animals' hashes), `drought.md` (the dry year, the one weather fact the sim keeps), A67 (the
cloud shadows Joe disliked — the frame is not them).

---

## 1. Why

Joe, 2026-12-17: *"visuals: Birds flying, taking off, landing (seasonally) - fish jumping in water, cloud vignette around the edges
when fully zoomed out (with medieval water paint style)"*, and *"rain effect"*; on the order, *"yes go with your suggested order"*
(birds, fish, rain, the frame).

Four things that make the valley feel alive and tell the time of year without a label. All four are **pictures of the calendar and
the land**, drawn by the view from the world's seed, the people's clock and the terrain; none is a fact the sim keeps.

## 2. The birds (`VillageMap.Birds.cs`)

All on the **people's clock** (`_peopleClock`: game speed capped at 1.5×, still while paused), so a skein does not streak across
the screen at 20×; every choice off a hash of a stable id (a tile, a lane, a pass) and the clock — never the sim's RNG. With a season
shown (A189's preview), that season's birds.

### 2.1 Geese — the migration

- **A skein of 7–11 geese in a V**, high over the valley, crossing it north (up the map) **in spring** and south **in autumn** —
  none in summer or winter. Their windows: 0.12–0.88 seasons into the year (spring) and 2.08–2.88 (autumn), rising and falling
  over each as a sine, so a migration starts and ends with a few.
- The map is cut into **lanes 22 tiles wide**; each lane has a skein due every **80 s**, and at the season's height **six in ten
  fly** (`SkeinMostShare` 0.6). A skein crosses at **2 tiles a second**, slanted off true north–south by its own hash.
- Each goose painted (§2.5; until A639 a brush's two strokes and a neck), wings beating out of step; **a faint cool shadow** lies 1.8
  tiles off to the lower right (the light is from the upper left), so they read as *high*.
- **At most 4 skeins drawn** at once (`SkeinsDrawnAtMost`); the skeins are drawn at every zoom, over the canopy.

### 2.2 Small birds — taking off from the trees and landing in them

- **One flock in 40 woodland tiles** (its own scramble), 3–6 birds, **takes off from its tree, flies a short hop to another wooded
  tile within 3**, and lands — a flight of **3.4 s** in a round of **22 s**, the birds staggered behind each other, rising off
  the crowns and settling back.
- **By the season** — the share of flocks that fly each round: spring 1.0, summer 0.8, autumn 0.5, **winter 0.15**; between the
  seasons' middles it moves linearly, and a flight fades in and out rather than popping.
- Not drawn under **12 px a tile** (specks). **At most 16 flocks** in the air at once.

### 2.3 Crows — gleaning the fields at harvest

- **A party of 2–4 crows on one field tile in 8** (Field, Sown or Ripe ground) **from autumn's first days to winter's middle** —
  rising over the first 0.15 of a season, whole through autumn, fading out across winter's first half.
- They peck (the same painted crow as the carcass's, `DrawACrow`), up to 1.3 tiles apart (0.7 until A639), and every **34 s** the party lifts, flies a few tiles to another patch of field,
  and settles.
- **At most 36 crows** in view. Not under 12 px a tile.

### 2.4 Ducks — flying off, and coming in (`VillageMap.Ducks.cs`, A538)

Joe, 2026-12-19: *"ducks should fly away sometimes, or fly in. less than regular birds fly."* The mallard pairs of `wild-art.md` §5.

- **Now and then a pair springs off its water and flies away**, over the trees and the roofs, and fades some twenty to thirty tiles off. **Its water is empty for 35 to 75 seconds.** Then a
  pair comes in from another side, slows, drops to the same reach and swims on.
- ⭐ **The rate, his to change:** `DuckRoundSeconds` (300) and `DuckFliesShare` (0.4): a pair flies, out or in, once in about **six and a half minutes**. In view at play zoom on his Elderwood and
  Ravenscar that is **about one duck flight a minute** (1.3 and 0.9), against 19 to 28 small-bird flights a minute in spring, 3 to 4 in winter, and 3 to 5 crow lifts in autumn. The same all year.
- **No jump between flight and swim, by how it is made**: a duck in the air is drawn at its own place on the water (§5's glide, on the sim's clock) plus a distance that starts and ends at nought
  (on the people's clock, so it never streaks at 20×). The sitting bird fades into the flying one in 0.4 s, under a quarter of a tile from its place.
- **The bird** seen from above as the others are, in the pair's own colours: the drake's green head, white ring and grey back, the duck brown. She leaves and lands a third of a second after him
  and flies off his shoulder. A ring spreads on the water where each lifts or lands. The shadow parts from them as they climb.
- Off with the animals' switch. Under 12 px a tile the flight is not drawn, and the pair fades from the water and back.
- The sim's wildfowl and its hunters are untouched: a pair away is the picture's, never a catch gone.

### 2.5 The birds painted (`VillageMap.BirdsPainted.cs`, A639)

Joe: *"are ALL of the birds in the game painted?"*, then *"A for all"* on sheets 31–36. When and where they fly is §2.1–§2.4's, unchanged.

- **In the air:** one sheet a bird in `textures/animals/` (`goose_aloft`, `songbird_aloft`, `crow_aloft`, `drake_aloft`, `duck_aloft`), three cells of 256 px across,
  seen from above, heading up: wings level, raised, pressed down. Under each, its own shape in white, softened: the shadow, drawn in the sky shadow's ink.
- **A beat** goes level, up, level, down (`WingsAt`) at the rate each bird beat before.
- **Size** (wingspan in tiles, and its least and most pixels): goose 0.72, 14–36; songbird 0.46, 11–23; crow 0.5, 11–25; mallard 0.64, 12–31.
- **On foot:** the crow (0.42 of a tile to its cell) and the chick (0.21) are beasts' sheets (`beasts-painted.md §3`), three poses, standing, stepping, pecking.
- The probe's `painted birds:` line holds the sheets, the shadows, the wings and the beat; `painted beasts:` holds the crow and the chick.

## 3. Fish jumping (`VillageMap.FishJumps.cs`)

- **One water tile in 6** keeps a fish; in its round of **21 s** it may leap — a short arc **side-on** (up the screen is up, as the
  rabbit's hop, A514) of **0.2–0.35 tiles**, a small splash, then **a ring where it left and one where it went back in**, spreading
  over **2.2 s**. Never under a bridge.
- **By the season:** spring 0.35, **summer 0.6**, autumn 0.35, **winter 0.06** of the rounds see a leap.
- **At most 8** at once in view.
- ⚠️ **Not by how rich the water is.** The brief asked for more jumps where the sim knows the water is richer, *if that can be read
  cheaply from existing state*. **It cannot: the sim keeps no fish in the water.** A fishing hut's yield is flat (`FishYield` 280 ×
  the worker's vigour), with no stock, no per-water richness and nothing that runs low. **So the jumps are the same everywhere on
  the water**, and no sim state was added (the brief's word). If a fish stock ever comes to the sim, this is where it would show.

## 4. Rain (`VillageMap.Rain.cs`, `shaders/rain.gdshader`) — ⏸️ ON HOLD, NOT IN THE GAME

⏸️ **ON HOLD at Joe's word (A521, 2026-12-17: *"clouds & rain - put on hold for now. not sure if i want to pursue."*) — taken out of the code; built and seen whole at `32780d8c` (A520), where it can be had back from.** What follows is what was built, kept as the record.

### 4.1 When it rains

⚠️ **The sim has no weather and no "raining now" fact.** The one weather fact it keeps is the dry year (`SimWorld.DryYearNow`,
`drought.md`). **The cheapest honest source** is the snowfalls' (A76): showers drawn from the calendar and the world's seed.

- **A few showers a season — spring 2–3, summer 1–2, autumn 2–3; none in winter** (winter's weather is the snow's). Each falls in
  its own equal slot of the season, **1.5–3 days long** (a season is 30), easing in and out over a fifth of its length.
- **Off the world's seed and the year** (`ShowersOf`, through the snowfalls' splitmix64 `SnowHash`/`SnowUnit`, salted apart from
  them) — a pure function of the tick: the same on a replay, every year its own.
- **None at all in a dry year** (`DryYearNow`) — the one thing the sim does say about the weather; a parched field under a rain
  shower would contradict it.
- **None while a season is shown** (A189): a preview of a season is not its weather.
- **Nothing reads it back.** A shower waters no field and wets no one. Rain as a sim fact would be the systems lane's (hashed state,
  a determinism question); this is the picture only.

### 4.2 How it falls

A full-rect layer over the map (`RainLayer`, as the flakes'), shown only while it rains with the watercolour tick on, hidden the
moment the tick goes off:

- **Light, so the map stays readable:** short pale streaks with a cool ink edge (they read on grass and on water alike), falling
  slanted to the lower right, cells of **0.65 tiles**, a little over half of them falling at once; **a ring where a drop lands**,
  flattened; a faint cool veil (6%) at the shower's height.
- **World-anchored**, so the rain stays on the land as the camera moves; at a far zoom the cells keep **18 px** on screen, so it
  thins rather than turning to noise.
- **On the people's clock**, so it does not lash down at 20×. A drop's life is 0.625 s falling plus 0.375 s ringing — **eighths,
  exact in a float**, so the life goes a whole number of times into the clock's 3600 s wrap and no drop jumps when it wraps
  (0.5 + 0.4 did not: the probe caught it).
- **Tinted at night** as the flakes are (`FlakeLift`).

## 5. The cloud frame (`VillageMap.CloudFrame.cs`, `shaders/cloud_frame.gdshader`) — ⏸️ ON HOLD, NOT IN THE GAME

⏸️ **ON HOLD at Joe's word (A521, 2026-12-17: *"clouds & rain - put on hold for now. not sure if i want to pursue."*) — taken out of the code; built and seen whole at `32780d8c` (A520), where it can be had back from.** What follows is what was built, kept as the record.

- **At the farthest zoom, painted clouds gather round the view's edges** like the border of a manuscript map — soft watercolour
  heaps with a pooled edge, the paper's tooth, a faint ink line at their rim, drifting slowly.
- **It draws back as the player zooms in:** whole at the farthest zoom, **about half one zoom step in, gone two steps in**
  (`CloudFrameSteps` 2) and at every zoom nearer — so **nothing at a play zoom is ever under it**. As it fades it also retreats to
  the edges (its reach shrinks with its strength), so one step in it is a fringe, not a haze over the map.
- ⛔ **It is not cloud shadows** (A67: Joe disliked shadows crossing the land). It lies on the screen's edges, not on the world.
- Screen-based: it frames the view whatever the map's size. Never in a preview.
- **Cheap where it draws nothing:** a pixel past the clouds' reach leaves at once; a pixel past the billows' own edge (known from the
  broad noise) leaves before the fine noise, the paper's tooth and the ink are worked — both draw nothing there, as before.

## 6. Cost — nothing walked a frame that the land already says

- **The homes are kept** (CLAUDE.md, *nothing derivable rebuilt per frame*). Which water tiles keep a fish, which wooded tiles a
  flock, which fields a party of crows and which banks a pair of ducks (A538) is a pure function of the tile and its terrain: **found once over the whole map and
  kept until the land changes** (`SkyHomes`, keyed on the world and `SimWorld.TerrainGeneration`, the monotonic counter the
  minimap and the valley bake use; `SkyHomesAt` takes the generation, so the probe can see them kept and rebuilt). A frame looks over those few hundred homes in the view's box, never every tile in view. A
  derived index: never hashed, never saved. The bridge test (a short list scan) is asked only of a fish while it jumps.
- **Every list is capped:** 4 skeins, 16 flocks, 36 crows, 8 fish.
- The rain's showers are a handful of hashes a frame (as the snowfalls', A76); the rain and the frame are one quad each, the frame's
  shader leaving at once for every pixel beyond its reach.
- **Measured** on a copy of Joe's Ravenscar (Y70): nothing at play zoom; about 7 ms at the farthest zoom, the frame's (§8).

## 7. What proves it — the probe's four lines (`VillageMap.SkiesProbe.cs`)

⏸️ **Two lines now** (A521): `birds:` and `fish jumps:`; the `rain:` and `cloud frame:` lines went with what they proved, on hold.

- **`birds:`** the geese by season (north in spring, south in autumn, none in summer or winter, none at a window's edge; every skein
  over ten minutes of each heading its way with 7–11 geese); the V behind its leader, the sides by turns; **the caps** — 4 skeins
  reached over a strip 600 tiles wide, 16 flocks reached, crows within 3 of 36 and never over; the small birds' flights by season
  (spring > summer > autumn > winter > 0, winter under a third of spring); a flock settling only on woodland within 3, on the probe's
  valley; crows only at harvest and only on the three field terrains; **the kept homes** — each on its own ground, all that a walk
  finds, the same arrays asked again at the same generation and walked again at a new one, none drawn outside the view's box; the same moment, the same birds.
  **The ducks** (A538, `VillageMap.DucksProbe.cs`), forty pairs over an hour: out and back, the water empty 30 to 90 s; under 0.08 tiles and a tenth of the bird in 0.02 s; never more than a third of a
  tile off its place while the sitting bird shows; twenty tiles off before it fades; she follows him; a pair flies at most once in five minutes, and the valley's under half as often as its small birds in
  winter; each home beside water. Eight mutants, 8 red.
- **`fish jumps:`** by season (summer's most, winter's fewest but some, under a third of spring's); the cap reached and never
  passed; none on dry ground and none where a bridge stands; every jump a short leap on its own tile, then its rings.
- **`rain:`** the showers' count per season over 24 years and two seeds; each inside its season and of its length; none in winter,
  none between showers, none in a dry year, hard at each shower's middle; every year's its own; none with a season shown; the layer
  only while it rains with the tick on, hidden at once with it off; every uniform declared; a drop's life whole into the clock.
- **`cloud frame:`** whole at the farthest zoom, never rising as the view closes, strictly between at one step, 0 from two steps in
  and at the closest; the layer shown only then with the tick on, hidden at once with it off; every uniform declared.
- ⚠️ **No probe draws a frame (D340):** how they look — the V, the leap, the streaks, the clouds — is the window's evidence (§8).

**Red-checked (D326)** in a scratch copy of the view, refreshed from the worktree each batch with the hook taken out — the worktree
never mutated: **29 mutants, 29 red** in the end, each on its own line's fault text. Birds: spring's geese flying south, the V
ahead of its leader, the skeins' cap lifted, the flocks' cap lifted, the crows' cap lifted, winter's flocks busier than summer's, a
flock settling anywhere, crows out of the harvest, crows on the woods, the homes found on any ground (also reds `fish jumps:`), the fish's
homes on any ground, the homes rebuilt only while the land is still, never rebuilt, the box of the view ignored. Fish: winter as
busy as summer, the cap lifted, a leap too long. Rain: showers in a dry year, showers in winter, the shower's height halved, the
layer shown with the tick off, rain with a season shown, every year's showers the same, the layer not hidden with the tick (also
reds `cloud frame:`), a uniform renamed in the shader. Frame: six steps deep, the fade reversed, the layer shown at every zoom, a
uniform renamed in the shader. ⚠️ **Two zeros on the first run, both fixed and then red:** the skeins' cap lifted stayed green —
a valley the probe's size never holds more than four skeins in view, so the cap never bound; it is now asked over a strip 600 tiles
wide and must be reached (15 skeins with it lifted). The kept homes rebuilt only when the land had *not* changed stayed green — the
probe's world had moved from generation 0 to 4 since the homes were first kept, so the inverted test kept stale homes that happened
to match; the probe now asks at a generation of its own, twice the same and once new (`SkyHomesAt`), without touching its world's
land, and a further mutant (never rebuilt) is red too. **The look scores zero by design** — the V's strokes, the leap's arc, the
streaks, the clouds' paint: no probe draws a frame (D340); the window is their evidence (§8).

## 8. Seen, and measured

**Seen** in a window on a `cp -rp` copy of Joe's `ravenscar-pine-timber-15` (quicksave, Winter Y70, tick 33569; the season shown
through A189's preview) through a temporary uncommitted hook (`D:/Projects/brushes/skies/`, outside git): the V crossing; a flock
lifting off and settling; crows lifting and resettling on the fields; a leap, its splash and its rings; rain over the village with
every building legible; the frame at the farthest zoom and one, two and three steps in. GIFs and stills `skies-*` in the
coordinator's notes folder. **The window changed three things the probe could not see:** the small birds were too small and the
rain nearly invisible at first (both made larger and darker), and one step in the frame lay over the map as a haze (it now retreats
to the edges as it fades).

**fps** — the same copy, 1600×1000, vsync off, 8 s a run; art's `HEAD` (`934b345a`, *before*) and this build (*after*) run turn
about, twice each, so both met the same load; *winter* is the save's own season (few birds, no rain), *worst* shows autumn (geese,
crows, flocks) with the rain forced on in *after*. Mean frame time, ms:

| | 30.5 px a tile, 1× | 30.5, 20× | the farthest zoom (13.3), 1× | 13.3, 20× |
|---|---|---|---|---|
| winter, before | 76.8 · 76.5 | 92.5 · 88.5 | 91.5 · 91.4 | 130.3 · 127.1 |
| winter, after | 74.9 · 77.0 | 90.3 · 91.4 | **99.0 · 99.2** | 129.1 · 129.6 |
| worst, before | 76.6 · 72.9 | 88.4 · 87.2 | 91.9 · 89.3 | 129.6 · 130.8 |
| worst, after | 76.1 · 74.4 | 88.8 · 87.0 | **97.8 · 97.2** | 129.1 · 128.9 |

**At play zoom nothing moved** (within the runs' own spread, ±2 ms), birds, fish and rain included, at 1× and 20×. **At the
farthest zoom at 1×, about 7 ms more** (91 → 98) — the cloud frame's shader, the same in winter and the worst case; at 20× the
frame is the sim's and it does not show. ⚠️ The game itself runs at about 13 fps on this save and window on this machine, before
and after alike. **After these runs** the frame's shader was made to skip its fine noise, its tooth and its ink beyond the clouds'
own edge, where it drew nothing anyway (§5; the output is unchanged — beyond that edge the body and the ink are both 0, as they
were) — ⚠️ **that saving is not measured:** Joe's second monitor had gone off, and a window may not open on his primary (his
rule), so the 7 ms is the frame's cost at most.

⏸️ **With the rain and the frame taken out (A521)** the table's *after* rows are no longer this build. Play zoom stands: nothing
moved with all four in, so nothing moves with two. The farthest zoom's 7 ms was measured with the frame in — the birds, crows and
fish are drawn there too (13.3 px a tile is over their 12 px floor), so how much of it went with the frame is **not measured**
(one screen, no window).

## 9. The picks — the art lane's, Joe's to overrule

⏸️ Picks 1, 2 and 4 (the rain and the frame) are on hold with them (A521); the rest stand, his to overrule.

| # | The pick (⭐ recommended, built) | Passed over |
|---|---|---|
| 1 | ⭐ **Rain from the calendar and the world's seed** — a few showers a season, none in winter, **none in a dry year** (§4.1) | A *"raining now"* fact in the sim: the systems lane's, hashed state and a determinism question, for a picture that waters nothing |
| 2 | ⭐ **Light rain:** pale streaks with a cool ink edge, rings where drops land, a 6% veil at the height | A grey wash darkening the map (it costs the legibility the brief protects); a heavy downpour |
| 3 | ⭐ **Geese north (up the map) in spring, south in autumn**, a V of 7–11, a few skeins a season | Skeins any way at any time; one flight direction all year (the season would not read) |
| 4 | ⭐ **The cloud frame two zoom steps deep** — whole at the farthest, about half one step in, gone two steps in | The farthest zoom only (it would pop on the first wheel turn); three steps (it would reach a play zoom) |
| 5 | ⭐ **Fish the same everywhere on the water** (the sim keeps none, §3) | More jumps in deep or wide water: a richness the view would invent, which the brief ruled out |
| 6 | ⭐ **Small birds and crows only from 12 px a tile; geese at every zoom** | Every bird at every zoom (specks, noise at the farthest) |
| 7 | ⭐ **Crows from autumn's first days into winter's first half, on fields only** | Crows all year (they would stop saying *harvest*) |
| 8 | ⭐ **On the people's clock** (capped at 1.5×, still while paused) | The game clock: geese streaking across in a second at 20×, rain lashing |
| 9 | ⭐ **A duck flight a minute in view, all year** (§2.4; built first at twice that, which in winter was as often as the small birds) | By the season; the pair away for days |

## 10. Limits and seams

- **Rain is not weather in the sim.** A shower waters nothing; a crop is not helped, a road not muddied, nobody shelters. Making it
  a sim fact is the systems lane's call (it would be hashed state).
- **Fish are uniform** on the water (§3): no richer pools.
- **Crows glean only where fields are,** so a valley with no fields has none (the probe's own valley has none; Ravenscar's do).
- **The small birds are small.** At play zoom a flock is a few dark strokes flitting between crowns; over a dark canopy they are
  easy to miss. Deliberate (they must not compete with the people), and the easiest thing here to make bigger.

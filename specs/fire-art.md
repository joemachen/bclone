# W8's pictures, fire — burning, burnt, scorched, the at-risk mark and the moment's face (A383)

> **Status: ✅ BUILT (A385, 2026-12-02; §6), ITS TRANSITIONS SMOOTHED (A386, §7), PLAYED AND ⭐ MERGED INTO `main` AT JOE'S WORD (A389, 2026-12-03, *"Merge"*), ⬆️ PUSHED AT HIS WORD (A390, *"Push"*). His picks A383 (*"proceed. ill review in game."*), the two-phase burn A384 (*"Yes, 1 + 2 days"*).** Owner: Joe + Claude Code, the art lane (CLAUDE.md *Two tracks*),
> branch `art`. `fire-and-blight.md §8` is the ask and `§11` the names as built. Mocks: `D:\Projects\brushes\w8\fire\` — sheets
> `fire_1_burning_day.jpg` … `fire_6_face.jpg`; `code\` a scratch `git archive` of `slice/w8-fire` merged with `main` (the
> merge-tree `07526b70`, its two clashes settled in the copy by `resolve.py`) with the mock painter `VillageMap.FireMock.cs` wired
> by `hook.py`; `ZzFirePose.cs` the posed copies of his `fire-hollowmere` / `fire-hollowmere-well`; `paint_fire.py` and
> `paint_fire_faces.py` the paintings. **His in-game review before the build:** `play_fire_mock.bat` there runs the scratch game,
> the picks switched on, on copies of his two fire saves (his saves folder is never opened).

## 1. What is there today (D1021's stand-ins, on the slice)

`VillageMap.DrawTheFire`, on the heaps' layer — **over the canopy** (D1012's trap again) and **by the tile** (`CoveredTiles`), so
the squares sit off the drawn building (a building is drawn at its own position, 0.8 of its footprint, turned): a small orange
triangle on every hearth at risk; a burning building an orange wash with two strokes; a burnt one charcoal with a cross, **over its
roof, which is still drawn as a ruin fallen in by age** (closed, dashed); a scorched one a 45 % soot square. `MomentGlyph`'s `Fire`
case (a flame over charcoal); `moments/fire` on `ArtAwaited`.

## 2. What was measured on the posed copies (`ZzFirePose.cs`)

- `fire-hollowmere`: the smithy and the workshop at risk from Spring d1; **the fire at Summer d26** (tick 40540): smithy 1 burns,
  workshop 1 against it catches. **The burning picture lasts one game day = 4 ticks ≈ 5 s at 1×.** Burnt from Summer d28; the
  workshop raised by Fall d11, the smithy by Fall d19. Both rebuilds run under the burnt mark (the site holds the footprint).
- `fire-hollowmere-well`: one hearth at risk (the bakery); the smithy **put out** the same hour, **scorched**, mended by Fall d3.
- A posed arm burnt one more building of each size by the sim's own `StartAFire`: **1×1, 2×1, 2×2, 3×2** all draw from one
  painting each. No wooden house was lit (Hollowmere's are stone or the size was taken).

## 3. ✅ Joe's calls — all as recommended (A383)

1. **The burning day: A — painted flames along the roof's ridge and a dark smoke column**, the roof sooted under them, and
   ⭐ **the fire gives off light** (Joe, mid-mock: *"and the fire should give off light in night mode"*): a wide warm pool on the
   ground round it (2.8 tiles; 1.8 put out), faint by day, strong by night, drawn before the roof so walls and yard are lit; a
   glow on the building itself. Moves gently: the smoke rises and drifts (the chimney's puffs, bigger and darker, a 6 s rise), the
   flames sway slowly; **no flicker, no pulse** (§1.2). *(B, smoke and glow without flames, not taken.)*
   - **1b. The smoke goes on, thinning, for two days after the fire is out** — so a fire a player looked away from is still
     seen. View only (the mark's `AtTick`).
   - ⭐ **1c. Longer, in two phases (A384, Joe after playing the mock: *"the fires should take longer to burn down. and id like
     to see 2 phases of burning down/being destroyed"*; on the proposal, *"Yes, 1 + 2 days"*).** **Phase 1, 1 day — the roof
     ablaze**: as call 1 says, the roof standing under its flames. **Phase 2, 2 days — the roof fallen in, its frame burning**:
     no roof; the char (call 2) with its timbers aglow in patches (`embers_<size>`, the same timbers as the char's), low flames
     standing among them, the heaviest smoke (two columns), the light lower and redder; flames, glow and light die down through
     the two days. Then out, the smoke trailing (1b). **On screen 3 days ≈ 16 s at 1× (was one day, 5 s).** ⛔ **Cut short the
     moment the rebuild is started** (`ConstructionSite.WorkDone > 0 || TotalDelivered > 0`, both public) — a builder never works
     inside a fire. Measured on `fire-hollowmere`: the first goods reach the rebuild at day 4½, work at day 9½, so the full three
     days show there. **A fire put out by a well: phase 1 only, one day.** **The sim is unchanged** — the building is closed,
     emptied and its family taken in at the hour it catches, as D1021 built; only the picture lasts.
2. **Burnt: A — the roof's charred skeleton** (the ridge beam, its rafters, some burnt through or broken short) on charcoal with
   ash blooms and ember stains, the wall footings round it solid with one break. **No roof at all** — so it can never read as a
   ruin fallen in by age, which keeps its roof and wears a dashed edge (`building-condition.md §6`). Laid over the whole footprint
   (1/0.8 of the roof's size), turned with the building, **in the roof's own place in the roof pass — under the canopy** like
   the roof it replaces. One painting per size: 1×1, 2×1, 2×2, 3×2 (`char_<w>x<h>`). *(B, an ash wash, not taken.)*
3. **Scorched: the strong soot** — soot laid over the roof at the end the sparks caught, streaking from it. ⚠️ It reads weakly on
   a dark slate roof (the smithy's); the card's line carries it there.
4. **At risk: A — a small flame on a parchment seal at the roof's top-right corner** (13–30 px). A note about the building, not a
   fire happening; no ring, outline or tint, so it reads as neither a selection nor a zone. Over the canopy, as a mark must be
   seen. *(B, the bare flame, not taken: it is the shape of a real fire, which shows the same summer.)*
5. **The face: A — a thatched house, flames from its roof, smoke above** (`moments/fire`, 104, the woodcut look of the dry
   year's and blight's). One face for both moments, burnt down and put out. Off `ArtAwaited` once painted.
6. **Snow:** if a rebuild runs into winter, **the char takes the snow** as the ground does (a pale wash at the snow lying, the
   timbers through it) rather than standing black on white.
7. **His OK for the files outside the lane's table** (HANDOFF 🅿️ ART): `VillageMap.Roofs.cs` (two hooks in
   `DrawPaintedBuilding`), `VillageMap.cs` (`DrawTheFire`'s stand-ins out, the mark kept in the heaps pass),
   `Main.UiIconsProbe.cs` (`moments/fire` off `ArtAwaited`), a new `VillageMap.Fire.cs` and its probe; the paintings under
   `textures/`.

## 4. How it will be built (after `slice/w8-fire` is in `main`)

- `git merge main` into `art` first. The fire slice and `main` clash in two files (measured by `git merge-tree`):
  `Main.UiIconsProbe.cs` (the awaited list and the checks) and `VillageMap.cs` `DrawHeaps` (the slice still calls the dry year's
  and blight's stand-ins, which `main` deleted). Systems merges first; whichever lands second settles them.
- **`VillageMap.Fire.cs`** (new): the burnt char and the scorched soot **as roof pieces in the roof cache** — the signature gains
  the building's fire state (none / burning / burnt / scorched), so a change lays it again once and nothing is rebuilt per frame
  (CLAUDE.md's rule). Per frame, only while a mark is burning or its smoke trails (≤ 3 days a year): the flames, the glow, the
  light pool and the smoke, from the kept puffs. The marks: one quad per hearth in `HearthsAtRisk` (the sim's derived index).
  Which mark stands where: a dictionary from the mark's site to its state, kept on `FireMarks` changing (its count and last
  `AtTick` are the honest counter), not searched per roof.
- **Paintings** (`textures/buildings/fire/`): `char_1x1|2x1|2x2|3x2`, `soot_*`, `flame_0..2`, the seal mark; the face
  `textures/ui/icons/moments/fire.png`. Each with its `.import` (HANDOFF art trap 2).
- **Tidy found in the mock:** the burnt building's door notch and its rebuild site's outline (A53, white at night) still draw over
  the char; at night the burning roof's ruin edges go white. The build draws the door only on a standing building, and keeps
  the site's dashed outline (it is the rebuild — A53's purpose) but under the char's edge.
- **The probe** (`VillageMap.FireProbe.cs`, art's own line `fire pictures:`): a burnt mark lays no roof faces and the char's
  pieces; a scorched one lays the roof and soot; a burning one draws flames and the light; the char under snow; the seal per
  hearth at risk; the roof cache not relaid on a frame with no change. Red-checked, the reds counted (D326).
- **Checks:** all four (CLAUDE.md, D846's suite rule against `main`'s tip).

## 5. For the systems lane

No new seam is needed: `FireMarks`, `HearthsAtRisk`, `RepairSiteAt`, `TicksPerDay` and `MomentMark.Fire` are enough. ⚠️ The
stand-in `DrawTheFire` leaves when this builds.

## 6. As built (A385)

- `main` (fire, D1023) merged into `art` first — clean (the two clashes §4 named were settled on `main`).
- **`VillageMap.Fire.cs`.** Two hooks in `DrawPaintedBuilding`: before the roof, `FireOnTheBuildingAt(at)` → `DrawTheFireUnderTheRoof` (phase 1's light on the ground; phase 2's char, embers, light, low flames and smoke; burnt's char, snow and trailing smoke — **true = no roof**); after the roof runs, `DrawTheFireOverTheRoof` (phase 1's soot, glow, ridge flames and smoke; scorched's soot laid twice). A roof ablaze is drawn not fallen in (no ruin edges at night). Pure: `FirePhaseOf`, `FireOutAt`, `TrailingSmoke`, `FireSizeOf`, `FireSealPixels`, `TopRightOf`.
- ⚠️ **Not as §4 planned:** the char, embers and soot are **textured quads drawn in the roof pass**, not pieces laid in the roof cache — a quad a frame is drawing, not deriving; the burnt building's roof cache simply goes unseen and is forgotten. What *is* derived is kept: **the fire sites** (each mark's place, size and rebuild) found again only when the marks, `StandingGeneration` or `BuildingGeneration` change, matched per roof by distance among the handful there are (none most of the year); **the seals** placed again only when `HearthsAtRisk` is a new set (the sim builds a new one each time it is stale).
- **The sites:** a rebuild's or a repair's site is not drawn while its fire burns (phases 1–2), nor dashed through the canopy; once out it draws as every site does — over the char, **white at night** (A53's purpose, the rebuild rising; not put under the char after all). No door over the char: its walls' break is the doorway.
- **`VillageMap.cs` `DrawTheFire`:** the seals (with the watercolour on or off); D1021's tile stand-ins only with the watercolour off (the flat map has no roofs to paint on). `FireRisk` / `FireBurnt` stay for `MomentGlyph`.
- **Paintings:** `textures/buildings/fire/` `char_` / `embers_` / `soot_` `1x1|2x1|2x2|3x2` (128 px a tile), `flame_0..2` (96 × 160), `risk` (64); the face `textures/ui/icons/moments/fire.png` (104, fire-a), off `ArtAwaited`.
- **Probe** `fire pictures:` (`VillageMap.FireProbe.cs`, chained to `ThePaintedBuildingsHold`): the 16 paintings, the size table, the phases, the trailing smoke, a mark posed on the founding's store (found once, on its own roof only, the roof gone in phase 2, a scorched one's standing), the seals (once an index, the store's and a bare tile's, the clamp, the corner). **Red-checked: 12 mutants, 12 red**, only the fire line ⛔. Not headless (D340): the flames, light, snow and the hidden site are the renders' — `D:\Projects\brushes\w8\fire\fire_8_built.jpg`.
- **Four checks:** suite skipped — no sim, data or test file differs from `c8a4d8e8` (its suite 2656 / 0 / 5); view build 0 warnings; probe 238 lines, 203 ✅, 0 ⛔, bar 110, `done.`; goldens 466, none moved.

## 7. Smoothed (A386, Joe: *"the transitions feel abrupt. is there a way to smooth them?"*)

- **One look, no phases in the code:** `FireLookOf(days, scorched, rebuildStarted)` gives every part a weight 0–1 on an eased ramp (`FireRamp`, a smoothstep, so no edge shows at either end). Burnt down: caught 0–¼ day; the roof drawn at a falling alpha over the char ¾–1¼ (`DrawRoofRuns` at `alpha × Roof`), the ridge flames sinking and the warm light going with it; the embers and the red light dying 1–3; the low flames coming up 0.9–1.3 and each dying at its own time before day 3 (`LowFlameLeft`); the smoke heaviest at the fall, 0.65 at day 3, gone by day 5; the second column thinning 2¼–3; the site fading in 2½–3 (its fill, edge and the canopy's dashes at that alpha). Put out: caught 0–¼, out 0.6–1, the strong soot's second layer 0.6–1.2, its smoke gone by 1½, its repair's site 0.8–1.2. A rebuild started puts it at day 3 (1¼ put out).
- **Between ticks:** the days carry the map's `_alpha` (the share of the way to the next tick), so the picture moves every frame, not a quarter-day at a step.
- **Probe:** the look on the days named here; **no cut** — every part sampled every 0.01 day from the catch to day 6 moves no more than 0.08 a step (the steepest ramp, a quarter-day, moves 0.06); the low flames gone by day 3; half a tick on is half a tick's days. Red-checked 16 / 16.

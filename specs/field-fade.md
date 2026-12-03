# The fields' fade (A387)

> **Status: ✅ BUILT ON `art`, UNMERGED (A387, 2026-12-02) — ▶️ Joe plays it with the fire (A385/A386) and says merge.** Art
> lane, branch `art`. View only: no sim, data or test file changes. Joe, having seen the fire's transitions smoothed (A386):
> *"same thing happens with the blight crops transitioning to spring and should be reviewed across all crop transitions, tree
> transitions, etc"*.

## 1. What was found

A review of every season and crop transition the map draws (2026-12-02):

- **Cut at a stroke, on the fields' layer** (all fixed here):
  - **Sown** and **reaped**: per tile, as the farmer works.
  - **Ripening**: every sown tile in the valley turned gold in one frame at the autumn turn. `CropStageAt` crossfades the
    painting *of* a stage over the season, but the stage itself flips with the terrain.
  - **Blight**: blackened at the harvest and cleared at the frost, every tile in one frame. This is the cut Joe saw.
  - **Withered**: appears and clears the same way.
  - **Parched**: steps 0.6 → 1 at the summer turn, then gone at a stroke as each tile ripens.
  - **The withered and blackened patches' edges**: these appear and vanish with their patches.
- **Already blended:**
  - The trees' seasons and sway (A197), and the grass's tint.
  - The deposits by season.
  - The ground's fade (A300).
  - Snow, night, smoke, lamps and sails.
  - The paths (A169).
  - The fire (A386).
- **Cut, and not touched here** (§5).

## 2. The fade

- **Each trace remembers every field cell's look:** its stage as drawn, its crop (sown or ripe only), and its dry mark. The dry
  mark is one of withered, blighted or parched; parched applies only where it is laid, outside a well's circle. The fields are
  traced again whole whenever anything they draw from changes (`TraceTheZonesIfTheyMoved`, keyed on the terrain, zone, building
  and dry-state counters).
- **A changed cell is laid again as it was, over the new, fading out over 4 ticks** (one game day, ≈ 5 s at 1×; eased, a
  smoothstep). A cell's look counts as changed only if the cell is in both traces and its look differs. A cell newly painted
  into a field, or erased from one, is the brush's and is not faded.
- **The old cells are cut once, at the trace,** by `ZoneOutline.ClipToCells` against the field's own traced fill, exactly as a
  stage is (D362). The parched look is cut by the wells' circles as it was laid. A frame only reads the clock and lays them
  (CLAUDE.md: nothing derivable rebuilt per frame).
- **Unchanged cells are never laid twice.** A watercolour wash laid twice is darker, and it would pulse.
- **A change mid-fade starts a fade of its own; the older ones keep their clocks.** The fades are laid newest first, so an older
  fade lies over a newer one, as it did the frame before the newer began. Each cell therefore shows exactly what it showed a
  frame earlier, and nothing jumps.
- **The withered and blackened edges crossfade** (the old out, the new in) over the same 4 ticks, whenever the count of withered
  or blighted tiles changes.
- **The clock is game time** (`Tick + _alpha`): a pause holds a fade, and the game's speed scales it.
- **A new or loaded world snaps,** with nothing fading.

## 3. The parched share, with no step

`ParchedShare` now reads the calendar itself (`SeasonRawAt`, no hold), not `TheYearAt`'s held season:

- **Spring:** none through its first two thirds, then creeping in to 0.6 by its end.
- **Summer:** on up to whole over its first sixth (a smoothstep), then whole to its end.
- **After summer:** none. Each tile ripens at the autumn turn and the fields' fade carries the parched look out with it.

## 4. Probe

**`field fade:`** (`VillageMap.FieldFadeProbe.cs`) checks:

- **The curve:** 0, ½ and 1 at 0, 2 and 4 ticks, with no step bigger than 0.005 in a hundredth of a tick.
- **The diff:** only cells in both traces with a changed look, grouped by the old look.
- **The trace:**
  - A trace with no field change starts no fade.
  - A finished fade is pruned at the next trace, and one still under way is kept.
  - A new world snaps.
  - If the valley has a field, one of its cells posed blackened starts a fade holding its old look.
- **⚠️ The live pose scores zero today:** the founding valley has no field, so no cell can be posed. It is kept, and the line
  says so.

**`dry year art:`** (c) checks the share's anchors on the calendar, and that it never moves more than 0.005 in a thousandth of a
season through spring and summer.

**Red-checked:** 9 mutants, 9 red, each by its own fault:

- The fade made a step.
- The fade made too short.
- New cells faded.
- Cells grouped by their new look.
- Fades never pruned.
- A fade started with nothing changed.
- A new world keeps its fades.
- The summer step put back.
- Spring read on the held clock.

**Not guarded headless:** what is drawn, and in what order (nothing draws headless, D340). Joe's eye is the check.

## 5. Still cut, for Joe to call

- A building finishing: its site goes and the building appears.
- An empty house's alpha, 1 → 0.25.
- The cemetery's colour, which follows the season's name.
- A yard's or pile's level.
- A deposit mined out, and berries picked.
- The green circle round a well.
- A bridge.
- Trees when the painted trees are off.
- The trees' snow and the ground's snow, which run on different clocks.
- **Condition is stepped on purpose** (D556).

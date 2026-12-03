# W8's pictures, blight — the blackened tile at the harvest, the warning's face and the chip (A379)

> **Status: ✅ BUILT (A380), PLAYED AND ⭐ MERGED INTO `main` AT JOE'S WORD (A381, 2026-12-02, *"Played, merge"*), not pushed
> (§6 is the record).
> Specced A379 (*"All as recommended"*, typed in the art session).** Owner: Joe + Claude Code, the art lane (CLAUDE.md *Two tracks*), branch `art`, claimed A378. `fire-and-blight.md §8` is
> the ask; the systems lane built blight with stand-ins (D1017) and merged it (D1018). Mocks: `D:\Projects\brushes\w8\blight\`
> (sheets `1_blackened_tiles.jpg`, `2_face_and_chip.jpg`, `3_tiles_up_close.jpg`; `game\` a scratch archive of `art` at
> `4965723e` with `hook.py` / `hook2.py`; `ZzBlightPose.cs` the posed copies of his `blight-millbrook`; `build_blight.py` and
> `paint_blight_faces.py` the paintings).

## 1. What is there today (D1017's stand-ins)

- `VillageMap.DrawTheBlight`, called from `DrawHeaps` — **the heaps' layer, over the canopy and the roofs**: a rust square with three
  black strokes on every tile of `SimWorld.BlightedTiles` in a blight year's autumn. The same trap drought's squares fell into (D1012):
  on his Millbrook's barley farm they cover the trees, and a square sits out on the stones under the canopy; on the wheat farm they
  poke past the field's curve onto the bank.
- `MomentGlyph`'s `Blight` case (a rust field and black stalks), `moments/blight` on `ArtAwaited`.
- The strip's chip: the dry year's own label (D1016, *one chip for both*) — *"Blight coming"* / *"A blight year"*, muted, and since
  A377 **no picture** in a blight year (the dry year's sun is the dry year's).

## 2. Joe's picks (A379, *"All as recommended"*, from the three sheets)

1. **The blackened tile — A, standing black** (`textures/crops/_ground/blighted.png`): the crop still standing in its rows,
   blackened — upright stalks, the heads bowed and black, rust-orange pustules on them — over a dark rust earth. Unlike drought's
   withered tile (pale brown stalks **lying** on cracked earth) in colour **and** in shape; reads at night and further out.
   *(B, each crop's ripe painting gone to rust, was too near the withered brown at a distance.)*
2. **Laid as the withered tiles are (A374)**: on the fields' layer — under the canopy and the roofs, under the snow, tinted by the
   night — cut from the field's own traced fill, by the tile (its square inside the field, the field's curve at the fence), its edge
   pooled a little darker. Countable.
3. **The warning's face — A**: two ears standing gold beside two bowed black with rust on them — the warning's own words, *one crop
   blackens, the other stands* (`icons/moments/blight.png`, 104 master, the woodcut look of A100/A101 and the dry year's).
4. **The chip — a small black ear bowed over, rust on it**, beside the words (`icons/alerts/blight.png`, 20 logical, 80 master):
   *"· [ear] Blight coming"*. The dry year's sun stays the dry year's: one icon slot, its picture by which year it is.
5. **The files** — outside the lane's table, his OK: `VillageMap.cs` (`DrawTheBlight` and its call gone — its colours stay for
   `MomentGlyph`'s fallback), `VillageMap.DryYear.cs` (the blighted fills and the cache key), `VillageMap.Still.cs`, `Main.cs` (the
   chip's picture in a blight year), `Main.UiIconsProbe.cs` (`moments/blight` off `ArtAwaited`; the chip's check).
6. **Nothing before the harvest.** The doomed crop shows nothing through spring and summer — the chip and the farm cards carry the
   warning. Rust on it earlier would need a sim seam (which tiles crop rotation holds is the sim's hash), so it is not proposed.

## 3. How it is built

- **`VillageMap.DryYear.cs`** learns blight beside the withered: `KeepTheDryYear` keeps the blighted cells' fill (stage `blighted`,
  crop 0) and their traced edges, and runs while a dry year is under way, tiles lie withered **or tiles lie blighted**. The fills
  carry their stage (`parched` / `withered` / `blighted`); `LayTheDryYear` lays each at its share and pools each kind's edge.
- ⛔ **Nothing derived per frame**: the cache's `DryState` key counts the blighted tiles too, so the fills are rebuilt once when the
  harvest blackens them and once when the frost clears them.
- **The chip**: one icon slot, `alerts/blight` or `alerts/dry-year` by the year, swapped only when the year's kind changes.

## 4. Guards (the probe; red-checked, D326)

- `dry year art:` (map) learns: the blighted painting loads and is its own (not the withered); a tile posed blighted moves the cache
  key; with no blight nothing blighted is kept.
- `blight:` (strip): the chip's icon shows in a blight year **with blight's picture**; `dry year:` with the dry year's.
- `ui icons:`: `moments/blight` painted, off `ArtAwaited`; `alerts/blight` at 80.
- Draw-time only, written down as zeros: the blighted geometry on a real field, the layer's order under the canopy.

## 6. As built (A380, 2026-12-02) — merged into `main` (A381)

- **The tile**: `textures/crops/_ground/blighted.png` (1024, seamless, mipmapped), the kit's `paint/_ground/blighted-a.png`.
  `VillageMap.DryYear.cs`: `KeepTheDryYear` runs while a dry year is under way or tiles lie withered **or blighted**; the blighted
  cells are a field's cells whose tile is bare `Field` and in `BlightedTiles`, kept by `KeepBare` as the withered are (the field's
  traced fill clipped to the cells, crop 0, their own traced loops for the edge). `_dryFills` carries each fill's stage name; the
  laying loop takes the parched share for `parched` only. `_blightedEdges` beside `_witheredEdges`, cleared and copied (`Still`)
  with them; `BlightedEdge` `#1c1008` α0.3.
- **The cache key**: `DryState` = dry year + 2 × withered + 65536 × blighted. ⚠️ The frost clears `BlightedTiles` with no terrain
  change (the tiles were bare `Field` already), so without the blight's term the black tiles would be drawn until something else
  moved a counter.
- **Gone**: `VillageMap.DrawTheBlight` and its call in `DrawHeaps`. `BlightedField` / `BlightedCrop` stay — `MomentGlyph`'s face
  when `moments/blight.png` is missing.
- **The face**: `textures/ui/icons/moments/blight.png` (104), the kit's `blight-a.png`; `moments/blight` off `ArtAwaited` (the
  list is empty now).
- **The chip**: `textures/ui/icons/alerts/blight.png` (80). `Main.Refresh` swaps the slot's picture only when the year's kind
  changes (`_dryYearIconIsBlight`), before the words' visibility is set; `DryYearIconShows` is *with its words, when painted*.
- **Guards**: `dry year art:` (a2) the blighted painting is `/_ground/blighted` and not the withered's; (d) no dry year and no
  blight, nothing kept (fills, both edges, the key); (e) a tile posed into `BlightedTiles` moves the key and taking it back
  restores it. `blight:` the chip's icon shows with `alerts/blight`; `dry year:` with `alerts/dry-year`. `ui icons:` checks
  `alerts/blight` at 80. Red-checked 6 / 6 (D326), two probe runs: the blighted painting made the withered's, the key's blight term zeroed, a blight year's chip left on the sun and the chip's file moved away — `dry year art:` ⛔ twice, `blight:` ⛔, `ui icons:` ⛔ (*no file for alerts/blight*); something blighted kept with no blight and the chip starting on the ear — `dry year art:` ⛔ and `dry year:` ⛔.
- **Checks**: Suite skipped: no sim, data or test file differs from `main`'s tip `4965723e` (D846; its suite 2637 / 0 / 5, D1017); view build 0 warnings; probe 234 / 199 ✅ / 0 ⛔, bar 110, tile centres ✅, new game ✅, `done.`, no Godot left; goldens 466, unchanged.

## 5. Joe's play

`.\run.bat` from the art worktree; his `blight-millbrook` (*Millbrook — Fall, Year 41*) tells the blight at Winter's first day and
blackens the wheat at Year 42's harvest.

# Three painted versions of a building (A609–A611)

> **Status: 🔨 seventeen kinds built, each in three versions, in its own roof and in slate and tile. In `main`: the cabin, the cottage, the
> manor, the woodcutter's hut and the library (A609, `cc5c9d7d`), the builder's hut, the granary, the warehouse, the forager's and the
> forester's huts and the farmhouse (A610, `2f1b1a90`). On `art`, NOT MERGED (A611, 2026-12-24): the fisher's and the hunter's huts, the
> school, the smithy, the tailor's and the carpenter's workshop. The other repeated kinds follow, three each.**
> Art lane, view only: nothing in the sim, `data/` or `tests/` changes. With the watercolour tick off the map draws as it did.

## 1. What Joe asked, and what he chose

*"occasional buildings: 3x versions"* (A602), *"start building the building variant mocks too"*; at the first five kinds' sheets (A605):
**"i love them all. yes, use all three versions. yes the otehr repeated buildings should be mocked the same way"** (A607); and for the
night of 2026-12-23: *"i trust the artwork, so push it all through and ill review when i wake up"* (A608).

| | A | B | C |
|---|---|---|---|
| **Cabin** (thatch) | the plain gable | an L, a wing to the back | half hipped, a lower room at the end |
| **Cottage** (shingle) | two dormers to the lane | a T, a wing to the back | two gables across, side by side |
| **Manor** (slate) | the upper storey | a U round a court at the back | a leaded flat, three dormers a side |
| **Woodcutter's hut** (shakes) | a pyramid | a gable and a boarded lean-to | a gable and a porch to the yard |
| **Library** (blue slate) | hipped, a glazed lantern | a tall hall across a low range | a range and an eight-sided reading tower |
| **Builder's hut** (shakes) | a pyramid | a gable, a small gable to the front | a gable and a boarded lean-to to the yard |
| **Granary** (thatch) | hipped | a long gable, a gable to the front | two eight-sided barns joined |
| **Warehouse** (shingle) | hipped | a long gable, its vent raised | three gables side by side |
| **Forager's hut** (turf) | hipped | a gable | eight-sided |
| **Forester's hut** (turf) | hipped | a gable and a boarded lean-to | an L |
| **Farmhouse** (thatch) | hipped | an L | a long gable, a lean-to at the back |
| **Fisher's hut** (blue boards) | hipped | a narrow gable | an upturned boat |
| **Hunter's hut** (shakes) | a pyramid | a gable | an L, a boarded lean-to in its corner |
| **School** (shingle) | a long gable | a gable to the front | hipped, two glazed lights |
| **Smithy** (blue slate) | a gable | a hipped forge to the back | a gable and a lower wing |
| **Tailor's** (green tile) | a gable | a gable, a long north light of glass | two gables side by side |
| **Carpenter's workshop** (shakes) | a gable | a gable, a boarded lean-to at the back | a cross gable |

## 2. The rules

1. **Shape alone tells versions apart.** Slate and tile mean *it will not burn* (7H); dull and dark mean *worn* (D556). No version may use
   either to be different.
2. **The version comes from the ground** (`VersionOf(GridPos)`), never from a number in the sim: a house's number is its family's, a house
   outlives a family, and a site's number is not the finished building's. So it is the same for life, whoever lives there, from the first
   footing to the ruin, and after a save. **Nothing is saved and nothing is hashed**; an old save opens with its versions chosen.
3. **It is worked out once,** as the building is laid, and kept with it (`CachedRoof`, `_siteFrames`, `_fireShapes`) — never a frame.
4. A home is laid either way round (`LaidMirrored`, its ground's too); a building with a yard beside it turns to its yard; one whose yard is
   a strip before its door (the library, the granary, the warehouse, the farmhouse, the forager, the forester, the fisher, the school) turns with its door. **A home's front is the plan's front whatever wall its door is on:** a door moved to the back moves the step, not the roof.
5. **A kind with no version, or a drawing given no ground, draws exactly as before.**

## 3. The files

`src/Kith.Game/textures/buildings/versions/`: a sheet a version (`cabin_a.png`, `cabin_a_slate.png`, `cabin_a_tile.png`; the manor, the
library and the smithy are slate already, so they have a tile sheet and no slate one) and one `<kind>.json`. **The tailor's own roof is green tile, so it has a red tile sheet too:** a roof
laid anew in roof tiles is `RoofLook.Relaid`, and `ShapeOf` asks for the roof tiles' sheet, not its own. A sheet holds the painted roof with its inked
eave, the pen's hatching, the upper storey or dormers, the chimney, and a white block, at **128 px a tile** (the closest look is 48). The
json holds the shape: the faces, each with the way it looks; the eaves; the walls under them; three shadow washes; the ridges, hips,
valleys and rafters; where the chimneys stand. **Mipmaps must be on in the import** — Godot's default is off, and the probe says so.

Made outside the repository, in `D:\Projects\brushes\variants\`: `plans.py` (the roof plans) → `paint.jsx` (Photoshop, by
`paintqueue.py`) → `export.py <kinds>` (the sheets and the json, into the folder above).

## 4. How it is drawn (`VillageMap.Shapes.cs`)

- **The roof** — the painting laid whole for its eave, then each face lit by the way it looks once the building is turned, hatched in shade
  (`ShapeRoof`). The painting's colour becomes the building's by a tint, so wear dulls it; **a warm painting keeps half its warmth as it
  dulls**, or the silver shakes among the brown turn blue and read as slate.
  **Turf, and the tailor's green tile, are dulled by a wash** of its worn colour over the painting (`WearOver`): a tint can only darken a green, and turned its boards pink.
- **A ruin** — no inked eave; the broken pen line runs round the version's own outline, its
  dashes carried round a bend (the boat's: each side is shorter than a dash, and it came out whole).
- **A site** — A565's five stages on the version's own walls: footings, posts, plates and braces, ridges and rafters, then its own painting
  up from every eave. **A house being raised into its next kind** has the new roof climb over the old one the same way.
- **A fire** — the char, embers, snow and soot in the version's shape, the ground's edge fraying (`FireShapeOf`); the flames along its
  ridges, or on the upper half of its hips where it has none.
- **What stands against it** — the step at the wall it has there; the water butt at that side's wall; the larder's barrels against the
  straightest of the back wall; the woodcutter's logs moved clear of the porch, the builder's planks and cut stone
  of the lean-to; the night's lamps in the walls it has.
- **The building's card** copies the map's pieces (A262), so it shows the version.

## 5. What holds it

The probe's `building versions:` line (`VillageMap.ShapesProbe.cs`, `TheVersionsHold`).

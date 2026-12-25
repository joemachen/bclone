# Three painted versions of a building (A609–A617)

> **Status: ✅ thirty-eight kinds built, merged and pushed, every one on the list, each in three versions, in its own roof and in slate and tile where it can be re-roofed. In `main`: the cabin, the cottage, the
> manor, the woodcutter's hut and the library (A609, `cc5c9d7d`), the builder's hut, the granary, the warehouse, the forager's and the
> forester's huts and the farmhouse (A610, `2f1b1a90`), the fisher's and the hunter's huts, the school, the smithy, the tailor's and the
> carpenter's workshop (A611, `efc2914d`), the herbalist's, the bakery, the trading post, the barn, the brewery and the tavern (A613,
> `202f3a13`); and, merged together (`42d0f5b5`, A618): (A615, 2026-12-24) the market, the market stall, the well and the windmill (§9); and
> (A616, the same day) the sawpit, the mason's yard, the clay pit, the kiln, the creamery and the orchard's shed; and
> (A617, the same day) the smokehouse, the infirmary, the chapel, the church and the apiary (§10).**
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
| **Herbalist's** (violet thatch) | a gable | a gable, one end many-sided | a gable, a strip of glass along the front |
| **Bakery** (brown tile) | a gable | a gable, an eight-sided oven house at the back | an L, one end hipped |
| **Trading post** (blue slate) | a gable | an L | a gable and a lower wing |
| **Barn** (red-brown tile) | hipped | a gable, a lower slope each side | a cross |
| **Brewery** (gold shingle) | a gable | a gable, a square raised roof over the vat | two gables side by side |
| **Tavern** (crimson thatch) | hipped | a hall between two wings | a gable, two dormers to the door |
| **Sawpit** (shingle) | a pyramid | two gables side by side | a middle bay out over the planks, a board lean-to each side |
| **Mason's yard** (grey slate) | a pyramid | one slope | an L |
| **Clay pit** (turf) | a gable | one slope | hipped, a board lean-to |
| **Kiln** (weathered shingle) | a gable | hipped | a small gable, a board lean-to |
| **Creamery** (stone slab) | a gable | hipped | an L |
| **Orchard's shed** (grey-green shingle) | a pyramid | a gable, a hatch in the roof | a gable, a board lean-to |
| **Smokehouse** (boards) | a gable, one long louvre | hipped, one square louvre | two gables side by side, a louvre each |
| **Infirmary** (violet shingle) | a gable | a hall between two wings | hipped, two dormers to the door |
| **Chapel** (shingle) | a nave and a lower end, the bell at the west | a cross, the bell over the crossing | a rounded end, the bell halfway along |
| **Church** (slate) | a tower at the west end | a cross, the tower in the middle | aisles, a rounded end, the tower at a corner |
| **Apiary** (straw) | three hives on a bench | hives under a straw lean-to | four hives on stumps |
| **Market** (striped cloth) | three stalls | four tents in a square | a long stall, a short one, an eight-sided tent |
| **Market stall** (striped cloth) | one awning | a ridged awning | two tent tops, a counter each |
| **Well** (stone) | a round kerb | a square kerb and a winding roller | a small board roof on posts |
| **Windmill** (pale stone) | a round tower | eight-sided | a post mill on a stone mound, a ladder to its door |

## 2. The rules

1. **Shape alone tells versions apart.** Slate and tile mean *it will not burn* (7H); dull and dark mean *worn* (D556). No version may use
   either to be different.
2. **The version comes from the ground** (`VersionOf(GridPos)`), never from a number in the sim: a house's number is its family's, a house
   outlives a family, and a site's number is not the finished building's. So it is the same for life, whoever lives there, from the first
   footing to the ruin, and after a save. **Nothing is saved and nothing is hashed**; an old save opens with its versions chosen.
3. **It is worked out once,** as the building is laid, and kept with it (`CachedRoof`, `_siteFrames`, `_fireShapes`) — never a frame.
4. A home is laid either way round (`LaidMirrored`, its ground's too); a building with a yard beside it turns to its yard; one whose yard is
   a strip before its door (the library, the granary, the warehouse, the farmhouse, the forager, the forester, the fisher, the school, the herbalist, the tavern) turns with its door. **A home's front is the plan's front whatever wall its door is on:** a door moved to the back moves the step, not the roof.
5. **A kind with no version, or a drawing given no ground, draws exactly as before.**

## 3. The files

`src/Kith.Game/textures/buildings/versions/`: a sheet a version (`cabin_a.png`, `cabin_a_slate.png`, `cabin_a_tile.png`; the manor, the
library, the smithy, the trading post and the mason's yard are slate already, so they have a tile sheet and no slate one) and one `<kind>.json`. **The tailor's, the bakery's and the barn's own roofs are tile of another colour, so each has a red tile sheet too:** a roof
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
  **A strong colour is dulled by a wash** of its worn colour over the painting (`WearOver`, `IsStrong`): turf and the tailor's green tile, the
  tavern's crimson, the herbalist's violet, the brewery's deep gold. A tint can only darken a green, and turned its boards pink; it took the
  violet to slate's blue-grey (A613).
- **A ruin** — no inked eave; the broken pen line runs round the version's own outline, its
  dashes carried round a bend (the boat's: each side is shorter than a dash, and it came out whole).
- **A site** — A565's five stages on the version's own walls: footings, posts, plates and braces, ridges and rafters, then its own painting
  up from every eave. **A house being raised into its next kind** has the new roof climb over the old one the same way.
- **A fire** — the char, embers, snow and soot in the version's shape, the ground's edge fraying (`FireShapeOf`); the flames along its
  ridges, or on the upper half of its hips where it has none.
- **What stands against it** — the step at the wall it has there; the water butt at that side's wall; the larder's barrels against the
  straightest of the back wall; the woodcutter's logs moved clear of the porch, the builder's planks and cut stone
  of the lean-to; the night's lamps in the walls it has, the tavern's windows and door among them.
- **The building's card** copies the map's pieces (A262), so it shows the version.

## 5. What holds it

The probe's `building versions:` line (`VillageMap.ShapesProbe.cs`, `TheVersionsHold`).

## 9. The four with no roof over a yard (A615, `VillageMap.OpenShapes.cs`)

The market, the market stall, the well and the windmill are told by their form (`OpenInVersions`), not by their yard: the market and the
stall share one. They wear no slate or tile (7H re-roofs pitched roofs). **The fountain has the well's look and keeps its own drawing:** it
is one to a village, and no fountain is drawn through this.

1. **Layers.** The json holds two more than a roof's: `floor`, the trodden ground a market or a stall stands on, and `under`, what stands
   there with no roof over it — counters, posts and hems, a kerb, a post mill's mound and ladder. Then its levels, as any version's.
   **A round tower and an open well have no roof painting:** their one painting is a level with a single flat face, which takes no light.
2. **Which way it lies.** A stall's counter is on the long side nearest its door; a mill's ladder comes down to its door; a market and a
   well lie one way, mirrored by their ground. A mill and a well stay round on a ground that is not square.
3. **The goods** lie where that version has room (`counters`, `bays` in the json): shared between a stall's counters, clear of a market's
   tents, six places a market. A well's trough is at its open side; its pail stands by it, or is painted on the square kerb.
4. **The sails** are one painted sail laid four times, a run of its own that turns under the body as the drawn ones did (A145, A530).
5. **Going up, burning.** A market goes up tent by tent and every tent burns (`AlongTheRidge` runs each roof's own ridges); a post mill's
   mound is laid before its post. A stall and a well still go up as the box, as before.
6. **Worn,** the cloth and the stone dull as a roof does; **the ground takes two fifths of it**, as earth.

The probe's `open versions:` line holds these (`VillageMap.OpenShapesProbe.cs`).

## 10. The five with a part of their own (A617)

1. **The smokehouse** is a roof beside its yard (§4); its louvres are painted storeys, and its smoke comes from the vents in them.
2. **The infirmary** lies along its ground whichever side its door is on: at an end, the version is not turned to face it. **Its ward opens on
   that version's own floor** (`WardIn`, `WardFloorPlan`): the eave's line taken in by a wall's width, six beds in two rows with their stools,
   the stove under the painted chimney and no bed on it. The louvre and the dormers go with the roof.
3. **The chapel and the church** are told by their form (`OpenInVersions`, `NaveVersion`) and have no slate or tile sheet. The low end stays
   east with the door north or south; with the door at an end the porch stays on its long side and the step goes to that end's wall. The step
   is at the porch's mouth (`porch` in the json). A porch or a cross's arm may pass the ground's edge by a fifth of a tile.
4. **The bell is the game's own**, not painted: hung where the json's `bell` says, in front of its bell-cote or tower, a run of its own that
   swings as before. A ruin has none: a chapel keeps the stump of its bell-cote, a church its tower's wall top, pale stone round a dark well.
5. **The apiary** has its hives' mouths to its door and its honey before them (`bays`), none in a ruin; worn, grass comes up on its ground.
   Its flames run along each version's own hives.

The probe's `building versions:` line holds the smokehouse, the infirmary and its ward; its `open versions:` line the other three.

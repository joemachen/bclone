# 7G's pictures — the creamery and the smokehouse, the tavern's pot, the herdsman milking, milk, cheese, smoked meat and smoked fish (A508)

> **Status: ✅ BUILT ON `art` (A509) AND MERGED INTO `main` (A510, `22fefce6`), NOT PUSHED — every pick my own recommendation, made under Joe's overnight word (relayed by the
> coordinator, 2026-12-16: *"power through the rest of the content packs with your best judgment"*; and this morning *"Yes, keep
> going"*), his to overrule; mocked and built the same session, no sheet put to him first.** Art lane (CLAUDE.md *Two tracks*),
> branch `art`. The request is `kitchen.md §8` (D1253–D1254). Mocks outside git: `D:/Projects/brushes/kitchen/`
> (`7g_kitchen_looks.jpg` the sheet, `out2/figures.png` the figures; `game/` a scratch copy of `art` with the working files;
> `patch.py` and `VillageMap.LookKitchen.cs` the temporary hook; `render.gd`, `run.sh` and `shots*.json` the windowed render;
> `icons/` the icons' Photoshop script and PNGs; `cards_kitchen.jsx` and `card/` the build cards; `red/` the red-checks).
> 🎨 **The things in both yards (§2.1, §2.2) are painted since A653** (`VillageMap.TradeThings.cs`, `awaiting-paint.md §10`): the churns of milk are wooden
> pails, and the smokehouse's chopping block and axe are gone. What follows is how they were drawn.

## 1. What was there, read off the code (`ffe61ff1`)

- **The buildings:** the creamery (2 × 1, the dairy hand's) and the smokehouse (2 × 1, the smoker's) are batch trades (W1); the
  view drew them with stand-in roofs — the creamery a thatch, the smokehouse a shingle with a chimney — and no yard of their own.
  The smokehouse's fire is a batch's firing (3 firewood a stint), so A139's rule already lit its smoke: a batch worker in
  `WorkingABatch` at a trade whose batch fires. **Batch workers are indoors** (A139): the dairy hand and the smoker are never seen
  at work, nor the tavern keeper.
- **The pot** is the tavern's store of food (`kitchen.md §6`): the keeper carries a share of every food group into the tavern's own
  store, up to 20 meals; nothing on the map said so.
- **Milking:** a kind whose row `Lays` milk and names its `laid_work` (*"milking"*) — cattle and goats — is milked in spring and
  summer while a creamery stands to take it (`SomebodyTakesTheLaid`, `kitchen.md §5.2`); the herdsman's card says so; the figure
  kept the crook.
- **The smokehouse's pick:** `Workplace.Smokes` (fish by default, or a meat), read by `SimWorld.SmokedAt`.
- **Carried and piled:** the four goods in flat colours on the default shapes. **Icons, cards:** eight on `ArtAwaited`; the two
  build cards the text-only stand-in.
- **Lore:** no node has a picture of its own, so the two new nodes ask none.

## 2. The looks (windowed, `--screen 1`, on a copy of his Elderwood `wold-brook-99` autosave-1, Winter Y51)

The hook learns the creamery and the smokehouse on the copy (by reflection — the latches are the sim's), raises one of each
beside his cattle barn, puts a hand inside each at the batch, sets the smokehouse to fish or meat per shot, gives the tavern's
store bread for the pot, and poses the barn's two hands tending in the shot's season. The copy is paused, so the hook notes the
fires itself and shows the smoke and steam at once (both fade in by frame time and are noted only on a tick).

### 2.1 The creamery

A **cool stone dairy**: a stone-slab roof in the kind's own pale colour, **no chimney** — it keeps no fire. Its yard in the
bakery's layout (the roof on the door's end, the strip the rest): **the cheese press** (a board on four posts under a round
stone weight and its screw) and **the cheese board** always; while it works, **the plunger churn** with its dasher and a splash,
**two tin churns open on the milk**, and three new wheels on the board. Idle, the board bare and one churn upturned.

### 2.2 The smokehouse

A **board-roofed shed** with **a louvre along its ridge** in a chimney's place — a raised cap two-thirds of the ridge, lighter,
with a dark vent near each end. **The smoke seeps from both vents while it is lit** (`FluesOf` finds the vents as it finds a
chimney's mouth). Its yard: **the drying rack** always (two trestles, three poles), hung **with split kippers when it smokes fish,
with dark flitches and their band of fat when it smokes meat** (`RackOf(SmokedAt)`), bare when idle; **the wood for its fire**
stacked by the wall (four rounds while it works, one idle), a chopping block, the axe while it works.

### 2.3 The tavern's pot

*(Painted since A649, `awaiting-paint.md §8`.)* **An iron pot on a tripod over a ring of stones and embers in the tavern's yard, while the tavern holds food** — the yard's
second stock now reads the tavern's edible goods — **steaming as the brewery's copper does** (`PotOf`, `PotSteams`). Empty, the
fire is gone. The keeper cooking is indoors (§1) and is drawn as this.

### 2.4 The herdsman milking

**The one figure.** An adult herdsman tending a milked kind in spring or summer while a creamery stands (`FarmWorkOf`, its
`milkTaken` from an index of the batch trades whose input is milk, kept by `BuildingGeneration` — never rebuilt per frame) is
drawn **crouched (stoop 0.22) with a wooden pail set before him, the milk white in it, a thin stream from the drawing hand**, in
his own phrase — the two hands drawing down in turn (`MilkPull`, `MilkStrip`, 0.7 s, no breather). Walking out, the empty pail
hangs by its bail. A child never milks; the hens' feeding (A506) is unchanged. ⚠️ He stands where the sim's tending puts him,
which is not always beside a cow (as the hens' feeding).

### 2.5 Carried and piled

- **Milk** on the milkmaid's **yoke**: the bar across both shoulders, a pail of milk hung from each end by its cord.
- **Cheese**: a wheel held in both arms.
- **Smoked meat**: a dark flitch hung from the shoulder by a cord, its pale band of fat down one edge.
- **Smoked fish**: a string of split kippers along a withy over the shoulder.
- **Piled**: milk in tin churns open on the white; cheese wheels; flitches with their fat; bundles of kippers on a withy.

### 2.6 Icons and cards

Eight woodcut icons, 80 px masters (`icons/p3_icons_kitchen.jsx`): **milk** a wooden pail of milk with its bail; **cheese** a
wheel with a wedge cut; **smoked meat** a tapering flitch with waved fat on an iron hook (the first drawing read as a striped box);
**smoked fish** a pair of kippers on a string; **the creamery** a low stone dairy, slab roof, a tin churn and a cheese by it, and
**the smokehouse** a plank shed with its louvre, smoke and a rack of fish — each with its owed version's gold medallion; **the dairy
hand** a plunger churn; **the smoker** kippers on a rod over smoke. **Two build cards** (`cards_kitchen.jsx`, 264 × 336,
mipmapped): the creamery by a meadow, churns and cheese at its door, a cow at the fence; the smokehouse smoking from its louvre,
a rack of fish, logs by the door. Photoshop gave no *"too many patterns"* warning this session.

## 3. The picks — ✅ all as recommended, under Joe's overnight word, his to overrule

| # | Pick | Passed over |
|---|---|---|
| 1 | The creamery a cool stone-slab dairy, no chimney | the thatch stand-in (reads as a cottage); a chimney (it keeps no fire) |
| 2 | The smokehouse a board shed with a ridge louvre, smoke from its two vents | the shingle-and-chimney stand-in (reads as a bakery) |
| 3 | Churning, smoking and cooking drawn as the building's own look (A199's way) | figures at work in a yard the sim never stands them in (A139: indoors) |
| 4 | The rack hung by the smokehouse's pick: kippers for fish, flitches for meat | one hanging whatever it smokes |
| 5 | The tavern's pot on a tripod in its yard while it holds food, steaming | unseen; always drawn whether or not it holds food |
| 6 | The herdsman milking crouched with a pail, spring and summer, only while a creamery stands | standing with the pail in hand (A473's water pail); a stool (too small to read) |
| 7 | Milk on a yoke, two pails | one pail in hand (the water pail again) |
| 8 | Cheese a wheel in the arms | a basket |
| 9 | Smoked meat a flitch on a cord | pork's ham darkened (one shape for two goods) |
| 10 | Smoked fish a string of kippers on a withy | fish's pair (one shape for two goods) |
| 11 | Piled as churns, wheels, flitches, kipper bundles | sacks and joints |
| 12 | Eight woodcut icons; two build cards | the stand-in glyphs and colours; the text card |

## 4. The build (A509, as built)

- `VillageMap.Kitchen.cs` (new): `CreameryLook`, `SmokehouseLook`; `RackOf`, `SmokehouseYardOf`; `PotSteams`, `PotOf`;
  `MilkIsTaken` and its index; `CreameryYard`, `SmokehouseYard`, `SmokehouseOver` (the louvre, `LouvreVent`), and the things — the
  press, the board, the plunger churn, the tin churn, the drying rack, `PotOnTheFire`.
- `VillageMap.Yards.cs`: `YardKind.Creamery`, `Smokehouse` (batch rows, the bakery's layout, their yards); the tavern's second
  stock the edible goods (the pot). `VillageMap.Roofs.cs`: the two looks by trade; the louvre laid after the faces; the tavern's
  pot steams through `DrawTheSteam`; `FluesOf` finds the louvre's vents. `VillageMap.Tavern.cs`: the pot in the tavern's yard.
- `VillageMap.Farmyard.cs`: `FarmWork.Milking` (`FarmWorkOf`'s `milkTaken`, `FarmWorkAt` reading it, `FarmPhraseOf`).
  `VillageMap.Rhythm.cs`: the milking phrase. `VillageMap.People.cs`: the phrase for the milking.
- `PersonPainter.cs`: `Tool.MilkPail`, the milking's beats, stoop and hands; the yoke, the flitch, the kippers, the wheel carried.
  `VillageMap.Piles.cs`: churns, wheels, flitches, kipper bundles.
- `Main.UiIconsProbe.cs`: the eight off `ArtAwaited`. The probe's yard tables (`VillageMap.YardsProbe.cs`,
  `VillageMap.TavernProbe.cs`): the tavern's second stock the pot's food, the two new yards shown while working.
- View files outside the art table, at the overnight word, listed for his review: `VillageMap.Yards.cs`, `VillageMap.Roofs.cs`,
  `VillageMap.Tavern.cs`, `VillageMap.Farmyard.cs`, `VillageMap.Rhythm.cs`, `VillageMap.People.cs`, `VillageMap.Piles.cs`,
  `VillageMap.PeopleProbe.cs`, `VillageMap.YardsProbe.cs`, `VillageMap.TavernProbe.cs`, `PersonPainter.cs`,
  `Main.UiIconsProbe.cs`; new `VillageMap.Kitchen.cs`, `VillageMap.KitchenProbe.cs`.

## 5. Seams for the systems lane (not drawn here)

- The milker stands where tending puts him, not at a cow (§2.4) — the sim has no beast to stand beside.
- The creamery's and the smokehouse's yards show their working things whenever the building has no idle note — as every batch
  trade's (an unstaffed one the village has no use for has none, D147).

## 6. The probe — `kitchen:` (`VillageMap.KitchenProbe.cs`, on the people's line after `farmyard:`)

Every expectation named from this spec: the creamery a stone-slab roof without a chimney over its own yard, the smokehouse boards;
the smokehouse's two vents and no chimney, the creamery no flue; the creamery's yard working and idle as §2.1; `RackOf` fish for
fish and a flitch for meat or pork; the rack hung by the pick while it smokes, bare idle, the rack and the wood always; the pot
only with food, steaming with food and not on the ale alone, never a copper; `FarmWorkOf` milking cattle and goats in spring and
summer with a creamery — not without one, in autumn or winter, at a cull; the hens' feeding unchanged; no child milking; the
phrase the herdsman's own pull and strip, and a herdsman tending otherwise none; the milking its own picture, pull and strip two;
the milk counted as light pixels over the crook's; milk, smoked meat and smoked fish on the shoulder, cheese not; the four carried
shapes apart from each other and from pork, meat, fish, chicken, eggs, wildfowl, rabbit, boar, bread and produce; the piles' parts.
`building yards:` and `tavern and brewery:` hold the tavern's second stock and the two new yards. `ui icons:` checks the eight
icons, the build bar's line the two cards. **Red-checked** (A509): 23 mutants in five batches on a scratch copy, the 21 guards and the
two tables every one seen red — two zeros on the way, both written down there. Nothing is drawn headless (D340): the buildings, the smoke, the pot and the milker are
the window's proof.

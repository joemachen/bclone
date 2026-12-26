# The awaiting-paint register, painted batch by batch (A619)

> **Status: ✅ batches 1 and 2 PAINTED AND IN THE GAME, merged into `main` and pushed (`b11b51a9`, A623, 2026-12-24): the vegetable beds, the handcart, the privy and the work
> yards' ground (A620, Joe's *"Yes, A for all"*), then the woodshed, bench, sundial, water butt, doorstep and washing line (A621, his *"Yes to all"*).
> ✅ Batch 3, the goods lying in the open, PAINTED AND IN THE GAME, merged and pushed (`1b518d4f`, in `ada6b66c`; A631, his *"A for all"*; A634).
> ✅ Batch 4, the windows' small parts, PAINTED AND IN THE GAME, merged and pushed (`ac501841`, A643, his *"A for all"*). ✅ Batch 7's birds PAINTED AND IN THE GAME, merged and pushed (`2b98fb6c`, A639, his *"A for all"*). ✅ Badges over buildings IN THE GAME, merged and pushed (`1fb5a1af`, A640, the same words) (§7).
> ✅ Batch 5, the yards in most villages: both rounds PAINTED AND IN THE GAME merged and pushed (`7d2943ee`; A647, A649, his *"A for all"* to each) (§8).
> 🎨 Batch 13, the rarer workshops: round one of two PAINTED AND IN THE GAME, merged and pushed (`96b03ad0`, A651, his *"A for all"*); round two PAINTED AND IN THE GAME on `art` (A653, his *"A for all"*), its merge at his word (§10).** Art lane, view only: nothing in the sim, `data/` or `tests/` changes.
> The list, its count and every batch: `art-inventory.md §17`. This file says what each batch's paintings are and how they will be built.

## 1. What Joe asked

*"Proceed with art: 1. 80 entries of things still drawn in code 2. villagers with tools and loads"* (2026-12-24). Item 1 is here; item 2 is
`villagers-painted.md`'s, a session of its own. "Proceed" is his go to start: each batch still goes mock → his pick → Photoshop → the game.
The solid squares of the oak look stay as they are (*"leave solid squares for now"*, A607), and so does everything the register marks ⚪.

## 2. Batch 1 — round every house

What stands about every home and is in view in every village: the thing itself painted, where it stands and how big it is unchanged.

| Thing | Today | Mocked |
|---|---|---|
| Vegetable bed | flat brown squares, a woven edge in code, dots and lines for plants | **A** a woven edge, as today · **B** plain dug earth, no edge |
| What grows in it | code | cabbages, onions, carrots, turnips, beans: seedlings, growing, ready |
| Handcart at the door | flat blue | **A** blue boards, as today · **B** plain wood |
| Privy | a grey square with a cross | **A** four boarded slopes · **B** thatch · **C** a plain two-sided roof |
| Woodshed, bench, sundial, water butt, washing-line posts, doorstep | code | one each |

**Sheets (sources outside git, `D:/Projects/brushes/awaiting/ps/`):** `beds` and `things`, 2048 painted and 1024 shown.

**Picked:** beds **A**, handcart **A**, privy **A** (A620); the small things, yes to all (A621).

**As built:** `garden_beds.png` (1024 square, four by four: the bed; seedlings; each vegetable growing and ready) laid by `VillageMap.Garden.cs` as the
bed and, over it, what grows, every other bed turned over; `home_things.png` (1024 square, nine things in the boxes of `HomeThingBox`) laid by `VillageMap.HomeThings.cs`. The cart is
one painting wherever a cart stands: at a door, in a store's pile, new in the carpenter's yard. One in somebody's hands is the villagers' (item 2) and
is still drawn. Yards are drawn only with the watercolour on, so the old drawing is deleted. The baskets keep each vegetable's colour (`GardenCropColour`).
The bench, the sundial and the step are the same painting at every building that has one; open water in a cask (`Barrel` with `YardWater`: the butt, a smith's
quench, a pail) is the butt's. The woodshed is 0.44 of a tile, a little under its mock, so it stays inside a manor's plot.

## 3. Batch 2 — the ground of every work yard

One painting under thirty-one yards, in place of three see-through washes and the pen's dots: **A** worn earth fading into the grass ·
**B** packed earth with a clear edge and a cart's ruts. Each yard keeps its own tint (the mason's pale, the kiln's red), laid over the painting,
and its size. **Picked (A620): A.** **As built** (`yard_ground.png`, 512 square; `YardGround` in `VillageMap.HomeThings.cs`): the painting at one scale along and across,
its ends whole, its middle walked out and back as often as the yard's length needs, so a fold meets itself and shows no seam (`YardGroundWalk`; stretched, a
long yard reads as a plank); turned over by its seed; a yard drawn faint before (the herbalist's, the infirmary's, the well's) lets more grass through.

**The art lane's advice, both batches:** A of everything — the woven edge keeps a bare bed a garden, the blue cart is easily found, a thatched
privy is a small granary's yellow, and worn earth sits in the grass as the paths do.

## 4. Batch 3 — goods lying in the open

Mocked on sheets 10 to 16 (2026-12-25), painted in Photoshop for the mocks themselves (`D:/Projects/brushes/goods/ps/goods.jsx`), and picked: *"A for all"*.

| | Picked | Passed over |
|---|---|---|
| Fruit, vegetables, bread, nuts | **A** round baskets | wooden crates · on sacking |
| Meat, fish, game | **A** on white cloth | boards · straw |
| Grain | **A** open sacks | sheaves |
| Drink | **A** casks, each with its mark | jugs |
| Everything else (sheet 13) | yes to all | — |
| Under a heap | **A** worn earth | nothing |
| The founders' cart | **A** its goods lying in it | set down round it |

**As built:** `stock-piles.md §12`.

## 5. Batch 4 — the windows' small parts (mocked A637; ✅ built A643, all A; merged and pushed, `ac501841`)

Mocked on sheets 19 to 30 (2026-12-25), painted in Photoshop for the mocks themselves (`D:/Projects/brushes/window-parts/ps/parts.jsx`), at his
*"mock up the next painting set"*. **Picked: *"A for all"*, choices 1 to 9 and every single painting.**

| | A | B | C |
|---|---|---|---|
| Slider (21) | a carved oak groove, gold behind a bronze stud | a pen line and a lapis wax seal | a measuring stick and a peg |
| Text box, drop-down box (22) | an inked box on paler paper | a written line, no box | a box framed in oak |
| A list's marks (23) | the checkbox's ring and lapis seal | a tick beside the chosen one | — |
| ✕, −, +, grip, fold (24) | pen strokes, ink on paper and cream on wood | the five paintings that exist, with a cream twin | — |
| The people on the top board (25) | little figures | dabs of paint | — |
| A card's light (25) | the two beads that exist | a candle, lit or snuffed | — |
| Share bars, shelf bar, Lore's progress (26) | an inked trough with green paint | gold in the slider's groove | `bar-track` and `bar-fill`, tinted |
| Founder's ring and the Records' plates (27) | the portraits' penwork ring, a ruled plate | a plain ring, a torn slip | — |
| Behind a card's building (29) | aged paper | a patch of grass | — |

**One painting each:** the number box's arrows (23); everyone since, the shapes of things not met, the standing marks, the flourish and the hairlines (27);
Lore's ticks, rings, brackets and chosen box (28); a building site, pegged then rising (29); *Found a new village*, the title's rule, the pause bars, the
owed medallion, the new-valley paper (30). The rename pencil and a store's tick come with the ✕ as a quill and a painted tick.

**For the build:** a mark is one white master tinted by where it stands (ink, rubric pointed at, lapis held, faint off; cream on wood). A slider held looks
like one pointed at in Godot, so *held* wants a line of code. `UiLook.Bar` has to tint `bar-fill` if C is picked. The arrows typed inside words
(*Settings ▾*, *Trade ▾*) were left as they are in the mocks.

**As built (A643).** `OakLook.Parts.cs` is the one table of roles, files and master sizes; `UiLook.Mark`, `DrawMark`, `Picture`, `Bar` and `Slider` hand them out.
- **Marks** (`PenMarks.cs`): the site still types ✕ − + ⠿ ✎ ✓; the character is the button's word, unseen, and measures it, so no row grew. Each mark is
  drawn on a sheet of its own (`MarkFace`), never on its button: a texture filter belongs to a whole canvas item, and the button's squashed plaque smeared.
- **Slider:** Godot has one icon for pointed at and held; the held stud is put on while it is dragged.
- **Bars:** `bar-trough` and `bar-paint`, green in the painting, no tint. `bar-track` and `bar-fill` are deleted.
- **Top board:** the figures are cut to 12 px wide; at more, the four boards ran past the room at the narrowest window.
- **A site on its card** is a painted plot with its frame rising by the work done; an edge is drawn over it only while its colour says something.
- **Painted after the mocks:** the tick in the warning ink, the stud when off, the founder's ground, *Found* pointed at (deeper, for its words).
- **Probe:** `oak look:` holds every part to its file (`Main.SmallPartsProbe.cs`), every typed mark to a painting on its own sheet, the bars to green, the
  held stud to its own picture, a number's arrows to no slab; the title and new-valley lines ask the same of theirs, and *Found*'s words 4.5 : 1.

## 6. Batch 7, its birds (mocked A638; ✅ built A639, all A; merged and pushed, `2b98fb6c`)

Sheets 31–36 and `NOTE-birds.md`. Painted from above, heading up the page, wings level, up and pressed down; the ones on foot side on, facing right, standing,
stepping and pecking. 256 px cells, the wingspan 900/1024 of a cell; sources in `D:/Projects/brushes/birds-badges/`.

| Bird (sheet) | A (the advice) | B | A's size on screen, in tiles (today's) |
|---|---|---|---|
| Geese (32) | black-necked, grey | brown | 0.72, 14–36 px (0.6, 10–20) |
| Small flocks (33) | brown songbirds | blue swallows | 0.46, 11–23 px (0.36, 8–14) |
| Crows aloft, on foot (34) | one painting | — | 0.5, 11–25 px (0.36, 6–13); on foot a cell of 0.42 |
| Mallards aloft, drake and duck (35) | one painting each | — | 0.64, 12–31 px (0.6, 10–29) |
| Chicks (35) | one painting | — | a cell of 0.21 |

Size is its own call (36): A as above, B today's. **As built** (`VillageMap.BirdsPainted.cs`, `skies.md §2.5`): level, up, level, down through a beat, at the beat it had; the shadow is the same picture's shape,
softened, in the sky shadow's ink; a crow's place in its party spreads over 1.3 of a tile, not 0.7; the ducks' ink is heavier than the mock's. The new
crow serves the carcass too. Bees, leaping fish, the carcass and fleeces are B7's rest.

## 7. Badges over buildings (mocked A638; picked, all A, A639; ✅ built A640; merged and pushed, `1fb5a1af`)

Sheets 37–44 and `NOTE-badges.md`. In place of the ring round a full store and the ring round a stopped workplace. **A (the advice):** round paper, a small point below;
**B:** the same picture in an oak rim. 41 px at every zoom, its point at the roof's top edge, drawn after the leaves with the sick marks
(`VillageMap.MarksOverTheLeaves.cs`), dimmed at night as people are.

| Reason | Picture |
|---|---|
| Store full (`Store.IsFull`) | a sack spilling over |
| Something missing | that good's own icon and a red mark |
| Nobody works there | a hat by its peg rail |
| No ground, or used up | a spade in bare earth |
| Enough already | a full shelf, a green tick |
| Waiting out the winter | a snowflake |
| A crop, or fruit, and nobody bringing it in | sickle and wheat, edged red |
| Fallen in | a broken beam |

- Two at once (a barn, market, stall or trading post): side by side, the stopped one on the left. An infirmary's stands at its edge, off most of the open beds.
- Pointing at one tells the reason, on the tooltip's slip. A card's picture wears it at its corner; Settings, before its row; the words say *badge* for *ring*.
- **The reason is the sim's word** (`SimWorld.IdleReasonOf`, D1396, `the-cards.md §2b`): its kind picks the picture, its good the icon, its sentence is what pointing says. The view reads nothing out of the words.
- **As built:** `BuildingBadge.cs` (the picture, and how one is drawn), `VillageMap.Badges.cs` (where, and which show: `IdleBadgeOf`, `FullBadgeOf`, one rule for the map and the card),
  `textures/ui/icons/badges/`. A missing good's icon and its red mark are laid on the blank paper as it is drawn; a modder's good with no icon shows its colour. The probe's `badges:` line.
- **"Enough already" is off by default** (Joe, after the picks: *"'enough already' can off by default in the settings"*; three stopped buildings in four on his saves are stopped by it, D1396).
  Its own tick, `enough_markers`, under `idle_markers` in Settings' *On the map*: *"mark buildings that have met store limit"* (Joe's words, A644), default off, so a settings file
  without the entry means off. `idle_markers` off hides every badge for a stopped building, this one too, and a card's own marker button still hides that building's. The card's sentence
  stays either way.
- Grain kept to eat, firewood kept for the winter and a firewood limit too low are none of the eight pictures: the missing badge with grain or firewood (`KeptForTheVillage`).

## 8. Batch 5 — the yards in most villages (✅ round one mocked A646, built A647; ✅ round two mocked A648, built A649; all A; merged and pushed, `7d2943ee`)

Sheets 56–61 and `NOTE-yards.md`. Two mock sheets on one layout, 2048 painted, 1024 shown; sources in `D:/Projects/brushes/yards/`. Each thing at the place and about the size it is drawn now.

**Built (A647): every pick A.** `textures/buildings/work_things.png`, 1024 square, twenty-five things in the boxes of `WorkThingBox`, laid by `VillageMap.WorkThings.cs` (`WorkQuad`). A rack is one painting and each joint, fish or bunch on it another, so a rack still shows its stock. The chips are one painting, turned by the yard's own number. Before and now: sheets 62 and 63.

| Yard (sheet) | A (the advice) | B |
|---|---|---|
| Woodcutter, and the carpenter's chips (57) | chips where they fell | raked into a heap |
| Hunter (57) | deer hide laced to poles, joints hung | scraped hide in a hoop, strips on slats |
| Forager (58) | round baskets, herbs in bunches | trugs, herbs on slats |
| Forester (58) | seedlings in a woven edge | open dug rows |
| Fisher (59) | new boards, dark boat, net and fish hung | weathered boards, blue boat, net spread, fish split |
| Smithy (60) | loose charcoal, flat grindstone, bars laid out | boarded bin, mounted stone, bars crossed |
| Farmhouse, and the quarry's barrow (60) | tools on a rail, wooden barrow | tools on the ground, blue barrow |
| Barn (61) | round roped rick | square stack, cut |
| Trough, at a barn and a well (61) | hollowed log | boards and iron |

- With them: the stone in a working quarry's barrow, and the orchard's baskets.
- Put right: a smithy's grindstone stood on its charcoal, under half the iron; a doorstep covered part of a forager's basket, a forester's bed and a fisher's creel. Each now stands clear.

**Round two (mocked A648).** Sheets 64–69 and `NOTE-yards-round-two.md`; `yards_mock2.jsx`, the same way.

**Built (A649): every pick A.** `textures/buildings/rare_things.png`, 1024 square, twenty things in the boxes of `RareThingBox`, laid by `VillageMap.RareThings.cs` (`RareQuad`). Drawn each frame, as they come and go: a fleece on the grass, the fold's hurdles (the holding pen's `hurdle.png`, whole panels to a run), the boat's stake and its rope (`boat/boat_rope.png`, a ribbon kept with the stake), the snow (`ground/wattle_snow.png`, ten stakes to a repeat laid stake on stake over the wattle's twelve, as deep as the snow on the ground). The copper and the pot are found by name where their steam rises. Before and now: sheets 70 and 71.

| Yard (sheet) | A (the advice) | B |
|---|---|---|
| Brewery (65) | brick setting, iron hoops, a paddle | fieldstones, hazel hoops, a ladle |
| Tavern (65) | long table and benches, red sign, pot on three legs | round table and stools, a green bush, pot on a crossbar |
| Playground (66) | scratched squares, wooden hoop, bell on a frame | flat stones, iron hoop, bell on a post |
| Pigs (67) | woven pen, board roof, pork in barrels | stone pen, thatch, pork in crocks |
| Hens (67) | thatched coop, eggs in round baskets | boarded coop, eggs on trays |
| Goats' hay rack (68) | slatted manger | log crib |
| Fleeces, in the yard and by the fold (68) | laid open | rolled and tied |
| The fold's hurdles (68) | the holding pen's `hurdle.png` | split rails |
| Trading boat's ropes (69) | pale rope, a wooden stake | tarred rope, a ring in a stone |
| Snow on a woven fence (69) | one thick blanket | lumps, a cap on every stake |

- Put right: the tavern's sign hung over a bench and its fire touched the table; a barn's rick touched the stock beside it; a boat's stake stood half under the trading post's roof. A stake now takes the nearest bank clear of every building's outline, and stays put where there is none.

## 9. What has to hold

- Nothing moves: every thing stands where it stood, at the size it was, but where it lay on something else (§8).
- It reads at the game's own zooms: a thing here is 20–60 px across, so the ink is thick and the detail large.
- A household's card, the garden's words and what a click hits are unchanged.
- **Probe:** `work things:` and `rare things:` (`VillageMap.WorkThingsProbe.cs`, `VillageMap.RareThingsProbe.cs`, batch 5), `goods painted:` (batch 3), `home things:` (`TheHomeThingsHold`) and `kitchen garden and rye:` (`VillageMap.GardenProbe.cs`), which read what each laid piece shows on its sheet.

## 10. Batch 13 — the rarer workshops (✅ round one painted, in the game, merged and pushed, `96b03ad0`, A651; 🎨 round two painted and in the game on `art`, A653, its merge at his word)

Round one is the six he builds most, counted in his 25 newest villages: tailor and mine 19 each, library 18, bakery 16, herbalist or infirmary 15. Round two is the rest, each in five or fewer: smokehouse 5, orchard and apiary 4 each, sawpit, mason, clay pit and kiln 3 each, creamery 1.

Sheets 72–75 and `NOTE-workshops.md`. Two mock sheets on one layout, 2048 painted, 1024 shown (`D:/Projects/brushes/yards/ps/yards_mock3.jsx`, made by `mk3.py`).

| Workshop (sheet) | A (the advice) | B |
|---|---|---|
| Mine (73) | iron tub on iron rails, ore in a loose heap | wooden tub and rails, ore in a boarded bay |
| Bakery's oven (73) | clay dome in a ring of stones | brick dome, a stone hearth |
| Tailor (74) | three dyed lengths on a line, wool in tied sacks | one length on a frame, square bales |
| Library's paving, and the town hall's (74) | cut flagstones, grass in the joints | river cobbles |
| Herbalist (75) | boarded beds, stepping stones, woven fence, herbs in bunches, clay jars | stone-edged beds, gravel, pales, herbs on slats, green bottles |
| Infirmary (75) | boarded beds, plain blankets, a board floor, sheets on a line | straw pallets, quilts, a stone floor, sheets on an airing frame |

- New with either: each herb is its own plant, and the oven's fire shows only while the bakery works.
- One painting serves many: a blanket is painted grey and dyed to the ward's six colours, a face white and tinted to its owner's skin (A544). The bed is also the picture over a sick house (`SickBed`), so it changes with the pick.
- To put right when painted (✅ all done, below): the library's benches and sundial show a sliver of a neighbour on their sheet (the bench's box touches the sheet's left edge, and the picture wraps); the tailor's wool touches the cloth; the ward's stove stands under its own chimney and is never seen.
- Not mocked: the herbalist's garden half laid out while the hut goes up (A622). It follows the pick.

### Built (A651) — every pick A, Joe's *"A for all"*

- **One sheet,** `textures/buildings/workshop_things.png` (1024 square, thirty-five things): the approved A paintings pixel for pixel, and six painted since — a bare bed, a seeded bed, an empty rack, a peg, the damp cloth and the flush. Sources `D:/Projects/brushes/yards/`: `ps/workshop_new.jsx` (55 seconds) and `ps/pack_ws.py`, which packs the lot with clear margins.
- **In the game:** `VillageMap.WorkshopThings.cs` lays them. The drawn versions, and the colours only they used, are gone from `VillageMap.Yards.cs`, `.Herbalist.cs`, `.Infirmary.cs` and `.Sickroom.cs`.
- **At work only:** the ore in the tub and on the heap, the oven's fire, the cloths on the tailor's line.
- **The garden going up** (A622) uses the same paintings, stone by stone and panel by panel. Its fence is now the finished garden's three sides; it used to weave a fourth, along the wall, that vanished when the hut was done. The builders' cord is still a line, the same one every building site has.
- **Put right:** the thin black marks by the library's benches and sundial. None of the sheets of many things repeats any more, the sundial has a clear place on `home_things.png`, and the bench's box is trimmed. The tailor's wool lies clear of the cloth.
- **Found and put right:** the infirmary's doorstep lay over its remedy shelf, so the shelf and the bench moved along the wall, to the side with more room.
- **Left out:** the ward's stove. It stood under its own chimney and was never seen.
- **Probe** `workshop things:` reads the paintings' own solid pixels.

### Round two (A652) — mocked; every pick A, his *"A for all"*

Sheets 78–82 and `NOTE-workshops-two.md`. Two mock sheets on one layout, 2048 by 2560 painted (`D:/Projects/brushes/yards/ps/yards_mock4.jsx`, made by `mk4.py`, painted in parts by `parts4.ps1`), laid over his Elderwood, which has all eight.

| Workshop (sheet) | A (the advice) | B |
|---|---|---|
| Creamery (79) | press under a round stone weight, golden wheels, plunger churn, wooden pails | lever press, cheeses in cloth, barrel churn, tin cans |
| Smokehouse (79) | open poles, split fish, sides of bacon | woven hurdle, whole fish, hams |
| Sawpit (80) | bare earth pit, round log, planks one way | boarded pit, squared beam, planks crossed |
| Mason (80) | stone bench, slates on edge in a rack | timber bench, slates piled flat |
| Clay pit (81) | cut in steps, wet blocks | rounded hollow, clay in baskets |
| Kiln (81) | round brick dome, bricks stacked square | square kiln open at the top, bricks in a heap |
| Orchard (82) | pointed ladder, fruit heaped | three-legged ladder, leaves on the fruit |
| Apiary (82) | brown crocks tied with cloth | pale jars with wooden lids |

- To mind when painted: the kiln's flue (`KilnVent`) stays at its crown, where the smoke and the glow come from; the smokehouse's own chopping block goes (it stood on the rack), its firewood stays; the orchard's baskets stand clear of the wall and the mason's slate rack inside the yard.

### Round two built (A653)

- **One sheet,** `textures/buildings/trade_things.png` (1024 square, thirty-six things): the approved A paintings pixel for pixel, packed with clear margins by `D:/Projects/brushes/yards/ps/pack_tr.py`.
- **In the game:** `VillageMap.TradeThings.cs` lays all eight yards, each thing where the mock had it, but for the creamery's press, a fiftieth of a tile further from the cheese board: the check found their edges touching. The drawn versions, and the colours only they used, are gone from `VillageMap.Kitchen.cs`, `.Materials.cs`, `.Apiary.cs` and `.Yards.cs`.
- **At work only:** the cheeses, churn and milk; the fish or the sides of bacon; the saw, the plank and the sawdust; the tooled block or the split slates; the spade, the plank and the cut clay; the kiln's fire and its wood.
- **By what is made:** fish or meat; stone or slates; bricks or roof tiles; apples, pears or cherries.
- **The kiln's flue** is still a piece of its own in the crown, so the smoke and the glow rise from it as before.
- **Probe** `trade things:` reads the paintings' own solid pixels, in 480 yards.

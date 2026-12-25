# Spec: Joe's Larkspur picks, painted

**Status:** 🔨 **IN PROGRESS — §2, §3, §5, §6 and §7's mock merged into `main` (A568, `f03dc77d`) and pushed (`709c5315`); §4, every side (A567, A570), and §7's stage 1 merged into `main` (A571, `f5861731`), not pushed** — §2 the felled trunk and the berry bush ✅ built (A560); §3 the yard things ✅
built (A562); §5 the holding pen and the drove ✅ built (A564); §6 the building sites ✅ built (A565); §7 the villagers ✍️ mocked (A566), Joe's route the parts kit, 🔨 stage 1 (walkers) built (A569, `villagers-painted.md`), merged (A571); §4 Tobin's team ✅ side-on built (A567), head-on, from behind and the diagonals (A570), merged (A571). Each piece stops with before and after pictures for Joe; nothing merges or pushes without his word.

## 1. What this is

Joe's Larkspur play notes (2026-12-21) asked whether the felled trunks, the berries, the yard things and the villagers were painted,
and asked for Tobin's beasts, the walking drove and the holding pen, and the building sites to be painted. The answers and plans went
to him with mocks (A559; `larkspur-1221-art/NOTE-for-joe.md` and its sheets in the notes folder). His answer, relayed by the
coordinator: *"All as recommended"*. So, in this order (small things first, the art lane's call):

| § | piece | Joe's pick |
|---|---|---|
| 2 | the felled trunk and the berry bush | paint them first |
| 3 | the yard things | painted, after the trunk and berries |
| 4 | Tobin's ox team and wagon | the Stonebridge ox fitted, the wagon painted to match, in four diagonal views too (so a slanted bridge does not hang them over the water); the systems lane tilts today's drawing as a stop-gap in its own files |
| 5 | the holding pen and the drove | painted hurdles (not the wattle), a painted build card and icon, the drove in the pasture's paintings |
| 6 | the building sites | (a): a frame from each building's own footprint and roof shape, in five stages, from one painted set of timbers, posts and footing stones |
| 7 | the villagers | a plan of their own: two or three painted villagers mocked beside today's drawn ones, not painted in full |

⭐ Joe's standing rule since A561, *"Everything you see is painted"* (`CLAUDE.md`), makes this list the start of every drawn thing's road,
not the end of it: what is still drawn in code is `art-inventory.md`'s.

Every painting is made in Photoshop in the medieval watercolour hand (`D:/Projects/brushes/bonfire/ps/wc.jsx`), by scripts under
`D:/Projects/brushes/larkspur/ps/` run through `run.ps1`. ⛔ View only throughout: nothing in the sim, the data or the tests changes.

## 2. The felled trunk and the berry bush (A560) — ✅ BUILT, merged into `main` (A568) and pushed

**What was there.** A fall (A27, `tree-motion.md`) tips the tree's painted crown over with its trunk as two tapered strokes, ink and
bark, for about a second and a half; the logs then lie as drawn rounds (the yard kit, §5). A berry patch (A298,
`bushes-and-animals.md`) was three leafy discs with their shade and six berry discs, meshed with the woods' chunk. Both drawn in code.

**The paintings** (`things.jsx`):
- **The trunk**, 512 × 64 (painted at 1024 × 128): lying along its length, its sawn foot's pale face and rings at the left (its middle
  at 58 of 1024), rough dark bark with lengthwise furrows and knots, two lopped stubs near the top end (at 1000 of 1024), a soft shadow
  down and to the right. `textures/trees/trunk.png`, mipmapped.
- **The bush**, 256 square (painted at 512): a bramble from above, eight lobed leafy clumps in light greens, eleven big red berries
  with a white glint, a shadow down and to the right. The first two passes failed at play size: clumps like flat plates, then
  berries a pixel across and the greens too dark beside the drawn bush; the berries are painted large because the whole bush is about
  35 pixels on screen at the closest zoom. `textures/trees/berry_bush.png`, mipmapped.

**How they are drawn** (`VillageMap.TrunkAndBush.cs`), with the watercolour on and the painting there:
- **The trunk**: one quad a falling tree, from the foot the fall gives to its tip, stretched so the painting's foot lands on the foot
  and its top end on the tip; it lengthens as the tree tips over and lies under the falling crown. As wide as A27's trunk at the foot
  (its 96 pixels of 128 = 0.15 tiles, the quad 0.2). The fall's own alpha. Drawn where A27's strokes were.
- **The bush**: one sprite a patch, 0.72 of a tile across, nudged down and right as the clumps were, mirrored by the patch's own
  number; meshed with its chunk on the terrain counter beside the drawn ones (D366), never a frame. A bush whose wood is felled fades
  as itself (A433's departure keeps whether it was painted).
- With the watercolour off, or a painting missing (said once, loudly), the drawn ones exactly as before.
- **Still under the leaves**: a bush stands on a wooded tile, and the canopy is drawn over everything on the ground (A36, Joe's
  *"Everything under"*), so a bush shows at the wood's edge, through a gap, or once its tree is felled. Unchanged.

**Verification.** The probe's `trunk and bush:` line: both paintings there, their sizes, mipmapped (read off the image, as the pits'
probe does: the texture's own answer is not reliable); a trunk's quad puts the painting's foot on the foot and its top end on the tip,
the painting's width across; a trunk of no length lays none; a bush is one sprite. A433's `scenery fade:` line now wants the painted
bush (one sprite, marked painted) with the watercolour on. Seen in a window on a copy of his Larkspur quicksave at the closest zoom: a
tree with a bush felled, the fall and the bush left behind, drawn and painted side by side
(`larkspur-1221-art/6-trunk-and-berries-before-after.jpg`).

## 3. The yard things (A562) — ✅ BUILT, merged into `main` (A568) and pushed

**What was there.** Every building's yard (A86, `building-yards.md`) is made of a few dozen small helpers in
`VillageMap.Yards.cs` — a log, a log pile, firewood by level, a chopping block, a sawhorse, a stump, planks, stones, sacks, a barrel, a
crate, a ladder, a washing line — each flat colour inked in code, laid once with the building into its pieces (A85's runs).

**The painting** (`things.jsx`, piece `yard`; `textures/buildings/yard_things.png`, 1024 square, mipmapped): one sheet, each thing in its
own box seen from above, lit from the upper left, no cast shadow (each turns with its yard; the yard's own soft shade stays). Boxes, in
pixels: log 0,0 512×128 (its sawn end at the right); ladder 512,0 512×128; planks 0,128 512×192; firewood 512,128 512×192 (fifteen split
pieces side by side); sawhorse 0,320 512×256 (its legs, the log on it, the saw beside); chopping block 512,320 256 square (its axe in it);
stump 768,320; crate 0,576; barrel 256,576 (staves, a hoop, a lid); sack 512,576 (tied at the right); stone 0,832 192 square; a hung cloth
192,832. Each fills its box less 8 pixels a side, so the mipmaps never bleed. **The sack, the stone and the cloth are painted pale** and
tinted on the map by the colour the yard already gives them (a textured face is its colour × the painting), a little toward white.
The first sheet read washed out at play size, its pen thinning to nothing: **a yard thing shows at 20 to 60 pixels, so its pen is painted
about three times as thick as a big painting's, and its colours deeper.**

**How they are drawn** (`VillageMap.YardThings.cs`): `PaintedThing` lays one textured quad in the building's frame about where the thing
stood, its painted part the size the drawn thing was (the quad grown by the margin), turned with it, on a roof material of its own,
`RoofMaterial.YardThings`, so it rides the roofs' textured runs and is laid once with the building, never a frame. The helpers changed:
`Log` (so `LogPile` and the rest), `Firewood` (a short stack shows as many whole pieces as fit from the box's left; the full stack the
box), `ChoppingBlock` (A292's woodcutter still finds it: `BlockIn` takes a textured block too), `Sawhorse` (a soft shade under it now),
`Stump`, `Planks`, `Stones`, `Sack` (its drawn tie went with it), `Barrel` (an open barrel's contents, the goods' own colour, over the
painted lid), `Crate`, `Ladder`, and the washing line's cloths (the line and its posts stay strokes). The rest of the yard kit — boats,
racks, hay, troughs, coops, the handcart and the like — is still drawn, and stays on `art-inventory.md` until it is painted.

Yards are drawn only with the watercolour on, so there is no drawn twin to fall back to; a missing sheet is said once, loudly, as a
missing roof material is, and the quads draw flat.

**Verification.** The probe's `yard things:` line: the sheet there, 1024 square, mipmapped, the material that draws it; every box inside
the sheet and none over another; a crate one white textured quad on its box, square, where it stands; firewood whole pieces from the left
and the full stack the box; a sack and a stone tinted; an open barrel's contents over its lid, a lidded one the quad alone. Seen in a
window on a copy of his Larkspur quicksave, the woodcutter's, carpenter's, sawyer's, forester's, fisher's and the homes' yards drawn and
painted side by side (`larkspur-1221-art/7-yard-things-before-after.jpg`).

## 4. Tobin's team and wagon (A567, A570) — ✅ BUILT from every side, merged into `main` (A571), not pushed: side-on (A567), head-on, from behind and the four diagonals (A570)

**What was there.** Tobin's turnout was drawn in code (`VillageMap.Wagon.cs`, A422–A457): two draught oxen as the drawn ox with a yoke,
pole and horns on the head (A552 left them out of the painted animals for that reason), a wagon of flat shapes with a striped linen tilt
on hoops, its load under it, spoked wheels that turn as he drives; end-on (`WagonEnds.cs`) when his road runs up or down the screen; the
tilt rolled back over the load and the oxen grazing at his stand, and rolled on or off at the hitch (A457). The systems lane tilts the
turnout along a slanted road as a stop-gap (D1354, in its own file).

**What it is now (stage 1, side-on).** With the watercolour on and the team side-on, everything but Tobin himself is painted
(`VillageMap.TeamPainted.cs`; the one call is at the head of `DrawTheCarter`):
- **The oxen** are the Stonebridge ox (`beasts.jsx`'s `ox`), repainted on the cow's 640-wide canvas, its muzzle had been cut by the
  old one (`D:/Projects/brushes/larkspur/tobin/beasts_ox.jsx`): `textures/animals/ox.png`, 960 × 195, step, other step and graze, as
  every painted beast. Shortened to the drawn ox's length (0.8 of a cow's): at a cow's size the near ox's head ran into Tobin walking
  at its nose. The far ox a shade darker. The yoke is painted, on the near ox's neck.
- **The wagon** is painted as the parts the drawn one was laid from (`D:/Projects/brushes/larkspur/tobin/wagon.jsx`,
  `textures/tobin/wagon_*.png`, 200 px a tile): the bed with its load (hay, a sack, two casks, folded hides), the linen hood with its
  red stripe, two bare hoops, the rolled tilt, one spoked wheel (a ring, so the ground shows between its spokes), a length of pole,
  the yoke. So the wheels still turn as he drives, and the hood still comes off at the hitch: cut from its rolled edge back
  (`HoodShown`, A457's arithmetic), the bare hoops ahead of it, the roll shrinking as the tilt unrolls.
- **Laid where the drawn team was**: the same poses and swing order, squeezed across mid-turn (A452) and turned left by its transform;
  the systems lane's tilt applies to the whole turnout when its D1354 is on this branch (level until then).

**Still drawn**: with the watercolour off, the drawn team as before *(and end-on, until A570 below)*. **Stage 2** paints the end-on and the four diagonal
views, so a slanted road or bridge no longer needs the tilt. ⚠️ **What stage 2 replaces in the systems lane's tilt** (D1354 `27f0da39`, its fix `6ad7c1f6`, a level heading tilting exactly nought; on `slice/larkspur-round2`, all in `VillageMap.Wagon.cs` — `Carter.cs` and his heading untouched): `TobinTiltFor(heading, aims)`, held within `TobinTiltAtMost` (1.15 rad); the `_tobinTilt` field, eased in `StepTobin`; `TiltedAbout(feet, at, tilt)`, used in `PoseTobin` and `Squeezed`; and the probe's `TobinsTiltFaults`, called from the carter probe line, which must go with the tilt or that line reads ⛔.

**Verification.** The probe's `painted team:` line: every part painted at its size and the ox's sheet three poses across; the hood whole
on the road, none at his stand, never less as more comes down; the hood inside its cell, the yoke on the ox's neck. Seen in a window
(`--screen 1`, a copy of Joe's *w11-tobin-coming* save, a temporary uncommitted hook following him in), before and after: on the road,
mid-turn, yoked and loosed at the hitch, and at his stand (`larkspur-1221-art/11-tobins-team-before-after.jpg`).

**Stage 2, from every side (A570; Joe on sheet 11, *"looks right"*, and *"You can go on to the head-on, from-behind and four diagonal
views"*).** One model of the turnout, the ox and the wagon, seen the game's own way (`D:/Projects/brushes/larkspur/tobin/turnout.jsx`):
its length true on the map along the heading, its width a sliver where it points up or down the screen (the across axis's up-down share
a quarter, as the side-on wagon shows its far wheels just above the near), heights straight up; the ox's length shortened to 0.6 where it
points up or down, as the drawn end-on ox is. Four views painted — three-quarter toward (`se`), head-on (`s`), three-quarter away (`ne`),
from behind (`n`) — and mirrored for the left-hand four: the wagon (bed, hood, stripe, the driver's end dark with his board, the tail
open on the hay and two casks; head-on and from behind its wheels as thin uprights), 400 px square, and the ox in both steps, 240 px
square (`textures/tobin/wagon_<view>.png`, `ox_<view>_<step>.png`; 200 px a tile, as the side-on parts).
- **Which view** (`VillageMap.TeamViews.cs`): the eighth of a turn the team lies toward from the wagon, as `PoseTobin` lays them, held 8°
  past half-way to the next (`TeamViewHeldPast`) so a road that wanders about a boundary never flickers. Side-on is A567's, turned along
  the road by the systems lane's tilt within its eighth; the other views are upright. Drawn end-on by the systems lane's rule
  (`TobinDrawnEndOn`), head-on or from behind.
- **Laid**: every piece where the pose lays it, nearest last (by its foot on the ground); the oxen either side of the team's point, the
  pole and the yoke the painted pole laid between their ends; in the three-quarter views the wheels are the side-on wheel turned into the
  view, so they still spin. At his stand and the hitch, side-on as before.
- ⚖️ **The tilt stays.** The note above expected stage 2 to replace the systems lane's tilt. It doesn't: the tilt lays the pieces
  along a slanted road, and that's still right with the views on top. The views only pick which picture each piece shows. So
  `TobinTiltFor`, `_tobinTilt`, `TiltedAbout` and `TobinsTiltFaults` stand, and the drawn team (the watercolour off) keeps using them.
- **Verified** by the probe's `team views:` line (every painting at its size; the view nearest, held past half-way and no further,
  round the wrap at the left; the left-hand views the right-hand mirrored; across a sliver, along true) and in a window, before and
  after, on a copy of Joe's *w11-tobin-coming* save: driving in (three-quarter away, from behind) and, greeted by the hook, driving out
  (three-quarter toward, head-on) (`larkspur-1221-art/13-tobins-team-every-side.jpg`).

## 5. The holding pen and the drove (A564) — ✅ BUILT, merged into `main` (A568) and pushed

**What was there.** The holding pen (D1342) drew two rings round its footprint in code and a disc a head; a drove on the road a disc a
head; the build bar showed the pen with no card painting and no icon (the probe's one ⛔ on `main` since the pen merged, D1347).

**The hurdles** are the hurdle strip painted at Stonebridge and shown to Joe on sheet 4 (`textures/ground/hurdle.png`, 1152 × 96,
four woven panels a repeat, mipmapped, repeating), not the wattle: laid along each side of the pen's footprint at D1342's outer ring
(0.92 of its size), the wattle's width across (0.26 tiles), each side's panels starting at its corner (`VillageMap.PenPainted.cs`,
`HurdlesRound`). The strips are kept per pen until it moves or turns, never rebuilt a frame. A ruined pen's hurdles show faint.

**The beasts.** Every head in a pen and every head in a drove is the painted beast its pasture draws: a hen, a pig or a goat by its row
(`FarmBeastOf`), a fleeced sheep, else the painted cow. A pen's graze, each facing its own way by its scatter seed; a drove's walk,
facing the way the road runs at the leader (`DroveFacing`), stepping as it goes.

**The card and the icon** were painted in the build cards' and icons' own pipeline, copied for the piece
(`D:/Projects/brushes/larkspur/pen/`): the card a square of hurdles in three-quarter view with sheep in it, a hurdle swung open as the
gate, the road beyond (`textures/ui/cards/holding-pen.png`, 264 × 336); the icon a sheep behind a hurdle with a second running back,
in the icons' woodcut look, and its owed version with the gold medallion (`textures/ui/icons/buildings/holding-pen{,-owed}.png`).

With the watercolour off, D1342's rings and discs, as before.

**Verification.** The probe's `painted pen:` line: the strip there, 1152 × 96, mipmapped; a pen's four sides on its ring's edges, each its
side's length from its corner and the wattle's width, unturned and turned a quarter; a drove facing east and west as its road runs. The
probe's `ui icons:` and `build cards:` lines now find the pen's icon and card (52 cards, 52 painted). Seen in a window on a copy of his
Larkspur quicksave, beasts put in his empty pen and two droves posed on the meadow for the picture, before and after
(`larkspur-1221-art/8-holding-pen-before-after.jpg`).

## 6. The building sites (A565) — ✅ BUILT, merged into `main` (A568) and pushed

> ⭐ **Shown for every trade's building since A622** (Joe's *"okay"*). From A565 until then only the homes, the stores, the library and the hall drew the
> frame in play: a site's own `Kind` is `Builder` until the building stands, and `SiteRoofOf` asked for that trade's building. It asks now for the trade the
> building will employ (`EmployedBy`), the infirmary, the church and the orchard in their own looks; their stages needed no new painting. **Probe
> `building stages:`** (`Main.SiteKindsProbe.cs`): on a copy of the village the sim itself raises a site and a finished building of every kind, and the two agree.
> **A finished building stands where its frame stood** (A630), at once, after a save and a load, and where it is moved to: the sim gives it a new id, and with the
> door in the middle of the long wall a number picks the end, so the sim keeps the site's (`RaisedFromSiteId`, D1387) and `LaidOutBy` lays it out by that. 0 is
> none (the founders', one laid out free, an older save): by its own id, as before. ⛔ The number lays it out and nothing else: what a mill, a bell, a copper or
> a tavern is doing is asked by its own id (`DrawPaintedBuilding`'s `id`). The same probe line asks all of it, and moves a bakery and a barn eight times. ⚠️ A chapel rebuilt into a church keeps the plain box over the standing
> chapel (`RebuildsChapel`); a builder's hut costs nothing, so it has no stages to show.

**What was there.** A site was its footprint drawn as a flat box, its fill rising from the building's bottom edge as materials came and
work was done (`VillageMap.cs DrawWorkplaces`); an orange box while trees or rubble still stood on its ground.

**Joe's pick (a): the frame**, raised on each building's own footprint and roof (`VillageMap.SiteFrame.cs`, `SiteFrameDrawing`), in five
stages by the share the site shows (`SiteShown`, materials and work together):

| stage | shown | what goes up |
|---|---|---|
| 1 | 0 → 0.15 | the ground cleared (an earth wash), the walls strung, footing stones laid round them — one at every corner, none more than 0.6 tiles apart |
| 2 | 0.15 → 0.30 | a post on each footing |
| 3 | 0.30 → 0.42 | the four wall plates, each braced at its corner |
| 4 | 0.42 → 0.62 | the roof's frame as its roof will run (`RoofFaces`'s rule: a gable along a long building, a hip otherwise): the ridge and the hips, then the rafters from the middle out, a hip's jacks on its ends |
| 5 | 0.62 → 1 | roofed from the eaves up, every face cut the same share of the way to its ridge, in the building's own material and colour, lit as its finished roof |

Each stage fills a piece at a time, so a site visibly moves with every load and every hour. **Where:** a yarded building's frame
stands on its roof's own part of the ground (`LayoutOf`, as its finished roof does, so it follows where the door fell); a house, a
cottage or a manor on the whole footprint. **What it stands as:** the trade's own building (`WorkplaceLookOf`), a store
(`StoreLookOf`), or a house, a library or the hall by its kind (`SiteRoofOf`); the forms with walls and a pitched roof
(`RaisedAsAFrame`: a roof, a mill, a market, a chapel, a church, a cloister).

**What keeps the box:** a site whose ground is still being cleared (the orange box is the signal); any site not raising a new building
(`RaisesANewBuilding`) — a pull-down, a repair, a re-roofing, a hearth, a paving, a fence, a rebuild after a fire, a house's or
a chapel's rebuild — each has its building standing under the site, and a workplace's site draws on top of it; any kind with no roofed
look (a fence, a field, a cemetery, a well, a stall, a yard). A bridge has its own works (`painted-bridges.md §10`, A627). These stay `art-inventory.md §17`'s rows.

**The painting** is one sheet (`textures/buildings/site_frame.png`, 1024 × 256, mipmapped; `things.jsx` piece `frame` in
`D:/Projects/brushes/larkspur/ps/`): a squared timber the sheet's length with no ends, stretched along every plate, brace, ridge and
rafter; a post's end grain; two footing stones; bold ink, since a beam shows four or five pixels wide at the closest zoom. Laid per
site and per hundredth shown, kept until it moves, turns or shows more (`_siteFrames`), never rebuilt a frame. With the watercolour
off, the box as before.

**Verification.** The probe's `site frame:` line: the sheet, its boxes apart; footings at every corner and at most 0.6 apart; each
stage's counts at its end (nothing at the start; every footing and no post; a post on each and no plate; four plates and braces and no
rafter; every timber and no roof; two faces); the roof half up its slope halfway through the roofing and at its ridge at the end; never
fewer painted pieces for more shown; a hip's four hips first, every timber inside its eaves; the forms that raise a frame; a new
building's site framed, a pull-down, a repair and a rebuild not. Five breaks, five caught. Seen in a window on a copy of Joe's
Larkspur quicksave, six houses and six granaries marked on his meadow at six shares (`larkspur-1221-art/9-building-sites-before-after.jpg`).

## 7. The villagers (A566) — ✍️ MOCKED; Joe: *"yes to the parts kit, go on"* — 🔨 stage 1 (adults walking) built and merged into `main` (A569, A571), `villagers-painted.md`

**What is there.** Every villager on the map is drawn by code (`PersonPainter.cs`, A93's manuscript look): flat shapes with ink
outlines, assembled per villager from their id (skin, hair, coif, the household's dye), their stage, trade, pose, hold, beat and what they
carry — three poses, up to 32 beats of work, every trade's tool, child, adult and elder. The one painted figure is the minstrel (A537),
one traveller, ten poses, painted whole by hand (`VillageMap.MinstrelPainted.cs`).

**The mock** (Joe's pick: *"two or three painted villagers mocked beside today's drawn ones, not painted in full"*): three of the
villagers standing at the crossroads in his Larkspur quicksave, painted like for like in the minstrel's hand on the villagers' own
proportions — the farmer with the fork (toward us, blue cloak, linen collar, red cap), the hooded one (a brown hood, a pale mantle over a
long blue gown), the carrier with a wicker pack (from the side, walking). Script `D:/Projects/brushes/larkspur/people/villagers.jsx`;
sheet `larkspur-1221-art/10-villagers-mock.jpg`: each beside its drawn self at 3× the closest zoom, the three dropped into the crowd at
true size and 2×, and the paintings large.

**What it shows.** At the map's true size (an adult about 60 pixels on his screen at the closest zoom) the painted figures keep today's shapes; what
changes is the watercolour's texture and softer colour, which makes them sit with the painted buildings, beasts and ground. Painting
every villager whole, as the minstrel was, would mean every trade × pose × beat × stage × carried good: thousands of pictures, so it is
not a route. **The route the art lane recommends** is the portraits' (`villager-portraits.md`): a kit of painted parts — heads by hair and
coif, cloaks, tunics and gowns by pose, legs by stride, arms by hold, each trade's tool, the carried goods — painted pale and tinted by
the villager's own colours, laid by `PersonPainter`'s existing poses and beats in place of its polygons. An estimate, not a count: 150 to
250 part paintings, in stages (walkers first, then each trade's work), every stage before and after for Joe.

**Joe's answer** (relayed by the coordinator): ***"yes to the parts kit, go on"***. The kit, how it is laid and the stages are their
own spec, `villagers-painted.md`; stage 1, adults walking, built and merged into `main` (A569, A571).

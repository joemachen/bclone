# Spec: the villagers painted, from a kit of parts

> **Status: 🔨 STAGE 1 (adults and children walking) ✅ BUILT (A569), merged into `main` at Joe's *"merge it all"* (A571, `f5861731`), not pushed — sheet 12
> (`larkspur-1221-art/12-villagers-walking-before-after.jpg`); the go for stage 2 his.** Later stages planned (§8), none started. Joe's word, relayed by the coordinator, to A566's recommendation (`larkspur-art.md §7`, notes sheet 10): ***"yes to the
> parts kit, go on"***.
>
> Owner: Joe + Claude Code · art lane. Neighbours: `larkspur-art.md §7` (the mock and the route), `villager-portraits.md` (the
> pale-tinted-parts method this copies), `villager-art.md` (the drawn figure, A93), `villager-animation.md` (the beats), 
> `art-inventory.md §17.1` row 1 (the register).

## 1. What it is

Every villager on the map is drawn by code today (`PersonPainter.cs`): flat polygons with an ink edge, put together per person from
their id (skin, hair, head covering, the household's dye) and from what they are doing (pose, hold, beat, load, coat). Under Joe's rule
(A561) that is a stand-in: everything you see is painted.

Painting whole figures, as the minstrel was (A537), is every trade × pose × beat × stage × load: thousands of pictures. **So the parts
are painted, once, pale, and the game lays them.** `PersonPainter` keeps deciding *where* everything goes, in its own units and poses
and step beats; for the figures the kit covers, each polygon it would have filled is a watercolour part painted in Photoshop, tinted
by that person's own colours. A person keeps their look, a household its dye, a trade its gown, exactly as now, because the same
code (`Who`) still picks them.

## 2. Stage 1: adults walking

**Covered** (`PersonPainter.FromTheKit`): an **adult** (and a **child**, which falls out of the same parts, §6) **walking**, hands
free (`FigureHold.None`), nothing carried, no tool out, no handcart, not cold, no paper, posy, pail, garden fork, snares or farmyard
basket — in any trade, toward us, away or from the side, both step beats, with or without the leather cloak or the wool coat.

**Not covered, still drawn** (each a later stage, §8): standing, talking, at work; a tool in hand (everyone walking to their work
holds it); a load; an elder (the stick is a tool); the handcart; the cold. With the watercolour off the villagers are dots, as now
(`PaintsPeople` is the watercolour switch, so "the drawn figure with the watercolour off" does not exist: off is the dot).

⚠️ **For a while the map shows both:** painted walkers among drawn workers and carriers, until the later stages are in. That is
the staging Joe chose (*"in stages, walkers first"*), not a fault.

## 3. The parts

Painted by `D:/Projects/brushes/larkspur/people/kit.jsx` in the minstrel's and the mock's hand (`bonfire/ps/wc.jsx`: wash, dabs,
glaze, pool, pen), each on its own sheet the size of a figure's canvas (`CanvasW × CanvasH`, 1.7 × 1.55 figure heights) at 512
pixels a height, in the place `PersonPainter` puts that shape for the reference adult (sway 0, stoop 0, the head at its grown size).
Shipped at 256 pixels a height (`textures/people/kit/`, 436 × 397), which is exactly the figure's canvas at the bake (64 pixels
tall, supersampled 4). **Stage 1 is 57 parts, 32 of them tinted: 89 paintings, painted in 5 min 19 s, shipped in
527 KB** (A569; painted at full size and halved, premultiplied, by `larkspur/kit/export.py`).

- **A tinted part** is painted twice from one seed, in greys `#505050` and `#d0d0d0`, side by side in one 872-wide file — the
  portraits' rule (`villager-portraits.md §2`): per pixel, colour = dark + (tint − `#50`) × (light − dark) / (`#d0` − `#50`), so the
  washes, glazes and pen pass through any colour. A part in its own colours is one 436-wide file.
- **A limb** (sleeve, hose, neck) is one painted bar along a reference segment; it is laid along any segment the pose asks for,
  its length stretched to fit and its width kept — so every arm and leg `PersonPainter` draws as a `Limb` is the one painting.
- Imported as Godot `Image` resources (`importer="image"`), read once on the main thread into a kit that never changes again, so
  figures are still painted on the thread pool (D1192).

| Group | Parts | Tint |
|---|---|---|
| Gowns | front (also from behind) and side, at ankle, calf and knee — six | the gown |
| Gown's dress | the belt; the linen collar at the throat; the apron | own; own; the apron |
| Legs and feet | the hose limb; a shoe toward us (mirrored for the other foot), a shoe from the side | the hose; own |
| Arms | the sleeve limb; a hand | the sleeve; the skin |
| Head | the neck limb; a face toward us and from the side; the eyes, the eye-whites (laid as strongly as `Eyes` shows them on that skin), the cheeks, each both ways | the skin; own; own; `CheekOn` |
| Hair | behind the face toward us; the fringe toward us; the back of the head; behind the face from the side; the fringe from the side | the hair |
| Coverings | coif and its chin strap, the coif's cap, the hood (liripipe), straw hat, felt hat (also the fisher's bucket hat), kerchief, red cap, chaperon, the bee veil and the face through it, scholar's cap and tippet; the wool coat's knitted cap | own, but the hood, the felt and the veiled face by theirs; the cap by the dye |
| Coats | the cloak behind (front and back view, side), its front (toward us, away, side), its collar three ways | the cloak; the collar (fur, or the wool's own) |
| Trade cloth | the priest's stole three ways, the keeper's shoulder cloth three ways | own |

## 4. How a figure is laid

`PersonPainter.FromTheKit(key, kit)` walks `Paint`'s own order — coat behind, legs, gown, arms, coat in front, cloth, stole, head,
wool cap — and for each shape lays its part where that shape would have been:

- **The gown's group** (gown, folds, belt, apron, collar) is sheared as the gown is: its top moved by the lean (`Stoop + Sway`), its
  hem by `hs` (the sway's counter-swing and the step's hem swing, A130). The apron is stretched from its top to the gown's hem.
- **Limbs** go along `PersonPainter`'s own segments: `Shoulder(…)` to the hand, the hip to the foot, the neck from the shoulders to
  the head; the side's lifted knee is two layings.
- **Feet** are moved by the step's lift; the right foot toward us is the left one mirrored.
- **The head's group** is moved to `(hx, hy)` and scaled by `HeadK` for a child; a face under a coif or a hood is scaled to the
  face `Hat` would have drawn there.
- **Walking left** is the whole figure mirrored, as the drawn one is (`Canvas.Flip`).

Laid in premultiplied floats at the supersample, averaged down to the bake. **An ink line is grown round the whole silhouette,
under the paint** — the drawn figure's `Finish` reach, the ink at 0.92 — and **no light ramp is laid over it**: each part has its
own light. *(Built first without the line, as the minstrel's painting is (A537): at the map's size the pale-edged parts melted into
the grass and the people read washed out beside the drawn ones. With it they stand off the ground as the drawn ones do, and the
watercolour is still in every part — A569.)* Same canvas, same feet: a painted person stands, steps, rises, tilts and casts its shadow exactly as the drawn one
did (`VillageMap.PeopleMotion.cs` unchanged).

**Tints** are `Who`'s own colours, exact. *(A 6 % wash toward the paper, as the portraits have, was tried and dropped: on the
grass it only paled them — A569.)* The tint is laid as §3 says.

## 5. Where it plugs in

- `VillageMap.PeoplePainted.cs`: the kit read once (`res://textures/people/kit/`), and `PaintOf(key)` — the kit's figure if the
  key is covered and the kit is whole, else `PersonPainter.Paint(key)`. Both of the map's doors use it (`CachedPerson`,
  `PaintedOrAsked`), so a figure is still painted once per key and kept (A93, D1192): nothing is rebuilt per frame.
- `PersonPainter.Painted.cs` (`PersonPainter` made `partial`): the kit, `FromTheKitCovers`, `FromTheKit`. Godot-free, pure.
- A part missing from the kit: said once, loudly (`GD.PushError`), and every figure drawn as before.
- ⛔ View only: nothing in the sim, the data or the tests changes.

## 6. Children

A child is drawn by `PersonPainter` as the adult figure at 0.62 of the height with a head 1.36 / 1.12 the size, the gown always to
the knee, bare-headed: so the same parts, laid on the smaller canvas and the head's group scaled, are a child. Covered in stage 1
if it reads at the size in the window — **it did (A569): children are covered**, seen beside the adults in the window and at 2× on
sheet 12.

## 7. Guards — the probe's `painted people:`

The kit whole (every part there, the size it should be, tinted parts twice as wide); every walking key of every trade, three ways,
both beats, coat and wool, adult and child, is the kit's (`FromTheKitCovers`), and a key with a tool, hands at a tool, arms full, a load, an elder, standing,
talking, a cart, the cold, paper, the pail or a third beat is not; a covered figure is laid (not the drawn one's bytes), on the drawn one's canvas, its feet where they were; the gown's
colour shows in the gown, the hose in the leg, the dye in the cloak (each pixel nearer that tint than any other trade's); the two
beats differ; a figure walking left is the right-walker mirrored; the same key twice is the same bytes; the map's own door gives
the kit's figure with the watercolour on.

## 8. The stages after this one (the plan)

Each stage stops with before and after pictures for Joe; nothing merges without his word.

1. **Adults walking** (this). ~55 parts.
2. **Walking with something** — the arms by what they hold (`FigureHold.Tool`, `Front`, `Hug`) and each trade's tool carried to
   work (fork, spade, axe, hammer and mallet, rod, bow, pick, crook, peel, saw, book, basket, oar, sickle, smoker, rake, shears,
   snares, milk pail), the shoulder loads and the armfuls by good, paper, posy and pail, the handcart, the cold's hug. The
   biggest stage by count: ~25 tools and ~45 goods (many goods share a sack, a basket or a bundle tinted), ~80 parts.
3. **Elders** — the hood and the stick, the stoop and the grey hair; and standing still and talking (the raised palm) for
   everyone. ~10 parts.
4. **At work** — each tool's beats (`WorkPose`: raised, the stroke; the dig, the lift, the toss; the cast; the sower's reach and
   toss; the shears; the milking crouch), the stooped body, the earth and clods, the mourners and the wave. The tools of stage 2
   turned by `WorkPose`'s angles, as the drawn ones are; the bent gown and the crouch painted. ~40 parts.
5. **What is left** — Tobin painted as one of these (A567's turnout stays), the foot shadow (register row 3), and a sweep of the
   register's people rows (§17.1) to say what is still drawn.

About 185 parts in all, inside A566's estimate (150–250).

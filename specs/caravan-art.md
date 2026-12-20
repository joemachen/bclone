# Spec: W11's look — the overland caravan and the cart road, mocked

> **Now (A543, 2026-12-20): HIS FACE AND PERRIN'S ON THE ALERTS THAT SAY THEY ARE ON THE ROAD (§12). BUILT, merged into `main` at Joe's word and pushed (`3ae86718`, A546).**
>
> **Now (A542, 2026-12-20): HIS PICTURE AT THE HEAD OF HIS WARES (§11), THE PAIR TO PERRIN'S. BUILT, merged into `main` at Joe's word and pushed (`3ae86718`, A546).**
>
> **Now (A465, 2026-12-12): TOBIN STAYS UNDER THE CROWNS, HIS BUBBLE COMES OVER THEM (§10) — Joe: *"tobin should go under tree
> crowns like he does. bubbles should show above tree crowns because they are a UI element"*. ⭐ Merged into `main` at his word (A466,
> *"Merge"*, `b36a45f5`).** *(Read "WHY TOBIN GOES UNDER THE TREE CROWNS, READ … ⏸️ HIS PICK. Nothing built." for A462 until A465.)*
>
> **Now (A458, 2026-12-12): THE HITCH MERGED INTO `main` AT JOE'S WORD (*"Merge art"*, `ef9e1a99`).** *(Read "BUILT on `art` … ⏸️ his look" until A458.)*
> **(A457, 2026-12-12): THE HITCH BUILT on `art` (§8) — Tobin's oxen put to the pole over the last day before he sets off, and
> out of it over the first day after he draws up, instead of jumping; ⏸️ his look at the GIFs and the merge at his word.**
> **(A456, 2026-12-12): THE TURN LOOKS RIGHT TO JOE AND IT IS MERGED INTO `main` AT HIS WORD (*"b1, turn looks right, merge art"*).** *(Read "BUILT on `art`" until A456.)*
> **(A452, 2026-12-12): TOBIN'S FEET AND HIS TURN BUILT on `art` (§7) — his feet and the oxen's step as the wagon rolls, and a
> change of side a short turn of about half a second instead of the instant flip; ⏸️ his look at the GIFs and the merge at his word.**
> *(The status below is A433's.)*
>
> **Now (A459, 2026-12-12): end-on views up and down the map BUILT on `art` (§9, Joe's pick B, *"B, front and back"*) — ⭐ merged
> into `main` at his *"Merge art"* (A460, `d9ba976d`), ⬆️ pushed at his *"push"* (A461).** *(Read "⏸️ his look at the GIFs and the merge at his word" until A460.)* *(A457's hitch, §8, merged at A458.)*
>
> **Then (A433, 2026-12-08): C1 and K2 BUILT on `art` — Tobin's covered wagon on his road, unhitched with the oxen grazing at his
> stand (§6.4); R2 stays D1108's packed lane at Joe's K6 (T1). ⭐ Merged into `main` at his *"Merge"* (A434, `92b359b2`), ⬆️ pushed at his *"Push main"* (A435).** *(The status below is A423's.)*
>
> **Status: ✅ JOE'S CALLS IN — ALL FOUR AS RECOMMENDED (A423, 2026-12-06, *"All as recommended"*, typed in the art
> session): C1 the covered wagon, its tilt rolled back at the hall; the oxen unhitched and grazing there; R2 the cart track;
> paved as any path. NOTHING BUILT — the pictures wait on W11's systems spec and its answers to §4.** *(Read "✍️ MOCKED
> (A422) — ⏸️ JOE'S PICKS BY EYE (§3)" until A423.)* Asked by the coordinator from
> Joe's *"Window photos, then W11"* (typed in the coordinator's session, 2026-12-06): the overland neighbour's wagon and team,
> from the map's edge to the hall, and the cart road beside dirt, gravel and cobble — pictures only, in brushes, no game code;
> each sheet labels which parts the systems rules decide. His picks go into the systems spec's look section once W11 is
> specced; the rules themselves (§4) are the systems lane's.
>
> Neighbours: `trade.md §4.7` (tier 2 — carts, the caravan and the cart path; call 8), `handcart.md` (the village's own cart),
> `paving.md` (gravel and cobble), `painted-paths.md` (how a worn path is drawn), `bushes-and-animals.md` (the cattle).

## 0. His words, and what this is

The caravan is his (`trade.md §3`, call 8): *"carts will eventually automatically create pathways as they are used … one pass
in a direction by a cart makes a path. so the trading cart drives in from off screen and makes a path as it goes."* And
earlier: *"another wheeled caravan type-trader should show up from off-map, and connect a major cart path from off-map leading
to the town hall."* `trade.md §4.7` turns that into rules — the caravan drives in from off the map on the boat's clock, to the
town hall, and its pass lays a path from the edge to the hall, drawn at once and faster at the next spring re-pricing (D358).
None of it is built. This spec is only the **look**: what the wagon, its team and its road could be, in the game's own brushes.

## 1. How the mocks were made

In the game itself, not drawn: a scratch copy of `art` (`D:\Projects\brushes\w11\game`, never committed) with one scratch
file, `VillageMap.MockW11.cs`, and three small patches (`patch_game.py`, `patch_game2.py`), on a copy of his
`w10-sheep-by-boat`, paused, the watercolour on, the panels hidden, 1600 × 1000 at the closest zoom (about 60 px a tile).

- **The road** is laid in the real sim layer — `world.Paths.Tread` to a packed path's wear along a route, then
  `Paths.Decay(0)` to classify it — so the game's own path brush draws it (R1). R2, the cart track, is a scratch change to
  `PaintedPaths` (a cart tile's half-width 0.25, flagged in the field's blue byte) and to `valley_terrain.gdshader` (two
  wheel ruts at 0.58 of the half-width, a grass crown down the middle). Paving is the real `Paths.Pave`: the last 10 tiles
  cobbled, 24 more gravelled.
- **The route** is hand-drawn round the woods: in from the east edge at (59, −8), west along the open meadow, down past the
  mill to the hall's doorstep (10, −4) — 70 tiles. The sim's own route over the cost field (`TravelCost.RouteFrom`, 54 tiles
  from the same edge) runs under the woods' canopy, which hides wagon and road alike; so does the west edge's. **That is a
  finding for the rules (§4, S2), not a look.**
- **The wagon and team** are painted by the game's own painters: two oxen are `BeastLook`s (the cattle's body, a dun hide,
  horns), drawn walking by `DrawTheLook`; the carter is the person painter's merchant walking; the wagon is new paint
  (spoked wheels, a plank bed, a pole, a linen tilt on hoops or the load). The handcarts are the village's own
  (`handcart.md`), pushed by the neighbour's carters.
- ⚠️ **Both fades run on game ticks** — the path field (`PathFadeAt`) and the road field (`RoadFadeAt`) — so a paused
  game shows no new path or stone until it runs. The scratch copy snaps them. Not a bug: in play the clock runs.

Sheets: `D:\Projects\brushes\w11\w11_caravan.jpg`, `w11_road.jpg`; every frame in `D:\Projects\brushes\w11\final\`.

## 2. The mocks

### 2.1 The caravan (`w11_caravan.jpg`)

- **C1, the covered wagon** — a linen tilt on hoops with a red stripe, two oxen, the carter walking at their heads. Reads
  as *travelling trader* at a glance; the load is hidden.
- **C2, the open wagon** — the load shows: hay, casks, hides, sacks. Legible (what the neighbour brings is seen), but reads
  as a farm cart as much as a trader.
- **C3, the handcarts** — three of the neighbour's carters, each with a handcart, no beasts. Small beside a wagon; reads
  as a peddlers' file rather than *a caravan*.
- **At the hall** — the wagon standing: the tilt rolled back to the hoops so the load shows, the oxen out of the pole and
  grazing beside it, the carter at the tail.
- Winter (C1 on the snowed road) and pulled back (the whole road from the east edge toward the hall).

### 2.2 The cart road (`w11_road.jpg`)

- **R1, a villagers' path** — the cart's pass worn to an ordinary packed path: what call 8 and today's rules give. No new
  rule; it looks like every other path in the village.
- **R2, a cart track** — wider (half-width 0.25 against a path's), two wheel ruts, a grass crown down the middle. Reads as a
  road somebody drives, not one somebody walks.
- **Paved** — R2's last stretch cobbled and gravelled by the village with the paving that exists; the stone covers the
  ruts, as it should. The village's own dirt, gravel and cobble beside its houses for scale; all three in winter.

## 3. Joe's calls — ✅ all four as recommended (A423, *"All as recommended"*)

⭐ **What follows from them:** the caravan is C1 — a covered wagon with two oxen and a carter on the road, its tilt rolled
back at the hall so the load shows while it stands, the oxen out of the pole and grazing; the road is R2, a cart track
wider than a path with two ruts and a grass crown, which the village may pave like any path. ⚠️ **R2 rests on S4**: the
view cannot tell a cart's tile from a walker's, so W11's systems spec must give it a mark the view reads. Until then
nothing is built; the art lane paints these once the systems half is in `main`.

| # | Call | Options | ⭐ Recommended |
|---|---|---|---|
| K1 | The caravan's look | C1 covered · C2 open · C3 handcarts | **C1 on the road, its tilt rolled back at the hall** so the load shows while it trades — a traveller from far off, and what it brings seen where it matters |
| K2 | Standing at the hall | the oxen left in the pole · unhitched and grazing beside it | **Unhitched and grazing** — it says *staying a while*; hitched again when it leaves |
| K3 | The road's look | R1 a villagers' path · R2 a cart track | **R2** — his *"major cart path"*; it reads apart from the village's own paths. ⚠️ It needs the sim to say a tile was made by wheels (S4); R1 needs nothing |
| K4 | Paving the cart road | as any path · never | **As any path** — the paving that exists covers it (the frames show it) |

## 4. What the systems rules decide — the seams, not the art lane's

- **S1 The edge.** The overland neighbour has no map edge today (neighbours carry a direction in words only). Which edge
  it enters by, and whether that is the same every visit.
- **S2 The route through woods.** The one cost field's route from either side edge runs under the woods' canopy; a wagon
  and its road drawn there are hidden. Whether a cart road keeps to open ground (a cost for trees), cuts through, or the
  caravan clears its trees.
- **S3 How many, how often, where it stands and how long.** On the boat's clock (`trade.md §4.7`). One wagon or several;
  the hall's doorstep, beside the post, or the market; how many days.
- **S4 Whether a cart's tile is anything but a path.** Call 8 makes it a path. R2 needs a mark the view can read — a grade
  of its own or a wheels flag on the tile — so the view can draw it wider; the view cannot tell on its own.
- **S5 Whether it fades.** A path fades unwalked; the caravan renews its road each visit. Whether it fades between visits
  as a path does, or keeps.
- **S6 Walking on it.** Drawn at once, faster at the next spring re-pricing (D358) — unchanged by the look picked.
- **S7 The neighbour's colour.** Neighbours have no colour; C1's red stripe is a placeholder for one if the rules give it.

## 5. Not in this spec

The wagon's icon, a card for the caravan, the sounds, the boat. The village's own ox cart (Phase 8, D789).

## 6. ✅ On the real Tobin — C1 AND K2 BUILT ON `art` (A433, 2026-12-08, Joe: *"Yes, all four"* — K5 yes, K6 T1); MOCKED AT A432

W11 is built and in `main` (D1102–D1111, `specs/caravan.md`): one ageless carter, Tobin, on the sim's own road, standing **at the
trading post** (his move from the hall, D1104), drawn by a systems stand-in (`VillageMap.Carter.cs`: flat shapes in the boat's way)
that the art lane replaces (`caravan.md §8`). His track is already painted: D1108, at his pick after he called D1107's dark rut
lines *"so... ugly"*, makes ground his wheels marked **a packed lane of the village's own paths** — and he merged it (*"Looks
right, merge"*, D1110). So K1 and K2 carry over unchanged; **K3 (R2, the ruts) needs asking again**.

### 6.1 How the mock was made

A scratch copy of `art` (`D:\Projects\brushes\tobin\game`, never committed): A422's own painters (`VillageMap.MockW11.cs`'s wagon,
oxen, yoke and carter) in one scratch file, `VillageMap.MockTobin.cs`, drawn at the stand-in's own pose (`WhereTheCarterIs`: the
road smoothed, the heading) with a switch, and a second switch for ruts. On a copy of his `w11-tobin-coming`, run at 5× until
Tobin was well on the map, then filmed at 1× at 60 px a tile; then on until he stood at the post (`render.gd`, `run.sh`).

### 6.2 What it shows (`D:\Projects\brushes\tobin\tobin_sheet.jpg`)

- **Today's stand-in** beside **C1 on his road** (the covered wagon, two oxen at the yoke, Tobin walking at their heads, facing
  the way he drives — left or right, as every figure on the map is drawn) and **K2 at the post** (the tilt rolled back over the
  load, the oxen out of the pole grazing beside it, Tobin at the tail, the greeting chevron over him while he waits).
- **His track three ways:** T1 today's packed lane (D1108); T2 A422's R2 for reference — ruts and a grass crown painted *into the
  ground* by the terrain shader, wider than a path; T3 ruts drawn over the map along his road — which read as rails again, over
  the tree crowns, as D1107's did. T3 is shown only to say why it is not offered.

### 6.3 His calls

| # | Call | Options | ⭐ Recommended |
|---|---|---|---|
| K5 | Build C1 and K2 on Tobin now | yes · not yet | **Yes** — his own picks (A423), unchanged; only the stand at the post is new, and the post is where he stands |
| K6 | His track | T1 keep the packed lane (D1108) · T2 R2 in the ground | **T1** — he approved it in play, and it is the village's own look. T2 is a bigger piece of its own: a wheels flag into the path field and the terrain shader, as A422 mocked it — his to ask for later |

**Files outside the lane's table, for his OK by name** (view only): `VillageMap.Carter.cs` — the stand-in's drawing replaced
(its pose, click and probe doors kept); a new `VillageMap.Wagon.cs` — the wagon, oxen and yoke painters (A422's, tidied), beside
`VillageMap.Beasts.cs`'s `BeastLook`; `Main.CarterProbe.cs` — the probe's carter line grows a check of the painted pieces. T2,
if he picks it, adds `PaintedPaths.cs` and `ValleyTexture.cs` (and the lane's own `shaders/`).

### 6.4 Built (A433)

- **His answers:** K5 yes — C1 and K2 built now; K6 T1 — his track stays D1108's packed lane (R2's ruts in the ground stay a piece of
  their own, his to ask for).
- **`VillageMap.Wagon.cs` (new).** `PoseTobin` poses the turnout where `WhereTheCarterIs` has him — the one place the drawing, a click
  and the probe read: hitched while he drives (setting out, coming in, leaving), the near and far ox ahead of the wagon and Tobin at
  their heads; unhitched at his stand (`Arrived` and not `Leaving`), the oxen grazing ahead of the wagon, one each way, and Tobin at the
  tail. He faces the way he drives, left or right (`TobinFacesAfter`: a heading leaning more than 0.2 either way sets the side, a drive
  straight up or down the map keeps it). The painters are A422's, tidied: the wagon (bed, planks, tilt on hoops with the red stripe,
  spoked wheels turning by the tick; at the stand the tilt rolled to the front over the load and the pole grounded), the oxen by the
  pastures' `DrawTheLook` with horns and a yoke, Tobin a merchant's figure from the people's cache. The chevron bobs over him while he
  waits to be greeted.
- **`VillageMap.Carter.cs`:** the stand-in's drawing, colours and `Oval` gone; a click and `PoseTheCarter` read `PoseTobin` (the
  wagon's bed and Tobin's figure, as drawn). The road's shaping and pose are unchanged.
- **The probe's `carter:` line** (`Main.CarterProbe.cs`) grows four checks: driving, hitched with the oxen ahead of the wagon and Tobin
  ahead of them; facing the way he drives and keeping his side up or down the map; at his stand, unhitched with the oxen ahead and
  Tobin at the tail; leaving, hitched again.
- ⭐ Merged into `main` at his *"Merge"* (A434).

## 7. ✅ His feet and his turn — BUILT ON `art` (A452, 2026-12-12, Joe's Willowdale notes 4 and C2)

Joe, relayed by the coordinator: *"Tobin's facings: keep left and right only, but add a short turn instead of the instant flip - ill
need to see a gif of it in action please."* And note 4: Tobin's feet did not move while the wagon drove.

### 7.1 What is built (`VillageMap.Wagon.cs`, view-only, nothing hashed)

- **His stride is a walk like the people's.** The wagon keeps a `Walk` (A130's record) a frame — where it was, how far it has rolled,
  whether it rolls (`StepTobin`, from `_Process` beside the people's clock) — and Tobin is drawn through `MotionOf` on that distance:
  his feet step as the wagon rolls and he stands a quarter-second after it stops (`StandAfterSeconds`). The oxen's step and the wheels'
  turn are paid by the same distance (three steps a tile), so nothing slides.
- **Two facings, and a turn between them.** The turnout is kept as an angle round — 0 facing right, π facing left — that swings to the
  side `TobinFacesAfter` sets at half a turn in `TobinTurnSeconds` (0.55 s) of the people's clock (paused it holds; at speed it is no
  quicker than the people's own pace). Square on it is exactly ±1, so a drive that does not turn looks as before.
  *(Four ways since A459, §9: `TobinFacesAfter` became `TobinAimsAfter`, and a drive straight down or up the map turns end-on.)*
- **Mid-turn** the side-on pieces (wagon, oxen) are drawn squeezed to the cosine of the turn, never narrower than `TobinNarrowest`
  (0.3), so the picture changes side narrow and never at full width; the team swings round the wagon on a flattened circle —
  in front of it (toward us) when the turn starts driving down the map, behind it driving up — drawn in that order; Tobin shows his
  front or back pose half-way round, his side pose otherwise. The pole is drawn from the wagon to the near ox's yoke wherever the
  team is.
- **What waits on Joe's eye:** the 0.55 s and the 0.3; the swing's depth (0.45 of a unit); the hitch at the stand still pops from
  grazing to yoked (pre-existing, unchanged — a follow-up if he wants it eased). *(Eased at his pick: §8, A457.)*

### 7.2 The probe (`carter:`, `Main.CarterProbe.cs` → `TobinsStrideAndTurnFaults`)

Sixty frames of a straight drive at 0.03 tiles a frame: walking, his step changing six times or more; fifteen still frames: standing.
Two turns from rest, heading (−1, 0.3) and (−1, −0.3): 24–40 frames at 60 a second (0.4–0.67 s), swinging round the front and the back
respectively, the front and back poses half-way, and no frame's drawn width stepping more than 0.65 — a flip from +1 to −1 is 2.
Red-checked 3 of 3 (A452).

### 7.3 Filmed

Windowed, `--fixed-fps 30`, on a copy of Joe's `w11-tobin-coming` save (Willowdale had no carter by Year 50: his blue moon falls 48–58),
a temporary uncommitted hook (never in a commit): `D:\Projects\brushes\willowdale-notes\tobin_turn_close.gif` (the turn up close, zoom
48), `tobin_stride_close.gif` (his feet driving), `tobin_turn_play.gif` (the turn at play distance, zoom 20).

## 8. ✅ The hitch — BUILT ON `art` (A457, 2026-12-12, Joe's pick: *"building history and tobin's oxen"*)

A452's film showed it and its §7.1 left it for him: at his stand the team popped from grazing to yoked in one frame when he set
off (and from yoked to grazing when he drew up). Joe picked it from the art lane's three follow-ups on 2026-12-12; the wagon under
bush crowns and the two gravel tiles drawn as grass stay on the list.

### 8.1 Where the jump was

In the view, not the sim. `PoseTobin` chose its picture from the sim's two flags — `Arrived && !Leaving` drew K2, anything else C1 —
so the frame `Leaving` flipped, every piece moved at once: Tobin from the tail to the team's heads (2.2 tiles), the near ox turned
round and 0.6 tile back under the yoke, the pole up, the tilt over. The sim needs no in-between state: it already keeps the two
ticks the hitch hangs on — the last tile's tick of his road in (`ReachedAt`), and the tick he sets off (`GreetedAt` +
`carter_stays_days` × `ticks_per_day`, the same sum `SimWorld.Carter` checks). Nothing in `Kith.Sim` changes.

### 8.2 What is built (`VillageMap.Wagon.cs`, view-only, nothing kept, nothing hashed)

- **`HitchAt`** (pure): how far the team is hitched at the frame's sim time — 1 while he drives; at his stand 0, but falling from 1
  over the first `TobinHitchDays` (1 day: four ticks, about five seconds at 1×) after the first tick the view sees him drawn up,
  and rising to 1 over the last day before the tick he sets off. A function of the visit's own kept ticks, so a load mid-hitch draws
  it where it was, a pause holds it, and the log's *"has hitched his oxen and set off"* lands on a team already at the pole.
- **`HitchPose`** (pure): the hitch as Tobin does it, every move eased in and out — he draws the tilt down over the load from its
  roll at the front (0–0.22); walks along the near side of the wagon to the near ox's head (0.22–0.45); the oxen lift their heads,
  the near one walks back toward the pole (0.48–0.70) and turns round into it on the squeeze Tobin's own turn uses (0.70–0.82,
  never under 0.3 wide, A452), while the far one steps up beside it (0.55–0.75), taking the yoked team's shade; the yoke goes on
  (0.83) and the pole comes up off the ground to it (0.84–0.95); Tobin walks forward to their heads (0.86–1). Its ends are exactly
  K2 and C1 square on. The unhitch is the same, backwards.
- Tobin steps while he walks, through the people's `MotionOf` on the distance walked, and stands otherwise; the oxen's legs are paid
  by the distance each walks, as on the road.
- **Left alone:** the oxen's heads go up and down in one frame, as every grazing beast on the map does (`Grazes`); at speed the hitch
  is quicker, as every walk on the map is (10×: about half a second).

### 8.3 The probe (`carter:`, `Main.CarterProbe.cs` → `TobinsHitchFaults`)

`HitchAt` on a posed visit: 1 driving in; drawn up, 1 the first tick seen, ½ half a day on, 0 a day on and still 0 waiting long
ungreeted; greeted, 0 days before and a day before he goes, ½ half a day before, 1 the tick he goes; 1 leaving; never moving more than
a day's walk allows in a twentieth of a tick. `HitchPose` over 400 steps: no piece moving more than a twentieth of a tile a step, the
near ox's drawn width never stepping more than 0.65 (a flip is 2), the tilt down before Tobin walks, the near ox round and at the pole
before the yoke goes on, the pole lifting only once it is; its ends K2 and C1. Posed in the game: at his stand a day after drawing up,
K2 (the probe's world is at its first ticks, so the hitch is posed at tick 1000 through `PoseTobin`'s `now`); half a day before he
sets off, the hitch under way with Tobin past the wagon's middle; leaving, yoked.

## 9. ✅ End-on up and down the map — BUILT ON `art` (A459, 2026-12-12, Joe's pick B: *"B, front and back"*); MERGED (A460)

His play note of 2026-12-12, relayed by the coordinator: *"old tobin is walking in sideways from the north - please review and
correct"*. In his Year 63 Willowdale the carter came in by the north road (`in_side` 0), and A452's rule — left and right only, the
side kept on a drive straight up or down the map — drew the turnout side-on all the way south, the oxen pulling across the road. Not a
bug: the rule as he had picked it (C2). Put to him with a picture of today's drive and a mock drawn in the game
(`D:\Projects\brushes\tobin-north\tobin_north_options.png`): A keep it side-on, B front and back views (recommended), C eight
directions. He picked B.

### 9.1 What is built (`VillageMap.Wagon.cs`, `VillageMap.WagonEnds.cs`; view-only, nothing kept, nothing hashed)

- **Four ways, one turn.** The turn is an angle: right 0, toward us π/2, left π, away −π/2 (`TobinRight` … `TobinAway`). A452's
  turn from right to left already swung the team round the front (or the back); the end-on views are its half-way point, held. Every
  change — side to side, side to end, toward to away — swings at A452's pace (half a turn in `TobinTurnSeconds`, 0.55 s; a quarter
  turn about a quarter of a second).
- **Which way (`TobinAimsAfter`, pure).** Side-on, a heading within ≈ 26° of straight down or up the map (its up-down share at least
  `TobinEndOnAt`, 0.9) turns him end-on; end-on, he stays so until the road leans past ≈ 37° (its left-right share at least
  `TobinSideAgainAt`, 0.6). Between the two a road keeps whichever he had, so a wandering road never flickers him from one picture to
  the other; a 45° road is side-on. Otherwise he faces the side the road leans to, as before.
- **The way round (`TurnTowardAim`, pure).** The nearer way; half a turn off, a change of side goes round the front driving down and
  the back driving up (A452), and toward to away goes round the side he last faced (`_tobinFacing`), never the other.
- **At his stand** (drawn up, unhitching, grazing, hitching) he turns back to the side he last faced, since the hitch (§8) is drawn
  side-on; a save loaded with him there starts side-on. Setting off up the map he turns end-on away from the stand.
- **The picture (`TobinDrawnEndOn`).** Hitched and turned past the narrowest the side-on picture is drawn (|cos| under
  `TobinNarrowest`, 0.3), the end-on picture is drawn instead — where the two are about as wide, so the change shows as the squeeze's
  narrow middle. **Toward us:** the wagon's driver's end, its tilt a tunnel running away up the screen and the near hoop open on the
  dark inside, the wheels edge-on uprights; the pole down to the team; the two oxen side by side under the yoke, faces and horns to us,
  stepping on the road rolled; Tobin beside them in his front pose. **Away:** Tobin beyond in his back pose, the team's backs, horns
  and tails beyond the wagon (`TobinTeamBeyond`, 1.2 tiles, so they show over the tilt), then the wagon's tail with the load — a cask
  and a sack against the hay — in its opening.
- **Where the pieces stand** (`PoseTobin`, the one place drawing, clicks and the probe read): the team swings round the wagon on
  0.95 tiles ahead (`TobinTeamAhead`, in front toward us) and 1.2 beyond, nought square on a side; Tobin at the team's heads side-on
  (as A433) and `TobinBesideTheTeam` (0.4 tiles) to its right end-on, a tenth of a tile nearer us; between, each moves smoothly with
  the turn, so the end-on picture first shows the team still off to the side it swings from, the pole slanting to it. ⚠️ This moved
  A452's mid-turn swing: the team swings 0.95 tiles round (was 0.45) and Tobin with it, and the middle third of a change of side now
  shows the end-on picture, not the side-on one at its narrowest.

### 9.2 The probe (`carter:`)

`Main.CarterProbe.cs`: `TobinAimsAfter` on nine headings — a road leaning left or right faces that side; straight down or nearly
straight up turns end-on; a road 30° off straight keeps what he had, side-on or end-on; 45° from end-on goes side-on; end-on away
turns toward on a road turned back down; standing keeps. Driving, the probe's road sets out up the map: posed end-on, the team
beyond the wagon, Tobin beside them. At his stand (`SettleTobin`, a second of frames — the probe draws none): side-on, K2.
`VillageMap.Wagon.cs` → `TobinsEndOnFaults`: from right, straight down the map and nearly straight up — end-on in 12–22 frames at 60
a second, no frame's drawn width stepping more than 0.15, drawn end-on at the end, Tobin front or back; end-on toward, kept side left,
half a second standing: facing exactly −1; end-on toward, kept side left, a U-turn up the map: never facing past 0.3 to the right,
reaching −1 on the way, ending away.

Red-checked 7 of 8, each built and probed, the file restored byte for byte: never end-on (7 faults); no gap between the two
thresholds (1 — the road 30° off from end-on); a turn in one frame (5); never drawn end-on (2); his stand ignored (3 — the stand
check and both K2 poses); a U-turn round the wrong side (1); no snap of cos π/2's −4·10⁻⁸ to nought (2 — the driving pose and a
0.60 width step). ⚠️ **A load at his stand starting end-on scores zero and is kept:** the probe reuses one visit, so
`KeepTobinsVisit` never runs anew there; the turn would swing him side-on in a quarter-second anyway.

### 9.3 Filmed

Windowed, `--screen 1`, `--fixed-fps 30`, on a copy of Joe's newest Willowdale autosave (Year 65; no carter on the map, so a visit
posed in by the north road to the trading post, as his Year-63 one came), a temporary uncommitted hook (never in a commit), zoom 80:
`D:\Projects\brushes\tobin-north\tobin_end_on_coming.gif` (side-on along the first stretch east, the quarter turn, end-on down the
north road), `tobin_end_on_arriving.gif` (end-on toward him; his road comes up to the post's door from below, so the last tiles are
end-on away; drawn up, side-on), `tobin_end_on_leaving.gif` (setting off from the post: front, side, back as the road runs down,
east, then north).

## 10. Under the leaves — why Tobin goes under the crowns, and your call (A462, 2026-12-12) — ✅ answered, built (A465)

> **✅ His answer (A465):** *"tobin should go under tree crowns like he does. bubbles should show above tree crowns because they are
> a UI element"* — **A** for the turnout, **B** for its bubble alone: the bubble, the band's and the sick faces (*"i agree"*) are drawn
> after the canopy (`VillageMap.MarksOverTheLeaves.cs`, `greeting-bubble-art.md §4`); Tobin, his team and the people stay under.
> Seen: `D:\Projects\brushes\crowns-gravel\bubble_over_leaves.png`. What follows is A462's account as written.


**What was seen:** in Joe's Year-63 Willowdale screenshots Tobin and his wagon come down the north road partly hidden under tree
crowns; in the A452 and A457 films a clump over the near ox's legs at his stand. Not a bug in the drawing — the order it was
built in:

- **The order** (`VillageMap._Draw`): the woods' ground and berry bushes, the herds, the boat, the bridges, routes, buildings,
  carts, **Tobin** (`DrawTheCarter`, over the houses, under the people), **the people and the band** (`DrawVillagers`, with the
  greeting bubbles, A453), then **the painted canopy over all of them** (A36, Joe's *"Everything under"*), then the heaps, the
  sites dashed through the leaves (A53) and the selection. So Tobin behaves exactly as a villager or the band does: under the
  leaves. The clump over the ox is a small tree's crown, not a berry bush — those are painted with the ground, under him.
- **Why his road does not save him:** his carters fell what stands on the tiles his cart reaches (`caravan.md §5.4`, S2) — a cut
  one tile wide. The painted trees are bigger than a tile: a grown tree's crown is laid up to `CanopySpread` (0.55) off its own
  tile's centre and its cell is `PaintedTreeHalf` (1.0) × up to 1.1 tiles round that, so trees one and two tiles off the road
  reach over it. Deep in the woods the cut is roofed over and the whole turnout disappears for twenty tiles (≈ 25 s at 1×).
- **And the greeting bubble with him:** it is drawn among the people, so a bubble over Tobin waiting under a tree, or over a
  band camped in the woods, is under the leaves too — the one thing on him the player must click.

**Seen** on a copy of his newest Willowdale autosave (Year 65, stepped to spring of Year 66; a visit posed in by the north road to
the trading post, as his Year-63 one came), filmed at 2× with `--screen 1` and `--fixed-fps 30`, a temporary hook never committed,
each moment shot twice — as the game draws it, and with a scratch switch drawing the turnout and its bubble after the canopy:
`D:\Projects\brushes\crowns-gravel\tobin_crowns_options.png` (three moments, now beside over the leaves), every pair in
`crowns_film\`, the scan stills in `crowns_scan\`.

**His call — the options, in plain words:**

| | What you'd see | Cost |
|---|---|---|
| **A** keep it | He goes under the leaves like everyone (your *"Everything under"*, A36); in thick woods he vanishes until he is out. | none |
| **B** ⭐ over the leaves | Tobin, his oxen, the wagon and his bubble drawn on top of the trees, the way goods heaps are (A159); people stay under. | small, view only |
| **C** open his road | Trees beside his fresh track drawn standing back from it, so his road reads as a ride cut through the wood, with him on it. | larger: the trees' placement by his wheel marks, while the track lasts (≈ 3½ years) |

⭐ **Recommended B:** he is a rare visitor the player watches for, and the bubble on him is a thing to click; the heaps went over
the leaves for the same reason (A159). Whichever he picks, the bubble should not be hidden: under A it could still be drawn over
the leaves on its own. The band's bubble is the same question. **Nothing built.** The draw order is `VillageMap.cs`'s `_Draw`, a
file outside the lane's table — his pick is taken as his OK for the one-line move.

## 11. ✅ His picture, at the head of his wares (A542, 2026-12-20) — BUILT, merged into `main` at Joe's word and pushed (`3ae86718`, A546)

Joe, *"Yes, both"*, to *"Paint matching portraits of Tobin and Perrin for their windows?"*.

- **The painting** (`textures/people/carter_portrait.png`, 384 square): the map's Tobin half length, in Perrin's own roundel (`minstrels-and-bonfire.md §5.2`) — the crimson hat with its tail over his
  shoulder, the blue gown, the rose sleeves, the dark belt. His goad goes over the roundel's edge where Perrin's plume does, and where Perrin has the lute he has a sheaf of barley, one of his wares.
  The lines of the road at his eyes and grey in his hair are the portrait's own: the window calls him *old Tobin*.
- **In the window:** 112 across, beside what he recalls. `VisitorPortrait.Beside` builds the head of both visitors' windows, so the two stay one size. The picture goes by who he is, never by
  `carter_name`; if it is missing, the window opens as it did, the words taking its room.
- **The window opens no taller than what he brought.** It was built with room for three wares and kept the third's when he laid out two: 435 tall before, 423 now with the picture.
- **The probe** (`carter:`, and the same check in `fire and minstrel:`): the right picture, its size, beside the words; three wares at their longest with all he can recall want 454 of the 698 the
  smallest screen has, the songs 667.

## 12. ✅ His face on the alert, and Perrin's (A543, 2026-12-20) — BUILT, merged into `main` at Joe's word and pushed (`3ae86718`, A546)

Joe: *"Also display Perrin and Tobin's respective images on their alerts for "X is on the west road""*.

- **The marks:** `MomentMark.Carter` and `MomentMark.Minstrel`, named by the two boxes (`SimWorld.Carter.cs`'s `Come`, `SimWorld.Minstrel.cs`'s `TheMinstrelComes`). Tobin's on every visit, the first
  included; Perrin's on the first, the only one that raises an alert.
- **The pictures:** `textures/ui/icons/moments/carter.png` and `minstrel.png`, 208 square, the portraits painted again closer — face, hat and collar in the same roundel, a heavier pen.
- **52 across** (`UiIcons.FaceSide`), where every other mark is 26. A box that names one gives all its paragraphs that column, so they start at one edge; the box is no wider.
- With a picture missing the alert opens with the nomads' stand-in (`MomentGlyph`), the words whole.
- **Saved by number in a waiting moment, never hashed.** An alert that was already waiting in an older save has no picture.

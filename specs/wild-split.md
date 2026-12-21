# Spec: 7E — The wild split: nuts and roots, venison, boar, rabbit and wildfowl, and trapping

> Status: **🔨 BUILT on `slice/wild-split` (D1245 spec, D1246 build) — every call decided under Joe's overnight word (§0), his to
> overrule in the morning; merged into `main` (`90e8db64`, D1247), PUSHED.** *(Read "📝 SPECCED … 🔨 being built on the slice" until
> D1246.)* The icons, the animals by kind and the trapping pose are the art lane's (§8) — ✅ drawn on `art` (A502–A503, `specs/wild-art.md`); until then the goods wore stand-in colours. Started by the coordinator after 7D merged (D1244), under Joe's words as he went to bed
> (typed in the coordinator's session, 2026-12-15, relayed): *"im going to bed now, but i want you to power through the rest of the
> content packs with your best judgment. give me a clear write up when you're done and ill review in the morning and we can pick up
> again."*
>
> Neighbours: `phase7-content.md` §4 (7E's job), §4.2 (the art), §8 (every 7E row: nuts, roots, venison, boar, rabbit, wildfowl;
> elk and moose as venison; pheasant and grouse as wildfowl; *trapping*); `hunting.md` (the lodge, `HuntYieldAt`, §4's *"game is the
> standing wood"*, §6a–6b's met rows); `forests-and-gathering.md` (the forager's ring and walk); `health.md` §5 (the five groups,
> *nothing is poultry yet*); `skills-for-every-trade.md` (techniques by trade, *tracking* the hunter's); `fields-garden.md` (7D, the
> model: rows in the file and in C#, `ShippedRowsTests`); `stock-limits-and-laborers.md` (D409: one number per good).
>
> *(Read "not pushed" until D1282: every commit above is on `origin/main`, which reached `9d170821` on 2026-12-17.)*

---

## 0. The calls — decided under Joe's overnight word, each with the option passed over

> ⭐ **Decided on this slice's own recommendation, without waiting for him** — *"power through the rest of the content packs with
> your best judgment"* — **his to overrule in the morning** (D1245). Each says what he would see and what was passed over.

1. **Each kind of game has its own ground, and the hunt's kind is the tile the hunter walks to** (§5.2). *You would see:* a hunter
   *"hunting deer in the deep wood"*, *"after boar at the wood's edge"*, *"fowling on the riverbank"*, *"trapping rabbits by the
   fields"*, and the lodge's card naming what its ground holds. **Venison is the deep wood** (a wooded tile wooded all round),
   **boar the wood's edge** (a wooded tile beside open ground), **wildfowl the riverbank** (any tile beside the water, wooded or
   not), **rabbit the fields** (a field or the open ground beside one). *Passed over:* boar in the deep wood and deer at the edge
   (truer to the animals, but the spec's own order and the deer as the deep wood's prize make clearing read plainly: the first
   thing a felled wood loses is its deer).
2. **What a hunt brings.** Venison and boar are today's hunt exactly: `meat_yield` (900) thinned by how wooded the range is, and a
   hide. **Wildfowl and rabbit are a flat catch, 300 a hunt, and no hide** (the river and the fields do not thin; a duck has no
   hide worth tanning) — so a lodge whose wood is gone still feeds a little, and **the hides go with the deer**. *Passed over:*
   (a) every kind thinned by the wood, which makes the river and the fields names only (a cleared lodge would bring a fowl of 1);
   (b) counting the river and fields into the range's share, which would have made venison hunts bigger beside a river.
3. **One limit for the game: the meat row counts venison, boar, rabbit and wildfowl with the herd's meat; the forage row counts
   nuts and roots** (§5.4). *You would see:* the Stock limits panel unchanged — *meat* and *forage* rows, the same 2,500 — each
   now reading *"meat and game"* and *"forage, nuts and roots"*. *Passed over:* a limit of each kind's own, 7D's crops' way (four
   game rows at 2,500 would let a lodge hunt four times as long before it stops, and the kind is not the player's choice as a
   crop is — the ground decides it).
4. **Nuts and roots are the autumn's** (§5.3). In spring and summer a forager brings *berries and greens* (today's forage); **in
   autumn the deep wood gives nuts and the wood's edge roots.** All forage, to the diet. *Passed over:* nuts and roots by place
   all year (nuts in spring read wrong), and roots in the young wood beside saplings (a sapling is a tree within the year,
   D125, so roots would come and go month to month).
5. **Trapping is the hunter's second technique, worked out at mastery** like *tracking*, kept in a library like it; **until a
   living or written-down hand knows it, no hunter goes to the fields.** *You would see:* the moment's line, *"{name} has hunted
   long enough to read a run through the hedge. The hunters set snares by the fields now."*, and rabbits on the lodge's card once
   known. *Passed over:* trapping after a set number of years (`after_years`): a hunter masters at about 15 years (measured,
   §6), so any gate under that is mastery anyway and one above it would keep rabbits from every village Joe plays.
6. **Wildfowl is poultry** — the group's first food (D935, W6 left it empty). Elk and moose are venison, pheasant and grouse
   wildfowl: the kind is the good, the species is the art's (§8). Nothing new is traded by the neighbours (7C's and 7D's way).

## 1. Goal

`phase7-content.md` §4: *"the woods become a larder with kinds in it, so clearing them visibly costs more than logs"* —
§2.3's first machinery, forest exhaustion (D42), with a second cost. A wood felled loses its deer first (the deep wood goes
before its edge), then its boar and its hides; what is left is the river's fowl and, once the hunters trap, the fields'
rabbits — less, and no leather. The forager's autumn tells the same story in nuts.

## 2. Pillars and non-negotiables

- **§1.1 legibility:** the kind is the ground the hunter stands on, the ground is on the map, and the cards name both.
- **§1.6:** derived from terrain, no new clock, no new stored state but a technique.
- **§2.3:** the cost of clearing is visible and traceable to the felling.
- **§0.1:** recoverable — the river and the fields never run out, and the wood grows back.

## 3. What exists today, read off the code (`4d7777e6`)

- One `Meat` (good 7, the Meat group), the hunter's and the herd's cull alike; one `forage` (good 0, *berries and greens*).
- A hunt walks to a **forest** tile within `hunt_walk_tiles` (6), picked by a hash (`AGameTileFor`); it brings `meat_yield ×
  forest tiles in the range (hunting_radius 12) ÷ the range's tiles`, and `leather_yield` (10) hides.
- A forage trip walks to a forest tile within `gather_walk_tiles` (3) and brings `GatherYieldAt` (the shared wooded share).
- Techniques: *tracking* (5) the hunter's, +15 %, at mastery; a technique's effect read off `KnowledgeStates` (`CobbleKnown`).
- The poultry group exists and nothing is in it (`FoodGroup.Poultry`; health's *"Poultry is not offered until something is"*).

## 4. What the player sees — in order

1. A lodge's card: *"Working — 3 of 3 at it. Game within a hunt's walk: venison (75 tiles of deep wood), boar (8 at the wood's
   edge)."* — and, by a river, *"wildfowl (12 on the riverbank)"*; by the fields once trapping is known, *"rabbit (9 by the
   fields)"*, or before it *"— the fields' rabbits once the hunters know trapping"*.
2. A hunter's line: *hunting deer in the deep wood* / *after boar at the wood's edge* / *fowling on the riverbank* / *trapping
   rabbits by the fields*; coming back *carrying the venison to the lodge*.
3. The stores: venison, boar, rabbit, wildfowl, nuts and roots, each its own row and colour (stand-ins until the art lane).
4. A forager's hut's card, in autumn: *"Autumn: nuts from the deep wood (22 tiles), roots at its edge (3)."*
5. The Stock limits panel: *meat and game*, *forage, nuts and roots* — one row each.

## 5. The shape

### 5.1 The rows (7A's way: the file and the C# copy, held equal by `ShippedRowsTests`)

Goods **35 nuts, 36 roots** (Forage; `counted_as: forage`), **37 venison, 38 boar, 39 rabbit** (Meat; `counted_as: meat`), **40
wildfowl** (Poultry; `counted_as: meat`). New goods columns:

| Column | On | Means |
|---|---|---|
| `counted_as` | the six | the good whose stock-limit row this one is held against (§5.4); refused on a good with a limit of its own, or one counted as another counted one |
| `wild_ground` | the six | `DeepWood`, `WoodsEdge`, `Riverbank`, `Fields` — where it is taken |
| `foraged_in` | nuts, roots | the season a forager takes it; a forage kind with no season is refused |
| `catch` | wildfowl, rabbit | a flat hunt's worth; absent, the hunt is `meat_yield` thinned by the wood (today's) |
| `hides` | venison, boar | a hunt of this kind brings `leather_yield` hides |
| `trapped` | rabbit | hunted only while a technique with `traps` is known |

Technique **13 *trapping***, skill 13 (the hunter's), `traps: true`, recordable. ⚙️ Nothing new is hashed or saved but trapping's
knowledge, which `KnowledgeStates` already carries (an unknown technique is not hashed, D1210's way).

### 5.2 The hunt

- **The ground of a tile** (`WildGroundAt`): beside the water (any of the 8 round it) and walkable, not a field → *riverbank*;
  else forest wooded all round → *deep wood*; forest with any open neighbour → *wood's edge*; a field tile (`Field`, `Sown`,
  `Ripe`), or open walkable ground beside one → *the fields*; else none. Nothing standing on it, as today.
- **The tile** (`AGameTileFor`): every tile within the walk whose ground some hunted kind lives on — the fields only while
  trapping is known; **only the wood's two while the hunt is for the hides** (§6b's rule, D708) — picked by today's hash.
- **The kind** is the hunted good whose `wild_ground` is the tile's (the first in id order); the lodge's own tile, when nothing
  is in reach, is the wood's edge (today's fallback hunts at the lodge).
- **The catch** (`CatchOf`): the kind's `catch`, else `HuntYieldAt` (unchanged); then vigour and the trade's skill and
  technique (`YieldFor`), as today; at least 1. **A hide only for a kind with `hides`.**
- Under a met meat row the hunt for the hides leaves its catch where it fell (D1004), unchanged — it only ever goes to the wood.
- **Into the lodge, food first** — every edible carried, then the rest (D420's *meat first*, read as food).

### 5.3 The forage trip

The trip's tile is unchanged (a forest tile within `gather_walk_tiles`). Its good: in the season a forage kind names, the kind
whose `wild_ground` is the tile's — nuts on the deep wood, roots on the edge; otherwise `forage`. The yield is unchanged.
**Everything the village "gathered from the wild"** — barley's and the orchard's finds (D824, D1236), Lore's progress — counts
the forage row and every good counted as it (`ForagedEver`), so no find comes later for the split.

### 5.4 One limit row, many goods

`HeldAgainstItsLimit(g)` is the sum over `g` and every good counted as `g`; `MayTake(k)` and `LimitIsMet(k)` of a counted good
ask its row's. A trade's `limited_by` is unchanged (hunter: meat, forager: forage). The view's panel lists only goods with no
`counted_as`, and names a row with goods counted to it by the row and them (*meat and game* — the row's name, then *and game* where
every counted good is hunted; *forage, nuts and roots* otherwise).

⭐ **A store's switch for a row takes every good counted as it (D1337, Joe's Stonebridge, 2026-12-20: *"Granaries: switching on
"meat" takes every kind of meat, and new granaries take all of them"*).** `SetStoreAccepts(store, row, on)` sets the row and every
good `HeldWith(row)` that the store can ever hold — meat with venison, boar, rabbit, wildfowl, pork and chicken; forage with nuts and
roots — read off the rows' `counted_as`, never a list of names. A kind's own switch is still its own: venison alone may be refused
under a meat row that is on. Smoked meat has no `counted_as` and keeps its own switch (it is a different good to store: kept
through winter). The *Meat* group's heading on the card therefore switches wildfowl and chicken too, which sit under *Poultry and
eggs*. A new store says nothing about its goods (`AllowedGoods` 0) and so takes every kind already — `ANewGranaryTakesEveryKindOfMeat`
holds it. **An old save is read as if the rule had always been there** (Joe: *"Build as recommended"*): a save without the world's
`store_kinds_follow_their_row` key has, for each store that has spoken and takes a row, every kind of that row it can hold switched
on, once, when it loads; a store with the row off is left alone. Measured on his 440 saves: 8 files in 2 villages change —
Elderwood oak-ash's granaries 3 and 9 (meat on, every kind off), and Stonebridge's granary 3 (meat on; wildfowl and chicken off).
No format change (*no migrations before v1*): the key is new, and absent reads as old.

### 5.5 What the village knows of

⚙️ **As built (D1246): each kind is known once the village has had one** — the first nuts of the first autumn, the first venison
home, and so the rabbit only after trapping (`KnowsOf` reads `FoodEverProducedOf`), so no store, market or limit sets room aside for
a good before it can be had. *(Read "Nuts and roots are known from the first day (the foragers'); venison, boar and wildfowl once the
lodge is; rabbit once trapping is" until D1246: a market keeps a share of its room for every known good, and nuts and roots known
on the first day took two shares from a village that had never gathered one.)*

### 5.6 The diet

Wildfowl fills poultry. Health's sentence naming what answers a plain diet names *"a hunter's lodge by the river"* for poultry.

## 6. The numbers — measured on Joe's villages, read only

`tools/harness/ZzWild.cs` on copies of his eight newest saves (2026-12-10 to 12-15), read only:

| Village | Year | Lodge range: deep / edge / bank / fields | Within a hunt's walk: deep / edge / bank / fields | Forager's walk: deep / edge |
|---|---|---|---|---|
| Ashbourne | 73 | 178 / 88 / 0 / 0 | 75 / 8 / 0 / 0 | 22 / 3 |
| Elderwood | 51 | 90 / 93 / 0 / 1 | 46 / 31 / 0 / 0 | 8 / 14 |
| Hollowmere | 93 | 84 / 90 / 0 / 20 | 51 / 18 / 0 / 0 | 25 / 0 |
| Ravenscar (kinggreen) | 35 | 89 / 117 / 1 / 0 | 32 / 40 / 0 / 0 | 5 / 16 |
| Willowdale | 66 | 91 / 95 / 0 / 12 | 43 / 33 / 0 / 0 | 4 / 17 |
| Larkspur, Ravenscar (moth), Thornfield | 1–7 | no lodge | — | 8 / 14 (Larkspur) |

- ⚠️ **Every lodge Joe has placed stands in the woods, 13 or more tiles from the river: no riverbank and no field within a hunt's
  walk.** So in his villages as they stand, 7E is **venison and boar** — deer the larger share in four of five — and **wildfowl and
  rabbit come only to a lodge placed for them**, by the river or the fields. That is the pack's planning choice, said here plainly
  rather than found later. The valleys hold 128–218 tiles of riverbank and 86–185 of field.
- His hunters: masters at 15–21 years on the task in three of five villages (Ashbourne, Elderwood; Willowdale's master is off the
  lodge) — so *trapping* comes at the first scan where one lives (§0 call 5).
- No lodge's hunt changes size: none has a fowl or rabbit tile to go to.

⚙️ **After the build (D1246), one year on from each save's own day** (`ZZ_YEARS=1`, the same copies; the sim's own reading of each
lodge's walk, `WildGroundAt`, agrees with the table — no riverbank and no field within any hunt's walk, trapping known nowhere):

| Village | Venison | Boar | Nuts | Roots | Forage (berries and greens) | The lodge's card |
|---|---|---|---|---|---|---|
| Ashbourne | 2,370 | 1,185 | 834 | — | 1,790 | venison (66 tiles of deep wood) and boar (8 at the wood's edge) |
| Elderwood | 585 | 726 | 286 | 576 | 1,484 | venison (46) and boar (31) |
| Hollowmere | 2,674 | — | 1,201 | — | 2,616 | venison (47) and boar (18) |
| Ravenscar (kinggreen) | 1,537 | — | 88 | 411 | 871 | venison (32) and boar (40) |
| Willowdale | — | — | 116 | 812 | 1,854 | venison (43) and boar (33) — nobody hunted this year |
| Larkspur | no lodge | | 83 | 83 | 502 | — |

- The game is **the meat a lodge brought before, told apart** — today's hunt on the same tiles; a herd's meat stays *meat*.
- The nuts and roots are **a part of what the foragers bring, not more of it**: an autumn trip on the deep wood or its edge brings
  the kind in place of forage. Plain diets unchanged in the year (Hollowmere 4 on fish, Willowdale 4 on fish, Larkspur 6 on forage —
  a village of six with no lodge).
- ⚠️ Ravenscar's and Hollowmere's hunts went to the deep wood all year though the card names boar ground in the walk — **a lodge
  hunts only a few times a year, each a large catch** (traced trip by trip on the copies: Ravenscar's lodge twice, both on deep-wood
  tiles; Ashbourne's five times, one on the edge), and the tile is drawn evenly from every tile in the walk where game lives, so a
  year's handful of draws can miss the edge. Over years the kinds come in the share of the tiles; within one year they are lumpy.

## 7. Determinism, the hash, saves, goldens

- No new state: the ground is read from the terrain; the kind from the errand's tile at the hunt's end. Trapping's knowledge is in
  `KnowledgeStates` (hashed when not unknown, saved by index).
- A save from before 7E opens: its meat stays meat (the herd's good now and the old hunts'), and the next hunt is venison or boar.
- **Goldens move** wherever a fixture forages through an autumn or hunts: each moved one explained by ablation in §7 of DESIGN.

## 8. For the art lane (D774) — a request, not drawn here; ✅ drawn on `art` (A502–A503, `specs/wild-art.md`)

Icons for nuts, roots, venison, boar, rabbit and wildfowl (on the probe's `ArtAwaited`); the animals in the woods by kind — deer
in the deep wood, boar at the edge, fowl on the river, rabbits by the fields (§4.2: *deer, boar, rabbit, fowl*); the hunter
*trapping* (crouched at a snare). Stand-ins until then: the stores' colours, the existing animals and the hunting pose.

## 9. Edge cases

- **A lodge with no game ground in its walk** hunts at the lodge, as today, its catch boar at the range's wooded share.
- **A tree felled between the decision and the hunt's end:** the kind is read at the end — an edge tile becomes riverbank or none
  (none counts as the wood's edge). Deterministic either way.
- **Trapping lost** (its last knower dies, no library): the next decision leaves the fields alone; a hunt already there finishes.
- **A modder's game good** is a row: a `wild_ground` and `counted_as`.
- ⚙️ **The great library** gets a fourteenth shelf (it holds every technique, and the validator holds it to the catalogue). A great
  library already standing in a save keeps the shelves it was built with (saved per library, D957's and D1210's way); none of
  Joe's saves has one.
- ⚙️ **A counted good's own count:** `HeldAgainstItsLimit(venison)` answers for its row (the meat and the game together) — the limit
  it is met against, the same number `MayTake` reads. The bar's cells stay one a good (§4 item 3): the meat cell is the herd's meat,
  venison its own.
- ⚙️ **Two techniques of one skill** (tracking, then trapping, both the hunter's): a master works both out at once; the trade's
  yield bonus is the first by id's (`TechniquesCatalog.FromSkill`), tracking's +15 % — trapping gives the rabbit, not a second bonus.

## 10. Testing

The rows (`ShippedRowsTests`); the ground of a tile (each of the four, the precedence, the edge of the map); the hunt's kind by its
tile; venison and boar's catch unchanged, fowl's flat with no hide; no fields without trapping; trapping worked out at mastery; the
hides hunt only in the wood; the lodge takes food first; the limit row's sum and a counted good's `MayTake`; a forager's autumn
on the deep wood brings nuts, on the edge roots, in summer forage; `ForagedEver` counts all three; a known-goods check; the load
refusals of each new column. Every new guard red-checked (D326).

## 11. Build order

The rows and the columns → the ground → the hunt → the forage → the limit row → the view (cards, panel, palette, probe) → measure
again on his saves stepped on → the four checks.

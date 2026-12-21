# Spec: 7F — The farmyard: pigs in the woods, hens, goats on the hills, and selective breeding

> Status: **✅ BUILT AND MERGED into `main` (D1248 the spec, D1249 the build, D1250 the merge, D1251 the pig stall traced and fixed, merged at D1252 — pushed) — every call decided under Joe's overnight word (§0), his
> to overrule in the morning.** ⭐ **One overruled since (D1339, Joe, 2026-12-20: *"pigs can graze in open pastures or woods"*): the
> shipped pigs count every tile of their pasture, grass or wood, three a head; the woods-only rule (§5.2) is a row's `grazes: Wood`,
> kept for a mod and tested on one — MERGED INTO `main` at his word (*"Merge the pig change"*), NOT PUSHED (D1341).** The build changed the spec in four places, each said where it stands: the overland town keeps no
> herd (§0 call 7), the eggs' limit waits for the first egg (§5.7), a limit row names a farmyard good only once had (§5.7), and the slaughter goes
> on into winter until the stock is reached (§5.3). Started by the coordinator after 7E merged (D1247), under Joe's words as he went to bed
> (typed in the coordinator's session, 2026-12-15, relayed): *"im going to bed now, but i want you to power through the rest of the
> content packs with your best judgment. give me a clear write up when you're done and ill review in the morning and we can pick up
> again."*
>
> Neighbours: `phase7-content.md` §4 (7F's job), §4.2 (the art: coop, pigsty on the barn's shape; pork, eggs, chicken, goat's milk;
> pigs, hens, goats; *feeding the hens*, *the slaughter*), §8 (every 7F row: pork, chicken, eggs, goats, *selective breeding*; milk
> 7G's); `warm-clothing.md` (W10: a barn keeps one kind, every herd number a row — *"7F's pigs, hens and goats bring their own new
> mechanics … never a second herd system"*, §5.1); `livestock.md` (the barn, the pasture, the hay chain, the cull); `heights.md` §13
> (D814: no field or pasture on steep ground); `fields-garden.md` §0 call 7 (turnips not fodder in 7D, *"the farmyard (7F) is where
> the herd gets its next look"*); `wild-split.md` (7E, the model: rows in the file and in C#, `counted_as`, known once had).
>
> *(Read "not pushed" until D1282: every commit above is on `origin/main`, which reached `9d170821` on 2026-12-17.)*

---

## 0. The calls — decided under Joe's overnight word, each with the option passed over

> ⭐ **Decided on this slice's own recommendation, without waiting for him** — *"power through the rest of the content packs with
> your best judgment"* — **his to overrule in the morning** (D1248). Each says what he would see and what was passed over.

1. **No new buildings: a barn keeps pigs, hens or goats as it keeps sheep** — picked on its card (*Keep: cattle · sheep · pigs ·
   hens · goats*), one kind a barn (W10's call 3), bought by boat as every beast is (D61). *You would see:* the barn's *Keep:* row
   five kinds long; the herd on its pasture. A barn that keeps hens or pigs is the art lane's to draw as a coop or a sty
   (§8) — until then a barn. *Passed over:* a coop and a sty as buildings of their own, with a trade of their own (a henwife, a
   swineherd) — a second herd system, which W10 built the barn's kind to refuse, a new seat in every village, and three
   buildings' worth of art for one shape.
2. **Pigs live on the woods (pannage), and the slaughter is autumn's.** ⚠️ **The woods half is overruled (D1339): Joe, *"pigs can
   graze in open pastures or woods"* — the shipped pig grazes any pasture, three tiles a head, as cattle and sheep do theirs; the
   slaughter half stands. What follows is 7F's call as made, kept as the record.** A pig barn's pasture holds pigs only on its **wooded**
   tiles — three a head — so a wood felled out of a pig pasture is pigs lost, and a pasture painted on open grass holds none.
   Pigs farrow fast in spring and summer (a litter's worth: a head for every 30 head-days); **in autumn none farrow, and the
   herdsman kills all but a quarter of the pasture's pigs — the breeding stock — before the snow**; only the stock eats hay
   through winter. Each gives 250 **pork** (a good of its own, meat, held against the meat row) and 5 hides. *You would see:* the
   barn's card *"23 pigs on 70 wooded tiles; the herdsman is killing them for the winter — 6 to keep"*, the log *"The pigs at
   Hollin Barn are killed for the winter — 17 head, 4,250 pork. 6 kept to farrow in spring."*, a herdsman *"at the slaughter"*.
   *Passed over:* pigs on any pasture with a bigger cull after an autumn in the woods (pannage as a bonus — a felled wood would
   cost a number, not pigs you can count); and a slaughter of every herd in autumn (it would change every cattle and sheep barn
   Joe keeps, and their winter is the hay chain's story, D60).
3. **Hens lay spring and summer, and half the flock goes to the pot in autumn.** One tile a hen; a head for every 60 head-days;
   **each hen lays an egg's worth every second day of spring and summer** into the barn while a herdsman is seated (nobody seated,
   nobody gathers them); in autumn the herdsman kills all but half the flock, each **40 chicken**. **Eggs and chicken are both
   poultry** — the group's food at home, beside 7E's wildfowl. Chicken is held against the meat row; eggs have a row of their own
   (1,000), since nothing about an egg is meat. Through winter the kept hens eat the barn's winter feed — hay. *You would see:*
   *"40 hens; the herdsman is gathering the eggs"*, the herdsman *"gathering the eggs"* (the art lane's *feeding the hens*).
   *Passed over:* (a) grain as the hens' winter feed — a second fodder in code at about ten places, the cost 7D's call 7 refused
   for turnips, for a flock that winters at half; (b) a coop in every cottage's yard, the garden's way — hens for nobody's
   planning, and a household's laying the village could not count without a store's trip (D399).
4. **Goats graze the steep ground** — a barn that keeps goats may have its pasture painted on steep tiles, which D814 refuses
   every other pasture and every field. Two tiles a head, a head for every 120 head-days, **300 meat** (goat is meat, as mutton
   is) and 5 hides a cull. **No milk in 7F: milk is 7G's** (`phase7-content.md §8`, *"Milk — 7G, from the cattle the barn keeps;
   7F's goats add more"*), where the creamery gives it a use. *You would see:* the brush taking the hillside for a goat barn and
   refusing it, *"Too steep to build on — only goats graze steep ground."*, for any other. *Passed over:* goat's milk now, as a food
   (no group fits it until the creamery's cheese and butter, and a good with no use is a row to read past, §2's bar).
5. ***Selective breeding*, the herdsman's second technique, worked out at mastery** as *good hay* is (both at once, as 7E's
   tracking and trapping): **while known, every herd breeds a quarter sooner** (`head_days_per_birth` × 75 %) — more calves, lambs,
   litters and chicks to cull, the same pasture. *You would see:* *"{name} has kept the herd long enough to know which beasts to
   breed from. The herds increase faster now."* Kept by a library like every technique; the great library gains its fifteenth
   shelf. *Passed over:* after a number of years (`after_years`, W5's farming second at 30): none of Joe's herdsmen has reached
   mastery's 20 yet (12 is the most, §6), so a later gate keeps it from every village he plays; and more meat a cull (bred for
   size) — a share on each beast, where faster breeding is beasts you can count on the pasture.
6. **Turnips stay a garden food, not fodder.** Hay is the one winter feed. *Passed over:* turnips eaten from the barn when the hay
   runs out — the ten places hay is named by hand (7D's survey), for a garden that lifts 12 a bed: a full village's turnips would
   feed one cow a few days.
7. **Who sells them** (D61: animals only by trade): the hills upriver keep **8 goats** beside their sheep; downriver keeps **6 pigs
   and 12 hens**; the overland town none (it sends no boat, so a herd there could never reach the valley: a row with nothing behind
   it — written into this spec at D1248 and taken out when the build read the boat rule, D1249). Every new kind is on **half the boats** that come from a neighbour keeping it, sheep's chance (D1046).
   A live head's worth: a pig 100, a goat 100, a hen 20. *Passed over:* the carter selling pairs of the new kinds (W11's wares
   are his own row; a later word). **Pork, chicken and eggs are not traded**, as 7E's game is not (`TradeRowsTests`' list): the
   neighbours sell the live beasts, never their meat — a good joins trade the day it is wanted there (D1236).
8. **Pork, chicken and eggs are known once the village has had one**, 7E's rule (D1246 call 7): no store, market or limit sets
   room aside for them before a barn keeping the kind has culled or laid.

## 1. Goal

`phase7-content.md` §4: *"winter becomes a herding and slaughtering season (D44, Joe's), and the herd stops being one species."*
Three new kinds, each with a reason to choose it that the map shows: **pigs** want a standing wood (another cost of clearing,
§2.3), **goats** want the hills nothing else may use (D735–D742's heights, given a job), **hens** give the poultry group a home
source. The autumn slaughter of the pigs and the hens is the herdsman's work before the snow — winter as a rhythm (§0).

## 2. Pillars and non-negotiables

- **§1.1 legibility:** every herd number is its row's; the pig barn's card counts its wooded tiles, the goat barn's brush says why
  it takes the hillside; the slaughter and its numbers are in the log.
- **§1.2 meditative pace:** no new button — the player picks the kind (as today) and paints the pasture.
- **§1.3 no combat:** the slaughter is husbandry, at the barn, nothing depicted (as the cull, W10 §2).
- **§1.6:** no new system — every new behaviour is a column on the animal row the herd already reads (W10's promise).

## 3. What exists today, read off the code (`e3e9c83e`)

- `AnimalRow` (`World/Region.cs`): pasture tiles a head, hay a winter day, head-days to a birth, meat, leather, fleeces, worth, the
  boat's chance. Cattle 0, sheep 1. A barn's kind is `Workplace.HerdKind` (null = cattle), picked on its card, refused while it
  holds head of another kind.
- The herd (`SimWorld.Herd.cs`): `PastureFor` = painted tiles ÷ tiles a head; `GrazeAndGrow` every day spring to autumn, a head
  every `head_days_per_birth` while the pasture has room and one more (owed the cull); `FeedTheHerd` in winter; `CullABeast` puts
  **`Goods.Meat`** and the leather and fleece into the barn's buffer. The herdsman (`BehaviorSystem.Herd.cs`): the cull first,
  then the shearing, the winter's feeding, the hay, the buffer.
- **Steep ground refuses a pasture** (D814, `SimWorld.WorkGround.cs`: *"Too steep to build on."*).
- Animals come only by boat at the post's order (or the carter); a neighbour's `makes_herds`.
- Techniques: *good hay* (9) the herdsman's, +15 % hay, at mastery.

## 4. What the player sees — in order

1. The barn's card: *Keep: cattle · sheep · pigs · hens · goats*; for an empty pick, *"No pigs yet — 70 tiles of pasture (52
   wooded) for 17; pigs come by boat, now and then — set an order for them at the trading post."* ⭐ **With room for none it
   says why before the post (D1336)** — Joe's Stonebridge barn, 102 tiles and 2 wooded, sent him to an order the post refused:
   *"No pigs yet — 102 tiles of pasture (2 wooded) for 0; pigs root in woodland, 3 wooded tiles a head, and this pasture has 2 —
   take the fence down, then paint it over trees."* (no fence: *"paint it over trees"*; any other kind: *"cattle want 5 tiles of
   pasture a head, and this pasture has 4 — paint more"*). The post's refusal names the barn in the same words
   (`warm-clothing.md §11.1` 3). ✅ **Answered (D1339): pigs graze open pasture too** — the shipped pig's card says *"No pigs yet —
   30 tiles of pasture for 10…"* and, short, *"pigs want 3 tiles of pasture a head, and this pasture has 2 — paint more"*; the
   woodland words above are a `grazes: Wood` row's.
2. A pig barn's line (a `grazes: Wood` row's since D1339; the shipped pig's is cattle's): *"17 pigs on 52 wooded tiles of 70 — pigs feed in the woods; open ground holds none."* In autumn: *"the
   herdsman is killing them for the winter — 4 to keep"*, then *"the slaughter is done — 4 kept for the spring."*
3. The log, autumn: *"The pigs at {barn} are killed for the winter — 13 head, 3,250 pork. 4 kept to farrow in spring."*
4. A hen barn's line, spring and summer: *"40 hens; the herdsman is gathering the eggs — 412 this year."*
5. The brush on a hillside for a goat barn: it paints; for any other, *"Too steep to build on — only goats graze steep ground."*
6. A herdsman: *"at the slaughter"* (a pig or hen barn's autumn cull), *"gathering the eggs"* (tending a hen barn).
7. The stores and the stock bar: pork, chicken, eggs, each its own cell (stand-in colours until the art lane). The limits panel:
   *"meat, game, pork and chicken"* and *"eggs"*.
8. The lore: *selective breeding* beside *good hay* under the herdsman.

## 5. The shape

### 5.1 The rows (7A's way: the file and the C# copy, held equal by `ShippedRowsTests`)

**Goods** 41 **pork** (Meat group; `counted_as` meat), 42 **chicken** (Poultry; `counted_as` meat), 43 **eggs** (Poultry; its own
limit row, 1,000). Stored by granary, market and cart, as every food.

**Animals** 2 **pigs**, 3 **hens**, 4 **goats**. New `AnimalRow` columns, each absent on cattle and sheep so nothing of theirs
moves:

| Column | Default | Pigs | Hens | Goats | Means |
|---|---|---|---|---|---|
| `meat_good` | `Meat` | `Pork` | `Chicken` | — | what a cull gives as its meat |
| `grazes` | `Any` | — (`Wood` until D1339) | — | — | `Wood`: only the pasture's wooded tiles count toward its head (pannage) — no shipped row since D1339 |
| `grazes_steep` | false | — | — | true | the pasture brush takes steep tiles for this kind's barn |
| `kept_over_winter_percent` | 100 | 25 | 50 | — | under 100: in autumn none are born and the herd above this share of the pasture is owed the slaughter |
| `lays` | null | — | `Eggs` | — | a good laid into the barn each spring and summer day while a herdsman is seated |
| `days_per_lay` | 0 | — | 2 | — | an egg's worth a head every this many days |

Numbers: pigs 3 tiles a head, 1 hay, 30 head-days, 250 pork, 5 hides, worth 100; hens 1 tile, 1 hay, 60 head-days, 40 chicken, no
hide, worth 20; goats 2 tiles, 1 hay, 120 head-days, 300 meat, 5 hides, worth 100. All `boat_chance_percent` 50.

**Technique** 14 ***selective breeding***, skill 17 (herding), `births_sooner_percent: 25`, recordable. The great library's
`shelves` 14 → 15 (D1246's trap).

**Neighbours** (`makes_herds`): upriver + goats 8; downriver + pigs 6, hens 12; overland unchanged (no boat, D1249).

### 5.2 Pannage — the pig's pasture

⚠️ **No shipped row grazes `Wood` since D1339** (Joe: *"pigs can graze in open pastures or woods"*); the rule stays the sim's, for
a mod's row, and `FarmyardTests` keeps it tested on a pig row set back to `Wood`.

`PastureFor(barn)` for a `Wood` grazer is the pasture's **wooded** tiles ÷ tiles a head. ⛔ **Never a walk of the pasture per ask**
(CLAUDE.md): the wooded count is kept per barn and taken again only when the paint (`Zones.Edits`) or the ground
(`_terrainGeneration`, a felling) has moved — the fold's shape (`ShearingFold`, D1064). Derived, never hashed or saved (D335).

### 5.3 The slaughter

- `WinterStock(barn)` = the pasture's head × `kept_over_winter_percent` ÷ 100, at least 2 (a pair to breed from).
- **Autumn** (`Fall`), for a kind kept under 100: `GrazeAndGrow` adds no head; `CullIsOwed` is the herd above the stock (as well as
  above the pasture, as always). The herdsman's cull comes first in his day, as today — the same errand, *"at the slaughter"*.
- When the last owed head of the autumn is killed, the log says it once: the head, the meat, the stock kept.
- `WinterHayWanted` is the stock's winter, not the pasture's: the hay a herd that is slaughtered needs.
- Not done by winter (no herdsman, a full barn): the herd winters as it stands, eating hay; a beast starves for each day it runs
  short, as any herd. The hungry-winter warning (D1223) already counts the head that stand. ⭐ **As built (D1249): the slaughter
  goes on into winter until the stock is reached** — measured on Joe's Hollowmere posed with pigs, nine pigs' pork filled the
  barn's buffer (his meat row was over its limit, so it cleared a load at a time — *void: the limit was not the cause, one
  carrier at a time was, D1251*) and autumn ended at 7 of 16; the card then says
  *"still being killed down to the 4 kept; the hay is laid in for them"*. And the card counts a slaughtered kind's hay days for
  the stock kept (*"hay for 30 winter days of 30 for the 4 kept"*).
- ⭐ **The slaughter's carrying (D1251, the pig stall traced):** a slaughter fills a barn faster than D1184's one claim a hut empties
  it — on Hollowmere posed with pigs, one carrier at a time (the herdsman, or one laborer while 24 rested) left the head at 7 of 16
  through winter. So a barn whose kind is slaughtered (pigs, hens) takes **a laborer for each whole quarter of its room held in
  food** (`slaughter_carriers`: 4 — a full barn four, half full two), and laborers come to it from the first quarter, not only once
  it is swollen. Cattle and sheep keep the one claim: their cull comes a beast at a time. ⚠️ **Where the granary is far, the barn
  stays carrying-bound** — Hollowmere's is about 15 tiles off, a carrier's round trip about a week, and sixteen pigs breed half a pig
  a day through spring and summer, so its barn holds some 1,100 pork all year and the autumn's kill still runs into winter (9 of 17
  left at one autumn's end, the stock reached by spring). The card says so — *"the cull waits: … is full, … waiting to be carried
  to a granary"* — and a granary by the barn is the player's answer. *Passed over:* a slaughter that does not wait on the barn's
  room (a store's room would have to bend for one kind of cull); slower pig breeding (less pork everywhere for one far granary).

### 5.4 Laying

Each spring and summer day's first tick (the herd's beat), a barn whose kind `lays`, with a herdsman seated: an egg's worth for
each head whose turn it is — head `h` lays on days where `(day of year + h) % days_per_lay == 0`, so no counter is kept — into the
barn's buffer while it has room (the buffer the herdsman and the carriers already clear). Recorded as food made, and at the barn.
No herdsman seated: no eggs (nobody gathered them), and the card says so.

### 5.5 Goats on the hills

`CanPaintWorkGround`'s steep refusal (D814) passes a barn whose kind `grazes_steep`. Already-painted ground stays as D814 says of
every rule change; an empty goat barn re-picked to cattle keeps its painted hillside (the cattle graze it — a corner left as it is).

### 5.6 Selective breeding

`HeadDaysToABirth(animal)` = `head_days_per_birth` × (100 − the largest `births_sooner_percent` of a known technique) ÷ 100, at
least 1 — read off `KnowledgeStates` each grazing day (`TrapsKnown`'s shape), no state of its own.

### 5.7 The limits and the diet

Pork and chicken are `counted_as` meat (7E's call 3: one row for the family); the panel names the row *"meat, game, pork and
chicken"* (the hunted kinds said as *game*, the rest by name) — ⭐ **each farmyard good only once the village has had one** (D1249,
`LimitRowNameOf`): a village that never kept a pig reads *"meat and game"*, as before 7F. Eggs are their own row; ⭐ **their 1,000
is set the day the first egg is laid**, not at the founding (D1249, `FirstOfTheFarmyard`, the orchard's way, D1236): a limit is
hashed state, and set at the founding it moved two goldens whose villages never keep a hen. Chicken and eggs are poultry: a village with
hens no longer needs a lodge by the river for the group.

## 6. The numbers — measured on Joe's villages, read only

`tools/harness/ZzFarmyard.cs` on copies of his eight newest saves (2026-12-10 to 12-15, the same as 7E's), read only:

| Village | Year | Land: flat / gentle / steep | Barn: kind, head | Pasture (wooded, steep) | Within 12 tiles of the barn: wooded / steep | Herdsmen: years on the task |
|---|---|---|---|---|---|---|
| Ashbourne | 73 | 4,091 / 3,629 / 676 | sheep, 33 | 64 (0, 0) | 121 / 11 | 12.1, 12.1 |
| Elderwood | 51 | 5,240 / 2,669 / 716 | cattle, 13 | 67 (27, 0) | 150 / 0 | 6.0 (and five who left it, 0–3) |
| Hollowmere | 93 | 8,443 / 0 / 0 (*Gentle* valley) | sheep picked, none | 76 (49, 0) | 313 / 0 | 9.1 |
| Willowdale | 66 | 4,669 / 3,151 / 606 | sheep, 34 | 97 (61, 0) | 184 / 7 | 8.0 (and 9.0, off it) |
| Larkspur, Ravenscar ×2, Thornfield | 1–35 | — | no barn | — | — | — |

- ⚠️ **His pastures are already part wood** — Hollowmere's 49 of 76, Willowdale's 61 of 97, Elderwood's 27 of 67 — so a pig barn
  there would hold 16, 20 and 9 pigs on the ground it has. Ashbourne's is open grass: no pigs until wood is painted.
- ⚠️ **Steep ground lies far from every barn he has placed** (0–11 tiles within 12) though his hilly valleys hold 600–700 steep
  tiles. Goats, like 7E's fowl, need a barn placed for them — said here rather than found later. Hollowmere is a *Gentle* valley
  with no steep ground at all.
- **No herdsman of his is a master** (12 years the most; mastery is 20) — *selective breeding* comes with *good hay*, later.
- A year of each kind on a 70-tile pasture (the herd's rules stepped by hand, `herdmodel.py`, before the build): cattle 14 head, 5
  culls, 4,500 meat, winter hay for 14; sheep 35, 26 culls, 7,800 meat and wool; **pigs 23 (on 70 wooded), 10 culls and an autumn
  slaughter of 18, about 7,000 pork, winter hay for 5**; **hens 70, about 57 killed (2,300 chicken) and 1,800 eggs, winter hay for
  35**; goats as sheep without the wool, on the hillside. *Selective breeding* lifts cattle's culls 5 → 7.

## 7. Determinism, the hash, saves, goldens

- **No new saved or hashed state.** The wooded count is derived (§5.2); laying reads the day and the head (§5.4); the slaughter is
  the existing cull; breeding reads `KnowledgeStates`. A neighbour's herds after cattle are hashed only where not nought (W10).
- A save from before 7F opens: every barn keeps what it kept; the new kinds are on the next boat.
- **Goldens move** only where a fixture's region wakes (the neighbours now keep pigs, hens and goats) — each explained by ablation
  in §7 of DESIGN. ✅ **As built (D1249): four values in two files** — Phase Five's two by the neighbours' new herds alone; Phase
  Six's two by those and by its posed herdsman working out *selective breeding*; with both ablated every one returns to its pin.

## 8. For the art lane (D774) — a request, not drawn here; ✅ drawn on `art` (A505–A506, `specs/farmyard-art.md`)

The barn drawn as **a coop** when it keeps hens and **a sty** when it keeps pigs (§4.2's *"on the barn's shape"*); **pigs, hens and
goats** on the pasture (side-on, as the cows and sheep); icons for **pork, chicken and eggs** and the trading post's Beasts-tab pictures of **a pig, a hen and a goat** (all six on the probe's `ArtAwaited` — the beasts' three found missing by the probe at the merge, D1250); the
herdsman *feeding the hens* (gathering the eggs) and *at the slaughter*. Stand-ins until then: the goods' colours, a coloured disc
a beast, the tending and culling poses.

## 9. Edge cases

- **A pig pasture felled:** the next day's `PastureFor` is smaller; the head above it is owed the cull (D593's rule).
- **A wood re-grown in a pig pasture** (a sapling becomes forest) counts from the day it is forest.
- **A barn changes kind:** refused while it holds head (W10); an empty barn re-picked keeps its paint.
- **The stock is at least 2** — a pair to breed from — so a small pasture is never slaughtered empty.
- **Laying with a full buffer:** the day's eggs that do not fit are not laid (nothing is lost from a store); the herdsman clears
  the buffer as he clears the cull's meat.
- **A boat with hens for a village with no hen barn** sells none, as with sheep.

## 10. Testing

The rows (`ShippedRowsTests`); pannage — a pig barn holds pigs on its wooded tiles only, a felled tile shrinks it; the autumn: no
births, the cull owed down to the stock, the log's line once; the stock's winter hay; laying — spring and summer only, needs a
herdsman, the day's count, into the buffer; chicken and pork from the cull, known once had; goats — the brush takes steep ground
for a goat barn, refuses it for cattle; selective breeding — known, the head-days are three-quarters; the limit row's name; the
load refusals of the new columns. Every new guard red-checked (D326).

## 11. Build order

The rows and the columns → pannage → the slaughter → laying → goats → breeding → the cards and words → the view (palette, beasts,
probe) → measure again on his saves → the four checks.

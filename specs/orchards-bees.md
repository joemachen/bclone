# Spec: 7C — Orchards and bees: the orchard, the apiary and the beekeeper; cider, perry and mead

> Status: **✅ BUILT (on `slice/orchards-bees`, D1236; two of Joe's play notes fixed, D1237), MERGED INTO `main` (`4f35e394`, D1238)
> AND PUSHED (D1239).** *(Read "… NOT PUSHED" until D1239; "🔨 BUILT ON … UNMERGED" until D1238.)* The three parts in one commit; Joe's six calls answered
> *"All as recommended"* (§0).** Started at Joe's *"Start both"* (typed in the coordinator's session, 2026-12-15, to *"Start
> the chapel's pictures and 7C, orchards and bees, together?"*); specced at D1235. Where the build differs from the shape
> first written, the section says so in a ⚙️ note — the shape below is what was built. The pictures are stand-ins until the
> art lane paints them (§8). ⏸️ Merging is Joe's word.
>
> Neighbours: `phase7-content.md` §4 (7C's job and rows) and §8 (each row's home), `crops-and-orchards.md` §8 (*orchards
> deferred — a generational-time mechanic wearing a farming costume*), `barley.md` (a crop as a row, a farm's *Grows*, the
> forager's find), `drought.md` (the dry year withers ripe field tiles only, D1010), `fire-and-blight.md` (blight strikes one
> crop's ripe tiles), `tavern.md` and `batch-trade.md` (the brewery, ale, the evening), `health.md` §5.1 (the five food groups),
> `faith-chapel.md` (7B, the model: a pack's rows in the file and in C#, `ShippedRowsTests` holding them equal).

---

## 0. ⏸️ Joe's calls — in plain words, each with a recommendation

1. **How long an orchard waits before its first fruit.** What you would see: the farmers plant the trees the first spring;
   the orchard's card counts the years down (*"12 apple trees planted in Year 26 — they bear from Year 46, in 9 years"*);
   then fruit every autumn for as long as the orchard stands. A generation in your villages is 26–28 years (the mean age of
   a parent at a child's birth, measured on all four). **Recommended: 20 years** — planted by one generation, picked first by
   its children as young parents. 15 makes it a long wait rather than a lifetime's; 27 is a full generation, and in your
   villages would bear past most of the years you play.
2. **How the orchard is learned.** **Recommended: a forager's find, barley's route** — *"a forager comes home with a graft
   cut from a wild apple tree"* once the village has gathered **20,000** from the wild, about **Year 25** across your 89
   saves *(⭐ 25,000, about Year 30, since D1382)*. The apples, pears and cherries come with it. *The other way, a master farmer's technique* (knowledge that lives in
   people, lost with the last who knows it): a home-grown master farmer appears around **Year 50** in Willowdale and Ashbourne
   and not yet in Elderwood (Year 51) or Ravenscar (Year 46), so an orchard would bear at Year 70 at the soonest.
3. **Who works an orchard.** **Recommended: the farmers.** An orchard is its own building with its own painted ground, and
   its card says which fruit it grows (apples, pears or cherries) as a farm's says wheat or barley. Farmers plant it the
   first spring and pick it each autumn; in the years between it asks for nobody. No new trade. *The other way:* an
   orchardist, a trade of its own — one more row to staff for work that comes twice in twenty years.
4. **The bees — how far they reach and how much more a field bears.** What you would see: an apiary's card says *"The bees
   reach 12 tiles — fields and orchards within them bear 15 % more"*; a farm's card says *"9 of 14 tiles are within the
   bees' reach — they bear 15 % more"*; the tile's own sentence says it too. **Recommended: 12 tiles (a well's reach) and
   15 % (crop rotation's)**, while the apiary has its beekeeper. And **the apiary is learned with the orchard**, so the bees
   have fields to work through the orchard's long wait.
5. **What each fruit is for.** **Recommended:** apples, pears and cherries are all eaten (the *forage* food group — fruit
   is forage grown at home); apples also go to the brewery as **cider** and pears as **perry**; **cherries are food only**.
   Honey is eaten too and brewed as **mead**. The brewery's card picks what it brews; the tavern pours whatever it holds.
6. **What a bearing tree gives.** **Recommended: the same as a ripe field tile — 67.** An orchard's worth is that it needs
   no sowing and a dry year cannot touch it, not that it is bigger; the price is the twenty years and the ground it holds.
   Honey: about 300 a year from one beekeeper, a quarter of a forager's year — the beekeeper's worth is mostly the bees'
   15 % and the mead.

✅ **Answered, typed in this slice's session (D1236): *"All as recommended"*** — said back to him before building: first fruit
after 20 years; a forager's find at 20,000 gathered (25,000 since D1382) teaches the orchard and the apiary together; the farmers work the orchard,
its card picking apples, pears or cherries; the bees reach 12 tiles and add 15 % while the apiary has a keeper; every fruit
and honey food, apples → cider, pears → perry, honey → mead, cherries food only; a bearing tree gives 67; a beekeeper about
300 honey a year.

**Said honestly, from the measurement (§6):** in your four played villages a dry year withered **0, 0, 12 and 5** field tiles
— your wells already cover the fields. So the orchard as *drought's answer* matters to a village before its wells, or to
fields far from water; in an established village its draw is a food that never needs sowing, a second and third drink, and
the planting itself.

## 1. Goal

**The longest decision in the game — planting trees your grandchildren pick** (`phase7-content.md §4`). An orchard is painted,
planted, bears nothing for about a generation, then fruit every autumn. It is food a dry year cannot touch — drought withers
the fields only (D1010 call 1) — so it is a third answer to drought beside the well and barley. Fruit is the forage group grown
at home. Apples and pears go to the brewery as cider and perry, a second and third drink for the tavern; bees in an apiary give
honey and mead, and a field or orchard within their reach bears more — **said on both cards with the number, never an unseen
multiplier** (§1.1).

⛔ **What it never is:** fruit that rots (D37, D208 — the unpicked fruit falls in winter as an unreaped field rots, nothing
more); a jam, a preserve or a recipe (`food-catalog.md §7`); a sixth food group (the diet's sums stay as they are, `health.md`);
a hidden bonus — every number the bees add is on a card.

## 2. Pillars and non-negotiables

- **§1.5 generational time** — the twenty years are the mechanic, not a delay (`crops-and-orchards.md §8`). The card counts
  them down; the first fruit is a moment in the log that names the year it was planted.
- **§1.1 legible** — the bees' reach is drawn and said on the apiary's, the farm's and the orchard's cards and in the tile's
  sentence, with the number; a tree's year of bearing is on the orchard's card and its tile.
- **§1.2 meditative pace** — planted once, picked by the farmers each autumn, nothing to click each season; the brewery's
  *Brews* is one choice kept until changed (barley's *Grows*, D823).
- **§2.3 / §0.1** — drought's answer without a building in the field; a decision whose cost (ground and time) is visible.
- **A village with no orchard and no apiary reads exactly as today** — every new state is sparse in the hash; no golden
  village learns the orchard unless it gathers 25,000 from the wild (20,000 until D1382), and learning a Lore node hashes nothing.

## 3. What exists today, read off the code (`18dae282`)

| Thing | Today | 7C needs |
|---|---|---|
| **Fields** | painted farm ground; `Terrain` Field 6 → Sown 7 (spring) → Ripe 8 (autumn) → Field; `GeneratedMap.CropAt` a byte a tile, the crop row's id; `CropSystem` ripens every Sown tile in the valley at Fall and rots every Ripe one at Winter | **two new `Terrain` values** for a standing fruit tree and a tree in fruit, so the field year, drought and blight (each reads Ripe, whoever owns it) never touch an orchard |
| **A tree's age** | nothing stores age; a sapling is one bit (`_youngSapling`) | the year each fruit tree was planted, a tile at a time — saved, hashed sparsely |
| **Crops** | `crops`: wheat 1, barley 2; `Workplace.Grows`; `WhyCannotGrow` reads `unlocks_crop` | apples 3, pears 4, cherries 5, each with `bears_after_years` (a tree crop) |
| **The farmer** | `JobKind.Farmer` at the farmhouse; sows in spring, reaps in autumn (`NextFieldToWork`); yield `crop_yield_per_tile` 67 + rotation + tool | also works at the orchard (`also_works_at`, the marketer's stall's shape): plants in spring, picks in autumn |
| **Drought** | `DroughtAtTheRipening`: half the Ripe tiles out of water's reach wither | unchanged — an orchard holds no Ripe tile |
| **The brewery** | one batch row a trade: Barley 20 → Ale 10 | *Brews:* on its card (the tailor's coat choice, `CoatBatchAt`): ale, cider, perry, mead — each drink's row says what it is brewed from |
| **The tavern** | ale typed by hand at every site; an evening drinks one ale | any drink — a `drink` column on the good row |
| **A reach that changes a yield** | none adds yield; drought's `IsWatered` is a cached per-tile bool said on the well's card, the farm's card and the tile | the bees' reach, the same cached shape, said in the same three places |
| **Lore** | barley, the brewery and the tavern learned on `ForageGathered` (14,000) | the orchard and the apiary on a forage count of their own (25,000; 20,000 until D1382) |

## 4. What the player sees — in order

1. **The moment** (about Year 30; 25 until D1382): *"Mira came home from the woods with a graft cut from a wild apple tree. The village can
   plant an orchard now — and keep bees beside it."* The orchard and the apiary join the build bar; Lore shows the two nodes.
   ⚙️ *Built at D1236 naming the orchard alone — the bees were dropped from the moment's words, and Joe noticed (*"the unlock
   window doesnt seem to mention the apiary and its value along with the orchard"*). Since D1237 it ends: "And it can keep bees
   beside it: an apiary with a beekeeper makes honey, and fields and orchards within 12 tiles of it bear 15% more" — both numbers
   read from the config, and `OrchardTests` holds the sentence.*
2. **The orchard** — a small shed placed like a farmhouse; the ground painted beside it as a farm's field is. Its card:
   *Grows: apples ▾ / pears / cherries*; the trees (*"12 apple trees planted in Year 26 — they bear from Year 46, in 9
   years"*; when part is planted, the count of each); the bees' line; its farmers.
3. **The first spring** — the farmers plant the painted ground, a tree a tile: *"planting apple trees at Orchard 1"*. Then
   the orchard asks for nobody, and its farmers go back to the fields.
4. **The waiting years** — the trees drawn young and growing (stand-ins until the art lane paints them); the tile's sentence:
   *"An apple tree, planted in Year 26 — it bears from Year 46."*
5. **The first fruit** — at that autumn: *"Orchard 1 bears its first apples — planted in Year 26, twenty years ago."* Then each
   autumn: *"The orchards are in fruit — 12 trees ready to pick."*, the farmers *"picking apples at Orchard 1"*, the fruit to the
   granary. A dry year's moment names the fields and not the orchards; unpicked fruit at winter: *"The fruit of 3 trees fell
   unpicked."*
6. **The apiary** — a hive stand with one beekeeper; *"tending the hives"* in spring and summer; honey carried to the granary.
   Its card: *"The bees reach 12 tiles — fields and orchards within them bear 15 % more."* The reach drawn as the well's is
   while placing it. A farm's and an orchard's card: *"9 of 14 tiles are within the bees' reach — they bear 15 % more."*
7. **The brewery** — *Brews: ale ▾ / cider / perry / mead*, each offered once its fruit or honey is known; *"Brews cider from
   next batch"*. **The tavern** — *"Pouring ale and cider"*; shut only when it holds no drink at all.
8. ⛔ **Never:** a yield multiplier not on a card; fruit that rots in the store; a tree that must be replanted.

## 5. The shape

### 5.1 The orchard — `BuildingKind.Orchard` (46), worked by farmers (call 3)

A 2×1 shed, 20 logs, no stone (cheap: the trees are the orchard), 30 work ticks, 2 seats, a store of 100 (the farmhouse's),
burns, wears 8 / 12 / 20. The farmer's row gains `also_works_at: ["Orchard"]` — the workplace is a farmer's, raised as an orchard
(`RaisedAs`), as the market stall is the marketer's. **Its ground is painted like a farm's** (`KeepsWorkGround` already holds the
farmer). `Workplace.Grows` holds its fruit (apples by default); `SetGrows` refuses a tree crop at a farm and a field crop at an
orchard (`WhyCannotGrow`'s sentence).

### 5.2 A fruit tree's year

- **Two new `Terrain` values, appended:** `Orchard` 9 — a fruit tree standing, its crop id the fruit; `Fruiting` 10 — a tree in
  fruit, autumn until picked or winter. Walkable as a field. Read nowhere a field's Sown or Ripe is read, so **the field year,
  drought, blight and the winter rot never touch it** (each sweeps Sown/Ripe by value).
- **Planted** — in spring, by a farmer of the orchard, on its painted ground not yet holding a tree: `sow_ticks`, scaled by the
  painted quarters as a sowing is; the tile becomes `Orchard` with the orchard's fruit, and its **planting year** is kept
  (`GeneratedMap`, a tile at a time; 0 = none). Planted once: the tree stands until its ground is unpainted (grubbed up — the
  tile back to grass, said in the log) or the orchard is pulled down.
  - ⚙️ **Into turf — an orchard's ground is never tilled** (D1237). Joe, playing it: *"when i paint the ground for the orchard,
    it paints it as farmer tilled soil … is 'tilled soil' look the intention?"* It was not: the orchard is a farmer's workplace,
    and the farmer's brush ploughed whatever it painted. Asked, he chose *"Leave it grass"*. `SimWorld.Plough` is the one door
    every plough goes through (the brush, a felled tree, a seedling come up on farm ground), so it asks: on an orchard's ground a
    seedling is pulled up to grass and grass stays grass. Grass is sowable, so the planting is unchanged.
- **Bears** — at Fall's ripening (`CropSystem`), every `Orchard` tile whose tree has stood `bears_after_years` (call 1) becomes
  `Fruiting`; the first time an orchard bears, its moment (§4.5).
- **Picked** — in autumn, a farmer of the orchard picks the nearest `Fruiting` tile whose fruit is under its stock limit
  (`MayReap(farm)`'s question): `reap_ticks`; the tile back to `Orchard`; the fruit is `fruit_yield_per_tile` (call 6) × the
  tool × vigour × painted quarters, × the bees (§5.6) — **no crop rotation** (resting one field in three is not a tree's). Hauled
  as a harvest is (`HaulTheHarvest`).
- **Winter** — an unpicked `Fruiting` tile goes back to `Orchard`; one line (§4.5). The tree is untouched.
- **Hands** — an orchard asks for its seats only while it has painted ground to plant (spring) or fruit to pick (autumn)
  (`FarmerSeatsWithGroundToWork`); otherwise none.
- **Regrowth, foresters, foragers** — an orchard tile is a planted thing (`SomethingStandsAt`): no forest grows on it, no
  forester fells it, no forager's ring counts it as wood.

### 5.3 The goods

| Good | Id | Group | Notes |
|---|---|---|---|
| apples | 22 | Forage | eaten; brewed as cider; nutrition 1; Granary, Market, Cart; limit 2000 |
| pears | 23 | Forage | eaten; brewed as perry; as apples |
| cherries | 24 | Forage | eaten only (call 5); as apples |
| honey | 25 | Forage | eaten; brewed as mead; as apples; limit 2000 |
| cider | 26 | — | a drink (`drink: true`); `brewed_from` apples 20; Granary, Cart, `kept_with_food`; trade worth 2; limit 50 (D697) |
| perry | 27 | — | a drink; `brewed_from` pears 20; as cider |
| mead | 28 | — | a drink; `brewed_from` honey 20; as cider |

Ale gains `drink: true` and `brewed_from` barley 20 (its batch row's own input, so nothing it does changes). Every good joins
its hand-typed lists (`GoodsPalette`, the yards' stock reads, the carried looks, `KnowsOf`); **the neighbours and the carter
are untouched** (a good joins trade the day it is wanted there — not this pack's). ⚙️ `TradeRowsTests` held that some neighbour
makes every good; it now names the seven as not traded yet, one by one, so a good added later is still held to it — and the day
one is traded it comes off that list. The fruit and honey are edible from the founding (`EdibleGoodsTests`: eleven with the posed
logs), though no village holds any until it has an orchard or an apiary.

### 5.4 Learning it (call 2)

- **Lore:** `orchard` on the *Ground* trunk (*"Gather enough from the wild, and a forager comes home with a graft cut from a
  wild apple tree — an orchard to plant, its fruit a generation off"*), unlocks the orchard and the three tree crops; `apiary`
  beside it (*"Learned with the orchard: hives among the blossom"*), unlocks the apiary. Condition `OrchardForage` (new):
  `ForageEver` ≥ `orchard_unlock_forage` (25,000; 20,000 until D1382). The moment is raised by the gather that crosses the number, once in a
  village's life, naming the forager.
- ⚙️ **Built with a latch, barley's real shape** (this said *"no latch, nothing hashed"*, which is not what barley does):
  `SimWorld.OrchardLearned`, set by that gather, saved as `orchard_learned` and mixed into the hash under tag `0xCA` only when
  set. Learning it also sets the seven new goods' starting stock limits (`SetTheOrchardsStartingLimits` — the fruit and honey
  2000, the drinks 50); until then they have none, so a village that has not learned the orchard holds exactly the limits it
  held before 7C (`WaitsOnTheOrchardIn`).
- ⚙️ **One Lore node, not two** — the chapel's precedent (D1232): a second node on the trunk risks the probe's `tech tree:`
  width (D1211's trap). The orchard node's text ends *"…its fruit a generation off, and hives."*, and the apiary is learned
  with it: refused before with *"Hives come with the orchard."* and the orchard's own sentence. The node hangs from **the
  brewery** (learned at barley's find, always first; its apples brew into cider), not barley: a third child of barley took Lore
  to 1178×656 and past the floor at the dial's 150 % (the probe's `tech tree:` line, red). From the brewery it is 1178×608 —
  486 px drawn of a 489 room. ⚠️ **Three pixels spare:** the next node anywhere in Lore is likely to need a lane rethought.
- **Lore's lanes** (D1211's trap): two nodes on a trunk may branch it into a second row and fail the probe's `tech tree:` at the
  dial's 150 %; the nodes go where the probe passes, and the spec says where they went.
- ⛔ **The tracker's *orchards* technique** is this learning (`phase7-content.md §8.6`: *"the orchard learned"*), not a technique
  row: no technique is added, so the great library's shelves and every golden that shelves one are untouched.

### 5.5 Cider, perry and mead — the brewery and the tavern

- **`Workplace.Brews`** — a drink's good id, ale by default; set through `SetBrews`, refused for a good that is not a drink or
  whose `brewed_from` the village does not know yet; on the card; takes effect at the next batch; saved and hashed sparsely
  against ale (the coat choice's shape, so **a brewery left on ale mixes nothing new**). The batch at a brewery is its row with
  input and amount from the drink's `brewed_from`, output the drink, `output_per_batch` the row's (10); the brewer is stood down
  by **the brewed drink's** stock limit.
- ⚙️ **Built:** `ChosenBatchAt` reads `Brews` before the tailor's coat (`SimWorld.Brewing.cs`); the batch row's words are
  *"brewing {products}"* and *"mashing the {input}"*, `{input}` the batch's own (both in C# and the file). The brewer's job
  limit is `EveryBreweryIsAtItsLimit` (the smith's shape) and `GoodTheTradeMakes` answers the brewery's drink, so the limit's
  sentences name it — identical for a village whose breweries are all on ale. The refusals: *"brews nothing."*, *"brews drinks,
  and only drinks."*, *"cannot brew cider yet — it is brewed from apples, and the village has none to know of."* The card's
  *Brews:* row shows once there is more than ale to choose. *Not built:* a *"from next batch"* note (a batch in hand finishes
  as it began, the coat choice's rule) and the tavern card's *"Pouring ale and cider"* — its count reads *cups in*.
- **The tavern** — the keeper fetches any drink the tavern holds less than `tavern_stock` of in all, from the nearest store
  holding one (the drink that store holds most of); an evening drinks one cup of the drink the tavern holds most of (ties by
  good id). Shut only when it holds none: *"The tavern is dry — no store within reach has ale, cider, perry or mead."* The
  comfort is unchanged: an evening is an evening.

### 5.6 The apiary, the beekeeper and honey

- **`BuildingKind.Apiary`** (47) — a 1×1 hive stand, 10 logs, 20 work ticks, 1 seat, a store of 80 (⭐ an armful since D1292; 50
  until then), burns, wears 8 / 12 / 20.
- **`JobKind.Beekeeper`** (23), skill 23 *beekeeping* (*"{0} has kept the village's bees for {1} years. The hives are read by
  their hum."*), uses no tool. One a standing apiary, asked after the herdsman (a source, before the comforts); stands down in
  famine? **No** — honey is food.
- ⚙️ **Hired all year, a seat an apiary** (`BeekeepersWanted`), with no `limited_by`: a met honey limit stops the honey, not
  the bees. In autumn and winter the beekeeper works as a laborer from the seat (the groundskeeper's fallback, the work note
  *"the hives are left for the cold months"*), so the seat — and with it the bees' reach — holds at the autumn reaping.
- **Their day:** in spring and summer at the apiary a day at a time, *"tending the hives"* (`TendingTheHives`); each day tended
  puts `honey_per_day` (⭐ **10** since D1292; 5 until then, `economy-review.md` F9: *"some 300"* assumed a day's tending every warm
  day, and a beekeeper tends a quarter of the year — 40 to 125 a year on Joe's saves, 150 to 200 at 10) in the apiary's store, under honey's stock limit; when the store holds an armful, the beekeeper
  carries it to the nearest granary (the farm's haul). In autumn and winter the hives are left; the beekeeper is a laborer then
  (the farmer's winter).
- **Open** while a beekeeper is seated — the bees' reach (§5.7) holds only then: *"No beekeeper — the hives are untended, and
  the fields bear as before."*

### 5.7 The bees' reach (call 4)

- A field or orchard tile within `bees_reach_tiles` (12) of an **open** apiary, centre to centre, bears `bees_bonus_percent` (15)
  more when reaped or picked (`WithTheBees`, after the painted quarters).
- ⚙️ **A direct query, not a cached index** (this said *"a cached per-tile bool, rebuilt when buildings stand, fall or seat"*):
  `IsBeeReached` loops over the open apiaries — a handful — and is asked once a reaped tile and once a card refresh, never per
  tick over the valley, so there is nothing derived to keep, and the answer changes the moment a beekeeper is seated (an index
  would need a door at every seating). Nothing hashed.
- **Said, with the number:** the apiary's build card (`CardRule.Bees`, *"Fields and orchards within 12 tiles bear 15% more while
  a beekeeper is seated"*) and its card (`SayTheApiary`); a farm's and an orchard's card (`SayTheBeesOn`, *"9 of 14 tiles are
  within the bees' reach — they bear 15% more."*, or nothing when none is); the tile's sentence (`SayTheBeesAt`, *"Within the
  bees' reach — it bears 15% more."*). Drawn as the well's reach is while the apiary is placed: the ring of dots, in honey's
  colour, in any year.
- Two apiaries over a tile add nothing more — reached or not.

## 6. The numbers — measured, his to overrule

**Read off his four played villages** (`tools/harness/ZzOrchard.cs`, copies of their newest saves, stepped eight years on; and
the lifetime forage of every one of his 85 saves read without stepping):

| Village | Year | Alive | A generation | Food eaten a year | From the fields (wheat, barley, bread) | Forage | Dry years seen | Tiles withered |
|---|---|---|---|---|---|---|---|---|
| Ashbourne (larch-heath-28) | 75–82 | 95–102 | 27.7 y | 12,700–14,100 | 1,100–2,100 (6 farmers, 127 tiles) | 2,700–3,300 (3) | 2 | **0** |
| Elderwood (wold-brook-99) | 51–58 | 89–110 | 26.8 y | 11,600–13,900 | 2,400–4,800 (8, 154) | 1,900–3,000 (2) | 1 | **0** |
| Ravenscar (sloe-vale-56) | 46–53 | 72–77 | 27.4 y | 9,900–10,600 | 1,200–2,100 (6, 114) | 2,500–3,100 (3) | 1 | **12** |
| Willowdale (sorrel-marsh-52) | 66–73 | 136–142 | 26.3 y | 17,300–18,700 | 2,800–3,900 (6, 138) | 3,000–4,400 (3) | 2 | **5** |

- **A generation is 26–28 years** (the mean age of a parent at a child's birth, 62–212 births a village).
- **Forage gathered, all 85 saves:** 14,000 (barley, D1223) around Year 16–19; **20,000 around Year 25** (Ashbourne
  yarrow-clover 20,752 at Y25; Oakhaven hollow-yew 19,102 at Y28; Fernhollow moth-meadow 23,827 at Y29); 25,000 about Year 30–34.
  - ⭐ **Later since D1382: 25,000, about Year 30** (Joe: *"year 30"*, D1381's table put to him). His Hollowmere learned it in Year 22: *"move the orchard trigger back even
    further in the game"*. Measured on copies of his saves (`ZzOrchardYears.cs`), half his villages there by: **25,000 — Year 30;
    30,000 — Year 35; 35,000 — Year 40**; first fruit about twenty-one years after. The apiary comes with the orchard, so it waits
    too. A village that has the orchard keeps it whatever the number (`OrchardLearned`, saved).
- **A master farmer** (who would carry a farmer's technique): rotation first known at Year 50 in Willowdale (Ashbourne's before
  its records); none yet in Elderwood (Y51) or Ravenscar (Y46) — call 2's other way.
- **What follows, recommended:** `orchard_unlock_forage` 20,000; `bears_after_years` 20 on each fruit's crop row;
  `fruit_yield_per_tile` 67 (a ripe field tile's); `honey_per_day` 10 (D1292; 5 until then, and 60 tended days ≈ 300 a year was the reading that set it); `bees_reach_tiles` 12;
  `bees_bonus_percent` 15. In Elderwood, 154 field tiles under the bees would bear about 360–720 more a year at its 2,400–4,800.
- **Buildings:** the orchard 2×1, 20 logs, 30 work ticks, 2 seats, store 100; the apiary 1×1, 10 logs, 20 work ticks, 1 seat,
  store 50; both wear 8 / 12 / 20. Stock limits: the fruits and honey 2000 (barley's, a food beside wheat), the three drinks 50
  (D697, ale's).

## 7. Determinism, the hash, saves, goldens

- **Hashed, sparse:** the tree's planting year a tile, mixed `(index, year)` only where set (the crop byte's shape); `Terrain` 9
  and 10 ride in the terrain mix already; `Workplace.Brews` against ale (a new tag, `0xF6`); the apiary's and the beekeeper's
  state as every workplace's and villager's is. **Not hashed:** the bees' reach index (derived).
- **Saved:** the planting years (a new map array, absent in an older save = none); `brews` on a workplace only when not ale. No
  format bump.
- ⚙️ **Goldens — seven moved, in five tests, every one explained and proven** (D1236): `SkillTests`' two fifty-year villages
  (1242928419117727620 → 2384771425932245324; 18379353676289694171 → 6564835328817011716), `StockLimitTests`' two
  (3748477478499953182 → 14732692976119019478; 6574147852749157098 → 3804887851174204602), the cemetery's burying golden
  (9860846449132857382 → 4870393628889409840), and the Phase 6 village with its companion (17048173729615511604 →
  16613209655296651231; 4040105920243150166 → 13061435094316358305 — found only once the first was re-taken, D537's trap).
  Every one of those villages gathers 20,000 from the wild and learns the orchard: the latch's `0xCA` byte and the seven
  starting limits enter the hash. **Two ablations for each:** the learning switched off gives every old number back; the
  learning on with only the latch byte and the limits left unmixed gives every old number back too — so nobody in any of them
  does anything differently (no harness places an orchard or an apiary). The companion was ablated with the golden above it
  held at its old value, so it was reached. The grep is 479 lines before and after, those seven the only change. ⚠️
  `tools/harness/ZzPhaseSix.cs` still names the fifty-year fixture's old number — the Phase 6 audit's harness, pinned to its own
  run (D1218), not a test. *The rest of this point as first written:* No golden village learns the orchard unless it gathers 20,000 from the wild — and learning
  hashes nothing; no golden raises an orchard or an apiary; a brewery on ale mixes nothing; the tavern pouring *any* drink pours
  ale where only ale is held. Appending to `Goods`, `Terrain`, `JobKind`, `BuildingKind` moves nothing that is hashed sparsely;
  **anything mixing a per-good or per-job array densely would**, and the goldens grep is the proof. The modded test trade moves
  23 → 24 and the modded building 46 → 48 (`ModdedJobTests`, `ModdedBuildingTests`, `FifthBatchTradeTests` — D836's trap:
  grep `"id": 23` and `"id": 46` first).

## 8. For the art lane (D774) — a request, not drawn here

**Stand-ins until then — ⚙️ as built, plainer than first written:** a fruit tree's ground is a flat colour on the map, a
tended green (`#6f9a46`) standing and russet (`#a8743a`) in fruit (`VillageMap.ColourOf`) — no tree is drawn, no age shown;
the tile's sentence says what stands there and when it bears. The orchard a fruit-tree green glyph, the apiary its
beekeeper's colour (`BuildingGlyph`); both under a thatched roof (`VillageMap.Roofs`). The beekeeper a figure in a pale smock
and chaperon (`#d8cfae`, `PersonPainter`); the trade's colour honey amber `#c8901e` (`TradeGlyph`). The seven goods' colours
(`GoodsPalette`); a drink carried as ale's cask. The bees' reach while an apiary is placed: the well's ring of dots in honey's
colour. On the probe's `ArtAwaited`: the orchard's and the apiary's icons (and owed versions), the beekeeper's trade, the
seven goods.

| Piece | What it needs |
|---|---|
| The fruit trees | apple, pear and cherry: young, growing, bearing (blossom in spring), in fruit, bare in winter — three trees, five stages |
| The orchard | a small packing shed, its worn and ruined stages |
| The apiary | straw skeps on a bench; worn and ruined |
| The beekeeper | a figure, a veiled hat; *tending the hives* at the skeps; *picking* is the farmer's own pose at a tree |
| The goods | apples, pears, cherries, honey, cider, perry, mead — icons, and a look carried |
| Build card and Lore faces | the orchard, the apiary |

## 9. Edge cases

- **A farm set to a fruit, an orchard to a grain** — refused with the sentence; an older save cannot hold either.
- **An orchard's fruit changed** — takes effect on ground not yet planted; standing trees bear what they are (the tile carries
  its crop id, barley's rule). The card says so: *"New trees will be pears — the 12 apple trees stand."* ⚙️ *Built as the
  rule; the card's sentence is not* — its tree lines count each fruit apart (*"12 apple trees planted in Year 26 — …"*), so
  the standing apples are on the card, but nothing says the new ones will be pears.
- **Ground unpainted under a tree** — the tree is grubbed up (grass), said once a stroke: *"3 apple trees grubbed up at
  Orchard 1 — planted in Year 26."* ⚠️ A twenty-year loss by one stroke: the brush's tooltip says so before it is done.
- **The orchard pulled down or burnt** — its trees stand on its ground as a farm's field does (the ground is the
  workplace's; a ruin's ground keeps its trees, and they bear unpicked until an orchard works them again). *(Read against the
  code at build: if a pulled-down farm's ground goes back to grass, the orchard's trees go with it and the confirmation says
  so.)*
  ⚙️ **Read at build:** a pulled-down farm's field goes back to grass (D350, `Demolish` → `AfterTakingGround`), so **an
  orchard pulled down grubs up every tree with it** — and pulling down is one click with no confirmation, for any building.
  ⏸️ **Not built: a word before it, or after.** Open for Joe (HANDOFF): a twenty-year loss deserves the brush's sentence at
  least. ⚙️ **Built at D1240 (`pull-down-word.md`), on `slice/fields-garden`:** at Joe's *"needs a warning - so do fields"*, Demolish
  on an orchard with trees (or a farm with a crop or furrows) asks first, in the bridge's box, saying what is lost; the brush
  is unchanged (his call 3). The brush itself says it once a stroke (`VillageMap.PaintAround`: *"3 apple trees grubbed up at Orchard 1 — planted
  in Year 4."*); the tooltip warning before the stroke is not built either.
- **No farmer for an autumn** — the fruit falls at winter; the trees stand.
- **A dry year** — the orchards bear whole; the dry year's moment and the farm's line name fields only.
- **Blight** — strikes ripe field tiles of one crop; never a tree.
- **The apiary without a keeper** — no honey, no bees' reach, said on its card.
- **The tavern with cider and no ale** — open; pours cider.
- **An older save** — no planting years, no `brews`; learned at once if its forage is past 25,000 (no moment).

## 10. Testing (TDD; every guard red-checked, its reds counted — D326)

`OrchardTests` (new), the fixture village posed:

1. **Learning** — the orchard and the apiary refused before 25,000 forage with the sentence, allowed at it; the moment said once,
   naming the forager; Lore's progress *n of 25,000*.
2. **Planting** — a farmer of an orchard plants painted ground in spring: `Orchard`, the fruit's id, this year; not in summer;
   never twice; the orchard asks no hands once planted and not bearing.
3. **Bearing** — at Fall a tree younger than `bears_after_years` does not fruit; one that old does; the first-fruit moment once.
4. **Picking** — a `Fruiting` tile picked gives `fruit_yield_per_tile` (× tool, vigour, quarters), back to `Orchard`; no rotation
   bonus; stops at the fruit's stock limit; unpicked at Winter → `Orchard`, one line, the tree kept.
5. **Untouched** — a dry year withers ripe field tiles and no tree; blight the same; the winter rot takes no tree.
6. **Grows** — a farm refuses a fruit, an orchard refuses a grain, each with its sentence.
7. **Grubbing up** — unpainting a planted tile returns it to grass and says so.
8. **Saves and hash** — planting years round-trip; a save without them reads none; a village with no orchard hashes as before.

`ApiaryTests` (new): one beekeeper a standing apiary; honey in spring and summer only, to the store, carried to a granary, under
honey's limit; the bees' reach — a field tile within 12 of an open apiary reaps 15 % more, one beyond does not, one with no
keeper does not; the farm's card line counts the tiles; the build card's rule.

`DrinkTests` (new): *Brews* refused for a non-drink and for a drink whose fruit is unknown; a brewery on cider turns apples to
cider; the brewer stands down at cider's limit; the tavern opens on cider alone, an evening drinks the drink it holds most of,
the keeper fetches cider; a brewery on ale hashes as before.

Plus `ShippedRowsTests` (the rows in both places), `SaveLoadTests` (new saved fields), the modded tests' ids, and the four checks.

⚙️ **As built (D1236):** `OrchardTests` 17, `ApiaryTests` 6, `DrinkTests` 6, and in `ToolKindsTests`' shape the brewer's
limit (`DrinkTests.ABrewerIsStoodDownByTheLimitOfWhatTheBreweryBrews`). **Red-checks — 21 guards in 27 mutation runs, every guard red at
the end, the reds counted (D326); four scored zero first and are written down:**

| Guard broken | Reds |
|---|---|
| learned at the number (`<` → `<=`) | 2 |
| an orchard refuses a grain | 1 |
| a farm refuses a fruit | 1 |
| a tree crop unknown until the orchard | 4 |
| unpicked fruit falls at winter | 1 |
| the dry year's card line skips an orchard | **0**, then 1 — the test posed only a planted orchard, which holds no field tile; an orchard's painted ground is ploughed to field until planted, so the test now poses that |
| blight's card line skips an orchard | **0**, then 1 — the test never foretold a blight, whose line is read off the card and not the ground; now it does |
| the latch in the hash | 1 |
| the planting years in the hash | 1 |
| the seven limits held back at the founding | 2 |
| `Brews` in the hash | 1 |
| a brew needs its fruit known | 1 |
| the tavern open on any drink | 1 |
| the bees' distance | 1 |
| the bees need a keeper | 1 |
| honey in spring and summer only | 1 |
| the bees at the reaping | **0**, then 1 — nothing reaped within a kept apiary's reach; `ATreePickedWithinTheBeesReachBearsTheirShareMore` added |
| the brewer stood down by its brewery's drink | — then 1 — the first mutation left the method unused and failed the build (IDE0051), so it never ran; rewritten inside the method, with `ABrewerIsStoodDownByTheLimitOfWhatTheBreweryBrews` added |
| the brewer's good is its brewery's drink (`GoodTheTradeMakes`) | 1 |
| the tile's bees line on a crop only | 1 |
| the tile's bees line needs the reach | **0**, then 1 — the test asked only about a reached tile; it now asks a field before the apiary |
| ⚙️ D1237: an orchard's ground never tilled (`Plough` asks) | 1 |
| ⚙️ D1237: the learning moment names the apiary and its worth | 1 |
| ⚙️ D1237, re-run: the dry year's card line skips an orchard | **0 — kept, and written down.** With the ground left grass, an unplanted orchard holds no field tile for the line to count, so the guard has nothing left to catch on any ground the game makes; it stays as a second door |

## 11. Build order — a part a commit

⚙️ **Built as one commit, not three** (D1236): the three parts share their files — `SimConfig`, the data file, `Good.cs`,
`LabourQuota`, the brewery's batch and every modded test's ids — so a part a commit would have meant committing the drinks'
rows half-wired. The order below is the order they were built in.

1. This spec; the claim (`924ff668`). **⏸️ Joe's six calls, said back before building.**
2. **Part 1, the orchard** — the rows (building, crops, goods, node, keys) in C# and the file; the terrain values and planting
   years; plant, bear, pick, winter; the farmer's seats; the card, the tile's sentence, the moment; stand-ins; `OrchardTests`.
3. **Part 2, the drinks** — `drink`, `brewed_from`, `Brews`; the tavern pours any drink; `DrinkTests`.
4. **Part 3, the bees** — the apiary, the beekeeper, honey, mead's row, the bees' reach and its sentences; `ApiaryTests`.
5. The four checks; docs; the art lane's list in HANDOFF.

## 12. Definition of Done

⚙️ **Where it stands (D1236):** 1–5 done but for Joe's look at the stand-ins and his word to merge.

1. This spec current; its status true.
2. The three parts built; `OrchardTests`, `ApiaryTests`, `DrinkTests` and `ShippedRowsTests` red-checked and green.
3. No golden moved (the grep identical), or each move explained and proven by ablation.
4. The four checks green; `check_habits.py` green.
5. DESIGN §4, §6 and §7, HANDOFF, `phase7-content.md`, `crops-and-orchards.md §8` and `tavern.md` say what 7C is and where.

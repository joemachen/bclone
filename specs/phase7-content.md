# Spec: Phase 7's content — every backlogged food, building, trade and good given a home, or cut

> Status: **📝 WRITTEN (D1032, 2026-12-04) on `slice/phase7-content` — docs only, nothing built. ✅ JOE'S FIVE CALLS ALL AS
> RECOMMENDED (D1033, *"All as recommended"*): faith is 7B and eases grief only; the 93 cuts stand; the packs in the order
> 7A → 7H, all seven in v1; the garden's vegetables are forage, peas and beans one row; far goods after v1. Every home in §8
> is his.** ⭐ **Merged into `main` at his word (D1034, *"Merge"*, `bab172aa`), ⬆️ pushed at his word (D1035, *"Push main"*); the branch deleted.**
> *(Read "⏸️ The merge into `main` at his word" until D1034.)* Claimed D1031, which records his three answers to the coordinator (*"go,
> european, faith in"*).
> *(Read "⏸️ FIVE CALLS JOE'S (§9) … Until he answers §9 the homes below are recommendations" until D1033.)*
>
> Neighbours: `systems-complete.md` (the cut line, D789: A systems = Phase 6, B content = Phase 7, C wishlist breadth = after
> v1 — this spec sorts kind B and C row by row), `morale.md` and `tavern.md §6` (contentment and its one comfort, the shape
> faith takes), `health.md` (the five food groups, D935, and the meal rule, §5.7), `food-catalog.md` (§7 refuses a recipe
> tree), `buildings-plan.md`, `tech-tree.md §9` and `TECH-EXAMPLE.md` (the catalogues most rows came from), Joe's tracker
> `bclone-tracker.xlsx` (outside git; read through the coordinator's export, never opened or written here).

---

## 1. Why this exists

Joe, 2026-12-04, to the coordinator: *"there are a lot of buildings, foods, and professions that aren't included in our plan
(the excel workbook) because they are backlogged. Let's work on getting those into our plan in a way that makes sense for each
individual case. we can also cut the buildings/professions/food/etc that don't jive with the direction our game is going."*

Then, to the coordinator's proposal: *"go, european, faith in (it should be a 'content' factor, not a separate thing/pill for
each villager."* — so (D1031):

1. **Go** — a docs-only systems slice writes the sort in the repo, each row a home and a reason, his calls with
   recommendations; the coordinator mirrors it into his workbook afterwards.
2. **The setting is European** — medieval-ish and temperate. New World crops are cut; Joe's game list loses what does not
   live in a temperate European valley.
3. **Faith is in, as a contentment factor** (§2.8, *contentment* is the player's word, D797) — **not a separate need, and
   not a pill or meter on each villager.** Where it lands and what it does are §5 and call 1.

It also answers his idea 6 (D935, DESIGN §4): *"list out all foods and meals and roadmap that"* — §8's food table is that list.

## 2. How the rows were sorted

**The input** is the coordinator's export of every tracker row not ✅ In game, read from the workbook on 2026-12-04
(`D:\Projects\brushes\phase7\tracker-backlog.md`). ⚠️ **It holds 253 rows, not 261** — the tabs' own counts (60 + 45 + 22 +
36 + 15 + 52 + 4 + 19) sum to 253 and so do the table lines; the 261 in the brief was a miscount. ⚠️ **The workbook was last
synced at D1006**, so every row was read against the code on `main` at `91a72f81` and against §7, not against the workbook's
status: many of its *"💭 Idea"* rows are built under other names.

**Every row gets exactly one home:**

| Home | Means |
|---|---|
| ✅ **In** | already in the game — the row names what it is there |
| **W10–W13** | Phase 6's remaining workplan (`systems-complete.md §5.1`) |
| **7A–7H** | a Phase 7 pack (§4) |
| **After v1** | breadth for after the release, or the modders' (the rows are data after 7A, so a modder can add one) |
| ⛔ **Cut** | does not fit the game; the reason says why |
| **Phase 8** | the shell and release (D789) |

**⭐ The bar a pack has to clear — §0.1's lens, applied to content.** A pack earns its place by giving the player **something
new to plan around or a reason to care** — a pressure and its answer, a choice whose cost is visible on the map — not by
adding a row. *Another name for the same yield* is a spreadsheet (§1.4), and a good nobody uses is a row the player has to read
past. So each pack in §4 says its **job** first, and a row that has no job in any pack is cut or waits for after v1.

**Three rulings already in §7 did most of the cutting** — they are quoted at each row rather than re-argued:

- **Nothing rots (D37, D208).** Spoilage was cut twice (*"it's not fun"*); *"preservation and decay are not the same
  mechanic."* So **keeping food for winter has no job**: a root cellar, an icehouse, barrels, pickles or salting would keep
  what already keeps. Smoking and cheese stay only where they make **more food from the same catch or milk**, as bread does.
- **Soil is gone (D470, D656).** Manuring, fallowing, composting and drainage answered soil depletion, which was dropped.
- **No combat (§1.3)** — the forge's *"weapons"* is closed as a cut.

## 3. What the village has today (read off the code at `91a72f81`)

| | Count | Notes |
|---|---|---|
| Buildings | **41** rows of 42 ids | id 14, the longhouse, retired (D571) |
| Trades | **22**, plus laborers | the herbalist (21) is the newest |
| Goods | **20** | ale, herbs and the remedy since the review (D788) |
| Techniques | **12** | four originals, W5's seven and tempering, *the old remedies* (W6) |
| Tech-map nodes | **21** | the mason's yard fogged for ever (`TechCondition.NotYet`) — 7H opens it |
| Food groups | **5** | grain, meat, poultry, fish, forage (D935); ⚠️ **nothing is poultry yet** |
| Crops · animals | **2 · 1** | wheat, barley · cattle |
| Comforts | **1** | an evening at the tavern eases one held cause (`tavern.md §6`, D834 1A) |

## 4. Phase 7 — the packs, each with its job

Phase 7 is already two steps (D789): **the rows move into the data file, then the content.** The content is proposed as seven
packs after that first step, each its own `slice/`, spec first, his calls before code, played before merge — Phase 6's way.
The sizes use `systems-complete.md §5.1`'s clock (**M** one to three days, **L** about a week).

### 7A — The rows into the data file (the enabler; decided, D789)

**Job:** none for the player — it is what makes every pack after it a row and its art instead of a hand-written chain. Goods,
trades, buildings, skills, techniques, nodes, crops, animals and the ~60 code-only numbers move from `SimConfig` defaults into
`data/sim.config.json`; W1's batch row already gives every input→output trade one shape. **L.** Carries the tracker's
*"Mods as data rows"*.

### 7B — Faith: the chapel and the priest (call 1)

**Job:** a death in the family is the commonest thing that unsettles a household (D797's causes), and today only the tavern
eases anything. A chapel gives grief its own answer. The whole proposal is §5. **M.**
✅ **Built, merged into `main` and pushed (D1231–D1234, `specs/faith-chapel.md`)** — the chapel, the priest, the service and its
comfort (grief only), learned at the fifth burial; the church at eighty ever alive, placed fresh or a chapel rebuilt as one.
⭐ **Changed at Joe's word (D1232):** the service eases any one worry, the tavern's shape — §5's *"why grief only"* and call 1's
(a) are his overruled; the chapel learned with the large cemetery when a small cemetery's worth are buried (20), the church at
40 burials; the medium cemetery retired (`faith-chapel.md §0`).

### 7C — Orchards and bees

**Job: the longest decision in the game — planting trees your grandchildren pick.** An orchard is painted and planted, bears
nothing for about a generation, then fruit every autumn: §0's core loop as a planting choice, not a reason to defer the row.
**It is food a dry year cannot touch** — drought withers the fields only (D1010 call 1) — so it is a third answer to drought
beside the well and barley. Fruit is the **forage** group grown at home rather than gathered. Apples and pears go to the
brewery as **cider and perry** (W1's batch row), a second and third drink for the tavern; **bees** in an apiary give honey and
**mead**, and an orchard or field within their reach bears more — **said on both cards with the number**, never an unseen
multiplier (§1.1). **Rows:** orchard, apples, pears, cherries, cider, perry, apiary, beekeeper, bees, honey, mead, the
*orchards* technique. **M–L.**
✅ **Built, merged into `main` and pushed (D1235–D1239, `specs/orchards-bees.md`)**, Joe's six calls *"All as recommended"*.
As built: *bees* is the apiary's reach, not a good or a row; *the orchards technique* is the orchard's learning (a forager's find
at 20,000 — 25,000 since D1382 — a latch, one Lore node with the apiary), not a technique row — so no great library shelves it.

### 7D — The fields and the kitchen garden

> ⭐ **Built (D1241–D1243) and merged into `main` (`e9267b24`, D1244), not pushed: `specs/fields-garden.md` is the spec now.** Joe's calls there,
> all as recommended: rye learned at the first dry year's warning and eaten as grain; a garden for cottages and manors, worked by
> someone with no seat, its lift to a store, five vegetables one a year at 12 a bed (peas and beans one row, *beans*, as §9 call 4 had it);
> **turnips not fodder** in 7D (the farmyard, 7F). *(Two beds of 24 a home since D1386.)* The text below is the plan as it stood.

**Job:** two answers to pressures the village already has. **Rye** is the hardy grain — it withers at half the rate in a dry
year, a second answer to drought for fields far from a well (oats fold into it: nothing oats would do that barley and rye do
not). **The kitchen garden** (D357, out of Phase 6 at D789) is a small plot beside a home its household tends: cabbage,
onions, carrots, turnips, peas and beans, counted in the **forage** group (call 4) — W6's diet answered at home in a valley
whose woods are gone. **Turnips** are also winter fodder for the herd beside hay. The tracker's open *"a building on the lane in
front of a gate"* is *"harmless until the kitchen garden"* — so it is settled in this pack's spec. **M–L.**

### 7E — The wild split

> ⭐ **Built (D1245–D1246) and merged into `main` (`90e8db64`, D1247), not pushed: `specs/wild-split.md` is the spec now.** Every call
> decided under Joe's overnight word, his to overrule: the ground decides the kind (deep wood venison, its edge boar, the riverbank
> wildfowl, the fields rabbit); venison and boar today's hunt with a hide, fowl and rabbit a flat 300; one limit row per family; nuts
> and roots the autumn's; *trapping* worked out at mastery; wildfowl the first poultry; a wild kind known once had. The text below
> is the plan as it stood.

**Job: the woods become a larder with kinds in it, so clearing them visibly costs more than logs** — §2.3's first machinery,
forest exhaustion (D42), with a second cost. Forage told apart (**nuts, roots**, the berries and greens today's forage already
is); game told apart (**venison, boar, rabbit, wildfowl**), each with a *where* — deep wood, wood's edge, field margin, river —
or the pack is four names for one yield and fails §2's bar. **Wildfowl is the poultry group's first source** (W6 left it empty,
D935). *Trapping* (rabbits by the fields) is a hunter's technique. Elk and moose fold into venison, pheasant and grouse into
wildfowl: the kind is the good, the species is the art's. **M.**

### 7F — The farmyard (after W10)

> ✅ **Built (D1248–D1249) and merged into `main` (D1250), not pushed: `specs/farmyard.md` is the spec now.** Every call decided under Joe's overnight word,
> his to overrule: no new buildings — the barn keeps pigs, hens and goats as rows on W10's shape; pigs on the wooded tiles alone
> (pannage), farrowing fast and killed but a quarter in autumn, for pork; hens a tile a head, laying every second spring and summer
> day while a herdsman gathers, thinned by half in autumn, for chicken and eggs; goats the one kind whose pasture may be painted on
> steep ground, for meat (milk is 7G's); *selective breeding* the herdsman's second technique, births a quarter sooner; turnips
> stay a garden food, not fodder. The text below is the plan as it stood.

**Job: winter becomes *"a herding and slaughtering season"*** (D44, Joe's), and the herd stops being one species. **W10's
sheep make the barn and pasture a second species first**, so this pack is rows on that shape. **Pigs** fatten in the autumn
woods (pannage — another reason to keep a wood standing) and are killed before winter; **hens** in a coop beside the homes give
eggs and chicken, the poultry group at home; **goats** graze the steep ground cattle will not (the heights are real, D735–D742)
and give milk and meat. *Selective breeding* is the herdsman's second technique beside *good hay*. **L.**

### 7G — The kitchen

> ⭐ **Built (D1253) and merged into `main` (D1254), not pushed: `specs/kitchen.md` is the spec now.** Every call decided under
> Joe's overnight word, his to overrule: cattle and goats give milk while a creamery stands (not food); the creamery's dairy hand
> makes **cheese** (worth 2, the meat group) — butter folded into it; the smokehouse's smoker turns fish or a meat picked on its
> card into **smoked fish** or **smoked meat** (worth 2), burning 3 firewood a stint; the **tavern keeper keeps a pot** of real
> food from the stores and a hungry drinker eats a share of every group in it, worth 2 a unit — no `hot meal` good; *a better
> mill* and *a better oven* give a fifth more a batch while known. The text below is the plan as it stood.

**Job: every food group gets what bread gave grain — more from the same.** Milk from the cattle the barn already keeps (and
7F's goats) goes to a **creamery** for **cheese and butter**; meat and fish to a **smokehouse**, which burns firewood — a new
pull on the woods. ⚠️ **Never sold as keeping for winter: nothing rots (D37, D208).** The **cook and the hot meal** at the
tavern are Joe's idea 5 (D935, *"part of the upgrade/unlock roadmap"*): one good, no recipes (`food-catalog.md §7`), counting
as every group that went in — **the meal rule (`health.md §5.7`) is built here** if no earlier pack has needed it. The miller
and the baker get their techniques (*better mill*, *better oven* — §2.7's own first example, *"bake enough bread across enough
winters"*). **L.**

### 7H — Building materials

> ✅ **BUILT (D1255, `specs/materials.md`), under Joe's overnight word — eleven calls his to overrule.** As built: six goods
> (planks, cut stone, clay, bricks, roof tiles, slate), four buildings (sawpit, mason's yard, clay pit, kiln), four trades (sawyer,
> mason, clay digger, potter), *a better kiln*; **thatch is no good** — every roof is thatch until it is re-roofed in slate or tile
> (`materials.md §0` call 1); mortar folded in as this section says; the church and the manor priced in the new goods, every other
> building as it was (call 5). The roof answers fire: a building re-roofed in slate or roof tiles never burns.

**Job: what the village can build follows what it has learned to make, and you can see it on the roofs.** **Planks** from a
sawpit, **cut stone** from the **mason's yard** (the node fogged since the review opens at last, D789 call 2), **clay** from a
pit fired to **bricks and roof tiles** in a kiln, **thatch** from the reaping's straw, **slate** from the quarry. The later
buildings are priced in them. ⭐ **And the roof answers fire**: a thatched roof is the one that burns; slate and tile do not —
a second answer beside the well, the way a stone cottage already never burns (D1016 call 10). The view already draws each
building's roof from a fixed material (`VillageMap.Roofs.cs`: thatch, shingle, slate, tile, boards, turf, stone slab), so the
picture exists — this pack makes it a fact. Mortar folds into the mason's yard (a good of its own is a chain with no decision);
the potter gets *better kiln*. ⚠️ **It re-prices buildings, so every golden that builds one moves** — the largest pack. **L+.**

### 4.1 The order — recommended (call 3)

**7A → 7B → 7C → 7D → 7E → 7F → 7G → 7H.**

- **7A first** — decided (D789); nothing after it is a row until it lands.
- **7B next** — his ask, small, and the tavern's shape again (a building, a keeper, a comfort row).
- **7C, 7D, 7E** — the three that answer pressures the village already meets (drought, a one-food diet, a cleared valley);
  the orchard first because its payoff is the slowest, so it is the one a played run most needs time to see.
- **7F after W10** (the second species) and **7G after 7F** — the kitchen processes what the farmyard and the wild give.
- **7H last** — it moves every price and every golden; done once, after the rest has stopped adding buildings.

**Sized honestly:** one L and six M–L packs, about **eight to ten weeks** at Phase 6's pace. ⚠️ Nothing here moves where
Phase 7 starts: D963's proposal (finish W8–W13 → the chronicle → a sound pass → variety → v1 polish) is still his to schedule.

### 4.2 For the art lane (D774)

| Pack | Buildings | Goods and animals | Villager states |
|---|---|---|---|
| 7B | chapel, church | — | *at the service*, the priest |
| 7C | orchard (three trees, bare to bearing), apiary | apples, pears, cherries, cider, perry, honey, mead; bees | *picking*, *tending the hives* |
| 7D | kitchen garden | rye in four stages; cabbage, onions, carrots, turnips, peas and beans | *in the garden* |
| 7E | — | nuts, roots, venison, boar, rabbit, wildfowl; deer, boar, rabbit, fowl | *trapping* |
| 7F | coop, pigsty (on the barn's shape) | pork, eggs, chicken, goat's milk; pigs, hens, goats | *feeding the hens*, *the slaughter* |
| 7G | creamery, smokehouse | cheese, butter, smoked meat, smoked fish, the hot meal | *churning*, *smoking*, *cooking* |
| 7H | sawpit, clay pit, kiln, mason's yard | planks, cut stone, clay, bricks, tiles, thatch, slate | *sawing*, *firing*, *dressing stone* |

## 5. Faith — what it does, and where (call 1)

**Joe's words:** *"faith in (it should be a 'content' factor, not a separate thing/pill for each villager."*

**What contentment is today** (`morale.md`, `tavern.md §6`): each villager holds named **causes** — no roof, a far walk, a cold
winter, the hearth out, a dry jar, **a death in the family**, the dead in the open, the cemetery full — read once a season;
two held and they are *Unsettled*, and an unsettled villager in time leaves. A **comfort** takes one held cause off at the read,
never below nought, and does nothing at all for someone holding none. The tavern is the one comfort: an evening there eases
*any one* held cause.

**⭐ Recommended: a chapel whose service consoles grief — and nothing else.**

- **The chapel** — a building with one **priest**, asked for by the village as the tavern keeper is (`tavern.md`, D834 3B).
  The households within its reach go to a **service** — the tavern's evening, in another building.
- **A comfort row, `ChapelService`, that eases only *a death in the family*** — the cause held four seasons after a death.
  The card says it in one sentence: *"Mara grieves for Tobias; the services at the chapel console her."* A villager with no
  grief gets nothing from it; one who goes to the tavern and the chapel can have grief eased by the chapel and one other cause
  by the tavern — never below nought. **A village with no chapel reads exactly as today.**
- **Learned** when the cemetery has buried its first dead — *"funerals, and the reason the cemetery has a shape"*
  (`buildings-plan.md`, `tech-tree.md §9.10`). Its number (recommended: the fifth burial) is the pack's spec's to measure.
- **The church** is the chapel grown — a second rung learned at a village size, reaching further — the bridge's and the house
  tiers' ladder shape. It does nothing a chapel does not do, only for more homes.

**Why grief only:** *(⛔ overruled by Joe, D1232: *"the chapel should do more than ease grief"* — any one worry; `faith-chapel.md §0`)*

1. **Legible** — a named comfort for a named cause: the player reads exactly why it helped (§1.1).
2. **Not a second tavern** — two comforts that each ease *any* cause begin to be §2.8's failure mode, *"a bar the player maxes
   by building one of everything."* A chapel that eases only grief cannot stack into that.
3. **It is what a village chapel is for** — the dead buried and the living consoled — and it keeps a death in the family, the
   commonest story (§1.4), from becoming a family's reason to leave.

**⛔ What it never is:** a faith meter, a pill, a piety number or a religion on the villager; a buff to work, health or births
(D207's two refusals); a sect, a conversion or a choice between faiths; a named real-world church — the words stay *chapel*,
*priest*, *service* (the art lane may still draw a European chapel).

**Where — recommended: 7B, the first content after the rows move.** It is content on a built system (contentment's comfort
list, the tavern's keeper), which is kind B — Phase 7's by the cut line Joe took (D789), and Phase 6 keeps an end anybody can
see. **The other way:** a W-item now, after W10 — about an M, the tavern's shape; it would come before W13, so the town hall's
tabs list it from the start (they read rows, so a later chapel is listed too).

## 6. After v1 — breadth, or the modders'

Kept, not cut: each fits the game and has a job, but not one v1 needs. Once 7A lands each is a row a modder can add.

| Row(s) | Why after v1 |
|---|---|
| Wine, vineyard & press; the watermill; the **TERRAIN** route | vines on a sunny slope and a mill on running water — the heights and the river make them real; one route, one later slice. Phase 7's drinks are cider, perry and mead |
| The **LUCK, IMPORT, COMBINATION** routes | §2.7 names three routes and all three are built; the extras were moved out of Phase 6 (D789 call 8) |
| Draught animals | the ox cart, out of Phase 6 (D789 call 8); the handcart and the trades' carts do the hauling |
| Ducks, geese | a poultry row each once herds are rows; 7F's hens and 7E's wildfowl carry the group in v1 |
| Paper, ink, paper mill, papermaker, scriptorium, scribe; glass, glassworks, glassblower | `TECH-EXAMPLE` tiers 3–4 (kind C, D789); the library and the great library carry learning in v1 |
| Spices, citrus, silk, cotton, salt, luxury trade goods | goods the valley cannot make **and has no use for** — a neighbour's row (`trade.md`, neighbours are data) when a use exists (call 5) |
| Staggered house siting (path option C); the paths' wear ceiling 130 | parked by Joe (D581; D416, D448) — raised only if play asks |

## 7. ⛔ The cuts, each with its reason (call 2)

| Group | Rows | Why |
|---|---|---|
| **The industrial tier** | blast furnace, boiler house, heated irrigation pipes, heated pipes, pipes, steel (good and technique), coal, coal mine, deep mine, deep mining, greenhouse (building and technique), underground irrigation | out of a medieval-ish valley (Joe, D1031); the well already waters fields (D1010) |
| **Out of the setting** | corn, squash, potatoes, tomatoes, peppers | New World crops (D1031) |
| | yaks, alpacas, silkworms (animal and technique), bison, caribou, ibex | not animals of a temperate European valley |
| **Keeping, where nothing rots** (D37, D208) | root cellar (building, technique, storage, cellarhand), icehouse, drying, salting, pickles, jam, hardtack, cooperage, cooper, barrels, hoops, barrel-making | food keeps already; a keeper of what keeps is a building with no decision |
| **Soil, which is gone** (D470, D656) | manuring, fallowing, composting, compost pit, drainage | answered soil depletion, which was dropped |
| **A step between that changes nothing** | butcher (building and trade), tannery, tanner, smelter, smelting, iron ingots, iron parts, charcoal, charcoal burner (building, trade, technique), mortar (good), lime burning | the hunter and herdsman already dress their own kill (D590–D608, D1004); the smithy takes ore to tools (D444–D451); mortar folds into the mason's yard (7H) |
| **Goods with no use** | soap, soapery & candles, soapmaker, candles, tallow, lamp oil, oil renderer, renderer, oil rendering, rope, bone, feathers, fur, beaver, fox, fine fabrics | nothing in the game needs them — soap would be a hygiene need with no story, candles light nothing, fur and finery have no wearer beside the leather and wool coats |
| **A building with no job** | tool warehouse, stone granaries, stone barn, pigeon aviary, pigeons, administrator | tools keep in the warehouse; fire takes buildings that keep a hearth, not stores (D1016); the barn is built (D586–D608); the village writes to kin already (D863–D870); a manager trade is the slotting §2.2 deletes |
| **One tool, not one per trade** | better trade tools | stone → iron is the ladder for every trade (D446); a tool per trade is a spreadsheet |
| **Superseded** | informal child apprenticeship (6–11) | the school holds those years, 5–12 (D767); `ApprenticeshipTests` stays skipped (D276) |
| | midwifery | births never kill in this game, so a midwife answers a danger that would have to be invented; the tacit-knowledge idea lives in *reading the water* (D925) |
| **Open decisions closed** | the forge making *"weapons"* | no combat (§1.3); the smithy makes tools |
| | crop growth of 20–40 days | one harvest a year: drought, blight and *standing into winter* all hang on the one autumn ripening (D1010, D1016, D926) |

**Already ⛔ in the tracker, and staying cut:** beef (D590–D608), the longhouse (D571), the builder's hammer (D672), soil
depletion (D656), the 3D front end (D725). **The cartwright** is ⛔ there too, and is ✅ here: the trade is in the game as the
carpenter (D678), so it is in, not cut.

## 8. Every row's home

In the export's order. ✅ names what it is in the game; ⛔ is §7; *After v1* is §6.

### 8.1 Food (60)

| Row | Home | Why |
|---|---|---|
| Nuts | 7E | a forage kind told apart |
| Roots | 7E | a forage kind told apart |
| Venison | 7E | the deer's meat, told apart at the lodge |
| Boar | 7E | European woodland game |
| Rabbit | 7E | small game by the fields, *trapping* |
| Wildfowl | 7E | the poultry group's first source (D935) |
| Elk | 7E, as venison | the same deer good; the species is the art's |
| Moose | 7E, as venison | Europe's elk |
| Caribou | ⛔ | not a temperate European animal |
| Bison | ⛔ | not a temperate European animal |
| Ibex | ⛔ | alpine; the valley has no crags |
| Beaver | ⛔ | hunted for fur, which has no use |
| Fox | ⛔ | not food; fur only |
| Pheasant | 7E, as wildfowl | one fowl good |
| Grouse | 7E, as wildfowl | one fowl good |
| Oats / rye | 7D, as rye | rye withers at half in a dry year; oats have no job barley and rye lack |
| Corn | ⛔ | New World |
| Squash | ⛔ | New World |
| Potatoes | ⛔ | New World |
| Turnips | 7D | garden and field root; winter fodder beside hay |
| Carrots | 7D | the kitchen garden |
| Onions | 7D | the kitchen garden |
| Cabbage | 7D | the kitchen garden |
| Peas | 7D | the kitchen garden (one row with beans? call 4) |
| Beans | 7D | the kitchen garden (call 4) |
| Cherries | 7C | the orchard |
| Apples | 7C | the orchard; cider |
| Pears | 7C | the orchard; perry |
| Beef | ⛔ (already) | cattle give meat (D590–D608) |
| Pork | 7F | pigs fattened in the autumn woods |
| Mutton | W10 | sheep culled as cattle are — W10's spec says whether |
| Chicken | 7F | hens: the poultry group at home |
| Eggs | 7F | hens |
| Milk | 7G | from the cattle the barn keeps; 7F's goats add more |
| Honey | 7C | the apiary |
| Ducks | After v1 | a poultry row once herds are rows |
| Geese | After v1 | a poultry row once herds are rows |
| Goats | 7F | milk and meat on steep ground |
| Yaks | ⛔ | Himalayan |
| Alpacas | ⛔ | Andean |
| Bees | 7C | the apiary |
| Silkworms | ⛔ | no climate for them and no use for silk |
| Cheese | 7G | the creamery |
| Butter | 7G | the creamery |
| Smoked / cured meat | 7G | the smokehouse — more from the same kill, not keeping |
| Smoked / cured fish | 7G | the smokehouse |
| Pickles | ⛔ | keeping where nothing rots (D208); a recipe (`food-catalog.md §7`) |
| Jam | ⛔ | keeping where nothing rots; fruit is eaten as fruit |
| Hardtack | ⛔ | travel food, and nobody travels |
| Root-cellar storage | ⛔ | storage without rot is a granary (D208) |
| Cider | 7C | apples at the brewery, a drink for the tavern |
| Perry | 7C | pears at the brewery |
| Wine | After v1 | vines on a sunny slope, with the TERRAIN route |
| Mead | 7C | honey at the brewery |
| Citrus | After v1 | a far neighbour's good with no use at home (call 5) |
| Tomatoes | ⛔ | New World, and a greenhouse |
| Peppers | ⛔ | New World |
| Winter grain | ✅ *standing into winter* | Joe's crop that stands into winter (D926); the greenhouse is ⛔ |
| Spices | After v1 | a far neighbour's good with no use at home (call 5) |
| Tavern meal | 7G | the cook and the hot meal (Joe's idea 5, D935) |

### 8.2 Buildings (45)

| Row | Home | Why |
|---|---|---|
| Longhouse | ⛔ (already) | removed after the nomads' play (D571) |
| Butcher | ⛔ | the herdsman culls, the hunter dresses its own kill (D590–D608) |
| Orchard | 7C | the generation's planting |
| Root cellar | ⛔ | nothing rots (D208) |
| Smokehouse | 7G | meat's and fish's bread |
| Sawpit | 7H | planks |
| Charcoal burner | ⛔ | fed only a smelter |
| Tannery | ⛔ | the hide is the leather (D1004) |
| Weaver | W10 | W10's spec decides; recommended: the tailor works wool as it works leather |
| Clay pit | 7H | clay |
| Kiln | 7H | bricks and roof tiles |
| Mason's yard | 7H | cut stone; the fogged node opens (D789 call 2) |
| Chapel | 7B | faith (call 1) |
| Creamery | 7G | cheese and butter |
| Smelter | ⛔ | the smithy takes ore to tools (D444–D451) |
| Tool warehouse | ⛔ | tools keep in the warehouse |
| Scriptorium | After v1 | kind C; the library carries learning |
| Church | 7B | the chapel grown |
| Vineyard & press | After v1 | with wine |
| Apiary | 7C | bees |
| Physician's house | ✅ the infirmary | W6 (D996) |
| Crop rotation | ✅ a technique | id 2, and blight's half (D1016 call 5) |
| Coal mine | ⛔ | industrial |
| Stone roads | ✅ paving | W9 (D1027) |
| Stone granaries | ⛔ | stores do not burn; no job |
| Selective breeding | 7F | the herdsman's second technique |
| Better oven | 7G | the baker's technique (§2.7's example) |
| Better kiln | 7H | the potter's technique |
| Better mill | 7G | the miller's technique |
| Stone barn | ⛔ | the barn is built; a stone tier answers nothing |
| Compost pit | ⛔ | soil is gone (D656) |
| Cartwright | ✅ the workshop | the carpenter is the cartwright (D678) |
| Glassworks | After v1 | kind C |
| Paper mill | After v1 | kind C |
| Soapery & candles | ⛔ | no use |
| Cooperage | ⛔ | barrels keep what keeps |
| Oil renderer | ⛔ | no use |
| Pigeon aviary | ⛔ | the village writes to kin already (D863–D870) |
| Apothecary | ✅ the herbalist's hut | W6 (D967), the remedy |
| Inn | ✅ the tavern | W3 (D849) |
| Deep mine | ⛔ | industrial |
| Blast furnace | ⛔ | industrial |
| Greenhouse | ⛔ | industrial; its crops are cut |
| Boiler house | ⛔ | industrial |
| Heated irrigation pipes | ⛔ | industrial |

### 8.3 Professions (22)

| Row | Home | Why |
|---|---|---|
| Weaver | W10 | recommended folded into the tailor (W10's spec) |
| Tanner | ⛔ | with the tannery |
| Butcher | ⛔ | with the butcher |
| Dairy hand | 7G | the creamery |
| Smoker / salter | 7G, as the smoker | salting is ⛔ |
| Cellarhand | ⛔ | with the root cellar |
| Sawyer | 7H | the sawpit |
| Charcoal burner | ⛔ | with the smelter |
| Potter / brick burner | 7H | the kiln |
| Mason | 7H | the mason's yard |
| Cartwright | ✅ the carpenter | D678 |
| Cooper | ⛔ | with the cooperage |
| Glassblower | After v1 | kind C |
| Papermaker | After v1 | kind C |
| Scribe | After v1 | kind C |
| Soapmaker | ⛔ | no use |
| Renderer | ⛔ | no use |
| Physician | ✅ the herbalist | W6 — the herbs, the tending, the infirmary's beds (D967, D996) |
| Priest | 7B | the chapel |
| Innkeeper | ✅ the tavern keeper | W3 (D834) |
| Beekeeper | 7C | the apiary |
| Administrator | ⛔ | a manager trade is the slotting §2.2 deletes; policy is the player's |

### 8.4 Resources (36)

| Row | Home | Why |
|---|---|---|
| Planks | 7H | the sawpit |
| Cut stone | 7H | the mason's yard |
| Clay | 7H | the clay pit |
| Bricks | 7H | the kiln, with roof tiles |
| Mortar | ⛔ | folded into the mason's yard |
| Iron ingots | ⛔ | the smithy works the ore |
| Steel | ⛔ | industrial |
| Glass | After v1 | kind C |
| Rope | ⛔ | no use |
| Thatch | 7H | the reaping's straw; the roof that burns |
| Slate | 7H | the quarry; the roof that never burns |
| Iron parts | ⛔ | no use |
| Pipes | ⛔ | industrial |
| Hoops | ⛔ | with the cooperage |
| Charcoal | ⛔ | with the smelter |
| Coal | ⛔ | industrial |
| Lamp oil | ⛔ | no use |
| Builder's hammer | ⛔ (already) | D672 |
| Better trade tools | ⛔ | one tool for every trade, stone → iron (D446) |
| Wool | W10 | the wool coat |
| Cloth | W10 | recommended none — the wool coat from wool (W10's spec) |
| Hides | ✅ leather | the hunter's and the herd's hide (D1004) |
| Tallow | ⛔ | no use |
| Bone | ⛔ | no use |
| Feathers | ⛔ | no use |
| Fur | ⛔ | the leather and wool coats keep the winter out |
| Silk | After v1 | a far neighbour's good (call 5) |
| Cotton | After v1 | a far neighbour's good (call 5) |
| Silage | ✅ hay | winter feed is the one keeping that has a job (D208) |
| Soap | ⛔ | a hygiene need with no story |
| Candles | ⛔ | light nothing the game has |
| Paper | After v1 | kind C |
| Ink | After v1 | kind C |
| Barrels | ⛔ | keep what keeps |
| Salt | After v1 | a neighbour's good; the smokehouse smokes, it does not salt (call 5) |
| Luxury trade goods | After v1 | a far neighbour's good (call 5) |

### 8.5 Systems (15)

| Row | Home | Why |
|---|---|---|
| Tavern meal bonus | 7G | the cook's hot meal |
| Unlock routes (7 planned) | ✅ three; five after v1 | people, doing and scale are built; luck, import, combination, crisis, terrain wait (D789) |
| Full settings screen | Phase 8 | D789 call 8 |
| Ironman mode | Phase 8 | D789 call 8 |
| Soil depletion | ⛔ (already) | D656 |
| Drought | ✅ | W8 (D1012) |
| Fire & blight | ✅ | W8 (D1018, D1023) |
| Informal child apprenticeship | ⛔ | the school holds ages 5–12 (D767) |
| Town hall tabs | W13 | D789 |
| Knowledge screen | W13 | with the tabs |
| 3D front end | ⛔ (already) | D725 |
| Mods as data rows | 7A | D789 |
| Audio, HUD & winter shaders | Phase 8 | the HUD is ✅ in (D873–D885); the sound itself is D963's unscheduled pass |
| Release pipeline | Phase 8 | `METHODOLOGY.md §5–6` |
| Staggered house siting (option C) | After v1 | parked (D581) |

### 8.6 Techniques (52)

| Row | Home | Why |
|---|---|---|
| Sowing | ✅ farming | the farmhouse and its fields (D348) |
| Manuring | ⛔ | soil is gone |
| Fallowing | ⛔ | soil is gone |
| Drainage | ⛔ | no wet ground in the sim |
| Composting | ⛔ | soil is gone |
| Underground irrigation | ⛔ | industrial; the well waters fields (D1010) |
| Greenhouse | ⛔ | industrial |
| Heated pipes | ⛔ | industrial |
| Charcoal burning | ⛔ | with the smelter |
| Orchards | 7C | the orchard learned |
| Sawmilling | 7H | the sawpit learned |
| Barrel-making | ⛔ | with the cooperage |
| Trapping | 7E | rabbits by the fields |
| Penning | ✅ the pasture fence | D590–D608 |
| Husbandry | ✅ the herdsman, *good hay* | D608, W5 |
| Dairying | 7G | the creamery learned |
| Draught animals | After v1 | the ox cart (D789) |
| Butchery | ✅ the herdsman's cull | D590–D608 |
| Pigeons | ⛔ | no job |
| Silkworms | ⛔ | out of the setting |
| Kilns & pottery | 7H | the kiln learned |
| Lime burning | ⛔ | folded into the mason's yard |
| Smelting | ⛔ | the smithy works the ore |
| Steel | ⛔ | industrial |
| Deep mining | ⛔ | industrial |
| Glass | After v1 | kind C |
| Soap | ⛔ | no use |
| Oil rendering | ⛔ | no use |
| Drying | ⛔ | nothing rots |
| Salting | ⛔ | nothing rots |
| Smoking | 7G | the smokehouse learned (by doing, not the crisis route) |
| Root cellar | ⛔ | nothing rots |
| Icehouse | ⛔ | nothing rots |
| Large warehouse | ✅ the warehouse | |
| Masonry & stone cottage | ✅ the stone cottage | the family tree (D716–D723) |
| Mortar | 7H, in the mason's yard | not a good of its own |
| Watermill | After v1 | the TERRAIN route; the mill works in v1 |
| Paving | ✅ | W9 (D1027) |
| Joinery & insulated manor | ✅ the manor | the family tree (D716–D723) |
| Monumental buildings | ✅ the great library; W12 | D927; the fountain and the Shining Rock |
| Midwifery | ⛔ | births never kill; no danger for it to answer |
| Tally-keeping | ✅ the library's gift | fifteen years of a kept granary (D226) |
| Letters | ✅ literacy | the library (D226) |
| Paper & ink | After v1 | kind C |
| Scriptorium | After v1 | kind C |
| Formal apprenticeship | ✅ the school | D752–D769 |
| Trade contracts | ✅ standing orders | `trade.md` (D594–D608) |
| Leatherworking | ✅ the tailor's shop | the leather coat (D659–D667) |
| Weaving | W10 | the wool coat |
| Fine fabrics | ⛔ | nothing wears finery |
| Faith (chapel) | 7B | call 1 |
| Trade (trading post) | ✅ the trading post | learned with the town hall (D586–D608) |

### 8.7 Unlock routes (4)

| Row | Home | Why |
|---|---|---|
| Luck | After v1 | D789 call 8 |
| Import | After v1 | D789 call 8 |
| Combination | After v1 | D789 call 8 |
| Terrain | After v1 | arrives with the watermill and the vineyard |

### 8.8 Open decisions (19)

| Row | Home | Why |
|---|---|---|
| Forge making *"weapons"* | ⛔ closed | no combat (§1.3) |
| Gold and barter value | ✅ decided | barter, no coin (D586) |
| Crop growth of 20–40 days | ⛔ closed | one harvest a year (§7) |
| Barn arriving before trade | ✅ decided | D587 |
| Staggered house siting | After v1 | parked (D581) |
| Nomad band size and food carried | ✅ shipped | `nomads.md §3`, his to overrule in play |
| A name for ironman mode | Phase 8 | with ironman (D507) |
| Wear ceiling for paths (130) | After v1 | parked (D416, D448) |
| Farms: gate neither sowing nor harvest | ✅ settled | sows regardless, no reap while the row is met, a held crop teaches nothing (D1003–D1004) |
| A building on the lane in front of a gate | ✅ settled | already refused (D448, built D456); 7D's spec found it so (`fields-garden.md §0`, D1241) |
| Water as a need | ✅ | D775–D783 |
| The school's first play | ✅ | D773 |
| Morale as pillar §2.8 | ✅ | D798, D810 |
| Warm clothing: Phase 6 or later | W10 | D789 call 3 |
| The art lane's next piece | ✅ decided | the lane paints each systems piece |
| The market stand's long walk | ✅ decided | D852, D855 |
| The great library's name | W13 | his to name; the collections list it |
| A list of every food and meal, roadmapped | ✅ this spec | §8.1, the meal rule in 7G (D935 idea 6) |
| Your unscheduled ideas | DESIGN §4's list | the cook placed in 7G here; the elder's voice, the terrain editor, the flood and *Kith of Death* unchanged (D913–D914) |

### 8.9 The count

| Home | Rows |
|---|---|
| ✅ In the game, under its own name or another | 40 |
| W10 · W13 | 7 · 3 |
| 7A · 7B · 7C · 7D · 7E · 7F · 7G · 7H | 1 · 4 · 12 · 8 · 11 · 5 · 15 · 17 — **73** |
| After v1 | 31 |
| Phase 8 | 5 |
| ⛔ Cut — 88 new, 5 already cut in the tracker | 93 |
| DESIGN §4's ideas list | 1 |
| **Total** | **253** |

*(Counted off §8's tables by script, not by hand.)*

## 9. ✅ Joe's calls — in plain words, each with a recommendation

> ✅ **All five answered as recommended (D1033, 2026-12-04, *"All as recommended"*).** *(Heading read "⏸️" until D1033.)*

1. **Faith — what the chapel does, and when it comes.** What you would see: a chapel with a priest; people within its reach go
   to a service, and someone grieving a death in the family has that worry taken off — their card says *"the services at the
   chapel console her."* Nobody gets a faith bar or a pill. Later the chapel can be rebuilt as a church that reaches further.
   **Recommended:** (a) it eases **grief only**, not any worry the way the tavern does, so the two never stack into a
   happiness bar; (b) learned once the cemetery has buried its first dead; (c) the church in, as the second rung; (d) **in
   Phase 7, as the first content after the rows move into the data file** (7B). The other way is a W-item now, after the
   wool coat.
2. **The cuts (§7), as a whole.** What you would lose: the industrial tier, New World crops, animals that do not live in a
   European valley, food keeping where nothing rots, soil care with no soil, steps between that change nothing (butcher,
   tannery, smelter, charcoal), goods nobody uses (soap, candles, fur, rope), buildings with no job (tool warehouse, stone
   granaries, pigeons, the administrator), the child apprenticeship the school replaced, midwifery, the forge's weapons and the
   20–40-day crops. **Recommended: cut them all** — pull any back by name and it gets a home.
3. **The packs and their order (§4).** What you would get, in turn: the data file, then faith → orchards and bees → the
   fields and the kitchen garden → the wild split → the farmyard (after the wool coat) → the kitchen (dairy, smokehouse, the
   cook) → building materials. **Recommended: this order, and all seven content packs in v1**, about eight to ten weeks;
   everything in §6 after v1.
4. **The kitchen garden's vegetables.** What you would see: cabbage, onions, carrots, turnips, and peas and beans grown in a
   plot by the house, counted as **forage** in the diet (the group for what grows green), with rye a field crop. **Recommended:
   all of them, peas and beans as one row (*beans*), counted as forage** — not a sixth food group, which would make every
   diet's sums new.
5. **Goods from far away** — spices, citrus, silk, cotton, salt, luxury goods. What you would see if they came: a caravan
   selling things the village can neither make nor use. **Recommended: after v1, not with the caravan (W11)** — W11 trades
   what the village already makes and wants; one of these comes in only when something in the village uses it. *(The
   coordinator's sketch put them with W11; this recommends against it.)*

**Not a call, a note:** W10's spec decides whether wool goes straight to the tailor (as leather does) or through a weaver;
this spec recommends the tailor.

## 10. When he answers

- His answers go into §7 as one entry, every cut confirmed with it; this spec's status line, DESIGN §4's Phases 7–8 block,
  §6 and `systems-complete.md §5.2` say what he took.
- The coordinator mirrors the result into his workbook (`bclone-tracker.xlsx`, never touched from the repo).
- Each pack is then its own `slice/`, spec first, in the order he takes — nothing here is built by this slice.
- ⚠️ **This spec is read against the code at `91a72f81`.** A pack's own spec re-reads its rows against the code it is cut from
  before a line is written (D159).

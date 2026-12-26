# Spec: 7G — The kitchen: milk and the creamery, the smokehouse, the cook's hot meal, a better mill and a better oven

> Status: **✅ BUILT on `slice/kitchen` (D1253) and merged into `main` locally (D1254), pushed — every call decided under Joe's
> overnight word (§0), his to overrule in the morning.** What is left open is at §11's foot. Started by the coordinator after 7F's pig stall merged (D1252), under Joe's words as he went to bed
> (typed in the coordinator's session, 2026-12-15, relayed): *"im going to bed now, but i want you to power through the rest of the
> content packs with your best judgment. give me a clear write up when you're done and ill review in the morning and we can pick up
> again."* — and, after a status report, *"Yes, keep going"*.
>
> Neighbours: `phase7-content.md` §4 (7G's job), §4.2 (the art: creamery, smokehouse; cheese, butter, smoked meat, smoked fish, the
> hot meal; *churning*, *smoking*, *cooking*), §8 (every 7G row); `batch-trade.md` (W1: a batch trade is a row); `food-chain.md`
> (D522: the mill and the oven, bread worth 2, the oven's firing); `farmyard.md` (7F: laying, known once had, the first's limit);
> `tavern.md` (W3: the keeper, the evening, the drink); `health.md` §5 (the five groups, the plate, §5.7's meal rule — built at
> D1185); `food-catalog.md` §7 (meals abstract, no recipes); DESIGN §4 *Joe's ideas* 5 (D935: the cook and the hot meal).
>
> *(Read "not pushed" until D1282: every commit above is on `origin/main`, which reached `9d170821` on 2026-12-17.)*

---

## 0. The calls — decided under Joe's overnight word, each with the option passed over

> ⭐ **Decided on this slice's own recommendation, without waiting for him** — *"power through the rest of the content packs with
> your best judgment"* — **his to overrule in the morning** (D1253). Each says what he would see and what was passed over.

1. **Milk is the barn's, laid as the hens' eggs are — by cattle and goats, spring and summer, while a herdsman is seated, and only
   while a creamery stands to take it.** A head gives one milk a day. Milk is **not eaten**: it is the creamery's, as flour is the
   oven's (kept in the granary beside the food, never on a plate). *You would see:* a cattle or goat barn's card, *"the herdsman is
   milking — 312 milk this year, for the creamery"*; nothing at all in a village with no creamery. *Passed over:* milk drunk at home
   as a food (a second name for the herd's meat on the plate, and every cattle village's food moved the day it was learned); sheep's
   milk (the spec names cattle and goats; sheep are W10's wool).
2. **Cheese is the creamery's one good; butter folds into it.** A dairy hand turns 20 milk into 20 cheese, a food worth 2, as the
   oven turns flour into bread. *Passed over:* butter as a second pick on the creamery's card (the brewery's shape) — both from the
   same milk, at the same worth, in the same group: two names for one yield, which `phase7-content.md` §2's bar refuses, as oats
   folded into rye and elk into venison. ⚠️ A row he approved in §8 (D1033) folded by the bar he also approved — his to put back.
3. **Cheese, milk and smoked meat count in the meat group** — the herd's food, as eggs count with the hen's (poultry); smoked fish
   in the fish group. *Passed over:* dairy as a sixth group — every villager's plate, its save and its hash a column longer, every
   golden moved, and the plain diet's sentence a sixth answer, for a food only a creamery makes.
4. **The smokehouse smokes fish or a meat — picked on its card, the brewery's shape** (*Smoke: fish · meat · pork · venison · boar ·
   rabbit*, the ones the village knows of): 20 in, 20 **smoked fish** or **smoked meat** out, each worth 2 — *"more from the same
   kill, not keeping"* (`phase7-content.md` §8). Poultry is not smoked. **It burns 3 firewood a stint** — the new pull on the woods —
   and, as the oven, never firewood the homes still want. *Passed over:* a smoked good per meat (five names for one yield); smoking
   chicken and wildfowl (poultry would leave its group); a smokehouse that picks for itself from whatever the stores hold (a choice
   the card could not say before it happened).
5. **⛔ Never keeping for winter.** Nothing rots (D37, D208): cheese and smoked food are *more from the same* — worth 2 a unit, as
   bread — and no card, log or line says they keep.
6. **How they are learned — by doing, two Lore nodes:** *the creamery* (under *Cloth and hide*) the first spring a standing barn keeps cattle or
   goats with a herdsman seated; *the smokehouse* (under *Fire and materials*) once the village has brought in **20,000** of what a smokehouse
   smokes — its meats and its fish — all told (his villages pass it between Year 10 and 20: Ravenscar had 54,755 at Y35, Elderwood
   129,669 at Y51). **The hot meal is no node:** the first cheese or smoked food out of a batch puts a pot on, said once as a moment
   and on the tavern's card. *Passed over:* the creamery at a count of culled beasts (his only cattle barn, Elderwood's 14, culls a
   few a year); the smokehouse at a crisis (the tracker's *"crisis route"*, refused in §8.6 itself); a third node for the hot meal
   (Lore's band has twice gone past the smallest screen with a node too many, D1232, D1236 — and it unlocks no building); the Herd
   and Keeping lanes, which `tech-tree.md §9.3`/`§9.5` name for dairying and smoking — built first and measured: a new lane each took
   Lore to 708 high against the 611 the smallest screen holds at the dial's 150 % (the probe's `tech tree:` line). A root on an
   existing lane widens it instead, and those two lanes were one and four wide.
7. **The cook is the tavern keeper** — no new trade. Once a pot is put on, the keeper keeps it after the cups: fetches from the
   nearest store an armful holding a share of every food group it has (up to 12 of each, the most filling within a group — the meal
   rule's own choice) and puts it in the tavern's store, up to **20 meals' worth** (120 units). **The pot is real food, not a good of
   its own:** a villager at the tavern of an evening who is hungry enough (hunger 40 or more) eats a meal out of it — **a share of
   every food group in it** (the cost split evenly, the group they have had least first), **worth at least 2 a unit, as bread**. The
   card says *"A pot on — 9 hot meals, of 3 food groups, for anyone who comes in hungry."* While the village is short of food the
   keeper leaves the pot empty: the homes come first. *Passed over:* a `hot meal` good made in the pot (built first in the rows and
   taken out the same night: food turned into a non-food good leaves the food ledger by a door it cannot see, D397, and a pot that is
   the food itself needs no door); a cook as a trade of their own (a second seat at every tavern, and a workplace is one trade in this
   sim); a hot meal carried home (Joe's D935 sketch said *"or carried home"*: the pot's food would have to leave the tavern as a dish);
   a firing for the pot (the tavern's hearth already burns in winter, and a summer fire nobody could see).
8. **The meal rule is already built** (D1185, `food-reaches-the-table.md §4`) — the hot meal is the second thing that reads it.
9. **The miller's *better mill* and the baker's *better oven* are techniques worked out at mastery**, as every other: while known, a
   grind gives **a fifth more flour** (20 wheat → 24 flour) and a bake **a fifth more bread** (20 flour → 24 bread), said on the card.
   ⚠️ **This is D522's *"never bigger"* set aside for techniques alone, knowingly:** D522 refused a *tool* making grain from nothing
   by accident; a technique named for it, said on the card and lost with its last holder, is the pack's own *"more from the same"*.
   A tool and mastery still make a batch quicker, never bigger. *Passed over:* quicker batches (the stones and the oven already run
   at every seat with work — a quicker batch shows only as idle hands); less firewood (the oven burns one a stint).
10. **Two trades, two skills:** the **dairy hand** (skill *dairying*) at the creamery and the **smoker** (skill *smoking*) at the
    smokehouse — `phase7-content.md` §8.3's rows; §8.6's *dairying* and *smoking* rows are those skills and their learnings (§5),
    not techniques of their own (7C's *orchards* is the precedent). *Passed over:* techniques for the two new trades now (a master
    dairy hand is decades off in any village; a later pack's).
11. **Neighbours neither sell nor want them**; the post sells them as any good (trade worth: cheese 2, smoked 2). *Passed over:* a
    neighbour that makes cheese (a creamery bought rather than built).
12. **Known with their building** — the batch trade's rule (W1): milk and cheese once the creamery is learned, smoked fish and smoked
    meat once the smokehouse is — and their starting limits (milk 500, cheese and each smoked good 1,000) set on that day, as the
    orchard's are (D1236), never at the founding (a limit is hashed). *Passed over:* known once had (7E's and 7F's rule) — milk is laid
    only once a creamery stands, so the building is the first one has of it either way, and the batch rule already says so.
13. **The smokehouse's firing comes from the nearest woodpile** where its fish or meat is in a granary (§5.2) — found by the measure,
    not the tests: a granary keeps no firewood, so *both in one store* could never be met outside a trading post. *Passed over:* a
    granary that keeps firewood (every food store changes); a firewood shelf at the smokehouse that laborers carry to (a new carry).

## 1. Goal

`phase7-content.md` §4: *"every food group gets what bread gave grain — more from the same."* The herd gives milk beside its meat and
the creamery makes it food; the smokehouse makes a kill or a catch go twice as far and burns the woods to do it; the tavern's pot
turns the stores' variety into a meal that counts for all of it — a plain-fed village's answer at the tavern rather than only at the
granary's door.

## 2. Pillars and non-negotiables

- **§1.1 legibility:** every number is a row's; the pot's card names what is in it; a better mill's grind says *24, not 20*.
- **§1.2 meditative pace:** two new buildings, one pick on the smokehouse's card (as the brewery's), no recipe to manage.
- **§1.4 people:** the cook is a person the village knows; a better oven is a master baker's, and dies with the last who knows it.
- **§1.6:** both buildings are W1's batch row; milk is 7F's laying; the techniques are W5's rows. New code: the pot, and a batch whose
  input is picked.

## 3. What exists today, read off the code (`629bb77e`)

- **The batch row** (`World/BatchTrade.cs`, `SimWorld.Batches.cs`): input, output, ticks, a stint, firing (the oven's 1 firewood), a
  stop rule, hands. The brewery's pick of drink (`SimWorld.Brewing.cs`, 7C): `Workplace.Brews`, the drink's `brewed_from`.
- **Laying** (`SimWorld.Farmyard.cs`, 7F): `AnimalRow.Lays` / `DaysPerLay`, into the barn's buffer spring and summer while a
  herdsman is seated; validated as food; known once had; the first's starting limit (`FirstOfTheFarmyard`).
- **The tavern** (`SimWorld.Tavern.cs`, `BehaviorSystem.Civic.cs`, W3): one keeper fetches drink to `tavern_stock`; an adult at home
  within reach goes every `tavern_every_days` (5) and sits `tavern_sit_ticks`, taking one cup.
- **A meal** (`BehaviorSystem.Needs.cs` `Feed`, `SimWorld.Meals.cs`): `food_per_meal` 6; worth beyond cost becomes `FullFor`; the
  plate (`Villager.AteThisSeason`) counts units by group; the meal rule picks the group least had (D1185).
- **Techniques** (W5): `yield_bonus_percent` read by `YieldWithTechnique` for gathering; no batch reads it.
- **His villages** (§6): fish 2,000–9,000 a year, meat 2,000–5,000, firewood ~1,000 held with no shortfall; cattle rare (one barn).

## 4. What the player sees — in order

1. The Lore: *The creamery* under *Cloth and hide*, *The smokehouse* under *Fire and materials* — no new lane; the build bar's two new
   buttons once learned.
2. A cattle or goat barn's card in spring and summer: *"…; the herdsman is milking"* while a creamery stands, *"…; nobody milks them —
   no creamery stands to take the milk"* while none does; the herdsman *"milking at {barn}"*.
3. The creamery's card: a batch trade's (*"Nothing to make — the village holds no milk anywhere …"*); the dairy hand *"making cheese"*.
4. The smokehouse's card: *Smokes: fish · meat · pork …* (shown once there is more than fish to pick); *"Nothing to smoke — the village needs its firewood for the winter."*;
   the smoker *"smoking fish"*.
5. A moment, once (it does not stop the game): *"A pot on at the tavern"* — when there is both a tavern and a first cheese or smoked food,
   whichever comes second (D1395). The food first, with no tavern, is a line in the village log.
6. The tavern's card: *"… A pot on — 9 hot meals, of 3 food groups, for anyone who comes in hungry."* / *"The pot is empty until the
   keeper carries food in."*, and a third number, *hot meals*; the keeper *"fetching food for the tavern's pot"*.
7. The two techniques where every technique shows (the knowers' cards, Lore's list, the library's shelves — 17 now); a grind puts 24
   flour on the shelf, not 20, while *a better mill* is known. ⚠️ The mill's own card does not yet say so — left open (§11).
8. Stores and the stock bar: milk, cheese, smoked meat, smoked fish, each known once had (stand-in colours until the art lane).

## 5. The shape

### 5.1 The rows (7A's way: the file and the C# copy, held equal by `ShippedRowsTests`)

| Row | Id | Notes |
|---|---|---|
| goods `milk` | 44 | not food; kept in the granary beside food (`kept_with_food`); worth 1 |
| goods `cheese` | 45 | food, meat group, nutrition 2, worth 2 |
| goods `smoked meat` | 46 | food, meat group, nutrition 2, worth 2; `smoked_from`: meat, pork, venison, boar, rabbit |
| goods `smoked fish` | 47 | food, fish group, nutrition 2, worth 2; `smoked_from`: fish |
| animals cattle, goat | 0, 4 | `lays: Milk`, `days_per_lay: 1`, `laid_work: "milking"` |
| buildings creamery, smokehouse | 48, 49 | 25 logs, 12 stone, 40 work, two seats; the smokehouse keeps a fire |
| jobs dairy hand, smoker | 24, 25 | `limited_by` cheese; smoked fish — the smoker by what its smokehouses are set to (the brewer's shape) |
| skills dairying, smoking | 24, 25 | grown by the two |
| batch rows DairyHand, Smoker | — | 20→20, 4 ticks, 4 a stint; the smoker's firing 3 |
| techniques better mill, better oven | 15, 16 | skills 7, 8; `yield_bonus_percent` 20 |
| tech nodes creamery, smokehouse | — | conditions `MilkBeastsKept` (trunk cloth), `MeatAndFishBrought` (trunk fire) |
| config | — | `smokehouse_unlock_food` 20000, `hot_meal_share` 12, `tavern_pot_helpings` 20, `tavern_supper_hunger` 40, `hot_meal_nutrition` 2 |

### 5.2 Milk

`LayTheDay` lays a milk (a laid good that is not food) only while a batch trade whose input it is has a standing, open hut
(`SomebodyTakesTheLaid`) — so a creamery pulled down stops the milking the next day — and never counts it as food made or as a first
of the farmyard. The words: *"milking"* (the animal row's `laid_work`), *"gathering the eggs"* where none is given. Carried off the
barn as eggs are.

⚠️ **Measured as built (§6): the milk mostly waits in the barn.** A barn's buffer is carried by its herdsman *after* the hay
(D1044) and by a laborer once it holds half the barn's room (D1184: 1,350 of 2,700) — so on Elderwood the barns held 350 to 850
milk all year (1,410 at worst on an earlier run) while the stores held under a hundred, and the creamery, staffed only while a
making's 20 was in a store, made 240 cheese and then 660 against the 840 a year its cattle can give. Not changed overnight: the herdsman's day is shaped by Joe's own calls (D1044, D1060, D1065). His to decide —
the recommendation is that the herdsman carry the milk before the hay once the barn holds a creamery's making.
⭐ **And it took the cull's room (the economy review's F6, D1292):** on Elderwood with a creamery 1,246 milk filled the barn, the cull
waited (D1184), and the beef went 2,700 → 0 → 0. **A barn is milked now while less than an armful (`carry_capacity`) of milk waits
in it** — the herdsman's day untouched: beef 2,700 / 1,800 / 900, cheese 200 / 380 / 380 (`economy-review.md`).

**The smokehouse's firing comes from the nearest woodpile** where its fish or meat is in a granary (D1253). The batch trades' rule
is *both in one store* (the forge's question: two walks the stint does not price) — but a granary keeps no firewood, so outside a
trading post a smokehouse could never light: the first measure (§6) found smokehouses beside 2,600 fish that never smoked, while
every test passed on a fixture that kept firewood in its granary. `StoreForTheBatch` now takes a store of a kind that can never keep
firewood when a woodpile holds the firing, and `FiringForTheBatch` names it; a store that can keep firewood still has to hold both,
so the oven and the forge are as they were (no golden moved with it). The second walk goes unpriced, said here. *(The forge since D1274 and the oven since D1282 fetch their firing from the woodpile wherever their input lies — `materials.md §13.4`, `§13.7`.)*

### 5.3 The smokehouse's pick

`Workplace.Smokes` (saved, hashed where set) names the input; the batch is that input → the smoked good whose `smoked_from` holds it.
Unset, the row's own (fish → smoked fish). `SetSmokes` refuses a good no smoked row takes, or one the village does not know of.

### 5.4 The pot

**The pot is the tavern's own store of food** — no good, no mask. The keeper's day (`KeepTheTavern`): an armful of drink in first
(as today), then an armful of food into the pot; then fetch drink while the cups are under `tavern_stock`; then fetch for the pot
while `PotWantsFood` — a pot is put on, the village is not short of food, and the pot holds under `tavern_pot_helpings` ×
`food_per_meal` — from `StoreHoldingFoodForThePot` (never a market or a cart): `FillAnArmfulForThePot` takes up to `hot_meal_share`
of each group in turn, within an armful and the pot's room (states `FetchingForThePot`, `CarryingToThePot`, appended). A drinker on
arrival, hunger ≥ `tavern_supper_hunger`, eats out of it (`TakeAHotMeal`): the meal's cost split over the groups in the pot, the
least-had first where it does not come out even, onto their plate by group; recorded eaten; `Feed` at the larger of its worth and
`hot_meal_nutrition` × cost. ⛔ **Nobody carries the pot off**: `GoodWorthClearing` answers null for a tavern, or the marketer would
clear 80 fish from it to a granary. The food in the pot is counted as the village's (`FoodTheVillageHolds`) and by the ledger.

⭐ **A leg for the pot, once begun, is walked** (D1253, found by the measure): a keeper's walk is asked again every tick from its
state's own case, and the fetching states went back through `KeepTheTavern`, which puts the cups first — so a busy tavern's keeper
set out for the pot and was turned back for ale the next tick. On Elderwood: 14 and 36 ticks a year on the pot's road, never one
carrying food back, the pot empty two years. `FetchingForThePot` now walks on to the larder it chose while that still holds food
and the pot still wants it (the grave's and the fountain's shape); with it, every tavern's pot was filled and eaten (§6).

### 5.5 The learnings

Three latches (`CreameryLearned`, `SmokehouseLearned`, `HotMealLearned`), saved, each mixed as a tag byte when set (0xCE, 0xCF,
0xD0 — 7C's shape). The creamery's checked on spring's first day (`CropSystem`); the smokehouse's where a meat or a fish is recorded
(`RecordFoodProduced`), over `SmokeableEver` — `FoodEverProducedOf` of every good some row is smoked from; the hot meal's in
`Batched`, at the first cheese or smoked food. The two buildings' are said through `LearnedByDoing` (they introduce Lore); the hot
meal's is a moment that does not stop the game. Each sets the starting limits of what it teaches (§0 call 12).

⭐ **The hot meal is told where there is a tavern to serve it (D1395, merged into `main` and pushed, `b297a5b1`).** Joe: *"'a pot on the tavern'
shows up even though i dont have a tavern built"*. The latch is set as it was; only the telling is split:

| when the first cheese or smoked food comes out | said then | said when a tavern is finished |
|---|---|---|
| a tavern stands, open or shut | the alert | nothing |
| none stands (a site is none), and one may be built | the log: *"With smoked fish on the shelves, the village has the makings of a hot meal, and a tavern could serve one now."* | the alert, opening *"The tavern stands, and the village has the makings of a hot meal."* |
| none may be built yet (D1381: a hint names no building the village cannot have) | the log, ending *"and nowhere yet to serve one."* | the same alert |

`HotMealAlertIsOwed` remembers the alert between the two: set in `TheKitchenMade`, taken off in `RaiseFinished`, the one door a finished
building comes through. Saved as `hot_meal_alert_is_owed` when set, never hashed (nothing in the village turns on it). A save from before
it has none, and its village was told already.

⛔ **A smoking is not food made.** `Batched` records cheese as food produced (new food out of milk, which was not food — bread's
way), but never a smoked good: its meat or fish was counted when it came in, so the ledger (D397) would see 20 made out of nothing.

### 5.6 The techniques

`FinishABatch` puts `YieldWithTechnique(trade, output_per_batch)` into the store — the batch trade's skill's technique, while the
village knows it. The batch's input is unchanged.

## 6. The numbers — measured on Joe's villages, read only (`tools/harness/ZzKitchen.cs`)

Copies (`cp -rp`) of his eight newest save folders (2026-12-10 to 12-15), two years stepped:

| Village | Year · alive | Ever: meat-group / fish | A year: meat-group / fish | Firewood held (no shortfall) | Barns |
|---|---|---|---|---|---|
| Ashbourne | Y73 · 90 | 118,300 / 162,729 | 5,355 / 3,951 | 950–1,450 | sheep 33 |
| Elderwood | Y51 · 89 | 53,278 / 76,391 | 4,911 / 2,652 | 565–912 | **cattle 14** |
| Hollowmere | Y93 · 76 | 89,085 / 128,231 | 2,674 / 2,196 | 950–1,260 | sheep 0 |
| Ravenscar (kinggreen) | Y35 · 51 | 24,323 / 30,432 | 1,537 / 1,208 | 1,030–1,330 | — |
| Willowdale | Y66 · 137 | 75,413 / 183,646 | 0 / 9,377 | 1,025–1,440 | sheep 31–49 |
| Larkspur | Y7 · 6 | 0 / 1,400 | 0 / 350 | 505–600 | — |

*(Two more folders are founding saves with nobody alive.)* So **20,000 meat and fish** is a mid-game learning (every village of 50
has it); a smokehouse at 3 firewood a stint, one stint a working day, two seats, is about 1,000 firewood a year — **as much again as
his villages keep spare**: a real pull on the woods, met by one more woodcutter. Elderwood's 14 cattle give 14 × 60 = **840 milk a
year → 840 cheese, worth 1,680**: about ten adults' meals for a year — Joe's bar for a chain (D666).

**As built, measured (D1253)** — the same copies, both buildings raised and all three learned by the harness (`ZZ_POSE=1`), two years
stepped (*cheese · smoked fish* a year, the pot's most and what was eaten from it in year two):

| Village | Cheese | Smoked fish | Pot most · eaten | Notes |
|---|---|---|---|---|
| Ashbourne | 0 · 0 | 1,360 · 1,420 | 90 · 138 | sheep: no milk |
| Elderwood | 240 · 660 | 1,500 · 2,380 | 24 · 132 | the milk waits in the barns, 350–850 (§5.2) |
| Hollowmere | 0 · 0 | 2,520 · 1,260 | no tavern | firewood short 87 in the second winter (0 before the smokehouse) |
| Ravenscar (kinggreen) | 0 · 0 | 2,860 · 1,020 | 27 · 72 | |
| Willowdale | 0 · 0 | 2,640 · 3,100 | 120 · 120 | the pot said *"2 hot meals, of 1 food group"* |

Smoked meat 0 everywhere: a smokehouse smokes fish until its card is set to a meat (§5.3). The three small saves did nothing, as
expected. ⚠️ Before the woodpile fix (§5.2) every smokehouse read 0; before the pot's leg was kept (§5.4) Elderwood's pot never
filled. **The pot is a small feed:** 48 to 138 food eaten from it a year — ten to twenty-three meals — because the keeper's cups
come first and a busy tavern's cups are rarely full (the keepers spent 52–84 % of their ticks on the ale's road, 13–45 % on the pot's).

## 7. Determinism, the hash, saves, goldens

- **New saved and hashed state:** the three latches (a tag byte each, when set), `Workplace.Smokes` (where set, tag 0xF7), and the
  pot's food in the tavern's store (a store, hashed as every store). A save from before 7G opens with none. *Saved and not hashed:* the
  pot's alert waiting for a tavern (§5.5, D1395).
- **Goldens move only where a fixture keeps cattle or goats into a spring** (the creamery's latch) **or brings in 20,000 meat and
  fish** (the smokehouse's) — the latches' tag bytes; nothing else changes in a village with neither building. Each explained by
  ablation in DESIGN §7. A better mill or oven moves a golden only where its master baker or miller works it out.
- **As built (D1253): four values moved, in the two posed villages** — Phase Five's golden and its skill-blind twin (the creamery's
  latch: with it never set both pass; the smokehouse's alone moves nothing there), Phase Six's two (both latches: with both never
  set the old values pass, with either alone set they move). No other golden moved; no technique was worked out in either.

## 8. For the art lane (D774) — a request, not drawn here; ✅ drawn on `art` (A508–A509, `specs/kitchen-art.md`)

The **creamery** and the **smokehouse** (the smokehouse with smoke from its roof while lit); goods **milk, cheese, smoked meat,
smoked fish** (icons, carried and piled; the hot meal is the tavern's pot, no good of its own); the dairy hand *churning*, the smoker *smoking*, the keeper *cooking*;
the herdsman *milking* (a cow or goat and a pail). All on the probe's `ArtAwaited`. Stand-ins until then: the bakery's shape, the
goods' colours, the plain working poses.

## 9. Edge cases

- **A creamery pulled down** — the milking stops the next day; milk in the barn's buffer is carried off as today.
- **The smokehouse's pick unknown at load** (a modder removed a good) — the row's own.
- **A tavern with no keeper** — no fetching; food left in the pot waits for the next keeper. A tavern shut — nobody eats there.
- **The pot with food of one group** — a meal of that group; the pot is never made of nothing.
- **The village short of food** — the keeper fetches nothing for the pot; what is in it is still eaten by whoever comes in hungry.
- **A child or an elder at the tavern** — only working-age adults go (W3), so only they eat there.
- **Firewood short** — the smokehouse waits (`WhyTheBatchWaits`), never the homes.

## 10. Testing

The rows (`ShippedRowsTests`); milk — laid only while a creamery stands, by cattle and goats, spring and summer, never sheep; the
creamery's batch; the smokehouse — the pick, its refusals, the firing and its firewood guard, the smoked good's group; the
learnings — each latch's condition, its line, its starting limits; the pot's alert and its log line, each once, whichever of the food and
the tavern comes first, and across a save (D1395); the pot — filled from a store by group, helpings, eaten at the
tavern only when hungry enough, the meal a share of every group, the ledger whole across a smoking; the techniques — a fifth more at a grind and a bake while known,
nothing more when not; save and load of the new state. Every new guard red-checked (D326).

## 11. Build order

⚠️ **Left open at the merge:** the mill's and the oven's cards do not say *"24, not 20"* (the technique shows only where every
technique does); the art (§8); the milk waiting in the barn (§5.2) and the pot's small feed behind the cups (§6) — Joe's calls.

1. Rows and their validation; 2. milk; 3. the creamery and the smokehouse (batch rows, the pick); 4. the learnings; 5. the pot;
6. the techniques; 7. the view (build bar, cards, glyphs, colours, the probe's owed list); 8. measure the real code on his saves.

# Spec: Trade as Joe described it — his values, stock at the post, beasts on the table, towns that remember, a boat that waits

**Decisions:** D1356 (this document), D1358 (the hen at 150). Joe's words, the Larkspur notes (2026-12-21), item 8; the proposal written against them the
same day; his answer to it, *"All as recommended"* — picks **1A, 2A, 3A, 4A, 5A**, no price graph, no credit carried between visits.
Neighbours: `trade.md` (the post, the region, the boat, the standing orders — D586–D595, D606, D1051, D1054), `trade-window.md`
(the post's four tabs), `holding-pen.md` (where a bought beast goes, D1344), `livestock.md` (the beasts' rows).
**Status:** ✅ **BUILT, all five steps (D1360–D1364), AND MERGED INTO `main` at Joe's *"merge it all"* (`682b5b5d`, D1367), NOT PUSHED** *(until D1367 this read "BUILT on `slice/trade` … NOT MERGED")* — built on a slice and stopped before merging, at the coordinator's
instruction; cut from `main` at `709c5315` after the Larkspur slices merged (trade is big and moves goldens, so it is built on a
slice of its own). The hen's worth is his: *"About 150"* (D1358). Nothing in this spec is in the game until that slice merges *(it merged at D1367)*.
✅ The Trade tab's worth reads in his numbers, firewood 4 and a cow 1,000, built on `slice/family` as its own commit, not merged (D1369, §6.4) *(until D1369 this read "⏸️ Open, his: whether the Trade tab's worth reads in his numbers (D1363).")*. The sheep, pig and goat's worth is answered: *"About 330"*, a third of a cow (D1366). ✅ Every price is a whole number of his scale since D1371 (§6.5), at his *"whole numbers only"*.
Joe + Claude Code.

---

## 0. Joe's words (verbatim)

> im not sure i understand how trade works. i want to store X amount of each item, which has a universal barter value (.e.g,
> firewood = 4, forage = 1, hen = 600, cow = 1000). i want to be able to store X amount of a given good in the trading post, ready
> to "spend" as currency when boats arrive. The boats have their goods (including beasts) at random, and i can click the amounts of
> goods they have that i want (e.g., 3 cows) and then offer 750 firewood in exchange. if it adds up, the trade can be completed. the
> boat gets my firewood and my new cows go to the holding pen or barn. i also want values to shift, kind of like an economy between
> the different trading regions, depending on how much i inject into the "economy", for example, i cant just keep giving them 1000s
> of firewood each time at 4 value for each unit. firewood might be worth 3 each next time, and 2 each if i keep selling firewood,
> and so on. also i should be able to ask the ship to stay a few extra days if i need to transport more quantity of a good from the
> warehouses in the village to the trading post.

## 1. Goal

Most of what he described is already in the game (`trade.md`): every good has a worth, boats bring a random share of what their
town makes (beasts included), the Trade tab barters goods for goods and lights *Trade* when the offer covers the take, and bought
beasts go to a barn or a pen. **Five things are missing, and they are this spec:**

1. His scale of values, as data (§3).
2. The post's number means **"stock N at the post"**, with a winter guard (§4).
3. **Beasts in the Trade tab's table**, picked like any good (§5).
4. **Towns that remember** what you sold them for about five years, down to a quarter of the worth, the reason said in words (§6).
5. **"Ask it to wait"**: five more days a press, ten at most, never past autumn's last day (§7).

## 2. Which pillars this serves, and what it must not touch

- **Legibility.** Every price says why, in words, from one count per good per town and one formula. ⛔ **No price graph, no hidden
  market index** (Joe, "as recommended").
- **People, not spreadsheets.** ⚠️ The biggest risk: a table of moving prices is the most spreadsheet-like screen in the game. What
  keeps it an occasion: a boat still comes every 2–3 years, the standing orders do the routine work, and prices are told as stories
  about a town (*"Willowdale is buried in your firewood"*), never as a ticker.
- **Meditative pace.** "Ask it to wait" eases the ten-day window (about 53 seconds at normal speed); the standing orders still trade
  while the player is elsewhere.
- **Generational time.** A town that remembers for years fits: a grandchild's firewood glut is a grandparent's doing.
- **Traceable over clever.** One count per good per town, moved only by a trade and once a season; the price is derived from it,
  never stored (D335: derived, never hashed).
- ⛔ **No coin and no wealth score** (an earlier cut). Goods at the post are still barter. ⛔ **No credit carried from one visit to
  the next** (Joe, "as recommended"): worth given beyond what is taken stays the boat's, as today. A running balance would be coin
  under another name.
- **Not changed, said so he can overrule:** a boat still comes every 2–3 years (`trade_boat_gap_years_*`). With §6 that gap is what
  makes a price drop show between visits.

## 3. The values (pick 1A)

### 3.1 The scale

`trade_worth` stays a column of the goods' and the animals' rows (`data/sim.config.json`); only the numbers change. Joe's anchors:
**firewood 4, forage 1, cow 1,000, hen 150**. Everything else follows two rules, each his to overrule row by row:

- **Goods: four times today's worth, except raw food, which stays 1** (his *forage = 1*). So firewood 4 (today 1), logs 4, stone 8,
  flour and bread 8, iron and leather 12, wool 8, planks and bricks 8, cut stone and slate 12, clothing and wool coats 32, stone tools
  32, iron tools and handcarts 80, ale and the other drinks 8, cheese and the smoked foods 8, remedy 12; berries, roots, nuts, the
  game meats, fish, eggs, milk, wheat, barley, rye and the vegetables 1.
- **Beasts: ten times today's.** Cattle **1,000** (his), and sheep, pig and goat **1,000** (today all four are equal, 100). *(⚠️ Wrong:
  a cow was 300 by its row's default and the other three 100 — a third of a cow. Put back to Joe, D1360.)*
- ✅ **Built (D1360):** the goods, cattle 1,000 and the hen 150, in the data and the C# defaults alike (`TradeValuesTests`).
  Hay, herbs and clay, which the rule above does not name, are not raw food: 4. ⚠️ **Sheep, pig and goat are still 100**: they
  were a third of a cow (300) all along, not equal to it as this section first said, so their new worth went back to Joe.
  *(Answered, D1366: Joe, *"About 330"* — a third of his cow at 1,000; **330 each**, in the data and the C# defaults,
  `TradeValuesTests.JoesAnchorsAreInTheDataAndTheDefaultsAlike`. No golden moved: no golden village trades one.)*
  ⭐ **The wandering carter's wares went four times too** (a gap in this spec, filled in D1360): he is paid in made goods, all
  now four times, so his pair of cattle is 2,400, his sheep 800, barley seed 400 and a technique 1,000 — and what he asks in
  goods is what it was.
- **The hen: 150, Joe's** (D1358). He first wrote 600 — 60 % of a cow, or 150 firewood; today it is 20 (a fifth of a cow), and the
  ten-times rule gives 200. Asked *600, or nearer 100–200?*, he answered *"About 150"*: 15 % of a cow, or about 38 firewood.

### 3.2 Why the bigger numbers matter

The scale is what lets §6 show in whole numbers: firewood at 4 can be offered 3, then 2, then 1; at today's 1 it cannot fall at all
(it stops at a half that rounds back up). ⚠️ Every worth the docking settle and the Trade tab compute is an integer; the scale keeps
the rounding below a unit's worth on every good but raw food (which no town is short of for long — §8 measures it).

## 4. "Stock N at the post" (pick 2A)

- **The meaning changes.** Today a good's number on the Keep tab is what the **village keeps**; the merchant carries anything above
  it to the post. Now it is **what the post should hold, ready to spend**: the merchant carries the good down until the post holds N
  of it, and stops. The post still fills evenly (he carries the good it is furthest below its N of, as today he carries the one it
  holds least of).
- ⛔ **The winter guard.** He never takes firewood below what the village burns in a winter, nor food below what it eats in one —
  the numbers `VillageEconomy` already derives (the households' winter firewood, `FirewoodWantedFor`; the food floor, `FoodFloor`).
  When that is what stopped him, the row says so: *"Holding 60 at the post, not 200 — the village needs the rest of its firewood for
  the winter."*
- ✅ **Built (D1361):** `SimWorld.GoodToSell` (furthest below N first), `ToCarryDown`, `SpareForThePost` (the guard: the
  households' `FirewoodWantedFor` summed; food above `FoodFloor`, the post's own food left out of `TotalFood`) and
  `SayWhyThePostIsShort`, on the row's at-post number and the row (`StockAtThePostTests`). The column reads *hold at post*.
- **Old saves.** A save's numbers are read the new way, as Joe agreed (this reverses his earlier pick, *"keep N at home, sell the
  rest"*). The load says so once in the log: *"The trading post's numbers now mean what it holds ready to trade."*
- **Selling still needs a buy.** The docking settle is unchanged: goods at the post are the village's credit, the buy orders are met
  from the cargo as far as that credit goes, and the boat takes just enough to cover them. ⚠️ With no buy order and nothing picked on
  the Trade tab the boat still takes nothing — there is no coin.

## 5. Beasts on the Trade tab (pick 3A)

- **Rows in the boat's table.** Beasts still aboard (`TradeBoat.HeadLeftAboard`, D1051) become rows of the boat's side: *"3 of 5
  cattle — 1,000 each"*, picked with the same steppers as any good. The *Trade* button counts their worth with the goods'.
- **Room, checked as the Beasts tab checks it.** The trade is refused, with the reason, when no barn of that kind and no pen has room
  for every head picked: *"No barn or pen has room for 3 cattle — build a pen to hold them."* (the holding pen's sentence, D1344).
- **Where they go:** as a bought beast already goes — a barn of its kind first, then the pen nearest the post, walking there
  (`holding-pen.md` slice B).
- **The Beasts tab stays** for a boat that comes while the player is elsewhere: its standing orders are filled at docking as today.
- ⛔ The village never **sells** beasts on this tab (Joe asked for buying them; selling a herd is its own call, not made here).
- ✅ **Built (D1362):** `SimWorld.BeastsTheBoatTrades` lists them (kind, head aboard, ask a head); `TradeByHand` takes a third
  argument, head by kind, counted with the goods' worth; refused when the barns of the kind and the pens cannot hold every head
  (`PastureHeadRoom` a kind, then `RoomInThePens` shared), in the sentence above; they land through `LandTheBeasts`, as the
  docking's do (`BeastsOnTheTradeTabTests`). On the window: a row a kind under the boat's goods, with the art lane's painted
  beast (A506), its head, its worth a head and a stepper; the probe poses three cattle at 1,000 and trades one for ten firewood.

## 6. Towns that remember (pick 4A)

### 6.1 The rule

- **One count per good per town, as today** (`NeighbourStocks[n].Held[g]`, saved and hashed). A sale adds to it; a purchase takes
  from it; once a season a want is used up and a make comes back.
- **It forgets slower.** A want is used `max(1, size ÷ region_wants_seasons_to_forget)` a season, with
  **`region_wants_seasons_to_forget: 20`** (five years) — today it is `region_seasons_to_recover` (8, two years), which stays for the
  makes. A heavy sale is felt by the next boat and the one after.
- **It can fall further.** A town's offer for a good it wants is `worth × scarcity ÷ 100`, scarcity `200 − 100 × held ÷ size`,
  clamped now to **`trade_offer_floor_percent: 25`–200 %** (today 50–200). The floor is reached at 1.75 × the town's size, inside
  today's ceiling of double, so the ceiling stays. The asking price for
  what a town makes keeps today's 50–200 % band: Joe asked that selling falls, not that buying does.
- **Per town.** The downriver town still pays full price for what was sold upriver — a reason to sell different goods to different
  boats. The overland town (Tobin's cart) keeps its own count too. *(⚠️ True but empty, D1363: the overland town has its count, as
  every town has, but nothing is sold to it — no boat comes from it, and Tobin's wares are priced in goods, fixed (D1360). Its
  memory has nothing to remember until something sells to it.)*
- ✅ **Built (D1363):** `region_wants_seasons_to_forget` and `trade_offer_floor_percent` (`StepTheRegion`, `OfferOf`; the ask keeps
  `Scarcity`'s half), each town's count its own as it always was (`TownsThatRememberTests`).

### 6.2 Told in words

Every price on the Trade tab and the region window carries its reason, from the count and the town's size, never a stored string:

- *"Willowdale has had 1,800 firewood from you these four years: 2 each, not 4."* (a want pushed past its size)
- *"Willowdale is short of firewood after the winter: 6 each, not 4."* (a want below its size)
- *"Willowdale is buried in your firewood: 1 each, the least it will give."* (at the floor)

✅ **Built (D1363)** as `SimWorld.SayTheOffer`, on the Trade tab (a good for sale's worth, its tooltip) and in the region window
(the sentence, for each good the village sells, once it buys something too). ⚠️ **In the window's units, not Joe's** (D1363): the
Trade tab's worth has always been a unit's worth in hundredths of its `trade_worth` (firewood 400, a cow 100,000 — D1076 built it
so), so the sentence says *"200 each, not 400"* where the examples below say *"2 each, not 4"*. Whether the column should read in
his numbers is his call, open in HANDOFF. *(✅ It does since D1369, §6.4: the sentence says "2 each, not 4", as the examples do.)* A fourth case the examples missed: at exactly its size, *"Larkspur has its fill of
firewood: 400 each."* At the floor the sentence gives no time — *buried* says it.

"These four years" is the count's own story: the seasons since the town last held no more than its size of that good, a number
derived from the count's history the way §6.1 moves it — ⚠️ **one new saved number per good per town, the season the count last
crossed its size**, hashed with the count (it is a fact the sentence cannot derive afterwards). The tooltip shows the formula:
*"worth 4 × wants it 50 % = 2"*. *(Built as `50%`, no space — the words rule `WordsTests` keeps, D1363.)*

### 6.3 Numbers, measured before typed

`region_wants_seasons_to_forget` (20) and `trade_offer_floor_percent` (25) are the proposal's, and §8 measures them on played saves
before they are typed: a village selling its whole surplus firewood to every boat for 30 years should see the offer step down
visit by visit and climb back within about five years of resting that town. ✅ **Measured, then typed (D1363)** — §8.

### 6.4 The worth column in his numbers (D1369)

Built on `slice/family`, its own commit, as the coordinator relayed Joe's *"proceed with both systems and art as planned"* — the
plan he accepted fixing the worth column alongside the family proposal.

- **The sim's numbers do not move.** A unit's worth stays in hundredths of its `trade_worth` (D1076), so a town's want in
  percent stays a whole number and every price is exact: no sale, golden or save changes.
- **What is said is divided back** by one helper, `SimWorld.SayWorth`: the Trade tab's worth column (goods and beasts alike), the
  two totals under it, the trade's sentence (*"250 firewood for 1 cattle: worth 1,000 for 1,000"*), the offer's words and its sum
  (*"worth 4 × wants it 25% = 1"*), the region window's sentence, and the hand trade's two refusals that name a worth.
- **Whole numbers read as he wrote them** — firewood 4, forage 1, a hen 150, a sheep, pig or goat 330, a cow 1,000. **A part
  shows only where a town's want leaves one, to two places at most and never rounded** (*"2.5"*, *"2.52"*), so the numbers on
  the screen add up to what lights *Trade*. ⏸️ Joe's, if he wants it: prices kept to whole numbers in the sim, which would move
  every trade and the goldens that trade — not built. *(✅ He did — *"whole numbers only"*, then *"Prices whole in the game"* — and
  it is built: §6.5, D1371. No golden moved after all.)*
- **Guards** (`WorthInJoesScaleTests`, 11 cases; `EveryOfferSaysWhy` re-posed in his scale): hundredths said in his scale; his
  anchors as a town at its fill asks or offers them. **The probe's `post:` line** reads the column in his scale — the posed cow,
  1,000 hundredths, at *"10"*, the posed logs, 90 hundredths, at *"0.9"* — and the trade's sentence, *"worth 6 for 6"*. *(Re-posed
  at D1371: the logs at 200 hundredths, *"2"* — the game gives no price with a part now.)*

### 6.5 Prices whole in the game (D1371)

Joe, 2026-12-22, to *"keep the worth column, or drop it?"*: *"use the worth column (whole numbers only)"*; asked which he meant —
the window rounding what it shows, or the game's prices whole — *"Prices whole in the game"*.

- **Every price a town gives is a whole number of his scale** — an ask for goods (`AskOf`), an offer (`OfferOf`), an ask for
  beasts (`AskOfAnimals`): worked out in hundredths as before, then taken to **the nearest whole, a half up, and never below 1**
  (`SimWorld.Whole`). Firewood a town is short of reads 4, then 3, then 2 as it fills, never 2.5; a town buried in it gives 1.
- **Still kept in hundredths**, so every sum the trade makes (what you give against what you take) stays exact integers, and
  nothing else in the sim moves. **Measured: no golden moved** — the determinism villages never trade.
- **The offer's sum says when it rounded**: *"worth 4 × wants it 63% = 3, to the nearest whole"*; an exact one reads as before.
- **One pose re-taken** (`TownsThatRememberTests.AHeavySaleIsFeltByTheNextBoat`): a town sold half again its size forgets it to
  *"wants it 90%"* in two years, and 4 × 90% = 3.6 is 4 whole — the memory is there, too faint to move a whole price. Posed at
  twice its size now, the test asks the same question.
- **Guards** (`WorthInJoesScaleTests`): the rule on its own, eight cases; every price every town gives, goods and beasts, at
  nine fills from none to twice its size, whole and at least 1; a rounded offer says so and an exact one does not. Red-checked:
  four mutants (no rounding; rounding down; no floor; the beasts' ask unrounded), 14 reds.

## 7. "Ask it to wait" (pick 5A)

- **A button on the Trade tab while a boat is tied up:** each press moves `TradeBoat.LeavesAtTick` on by **`trade_boat_wait_days: 5`**
  days, up to **`trade_boat_wait_most_days: 10`** extra a visit, and **never past the last tick of autumn** (the boat has to be home
  before winter). It costs nothing. A player input like *Send the boat on* (`SimWorld.SendTheBoatOn`), so it is in the command log
  and replays. *(⚠️ Two corrections, D1364. **No command log exists**: a player input calls `SimWorld` directly and replays nothing,
  as *Send the boat on* does — the press is in the hash through `LeavesAtTick` and `WaitedDays`, which is what determinism asks.
  **"Never past autumn's last tick"** is read as `NextBoat`'s own rule, which times every boat so it has sailed off the map before
  winter: the latest it can cast off is winter's first tick less its sail out and one tick, so it leaves some days before autumn's
  end, and the words name that day.)*
- **Saved and hashed** with the boat: one new field, the days already added this visit (`TradeBoat.WaitedDays`), so the cap holds
  across a save and load.
- **Told:** the window and the log say when it now leaves — *"The boat from Willowdale will wait until the 24th of summer."* At the
  cap: *"It has waited ten days already — it leaves on the 24th."* At autumn's end: *"It must be home before winter — it leaves on
  the last day of autumn."*
- ✅ **Built (D1364):** `SimWorld.AskTheBoatToWait` and `SayTheDayOf` (*"24th of summer"*, the endings right through 21st–23rd);
  `TradeBoat.WaitedDays`, saved (`waited_days`, nought for an older save) and hashed while not nought (tag `0xD9`). The words, as
  templates: *"The boat from {town} will wait until the {day}."*; at the cap *"It has waited 10 days already — it leaves on the
  {day}."*; at winter's edge *"It must be home before winter — it leaves on the {day}."* (and a press that reaches it says so as it
  waits). The button sits beside *Send the boat on*, lit only while a boat is tied up — a drawn button, text only, so
  nothing new awaits paint (`AskTheBoatToWaitTests`, 6).

## 8. Measured before typed (on the slice, before any number is committed)

On copies of Joe's played saves with a post (Larkspur, Willowdale, Ashbourne — "copy any save before reading it, and never write to
the original"), a harness that sells each boat the village's surplus firewood and buys a cow when it can:

1. The offer for firewood from each town, boat by boat, over 30 years — it must step down under heavy selling and recover after
   about five rested years.
2. How often the winter guard stops the merchant, and that no household goes cold for want of firewood the post took.
3. The rounding: no good's offer rounds to zero, and none rounds up past its unfloored price.
4. How many boats a played village sees before Year 100 (the 2–3-year gap, unchanged).

✅ **Measured (D1363, `tools/harness/ZzTradeMemory.cs`)** on copies of four of his saves — Ashbourne (larch-heath),
Larkspur (sorrel-badger), Willowdale (sorrel-marsh), Elderwood (wold-brook) — 30 years each, two arms typed in the harness:
*old* (8 seasons, 50 %) and *new* (20, 25 %). The orders: the post holds all the firewood it can spare, every good a town makes
is bought up to 200, and four cattle.

1. **The offer steps down and climbs back.** Larkspur's Oakhaven, boat by boat as each came in: new 800 → 800 → 440 → 700 →
   200, and 100 (the floor) after the last; old 800 → 800 → 652 → 800 → 664. Elderwood's Greyford, buried to 345 in Year 53: new
   272 two years on, back to 580 by Year 60 and 760 by Year 62; old 512 two years on, then 800 every visit after. A town at the
   floor is back at its full worth in 20 seasons (`ARestedTownClimbsBackInFiveYears`).
2. **The winter guard.** No one died of cold in any of the eight runs, and the starved were the same in both arms (0–4 a save, as
   the saves starve unattended). ⚠️ *Guard-days* came out 3,600 in every run — every day — and say nothing: with the post's
   number set far above any stock, the guard is the binding limit by construction. What it shows instead: in most visits the post
   had no firewood to give (Ashbourne and Willowdale sold firewood once each in 30 years), because the village never held more
   than its households keep for winter.
3. **Rounding.** The lowest offer seen for any want of any town in 240 village-years was firewood's 100 (a quarter of 400); no offer
   rounds to nothing, and none above its unfloored price (`Scarcity` floors then multiplies, in integers).
4. **Boats.** 11 to 13 boats in 30 years in every save, the same in both arms — the 2–3-year gap unchanged.

## 9. Saved, hashed, drawn, told

- **Saved and hashed:** the new per-town-per-good season stamp (§6.2), `TradeBoat.WaitedDays` (§7). The post's numbers change
  meaning, not shape. The derived prices and sentences are never hashed (D335). The save format number rises once for the slice.
  *(⚠️ Wrong, D1361: a new format number refuses every older save — `SaveFile.Listed` — which §4's old-save reading forbids. The
  slice adds fields read with a fallback instead, as `head_left_aboard` was: `trade_keep_at_the_post`, written always, is the
  mark that a save's numbers are already the post's.)*
- **Drawn:** the Trade tab's beast rows and its *Ask it to wait* button are the view's (`trade-window.md`); their look is the art
  lane's to paint (*"Everything you see is painted"*), stand-ins awaiting paint until it is.
- ⚠️ **Goldens move**: every golden whose village trades at a post (the worths, the slower forgetting, the floor). Each is re-taken
  only when proved by ablation — with the slice's switches back to today's numbers, the old value passes.

## 10. Guards (red-first, each red-checked and the reds counted — D326)

- The values: the shipped rows carry his anchors (firewood 4, forage 1, cattle 1,000); the hen 150 (his, D1358).
- Stock at the post: the merchant fills the post to N and stops; he stops short at the winter guard and the row says why; an old
  save's number is read as the post's.
- Beasts on the table: three cattle picked against firewood trade when it adds up and a barn has room; refused, with the sentence,
  when nothing has room; the heads land as a bought beast lands.
- Memory: a sale moves the next boat's offer; the offer falls no lower than a quarter; a rested town climbs back within the
  measured span; the downriver town's offer is untouched by an upriver sale; every price has its sentence.
- Waiting: +5 a press, +10 at most a visit, never past autumn's end; saved and loaded mid-wait, the cap holds.
- Determinism: the waiting input replays from the command log; the region's counts are integers stepped at season turns only. *(No command log exists — the press is in the hash, D1364, §7.)*

## 11. The build (its own slice, after `slice/larkspur-notes` merges; each its own commit)

1. The values as data (§3), the hen at his 150.
2. "Stock N at the post" with the winter guard and the old-save reading (§4).
3. Beasts in the Trade table (§5), on the room check the Beasts tab already has.
4. Longer memory and the lower floor, the season stamp, and the sentences (§6) — measured first (§8).
5. "Ask it to wait" (§7).

## 12. Definition of Done

Every guard in §10 green and red-checked; the suite, the view build, the probe and the goldens grep run; each moved golden proved by
ablation; §8's measurements written into this spec; the trade window's new rows and button on the probe; the hen at 150 in the
data; DESIGN §6 and §7, HANDOFF and this status line true on the day it merges.

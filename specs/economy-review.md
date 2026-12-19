# The economy review's fixes (bundle C)

**Status:** ✅ C1 built (D1292) and merged into `main` under Joe's overnight word (2026-12-17 23:35, `d82cd0a0`, D1293); pushed 2026-12-18 (`5d91bd93`). F2's switch stays off at Joe's word, *"leave it off"* (D1294); F5 parked at his *"yes"* (D1302); F8 built at his *"yes"* (D1304). *(Read "not pushed" until D1308: every commit above is on `origin/main`, which reached `5195c89b` on 2026-12-18.)*
The review is `review-economy.md` (2026-12-17, read-only), in the coordinator's notes. Every number here was measured on copies of
Joe's saves before it was typed, with the review's own harness (`ZzEconomy`, untracked), and each is his to overrule.

## How it was measured
Copies of three saves (Ashbourne larch-heath Y73, 90 people; Elderwood wold-brook Y51, 89; Ravenscar pine-timber Y70, 75), each
run on two years with nobody at the controls, before and after. **All of C1 as shipped, against before:** food eaten within 1% in every
village and year, food held between 2% down and 9% up, the same deaths. **One run is one trajectory:** any change moves every later draw,
so a good not touched by a fix can swing by half from run to run (Ashbourne's barley: 730, 462, 132, 87 in four runs of the same
year; the next years 508 and 770). A finding is read across three villages and both years, never from one number.

## C1 — built

| # | The finding | The fix | Measured (before → after) |
|---|---|---|---|
| F3 | The tavern is dry a third to two-thirds of the year. | **`tavern_stock` 20 → 80**, an armful: the keeper fetched whenever the tavern held under 20 and took only the room, so it ran dry between trips. **The drinks start at 150** (ale, cider, perry, mead; D697's 50 until now). | Days the keeper stood dry: Elderwood 60 / 64 → 8 / 2; Ashbourne 80 / 68 → 80 / 44 (short of barley to brew); Ravenscar 7 / 27 → 0 / 36 (its ale 160 → 140 in the second year). A save keeps its own limits, so the 150 reaches new games only (posed on Elderwood: ale 220 → 340). |
| F4 | Planks, slate and roof tiles have almost no buyer: Ravenscar held 300 planks and 200 tiles nothing bought. | **Planks 300 → 20, roof tiles 200 → 20** — D1267's rule for cut stone and slate, *"the simplest form, lower limits"*: a church's 20 planks, three cabin roofs of tiles. Bricks stay at 200 (the manors use them). | A new game's yard and sawpit stop after a batch. A save keeps its own limits. |
| F6 | A creamery's milk fills the barn and stops the cull: Elderwood's beef 2,700 → 0 → 0. | **A barn milks while less than an armful (`carry_capacity`) of milk waits in it.** The herdsman's day (D1044, D1060, D1065) is unchanged. | Elderwood with a posed creamery: beef 2,700 / 1,800 / 900 (without a creamery 3,600 / 1,800 / 900; the review's 2,700 / 0 / 0); cheese 200 / 380 / 380; no milk in the barn at a year's end. |
| F9 | The apiary makes a third of its specced honey. | **`honey_per_day` 5 → 10, the apiary's store 50 → 80** (an armful). The spec's *"some 300"* assumed a day's tending every warm day; a beekeeper tends a quarter of the year. | Honey: Ashbourne 125 / 115 → 180 / 200; Ravenscar 40 / 105 → 50 / 150 (its apiary built late in the first). |
| F12 | 50 handcarts sit on every big village's shelf, 500 logs. | **Handcarts start at 10.** The limit is the shelf's spares, not the carts in use: households take theirs off it and the bench refills it. | — (a new game's number). |

**Guards (tests, each red-checked):** `FoodChainTests.AMillWithTheFlagGrindsWheatFromTheCounter` (the flag posed on the Miller's row;
red with it ignored in `HoldsABatchOf`; it also holds the flag off every shipped row);
`KitchenTests.AMilkNeverTakesTheCullsRoom` (red with the armful's cap out); `EconomyReviewTests.TheReviewsNumbersShip` (red with
handcarts back at 50).

## ✅ F2, the mill — built, shipped off; Joe's call, 2026-12-18: *"leave it off"* (D1294)
The mill can't gather a batch: wheat is carried to the counter and eaten as grain before 20 pool in a granary (Ashbourne's mill
idle 101 days of 120). **Built:** a row flag, `from_the_counter`, lets a batch come from a market's counter too. **Shipped off on
every row**, because over four years at Ashbourne the Miller's flag was a trade, not a gain:

| Ashbourne, Y73–Y76 | flag off | flag on |
|---|---|---|
| bread | 1,032 | 1,872 |
| barley | 2,755 | 2,115 (Y74 132 against 462) |
| wheat | 4,051 | 3,671 (Y76 532 against 1,021) |
| food eaten | 52,722 | 51,918 (−1.5%) |
| people at the end | 101 | 102 |

The barley farm's hands spent the first half of Y74's summer walking to stores and home (13 to 18 tiles) and sowed 24
sixteenths against 112; nudging two unrelated numbers left the loss in place, so it is the flag, not chance. **Why is not
found.** On the Brewer's row it bought no ale and turned the households' barley into drink. A batch of 10 was measured worse
(Ashbourne's bread 216 → 96). To try it: `"from_the_counter": true` on the Miller's row in `data/sim.config.json`.

## Left for Joe — each reverses a call of his
- **F7, wool coats.** The review: let the tailor turn to wool by itself while wool piles up. He refused an automatic switch (D1057:
  *"no auto."*, then *"Yes, leather default"*).
- **F11, rye.** The review: let the mill grind rye. He picked rye eaten as grain, not milled (D1241, option A).
- **F13, the chapel and the church.** The review: count deaths since the founding, or lower the numbers. He set them with the years
  measured from his saves in front of him (D1232).
  ✅ **Answered 2026-12-18, Joe: *"church only, at 30"*** — the chapel stays at a small cemetery full (20); `church_unlock_burials`
  40 → 30 (D1298, `faith-chapel.md §0`). The church lands years 77–87 on copies of his saves, six to ten years sooner.

## ✅ F5 — parked; Joe, 2026-12-18: *"yes"* (D1302)
**A village-wide order for brick hearths and new roofs**, in the shape of *Build homes as*, in place of a click a house. Not built.
Asked *"keep the hearth and roof order parked?"* after a read-only check (`fire-firewood-check.md`, the coordinator's notes), he
said *"yes"*. **What the check found:** 30 years on copies of Ashbourne, Elderwood and Ravenscar, nobody at the controls — 12 fires,
no home burned (every home in a village of 30 or more is stone), three workshops burned down at Ashbourne for want of a well beside
them; firewood never ran out and sat at its limit 89–96 % of days. A hearth in every house moved the cold deaths of 400 unattended
fresh valleys by 3–5 %.
**Reopen it if** a played village of his **loses a home to fire**, or **runs out of firewood while its woodcutters work** — either
shows in his saves; rerun the check's harness (`fire-firewood-harness.cs.txt`) then.

## ✅ F8, the fish heap — Joe, 2026-12-18: *"yes"* to fixing it (D1304)
**A fresh catch onto the grass when the hut is full** — not in bundle C's brief; ordered on its own. **Built**
(`food-in-the-huts.md §5b`): a fisher casts only when the hut can take the whole next catch; when it cannot, the hut is carried in
first, or, with no store to take fish, the fisher stands down and the card says why. Two years on copies of his saves: Ashbourne's
heap never grew (it had grown by 289 and 723), Ravenscar's shrank a little more (2,501 → 2,333) and still counts against the limit,
because its one granary set to take fish is full. His own fix, fish ticked on a second granary, cleared it in two years and fed
the smokehouse.

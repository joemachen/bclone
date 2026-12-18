# The economy review's fixes (bundle C)

**Status:** 🔨 C1 built on `slice/review-economy` (D1292) under Joe's overnight word (2026-12-17 23:35); not merged, not pushed.
The review is `review-economy.md` (2026-12-17, read-only), in the coordinator's notes. Every number here was measured on copies of
Joe's saves before it was typed, with the review's own harness (`ZzEconomy`, untracked), and each is his to overrule.

## How it was measured
Copies of three saves (Ashbourne larch-heath Y73, 90 people; Elderwood wold-brook Y51, 89; Ravenscar pine-timber Y70, 75), each
run on two years with nobody at the controls, before and after. **One run is one trajectory:** any change moves every later draw,
so a good not touched by a fix can swing by half from run to run (Ashbourne's barley: 730, 462, 132, 87 in four runs of the same
year; the next years 508 and 770). A finding is read across three villages and both years, never from one number.

## C1 — built

| # | The finding | The fix | Measured (before → after) |
|---|---|---|---|
| F2 | The mill can't gather a batch: wheat is carried to the counter and eaten as grain before 20 pool in a granary. | **The mill takes its batch from a market's counter too** — a row flag, `from_the_counter`, on the Miller's row. Every other batch keeps the counter as the households' shop (`storage-and-distribution.md §14.9`). | Bread, Ashbourne 216 / 312 → 432 / 576; Ravenscar 576 / 696 → 648 / 984; Elderwood within its noise. Food eaten unchanged. |
| F3 | The tavern is dry a third to two-thirds of the year. | **`tavern_stock` 20 → 80**, an armful: the keeper fetched whenever the tavern held under 20 and took only the room, so it ran dry between trips. **The drinks start at 150** (ale, cider, perry, mead; D697's 50 until now). **The brewery takes from the counter** too. | Days dry: Elderwood 60 / 64 → 7 / 4; Ravenscar 7 / 27 → 5 / 0. Ashbourne's stay dry for want of barley at all. A save keeps its own limits, so the 150 reaches new games only (posed on Elderwood: ale 220 → 340). |
| F4 | Planks, slate and roof tiles have almost no buyer: Ravenscar held 300 planks and 200 tiles nothing bought. | **Planks 300 → 20, roof tiles 200 → 20** — D1267's rule for cut stone and slate, *"the simplest form, lower limits"*: a church's 20 planks, three cabin roofs of tiles. Bricks stay at 200 (the manors use them). | A new game's yard and sawpit stop after a batch. A save keeps its own limits. |
| F6 | A creamery's milk fills the barn and stops the cull: Elderwood's beef 2,700 → 0 → 0. | **A barn milks while less than an armful (`carry_capacity`) of milk waits in it.** The herdsman's day (D1044, D1060, D1065) is unchanged. | Elderwood with a posed creamery: beef 2,700 / 1,800 / 900 (without a creamery 3,600 / 1,800 / 900; the review's 2,700 / 0 / 0); cheese 200 / 380 / 380; no milk in the barn at a year's end. |
| F9 | The apiary makes a third of its specced honey. | **`honey_per_day` 5 → 10, the apiary's store 50 → 80** (an armful). The spec's *"some 300"* assumed a day's tending every warm day; a beekeeper tends a quarter of the year. | Honey: Ashbourne 125 / 115 → 180 / 200 (with the store, 180 / 150 in the combined run); Ravenscar 105 → 150–190 in a whole warm year. |
| F12 | 50 handcarts sit on every big village's shelf, 500 logs. | **Handcarts start at 10.** The limit is the shelf's spares, not the carts in use: households take theirs off it and the bench refills it. | — (a new game's number). |

**Guards (tests, each red-checked):** `FoodChainTests.TheMillGrindsWheatFromTheCounter` (red with the flag ignored);
`KitchenTests.AMilkNeverTakesTheCullsRoom` (red with the armful's cap out); `EconomyReviewTests.TheReviewsNumbersShip` (red with
handcarts back at 50).

## Left for Joe — each reverses a call of his
- **F7, wool coats.** The review: let the tailor turn to wool by itself while wool piles up. He refused an automatic switch (D1057:
  *"no auto."*, then *"Yes, leather default"*).
- **F11, rye.** The review: let the mill grind rye. He picked rye eaten as grain, not milled (D1241, option A).
- **F13, the chapel and the church.** The review: count deaths since the founding, or lower the numbers. He set them with the years
  measured from his saves in front of him (D1232).

## C2 — to come
**F5:** a village-wide order for brick hearths and new roofs, in the shape of *Build homes as*, in place of a click a house.

## Not in this bundle
**F8, the fish heap** (a fresh catch onto the grass when the hut is full) was not in the brief. It is the review's, for Joe to order.

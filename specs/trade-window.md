# Spec: The trading post's window, in Banished's four tabs — Joe's questions first

> **Status: ✅ SLICE 2 MERGED INTO `main` (D1081, `7ce63aba`) AND PUSHED (D1082). ✅ IT OPENS WHOLE ON SCREEN (D1083), MERGED (D1084, `acda44d8`). 🔧 ITS TWO FAULTS FIXED ON `slice/post-window-faults` (D1091), NOT MERGED: lists show whole rows; the Trade tab says plainly when no boat is tied up.** ✅ **The two faults merged into `main` at Joe's word (D1092) and pushed (D1093).** *(Read "NOT MERGED" until D1220, Phase 6's gate.)* *(Read "🔨 SLICE 2 ON `slice/trade-window`" until D1081:)* **✅ THE SIM HALF BUILT AND CHECKED (D1076: §5, the hand trade — `WhatTheBoatTrades`, `TradeByHand`, `StoreBuilding.WouldHoldAll`; `HandTradeTests`); ✅ THE WINDOW DRAWN TO HIS PICK, THE LEDGER (D1080: §6 — four tabs Keep · Trade · Buy in · Beasts; the probe's `post:` line). ✅ §5.4: (A), THE RATES MOVE WITHIN A VISIT (D1077).** *(Read "✅ HIS ANSWERS IN … DOCS ONLY — NOTHING BUILT" until D1074.)* His answers: Q1–Q7 all as recommended (D1057, 2026-12-05, typed in the session: *"q1: agree … Q7: agree"*); Q8 was a note, not a call. *(Read "⏸️ QUESTIONS TO JOE … NO TRADE CODE UNTIL HE ANSWERS" until D1057.)* Written on
> `slice/w10-play-notes` beside W10's play notes; the build is its own slice after that one merges (one systems branch at a
> time). Owner: Joe + Claude Code. Format per `METHODOLOGY.md §2`.
>
> Neighbours: `trade.md` (the post, the region, the boat, the standing orders — D586–D595), `warm-clothing.md §11` (the beasts'
> order a kind, the tied-up sale — D1046–D1051, D1054), `store-limits-by-trade.md` and D62 (the stock limits), `hud.md` (windows).

## 0. Joe's words

2026-12-05, typed in the coordinator's session: *"rebuild the trade window structure to mirror the screenshots attached (from
banished) - we may need to revisit how trade works. let me know your questions."*

The four screenshots (`D:\Projects\brushes\w10-play-notes\1.png`–`4.png`), Banished's trading post window:

1. **Inventory** — every good in two columns, a *Desired* spinner and a *Count*, *Sort: By name*, a *% full* bar.
2. **Trade** — the merchant's goods (*Count, Item, Cost, Trade*) beside yours (*Count, Item, Value, Trade*), a total under each,
   *Trade* and *Dismiss*.
3. **Purchase** — *Auto Purchase: Never*, and a count per category: logs, stone, iron, fuel, coal, tools, textiles, clothes,
   grains, meats…
4. **Orders** — a grid of tiles (items ordered from the next merchant) and a dropdown.

In the header of every tab: the post's workers (*0 of 6* and a spinner), a locate button, and *Work*.

## 1. ⚠️ What this reverses — his own calls

| His call | Where | What a Banished window would change |
|---|---|---|
| **Standing orders only** — *keep N, sell the rest* and *buy up to M* per good; *"No per-visit trade screen"* | `trade.md §3.1` call 3, D586; D587 call 6 | The *Trade* tab is a per-visit barter screen |
| **A haggling screen or per-visit choices: not in the game** | `trade.md §4.8` | The same |
| **A boat every 2–3 years**, so each visit is an event | `trade.md §3.2` call 3, D587 | A screen for trading by hand wants a boat to trade with; at 2–3 years it is empty about 97 % of the time (10 days tied up in ~300) |
| **Barter, no coin** | `trade.md §3.1` call 2 | Banished's *Cost* and *Value* are coin. Ours would be barter worth |
| **Sheep bought by hand at the post, any day a boat is tied up** | D1046, D1051 | Already a per-visit choice — the first, and the shape the rest could follow |

## 2. What is built today, for each tab

- **Inventory:** nothing like it on the post. The goods' counts are in the stores' windows; the stock limits (D62, what the
  village *makes up to*) have their own window. The post's room is its store's.
- **Trade:** the post's window shows the boat in view or tied up, what it carries (`CargoOf`, from the docking what is left
  aboard), and *Send the boat on* (= *Dismiss*). The trading happens by itself at the docking (D595): goods above *keep N* that
  the neighbour wants are the credit; the *buy up to M* orders are met from the cargo as far as the credit pays.
- **Purchase:** the per-good *buy up to M* order (one row a good, in the post's window, beside *keep N*).
- **Orders:** the beasts' order, one pair a kind — *cattle: buy up to N*, *sheep: buy up to N* (D1049).
- **The header:** the post's staffing row is on its card (*0 of 1*, the merchant).

## 3. ✅ Joe's questions — in plain words, each with a recommendation — Q1–Q7 AS RECOMMENDED (D1057)

⭐ **What his answers reverse, said plainly:** `trade.md §3.1` call 3 and §4.8 (*standing orders only, no per-visit screen*) —
standing orders stay, and a hand trade with a tied-up boat joins them; the boat's clock (every 2–3 years) is kept.

**Q1 — The Trade tab: trade by hand with a tied-up boat?**
- **(A, recommended) Both.** The standing orders stay and still settle the day a boat ties up, so a village whose player is
  elsewhere trades as it does today. Then, any day of its ten tied up, the *Trade* tab lists what is left aboard and what is at
  the post for sale, and he can pick amounts on both sides and press *Trade* — paid in barter, at the day's rates, the D1051
  shape the sheep order already uses. *Dismiss* is today's *Send the boat on*.
- **(B) By hand only.** The standing orders on goods go; nothing changes hands unless he trades on the tab. Banished's way —
  and if he misses a boat, it trades nothing for another 2–3 years.
- **(C) No hand trade.** The four tabs only re-lay what exists; the *Trade* tab shows the boat, what the orders did and *Send it on*.
- ⚠️ **Pace (§1.2):** a boat is tied up 10 game-days — about **53 seconds at 1×**, 13 at 4×. (A) keeps a missed boat costing
  nothing; (B) makes the boat a timer he must be present for, which §0.1 refuses (*"no timers you must be present for"*).

**Q2 — How often does a boat come?** Today one every 2–3 years, from one river neighbour or the other at random.
- **(A, recommended) Keep it** — each visit an event; the tab says when the next is due. With Q1 (A) the standing orders do the
  regular work and the hand trade is the occasion.
- **(B) Every year**, spring to autumn, the river neighbours taking turns. Busier trade; sheep about every two years (half the
  boats). ⚠️ Moves every golden that holds a post (the boat's clock is hashed) — re-taken, each proved by ablation.

**Q3 — Prices on the Trade tab: numbers, or words?** There is no coin. Each good has a worth (`trade_worth`: gathered goods 1,
stone 2, iron and leather 3, stone tools 8, a sheep 100…), times how short the neighbour is (half to double). *(Those were the
worths of the day; Joe's scale replaced them in D1360 — `trade-economy.md §3`.)*
- **(A, recommended) Numbers in worth**, Banished's columns: *Worth* on the boat's side, *Worth* on yours, a total under each, and
  *Trade* lights only when what you give covers what you take. The tooltip on a number says why (*"Willowdale is short of
  firewood: worth 2 each, not 1"*). Rates move only at the season's turn, so the numbers hold while a boat is in.
- **(B) Words only** (*"3 firewood buys 1 stone"*), as the region window says them today, and a verdict line instead of totals.
- ⚠️ **Flagged (§1.4, stories not spreadsheets):** (A) is the most spreadsheet-like screen in the game. It is a screen he opens
  when a boat is in, every 2–3 years, not a loop he lives in — which is why Q1's (A) and Q2's (A) go together.

**Q4 — Inventory's *Desired*: what does it mean here?**
- **(A, recommended) It is today's *keep N*, named *Keep*:** the village keeps N, and the merchant carries the rest to the post for
  sale. Each row: the good, *Keep* (a spinner), *In the village*, *At the post*. *Sort* by name or by count, and the post's
  *% full* bar. Nothing in a save changes. ⛔ **Not a second stock limit** — the limits (what the village *makes up to*) stay in
  their own window; the tab's tooltip says the difference.
- **(B) Banished's meaning:** *Desired* = how many to put **at the post** for sale (N there, not N kept at home). Easier to read
  at the post, but every save's *keep N* would have to be turned round.
- ⭐ **Joe chose (B) in the end** (`trade-economy.md §4`, his *"All as recommended"*; built D1361): the column is *hold at post*,
  and every save's numbers are read the new way, said once at the load.
- ⭐ **Ask it to wait since D1364** (`trade-economy.md §7`): a button beside *Send the boat on*, lit while a boat is tied up — five
  days more a press, ten at most a visit, never so late it cannot be home before winter; the verdict line says until when.
- ⭐ **Beasts on the Trade tab since D1362** (`trade-economy.md §5`): the beasts aboard are rows of the boat's side, under its
  goods, picked like a good; the Beasts tab's standing orders stay for a boat that comes while the player is elsewhere.

**Q5 — Purchase: by category or by good?** Banished buys by category (*grains*, *meats*). Here every good is its own row
(data-driven), and the boat carries goods, not categories.
- **(A, recommended) By good, grouped under the goods list's headings** (food, materials, tools, clothing) — each row today's
  *buy up to M*. **No *Auto Purchase* dropdown**: an order of 0 is *never*, and an order stands until changed.
- **(B) By category**, with the category's goods bought in some order — new machinery, and *"why did it buy fish, not meat?"*
  would need an answer on screen.

**Q6 — Orders: what goes there?**
- **(A, recommended) The beasts** — *cattle: buy up to N*, *sheep: buy up to N*, a tile a kind (Banished's grid; the pictures
  the art lane's), each with its chance a boat carries them (*"about half the boats"*). Later kinds (pigs, hens, goats, 7F) are
  more tiles; so would seeds or anything else that comes only by boat.
- **(B) Requests to the next boat** — *"bring 20 iron"*, changing what the next boat carries (today it is chance, from what its
  neighbour has plenty of, D587 call 5). New machinery and a reversal of *"random assortment"*.

**Q7 — The header: the post's workers and *Work*?** **(A, recommended)** Yes — the card's staffing row (the merchant's seat,
*N of M*, the spinner) in the window's header on every tab, and *Work* opens nothing new: it is the card's *works / stands idle*
toggle. A locate button centres the map on the post. **(B)** Leave staffing on the card only.

**Q8 — Anything else from Banished's window?** Its tab icons, the *Sort* dropdown, and the window's size and look are the art
lane's once the tabs exist — the systems lane builds it in words first, the way every window here has gone.

## 4. If he answers all as recommended — the build, roughly (its own slice, after W10's notes merge)

1. The window re-laid in four tabs (Inventory, Trade, Purchase, Orders) over what exists; the header's staffing row; the probe.
2. The hand trade with a tied-up boat (Q1 A): the sim's `TradeByHand(boat, give, take)` — barter at the day's rates, conserved
   unit for unit, refused unless the give covers the take, saved and hashed through the boat's state; the log's line.
3. Measured on copies of his saves; a labelled save with a boat tied up.

Nothing of the caravan (W11): it rides on this window and waits behind it.

## 5. ✅ Slice 2, the sim half — the hand trade (specced D1074, built D1076, on `slice/trade-window`)

The coordinator, 2026-12-06: the art lane mocks the window's look for Joe to pick by eye (`specs/trade-window-art.md`, his words
*"Mock the trade window"*); **the window's drawing in `Main.*` waits for his pick**, and the half that needs no picture is built
first. Under Q1–Q7 as answered that half is small: *Keep* (Q4) is today's *keep N*, Purchase (Q5) today's *buy up to M*, Orders
(Q6) the beasts' order a kind, the header (Q7) the card's staffing row — all built. What is new is **Q1's hand trade**.

**5.1 What the Trade tab reads — `WhatTheBoatTrades()`**, null unless a boat is tied up at an open post:
- **Aboard** — each good left aboard (`GoodsLeftAboard`) that the neighbour asks a price for: the units, and its **ask** in worth.
- **For sale** — each good at the post that the village sells (*Keep* set) and the neighbour wants: the units there, and its
  **offer** in worth.
- Beasts are not rows here: they are bought on the Orders tab, where an order set while the boat is tied up already buys from
  it at once (D1051). One way to buy a beast, not two.

**5.2 `TradeByHand(give, take)`** — a player input, units a good on each side. ⛔ **Refused, saying why**, when:
1. no boat is tied up, or no post is open;
2. nothing is taken (a gift is not a trade), or a count is below none;
3. a good taken is not aboard in that number, or the neighbour asks nothing for it;
4. a good given is not at the post in that number, is not one the village sells (no *Keep* set), or the neighbour does not want it;
5. more is given than the boat's hold (`trade_boat_hold`) takes in one trade;
6. **what is given is worth less than what is taken** — each side at the day's rates, read once before anything moves (Q3 A:
   *Trade* lights only when the give covers the take);
7. what is taken would not fit at the post, counting the room the given goods leave — asked of the post's own rule ahead of
   time (`StoreBuilding.WouldHoldAll`: `RoomFor`, good by good in id order, as `Put` lands them), so nothing moves unless
   all of it lands.

Otherwise every unit moves at once and is conserved: the given goods leave the post into the neighbour's stock; the taken goods
leave what is aboard and the neighbour's stock, and land at the post (wool counted toward the wool coat, as off the docking).
**Worth given beyond the take is the boat's** — the verdict says so, as Banished's does not. One log line, the docking's shape:
*"The village traded by hand with the boat from Willowdale: gave 60 firewood and took 20 stone."*

**5.3 Saved and hashed** — nothing new: the post's store, what is left aboard and the neighbour's stock are all saved and
hashed already. No golden moves (no existing path changes).

**5.5 ✅ The post fills evenly (D1078, Joe's *"Yes, all three"*, relayed).** The art lane's mock, on a copy of
`w10-sheep-by-boat` with Willowdale's boat tied up, found the post full — 797 of its 800 meat — with eight goods sold: the
merchant carried down the *first* good in id order above its keep, and meat's surplus never ran out. Now he carries the
good **the post holds least of** (the first in id order among equals; `SimWorld.GoodToSell`), so the Trade tab has every
good the village sells to offer. ⚠️ Trading goldens may move — each proved.

**5.6 ✅ A good no boat brings — one copy of the words (D1079, Joe: *"(a), keep today's wording for now"*).** The order's
warning was already built: *"No neighbour on the river makes hay, so no boat will bring it — the order waits for carts."*
(only the overland neighbour makes hay, and its trade waits for carts, W11). `SimWorld.NoBoatBrings(goods)` is now that
sentence's one copy — the warning when the order is set, and the order's row in the window (until D1079 the window
wrote its own, shorter).

**5.4 ✅ A correction to Q3 — Joe's call (A), D1077.** Q3's recommendation said *"Rates move only at the season's turn, so the numbers hold
while a boat is in."* **That was wrong.** A rate is the good's worth times how short the neighbour is of it, and every trade
changes what the neighbour holds — the docking's settle already did. So a second hand trade the same visit sees the rates the
first one left: sell Willowdale 60 firewood and it is less short of firewood, and offers less for the next. The build reads the
rates once a trade, before anything moves (the docking's rule). ⏸️ **His call:** *(A)* leave it so — the rates answer what he
trades, and the tooltip says why; or *(B)* hold the visit's rates fixed from the docking to its leaving — a new saved fact on
the boat.

✅ **(A), at Joe's word** (*"Yes, all three"*, typed in the coordinator's session 2026-12-06, to *"Take the meat fix, the
hay warning and moving prices (A) as recommended?"*; D1077): the rates move within a visit — a second hand trade sees the
rates the first left — and the Trade tab's tooltip says why (the window's, when it is drawn). Nothing to build: it is
what `TradeByHand` does. No new saved fact.

## 6. ✅ Slice 2, the window — A, the ledger (Joe's pick; specced and built D1080, on `slice/trade-window`)

**His words**, typed in the art session 2026-12-06 17:06, relayed by the coordinator: *"Go with version A Rename tabs Keep ·
Trade · Buy in · Beasts, whole-number prices - but it looks like this was not a real issue A tick beside the keep number
include beast pictures"* — T1–T5 of `specs/trade-window-art.md` (on `art`, A416–A418), mock A at
`D:\Projects\brushes\trade-window\out5\a0.png`–`a3.png`. Built in `Main.PostWindow.cs`; the probe's `post:` line poses and
drives it (`Main.Trade.cs`).

**6.1 The frame (every tab).** The head: a grip, the post's name, its merchants' **− N of M +** (the card's own, Q7 —
`SetStaffing`, as `ChangeStaffingOf`), the card's word on it — **works** or **stands idle**, its reason in the tooltip
(`IdleNote`; the mock's *Work* is the card's status: the sim has no switch that closes a workplace, and none is added here),
⌖ to centre the map on the post, *The region*, *Card*, ✕. Four tabs, a word each: **Keep · Trade · Buy in · Beasts** (T2);
the window opens on Keep. Under the tabs, on every one, the last order's refusal or warning. **860 wide** (1070 with D664's
three columns of dropdowns); the tallest any tab stands stays **560** (D597); a list scrolls past **seven whole rows of goods**, its column heads besides (D662; whole rows since D1091 — a 256-pixel cap showed six and half a seventh, cut through its number box). ⭐ **It opens beside the card where there is room, moved in until all of it — its measured width, 560 tall, a margin each way — is inside the game (D1083):** on Joe's 1,441-wide game the 868-wide window had run 120 past the right edge.

**6.2 Keep** (Q4 A, T4). Two columns of every known good: the good, **a tick**, its **Sell above** number, *Village*, *At
post*. Under them the post's store, *"The post holds N of M."*, then today's region lines and the post's sentence (they
moved here from the window's head; *The region* stays a button in it). ⭐ **T4 — the tick is today's keep order:** unticked,
the good has no keep order and is never sold (`SetTradeKeep(goods, null)`); ticked, the number is what the village keeps
and the rest is sold (`SetTradeKeep(goods, N)`) — **0 still sells all**. No new sim state: the number shown while the tick
is off is the window's own memory for the session (the last one set, else 0), so ticking it again sells above what it
said. A good the post is set to buy cannot be ticked — its tick is disabled and its row faint (bought or sold, not both;
the sim refuses it too, in today's words).

**6.3 Trade** (§5). The boat's line (`SayWhenTheBoatIsDue`, and what it carries) and **Send the boat on**. Two tables side by
side — the boat's *Aboard · Good · Worth · Take* and the post's *At post · Good · Worth · Give* (`WhatTheBoatTrades`) — each
a total under it; **Worth in the sim's own whole numbers** (T3 A). Under them, the trade in words — *"6 firewood for 2 iron:
worth 600 for 600. Ashford would take it."*, green; short of the take, *"… would not — give N more worth."*, in the
stopped colour — and **Trade**, lit only when the give covers the take (`TradeByHand` decides; the words say beforehand what
it will). The picks clear when a trade goes through. The tab's tooltip says the rates move within a visit (§5.4 A). With
no boat tied up the tables and their totals are hidden, and the words say why (D1091): the boat on the river, *"The boat is
not tied up yet — trade when it is."*; none, *"No boat is tied up at the post — trade when one is."* (until D1091 the
empty tables showed under *"Nothing aboard to trade for."*, beneath a line listing what was aboard). Tied up with nothing
left aboard, *"Nothing aboard to trade for."* ⚠️ **The mock's Trade tab lists a sheep
aboard; §5.1 keeps beasts on the Beasts tab** (one way to buy a beast — an order set while the boat is tied up buys at
once, D1051). Drawn per §5.1; flagged to Joe.

**6.4 Buy in** (Q5 A). Three columns of every known good, a number a good — **0 is never** (it clears the order) — and
*Held*. A good no boat brings is faint; when its order is set, a **⚠** on its row carries **`NoBoatBrings`'s words** as its
tooltip, and the words stand in full at the tab's foot (D1079, Joe's *"(a), keep today's wording for now"* — a sentence of
~110 characters does not fit a row in three columns). A good the village sells (*Keep* ticked) is faint and its number
locked: bought or sold, not both.

**6.5 Beasts** (Q6 A, T5). A tile a kind: its picture — **the art lane's cow and sheep** (`textures/ui/icons/beasts/`, on
`art`), and until that merges the barn's — its name, *buy up to N* (the tick and the number, `SetTradeBuyHead`), *"N head
kept"* (`SimWorld.HeadKept`, made public for it — read-only) and how often a boat carries them (`BoatChancePercent`).

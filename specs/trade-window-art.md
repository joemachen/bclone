# Spec: The trading post's window — its look, mocked three ways

> **Status: ✅ JOE'S CALLS IN — ALL FIVE AS RECOMMENDED (A418, 2026-12-06, typed in the art session); THE BEASTS' PICTURES PAINTED ON
> `art` (A418, `textures/ui/icons/beasts/`). THE WINDOW BUILT BY THE SYSTEMS LANE (D1074–D1082); THE PICTURES MERGED INTO `main` (A420).** *(Read "✍️ MOCKED … ⏸️ JOE'S
> PICK BY EYE" until A418.)* Asked by the coordinator from Joe's *"Mock the trade window"* (typed in the coordinator's session, 2026-12-06).
> The window's code (`Main.PostWindow.cs`, `Main.cs`, the cards) and the hand trade are the **systems lane's**, its slice after
> `trade-window.md` (Q1–Q7 as recommended, D1057); it builds the window to whichever look he picks here.
>
> Neighbours: `trade-window.md` (what each tab holds — the systems spec, its §0–§4), `trade.md` (the post, the boat, the
> standing orders), `hud.md` (windows), `ui-look.md`-era calls on parchment (A101–A120).

## 0. His words, and what this is

His note of 2026-12-05: *"rebuild the trade window structure to mirror the screenshots attached (from banished)"*
(`D:\Projects\brushes\w10-play-notes\1.png`–`4.png`: Inventory, Trade, Purchase, Orders; a worker count and *Work* in the
header). His answers to the systems questions are `trade-window.md §3` (all as recommended). This spec is only the **look**:
Kith's parchment, fonts, icons and goods palette, laid over Banished's structure. ⛔ Banished's art is not copied —
its screenshots are the structure only.

## 1. How the mocks were made

In the game itself, not drawn: a scratch copy of `art` (`D:\Projects\brushes\trade-window\build`, never committed) with one
scratch file, `Main.TradeMock.cs`, that builds each tab from the game's own controls and skin (`UiLook.Card`, the labels,
the goods icons, the spin boxes), reading the numbers from the sim. ⭐ **Every number is real**: a copy of his
`w10-sheep-by-boat` (*93 people; Willowdale's boat sailing in*) run at 4× until the boat tied up, then paused — the
standing orders had settled at the docking. Rendered at **2560 × 1440, his screen**, UI at 100 %.

The one invented thing is the **example trade** on each Trade tab: the two goods the village holds least of, all of what is
aboard (15 ale, 227 barley), and one sheep — paid in meat from the post until it covers (184 meat). A real trade would be his.

**Sheets** (`D:\Projects\brushes\trade-window\`): `trade_window_pick.jpg` (the three Trade tabs side by side),
`trade_window_a.jpg`, `trade_window_b.jpg`, `trade_window_c.jpg` (each direction's four tabs). The renders are `out5\`.

## 2. The three directions

Common to all three: the header — the post's picture, its name, the merchant's mark and **− 1 of 1 +** (the card's staffing,
Q7), **Work** (the card's works / stands idle), ⌖ to centre the map, ✕; four tabs, each a word with an icon; the boat's line
in the game's own words (`SayWhenTheBoatIsDue`); a verdict under the trade **in words**, green when what is given covers what
is taken, red when it does not (*"184 meat for 15 ale, 227 barley, 1 sheep: worth 368 for 366.08. Willowdale would take
it."*); **Trade** lit only when it covers; **Send the boat on** (= Banished's *Dismiss*).

- **A — The ledger (⭐ recommended).** Banished's tables on Kith's paper. *Inventory*: two columns of goods, each row the
  good, a tick and its *Sell above* number (today's *keep N*, Q4), *Village*, *At post*; *Sort*; the post store's fill.
  *Trade*: the boat's side (*Aboard · Good · Worth · Take*) beside the post's (*At post · Good · Worth · Give*), a total under
  each, lists scrolling past eight rows. *Purchase*: three columns under the goods list's headings (food, materials, fuel,
  tools and clothing), a number a good, **0 is never** (Q5), *Held*; a good no boat brings is faint. *Orders*: a tile a beast
  (Banished's grid), its *buy up to*, the head the village keeps and how often a boat carries them; one faint tile for the
  kinds to come.
- **B — The merchant's book.** Sentences, not tables: only goods with an order get a row (*"Firewood: keep [672] sell the
  rest — 1,188 in the village, 0 at the post"*), the rest one line of names and a *Sell another good…* button. *Trade* in
  phrases (*"[227] of 227 barley, 1.04 each"*). The tabs in plain words: **Keep · Barter · Buy in · Beasts**. The least like
  a spreadsheet, and the shortest window on three tabs — but a good with no order is a click further away.
- **C — The stall.** A tile a good everywhere — Banished's *Orders* grid on every tab: the picture, the name, the figure, the
  number to set. The most pictorial; the widest (780–834) and the one that scrolls soonest (three rows of tiles).

**Why A:** it is what he asked for — Banished's structure — and the Trade tab is a comparison, which columns do best; it
keeps every tab within the window's limits (§4 F2) with the fewest scrolls; and B's best part, the verdict in words, is in it.

## 3. ✅ Joe's calls — all five as recommended (A418)

His words, typed in the art session: *"Go with version A / Rename tabs Keep · Trade · Buy in · Beasts, / whole-number prices - but it looks like this was not a real issue / A tick beside the keep number / include beast pictures"*. So: **T1 A, the ledger; T2 Keep · Trade · Buy in · Beasts; T3 (A), the
sim's own whole numbers** (firewood 100, barley 104, a sheep about 10,000 — no sim change, as A417 found); **T4 a tick beside
the keep number; T5 a cow and a sheep painted** (§5). The calls as put to him:

**T1 — Which look?** ⭐ **A, the ledger**; B, the merchant's book; C, the stall. (Mixing is fine: e.g. A with B's tab names.)

**T2 — The tabs' names.** Banished's say little here: *Inventory* holds the keep orders, not the post's stock, and *Orders*
holds only the beasts. ⭐ **Say what is there: Keep · Trade · Buy in · Beasts.** Or keep Banished's: Inventory · Trade ·
Purchase · Orders.

**T3 — Prices: the sim's own whole numbers, or a good's base worth?** *(Corrected, A417: the first wording called (A) a
change to the sim's rates. It is not — the sim's prices are whole numbers already.)* The sim prices a good in **hundredths of
its base worth**: barley's base worth is 1, Willowdale is 4 % short of it, so it asks **104** (`SimWorld.AskOf` =
`trade_worth` × 100 × how short, ÷ 100); a sheep (worth 100) asks about **10,000**. The mocks divided by 100 to show *1.04* and a
total of *366.08* — that was the mock, not the sim. ⭐ **(A) Show the sim's own numbers** — firewood 100, barley 104, a sheep
10,000: whole, and every row × count adds up exactly to the total. No sim change; nothing moves. **(B) A good's base worth** —
barley 1.04, as the mocks show it: smaller numbers, but hundredths on screen. (Rounding (B) to whole numbers would leave the
rows not adding up to the total, so it is not offered.)

**T4 — "Not for sale" is not "keep 0".** Today a good with no keep order is never sold; *keep 0* sells every one. Banished's
*Desired* has only the number. ⭐ **A tick beside the number** (A and C draw it): unticked, never sold; ticked, the number is
what the village keeps. B needs none — a good is listed only once it is for sale.

**T5 — The beasts' pictures.** The Orders tiles show the barn's picture for both kinds. ⭐ **The art lane paints a cow and a
sheep** in the goods icons' style (their owed versions too), if he picks a tile grid (A or C). With B's sentences they are
optional.

## 4. Flags — what the mocks show that the spec does not settle

- **F1 — The spreadsheet worry (§1.4 *stories not spreadsheets*, `trade-window.md` Q3).** A's Trade tab is the most
  table-like screen in the game — the mocks bear Q3's warning out. What softens it, drawn: the verdict in words under the
  totals; only what the neighbour wants on the give side; the tab used when a boat is in, every two to three years.
- **F2 — The window's size.** Kith draws its UI at **1.78×** on his 2560 × 1440 screen, so these 760-wide windows are about
  **half his screen** (Banished's is about a third); today's post window is 1,070 wide. Every tab here keeps to **560 tall**
  (the post window's limit since D597) by scrolling long lists (D662's way): A's Trade lists past eight rows, C's tiles past
  three rows.
- **F3 — Found in his save, for the systems lane (not the look):** the post's store is **full, 800 of 800 — 797 of it meat**.
  The village sells eight goods, yet only meat (and 3 logs) reached the post; firewood, fish, iron, leather, stone and wheat
  stand at 0 there. A's *Inventory* makes it plain at a glance; whether one good should be able to fill the post is a
  systems question. Also: an order to **buy up to 500 hay** that no boat brings (today's window says so only in a tooltip;
  A's *Purchase* shows it in red with a line).
- **F4 — Nothing new for the sim** beyond what `trade-window.md` already builds (the hand trade, Q1). *(Until A417 this said "except T3's (A)" — wrongly: neither T3 answer changes the sim.)*

## 5. After his pick

The systems lane builds the window to it (its own slice). The art lane's part, only if picked: the beasts' pictures (T5),
the tab icons if he wants others (the mocks use the warehouse, the merchant's scales, the handcart and the barn), and a look
over the built window on his screen before it merges.

**✅ The beasts' pictures, painted (A418):** `textures/ui/icons/beasts/cattle.png` and `sheep.png` — the icon pipeline's woodcut
(`p3_icons.jsx`, a new set `beasts`, ink line, flat colour, the shade side hatched), side-on, facing left:
the cow cream `#e6dcc4` with `#7a5034` patches, light horns and dark hooves; the sheep a white fleece `#f1ece0` in curls
with a black face and legs `#2e2620`. 80 × 80 masters, 20 logical, mipmapped. ⭐ **For the systems lane:** a tile finds its
picture by the animal's name — `UiIcons.Find("beasts", animal.Name)` (`cattle`, `sheep`); a later kind gets its picture the same
way, and the probe's `ui icons:` line asks for one for every kind in the data.

**✅ Seen in the built window (A419):** `main` merged into `art` (the ledger, D1074–D1082); the window's Beasts tab already asks
for `beasts/<plural>` (`Main.PostWindow.cs`, *cattle*, *sheep* — the same as the names) and shows the cow and the sheep in
place of the barn, photographed on his `w10-sheep-by-boat` at 2560 × 1440 (`D:\Projects\brushes\trade-window\out6\`). ⭐ Merged into
`main` at his *"Merge"* (A420, `d8467edc`); ⬆️ pushed at his *"Push main"* (A421); the barn is gone from `main` too. ⚠️ **Found there, for the systems lane:** at 2560 × 1440 the window opens
at x ≈ 693 of 1,441 logical and is ≈ 868 wide, so its right ≈ 120 run off the screen — the header's region words and the
end of the Keep tab's neighbour lines; the mocks were 760.

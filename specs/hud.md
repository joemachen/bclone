# Spec: The HUD — give the map back

> ⭐ **The oak is the only look (A628):** where this names `ParchmentLook`, read `OakLook.Base.cs` and `Inks.cs`; a held button's swash (`underline-lapis`) is a held plaque; the strip's slip is the top boards (`alternate-ui.md`).
>
> **Status: ✅ BUILT ON `slice/hud` (D873–D882), APPROVED AND MERGED AND PUSHED (D884–D885); HIS PLAY NOTES SINCE MERGED (D888, D902, D1001).** ⛔ **The valley's window, the minimap, removed from the game and the Menu at Joe's word (D1379, 2026-12-23: *"remove 'the valley' mini map function from the game and from the menu"*) — merged into `main` at his *"Yes, merge"* (D1380), not pushed; the log heads the right column.** *(Read "on `slice/no-minimap`, not merged" until D1380.)* ✅ **§8.3a, the new mark on a card's dropdown, built (D1300) and merged into `main`, not pushed (D1301).** *(Read "🔨 … unmerged" until D1301.)* ✅ **The smithy's *Forges:* added, iron tools from the first smithy (D1306), merged into `main`, not pushed (D1307).** *(Read "🔨 … on `slice/forge-new`" until D1307.)* *(Read "NOTHING BUILT" in the line below as this spec's head until D1220, Phase 6's gate.)* **History:** ✍️ SPECCED AND MOCKED ON `art` (A207–A215, 2026-11-23); NOTHING BUILT. ✅ JOE'S NINE CALLS ALL AS RECOMMENDED,
> AND THE WINDOWS' BUTTONS A COLUMN (A215: *"stack the window buttons as a narrow column"*, *"agree on the 9 calls"*).**
> ✅ **§6.3, what a good on the strip says under the pointer (D1383) — built on `slice/hollowmere-notes`, not merged.**
> ✅ **The art lane's controls painted and in on `art` (A216, Joe: *"Yes, paint them"*; the pinned pin too, A217: *"Yes, paint
> it"*), not wired** (§8.3).
> ✅ Merged into `main` at his word (A218, *"Merge art"*). ✅ **All nine steps of §14 built on `slice/hud` (D873–D882,
> 2026-11-23)** — the line below each step in §14 says what was built, and where the build met something the spec did not
> foresee (the strip wraps at Joe's word, D877; a real founding is two lines at 1,280, D878). 📏 **At rest: 18.6 %** of a
> 2560 × 1440 screen with the debug dev bar, ≈ 17.6 % without (D883; §16 item 2 asks 16 — the tool bar's 20 px icons are the
> difference, Joe's call). ✅ Joe approved it, the bar's size
> included (D884, *"approved"*). ✅ Merged into `main` and pushed
> at his word (D885, `592c754`). ✅ **Call 1 reversed by Joe's play (D887, merged into `main` at his word, D888):** a trade has a
> Professions row from the day its building can be built (§9.2); at rest on Day 1 that is about 4 points more of the screen. 🔨 **Joe's second batch of play notes (D893–D900), merged (D902), unplayed:** a category new with its building (§8.3), the column moveable (§9.3), the log's kin line (§9.4), Professions sorted (§9.5), a Buildings window (§9.6). ✅ **Joe's play notes of 2026-11-30 (D998, §17), played (D1000) and merged into `main` at his word (D1001, `1b8ade8b`):** Menu on the bar and the windows' words its flyout (the column out of the corner), Paint land in Homes, the strip held at its tallest, a card's height held. The build
> is its own **systems slice** (`slice/library-borrowing`, which it waited on, merged as D871): every bar, window and panel below is drawn in
> `Main.cs` and its partials, which are the systems lane's (HANDOFF's art table; D842). The art lane's share is two
> repainted controls (§8.3) and the mocks. Owner: Joe + Claude Code. Format per `METHODOLOGY.md §2`.
> ⭐ **Joe's walk of 2026-12-14 (D1223): a moment answered Good, Heeded or So be it, and a warning the player can be told no more of — built on `slice/phase-6-gate`, unmerged (§18).**
> ✅ **§9.7, no window taller than the game's window — built (D1260 the Stores, D1262 every window and card), merged into `main` at Joe's word (D1261, D1263), pushed. ⭐ And none over the build bar — built (A633, 2026-12-25), merged and pushed (`0a2f3f74`, A635). ⭐ Nor over the top boards where there is room under them — built (A636, 2026-12-25), merged and pushed (`b9b0fbaf`).**
> ✅ **§9.8, the goods in groups — an *All* and a toggle a group on every store's card, the same groups on the Stores list, the
> trading post's Keep and Buy in, and *more ▾* — built (D1272), merged into `main` at Joe's word (D1273), pushed.**
>
> **Input:** Joe's outside review, `Kith HUD and information architecture proposal.md` and its `.jpg`, untracked in the main
> checkout's root and never committed. It was written from two screenshots; this spec is what survived reading it against
> the code and the log, and Joe's calls on the conflicts (A207, quoted there in full).
>
> **Mocks** (outside git, `D:\Projects\brushes\ui\hud\`): `hud_before_after.jpg` (today against at rest), `hud_at_rest.png`,
> `hud_flyout.png` (Food open), `hud_details.png` (the food figure hovered, a newly learned category and building, a
> brush in hand). Built on the game's own capture of a new village at 2560 × 1440 and the default size
> (`render_hud.gd`, `run_hud.sh`, a fresh `APPDATA` so the settings are the defaults); the minimap and the log are the real
> windows cut from that capture, everything else is the game's painted sheets, icons and fonts (`mock_hud.py`).
>
> *(Read "not pushed" until D1282: every commit above is on `origin/main`, which reached `9d170821` on 2026-12-17.)*
> *(Read "not pushed" until D1308: every commit above is on `origin/main`, which reached `5195c89b` on 2026-12-18.)*

---

## 1. Goal

**Give the map back without hiding anything a decision needs.** On a new village today the HUD covers **40 %** of a
2560 × 1440 screen at the default size — measured, not guessed: the pixels that change when `H` hides the HUD
(`mock_hud.py`; the proposal's eyeball 40 % was right). Most of it says zero: nine of ten goods, three of five
headcounts, eight Professions rows at 0 / 0, three greyed categories. **At rest, as specced here, it covers about 15 %**
(15.1 % in the mock, 16.0 % with the dev bar a debug build adds).

## 2. Which pillars and non-negotiables this serves

- **§1.1 Legibility, hardest — and it cuts both ways.** A zero is information only when it is a surprise. Nine zeros on
  Day 1 are noise that hides the one number that matters. ⛔ **But nothing leaves *reach*:** every good the village
  knows stays in `more ▾` with its zero (D502 still hides what it does not know), every window is one click on the
  windows' column, every hotkey is in its button's tooltip. *Hidden from the front, never from the player.*
- **§1.2 Meditative pace.** Fewer windows open is less to manage; flyouts open on a click, never on a hover.
- **§1.6 Traceable over clever.** The food figure is one existing sim number (`FoodTheVillageHolds`) and one division by
  the village's own eating, both in its tooltip — never a forecast.
- **D103, a feature the player cannot reach does not exist** — the windows' column is how a closed window stays reachable.

## 3. What is there today (read off `art` at `58f3dc3`)

| Region | Built at | What it holds |
|---|---|---|
| Top bars | `BuildTopBars` `Main.cs:4674`; boxes `BuildResourcesBox` 4711, `BuildVillagersBox` 4894 | Goods in two fixed rows (`BarRows` 4703: forage, wheat, fish, meat / logs, firewood, stone, iron, stone tools), zeros shown, `more ▾` for the rest (4811). Villagers, adults, children, students, elders; *name · date · households*; the unhoused count (faint until there is nowhere to build, 3453, D568/D571) and the nomads tick (4944, D572) |
| Frame readout | `_frameCounter` `Main.cs:9245`, debug builds only (9240) | fps and frame timings, two lines under the top bar |
| The control bar | `BuildControlPanel` 6081 | Row 1: Pause, 1×–20×, PAUSED, Skip 1y / 10y (`AddTheSkipControls` 9294, `OS.IsDebugBuild` only), Centre on village, Settings, (Records, Lore), BUILD / REMOVAL / HARVEST, Cancel. Row 2: *Show:* All … Other (greyed when empty, D396), the tab's note, *Brush: square*. Row 3: the strip (`BuildTheStrip` 8289). Row 4: the hotkey line |
| Windows | `Floating` 6627 / `Dress` 6908; defaults `ArrangeDefaults` 6519 | Open on a new game: **The village** (roster), **Professions** (D484), **The valley**, **Village log**. Closed: Stock limits, Build queue, Lore (opens on the first unlock), Settings. What's here on selection. Shown, fold and place saved (D504) |
| UI size | `PlayerSettings.cs:47–56` (in `Kith.Sim`) | 55–115 %, step 5, default 75; applied as `Control.Scale` per floater (6317); saved `"ui_scale_percent"` with `"version": 1` |
| Colours | `ParchmentLook.cs:46` | `held` and `stopped` are both `RubricInk`; every pressed button's font and swash is rubric (277–290); a ticked box is a red wax seal (296–303) |
| Numbers | `Amount()` 4981 → `Body()` 9423 | Grenze Gotisch, old-style figures — its 0 reads *o* |

**The probe today:** `bar height:` checks the bar is one height across every tab and filter (spread ≤ 1 px) — ⚠️ **the
number 183 is written only in `CLAUDE.md`; no code asserts it.** `filters:` wants Knowledge, Civic and Other greyed at the
founding. `bars:` poses every cell at `+12,345`. `windows:` wants Professions shown and unfolded (D484).

## 4. What is settled

| Call | Who | What it changes | Entry |
|---|---|---|---|
| The bar may hide a good: a good at zero leaves the front | Joe (*"the bar can hide goods. lets proceed and we can iterate if i hate it"*) | D378's *"the bar never hides a good"* | A208 |
| A food total on the strip again: food in storage, not the larders | Joe (*"yes, do a food total again"*) | D410 (2), *"no total anywhere"* | A209 |
| Categories with nothing earned are hidden; a newly learned category or building is marked until clicked | Joe (*"hide them. and highlight newly unlocked categories and buildings until they are clicked on"*) | D396 (5), *"disabled, never hidden"* | A210 |
| The roster starts closed; the log and Professions stay on screen | Joe (*"Close the roster by default"*, *"Keep the village log properly visible, keep professions on screen somehow"*) | the roster's open default; the proposal's *nothing open* refused | A211 |
| 20×, Skip 1y and Skip 10y in their own floating dev bar | Joe | D254's 20× leaves release builds | A212 |
| What is 75 % today is 100 % | Joe (*"what I use as 75% should be 100% size going forward"*) | D305's numbers | A213 |
| The nomads switch stays on the strip | Joe (*"keep nomads toggle in top bar"*) | nothing — D572 stands | A207 |
| The unhoused count stays calm | Joe (*"its not super important"*) | nothing — D568/D571 stand | A207 |
| Speed beside the date; tools apart from buildings; hotkeys into tooltips; brush shape only while a brush is held; categories as flyouts; red for warnings, lapis for selected and on; a food runway (firewood later); the log never a ticker; the founding line; lining figures | the coordinator's view, *"i agree with you mostly"* | §5–§11 | A207 |

## 5. At rest

| Region | Where | Holds | Shown |
|---|---|---|---|
| **The strip** | top left, one row | the season's icon, the village's name, the date · Pause and the speeds · food and runway, then each good the stores hold, `more ▾` · villagers, households, the unhoused · the nomads switch | always |
| **Dev bar** | floating, right of the strip by default | 20×, Skip 1y, Skip 10y; the frame readout | **debug builds only** |
| ~~**The valley**~~ | — | ~~the minimap~~ — removed at Joe's word (D1379, 2026-12-23: *"remove 'the valley' mini map function from the game and from the menu"*) | — |
| **Village log** | top right, the right column's head since the minimap went (D1379; under it until then) — its 190 px list, its seven filters | the stories | open by default |
| **Professions** | top left, under the strip | able adults (and how many are asked for, while that is more: `professions.md §3.0a`, D1329) and labourers, then a row for each trade whose building can be built (§9.2, D887; *a trade with a workplace* until then) | open by default |
| **The windows' column** | bottom-left corner, one word a line | Centre · People · Professions · Buildings · Stores · Build queue · Lore · Village log · Chronicle · Settings (D1286: the windows' own titles) (Records once the hall stands), under a grip (§9.3, D897) | always |
| **The tool bar** | bottom centre | the categories with anything earned, then Paint land, Move, Remove ▴, Harvest ▴ | always |
| **A flyout** | above the tool bar, over its button | one category's buildings, or Remove's / Harvest's tools | while open |
| **Tool options** | beside the tool bar | Brush: square · round, and *Esc* to put the tool down | while a tool is in hand |

## 6. The strip

One `slip-long` sheet, one row (`hud_at_rest.png`). Its order, left to right:

1. **The season's icon, the name (Metamorphous), the date** — *Stonebridge · Day 1, Spring, Year 1*. Households move to §6.4.
2. **Time.** *Pause* — reading **Paused**, held in lapis, while paused, so the PAUSED label goes — then **1× 2× 4× 10×**, the
   chosen speed held in lapis (it is what play resumes at). 20× is the dev bar's (§7). Keys 1–4 as today; key 5 is the
   dev bar's too.
3. **Food** (§6.1), then **each good the stores hold**, in `BarRows`' order with the food goods taken out (§6.2), then `more ▾`.
4. **People:** *4 villagers · 2 households*; *children*, *students* and *elders* only when there are any; *adults* only when
   another kind is shown (alone it restates *villagers*); then the unhoused count exactly as D568/D571 (faint until there is
   nowhere left to build, then ink with the tooltip).
5. **The nomads switch** (D572), at the strip's right end: the seal and *nomads may come*, words in ink, the seal lapis (§10). ⛔ The box itself is on the bar — D1101 dropped it by accident when it added the chip, and it was off the screen until D1158 (Joe's Willowdale note 1); the probe's `nomads:` line now asks that it is in the strip and shown before it drives it. ⭐ Beside it, while a band is coming and not yet greeted (D1101, `nomads.md §4.3c`), **the band's chip** — *"Nomads on the road — welcome them"*, then *"Nomads wait by the cart — welcome them"* — which greets them when pressed, as a click on any of them does; hidden otherwise.

The strip's goods and headcounts come and go, so its width moves. ⛔ **The strip never runs under the right column** (*"under the minimap"* until D1379): `bars:`
poses every good and every headcount at `+12,345` (as today) and the strip must end left of the right column at 1280
logical wide and 100 % (§12). *(Read "never wraps and never runs under" until D877:)* ⭐ **It wraps a whole group onto a
second line only when one line would reach the right column** (Joe, D877: *"Wrap to two lines"*) — D876 measured a busy
village's one line at ≈ 2,060 logical px against 1,238 of room at 16:10 (≈ 1,336 measured against the right column's
drawn edge); a new village is one line. The left column starts below where two lines would end, so a wrap covers nothing.

### 6.1 The food figure

**The number is `SimWorld.FoodTheVillageHolds()`** (`SimWorld.cs:1116`): every store that holds food — the cart,
granaries, warehouses, piles, markets — plus the food waiting in the workplaces and armfuls. **Larders are excluded by
construction** (its own remark, 951–955: *"a household's larder is food already distributed"*). That is Joe's
*"all food in storage (excluding food in larders)"* to the letter, and it is his own definition from D394: *"what is in
storage, in transit to storage and in markets — what is available to villagers outside of their home storage"*. It is
also what the birth gate, the quota and the food stock limit read, so **the strip and the sim cannot disagree.**
`FoodInGranaries()` was the other candidate; it misses the huts' buffers and is named for a building it no longer means.

**The runway:** *lasts N seasons* beside it, muted. `seasons = ⌊ food × 4 ÷ (adults × AdultFoodPerYear + children ×
ChildFoodPerYear) ⌋` (`VillageEconomy.cs:75, 79`; a child as the meal charges them). Over 8 seasons it reads in years
(*lasts 3 years*), over 10 years *lasts over 10 years*. **It cannot jitter:** it is computed from the headcount and the
stores, not a measured rate, so it moves only when food or a person does. ⚠️ **It is "if nothing more comes in"** — no
harvest, no foraging — and its tooltip says so; a forecast would be the black box §1.1 refuses.

*At the founding:* 1,200 ÷ (4 × 168 a year) = 1.79 years → **lasts 7 seasons**.

**Its tooltip** (`hud_details.png`; ⭐ since D1383 *Food* heads it and the whole cell answers, §6.3): the total and what it counts in words; *on the shelves* (`FoodInGranaries`) and
*waiting in the huts* (`FoodWaitingInHuts`) when both are non-zero; each kind of food the village holds; *in the
larders* (`FoodInLarders`), named and **not counted**; and the runway's sum in words.

**When it warns** is call 3 (§13). Until Joe answers it never turns red: D410 removed the strip's shortage amber at his
word and this spec does not put it back unasked.

### 6.2 Which goods are on the front

- **Food goods fold into the total** — every `Edible` good (forage, fish, meat, wheat, barley, bread). They are in the food
  figure's tooltip and in `more ▾`. *(Call 4.)*
- **Every other good shows while the stores hold any of it** — or while the village is short of it by the sim's own
  reckoning (the amber `ShowShortfall` already gives firewood, logs, tools and handcarts), or while its met stock limit
  shows the ⚠ (D409). ⛔ **A shortage never hides**: firewood at 0 in a village that wants firewood stays on the front, amber.
- **`more ▾` keeps every good the village knows, zeros included** (D502's rule for what it does not know is unchanged).

### 6.3 What a good says under the pointer (D1383)

> ✅ **Built on `slice/hollowmere-notes`, not merged.** Joe: *"mousing over the food, logs, stone, tools, etc should show a tooltip
> with more info on that resource."* Until then only the number answered, with its two counts (D1286); the oak hides the good's name.

**The whole cell answers** — icon, number, word and badge — and every row of `more ▾`. In short plain lines, each left
out when it does not apply:

1. **The good's name**, in the heading face.
2. **In the stores**; on its own line, **held in all**, when that is more. A good kept at its hut (herbs, remedies) says where.
3. **On the ground, and why** (`WhyItLiesOnTheGround`).
4. **Your limit**, while it is not met. A limit over several goods names them.
5. **Who makes it**: a line a trade, *Foresters: 1 working of 2 seats* — Professions' count, of the workplaces set to this good
   (*Smiths: none making this now* when every smithy forges another tool; *no iron mine stands*). **Laborers** when painted ground
   gives it, with how many are at it. A good no trade makes says where it comes from.
6. **What it is for**, off the rows: building, mending, what it goes into, and how it is burnt, worn, carried, eaten or drunk.
7. **The shortage** (the amber's reason), then **the met limit** (the badge's reason), last.

- The words are the sim's (`SimWorld.SayTheGood`), the names the data's. No forecast. ⛔ Nothing the village cannot have yet is named (D1381).
- ⭐ **Composed when the pointer asks, never per frame** (`GoodsCell`, `GoodsTable`): the strip built a sentence a good every frame until D1383.
- The slip is the strip's text size, 340 wide at most, a long line wrapped. ⚠️ The engine's own tooltip wraps nothing and ignores the UI size.
- **Food** keeps §6.1's words under its name, in the same slip.
- The probe: `goods words:`.

## 7. The dev bar

A small floating sheet holding **20×**, **Skip 1y**, **Skip 10y** and the **frame readout** (the fps line under today's
top bar). **Built only when `OS.IsDebugBuild()`**, the gate `AddTheSkipControls` already uses (D254) — a release build
has no dev bar, no 20× and no key 5. Draggable, its place saved like any window's (D504); not on the windows' column and not
in Settings.

## 8. The tool bar

### 8.1 What it holds

One `band` sheet at the bottom centre, one row of buttons, **each an icon over its word** (`build-bar.md §2`: an
icon-only strip is a memory test):

- **The categories in today's order** — Works, Food, Resources, Storage & trade, Knowledge, Civic, Homes, Other — each shown
  only when something in it is earned (`AnythingEarnedIn`, today's grey-out rule made a hide, A210). **All goes**: with
  flyouts it would be the whole catalogue in one row, the flat list this replaces. A category's icon is its first building's
  painted icon *(call 9)*.
- **The tools:** **Paint land**, **Move**, **Remove ▴** (Demolish, ~~Take back~~ (⛔ D1000), Empty, Destroy) and **Harvest ▴** (Trees, Stone,
  Iron, All, Unmark). ⭐ **Since D998 (§17): Works … Homes | Move, Remove ▴, Harvest ▴ | Menu ▴** — Paint land in Homes' flyout,
  Menu the windows' words. **The BUILD / REMOVAL / HARVEST tabs go**: BUILD is the categories, the other two are the tools'
  flyouts. Their notes (*"taking a building back is a builder's job…"*) become the flyouts' tooltips.
- **Homes' flyout** holds the well, the *Build homes as* choices (Cabins …, D721) and *Rebuild older homes*. Paint land is a
  tool, not a building, so it sits with the tools. ⭐ **The well went to Civic (A376, Joe: *"Yes, Civic"*)**: since drought it
  waters the fields as well as the homes. Civic is shown from the founding now (the well is buildable from the first day), and
  Homes wears the cabin's picture, not the well's.

**Gone from the bar:** the speeds (§6), Skip (§7), *Centre on village* and *Settings* (the windows' column, §9.3), Cancel (§8.4),
the *Show:* row and the hotkey line (§8.4).

### 8.2 Flyouts

- **A click opens one** above its button, touching the bar; the button is held in lapis. It closes on picking from it,
  clicking the button again, Esc, right-click, or clicking the map. One open at a time. **Never on hover** (§1.2).
- A flyout is its own floater, **not part of the bar's height** — so the bar is one height in every state and its pin is
  simple (§12).
- It wraps to a second row before it leaves the screen (`HFlowContainer`, D242), and sits inside the window however near
  the edge its button is.

### 8.3 New, until clicked (A210)

When a category or a building becomes earned, it is marked **new**: its word in the rubric's red (`#7b2318`) and ⭐ **the title menu's
red stroke under it** (A272, `new-mark-red.md`; Joe: *"Gold badge on new items doesnt read"*, then *"2"*). It replaced the gold
word and the gold seal (A257, `gold-seal.md`), which had replaced D880's gold-leaf swash.
A category clears when its flyout is opened, a building when it is picked. *(Call 5.)*

⭐ **A category is new while a building inside it is new and not yet seen in its flyout** (Joe's play note 2, D894: *"new items main
categories should also highlight … until clicked"*; he answered the reading *"rest as you said"*). Until D894 it asked whether the
category had *ever* been opened, so the quarry lit and Resources, opened on the first day, did not. **The cottage and the manor
light Homes** the same way, and their *Build homes as* choice until it is chosen. The seal he asked for beside it was the art lane's,
built (A257) and replaced by the red stroke (A272) when he played it. ⚠️ **A building learned counts as known by the sim's gate, not only by the
bar's flags** — the seen set is taken while the bar is built, before the first refresh sets them, and a village opened from a save
without the section lit everything it had learned (found D894; his Millbrook's autosave holds it).

- **Not the owed medallion.** The medallion on a building's icon (A106; D103/D252) means *a free one is waiting* and keeps
  its meaning; *new* is a different fact.
- **Remembered per village, in the save, never hashed** — what the player has looked at is not a fact about the village
  (D335's line for derived state). A village loaded from an older save treats everything already earned as seen, so a load
  never lights the whole bar.
- ✅ **Painted by the art lane (A216)**, in `textures/ui/controls/`, not wired: `underline-lapis.png` and `underline-gold.png`
  (the swash of `ui-assets.md §3`, one stroke in three inks) and `checkbox-ticked-lapis.png` / `-lapis-disabled.png` (the
  seal in lapis wax, §10), and `pin-pinned-lapis.png` (a pinned card's pin, A217). **New names, not repaints of the red files**, so the game does not go half blue before the slice:
  step 1 points `ParchmentLook` at them, and gives a card's pin the painted pins (today it is still the `⌖` glyph,
  `Main.Cards.cs:413`, pressed in the theme's rubric — no painted pin is worn anywhere yet), and may then delete `checkbox-ticked*.png`,
  `pin-pinned.png` and `underline.png` if nothing else wears them. ✅ **Wired at step 1 (D874)**, and `ui colours:` checks each of the five loads at its master size with mipmaps.
  ⚠️ The main checkout had never imported them — the probe read *"does not load"* until `--import` ran (HANDOFF's trap).

### 8.3a New on a card's dropdown, until opened (D1300)

Joe, 2026-12-18, to the coordinator's reading (*"a marker on the dropdown, in the build bar's style, cleared the first time it is
opened, per kind of building, shown on old saves for options never opened"*): *"your reading of the drop down is right"*.

- **What lights it:** an option the village has *learned* on a workplace card's dropdown — the tailor's *Sews:* (wool coats), the
  brewery's *Brews:* (cider, perry, mead), the smokehouse's *Smokes:* (meat, pork, venison, boar, rabbit), a farm's or an
  orchard's *Grows:* (a crop a Lore node unlocks: barley). An item is learned when it is offered beyond the list's first — the
  row's own (leather coats, ale, fish) is never new — or, on *Grows:*, when a node unlocks it and it may now be sown.
- ⭐ **The smithy's *Forges:* since D1306** (Joe: *"From the first smithy"*): iron tools, beyond stone (the list's first), are
  marked from the day the first smithy stands until a smithy's list is opened. *(Not "when the mine is learned": the mine is learned
  by forging the first iron tool, so that mark would always come after the choice — D1302's report.)* ⭐ **An old save:** a smithy
  already set to iron tools has seen it — on a load, what each standing smithy forges, if not stone, counts as opened — so a save
  shows it once only while every smithy is still on stone. ⛔ **Not the workshop's *Makes:*:** handcarts only, from the first day.
  *(Until D1306 this bullet said neither list could be learned.)*
- **The mark is the bar's** (§8.3): the word in the rubric's red over the title menu's red stroke, on the dropdown itself.
- **Cleared when the player opens the dropdown**, and ⭐ **per kind of building**: opening one tailor's list clears it on every
  tailor's card, as picking a building clears it on the bar. Keyed `option:<building kind>:<item>`.
- ⛔ **Nothing is switched:** the mark says the option is there; choosing it is still the player's (wool stays manual, D1057).
- **Remembered in the save's view section** (`"options"`, beside `"seen"` and `"shown"`), never hashed (D335). ⚠️ **The reverse of
  the bar's rule for an older save:** a save without `"options"` has opened nothing, so an option it already knows shows the mark
  once — his current saves show it on the tailor's wool coats. A new village knows none of them, so nothing shows.
- **Guard:** the probe's `new options:` line — a card's *Grows:* plain before barley, marked on a copy of the village with barley
  learned (at the plain dropdown's height), cleared when opened, kept through the save, shown again for a section from before;
  and *Forges:* — iron tools marked at first, cleared and seen when opened, a smithy set to them has seen it, one on stone shows it.
  ⚠️ The load's own call is not reached by it (the posed workplace is no smithy; red 4 of D1306 scored zero) — D1306's window check
  on three of his saves is what covers it.

### 8.4 Cancel, the brush shape and the hotkeys

- **Cancel becomes Esc and right-click** (right-click already cancels building, demolish, move and empty; on a brush it
  takes back, D327). While a tool is in hand, **its options** sit beside the bar: the brush shape (*square · round*, still
  key B) for a brush, and an **Esc** button for every tool — so putting a tool down stays something the player can see.
- **The hotkey line goes into tooltips**: each button's tooltip ends with its key (*Pause — space*, *1× — 1*). The keys
  that have no button (WASD, the wheel, R, Tab, Home, C, H) go into a new *Keys* fold in Settings, one line each.

## 9. Windows

### 9.1 What opens on a new village

**Open:** The valley, Village log, Professions. **Closed:** the roster, Stock limits, Build queue, Settings; Lore as today
(it opens itself at the first unlock); What's here as today (on a selection). The proposal's *nothing open* is refused at
Joe's word: the log is where the game's stories are told, and Professions answers a new village's first question (D484).

⚠️ **A saved `"shown"` beats a default** (D504), and every settings file written since D504 holds the roster shown —
Joe's included. *(Call 6: recommended, the settings file's move to version 2 (§11) resets every window's shown state to
these defaults once, keeping places and folds.)*

### 9.2 Professions, kept on screen (call 1, reversed by D887)

⭐ **A trade has a row as soon as its building can be built, before one is placed, and none while the building is locked**
(Joe, 2026-11-24, on a new game that listed only Builder: *"a trade appears as soon as its building is available"*; said back
to him, *"correct"*). It is `TradeKnown`, the rule from before D878: the bar's own question, so the panel, the bar and a card's
*Keep at* list cannot disagree. Day 1 is eight rows: forager, forester, woodcutter, marketer, builder, farmer, fisher, hunter.
Its 360 px scroll (D842) is unchanged.

*(Void — what follows was call 1's answer, built as D878 and reversed by D887.)* Recommended **B**: the window as today, top left under the strip, with **a row for each trade that has a workplace
standing or being built, or anyone working it** — a zero row only means something once there is a seat. With none, it is
*Able adults · Labourers* and one line, *"A trade shows here once its building is raised or being built."*
(`hud_at_rest.png`). Its 360 px scroll (D842) is unchanged. **A** is today's table, eight rows at 0 / 0; **C** is the window
folded to its title by default.

### 9.3 The windows' column (A215)

⛔ **Out of the corner since D998 (§17): the same words are Menu's flyout on the tool bar** — the grip, the remembered place
and `column moves:` went with the corner. What follows is the column as it stood until then.

The bottom-left corner, one `sheet` of words (Metamorphous), **one a line**: **Centre, People, Professions, Stores,
Build queue, Lore, Log, Valley, Settings**, plus *Records* once the hall stands. About 137 × 262 logical px. *(Buildings after
Professions since D900, and a grip above them all since D897.)*

⭐ **It moves** (Joe's play note 4, D897: *"the bottom left window menu should be moveable"*): the windows' grip at its head, dropped
anywhere; its place is remembered in the settings like a window's (`windows["Windows menu"]`, no fold and no *shown*) and *Reset
window positions* puts it back in its corner. **All of it stays on screen** — a window's rule keeps a strip of a title, and this is
the way back to every window. Moved, it no longer keeps the flyouts clear of its corner. `hud overlap:` asks the corner's place.

⚠️ **Why a column, not a row** (Joe, A215, after the first mocks put the row under the tool bar's left end): side by side
the row (643 logical px) and the bar need 1,351 logical px on Day 1 and 1,528 with every category learned — wider than a
16:10 window (1,280) always and a 16:9 one (1,422) once the village has learned enough. The column takes the same map area
as the row and only the corner, so the bar centres freely: with every category learned it starts 67 px clear of the
column at 1,280 wide and 138 px at 16:9. The `hud overlap:` guard (§14) holds that.

Each word shows or hides its window. Each shows or hides its window; a shown one is held in
lapis. **It replaces Settings' window ticks** (D306) — Settings keeps display and game settings only. *Centre* is today's
*Centre on village*. Lore and Records appear when earned, as their buttons do today. *(Call 8: People for "The village",
Stores for "Stock limits".)*

### 9.4 The log

⭐ **The line that says a relative has come is washed gold, behind its words, and fades over six seconds** — two full, four fading —
(Joe's play note 9, D898), real seconds whatever the village's speed, through a filter's click; the text and the scroll are
untouched. Found by who came (`CameByLetterOf`, on that tick, named at the line's head), never by the words. Otherwise unchanged: right column, under the minimap, its list 190 logical px, its seven filters. Their ticked seals go lapis with
§10; their words keep their categories' colours (*Deaths* stays rubric). *(Call 2 asks only whether it should sit
elsewhere.)*

### 9.5 Professions sorted by a column (Joe's play note 6, D896)

*"the professions window should allow sorting by column the same way that the people window does"*: **Type** A→Z, **Assigned** (the
number asked for) and **Max** (the seats) most first, ties by name; the heading clicked wears the ▾ and the choice is remembered
(`professions_sort`). Until one is clicked the rows stand in the data's own order. ⛔ **Sorted on a click, on a load and when a trade
appears, never on a press of − or +** (his *"e"*): the rows hold the buttons, and a row that moved with its number would slide out
from under the hand.

### 9.6 Buildings (Joe's play note 1, D900)

*"Add a new panel: list of all buildings in game"*; asked which, *"A"* — **every building standing**, never a catalogue (D460). Name,
Kind (with its icon) and Condition (worst first), sorted by the heading clicked as *People* is (`buildings_sort`), a number in a
name read as a number. **A row clicked goes there** and opens its card (the trading post its window), and again on a second click.
Shut on a new village. One building, one row: a market and a stall are the store's row, a barn and a post the workplace's, as a
click on the map opens them; a site has none. Read while it is shown, once a day and when a building is raised, pulled down or
renamed; rebuilt only when a row differs.

### 9.7 No window taller than the game's window, or over the build bar or the top boards (D1260, D1262, A633, A636)

*"all windows should never be taller than the game's window"* (Joe, playing Ravenscar). Every window and card is as tall as it
holds up to the game's window **above the tool bar** less its two edges, at the scale it is drawn at; past that, what is below its title bar scrolls and
the title bar stays. One mechanism, `FitBelowTheHead` (`Main.WindowFit.cs`), called where a window is built — every titled floater,
every card, every window of its own.
⭐ **No window covers the build bar** (A633 — asked *"Fix the windows that run off screen or cover the build bar in the same job?"*, Joe: *"Yes,
fix those too"*). `WhereItStands` is the one rule for a place: wholly on the screen, and where the window would lie over the bar, up until its
foot is on the bar's top; beside the bar it may stand as low as it likes. Asked as a window opens and every
frame, of every window and not only the Menu's. A list a window already scrolls gives its height up first, down to a few rows, so there is one
bar to pull. A height or a place the player dragged is kept as it was asked and given again when there is room. The tool options stand on the
bar's top, at its right end, where there is no room beside it, above any flyout, menu or info card open there. The build queue keeps off the
village log: under it, or beside or over it, till one of the two is dragged.
⭐ **Nor the boards at the top, where there is room** (A636 — Joe: *"Keep tall windows off the top boards"*). `TheTopFor` is the one rule for how
high: under every board the window stands beneath (the sign, the dial, the speeds, the goods, the people), 6 px below, and shorter by it; a window
beside the boards has the whole height. Where the room under them is less than it needs **and** less than half the screen, it covers the people's board;
where that is not enough either, all of them. Lore, which does not scroll, asks for the least its chips can be read at (80 %).
⭐ **A card the player has dragged stays where it was put, and since A633 any window, till it is closed**, over the tool bar and the top boards too; only the screen's own edge stops it (D1312 — Joe:
*"the cart window is locked from being dragged below the bottom red line"*). Until it is dragged it opens above the bar. **Stores and Lore fit
themselves, above the tool bar** (D1260; `lore-panel.md §3.5`). The scroll is not scrolling while its window fits and shows its
bar while it does not — never Auto (D1262's trap). Held by the probe's `windows fit:`, `stores:` and
`tech tree:` lines, and by `windows stand:`, which opens every window on 1,280 × 800 and 1,422 × 800 at 100 % and 150 % and measures it as drawn, against the
bar and the five boards as they are drawn.

### 9.8 The goods in groups (D1272)

*"the granary window needs an all on/off toggle and logical category grouping with its own on/off toggle for each category. same
with market and warehouse and stores (the same category grouping, that is), trading post, etc, and the 'more' dropdown menu"* (Joe,
playing Ravenscar, `joe-r2-5-granary7-list.png`: a granary's 54 goods in one column, each with its own ✓).

- **One grouping, the data file's.** `goods_groups` in `data/sim.config.json` names the groups in the order every list shows them;
  each good's row names its `group`. A group not in the list is refused at load, naming the list; a good with none is shown under
  **Other**, last — so a modder's good written before the groups still loads. Fourteen groups: Grain and bread · Meat · Poultry and
  eggs · Fish · Dairy · Garden · Fruit and honey · Gathered · Drink · Fuel · Building · For the trades · Tools and clothing ·
  Healing. *(The goods' `category` — Food, Materials, Fuel & goods — stays: the market, the food warning and the stock limits' food
  sum read it. It is no longer a heading anywhere.)*
- **A store's card** (granary, warehouse, market, stall, post's yard, cart — every store): **All** first, then each group's heading
  in capitals with its own toggle, the goods under it. A heading shows while any good under it shows (the rows' own rule, D502,
  D1256). Its toggle reads **✓** when the store takes every good of the group it shows and can keep, **✕** when none, **–** when
  some; a click refuses the lot when all are taken and takes the lot otherwise. A good the store can never keep is passed over,
  never refused (`SimWorld.SetStoreAccepts(store, goods, accepted)`, the list form). The market's *Keeps up to* follows the groups'
  order.
- **The Stores list** (stock limits): the groups' headings replace FOOD · MATERIALS · FUEL & GOODS (D409). The food limits' ⚠
  moves to the head row's last cell — it adds up every food, and no one heading is all the food now.
- **The trading post's Keep and Buy in:** a heading row over each group, as tall as a goods row so a list still shows seven whole
  rows (D1091), and empty cells after a group's last good so the next heading starts a row whatever is hidden. The trade's two
  sides list in the groups' order, without headings — they hold what one boat carries.
- **more ▾:** the same headings over the same goods, in **three columns of whole groups** — one column of 54 goods and 14
  headings stood taller than the game's window (§9.7), seen on a copy of Joe's Ravenscar save; three stand 648 tall at 150 % on
  the smallest screen, in a room of 686.
- **Not collapsible.** A heading is a label and a toggle; folding a group away is passed over (Joe's to ask for — legibility
  favours a list that shows what it holds). The windows still fit the game's window (§9.7): the card and the Stores list scroll.
- Held by the probe's `groups:` line and `StoreGroupsTests`.

## 10. Red, lapis and gold

| Ink | Means | Where |
|---|---|---|
| **Rubric** `#7b2318` (words), `#9b2d1f` | **something is wrong**: a warning, a stop, a refusal, a death — ⚠️ and, since A272, **new** (§8.3: the red word and the title menu's red stroke, his pick by eye; the title's chosen item, A242, is the precedent) | `stopped`, `refused`, `log_death`, ⚠, `ShowShortfall`, the cards' stopped lines — unchanged |
| **Lapis** `#2a3f7b` (words), `#30488c` | **selected, held, on, chosen** | `held` (`ParchmentLook.cs:46`), a pinned card's pin (`pin-pinned-lapis.png`, A217), every pressed button's font and swash (277–290), `selected_edge` (69), `UiLook.Held` (`Main.cs:8782`), the ticked seal |
| **Gold** `#553e0c` (words), gold leaf `#c4983e` | owed (the medallion); **new** until A272 | — |
| **Verdigris** `#264a21` | working, met | unchanged |

- Lapis words already pass 5 : 1 on the painted paper's darkest mottle (A117); the gold word ink is the palette's own.
- **The title and new-game screens keep their one rubric button** (*Continue*, *Found a new village*): a title page's
  rubric, not a state in play *(call 7)*. `sheet-selected.png`'s illuminated bar (gold, lapis, a rubric pinstripe) is
  decoration, unchanged.

## 11. UI size — today's 75 % is 100 %

- **Every drawn size stays what it is at Joe's setting today.** The dial's number changes: `Control.Scale` becomes
  `percent / 100 × 0.75` (one named constant), so the new 100 % draws exactly what 75 % draws now. Every logical
  measure (the 1280 × 800 layout, the probe's widths, the bar's pinned height) is unchanged by this step.
- **The dial: 75–150 %, step 5, default 100** (*call 6*) — today's 55–115 becomes 73–153; the ends round to 75 and 150,
  a hair larger and smaller. `ui-assets.md §1.1`'s table is relabelled (Joe at 1920 × 1080: 100 % ≈ 1.0 px a logical px).
- **The settings file moves to `"version": 2`.** A version-1 file's `"ui_scale_percent"` is read as `× 4 / 3`, rounded to
  the dial's step and clamped (75 → 100, 55 → 75, 115 → 150), and written back as version 2. ⚠️ `PlayerSettings` lives in
  `Kith.Sim` (`Config/PlayerSettings.cs`), so **this step runs the suite** and gets its own tests (a v1 75 reads as 100; a
  v2 100 reads as 100; the ends clamp).

## 12. Numbers in lining figures

**Amounts are set in Cardo** (lining figures; already in `fonts/`, the new-game screen's reading face): the strip's
figures, the dev bar, `more ▾`, Stock limits, Professions' counts, the build queue's columns, the food tooltip. The numbers
on the bar are their own labels today (`Amount()`), so the change is a font on those labels, not a merged font file.
**Figures inside a sentence** (a card's lines, the log) **stay in Grenze Gotisch** — read in their words they are not
mistaken *(call 7's second half)*.

## 13. ✅ Joe's calls — ALL AS RECOMMENDED (A215, 2026-11-23: *"agree on the 9 calls"*)

Kept as they were put to him; each recommendation below is now the spec.

1. **Professions "on screen somehow."** *Recommended:* it stays open top left, but shows only trades that have a building
   (or a building going up); on Day 1 that's just *Able adults 4 · Labourers 4* and a line saying trades appear as their
   buildings go up. *(Reversed by Joe, D887: a row as soon as the building can be built, §9.2.)* *Or:* exactly as today (eight rows of 0 / 0); *or* folded to its title bar until you open it.
2. **Where the log sits.** *Recommended:* where it is now, right side under the minimap, same size — it's already where you
   look for news. *Or:* bottom left, wider and shorter, beside the windows' column.
3. **When the food figure turns red.** *Recommended:* when the food in store won't last until next spring if nothing more
   came in — in spring that's under four seasons, in autumn under two. *Or:* under one year, any time of year; *or*
   never (D410's choice, kept). It also ends the tooltip's sentence: *"…won't see the village through the winter."*
4. **The four food counters.** *Recommended:* the one food figure replaces forage, wheat, fish and meat on the strip; each
   kind is in the figure's hover and in `more ▾`. *Or:* the total plus each kind the stores hold beside it.
5. **What "newly unlocked" looks like.** *Recommended:* the word in gold with a gold swash under it until you click it — a
   category clears when you open it, a building when you pick it — and remembered in the save so a reload doesn't
   re-light it. *Or:* a small gold dot beside the word.
6. **The size dial and your settings file.** *Recommended:* the dial runs 75–150 % (your 75 % reads 100 %), and the first
   load of the new build resets which windows are open to the new defaults once — otherwise your saved settings would
   keep the roster open. Window places and folds are kept.
7. **Where red and the new numbers stop.** *Recommended:* red leaves every "selected" and "on" in play — the ticked seals
   repainted in blue wax — but the title screen keeps its one red button; and the Cardo numbers go on amounts (bars,
   tables, counts), not on numbers inside sentences.
8. **Window names on the new row.** *Recommended:* *People* for "The village" and *Stores* for "Stock limits" (shorter on
   the row; the window titles follow). *Or:* keep the old names.
9. **Category pictures.** *Recommended:* each category borrows its first building's icon for now (the builder's hut for
   Works, the forager's hut for Food…). *Or:* the art lane paints eight category icons first.

## 14. Build order — `slice/hud`, small commits, each with its probe line red-checked (D326)

Cut from `main` after `slice/library-borrowing` merges. The art lane's files (§8.3) merge into `main` first.

| Step | What | Probe / tests | Moves the suite? |
|---|---|---|---|
| 0 | Joe's calls answered here; the slice claimed | — | no |
| 1 | **Red and lapis** — `ParchmentLook` roles, the pressed fonts and swash, `UiLook.Held`, the lapis seal and swashes wired (A216–A217's five files) | `ui colours:` A216–A217's five files load at their master size with mipmaps; no pressed / held / ticked style is rubric; every warning role still is | no |
| | ✅ **Built (D874).** `held` lapis (`#2a3f7b`), `selected_edge` lapis (`#30488c`, new `ParchmentLook.LapisFill`), every pressed font and the held swash (`underline-lapis`), the ticked seal (`checkbox-ticked-lapis`), a held slider's grip; a card's pin wears the painted pushpin (`UiLook.NamedIcon`, slate keeps ⌖), its head lapis when pinned. The title screen's rubric kept (call 7). The red `underline.png`, `checkbox-ticked*.png`, `pin-pinned.png` are left unworn, not deleted — the art lane's files to delete. `ui colours:` red-checked: 6 mutants, 6 reds | | |
| 2 | **UI size** — `× 0.75`, the dial 75–150, settings v2 and its migration (and the windows' one-time reset, call 6) | `ui scale:` a v1 75 reads 100 and draws at 0.75; tests in `PlayerSettingsTests` | **yes** (`Kith.Sim`) |
| | ✅ **Built (D875).** `PlayerSettings` version 2: the dial 75–150, default 100, `DrawnPercentAtTheDialsHundred` 75 (the view's `DrawnScale`); a version-1 size ×4/3 (`FromVersionOne`), its windows' *shown* forgotten once, `MigratedFrom` set and the view writes it back at once. No version is this build's. 6 new tests (11 cases), 2 retuned; `ui scale:` red-checked 4 mutants / 4 reds, the tests 2 Sim mutants / 7 reds. No drawn size moved: every other probe line as step 1's | | |
| 3 | **Windows** — the defaults (§9.1), the windows' column (§9.3), Settings' ticks gone | `windows:` the valley, log and Professions shown, the roster, Stock limits, Build queue hidden; every titled window has a button in the column | no |
| | ✅ **Built (D876).** `Main.WindowsColumn.cs`: the column at the bottom left, one Metamorphous word a line in §9.3's order, a window's word a toggle held in lapis while it is shown (`ShellWindow.Toggle`, Settings' tick until now; `Refresh` keeps it reading `Wanted`, so a ✕ lets it go); Centre, Settings, Records and Lore left the control bar for it. The roster starts shut; **People** and **Stores** are the windows' titles now (call 8), `FormerTitles` keeping what *The village* and *Stock limits* remembered. ⚠️ Until step 6 centres the bar, the column stands on it (`PlaceTheWindowsColumn`). What's here has no word (a bare right-click opens it). The probe opens the roster for its own lines and puts back what it found. `windows:` rewritten; red-checked 6 mutants / 6 reds (one first scored zero — the pose had shut the roster before the line looked) | | |
| 4 | **The strip** — one row; time beside the date, PAUSED gone; the dev bar (§7) | `bars:` one row at `+12,345` everywhere, ends left of the right column; `dev bar:` present in a debug build with 20× and both skips, and the strip holds no 20× | no |
| | ✅ **Built (D877)**, one row made *one line, two when crowded* at Joe's word. `Main.Strip.cs`: one slip, its groups (name and time · goods · people · the nomads switch) in a flow whose width is one line's or the room to the right column (`FitTheStrip`); the season's painted icon, the name in Metamorphous, the date; Pause (reading *Paused*, held) and 1×–10×, the speed play resumes at held — Space and Pause resume at it; households beside the people; STOPPED alone left of the speed label. The dev bar (`BuildTheDevBar`): 20×, the skips and the frame readout, debug builds only, key 5 with it; titled *Dev* for its place, not a window. ⏭️ At step 4 the strip still holds the food goods and the zeros (three lines); *one line at the founding, two at most* is step 5's clause. `bars:` rewritten, `dev bar:` new; 7 mutants / 7 reds | | |
| 5 | **Hide zeros, the food figure, Professions' rows** (§6.1–6.2, §9.2) | `bars:` a good at 0 is hidden, at 1 shown, at 0 and short shown; `food:` equals `FoodTheVillageHolds()` and is unmoved by 500 food posed in a larder; `runway:` 7 seasons at the founding | no |
| | ✅ **Built (D878).** `Main.Food.cs`: the food figure first in the strip's goods (*1,200 food · lasts 7 seasons*), its tooltip as §6.1, the warnings' colour when it won't last to next spring (call 3). Forage, wheat, fish and meat off the front (call 4); every other good hidden at zero unless short (its amber) or stopped (its ⚠); `more ▾` lists every good, the front's too; children, students, elders shown when there are any, adults beside them, the unhoused when there are any. Professions: a row for a learned trade with a workplace standing or being built (sites are workplaces), cached on the workplaces' count and `BuildingGeneration`; with none, the table goes and the line shows *(void — reversed, D887: the row is there from the day the building can be built; every site is `Kind = Builder`, so a site never showed its own trade)*. ⚠️ **A real founding is two lines at 1,280** (1,414 logical on one line against 1,336): the sim marks logs and firewood short at zero there and a shortage never hides — one line at 16:9 (Joe's 1920 × 1080). Its builder has a seat, so Day 1 shows the builder's row, not the line *(void — that was a granary site an earlier probe line left behind; a founding has no workplace, D887)*. The lines: `bars:` (one line at 1,422, two at most), `zeros:` (new — at the founding and twelve years in), `food:`, `runway:`, `trades:` rewritten; `panels:` asks the strip to stay in its room, no longer to keep one width. 8 mutants / 8 reds — two only after a second look (two arithmetic mutants masked each other; the `more ▾` clause read a list the stock limits share) | | |
| 6 | **The tool bar and flyouts** (§8.1–8.2, §8.4) — the tabs, the *Show:* row, Cancel and the hotkey line gone | `bar height:` **asserts the new pinned number** (not only the spread); `flyouts:` every category's and both tools' flyouts open inside the window; `categories:` Knowledge, Civic and Other hidden at the founding, Works and Food shown (⭐ since A376: Knowledge and Other hidden, Civic shown with the well, Homes the cabin's picture and Civic the hall's); **`hud overlap:` no two floaters meet** (the strip, the dev bar, the valley, the log, Professions, the column, the bar, an open flyout, tool options — a flyout touching its own bar is the one exception), posed with every category earned, at 1,280 × 800 and 1,422 × 800 — red-checked with the column laid out as the first mocks' row | no |
| | ✅ **Built (D879).** `Main.ToolBar.cs`: the band centred at the bottom, one row — the categories with anything earned (each its first building's icon over its word, call 9), Paint land, Move, Remove ▴, Harvest ▴; the flyout a floater of its own over its button, on the bar's top, kept inside the window and clear of the windows' column, wrapping before the window's edge; closed by a pick, its button, Esc (first, before a tool), a click off it or a right-click. Tool options (the brush's shape for a brush, Esc for every tool) to the bar's right while a tool is in hand. The tabs, the *Show:* row, Cancel and the hint line gone; Settings lists *Keys*. `ProbeTheControlBar` rewritten: `categories:`, `flyouts:`, `bar height:` **104** asserted in every state; `hud overlap:` new — 93 px between the bar and the column at 1,280, 189 at 1,422. 8 mutants / 8 reds, the column laid out as the first mocks' row among them | | |
| 7 | **New, until clicked** (§8.3), saved | `new:` a library posed learned lights Knowledge and the Library gold; opening clears the category, picking clears the building; a reload keeps it | **maybe** — if the seen set goes in the save's sim-side format, the save tests |
| | ✅ **Built (D880).** `Main.NewMarks.cs`: a category or building earned and not yet seen wears the gold word (`ParchmentLook`'s new `new` role, `GoldInk`) and the gold-leaf swash (`new_swash`, `underline-gold`); opening a category's flyout clears it, picking a building clears it; marked last in every relight, so the hand's tint cannot wipe it (the library's, the smithy's and the hall's per-frame owed tint leave a new mark alone unless owed). The seen set is the save's `"view"` section — the view's, after `"world"`, never hashed; `SaveOpened.View` hands it back (`Kith.Sim`'s one change, a test in `SaveLoadTests`); a new village and a save without it count everything earned as seen. `new:` new; 6 mutants / 6 reds (two only apart) | | |
| 8 | **Lining figures** (§12) | `numerals:` the strip's amounts and the Stock limits table are Cardo | no |
| | ✅ **Built (D881).** `UiLook.Figures`: the reading face (Cardo) on an amount — `Amount()` (the strip's goods, headcounts and food figure, `more ▾`), every Stock limits field, Professions' asked numbers, the build queue's materials and work columns, the dev bar's readout. The date, the runway, the log and the cards stay in Grenze Gotisch. ⚠️ A tooltip's face is the theme's, one for every tooltip, so the food figure's tooltip stays in the body face. The strip's width did not move (its cells are fixed). `numerals:` new, 65 amounts; 4 mutants / 4 reds (one only after the clause looked inside the professions' stepper) | | |
| 9 | **The founding line** — `SimWorld.Create` narrates what the stores hold (*"4 exiles arrive in 2 households with a cart: 1,200 food and 20 stone tools. Spring, Year 1."*); *"no food stored"* only when there is none | the suite; `Phase0SimTests.cs:463` pins the village of one's line — keep it if its world holds no food, re-pin it if it does | **yes** |
| | ✅ **Built (D882).** `SimWorld.WhatTheFoundingHolds`: *"4 exiles arrive in 2 households with a cart: 1,200 food and 20 stone tools. Spring, Year 1."*; *"with stores of"* without a cart; *"no food stored"* only with none. `FoundingLineTests` new; the village of one re-pinned (its store holds forty). Suite run, no golden moved | | |
| — | **CLAUDE.md** — `bar height` 183 replaced by step 6's measured number, its history kept as the line keeps it now | — | no |
| | ✅ **Done with step 6 (D879): 104.** | | |

**Later, not in this slice:** a firewood runway (after Joe has lived with the food one; winter fuel per home is
`WinterFirewoodOf`); the minimap's layers button (the proposal's finding 10 — today's *On the map* ticks stay in Settings).

## 15. Refused or deferred from the proposal, and why

- **No window open by default** — refused, Joe (§9.1).
- **A one-line log ticker** — refused: the log is where the stories are told (`DESIGN.md §1.4`); a ticker drops all but the last line.
- **"4 unhoused" the loudest thing on screen** — refused, Joe: it is a calm count until there is nowhere to build (D568/D571).
- **People and Professions merged as tabs; Stores merging `more ▾` with Stock limits** — not taken now: each is a bigger
  move than the screen it saves. Revisit after Joe has played this.
- **Skip 1y / 10y as player features** — they are debug tools (D254) and go to the dev bar.

## 16. Definition of done

1. Every step of §14 built with its probe line, each guard red-checked and its reds counted (D326).
2. At rest on a new village at 2560 × 1440 and 100 %, the HUD covers no more than 16 % of the screen, measured as here.
3. The four checks, every step; the suite where §14 says it moves.
4. This spec's status line true; `build-bar.md`, `ui-assets.md §1.1`, `settings-persistence.md` and `CLAUDE.md`'s bar height
   updated in the same commits.
5. Joe plays it.

## 17. Joe's play notes of 2026-11-30 (D998) — on `slice/hud-play-notes`

Joe, typed in the infirmary's session: *"teh building description box size and text seem to jump up and down quite a bit … it jumps almost nonstop"*; *"sometimes the top bar height changes. lock it in at the tallest height for now - we are going to revisit the design later, but its annoying at the moment"*; *"on the bottom build menu: -move "paint land" into the "homes" menu -add "menu" as a button in place of "Paint Land" and that becomes a flyout for the bottom left text menu (center, people, professions, buildings, stores, etc.) - that frees up more screen space. And reorder it like this, with an added divider: Works Food Resources Storage & Trade Knowledge Civic Homes | Move Remove Harvest | Menu"*

- **The bar** (§8.1): **Works, Food, Resources, Storage & trade, Knowledge, Civic, Homes** (and *Other*, shown only when
  something in it is earned, as before — ⭐ since D1098 nothing the game ships: the gravel and cobbled roads went to **Works**,
  beside the bridges, at Joe's word, *"put gravel and cobbled roads in works please"*; Other is the shelf for a modder's buildings) **| Move, Remove ▴, Harvest ▴ | Menu ▴**. Paint land is in **Homes' flyout**, beside the
  well (in Civic since A376) and *Build homes as*; it is no longer lifted onto the bar. The *Esc* button stands beside the bar while a tool is in hand,
  as before (§8.4).
- **Menu ▴** opens **the windows' words** — Centre, People, Professions, Buildings, Stores, Build queue, Lore, Log, Valley,
  Settings, Records — **as a flyout** (§8.2): above its button, its foot on the bar, inside the window, held in lapis while open;
  one flyout at a time, so it and a category's close each other; **a word picked closes it**, as a pick closes every flyout, and
  so do Menu again, Esc, right-click and a click on the map. **Nothing stands in the bottom-left corner at rest.** D897's grip,
  the column's remembered place (`windows["Windows menu"]`, now ignored where an older file holds it) and the flyouts' clearance
  of the corner went with it. Its mark is the windows' grip **⠿** until the art lane paints one (🎨 owed).
- **The strip keeps its tallest** (§6): laid out taller — a number that wraps a group onto another line — it keeps that height
  and never shrinks back while the window width and the UI size stay what they were; either changed, it finds it again.
  *"For now"*: the strip's design is to be revisited.
- **A card keeps its tallest** while its subject and its shown rows are the same — a status that changes length tick by tick no
  longer moves its foot (the hunter's lodge read three lines, then one, at every carry). A row shown or hidden, or a new
  subject, and it finds its height again (the old reason for resetting it, *a people list just hid*, holds).
- **Probe lines:** `menu:` (new), `strip height:` (new), `card height:` (new); `column moves:` **deleted** — what it guarded
  (the column's grip and its remembered place) is gone; its whole-on-screen arithmetic, which the Lore window still uses, moved
  to `menu:`. `hud overlap:` poses the menu as a flyout and no longer places a column in the corner.

**Played (D1000):** Joe — *"remove the handle/grip from 'menu' and put it in line with the other menu items - everything else
looks good"*, and *"remove the 'take back' brush. its redundant."* Menu carries no mark: a blank of Remove's icon's size stands
above its word, so the word sits on the others' line. **Take back is gone from Remove's flyout** — a right-click with Paint land's
brush still takes land back (D327), and Demolish pulls a house down. `menu:` asks both.

## 18. ⭐ A moment answered in its own word, and a warning told no more of (D1223) — Joe's walk

Joe: *"'good' isn't always the best button text haha. same for when a drought or whatever happens, the only option is 'good'
... we need to come up with a medieval way to accept it. also add a checkbox to hide future instances of this warning in a
given playthrough. it gets annoying after a while."* The words were put to him and approved (*"button words: approved"*); the
fever warning he named had come every autumn of his walk, 28 times.

- **A moment has a tone** (`Moment.Tone`): **tidings** answered *Good*, **a warning** answered *Heeded*, **a misfortune**
  answered *So be it*. It follows the moment's log category unless its raiser names it (warnings → *Heeded*, deaths → *So be
  it*, the rest *Good*); a fire, said in the warnings, is a misfortune that has come (`SimWorld.Fire`).
- **A passing warning carries a *Tell me no more of this* box.** Ticked, that kind of warning (`Moment.Key` — the title,
  unless its raiser names it: the blight warning's title changes with who reads it, so its key is *Blight coming*) raises no
  more cards this playthrough; **its line still goes to the village log**. Unticked on the same card, it speaks again. A
  moment that stops the village is never silenced. Saved with the game (`silenced_moments`). ⭐ **And a way back (D1288):**
  *Settings → Alerts* lists every kind told no more of, a tick each — untick one to have its banner again.

**Guards:** `MomentToneTests` (seven), `SaveLoadTests`' field table, and the probe's passing-banner lines — *Good* with no box,
*Heeded* with the box, ticking silences and unticking restores, *So be it* with no box.

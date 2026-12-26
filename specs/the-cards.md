# Spec: The cards — one building or person, five parts, and nothing else

**Decisions:** D376 (this document), D377, D378, D379, D380, D488 (B3, *What's here*), D431–D432 (§2a, a person's card), D1396 (§2b, why a building stopped, as data); §4a and §5's Resources rows superseded by D410. Neighbours: D80, D104, D113, D147, D169, D311, D350, D367, D372.
**Status:** ✅ **§2b, why a building stopped, as data — BUILT (D1396), merged and pushed (`dd1152e4`); the badges that replace the rings read it (A640, `awaiting-paint.md §7`), merged and pushed (`1fb5a1af`); a herbalist's hut on its round no longer counted as stopped (D1397), on `slice/herbalist-badge`, not merged.** ✅ **§6, the Established line (D784), MERGED INTO `main` AND PUSHED AT JOE'S WORD (D785, *"Merge and push"*) — its cases as recommended, merged as built.** ✅ **Slice 1 BUILT (2026-09-15, D376), the controls folded onto the card the same day (D377), and slice 2 — the two top bars — BUILT the same day (D378): the Overview panel is gone; Joe's four notes on the lot are D379, his next four D380.** 🔨 **§2a — a person's card in sections — BUILT (2026-09-29, D431), played, and cut down on his notes (D432) — played (*"villager cards are perfect for now"*) and merged (D433).** ✅ ***What's here* fits its text, opens on top and beside its tile, and stays shut until asked — BUILT (2026-10-04, D488, B3), played (*"works perfectly"*) and merged (D489).** Owner: Joe + Claude Code.

---

## 1. Why this exists

Joe, 2026-09-12, with a Foundation screenshot: *"presently our inspector windows/details windows
are such a mess of stacked sentences i dont even know what to read. Remove text where you can."*
His answers, given the same day and confirmed on the mockup (2026-09-15):

- **A card per building**: title, one status line (*Working fine* / the one reason it is not), a
  workers row with **−** and **+**, two or three numbers, a picture — *"and every extra line is a bug."*
- **Several open at once, each pinnable and draggable**: click a building → its card; the pin keeps
  it when you click elsewhere; an unpinned card is replaced by the next click.
- On the mockup: *(1)* the picture is **the building's real map drawing scaled up**, and the
  building can be **renamed** to whatever the player types; *(2)* a home's card **lists its people**,
  scrolling past four; *(3)* a **person's card is the same shape**.
- The resources panel becomes a **top bar in two rows**, villagers a top bar beside it (slice 2).

⚠️ **The insides stay ours.** Foundation's card is a good *shape* for showing the derived, legible
causes this game runs on (§1.1 legibility); it is not a reason to change what is shown.

## 2. The shape — `Main.Cards.cs`

A card is a floating `PanelContainer`, **268 logical pixels wide and never wider** (D367's rule;
the title clips with an ellipsis, the status wraps), built once and rewritten every refresh:

| Part | What it says | Where it comes from |
|---|---|---|
| **Title** | the name; ✎ (**a building's card only** — not a person's, not a home's, D380) opens a `LineEdit` in place, Enter or focus-out commits; ⌖ pins; ✕ closes | `Name` (§3) |
| **Status** | one sentence; a green light for *working*, amber and the sentence for the one reason it is not | `SimWorld.IdleNote` (workplace); full / emptying / *N of cap used* (store); the larder's share against `restock_emergency_percent` and cold (home); `Villager.WorkNote` else `DescribeState` (person) — ⚠️ the note is the trade's own and **is cleared where the job changes** (`LabourAllocator.Assign` to a different workplace, and `Release`), the way `CommuteNote` is (D410) |
| **Workers** | *N / seats* with − and + — the same number the Professions panel edits from the other end (D109) | `SimWorld.SetStaffing` |
| **Three numbers** | workplace: **what it holds, good by good** (*"10 · 8"* over *"meat · leather"*, largest first, as many names as fit the cell and the rest as *"others"* — D423, Joe: the lodge read *"18 of 2,700 hel…"*), **where it works** (painted ground for a forester or farm, *"tiles round it"* for a forager's ring, *"tiles of range"* for a hunter, *"the water"* for a fisher, *"at the building"* otherwise — D404, Joe: *"what does no ground mean?"*), **what its store holds at most** (*"2,700 it holds"*; seats only for a hut with no store of its own — the Workers row already says *"1 / 2"*, D423) · site: **every material** (*"40/40 · 0/5"* over *"logs · stone"*, and the status names what is still wanted — D404, Joe: *"stone doesn't show up as a requirement"*), work, sites queued · home: food/target, firewood/target, people · ~~person: age, trade, household~~ **a person has no numbers since D431 (§2a)**. ⛔ **A store has no three numbers since D393** — it has the storage list below | — |
| **Storage list** (stores, D393) | one row per good the store can hold, in catalogue order: chip · name · amount (*—* and dimmed when none) · **✓/✕ take toggle on the row** (`PlayerAllows`, D389). Every row adds up to the status line's *N of M used*. Joe, at a warehouse reading *714 used* over three numbers summing to 660 — the iron and tools were the missing 54: *"add a new line for each item that can go in a warehouse/granary/etc."*, with Foundation's warehouse card as the model. The *Takes:* row under Settings went with it — a good is described in one place (D139) | `StoreBuilding.CanEverHold`, `PlayerAllows`, `ToggleSelectedAccepts` |
| **People** (homes) | *Name, age — trade* per living member, four rows tall, scrolling past four | `Household.MemberIds` |
| **Picture** | `BuildingPortrait`: the footprint quad in the map's own colour, turned as it is turned, with its badge at the corner when the map would draw one (a ring until A640); a caption — the workers, or the reason for the job | `VillageMap.FootprintQuadAt`, `VillageMap.ColourOf` |

**Drawn at the UI scale, like every panel** (D379 — Joe: *"the scale is larger than the rest of the
UI panels"*; a card is added straight to the scene and was never among the floaters `FitFloaters`
scales). The grip shows the move cursor, as the panels' grips do. **While a rename box has focus the
camera holds still** — the WASD pan is polled every frame, not read from key events, so
`VillageMap._Process` asks whether a `LineEdit` owns the focus before it moves (Joe: *"typing wsad as
part of a building name moves the game camera too"*).

**Open, pin, replace.** `OpenCard(subject)`: an existing card for the subject is selected; else
the one unpinned card is retargeted; else a new card is made beside the left column, stepped down
per open card. The selected card has the yellow edge. A card whose subject is gone (a demolished
building, a death) closes itself on refresh.

**The controls are on the card, under `Settings ▸`** (D377 — Joe, at a stockpile with its card
and the docked panel both open: *"shouldn't all of this be in the same panel? why 2 panels for one
structure?"*). **Open by default since D396** (Joe's QA pass — folded, it was one more click on
every card; the five parts still come first); it holds every control the docked panel used to: a store's *Stocking: Open / Closed / Emptying* (D389 — one
three-state control; Emptying turns itself back to Open when the last armful leaves), *When full: Marker* and (a market's) *Keeps
up to:* (*Takes:* moved onto the storage rows, D393); a workplace's idle marker, ground brush and felling mode, a site's build queue; a
~~villager's *Kept on:* and the trades they have learned~~ (a person's card has no Settings fold since D431 — §2a). Every row wraps (`HFlowContainer`), so the
card stays 268 wide with all of them open. Each control selects its card first and then calls the
same "selected" handler the docked panel called — one rule, not two. **The docked panel is
*What's here*, for what has no card** (bare ground and heaps — the library and the town hall have
cards since D396, and a well since D427: *"Where 3 households draw their water"*, the households,
the trips made and the tiles it reaches — and since D397 they read at a glance: a library's shelf is two lines, the
technique and *"+10 % to foraging · Amos, Year 58"* (the row's own `yield_bonus_percent` on the
skill's trade, the record's finder and year — `LibraryRecord.FoundInYear`, unhashed by D258's
rule; ⭐ since D966 the sim's own sentence, `SimWorld.ShelfLine`: the trade is the skill **with the row's id**
(`SimConfig.SkillWithId`) — the card's copy read the list by place and named the next trade, *"Tracking +15 % to
smithing"* — and a gift that is not yield says itself: *"smithing — tools last 25 % longer"*, *"farming — a crop
stands 5 days into winter"*, *"herbalism — a tended fever keeps 25 % of its days left"*); the hall's founders are *name — 77 · 57 winters*, the name giving way and the numerals
never, under a **View records** button that also sits on the control bar beside Settings while the
hall stands — one click away, saying *"not written up yet"* until `town-hall.md` slices 2–4 land.
Joe asked whether to make the card bigger: no — a card is 268 by D367/D376's rule; the words fit
the card) and hides the
moment the selection has a card. Its ✕ clears the selection — it is about what you clicked, like a
card — and ✅ **since B3 (D488, Joe: *"stay closed if closed"*) it stays shut until a bare right-click
or its Settings tick asks again** *(What's here has no word on the windows' column since D876, so a bare right-click is its door)* (it used to return on the next bare-ground left-click; Esc and a
second right-click on the same tile shut it the same way). ✅ **B3 also: it is as tall as its text**,
up to 460 logical, past which it scrolls with its bar (D367's fixed 460 reversed at Joe's word —
*"it is very tall"*); **it opens on top** of the other windows (raised the frame it appears, as a card
is); and **it opens beside the tile it describes** — to the right, or the left if there is no room,
between the top bars and the control bar — **until the player drags it**, after which it opens where
they left it (*Reset window positions* forgets the drag). Every other panel's ✕ does what unticking it in
Settings does, and the tick reads the window's state every frame (D380). ✅ **Since D390 (Joe's play
notes, 2026-09-18): a bare right-click opens *What's here* for the tile under the point** (resolved
as a left-click resolves it, so a building opens its card), a second right-click on the same tile
closes it, and **Esc closes it** when nothing is in hand (a tool in hand goes down first — D327's
cancel keeps its place); the brush's right-click take-back and a tool's right-click cancel are
unchanged. And **a heap on the tile is listed**: *"On the ground: 40 logs — still to be carried in."*
⚠️ **The tool's announce sentence is a hint, never a log line (D397):** D396 sent the placement
label's every message to the log and the announce rode the same event, so *"Free — click to mark
it out…"* sat between every refusal; it is the lit strip button's tooltip now (`ToolAnnounced`,
`RelightTheStrip`), the first inch of the tooltips thread, and the `hints:` probe line picks up
the land brush and expects the tooltip and no log line. ✅ **Since D396 the heap's chip is itself clickable** (Joe: *"piles of resources on the ground should
be clickable"*): either button on the drawn chip — hit-tested from the same rectangles the chips
are drawn with (`VillageMap.EveryHeapChip`), before the building under the point — opens *What's
here* for the pile alone, even when the pile lies on a store's own tile (a heap at a door, D370);
the `heaps:` probe line clicks a posed chip and expects the heap back.

⛔ **Not in the card:** a fourth number, a second sentence, a control that belongs to the Settings
panel. If a card wants more, the building is asking for a second card, not a longer one. ⚠️ **A
store's storage list is not a fourth number** — it *replaces* the three (D393, Joe's call): a
store's whole job is what it holds, and three of five was a card that lied.

## 2a. A person's card is sections, not the five parts (D431)

Joe, 2026-09-29, at Wendell's card with Foundation's villager panel beside it: ***"its a UX
nightmare. copy off screen, no real hierarchy of information. nothing about tools."*** What it was:
the status line carried the **workplace's** sentence (*"forester's hut 1 has stopped felling — you
asked the village to keep 200 logs…"*); three clipped numbers; a **building footprint** as the
picture of a person; *(a person has had a painted portrait there since A548, `villager-portraits.md`; the footprint went at D431)* a one-line caption holding the job reason *and* D430's tool text, cut off by
an ellipsis before the tool; nine trade buttons and a two-line sentence for *Kept on*; the skill
years as grey prose.

⭐ **The five-parts rule is a building's.** A person is not staffed, holds nothing, and has no
drawing, so their card is the same frame (268 wide, the head, one banner) with sections under it.

**⭐ WHAT A PLAYER NEEDS FROM A PERSON'S CARD — the rule every line is held to (D432).** Joe, on
D431: *"its better but way too wordy and crowded … whats important and what's not? what does the
user need to know? remove all of the information about 'tiles'"*. In order of how often the
question is asked:

1. **Who is this?** — name; trade · age · household.
2. **What are they doing, and is anything wrong?** — the banner, green or amber.
3. **Where do they work, and can I change it?** — the job, and the one control.
4. **Are they equipped?** — the tool: how much is left.
5. **Are they all right?** — fed, warm, housed.
6. **What are they good at?** — their trades and how near mastery.

**What is NOT on the card, and where it lives:** the *why* of anything is one hover away, never
printed — the workplace's note is the banner's and the job's tooltip, what a tool does is the tool
section's; how they were assigned, the runner-up and the walk in tiles (`JobReason`,
`CommuteNote`) are **off the card entirely** (Joe) and stay in the audit log, where §2.2's
traceability is kept. ⛔ A line earns its place by answering one of the six questions at a glance;
a sentence that explains an answer is a tooltip.

**Room (D432, Joe: *"add breathing room between elements and borders"*):** twelve pixels inside the
border (a building's card keeps six — at twelve the lodge's *"meat · leather"* no longer fits its
cell, and the probe now says so), fourteen between sections, four inside one; the dropdown and the
buttons at the card's text size; the bars in the working green (the theme's grey fill read as
empty).

Top to bottom:

| Part | What it says | Where it comes from |
|---|---|---|
| **Title** | *Agnes Cooper* — the full name (D467); the probe's `villager card:` line poses the widest the lists can make (*Thornthorpe Underwood*) untrimmed and fails if it widens the card | `Villager.FullName` |
| **Subtitle** | *Forester · 35 · Thatcher household* | `TradeWordFor`, `AgeYears`, `HouseholdOf` |
| **Banner** (the status row) | what they are doing **now** — green, or amber while hungry or while there is a note; **the note is its tooltip** (D432) | `Villager.DescribeState`, `WorkNote` |
| **WORK** | *"Forester at forester's hut 1"* (amber, with the note as its tooltip, while there is one) · a dropdown — *The village decides* / *Always {trade}* (Joe's call; one control for D51's pin, disabled for a child). ⛔ No assignment reason, runner-up or distance (D432) | `SetPinnedTrade` |
| **TOOL** (a trade that carries one) | one row: a bar and **the kind** — *"Iron tools — 212 / 250"* (D446) — or *"No tool — works slower"* in amber; the tooltip says what that kind does (*"34% quicker at each action and 25% more from it"*), or with none, what each kind would | `ToolUses`, `ToolGood`, the held good's row (D430, D446) |
| **NEEDS** | three pills, green or amber, the tooltip the reason: **Fed / Hungry** (`Hunger` against `eat_threshold`), **Warm / Cold** (`Cold` as a share of the way to freezing), **Housed / No roof** (the household's `HomePosition`) — Joe's call, *read from state that exists; no new mechanic* — morale and water join it when they exist | `Villager`, `SimConfig` |
| **SKILLS** | a row per trade given a year, longest first: the trade, *"master"* or *"sixteen years"* (words, D174's register), a bar of the way to mastery; the tooltip is the old sentence | `TheirTrades` (was `DescribeTheirTrades`), `MasteryWorkFor` |
| **Jumps** | *Find* (the camera to them) · *Home* · *Workplace* (their cards) | `VillageMap.CentreOn`, `OpenCard` |

**A smithy's card** (D446, `tools-and-the-smith.md §9.3`) has a **Forges:** row in its Settings:
a dropdown of every tool a forge makes, stone first (the default), each item's tooltip its uses
and bonuses → `SimWorld.SetForgeGood`. The probe's `cards:` line poses it with every kind and
asserts each item fits the card (trap 139 — the button does not widen to its items).

⛔ **Nothing on a person's card trims** (the title's ellipsis in the head excepted): every
sentence wraps. The skill rows are made the first time a person needs them and reused, never
rebuilt per frame.

## 2b. Why a building stopped, as data (D1396) — ✅ built, sim only

Joe, 2026-12-25: *"i want to replace the buildings with no room or missing resource markers with above-the-building icons, not
unlike villager illness"*. A painted badge has to know **which** reason stopped a building and **which good** it is short of, and
a sentence is no place to read that from. So `SimWorld.IdleReasonOf(workplace)` returns an `IdleReason` — kind, sentence, good —
and `IdleNote` is its sentence: one branch writes all three, so the badge and the card cannot disagree. It is null exactly when
`IdleNote` is. Derived when asked; not hashed, not saved. No sentence changed.

| `IdleKind` | When | `Good` |
|---|---|---|
| `FallenIn` | the building is a ruin | — |
| `NobodyWorksHere` | the village wants hands here and it has none | — |
| `NoGround` | no ground painted (forester, farm, orchard, quarry, mine); nothing left to fell or plant; no trees in a forager's ring or a herbalist's (D1397) | — |
| `EnoughAlready` | a met limit; the homes have their firewood; the ovens their flour; every adult a coat, or the warm one; every household a handcart; a planting-only wood grown again; a farm stopped at its limit | — |
| `WaitingOutTheWinter` | the forester's ground is frozen | — |
| `HarvestStanding` | a crop or fruit stands in autumn and **the hands there cannot take it** | — |
| `GoodMissing` | no store holds a batch's input, a herbalist's shelf is short **and its herbs limit is met** (D1397), no logs to split, a part of the forge's recipe | the one that is short |
| `KeptForTheVillage` | grain the village needs to eat; firewood the homes want first, or its limit set too low | the grain, or firewood |

- **Two goods in the sentence, one in the data.** An oven or a forge may name two (*"the 4 iron and 4 firewood"*). The good is the
  first that no store in reach has enough of; where each is in some store and no store has them together, it is the one missing
  beside the recipe's first good — a warehouse has the flour and no firewood, so the badge says firewood.
- ⚠️ **`HarvestStanding` is not "nobody works the farm".** An unstaffed farm with a ripe crop is `NobodyWorksHere`, and a staffed one
  reaping is not idle; it is said only of a crop still unripe in autumn or one nobody can walk to.
- ⭐ **A herbalist's hut on its round is not stopped (D1397; `health.md §6.3`).** The keeper asks *can a remedy be made this minute?*
  (`WhyTheBatchWaits`), and the answer is no most of a good year, since one is made the moment there are herbs for it. The badge asks
  *has the hut stopped?* (`HerbalistIdleReason`): no while herbs can be gathered or are on their way, nor in winter. The keeper's
  question is as it was.
- **The goods-not-made-at-a-forge sentence** (a mod's smithy set to a good with no recipe; the card refuses it) is `GoodMissing`,
  that good.
- **A new reason cannot be added without a kind.** The branch has to return an `IdleReason`, and
  `IdleReasonTests.EveryReasonInTheSourceIsPosedHere` reads the source and wants every one posed in that file.

## 3. Renaming — `SimWorld.Rename`

⚠️ **The view offers ✎ on a store's and a workplace's card only** (D380, Joe: *"only buildings should be
renamable (excluding homes)"*); the sim's household rename below stays as machinery, guarded and
hashed sparsely, offered by nothing. `Workplace`, `StoreBuilding` and `Household` carry `Name` (what the village calls it), `BornAs` (the
place name it was founded with) and `GivenName` (the player's, or null). `SimWorld.Rename(thing,
text)` trims, refuses past `NameLengthLimit` (40) with the reason, hands the born name back on a
blank, and logs *"X is called Y now"*. **Hashed sparsely**: a given name mixes its length and every
character; a village where nobody renamed anything hashes as it did before renaming existed
(`MixGivenName`). Guards: `RenameTests`.

⭐ **One building, one name (D1389; Joe: *"do the small faults first"*).** A barn, a market, a market stall and a trading post are each
a store **and** a workplace, and until D1389 a rename changed only the half whose card it was typed on: a barn called *Ranch
Dressing* sent its goods to *barn 1*. Now both halves take the name, whichever card it was typed on, and a blank hands both back.
**A save whose halves disagree** is joined as it is read (`GiveBothHalvesTheTypedName`), but ⛔ only where one name was typed; two
different typed names are left, since nothing saved says which came later. *(Of Joe's 681 saves, 22 disagree, all one barn in his
Hollowmere, and none holds two typed names.)*

## 4. How it is tested

- **Probe `cards:`** — a card of each of the four kinds opens at the founding; all 268 wide; an
  unpinned card is replaced by the next click; a pinned one stays; a card stays where it is put; a
  40-letter name or a three-line status does not widen a card's minimum; **with every Settings
  fold open and its rows at their longest the minimum is still 268; a store shows one panel, bare
  ground reads in *What's here*** (D377). Red-checked: the replace rule off (*"a second click left
  2 cards open"*), the title clip off (*"widens a card's minimum to 604"*), the rows as an `HBox`
  (*"with its settings open a card's minimum is 609"*), the hide rule off (*"a store showed two
  panels"*).
- **Probe `villager card:`** (D431) — a person's card shows its sections and not a building's parts,
  the dropdown offers the village plus every trade and reads the villager's pin, and **posed at its
  fullest** (40-letter names, a three-line note and reason, no tool, all three needs wanting, six
  skills of 40 letters) it is still 268 wide and **no label on it may trim**. Red-checked: a clipping
  job line (*"1 label(s) on a person's card may trim"*), an unwrapped note (*"widens to 838"*).
- **Probe `cards:` — the lodge's two names must FIT** (D432): the D423 check only failed when they
  fit and were not both shown, so a wider margin on every card read *"meat · others"* with the line
  green. Red-checked with every card at the person's margin: *"a lodge's "meat · leather" no longer
  fits its 77px cell"*.
- **`RenameTests`** — given, blank, too long; the hash sees a given name and not a born one; both halves of a building that is a store
  and a workplace take it, from either card, and an older save's are joined where one name was typed (D1389).
- A windowed `KITH_SHOT` of four cards (handoff trap 39) looked at once; the shot hook is not in the tree.

## 4a. Where the food is — one number on the bar, three places in the popup (D394) — ⛔ SUPERSEDED BY D410

> ⛔ **Superseded by D410 (2026-09-26), on Joe's word:** *"why do i still see 'food' in the top bar?
> remove it."* — and, asked where its two jobs should go, **"Remove it entirely."** There is **no
> food total on the bar, in `more ▾`, or anywhere on screen**: forage, wheat, fish and meat are read
> one by one, as their limits are (D409). The bar's survival-floor amber (D396) went with it, and
> so did the popup's three rows below. **Nothing in the sim changed** — `FoodTheVillageHolds` is
> still what the birth gate, the quota and the farm read, and the rule below about the larders
> still holds for them. A producer's swollen-buffer amber on its card is untouched. ⛔ Do not put
> the total back without asking him. The section is kept as the record of why it once existed.

Joe, playing D391 at year 37: *"Help me understand where all of the food is? There are 5 homes,
the largest of which has 475 food. Is it in the hunter's lodge? … all of these different versions
of the 'truth' of how much food there is can be very confusing."* The bar read **245** (the
shelves alone), the popup *in homes and huts +4,336* (larders and a 2,103-meat lodge lumped), a
farm's card *"it has 3092"* (`FoodTheVillageHolds`: shelves + huts, what the limit reads).
Three definitions on one screen.

**The rule: the number on the bar is the number the rules read.** The bar's *food* is
`FoodTheVillageHolds` — the shelves (granaries and markets) and the huts (producers' buffers,
armfuls in transit) — the same number the limit, the farm, the hunts and the birth gate read.
⚠️ The bar's own comment had said so since D378; the code read the shelves. **The larders are
outside it** and stay outside it — Joe: *"I don't want what is in the home larders to count
against the limit. The limit should be what is in storage, in transit to storage and in markets
— what is available to villagers outside of their home storage."* That was already the sim's
rule (D161, D362); now it is the screen's.

The `more ▾` popup names the three places, always present: **food on the shelves · waiting in
the huts · in the larders** (`FoodInGranaries`, `FoodWaitingInHuts`, `FoodInLarders` — the
first two partition the village's food, the third is shown and never decided on). A quoted total
says where it is: *"you asked the village to keep 2000 food and it has 3092 — 245 on the shelves
and 2,847 still in the huts."* And a producer's card whose buffer is half full or more reads
amber: *"Working — 2,103 waiting to be carried in, 53 armfuls"* (`BufferIsSwollen`,
`ArmfulsWaitingIn`) — a hunt brings 900 in fifteen ticks and a carry takes forty, so a lodge fills
twenty times faster than it empties, and until D394 nothing on screen said so. Guard:
`TheVillagesFoodIsTheShelvesAndTheHutsAndTheSentenceSaysWhere`.

## 5. Slice 2 — the two top bars, and the Overview panel goes (✅ built, D378)

The Overview — a dozen rows in a window at the top-left — is **two boxes on one bar** along the
map's top edge, where the eye already is, and everything it held that is not a number the player
glances at went to Settings. `Main.cs`, `BuildTopBars`.

| Box | What it says | Where it comes from |
|---|---|---|
| **Resources** | two rows: forage *(was "produce", D409)*, wheat, fish, meat / logs, firewood, stone, tools — a chip, a number, a name; then `more ▾`. ⛔ **No *food* umbrella** — it led row one from D378 to D409 and left on Joe's word (D410) | `InStores(g)` per good; `BarRows` fixes the eight in Joe's order, **every other catalogue good is behind `more`** in catalogue order (iron, leather today; a modded good lands there the day it exists — D210's rule kept) |
| **`more ▾`** | a popup: the leftover goods, then the one permanent row *on the ground* `+N`/`—` (its tooltip the per-good reason, D134). ⛔ The food rows (D367's *in homes and huts*, then D394's three places) are gone with the total (D410) | `OnTheGround(g)` summed, `WhyItIsOnTheGround` |
| **Villagers** | `N villagers · N adults · N children · N elders · N laborers` (dots in the map's own villager colours) over `Fernhollow · Day 3, Summer, Year 17 · 2 households` | `Population`, the life-stage count, `Laborers`, `Name`, `Clock`, `LivingHouseholds` |

**⚠ beside a good = the player's limit on it is met (D409)** — in a fixed 18 px slot after the name, so the bar
never moves when it comes and goes (the probe poses every slot), with `SimWorld.WhyTheLimitIsMet` as its tooltip:
who has stopped and the harvest paint left standing. It sits beside amber, never instead of it.

**Amber on a number = the village is short of it, by the sim's own reckoning** — the predicates that
staff the trades, so the bar and the Professions panel cannot disagree: firewood while
`LabourQuota.WoodcuttersWanted > 0`, logs while `LabourQuota.ForestersWanted > 0`, tools while
`SmithsWanted > 0` (D391); the tooltip says the number behind it. ⚠️ **Food is the exception since
D396:** it read amber while `TheVillageWantsMoreFood()`, which is *"would the foragers still be sent
out?"* — a fill line, so a granary 96 % full read as a shortage (Joe's QA pass). Food goes amber
**below the survival floor** — `VillageEconomy.SurvivalFloorFor(Produce)`, D62's derived half, what
the village needs not to die — and the quota's *"the food trades are out until it has N"* is a
clause in the tooltip beside the D394 sentence, so both readings are on the bar and neither is the
other. Nothing else has a demand
function today, so nothing else goes amber — ⛔ a stock limit is not one: a limit is a ceiling, and
holding less than a ceiling is not a shortage. A founding village opens with food and logs amber
and firewood not (no home yet, so the woodcutter quota wants nothing), which is honest.

**Rules that bind it.** The bar has no title — not foldable, not draggable, not in Settings'
window list, exactly like the control bar; `h` still hides it. **Fixed width and height by
construction:** every number is an `Amount()` cell (D367; 48 px for a good, 34 for a headcount),
the names are static, and `more ▾` is a popup rather than a fold — a fold would grow the bar and
push the roster under it (measured: 58 → 140 logical px tall with the rows laid on the bar). The
left column, a new card and the passing banner start below it (`TopOfTheLeftColumn`); the right
column does not move — the minimap stays top-right. The tick left the bar for the seed line in
Settings (*About this run*: build · seed · tick · config · log), where the *Not here yet* roadmap
fold went too.

⚠️ **Measured at the 1280-logical layout:** the bar is 1069×58 logical, ends at 816 px at the
default 75 % scale against a right column beginning at 966 — it clears until about 89 %; past
that it runs under the minimap, and the minimap is the one that is draggable.

**How it is tested.** The probe's `panels:` line prints the bar (`panel top`) on both passes and
⛔ if its minimum moved between the founding and twelve years in; the **`bars:`** line poses every
cell — the eighteen on the bar and in the popup — at `+12,345` and the clock line at a four-digit
year with two-digit households, and ⛔ if the bar or the popup moved, or if the bar's end crosses the
right column. Red-checked: one cell built without the trio → *"⛔ posing every cell at +12,345 moves
the bar 791x58 → 1149x58"* and `panels:` red on the second pass. **One zero, recorded:** the rows on
the bar instead of the popup scores nothing on either line, because `Amount()` cells are stable
whatever they sit in — that check is the 58 → 140 measurement above, not a guard. Two windowed
`KITH_SHOT`s (handoff trap 39) looked at: the founding with `more ▾` open, and a card twelve
years in; the hook is not in the tree.


---

## 6. Established — the day a building was finished (D784) — ✅ merged into `main` (D785)

**Joe (2026-11-16):** *"every building should have an 'Established: Spring 23, year 16' type of date in its card"*; his go, relayed by the coordinator session: *"Next: add the established line"*.

**What it reads.** Every standing building's card gets one muted line under its wear line, in the calendar a person's card
already uses for a birthday: *"Established Day 23, Spring, Year 16."* The day is the sim's own stamp — `RaisedAtTick` on
stores, workplaces, wells, libraries, the town hall and bridges, `HomeRaisedAtTick` on a house (`building-condition.md §4.1`,
D552) — so **nothing new is stored, saved or hashed, and no golden can move**. The card reads it through the wear report it
already asks for (`SimWorld.WearOf`), which gains the raised stamp beside the later of the two (`WearReport.Raised`); one call
writes both lines, on every kind of building card at once.

**The cases, with the recommendation put to Joe (⏸️ his):**

| Case | Recommended | Why |
|---|---|---|
| A building the founders put up on the first day | *"Established at the founding — Day 1, Spring, Year 1."* | The founding is the village's own date; saying so reads better than a bare Day 1. |
| A free building (a stockpile, a builder's hut) | The day it was laid out, like any other | It went up the moment it was marked on clear ground — that is its day. |
| The founders' cart | *"Came with the founders."* | It was never built; a date would be invented. |
| A building moved, a house raised a tier, a bridge rebuilt in stone | The day the building **now standing** was finished | The stamp is reset by those rebuilds, because the wear starts again. Keeping the first date through them would need a new saved and hashed fact — every golden moved for a line of text. |
| A site still being built, or a family with no house | No line | Nothing stands yet. |
| A house a family moved into, empty, after another died out | The house's day, not the family's | The stamp travels with the house (D552). |

**The probe** (`established:` — the view has no tests, D11): a building finished on a posed day reads that day; one finished
at the founding reads the founding sentence; the cart its sentence; a site no line; and the widest line holds the card's width.

**Built (D784):** `WearReport.Raised` (the raised stamp alone, beside `Since`, the later of the two) from `SimWorld.Report`; `Main.Cards.cs` one label, `Established`, under the wear line, written in `Wear()` — the one call every building card already makes — by `EstablishedLine`, and the cart's sentence after it in `ShowStore`; the probe in `Main.EstablishedProbe.cs`. probe `established:`, four mutants: the day dropped **1**, the line never shown **1**, the cart's sentence gone **1**, a site forced to show a line **0** — written down (D326): a site's card branches away before the wear call, so nothing there ever sets the line, and it stays hidden because every card starts with it hidden; restored by bytes, 0 markers.

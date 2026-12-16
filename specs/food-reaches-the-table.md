# Food reaches the table — every food buffer drains, a household shops for what it lacks, and the words say why

**Status: ✅ BUILT AND MERGED into `main` at Joe's word (D1190, *"Yes, merge"*, `1568930e`; built on `slice/food-reaches-the-table`, D1183–D1189, cut from `main` at `218d7954`).** ✅ §3, every food buffer
drains (D1184); ✅ §4, the meal rule and its fetch (D1185); ✅ §5, the wording ladder (D1186) — all guarded in
`FoodReachesTheTableTests` and red-checked; §6 swept and measured after, the four checks run, a windowed look taken (D1187, D1188).
⛔ §4.3, the evened larder, withdrawn at D1188; §4.2's detour asks for a trip's worth. ✅ Joe's two calls built (D1189): a child's
errand no longer keeps an adult home (§6.2), a buffer over its room takes a carrier a room's worth (§3.3); and since 7F (D1251) a pig or hen barn takes one a quarter of its room held (§3.3). Merged with an old save's births paused while its hoard is eaten (§6.3), told to Joe before his word.

> **Where this sits.** Joe's Willowdale (`willowdale-sorrel-marsh-52`, Years 64–65, about 140 people), his note of 2026-12-12:
> the *Run down* banner told him to build a farm, a hunter's lodge or a forager's hut when all three already stood, and
> *"logistics need attention"*. Traced on his save by the notes session (`willowdale-play-notes-1212b-findings.md`, note 1, in the
> coordinator's shared notes). Joe: *"yes, performance slice after food fix"*, then *"start the food slice in a new session"*.
>
> Neighbours: `food-in-the-huts.md` (D964–D965, the marketers first and the warning — widened here), `hunting.md §6a` (D683, the
> lodge's seats kept to carry — unchanged), `livestock.md` (the barn and the cull — the cull now waits on room),
> `storage-and-distribution.md` (D370's *who clears a buffer* — amended here), `health.md §5.6–§5.7` (the plate — §5.7 built
> here), `food-chain.md §3` (D523's share of each food — kept where no eater is named), `market-stand.md` / D671 (where a household
> shops — a margin added for a food it lacks).

---

## 1. What the trace found

1. **The meat is stuck in the barn.** At autosave-1 barn 1's own buffer held **21,600 meat** — 72 culls since Year 48, 61 % of
   all the village's food — every granary 0 meat, 39 larders 134 between them. Re-measured here (§6): **Ashbourne-larch-heath-28's
   barn holds 28,400 meat** at Year 74, the same stall on a second save.
   - The barn's buffer has **no room** (`int.MaxValue`, Stockpile's default), so `BufferIsSwollen` (*food at or above half its
     room*) can never be true. Neither D683's *every hand carries* nor D964's *marketers go to a swollen food hut first* ever
     applies — and `IsAFoodHut` named only the lodge, the fishery and the forager's hut anyway.
   - The herdsman carries his own barn only after the herd's work (D1044): 4 trips in 3 years with 48 sheep.
   - Laborers never clear a buffer (D370).
   - `HeldAgainstItsLimit` counts every buffer (D420), so meat read 21,600 against his 2,500 and the three hunters were stood
     down for years; `FoodTheVillageHolds` counts it too, so births were gated on food nobody could eat.
   - D362, D665, D683 and D964 each fixed **one building kind** after it starved a village. The barn is the kind none covered.
2. **A household fetches from the nearest store holding any food** (`FoodShopFrom`, D372 with D671's 4-tick margin) and never
   asks what kind. Joe set each granary to one food; every household whose shop was granary 2 (fish only) ate fish for years —
   the Dales, Marsh, Brewer, Hill (Kynbert 27 seasons), Wright, Brown.
3. **The plate mirrors the larder** (D523: a share of each food in proportion to the pile), so a larder 90 % fish gives a plate 90 %
   fish — the plain line.

## 2. What is decided, and by whom

- **The slice** — Joe, 2026-12-12: *"yes, performance slice after food fix"*; *"start the food slice in a new session"*. Its three
  parts are the findings' fix 1–3: every food buffer drains; `health.md §5.7` (meal and fetch); the words.
- **How far out of its way a household may walk for a food it lacks** — asked in this session, 2026-12-12, *"Measure 6–12, you
  pick"*: measured at 6, 8, 10 and 12 on his saves and the harness, the smallest that gets most of the gain taken, and the number
  put to him before any merge (§4.2, §6).
- **Water by the well on the way home** — asked in the same question, *"Not this slice"*. Not built here; it stays open.
- **The meal rule itself** — Joe, D935: *"as long as we include the meal rule at some point"* (`health.md §5.7`).
- **⚠️ D370 is amended, and on whose word.** D370 (Joe: *"it should only be 1) the fisherman (when its full) and 2) the marketer"*)
  kept laborers off every buffer because seven came for one cast. Fix 1 of the findings, which Joe's yes took, names a laborer
  carrying *"a swollen buffer nobody is clearing, … one claim a hut"* — the claim answers what D370 feared. Recorded as D370's
  amendment, not a quiet reversal.

## 3. Every food buffer drains

### 3.1 Every workplace that puts food in its own buffer has room

- **`barn_store_cap` 2,700** — the barn's buffer, the lodge's number (`hunter_lodge_store_cap`, three hunts): two culls of cattle
  (900 meat and 10 leather each — the third waits on the carrying, §3.4), eight of sheep (300 meat and a fleece). Shared with the
  leather and the fleeces, as the lodge's room is with its hides. Swollen at 1,350 food, so after a herd's second cull of cattle.
- ⛔ **A row whose trade puts food in its own buffer must state its room** — the hunter's, the fisher's, the farmer's and the
  herdsman's (`SimConfig` validation, refused at load). A modder's fifth food trade cannot ship an endless buffer by leaving the
  number out.
- **His saves.** A workplace saved with no room (every barn until now) takes its row's room when the save opens. ⛔ **Nothing is
  destroyed:** a barn holding 21,600 keeps it — `Stockpile` takes nothing more while it is over its room (`FreeSpace` is 0) — and
  drains under §3.3; the cull waits until it is under (§3.4).

### 3.2 One rule for every food buffer, not a list of kinds

`IsAFoodHut`'s kind list (hunter, fisher, forager) is deleted. **A food buffer is any standing workplace's buffer, and it is swollen
when it holds food at or above half its room** — `BufferIsSwollen`, D394's word, unchanged. So D964's marketers-first stage and
its warning (*"Only 318 food on the shelves … and 1,914 waiting here"*) now reach the barn and the farm as they reach the lodge.
A forager's hut keeps no food in its buffer (foragers carry to the stores) and a workshop's output is not kept at the hut but the
herbalist's remedy, which is not food — so nothing else is widened.

### 3.3 A laborer carries a swollen buffer nobody is clearing — one claim a hut

In `Decide`, below every job and **above helping with the harvest** (a load already caught is nearer to being eaten than a tree):
**a laborer** (no job) walks to the nearest swollen buffer (§3.2) that is worth clearing (an armful, and storage with room — D370's
one predicate) **and that nobody is already walking to** (`SomebodyIsClearing` — the producer's, the marketer's or another
laborer's claim; one a hut), and carries an armful to storage as anyone does (`TakeFromTheBuffer`). A job-holder who declined
their trade this tick does **not** (D370's crowd was them as much as the laborers). Willowdale has 27 laborers; one a hut is
the most that ever walk.

⭐ **And more for a buffer over its room (D1189, Joe's call on the old hoards: *"b - more carriers"*).** A buffer holding more
than its room — only an old save's, from before §3.1 gave the barn one — takes **one laborer per room's worth it holds**
(rounded up: Willowdale's barn, 21,600 against 2,700, takes eight at once; 2,701 takes two) until it is back at its room, when the
one claim a hut is the rule again. Counted the same way as the claim (`CarriersAt`: everyone walking to it to clear or collect,
the producer and a marketer included). A new village's buffers never pass their room, so it never sees a second carrier — *but for one kind (D1251, next).*

⭐ **And a slaughter barn's (D1251, `farmyard.md §5.3`).** A barn whose kind is slaughtered in autumn (7F's pigs and hens) takes
**one laborer for each whole quarter of its room held in food** (`slaughter_carriers`: 4), and is carried from its first quarter,
not only once swollen — a slaughter fills a barn faster than the one claim empties it (Joe's Hollowmere, posed with pigs, stood at
7 of 16 all winter while 24 laborers rested). The over-room count above still holds where it is more. Cattle and sheep barns, and
every other buffer, keep the one claim.

### 3.4 A full barn makes the cull wait

The cull is owed only while the barn's buffer has room for what one beast gives (its meat, its leather, its fleece); the shearing
likewise for a fleece. Until then the beast above the pasture stays — the herd holds at its pasture and one, the calves wait
on it (D593), as they do while no herdsman is seated — and the barn's card says so: *"9 head — the cull waits: barn 1 is
full, 2,600 food waiting to be carried to a granary."* — and for the shearing *"…; the shearing waits — barn 1 is full and wants
carrying to a store."* The herdsman does not walk to a cull with no room (`BehaviorSystem.Herd`); he carries his barn last, as
D1044 has it. ⛔ Never a cull that destroys the meat it cannot put down: the meat is the village's (§8, D30).

### 3.5 The limit and the food count — unchanged, and why

`HeldAgainstItsLimit` and `FoodTheVillageHolds` go on counting every buffer (D161, D420). **What was wrong was never the count —
it was a buffer that could grow without end and that nobody carried.** With every food buffer bounded (§3.1) and drained (§3.2–
§3.3), food in a buffer is a pass-through again, which is the condition D362 said the count is honest under. Carrying an armful
from the barn to a granary must not change the answer to *"has the village its 2,500 meat?"*, or the hunters would be seated and
stood down again with every armful. Two other readings were weighed and refused:
- **Leave buffers out of the limit.** The lodge's own meat would then never meet the meat row while it waited, and the hunters
  would hunt past the player's number into a full lodge — the D420 stall in the other direction.
- **Count a buffer only up to half its room.** A second number for the same meat, read by the limit and not the shelves; and a
  hunter stood down at 1,349 and seated at 1,351 is a flicker, not a rule.
What changes is **the words** (§5): when most of what meets a row waits in a buffer, the sentence says where.

## 4. A household shops for what it lacks, and the plate eats it (`health.md §5.7`)

All of §4 is read only while health is (`health_plain_percent` > 0). With health off a village shops, fetches and eats as before
— the free ablation, as W6's own was.

### 4.1 Short of a group

A household is **short** of a food group when that group makes **under `100 − health_plain_percent`** % of the food in its larder
(with what housemates are carrying home) — **under 10 % today**: exactly the larder that would give a plain plate. Read only for a
larder holding food (an empty larder's shortfall is food, not variety), and only for the groups some storehouse in the village
gives. Ties go to the groups' own order.

### 4.2 Out of its way, within a margin — `food_variety_detour_ticks`

Where a household fetches food (`FoodShopFrom`, the one rule the shopper walks by and the home card says, D744):
1. Its **shop** is chosen as today (D372, D671).
2. If it is short of a group (§4.1) and its shop does not hold enough of it, **the nearest store that does** — and that holds **a
   trip's worth of food**, the shop's own test (D372; D1188: without it the Wrights' fetcher, on Joe's Willowdale, walked to a store
   with a little wheat and little else and came home with 24, and the house starved) — takes the trip — if its
   walk is no more than **`food_variety_detour_ticks`** one-way ticks further than the shop's. Short groups are tried least-held
   first.
3. Otherwise the shop, as today.

*Enough of it* is what would lift the group off short — a tenth of the larder's target less what it holds — or the trip's worth, if
smaller. ⚠️ Not a fence (D201): nobody is refused a walk; the margin only says how far a household goes for variety rather than
food. The number is measured (§6) and put to Joe before the merge.

### 4.3 ~~At the counter: the larder evened out~~ — ⛔ WITHDRAWN (D1188)

⛔ **Built at D1185 and taken out at D1188.** Measured with and without it at detour 8 (§6): on his saves it bought nothing —
plain / run down summed 30.6 / 6.8 without it, 32.0 / 8.9 with — and on the harness's unplayed `every` openings it cost
48 people and 65 more cold deaths across twelve seeds (alive 55 against 108, with the variety rule and the carry each taken out
in turn to find it: the carry out, still 50; the evening out, 108). The likeliest reading, not proven: every household taking the
scarcest group first empties the stores of it, and the labour follows the empty shelf rather than the woodpile. A household's
fetch keeps D523's share; the walk to the store that holds the group (§4.2) is what brings it home. What it said:

~~A household's fetch (`CollectFromStore`) takes its food so that **each unit goes to the group the larder, with this armful, holds
least of**, among the groups the store gives; within a group the most filling first, and between foods of one worth a share of
each in proportion to the pile (D523). So the walk for grain comes home with grain. ⭐ Only the household's own fetch: the marketer
stocking a counter, the sharing between households and every other `MoveFood` keep D523's share.~~

### 4.4 The plate: the group they have had least of this season

A meal (`TakeAMealFrom`, an eater named) eats **from the group the eater has had least of this season first** (`AteThisSeason`,
§5.2 there), all of the meal from it if the larder holds enough, then the next; **within a group the most filling first** (bread
before wheat), and between foods of one worth D523's share. *"Ate fish — she had had none this season."* ⛔ Never a hidden score
weighing fullness against variety (§1.1). With no eater named (the conservation guards, a child's share), D523's plate.
§5.6's *bread first* survives inside the grain group only — which is what Joe's condition on it (D935) asked for.

## 5. The words say what is true — one ladder

**Why they have eaten only one food**, said wherever a plain diet is: the person's card (*Plain diet* and *Run down*), the village's
*A plain diet* and *Run down* moments (`SimWorld.WhyOnlyOne`, `SimWorld.Ladder.cs`). The first true case:
- **(b) Other food is in the stores, and their shop does not keep it:** *"The Dales fetch from granary 2, which keeps only fish; the
  village's grain and forage are in granary 1 and market 1."* — *keeps only* when the shop's own setting refuses the others (his
  setting, which he can change), *holds only … just now* when it would take them and has none. Two stores named at most, the
  rest as *"and 3 more"*.
- **(c) Other food is held, but only in a workplace's buffer:** *"…and 21,600 meat waits in barn 1, not yet carried to a granary."*
  — the buffer holding most of it. Said after (b) when both are true.
- **(a) No other food is held anywhere:** today's sentence, naming **only the buildings that do not stand** — *"A farm or a hunter's
  lodge would give them something else."* If every one stands: *"No other food is coming in just now."*

For the village's moments, the household is the one most of the newly plain belong to; with no household (a homeless villager), the
village's stores. **With their shop already giving another food** (the meal rule is at work on it), none of the three — the card
and the moments keep their old words. **And the stood-down note** (`WhyTheVillageWantsNoMoreOf`): *"you asked the village to keep 2,500 meat and it has
21,600 — 21,600 of it waits in barn 1, not yet carried in"* when the buffers hold half or more of what is counted.

## 6. Measured — `tools/harness/ZzFoodTable.cs`

Season means over three years from each save (copies), one line a run; the harness's `every` opening (a lodge, a fishery and a
farm raised free) 30 years, seeds 1–12.

**Before** (`main` at `218d7954`):

| save | Y | alive | plain | run down | larder meat | biggest buffer | hunters | fetch % |
|---|---|---|---|---|---|---|---|---|
| willowdale autosave-1 | 65 | 137 → 146 | 18.5 | 3.5 | 143 | 28,902 (barn) | 3.0 | 3.83 |
| willowdale autosave-3 | 65 | 133 → 143 | 16.2 | 3.7 | 139 | 24,801 (barn) | 3.0 | 3.86 |
| ashbourne-larch-heath-28 | 74 | 101 → 118 | 4.0 | 0.0 | 1,499 | 28,400 (barn) | 3.0 | 7.38 |
| hollowmere-honey-harrow-82 | 93 | 76 → 74 | 3.7 | 1.3 | 1,285 | 1,592 | 3.0 | 4.43 |
| fernhollow-dale-sumac-48 | 6 | 6 → 10 | 6.7 | 6.0 | 0 | 840 | 0 | 8.92 |
| fernhollow-moth-meadow-18 | 29 | 31 → 36 | 0.2 | 0.0 | 567 | 1,312 | 2.0 | 2.67 |
| stonebridge-meadow-robin-14 | 10 | 10 → 13 | 0.0 | 0.0 | 0 | 840 | 0 | 4.31 |

*(`hunters` counts seats filled, stood down or not: Willowdale's three are seated and carry, D683, but do not hunt.)* The `every`
seeds: no plain diet in any (three foods from the start), deaths all cold (the opening's own first winter, D515).

### 6.1 The detour swept (D1187) — `food_variety_detour_ticks` at 0 / 6 / 8 / 10 / 12, all of §3–§5 built

Season means over three years; *plain* / *run down* are people-seasons a sample, *fetch %* the share of adult ticks spent
fetching from a store. Stonebridge and Fernhollow-moth had no plain diets in any arm and are left out.

| save | before | 0 | 6 | **8** | 10 | 12 |
|---|---|---|---|---|---|---|
| willowdale autosave-1 plain / run down | 18.5 / 3.5 | 17.0 / 3.4 | 13.9 / 3.2 | **10.2 / 2.3** | 10.4 / 2.8 | 6.7 / 2.2 |
| willowdale autosave-3 | 16.2 / 3.7 | 14.3 / 3.4 | 16.7 / 2.9 | **13.1 / 2.4** | 10.9 / 2.5 | 13.7 / 2.8 |
| hollowmere-honey-harrow-82 | 3.7 / 1.3 | 5.2 / 2.0 | 3.8 / 0.7 | **4.1 / 0.7** | 3.2 / 0.6 | 1.8 / 0.3 |
| fernhollow-dale-sumac-48 | 6.7 / 6.0 | 6.7 / 6.0 | 4.8 / 2.8 | **4.3 / 2.0** | 4.3 / 2.0 | 4.3 / 2.0 |
| ashbourne-larch-heath-28 | 4.0 / 0.0 | 1.4 / 0.0 | 0.8 / 0.0 | **0.8 / 0.0** | 0.8 / 0.0 | 0.8 / 0.0 |
| **summed** | 49.1 / 14.5 | 44.6 / 14.8 | 40.0 / 9.6 | **32.5 / 7.4** | 29.6 / 7.9 | 27.3 / 7.6 |
| willowdale autosave-1 fetch % | 3.83 | 4.30 | 4.82 | **4.71** | 5.32 | 5.99 |

**Chosen: 8** — the smallest that gets most of the gain (the rule said back to Joe, D1183): the fewest run-down seasons of any arm
and 70 % of 12's cut in plain ones, for less walking than 10 or 12. One three-year run a save is noisy (autosave-3 is worse at 6
than at 0), so 8 and 10 are not told apart by this; 8 is the cheaper. *0* — the evened fetch and the plate alone, no detour —
barely moves the plain diet: the walk to the other granary is what does it.

⚠️ **Found by the sweep (D1187): an old save's barn hoard pauses births while it drains.** Ashbourne, five years: before, the
ledger (D387's birth gate, food *come into being* against food eaten) counted ~5,000 meat a year that went into the barn and was
never eaten (*produced* ~20,000, *eaten* ~14,000); with the cull waiting on a barn over its room, *produced* falls to ~12,500
against ~14,000 eaten — honestly — and births wait until the barn is under 2,700: 101 → 100 people in five years against 101 →
118. The barn drains ~2,000 a year at one laborer a hut. A new village never builds the hoard. **Put to Joe** (D1187): leave it,
or more carriers for a buffer over its room, or let the cull go on into it.

⚠️ **Laborers starving beside full shelves** (a household or two, in about half the arms): **pre-existing** — the five-year
before-run on Ashbourne starves three the same way (Wyndyl Bramble, Fernworth and Umbton Wood, all laborers, the shelves
holding 1,771). Not this slice's; recorded as a follow-up.

### 6.2 After (D1188) — and what the after-measure found

⛔ **The after-measure found two things wrong with what D1185 built, and both are fixed:**

1. **A detour to a store that cannot fill the trip.** On his Willowdale autosave-1 at detour 8, the Wrights' fetcher walked to a
   store holding enough of the missing group and little else, came home with 24 instead of a trip's worth, and the house of three
   starved inside a year (in the windowed look too: *"Hatxis Wright starved to death at 28"*). §4.2 now asks the store out of the
   way for a trip's worth of food as well, the shop's own test (D372); guarded (`ADetourIsOnlyToAStoreThatFillsTheTrip`, 1 red).
2. **The evened larder (§4.3) cost the unplayed openings their winters**, and is withdrawn — the numbers are in §4.3.

The sweep again with both (three years a save; *plain / run down*, people-seasons a sample; *s* starved):

| save | before | 0 | 6 | **8** | 10 | 12 |
|---|---|---|---|---|---|---|
| willowdale autosave-1 | 18.5 / 3.5 | 14.2 / 3.0 | 11.1 / 3.6 s3 | **12.2 / 1.8** | 10.4 / 3.0 | 8.8 / 2.9 |
| willowdale autosave-3 | 16.2 / 3.7 | 11.0 / 2.5 | 12.2 / 2.5 | **9.2 / 2.3 s2** | 14.5 / 2.7 | 10.6 / 2.7 |
| hollowmere-honey-harrow-82 | 3.7 / 1.3 | 6.0 / 1.6 | 3.8 / 0.7 | **4.1 / 0.7** | 3.8 / 1.2 | 1.8 / 0.3 |
| fernhollow-dale-sumac-48 | 6.7 / 6.0 | 6.7 / 6.0 | 4.8 / 2.8 | **4.3 / 2.0** | 4.3 / 2.0 | 4.3 / 2.0 |
| ashbourne-larch-heath-28 | 4.0 / 0.0 | 1.0 / 0.0 s1 | 1.6 / 0.0 | **0.8 / 0.0 s1** | 1.1 / 0.0 | 0.8 / 0.0 |
| **summed** | 49.1 / 14.5 | 38.9 / 13.1 | 33.5 / 9.6 | **30.6 / 6.8** | 34.1 / 8.9 | 26.3 / 7.9 |
| willowdale autosave-1 fetch % | 3.83 | 3.89 | 4.17 | **4.30** | 4.46 | 4.76 |

**8 stands**: the fewest run-down seasons of any arm, and plain diets cut by more than a third, for half a point more of the
day spent fetching. **Five years at 8** against five before: plain / run down summed 28.0 / 5.1 against 51.5 / 16.5; Willowdale's
barns 21,600 and 18,600 at the end against 36,702 and 36,402 (the cull waits on room; laborers carry); Hollowmere 76 → 84 against
76 → 73. The `every` seeds (30 years, unplayed): 108 alive at the end and 161 cold deaths against 100 and 166 before — no plain
diet in any, either side.

⚠️ **Still open, and Joe's to call (D1188): a far household starving beside thin shelves.** At 8, on Willowdale autosave-3, the
Meads — a herdsman and a spare hand, in the far west corner (-21, 23) — starve in year 66 (2 people; Ashbourne loses one, Brynret
Baker, the same way). The before-build never starves anybody on Willowdale in five years; on Ashbourne it starves three, the same
way (Wyndyl Bramble, Fernworth and Umbton Wood). Traced: the spare hand's fetch turns back empty-handed once (tick 31676), and
`PlanFetch` never sends anyone again while the larder runs from 86 to nothing and the village holds about 1,400; the herdsman is
cutting hay. Neither the detour, the plate nor the evening is in that path (the before-build, with none of them, shows it on
Ashbourne); what closes the fetch is not yet found. It is the same failure the before-build has, and this slice's changes move
which household it falls on — it is not shown that they cause it.

✅ **Found and fixed (D1189, Joe: *"fix it here"*).** The household's children were the fetchers: Perden Mead, two, on the
emergency restock for 66 ticks, and Vaelyan before him — a child carries little (12 and 31 home from stores 25 tiles off). The
one-fetcher-a-household claim (D372) counted them, so neither the herdsman nor the spare hand ever set out. A child's errand no
longer holds the claim against an able adult (`storage-and-distribution.md §14.9.1`); guarded
(`AChildOnAnErrandDoesNotKeepAnAdultHome`).

### 6.3 After Joe's two calls (D1189) — the child's claim and the over-room carriers, detour 8

| 3 years, 5 saves | plain / rundown | starved | Willowdale a1 / a3 barn at the end |
|---|---|---|---|
| before the slice | 49.1 / 14.5 | 0 | 30,102 / 25,002 |
| D1188 | 30.6 / 6.8 | 3 | 16,058 / 13,691 |
| **D1189** | **21.8 / 8.0** | **1** | **3,687 / 3,355** |

Five years: 21.5 / 7.0, two starved (both Ashbourne, which starves three on the before-build), against 51.5 / 16.5 before and
28.0 / 5.1 at D1188. The Meads live. The `every` seeds: 108 alive, 162 cold deaths (before the slice 100 / 166). Willowdale's barn
drains from 21,600 to its room inside three years, 1,000–2,000 a year at D1188.

⚠️ **What the carriers do not change: an old save's births wait while its hoard is eaten** (HANDOFF's D1187 trap). D387's gate is
*food made last year ≥ food eaten*. The old meat was counted when it was culled, years ago. Eaten now, it counts again as eaten
and never as made, while the meat limit (2,500) stands the hunters down and the full barn holds the cull. Eight years on the
saves:

| | gate shut | gate open again | people, 8 years | before the slice |
|---|---|---|---|---|
| Willowdale a1 | years 2–6 | year 7 | 137 → 134 | grows: 137 → 154 in five |
| Willowdale a3 | years 2–5 | year 6 | 133 → 127 | grows: 133 → 152 in five |
| Ashbourne | years 2–6 | year 7 | 101 → 96 | 101 → 125 |

Nobody starves on Willowdale in eight years. A new village never holds a hoard, so it never sees this.

## 7. Build order — one step a commit, guards first, red-checked

1. This spec, the claim, the harness. *(D1183)*
2. §3.1–§3.4: the barn's room, the validation, the load, the one swollen rule, the laborer's carry, the cull and the shearing on
   room. Guards in `FoodReachesTheTableTests`. ✅ *(D1184)*
3. §4: short of a group, the detour, the evened fetch, the plate. Guards. ✅ *(D1185; the evened fetch withdrawn, D1188)*
4. §5: the ladder, the card, the moments, the stood-down note. Guards. ✅ *(D1186)*
5. The sweep of `food_variety_detour_ticks` (6 / 8 / 10 / 12) on his saves and the harness; the number chosen and put to Joe. ✅ *(D1187: 8)*
6. Measured after; the goldens moved, each proven by ablation; the four checks; a windowed look at a copy of his Willowdale. ✅
   *(D1188: the detour asks for a trip's worth; §4.3 withdrawn; the far-household starvation put to Joe)*
7. Joe's two calls: *"fix it here"* (a child's errand no longer holds the household's claim) and *"b - more carriers"* (a buffer
   over its room takes one a room's worth). Guards, red-checked; measured again; the goldens proven. ✅ *(D1189)*

## 8. Determinism, the hash, saves

No new saved state. The room is the workplace's `Stockpile.Capacity`, already saved (and, as every capacity, not hashed — a
derived property of the building's row). `AteThisSeason` is already saved and hashed (W6). The ladder is words — derived, never
saved. A save from before opens: its barns take their room (§3.1), nothing in them is lost. Goldens move: the meal and the fetch
change for every village with health on; each is proven by ablation (health off, or the one rule taken out, puts the old number
back).

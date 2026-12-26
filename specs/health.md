# Spec: Health — diet first, then fever, the herbalist and the infirmary (W6)

> Status: **✅ W6 DONE — ALL THREE PIECES BUILT, PLAYED, MERGED AND PUSHED: the diet merged at D944, fever and the herbalist with
> `slice/w6-fever` at D967, both pushed at D968; the infirmary merged at D996 and pushed at D997.** ⭐ **The autumn warning widened at Joe's word (D1222, §6.1b) — built on `slice/phase-6-gate`, unmerged.** *(Read "📏 MEASURED AND
> 📝 SPECCED" as this line's head, piece 1 "not pushed" and piece 2 "▶️ his play next", until D1220, Phase 6's gate.)* ⭐ **The hut learned the day the founders' chest is gone, and the autumn warning held until the hut can be
> built (D1384, §6.1b, §7.11d); and the chest kept by the founder who knows herbs when the cart is pulled down (D1385, §7.11e) — built on
> `slice/hollowmere-notes`, unmerged.** ⭐ **The hut's badge and card follow its keeper's round (D1397, §6.3) — built on `slice/herbalist-badge`, unmerged.**
> **History:** 📏 MEASURED AND 📝 SPECCED (D934, 2026-11-27) ON `slice/w6-health`; ✅ EVERY CALL JOE'S ANSWERED (D935, §10): all as
> recommended, poultry its own group, the meal rule kept for later (§5.7).** 🔨 **Piece 1 on `slice/w6-health`: ✅ step 1 (D938), the five groups on the goods rows; ✅ step 2 (D939), the season's plate, the plain seasons, the card's words and the village's two warnings; ✅ step 4 (D940), falling ill and *sick in bed*; ✅ steps 3, 6 and 7 (D941), the view's stand-ins, measured (§4.5), the goldens moved by ablation and a golden that reaches health. ✅ **Played and approved; ⭐ merged into `main` at his word (D944, `fc0d810`), pushed.** ▶️ **Piece 2 — fever, herbs and the herbalist — 🔨 claimed on `slice/w6-fever` (D951); 📏 measured (D952, §6.0, `tools/harness/ZzFever.cs`); ✅ every call answered (D954: eleven as recommended, the old remedies written down in the library); 🔨 building — ✅ step 1, fever (D955); ✅ steps 2–6, herbs, the hut and herbalist, tending, the old remedies, the autumn warning (D957); ✅ step 7, the view, and step 8's golden (D958); 📏 step 8 measured with the real code (D959, §6.7a) — ⚠️ one herbalist saves about a quarter, not nearly all; ✅ call 13 his, *"Yes, (a)"*: the winter wait at the hut built (D960) and 📏 measured again (§6.7b) — ⚠️ it changes nothing, the walk between homes is the limit; ✅ call 16 his, *"Yes, (a)"*: a remedy fetched from home built (D961) and 📏 measured (§6.7c) — it answers a forage valley (206 → 131) and a big village (9 → 4), not a small one; ✅ call 17 his, *"Yes, (a)"*: §6.8 says what holds, and the autumn warning goes only to a village run down or of 50 (D962); ✅ calls 14–15 his (D962: *"yes to 14 and 15"*); ▶️ his play next.** ✅ **Piece 3 — the infirmary — ⭐ merged into `main` at his word (D996, *"approved"*, `8fa7d80c`), pushed at his word (D997);** claimed on `slice/w6-infirmary` (D981); 📏 measured on piece 2 as built (D982, §7.0, `tools/harness/ZzInfirmary.cs`) — about half of all fever is caught at home; 📝 specced (§7); ✅ every call his, all as recommended (D983, *"All as recommended"*); ✅ built, all six steps (D984) — 📏 measured (§7.0b): alone it answers a small village (15 → 4), not a big one; ✅ calls 9–10 his (D985, *"Yes, both"*: built instead of the hut, the moment saying so; the sentence and the stove kept); ✅ **revisited (D986, §7.10): the hut and the infirmary each worth having, their moments spaced — calls 11–13 his, *"All as recommended"* (D987), and built: the hut the herbs, the infirmary the beds stocked from a hut, the outbreak not before the herbs have been known two years.** ✅ **And the founders' remedy chest and fever from outside (D989–D990, §7.11): calls 14–19 his and every health sign hidden until the first fever — built; a hungry village meets fever at Year 10, its hut at 11, its infirmary at 14, no more dead.** Measured with `tools/harness/ZzDiet.cs` (§4), on copies of Joe's saves and on 21 unattended valleys.
> Found on the way, and fixed on this slice as its own commit (D933): **every save Joe had was refused by `main`** (§4.1).
>
> Phase 6, W6 of the workplan (`systems-complete.md §5.1`). Its blocker is answered (§4.1 there; D520). It comes before W8,
> drought, whose answer reads health.
>
> Neighbours: `morale.md` (contentment — a life; health is the body, and they share no cause, D797), `food-chain.md §3`
> (what a meal is worth, and the plate, D522–D523), `food-catalog.md §4` (food variety feeds health), `cemetery.md` (learned
> at the first death — the precedent for learning herbalism at the first illness), `batch-trade.md` (the row the remedy is
> made on), `forests-and-gathering.md` (the gatherer's sites, where herbs grow), `tech-tree.md §9.7` (herbalism, tacit).
>
> *(Read "not pushed" until D1282: every commit above is on `origin/main`, which reached `9d170821` on 2026-12-17.)*

---

## 1. Why

DESIGN's own opening sentence is a health story: *"old Mabel trained her granddaughter as herbalist before the fever took
her, and that's the only reason the town survived the plague year."* Today nobody in Kith is ever ill. People die of three
things — hunger, cold and old age — and what they eat matters only as how much.

D357 placed health's first content: **food groups, and an immunity that a one-food diet erodes over years, said before it
bites.** D797 gave health the varied diet outright when contentment was built: *one cause, one system.*

## 2. What is already decided, and by whom

| Decision | Where | What it fixes here |
|---|---|---|
| Diet is health's first content: food groups (grain, meat, fish, fruit/herbs), an immunity a one-food diet erodes over years, **said on the panel before it bites** | D357 (Joe: *"I completely agree"*) | §5 |
| The survival floor is solved at nutrition 1, the least any food is worth, so it holds for every diet — **health's stated blocker was already answered** | D520, found by the review (D788) | nothing waits |
| **Health and contentment share no cause.** A varied diet is health's, struck from contentment's row; contentment never makes anyone sick or die sooner | D797, D798 (Joe: *"Yes keep both"*) | §3 |
| Contentment refused *work slows* (§1.1's invisible multiplier) and *sickness and shorter lives* (§0.1's death spiral) | D207 (Joe) | §3 — health is held to both |
| Every pressure telegraphed, legible on the map, and answerable — its warning sentence in its spec before the code | Phase 6 gate item 6 (D751), D656 | §5.4, §6.4 |
| A plate is the best food first, then a share of each food worth the same in proportion to the pile | D522 §9 call 4 (Joe: *"yes"*), D523 | §5.6 — ⚠️ it makes a baking village eat only bread |
| Herbalism is **tacit — unwritable**; *health knowledge should be the most fragile thing the village holds* | `tech-tree.md §9.7` (D206's list, Joe's) | §6.3 |
| A building learned at the event that wants it: the cemetery at the first death | D395, D905 (Joe) | §6.3 |
| The fishery, the hunter's lodge and the farm can be built on Day 1 | the code (`SimWorld.WhyNotYet`) | a second food is a plan from the start |

## 3. Pillars, non-negotiables — and what would break them

- **§1.1 Legibility.** Every person's health is a word on their card and a sentence that says why (*"has eaten nothing but
  forage for two years"*). Every illness and every death from one names its cause. ⛔ **No hidden number**: there is no
  immunity percentage anywhere the player cannot read, and no effect that is not a visible state.
- **§1.2 Meditative pace.** The answer to a one-food diet is a *second food*, which is planning, not babysitting. Nothing
  here asks the player to click on a sick person.
- **§1.4 People, not spreadsheets.** A diet is per person — a household that eats from a fisher's arms eats differently from
  the one next door. The epitaph is a person's: *"Mabel died of fever at 68, in her bed. She had eaten nothing but forage for
  six years, and nobody tended her."*
- **§1.6 Slow and traceable.** Seasons, not ticks: a diet is read at the season's turn, like contentment.
- ⛔ **D207's two refusals, held here too:**
  - **Work never slows.** A run-down person works at full pace. A sick person is *in bed* — visibly absent, a state on the map
    and the card, never a percentage off someone's work. That is the line §1.1 draws: an absence you can see, not a
    multiplier you cannot.
  - **No death spiral.** Contentment refused *sickness and shorter lives* because misery that kills compounds. Health is the
    system that *is* allowed to make people ill — so it carries its own brakes: (a) a diet erodes from **variety, never
    quantity** — a hungry village is not made sicker by being hungry, so hunger never feeds illness (the other way it costs
    work: a few days in bed a year, which a village that never answers its diet feels as thinner food — measured, §4.5); (b) illness
    is staggered by a seeded draw, so the founders, who all go run down in the same season, never take to their beds on the
    same day; (c) in piece 1 nobody dies of illness at all; (d) in piece 2 fever kills only the run-down, the old and the
    very young, and only those nobody tends — and the herbalist who tends ships *in the same piece* as the fever (§0.1: a
    pressure only once its answer exists).
- **One cause, one system (D797).** Health reads what people eat and who is ill; it reads no contentment cause, and
  contentment reads nothing of health. A death from fever is a death — contentment's *death in the family* hears it as it hears
  every death, the existing consequence, not a shared cause.

## 4. Measured — `tools/harness/ZzDiet.cs` (D933)

What a person ate is not kept anywhere in the sim, so the harness reads it off the meal: it copies every villager's arms and
larder each tick, steps, and for each villager whose hunger fell takes the plate `SimWorld.FoodToTake` would take from the copy.
**Groups: grain (wheat, barley, bread) · fish · meat · forage.**

### 4.1 ⛔ First: every save Joe had was refused by `main`

All 198 newest saves (one per folder) were refused — 70 because they are older formats (refused on purpose since D507), and
**128 with *"This save holds a different list of techniques, which this game no longer has"***. W5 appended seven techniques
inside save format 13 and the loader demanded the count exactly (`SimWorld` load, `knowledge.Count != KnowledgeStates.Length`),
so every save made before W5 — **his newest, Hollowmere at Year 89 among them** — could not be opened. W5's spec meant old saves
to load (*"an old save reads 0"* for `beside_a_master`); the knowledge list was missed. **Fixed on this slice (D933)**: a save
with fewer techniques than the data opens with the newcomers unknown, as the building list has done since D598; one with more is
still refused. With it, all 128 open and run a year clean.

### 4.2 Joe's villages — the newest save of each, five years on

Of the 128 that open, **32 are lived-in** (Year 2 or later, five people or more); the other 96 are founding-day saves, which an
unattended harness starves (D447: that is the harness, not the design).

| | villages | what they eat (share of every unit) | per person-year: the top food's share |
|---|---|---|---|
| **Young, one food** (Year 2–7, 5–10 people) | 7 | **forage 97–100 %** | 90–100 % in nearly every person-year |
| **Two foods** (Year 6–17; fish and forage, one forage and grain) | 9 | about half and half (Ashbourne stone-ridge 85 % forage) | 50–75 % |
| **Three or four foods** (Year 13–89, 12–83 people) | 16 | no group above 55 %; the big villages 20–40 % each | under 50 % in most |

- **Every village starts on one food and stays on it for years.** Read across every save he kept that opens (322 of 547, at load):
  the second food arrived between **Year 1–4** (Thornfield, otter-spruce), **3–5**, **3–6**, **4–7**, **5–9**, **~8**, and
  **16–17** (Ashbourne, stone-ridge: twelve people on forage alone for sixteen years). Six young villages were still on forage
  alone at their newest save (Year 4, 4, 6, 6, 7 and 2).
- **Once a village has a second food, the plate already mixes it.** D523's *a share of each in proportion to the pile* means a
  fish-and-forage village eats close to half of each, every season — almost no person-year in those nine villages reached 90 % one food (Ashbourne stone-ridge, 85 % forage, is the exception).
- **A few households eat one food in a village that eats four — and it is fish, not bread.** Hollowmere honey-harrow: 48
  person-years of 407 at 90 % or more; Elderwood thistle-copse 15 of 230; Ashbourne yarrow-clover 10 of 109. Read by season
  (§4.4): of the plain seasons in his villages of three or four foods, **fish 226, forage 66, grain 11** (bread, one village),
  meat 2 — and only 5–18 % of it came out of the eater's own arms. It is the larder: a household fetches from the store
  nearest it (D523), and by the river that store holds fish.

### 4.4 The rule as specced, run on his saves (five years from each newest save; counted from the load)

Plain at 90 % one group, a season read at six meals or more; plain +1, varied −2; told at 4, run down at 12 (§5.3).

| | villages | told | run down within five years |
|---|---|---|---|
| One food (Year 2–18) | 20 with people in them | everyone, in every one that lived a year | **in 13 of the 20**, 3–6 years after the load (median 3.5); the other 7 died out first, unattended |
| Two foods | 9 | **nobody**, but Ashbourne stone-ridge (8 told — 85 % forage) | nobody |
| Three or four foods | 16 | 1–9 a village in six of them — fish households | **Hollowmere honey-harrow: 4 of 85 people** |
| Unattended harness, a lodge, a fishery and a farm | 15 that lived, 40 years | **nobody** (0.5 % of seasons plain) | nobody |

So at three years the rule leaves every village with two food trades alone, catches every village with one, and in his
biggest village finds four people in fish-only households — the one place it bites that is not the opening. That is a real
story (*the households by the river eat nothing but fish*) and its answer is already in the game: a market stall or a store
nearer them holding something else.

### 4.5 Piece 1 as built, measured (D941) — `tools/harness/ZzHealth.cs`, health on against off (`health_plain_percent` 0)

**His saves** (the 32 lived-in, five years from each newest): deaths **identical** on and off in every one; alive at the end
identical but one (Hollowmere holly-kestrel, 8 on against 7 off). Every one-food village told; **run down in 7 of them, 5–8 people
each, 8–13 illnesses and 42–65 days in bed in five years** (about 1.5 % of their person-days). The three- and four-food villages
told 1–22 people (fish households); **Hollowmere honey-harrow, Year 89, 5 run down, 2 illnesses, 10 days in bed**.

**The unattended played opening** (24 valleys, 30 years — forage alone for ever, the worst case: a village that never answers):
everyone told by about Year 1 and run down by Year 3; **about 2.6 % of person-days in bed**; alive at the end 278 against 288,
**starved 38 against 22**. ⚠️ Read by death (`ZzHealthWhy.cs`, five of the seeds): the starvations are village-wide famines at
village food 0, the same shape as health-off's own; 3 of the 38 were ill at the time, one in bed with an empty larder while the
village held 63 (as healthy villagers starve with 31–56 in the village, off). So illness is not killing people in bed; a few days'
work lost a year tips a thin village into its famine sooner. ⛔ That is the unattended harness (D447) — no player answers a
plain diet there — and it is put to Joe in plain words with his play.

### 4.3 The unattended harness — 21 valleys, 40 years, a lodge, a fishery and a farm raised free

The 15 that lived ate **grain 20 %, fish 24 %, meat 26 %, forage 27 %**, within a point or two in every valley; 95 % of
person-years had all four groups at 10 % or more, and none was one food. The six that died early ate forage 85–100 %.
**So a diet rule at 90 % one food never touches a village with two food trades, and touches every village with one.**

## 5. Piece 1 — the diet (its own playable, mergeable step)

### 5.1 Food groups — a column on the good

`GoodRow.FoodGroup` (`food_group` in the data file): **`grain`, `meat`, `poultry`, `fish`, `forage`** — five, poultry its own
(Joe, D935: *"poultry is its own group"*). Every edible good names one; an edible good without one is refused at load (the D277
shape: a fact about the good lives on the good, so a modder's new food lands in its group without code). Wheat, barley and bread
are **grain**; forage stands for fruit, nuts and herbs (D357's fourth group); the hunter's and the herd's meat are **meat**.
**Nothing is poultry yet** — the group waits for chickens, pheasants or wildfowl, so today a village has four to vary among.
⭐ **7E (D1245–D1246, `wild-split.md`): wildfowl is the first poultry** — a hunt on the riverbank, so a village whose lodge stands by
the river has five to vary among; a plain diet's sentence names *"a hunter's lodge by the river"* for poultry.
⭐ A group is not a nutrition: beef and venison, if they ever part, are both *meat* and may be worth different amounts.

### 5.2 What a person ate this season

Each villager keeps **what they ate this season, by group** (four counts, units). Every meal adds to it — `TakeAMealFrom` already
returns the plate. At the season's turn it is read, then cleared. A season is **plain** when one group made **90 % or more** of
it (§4: no mixed village comes near it; every one-food village is at 97–100 %). A season with fewer than a few meals (a birth, an
arrival) is not read.

### 5.3 Run down — the immunity, as a count of seasons

`Villager.PlainSeasons` — how many plain seasons this person has behind them:

- a **plain** season adds one;
- a **varied** season takes **two** off (never below nought) — getting better is twice as quick as wearing down, so a village
  that answers it sees its people recover within the year that follows.

| Seasons | The card says | What it does |
|---|---|---|
| 0–3 | *Well* | nothing |
| 4–11 | ***Plain diet*** — *"has eaten nothing but forage for a year. A body wants more than one kind of food."* | nothing yet — **the warning** |
| 12+ | ***Run down*** — *"…for three years, and it's telling. She'll fall ill now and then until she eats fish, meat or grain too."* | may fall ill (§5.5) |

The thresholds are **Joe's call 4** (§10). At *told at 1 year, run down at 3*: by §4, a village that has a fishery or a lodge
going by about Year 3 never sees *Run down*; his slower openings (a second food at Year 5–9) would, for a few years; Ashbourne
stone-ridge would have for thirteen.

### 5.4 ⭐ Said before it bites (gate item 6)

- **The person's card** — the needs row gains a sixth pill beside *Fed · Warm · Housed · Water · Content*: **Well / Plain diet / Run
  down / Sick**, the sentence as its tooltip, the food named (*"nothing but forage"*).
- **The village, at the season's turn when anyone first passes 4**: one log line and one notice — *"Nine people in Fernhollow
  have eaten nothing but forage for a year. In two more they will start falling ill — a fishery, a hunter's lodge or a farm
  would give them something else."* *(The code says "they will start to wear down", and names the food and why —
  `SimWorld.Health.cs` `SayThePlainDiet`; noted at D1220, Phase 6's gate.)* Said again, once, at the turn anyone first goes *Run down*. Never every season.
- ⭐ **Why only the one food — one ladder (D1186, `food-reaches-the-table.md §5`)**, on the card (*Plain diet*, *Run down*) and
  both moments: other food in the stores that their shop does not keep (the shop and the stores named); other food waiting in a
  workplace's buffer (the building and the amount); or nothing else held — only the buildings that do not stand, or *"No other
  food is coming in just now."* The list of every building, standing or not, is gone — Joe's Willowdale banner asked for a farm,
  a lodge and a forager's hut that all stood.
- **Its look (A314, Joe's picks — `sickbed-art.md §8`; built D942):** *Well* the met pill; *Plain diet* the amber pill
  (`UiLook.PillWarned()`) in ochre words; *Run down* and *Sick* the unmet. Beside it the state's face — fed up, queasy,
  fevered (`icons/health/`); none while well. The two warnings carry the same faces (`MomentMark.PlainDiet`, `RunDown`).
  No mark over anyone's head for a plain diet or run down (they last years); *Sick* on the map is the art lane's, after piece 1.
- **A count on the village panel** (*"2 run down"*), so a glance says whether it is one person or the village.

### 5.5 Falling ill (piece 1: never fatal)

A run-down person falls ill on a day with a seeded chance of **1 in 120** — about once a year, and never the whole village on
one day. **Sick in bed** is a new state: they go home and lie there for **5 days** (a homeless one lies where they
sleep), eat as anyone does, do no work, then get up *Run down* still. Their job is held, as for a rest. A child or an elder falls ill
the same way; a child never works anyway. **In piece 1 nobody dies of illness.** The cost is a few days' work a year for each
run-down person (about 1.4 %), shown as a person in bed and a line in the log: *"Ada has taken to her bed — run down after
three years of nothing but forage."*

### 5.6 The plate — bread first stays (Joe's call 7)

Since D522 a plate takes **the best food first, all of it that is needed**, so a household whose larder holds bread eats bread
alone while it lasts — which, with diet counted, could make a baking village's plenty a plain diet. **Measured (§4.2): it
barely does** — 11 plain seasons of grain in his villages against 226 of fish. **Proposed: leave the plate as it is** (his D522
call 4 stands, no golden moves for it), and revisit only if play shows bread-only households. The alternative, kept for him to
choose: a share of every group first, the best within each (meal and fetch together, D523). ✅ **Joe: bread first stays for now
(D935), on condition that §5.7's rule comes in later.**

### 5.7 ⭐ The meal rule meals will follow — kept, built later (Joe, D935: *"as long as we include the meal rule at some point"*)

✅ **Built (D1185, `food-reaches-the-table.md §4`), on `slice/food-reaches-the-table`** — Joe's Willowdale, Year 65, where
every household shopping at a granary set to fish ate fish for years. Both rules as written below, the plate in `TakeAMealFrom`
(an eater named); and the fetch with it, as this section asked: a household short of a group (under `100 − health_plain_percent`
of its larder) walks up to `food_variety_detour_ticks` (8) further to a store that holds it and a trip's worth of food (D1188). ~~And its armful evens
the larder~~ — withdrawn at D1188 (`food-reaches-the-table.md §4.3`). Read
only while health is; with health off a village eats as before. The trigger written below (*"at the latest with the first food
whose nutrition differs"*) was overtaken by his play.

Once foods are worth different amounts and diet counts, a plate eats **what does the eater most good**, in two rules a card
can say: **(1) the group they have had least of this season first; (2) within it, the most filling food first** (bread before
wheat). *"Ate fish — she had had none this season."* ⛔ Never a hidden score weighing fullness against variety (§1.1). Meal and
fetch together (D523). **Built at the latest with the first food whose nutrition differs from its group's** (Phase 7's variety,
or the cook's hot meal, whichever comes first); today it would change almost nothing (§4.2) and move every golden.

## 6. Piece 2 — fever, herbs and the herbalist — 📏 MEASURED (D952), ✅ EVERY CALL JOE'S ANSWERED (D954, D960–D962), 🔨 BUILT TO STEP 8 (D955–D962), ▶️ JOE'S PLAY NEXT

**Shipped together, because the fever may kill and §0.1 admits a pressure only with its answer.** Every number below was
measured before it was typed (§6.0); the calls in §6.9 are his before any code.

### 6.0 Measured — `tools/harness/ZzFever.cs` (D952)

Nothing of fever exists, so the harness **lays it over** a village as `main` plays it: each winter day a side model, with its own
seeded generator, gives fevers to the people the village really has that day, under the roofs they really share, and walks a
herbalist from a hut to them on the sim's own routes (a tile a tick, four ticks a day). ⚠️ It does not feed back: someone the
overlay kills lives on in the sim, so its deaths are a rate, not a history. The real code is measured again once built (§6.8).
**Weak** = run down, old (frail — `LifeStage.Elder`) or under five. Three sets: **his 37 lived-in saves** (the newest of each,
five winters on: 185 winters), **24 forage-only played valleys** (everyone run down by Year 3, 30 winters each: the worst case)
and **24 varied valleys** (a lodge, a fishery and a farm raised free: nobody run down).

**Who a winter finds** (at its first day, per village):

| | people | run down | old | under five | homes with a weak person / with two |
|---|---|---|---|---|---|
| His saves | 26 | 0.9 | 3.6 | 3.2 | 5.4 / 1.8 of 7.8 |
| Forage-only valleys | 9 | 7.3 | 0 | 0.4 | 2.7 / 2.6 of 3.0 |
| Varied valleys | 9 | 0 | 0.4 | 1.3 | 1.6 / 0.1 of 2.6 |

**Five shapes of fever tried** — a day's chance to *start* one (run down / old or under five / anyone else); a fevered
housemate's chance a day to *pass* it (to the weak / to the well); how long; who may die and when. The last three columns are
*winters with any fever · cases a winter · deaths a winter untended*:

| Shape | start | pass | days | death, untended | his saves | forage-only | varied |
|---|---|---|---|---|---|---|---|
| the diet's — only the run down start it | 1 in 90 / – / – | 1 in 12 / 60 | 10 | 1 in 30 a day from day 5 | 28 % · 0.4 · 0.04 | 86 % · 1.8 · 0.26 | never |
| anyone's, mild | 1 in 90 / 480 / 2,400 | 1 in 12 / 60 | 8 | 1 in 40 a day | 64 % · 1.5 · 0.13 | 86 % · 1.6 · 0.27 | 82 % · 0.3 · 0.02 |
| ⭐ **anyone's, mild, with a crisis** | **1 in 90 / 480 / 2,400** | **1 in 12 / 60** | **10** | **1 in 30 a day from day 5** | **77 % · 1.4 · 0.16** | **85 % · 1.7 · 0.26** | **83 % · 0.3 · 0.02** |
| anyone's, as first drafted | 1 in 60 / 240 / 1,200 | 1 in 8 / 40 | 8 | 1 in 30 a day | 82 % · 2.5 · 0.31 | 92 % · 1.6 · 0.34 | 93 % · 0.6 · 0.05 |
| anyone's, harsh, with a crisis | 1 in 40 / 120 / 600 | 1 in 6 / 30 | 10 | 1 in 20 a day from day 5 | 92 % · 5.2 · 0.54 | 94 % · 1.7 · 0.36 | 95 % · 1.1 · 0.12 |

In plain words, at ⭐: **one of his lived-in villages, untended, loses someone to fever about one winter in six** — the run down
first (about half of them catch it in a winter), then the old and the small children (about one in twelve of each); **a young
village on forage alone loses someone about one winter in four**, out of nine people; **a well-fed village about one winter in
fifty.** A well adult catches it about one winter in fifty and always gets up.

**Whether one herbalist keeps up** — deaths over all the winters, untended against one herbalist:

| | his saves (185 winters) | forage-only (720) | varied (720) |
|---|---|---|---|
| untended, ⭐ | 30 | 189 | 11 |
| one herbalist, the hut at the founding site, an 8-day fever that can kill from day 1 | 12 of 26 | 50 of 195 | 3 of 16 |
| ⭐ one herbalist, **the hut among the homes, a 10-day fever, the crisis from day 5** | **8** | **4** | **0** |
| one herbalist who sits with each patient until they get up (⭐'s fever) | 17 | 26 | 0 |

- ⭐ **The walk is the whole question.** A herbalist walks a tile a tick; from the founding site 36 % of his homes are more than
  12 tiles (three days) away, and from the best home to put a hut beside, 22 %. A fever that can kill from its first day kills
  people the herbalist is still walking to — so **the danger waits for the fever's crisis, on its fifth day**, and a herbalist who
  is there within four days saves everyone.
- **Visits, not vigils.** A herbalist who sits with one patient until they get up leaves the next one waiting; one who leaves a
  remedy and goes on keeps up.
- **Where one is not enough: his ~80-person Hollowmeres** (honey-harrow, the two great-library copies, Orwin's) — 13–18 cases in
  their worst winter, the last patient waiting up to 15 days; five of the eight deaths with a herbalist were there. In every
  village under about 50, one herbalist lost one person in 185 winters, or none. **A big village builds a second hut.**
- **Remedies a winter:** 1.4 a village on average; **at most 7 in a village under 50; 13–18 in the Hollowmeres.**
- **Autumn's foretelling would speak** in about four winters in five in his villages, since nearly every village has someone
  old or small in it (§6.1b).

### 6.1 Fever

- **Winter only.** On each winter day a **run-down** person starts a fever with a chance of **1 in 90**, an **old** person or a
  **child under five** **1 in 480**, anyone else **1 in 2,400** — in id order, on the world's seeded generator, at health's place
  in the tick (step 6d). **Each fevered person under the roof passes it** with **1 in 12** a day to the weak and **1 in 60** to
  the well. **One fever a person a winter.** *(Calls 1–2.)*
- **Ten days from its first** — `SickInBed`, as piece 1's illness, with the fever's day kept (`Villager.FeverDay`, 1 on its
  first; `FeverYear`, one a winter): home, no work, the job held, eating as anyone does. **The ten days run from the fever's
  first, the walk home among them** — the bed holds what is left (D955); and **it breaks after its tenth day in bed or not**, so
  nobody is left fevered, and drawing at the crisis, for ever (a child, or anyone who never reached their bed). Piece 1's illness
  stays as it is beside it (any season, five days, never fatal).
- ⭐ **The crisis comes on its fifth day.** From then, a **weak** patient **nobody has tended** dies with a chance of **1 in 30 a
  day**. A well adult always gets up. A **tended** patient (§6.3) gets up in half the time left and **never dies of it**.
- ⛔ **No death before the answer:** fever kills nobody in a village that has not known herbalism for a full year (§6.3's
  learning; call 3). The first fever is a warning, said as one.
- `CauseOfDeath.Fever` (appended). Its epitaph names who they were and whether anyone came: *"Mabel Fern died of fever at 68, in
  her bed. She had eaten nothing but forage for six years, and nobody tended her."* — *"…at three. Nobody tended him."* —
  *"…old and frail, and the herbalist was still on the road."* The last villager's line gains its case.

#### 6.1a The log and the card

- *"Ada Fern has a fever."* · *"Mabel is tending Ada."* · *"Ada's fever has broken."* And once a winter, on its first case:
  *"Fever has come to Fernhollow with the winter."*
- The card's health pill says **Fever** (the art lane's fevered face is already *Sick*'s), its sentence *"Ada has a fever, four
  days in. Nobody has tended her yet."* / *"…Mabel came yesterday; she'll be up in three days."*

#### 6.1b ⭐ Foretold at autumn's turn (gate item 6)

Said once each autumn, **only when the village has weak people and a herbalist could not see them all through** — ⭐ **and only to
a village that is run down or big** (Joe's call 17(a), D962): somebody in it run down, or **`fever_warning_village_size` (50)
people or more**. A small, well-fed village with only an old one or a child is not told: fever there is rare, and measured, a
herbalist does not change it (§6.7c). 0 tells every village with weak people, as D954 did. ⭐ **Since D1222 (Joe, *"Yes, build
both"*, the gate's finding 1, D1220): that holds only while fever cannot kill before the coming winter is out** — once the grace
(`fever_grace_years`) runs out before the winter's last tick, every village with weak people is told, whatever its size and diet.
Millbrook (44, well fed) lost one to a fever no autumn had foretold, the grace running out weeks into that winter
(`SimWorld.Fever.cs` `FeverCanKillThisWinter`).

- no herbalist: *"Fever comes with the winter. Here seven are run down, three are old and two are small; a herbalist could save
  some of them."* (herbalism not yet known: *"…and nobody here knows the herbs."*) — *"could see them through it"* until D962,
  a promise no herbalist measured keeps.
  - ✅ **Never before the hut can be built (D1384)** (`IsUnlocked`), so the words *"nobody here knows the herbs"* are gone. Joe, of his
    Hollowmere: *"why does the game tell me about a herbalist when i cant build one yet?"* — it had said so six autumns running (Years
    20–25), the hut waiting for the fever of Year 25. Asked *"Let the herbalist's hut be built once the founders' medicine is gone?"*, he
    answered *"Yes, do that"*: the hut is learned the day the chest is gone (§7.11d), and a village still holding its chest has that for
    an answer and is not warned. ⚠️ **What it does not hear:** with the chest there and fever able to kill (from Year 2, the grace counted
    from the founding), no autumn foretells it. Fever's own rules are as they were: he did not pick the later first death (D1381's B).
- a herbalist short of remedies: *"Fever comes with the winter. The herbalist has two remedies for the twelve here who could die
  of it."*
- ⭐ **remedies enough, but the weak beyond the herbs** (D1222, the gate's finding 2): *"Fever comes with the winter. The herbalist has
  remedies enough, but eight of the weak here live more than three days' walk from the herbs; a hut nearer them could save them."*
  The weak counted in people, their homes more than `fever_crisis_day` − 2 days' walk from every standing hut — the reach the hut's
  card counts in homes (§6.3; `WeakBeyondTheHerbs`). Traced on copies of his Willowdale and Ashbourne: every fever death with a
  herbalist standing (2 and 4 in twelve years) lived beyond it, the herbalists well and the shelves full.
- Never when there is a herbalist with remedies enough and every weak home within reach. *(Read "Never when there is a herbalist
  with remedies enough" until D1222.)* A notice in the log's Warning colour, with the fevered face (call 4).

### 6.2 Herbs and the remedy

- **Herbs** (`herbs`, a good, not food) — **gathered by the herbalist, spring to autumn, at a wooded tile in the hut's ring**,
  as the forager does (`AGatheringTileFor`; `gatherer_hut_ring_tiles` 8), **4 a gather** at full woods, fewer as the woods thin
  (the forager's *wooded share*). A hut with no woods in its ring gathers nothing, and its card says so (call 7).
- **Remedy** (`remedy`) — **2 herbs a remedy**, made at the hut on **W1's batch row** (the herbalist's row: herbs in, remedy out,
  no firing). **Both goods are kept at the hut**, never carried to a store.
  - ⭐ **Herbs or a remedy on the ground go to the hut on the herbalist's own errand** (D1161, Joe's Willowdale note 12). No store
    building takes either, so the tidy errand passes them by (`HasAShelf`) — Joe's ten, the founders' chest carried out of the
    cart he emptied in Year 6 and set down at the warehouse that refused them, lay there forty years and filled his limit of 10
    with nothing on the shelf. In their year, after herbs in hand and before a remedy is made: the nearest reachable heap of
    herbs or remedies nobody is already fetching, the hut's shelf with room — *fetching herbs off the ground for the hut* — taken
    up to what the shelf has room for, and carried home as gathered herbs are. A hut's, never an infirmary's.
  - ⭐ **The bar counts them where they are kept** (D1161): a good no store building keeps reads the limit's own count — the
    shelves, the ground, the hands (`HeldForTheBar`) — so the *more* list's remedy and the hut's *"has 10 stored"* are one number.
    Every other good reads the stores, as before.
  - ⏸️ **Not changed:** emptying the founders' cart still carries its remedies out with everything else, to a heap until a hut
    stands; the chest's moment then counts the cart empty.
- **The hut keeps up to 10 remedies and 20 herbs** (stock-limit rows the player may raise or lower, D62): the measured worst
  winter of a village under 50 is 7. So **autumn's shelf of remedies is the winter's answer**, the way the granary is — about
  five gathering trips and ten makings a year.

### 6.3 The herbalist and the hut

- **The herbalist's hut** — **2×2** (the art lane's recommendation, so its herb garden reads; call 5), **20 logs and 5 stone**,
  placed like a building. **One herbalist** (the tavern keeper's shape, `tavern.md §5.4a`: a want of one per standing hut).
  **Learned at the village's first illness** — piece 1's, or a first fever — as the cemetery is at the first death, with its
  moment: *"Ada Fern is the first to fall ill here. Someone who knows the herbs could see the village through its fevers."*
- **Their year, in order:** in winter, **tend** (below); otherwise **make a remedy** while there are herbs and the shelf is under
  its limit; otherwise **gather herbs** (spring to autumn) while under theirs; otherwise **a laborer between** (the
  groundskeeper's shape, D915). **Does not stand down in a famine** — fever is a need, not a comfort (call 8).
  - ⭐ **But in winter, while fever is on, never a laborer: they wait at the hut, ready** (Joe's call 13(a), D960 — *"Yes, (a)"*).
    Nothing to tend, nothing to shelve or make: they walk to the hut and wait there, *waiting at the hut, ready for the sick*,
    asked again **every tick**, so a fever is seen the tick it begins and the remedy is already in reach. Hunger, cold and rest
    still come first, as for anyone. A wait is a tick waiting for the work, not on it (D183's idle rate). Spring to autumn,
    and in a game with fever off, call 8 as it was.
  - ⭐ **The hut's badge and card follow that order (D1397, Joe: *"why does the herbalist hut say there is nothing to make…"*).** A
    remedy is made the moment there are two herbs, so the shelf is nearly always short of the next one; that is the round, not a
    fault. **No badge** while a remedy can be made, herbs can be gathered, or a remedy's herbs are in the keeper's arms or on the
    ground to fetch; **none in winter**. **Enough already** at the remedy limit. **No ground** with no woods in reach. **Herbs
    missing** only when the herbs limit is met with too few on the shelf for a remedy: *"No more are gathered: you asked the village
    to keep 1 herbs and it has 1."*
  - ⭐ **The card says how it is going:** *"Umbtris is gathering herbs. Each trip brings back 1, because forager's hut 1 gathers in
    the same woods. A remedy takes 2."* — the number that keeper really brings (`HerbsATripBy`, the gather's own sum). Under half of
    what full woods give, it says why: *the woods here are thin* where under half the ring is wooded, otherwise the hut that shares
    them (D260), or *other huts*. In winter, *"Herbs are gathered again in spring."* Its light is off exactly when it has a badge.
- **Tending is a visit** (call 6): the herbalist takes one remedy from the shelf, walks to the sick person's home, sits with them
  **a day**, and goes on to the next or home. The patient is tended from the herbalist's arrival. **Who first:** the weak before
  the well, then the soonest to their crisis, then the nearest. With no remedy on the shelf there is no tending.
- ⭐ **A remedy fetched from home (Joe's call 16(a), D961 — *"Yes, (a)"*).** When someone lies fevered and untended, **a well grown-up
  of their household** — adult or elder, not fevered or ill, not the herbalist — **walks to the nearest herbalist's hut with a
  remedy on its shelf, takes one, and brings it home**: the patient is tended from the moment it is given, exactly as a
  herbalist's visit tends (up in what `TendedDaysLeftPercent` leaves, never dying of it). It is the household's errand, the
  emergency restock's shape and place (above work, below eating and warmth), and it wakes a sleeper and breaks off a job: a fever
  is the most urgent thing in a house. **One on the way a patient, whoever claims them first** — the herbalist or a housemate
  (`TendingWhom` is the claim; a fetch broken off by the cold gives it up at once). (Tried and taken out, §6.7c: *whoever is
  nearer goes* — a free herbalist overtaking a housemate still on the way to the hut. It compared one patient's walk and not the
  herbalist's queue, and measured no better anywhere — a big village's dead 4 → 11.) **The household's emergency restock leaves a fetcher be** — the remedy first, the larder asked again at home; their own warmth still comes before both (a restock that took the fetcher half-way dropped the claim, and the herbalist went instead). **The herbalist's own round is
  unchanged** — whoever nobody has gone for, the weak first — so a household with nobody to send is still visited, and the
  fetch only adds legs: it can never leave a patient worse off than D960. (Built first as *"the herbalist leaves a household with
  someone to send"*; its golden village, homes five days from the hut, then tended nobody — a ten-day round trip outlasts a
  ten-day fever — so it went.)
  - Its words: *walking to the herbalist's for a remedy* / *bringing a remedy home*; the log, *"Tom Fern walked to the herbalist's
    for a remedy for Ada Fern."* and *"Tom Fern brought Ada Fern a remedy from the herbalist's."*; the patient's card, *"Tom has
    gone to the herbalist's for a remedy."*; an epitaph, *"Tom was still on the road with a remedy."*
  - ⛔ **A remedy is never stranded.** One in hand reaches the patient; one nobody needs by the time it is home (the fever broken,
    the patient dead, or tended meanwhile) is carried back to the hut's shelf. **A remedy in arms at a door is never put in a
    larder** (D959's trap): `UnloadAtHome` leaves it in hand, and the errand takes it on — home to a patient, or back to a shelf.
  - No fetch with nothing on any shelf (the autumn warning's case), and none with fever off.
- **More than one hut**: each its own herbalist and shelf; a patient goes to the nearest herbalist free. The card says how far
  the homes are: *"Four homes are more than three days' walk from here; fever turns dangerous on its fifth day."* (D843's trap: a
  reach wants its count on the card.)

### 6.4 The skill, and the old remedies — written down (Joe's call 9, D954)

- **Herbalism**, a skill row grown by the herbalist: like every trade's, a master works twice as fast (`WorkTicksFor`) — the
  gathering, the making and the day at the bedside.
- **A technique of the herbalist's, written down like tempering or tracking** (Joe, D954: *"this should be written down in the
  library"*): ***the old remedies*** — worked out by a master herbalist: **a tended patient gets up in a quarter of the time left
  instead of half.** A library keeps it as it keeps every recordable technique (`Recordable` true, the default); with no library
  it is lost with the last who knew it: *"Nobody knows the old remedies now. Mabel was the last."* No *five years beside a
  master* rule — that is the unwritable technique's (D925). ⚠️ *Read "unwritable (`Recordable = false`, as reading the water) …
  the library cannot keep it" until D954.* `tech-tree.md §9.7`'s *Herbalism — tacit, unwritable* is overruled for this technique;
  the skill itself, as every skill, dies with the person.

### 6.5 Determinism, the hash, saves

- **Hashed and saved** (sparse; an old save reads 0 — nobody fevered, herbalism learned only if anyone has ever been ill):
  `Villager.Fever` (days left), the fever's day, *had one this winter*, who tended them; the hut's two goods; the tick herbalism
  was learned.
- **Derived, never hashed** (D335): who is weak, the herbalist's queue, the autumn count.
- **The draws** in id order at step 6d, after piece 1's.
- **Goldens will move** — every golden with a winter in it, since the well's 1 in 2,400 draws are new. Each move proven by
  ablation (fever off: its start chances 0).

### 6.6 What it must not do

- ⛔ Never slows work (D207): the fevered are *in bed*, an absence on the map.
- ⛔ No death spiral: a fever never makes anyone run down; the weak are weak by diet or age, never by a fever behind them.
- ⛔ Never a hidden number: the card names the fever's day, who tended them, and the crisis.
- ⛔ Never punishes what it could not show: the year's grace, the autumn warning, the card's far homes.

### 6.7 Build order — one step a commit, TDD, red-checked

1. ✅ **Built (D955).** Fever: the draw, passing under a roof, ten days in bed, the crisis, `CauseOfDeath.Fever` and its epitaph;
   the year's grace (`SimWorld.FirstIllnessTick`); saved and hashed. **With fever off nothing of piece 2 is kept** — not even
   the first illness — so a village with `fever_days` 0 hashes as before, and that proved the three goldens that moved (the
   shipped fifty-year pair, `SkillTests`' shipped fifty years, the Phase 5 golden). ⚠️ **The fixture village keeps fever off**
   (`VillageFixtures.Village`, and Phase 0's village of one): it eats forage alone and nobody builds it a herbalist, so an
   untended fever took seven of its twelve by Year 8 and moved 57 guards of other systems; five shipped-config guards that need
   a village to live long (`KnowledgeAtRiskTests`, two of `SkillTests`', `MarketShopTests`' kept market) take
   `ShippedConfig.EstablishedWithNoFever()`, and the band's save pose its fixture with fever off. Fever's own guards
   (`FeverTests`, 18 tests, 30 cases) pose it on.
2. ✅ **Built (D957).** Herbs and remedy: `Goods.Herbs` (18) and `Goods.Remedy` (19), not food, stored by a new
   `StoreKind.Hut` — kept only in the workplace's own store, so nothing carries them off; known with the hut. The remedy on
   W1's row with one new column, **`kept_at_the_hut`** (the input off the hut's own shelf, the output back onto it) and one new
   hands rule, **`EverySeatAllYear`**. The shelf is the player's stock limits, which already count a workplace's store
   (`herbs` 20, `remedy` 10 at the start).
3. ✅ **Built (D957).** `BuildingKind.HerbalistsHut` (38), *herbalist's hut*, 2×2, one seat, the forager's ring;
   `JobKind.Herbalist` (21), *herbalist*, hired in the tools band after the carpenter, never stood down. Learned at the first
   illness (`WhyNotYet`, *"Nobody here has fallen ill yet — the herbs are learned at the first illness."*) with its moment,
   *"The first illness"*. The herbalist's day (`BehaviorSystem.Herbalist.cs`): herbs (or a spare remedy) home to the shelf, a
   remedy while there are herbs and room, herbs gathered spring to autumn in the ring, a laborer between. ⚠️ **Its own states,
   not the forager's** — `WalkingToTheHerbs`, `GatheringHerbs`, `CarryingHerbs` — because `ErrandKind` reads a gathering state
   as the forager's errand and would recall the herbalist home (the art lane's *"or a new state"*, A330). Measured in a test
   village: an ill-placed hut's ring gives 1 herb a gather; ten herbs make five remedies in a stint and a half.
4. ✅ **Built (D957).** Tending: `FetchingARemedy` → `WalkingToTheSick` → **`TendingTheSick`** (D956), a day at the bedside
   through `BeginWork`; the patient's `TendedBy` set on arrival (never dies of it, the days left halved, the bed with them),
   cleared when the fever breaks; the herbalist's `TendingWhom` fixed at departure, so two never go to one. Who first: the weak,
   then the longest fevered, then the nearest, then by id. No remedy, no tending. The card: *"…Mabel is on the way."* /
   *"Ada has a fever; Mabel has tended them, and they'll be up in four days."*; the log, *"Mabel Fern is tending Ada Fern."*;
   the epitaph *"The herbalist was still on the road."* when one was. `SimWorld.IsTended(villager)` for the art lane's jar.
5. ✅ **Built (D957).** Skill 21, *herbalism*; technique 11, ***the old remedies***, recordable (Joe, D954), worked out at
   mastery, a new column `tended_days_left_percent` (25: a tended patient keeps a quarter of the days left, untaught half); the
   great library's shelves 11 → 12. ✅ **The reading of call 9 his** (D969, *"Yes, as built"*: written like tempering; no five-years carrying).
6. ✅ **Built (D957).** At autumn's turn (`SimWorld.ForetellTheFever`, derived, latched nowhere): *"Fever comes with the
   winter. Here two are run down and one is old; a herbalist could see them through it."* (no herbalism yet: *"…and nobody
   here knows the herbs."*), or *"The herbalist has no remedies for the two here who could die of it."*; nothing with remedies
   enough or nobody weak. A notice in the Warning colour. The log's lines and the card's were built with steps 1 and 4.
7. ✅ **Built (D957–D958).** The bar's latch (Civic, beside the tavern and the cemetery), the trade's lavender, herbs sage, the remedy plum (D957); `main` merged in for the art lane's pictures (A324–A328), re-imported; `RoofOf` → thatch, one chimney, `YardKind.Herbalist`; `StockRead.Remedy` and its `building yards:` row; the hut's card — *"Mabel keeps the herbs. Four homes are more than three days' walk from here; fever turns dangerous on its fifth day."* (`SayTheHerbalistsHut`, `HomesTooFarFrom`) — and its three numbers, remedies, herbs, homes too far (D958). As specced: the view: the hut's row in `VillageMap.Roofs.cs` (thatch, a chimney, `YardKind.Herbalist`), its colour, the stock read, the
   bar, the card. ✅ **The pictures are in `main`** (A324–A327, `c66b9c3`, not pushed): found by the row names *herbalist's
   hut*, *herbs*, *remedy*, *herbalist*; `YardKind.Herbalist` and its garden already built (`VillageMap.Herbalist.cs`, probe
   `herbalist's hut:`). The slice adds: `RoofOf` → thatch, one chimney, `YardKind.Herbalist`; `StockRead.Remedy` (the hut's own
   remedies) with `StockReadOf`'s row **and** its row in `VillageMap.YardsProbe.cs`'s §2 table (else `building yards:` goes red);
   `TradeGlyph` `#8b78a6`, `GoodsPalette` herbs `#8fae6a`, remedy `#7a4a6e`; after taking `main`, one headless `--import` and the
   `.uid` / `.import` churn tidied (HANDOFF's art trap 56). `herbalist-art.md §3, §5`. The herbalist's two poses (gathering,
   tending) are mocked (A330, `herbalist-art.md §6.4` on `art`, his pick pending); the sim gives them these seams, taken as the art
   lane asked (D953): **gathering** is the forager's `VillagerState.Gathering` with `JobKind.Herbalist`; **the walk to the sick**
   carries `Goods.Remedy` in `Villager.Carried`; **tending** is a new `VillagerState.TendingTheSick` (*`Tending` is the farmhand's, a sown field in summer — read "`VillagerState.Tending`" until D956*) that `DescribeState` and
   `ShownOnTheMap` treat as **indoors at the patient's home** (A320's trap: an unknown state is drawn at a door); and
   **`SimWorld.IsTended(Villager)`**, a read off the saved `TendedBy`, cheap each frame. The view's pictures stay the art lane's.
8. Measured with the real code on his saves and the harness (§6.0 again); the goldens, each move proven by ablation; a golden
   that reaches a fever and a tending.

### 6.7a 📏 Measured with the real code (D959) — `tools/harness/ZzFeverReal.cs` — ⚠️ the herbalist answers far less than §6.0 said

Three arms on his 37 lived-in saves (five years each) and 24 forage-only played valleys (thirty years): **fever off**; **fever,
untended** (no hut, as an unattended village plays); **fever with one herbalist** — a hut raised at load where a player would put it
(among the homes, with woods in its ring) and the herbalist **hired by the village as the game does** (after the food floor), or
**pinned** to it (the player's override).

| | fever off | untended | one herbalist, hired | one herbalist, pinned |
|---|---|---|---|---|
| **His villages under 50** (31) — dead of fever / cases / tended | 0 | **14** / 169 | **12** / 138 / 40 | 9 / 120 / 60 |
| … starved · alive at the end (472 at the start) | 5 · 596 | 5 · 584 | 10 · 565 | 14 · 566 |
| **His villages of 50 or more** (6) | 0 | **7** / 135 | **3** / 138 / 39 | 7 / 135 / 43 |
| **Forage-only valleys** (24, thirty years) | 0 | **206** / 1,187 | **157** / 1,356 / 676 | 158 / 1,337 / 689 |
| … alive at the end (96 at the start) | 278 | 115 | 142 | 135 |

- ⭐ **Untended, fever is milder in his villages than the overlay said** (14 dead in 155 village-winters under 50, about one a
  village every eleven winters, against §6.0's one in six) — the overlay's dead did not feed back, and the real weak are fewer.
- ⛔ **But one herbalist saves only a fifth to a quarter of them, not nearly all.** Tended: about **three fevers in ten** in his
  villages, half in the valleys. Where the untended time went, traced on three valleys: **the walk** — to the hut for a remedy, then
  to the patient — about **two thirds**; **the herbalist fevered or ill themselves** about a sixth (they are as run down as everyone
  in a forage village); the rest the herbalist's own errands (home, water, shelter).
- ⛔ **And the seat costs a hand**: in a village under ten the herbalist is a forager lost — starved 5 → 10, and fewer alive at the end
  with a herbalist than without (565 against 584) over five years.
- **Found and fixed on the way (D959):** (1) **the hut with no woods** — placed among his cleared homes, one made not a remedy in
  five years and nothing said why; **the card says so now** (*"No woods grow within reach of the hut, so it gathers no herbs."*,
  call 7's promise). (2) **The herbalist's own fever** — **a fevered herbalist doses themselves from their shelf** (tended from the
  first day, never dying of it). Both are in the table's herbalist columns. (3) Tried and **taken out again**: the herbalist keeping a
  remedy in hand through the winter, to skip the fetch — a carried remedy makes them *carrying* to thirty rules (the larder, every
  errand that wants empty arms), too wide a change for this piece.
- **Why the overlay was wrong:** it walked a herbalist who was **at the hut, free, the day a fever began**. The real one is
  gathering, helping as a laborer (call 8), walking home or ill — and fetches a remedy before setting off.

**⏸️ Joe's calls 13–15 (§6.9).**

### 6.7b 📏 Measured again after call 13(a) (D960) — ⚠️ the wait changes nothing; the walk between homes is the limit

The same 37 saves (five years) and 24 forage-only valleys (thirty), the herbalist hired by the village; **every arm split by the
fever-off arm's peak** (30 villages under 50, 7 of 50 or more — §6.7a split by the herbalist arm's, so its rows differ a little).
Arms marked *scratch* were prototypes in a copy of the code outside the repo, measured and not kept.

| | under 50 — dead of fever / cases / tended · alive (434 at the start) · starved | 50 or more — dead | valleys — dead · alive (96) |
|---|---|---|---|
| no herbalist | **12** / 147 / 0 · 538 · 5 | 9 | 206 · 115 |
| a herbalist as D959 built | 12 / 122 / 36 · 521 · 10 | 3 | 157 · 142 |
| ⭐ **+ waiting at the hut in winter (call 13(a), built)** | **14** / 122 / 39 · 508 · 10 | 5 | 156 · 133 |
| + *scratch:* a household visit (a remedy for each fevered under the roof, all tended at one sitting) | 16 / 127 / 47 · 506 · 10 | 4 | 151 · 134 |
| *scratch:* the gentler fever (danger from day 7, call 13(b)), no herbalist | 6 / 142 / 0 · 539 · 5 | 4 | 179 · 142 |
| *scratch:* day 7, with the herbalist and the wait | 6 / 133 / 42 · 518 · 13 | 4 | 122 · 160 |
| *scratch:* **a well housemate fetches a remedy from the hut** — its ceiling: tended once the round trip is walked, the fetcher's day not spent | **6** / 127 / 87 · 511 · 13 | **2** | **93** · 167 |

- ⛔ **In a village under 50 no herbalist built or tried saves anyone measurable** — 12, 14 and 16 are inside each other's noise
  (about twelve deaths in 150 village-winters). Fever there is already rare, and the herbalist's hand costs more lives, through
  food, than fever takes: **every herbalist arm ends with fewer alive than no herbalist** (506–521 against 538).
- **Traced** (`ZZ_TRACE=1`): on a tick someone lies fevered and untended, the herbalist is **already on the way** to someone (31%),
  **walking back to the hut for the next remedy** (17%), **not hired at all** (14% — the village kept the seat for food), or
  sheltering from the cold or going home. The wait took away only the first fetch. **The homes are 10 to 20 tiles from the hut
  even in a village of ten** — 2½ to 5 days' walk, a tile a quarter-day — and fever turns dangerous on its fifth.
- ⭐ **Only the housemate's fetch takes the limit away** — every fevered household has its own legs — and even its ceiling only
  halves the deaths in a small village; it is the one that works in a big village (9 → 2) and a forage valley (206 → 93).
- The wait stays built: it was his answer, it costs nothing measurable, and it is where a fetching housemate would find the
  herbalist with a remedy in reach.

**⏸️ Joe's call 16 (§6.9).**

### 6.7c 📏 Measured after call 16(a) (D961) — the fetch built: it helps a big village and a forage valley, not a small one

The same saves, valleys and split as §6.7b; the herbalist hired by the village; the fetch as §6.3 builds it.

| | under 50 — dead / cases / tended · alive (434) · starved | 50 or more — dead | valleys — dead · alive (96) |
|---|---|---|---|
| no herbalist | 12 / 147 / 0 · 538 · 5 | 9 | 206 · 115 |
| the herbalist and the winter wait (D960) | 14 / 122 / 39 · 508 · 10 | 5 | 156 · 133 |
| ⭐ **+ a remedy fetched from home (built)** | **13** / 121 / **50** · 515 · 11 | **4** | **131** · **151** |
| + *tried and taken out:* whoever is nearer goes | 14 / 119 / 52 · 517 · 11 | 11 | 132 · 137 |
| *(§6.7b's ceiling of the fetch, for scale)* | 6 / 127 / 87 · 511 · 13 | 2 | 93 · 167 |

- ⭐ **It answers a forage valley** (206 → 131 dead over thirty years, 115 → 151 alive) **and a big village** (9 → 4), and it
  tends more everywhere (39 → 50 of about 120 in the small villages).
- ⛔ **A small village is unchanged** — 12, 14, 13 are noise — and still ends with fewer alive than with no herbalist (515
  against 538): fever there kills about one person a village every twelve winters, and the herbalist's seat costs more through food.
- **Short of its ceiling** because the real fetch walks: a round trip of 5–10 days against a danger from day 5, a fetcher's
  own rest and warmth first, the shelf sometimes empty when they get there; and in 14% of the untended time the village had not
  hired a herbalist at all (call 15's food-first hiring).
- **Found and fixed on the way:** a remedy in arms at a door went into the larder — the herbalist's too, since D957 (D959's trap,
  now closed: the fever golden's move at D961 is that alone, by ablation); a fetch broken off by the household's emergency restock
  left its claim behind and blocked the patient for everyone.

**⏸️ Joe's call 17 (§6.9).**

### 6.8 Acceptance (piece 2's Definition of Done)

- Spec current; every step's tests written first and red-checked.
- Measured with the real code (§6.7a–c) — ⭐ **what holds** (Joe's call 17(a), D962; it read *"with one herbalist, nearly nobody
  dies in a village under 50"*, which nothing measured kept): **a forage village loses about a third fewer to fever with a
  herbalist and the fetch, a big village about half, and every village tends more; a small, well-fed village's few fever deaths
  are not measurably changed**, and the herbalist's hand costs it more than fever does (call 15).
- The four checks; the goldens moved only as §6.5 says, each proven.
- **Played by Joe**: a forage-only opening, the first illness and the hut in the bar, a herbalist gathering through a summer, the
  autumn warning in a village without one, a fever passing round a home, the herbalist on the road, someone up again — and, once,
  someone untended dying with an epitaph that says why.
- DESIGN §6 and §7, HANDOFF, the art lane's list.

### 6.9 Joe's calls — each with a recommendation — ✅ ANSWERED (D954, 2026-11-27)

**Joe:** *"a master can work out "the old remedies" <-- this should be written down in the library. The rest as recommended"* —
eleven as recommended; **call 9 his: the old remedies is written down** (§6.4).


1. **Who fever comes to.** (a) **Anyone, the weak far more** — every village meets it, and a plain diet makes it much worse; or
   (b) only the run down start it, so a well-fed village never sees one and the herbalist is a young village's building.
   **Recommended: (a)** — a herbalist has a reason in every village, and "old Mabel" can die of it in a village that eats well.
2. **How hard.** A run-down person 1 in 90 a winter day, the old and the under-fives 1 in 480, anyone else 1 in 2,400; passing
   under a roof 1 in 12 a day to the weak, 1 in 60 to the well; ten days in bed; from the fifth day an untended weak patient dies
   1 in 30 a day. **Untended, his villages lose someone about one winter in six; a forage-only village one in four; a well-fed
   one one in fifty. With a herbalist, nearly nobody.** **Recommended: these.**
3. **No death before the answer:** fever kills nobody until the village has known herbalism a full year. **Recommended: yes.**
4. **The autumn warning** (§6.1b): said each autumn only while a herbalist could not see the weak through it. **Recommended: yes,
   as worded.**
5. **The hut:** 2×2 (the art lane's), 20 logs and 5 stone, one herbalist, learned at the first illness (as you said at D935).
   **Recommended: yes.**
6. **Tending is a visit:** one remedy, a day at the bedside, then the next — the weak first. (Sitting with each until they got
   up left three times as many dead.) **Recommended: yes.**
7. **Herbs from the woods near the hut**, spring to autumn, 4 a gather; a hut with no woods near says so. The other way: grown in
   the hut's own garden, anywhere. **Recommended: the woods** (your D935 direction — the gatherer's sites).
8. **The herbalist's year:** tend, then make remedies, then gather, then a laborer between; no standing down in a famine.
   **Recommended: yes.**
9. **The knowledge that cannot be written:** *the old remedies* — a master's patients get up twice as fast again; carried by five
   years beside a master; lost with the last who knows it. **Recommended: yes.**
10. **Remedies:** 2 herbs each, one a tending, the hut keeping up to 10 (and 20 herbs), the player's limit to change.
    **Recommended: yes.**
11. **A big village:** a second hut, its own herbalist, the card saying which homes are more than three days' walk. Nothing else
    tells the player to build one. **Recommended: yes.**
12. **Fever on the card:** the pill says *Fever*, with the fevered face the art lane made for *Sick*. **Recommended: yes.**

**⏸️ Three more, from measuring the real code (D959, §6.7a) — the herbalist saves about a quarter, not nearly all:**

13. **Where the herbalist spends a winter.** Most of a fever's waiting is the herbalist walking to the hut for a remedy, then to the
    patient. (a) **In winter the herbalist waits at the hut, ready, instead of helping out as a laborer** (your call 8, for winter
    only) — the overlay's herbalist, which kept nearly everyone alive; or (b) the fever gentler — its danger from day 7, not day 5 —
    which saves more with or without a herbalist; or (c) leave it, the herbalist a partial answer. **Recommended: (a)**, measured again
    before you play. ✅ **Joe: *"Yes, (a)"* (D960, 2026-11-28) — built, §6.3; measured again, §6.7b.**
14. **A herbalist who catches it doses themselves** from the shelf (built, D959): otherwise in a run-down village there is nobody to
    tend anyone. **Recommended: keep.** ✅ **Joe: *"yes to 14 and 15"* (D962, 2026-11-28) — kept.**
15. **The hand it costs.** In a village under ten the herbalist is a forager lost (five more starved over five years in his small
    villages). The village already hires its herbalist only after food; the player can still pin one. **Recommended: accept** — it is
    the planning choice §0.1 wants (a second food first, or a herbalist), shown on the card and the Professions row.
    ✅ **Joe: *"yes to 14 and 15"* (D962) — accepted.**

**⏸️ One more, from measuring 13(a) (D960, §6.7b) — the wait changed nothing; the walk between homes is the limit:**

16. **Who carries the remedy.** One herbalist walking 2½–5 days between homes cannot reach a fever by its fifth day, waiting at the
    hut or not. (a) **A well grown-up in a fevered home walks to the hut for a remedy** — the household's errand, as they fetch food
    — and the herbalist still makes the remedies and visits the weak who have nobody; its ceiling halves the deaths in a small
    village and takes a forage valley from 206 to 93, a big village from 9 to 2. A real build: the errand, its words, the hut
    handing remedies out, measured again. (b) **Accept the herbalist as it is** — an answer for a big village and a run-down one,
    not a small one — and strike §6.8's *"with one herbalist, nearly nobody dies in a village under 50"*; the autumn warning then
    over-promises to a small village and wants rewording. (c) **The gentler fever** (13(b)) with either: half the deaths
    everywhere, no build. **Recommended: (a)** — the only one where the building visibly answers what it is built for, and it
    reads: *"Tom Fern walked to the herbalist's for a remedy for Ada."* Call 15 stands either way: in a village of ten the
    herbalist costs more, through food, than fever takes. ✅ **Joe: *"Yes, (a)"* (D961, 2026-11-28) — built, §6.3; measured, §6.7c.**

**⏸️ One more, from measuring 16(a) (D961, §6.7c):**

17. **What piece 2 promises.** §6.8 asks that *"with one herbalist, nearly nobody dies in a village under 50"*. No version measured
    meets it — fever is already rare there, and the herbalist's hand costs more than it saves. What holds: **a forage village
    loses a third fewer to fever, a big village about half, and every village tends more.** (a) **Reword §6.8 to what holds, and
    the autumn warning to match** — said to a village that is run down or big, not to every village with a weak elder — then your
    play. (b) Keep the promise and keep tuning (a gentler fever, call 13(b), is the one lever left that moves a small village:
    12 → 6). **Recommended: (a).** The herbalist becomes the building a growing or a hungry village wants, which is the planning
    choice call 15 already accepts. ✅ **Joe: *"Yes, (a)"* (D962, 2026-11-28) — §6.8 and §6.1b reworded; the warning's rule built.**

## 7. Piece 3 — the infirmary — 🔨 CLAIMED ON `slice/w6-infirmary` (D981), 📏 MEASURED AND 📝 SPECCED (D982), ✅ CALLS 1–8 JOE'S (D983), ✅ BUILT AND 📏 MEASURED (D984), ✅ CALLS 9–10 JOE'S (D985), ▶️ HIS PLAY

*(Read until D982: "A larger house of beds where the sick are carried and one healer tends several at once, and fever stops
passing round a home — quarantine practice, `tech-tree.md §9.7`'s CRISIS node, learned from the village's first outbreak (several
ill at once). Specced after piece 2 is played, because what it is for depends on how fever plays.")*

⚠️ **Piece 2 is merged and pushed (D967–D968) but Joe has not played the fever saves yet (D969).** So this section is written
against piece 2 **as built, measured**, not as played — and it follows his play if his play changes the picture. Every number
below was measured before it was typed (§7.0), except the price (§7.9 call 6), which is a choice and says so.

### 7.0 Measured — `tools/harness/ZzInfirmary.cs` (D982)

Piece 2's real code, on copies of **his 39 lived-in saves** (the newest of each folder, five winters on; 166 folders more were
refused as too old or were not lived in) — split by the untended arm's peak, 32 under 50 people and 7 of 50 or more — and the
**24 forage-only played valleys** (thirty years). Five arms:

- **untended** — fever, no herbalist;
- **a herbalist** — piece 2 as he would have it: a hut among the homes, its herbalist hired by the village as the game does;
- **+ kept apart** — the same, and fever never passes under a roof: the ceiling of *"fever stops passing round a home"*;
- **+ tended in one place** — kept apart, and every fevered person tended from their second day, one remedy each off the hut's
  shelf while it has one: the ceiling of *"the sick are carried to the beds and the healer is already there"*;
- ⭐ **+ beds among the homes** — kept apart, and tended **once they lie down** (their walk to the beds as long as their walk home
  today), off the shelf: the nearest a harness gets to an infirmary among the homes, before one is built.

| | under 50 (32 villages, 160 winters) — fever dead / cases / caught at home · alive at the end (480 at the start) · starved | 50 or more (7) — fever dead / cases | forage valleys (24, thirty years) — fever dead · alive (96) · starved |
|---|---|---|---|
| untended | 14 / 202 / **110** · 602 · 5 | 6 / 161 | 206 · 115 · 1 |
| a herbalist (piece 2) | **15** / 158 / **78** · 572 · 11 | **8** / 150 | **131** · 151 · 21 |
| + kept apart | 2 / 92 / 3 · 589 · 13 | 7 / 108 | 73 · 180 · 52 |
| + tended in one place | 0 / 92 / 3 · 590 · 13 | 1 / 98 | 4 · 225 · 93 |
| ⭐ **+ beds among the homes** | **0** / 89 / 4 · **589** · 13 | **1** / 94 | **13** · **218** · 87 |

*("Caught at home" counts a case that began on a day someone under the same roof already had it; the 3–4 left in the kept-apart
rows are the measure's own noise — someone who started a fever of their own the day a housemate did.)*

- ⭐ **About half of every village's fever is caught from someone under the same roof** — 110 of 202 cases in his small villages,
  555 of 1,187 in the valleys — **and with a herbalist, 11 of his small villages' 15 fever deaths were people who caught it at
  home.** The herbalist cannot touch that: by the time they come, the house has passed it round. **That is what an infirmary is
  for in a small village**, the one piece 2 could not reach (§6.7c): kept apart, its deaths go 15 → 2.
- ⭐ **A big village is the other way round.** Keeping them apart barely moves it (8 → 7) — its fevers start everywhere at once
  (up to 11 fevered together in his Hollowmere); what saves it is **the healer already being where the sick are** (8 → 1).
- **A forage valley wants both** (131 → 73 kept apart, → 13 with beds) — ⚠️ **and more of them then live to go hungry**: starved
  21 → 87 over thirty years, alive 151 → 218. Forage feeds only so many; that is the valley's food, not the infirmary (§0.1: a
  bigger village that must answer its food is the game working).
- **How many beds.** With the sick kept apart, the most fevered at once was **3** in a small village, **4** in a big one, **5**
  in a forage valley (with only the herbalist, up to 5, 11 and 7). **Six beds held every winter measured.**
- **The shelf runs short in a big village**: with one hut's shelf (10 remedies), the beds waited 137 patient-days in the seven
  big villages over five winters — still 79 of 94 tended. An infirmary that keeps its own shelf, as call 3 has it, doubles the
  supply in a village that keeps its hut too.
- **The outbreak, as the moment that teaches it** (call 2). With a herbalist, *three fevered at once* came **within five winters
  to 12 of his 32 small villages** (one in its first winter, the rest by the fifth), **to 6 of his 7 big ones** (within
  three winters), and **to 21 of the 24 forage valleys**, most in their first run-down winters (17 of the 21 in Years 3–5). Two at once came to
  19 of 32 small villages (too soon: it is any fever that passes once); four at once to 6 of 32.
- ⚠️ **What these ceilings assume**: every fevered person in reach of the beds, and a bed free. The real build will lose some to
  homes out of reach, a herbalist out on a visit when someone arrives, and full beds; it is measured again once built (§7.7
  step 6), as piece 2 was (§6.7a–c) — and piece 2's own lesson stands: **its overlay promised nearly everyone and the real code
  saved a quarter.** The beds arm walks the patient no further than home and lets nobody pass it on while walking.

**What an infirmary would fix:** fever passing round a home (a small village's deaths); the healer's walk between homes (a big
village's); both in a hungry one. **What it would not:** a home beyond its reach, which still waits for the herbalist or the fetch;
the walk to the beds, which the ten days still count; a herbalist's hand, which a small village pays in food (call 15); and a
forage village's hunger once more of it lives.

### 7.0b 📏 Measured with the real code (D984) — ⭐ alone, it answers a small village; ⚠️ it does not reach a big one

The same 39 saves (five winters) and 24 forage valleys (thirty years), the same split; every herbalist **hired by the village**, as
the game does; the infirmary raised among the homes (ZzFeverReal's placement, 3×2), stocked by its herbalist, warm by the stove.

| | under 50 — fever dead / caught at home · alive (480) · starved | 50 or more — fever dead | valleys — fever dead · alive (96) · starved | most in its beds |
|---|---|---|---|---|
| untended | 14 / 110 · 602 · 5 | 6 | 206 · 115 · 1 | – |
| a hut (piece 2) | 15 / 78 · 572 · 11 | 8 | 131 · 151 · 21 | – |
| a hut **and** an infirmary (two herbalists) | 10 / 63 · 551 · **25** | 6 | 55 · 140 · 114 | 4 / 4 / 5 |
| ⭐ **an infirmary alone** (one herbalist) | **4** / 50 · **597** · 13 | 9 | **58** · **177** · 72 | 4 / 2 / 5 |
| *(§7.0's ceiling: beds among the homes)* | *0 / 4 · 589 · 13* | *1* | *13 · 218 · 87* | |

- ⭐ **An infirmary alone answers a small village** — fever dead 15 → 4 against the hut, alive 597 against 572 (untended, 602): the
  first measured answer to a small village's fever, which no herbalist arm moved (§6.7a–c). Kept apart, its caught-at-home cases
  fall 78 → 50.
- ⚠️ **Both cost a hand**: a second herbalist in a village under 50 starves more (11 → 25) than it saves; **build it instead of the
  hut, not beside it** — the infirmary does all the hut does.
- ⚠️ **A big village is not measurably changed** (8 → 6 with both, 9 alone — noise): its homes lie mostly beyond three days' walk,
  so few come. Hollowmere: 33 fever cases in five winters, about five bed stays. Its card already counts the homes too far.
- **A forage valley**: 131 → 55–58 dead over thirty years; alone 177 alive against 151 — and more of them starve (21 → 72), the
  valley's food.
- **Six beds**: at most five in use in any village measured.
- **Short of the ceiling** because the real one stands in one place (homes beyond reach go home), is kept only once its herbalist
  is hired after the food floor, and takes the fevered only as they head to bed.

**⏸️ Joe's call 9 (§7.9).**

### 7.1 What it is

**A larger herbalist's house with six beds** (call 1, call 3). It does everything the herbalist's hut does — its own herbalist,
its own woods for herbs, its own shelf of remedies and herbs, the visits to homes — and in winter **the fevered come to its beds
instead of going home**: lying there they are **kept apart** (they pass the fever to nobody and catch nothing), and **the
herbalist tends each one as they lie down**, one remedy each, without the day at each bedside a home visit takes — *several at
once*. In winter its herbalist waits there, not at a hut (§6.3's wait, moved). **The same trade:** a herbalist works at a hut or
an infirmary, as the marketer at a market or a stall and the groundskeeper at any cemetery (`Workplace.RaisedAs`). So no new
trade, no new trade icon, and the herbalist's poses as they are.

### 7.2 Learned at the first outbreak (call 2)

The day **three people in the village lie fevered at once** — once, remembered (`SimWorld.FirstOutbreakTick`), as the cemetery is
at the first death and the hut at the first illness. Its moment: *"Three lie fevered in Fernhollow at once. Kept apart from their
families in a house of beds, the sick would not pass it round the homes — an infirmary can be built now, in place of the
herbalist's hut."* (its last words Joe's call 9(a), D985) Before then the bar's refusal: *"Fever has not yet come
to several at once — the infirmary is learned at the first outbreak."* Herbalism is always known by then (the first illness).
⚠️ This is the cemetery's *learned at the event* shape (`SimWorld.WhyNotYet`), not the CRISIS unlock route, which stays out of
Phase 6 with the other four (D789, `systems-complete.md §5.1`). `tech-tree.md §9.7`'s *Quarantine practice* is this building.

### 7.3 Who goes to its beds, and how (calls 4–5)

- **A fevered person whose home is within three days' walk** (the hut card's number: `fever_crisis_day` − 2 days) **of an
  infirmary with a free bed walks to it instead of home**; out of reach, or the beds full: home, as today, where the herbalist
  visits and a housemate may fetch a remedy (§6.3). **Every fevered person, not only the weak**: a well adult passes it to the
  weak under their roof 1 in 12 a day.
- **They walk**, as they walk home today — the ten days count the walk (D955). *(The other way: carried by a well grown-up of the
  household, an errand with two legs and a new picture, call 5.)*
- **Kept apart from the moment they set off**: a fevered person bound for, or lying in, an infirmary bed counts for nobody's roof.
- **A bed is a place, saved** (`Villager.BedAt`, the infirmary's id; 0 at home). Tended there as a remedy given (§6.3's
  `GiveARemedy`): up in half the days left (a quarter with *the old remedies*), never dying of it. With no remedy on its shelf they
  lie there untended — and may die, as at home: *"…in the infirmary. There were no remedies left on its shelf."*
- When the fever breaks they walk home. Piece 1's illness (any season, five days, never fatal) stays at home.

### 7.4 The building (call 6)

- **`infirmary`**, **3×2** (six beds in two rows, seen through the roof — the art lane's to confirm by eye), **six beds**
  (`infirmary_beds`), one herbalist (`infirmary_capacity` 1), the forager's ring for its herbs, the hut's shelf limits (remedy 10,
  herbs 20, the player's to raise). **30 logs and 12 stone** — the tavern's and the school's price, a choice, not a measurement.
- Placed like any building; several may stand, each its own herbalist and beds; a patient goes to the nearest with a free bed.
- ⭐ **Warm, like the school and the tavern** (added building it, D984 — a gap this spec left: the sick lie ten days there in
  winter, and a roof without a fire sends them out to the nearest one by the cold rule, D45): a fire while its herbalist is seated
  and its pile holds wood — the tavern's stove, topped up from the stores once the homes are covered (`KeepTheSchoolsWarm`). Cold,
  its card says so in the school's words: *"The stove is cold — the homes need the village's firewood first."* **Only a staffed
  infirmary takes patients** — unstaffed it has no fire and nobody to tend. *Joe's to reverse.*

### 7.5 How it shows (call 7)

- **The log:** *"Ada Fern has gone to the infirmary with her fever."* · *"Mabel Fern is tending Ada Fern at the infirmary."* ·
  the fever's breaking as today.
- **The patient's card:** *"Ada has a fever, four days in, in a bed at the infirmary. Mabel has tended them; they'll be up in three
  days."* · *"…on the way to the infirmary."*
- **The infirmary's card:** *"Four of six beds taken. Mabel keeps the beds."* — the hut's lines too (woods, the homes beyond
  reach), and its numbers: beds taken, remedies, herbs, homes too far.
- **The epitaph** names the place: *"Ada Fern died of fever at 3, in the infirmary. There were no remedies left on its shelf."* /
  *"…at home. The infirmary's beds were full."*
- **The map:** the sick lying in its beds through the roof (the art lane's), the herbalist tending indoors there (A320's trap:
  `TendingTheSick` and `SickInBed` asked for the **infirmary**, not the home).

### 7.6 Determinism, the hash, saves — and what it must not do

- **Hashed and saved** (sparse; an old save reads 0 — nobody in a bed, no outbreak yet; ⚠️ a save with three already fevered
  learns it on the next day's count): `Villager.BedAt`, `SimWorld.FirstOutbreakTick`. **Derived, never hashed** (D335): beds taken,
  who is in reach. The outbreak's count on the fever's day, after the draws, no draw of its own.
- **Goldens:** with no infirmary standing nothing behaves differently, but `FirstOutbreakTick` is hashed, so a golden with three
  fevered at once moves — each move proven by ablation (`infirmary_outbreak_at` 0: never learned, as before).
- ⛔ Never slows work (D207): a bed at the infirmary is a bed at home, elsewhere. ⛔ No hidden number: the card names the bed and who
  tended them. ⛔ Never strands a patient: a full or empty infirmary sends them home, where piece 2 is unchanged.

### 7.7 Build order — one step a commit, TDD, red-checked

1. ✅ **Built (D984).** **The outbreak**: `FirstOutbreakTick`, `infirmary_outbreak_at` (3), the moment, `WhyNotYet`; saved, hashed.
2. ✅ **Built (D984).** **The building**: `BuildingKind.Infirmary` (39), the herbalist's `AlsoWorksAt` (so a workplace of the
   herbalist's trade `RaisedAs` it), 3×2, its ring, shelf and price; the hut's year at it unchanged.
3. ✅ **Built (D984).** **The beds**: `Villager.BedAt` taken in `Decide` as a fevered person heads to bed (`TakeAnInfirmaryBed` —
   not with a load in arms: home first), `RestingPoint` the infirmary while it is set, so the walk, the bed and any visit go there;
   kept apart in the day's passing count; `TendTheBeds` first in the herbalist's day — every untended patient lying there, one
   remedy each, the weak first, a one-tick sitting; visits and fetches pass a patient in a bed by (`NeedsAVisit`); the bed given
   up when they get up, or when the fever breaks before they reach it; warm as the tavern. ⚠️ **No new walking state**: the walk
   there is `TravelingHome` to the infirmary, its words *walking to the infirmary with a fever* (and in bed *ill in bed at the infirmary*), read off `BedAt`).
4. ✅ **Built (D984).** **The words**: the log (*gone to …*, *tending … at …*), the patient's card (*in a bed at the infirmary* /
   *on the way to the infirmary*), the infirmary's card (*"Four of six beds taken."*, its cold stove), the epitaph (*in the
   infirmary*, *no remedies left on its shelf*, *the beds at … were full*).
5. **The view**: the row's roof and the beds (stand-ins until the art lane's), the bar's latch, the card; the probe.
6. ✅ **Measured with the real code (D984, §7.0b)**; ✅ a golden that reaches a bed (`InfirmaryTests.TheGoldenThatSeesABed`, red three ways); four goldens moved by the hashed outbreak alone (the shipped fifty years, `SkillTests`' fifty years, the Phase 5 pair), each proven by ablation.

### 7.8 Acceptance (piece 3's Definition of Done)

- Spec current; tests first and red-checked, the reds counted. The four checks; the goldens moved only as §7.6 says, each proven.
- Measured with the real code (step 6) and **what holds written down**, whatever it is.
- **Played by Joe**: an outbreak and its moment, the infirmary built, a fever walking to its beds, a patient tended there, a full
  infirmary sending someone home, the card's beds.
- DESIGN §6 and §7, HANDOFF, the art lane's list.

### 7.9 Joe's calls — each with a recommendation — ✅ ANSWERED (1–8 D983; 9–10 D985, 2026-11-29)

**Joe, typed in this session:** *"All as recommended"* — all eight as below. His play of piece 2's fever saves is still asked;
if it changes the picture, the spec follows it.

1. **What the infirmary is for.** Measured, about half of all fever is caught at home, and that is where a small village's deaths
   come from; a big village loses its people to the herbalist's walk. **Recommended: both — the sick kept apart from their
   families, and tended where the healer already is.** (Only keeping them apart would leave a big village where it is; only
   tending in one place would leave a small one where it is.)
2. **When it is learned.** **Recommended: the first time three people lie fevered at once** — within five winters in 12 of your
   32 small villages, 6 of your 7 big ones within three, and nearly every forage valley in its first run-down winter. The other
   ways: two at once (too soon — any fever that passes once), four (6 of 32), or the first death from fever (the outbreak as a
   real loss; rarer still).
3. **Who keeps it.** (a) **The herbalist — a bigger hut with beds**: it gathers, makes and visits as the hut does, so a village can
   build it instead of a second hut, or pull its hut down and keep one herbalist; with both standing, two herbalists and two
   shelves. (b) A new trade that only keeps the beds, the remedies carried over from the hut — always a second hand, a new trade
   icon, and a carrying errand. **Recommended: (a).**
4. **Who goes to its beds.** **Recommended: every fevered person whose home is within three days' walk of it, while a bed is
   free; everyone else home, as now** (the herbalist's visit and the fetch unchanged). The other way: only the weak, which leaves
   a well adult at home to pass it to the children.
5. **Do the sick walk, or are they carried?** **Recommended: they walk**, as they walk home today. Carried by a housemate is a new
   errand with two legs and a new picture, and the measured gain is the same.
6. **Its size and price.** **Recommended: six beds, 3×2, 30 logs and 12 stone, the hut's shelf (10 remedies, 20 herbs).** Six
   held every winter measured. The price is the tavern's and the school's — a choice, yours to move.
7. **How it shows.** **Recommended: as §7.5** — the log line when someone goes, the bed on their card, *"Four of six beds taken"* on
   the infirmary's card, and the epitaph naming where they died and why.
8. **The autumn warning.** It stays as piece 2 built it, unchanged — **recommended** — rather than adding *"an infirmary would keep
   it from passing round the homes"*: the outbreak's moment already says that, once, when it is true.

**⏸️ Two more, from building it (D984):**

9. **What the infirmary promises** (§7.0b). Measured with the real code: **alone, it takes a small village's fever deaths from 15
   to 4** — the first thing that has; a hut beside it costs a second herbalist and more starve than it saves; **a big village is
   not measurably changed**, its homes mostly beyond three days' walk. (a) **Accept that — the infirmary is a small or hungry
   village's building, built instead of the hut** — and say so: its card already counts the homes too far, and the outbreak's
   moment could add *"…an infirmary can be built now, in place of the herbalist's hut."* (b) **Measure a longer reach** (four or
   five days, the crisis day) for a big village before you play, knowing a longer walk to a bed is a longer walk with a fever.
   **Recommended: (a)**, the moment's words as given; a big village's answer is a second infirmary nearer its far homes, which
   it can build now. ✅ **Joe: *"Yes, both"* (D985) — (a): the moment ends *"…an infirmary can be built now, in place of the
   herbalist's hut."*; §7.0b is what it promises.**
10. **Its sentence on the build card** — new words beside your 32: *"The fevered lie here, kept from their families, and the
    herbalist tends them all at once."* **Recommended: as written.** And ⭐ **the stove** (§7.4) — added building it, on the
    school's and the tavern's rule, because a cold infirmary sends its sick out to a fire: **recommended: keep.** ✅ **Joe: *"Yes,
    both"* (D985) — the sentence as written, the stove kept.**

### 7.10 Revisited (D986) — the hut and the infirmary each worth having, and their two moments spaced — ✅ THREE CALLS JOE'S (D987), 🔨 BUILT

**Joe, after the build (2026-11-29):** *"what is the value of the herbalist hut vs the infirmary?"* — as built (call 3(a)), the
infirmary does all the hut does and more, so once learned the hut is only the cheaper, earlier one — and then: *"i think i want them
both to be valuable in their own ways"* and *"let's revisit the infirmary unlock trigger vs the herbalist hut unlock trigger to
ensure they are 1) showing up at the right time, and 2) sufficiently spaced apart in time"*. ✅ **His calls 11–13, *"All as
recommended"* (D987), and built (§7.10d).**

#### 7.10a The split proposed (D986): the hut is the herbs, the infirmary is the beds

- **The herbalist's hut — the herbs.** The only building that gathers herbs and makes remedies, so it stands by the woods. It
  keeps the visits to homes and the housemate's fetch (§6.3) — the reach to far homes an infirmary does not have (§7.0b).
- **The infirmary — the beds.** No gathering, no making, so it needs no woods: it stands among the homes, where a hut does badly
  (D959: one among his cleared homes made not a remedy in five years). It keeps the sick apart and tends them in its beds, as
  built. **Its remedies come from a hut**: its herbalist walks to the nearest hut and stocks its own shelf in autumn (and while
  any stand), the herbalist's *herbs home to the shelf* errand pointed at another building. Outside winter its herbalist helps out
  as a laborer between (the groundskeeper's shape) — so it costs a hand mainly in winter, where D984's *both* arm (two herbalists
  gathering all year) starved 25 against 11.
- With no hut to supply it, its card says so: *"No herbalist's hut keeps it in remedies."* The outbreak's moment drops D985's
  *"in place of the herbalist's hut"* for *"…an infirmary can be built now; the herbalist's hut will keep it in remedies."*
- ⚠️ **D984's numbers (§7.0b — a small village 15 → 4) are the bigger-hut design's.** The split is measured again with the real code
  before Joe plays, as piece 2 was.

#### 7.10b 📏 When each moment comes — `tools/harness/ZzUnlocks.cs` (D986)

Fresh games: **24 forage-only played openings** (everyone run down by Year 3 — the hungry case) and **24 well-fed ones** (a lodge,
a fishery and a farm raised free — nobody run down), thirty years each; a hut raised a season after the first illness, its
herbalist hired by the village. ⚠️ Unattended villages stay small (6–15 people, against his lived-in 26), so these say *when*, not
how a played village grows; his saves are §7.0's. Years from the founding (median, range); *gap* is the years after the hut's moment.

| moment | hungry — year · gap from the hut (under 2 years) | well-fed — reached in 30 years · year · gap |
|---|---|---|
| **the first illness — the hut's, as built** | **3.1** (0.8–8.0) · – | 21 of 24 · **9.0** (0.8–16.8) · – |
| three fevered at once — **the infirmary's, as built** | 4.0 · **1.0 (0.0–6.8), 11 of 21 under two** | 9 · 19.0 · 10.2 (0.0–19.0), 3 of 9 |
| ⭐ three at once, **not before two years after the first illness** | 5.9 · **2.9 (2.0–6.8), none under two** | 7 · 22.8 · 17.8 (4.2–19.0) |
| three at once, not before three years | 8.9 · 4.6 (3.0–18.9), none | 7 · 22.8 · 17.8 |
| the herbalists have tended five fevers (practice) | 6.0 · 3.0 (1.0–6.8), 3 of 21 | 11 · 23.0 · 15.0 (3.0–18.9) |
| the first death of fever (a real loss) | 6.9 · 3.9 (1.2–9.9), 5 of 21 | 7 · 17.9 · 7.1 (2.1–20.9) |
| tended five, or the first death | 5.8 · 2.8 (1.0–5.0), 7 of 21 | 14 · 22.4 · 10.5 |

- ⭐ **The hut's moment is at the right time**: a hungry village learns it in its first run-down winter (about Year 3), a well-fed
  one at its first fever (about Year 9) — and fever kills nobody for a year after it (call 3, the grace), so the hut is always up
  before the danger.
- ⛔ **The infirmary's, as built, is not spaced**: in a hungry village three are fevered at once in that same first run-down winter,
  or the next — 11 of 21 learn both within two years, 9 of them in one winter. The hut has no time to be the answer first.
- ⭐ **A floor fixes it without moving the moment**: the outbreak still teaches it, but only once the herbs have been known two years
  — a hungry village learns the infirmary about Year 6, never sooner than two years after the hut. A well-fed village rarely sees
  an outbreak at all (7 of 24 in thirty years), which is right: it rarely needs one.
- *Practice* (five tended) fits the split's story — the hut's own work teaches the beds — but 3 of 21 still came within two years,
  and a hut whose herbalist the village never hires never teaches it. *A death* is the tech tree's CRISIS reading, but 5 of 21 came
  within two years, and it waits for someone to die.

#### 7.10c Joe's calls — each with a recommendation — ✅ ANSWERED (D987, *"All as recommended"*)

11. **The split** (§7.10a): the hut gathers and makes; the infirmary only keeps the beds, stocked from a hut, its herbalist a laborer
    outside winter; it replaces call 3(a) (*a bigger hut*) and D985's *"in place of the herbalist's hut"*. **Recommended: yes**,
    measured again with the real code before you play.
12. **The hut's moment**: the first illness, as built — the first run-down winter of a hungry village, the first fever of a
    well-fed one, always a year before fever can kill. **Recommended: keep.**
13. **The infirmary's moment**: (a) **three fevered at once, but not before the herbs have been known two years** — a hungry village
    about Year 6, never within two years of the hut; the bar's refusal says both (*"…learned at an outbreak, once the herbs have
    been known two years."*); (b) the same at three years (a hungry village about Year 9); (c) the herbalists' practice — five
    fevers tended; (d) the first death of fever; (e) as built. **Recommended: (a).**

#### 7.10d ✅ Built (D987)

- **The floor:** `infirmary_after_herbs_years` (2) — `CountTheOutbreak` counts nothing until the herbs (`FirstIllnessTick`) have been
  known that long; the bar's refusal: *"The infirmary is learned at an outbreak — three fevered at once — once the herbs have been
  known two years."* The moment ends *"…an infirmary can be built now; the herbalist's hut will keep it in remedies."*
- **The infirmary gathers and makes nothing**: its row has no ring (`GatheringRadius` 0), its herbalist skips the batch, the
  gathering and the visits to homes. **It is stocked from a hut:** while its shelf holds fewer remedies than it has beds, its
  herbalist walks to the nearest hut with any to spare (`AHutToStock`), takes what `RemediesToStockFrom` allows — **up to a remedy
  a bed, never more than half the hut's shelf, rounded up** — and carries them home as herbs are carried (`StockingTheBeds`, then
  `CarryingHerbs`; *walking to the herbalist's hut for the infirmary's remedies*). Otherwise, outside winter, a laborer between;
  in winter, waiting at the infirmary, ready.
- **The hut keeps the visits and the fetch:** a housemate's fetch, and a remedy taken back, go to a hut's shelf, never an
  infirmary's (`NearestShelfWithARemedy`, `NearestHut`).
- **The card:** *"Mabel keeps the beds."*, no woods line; with no hut standing, *"No herbalist's hut keeps it in remedies."*
- ⚠️ The village-wide remedy limit (10) counts every shelf, the infirmary's too: with its six stocked, a hut makes up to four more
  — the player's limit to raise.

#### 7.10e 📏 The split measured with the real code (D987) — ⭐ each now does what the other cannot

`ZzInfirmary` (§7.0b's saves and valleys), every herbalist hired by the village; *both* is a hut and an infirmary, *alone* an
infirmary with no hut — beds, kept apart, and no remedies.

| | under 50 — fever dead · alive (480) · starved | 50 or more — fever dead | valleys — fever dead · alive (96) · starved |
|---|---|---|---|
| untended | 14 · 602 · 5 | 6 | 206 · 115 · 1 |
| a hut | 15 · 572 · 11 | 8 | 131 · 151 · 21 |
| ⭐ **a hut and an infirmary (the split)** | **9** · **593** · **5** | 11 | **61** · **157** · 78 |
| an infirmary alone (no remedies) | 9 · 600 · 4 | 8 | 168 · 130 · 0 |
| *(D984's bigger hut, alone, for scale)* | *4 · 597 · 13* | *9* | *58 · 177 · 72* |

- ⭐ **Each does what the other cannot.** In a hungry valley the hut alone saves a third (206 → 131) and an infirmary without a hut
  saves almost nothing (168 — kept apart, but nobody tended); **together, 61**. In a small village the hut alone saves nobody
  measurable; with an infirmary beside it, 15 → 9.
- ⭐ **The hand no longer costs a small village**: its infirmary's herbalist is a laborer outside winter, so with both standing the
  starved are the untended village's (5 against the hut's 11; D984's two gathering herbalists starved 25).
- ⚠️ **Less than D984's bigger hut saved in a small village** (9 against 4): that infirmary also gathered and made its own remedies
  and visited homes. The split trades that for a hut that matters. **A big village is still not measurably changed** (8 / 11 / 8 —
  noise), its homes beyond three days' walk.
- **The moments with the real floor** (`ZzUnlocks`, the code's own `FirstOutbreakTick`): a hungry village learns the infirmary at
  Year 5.9, never sooner than two years after the hut (gap 2.0–6.8); a well-fed one in 7 of 24 games. The real floor and §7.10b's
  measure of it agree in 46 of 48 games, and the other two by a few days.

### 7.11 The founders' remedy chest and fever from outside (D989) — 📏 MEASURED, 📝 SPECCED, ✅ CALLS 14–19 JOE'S AND HEALTH HIDDEN UNTIL THE FIRST FEVER (D990), 🔨 BUILT

**Joe (2026-11-29, in the coordinator's session):** *"with the intro of health/fevers/flu/herbalist, it feels a little too difficult
and complex at the beginning. what are some novel and innovative ways to delay the introduction of the health aspect until the
village is a bit more stable?"* — and, of the ideas put to him: *"okay spec and measure founders remedies plus fever from outside"*.
Two ideas, together:

- **Fever comes from outside.** No fever in a young, isolated village; it arrives with the first strangers — *"The nomads brought a
  fever with them."*
- **The founders bring a healer and a chest of remedies.** One founder knows herbs (an ordinary laborer — no new job to manage); the
  founders' cart carries a small chest of remedies, shown as the cart's other goods are (*"10 remedies"*). She gathers and makes
  nothing: when someone has a fever she takes a remedy from the cart and sits with them, as a herbalist's visit does, and a
  housemate may fetch one from the cart as from a hut. **The herbalist's hut is learned when the chest runs low**, not at the first
  illness — *"The founders' remedies are nearly gone. Someone will have to gather herbs to make more."* — and when it stands she is
  its first herbalist, already part-skilled. ⚠️ Not *the old remedies* (the master herbalist's technique, §6.4): **the founders'
  remedy chest**, **a founder who knows herbs**.

#### 7.11a 📏 Measured — `tools/harness/ZzOutside.cs` (D989)

Fresh games — **24 hungry** (forage only) and **24 well-fed** (a lodge, a fishery and a farm raised free) — thirty years each; before
the gate the world runs with fever off, at the gate the shipped fever is let in (a harness trick, never the game's way). With a chest,
a founder who knows herbs sits with one fevered villager a day once the walk from the cart is walked, the weak first, a remedy each;
when two are left the hut is learned and raised a season later, its herbalist hired by the village. ⚠️ Unattended villages stay small
(6–24 people); these say *when* and *how big*, not how a played village grows. ⚠️ In the well-fed set the founder first picked froze
in the unattended opening's first winter (a harness loss, not the design): the healer is whoever is alive when fever comes.

**The gate — when fever first comes (years from the founding, median; people then):**

| gate | hungry — opened · year · people · first case | well-fed — opened · year · first case |
|---|---|---|
| as built (from the founding) | 24 of 24 · 0 · 4 · **3.8** | 24 · 0 · **9.0** |
| ⭐ **the first nomads** | 21 of 24 · **9.0** · 10 · **9.8** | 21 · **12.0** · **15.9** |
| ten people | 21 · 9.0 · 10 · 9.8 — *the same games: the nomads are what bring a village to ten* | 21 · 13.0 · 16.4 |
| fifteen people | 14 · 24.5 · 15 · 25.4 | 20 · 19.5 · 23.8 |
| twenty people | never | 14 · 26.1 · 27.9 |

- ⭐ **The first nomads keep a young village fever-free for its first nine years** (hungry) or twelve (well-fed) — against the
  first case at Year 3.8 today. Ten people is the same moment in these games; fifteen comes to only 14 of 24 hungry villages, in
  their mid-twenties; twenty never. **First trade can't be measured unattended** (it waits on the town hall) and comes later still.
- **His saves**: of his 39 lived-in villages, the 12 of 8 people or fewer have never seen nomads (fever-free under the gate); every
  village of ten or more has had a band (1–5 of them).
- ⚠️ **Deferred, not prevented, and the first winter is bigger.** Without a chest, a hungry village's fever dead over thirty years are
  the same (206 as built, 204 gated): fever arrives when everyone is run down and the village is ten, not four — **about 4.4 cases
  in its first fever winter against 3.0 today.** That is the risk; the chest is the cushion.

**The chest — gated at the first nomads (hungry; the well-fed rarely use it):**

| | lasts after fever comes (median) | the hut's moment — year · after the first case | fever dead in the first three fever winters | in thirty years |
|---|---|---|---|---|
| no chest (gated) | – | (the first illness: 9.8) | 31 | 204 |
| 6 remedies | 0.9 years | 10.0 · 0.1 | 14 | 111 |
| 8 | 1.9 | 10.9 · 1.1 | 17 | 127 |
| ⭐ **10** | **2.8** | **11.0 · 1.9** | **8** | **117** |
| 12 | 2.9 | 11.9 · 2.1 | 4 | 111 |

- ⭐ **Ten remedies last two to three winters** after fever comes (1.8–3.9 years), and cut the first three winters' fever dead from 31
  to 8 — the bigger first winter cushioned. Twelve adds little time (the founder's one visit a day is the limit, not the chest).
- **Thirty years' fever dead fall by a third** (204 → 117): the founder tends from the first case, and the hut is learned when it is
  wanted rather than at a run-down illness five years before it.
- **A well-fed village rarely empties it**: ten remedies last fourteen years there, and the hut came in only 13 of 21 games in thirty
  — a well-fed village with no fever to speak of never needs it.
- **The hut's moment moves from Year 3.1 to about Year 11** in a hungry village — the plainest change of all to the opening.
- **The infirmary's** (three fevered at once, two years after…): counted from the hut's moment, a hungry village learns it about Year
  14 (never within two years of the hut); counted from the first fever, about Year 12–13.

#### 7.11b The rules proposed

- **The gate (call 14):** fever may start nowhere until the first band of nomads settles — or, with nomads switched off, the village
  has held ten people. Its first case after says why: *"The nomads brought a fever with them."* (or *"Fever has come to Fernhollow
  with the winter — strangers' traffic brought it."*). The autumn warning waits for it too.
- **The founder who knows herbs (call 16):** one founding adult, chosen at the founding (the oldest woman, say), with **herbalism at
  half a master's** — a skill row, so it shows on her card and grows; she is a laborer like anyone. Her one rule: in winter, with a
  fever untended and a remedy in the cart, she sits with them (the herbalist's visit — weak first, a day at the bedside). Housemates
  may fetch from the cart as from a hut. Her card: *"Mabel knows the herbs the founders brought."*
- **The chest (call 15):** **10 remedies** in the founders' cart, shown with its food and tools; never refilled; once the hut stands, the
  chest's last remedies go to its shelf.
- **The hut's moment (call 16):** the chest down to **two** — or the founder who knows herbs dead with no hut standing *(or the chest gone, D1384)*; its moment: *"The
  founders' remedies are nearly gone. Someone will have to gather herbs to make more."* When the hut stands, the village hires her
  first if she is alive.
- **Piece 1's illness (call 17):** the diet still reads (*Plain diet*, *Run down*, the village's two warnings) — but nobody takes to bed
  until fever has come; the warning's words say what run down means now: *"…when fever comes, the run down catch it first."*
- **The infirmary's floor (call 18):** two years from the hut's moment, not from herbs first known (which is the founding now).
- **Saves:** an old save whose village has seen nomads, or has fever on its record, is past the gate; one that has not starts gated.
  A save from before the chest gets no chest and keeps the first illness as the hut's moment if the hut is not yet learned.

#### 7.11c Joe's calls — each with a recommendation — ✅ ANSWERED (D990)

**Joe, typed in this session:** *"all as recommended and we should hide the health badge until the first fever"* — and, asked what
to hide: **every health sign** (the card's pill, the strip's run-down count, the village's two diet warnings) until the first fever;
the diet still counts underneath.

14. **When fever first comes.** (a) **The first nomads — or ten people with nomads switched off** — Year 9 in a hungry village, 12 in a
    well-fed one, against Year 4 and 9 today; (b) fifteen people (a hungry village often never gets there); (c) the first trade (after
    the town hall — later still). **Recommended: (a).**
15. **The chest's size.** (a) **10 remedies** — two to three winters, the first three winters' fever dead 31 → 8; (b) 8 (about two);
    (c) 12 (barely longer — one founder visits one a day). **Recommended: (a).**
16. **The hut's moment and the founder.** **Recommended:** the chest down to two (or the founder dead with no hut) — about Year 11 in a
    hungry village — she knows herbalism at half a master's, sits with the sick from the chest, and is the hut's first herbalist.
17. **Piece 1's illness.** (a) **Nobody takes to bed until fever has come** — the diet's pill and warnings stay, their words say what run
    down will mean; (b) as now: the run down fall ill from about Year 3 (never fatal). **Recommended: (a)** — it is the early
    complexity you named.
18. **The infirmary's floor.** **Recommended: two years from the hut's moment** — the hut first, always.
19. **The words.** *"The nomads brought a fever with them."* · *"The founders' remedies are nearly gone. Someone will have to gather herbs
    to make more."* · *"Mabel knows the herbs the founders brought."* **Recommended: as written**, yours to change.

*Not picked, and the measurements make it matter a little:* a hungry village sees *Plain diet* at Year 1 and *Run down* at Year 3, and
under (14) and (17) nothing comes of either until Year 9. Hiding the health pill and warnings until the first fever would remove that
gap; reworded warnings (17) may be enough. ✅ **Taken (D990): every health sign hidden until the first fever.**

#### 7.11d ✅ Built (D990)

- **The gate** (`fever_arrives_people` 10 *(now 15, D993)*; 0 — as built): `SimWorld.FeverMayCome` — no new fever until the first band of nomads
  (`BandsEverKnocked`), or, nomads off, `MostEverAlive` ten; `FirstFeverTick` latched at the first case (only where the gate is on, so
  a world without it hashes as before); the autumn warning waits for it; the first case says *"…with the winter. The nomads brought a
  fever with them."*
- **Health hidden until the first fever** (`SimWorld.HealthShown`): the card's health pill, the strip's run-down count and the
  village's two diet warnings; nobody falls ill (piece 1) before it either (call 17). The plain seasons still count.
- **The chest and the founder** (`founders_remedies` 10, `founders_remedies_low` 2; 0 — none): a cold start's cart carries the
  remedies; the founder who came with no trade (the last founder otherwise) knows herbs — a journeyman herbalist, three quarters of a
  master as every journeyman founder is (D187: past the speed step — *"half a master's"* in §7.11b read as the project's journeyman);
  `SimWorld.FoundersHealerId`, saved and hashed. While no hut stands she sits with the fevered from the chest — the herbalist's visit,
  the weak first (`TryTendFromTheChest`, the fetch's place in the tick) — doses her own fever from it, and a housemate may fetch from
  the cart as from a hut. The grace before fever may kill counts from the founding (`HerbsKnownSince`).
- **The hut's moment** — once, whichever comes first (`LearnTheHerbs`; `FirstIllnessTick` is its tick):
  - **the chest low** (`CheckTheFoundersChest`, a day's end): down to two once fever has come — *"The founders' remedies are nearly gone.
    Someone will have to gather herbs to make more — a herbalist's hut can be built now."*
  - ⭐ **the chest gone** (`TheChestMayBeGone`, D1384, Joe's *"Yes, do that"*), **fever or no fever, that moment:** the last remedy taken —
    *"The founders' remedies are all used. Someone will have to gather herbs to make more — a herbalist's hut can be built now."*; or the
    founder who knows herbs dead or gone from the valley — *"Nobody is left who knows the herbs the founders brought.
    Someone will have to learn them — a herbalist's hut can be built now."* Asked only where one of these happens, never on a clock. It
    waited for the first fever until D1384. *(The cart pulled down was a third way for one commit, D1384; since D1385 the chest is not
    lost with it — §7.11e.)*
  - **An older save whose chest is gone learns it as it loads**, and is told: *"The founders' remedies went with their cart. …"* (or the
    line that fits). One that knows the hut keeps the day it learned it.
  - With the last of the village gone it is learned and said without stopping the game.

  Until then the bar says *"The founders' chest will do for now — ten remedies — the herbs are learned when it runs low."* The first hut
  takes what is left of the chest, and her, if she is free. The infirmary's floor counts from the hut's moment (call 18) — so where the hut
  comes sooner, its two years begin sooner.
- **The cart's card** says, once health is shown, *"Mabel knows the herbs the founders brought — six remedies left in the chest."*
- ⭐ **The chest is never the cart's cargo** (D1256, Joe's Willowdale Year 6: *"it says there are 9 items in it so i cant demolish,
  but the cart doesn't show any items in it. and its been like this for a few years"*). A store's cargo (`StoreBuilding.Cargo`) is
  what it holds of the goods its kind keeps; no store keeps remedies, so the chest held his cart *being emptied* for years, its
  demolition refused, and its card hid the row. Now: an emptying ends — the store closed — when its cargo is out; the clearing
  errand's armful takes cargo only (it had carried the chest out with the firewood: D1161's heap on the ground was this); a store a
  save left emptying with no cargo is closed on load; the cart's refusal counts its cargo, and a cart holding only the chest comes
  down, the chest going home with the founder who knows herbs (§7.11e, D1385). The cart's card lists
  every good a store holds, even one its kind cannot keep (no take toggle on that row), and once the cart is closed or emptying says
  *"The founders' chest stays in it — 9 remedies, which only a herbalist's hut keeps. Pull the cart down and Mabel keeps it until one
  stands."* — before the first fever too: what is in the cart, not a health sign. ✅ **Overruled (D1385):** the chest was lost with the
  cart; Joe: *"yes, save it"* — §7.11e.
- ⭐ **Empty on a store with nothing to carry out answers** (D1258, Joe: *"Willowdale cart, clicking "empty" doesnt have any effect.
  open/closed buttons work. empty doesnt."*). D1256 closed his cart, and an Empty on a closed store with no cargo was swallowed — no
  change, no word. `SetStocking` now closes it (as an emptied store is, D413) and returns the reason as the verdict's warning, which
  the card's Empty and the Removal tab's Empty tool both say in the village log: *"Nothing in the cart goes to a store: what is left
  is the founders' chest — 9 remedies, which only a herbalist's hut keeps. Pull the cart down and Mabel keeps it until one stands."*; an empty
  store, *"… is already empty — there is nothing to carry out. It stays closed until you open it."* The tool had said *"… is back in
  use"* of a store it had just closed. ⏸️ Joe's to overrule: a sentence in the log (passed over: the Empty button disabled with the
  reason in its tooltip — a tooltip is not seen until hovered, and the map tool has no button to disable).
- **An old save**: no founder who knows herbs (piece 2's rules); a fever on record counts as its first fever.
- **⚠️ The defaults in code are 0** and the shipped data sets 10 and 10, so the derived test fixture is as it was (D955's rule — it keeps
  fever off for the same reason).

#### 7.11e ✅ The chest kept when the cart is pulled down (D1385)

Joe, asked whether the medicine should be saved: *"yes, save it - where can it be temp stored?"* — **at the home of the founder who knows
herbs.**

- **What it is.** Two numbers of the world's, in no store and no larder: `FoundersChestKept`, the remedies, and `FoundersChestHousehold`,
  whose they are once that founder is dead (0 while they live: it is wherever their household is). Saved and hashed only while something is
  kept. So nobody eats it, hauls it or counts it in a total, and nothing that empties or removes a home can take it.
- **The cart pulled down** (`TheChestLeavesTheCart`): one line in the log. *"The cart was pulled down, and Mabel Fern took the founders'
  chest home — 9 remedies."* With no home yet: *"… and Mabel Fern keeps the founders' chest by them until they have a home — 9 remedies."*
  With that founder dead, the household that takes it is named. The hut is **not** learned by it.
- **Used as from the cart.** The founder fetches a remedy from the home (`TheChestAt`), doses their own fever from it, and a housemate of
  the sick may fetch from it. With no home the founder has it on them and takes one where they stand; a housemate fetches from where that
  household sleeps.
- **Who has it** (`SettleTheChest`, asked at a death, a departure, a move and a re-founding, never on a clock): the founder who knows herbs,
  wherever they live; after them the household they left it in, while anyone of it lives; then another founder's; then any household. The last
  of a household to move takes it along. An empty valley leaves it for the people who find it. Each change of hands is a line in the log.
- **The home gone.** Pulled down, burnt or rebuilt, the chest is with the family: at the home that took them in, or by them, or at the new one.
- **The first herbalist's hut** takes all of it to its shelf, as from a standing cart.
- **The hut is learned** when the chest runs low once fever has come, when the last remedy is used, or when that founder dies or leaves
  (§7.11d). The autumn warning follows the hut, as before (§6.1b).
- **The cards.** The house it is in: *"The founders' chest is kept here — 9 remedies, and Mabel knows the herbs."* (or *"…, until a herbalist's
  hut stands."*). With no home, the household's card and the founder's own: *"Keeps the founders' chest by them — 9 remedies."* Said before
  the first fever too, as the cart's is (D1256).
- **A village that lost its chest before this** does not get it back. It has the hut on load (D1384).

#### 7.11d′ ⭐ The gate at fifteen people (D993) — Joe's later answer

Joe, typed in the coordinator's session: *"When fever first arrives: 15 people to give some separation from the 10-people milestone"*
(the wooden bridge, which the first nomads usually bring), *"How many remedies the founders' cart brings: 15"* — and, put back to him
with the measurement (`ZzOutside`: fifteen remedies last 2.9 winters against ten's 2.8, one founder visiting one a day, and in a
well-fed village the chest never runs low so the hut never comes that way in thirty years), typed in this session: ***"15 people, 10
remedies"***. **Built:** `fever_arrives_people` 15, and the gate is the people alone — the first nomads no longer open it
(`FeverMayCome`: the first fever, or `MostEverAlive` at fifteen). Measured unattended (§7.11a's harness): a hungry village reaches
fifteen in 14 of 24 games (about Year 25) and a well-fed one in 20 of 24 (about Year 20); **of his own 39 played saves 18 hold fifteen
or more**, so a played village meets it sooner. A village that never grows to fifteen never meets fever — the cosy reading, his call.
**Measured with the real code (D993, `ZzFounders`):** a hungry village meets fever at Year 24.8 (17 of 24 games in thirty years), its
hut at 26.4, its infirmary at 27.9 (10 of 24); fever dead in thirty years 29 against as built's 134. A well-fed one at 22.4 (18 of 24). Two
guards of other systems that fever's arrival flipped (the copse's thinning, the four buildings' valleys) now pose fever off, D955's rule.

#### 7.11e 📏 Measured with the real code (D990) — `tools/harness/ZzFounders.cs`

The same 48 fresh games, thirty years; a hut raised a season after the hut's moment, its herbalist hired by the village; *as built* is
`founders_remedies` 0 and `fever_arrives_people` 0.

| | first fever | the hut's moment | the infirmary's | people at the first fever | fever dead, first three fever winters · thirty years |
|---|---|---|---|---|---|
| hungry, as built | 3.8 | 3.1 | 5.9 | 6 | 14 · 134 |
| ⭐ **hungry, built** | **9.8** | **11.0** | **13.9** | 10 | **16 · 127** |
| well-fed, as built | 9.0 | 9.0 | 22.8 (7 of 24) | 6 | 1 · 7 |
| well-fed, built | 15.9 | 15.9 | 19.9 (13) | 11 | 0 · 3 |

- ⭐ **Health arrives six to eight years later at no cost in lives**: a hungry village meets fever at Year 10 rather than 4, its hut at
  11 rather than 3, its infirmary at 14 rather than 6 — and the bigger first winter the gate alone made (D989) is cushioned to as
  built's (16 dead in the first three fever winters against 14; 127 in thirty years against 134).
- ⚠️ In the well-fed set the unattended opening loses a founder in its first winter, sometimes her — then the hut is learned at the
  first fever (her death's path), as it should be.


## 8. Determinism, the hash, saves, goldens

- **Hashed:** `Villager.PlainSeasons`, the season's eaten-by-group counts, the sick state and its days, the illness draw's RNG
  use. Saved the same, sparse (an old save reads 0 everywhere: everyone *Well*, nobody sick).
- **Derived, never hashed** (D335): the village's run-down count, the panel's pill counts.
- **The draw** uses the world's seeded RNG at a fixed point in the tick order (after needs, before mortality), villagers in id
  order — no wall-clock, no float.
- **Goldens will move.** Piece 1 alone: every golden whose village eats one food for 12+ seasons gains illnesses (the founders'
  forage years); the hash moves in every golden because the new counts are hashed. Each move proven by ablation, as
  D522 and D928 did.

## 9. Build order — piece 1, one step a commit, TDD, red-checked

1. `food_group` on the goods rows; refused at load without one. *(no golden moves)*
2. The season's plate by group, and `PlainSeasons` at the season's turn; saved and hashed. *(goldens move: the hash)*
3. ✅ The card's pill and sentence, the village's two warnings, the panel count. *(view; sim sentences tested)* (D939, D941)
4. Falling ill: the draw, *sick in bed*, the job held, the log line; the save. *(goldens move)*
5. *(Only if call 7 goes the other way:)* the plate a share of every group first, meal and fetch together. *(goldens move)*
6. ✅ Measured on his saves and the harness (§4.5, D941).
7. ✅ The view: the card's sixth pill (*Well / Plain diet / Run down / Sick*), the strip's *"· N run down"* beside *unhoused*, in
   bed drawn indoors at home (the stand-in). ⏸️ Played by Joe.

## 10. Joe's calls — each with a recommendation — ✅ ANSWERED (D935, 2026-11-27)

**Joe:** *"poultry is its own group … i agree on the ten W6 calls as long as we include the meal rule at some point"*, then
*"yes, merge it"* (call 10 a). So: all ten as recommended, **call 2 his — five groups, poultry its own**; call 7 bread first
stays, with §5.7 kept for later.


1. **Split W6 into three pieces, each played and merged before the next:** (1) the diet — people wear down on one food and fall
   ill now and then, never fatally; (2) fever, herbs and the herbalist, together, because fever can kill; (3) the infirmary.
   **Recommended: yes.**
2. **Four kinds of food:** grain (wheat, barley and bread together), fish, meat, and forage (fruit, nuts, herbs). Two kinds of
   grain don't count as variety. **Recommended: yes, as D357 had it.**
3. **What "only one food" means:** a season where one kind is 90 % or more of what someone ate. His mixed villages never come
   near it; his one-food villages are at 97–100 %. **Recommended: 90 %.**
4. **How long before it bites:** told after a year on one food, and run down — falling ill now and then — after **(a) two
   years, (b) three, or (c) five.** At three, a village with a fishery or lodge by Year 3 never sees it; about half of his
   openings would have, for a few years. **Recommended: (b) three.**
5. **How quickly they get better:** a season eating two or more kinds takes two seasons off the count, so a village that
   answers it sees people well again within about a year. **Recommended: yes.**
6. **What "run down" does in piece 1:** about once a year a run-down person takes to their bed for five days, then gets up,
   still run down. Nobody dies of it until piece 2 brings fever and the herbalist together. **Recommended: yes.**
7. **Bread first stays:** a household eats its bread alone while it lasts (his D522 call). I expected that to wear baking
   villages down; on his saves it barely happens (11 bread-only seasons against 226 fish-only). **Recommended: leave it** —
   change it only if you see bread-only households in play.
8. **Where it shows:** a sixth pill on the person's card (*Well / Plain diet / Run down / Sick*), a count on the village panel,
   and the village told twice — once at a year, once when the first person goes run down. **Recommended: yes.**
9. **Piece 2's direction (numbers later):** fever comes in winter, passes under a roof, kills only the run-down, the old and the
   very young who nobody tends; the herbalist's hut is learned at the first illness; herbs from the gatherer's sites, a remedy
   made at the hut, the herbalist walking to the sick. **Recommended: yes, as the direction to measure.**
10. **The save fix (§4.1):** every save he made before W5 is refused on `main` today. The fix is on this slice. **(a) merge it to
    `main` now, on its own, so his saves open again — recommended;** or (b) let it ride with piece 1.

## 11. For the art lane (D774) — to HANDOFF's 🅿️ ART section, asked and not drawn

Piece 1: **a person in bed** (sick in bed — at home, seen through the roof the way *indoors* is drawn, or a figure lying by the
door), the card's health pill's four words. Piece 2: **the herbalist's hut** (its icon and building), **herbs** and **remedy**
(goods icons — ✍️ mocked ahead by the art lane, A324–A325, `herbalist-art.md` on `art`, found by the names *herbalist's hut*, *herbs*, *remedy*, *herbalist*), the herbalist *gathering herbs* and *tending* (kneeling at a bedside). Piece 3 (§7, D982): **the infirmary** — the row *infirmary*, its icon and owed version found by name (`textures/ui/icons/buildings/infirmary`, `infirmary-owed`), ⭐ 3×2 (call 6), its roof with **up to six beds seen through it**, the fevered **lying in its beds** (`SickInBed` with `Villager.BedAt` set — drawn indoors at the infirmary, not at home), the herbalist **tending there** (`TendingTheSick`, `TendingWhom` a patient in its beds, indoors at the infirmary), and the fevered **walking to it** (⚠️ no state of its own, D984: `TravelingHome` with `BedAt` set, toward `RestingPoint`; `SimWorld.InfirmaryBedOf(v)` is the test); ✅ the stand-in built (D984): the hut's roof and garden at 3×2, the sick face over the infirmary not the home, the icon on `ArtAwaited`; no new trade (the herbalist's icon and poses) and no new goods. Stand-ins
until then: the existing house roof, a lying figure from the dead-under-a-cloth pose without the cloth, the gatherer's motion.

## 12. Acceptance (piece 1's Definition of Done)

- Spec current; every step's tests written first and red-checked (the reds counted, a zero written down).
- The four checks (CLAUDE.md), the goldens moved only as §8 says and each proven.
- Measured: on his saves and the harness, the one-food villages warned before anyone goes run down; survival unmoved.
- Played by Joe: a forage-only opening, the card's *Plain diet* at a year, the warning, a fishery built, people recovering.
- DESIGN §6 and §7, HANDOFF's trap, the art lane's list.

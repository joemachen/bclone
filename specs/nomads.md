# Spec: Nomads — bands that knock, and a dead valley re-founded

**Decision:** D251 (2026-08-28, the town hall *triggers nomads* — **amended by call 1 below: the hall widens them**),
D313 (2026-09-06, the empty-village banner does not stop the game *because nomads may come back*), D353 (Phase 6 names
them), D465/D558 (2026-10-03/11, surnames by hash; the one-surname village *left for the nomads*), D554–D556 (building
condition — the hard prerequisite, built), D563 (2026-10-11, Joe's four calls), D564 (this spec and its measurement).
**✅ §4.3b BUILT (D1101, 2026-12-07) on `slice/play-notes-1206`, not merged** — Joe's *"walk to the center and wave … until the player acknowledges"*: his three calls as recommended (*"i agree on all of your other recommendations"*, read back, *"correct read"*); `nomads_walk_in`, on in the data. As built: §4.3c. *(Read "⏸️ Open (D1094) … nothing of it built" until D1101.)*
**Status:** ✅ **built — all three commits on `slice/nomads` (D565 the band, D566 the longhouse, D567 re-founding),
sim and view. ✅ **All six of Joe's notes built and played; MERGED AND PUSHED (D584, 2026-10-16).** 🔨 **§4.3a's moment
moved to the slow-down (D732, 2026-11-12) — BUILT, MERGED INTO `main` AT JOE'S WORD (D733).** *(The
history below kept as it happened; "unmerged" in it was true until D584.)* ▶️ Played by Joe (D568, §3a): six notes are the next work — ⛔ the longhouse comes out,
nomads not travellers, a Nomads switch, a walk-in with a marker, "the pile" in the village's words, the paths' gridding
reviewed. The branch stays unmerged until they are built and played. ✅ Note 2 built (D569): every string says
*nomads*, and the knock, the card and the bar button name the camp in the village's words — `SimWorld.WhereTheBandCamps`,
*by the cart* while it stands, else *at the founding site*; `TheKnockSaysWhereTheBandCamps` (1 mutant, 1 red); no golden
moved. ✅ Note 3 built (D570): the Nomads switch — `SimWorld.NomadsEnabled`, the village's own (hashed when off, saved,
read by the knock and by re-founding), a tick under *How the village runs* and a `nomads` row on the new-game screen
(`nomads_enabled`); 7 guards, 9 mutants, 15 reds, no zeros; no golden moved. ⛔ Note 5 built (D571): the longhouse is
REMOVED — `Longhouse.cs`, `SimWorld.Longhouses.cs`, `Household.LodgedIn`, `LarderOf`, the row, `longhouse_capacity`, the
view's shelf / card / draw, `LonghouseTests` all gone; `BuildingKind.Longhouse = 14` a retired id; **save format 7**; a
standing *N unhoused* on the villagers bar, amber when the paint is full; 7 guards, 8 mutants, 42 reds, one zero closed
(§9); no golden moved. ⛔ **D572, after Joe played D569–D571: THE SWITCH IS THE PERMISSION.** The waiting band is
gone — no card, no huddle, no bar button, no *Let them settle* / *Send them on* (they sat in a fold he never opened and
the band moved on unanswered), no `nomads_wait_seasons`, no `band` key, 0x6F retired. A band that knocks while the tick
is on **settles that tick**; the tick lives on the villagers bar (a third line, with *N unhoused*), not in Settings; the
new-game row stays as the starting value. **The six fifty-year goldens moved** (a family settles in Year 8–12 of every
golden run), proven the knock's alone: with the floor at 0 every one reads its pre-D565 value. §9 has the mutants.**
✅ **Note 4 built (D573): the nomads walk in from the valley's edge, view only** (§4.3a) — the map notices the
arrivals by `ArrivedAtTick`, works out once the edge tile the one cost field reaches most cheaply from the camp and
the sim's own route from it, and walks them in over 8 s of real time, filing, a chevron bobbing over each head; the
arrival moment is held until the last is in and the village kept at 1× (Joe's three calls); paused, they stand still; a
load never replays it; re-founders walk in too. Three probe lines (`walk-in:`, `arrival:`, `arrived:`); 12 mutants, 11 reds, one zero
written down (§9). No sim change, no golden moved. ⛔ **D574: Joe played it and the nomads never walked in** — an
off-by-one in `ArrivalsSince`'s window (`(since, now]` where the sim stamps `now − 1`; the probe's live door posed a stamp
the sim never writes). ✅ **Fixed in D575** (§4.3a): the window is `[since, now)`, `ArrivedAtTick` 0 refused by name (the
turned window would have caught the founders on a new game's first step), the live door re-stamped as the sim stamps;
4 mutants, 5 reds (§9). ✅ **Joe saw them walk in (2026-10-13).** His one note — the bridge's stop and the nomads' popped
up together — is D576: when a band teaches the bridge, the nomads' moment says it and the bridge raises none (§4.4);
his next — *"too verbose … break it into 2 paragraphs"* — is D577, two short marked paragraphs (§4.4). **Then note 1 — the paths' gridding, a spec with options for Joe.**
Bands knock and settle; a settled family builds in the paint like everybody, and when the paint is full
the village says so and keeps saying so; a dead valley is re-founded automatically a hashed
few years on by four paired founders of a second generation. `NomadTests` (28) and
`RefoundTests` (13) green and red-checked (§9); save format **7**; the probe's `nomads:` line ✅ (the tick reads and
drives the village), `bars:` ✅ with the unhoused count posed. Measured first (§8); §8.6's on-the-build measurement is the guards' (the harness's posed arrivals stand). Joe's four calls answered (§3);
the rest is mine, stated so he can overrule. Measured first (§8) on 100 shipped valleys and Joe's 27 saves: a knock at
Year 10 meets eight people in two housed families (every share rule sends a couple; Joe's villages are one surname from
Year 50); a band of two or four is housed the same year wherever the player has painted, and its cost is food, never a
roof; a re-founding's first winter turns on whether a house stands.
⭐ **Joe's walk of 2026-12-14 (D1223): a greeting at the camp settles the band at once, paused or not — built on `slice/phase-6-gate`, unmerged (§11).**

---

## 1. Why this exists

Joe's sketch (DESIGN.md §5, 2026-08-23): *"They come every X years (random with a floor) with Y nomads looking for homes.
User can allow or deny. No harm no foul if denied. If they are allowed, they are immediately unhoused villagers and will
freeze without houses of their own."* Communal housing: *"they do not partner or have children while in it … the communal
house needs its own food and firewood larder."* And the best idea in it: *"If a village completely dies out, and the
player doesn't quit and just waits a few years, a nomad group can come in and revive the village"* — a special foursome
inheriting what stands, *"with the library decayed and some buildings crumbled."*

Three things have been waiting on it:
- **The lull** (Joe, 2026-09-15): *"should the first nomads arrive around year 10? that could be a way to introduce a new
  mechanic and give needed growth at a time when it may start to lull."* The milestone map carries the row at ~10.
- **The one-surname village** (D558). Two founding names and nothing ever brings a third; Joe's Year-88 village was all
  Wright, and every one of his saves past Year 50 is down to one name (§8.2). His call: *wait for nomads*.
- **The dead valley** (D143, D313). An unattended village is *supposed* to die out, and the banner deliberately does not
  stop the game so that *"nomads have something to come back to"*. Until now nothing came.

**Pillars:** §1.4 stories from people (a family with a name walks in and asks), §1.5 generational time (a second
founding), §0.1 cozy-and-challenging in one control (saying yes costs food and fuel now and buys hands; saying no costs
nothing), §0.1 recoverable by design (the valley's death becomes an event in a longer story), §1.1 legibility (a band is
people on the map with a card, never a counter).

---

## 2. What already exists to copy

| Need | Already here | Where |
|---|---|---|
| a system that fires on a village-wide moment, after the deaths, touching no RNG | `CivicSystem` — "nomads land here next" | `Systems/CivicSystem.cs:13–18` |
| a stop the player reads, and a passing banner | `SimWorld.RaiseMoment(title, body, stops, category)`; `Moment` is **verb-free by design** | `Core/SimWorld.cs:91`, `World/Moment.cs:23–27` |
| a player action that changes the sim | public methods on `SimWorld` — `Mark`, `SetStocking`, `Demolish`; no input queue, saves are snapshots (D507) | `Core/SimWorld.cs:8849` |
| making a villager and a household | `FoundVillage` (founders), `HouseholdSystem.TryBirth` / `Pair` (ids are max+1, never reused) | `Core/SimWorld.cs:11514`, `Systems/HouseholdSystem.cs:381, 529, 796` |
| names that cost no draw | `NameHash` (salts 1–6: prefix, suffix, surname, birthday, child day, meal phase); `NameFor`, `FoundingSurnameFor` skip living names | `World/NameHash.cs`, `Core/SimWorld.cs:11792, 11840` |
| a roofless family housed by the sim | `HouseTheRoofless` — an empty standing house first (**the family keeps its id and surname**), else a site in the paint, else `NeedsMoreResidentialLand` | `Systems/HouseholdSystem.cs:139–222` |
| no children without a roof | `IsReadyForAChild` (D71) | `Systems/HouseholdSystem.cs:607` |
| where a roofless villager sleeps, and how cold it is there | `HomePoint` → the cart / the founding site; `ShelterAt` → `Outdoors`; `HearthSystem.ChillTheUnsheltered` | `Core/SimWorld.cs:13369, 12879`, `Systems/HearthSystem.cs:140` |
| a dwelling with a larder, a hearth, stamps and *closed* | `Household` — a home is the household itself, not a building object | `World/Household.cs:104–128, 1237` |
| a building learned by a village fact | `WhyNotYet(kind)` — one switch read by the bar and by `Mark` | `Core/SimWorld.cs:3725` |
| the most people ever held (the bridge's unlock) | `MostEverAlive` — ⚠️ assumes arrival = founding or birth | `Core/SimWorld.Bridges.cs:523–558` |
| ~~a 3×1 building nothing else needs~~ | ~~`BuildingKind.Longhouse = 14`, a warehouse that lies along the ground~~ — retired D571; the geometry guards type their own row | `World/Construction.cs`, `BuildFixtures.WithTheOldLonghouseStore` |
| a flag hashed sparsely and saved | `SaidTheFoundersAreGone`, `IronToolsEverForged`, `Household.HomeClosed` (D555's commit is the template) | `Determinism/StateHash.cs:568–771`, `SaveLoadTests.Fields` |
| a per-stage seed that moves no other draw | `MapGenerator.StageSeed` = `SplitMix64.Fold(seed, stage)` | `World/MapGenerator.cs:50–64` |
| what stands and what state it is in | `ConditionOf(…)` per kind; `TendWhatStands` on the season turn — ⚠️ skipped while nobody is alive | `Core/SimWorld.Condition.cs`, `Systems/ClockSystem.cs:57` |

⛔ **Not the shape to copy: a Moment with buttons in it.** `Moment` carries no verbs on purpose — *a modal with a decision
in it is a modal that must be understood before it can be dismissed* — and D313 says a modal is exactly what a dead
valley must not have. The decision lives on a card (§4.3), where every other decision in this game lives.

---

## 3. Joe's calls — ANSWERED (asked and answered 2026-10-11, D563)

Every answer below is the decision. Kept in the asked form so the alternatives stay on record.

1. **What brings the first nomads?** D251 made the town hall their trigger, but the hall arrives at Year 30–60 and Joe
   asked for a first knock around Year 10. **Answered: their own clock, and the hall widens it** — the first band knocks
   in a spring around Year 10, then every few years; the town hall does not gate them, but once it stands the village is
   *known* and bands come larger and a little more often. Alternatives: the hall only, as D251 says (the lull and the
   surnames unanswered for decades); the hall irrelevant.
2. **How big is a band, and who is in it?** **Answered: one or two families, scaled to the village** — a share of the
   village, 2–8 people, each family a **new surname**, adults with a child or two, tiers mixed like the founding, a few
   days' food, no tools; the numbers measured before typed (§8). Alternatives: a fixed four; a third to a half.
3. **The communal house — when can the player build it?** **Answered: learned at the first knock, accepted or not — and
   it is the existing longhouse, repurposed.** Joe: *"just repurpose the long house that's already in game. there's no
   other need for it."* Alternatives: in the menu from Year 1; skip it this slice.
4. **Re-founding a dead valley — how does the foursome arrive?** **Answered: automatically, a few years on** — no
   question asked, nobody is left to speak for the village. Alternatives: they knock like any band; not this slice.

### 3a. Joe's play notes (D568, 2026-10-12) — the next session's work; nothing below is built

1. **The paths grid in the village** — reviewed (4-connected routing, D414's keep-to-the-route rule, grid-aligned
   obstacles; `HANDOFF.md`'s banner has the review); a design call to spec, not a nomads item, but found here.
2. ✅ **Built (D569).** **"The pile"** was the founders' stockpile, and the band never camped at it — `BandCamp` is the
   cart while it stands, else the founding site's centre. `SimWorld.WhereTheBandCamps` says which in the village's words
   (*by the cart* / *at the founding site*), and the moment, the move-on line, the card's status and the bar button's
   tooltip read it. **Nomads, not travellers** — every string, comment and probe line (Joe's own quote in the D569 doc is
   the one *travellers* left in the code).
3. ✅ **Built (D570), reshaped (D572).** ~~**Accept / reject** stands (§4.3).~~ Joe, after playing it: *"I didn't see an
   option to give the nomads permission to stay … if nomads are 'on', that is the permission isn't it? instead of
   settings, there should be a toggle in the UI in the top info bar that already houses population info."* The card's
   two buttons sat in its collapsed *Settings ▾* fold; he never saw them, and the band moved on. **So the switch is the
   permission:** on, a band settles the tick it knocks; off, nobody comes. **The Nomads switch** (Foundation's
   *Immigration — enabled*): `SimWorld.NomadsEnabled`, the village's own — read by the knock **and by re-founding** (Joe:
   *yes, one switch*), hashed only when off, saved — **a tick on the villagers bar's third line** (*nomads may come to the
   valley*, beside *N unhoused*; the Settings tick is gone), and its
   starting position a **row on the new-game screen** (`nomads`: *Come to the valley* / *Never come*, setting
   `nomads_enabled`), remembered with the valley and carried in the share code. ⛔ Not a `settings.json` toggle: a
   setting is never sim state (`settings-persistence.md §3`), and this one decides whether a band knocks. §4.1a.
4. ✅ **Built (D573), view only.** **The nomads walk in from off-screen with a marker over their heads** — from the
   valley's edge to the camp (§4.3a). Joe's calls in plan mode: **the arrival moment is held until the last of them is
   in** (it used to show the frame they knocked, which would have covered the walk); **a fixed ~8 seconds of real time**
   whatever the distance; **a small chevron, bobbing**, not the meal bowl's shape, so eating and arriving never look
   alike. The sim-side `Arriving` state was the alternative and is not built: the sim is byte for byte what it was.
5. ✅ **Built (D571).** ⛔ **The longhouse is removed** — call 3 reversed after play: *"unhoused immigrants should build new
   houses in the already painted areas like normal citizens (if there is space) and if not, the game should indicate to
   the user that there are unhoused people and not enough room to build homes."* §4.4 already did the first half; the
   second is the **standing unhoused count** on the villagers bar's households line — *N unhoused*, amber with the
   sentence *"N people have no roof and the painted land is full — paint more housing"* while `NeedsMoreResidentialLand`
   is latched and anybody is roofless. A real unbuild (Joe: the row **deleted**, not a warehouse again): the class, the
   list, lodging, the one-larder seam, the hearth's second fire, the pairing gates, the six standing-things arms, the
   condition walk, the hash blocks (0x67 / 0x68 retired by comment), the save keys (**format 7**), the shipped row and
   `longhouse_capacity`, the view's shelf, button, draw, card and `cards:` pose, `LonghouseTests`. `BuildingKind.Longhouse
   = 14` stays as a **retired id** (`BuildingKinds.IsRetired`): never renumbered, never reissued, exempt from the
   missing-id check, its catalogue slot null (`BuildingsCatalog.Has`); a modder may still type a row with it, which is
   then whatever its columns say — the geometry guards do (`BuildFixtures.WithTheOldLonghouseStore` now *adds* the old
   3×1 store). `house_capacity` on any row but the house is refused at load, since nothing is left to raise it as.
   §4.5 below is kept, struck, as the record of what was built and why.
6. All of it written down for a fresh session; the branch unmerged until the six are built and played.

**Settled without asking, stated so he can overrule:** the knock is checked on the spring turn only; ~~a band waits through
spring and summer and leaves at the autumn turn if unanswered; the band is not villagers until it settles (a huddle at the
pile, a card with two buttons, a bar button while it waits)~~ — **gone, D572: a band settles the tick it knocks**; the
moment stays verb-free; nomads bring no techniques;
a save format bump (no migrations, D507). ~~The longhouse was the one dwelling placed by a button (D42's exception)~~ — gone, D571.

---

## 4. The rule

### 4.1 The clock — a hash, never a draw

A **knock** is checked once, on the tick the clock turns to Spring, Day 1, and only with somebody alive (an empty valley
is §4.6's business). The year of the next knock is a function of the seed and how many bands have knocked:

```
firstKnockYear   = nomads_first_year_floor   + Fold(seed, 0, KnockSalt) % (nomads_first_year_spread + 1)      → 8–12
nextKnockYear(n) = lastKnockYear + between     + Fold(seed, n, KnockSalt) % (nomads_years_between_spread + 1)
                   between = TownHall standing ? nomads_hall_years_between_floor : nomads_years_between_floor   → 4–8 / 6–10
```

A floor of `0` means *never* (the Phase 0 fixture's village of one). The hash is `SplitMix64.Fold` as `NameHash` and
`MapGenerator.StageSeed` use it — **no `Rng` draw anywhere in this feature**, so a village's main stream is byte for byte
the stream it had, and a knock cannot reshuffle a birth. ⚠️ Random with a floor is Joe's phrase; the "random" is the
seed's, which is what makes *"this valley's nomads come in Year 11"* a fact a share code reproduces.

State: **`BandsEverKnocked`** (an int, hashed sparsely when non-zero, saved) and **`BandKnockedAtTick`** (0 = no band
waiting; hashed sparsely, saved). The band's composition is **derived** from (seed, `BandsEverKnocked`, the population at
the knock) and re-derived wherever it is read — it is never stored twice (CLAUDE.md: a derived index is never hashed).
The population at the knock is stored with it (`BandMetAPopulationOf`, saved and hashed with the tick) so the derivation
has what it needs after a load.

> ⭐ **As built (D565): the band is STORED, not re-derived, and the reason is the names.** Its people's names are picked
> against the roster *at the knock* (`NameFor`'s rule, keyed a million past any villager id) and a birth during the wait
> would change a re-derivation, so the card and the settling could disagree about who was standing there. `SimWorld.Band`
> is a `NomadBand` — the knock tick, the population met, its families and people — hashed as sim state (ages, lifespans,
> rhythms, the trade; **never the names**, D465's rule) and saved. `NextKnockYear` is stored only once a band has come
> and gone; **the first knock's year is derived** (`FirstKnockYear()`), so a village nobody has knocked on hashes byte for
> byte as it did — `AVillageHashesAsBeforeUntilItsFirstKnock` guards it, and the `Rng` state is asserted equal across the
> knock.

#### 4.1a The switch (D570; Joe, D568: *"enable/disable the nomad feature altogether"*)

**`SimWorld.NomadsEnabled`** gates the knock (`KnockIfItIsTime`) and the re-founding (`RefoundIfTheValleyHasWaited`) —
one switch, Joe's call — **and is the permission (D572): on, a band that knocks settles that tick.** **Off:** no band
knocks, and an empty valley is never found again. **Back on with a knock year already past,** the band comes on the
next year's turn (the due year is compared with `<`): the door was shut, they were on the road. It is **the village's**,
in the share-out switch's shape (`settings-persistence.md §3`): hashed only when off (tag `0x6A`), saved as
`nomads_enabled`, started from the config key `nomads_enabled` (true) — which the new-game screen's **`nomads` row**
sets (*Come to the valley* / *Never come*), so the choice is remembered with the valley (`new_game.nomads` in the
settings file, as every row is) and travels in the share code. In play **the tick on the villagers bar's third line**
(*nomads may come to the valley*, beside *N unhoused*) is the village's own, like *share the work out*; `Refresh` keeps
it reading the world, so a load shows the save's. ⛔ Not in Settings (Joe: *"not buried in settings"*), not a sixth
cell and not on the households line — both ran the bar under the right column at the probe's widest pose; a line costs
height, never width. ⛔ No `Rng` draw; on is the default and mixes nothing.

```
people   = clamp(populationAtTheKnock / nomads_share_divisor, nomads_band_min, nomads_band_max)   (+ a family if the hall stands)
families = people ≤ 4 ? 1 : 2
```

The candidate numbers are **a quarter, 2–8** (§8.1 says why a fifth is the minimum everywhere a knock lands). Each
family: two adults aged 18–40 (hashed), the rest children aged 2–11; **one journeyman in the band** (a hashed pick from
`FoundingSkills()`, three-quarters of mastery as the founding does), everybody else novice, nobody a master (mastery is
twenty years on *this* village's work, D174); lifespan `LifespanYears ± variance` and the personal rhythm **by hash**
(new `NameHash` salts), a meal phase as a birth gets; `Founder = false`; **`ArrivedAtTick` = now**. First names from
`NameFor`; **a new surname per family** from the surname pool, skipping every living household's and the other family's. *(Since D1318
a name nobody in the valley has ever carried, while there is one: `family-sigils.md §4.4`.)*
They carry `nomads_food_each` food (20 — a few days), which goes into the family's larder on settling; no tools, no logs.

### 4.3 The knock, and the arrival (D572 — formerly *the knock, and the decision*)

On the knock, with the switch on, **the band settles that tick** (§4.4) and the village **stops** (`RaiseMoment`,
waits, `Discovery`): *"Nomads have settled by the cart — the Hales and the Dunns — 7 souls, 4 grown and 3 children,
carrying a few days' food — have come up the valley and settled. They have no roof yet: a house is marked in the painted
land where there is room, or they sleep in the open by the cart until there is. The village holds 812 food, 101 a head.
Spring, Year 11."* The moment carries no verbs (§2) because there is nothing to decide: the tick on the villagers bar
is the permission, given or withheld before anybody knocked. Nothing waits, nothing is stored — the band is a value
derived inside `Knock()` and gone into the roster by the end of it; `NextKnockYear` is set the same tick. The unattended
paths — the harness, the goldens, a headless run — now **settle every band**, which is what moved the six goldens (§5).

> ⛔ **What this replaced, and why (D572).** D565 stored a waiting band (`SimWorld.Band`, hashed under 0x6F, saved as
> `band`), drew it as a huddle, gave it a card with *Let them settle* / *Send them on* in the card's fold, a bar button
> *Nomads (N)*, and an autumn deadline (`nomads_wait_seasons`). Joe played it and never saw the buttons — the fold was
> closed — so the Tanners waited two seasons and moved on, and no house was ever marked: *"houses aren't being
> constructed for the nomads … I didn't see an option to give the nomads permission to stay … if nomads are 'on', that
> is the permission isn't it?"* **A decision inside a fold is a decision nobody sees; and once the answer is a standing
> switch, a waiting state is dead state.** All of it came out: the class members, the card kind and its controls, the
> huddle and its probe, the bar button, the Settings tick, the config key, the save key, the hash block (retired, never
> reused), five waiting-band guards and the save pose. The as-built record of D565/D569 is kept below, struck.
>
> ~~⭐ **As built (D565; the words D569).**~~ The moment: *"Nomads by the cart — the Hales, 2 souls, 2 grown and 0 children,
> carrying a few days' food — have come up the valley asking for a place to settle. They will camp by the cart until the
> leaves turn. The village holds 812 food, 101 a head. Click them to decide."* The huddle: a ring of dun dots inside the
> camp's tile (`VillageMap.HuddleOffsets`, children smaller), clicked before anything under it, ringed while its card is up.
> The card (`CardKind.Band`): title *Nomads — the Hales*, a status sentence that says where they would sleep tonight (and,
> from autumn, *this winter would kill them there*), souls / food carried / food a head here, the people by name, age,
> grown or child and trade, a caption naming the turn they leave at, and in its fold the row **Nomads: Let them settle ·
> Send them on**. The band gone, the card closes like a demolished store's. The bar's **Nomads (N)** button shows while
> a band waits, its tooltip naming the camp. Probe lines `nomads:` (the card posed from plain facts, its status naming the
> posed camp, both buttons wired) and `huddle:` (2–8 stand in a ring inside the tile, nobody on anybody else).
>
> ⭐ **The camp's words (D569).** *"The pile"* was never where they stood: `BandCamp` is the cart's tile while the cart
> stands, else the founding site's centre, and in real play the stockpile is wherever the player put it. The sim says
> which in its own words — `SimWorld.WhereTheBandCamps`, *by the cart* / *at the founding site*, derived from the same
> rule and never stored — and every sentence about the band reads it: the knock's title and body, the move-on line, the
> card's status (posed from a `where` the probe supplies) and the bar button's tooltip, refreshed because the cart can
> fall while a band waits.

#### 4.3a The walk-in — view only (D573; Joe's note 4)

In the sim the band is villagers at the camp from the knock tick; **the view walks them in.** `VillageMap.WalkIn.cs`:
each refresh the shell asks the map to `WatchForArrivals` **before** it shows any moment (the map's own draw runs
after the panel would be up); the map looks, once a tick, for anybody alive whose `ArrivedAtTick` is a tick
*computed* between two looks, **`[last look, now)`** (D575) — the sim stamps a band with the tick its systems ran at and
the view first sees them one tick later (`SimLoop.StepOnce`: systems at `T`, then `Tick++`); ⛔ D573 shipped
`(last look, now]`, which no real band ever matched, and Joe saw the moment with nobody walking (D574). `ArrivedAtTick`
0 — *nobody arrived*, founders and the born-here — is refused by name, because a new game is watched from tick 0 and
`[0, 1)` would otherwise walk the founders in from the edge — so a skip that steps a year in one frame still catches the knock inside it — and, at the
arrival, works out **once**: the edge tile the one cost field reaches most cheaply from the camp
(`EdgeNearest` — named `EdgeNearestTheCamp` until D809, when the leavers' walk out began to use it too — every passable perimeter tile asked `TravelCost.Cost(edge, camp)`, ties to the first in a
fixed sweep; never a second travel system) and the sim's own route from it (`TravelCost.RouteFrom`), smoothed by a
three-tile mean (`SmoothedPath`) so the four-connected staircase reads as a line — ⭐ a smoothed point never leaves
its own tile (the two neighbours pull it at most a third of a tile on each axis), so nobody is ever drawn on the water
the route went round. Then for **`WalkInSeconds` 8 of real time** (the meal mark's clock, D531 — the same at every
speed) each arrival is drawn along the route by arc length, the lowest id leading and each next setting off
**0.35 s** later so the band files in, a **chevron** in the huddle's dun bobbing above each head and fading over the
last half second; over the last 15 % of the walk the point bends to wherever the arrival actually stands (the
ordinary glide), so the handover never snaps. `DrawnCentre` asks the walk-in first, so a click on a walker lands on
the dot. **The arrival moment waits** (Joe) *(⛔ superseded by D732, below — the moment now shows at the slow-down and the walk waits for it)*: `Main.ShowAnyMoment` skips every waiting moment while the map says a walk
is underway (passing banners drain as ever), the shell drops the village to **1×** the frame a walk begins
(`SlowDownForAnAlert`, the alert's own hold) and refuses to hand the speed back while anybody is on the road (since
D578 the speed comes back at all only when the player ticked *go back to my speed after an alert*); the
moment shows the frame the last is in and takes the hold over. **Paused, they stand still** — the walk clock is the
map's and the shell tells it the village is paused; a skip that crosses a knock pauses on the moment as today, so
the band waits at the edge until the player unpauses, walks in, and the moment follows. **A load never replays it**:
a new world is watched from its own tick. Re-founders (§4.6) walk in by the same rule; the founders (`ArrivedAtTick`
0) never do. An island valley — no edge tile reaches the camp — shows them at the camp as before. Nothing is hashed,
saved or read by the sim; the view reads the sim's cost field and writes nothing. ⛔ Not built, said so: the camera
does not move to show the edge (Joe did not ask; the moment is held so there is time to look), and the sim-side
`Arriving` state (§3a's alternative). Probe lines: `walk-in:`, `arrival:`, `arrived:` (§9).

**⭐ D732 — the moment shows at the slow-down, and the walk waits for it** (Joe, 2026-11-11, on the art lane: *"the
pop-up should trigger as soon as the game speed change happens, not when they reach the village. as a player its weird
that the game slows down and i ahve no idea why until they show up in on screen."*; his pick, 2026-11-12: *"Pop-up at the
slow-down"*). **It reverses the hold above, his own D573 call**, and keeps what that call was for: the band is never
walked in behind a panel.
- `ShowAnyMoment` no longer skips waiting moments during a walk. The arrival moment is raised in the same step that
  stamps the band, so it shows **the frame the walk begins**, the frame the village drops to 1×.
- The shell sets **`VillageMap.WalkInHeld`** each refresh, *after* the moment: true while the village is paused or a
  moment is open (`Main.TheWalkInStandsStill`). The walk clock stands while it is, so **the band waits at the valley's
  edge while the moment is open**, and on *Go on* they walk in at 1×, people the player now knows about. The 1× hold
  stays until the last is in, as before.
- **Any waiting moment holds a walk the same way**, not only the arrival's: one rule, a band never walks behind a panel.
- ⚠️ **Its own flag, not `Paused`.** The river's clock reads `Paused` (A46), and behind a moment the village runs at 1×,
  not paused (Joe, 2026-08-30), so the river keeps running under one.
- View only: no sim change, no golden.
- **Probe:** `arrival:` rewritten (the moment up the frame the walk begins, a whole walk of frames with it open moves
  nobody, Go on lets them walk and keeps 1× until they are in, then the speed comes back); `arrived:` learns the live
  door (a real `Refresh` shows a posed arrival moment and holds the walk; the `Refresh` after Go on lets it go).
- **Red-check (D326):** 7 mutants, 6 red: the old hold put back (`arrival:` and `arrived:`); the walk clock ignoring the hold (`arrival:`); `Refresh` never setting it (`arrived:`); only a pause holding (both); the hold set before the moment shows (`arrived:`); Go on letting the speed up mid-walk (`arrival:`). ⚠️ **The zero, kept:** the river held under a moment too (`Paused` set from the same flag). No probe line looks at the river while a moment is open.

#### 4.3b ✅ Joe's note of 2026-12-06 — a walk at their own pace, and a wave until he greets them (D1094; his calls D1101, built §4.3c)

> *"the nomads seem to speed up/run to the village center once they get close to it - review that. i want them to walk to the
> center and wave at the camera or something until the player acknowledges their arrival."*

**Why they hurry — read off the code (`VillageMap.WalkIn.cs`), not guessed.** The sim does not walk a band in at all: at the knock
it puts every one of them **at the camp** (§4.3), and from the next tick they live there — they take jobs, eat, walk to work. The
walk Joe watches is the view's (§4.3a) drawn over the top: the sim's route from the cheapest edge, squeezed into
**`WalkInSeconds` = 8 seconds of real time whatever its length** (a 60-tile route at 1× is about ten times a villager's walk), and
over its **last 15 % (`WalkInBlendShare`) the dot bends from the route to wherever the sim has them now** — which, by the time the
moment is read and *Go on* pressed (the village runs at 1× behind a moment, not paused — D732), can be across the village at a
job. That last bend is the sprint he saw. Nothing in the sim is fast; the picture is a timed slide over a walk that never happened.

**What he asks for, as a design.** A view-only walk cannot do it: to walk at their own pace and then stand and wave until greeted,
the band has to *be* on the road and *be* waiting, in the sim, while the village goes on round them. So:

1. **The knock as today** — the families are made, a house is marked in the paint at once (§4.4), the moment is told.
2. **They walk in** — each from the valley's edge (`EdgeNearest`, the one cost field, §4.3a) along the sim's own route, at the
   ordinary pace, a real walk the clock pays for. Nobody takes a job on the road; they eat from what they carried.
3. **They wait at the camp, waving** — a villager state the view can read (below), until the player greets them; then they settle
   into the village's life exactly as today (jobs, the roofless rule, the marked house).
4. **The view** draws the walk as it draws every walk (no timed slide, no bend), the chevron over each head as now, and — while
   they wait — the wave.

**⏸️ His three calls, each with a recommendation:**
- **N1 — How he greets them.** ⭐ **(A) Either: click one of them on the map, or press *Welcome them* on the arrival line** (a
  passing line in the village log and a chip on the strip, *Nomads at the cart*, like the dry year's). (B) Only the line.
  (C) Only a click on them.
- **N2 — If he doesn't.** ⭐ **(A) They wait until the season turns, then settle on their own**, the log saying so — *"The Hales
  gave up waiting to be greeted and set about making a home."* The game never punishes stepping away (§0.1), and an unattended
  village (the harness, every golden) needs a way for a band to settle. (B) They wait for ever (then an unattended run never
  settles anyone, and a player who missed the chip has a family standing at the cart for years). (C) They leave after a season
  (a family lost for not clicking — the anxiety mechanic §0.1 refuses).
- **N3 — Whether the game pauses or slows.** ⭐ **(A) Neither.** The walk takes the village's own time now, so at 10× it is a few
  seconds and at 1× long enough to watch; the line and the chip say they are coming. Today's drop to 1× (D573) and the held
  moment (D732) go. (B) Keep the drop to 1× until they reach the camp.

**What it moves.** The sim, so the goldens: every golden run settles a band in Year 8–12 (D572) and would settle it a walk and a
season later (with N2 A). Saves: two fields on a villager (the walk's route index, and *waiting to be greeted*), optional on read.
Built once he answers, in this slice, test first; the harness's `ZzNomads` measures the delay before a number is typed.

**🎨 The art seam (the art lane's, not drawn here).** The view reads two things, both off the villager, never a timer of its own:
- `Villager.Arriving` — on the road in from the edge (drawn walking, the chevron over the head as today);
- `Villager.AwaitingWelcome` — standing at the camp until greeted: **the wave**, an arm raised high with a slow side-to-side,
  facing the viewer (`FigurePose.Front`). `PersonPainter`'s `FigureHold` gets one value, **`Wave`**, beside `Talk` (one palm raised)
  and `Mourn` (A356); until it is painted the waiting nomad is drawn with `Talk`, the nearest gesture there is, the chevron
  bobbing, so the seam can ship before the picture.

#### 4.3c ✅ As built (D1101) — the band on the road, at the camp, and greeted

Joe's three calls, each as recommended (2026-12-07): **N1 (A)** a click on any of them, or the strip's chip; **N2 (A)** ungreeted,
they settle on their own when the season turns; **N3 (A)** nothing pauses and nothing slows.

⭐ **The chip brings the camera to them (D1165, Joe's Willowdale note 6, *"hard to see"*):** pressed, it centres the map on the band's
leader as drawn this frame (`VillageMap.WhereTheBandIs` — the camp's tile before a frame has placed them), then greets them. A click
on one of them leaves the camera where it is. The probe's `nomads:` asks it from the far corner.

**The sim — a band kept, not villagers on a road** (the design above named two villager fields; built otherwise, and simpler). At
the knock, with `nomads_walk_in` on (**off in code, on in the shipped data**, D955's rule — so the fixtures and `NomadTests` keep
D572's knock), the band is derived as before and kept, `SimWorld.BandComing` (`BandOnTheRoad`): who they are, the tick they set out,
the tick they are in (the knock plus the route's cost at a villager's pace — `TravelCost.RouteFrom(edge, camp)`, each tile's
`CostToEnter` over `BaseTileCost`, a tile of plain ground a tick), the edge they set out from (`SimWorld.EdgeNearest`, moved from
the view so both walks are one rule), the camp, and whether they have been greeted. They are **not in the roster** until they settle
— nobody takes a job on the road or eats from the stores, and the village's count is the village's. The log says they are coming
(*"The Hales, 4 souls, are coming up the valley to make a home here. They will make camp by the cart and wait to be greeted."*) and,
on the tick they are in, *"… have come by the cart and stand waiting to be greeted."* They settle — `Settle` as before, at the camp,
the moment as before (it stops: D232) — on the first tick they are in and greeted (`WelcomeTheBand`, which only marks it: the
roster changes inside a tick), or ungreeted at the next season's turn (*"Nobody came to greet the Hales, and they have set about
making a home by the cart."*), or at once if nobody is left alive. The next knock's year is set at the knock; no band knocks while
one is coming. Saved (`band_coming`, only while there is one) and hashed (tag `0x6F`, sparse).

**The view.** `VillageMap.BandComing.cs` draws them where the sim has them: along the sim's route from their edge, the leader at the
sim's pace (the tick and the frame's interpolation, never a timer of its own), the rest `BandFileGapTiles` behind one another,
then each to their own place in a row across the camp, facing us. They are drawn by the people's own pass as figures made for them
with the ids and households `Settle` will give them, so nobody changes face as they join. The chevron is over each head, bobbing
while they wait. A click on any of them greets the band; so does the chip beside the strip's *nomads may come* tick — *"Nomads on
the road — welcome them"*, then *"Nomads wait by the cart — welcome them"* — gone once they are greeted. D573's timed walk never
plays for them (`Villager.WalkedIn`, the view's only, neither saved nor hashed); re-foundings and kin walk in as before. With the
band greeted on the road, they settle the tick they are in.

**🎨 The seam, as built** (the art lane's — ✅ **the wave painted and in, A425, Joe's pick W1**, `nomad-wave-art.md`; `VillageMap.WaitingBandHold` is the swap, so read the stand-in below as history): the waiting band is `SimWorld.BandWaiting`, each of them a figure of the
band's (`VillageMap.BandFigures`) standing with `FigureHold.Talk` — one palm raised — until `PersonPainter` gets **`FigureHold.Wave`**
(an arm raised high, a slow side-to-side, facing the viewer). The swap is one line in `PersonKeyOf`'s hold: the band's figure, idle,
not moving, front — `Wave` where it says `Talk`.

**Guards:** `NomadWalkInTests` (9) — on in the data and off in the code; on the road and not in the roster at the knock, nothing
stopping; the walk is the route's cost from the cheapest edge; in at the camp, waiting, and a greeting settles them the next tick;
greeted on the road, they settle as they come in; ungreeted, at the season's turn; no second knock while one is coming; the band
survives a save and goes on as if never saved; it is hashed. The probe's `nomads:` line. `SaveLoadTests.Fields` names the band's
fields. **Goldens:** the four shipped-config runs that see a band (D1101) — proven by ablation, `nomads_walk_in` false gives each
back exactly.

### 4.4 Settling — roofless, and then what the village already does

`Settle(band)` — called from `Knock()` the same tick (D572; `LetTheBandSettle()` until then) — makes each family a
`Household` (`NextHouseholdId`, the surname, `DayForAChild` hashed, the larder
holding the carried food, `HomePosition = null`) and adds its villagers at the camp, then returns
`LearnedToBridgeJustNow` (the wooden bridge is learned by the most ever held, and arrivals count — `MostEverAlive` reads
`ArrivedAtTick`, §5). ⭐ **D576: when the band taught it, the knock's moment says so** and the bridge raises no
moment of its own — Joe got both at once; a band crosses the number in nearly every village (`bridges.md §8.2a`).
⭐ **D577: the knock's moment is two short paragraphs, each with its mark** (Joe, from a screenshot: *"too verbose …
1 word wall. break it into 2 paragraphs. maybe even a bridge icon and a nomad icon"*). The first, marked *nomads*
(the walk-in's chevron over a villager's dot): *"The Brooks, 2 souls, have come up the valley to make a home here.
Until a house is raised for them in the painted land, they sleep in the open at the founding site. Spring, Year 11."*
The second, only when their coming taught it, marked *bridge*: *"On the long road here they learned to lay timber
across running water. The village can build wooden bridges now, and the far bank is within reach."* ✅ **Played and
approved** (Joe, 2026-10-14: *"2 paragraph nomads/bridge — approved"*). The food-a-head
sentence went with the wall (the bar carries it). `Moment.Marks` (one `MomentMark` a paragraph, saved, optional on
read; *cottage* and *manor* added by D894, so every paragraph has one — Joe, at the house's: *"what image is supposed to be on that
empty spot"*; the view wears the building's own icon there, and draws nothing for a paragraph with none), paragraphs split by `Moment.ParagraphBreak`, the log given `Moment.LogLine` — one line, so a log entry stays a
line and the view still finds a moment's own line to set in the celebrated weight. The view draws the marks
(`MomentGlyph`) and gives each paragraph its own block, the text column 420px as before.
⭐ **As built (D565): the two adults are paired on settling**, as the founding pairs its founders — unpaired, they would
pair across the band on the very tick they arrived and take over a dead household whole (§8's trap).
Log, `Life`: *"The Hales and the Dunns have settled — 7 more souls, and no roof yet. Spring, Year 11."*

From there nothing is new: they are roofless families, so `HouseTheRoofless` moves them into an empty standing house the
next day if one stands, else marks a house in the residential paint (a builder raises it), else says the village has
nowhere to build; until then they sleep at the camp, `Outdoors`, and a winter there kills (Joe's rule — the arrival
moment says so). They work any job the allocator gives them from the day they arrive. No children without a roof (D71).

### ~~4.5 The longhouse — the communal house (call 3)~~ — REMOVED (D571)

> ⛔ **Built in D566, taken out in D571 after Joe played it** (§3a note 5): *"longhouse should be removed from the game,
> actually. unhoused immigrants should build new houses in the already painted areas like normal citizens (if there is
> space) and if not, the game should indicate to the user that there are unhoused people and not enough room to build
> homes."* The stopgap hid the decision: a band lodged under a roof the player bought once, and the village never had to
> say *paint more housing*. What replaced it is nothing new in the sim — §4.4's queue was already the whole mechanism —
> plus the standing unhoused count on the villagers bar (§3a). Everything below is the record of what was built, kept so
> the reasoning is not re-derived; none of it stands in the code.


`BuildingKind.Longhouse = 14` keeps its 3×1 footprint and stops being a warehouse. It is **a communal `Household`**
(`HouseholdKind.Communal`): no members of its own, a larder, a hearth, the two stamps, `HomeClosed` — raised through
`RaiseFinished` like a well, pulled down like any building. The row: priced as **two houses** from the house keys (no
`longhouse_logs`, D16), `HouseCapacity` = `longhouse_capacity` 8, `LocalStoreCap` twice a house's, `Stores = None`,
wears like every timber row.

**Lodging.** A roofless family is **lodged** (`Household.LodgedIn` = the longhouse's household id) in a longhouse with
room — on settling, and daily in `HouseTheRoofless` *after* the own-house check — and **moves out the day its own house is
raised** (a house of its own is always first; the longhouse is the stopgap). While lodged:
- `HomePoint` is the longhouse's doorstep; `ShelterAt` its tile is `Fire` while its larder has firewood, else `Roof`,
  and `Outdoors` when `HomeClosed` (a ruin).
- **One larder, the longhouse's** (Joe): a lodger's meals come from it and a lodger's food and firewood fetches fill it —
  the household-larder seam (`LarderOf(villager)`) in `BehaviorSystem.PlanFetch`, the meal, and `HearthSystem`'s burn
  reads the lodging when there is one. The family's own larder keeps what it carried and comes with them when they leave.
- **Nobody partners while lodged** (`IsSeekingAHome` excludes them) and nobody is born there (no home of their own, D71).
- The card says *lodging at the longhouse* and the longhouse's card lists its lodgers, its larder and its condition.

**Unlock:** `WhyNotYet(Longhouse)` → *"No nomads have asked to stay yet."* until `BandsEverKnocked > 0` — learned at
the first knock whether the band settled or not, so it is in the menu for the next one. A longhouse with lodgers that is
pulled down turns them out (a log line); a longhouse fallen in (`HomeClosed`) shelters nobody, and its lodgers are
roofless again until it is mended.

> ⭐ **As built (D566): a fifth standing thing, not a household.** The plan said *a communal `Household`*; a home is the
> household itself — its footprint is the house row's, its plot fenced, its site the brush's — and threading a second kind
> of home through every house reader was the larger change. `World/Longhouse.cs` is the well's shape (D427): id,
> position, facing, 3×1, stamps, `Closed`, `Capacity` from the row, **and its own `Larder`**. Lodging is on the family:
> `Household.LodgedIn` (hashed sparsely, saved), derived nowhere else; `SimWorld.LodgingOf` / `LodgersAlive` /
> `LodgersOf` read it. **Every larder read goes through `SimWorld.LarderOf(household)`** — the fetch, the meal, the hunger
> line, the firewood demand — which hands a lodging family the longhouse's. `HomePoint` is the longhouse for a lodger;
> `ShelterAt` its tile is *Fire* while anybody lodges and its larder has firewood, *Roof* else, *Outdoors* fallen in;
> `HearthSystem` burns one fire a longhouse from its larder and skips the lodging families' own. `HouseTheRoofless`
> moves a family out the day it has a house (one place, daily), asks for a house of its own first, and only then a bed
> (`LodgeIfRoom`, the lowest id with room for all of them); `FormNewHouseholds` skips a lodger as seeker and as partner.
> The row: two houses' logs and stone, twice the work, `longhouse_capacity` 8, twice a house's larder, no store; the gate
> applies only when the row is a dwelling, so a modder's warehouse row 14 (the old longhouse, which `FootprintTests` and
> `TileFindersAgreeTests` now pose from data through `BuildFixtures.WithTheOldLonghouseStore`) is not gated. The view:
> Homes shelf, a learned button lit at the first knock, a long roof weathered and dimmed while empty, a card (beds taken,
> food, firewood, the lodging families and whether their house is marked), *Lodging* on a lodger's card, and the band's
> card says *room for all of them in the longhouse* when there is.

### 4.6 Re-founding — a dead valley, a few years on (call 4)

With nobody alive, the tick the last villager died is **derived** (the greatest `DiedAtTick`). On the spring turn
`refound_years_floor` 2 + `Fold(seed, BandsEverKnocked, RefoundSalt) % (refound_years_spread + 1)` years after it,
**four nomads walk in**: two households of two adults, the founding's shape — `Founder = true` (**a second founding
generation**), new surnames, the founding's tier mix (a master, a journeyman, two novices) — all by hash. The cart, if
it still stands, is restocked with `cart_food` and `cart_tools`; if it was pulled down it is raised again at the founding
site. Stores keep what they hold (a ruined store still *gives*, D555). The next day `HouseTheRoofless` moves them into
the standing empty houses, **keeping their own names** — the house is a house, not a lineage.

The moment (waits, `Discovery`): *"Four nomads have found the empty valley — the Thorns and the Ashes. They walked past
3 roofs still sound, 4 worn, and 2 fallen in, and the granary still holds 600 food. The valley is theirs now. Spring, Year
31."* The empty-village banner (D313) is untouched: it is a passing line and the game runs on, which is what let this
happen.

**The empty valley keeps time.** `ClockSystem` gates the season's *narration* on somebody being alive but
**`TendWhatStands` runs regardless**, so a ruin closes in the year it is due rather than all at once the day somebody
returns; **no repair site is raised while nobody is alive** (a site nobody can serve is noise in the queue), and the
first season turn after the re-founding raises repairs for everything worn. `CivicSystem`: if the hall was never given
(the first founders died with nobody left — D252's guard), it is owed on the last of *these* founders; `TributeTo` says
which founding it mourns and names both generations, and never raises a second hall.

> ⭐ **As built (D567).** `SimWorld.Refounding.cs`: `EmptiedAtTick` is **derived** (the latest death, while nobody is
> alive); `Refoundings` is the one new fact (hashed sparsely, saved) and the wait's hash key (`refound_years_floor` 2 +
> `NameHash.RefoundOffset` ≤ `refound_years_spread` 4; 0 = never); `RefoundIfTheValleyHasWaited` runs from `CivicSystem`
> on the year's turn with nobody alive. `RefoundVillage`: two households of two paired adults at `founder_age`, `Founder
> = true` and `ArrivedAtTick` set (the second generation, told apart by it), the founding's tiers by hash, first names
> and **surnames no household has ever carried, living or dead** (`RefoundSurnameFor` — a new lineage, not a ghost's);
> the cart restocked, or raised again with the next free store id where it was pulled down; the knock's clock set from
> the re-founding; a waiting moment naming the families and *N sound, N worn, N failing and N fallen in* and the food in
> the stores. `TendWhatStands(raiseRepairs: false)` from `ClockSystem` in an empty valley — the walk's own lines (a roof
> showing its age, a house fallen in) are still told, since the valley crumbling is its one story; no season is narrated
> and no year closed. `TributeTo`: *"was the last of the four who found this valley empty in Year N and made it theirs
> again"*, with the first four among those who *went before them*.

### 4.7 Not in this slice, said so

~~A walk-in from the valley's edge~~ (built view-only in D573, §4.3a — the sim-side `Arriving` state is what stays out);
morale's departures (`morale.md` — arrivals now exist, so the valve has two ends when it comes); techniques carried by
nomads; a band that asks for anything but a place; the longhouse as a trade or a store; livestock or goods in the cart.

---

## 5. What changes meaning

- ~~**D42's rule gains one exception.** Housing is painted with the brush and never placed by a button; the longhouse is
  placed by a button *and is never a family's home* — a family lodges there and leaves it for a house the brush sited.~~
  **Revoked (D571):** D42 stands whole again — no dwelling is placed by a button.
- **D251 is amended, not retired.** The town hall *widens* the nomads (call 1); it no longer triggers them. The hall's
  spec, `Construction.cs:206` and `CivicSystem.cs:16` say so.
- **`Moment` stays verb-free.** The first decision the player makes in answer to a stop lives on a card, like every
  other decision (§2).
- **`MostEverAlive` reads arrivals.** An adult who arrives at tick T is counted from T (`ArrivedAtTick`), not from 0 or
  from a birth they had elsewhere; founders and the born keep their old reading, so the bridge's unlock in a village
  nobody joins is byte for byte what it was.
- **The empty valley's season turn.** `TendWhatStands` runs with nobody alive (§4.6). A valley that never empties is
  unchanged.
- **The longhouse stops storing — and then stops (D571).** Three test files used it as *the* multi-tile store
  (`FootprintTests`, `TileFindersAgreeTests`, `ModdedBuildingTests`); since D566 they type the old 3×1 store themselves as
  a modder's row on id 14 (`BuildFixtures.WithTheOldLonghouseStore`), and since D571 that fixture *adds* the row, because
  the shipped catalogue has none. The footprint geometry they guard is unchanged.
- **`BuildingKind` gains its first retired id (D571).** Ids are hashed by position and saved by number, so a removed
  building's id is never renumbered and never reissued; `BuildingKinds.IsRetired` names it, the missing-id check lets it
  be, `BuildingsCatalog.Has` says the slot is empty, and every `for id < Count` loop asks first (the strip and the
  `cards:` probe were the two that would have died at startup).
- **`house_capacity` is the house row's alone (D571).** The longhouse was the one other row that carried it and
  `RaiseFinished` turned any such row into one; with that gone, a modder's beds on another row would shelter nobody for
  ever, so the validator refuses them — until the house ladder (D206) lifts it.
- **Goldens, again (D572).** The six move a second time: a band now *settles* in Year 8–12 of every golden run instead
  of waiting and leaving, so the villages hold a family more from then on, and the waiting band's hash block is gone.
  ⭐ **Proven the knock's alone:** with `nomads_first_year_floor` 0 in the fixture and the shipped file, all six read
  their **pre-D565** values (`git show 4004a49^`) — the sim with no nomads at all is byte for byte what it was before
  bands existed, across D565–D572. ⚠️ The D565 re-take had never written its *RE-TAKEN* lines; D572 wrote both.
- **Goldens.** The six fifty-year goldens move **once**, in commit 1: bands knock from Year 8–12 in the fixture and the
  shipped seed, and `BandsEverKnocked` is hashed even when the band goes unanswered. Proven by setting
  `nomads_first_year_floor` to 0 and watching the old values pass. The map golden and every pose before Year 8 hold.
  ✅ **Done (D565): exactly six moved** (`FarmGoldenTests` ×2, `StockLimitTests` ×2, `SkillTests` ×2), and with the floor
  at 0 in both the shipped file and the fixture all five that run first passed on their old values before any was
  re-taken; the sixth (`SeamBeforeAnybodyGotBetter`) surfaces only once the first is green, as it did in D555.

---

## 6. Saved, hashed, drawn, told

| What | Hashed | Saved | Drawn | Told |
|---|---|---|---|---|
| `BandsEverKnocked`, `NextKnockYear` | sparsely (0x6E) | `bands_ever_knocked`, `next_knock_year` | — | the arrival moment, naming the camp |
| ~~the waiting band (`Band`)~~ | ~~0x6F~~ — retired D572, never reused | ~~`band`~~ — gone (format 7 unchanged: no build that wrote 7 reached Joe) | ~~the huddle; the bar button~~ | ~~*moved on*~~ |
| `Villager.ArrivedAtTick` | sparsely (non-zero) | `arrived_at` | the walk-in from the valley's edge, a chevron overhead (D573, §4.3a) | the card: *came to the valley in Year 11* |
| `NomadsEnabled` (D570; the permission since D572) | sparsely (`0x6A`, when off) | `nomads_enabled` (started from the config key the new-game `nomads` row sets) | the tick on the villagers bar's third line; the new-game row | the tick's tooltip |
| ~~`Household.LodgedIn`, the longhouses~~ | ~~0x68, 0x67~~ — retired D571, never reused | ~~`lodged_in`, `longhouses`~~ — gone, format 7 | — | — |
| `NeedsMoreResidentialLand` (the latch, since D381) | not hashed (narration state) | `needs_more_residential_land` | the villagers bar's *N unhoused*, amber while latched and anybody is roofless (D571) | *"has nowhere to build"* once; the amber tooltip standing |
| `SaveGame.Format` | — | **7** — older saves refused in words | — | the title screen's refusal |

`SaveLoadTests.Fields` names every new field; `EverySavedFieldComesBackAsItWas` and the year-after guard cover them.

---

## 7. Edge cases and failure modes

| Case | Rule |
|---|---|
| The knock year arrives with nobody alive | No band. The valley is on §4.6's clock instead; the knock clock resumes after the re-founding, counted from it |
| ~~A band waits and everybody dies~~ | Cannot happen (D572): nothing waits |
| No residential paint | They settle roofless; `NeedsMoreResidentialLand` is narrated once and the bar's *N unhoused* stays amber until a site is marked (D571); the card says *in the open by the cart* (or *at the founding site*) |
| A modder types a row on id 14 | It loads and is whatever its columns say — a store, if it stores (D571); `house_capacity` on it is refused |
| ~~Save mid-band, load~~ | Cannot happen (D572): the band is villagers by the end of the knock tick, saved as villagers |
| Load an older format | Refused in words (D507, no migrations) |
| Re-founders find no house standing | They are roofless at the founding site, as the first founders were; the paint, if any, still stands |
| The hall was given before the village died | `SaidTheFoundersAreGone` is set; the second generation's deaths raise nothing |
| The first founders died with nobody left (no hall) | The hall is owed on the last of the second generation, and the tribute names both |
| ~~A knock while a band waits~~ | Cannot happen (D572): the next knock year is set at the knock |
| The switch is off (D570) | No band knocks; an empty valley is never re-founded |
| Switched on with a knock year already past | The band comes and settles on the next year's turn, not never |
| Founded with the new-game row at *Never come* | `nomads_enabled` false → the village starts switched off; the tick shows it; a save carries it over the config it is loaded with |
| Nomads and the surname pool run dry | `FoundingSurnameFor`'s attempts loop as today; with 60 names and ≤ 14 living households it never does |

---

## 8. Measured before typed (D564, 2026-10-11) — `tools/harness/ZzNomads.cs`, and Joe's saves

The arrivals were **posed from the test side** before a line of them existed (a `Household` and its `Villager`s built by
hand, as `TownHallTests` does): 100 shipped valleys (seeds 200–299), the played opening, a granary and a warehouse marked
at Year 3, fifty years unattended; `python tools/harness/nomads.py` summarises. ⚠️ A harness is not a player (D447): it
measures that a setting can be lived in, not how it plays — nobody paints more ground for the extra mouths.

### 8.1 What a knock meets — the `knock` arm, Spring, Day 1 of Years 8, 10 and 12 (86 valleys alive; 14 died in Year 1)

| | alive p10 / med / p90 | households | all housed | empty houses | food a head p10 / med / p90 | nowhere to build | band at a fifth | at a quarter |
|---|---|---|---|---|---|---|---|---|
| Year 8 | 6 / 8 / 8 | 2 | 86 of 86 | 1 | 93 / 103 / 232 | 0 | 2 (max 2) | 2 (max 2) |
| Year 10 | 8 / 8 / 9 | 2 | 86 of 86 | 1 | 90 / 103 / 212 | 0 | 2 | 2 |
| Year 12 | 8 / 9 / 10 | 2 | 86 of 86 | 1 | 77 / 91 / 183 | 0 | 2 | 2 |

An unattended village at the first knock is **eight people in two housed families with a hundred food a head and room
in the paint** — so every rule in reach sends the minimum band of two, and **the "fifth or quarter" question is decided
by Joe's villages, not these** (§8.2). The opening's 9×9 of residential paint is why nobody is ever *nowhere to build*.

### 8.2 What a knock meets — Joe's played villages (27 saves, the latest autosave of each; a few earlier ones)

| Year | alive | households (all housed) | empty houses | surnames alive | a fifth | a quarter |
|---|---|---|---|---|---|---|
| 8–15 (5 villages) | 8–10 | 2 | 0 | 2 | 2 | 2 |
| 23 | 8 | 3 | 0 | 2 | 2 | 2 |
| 50–51 | 17 | 4 | 1 | **1** | 3 | 4 |
| 59–60 | 25–27 | 7 | 1 | **1** | 5 | 6 |
| 84–92 (3 villages) | 38–49 | 11–14 | 0–2 | **1** | 7–8 | 8 (the cap) |

Two things decide the numbers. **Every played village past Year 50 is one surname** — D558 was not one unlucky valley —
so a knock at Year 8–12 with a *new name* is the cure, whatever its size. And **a fifth of a village of eight is two**:
the first band in a played village is a couple whatever the share says, so the share only matters from Year ~50, where
a quarter sends six against a fifth's five. ⭐ **A quarter, 2–8** is the candidate (`nomads_share_divisor` 4): the hall
(Year 30–60) adds a family on top, and Joe asked for *needed growth*. The share is a knob either way.

### 8.3 A band of two settled at Spring, Year 10 — the `settle` arm, 86 valleys, 172 people in 86 families

| | housed in Year 10 | later | never | died by Year 50 | of them in Years 10–11 | alive at Year 50 |
|---|---|---|---|---|---|---|
| the settlers | **85 of 86 families** | 1 | 0 | 42 (all starved, none froze) | 2 | 130 of 172 |

| the valleys | alive at 50 | dead valleys | peak | starved | froze |
|---|---|---|---|---|---|
| unanswered (`knock`) | 595 | 20 | 893 | 197 | 61 |
| settled, 2 at Year 10 | 601 | 18 | 987 | 306 | 60 |

**Nobody freezes**: the opening's paint and the logs in store house a family the same year (the sim's own roofless
queue), which is the sentence Joe's rule depends on — *they freeze without houses of their own*, and a player who has
painted has given them one. The extra mouths then deepen the unattended boom-bust (D385 §12.3: peak +11 %, starved
+55 %, alive at 50 +1 %) because nothing paints more harvest ground for them — the harness playing badly, not the band.
Two fewer dead valleys. ⚠️ The couple is posed *paired*, as the founding pairs its founders; unpaired, the two re-paired
with natives on the spring tick and the first run's numbers were about the wrong households (the trap in `HANDOFF.md`).
*(The band-of-four arm: §8.3a, below.)*

### 8.3a A band of four at Spring, Year 10 — `ZZ_SETTLE=4` (one family: a couple and two children), 86 valleys, 344 people

| | housed in Year 10 | later | never | died by Year 50 | of them in Years 10–11 | alive at Year 50 |
|---|---|---|---|---|---|---|
| the settlers | **85 of 86 families** | 1 | 0 | 157 (155 starved, 2 froze) | 15 | 187 of 344 |

| the valleys | alive at 50 | dead valleys | peak | starved | froze |
|---|---|---|---|---|---|
| unanswered (`knock`) | 595 | 20 | 893 | 197 | 61 |
| settled, 4 at Year 10 | 620 | 18 | 1,133 | 417 | 58 |

The same shape, twice as loud: housed the same year, nobody freezes, the peak a quarter higher and twice the starving —
the unattended economy cannot feed the growth it is handed, and the valley ends about where it started (+4 %). **What
the two arms settle:** the band's cost is *food*, never a roof, wherever the player has painted; the card's warning
sentence is about the larder as much as the winter, and the knock's line (§4.3) should say what the village holds a
head.

### 8.4 What stands N years after a valley dies — the 20 dead valleys of the `knock` arm

Died in Year 1: 13 valleys (D538's lost foundings); then Years 4, 19, 28, 30, 45, 49, 50. Standing at the death: 62
buildings in all — a Year-1 valley leaves the builder's hut and the woodcutter's hut; a Year-45 one its whole village.

| years on | sound | worn | failing | ruin | food in stores (med) | firewood (med) |
|---|---|---|---|---|---|---|
| 0 | 50 | 4 | 4 | 4 | 300 | 0 |
| 2 | 40 | 14 | 4 | 4 | 300 | 0 |
| 4 | 30 | 19 | 5 | 8 | 300 | 0 |
| 6 | 27 | 11 | 16 | 8 | 300 | 0 |

Wear keeps its clock in an empty valley (the states are derived from the stamps), so **"some buildings crumbled"
is true at 4–6 years** — a fifth to a quarter of what stood is a ruin or failing, the rest worn — and *"the library
decayed"* follows the same curve (the one library in the set turned worn at +4). ⚠️ `TendWhatStands` is skipped with
nobody alive today, so none of these ruins is **closed**: §4.6 runs the tending in an empty valley so the flag follows
the state. The food is the cart's 300 — the builder's hut never wears (`WithTheShippedWear` skips it) and the cart is
not a building, so a Year-1 valley keeps both.

### 8.5 Four re-founders, three years on — the `refound` arm, the 20 dead valleys (two households of two adults, paired, the cart restocked with `cart_food`)

| what stood when they came | valleys | housed | first winter | five years on | twenty years on |
|---|---|---|---|---|---|
| no house — a valley that died in Year 1 left the builder's hut and the woodcutter's hut | 11 | 2 raised one themselves (Year 4–5) | **9 of 11 foursomes froze, all four** | the 2 housed lived to old age | 0 |
| two to four houses, sound to failing | 9 | 9 of 9, the year they came (the sim's own roofless queue) | 8 of 9 came through (one froze in a failing house with no firewood) | 7 of 9 alive | 6 of 9 alive, 29 people |

Over all twenty: alive a year on in 9 valleys, five years on in 7, twenty years on in 6 — and then D143 (an unattended
foursome is not a player; most starved in the thirties and sixties). **The one number that matters is the first winter:
a roof standing is the difference between nine of eleven freezing and eight of nine living.** So §4.6 as written holds —
re-founders take the standing houses the next day, keeping their names — and the moment must say what stands (*3 roofs
sound, 4 worn, 2 fallen in*) because a valley that died in its first year offers two huts and a cart, which is the cold
start again with the player's season of warning. The cart took the full `cart_food` (1,200) in every valley; nobody
starved before Year 9.

### 8.6 To measure on the build, before any number is typed into `data/sim.config.json`

- `tools/harness/arms.sh base` before and after each commit, same sitting: dead valleys and alive at 50 on the unanswered
  path must read as today's (the acceptance line is D555's 21 of 100), because an unanswered band changes nothing but a
  count. ⭐ **D572 — bands settle unattended now, and the harness is the measurement of what that does.** On b8dc0ca
  (D571) and on D572, 100 shipped valleys × 50 years: alive at 50 **627 → 719**, dead valleys **12 → 12**, peak **1005 → 1161**, starved **422 → 1353**, froze **585 → 582** — the villages hold more people and the same number die out, and **starvation triples**: bands keep coming to a village nobody paints or plants for (D447: a harness is not a player) — Joe's to read against a played run
  (`ZzNomads` runs with the switch off since D572, so its posed arrivals stand alone.)
- The suite's clock back to back (D426).
- On commit 1, the `settle` arm run through the sim's own `LetTheBandSettle()` rather than the harness's pose, and the
  knock years of the hundred valleys (p10 / med / p90 of the first knock, and of the second).
- On commit 3, the `refound` arm through the sim's own re-founding: first-winter survival with and without a roof
  standing, and the years to the second founding.

---

## 9. Guards (TDD, red first, red-checked and counted — D326)

**Commit 1 — `NomadTests` (as reshaped by D572 — the fact every guard reads is the arrivals, villagers whose
`ArrivedAtTick` is the knock):** the knock year is a function of the seed and never before the floor; a band arrives
and settles on the spring turn only, with somebody alive, the next knock's year set the same tick, the moment waiting and
verb-free; a knock never leaves a band waiting and settles once (the share rule's count, no more); floor 0 = never (the
anti-vacuity twin: a village that never meets a band hashes as today, and on the knock the clocked one has more people);
the band's size scales and clamps; the hall widens (floor and a family); two adults a family, children 2–11, one
journeyman; every surname is new (none living, none shared within the band); no `Rng` draw (the stream's state is
untouched across a knock); the next band comes on its own year; the knock adds roofless households holding their food,
paired, at the camp; `MostEverAlive` counts arrivals from the tick they came (a bridge learned by arrivals); a settled
family is housed when the paint has room and freezes at the camp when not, no birth while roofless; the save carries
the arrivals and the year after matches. ~~An unanswered band leaves at the deadline; sending on leaves everything but
the count; save → load mid-band~~ — gone with the waiting band (D572).

> ⭐ **D572 — the switch is the permission: `NomadTests` (28), `RefoundTests` (13).** Five waiting-band guards deleted
> (`AnUnansweredBandMovesOnAtTheAutumnTurn`, `SendingThemOnLeavesTheVillageAsItWasButForTheCount`,
> `SwitchedOffAWaitingBandStillWaitsAndCanBeAnswered`, `SwitchedOffAnUnansweredBandStillMovesOnAtItsTurn`,
> `ABandSurvivesASaveAndItsYearMatches`); fifteen re-posed on the arrivals; one new,
> `AKnockNeverLeavesABandWaitingAndSettlesOnce`. **Mutants and reds:** **7 mutants, 40 reds, no zeros** — the knock never settling **20** (⚠️ the first pose, the call commented out, did not build: IDE0051 refused an unused private `Settle` — the analyzer's own red check; re-posed as a condition never true); settled twice **10**; the next knock's year not set at the knock **3**; the moment saying *Click them to decide* **2**; the carried food entering by no door **3** (`FoodConservationTests`, the ledger's new third door `FoodEverBroughtIn`); the tick driving nothing — the probe's `nomads:` ⛔ *the tick cleared and the village stayed on* **1**; the tick never reading the world — ⛔ *the village switched off and the tick stayed ticked* **1**. Thirteen guards elsewhere reddened for the arrivals and were re-posed, never loosened: the food ledger (three poses) gained the third door; `BirthdayTests` counts the born, not the arrived; `KnowledgeAtRiskTests` and the three 150-year economy guards (`VillageTests`, `PlacementTests`, `LabourTests`) and `ResidentialZoneTests`' no-paint pose run with the switch off (their claims are the economy's and the paint's, not immigration's — the arrivals' cost is §8.6's number); `ResidentialZoneTests` accepts either *nowhere to build* sentence; `LabourAllocationTests` and `ShippedConfigTests` skip a roofless family where they ask for its house. The view's `nomads:` probe line is the
> tick's guard (reads the world, drives it, both ways) — no mutant in the suite can see it. **Goldens:** the six moved
> (§5), proven with the floor at 0.

> ⭐ **D577 — the knock's moment in two marked paragraphs (`NomadTests` +1, `SaveLoadTests`' registry +`Marks`, probe `moment:`).** `TheWoodenBridgeIsLearnedByArrivals`: marks `[Nomads, Bridge]`, two paragraphs, the first never says *bridge*, the second says *wooden bridges*, the log line has no paragraph break and is the line logged. `TheNomadsMomentSaysNothingOfABridgeAlreadyKnown`: marks `[Nomads]`, one paragraph. `AMomentsMarksSurviveASave` (new). `ABandArrivesAndSettles…` re-posed (*settled* is in the title now; the body says *make a home here*). Probe `moment:` (87 lines): a posed marked moment shows two rows, each its mark then its paragraph; a plain one a single label; the text column 420px either way. **7 mutants, 7 reds, one zero closed:** the bridge mark dropped **1**; one paragraph **1**; the log given the body **1**; the marks unsaved **1** (`AMomentsMarksSurviveASave`); the view ignoring marks **1**, the first mark on every row **1**, the text not narrowed for the mark **0 → 1** — ⛔ the probe first measured the *panel*, whose own 460px floor hid the 38px widening; it measures the text column now.
>
> ⭐ **D576 — one stop when a band teaches the bridge (`NomadTests`, one re-posed and one new).** `TheWoodenBridgeIsLearnedByArrivals` (the bridge posed at one more than the village held the tick before the knock): learned, no *"The village learned to bridge water"* moment, exactly one nomads' moment and its body says *build a wooden bridge at the narrows* and the number held. `TheNomadsMomentSaysNothingOfABridgeAlreadyKnown` (the number 0): the body never says *bridge*. **4 mutants, 4 reds, no zeros:** the sentence never appended **1**; always appended **1**; `Settle` still calling `NoticeTheVillageSize` as well (two stops) **1**; `LearnedToBridgeJustNow` ignoring what was known **1** (⚠️ its first form dropped the parameter's only use and did not build — `IDE0060` is an error here; re-posed, not counted).
>
> ⭐ **Note 4 (D573) — the walk-in, three probe lines; no test, since the sim did not move.** `walk-in:` (the map, on
> the real valley and pure poses): the edge picked is on the perimeter, passable, and no other passable perimeter tile
> reaches the camp cheaper (brute-forced in the probe); the route starts there, ends on the camp tile, stays on the
> map and off the water, one step at a time; a posed staircase with a corner smooths to points inside their own tiles
> with the ends unmoved and the corner gone; a walker at 0 and 1 is at the ends and half way is on the polyline; the
> file sets off a gap apart and arrives a gap apart; the mark holds on the road and is half faded a quarter second
> from the end; arrivals are told from founders, natives and the dead (`ArrivalsSince`, posed); the walk clock stands
> still paused and runs unpaused; a posed walker on the real route is drawn — and clicked — at the edge tile.
> `arrival:` (the shell) *(as built by D573; rewritten by D732 for the moment at the slow-down, §4.3a)*: a posed walk-in with a posed waiting moment — the moment stays queued and the panel hidden
> at 1×, a banner fading mid-walk does not hand the speed back, the clock run past the walk shows the moment with its
> title, *Go on* gives the 4× back. `arrived:` (the live door): one tick on, a villager posed as arrived this tick is
> walking in after the next `Refresh` at 1× — posed, because the probe's unattended valley met no band in its
> twelve-year run (*0 bands knocked*: the check that depended on the seed scored zero on its first run and was replaced
> the same hour). ⛔ **D574: the pose stamped `ArrivedAtTick = world.Tick`, a stamp the sim never writes (it writes
> `now − 1`), so the live door was green over a window no real band could pass — Joe's play found it.** The re-posed
> door stamps `world.Tick − 1`, pose (d) reads the arrival stamped 99 for *since 99 by 100* (and not the one stamped 100),
> none for *since 100 by 100*, and none for *since 0 by 1* (the founders), and the window is `[since, now)` with 0 refused.
> **D575's mutants — 4, 5 reds, no zeros:** `>= since` → `>` **2** (pose (d) and `arrived:`); `< now` → `<=` **1** (pose (d));
> the `!= 0` dropped **1** (pose (d), the founders); the door re-stamped `world.Tick`, D573's own pose, **1** (`arrived:`).
> **D573's mutants and reds — 12 mutants, 11 reds, one zero:** the edge pick taking the dearest tile **1**
> (`walk-in:` — *(-60, 1) reaches the camp for 660 but (-60, 39) was picked at 960*); no smoothing **1**; the ends
> nudged a tenth of a tile **1** (⚠️ its first form, `i == 0 && i == route.Count - 1`, indexed past the route and threw
> inside the probe — **a hang, not a red**: the headless Godot never printed `done.` and sat twelve hours; re-posed, and
> every scripted probe run now goes under `timeout 240` — `HANDOFF.md`); `since` ignored **1** (founders counted, and
> the tick already seen counted again); `ShowAnyMoment` ignoring the walk **1** (`arrival:`); the clock running paused
> **1**; `Refresh` never asking the map to watch **1** (`arrived:` — the live door); `DrawnCentre` ignoring the walk
> **1** (the walker drawn 1,632 px from the edge); the hold forgetting the walk **1** (a banner fading mid-walk gave 4×
> back); no file gap **1**; the mark never fading **1**. ⛔ **The zero:** `WalkInProgressOf` returning the progress at
> and past 1 instead of null — equivalent in every pose and very nearly in play: at progress 1 the drawn point is the
> live glide (the blend is 1) and the mark is already faded, so the only difference is a few `IndexOf` calls a frame
> until the once-a-tick prune. Kept, and written down.

> ⭐ **Note 3 (D570) — `NomadTests` (37), `RefoundTests` (13), `NewGameScreenTests` (+row).** Off at founding, nobody
> ever knocks; off with a band waiting, it still waits, still moves on at its turn, and can still be settled; on again
> with the year past, the band knocks at the next year's turn; hashed only when off (two villages differ, and agree
> again the moment the flag is on); the save carries it over the config it is loaded with; off, a dead valley is never
> re-founded; the `nomads` row defaults to *on*, sets `nomads_enabled` false at *off*, is in the share code
> (`…,nomads=on`). **9 mutants, 15 reds, no zeros:** the knock gate ignoring the switch **3**; the re-founding gate **1**;
> the hash block dropped **1**; the save read dropped **1**; the overdue knock compared with `==` **1**; the move-on gated
> on the switch **1**; settling refused while off **1**; the *off* level setting true **1**; the constructor ignoring the
> config key **5**. No golden moved.
>
> ⭐ **Note 2 (D569) — `NomadTests` (31).** `TheKnockSaysWhereTheBandCamps`: the warm fixture (no cart) reads *at the
> founding site* in the title and the body and never *pile*; the cold village with its opening played reads *by the cart*,
> the camp on the cart's tile. Mutant: the camp hard-coded to *by the cart* — **1 red** (the warm pose). No golden moved;
> the probe's `nomads:` line checks the posed status names the posed camp.
>
> ⭐ **Commit 1 (D565) — `NomadTests` (30).** Mutants, each the one line it names: the knock a tick late **13 red**; the
> floor ignored **2**; the first year drawn from `Rng` instead of hashed **15** (the `Rng`-state assertion and every
> knock-year guard); a living surname reused — ⚠️ **zero** against the shipped pool of sixty, so
> `ABandTakesTheOneSurnameNobodyLivingHolds` poses a pool of three over five seeds: **3**; the deadline a season late
> **1**; arrivals not counted by the bridge — ⚠️ **zero** where the peak was the present, so `AnArrivalCountsFromTheTickItCame`
> poses a village three below its peak: **1**; the couple left unpaired **1**; the food carried lost **1**; a knock on an
> empty valley **1**; two families from five **1**; the hall not widening **1**; the civic hook gone **14**; the band not
> saved **1**; the count's hash block dropped — ⚠️ the first mutant (`if (false)`) **did not build** (D450), re-posed as
> `> 1000` and caught by the sent-on guard's silent twin **1**; `ArrivedAtTick` not loaded — ⚠️ **zero** with the only
> save pose made while the band still waited, so `ASettledFamilySurvivesASaveAndItsYearMatches`: **1**. **15 mutants,
> 57 reds, no zeros.** Found while building: the fixture village inherited Phase 0's floor of 0 and no band ever knocked
> in the first run — `VillageFixtures.Village` puts the shipped knock back, as it does the wear (D555's shape); and
> `SimLoop` computes a tick before it advances, so a band raised on the knock tick is there one step past it.

**~~Commit 2 — `LonghouseTests`~~ — deleted with the longhouse (D571).** ~~Locked until the first knock; lodges up to
capacity and the ninth sleeps rough; the larder is fetched to and burned from by lodgers; shelter follows the larder; a
lodged family moves out the day its house is raised; nobody lodged partners; a fallen-in longhouse shelters nobody;
pulling it down turns lodgers out; the three re-pointed store guards still pass on the warehouse; hash/save.~~

> ⭐ **Note 5 (D571) — the unbuild's guards.** G1 `ACatalogueWithoutTheRetiredLonghouseRowLoads` (a catalogue without
> row 14 is whole; the retired list is exactly {14}); G2 a modder's row 14 is an ordinary store (in
> `AModderCanAddABuildingInDataAlone`); G3 `HouseCapacityOnAnyRowButTheHouseIsRefused`; G4
> `ASettledFamilyWithNoPaintIsUnhousedAndTheVillageSaysSo` (the latch set with nowhere to build, cleared when the paint
> comes back); G5 format 7 (`AFormatFourSaveIsRefused` reddened on the bump — the natural red, 1); G6 **no golden moved**,
> written down as the point: both hash blocks were sparse; G7 `ARetiredIdHasNoRowAndSaysSo`. **8 mutants, 42 reds, one
> zero found and closed:** the retired list also exempting id 8 scored **zero** against G1 as first written — the
> missing-id guard's line strike of `"id": 8,` takes the trade with id 8 as well, so the jobs validator refuses first and
> a widened exemption changes no verdict — closed by G1 asserting the retired list is exactly {14}: **1**; nothing retired (the shipped catalogue
> refused) **17** (every catalogue guard in scope, G1, G3, G7 among them); the fixture row storing nothing **19** (every footprint and tile-finder guard, and G2);
> the `house_capacity` clause never firing **1**; the latch never set **1**; the latch never cleared **1**; `NameOf`
> dereferencing the empty slot **1** (`NullReferenceException` where `ArgumentOutOfRangeException` was promised).
> ⚠️ The strip's and the `cards:` probe's `Has` guards are the view's: no mutant in the suite can see them, and the
> probe is their check (D571 ran it both ways — a sixth bar cell ran the bar 72px under the right column, so the count
> went on the households line).
>
> ⭐ **~~Commit 2 (D566) — `LonghouseTests` (12).~~** 18 mutants, 28 reds, no zeros — three found and closed (the pairing rule is checked on the seeker and on the candidate and either check masked a mutant of the other, so `NobodyLodgingPartners` is posed from both sides; the larder's hash was invisible to a save round trip, so `TheLonghousesLarderIsInTheFingerprint` compares two villages). Found while building: a pose that gave the fixture's
> builders two seasons mended the posed ruin before the assertion (the stamp is now asked of `ConditionRules` for the
> very next turn); and the winters' half-seasons put a four-year stamp past *ruin* at once — a stamp set by arithmetic
> is a claim about the rule.

**Commit 3 — `RefoundTests`:** nothing for the floor years; the four arrive on a spring turn; founders marked, names
new; standing houses taken, names kept; the cart restocked (and raised again when gone); stores kept; ruins close on time
while empty and no repair site is raised; repairs raised at the first turn after; the hall owed on the last of them when
never given, never twice; the empty-village banner still passing (`ColdStartTests` stays green); hash/save.

> ⭐ **Commit 3 (D567) — `RefoundTests` (12).** 18 mutants, 52 reds, no zeros — two found and closed (a ghost's surname reused scored zero against the pool of sixty, so `TheRefoundersTakeNamesNoHouseholdEverHeld` poses a pool of four over five seeds; the count's hash was invisible to a save round trip, so `TheRefoundingCountIsInTheFingerprint` clears it and compares). Found while building: three guards that let a village die — the Phase 0 villager, a starving village, a valley with no land — met a re-founding; the Phase 0 fixture switches it off like the knock, and the two village guards say in a line why theirs is off.

Mutants to count (each must redden something): the knock a tick early / late; the floor ignored; the hash replaced by an
`Rng` draw; a surname reused; the deadline off by a season; `ArrivedAtTick` left out of `MostEverAlive`; a lodger's meal
from the wrong larder; a lodged villager pairing; move-out skipped; `TendWhatStands` still gated on the living; a repair
raised in an empty valley; a second hall; a field left out of the hash or the save.

---

## 10. Definition of Done

- [x] Joe's four calls answered (D563).
- [x] §8 measured before any number is typed into `data/sim.config.json`; §8.6 on the build: the unanswered path is
      guarded byte for byte (`AVillageHashesAsBeforeUntilItsFirstKnock`), and the settle and re-founding paths through the
      sim's own calls are `NomadTests` / `RefoundTests` — the harness's posed arrivals stand as the measurement.
- [x] §9's guards; mutants listed with their reds; any zero kept and written down — all three commits (§9).
- [x] Goldens moved once, in commit 1, proven by the floor at 0.
- [◐] The four checks (CLAUDE.md) on every commit: suite, view build read, probe (`nomads:` ✅, bar height 151, `done.`),
      goldens diffed — **commit 1: 1661 / 0 / 5 of 1666 (7m01); view 0 warnings; probe 84 lines, no ⛔; six goldens.
      Commit 2: 1673 / 0 / 5 of 1678 (6m20), with the two guards added after that run green (13 / 13); view 0 warnings;
      probe 84 lines, no ⛔; no golden moved. Commit 3: 1692 / 0 / 5 of 1697 (5m34); view 0 warnings; probe 84 lines,
      no ⛔; no golden moved. Note 4 (D573): 1686 / 0 / 5 of 1691 (8m37); view 0 warnings; probe 86 lines, no ⛔,
      `walk-in:` / `arrival:` / `arrived:` ✅, bar height 151, `done.`; no golden moved, no test touched.**
- [x] `DESIGN.md` §4 (Phase 6, the milestone map), §5 (the nomads entry), §6, §7; `town-hall.md`, `names-and-birthdays.md`,
      `morale.md`, `content-inventory.md`, `footprints.md`; `HANDOFF.md`; this status line made true — in the same
      commit as the code.
- [ ] Played by Joe: a new village to the first knock (~Year 10) — **the band walking in from the valley's edge at 1×
      with chevrons overhead, the moment arriving as the last of them does (D573; pause mid-walk freezes them; a save
      made after loads with nobody walking)**, the family roofless at the camp
      and a house marked in the paint within days, the *N unhoused* count going amber when the paint is full; the Nomads
      tick on the villagers bar (off: nobody comes) and the new-game row (D570); a village left to die and found again a
      few years on. ~~The huddle, the card's two buttons, the longhouse~~ — gone (D571, D572).

## 11. ⭐ A greeting settles them at once (D1223) — Joe's walk

Joe: *"the click interaction on the speech bubble seems to lag? and it should also be interactive/accessible when then game is
paused (i.e., the player can click the bubble and trigger the notification and accept it)"*. `WelcomeTheBand` only marked the
band greeted; the settle waited for the next tick in `WalkTheBandIn` — up to a tick and a half of wall-clock at 0.75 ticks a
second, and never while paused, so a click on a paused village did nothing he could see. Now a greeting at the camp settles
them in the same call (`SettleAndTell`), paused or not, and the moment comes with it. **Guard:**
`NomadWalkInTests.InAtTheCampTheyWaitToBeGreetedAndAGreetingSettlesThem` (settled on the click, no step between).

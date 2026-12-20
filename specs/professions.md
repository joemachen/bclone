# Spec: Professions — the shape every job shares

**Decisions:** **D107** (this document), and the ones it settles. Neighbours: D14, D29, D30,
D43, D51, D62, D63, D64, D66, D84, D86, D87, D102–D106.
**Status:** ⚠️ **Alignment document; the table in §4 is current as of 2026-11-14 (D744; first made true D640)** — the doc truth pass
added five trades that had shipped without a row (farmer, quarrier, miner, herdsman, merchant) and corrected the
forester, the smith's tools, the tailor and the market worker. Before that it was current as of D391. It had
called the fisher and the hunter *"new"* for a fortnight after both shipped (D288, D291) — the
D159 lie, caught while the smith's row was added. §6.1's *"blocked"* was corrected 2026-08-28.
Nothing else here is built except where the table says so.

---

## 1. Why this exists

Joe, 2026-08-07, listing nine roles: *"Before we proceed, I want to make sure we're aligned on
how the roles will work in general. This is not an exhaustive list."*

**It is not a feature request, it is a shape.** Five professions exist today and were each built
on their own terms; nine are coming and three of them are new kinds of thing (a building sited
by terrain, a producer with a local buffer, a processing chain fed by an animal). **Writing the
shared shape down once is what stops the tenth profession being a tenth special case** — and
this codebase has a standing record of what that costs: `StoreKind` ran to five instalments
before anybody named the seam (D76).

This document is the model. Each profession still gets its own spec when its slice comes up.

---

## 2. Which pillars this serves

- **§2.2 villagers as agents.** A profession is a livelihood somebody holds, not a slot. The
  player says *how many*; the sim still says *who* (D51, D62, D106 — all three halves of that
  rule already exist).
- **§1.1 legibility.** One shape means one set of sentences. *"Nobody works here"*, *"nothing to
  work with"*, *"the ground is still being cleared"* should read the same at every hut.
- **§1.6 traceable over clever.** Nine near-identical buildings beat nine bespoke ones.

---

## 3. ⭐ The shared shape

**Every profession is the same five things.** Where a role needs a sixth, that is the
interesting part of its slice and it gets argued there.

| # | The part | What it means | Machinery |
|---|---|---|---|
| 1 | **A `JobKind`** | The work itself. Append-only — the enum is hashed by position (`Workplace.cs:38`). | exists |
| 2 | **A building the player places** | Its hut. Gives the job a position, a catchment and a name — *"a building is a livelihood the player sited"* (D84). | exists (`BuildingKind`, `Mark`, `Complete`) |
| 3 | **Seats** | `Capacity`, staffed per-building (D104) or village-wide (D106). | exists |
| 4 | **A local store with a stated cap** | Output accumulates at the hut, then is carried to a village store. | ✅ **Alive on the farm (D162); still dead everywhere else — see §5** |
| 5 | **A destination for its output** | Food → granary, materials → warehouse. Asked by good, never by building (D76). | exists (`StoreForTheLoad`) |

Optional sixth parts, each already with a precedent:

- **Owned ground** — a painted area belonging to the building, priced in workers (D86, `ZoneMap`
  work ground). The forester has it; the gatherer and hunter probably want it.
- **A placement condition** — *must be beside water*, *must be in forest*. **No precedent in
  code:** `CanBuildAt` (`SimWorld.cs:1196`) has no adjacency concept and never branches on kind.
  `buildings-plan.md:130` wants terrain to bite this way (the mill is *"one building, sited by
  terrain"*), and `tech-tree.md:83` attaches a condition: **an unavailable branch must be stated
  at map selection, not discovered in year thirty.**
- **A mode toggle** — the forester's plant/harvest. New UI concept; sim side is a field.

### 3.0 ⭐ Staffing: one number per profession, two views of it (D109)

**Joe:** *"Global professions panel and per-building should be linked. Staffing changes made in
the global professions panel should also be made automatically in the related buildings…
So each building has a 'workers associated with this building' number and a 'global workers in
this profession' number."*

There is **one** number per profession. The panel and the building show it from two ends.

**⭐ And it lands the same call (D396).** A number typed on the panel or on a building's card used
to wait for the next slack pass (`labour_slack_ticks`, 60 — up to fifteen days), which Joe's QA
pass read as the sim ignoring him. `SetJobLimit` and `SetStaffing` run
`LabourAllocator.TakeUpSlack` themselves when they change anything — the pass the death rule (D47)
already runs off-cadence — so the seat fills or the surplus is shed before a tick is stepped.
Still a ceiling, not a summons (D146). Guards: `LabourCadenceTests.TheVillageObeysTheSameCall`,
`AWorkplacesNumberLandsTheSameCall`; no golden moved.

**⭐ A trade the village has not learned has no row (D460).** Joe: *"The professions that are
'unlocked' shouldn't show in the professions menu until they are unlocked — don't want to spoil the
surprise."* A row (glyph, name, stepper) shows when its `works_at` building is offered on the build
bar — the bar's own question (`Main.EarnedYet`, latched from `SimWorld.IsUnlocked`), so the two
cannot disagree, asked when the table is built and whenever the strip refreshes, never per frame.
Today that hides the **smith** (50 iron dug), the **quarrier** (stone dug by hand) and the **miner**
(the smith's first iron tool); the gates are monotonic, so a row appears once and stays. Probe:
`trades:`.

**⭐ Nothing the village has not learned is offered anywhere (D502, B7).** Joe, after D460: *"villager
work dropdown shouldn't spoil unlockable professions … same with storage. iron tools are unlocked
later, and shouldn't be storable in the cart (or any storage building) yet. same with stock limits."*
D460 hid only the panel's rows. **✅ Built (D502):**
- **Trades.** The villager card's *Always …* dropdown offers a trade only when its row would show
  (`Main.TradeKnown` — the same `EarnedYet(works_at)` the panel asks). It is refilled when a gate
  flips, never per frame (`_knownGeneration`, bumped in `RefreshTheStrip`). A trade the villager is
  already kept on always shows — a pin is never hidden from the person it binds.
- **Goods.** One rule in the sim, `SimWorld.KnowsOf(Goods)`: a good is known unless it is **forged**
  (`forged_from` non-empty) and **the smithy is not yet unlocked** — except **the tool the founders'
  cart carries** (`Goods.Tools` while `cart_tools > 0`), known from the start. Today that hides
  exactly *iron tools* until the smithy gift (50 iron dug), when they become makeable; a modded forged
  good hides the same way with no new line. The view caches it per good (`Main.GoodKnown`) where the
  latches flip, and asks it in **every store's goods rows, a market's *Keeps up to*, the stock limits
  panel and the bar's *more ▾***. ⚠️ **A store holding a good always shows it** — legibility over
  surprise: a row is hidden for being unknown only while the store holds none of it.
- A limit already set on a hidden good (a starting limit) still applies; its row appears with its
  number when the good is learned.
Guard `ForgedGoodsAreUnknownUntilTheSmithy` (`TechTreeTests`, 2 reds of 2); probe `spoilers:` (5 reds of 6 — ⚠️ a market's *Keeps up to* scores zero: no probe poses a market; the pin exception is unguarded too).

**⚠️ The panel's warnings (D367, D374).** A row shows ` ⚠` on its name, coloured, with the sentence
as a tooltip — never a notes column, and the name is a fixed 110 px so the ⚠ cannot widen the
table. Two sentences exist: *"you asked for N, the village wants none — why"* (needs the player to
have typed a number) and *"needs N, build another X"* — **only when a building of the trade is
standing and under-seated** (`LabourQuota.TotalCapacityFor(kind) > 0`, sites excluded). Joe, at
tick 0 with nothing built: *"those alerts should only show if there is an existing building that
isn't staffed."* `Needed` is what the village would want if seats were free; without a seat it is
a wish, not a warning. Probe: `professions:`. **And for the food trades (D375) it is the
shortfall after the store and the rungs above** — zero when `TheVillageWantsMoreFood()` is false,
else hunter: every mouth, fisher: what the lodges leave, forager: what the lodges and the huts
leave — never *mouths ÷ one gatherer* (Joe, with 2,006 food: *"needs 3 foragers? wtf?"*). Guard:
`AFedVillageNeedsNoMoreGatherers`.

| The player does | What happens |
|---|---|
| Sets **2 builders** globally, one hut exists | both go to that hut |
| Sets **2 builders** globally, two huts exist | one each — round-robin, capped by each hut's `Capacity` |
| Removes the worker from hut 2 | it moves to hut 1 if hut 1 has room; **the global holds**. Only if no hut of that kind has room does the global drop |
| Adds a worker at a hut | the global **rises** by one |
| Fills a hut to its max | more of that profession needs another hut. `Capacity` is the per-hut max |

**⭐ And there is no "let the village decide" any more (D109, Joe).** Every workplace carries an
explicit number. A finished building arrives at **0** and does nothing until the player staffs
it. The founders arrive as laborers.
**⛔ A loaded village keeps its numbers (D745).** The panel's rows are seeded from `JobLimits` — 0 only where nothing
has been asked yet (a founding) — because every load reloads the scene and rebuilds the panel, and a row seeded at a flat
0 wrote it back over every trade the save held (Joe: *"reloading a save sets all professions to 0"*). The save always
held them (`job_limits`); only the view threw them away. Probe `professions kept:`.

- **Joe's reason is debuggability, not fidelity:** *"I think manual for now will make debugging
  the core game easier."* A village that only moves when the player moves it has one source of
  truth for who is working; today there are two and they argue (D103 is that argument).
- **`LabourQuota`'s derived demand survives as advice, not as a decision.** It still computes
  what the village *would* want and the panel still shows it — *"the village suggests 3"* — which
  is §1.1 working: the game explains itself and the player decides. It simply no longer binds.
- **It makes D103 moot rather than solved.** Building was unreachable because it was funded from
  leftover hands; now it is funded because the player said so.
- **⚠️ It is explicitly provisional.** Joe: *"can we go with full manual now and re-evaluate how
  to integrate 'let the village decide' in a later phase?"* Auto-staffing is deferred, not
  refused. Nothing here should make it hard to put back — which is why the derived demand stays
  alive rather than being deleted.

**When a worker dies or ages out** (Joe): a laborer takes the empty seat if one is free.
**If none is,** the building's number *and* the profession's global number drop by one, and the
timeline says so — *"X, the woodcutter, died and no laborer was available to replace them."*
Silence there would be a profession quietly draining away, which is the untraceable outcome
§1.1 forbids.

**⚠️ The cost, named: the two guards that have caught the most now decay by design.** The
12-seed × 200-year arm and the 300-year acceptance run both play themselves. An unattended
village grows, never adds gatherers, and starves — correctly.

**✅ Joe has declined a scripted player for now** — *"I'll debug manually for now. We can script
a player later if we want."* So those runs are **re-pointed rather than replaced**: they stop
asserting *"still standing at 300 years"* and start asserting something true about a village
nobody is managing — that it decays gracefully, that nothing throws, that the log explains it.
**The long-horizon net is genuinely thinner until a player is scripted**, and that is accepted
rather than overlooked. D34, D79 and D89 were each caught by exactly these runs.

### 3.0a ⭐ When the numbers ask for more people than there are (D1329)

**Joe:** *"Yes, food first"*, to: fill the food trades first, then take workers from the biggest of the other trades, so none is left empty
while another is full; and say the two figures on the professions panel, plainly. **Built, `LabourQuota.Shortage.cs`.**

The + button refuses a number past the able adults, but people die afterwards. His Elderwood asked for 71 of 56, and seats are given out
smallest number first (`KindsByScarcity`), so its six farmers and six builders were nobody for years (D1328). The rule, worked out where the
numbers are decided, so the sum never passes the hands:

1. **The food trades are filled first:** farmer, fisher, hunter, forager. What *makes* food better (mill, oven, dairy, smokehouse) is not one.
2. **The other trades give up one person at a time, always the biggest of them,** down to one each. Where two are as big, the first to give up
   is the last in `KindsInOrder` (the marketer, the teacher, the priest …), but for the **builder**, who gives up after every one but the woodcutter.
3. **Shorter still,** they give up their last one in the same order; then the food trades come down to one each, the biggest first; the
   **woodcutter's last hand goes after that**, because a fed village with no firewood freezes; then the food trades' last.
4. **Nobody the player keeps on a trade is shared away** (the villager card's *Always …*): another trade gives up the hand.
5. **The player's numbers are never changed.** The day there are people enough, every one is obeyed again. A trade with no number of its own
   (no row in the game leaves one so) waits behind every number that was typed. A village left to decide never asks too much: nothing runs for it.

**What the player sees.** *Able adults: 56 · 71 asked for* at the head of the panel, the second figure only while it is the larger, its tooltip
the rule in three sentences; ⛔ no mark and no colour (D379). A row's tooltip: *Asked for: 6 · 2 working — people enough for 2*, or *nobody to
spare for it*. An empty building's card: *Nobody is posted here — your numbers ask for more people than there are.* And nobody let go, or passed
over for a nearer place, is told the village has all it needs of a trade that is short.

A number counts here for no more than its seats. Guards: `LabourShortageTests` (15 cases), `MarketStandTests.AShortageThatLeavesNoMarketerLeavesNoKeeper`,
probe `asked for:`.

### 3.1 Laborer is not one of them

**A laborer is the absence of a job, and that is load-bearing** (D66). `Villager.IsLaborer` is a
reader — `CanWork && !HasJob` — deliberately not a `JobKind`, because a job kind names a place
and a laborer has none. Children who come of age become laborers because nothing has claimed
them yet, not because anything assigned them.

**So the panel reads laborers and does not set them** (D106), and — measured — the way to *make*
laborers is to cap the gatherers, because the quota's last act is *everyone still spare forages*.

What laborers do: **clear painted ground** (D87, built), **tidy goods left lying about** (D96,
built), and **carry materials from stores to construction sites** (D93 — ⛔ specced, built and
reverted three times, killing the village each time).

---

## 4. The roles

Joe's list, with what is true today. **Status is about the code, not the design.**

| Role | Building | Placement needs | Produces → goes to | Local store | Status |
|---|---|---|---|---|---|
| **Laborer** | none, by design | — | clears & hauls | — | ✅ clearing, tidying. ⛔ carry-to-site (D93) |
| **Builder** | builder's hut | — | raises buildings; later roads, bridges, fences | — | ✅ **hut built (D110)**. Free and instant; seats derived; a site is an errand, not a seat |
| **Forester** | forester's hut | owned ground | logs → warehouse | 50 logs | ✅ **BUILT** (D86, D96); tends its marked ground (D384) |
| **Farmer** | farmhouse | painted fields | wheat → farm store → granary | 100 (`farm_store_cap`) | ✅ **BUILT** (D162, `crops-and-orchards.md`); rests at the steading (D513) |
| **Quarrier** | quarry | **by a stone seam** (claims it, D613) | stone → warehouse | — | ✅ **BUILT** (D438, `quarry.md`) — learned from 200 stone dug by hand (D500) |
| **Miner** | iron mine | **by an iron seam** (claims it, D613) | iron → warehouse | — | ✅ **BUILT** (D450, `iron-mine.md`) — learned from the smith's first iron tool |
| **Herder** (*herdsman* until D1294) | barn | a pasture (fenced, §0.2) | cattle → meat, leather; cuts and carries hay | — | ✅ **BUILT** (D593, `livestock.md`) — animals come only by trade |
| **Merchant** | trading post | **on the river bank** | carries goods to and from the boat | 800 | ✅ **BUILT** (D594, `trade.md`; named D591) |
| **Woodcutter** | woodcutter's hut | — | firewood → warehouse | 50 firewood | ✅ built. Local store new. |
| **Forager** | forager's hut | forest nearby | food → granary | 100 food | ✅ **BUILT** (D112–D130). Forage sites retired; named "forager" since D188/D240. §6.1 below is spent |
| **Fisher** | fishing hut | **beside water** | fish → granary | 840 (three casts) | ✅ **BUILT** (D282–D288, `fishing.md`) |
| **Hunter** | hunter's lodge | **woods within reach** | meat → granary; leather → warehouse | 2,700 | ✅ **BUILT** (D291–D293, `hunting.md`; in the woods since D384) |
| **Smith** | smithy | — | iron + firewood → tools → warehouse | — | ✅ **BUILT** (D391, `tools-and-the-smith.md`) — every hands-on trade wears the tools; builders, herdsmen and laborers too once a smithy stands (D617); never the carriers (marketer, merchant) |
| **Miller** | mill | — | wheat → flour → warehouse | 200 flour (a limit) | ✅ **BUILT** (D522, `food-chain.md`) — learned by reaping wheat; never grinds while the village is hungry |
| **Baker** | bakery | — | flour + a firing of firewood → bread → granary | 1,000 bread (a limit) | ✅ **BUILT** (D522) — learned with the mill (D523); the oven lit once a stint, never with the winter's firewood |
| **Tailor** | tailor's shop | — | leather → clothing → warehouse | 50 to begin with (D697, Joe: *"unlocked items should start at 50 by default"*; the tailor sews toward every adult + a year's wear) | ✅ built, played and merged (D659–D667); two leather a coat; `clothing.md` |
| **Carpenter** | workshop | — | logs → handcarts → warehouse, the founders' cart or the pile (never the market) | 50 to begin with (D697; ⭐ **10 since D1292**, `economy-review.md` F12; the carpenter makes one a household and a spare, then stops; the panel's `handcarts` row is Joe's ceiling) | ✅ built, played and merged (D678–D684, `workshop-and-the-carpenter.md`); ten logs a cart; learned by felling 1,500 logs (D682); a tool wears a use a make; ranked after the tailor |
| **Market worker** | market | — | stocks the market; households shop there (no home deliveries since D372) | 8,000 (D612) | ✅ built (D14, D36, D372) — named *marketer*, plural *traders* (D188, D591) |

**Not exhaustive** (Joe). *(Since then the brewer, the teacher and the herbalist are trades in the code — `content-inventory.md` Part A counts all 22; D1220, Phase 6's gate.)* `buildings-plan.md §4` carries the fuller catalogue — brewer, teacher,
physician, cleric (the blacksmith is the smith above, D391; the quarry worker shipped as the
**quarrier**, D438; the herdsman and the miner are rows above) — and each lands on §3's
shape or argues why not.

### 4.1 New goods

`Goods` is append-only (`StoreBuilding.cs:176`). This model needs **`Leather`** and
**`Clothing`**, both materials, both accepted by the warehouse.

**Fish and meat are `Goods.Food`, not goods of their own** (Joe). *(No longer: fish is `Goods.Fish` and meat a good row of its own — `content-inventory.md` Part A. Read this paragraph as the call as it stood until D1220, Phase 6's gate.)* Nothing yet distinguishes them
mechanically, `food-catalog.md §7` warns explicitly against building a recipe tree, and appending
`Goods.Fish` later is safe. **The cost of the other choice is what settled it:** every reader of
*how much food has the village got* — `TotalFood`, the birth gate, the quota, stock limits,
granary capacity — would have to ask a capability question instead of naming a good. That is
D76's seam, on the one axis where the whole economy is derived.

---

## 5. The local store, and what it changes

**`Workplace.Store` already exists, is uncapped, and is completely dead** — nothing in the sim
ever writes to it. Its own comment describes *"the buffer at the point of production (D30)"*,
which was never wired up: producers carry output straight to a `StoreBuilding`. The panel has a
branch for it that can never be true.

> **✅ IT IS ALIVE (D162), on the farm rather than on the forester — see §11.2.** Joe's call:
> `farm_store_cap: 100`, in data. **The panel branch that "can never be true" now renders**, and
> it was looked at rather than trusted: a farm says how much of its own harvest it is holding
> *and out of how much*, because the buffer filling up is exactly what makes the farmer's walk
> get longer. Everything else still gets the uncapped default and is still as dead as it was.
>
> ⚠️ **The one that mattered was the deposit, not the capacity.** `Stockpile.Add` returns what
> it actually took and the new path reads it — not reading it is D96 (17,451 food out of the
> world) and D144 one path over — and what will not fit stays in the arms and walks on to a
> store rather than going on the ground, because a full buffer is a longer walk and not a
> village with nowhere to put things.

Wiring it up is the first real slice of this model, and it means:

1. `Workplace.Store` becomes `{ get; init; }` so a capacity can be set, matching
   `StoreBuilding.Store`.
2. A producer deposits into its hut, and hauls to a village store when the buffer fills or the
   day ends.
3. **⚠️ The numbers are content, not derivation.** 50 / 50 / 100 / 100 / 50 / 50 are Joe's, and
   D16's derive-don't-type rule does not bite because nothing in `VillageEconomy` depends on a
   buffer's size — the same class as `cart_capacity`. **A hut's SEATS are a different matter and
   must be derived**: `woodcutter_hut_capacity` is the recorded case where yields were
   re-derived and capacities were not, and thirty-six people froze.
4. **It is already counted as supply.** `SimWorld.AllStores()` includes workplace stores, so
   `TotalFood`/`TotalLogs` will start seeing hut buffers the moment anything lands in one. That
   is correct — a hut is reachable — but it moves the goldens and is the thing to measure.

---

## 6. What is blocked, and by what

### 6.1 ~~⛔ The gatherer's hut waits for natural regrowth (Joe)~~ — ✅ SPENT, annotated 2026-08-28

> ✅ **BOTH REASONS ARE SPENT, AND THE SECTION IS KEPT FOR ITS REASONING RATHER THAN ITS VERDICT.**
> Natural regrowth shipped, forage sites were retired in step C, the forager's hut is built and
> staffed, and **the 7-tile anchor this section is built on came down in D120** — a home beyond it
> is *"a family the village feeds less well, not one it refuses to house."* ⭐ **The argument below
> was right and is why the ordering happened**; only the *"blocked"* conclusion has expired.
> *(§6.2 beside it was struck through correctly at the time; this one was missed for a phase.)*

Two reasons, and the second is the harder one.

**It removes the anchor the whole economy is derived from.** `MaxHomeToWorkTiles` is
`forage_site_ring_tiles + 2 × site_jitter_tiles` = 7 (`VillageEconomy.cs:172`), and everything
hangs off it: `RoundTripTicks` → `TripsPerYear` → `RequiredGatherYield` (which *is*
`gather_yield: 46`), and `MaxHomeToVillageTiles` → the timber and firewood budgets → granary
capacity → the population ceiling. Player-placed huts have no ring radius. **This is DESIGN.md
§6's "7-tile bound — the biggest payoff on the board and the largest re-derivation."**

**And *no forest, no food* is a starvation trap while the valley cannot come back.** The harvest
brush can clear every tree; natural regrowth is not built. A player who clears their woods would
lose their food supply with no way to restore it — **the one genuinely uncozy state §0.1 rules
out**, and precisely what D88 promoted natural regrowth above planting to prevent.

**So: natural regrowth first, then the gatherer's hut**, and the re-derivation gets its own
session. Map-placed forage sites stay until then.

### 6.2 ~~⛔ The forester plants only once it is earned~~ — ✅ OVERTURNED (Joe, 2026-08-08)

> **⚠️ SUPERSEDED. Planting ships ungated** (`specs/forests-and-gathering.md`, D112). Asked
> directly what should become of §2.7's node if planting arrives early, Joe chose *planting
> ships, node gets new content.*
>
> **What moved it is that the gatherer's hut made planting load-bearing.** Once food comes from
> the trees in a hut's ring and the thickets are gone, **a felled ring is a village with no
> food** — so the recovery has to exist before the pressure does. That is §0.1's *recoverable by
> design*, and it is the same argument D88 made when it promoted natural regrowth above planting;
> with planting ungated, **planting is the recovery** and regrowth becomes optional rather than
> load-bearing.
>
> **The cost, taken on purpose:** §2.7 names *"log a forest for two generations → managed
> forestry"* as its headline unlock-by-doing example, and planting is what that node unlocked.
> §2.7 is otherwise unbuilt, so the tech tree currently has **no designed content left**. The
> node survives with different content — faster growth, larger rings, planting off your own
> ground.
>
> The original reasoning is kept below, because it is what the change had to answer.

### 6.2 ⛔ The forester plants only once it is earned (Joe)

The hut can fell and tend its ground from day one. **Planting stays gated behind the
managed-forestry node**, which is D43's loop and §2.7's headline example of unlock-by-doing:
*log a stand for two generations → managed forestry*. Removing any part of that loop breaks it —
you may only fell what you paint, over-clearing is a visible mistake, natural regrowth makes it
survivable, and planting makes it recoverable *on purpose*.

**The plant toggle therefore ships greyed, with the reason on it.** A control that is visible and
explains why it is unavailable is legible; one that appears from nowhere two generations later is
not.

### 6.3 ~~⛔ Tailor waits for leather~~ — ✅ CLOSED: leather has come from hunting since D291; the tailor is in build (D659)

*The paragraph below is history. Its "blocked twice over" stopped being true at D291, its "no-op" was re-measured as a small
real effect in D533, and Joe unparked clothing in D656. `clothing.md` is the live spec.*

`clothing.md` is blocked twice over: its inputs need a production tier that does not exist, and
clothing's payoff was **measured as a no-op** — 0% of winter is spent working outdoors, so a
perfectly clothed village is 300 years of identical numbers. **The hunter changes that**, because
hunting is a non-livestock leather source (`food-catalog.md:53`) — so hunter before tailor, and
clothing's own spec needs rewriting around a reason rather than an unlock.

### 6.4 ~~⛔ Laborers carrying to sites is the thrice-reverted one~~ — ✅ CLOSED, AND THE ANSWER IS NO (Joe, D135)

D93. Three attempts, all dying at 0 alive / 4 frozen. The cause was measured and is not the
wiring: **it inserts a hop** into a chain that had sixty ticks of slack. There is more slack now
(~112 ticks) so it may well survive — but it is attempt four and wants the cold-start ticks
measured before and after.

**⭐ There will be no attempt four.** Joe settled it as a rule rather than as a tuning question:
*"let's make builders 100% responsible for transporting construction material to the
construction site. Laborers only bring materials to the storage building."*

So the division is now stated, and it is the one the code already had:

| leg | who | ends at |
|---|---|---|
| world → store | **laborer** — felling painted ground, tidying heaps, hauling | a store, always |
| store → site | **builder**, and nobody else | the construction site |

`WorkTheSite` has exactly one caller, gated on `JobKind.Builder`, and it is the only way into
`FetchingMaterials` or `Building`. That is what makes the rule enforceable by inspection rather
than by measurement, and it is why D93's fourth attempt is not worth taking: the thing it kept
trying to add is the thing Joe has now ruled out.

**A builder with nothing to fetch and nothing to build harvests instead of idling** — Joe's
*"if there are no materials available, the builder should harvest materials and take them to
storage"*. **Painted ground only, confirmed by Joe.** D87 is his own rule that the brush is the
only way a tree comes down, and a builder felling unpainted woodland to unblock itself would be
the one actor in the game allowed to reshape the valley uninstructed.

**And the queue governs materials, not labour (D135).** A builder who cannot advance the head of
the queue works the next site that *can* be advanced, rather than standing beside one waiting for
timber that does not exist. Fetching still serves the head, so the player's priority still decides
where scarce logs go — which is the half of D102 that must not be lost.

---

## 7. Build order

Each step leaves the suite green and is measured against the cold start's five ticks.

1. **The builder's hut** — Joe's call. Builders are the one job with no building at all, and
   D103's starvation is the live complaint. Its own plan is written.
   - ✅ **The hut and sites-as-errands are in (D110).** It is **free and instant** on cleared
     ground like the pile, its **seats are derived** (`VillageEconomy.BuilderHutCapacity` — the
     hands left once the village has fed and heated itself, eight on both configs), and
     `construction_site_capacity` is deleted rather than zeroed. **There is no fallback: no
     hut, nothing is raised**, and the village says so the first time something is marked with
     nobody to raise it — because the alternative is the silent stall D93 forbids.
   - **The queue is what decides which site the crew walks to**, so D102's *player before
     village* survives as marking order (D104/D105) and the reorder controls still move hands.
   - **⚠️ `Workplace.IsSite` is the seam this created**, and it wants watching as §5's local
     store lands: a workplace that nobody can be posted to is a new shape, and seven readers
     plus four test guards had to learn about it in one slice.
   - ⏳ Still to come in this slice: buildings finishing at **0 workers** with founders arriving
     as laborers, §3.0's linked staffing, then the unstaffed alert and `Demolish(Workplace)`.
2. **The local store** — ✅ **BUILT (D162)**, and ⚠️ **RE-AIMED (D161, Joe).** It was to be proved *"on the forester and
   woodcutter, the two professions that already exist"*. It is proved on **the farm** instead
   (`crops-and-orchards.md §3.1`, Phase 2's last slice), because Joe's call gives the farmhouse a
   100-unit cap and a harvest is the case that actually needs a buffer: reaping is bursty, the
   granary is across the village, and an armful-at-a-time farmer is D10's problem inverted. The
   forester and woodcutter inherit the pattern once it works there. **Corrected here rather than
   left to disagree with the other spec — that is D159's whole lesson.**
3. **The fisherman** — the cleanest new profession, and the one that proves terrain-conditioned
   placement without touching the food derivation.
4. **The forester's hut** — its ground and worker-pricing are already built (C3c).
5. **Natural regrowth**, then **the gatherer's hut** and the 7-tile re-derivation.
6. **The hunter**, then **the tailor**.

---

## 8. Failure modes to design against

- **A tenth special case.** The reason this document exists.
- **A profession whose demand is discontinuous.** `clothing.md:158`: a job that is wanted in
  bursts *"is not a livelihood anybody holds"* — the trap `LoggersWanted` fell into (D22). Every
  new role must answer *what does this person do on an ordinary Tuesday?*
- **An optional food source the economy comes to depend on.** `livestock.md:93`: *"An optional
  source the economy depends on is not optional; it is a mandatory source with a brush."* Fish
  and meat are slack on top of the food equation, never terms in it.
- **A terrain gate discovered late.** `tech-tree.md:83`. If a valley has no water, the player
  learns that when they choose it.
- **Silent stalls.** Every hut says why it is idle. `BehaviorSystem` already has the sentences;
  a new role that does not write one is not finished.
- **Store lookups multiplying.** `buildings-plan.md:246` asks how many stores a village can have
  before nearest-store lookups become the cost. Nine local buffers is the first real test.

---

## 9. How this is tested

Not a slice, so no guards of its own. What it commits future slices to:

1. **A new profession moves no golden until somebody places its building.** The D86 pattern —
   the transition's first step is provably a no-op, which is what makes the next ones safe.
2. **The cold-start five ticks** (builder funded / logs delivered / hut standing / staffed /
   first firewood, against winter at t360) are measured before and after every slice here.
3. **The eleven-seed arm** (`MapGenerationTests.EverySeedProducesAValleyAVillageSurvivesIn`)
   is the guard that catches a change which helps ten villages and kills one — D103's case.
4. **Each slice's own spec** carries its guards. This document carries none.

---

## 10. Definition of Done

Alignment, so: **this document current, and D107 in `DESIGN.md` §7.** The build order in §7 is
the commitment; each slice's Definition of Done is its own.

## Joe's play notes, 2026-11-21 (D816)

- **The two counts side by side** (note 3): *Able adults: n* beside *Laborers: n*, and *"Laborers are the spare hands:
  clearing ground, hauling and tidying, and nobody's trade yet."* is the laborers' tooltip, no longer a caption.
- **The top bar counts no laborers** (note 5): it is here, beside what it is one of. ✅ *"maybe children / in school"* — Joe:
  *"Yes, add it"* (D817): a *students* cell (*in school* until D818 — Joe: *"rename 'in school' to 'students'"*) beside *children*, where the laborers' was, counting the children at a
  school now (`Villager.IsPupil`); the bar keeps five headcounts and its width (probe `bars:`, `laborers:`).
- **The village roster holds still when sorted** (note 4): each column is as wide as its title with the ▾, whichever is
  sorted — measured before the fix, the roster's minimum width was 187 sorted by name and 174 by age or trade. Probe
  line `roster sort:`.
- **The roster's titles, again** (D818, Joe after playing D816: *"the village panel headings still move around/resize"*,
  two screenshots — *Age ▾* hovered wrapped onto two lines). A hovered title is drawn in its own box, with margins (12,
  measured) the plain one has not: each column is now as wide as its marked title in the **widest** of the three boxes, and
  8 px of air so the mark does not touch the next title. **Every column reads from the left**, the age with the name and
  the trade (Joe: *"left align the age number column like trade and name are as strings"*; it was right-aligned, a
  table's habit for numbers). Probe `roster sort:` measures every title against the widest box, apart from the code.

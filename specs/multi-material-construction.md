# Spec: Multi-material construction — a building can ask for more than one thing

> Status: **✅ BUILT (D213 → D215, 2026-08-25), in four commits: the machinery as a provable
> no-op, the store prices, the huts on Joe's call, then the stone taken back out of the cart.** · ✅ **§4.1, builders spread across the queue (Joe, 2026-10-17), BUILT (D602)** · ✅ **§4.2, a builder's load goes to the site first and is never fetched twice (Joe's Ravenscar, 2026-12-16), BUILT (D1264) and merged into `main` (D1268), pushed** · ✅ **§3.4, the woodcutter's hut free of stone, every cabin after the founders' own 6 stone (Joe's Thornfield, 2026-12-10), BUILT (D1133–D1134) on `slice/builders-and-firewood`, merged into `main` at Joe's word (D1135, `4f855cc3`) and pushed (D1136)** *(read "unmerged" until D1220, Phase 6's gate)* Owner: Joe + Claude Code · Pillar: `DESIGN.md §3` (data-driven), `§2.3`
> (systemic pressure traceable to a player decision) · Format per `METHODOLOGY.md §2`.
>
> Neighbours: `content-inventory.md` **finding 2** (which scheduled this),
> `goods-catalog.md §4.0` (the carried-load fix that made stone reachable at all),
> `stock-limits-and-laborers.md` (the ceiling on how much stone the village takes),
> `buildings-plan.md §4.2–4.3` (the mason's yard and the civic tier this unblocks).
>
> *(Read "not pushed" until D1282: every commit above is on `origin/main`, which reached `9d170821` on 2026-12-17.)*

---

## 1. Goal

**Let a building cost more than one material**, because every tier of content the project has
written down assumes it and none of it could exist against one slot.

Joe, 2026-08-25: *"as a basic, stone should be used for construction in addition to logs."*

`BuildingRecipe` was `(int Logs, int WorkTicks)` — **one material slot, for the whole
catalogue** — while `TECH-EXAMPLE.md` prices all 45 of Joe's buildings in **two to four goods**,
from *"10 Wood, 10 Cut Stone"* on the first well to *"80 Stone, 50 Planks, 20 Iron"* on the town
hall. `content-inventory.md` finding 2 closed the question in D206's own words: **no longer a
question, only a schedule.**

---

## 2. The shape

```
MaterialCost   (Goods, int Amount)

BuildingRecipe
  Materials    IReadOnlyList<MaterialCost>   sorted by good id, zeros dropped
  WorkTicks    int
  Of(goods)    int                           0 for a good it does not want
  TotalMaterials
  Describe(catalogue) → "40 logs and 10 stone"
```

**A list of pairs rather than an array indexed by good**, and the reason is stated so it is not
"tidied" later: a building costs one to four materials against a catalogue of up to 62 goods, so
a per-good array is almost entirely zeros — and it would have to be sized from *the run's* goods
catalogue, which `BuildingRecipe.For(kind, config)` does not have and should not need.

⭐ **Sorted by good id and carrying no zeros**, so iteration is deterministic (D5's ordering rule,
one type over) and *a building priced at zero stone has exactly the recipe it had before any of
this existed* — which is what let the machinery ship as a no-op.

`ConstructionSite` counts deliveries **parallel to the recipe's own list**: a site can only ever
receive what its recipe asks for, so the recipe's ordering is the natural index.

⛔ **A good the site never asked for is refused rather than swallowed**, so the load stays in the
carrier's arms and walks back to a store — D96's conservation rule, which a second material makes
reachable for the first time.

---

## 3. ⭐⭐ Which buildings pay, and it was measured rather than chosen

**Everything the player marks pays. The two free buildings and the house do not.**

| Building | Logs | Stone | Why |
|---|---|---|---|
| Granary | 40 | **10** | The player marks it. A durable civic store — `buildings-plan.md` lists *"stone granary"* under the civic tier |
| Warehouse | 30 | **8** | Same |
| Market | 35 | **10** | Same |
| Gatherer's / woodcutter's / forester's hut, farmhouse | 25 | **3** | Joe, D214: *"a nominal amount"*. One seam tile is 12 stone, so clearing a single rock buys four huts *(9 since D439; ⚠️ **the woodcutter's 0 since D1134**, §3.4)* |
| Home | 30 | **0** | ⛔⛔ The one building the **village** decides to raise (D42). A stone price here gates growth on a resource an unattended valley never gathers *(⚠️ **6 since D1134**, Joe's call with that gate put to him, §3.4)* |
| Pile, builder's hut | 0 | 0 | Free, and must stay free (D96, D108) — the circle |
| **The founders' cart** | — | **nothing** | ⛔ Joe, D215: *"only food and tools"* — see §3.2 |

### 3.1 ⚠️⚠️ The measurement that was wrong, and why it is recorded rather than deleted

The first probe said pricing the huts took the founding from **24 alive to 7**, and that number
decided the original split. **It was wrong, and instructively so:** it ran *before*
`SimWorld.NextSiteToServe` existed, so what it measured was §4's **starved-head stall** — a site
blocked on stone freezing every site behind it — and not the price at all.

Re-measured on the fixed build, fifty years of the shipped opening:

| hut stone | seam painted | alive @50y | huts standing | sites unfinished |
|---|---|---|---|---|
| 0 | — | 24 | 2 gatherer, 2 woodcutter | 0 |
| **3** | no | **24** | 1 gatherer, 1 woodcutter | 2 |
| **3** | yes | 24 | 2 gatherer, 2 woodcutter | 0 |
| 5 | no | 24 | 1 gatherer, 1 woodcutter | 2 |

**Full population either way.** The cost of never painting a seam is that the village builds
*fewer huts* — a legible, recoverable pressure rather than a death.

⭐ **A number is only as good as the build it was taken on.** This is the same lesson D179 records
about the suite's own runtime: *the horizons everybody suspected were never the problem.*

### 3.2 ⛔⛔ The cold start bricked — and the first fix for it was wrong

On the **real** cold start (`founding_buildings: false`) the founders have no stone, and the two
huts they eat and heat out of cannot be paid for: **0 alive, 4 frozen, not one berry ever reaching
a store.** The §3.1 re-measurement missed it because it ran on a **warm start**, which already has
its huts and has **no cart at all** — *the fixture and the shipped opening are two different games*
(METHODOLOGY §3, arriving through a starting condition rather than a config key).

**The first answer was `cart_stone: 12` — founders arriving with a pile of stone — and Joe threw it
out:**

> *"There should already be stone on the map for the user to ask the laborers to harvest. I don't
> want stone in the cart. Only food and tools."*

⚠️⚠️ **He was right, and the reason it was ever proposed is the part worth keeping: a unit was
misread.** The probe measuring *"how far is the nearest reachable stone"* reported **120** on every
seed and it was read as **120 tiles** — so the seams looked unreachable. `TravelCostField.Cost`
returns **cost units** and `BaseTileCost` is **10**: the real answer is **twelve tiles**, on every
seed, and `MapGenerator` says so out loud — *"STONE NEAR, IRON FAR… a valley whose ore sits in the
far woods plays differently from one where it is on the doorstep"* — with `stone_seam_ring_tiles`
set to **14**.

**The founding was never short of stone. The test fixture simply never painted a seam.** ⭐ *A
number in the wrong unit bought a starting resource the game did not need* — the same shape as
§3.1, where a probe measured a stall and was read as measuring a price. **Two corrections in one
slice, both of them a measurement believed too quickly.**

✅ **So the opening paints a seam**, exactly as it already paints trees, and the cart carries food
and tools and nothing else.

**The safety property, stated as the test that holds it:** a granary the village cannot pay for
**waits**, the settlement carries on out of its pile, and the site says what it is short of.
`DESIGN.md §0.1` — *the challenge is in the planning, never in the punishment*, and a mistake must
never be unrecoverable before it was understood.

### 3.3 ⛔⛔ And painting the seam was not enough: nearest-first never walks to a rock

**Painting it changed almost nothing**, and the measurement is the finding:

| the opening paints | seams cleared in 5y | stone in store | firewood | alive |
|---|---|---|---|---|
| a seam, **no trees** | 4 of 4 | 48 | 0 | 0 *(no timber — they froze)* |
| a seam **and trees** | **1 of 4** | **0** | 0 | **0** |

`NearestHarvest` takes the **cheapest painted tile**, the village paints its trees on its doorstep,
and **the wood grows back** (D126) — so there is always something nearer than a fourteen-tile ring,
for ever. The huts that needed three stone stayed sites and everybody froze.

✅ **What a building is waiting on comes before what is merely nearest.** This is
`NextFootprintToClear`'s exception one good over, and **its comment had already written the
reason** — *"nearest-first never gets to it"*.

- ⚠️ **Only when nothing in store can serve it.** If a warehouse already holds the stone, a builder
  fetches it and this is not clearing work at all. The rule is *"the village cannot otherwise get
  this"*, not *"a site wants this"* — the latter would send laborers to the rock every time a
  granary was marked.
- **Still cheapest-first among its own kind**, so the village goes to the *closest* rock.

**Measured after:** a seam and trees both painted → **4 of 4 cleared, 42 stone, 119 firewood, and
the village alive.**

### 3.4 ⭐ Joe's Thornfield: the woodcutter's hut pays no stone, and every cabin after the founders' own pays 6 (D1133–D1134)

**Joe, 2026-12-10, from a fresh valley:** *"the builders build the homes before they build the woodcutters hut and
villagers die from the cold because there isnt firewood in time ... despite the woodcutters hut being #1 in the build
queue. that doesnt make sense."*

**What happened, read from his save and his game log** (`thornfield-rye-copse-22`, his folder untouched): the hut was
first in the queue and was served first — its builder carried all 25 logs to it on Day 8 of summer. It also wanted **9
stone, and nothing in the valley held any**: the founders carry none (D215) and the game said so once, on Day 1 of summer.
§4's rule (D213) then sent the builder to what he *could* advance — the two houses, logs only. Stone first reached a
store on Day 25 of summer, six ticks after he had fetched the second house's logs; he finished that house first (D453),
then the hut on **Day 23 of fall**. It stood empty until the next labour pass (Day 1 of winter, `labour-allocation.md
§4d`), and the first firewood was split on Day 13 of winter. Four of five froze on Days 16–17, two of them walking home
with 43 firewood each.

**⛔ §3.1's safety sentence was false for this one hut.** *"A founding that never paints a seam builds fewer huts — a
legible, recoverable pressure rather than a death"* holds for every hut but the woodcutter's: it is the village's only
fire, so without it the founders freeze in their first winter.

**Joe's calls** (*"1&2, and make starter homes cost 5-10 stone each"*, then *"All cabins 6 stone"*, then — shown the
granary below — *"Founders' two homes free, every later cabin 6."*):

| Building | Logs | Stone | |
|---|---|---|---|
| Woodcutter's hut | 25 | **0** | `woodcutter_hut_stone`, split from `hut_stone` (which the tailor's shop keeps at 9) |
| Home (the cabin) | 30 | **6** | `home_stone` — one rock tile buys two |
| …the founders' own | 30 | **0** | `founders_homes_free`: the first home of each founding household (ids 1 to `starting_households`) that has never had one (`SimWorld.IsAFoundersFirstHome`). A founders' home the player pulls down is free again when marked anew — it is still theirs |

and a building that stands is worked the same day (`labour-allocation.md §4d`). `VillageEconomy.PileCapacity` reads the
woodcutter's price now, not `hut_stone`, and the founders' rule for its house (its sentence is *"a house and a woodcutter's
hut"*, and that house is a founders').

**⚠️ The cabin's price is a growth gate, and it was put to him before he chose:** a valley with no stone by winter has no
roof. He first chose it for every cabin. **Built that way, D105's freeze came back** (`HousesAreBuiltTests`' granary guard,
Joe's own old bug): the opening paints four rock tiles, ~48 stone, and a granary marked a month in (30), the forager's hut (9)
and two cabins (12) want 51. On nine seeds, the founders froze in **4 of the 6 valleys that live in every arm** (three lost all
four) with every cabin at 6, and in **none** with the cabins free. Put back to him, he chose the founders' two free.

⚠️ **Later cabins still compete for stone, by design.** `ShippedConfigTests`' century paints exactly the rock its four
marked buildings cost; with later cabins at 6 the houses took it first and seed 12345's second warehouse never stood. The
guard is posed with cabins free (`home_stone` 0, D955's rule, like its fever) — an unattended valley paints no rock for
houses; a player sees *"waiting for N stone and the village has none in store"* (§3.2) and paints more.

**Measured before building** (`tools/harness/ZzBuildersFirewood.cs`, the shipped opening of `ColdStartTests`, seeds 1–16
and 12345, ten years; the rock painted at the founding, on Day 20 of summer as in Thornfield, or never):

| arm | hut stands (median tick) | first firewood before winter | lost in Year 1 | cold, Y1 | alive, Y10 |
|---|---|---|---|---|---|
| as shipped, rock at the founding | 131 | 15 / 17 | 3 | 12 | 135 |
| as shipped, rock on Day 20 of summer | **288** | 14 / 17 | 3 | 12 | 135 |
| as shipped, no rock | never (3 / 17 stand) | 3 / 17 | **13** | 63 | 15 |
| hut free + same-day work, rock at the founding | **93** | 15 / 17 | 3 | 12 | 134 |
| hut free + same-day work, rock on Day 20 of summer | 103 | 15 / 17 | 3 | 12 | 133 |
| hut free + same-day work, no rock | 103 | 15 / 17 | **3** | 12 | 38 *(starved: no forager's hut)* |
| **all three, every cabin 6 (his first call), rock at the founding** | 93 | 15 / 17 | **5** | 20 | 134 |
| **all three, rock on Day 20 of summer** | 103 | 15 / 17 | 4 | 16 | 132 |
| **all three, no rock** | 103 | 15 / 17 | **15** | 60 | 18 |
| ✅ **as shipped since D1134 (the founders' two free), rock at the founding** | 93 | 15 / 17 | 3 | 12 | 134 |
| ✅ **as shipped since D1134, rock on Day 20 of summer** | 103 | 15 / 17 | 3 | 12 | 133 |
| ✅ **as shipped since D1134, no rock** | 103 | 15 / 17 | 3 | 12 | 38 |

**As shipped, every line equals the cabins-free arm's** (re-measured on the built code, `final` in the harness): the founders'
homes pay nothing, and no unattended valley here marked a later cabin inside ten years. The three valleys lost in every arm (seeds 3, 7, 8) are the harness's own — no tree felled, or no roof raised by an
unattended opening (D515, *a harness is not a player*). **Where the rock is painted late, the median valley's hut stands on
tick 103 against 288, and its first firewood is split on Day 29 of spring rather than Day 21 of fall** (tick 114 against 322). The cabin's price costs **two more valleys of 17** even with the
rock painted at the founding — seed 13: the first tile's 12 stone went 9 to the forager's hut, every spare hand was then
foraging, and the founders' first house stood at 3 of 6 stone into winter — and **twelve more** where no rock is ever
painted. Over **fifty years** (rock at the founding) it is level: 99 alive against 90, 139 cold against 135, 2 of 70
households roofless at the end.

**Guards** (`BuildersAndFirewoodTests`): the prices, in the data and the defaults; the founders' two sites free of stone and
the next couple's at 6; the hut standing in a valley that has dug no stone; Thornfield posed — the hut marked first, the rock
painted on Day 20 of summer — standing before either house (before: 292 against 145); a building worked the tick after it
stands; a village saved as its hut stood loading to the same hash. `StoneCostsTests` re-posed on Joe's call: the
woodcutter's hut left *"costs less than a rock tile"* and the house left *"pays no stone"*. **Red-checked** (D326): the
founders paying → 3 red (the prices, the founders' sites, the granary guard); the pass on its cadence → 2; the hut at 9 → 3.
⚠️ The save/load guard goes red only because nobody holds the seat — its hash half has no mutant of its own (zero, written
down). `VillageFixtures` sets `home_stone` 0: its unattended village paints no rock, so its houses would stop at the
founders' and every long guard on it would measure a village that stopped growing.

---

## 4. ⛔⛔ What it surfaced: D135's bug, arriving through a second material

**The most important thing in this slice, and it was not in the plan.**

D135 gave a builder somewhere to go when the head of the build queue was starved — *"the builder
shouldn't just sit at the building waiting"* — and the question it asked, `NextBuildableSite`,
only ever answers with a site that **already has every material** and is merely short of *work*.

**That was nearly always true while timber was the only material**, because the village makes logs:
a starved head was rare and short-lived. **Stone is made by nothing** until the player paints a
seam, so *"the head wants something the village has not got"* became the **normal** state of a
fresh village — and the head then blocked every site behind it for ever.

Measured before the fix:

- a played founding: **0 alive, 4 frozen, no house ever built**
- a century of the shipped village asked to build four things: **0 alive**, four sites queued,
  **116 logs in store**

**The houses were affordable the whole time and nobody could reach them.**

✅ **`SimWorld.NextSiteToServe()`** walks the same queue order and answers *the first site a
builder can actually advance* — everything delivered, or short of something the village actually
holds.

- ⚠️ **The queue is not reordered**, which is D102's line and it holds. The head gets first
  refusal whenever it can be advanced at all; only an otherwise-idle builder's time moves.
- ⭐ **Asked by `WorkTheSite` and `LoadMaterials` both**, so the site somebody walks to a store for
  and the site they carry the load back to cannot disagree — D157's rule that two orderings over
  one list is the shape of half the bugs in this project.
- ✅ **A site already begun and paid for is finished first (D453).** `SimWorld.BegunSiteWithWhatItNeeds`
  — every material delivered and at least a tick of work in it — is where an empty-handed builder
  goes before fetching for anything else, and `LabourQuota` keeps **one** spare hand for it when
  `free / 2` would round the builders to nobody (never over the food gate). Begun, not merely
  stocked: a builder kept for any stocked site would fetch for the head for ever, which is D103's
  narrowing that killed seed 11. It moves no timber, so the queue above still decides where
  materials go. Measured: a fed four-hand village left a warehouse at 43 of 45 work for two years;
  D420's 55 villages read level (484 → 480 alive, 106 → 103 starved, 40 of 55 identical). Guards
  in `HousesAreBuiltTests` (the quota, the behaviour and the food gate, each posed alone).

### 4.1 ✅ Builders spread across the queue — Joe's call, 2026-10-17 (D602)

> Joe, playing D599: *"despite having 3 builders, it takes a long time (months!) for a builder to start building after
> a building blueprint/ghost is placed."*

**Why (found on his Year-70 save, D600):** every builder served the head (D108's *"the whole crew works the front of
the queue"*), so his nine sites went up **one at a time** — the last 415 ticks after it was marked — while the stores
held the timber for all of them. Joe's call: **spread across sites**.

**The rule.** A builder deciding serves **the first site in queue order that no other builder is serving**
(`SimWorld.NextSiteToServe(builder)`), of the sites D213 already lets them serve (ground clear, reachable, and either
paid for or short of something a store holds). When every such site has a builder, they double up as before — the
head first. **The head stays first**: the first builder to decide takes it, and a builder further back moves up the
moment a site ahead loses its builder.

**⚠️ D102's line holds — scarce materials still go where the queue points.** A site behind others is served only when
the stores hold **what every reachable site ahead of it still owes of the good it next wants** (their whole recipes,
not an armful) **and its own share on top** — a site half-paid with the last spare log only sits there while its
builder doubles back. Short of that, its builder doubles up at the front. The head itself is D213's: anything of what
it wants in store will do. So spreading spends only surplus: a village
with timber for three houses raises three at once; a village with timber for one raises the first, as it always did.

**Who serves what is a fact, not a guess.** `Villager.ServingSiteId` is set whenever a builder chooses (to clear its
ground, carry to it, fetch for it or work it) and cleared when they find nothing; saved, and hashed sparsely (villager
tag 7). A builder counts as serving only while alive and seated at a builder's hut. **`LoadMaterials` loads for the site
the builder set out for** — not a fresh ask — so the store trip and the delivery cannot disagree (D157), even while
other builders' choices move under them. ⛔ **Not an index:** the served set is gathered from the villagers each time a
builder decides — a handful of builders over a handful of sites, never per tick or per frame.

**Unchanged:** the D138 ground-clearing for the head (now skipped when another builder is already on it), D453's
begun-site-first, D135's starved-head fallback.

**Guarded by** `BuilderSpreadTests` — two builders, two affordable sites: the second is begun before the first stands;
the head is taken first; a site behind a head that would eat the last of the timber is not served.

### 4.2 ✅ The goods in a builder's arms — Joe's Ravenscar, 2026-12-16 (D1264)

> Joe, on the write-up of his Year-36 Ravenscar (`ravenscar-builders-mason.md`): *"All five, as recommended."*

**Why (measured on his save, a year from Spring Y36):** two builders spent 39 % of their time carrying to sites, 30 % walking
to the one warehouse that held the village's logs and stone, and 8 % on family errands. Two of those errands were the bug:

- **A — a loaded builder sent home.** `LoadMaterials` ends Idle, and every errand of the house in `Decide` came before the
  builder's branch. Evley loaded 9 logs for the market and was sent on her family's food fetch with them in her arms; the
  market's logs took 31 days. ⭐ **Now a builder at their hut carrying something the site they serve still wants works the
  sites first** (`TryCarryToTheSite`), after only the works' cart and illness. An armful the site does not want is no such reason.
  ⚠️ **Which site is still `WorkTheSite`'s — the queue's (D157), not the errand's:** sending them to the site they set out for
  let a load fetched for a site behind the head jump it, and `MovingASiteToTheFrontIsWhatTheVillageBuildsFirst` read
  *"warehouse first"*.
- **B — two builders fetched the same logs.** With every site served, the second doubles up at the head (§4.1) and asked
  `NextMaterialWanted`, which counts only what has been *delivered*: both fetched cottage #173's 22 logs, and the second 22 were
  walked back over 11 days. ⭐ **Now a builder fetches what the site still owes once the arms on their way to it are counted**
  (`SimWorld.StillOwed`, `NextMaterialOwed`: its shortfall, less what every living villager serving it carries), in recipe
  order; and with everything on its way, the day goes to a site that can be worked (`NextBuildableSite`) or the errands below.
  `LoadMaterials` asks the same question at the store, so two who set off together come back with the logs and the stone.

⛔ **Not an index** — a pass over the villagers where a builder decides or loads, as §4.1's served set is.

**Guarded by** `BuildersAndYardTests` — a loaded builder goes to the site, not the family's fetch; an armful the site does not
want does not; a second builder loads stone, not the logs on their way; nothing is fetched for a site whose every good is coming.

---

## 5. Slices

### ✅ Slice 1 — the machinery, as a provable no-op

`MaterialCost`, the new `BuildingRecipe`, per-good delivery on `ConstructionSite`, a builder that
fetches whatever the site is next short of, delivery of everything in their arms the site wants,
and refunds of every material on demolition and abandonment.

⭐ **Every stone key shipped at `0`, and every golden was byte-identical.** D82's shape, and the
reason it says *"the refactor moved nothing, and that is what made it safe to build on"* — the
balance change that followed could not hide inside it.

### ✅ Slice 2 — the prices, and the stall they exposed

The three stores priced, §4's queue fix, and the guards in `StoneCostsTests`. **No golden moved
for this either**, because no golden run marks a store.

### ✅ Slice 3 — the huts, on Joe's call (D214)

Huts and the farmhouse at **3** each. ⚠️ **`AFoundingThatPaintsNoSeamStillLives` is the guard this
slice turns on** — the claim is that a nominal price costs the village *buildings* and never its
life.

### ✅ Slice 4 — the stone comes off the map, not out of the cart (D215)

`cart_stone` deleted; **the opening paints a seam** (four tiles ≈ 48 stone, against the 6 the two
huts cost); and §3.3's priority rule, without which painting it achieved nothing.

**No golden moved for any of the four**, and the reason stays checkable: every golden village is a
warm start with its huts already standing, and none of them has a site waiting on a material no
store holds. *Silent about what they do not reach, loud about what they do* (D157, D162).

---

## 6. ⛔ Failure modes

| Failure | Guard |
|---|---|
| **A cost that cannot be paid ends a run** | `StoneCostsTests.AStoreWithNoStoneWaitsRatherThanKillingTheVillage` — the site waits, the village lives, the note says what is missing |
| **A blocked site starves the queue** | §4. `NextSiteToServe`, and the founding numbers above are the anti-vacuity |
| **The refusal is silent** | Every site writes what it is short of, by name, through `DescribeWhatIsMissing` — METHODOLOGY §4 |
| **A cost nobody can ever pay** | ⚠️ **Open.** Nothing validates at load that a priced good has a source. Stone does (the brush); a future *"20 planks"* would not |
| **Two vocabularies for one building** | The village log, the inspector and the map ring all read `Recipe.Describe` / `TotalMaterials` — D148 and D188's finding |
| **A material is destroyed at the door** | `Deliver` refuses a good the recipe never asked for and returns what it took; the remainder stays in the arms (D96) |

---

## 7. Determinism

- **Integer only** (D2), and materials are sorted by **good id** so two runs iterate identically.
- **Nothing new is hashed.** A site's delivered counts are derived from the recipe and the goods
  that were carried — both already hashed — and the goldens were byte-identical across slice 1,
  which is the evidence rather than the claim.

---

## 8. ⚠️ Still open

1. **One config key per (building, good) is a stopgop and is recorded as one.** 45 buildings × 4
   materials is not a flat key list. **`BuildingKind` becoming a row** is the real answer and is
   its own axis — `content-inventory.md` finding 1, `goods-catalog.md §9`.
2. ~~**Nothing dresses stone.**~~ ✅ **Answered by 7H (D1255, `materials.md`): the mason's yard dresses it** into cut stone (or
   splits it into slate), and the church and the manor are priced in it. `TECH-EXAMPLE.md` prices ~15 buildings in *Cut Stone*; 7H
   re-priced two (call 5) — the rest wait on a call of Joe's. *(Was: "the quarry extracts; nothing dresses." Raw `Goods.Stone`
   was the material.)*
3. **No load-time validation that a priced good is obtainable.** See §6. ⭐ **Half answered by 7H (D1255, call 6):** a building
   priced in a good the village does not make yet cannot be marked, and the bar says which good and its maker's own reason
   (`WhyNotYet` reads the recipe); a site the village raises by itself — a home, a house's rebuild, a fire's rebuild, the chapel's
   church — is priced with each unmade good's `until_made` stand-in (planks are logs; cut stone, bricks and slate are stone), so
   it never waits on a good nobody makes. Still no check at *load* that a modder's good has any maker.
4. ~~**Should the huts pay?**~~ ✅ **Answered by Joe, D214: yes, a nominal amount.** 3 each, and
   the stone comes off the map (D215) — see §3.1 and §3.2 for the two measurements that had to be
   re-taken, and §3.3 for the priority rule that made a painted seam actually get worked.
5. ⚠️ **§3.3 changes what laborers prioritise, and it is worth watching in play.** A village with a
   site waiting on an unobtainable good will send its spare hands past nearer work to get it. That
   is the intent, but it is a real change to where people walk.

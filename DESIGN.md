# DESIGN.md — Working Design Document

> This is the single source of truth for the project. Read it fully before writing code.
> It is a **living document**: update the Progress Tracker and Decisions Log as work proceeds.
> If a request conflicts with the Non-Negotiables below, **stop and flag it** rather than silently implementing it.

---

## 0. What this is

A generational village-builder / survival-sim — a ground-up spiritual successor to *Banished*. You start with a handful of exiled travelers and grow a town across generations, managing food, warmth, tools, labor, and knowledge against a world that pushes back. No combat. No traditional "win." The game is watching a lineage survive.

The design intent, in one line: **vanilla Banished tells resource stories ("the winter killed 34 people"); this game tells people stories ("old Mabel trained her granddaughter as herbalist before the fever took her, and that's the only reason the town survived the plague year").** Every system exists to serve that shift.

**And the core loop, in Joe's words (2026-08-01), because it was missing and its absence was costing us** — see D62:

> *"Every winter isn't going to be crazy difficult once the user gets the hang of how much food they need to produce (regardless of source). Then it becomes about **maintaining the production pipeline while scaling the village and unlocking new tech**."*

**Winter is a rhythm the player learns, not a recurring crisis.** That sentence settles a question three specs have circled and none has answered: how hard winter is *supposed* to be. The answer is that its difficulty is a phase the player passes through, and what the game is about afterwards is the pipeline, the scaling and the tech. Systems that make winter permanently dangerous are working against this; systems that make the pipeline richer are working for it.

### 0.1 The niche, in Joe's words (2026-08-02) — the lens every plan goes through

> **"A cozy, but challenging village builder and management sim."**

**Both words are load-bearing and they pull against each other, which is the point.** Recorded
here rather than in §1 because it is not a seventh non-negotiable — it is the **lens**: the
question to ask of a feature once it already satisfies §1. *Does this make the game cosier, or
merely easier? Does it make it more challenging, or merely crueller?*

**Where they pull apart is failure**, and the resolution this game has already been reaching
for without naming it:

- **The challenge is in the planning, never in the punishment.** You lose *villagers*, not
  *runs*. A mistake should cost you a generation of progress and be visible on the map — never
  end the game, and never be unrecoverable before you understood it.
- **⭐ Legibility is what lets it be both** (§1.1), which is why that non-negotiable is first.
  A hard game you can read is absorbing; a hard game you cannot read is just unfair. Every
  time this project has chosen the traceable answer over the clever one it was buying *cozy*
  without spending *challenging*.
- **No anxiety mechanics.** No twitch, no timers you must be present for, no punishment for
  stepping away — §1.2 already says this and the niche is why it matters commercially as well
  as artistically.
- **Recoverable by design.** `building-placement.md §12.6` is the model: *natural regrowth is
  what makes over-clearing survivable rather than terminal.* **That interaction is the niche in
  one sentence** — the mistake is real, visible and expensive, and the valley forgives you
  slowly. Anything that can strand a player with no way back is the wrong shape, and where such
  a state exists today the fix is a priority rather than a nicety.

**What it argues for in the current work:** deposits that run out are *challenging* and the
forester's hut is the *cozy* answer to them (D84, D86) — the pressure and its remedy shipping
close together, rather than a pressure that sits unanswered for a phase. It also argues for
**natural regrowth landing sooner than planting**, since a valley cleared with no way back is
the one genuinely uncozy state this design can currently produce.

**What it argues against:** difficulty added by taking information away, by making the player
watch the clock, or by killing a village for something it could not have seen coming. All three
are already refused by §1 — the niche is the reason they stay refused when a system is tempting.

---

## 1. Non-Negotiables (the soul — do not break these)

These are constraints on *every* feature. If a proposed system violates one, it's the wrong design.

1. **Legibility above all.** The player must always be able to trace *why* something happened. When the town dies, they understand the causal chain. New systems must stay traceable — no hidden black-box outcomes.
2. **Meditative pace.** Slow, calm, low-micro. No twitch mechanics. Systems should reduce babysitting, not add it.
3. **No combat.** The pressure is environmental, systemic, and social — never military.
4. **Stories come from people, not spreadsheets.** Villagers are agents with histories, not fungible labor units. Emergent narrative is the goal.
5. **Generational time is the core loop**, not a side feature. Aging, inheritance, and knowledge transfer are load-bearing.
6. **Slow and traceable > clever and opaque.** When in doubt, choose the version the player can read off the screen.

---

## 2. Design Pillars (the systems)

Each pillar has a one-line thesis, the mechanic, and the failure mode to design against.

### 2.1 Villagers as agents (skill + knowledge transfer)
- **Thesis:** A villager is an agent with a growing, *transferable* skill — not a headcount.
- **Mechanic:** Skill grows with time-on-task. A farmer with 20 years in the fields is meaningfully better than a fresh laborer. Crucially, that skill **dies with the person unless an elder apprentices a youth.** Losing an old master is losing knowledge, not just labor.
- **Ties into:** the tech tree (2.7) — knowledge literally lives in people.
- **Failure mode:** punishing the player for losses they couldn't foresee. Knowledge-at-risk must be **visible and actionable** (see 2.7).

### 2.2 Smart labor (no manual building assignment)
- **Thesis:** Stop slotting N workers into a building and teleporting their brains there.
- **Mechanic:** Workplaces have a **labor demand**. Villagers take jobs by proximity, skill, and household, driven by **policy** rather than per-building micromanagement.
  - **⚠️ The catchment radius is deleted (D120, Joe: *"get rid of the ring and the distance restrictions"*).** It was the second half of that sentence for six phases: past ten tiles you could not hold a job, full stop. **Distance still decides who works where** — the allocator sorts every hand in the village by travel cost, so the nearest are claimed first — but it no longer *refuses*.
- **Kills:** the villager who walks across the map for one log. **Still killed, by a different mechanism**: it used to be forbidden and is now *unattractive and legible*. Cost-first means nobody walks past nearer work, and a walk that eats the working day says so on the villager (`Villager.CommuteNote`). **That is the trade D112 made — a fence you cannot see, for a consequence you can.**
- **Distribution is a job, not a slider.** ✅ **Built** (D14, D36). A **manned market** moves goods from the stores to households below target, and is the only thing in the game that can reach a dead family's larder. The automatic sharing policies that stood in for it are deleted (D30). A marketer produces nothing — the promise is that switching the market off costs the village *convenience*, never lives, and there is a test that says so (150 years in D143's shape since D385: the village without a stall grows, and most of its dead die of old age).
- **Food comes from many kinds of work, not one patch.** Planned workplaces: **fishing huts, gathering huts, hunting huts**, and then **secondary processing** (a smokehouse, a mill — turning a raw yield into something better or longer-keeping).
  - **Named by Joe, 2026-07-27 (D39), so this stops being a gesture:** raw sources are **farming crops, herdsmen and butchering, gathering, fishing**. Above them sits the processing tier that makes them worth having — **bread baked from wheat, wine from berries, beer from wheat**. Each is a chain of the shape D29 already built once (an input consumed to make an output, a workplace that can be idle for want of stock rather than for want of a worker), which is the argument for having built that shape carefully. This is also where §2.7's "unlock by doing" gets somewhere to live: *bake enough bread across enough winters*. Two reasons this is structural rather than content. First, a catchment radius can only bind if a distant household has *something nearby* to work; with a single food source, a real catchment just starves the outskirts. Second, processing is where the tech tree (§2.7) attaches to daily life — "bake enough bread across enough winters" needs an oven someone works at. Recorded as D19; the first step is simply more than one raw food source.
- **Stock limits: the player says *how much of each good the village wants*, and production stops there** (Joe, 2026-08-01 — D62). *"The user should be able to set the max village quota before workers stop working and does laborer work, or idles (regardless of job). i.e. 200 wood, 200 firewood, 2000 food, 100 stone, 50 tools, 50 clothes."* **Not yet built, and it is the missing player-facing control the whole economy has been improvising around.**
  - **It is the same softening as D51, one axis over, and it does not touch this pillar's line.** A limit states a *goal*, not a person: the sim still chooses who by proximity, household and catchment, so every *"why is Elias at the stand?"* sentence stays true. D51 says **how many hands**; a limit says **until when**. They are two halves of one control and neither is slotting a named worker into a building.
  - **Architecturally it splits the economy in two, and the split is what keeps D16 intact.** `VillageEconomy` goes on deriving the **survival floor** — what the village must produce not to die — and the player sets the **ceiling** above it. Derived floor, player ceiling. A limit set below the floor is allowed and *warned about*, which is D43's pattern; it is a decision with a consequence, not an error.
  - **It is also the honest answer to the idle winter** that D44 and D52 spent two sessions on. The village is idle because the derived quota has nothing left to want; with limits, what it wants is what the player asked for. And **it is what gives clothing a reason without animals or trade** — a high wood or firewood target keeps loggers at the stands through winter, tree stands are open ground, and cold starts to bite. `LoggersWanted` and `WoodcuttersWanted` are exactly where it plugs in.
  - **Built over the goods list, not a fixed six.** Three goods exist today (food, logs, firewood); stone, tools and clothes are on Joe's list and none of them are built. The control has to enumerate what the game has.
- **Laborers are the villagers no job currently wants** (Joe, 2026-08-01 — D63). *"Villagers who aren't assigned to a specific job, because there are no vacancies or because the user has limited the number of workers."* Their work is **hauling** — building materials to and from stores and construction sites — and **gathering raw materials off the map**: wood, stone, iron, gold, silver, gems. **Not built.** It is the other half of the stock-limit control above: a limit is what *creates* laborers, and laborers are what stops a limit meaning "stand still". A fallback rather than a sixth job to compete for hands.
- **Softened once, deliberately (D51).** The player may say **how many** hands a workplace gets — never *who*. Proximity, household and catchment still choose the person, so every *"why is Elias at the stand?"* sentence stays true. The line this pillar holds is *slotting a named worker into a building*, not the player having an opinion about staffing levels.
- **Failure mode:** opacity. The player must be able to inspect *why* a given villager took a given job. Every assignment and every refusal writes its own reason, naming the runner-up.

### 2.3 Systemic escalating pressure (fix the dead late game)
- **Thesis:** A well-run town shouldn't plateau into "nothing left but RNG."
- **Mechanic:** Replace random events as the *primary* threat with **systemic pressures that scale with the player's own choices**: ~~soil depletion over decades~~ *(dropped, D656)*, resource radii exhausting and forcing expansion, climate drift (runs of brutal winters), disease that spreads along the social and trade network.
- **The first of those to get real machinery is forest exhaustion (D42).** Once the player paints which woods to fell, trees are a resource with a location and a finite quantity rather than a workplace with infinite yield — so a cleared valley is *visible on the map*, and it is unambiguously something the player did. That is this pillar's own test (*"every escalating problem should be back-traceable to something the player did"*) met by a mechanic rather than by intention.
- **Spoilage is not one of these** (D37, cut, and D39 confirms the conclusion). A decay timer is a tax the player answers with babysitting rather than with a decision. The winter buffer is **priced** instead — you may bank as much as you like, if you build the granaries to hold it.
- **Note:** Random events (fire, etc.) can still exist as *flavor*, but are not the main source of difficulty.
- **Failure mode:** pressure that isn't traceable to a decision. Every escalating problem should be back-traceable to something the player did.

### 2.4 Living region (you are a node, not an island)
- **Thesis:** The trading post shouldn't be a vending machine with a boat.
- **Mechanic:** A small surrounding economy — a few neighboring settlements with their own stocks and needs, prices that move, rivers and roads as real logistics. Trade is a system, not a menu.
- **✍️ Specced (D586, `specs/trade.md`), taken out of turn on Joe's pick:** three neighbours with their own stocks and needs (upriver, downriver, overland), barter by standing order on a trading post on the river bank, learned once the town hall stands; a boat every 2–3 years from either direction, sailing the river; trade and the herd built together (D61); carts that make their path as they drive (D587).
- **First named tradeable: firewood** (D29). Not yet designed — recorded here so the resource is built as a first-class thing rather than a household counter. A processed good the village makes a surplus of is a natural first export, and it means the trading post arrives with something to sell rather than needing content invented for it.
- **Failure mode:** complexity that outruns legibility. Keep the region small and readable.

### 2.5 Environment with teeth
- **Seeded map generation (planned).** The world should be *generated from a seed*, not hand-placed: terrain, the river, forest stands, forage sites, soil quality. Two consequences make this load-bearing rather than cosmetic. First, it is what makes a second playthrough a different place rather than the same place played again — which is the same argument §2.7 makes for a broad tech tree. Second, the sim is already fully seeded and deterministic, so map generation belongs to the *same* seed as everything else: quoting one number should reproduce the whole run, world included. Recorded as D18. ✅ **Built** — terrain, a wandering river, forest stands, forage sites and the founding site all come from the run's seed in a fixed draw order, and the map is in the state hash. The literal coordinates left the config and became *rules* (how many sites, how far out, how wide the river).
- **Thesis:** Seasons should have mechanical weight; terrain should matter.
- **Mechanic:** Biome variety; terrain dictates viability (river valley vs. highland vs. coast); seasons with real teeth, not just "it's colder now."
- **Where this has actually got to.** Terrain dictates viability ✅ — water is impassable and routes every walk in the game (D40/D41). Seasons have teeth ✅ — winter stops foraging, burns fuel, and kills by exposure to a place rather than by a household counter (D45/D53). **Biomes are deliberately deferred:** one valley archetype, built so a second can be added without restructuring, because *three shallow biomes are worse than one properly habitable valley*. The valley is not yet interesting enough to be worth having two of.
- **Failure mode:** difficulty that reads as arbitrary rather than environmental.

### 2.6 Desire-path roads
- **Thesis:** The player paves what the town already proved matters — they never place roads blind.
- **Mechanic:**
  - Every tile accumulates a **trample value** as agents walk it; the value **decays slowly** over time.
  - Crossing thresholds shifts the tile visually (grass → worn dirt → packed trail) and **lowers pathfinding cost**, creating a reinforcement loop.
  - Player upgrades an emerged path (dirt → gravel → cobblestone), spending resources to reinforce a route the sim has *proven* is high-traffic. Road-building becomes a **late optimization**, not an upfront chore.
  - Optional **auto-pave policy**: "auto-pave paths above X traffic," spending stockpiled stone. Gate behind a civic tier.
  - **Paving fossilizes the path:** trample value stops decaying and the pathing bonus locks in, so old roads keep pulling traffic even after the town's layout shifts. This is how an old town *feels* old — it carries the ghost of past decisions.
- **Failure modes:**
  - **Lock-in** (feedback too strong): the first route becomes a permanent superhighway even if it's dumb. Tune decay + discount; **cap the discount** so a much longer worn path never beats a short unworn one.
  - **No paths** (feedback too weak): faint everywhere, grooves nowhere. A lone forager shouldn't scar the map; daily housing↔granary churn should.
- **Critical integration:** desire paths and smart-labor catchment (2.2) **must read the same cost field**, or they'll fight. A warehouse near a worn superhighway effectively has a bigger catchment — that's a *feature*, but only if both systems share one source of truth for travel cost.

### 2.7 Knowledge-based tech tree
- **Thesis:** Progression, yes — but **not** a Civ-style menu of abstract research points. That's the exact menu-driven abstraction the rest of the design deletes. Unlocks must be diegetic and legible.
- **Three unlock mechanisms, all diegetic:**
  1. **Knowledge as currency (lives in people).** An advance is unlocked because *a person knows it.* Your master farmer develops crop rotation after 25 years. **If she dies without apprenticing someone, the node re-locks and the town can regress a tier.** The tech tree and the population pyramid become the same object.
  2. **Unlock by doing.** Practice-based advances: bake enough bread across enough winters → better oven; log a forest for two generations → managed forestry. Unlocks emerge from how the town lives, not from clicking ahead.
  3. **Civic gating by scale.** Some things (granary systems, stone infrastructure, the auto-pave policy) just require a settlement of a certain size/permanence. Population/longevity milestones unlock the *option*; knowledge or practice unlocks the *quality*.
- **~~First concrete node, arriving from D42: managed forestry.~~ ⛔ SPENT — the planting brush shipped free, and the real first content is different (annotated 2026-08-28).** ~~What the node unlocks is the **planting brush**: the ability to put trees back.~~ **D125 shipped the planting brush ungated** (`WorkMode.PlantOnly` / `FellAndPlant`) as part of forestry, for its own reasons, a phase before the tree existed — so by the time Phase 4 arrived there was nothing left for this node to unlock. `content-inventory.md` finding 7 caught it; this paragraph was not updated for a month.
  - **⭐ What actually became the first content (D225, `phase-4-the-tech-tree.md §1`): a technique that makes an EXISTING trade better**, not a gate on a building. *A master woodcutter works out how to split lumber for more cords.* The reasoning is worth keeping: 18 catalogue rows carried a knowledge flag and **none of those 18 buildings existed**, so a tree built to gate buildings would have gated almost nothing.
  - ⚠️ **The lesson, not the example:** *"the first content comes out of a system built for another reason"* was the right instinct and picked the wrong system. **A worked example in a pillar section is a hypothesis, and this one was falsified by a shipping decision nobody thought to check it against.**
- **Shape:** **broad, not tall.** Wide and branching with mutually-exclusive tradeoffs (intensive agriculture vs. forestry+trade develop down different branches). You can't have it all in one lifetime → a second playthrough is a genuinely different path, not the same climb faster. A linear climb to a final node re-creates the dead late game — avoid it.
- **Why it fits the soul:** a known technique is a **fragile inheritance** one plague year can erase — just as a paved road is a fossilized decision. Both are the town's memory made mechanical.
- **Failure mode:** re-locking on death feels unfair if unforeseeable. Apprenticeship state must be **visible and actionable** ("Mabel is 68 and the only soul who knows herbalism" = a surfaced, warned state, not a funeral surprise).

### 2.8 Contentment (why a villager stays) — promoted by Joe, D798
- **Thesis:** A village should be a place people *want* to live, not merely one they can survive in — and *"why did Otto leave?"* should have a readable answer.
- **Mechanic:** Held **per villager**, read once a season from named causes the player can act on — the home and its tier, a lit hearth, winters spent cold, the walk to work, a dry jar, a death in the family, the dead with a place to lie (W4), a tavern within reach (W3). It does **exactly two things** (D207): an unsettled villager **leaves** — warned a year first, the family going together — and an unsettled couple **waits longer for a child**. `specs/morale.md`.
- **Refused, and load-bearing:** it never slows work (§1.1's invisible multiplier) and never makes anyone sick or die sooner (§0.1's death spiral). **Leaving is a release valve**: a smaller village is easier to feed, warm and please. **Health is a separate system and shares no cause with it** (D797).
- **Faith is in, as contentment's — never a need of its own** (Joe, D1031: *"faith in (it should be a 'content' factor, not a separate thing/pill for each villager."*). A chapel's service is a **comfort**, the tavern's shape: no faith meter, no pill, no piety on the villager. What it eases and when it comes are `specs/phase7-content.md §5` — ✅ his call 1 as recommended (D1033): a chapel whose service eases **grief only**, Phase 7's first content pack (7B).
- **Failure mode:** the happiness slot machine — a bar the player maxes by building one of everything. There is no bar: a pill on the person's card (*Content / Unsettled*) and the sentence that says why.

---

## 3. Architecture

- **One world object, not an ECS** (D1089, Joe's *"§3 yes"*; until then this line read *"ECS, data-oriented"*, which the code never was). All simulation state lives in one `SimWorld`, made of plain lists of villagers, households, buildings and tiles, and split across partial files by system. Small system classes advance it in a fixed order each tick (`SimLoop`). It's deliberate for a village of tens to low hundreds: every rule traces to one place (§1.6), and one hash covers one root. Where a per-tick scan got expensive, the answer has been a kept index, not a component layout. Thousands of agents would make data-oriented layout the lever, as a design change raised first.
- **Deterministic, fixed-timestep tick loop, fully decoupled from rendering.** The renderer interpolates between ticks. Determinism buys reproducible debugging, clean saves/replays, and leaves the door open for co-op later.
  - No wall-clock time in sim logic. Seeded RNG only. No float nondeterminism in sim-critical paths (decide fixed-point vs. carefully-controlled float early — see Open Decisions).
- **Data-driven from day one.** Buildings, resources, jobs, recipes, biomes, tech nodes — all defined in **data files**, not hardcoded. 
- **First-class modding API from the start.** Banished is alive in 2026 *because of its mods.* Bake moddability in as a first principle; don't make the community reverse-engineer it. Content defined in data + documented hooks.
- **Single shared cost field** for pathfinding and labor catchment (see 2.6 integration note).

---

## 4. Build Order (do NOT build pillars in parallel)

The temptation is to build all seven pillars at once and drown. Don't. Build a spine, prove the feeling, then bolt systems onto it.

### Phase 0 — Vertical slice: one villager, one resource loop
The whole game, shrunk to a single soul. **Gather food → eat → survive a winter → age → die.** Deliver:
- Agent sim (one agent, needs, tasks)
- Deterministic fixed-timestep tick loop
- Season/time system
- A UI **legible enough to read why that one villager lived or died**

**Success test:** watching one villager live and die actually *means* something. If the spine doesn't give a chill with one villager, no amount of economy sim saves it. **Do not proceed to Phase 1 until this test passes.**

### Phase 1 — households and labour ✅ COMPLETE (2026-07-26)
Multiple agents, households, and cost-first labour allocation (§2.2). Merged to `main` via PR #2.

### Phase 2 — the village you can play ✅ COMPLETE (2026-08-22). Merged to `main` via PR #4.

> **⚠️ THIS SECTION WAS REWRITTEN BY D159, AND THE REASON IS THE POINT.** The original build
> order ran *households → environment+biomes → desire paths → skills → tech tree → systemic
> pressure → living region*, and it stopped describing the work about six weeks ago. What
> actually got built after Phase 1 is storage, markets, map generation, pathfinding, building
> placement, the cold start, the builder's hut, stock limits, forests and gathering, and two UI
> rebuilds — **none of which this list named.** The live queue had been living in §6 in a
> different order, so the project had two roadmaps that disagreed. **The vision (§1, §2) never
> moved; the roadmap stopped tracking it.** The seven-pillar arc below is still the long-run
> shape.

**What Phase 2 turned out to be:** the phase that made the village *playable* — where the
player stopped watching and started deciding. It began as *wood as fuel* (§2.5's second axis for
winter) and grew, on Joe's calls, into everything the player touches:

- **Wood as fuel and the first processing chain** (D17, D29) — logs → firewood, and a workplace
  that can be idle for want of an *input*, which every later chain inherits.
- **Goods live in buildings** (D30–D36) — granary, shed, workplace buffers, household larders,
  carried by trips people make; the manned market on top.
- **A generated valley** (D18, D40, D41) — terrain, a river that is genuinely impassable, and one
  shared cost field answering every "how far is that?" (§2.6's floor).
- **The player builds** (D38, D42, D43, D108) — placement, the residential brush, the harvest
  brush, work-ground painting, the builder's hut, a reorderable build queue.
- **The cold start** (D70–D82) — four founders, a cart, an empty valley.
- **Forests and gathering** (D112–D130, D157) — step C: the map stops handing you an economy.
- **Environment and seasons** (D44, D45, D49, D53) — thirty-day seasons, shelter and exposure.
- **The shell** (D54, D55, D113–D116, D149) — rebuilt twice, on Banished's shape.

**Definition of Done — ✅ ALL FIVE ITEMS MET (2026-08-22, D169).** Item 3 was the last one
open and it was Joe's to close, which is why it stayed open for two decisions. **What is left
between this branch and PR #4 is a merge, not a task** — and the three things Joe found while
walking it (D168) are Phase 2 polish rather than DoD items, so whether they ride in the same
PR is his call, not a gate.
1. ✅ **Crops and orchards** (`specs/crops-and-orchards.md`, D162), which **replaces** the
   seasonal yield curve in `environment-and-seasons.md §5.1` — three multipliers where this is a
   growth cycle you can watch. What makes the year real and what the granary is *for*.
   *(Orchards stay deferred to Phase 3 with the reason stated in §8 of that spec.)*
2. ✅ **A golden over a village that clears ground** (D157) — landed as `FarmGoldenTests`,
   which paints, clears, sows and reaps in one twenty-year run and is **the first guard in the
   suite that ever reaches `NearestHarvest`**.
3. ✅ **A QA playthrough against a written checklist** (METHODOLOGY §3).
   `specs/phase-2-the-village-you-can-play.md`, 45 checks in the order the game is played —
   **written, and now walked by Joe** (2026-08-22: *"I've walked the QA checklist and approved
   the document"*). D164 and D168 both refused to tick this off on *"QA checklist is good"*,
   because the document and the walk are different things and only the second is the item.
   **Asking plainly is what closed it.**
4. ✅ **The release blockers cleared** (METHODOLOGY §5) — and **clearing them turned up a third
   nobody had listed.** `VERSION` is read by the build at last and shows in the shell beside the
   seed; `export_presets.cfg` is committed and verified as far as a machine without export
   templates allows; and `setup-godot`'s **`include-templates` defaults to false**, so the
   workflow would have failed at the export step even with a perfect preset — a failure that
   could only ever have surfaced at the first `v*` tag.
5. ✅ `CHANGELOG.md`'s header reconciled with METHODOLOGY §5, which deleted the practice it still
   instructed. The accumulated `[Unreleased]` body is kept and **labelled as the partial record
   it is** — it stops at 2026-08-07 and names none of storage, markets, map generation,
   placement, the cold start, stock limits, forests, two UI rebuilds or crops.

**⚠️ What is deliberately NOT on this list: the mid-game gap.** Crops lands in this phase and is
the *rhythm* of those years, not the answer to them — see the section below. **Phase 2 does not
get to claim that problem** (Joe, D161).

*(A fresh screenshot was on this list until D160 deleted the hook that took them and withdrew the
per-version rule with it. `ss001`/`ss002` stay as the record of 2026-08-01 (void — Joe deleted both on 2026-11-14, D743).)*

### ⭐ THE MID-GAME GAP, AND WHAT ACTUALLY ANSWERS IT (D161)

Joe: *"how to keep the game interesting between stabilising the village and the first children
becoming laborers."* That window is about **twelve to sixteen years** (D156), and it is §2.3's
dead-late-game question arriving early.

**The answer is skill, not food, and the reframe is the whole of it (Joe, D161): stop treating
those years as time to *fill* and start treating them as the years the founders become worth
learning from.** That is a §2.1 statement — a farmer with twenty years in the fields is
meaningfully better, and losing them is losing knowledge — so **the fix is Phase 3, not a
content slice.**

**⚠️ Crops is the *rhythm*, not the fix, and Phase 2's Definition of Done does not claim
otherwise.** Sowing and harvesting gives the sixteen years an annual cycle and a decision each
spring, which is worth having on its own terms. It does not make a founder worth learning from.
**Do not declare this problem solved on the strength of a food system.**

**The success test is written before anything is built for it**, because Phase 0 and Phase 1 both
had one and both were how we knew when to stop: **play years 1 through 16 at normal speed,
without fast-forwarding, and want to keep watching.** It belongs to Phase 3.

### The queue after Phase 2 (D161)

*One list, in one order. This superseded §6's "Next up" when it was written; **it is itself superseded by the Master Roadmap below (D353) and is kept for how the queue emptied.**

1. ✅ **DONE — Phase 2 closed and merged to `main`** via PR #4, 2026-08-22 (D172). The rule it
   was protecting stands for next time: **a phase does not open on an unmerged branch with an
   unmet Definition of Done**; this project already has one instance of two roadmaps disagreeing
   and it cost six weeks.
2. ✅ **WRITTEN — `specs/skills-catalog.md`** (D173), docs-only on `main` per Joe. It is the
   prerequisite `tech-tree.md` silently assumed: that spec is written on top of a proficiency
   model that **does not exist in the sim**, and its load-bearing rule — *"a record preserves the
   method, not the proficiency"* — cannot be implemented against nothing. **§6 is a stated
   contract** of what Phase 4 may assume exists, and `tech-tree.md`'s header now points back at
   it so the two cannot drift.
   - **⭐ Its load-bearing decision is §3.2, and Joe settled it in D174: today's behaviour is the
     NOVICE FLOOR.** **Nobody is ever worse than today**, and mastery is headroom above. **The
     derivation is a survival floor (§2.2) and the novice is that floor**, so no derived number
     moves.
   - **⭐ Mastery is twenty years on the task, narrated in the village log when it happens**
     (D174) — and a child born in year 1 masters at thirty-two, so **mastery and the first
     grandchildren arrive together.**
   - **⭐ The founders arrive as a mix of tiers, and every villager gets a seeded rhythm at
     birth** (D175). Together they **close D28 at the opening** rather than a century later, and
     they make the four founders people rather than units. ⚠️ **They also mean the founding is no
     longer today's founding — it gets *easier*** — so `cold-start.md` is re-measured and the
     goldens move once. The floor's byte-identical guard relocates to a **posed all-novice
     village**.
   - **✅ WHAT CAN BE LOST IS SETTLED (D176), and it designed the town hall on the way.** *Mastery*
     was one word doing two jobs; split into **proficiency** (dies with the person, always),
     **technique** (the village's, and re-lockable exactly as `tech-tree.md` already says) and
     **a record of achievement** (permanent, grants nothing), the question dissolves.
     **Mastery-the-tier is not a node and cannot be taken from the village.**
   - **✅ MASTERY BITES IN PHASE 3, GATED BY NOTHING (D177)** — a later node may raise the ceiling
     further, but none permits it. **That is what keeps Phase 3 from shipping D56's shape**, and
     it makes the anti-vacuity guard writable in the phase that ships the feature.
   - **⚠️ What is left is tuning, not design** (that spec's §12): the width between novice and
     master, the founding party's composition, the tier names, and whether skill scales yield as
     well as duration. **Every one of them wants a probe before an implementation.**
3. ✅ **Per-site yield — DONE, merged to `main`** (D58, §5; `specs/per-site-yield.md`, D178).
   **Soil is regional and the farm reads it; the sowing cap asks each
   farm's own haul; the player can see the ground.** A farm ten ticks from its store went from
   **46% brought in to 96%**, and still reaps 59 tiles against a near farm's 144 — *the rot is
   gone and distance still costs*, which is both halves of D58.
   - **⛔ THIS ENTRY USED TO CALL IT *"the largest re-derivation on the board"*, AND AN AUDIT OF
     THE CODE SAYS THAT WAS WRONG.** Over half of D58 had already shipped under other names:
     **the 7-tile bound stopped being a fence in D120** (`ChooseSite` uses it as a score term —
     *"a home beyond it is a family the village feeds less well, not one it refuses to house"*),
     and **gathering has had per-site yield since D112** (`GatherYieldAt` is
     `gather_yield × wooded tiles ÷ ring tiles`). **What was actually missing is the farm, and
     the half of D58 nobody had built:** *distance costs, **and** distant sites pay better* —
     without which per-site yield is, in D58's own words, **"a tax on sprawl that buys nothing."**
   - **⭐ So the slice is *make soil real*, not a re-derivation.** Soil was already generated,
     hashed and read by nothing — laid down early on purpose so the day something read it the
     draw order would not have to move. **That foresight paid for itself.**
   - **⛔ Gathering is deliberately untouched.** It works, and reopening `gather_yield` reopens
     `MaxHomeToWorkTiles` and the fuel budget together — **D122 froze nineteen people the last
     time that chain moved, by one tile.**
   - **⚠️ It also owes the player a sentence.** D167 made the rot line mean *you over-painted* or
     *you lost a farmer*; **distance is a third cause it cannot yet say**, and a rot line the
     player cannot act on is the weather D167 spent a decision removing.
### Phase 3 — skill and apprenticeship ✅ COMPLETE (2026-08-23). Merged to `main`.

**⭐⭐ §2.1's claim is true now: skill TRANSFERS.** Proficiency accrues and is visible; **mastery
bites** (half the ticks over an action, rounded up); the founders arrive as a **master, a
journeyman and two novices** with a personal rhythm drawn at birth, **which discharged D28**; the
village says **who is about to take a trade with them**; and **a youth beside a master learns
twice as fast.** §10's anti-vacuity guard is green — masters alive after a century go **3 → 6,
4 → 8, 8 → 10** against a village that never teaches. **740 passing, 0 failing, 2 skipped of 742.**

> **⚠️ ITS DEFINITION OF DONE IS MET WITH ONE ITEM WAIVED, AND THAT IS RECORDED RATHER THAN
> QUIETLY TICKED.** METHODOLOGY §3 item 4 is *a manual QA playthrough against a written
> checklist*; Phase 2 has one (`phase-2-the-village-you-can-play.md`, 45 checks) and **Phase 3
> does not.** Joe's call, 2026-08-23: *"skip the QA playthrough and merge."*
>
> **What stands behind the merge instead**, so a future session can judge the risk rather than
> guess at it: he **played the build during the phase** and signed off the paint overlay (*"looks
> great"*), the market (*"feels good"*), the staffing cadence (*"15 feels good"*) and the run as a
> whole (*"really feels like the bones of a game"*). **The suite is green and every slice was
> red-checked.** ⛔ **What was NOT walked is the phase end-to-end against a list** — which is
> exactly the gap D164 and D168 twice refused to tick off on *"the checklist is good"*, because
> **the document and the walk are different things.** *If a Phase 3 regression ships, this is
> where it got through.*

4. **Phase 3 — skill and apprenticeship** (§2.1). Proficiency, **personal time-on-task
   (discharges D28)**, the inspector surface, the apprenticeship lever, and the anti-vacuity
   guard that a run with no apprenticeships actually loses something.
   - **✅ MASTERY BITES HERE, GATED BY NOTHING** (D177, Joe). No tech node permits it; a later
     node may raise the ceiling *further*. **This is what keeps Phase 3 from shipping D56's
     shape** — a system that accrues, is visible and changes nothing — and it is what makes the
     anti-vacuity guard writable in the phase that ships the feature.
   - **✅ MILESTONES SHIP AS LOG LINES, NOT A PANEL** (D177, Joe), gaining their collections home
     in Phase 4 with the town hall. **This resolves D176's sequencing clash** — and it is the
     better shape on its own terms: D161 deferred the panel because *"a panel three-eighths full
     for two phases reads as an unfinished feature"*, and **a log line is never
     three-eighths full.**
5. **Phase 4 — the tech tree** (§2.7). Three states, records, scriptorium, library, school, the
   knowledge screen — on a substrate that exists. **⭐ And the town hall** (D176,
   `tech-tree.md §7f`): the fourth knowledge building, holding the knowledge screen and the
   collections. **It gates the screen, not the tree.**

*Then, unsequenced and unchanged:*

- ✅ **~~Surface the overstretched warning~~ — DONE (annotated 2026-08-28).** ~~`SimWorld.IsOverstretched` is computed and used only by tests, so the player never sees it.~~ **It reaches the player**: `Main.cs` reads `world.OverstretchedNote(staffable)` into the building inspector. *The rule it invoked — a feature the player cannot reach does not exist — was applied and this line was not updated.*
- ✅ **~~Per-site yield, and retiring the 7-tile bound~~ (D58, §5) — DONE AND MERGED (D178), annotated 2026-08-28.** ~~The biggest payoff on the board and the largest re-derivation. **Left where it is deliberately.**~~ ⛔ **Queue item 3 above says so, and explicitly retracts the "largest re-derivation" phrasing as wrong** — over half of D58 had already shipped under other names. **Two bullets in one section, 67 lines apart, said opposite things.**
- ~~**Clothing** (`clothing.md`) — blocked twice over, and **livestock is both its input and its
  reason**. Joe's call whether livestock comes back off the parked list to unblock it.~~ ✅ **Unblocked by
  hunting's leather (D291, found D533), unparked by Joe (D656), ✅ BUILT, PLAYED AND MERGED (D659–D667)** — the
  Phase 5 entry below is the live one. *(This line said "blocked" for two months after it stopped being true.)*
- **Make the river matter**, with **bridges** (D40) — which need the tech tree, so it follows
  Phase 4. 🔨 **Built on `slice/bridges` (D546–D548, `specs/bridges.md`), unplayed** — see Phase 5's bridges entry.
- **Joe's notes, recorded 2026-08-15 and none of them designed yet** — a Banished-style **town
  hall** (he has more detail to give); an Animal-Crossing-style **museum**; **real-time charts**
  with 1/5/10/20-year lookbacks, gated behind the town hall; **variety** of fish, crops, trees,
  game and livestock; **nomads**. §6 has the detail. The charts are the one with an argument
  already made for them: D131, D142 and D153 were each found by plotting exactly those series in
  a throwaway, and the player has no such tool.

### ⭐⭐ TWO DIRECTIONS JOE SET ON 2026-08-16 — recorded here because chat is ephemeral

Neither is scheduled, neither is designed, and **neither is a Phase 2 concern.** They are written
down because they change what "later" looks like, and a session that does not know them will make
choices that cost more to undo than to avoid.

#### 1. ⭐ THE GAME SHOULD BE GRIDLESS — *"like the game Foundation"*

> Joe: *"ultimately i want this game to be 'gridless' in that buildings can be placed facing any
> direction, there isn't a grid map, paths aren't straight lines unless appropriate."*

**This is the largest single statement anybody has made about this project's architecture**, and
it should be treated as a direction rather than a task. What it touches, honestly:

- **`GeneratedMap` is a tile array**, and terrain, soil and the crop id are all indexed by it.
- **`TravelCostField` is a per-building Dijkstra flow field over tiles** (D41), and it is the one
  shared cost field every "how far is that?" in the game reads (§2.6).
- **`ZoneMap`** — residential, work ground and harvest paint — is three tile layers.
- **`StateHash` mixes tiles**, so the grid is in the seed contract and in every golden.
- **The whole economy is derived in tiles** (`MaxHomeToWorkTiles`, `work_ground_tiles_per_worker`,
  `FieldTilesOneFarmerKeeps`, the gatherer's ring).
- **Determinism (§3) is the constraint that makes this hard rather than merely large.** A grid is
  what currently guarantees integer-only sim state (D2); free placement and non-straight paths
  mean angles and curves, and floats in sim-critical paths are banned for a reason. ✅ **Fixed-point
  `Fixed` (Q32.32) IS WRITTEN NOW** — `src/Kith.Sim/Core/Fixed.cs`, gridless slice 1, D317.
  ⚠️ *This line used to read "already exists in the design", which was true and read exactly like
  "the type is in the codebase"; it was not, and it took an audit to notice.* It is now, with 24
  guards, and **the door D2 left open is the one that was walked through.**

**What it is NOT: a reskin.** Desire-path roads (§2.6) are the one existing pillar that would
*gain* from it — a path that bends where people actually walk is the whole idea, and a grid
forces it into staircases. **The honest sequencing is that this is a v2-shaped change, or a
deliberate re-founding, and it should not be started inside a phase.** When it is taken, the
first question is whether the sim goes continuous or stays discrete under a continuous
*presentation* — those are very different costs and only the first is what Joe described.

#### 2. ⭐ MODS MUST BE ABLE TO ADD ANYTHING — and that is further than §3 goes

> Joe, 2026-08-16: *"I also want the game to allow for mods eventually, for users to be able to
> increase the longevity of the game and build new and cool things into it."*
>
> Joe, 2026-08-22, asked how far: **"modders should be able to add buildings, essentially add
> anything to the game."**

**That second sentence is the ruling, and it is a bigger promise than §3's.** "Data-driven" as
the project practises it today means *every tunable is a value in a file*; what he is asking for
is that **the set of things itself is open** — a modder adds a building, a job, a good, a kind of
ground. Those are four C# enums today.

**This restates a principle §3 has carried since day one** — *"first-class modding API from the
start… Banished is alive in 2026 because of its mods"* — so the value of writing it down is the
**audit against where the project actually is**:

- ✅ **Content is data.** `data/sim.config.json` holds every tunable, with comments and trailing
  commas allowed so it stays readable for modders (D3).
- ⛔ **But content is not *content*.** Buildings, jobs, goods and terrain are **C# enums**, and
  every one of them is hashed by position and pinned by a golden. A modder cannot add a building
  today; they can only change the numbers on the ones that exist. `crops-and-orchards.md §4` is
  the one place this was designed around properly — *one crop, in a model shaped for many*, with
  the crop id in data rather than in the enum — and that pattern is the template for the rest.
- ⛔ **There is no documented hook of any kind**, and no loader beyond the config.
- ⚠️ **The determinism contract is the thing a mod API has to respect** and the thing most likely
  to be broken by one. Whatever ships must keep *same seed + same content ⇒ same history*, which
  means mod content has to enter the state hash in a stated order.

**Nothing to do now.** The useful discipline in the meantime is the one the crop id already
followed: **when a new kind of thing is added, ask whether it wants to be an enum value or a row
in a data file** — the second is nearly free at the time and expensive to retrofit, because
retrofitting means touching the hash, the goldens and every call site at once.

### ⭐⭐ THE MASTER ROADMAP — PHASES 4.5 TO 8 (D353, 2026-09-11, Joe's, reviewed against the code)

*One list, in one order. This supersedes "The queue after Phase 2" above as the live roadmap;
that list is kept for how the queue emptied. §6 must agree with this section (CLAUDE.md rule 3).*

**Where the ledger actually stands, checked against the suite and `git log` rather than the
proposal:** Phases 0–3 are complete. **Phase 4 has slices 1–2** (techniques, the library) and
**not slice 3** — the knowledge screen is a *tab of the town hall* (`tech-tree.md §8`), so it moves
to Phase 6 with the town hall's other tabs. Already built and **not to be scheduled again**: the
**library gift** after fifteen years of a kept granary (D226), the **town hall gift** on the last
founder's death (D252, slice 1), **yields tied to standing woodland** (D112, D297), the **harvest
brush** (D87, D90), the **dead-village banner** that lets a valley be revived (D313), free
stockpiles, `Fixed` and `Angle` (D317, D318), and gridless slices 1–2c (buildings have a footprint,
a facing and a free `Point`).

#### Phase 4.5 — the gridless engine ✅, and the core shell ⏸️ (the shell half is still owed; the work moved to Phase 5 on Joe's calls, D386–D396)

The second half of the direction Joe set in D316 (`specs/gridless.md §8`), then the shell a game
needs to be a game. **In this order, because each depends on the one before:**

1. ✅ **Slice 3 — villagers hold a `Point`** (D354, played and signed off). The tile is derived;
   arrival stands on the building; the fractional walk was deferred to slice 4's waypoint.
2. ✅ **Slice 4 — string-pulled paths, on the tile route's clock** (D356, Joe: *"A for now"*).
   The route is still the cost field's; a leg is a straight line to the furthest visible route tile
   and costs its route steps, so **nothing derived from ticks per tile moved** (pinned, and the
   pin reddens on a straight-length clock). Buildings do **not** become obstacles here — that
   changes routes and therefore the economy, and is its own slice before organic housing's
   *reachable door* rule. ✅ **That slice is D383** (2c below).
2c. ✅ **Buildings are obstacles** (D383, 2026-09-16; Joe: *"villagers should go around
   buildings, not through them"*; **played and signed off the same day**). A standing tile is impassable
   in the one cost field except to the field whose destination it is; a leg may cross only the
   footprint it leaves and the one it arrives at; a building that would wall anything off is
   refused in words; the site-chooser stands each candidate for a moment and prices the
   village's daily walks round it; the founding layout leaves lanes; and the economy carries
   one tile a leg for going round (`specs/buildings-as-obstacles.md`).
2b. ✅ **Clock B — the real clock** (D361, 2026-09-12; Joe: *"clock b"*; in every build played since). A leg costs the distance it actually is — straight length × the route's average entry
   cost — so a diagonal is k√2 not 2k, the Phase 0 pins hold by geometry and the valley pin moved
   (first trip at 15, not 17). ⛔ **The economy was NOT re-derived, and that is the finding:** every
   budget (`RoundTripTicks`, `MaxHomeToWorkTiles`) is a Manhattan promise, a straight walk is never
   longer than its staircase, so every budget stays a true upper bound. Measured first, as D122
   demanded: twelve shipped seeds × fifty years, **281 people against 274**. What the arm shook loose
   was three latent faults, none the clock's: the farm's cap could not learn upward (now it probes,
   `crops-and-orchards.md §5`), a cart of firewood starved a village (a mixed store keeps half its
   room for food), and the food ladder re-levelled (fish 280, meat 900).
3. ✅ **Desire paths (§2.6)** (D358, 2026-09-11 — built, sim and view; **played by Joe five times, D359–D362**, `desire-paths.md`). Every step treads the tile under the line; the season fades every tile; a worn
   tile costs 9 and a packed one 8 against grass's 10, priced once a year in spring through the
   ONE cost field (Dial's bucket queue, refilled in place); a leg's ticks follow the ground.
   Trails drawn on the map, a *Paths* overlay (P) beside *Ground*, an inspector line. Measured:
   villagers walk 6.8% less; six shipped seeds over fifty years carry **139 people against 118** —
   the healthier valley Joe's rule implies, and the reason clock B (2b) must be measured, not
   assumed. What it was specified as, kept for the record: a per-tile wear counter **in the one
   shared cost field**, never a second one. ⛔ Wear decays and *applies to costs* on the seasonal sweep, never per tick: every
   cost change clears every cached flow field (`TravelCost.Forget()`), so continuous wear would
   re-Dijkstra the village every tick. ⚠️ Shared paths increase D28's synchrony — measure it.
   ⭐ **Joe's rule (2026-09-11, D357): a worn path is CHEAPER — people walk it faster — and a
   built path (stone, brick, …) cheaper still.** `TravelCostField` was designed for exactly this
   (*"distance is measured in cost, so a road can extend a workplace's reach later without either
   system knowing"*). ⛔ One consequence: **a leg's ticks become cost-based** — `TicksForCost`
   summed over the leg's route tiles — rather than a tile count; identical today (every tile costs
   `BaseTileCost`), and the only way a road can make a walk faster. A **wear overlay** ships with it.
4. **The shell**, in this order: ✅ **an error boundary for a throwing tick** (D364 —
   `SimLoop.Fault`, the game halts and says so; a corrupt save will want the same door) → ✅ **per-stage
   RNG seeds** (✅ merged, D473–D476; `seeded-map-generation.md §13`) (⚠️ **D435: the generator passes its stream by value today**, so every stage draws on a
   copy — this slice is the fix; splitmix64 per stage, ⛔ not `DeterministicRandom`'s `stream` parameter — measured
   6 dead valleys of 24; the shipped seed is re-picked once) → **the new-game screen** (archetype,
   sliders, a seed string, a live preview from the pure `MapGenerator.Generate` and
   `ValleyTexture`, Joe's D344 ambition; ✍️ **specced, D477**, ✅ **built D478–D481, merged and pushed D482** — `specs/new-game-screen.md`: one
   archetype, six data rows including river direction, any-text seeds, a share code; ⏸️ hills and
   height after the whole shell, Joe's call) → ✅ **settings persistence** (✍️ specced D504, built D505, played and merged D506, `specs/settings-persistence.md` — the UI size, the map ticks, Routes, Paths, each window's tick, fold and dragged place, and the new-game screen's rows, in `user://settings.json`; ⛔ *share the work out* is hashed village state and waits for save/load) →
   **save/load** — ✍️ **specced, D507 (`specs/save-load.md`): a SNAPSHOT, Joe's call; ✅ built D509, played and merged D510** — *seed + input
   log with replay* was measured (fifty shipped years re-simulate in 0.3–1.8 s on harness villages that
   never pass nineteen people, a floor that grows with the village) and refused for a reason no clock
   shows: a replay save turns into a different village every time a golden moves. Autosave at the year
   and on quit plus named saves; an older format refused in words, no migrations before v1; the guards
   are `save → load → hash == live` **and** *run a year after loading and match a village that never
   stopped*, plus a reflection guard that every field is saved or named as derived. Joe's answers (D508):
   yearly at Spring, Day 1; three autosaves; *Save* in Settings until the pause screen → ✅ **title and pause
   screens** (*Save* moves to the pause screen; built D517, merged D519) → ⏸️ **full settings** (Joe, D508: *"user can adjust this
   in full settings later"* — a full settings screen where the player chooses the autosave cadence, among
   whatever else gathers there; not scheduled) → ⏸️ **ironman mode** (Joe, D507: one save per village, overwritten — *"we'll have to come
   up with a better theme name than that"*), a mode over the same save file, later.

⛔ **Not in this phase, deliberately: spatial hashing / QuadTrees.** Option C's own sentence is
*"the grid stops being where things are and becomes what the ground is like"* — **the grid IS the
spatial index**, O(1) by construction, and nothing in the sim asks a continuous neighbour query
(villagers do not collide; the allocator asks the cost field; buildings collide by SAT over a few
dozen rectangles). The one real cost is the six occupancy scans doing `Footprint.Covers`, and the
CLAUDE.md answer to that is an **incrementally maintained tile → building index** the day the
suite's clock says so — not a tree, which would also put an iteration order into the hash.

⛔ **And not "clear the traps in `handoff.md`"** — that list is not a to-do list (CLAUDE.md); the
actionable list is its ⏸️ OPEN section.

#### Phase 5 — organic housing, production chains, maintenance ⛳ CLOSED AT ITS GATE (D748, 2026-11-14 — current from D386; its exit gate, accepted by Joe as written (D641), is at the end of this list, and all five items held at the merge)

- **Organic housing — plots and lanes** ✅ **BUILT (D386, 2026-09-17, `specs/organic-housing.md`): a home is a house in a 3×2 plot behind a lane it faces, `ChooseSite` chooses the plot (tiles walked + *apart* + *clipped*) and the card says why. Built with D387 — the birth gate reads the harvest (`storage-and-distribution.md §12.4`). ✅ Joe's play notes (D388, 2026-09-18): the lane picks the door (a house fronts a street that is already there, else faces by hash) and the fence is built with the house (a log a yard tile, fixed at the marking, never moved by the brush). ⏸️ Fences as walls with a gate — a per-tile edge mask in the cost field — is its own slice, after the professions (Joe's order). ✅ **Built and merged (D404–D406, `specs/fences-as-walls.md`): the shipped game is better for it and the unattended fixture pays — Joe: *"let longer walks be the price of fences."*** (Joe, from a Foundation screenshot: a painted zone, a
  hand-placed well, houses auto-placed *each in its own fenced irregular yard, packed like fields,
  with dirt lanes between them running to the well, houses facing the lane*). ⭐ **A home is a
  house in a plot, and a plot is owned ground per household** — the layer `ZoneMap` already keeps
  for work ground, traced and outlined per owner by the view, so **the fence is the existing
  per-owner outline.** `ChooseSite` chooses a plot (a compact patch of painted quarter-tiles beside
  existing plots, leaving a lane's width), then a pose in it: a quarter-tile offset and a facing
  *toward the lane* — derived, with a hash jitter, ⛔ never an `Rng` draw (a cosmetic must not
  reshuffle every seed). Score stays legible: `toWork + toStore + packing`, and the inspector says
  *"near the granary, facing the lane, beside the Ashfords."* **Lanes are 4.5's desire paths**, so
  plots can ship before paths look right and nothing is built twice. A placeable **well** as the
  focal point comes later (it is also Phase 6's door to health) — ✅ **built as slice C (D427),
  played and merged (D428): a water trip every 20 days with no water yet;** plots leave room for a household
  **kitchen garden** later, so size them knowing that. ⚠️ Access — *every home keeps a reachable
  door tile* — only becomes a constraint once slice 4 makes footprints obstacles; **sequence after
  4.5's slices 3–4.** ✅ Footprints are obstacles since D383, and *every home keeps a reachable
  door tile* is `CanBuildAt`'s wall-off refusal now.
- **Every load to a store, never home** ✅ **BUILT (D385, `specs/storage-and-distribution.md §14.10`, Joe's call (b)): a forager's gather and a fisher's or hunter's overflow go to the nearest store with room; the producer's household shops like every other. `birth_food_percent` 60 → 100 re-based on the pooled stores. ⚠️ The unattended fixture booms and famines now — §12.3's proportional birth gate stays unbuilt: Played by Joe 2026-09-17 — *"i played - it all feels fine"* — and pushed. The boom-bust reads as pressure (D155's verdict again), not breakage.**
- **Trades visibly work** ✅ **BUILT (D384, `specs/trades-visibly-work.md`): ✅ the woodcutter's stint; ✅ the forager in the ring; ✅ the hunter in the woods; the forester already tends in its ground. Played by Joe 2026-09-17 — *"i played - it all feels fine"* — and pushed.** (Joe, 2026-09-15: *"im not sure that hunters spend any time at the hunting lodge or in the forest actually 'hunting', same with foragers … woodcutters should be at the hut cutting wood for a period of time. foresters should be pruning/maintaining their marked forests. builders will eventually be maintaining buildings … most professions will have this aspect to their role"*). The steading (D355) generalised: a hunter walks to a game tile in the ring and spends `HuntTicks` there; a forager gathers in the ring; a woodcutter splits at the hut; a forester tends the marked ground; builders (later) maintain. ⛔ **Every walk into the ring moves that trade's yield rig** (D288/D293/D361's shape) — measured one trade at a time, and the look ships with the number that keeps the food ladder (D363's floor), never with the look alone.
- **Bridges — wooden, then stone** ✅ **BUILT, PLAYED, MERGED AND PUSHED (D546–D551, 2026-10-10, `specs/bridges.md`).** A deck over the water, one tile wide, dragged from one bank to the other in a straight line at any angle (Joe, D549); the tiles stay river and become walkable. Wood learned when the village has held 10 people, stone after 1000 crossings (150 until 2026-11-07, Joe's call), rebuilt over a wooden one while it stays open. Across the river lies about two-fifths of every valley (D547). ⏸️ Wood's wear — and so stone's second payoff, that it lasts — waits for the maintenance entry below (Joe, D546 call 5).
- **Building condition and maintenance.** ✅ **BUILT, PLAYED, MERGED AND PUSHED (D554 the stamps, D555 the season's walk, repair sites, *closed* and the bridge, D556 the view — the cards say the state and a percentage toward fallen in, the map weathers; merged in D560) (`specs/building-condition.md`).** Measured first: a played village stands 16–25 buildings by Year 30–100 and nearly all of them are past 8 years by Year 20; the recommended rate (worn 8 / failing 12 / ruin 20 years, repairs at 25 % of the logs, no stone) costs a mature village about a fifth of one woodcutter's year, so the rate is feel, not survival. ⛔ **This reverses D65** (*repair after damage, no decay
  on a timer*) and says so; §5's nomads entry already names it as their hard prerequisite.
  Condition is **derived from built-at and last-repaired ticks**, never a counter decremented per
  tick; winter accelerates it; the builder's hut grows into a workshop and a carpenter repairs.
  ⭐ **And it carries one ruling already (Joe, D546): a wooden bridge wears and a stone one lasts; an unrepaired
  wooden deck slows, then closes** — warned on the card and drawn worn well ahead, never closed with anybody on it.
  `Bridge.RaisedAtTick` is the built-at it will read.
- **Tools — wear per use, slower without** ✅ **ON TICKS AS WELL AS YIELD (D429–D430, 2026-09-29, played and merged, D433): a tool takes 34 % off the ticks of the action it begins — multiplied with mastery and rounded once — and keeps its 25 % on yield; ticks alone were measured at half of what tools were worth (a trip is one action between two walks), so Joe kept both.** ✅ **BUILT (D391, 2026-09-18, `specs/tools-and-the-smith.md`; Joe's calls: *"Tools — the smith"*, *"one building"*): a tool hangs off the villager, wears one use per action begun, and adds a quarter to what an action brings in — on yield, not ticks, because at three ticks a gather a percentage off the ticks is a step that helps a hunter and not a forager; a worker without one works at today's number to the unit. The smithy forges from iron and firewood, never the winter's firewood; smiths are wanted by the tools shortfall; tools go amber on the bar. `tool_uses` 150 and the 25 % were measured (twelve fixture seeds × fifty years 201 / 222 / 0 → 218 / 238 / 0). ⏸️ The smelter and the charcoal burner stay `tech-tree.md §9.4` nodes; the builder takes a hammer with the workshop. Played.** (Joe, 2026-09-11). `Goods.Tools` exists and is consumed
  by nothing (`wood-fuel-and-tools.md §7` deferred them until a workshop exists). An axe wears a
  little on every fell, so a busy village wears tools faster than a quiet one and the panel can say
  it coming; **a worker without a tool works at today's baseline and a tool is the bonus** — the
  novice-floor shape (D174), so the starting tools are a gift that fades, not a cliff. ⛔ **No
  break year**: the cold start is a tuned survival floor (D122). Uses-per-tool is measured on the
  twelve-seed arm before it is typed, and the smith's chain (iron → workshop → tools) is content
  from `TECH-EXAMPLE.md`.
- **The quarry — painted rock that never runs out** 🔨 **SPECCED (D434); ✅ ALL SIX PARTS BUILT AND PLAYED (D436–D439, D444, D446; Joe D445, D447), merged and pushed:** rock-only ground, unlocked by 100 stone dug by hand; more stone and iron placed by hash; every iron seam ≥ 50 so the smithy becomes a gift after 50 iron dug; stone tools and iron tools; building stone prices ×3. The iron mine is the slice after it; the mason's yard is out.
- **The iron mine — painted iron that never runs out** ✅ **BUILT, PLAYED AND MERGED (D449–D451):** the quarry's twin on an iron seam, unlocked by the smith's first iron tool (`IronToolsEverForged`, hashed); one face code path for the quarry and the mine (`works_face` on the job row, a face's pace on the good's row); slower than the quarry; iron on the resources bar; the worked-face look for quarry and mine faces both (`specs/iron-mine.md`).
- **Clothing** ✅ **BUILT, PLAYED AND MERGED (D659–D667, 2026-10-31, `clothing.md`):** a coat is *a roof you wear*
  (outdoors at the sheltered rate; no third rate), every adult wears one, the tailor's shop is learned at 50 leather
  handled, two leather a coat (D666), the bar *fewer break-offs* (D533 showed the limits bound the work). Joe: *"seems to
  work"*. On the way the lodge's two carry bugs went (D664–D665) and the post's window is three columns. ⏸️ Still his:
  the tailor's rank in the quota, `coat_winters` 3, a lodge seat for hides. *History:* ⏸️ its input was never blocked
  (leather from hunting since D291, found D533); payoff re-measured D533 (a coat removes break-offs, not work); parked
  by Joe (D534) until winter had work; unparked D656.
- ~~**Soil depletion (§2.3)** — the natural pair to the crop-rotation technique that already exists.~~ ⛔ **Dropped from the game (Joe, D656):** *"remove soil depletion from the game completely. too complex and not useful enough for what i want the game to be."* Soil itself has been gone since D470 (D395: *"remove the 'ground' quality functionality"*); crop rotation stays, as the plain yield bonus it already is.
- **House tiers beside the plots** ✍️ **SPECCED (D716, 2026-11-07, `specs/house-tiers.md`) on `slice/house-tiers`, nothing built; Joe's answers (D717): one village-wide choice, Cabin until changed; 24 / 12 / 5 first, the cabin's raise measured after; the manor holds 8; larders grow by tier; each tier its own look. ✅ The rest answered (D718): the family tree gates both rungs (a new generation born in the valley + the village grown to hold it); every house holds 5; the perks *lasts*, *keeps its warmth*, *bears the family's name*; the manor 2×1, drawn bigger. 🔨 Building in four pieces (`house-tiers.md §14`): ✅ pieces 1–3 built (D719 the generation, D720 the rows and the burn, D721 the family-tree gates and *Build homes as* with the rebuild in place); piece 4, each tier's look, next.** (D206, restated here so Phase 5 does not rediscover it): Wooden
  Cabin → Stone Cottage → Insulated Manor on the firewood axis, gated on masonry then joinery;
  `§5` warns the burn target is a 6–8× change and must be measured, not typed. Winter-accelerated
  decay is the D65 reversal above. ⛔ **Not yard *modules* the player attaches per house** (a
  Gemini proposal, refused 2026-09-11, D357): housing is the brush's business and the sim sites the
  house in its plot; a per-house button is D42's click-farm, and *"passive home-tick benefits"* is
  the invisible multiplier §1.1 forbids. ⭐ The legible version — a **kitchen garden**, a small plot
  a household member visibly walks out to tend as *fallback work* when no workplace wants them — is
  noted for later, after plots.
- ➡️ **Drought — moved to Phase 6 (Joe, D656).** The entry is there now.
- **Logistics only if measured.** The Marketer already pulls production buffers to the market and
  delivers to homes (`CollectingForMarket`, `StockingTheMarket`, `DeliveringToHome`, D171), and
  laborers clear buffers and heaps. A "porter" trade (Gemini) is refused as new; a measured pass on
  long fetch walks is welcome if play shows them. 📏 **MEASURED (D668, 2026-10-31, `specs/logistics.md §5`): play
  shows them.** In ten of Joe's established villages **a fifth of every adult's ticks (12–22 %) is the household's
  shopping** — more than work, delivery and hauling together — a round trip of 12–18 ticks at the median and over
  four days for 27–54 % of trips, because the homes stand a median 8–18 ticks from the nearest shop (the unattended
  control: 4–6 ticks, a 3–13 % share). The housing brush's only warning reads the walk to the nearest *forage*, not
  the nearest *shop*. Nothing built; the instrument is `tools/harness/ZzLogistics.cs`, red-checked 2 of 2.
  ⚖️ **Joe's verdict (D669): *"i say look at changing the game"* — a mechanic.** Every one of his established villages
  has exactly one market for 7–36 homes, no nearer the homes than the granaries (`logistics.md §5.5`), so D372's
  market-first rule is not the cause and a shopping round trip to either is 17–32 ticks at the median. The candidates
  (a handcart off the workshop, the marketer's bounded round, a neighbourhood store, *nearby* given a meaning) are
  **§5's open decision LOGISTICS — THE MECHANIC**, none chosen; the item closes here and the mechanic gets its own
  spec when he picks one. ▶️ **He picked two (D670, 2026-11-01): (d) *nearby* given a meaning, swept
  (`logistics.md §5.6`) and built as `market_detour_ticks` 4 (D671); and (a) the handcart, *thought through across all
  aspects first* — `specs/handcart.md`, a sketch; **all six calls made as proposed (D672)**, blocked on the
  workshop + carpenter slice, which is next.** 📝 **Slice W SPECCED (D674, 2026-11-01,
  `specs/workshop-and-the-carpenter.md`): the Workshop a new 2×1 building under *Works* in the smithy's shape (25 logs,
  12 stone, two seats), the Carpenter a new trade with a *Makes:*
  dropdown whose one item is the handcart, logs → a handcart as a `Batch`, stored where tools are and never at the
  market, stopped by a `handcarts` limit or, with none set, at one a household and a spare. Nothing built; every number
  a proposal until measured. Then Slice H.** ✅ **Joe's five calls answered (D675): the workshop is *learned by felling
  wood* — `workshop_unlock_logs` against `LogsEverFelled`, the quarry's shape, ✅ **2,500, his number (D676: *"2500
  logs"*; his villages fell 70–100 a year, so Year 25–35) — then 1,500 after he played it (D682: *"it took me too long"*; ~Year 20)**, hashed as a learned flag so no golden moves below the number (D676; at 1,500 the fifty-year goldens cross it and moved once, D682); no
  shipped `handcarts` limit; the `MakeGood` field now and **save format 10** (his format-9 saves refused, accepted:
  *"I don't mind starting a new game"*); the carpenter after Tailor.** ✅ **SLICE W BUILT (D678, 2026-11-01), PLAYED (D682) AND MERGED INTO `main` (D684, 2026-11-04):** the Workshop (27, 25 logs / 12 stone, two seats, under *Works*, learned
  at 2,500 logs felled, 1,500 since D682), the Carpenter (16, after the tailor, a tool worn a use a make), the handcart (good 15, ten logs,
  racked where tools are, one a household and a spare), the *Makes:* dropdown with its one item, the `workshop:` probe
  line; §10's table filled on 55 valleys before a number was typed (a workshop at Year 5 costs the roofs nothing a seed
  can see; every proposal stood); 20 guards red-checked; 392 goldens, four moved (the farm-and-clear pair learns the
  workshop at 3,180 felled; the Phase 5 pair for the neighbour's handcart slot — each proved, re-pinned); save format 10. **Joe plays, then Slice H.** ✅ **SLICE H BUILT (D686–D689, 2026-11-04, `claude/slice-handcart-b0230a`, PLAYED (Joe, 2026-11-05: *"the cart stuff seems pretty good"*) AND MERGED INTO `main` (D690)): the household's cart owned, fetched like a coat, pushed home, parked, taken from the doorstep, seen on the map and the card (save format 11); three armfuls a trip (`cart_armfuls` 3, swept 2/3/4); worn a trip (`handcart_uses` 150, measured as ~46 years and put to Joe — 20–40 is *"a few years"*); slow on grass, quick on the path; a path on its first pass (the village is not webbed: path tiles 0.62 → 0.66 %). Measured on `ZzLogistics`: Hollowmere's Fetch share 17.6 → 11.3 %, trips a household-year 5.69 → 3.49 (`logistics.md §6.1`). No golden moved. Joe plays, merges at his word; the legibility sentence (the brush and the card naming the shop walk) is still owed.** ✅ **H played and merged (D690).** 🔨 **THE TRADES' CARTS (Joe, 2026-11-05: *"one more owner of the same good"*; `handcart.md §13`, built on `claude/elastic-dewdney-d55a19`, merged into `main` D695, unplayed): the market and the trading post each own a handcart (`Workplace.HandcartUses`, save format 12), fetched by the marketer or the merchant from the shelf, parked at the building — piece 1 (D692); the marketer's and the merchant's loads of three armfuls, the take at the building's door, the wear and the empty leg back — piece 2 (D693); the chip beside the building and the card's line — piece 3 (D694). ✅ **All three built (2026-11-05), measured before and after on `ZzLogistics`: Oakhaven's Market bucket 9.1 → 8.2 % of adult ticks, counter trips 18.3 → 14.4 a marketer-year (`handcart.md §13.6`); ⚠️ half the counter trips begin at home on foot — Joe's call. Merged at his word (D695, 2026-11-06), unplayed; Joe plays it from `main`.** ⭐ **THE MARKETER'S FIRST LEG (D696, 2026-11-06; Joe: *"have the marketer's day begin with a walk to the market so the cart gets used on nearly every trip"*; `handcart.md §13.2a`): a marketer deciding away from the market with an errand and the cart parked walks to the market first (`WalkingToTheMarket`) and sets out with it. Measured: carted counter trips 29–51 % → 58–74 % on the four valleys; the trips and the Market bucket did not fall, because the counter is restocked when short by one armful and a carted trip carries 86–106 — ⏸️ the restock threshold under a parked cart is his next call (§13.6). Merged at his word (D698), unplayed.**
- ➡️ **Fire and blight — moved to Phase 6 (Joe, D656).** The entry is there now.
- **The food chain** ✅ **BUILT, SIM AND VIEW (D522–D523, 2026-10-06, `specs/food-chain.md`), PLAYED AND MERGED (D527): bread *sates longer* (Joe), a varied diet so the farm never stalls, the floor stays solved at nutrition 1, the mill and bakery learned together on reaped wheat; beer waits for morale. The unlock: 5,000 wheat reaped (Joe, D524).** — wheat → flour → bread, wheat → beer (`food-catalog.md §6`); *deriving a
  diet is the precondition* (D277, D348). A second crop is a `CropRow` plus a *"grow…"* control.
- **Work from the steading — the look only** ✅ **BUILT, PLAYED AND MERGED (D513, D514, 2026-10-05, `specs/work-from-the-steading.md`): farmhands rest at the farm in spring–autumn, tend their sown tiles in summer, go home in winter; the harvest went UP (+2 / +6 / +31 % at 10 / 16 / 22 ticks out), and a lane worn through a field is drawn over the crop (D512).** (Joe, 2026-09-11, placing a question he asked: *"what
  happened to working from the steading for farmers and herdsmen?"*). ⭐ **Built once on
  `slice/work-from-the-steading` (2026-08-22) and never merged**: farmhands stopped at the farm
  through spring–autumn instead of walking home, and it **cost ~13% of the harvest for no economic
  gain** — the distant farm's real problem was D194's self-fulfilling cap. *"It buys a look rather
  than a harvest, and that is Joe's trade to make."* He has made it: **the look.** Rebuilt, not
  merged (the branch is 200+ commits behind and predates `Point`s): farmhands rest at the steading
  in the working seasons and go **home in winter** — the steading has no hearth, so D45's exposure is
  untouched — on `RestingPoint`'s seam, with the harvest cost re-measured on today's code and
  accepted. **Herdsmen inherit it with livestock** (blocked on trade, D61). ⚠️ This is NOT D58's
  *work-in-place* for every trade — a villager staying at a far wood for days against D53's exposure
  threshold — which stays a later item, after clothing, and is the §1.4 story (*"away at the far
  wood the winter his daughter was born"*).
- **Trade — the living region (§2.4), TAKEN OUT OF TURN on Joe's pick (D586, 2026-10-16).** ✅ **BUILT WITH THE HERD, PLAYED AND MERGED
  (D590–D608, `specs/trade.md`, `livestock.md`); as specced:** §2.4 is the long-run arc's last pillar and this phase still has open items above; Joe chose it
  next as he chose the nomads (D563). His calls: the full region, barter (no coin), standing orders on the post's card;
  the town hall gift is the permission, then a trading post on the river bank, a boat along the river; a cart caravan
  and a built cart road from the map's edge to the hall once carts exist (after the workshop). Measured first: the
  hall comes at Year 51 at the median, and a played village then holds nearly every good at its limit — so trade has
  plenty to sell and, on today's goods, little to buy (`trade.md §8.2a`). ✅ **His nine answers (D587):** a boat every 2–3 years from either direction, seen sailing, docked long enough to notice and sent on from the post's window; a seeded assortment of every good the game has; **trade and the herd built together**; neighbours with reasons; a cart's pass makes a path (drawn at once, faster next spring).
- **Built in Phase 5 and not on this list when it was written** (added D640, so the list is the phase): the armful
  and the meal (D537–D538, `armful-and-meals.md`); seam reach, the valley-wide seams and the claimed seam (D539–D545,
  D561, D613); the destroy brush (D490–D495); the paths drawn as walked (D579–D607, `path-shapes.md`); **doors**
  (D619–D626, `doors.md`; commit 5, the view, D657–D658 — ✅ built, played and merged); the seasonal grass look (D627–D634,
  `grass-look.md`) and the world on parchment (D635–D639, `world-legibility.md`) — 🅿️ the rest of the art parked by
  Joe (D639).

#### ⛳ Phase 5's exit gate — ✅ ACCEPTED AS WRITTEN (proposed D640, accepted by Joe D641, 2026-10-27)

*Phase 5 has been "current" since D386 (2026-09-17) and has never had a written end: its list grows by Joe's picks
taken out of turn (nomads, trade), and nothing says when it is finished. Phase 2 closed on five written items (D169);
this is the same shape for Phase 5. **In force since D641 — Joe: *"Accept the Phase 5 gate as written."* Phase 5
ends when all five hold, and not before.***

1. **Every item on the Phase 5 list above has a verdict** — ✅ built, played and merged, or moved out of Phase 5 by
   Joe in words, with a §7 entry saying where it went (Phase 6, parked, or dropped). Open today, each needing one of
   those: **doors commit 5** (the view — `doors.md §9`, §11.7); **clothing** (⏸️ parked, D534); **soil depletion**;
   **house tiers** (and the 60–80 firewood target, unmeasured); **drought**; **fire and blight**; **logistics** (closes
   by a measurement or by being dropped); **beer**, the food chain's second branch (waits on morale, Phase 6). *This
   list decides none of them; it says which must be decided.*
   **⚖️ Joe's verdicts (D656):** soil depletion **dropped from the game**; drought, fire and blight, and beer **moved to
   Phase 6**. **Four stay, and are built in his order: doors commit 5 → clothing → logistics → house tiers.** ✅ Doors (D658) and ✅ clothing (D667) are built, played and merged; ✅ house tiers (D716–D724) built, played (pieces 1–4) and merged — piece 5's two switches merged unplayed at Joe's word, ✅ **played in the QA walk** (item 3, D747); ✅ logistics (D668–D707) built, its last piece — the shop walk said on the home card and the housing brush — built at the gate (D744). **Every verdict: `specs/phase-5-exit-gate.md §3`.** Clothing
   comes off the D534 park by this. Item 1 closes when those four are built, played and merged (or moved, in his words).
2. **A determinism golden that reaches the Phase 5 chains** — Phase 2's item 2 again (a golden that reached
   `NearestHarvest`, D157). The unattended harness raises neither a market nor a smithy (D601, D617), so a golden over
   the shipped game may never walk the smithy, the quarry and the mine, the mill and the bakery, a bridge, the trading
   post and its boat, or the barn and its herd. Audit which of those any golden reaches; pose a village for the rest.
   (Each has unit guards; the question is the hash over years.) **🔍 Audited D642 (`specs/phase-5-golden.md`): no golden
   reaches any of them** — housing, doors, maintenance and nomads only; the posed village is proposed there (§5), not built.
   **✅ Built D648, merged and pushed D649:** `PhaseFiveGoldenTests` pins a posed village 20 years on seed
   12345, and a coverage test over the same run asserts every chain turned over (`specs/phase-5-golden.md §11`).
3. **A QA checklist Joe walks** — `specs/phase-5-….md`, in the order a run meets the content (the milestone map's
   order), written by Claude and walked by Joe. D164/D168's rule: the document and the walk are different items, and
   only the walk closes this one. **✅ Written (D744) and walked by Joe (D747): `specs/phase-5-qa-checklist.md` — *"All fine"*, *"Top-up items all look good"*.**
4. **The docs true at the gate** — every spec's status line checked against §7 and the suite (D159, D640);
   `content-inventory.md` refreshed (it is `main` at D526); §4 and §6 agreeing; a milestone-map row for every Phase 5
   milestone. **✅ Done at D744** (`phase-5-exit-gate.md §6.1`): the inventory read off the code at D743, five milestone
   rows added, the status lines checked.
5. **The four CLAUDE.md verification lines on the merged tree, and a played run with no `ERROR` in its log**
   (METHODOLOGY §3, item 5). **✅ On the slice (D746, D747): the four checks green, the walk's logs 0 `ERROR`; the four
   checks again on the merged tree at the merge. ⛳ All five hold on `slice/phase5-gate` — Phase 5 ends at its merge.**

**Not on the list, on purpose (Joe's to overrule):** the art — 🅿️ parked by Joe (D639), the terrain shader, trees and
D68 wait for him to reopen them; and Phase 4.5's leftovers, ⏸️ full settings and ironman mode, unscheduled.

#### Phase 6 — education, health, civic gifts, morale, nomads — "2D feature complete" ▶️ NEXT (D748); ⭐ ORDERED (D750)

**⭐ The order (D750, 2026-11-14 — recommended from the dependencies this list already states; Joe: *"Yes, write it"*).**
Not a schedule to build in parallel: one at a time, each its own slice, spec first.

1. **The school** — ✅ **built and merged into `main` (D752–D769), unplayed**: seven years at 5–12, fuller loads, a gentler
   old age, reads the year, warm in winter (`school-and-education.md §12`) *(read "specced, blocked by nothing" until
   D769)*; the generational loop's next beat
   (skill passed on by teaching, not only beside a master).
2. **Water as a household need** — 📝 **specced, ⏸️ four calls Joe's; 🔨 on `slice/water-need` (D775, `water-need.md`)** —
   small; the well's fixed 20-day clock made a need the larder decides. Before drought,
   whose answer the well is. ✅ **Its four calls as recommended (D776, *"All as recommended"*).**

   **→ Then the systems-complete review and its workplan (D776, Joe: *"All as recommended"*)** — before morale, because its
   order decides what the rest of this list is (the block below the list). 📝 **Written (D788, `specs/systems-complete.md`) on
   `slice/systems-complete`, ⏸️ ten calls Joe's (§6 there), the first the cut line; its workplan W1–W13 replaces items 3–8
   below once he answers.** ✅ **Answered, all ten as recommended (D789, 2026-11-17, *"All as recommended"*): Phase 6 means
   the systems; the variety (more crops, animals, workshops) is Phase 7's. From here the list is the workplan
   (`systems-complete.md §5.1`, one `slice/` each, spec first, played before merge):**

   **W1** the batch trade as a row (the mill, bakery, tailor and carpenter moved onto one shape; no golden moves) — 📝
   **✅ built (D791–D795, `specs/batch-trade.md`), no golden moved; ✅ merged into `main` and pushed at his word (D796)** →
   **W2** morale — ✅ **merged into `main` at his word (D810); the player's word *contentment* (D797), his six calls as recommended (D798)** → **W7** a second crop, **barley** — moved ahead of W3 at his word (D821, *"Yes, barley first"*); ✅ **merged into `main` at his word (D830)**; 📝 specced (D822, `specs/barley.md`), ✅ every call (D823–D824), ✅ built (D825–D827), ✅ played (D828), ⭐ **merged into `main` at his word (D830)** → **W3** beer and the tavern, **brewed from barley** (D821) — 📝 specced (`specs/tavern.md`), ✅ every call (D834; the tavern kept by a keeper, his 3B), 📏 measured (D835), ✅ **built on `slice/w3-tavern` (D836)**, ✅ the gate's golden (D841), 🐞 played (D838–D847), ⭐ **merged into `main` at his word (D849)** → **W14** the market stand, learned by the long walk (D839, *"The long walk"*) — 🔨 claimed on `slice/w14-market-stand`, 📏 measured and 📝 specced (D851, `specs/market-stand.md`), ✅ every call (D852: four as recommended, and *"its own marketer - only 1"*), ✅ built (D853–D856), played, ⭐ **merged into `main` at his word (D859, *"played it, merge"*)** *(read "queued, not specced" until D851, "⏸️ five calls his" until D852, "🔨 building" until D859)* → **the library's borrowing**, Joe's play note taken between W14 and W4 (D863, *"systems: library"*): a villager walks from home to the library and carries paper home, and a letter now and then brings one relative up the valley — 🔨 claimed on `slice/library-borrowing`, 📏📝 measured and specced (D864, `specs/library-borrowing.md`), ✅ every call as recommended with two additions (D865), 🔨 building → **W4** the cemetery and the gravedigger (D395) — 📏📝 measured and specced (D890–D891, `specs/cemetery.md`), merged as docs (D892); his answers (D905): three sizes placed like buildings, the **groundskeeper**; 🔨 re-cut on `slice/w4-cemetery` (D905), every call his answered (D906: the sizes as recommended, the small free; it wears; an old save unlocks on load), steps 1–7 built (D907–D912), 🐞 played (D915: the idle groundskeeper a laborer between), ✅ played again, *"looks good!"*, the golden that buries people (D916), ⭐ **merged into `main` at his word (D917, *"Yes, merge"*, `6d03eab`), ⬆️ pushed at his word (D918, *"Push main"*; it went out with the art lane's A279); `slice/w4-cemetery` deleted** → **W5** skill for the seven
   trades without one, and their techniques, the crop that stands into winter among them — ✅ **merged into `main` at his word (D930)** → **W6** health, diet first — 🔨 **claimed on `slice/w6-health` (D932)** →
   **W8** drought, then fire and blight — 🔨 claimed on `slice/w8-drought` (D1007), 📏📝 measured and specced (D1008, `specs/drought.md`), ✅ his ten calls as recommended (D1010), ✅ built and measured (D1011), ✅ drought played and merged (D1012); 🔨 fire and blight claimed on `slice/w8-fire-blight` (D1014), 📏📝 measured and specced (D1015, `specs/fire-and-blight.md`), ✅ his twelve calls as recommended (D1016), ✅ blight built (D1017), ✅ blight merged (D1018); 🔨 fire claimed on `slice/w8-fire` (D1020), ✅ fire built (D1021), played, his two finds done (D1022), ✅ fire merged (D1023), ⬆️ pushed (D1024) — **W8 done** → **W9** paving — 🔨 claimed on `slice/w9-paving` (D1025), ✅ built overnight on assumptions his to overrule (D1026, `specs/paving.md`), played and ⭐ merged at his word (D1027), ⬆️ pushed (D1028), ▶️ the art lane's pictures, then his eyes on it → **W10** warm clothing, sheep and wool — 🔨 claimed on `slice/w10-warm-clothing` (D1036), 📏📝 measured and specced (D1037, `specs/warm-clothing.md`), ✅ his ten calls as recommended (D1038), 🔨 building →
   **W11** the caravan and the cart road → **W12** the fountain and the Shining Rock (a monument, no effect *(read so until D1114: now the first two tier-2 gifts, earned by several things at once, each with a benefit)*) — 🔨 claimed on `slice/w12-gifts` (D1112), 📏📝 measured and specced (D1113, `specs/gifts.md`), ⭐ re-shaped at his word into the second tier of unlocks (D1114), ✅ built at his *"Yes, as recommended"* (D1115), ⭐ the fountain on a paved square at his word from play (D1116), and kept off every yard (D1117), ⭐ merged into `main` at his word (D1118), ⬆️ pushed (D1119) *(read "⏸️ the say-back and three numbers his" until D1115)* →
   **W13** the town hall's tabs and the knowledge screen — 🔨 claimed on `slice/w13-hall-tabs` (D1120), 📏📝 measured and specced (D1121, `town-hall.md §12`), ✅ his four calls as recommended (D1122), ✅ built (D1123), ✅ merged into `main` and pushed at his word (D1125, *"merge and push"*, `b8e72877`) → the gate. W5 and W9 can move anywhere; W1 before W3, W6, W10; W7 before W3 (D821, barley is beer's grain);
   W8 after W6 and W7; W13 last. Out of Phase 6 in his words (D789): a named villager kept on a trade, the kitchen garden,
   the ox cart, the five extra unlock routes; full settings and ironman to Phase 8; the bell tower stays parked.

   *(Items 3–8 below, as the list read until D789 — kept for their reasoning, replaced by the workplan above:)*
3. **Morale** (`morale.md`) — unblocked: its one new mechanism, departures, wanted arrivals beside it, and nomads are
   built (D563–D584). The spec is re-read against D207's two refusals (*sickness*, *work slows*) before building.
4. **Beer** — waits on morale (stated below); wheat → beer, bread's pattern.
5. **Health, diet first** — after §5's survival-floor derivation is redone across Phase 5's foods (it is solved against
   one food) *(void — D520 already answered it: the floor is solved at nutrition 1, the least any food is worth, so it holds
   for every diet; found by the review, D788)*; then herbalists and an infirmary, specced against D207.
6. **Drought, then fire and blight** — last of the pressures, because §0.1 admits a pressure only once its answer exists
   (the water need, the well, health): foretold, on the map, answerable — the sentence in the spec before the code.
7. **The town hall's tabs and Phase 4's knowledge screen** — it itemises everything, so it is built after the content it
   lists rather than rebuilt with each — **after the last content the review's workplan adds (D776).** *(The one piece that could move up, if the knowledge screen is wanted sooner.)*
8. **Warm clothing — sheep and wool** — ~~optional here (Joe, D723: *"in a later phase"*); may move to Phase 7.~~ **Phase 6's
   under *"all in-game systems are built"* unless Joe moves it out at the review (D776).**

**⭐ SYSTEMS COMPLETE — PHASE 6's GOAL (Joe, D774, 2026-11-15):** *"i want to add something to phase 6: systems complete. all in-game systems are built and functioning and approved. that means a review of all backlog systems, buildings, professions, etc and a prioritized workplan for them, including upgrade tiers, unlocked techs, etc"* **📝 The review is written (D788, `specs/systems-complete.md`); ✅ its ten calls answered as recommended (D789) — item 7 is the workplan W1–W13.** *(Read "⏸️ its calls Joe's" at D788.)* *(Read "Recorded, not started" until D788:)*
- **The review**: every backlog system, building, profession, good, upgrade tier and tech unlock, read against the code,
   and a prioritised workplan from it. Its starting list is Joe's tracker by tab (`bclone-tracker.xlsx`, outside git,
   brought up to D773) and `content-inventory.md`. A later piece; water is built first (Joe: *"water is next for systems"*).
- **✅ Where it sits — as recommended (D776, Joe: *"All as recommended"*); proposed at D774 as follows:** (a) **the exit gate's seventh item** — Phase 6
   ends only when everything on the reviewed list is built, working and approved by him, or moved out by him in words (item 1
   covers only today's list); (b) **the review and its workplan as the piece after water, before morale** — its order
   decides what the rest of the phase is, so building morale and beer first risks building them before knowing what else
   they touch; (c) **the town hall's tabs stay last** — they list everything, so they follow the last content the workplan
   adds; (d) **warm clothing stops being optional** — under *"all in-game systems are built"* it is Phase 6's unless he
   moves it out at the review.
- **⭐ The art lane's list (D774):** every systems piece's spec names the **buildings, goods and villager states** it
   creates, in a section of its own, so the art lane knows what it will have to draw (Joe asked the art lane to keep the
   running list).

*Nomads are on this list's heading and already built (D563–D584).*

- **Education**: the school (`school-and-education.md`, D209; ✅ built and merged, D752–D769) — a teacher, ages
  12–16 *(⛔ 5–12 since D767; "specced not started" until D769)*; **informal child apprenticeship (6–11) reads D227 first** (apprenticeship pacing is a
  recorded decision; `ApprenticeshipTests` stays skipped on Joe's call).
- **Water (D427)**: the well stands and households walk to it on a fixed clock (`water_trip_every_days`
  20, a placeholder for pathing) *(⛔ until D778: a household keeps a jar, `water_jar` 40, drinks
  `water_per_person_per_day` 1 a head, and goes when it is low — `water-need.md §2b`)*. ⭐ **Joe: the household larder and home water needs decide how often
  villagers go** — water becomes a need, the trip its errand; `organic-housing.md §9.12f` is the
  baseline that change is measured against (every 10 days cost 21 shipped alive of 169).
- **Health**: herbalists, an infirmary, disease as §2.3's pressure — ⛔ **specced against D207's two
  refusals first** (morale declined *sickness* and *work slows* to stay clear of §1.1's invisible
  multiplier and §0.1's death spiral). ⭐ **Diet is health's first content** (D357): food groups — grain, meat, fish, fruit/herbs — and an immunity that a one-food diet erodes over years, *said on the panel before it bites*; ⛔ it waits on `§5`'s derivation question (the survival floor is solved against ONE food) being answered with Phase 5's food chain. **The well** is drought's answer and health's door to water.
- **Drought** ⬅️ *moved from Phase 5 (Joe, D656)*, under the same sentence as fire and blight: a dry year **foretold in
  spring**, a crop yield modifier shown on the map (*not* a soil one — soil is gone, D470, and its depletion dropped,
  D656), **answered** by a well or irrigation (this phase's well). ⛔ Not *"river moisture"* — water is generated once,
  and a change of passability clears every flow field; the river is its own slice if ever.
- **Fire and blight** ⬅️ *moved from Phase 5 (Joe, D656)* — admissible only under §0.1's *no unforeseeable punishment*:
  **telegraphed, legible on the map, and answerable** (a well or firebreak; rotation against blight). That sentence goes
  into the spec before anything is built (D37 and D45 refused the invisible kind).
- **Beer** ⬅️ *moved from Phase 5 (Joe, D656)* — wheat → beer, the food chain's second branch (`food-catalog.md §6`;
  bread is built, D527). It waits on morale, which is this phase's.
- **Warm clothing — sheep, wool and a coat that keeps the winter out** (Joe, D723, 2026-11-09: *"I want to see fewer to
  none going in to get warm lines in a properly clothed village (in a later phase)"*; *"we plan to include sheep and other
  livestock eventually"*). Today's coat is *"a roof you wear"* (D659): a coated villager outdoors chills at the fireless
  roof's rate, so a working winter still breaks off to get warm, and `clothing.md §3.1` refused *"removes the outdoor danger
  entirely"*. **The later tier reverses that refusal on purpose, for its own coat:** a wool coat (sheep a second herd,
  shearing their yield) at **no chill outdoors and none under a fireless roof** — so a villager is never warm in a field and
  freezing at home. ⚠️ Specced with: children wear no coat (D659), so a family still needs its hearth and firewood stays the
  winter's axis; winter work stays bounded by the stock limits, not the cold (D533) — the gain is the *going in to get warm*
  lines gone, not more output; and the first coat stays as it is. Placed here or later by Joe; a spec first.
- **The town hall's tabs** (`town-hall.md` slices 2–4): collections, charts, **and Phase 4's
  knowledge screen**, which lives here by the spec's own rule.
- **Morale (D207, `morale.md`)** — lands here because its one new mechanism, *departures*, wants
  *arrivals* beside it or it is a one-way valve.
- **Nomads and re-founding** (§5): arrivals the switch allows (D572 — a tick on the villagers bar is the permission;
  *refusing a band* was built and taken out after play), ~~communal housing~~ (D571), and a dead valley re-founded by
  a special foursome — needs Phase 5's decay and the town hall trigger (built).
  ✅ **BUILT (D563–D567, 2026-10-11/12, `specs/nomads.md`), taken out of turn on Joe's pick —
  played (D568): six notes, all built and played, merged and pushed (D584) — D569 the words, D570 the switch, D571 the longhouse out, D572 the
  switch made the permission (bands settle on arrival; the card and the waiting band out).** His calls: their **own clock** (a first knock in a spring around Year 10, then every few years; the town hall
  *widens* them — D251 amended), **one or two families scaled to the village** with new surnames, the **longhouse
  repurposed** as the communal house (learned at the first knock — ⛔ **removed again in D571 after play**), and a dead
  valley **re-founded automatically** a few years on. Three commits: the band (D565), the longhouse (D566), re-founding
  (D567); then his six notes (D568) built in turn from D569.

#### ⛳ Phase 6's exit gate — ✅ ACCEPTED AS WRITTEN (proposed D750, accepted by Joe D751, 2026-11-14: *"Accept as written"*)

*Written at the phase's start this time: Phase 5 ran two months before it had an end (D640). The same five items as
D641, and one this phase owes its pressures. **In force since D751 — Phase 6 ends when all seven hold, and not before.***
*(Read "all six" until D776, when Joe's systems complete became item 7.)*

1. **Every item on the Phase 6 list has a verdict** — built, played and merged, or moved out by Joe in words with a §7
   entry saying where.
2. **A determinism golden that reaches the Phase 6 systems** — the school, morale's departures, diet and health, the
   water need, drought — posed where the unattended harness never reaches them (D642's audit, again).
3. **A QA checklist Joe walks** — in the milestone map's order, plain words; **the walk's log is read for what it
   reached before the verdict is recorded** (D747).
4. **The docs true at the gate** — every spec's status line against §7 and the suite, `content-inventory.md` read off
   the code, §4 and §6 agreeing, a milestone-map row for every Phase 6 milestone.
5. **The four checks on the merged tree, and a played run with no `ERROR` in its log.**
6. **Every pressure telegraphed, legible and answerable** (§0.1) — drought, fire, blight and any sickness: its warning
   sentence in its spec, the warning seen in Joe's walk before the pressure lands, and its answer built.
7. **Systems complete** (Joe, D774; placed here D776, *"All as recommended"*) — every in-game system, building, profession,
   upgrade tier and tech unlock on the reviewed backlog is built, working and approved by Joe, or moved out by him in words
   with a §7 entry saying where. Item 1 covers the list above; this one covers the review's. **The reviewed list is
   `systems-complete.md §5.1`'s W1–W13 and §4.2's half-built rows (D789, *"All as recommended"*).**

#### Phases 7 and 8 — mods, and release (the 2D map is the game: no 3D front end, Joe, D725)

- ⛔ **No 3D front end** (Joe, 2026-11-11: *"2d map only."*). This heading read *"a 3D front end, and release"*, and
  planned `src/Kith.Game3D` as an *additional* front end over the same sim, the 2D view kept as the debug/probe view.
  **That plan is withdrawn: the 2D drawn map is the shipped look**, so what the art lane paints for it (the valley in
  watercolour, the trees, the deposits, the crops, and the buildings next) is the game's art, not a debug view's
  stopgap — the art calls B2 and B3 (`art-inventory.md §1`), answered. What the old plan said about the view still
  holds for the one view there is: `VillageMap` is thousands of lines of design (the centre rule, the half-tile seam,
  the zone tracer, the field as paint) with **no test but the probe** (D11, D160), so the probe stays its only
  automated check and every view slice adds a line to it. ⚠️ Its *"terrain stays a gridded heightmap under Option C,
  which is what 3D wants"* goes with it: **real heights in the sim** (Joe, A57; HANDOFF ⏸️) are now worth what they
  do in the sim and what they can shade on a flat map, and nothing a camera would add — his to weigh before a spec.
- **Mods get their phase here**: *"modders should be able to add anything"* (2026-08-22) means
  `JobKind` and `BuildingKind` stop being C# enums and become **rows**, the crop-id pattern — and
  every Phase 5/6 building, job and good is built as a row on the way, so this phase is a
  retrofit of what is left rather than of everything.
  ⭐ **Two steps, in order (D789, the review's cut line as Joe took it, `systems-complete.md §5.2`):** the rows already
  exist but live in the wrong place — C# defaults, with none in the data file — so **(1) the rows move into the data file**
  (goods, trades, buildings, skills, techniques, nodes, crops, animals, and the ~60 code-only numbers), then **(2) the
  content** Phase 6 left out (`systems-complete.md §4.3`: more crops, animals and chains), Joe choosing how much v1 carries.
  TECH-EXAMPLE's Tiers 3–4 stay after v1.
  📝 **Every backlogged row given a home — `specs/phase7-content.md` (D1031–D1032, Joe: *"go, european, faith in"*), ✅
  all five calls as recommended (D1033, *"All as recommended"*).** After **7A** (the rows into the data file) seven content packs, each with a job — **7B** faith (a
  chapel whose service consoles grief), **7C** orchards and bees, **7D** the fields and the kitchen garden, **7E** the wild
  split, **7F** the farmyard (after W10), **7G** the kitchen (dairy, smokehouse, the cook), **7H** building materials — and the
  industrial tier, New World crops, keeping where nothing rots and goods with no use cut, each with its reason.
- **Audio bridge, HUD, winter shaders, the release workflow** (`METHODOLOGY.md §5–6`) — and, from Phase 4.5's leftovers,
  **full settings (D508) and ironman mode (D507)** (D789).

*Each phase ships playable and legible before the next begins. Pillars are not built in parallel.*

### The long-run arc (the pillars, unchanged)

Still the shape of the game, and still not to be built in parallel:
**skill growth and apprenticeship (2.1)** → **knowledge-based tech tree (2.7, depends on 2.1)** →
**systemic pressure: ~~soil~~ (dropped, D656), exhaustion, climate drift, disease (2.3)** → **living region and trade
(2.4)**. Desire-path roads (2.6) can land any time the cost field is worth extending. Biomes
(2.5) are deferred by choice (`environment-and-seasons.md §5.4`).

- **Carries a Phase 1 debt: make time-on-task personal (D28).** Vigour and skill should change
  *how long* a job takes, not only how much it yields. Villagers move in perfect lockstep —
  measured at 99.9% — because nothing distinguishes two people with the same home and the same
  job. Scheduled with 2.1 because it is a §2.1 change and it forces the food economy to be
  re-derived.

Each phase should ship in a playable, legible state before the next begins.

### The milestone map — what a run meets, and roughly when (Joe, 2026-09-15: *"build a 'milestone map' … and add to it as we progress"*)

The years are measured on the fixture and the shipped seeds, not promised; each row names the
decision that sets it. **Add a row when a milestone lands; move a year when a measurement moves it.**

| Year (about) | Milestone | Set by |
|---|---|---|
| 1–3 | The founding: a cart, a pile, the first huts; the first winter is the first test | D90, D143 |
| ~4 | A granary — the village has a store, and the birth gate reads it | D33, D38 |
| ~6–10 | A market beside the homes; the household walks to it first | D14, D372 |
| **8–12** | **Nomads — the first band knocks, in a spring (Joe's proposal, 2026-09-15; his call D563: their own clock, the hall widens them)** | `specs/nomads.md §4.1`, D563; ✅ built D565 |
| 15–19 | Literacy — the library gift, after fifteen years of a kept granary | D226 |
| from the library | **Kin up the valley** — a library near homes: a home within a 12-tile walk writes to kin, and a relative comes when there is a bed and food to spare, one a household a generation; 40 relatives against 66 nomads in ten years on his saves | D863–D870, `library-borrowing.md` |
| ~20 | The first mastery — a year-1 child masters a trade at 32 | D174 |
| ≤ 14 | **The mill and the bakery** — 5,000 wheat reaped; Year 14 in a ten-person one-farm harness village, sooner with more fields | D523, D524 |
| ~20 | **The workshop and the handcart** — 1,500 logs felled, counted at the stump; Joe's Hollowmere would light it around Year 20 (it lit at 2,511 in Year 34) | D675, D682, `workshop-and-the-carpenter.md §4.1a` |
| 25–32 | **The stone cottage** — the family tree: a 3rd generation and 20 people (Joe: *"his Year 30"*); older homes rebuilt one at a time | D716–D723, `house-tiers.md` |
| 70–86 | **The insulated manor** — a 5th generation and 45 people (Joe: 80–90) | D716–D723, `house-tiers.md` |
| 30–60 | The town hall — the last founder's death; measured at 30 and 58 | D252 |
| after 200 stone dug by hand | **The quarry** — painted rock that never runs out; year not measured | D500, `quarry.md` |
| after 50 iron dug | **The smithy, a gift** — then stone tools and iron tools; year not measured | D444, D446 |
| after the first iron tool | **The iron mine** — paid for, dug from a seam; year not measured | D449–D451 |
| after 50 leather handled | **The tailor's shop and the coat** — about five hunts; year not measured | D659–D667, `clothing.md` |
| at the first death | **The cemetery** — learned when somebody dies; the small one free, the medium and the large priced; a groundskeeper buries the dead and keeps it, a laborer between; year not measured | D905–D916, `cemetery.md` |
| once 10 people have lived there | **A wooden bridge** — two-fifths of every valley lies across the river; stone after 1000 crossings (Joe, 2026-11-07) | D547, `bridges.md` |
| ~51 (median) | **Trade** — the town hall's gift is the permission; a trading post on the bank and a boat every 2–3 years | D586, D587, `trade.md §8.2a` |
| later | Shining Rock — after some ore is mined; undecided | §5 |

### Joe's ideas, not yet scheduled (D913, D914)

Ideas Joe has asked to keep on the roadmap. **None of them has a W number or a phase, and nothing is built.** Each is in
his words as typed, followed by what a session has to settle before it is specced. When one is picked up it gets a
spec, its calls go to Joe, and it moves into the phase list above with a §7 entry. Until then it stays here.

1. **The elder's voice.** *"When unlocking techniques or buildings or new villagers nomads come to town, the village
   spokesperson should "tell" the player and thank them and treat them with reverence in the pop up alert - current
   eldest villager, AKA the elder - this helps the player get more familiar. i took the inspo from the Godfellas episode
   of futurama when malachai speaks for the beings that live on bender"*
   - **Which moments get the elder.** The candidates are the ones `RaiseMoment` raises today: a technique worked out
     (`KnowledgeSystem`), a building learned (`LearnedByDoing`, the gifts, the town hall in `CivicSystem`), nomads
     settling (`SimWorld.Nomads`), kin arriving up the valley (D863–D870), and the boat. Deaths, departures and the
     first death (the cemetery's, D908) are moments too. Whether the elder thanks the player for those, or keeps quiet,
     is a separate call.
   - **Who the elder is.** The one sim rule: the eldest living villager, with a tie-break, read when the moment is raised
     so it never needs storing. ⚠️ *"Elder"* is already a word in the game. `LifeStage.Elder` (D12) is every frail old
     villager, so a village can have six elders and one spokesperson. The spokesperson needs a name that doesn't
     collide, such as *"the eldest"* or a title Joe picks.
   - **When the eldest dies.** The next eldest takes over and speaks by name. Settle whether that handover is said out
     loud, for example in the epitaph or the next moment, and what happens to a village whose eldest is a child after a
     hard winter.
   - **The tone is new.** Today a moment is a narrator writing about the village in the third person (*"The village
     learned to write"*, *"Nomads have settled …"*), sometimes telling the player where to put a thing. It has never
     been a villager talking *to* the player. Thanks and reverence cast the player as someone the village knows is
     there. §0 and §1 don't forbid that, but nothing there has said it yet. Check it against §1.4 (stories come from
     people): a named speaker helps there. Check it against D577 (a moment in short paragraphs, each with a mark the sim
     names), so the speech doesn't grow the popup back. Check it against the log line every moment also writes
     (D232: a moment accompanies a log line, never replaces it).
   - **Both lanes.** The writing and the popup are the view's and the art lane's (a portrait or the speaker's figure,
     perhaps). The eldest rule and the speaker's name in the moment are the sim's: one small, derived, unhashed read.
2. **A terrain editor.** *"Carve new rivers/shape land? Aka terrain editor"*
   - **Before founding or in play.** This decides the size.
     - **Before founding**, on the new-game screen (`new-game-screen.md`, D477, D481), it is far smaller: nothing has
       been built, and no villager or flow field exists yet. But D18 says one seed reproduces the whole run, and the
       share code (D478) quotes a valley by its seed. An edited valley needs its edits to travel with the code, or it
       stops being quotable.
     - **In play** it touches everything that reads the ground:
       - the one cost field (§2.6, D15): carving water changes passability, and that clears every flow field
         (`pathfinding-and-water.md`; the drought entry already refuses moving water for this reason);
       - heights and steepness (`heights.md`, D735–D742);
       - bridges, which span water by row (`bridges.md`, D547);
       - the drawn river, read once from the water (`river-drawn.md`, the view's `RiverTable`);
       - the map in the state hash (D18).
       There are no fords: `pathfinding-and-water.md §11` question 2 still stands, and a carved shallow would reopen it.
       `SetTerrain` is already the one door for changes to the ground (`mutable-terrain.md`, D85). An editor would go
       through it, not around it.
   - **The §0.1 lens.** Shaping land is cosy. Ask whether it is also merely easier: §2.5's *terrain dictates viability*
     is a challenge an editor can remove. Settle what it costs, if anything, and who does the work: the player's hand,
     or villagers with a job, the way paving (§2.6) is labour.
3. **Flood.** *"Flood disaster at somepoint, like fire and drought."*
   - **Where it belongs.** §2.5, environment with teeth, beside drought and fire and blight (Phase 6's W8). It is not on
     W8's list today, so adding it there is Joe's call.
   - **What's already known.** The sim has the river and real heights (D735–D742), so *"low ground by the river"* can be
     derived from what is saved. A flood can be shown on the map before it happens, because the ground that floods is
     knowable.
   - **The Non-Negotiables it must keep.** §1.1 and §0.1's *no unforeseeable punishment*, the same sentence drought and
     fire are under (Phase 6 gate item 6):
     - it is foretold, with a warning the player sees in time to act;
     - it is legible on the map;
     - it is answerable, by building higher or by something else Joe names;
     - it never wipes a village without being readable ahead of time;
     - its pace is meditative (§1.2), with nothing to rush.
     Today a home is lost to wear only after years of being seen worn (D552). A flood should be no harsher than that.
   - **The same trap as the editor.** If the water itself spreads, passability changes and every flow field clears.
     Flooded ground that stays walkable, or a cost on the field rather than water, avoids it.
4. **Kith of Death, an achievement (D914).** *"Kith of Death, achievement awarded for losing your whole village in the first
   winter."*
   - **There is no achievements system today.** The one *"record of achievement"* in the design (§4's queue after Phase 2;
     `skills-catalog.md`, `tech-tree.md`) is in the world: the town hall's collections, *"this village once had a master
     farmer"*, kept forever because it grants nothing. That belongs to a village. An award to the player is a new thing.
   - **Where achievements live.** Per save, so a village carries them like its collections. Or per player, kept beside
     the settings outside any save (`settings-persistence.md`). Per player is what the word usually means. It also meets
     ironman mode (D507, unscheduled, Phase 8): with a reload a step away, is an award earned?
   - **How it's shown.** A moment popup (`RaiseMoment`), a list somewhere on the title or pause screen, or both. If the
     elder's voice (idea 1) is built, decide whether anyone speaks for a village that has nobody left. Today the
     re-founding says nobody is left to speak (`nomads.md §4.6`, D567).
   - **Whether others come with it.** One joke award with nothing beside it reads oddly. A small set (the first mastery,
     the first stone house, a fifth generation) would turn it into a system with rows in the data file, like everything
     else here. Joe decides the set's size.
   - **It's knowable.** The game runs on after a village empties: the empty-village banner (D313), then the re-founding a
     few years on (D567). The valley's emptying is derived (`SimWorld.EmptiedAtTick`), so *"everybody gone before the
     first winter ended, never re-founded"* can be read without a new fact.
   - **The tone is tongue-in-cheek, and that's fine** as long as it never pushes play toward losing. §0.1 says *you lose
     villagers, not runs* and *the challenge is in the planning, never in the punishment*. An award for the worst
     opening is a wink at a player who has already lost, not a goal. Keep it hidden until earned, never a target on a
     list, so nobody starves a village to tick a box.

5. **A cook, and hot meals at the tavern (D935).** *"what about eventually making full meals and upgrading the pub to serve
   food/meals with a chef/cook?"* — *"cook and hot meals should be sometime after W6 because they are part of the upgrade/unlock
   roadmap"*. Placed after W6, on the upgrade/unlock roadmap; nothing specced.
   - **One good, no recipes** (`food-catalog.md §7` refuses a recipe tree): a cook makes a *hot meal* on W1's batch row from a
     share of every group the granary holds; it counts as **every group that went into it** (health, W6) and fills longer, as
     bread does. Served at the tavern of an evening or carried home; its card says what went in.
   - **One cause, one system (D797):** the tavern's comfort stays contentment's; the meal's variety is health's.
   - **It is where `health.md §5.7`'s meal rule must be built**, if Phase 7's foods have not brought it first.
   - 📝 **Placed, proposed (D1032): Phase 7's pack 7G, the kitchen** (`phase7-content.md §4`) — ✅ his call 3 (D1033).
6. **A roadmap of every food and meal (D935).** *"after this section is done maybe we should list out all foods and meals and
   roadmap that"* — after W6, a docs piece: every food and meal, its group (five, poultry its own), its nutrition, what makes it
   and when it unlocks, with `bclone-tracker.xlsx`'s Food tab brought into line (it lists Beef in game — the herd gives *meat* —
   Flour as a food, and Ale still on a branch).
   - 📝 **Written (D1032): `phase7-content.md §8.1`** — every food row of his tracker given a home, with the rest of the
     backlog (253 rows); ✅ its five calls answered as recommended (D1033); the coordinator brings the workbook into line.

### What maturity looks like (a proposal, Joe's to schedule — D963)

⚠️ **A proposal, not a schedule.** Nothing here moves W1–W13 (`systems-complete.md §5.1`) or Phases 7–8; the three **new items**
below are unscheduled and sit in HANDOFF's ⏸️ list for Joe. Joe, to the coordinator: *"Yes, record it."*

1. **A whole run has a shape.** One lineage over **150–200 years**, in eras: **founding** (survival), **establishment** (the
   pipeline), a **middle age** (masters, books, the region, trade), and a **late age where the village's own past bites** — woods
   cleared fifty years ago, paved roads fossilised where the village used to be, a lone herbalist of 68, a run of hard winters,
   disease along the trade routes. The milestone map (above) runs out around **Year 50–86** today (the manor, 70–86); a mature
   game has new questions for **Years 80–200**. That late age is **§2.3, the least-built pillar**, and **W8 (drought) starts it**.
2. ⭐ **The game tells the story back — the largest gap.** §0's *people stories* happen today but are scattered across moments
   and the log. **A chronicle:** a browsable family tree, each villager's life in a few lines, the cemetery as a record (W4's
   graves), and an end-of-run history of the valley. **NEW ITEM, unscheduled;** recommended **after W13 and before Phase 7's
   variety**. ⚠️ What exists is not it: *"the family tree"* in this repo is house tiers' **generation gate** (D716–D723, the
   milestone map's 25–32 and 70–86 rows), not a screen; the *"chronicle jump"* Joe parked at D395 (*"more complex than fun"*)
   was a jump through time, not a record; and **the sim keeps no parent links** (HANDOFF ⏸️, D865's known gap — a villager
   has a `Generation` count and a household), so a family tree needs them first.
3. **Two runs end differently.** §2.7's broad tree with trade-offs that **exclude each other** — today a long run learns nearly
   everything (the great library rewards knowing every technique) — and **a second valley archetype** (§2.5, deferred by
   choice; the new-game screen ships one, D477–D482). Both are **Phase 7** material.
4. **Readable at 200 people.** Measured villages are mostly **10–50** (30 of Joe's 37 lived-in saves are under 50,
   `health.md §6.7b`). At maturity W13's town-hall tabs and knowledge screen answer *what is at risk now*, and a 200-year run plays at
   speed with a clean log.
5. **Not systems.**
   - **Sound — NEW ITEM, unscheduled.** The repo has **no audio files at all**, and a meditative game (§1.2) leans on it: **a
     sound pass, a third kind of work beside systems and art.** ⚠️ Phase 8's *"audio bridge"* (above) is the engine plumbing,
     not the sound — it cites `METHODOLOGY.md §5–6`, which says nothing about audio.
   - **A first hour that teaches itself — NEW ITEM, unscheduled.** There is **no onboarding plan** (the one mention is
     `building-placement.md`'s *"a gentle tutorial"*: the first zone the player sees).
   - **Modding, full settings and ironman** are already Phase 8 (above, D789).
6. **The order proposed:** finish **W8–W13** → **the chronicle** → **a sound pass alongside it** → **variety and a second valley**
   → **v1 polish**. All of it Joe's to schedule.

### v1 milestone (release)
`v1.0.0` is the first real public release — declared when the game is a coherent, stable, enjoyable whole (not tied to a specific pillar count; it's a judgment call made with Joe). At that point the release machinery activates: `CHANGELOG.md` gets stamped, the version source is bumped, and pushing a `vX.Y.Z` tag triggers the GitHub Actions build of a Windows `.exe` release. Process details live in `METHODOLOGY.md §5–6`. Nothing about releases needs to run before v1 — the workflow is tag-gated and dormant until then.

> **Process note:** engineering standards for every phase — spec-first, unit tests, the determinism test, QA/Definition of Done, and error logging — are defined in `METHODOLOGY.md`. Follow it alongside this build order.

---

## 5. Open Decisions (resolve early, record in Decisions Log when settled)

- [ ] **⭐ LOGISTICS — THE MECHANIC (Joe, 2026-10-31, D669: *"i say look at changing the game"*).** The number
  (D668, `specs/logistics.md §5`): in ten of his established villages **a fifth of every adult's ticks is the
  household's shopping**, a 17–32-tick round trip at the median, because **each village has one market, placed once,
  for 7–36 homes** while the housing paint spreads (a home goes where the paint is, D381); the market stands no nearer
  the homes than the granaries, so D372's market-first rule is not the cause (§5.5). The unattended control, whose
  homes stay 4–6 ticks from its one store, spends 3–13 %. **Candidates, none chosen, each measured on `ZzLogistics`
  before it is typed:**
  - **(a) A handcart** — Joe's *Heavy Haulage* / Cartwright node (`tech-tree.md §9.3`): a shopper or the marketer
    pushes three or four armfuls a trip, learned by doing; ⛔ blocked on the owed workshop + carpenter + hammer slice
    (D553 call 6). Carts make paths as they drive (D587 call 8) and roads pay them back — §2.6's own loop — and a cart
    is a thing on the map. By arithmetic the share falls toward the control's; a cart slower off-road is what to measure.
    ✅ **BUILT, PLAYED AND MERGED (D686–D690, 2026-11-05; `handcart.md`): Hollowmere's Fetch share 17.6 → 11.3 %.** ▶️ **Joe's
    calls the same day:** the marketer's and merchant's carts are the next slice (one more owner of the same good); the ox
    cart stays the *Heavy Haulage* node (draught animals, herder + builder), later — the handcart does not upgrade.
    ✅ **THE TRADES' CARTS BUILT AND MERGED (D692–D695, 2026-11-05/06; `handcart.md §13`), unplayed: Oakhaven's Market bucket
    9.1 → 8.2 %, counter trips 18.3 → 14.4 a marketer-year; ⏸️ half the counter trips still start at home on foot — Joe's call.**
    ✅ **His call: the first leg (D696, 2026-11-06, `handcart.md §13.2a`) — carted counter trips 58–74 %; ⏸️ the one-armful restock
    under a parked cart is what the measurement points at next, and it is his.**
    🔨 **His question (D700, 2026-11-06, `handcart.md §13.2b–c`): the marketer and the merchant take the building's cart home for the
    night and leave the doorstep carted — built, measured on twelve valleys with a before-arm (the Market share −0.35 points in 11 of 12,
    two-thirds of the first legs gone, trips unchanged); the restock knob `restock_short_armfuls_with_cart` built at 1 (D372 to the
    letter) and measured at 3 (−0.85 in 12 of 12, trips −1 a marketer-year in 8 of 12, the shoppers' share unmoved); on
    `worktree-slice-cart-home`, unplayed, unmerged; ⏸️ the knob's number is his.**
    ⭐ *Recommended as the structural answer.* 💭 **Thought through, D670 (Joe: *"lets just think through what this means
    across all aspects first"*) — `specs/handcart.md`:** a household's good, parked at the home, spares in the warehouse
    where tools live; made by a carpenter at a new workshop building (the hammer dropped — D617 gave the builder a
    tool), gated on the building, not a node; three armfuls a trip, worn by trips, slower on grass than on the path; its
    first pass wears the line to a path (D587 call 8); drawn as a chip beside the home and a rectangle behind the dot.
    **✅ All six calls made as proposed (D672, *"Yes, all six"*; `handcart.md §10`): the design is settled, nothing
    built; Slice W (workshop + carpenter) is next, then Slice H.** 📝 **Slice W specced (D674,
    `specs/workshop-and-the-carpenter.md`); its five calls answered (D675) — learned by felling wood at
    `workshop_unlock_logs` **2,500, his number (D676; 1,500 since D682, after play)**; nothing open on the spec.** ✅ **Slice W BUILT (D678, 2026-11-01),
    unplayed, unmerged on `claude/slice-workshop-2083f6`; Slice H next.** ✅ **W played and merged (D682, D684). ✅ Slice H BUILT (D686–D689), PLAYED (Joe, 2026-11-05: *"the cart stuff seems pretty good"*) AND MERGED INTO `main` (D690): the cart owned, fetched, pushed, parked, seen; `cart_armfuls` 3 (swept), `handcart_uses` 150 (measured ~46 years; his call), the slow grass walk and the cart's track (measured: no webbing). Hollowmere's Fetch share 17.6 → 11.3 %, trips 5.69 → 3.49 (`logistics.md §6.1`). Joe plays, then this candidate closes at his word.** ✅ **Played and merged (D690); the candidate is closed. 🔨 The trades' carts — one more owner of the same good — are being built (`handcart.md §13`, D692 onward).**
  - **(b) The marketer's round, bounded** — deliveries to homes beyond N ticks of the market, the near ones still
    shopping. Half of D372 back (Joe deleted deliveries: *"constantly going back and forth to homes"*); with one
    marketer to 7–36 homes the walking moves to two pairs of hands rather than vanishing, unless he has (a).
  - **(c) A neighbourhood store** — a small market, few goods, stocked by the marketer; the market is 35 logs and 30
    stone already, so this is the player's own answer at a smaller price, with D668's legibility sentence (the brush
    and the card name the shop walk) telling them when. *Recommended as the near-term play beside (a).*
  - **(d) *Nearby* given a meaning** — a storehouse when the market is further by more than X ticks. Worth 0–7 ticks a
    trip on this sample; cheap; a step back from D372's sentence. ▶️ **Joe's pick (D670), swept first
    (`logistics.md §5.6`):** of 148 homes in his ten villages, 54 switch at X = 2 (most to save 3–4 ticks past a market
    standing beside the granary, which is D372's own layout), **18 at X = 4, saving 5–15 one-way — 10–30 on a 29–31-tick
    round trip** — so `market_detour_ticks` **4**. ✅ **Built (D671):** one clause in `NearestShopHolding`, the knob
    validated, two guards (`AHouseholdWalksPastAFarMarketToTheGranary` pins the edge from both sides), red-checked 2 of 2.
    Not a fence (D201): nobody is refused, the margin only picks between two stocked shops.
  - ⛔ **Not re-proposed:** a bigger larder (trips are consumption ÷ armful, D537 — size moves *when*, not *how many*),
    a bigger armful alone (D537 measured 80), a porter trade (D357 — the Marketer is the porter).
  **Whichever lands, the legibility sentence rides with it** (D112: a fence you can see), and house tiers (D206) stay a
  separate item. ▶️ Joe picks or orders; the pick gets its own spec, measured against `logistics.md §5` first.

- [x] **Engine / language / tech stack.** ✅ Resolved 2026-07-25 → **C# (.NET 8) + Godot 4**, sim in a Godot-free class library. See Decisions Log D1.
- [x] **Determinism strategy for floats** ✅ Resolved 2026-07-25 → **integer-only sim state; fixed-point `Fixed` (Q32.32) introduced when a system genuinely needs fractional math.** See D2.
- [x] **Data file format** for content/modding ✅ Resolved 2026-07-25 → **JSON** via `System.Text.Json`, comments and trailing commas allowed. See D3.
- [x] **⭐⭐ IS FISHING ACTUALLY A STEP UP FROM FORAGING? ✅ RESOLVED 2026-09-03 → `fish_yield` 100 → **300**, and it is now (D288). Joe: *"raise fish yield ~2.5x"*. ⚠️ **2.5× was not enough and the measurement said so**: 250 reads **691 against a forager's 721 — still short**, so the letter of the ask would have failed its own purpose. **300 reads 830, about 1.15×** — a step up a player can feel rather than one inside the noise. *Original entry, kept for the reasoning (D286):* His design call was *"a step up from foraging in terms of food per worker — foraging is bottom of the totem pole."* ⛔ **Measured with demand held open, a fisher brings 311 food per hundred ticks worked against a forager's 721 — less than half.** It is not the walk to the river either: **a cast is 100 food for ten ticks where a gather is 77 for three**, so fishing loses on the work itself. ⭐ **The old guard compared one cast against one trip (100 vs 77) and called that a win** — the only sense in which fishing has ever been a step up. ⚠️ **Closing it means roughly 2.5× `fish_yield`**, a real balance change to a number Joe has just played and approved, so it is not taken unilaterally and no test asserts it. ⭐ *The counter-argument for leaving it alone: fishing's value may be that it never runs out and works in winter, not that it is efficient — in which case the DESIGN sentence is what should move, not the yield.*
- [ ] **⭐ A CROP THAT STANDS INTO WINTER — AN UNLOCK, NOT A RULE CHANGE (Joe, 2026-09-05).** Confirming D300's winter rot he added: *"this is fine and is what should happen … unless the user 'unlocks' a buff that allows crops to last into winter days, but that's a different thing."* ⭐ **It belongs in the tech tree** (§2.7, Phase 4): a technique somebody works out that keeps a standing crop alive past the first frost, so the use-it-or-lose-it deadline moves rather than disappears. ⚠️ **It is a buff to the DEADLINE, not to the yield** — which is what keeps D300's trade intact: the crop still rots eventually, the player just gets more of the winter to notice. ⛔ Unscheduled, and deliberately not folded into D300.
- [x] **Trample/decay tuning values** (thresholds, decay rate, discount cap). ✅ **Resolved D358 (2026-09-11), by measurement rather than iteration:** in the shipped valley a busy tile is trodden 10–18 times a season, the median trodden tile ~5, a lone forager's route 1 — so decay **4** a season, worn at **12**, packed at **40**, costs **9 / 8** against grass's 10 (the cap: a packed detour a quarter longer than the straight walk still loses), hysteresis one decay wide, routes re-priced once a year. The numbers and the reasoning are in `data/sim.config.json` and `specs/desire-paths.md §3`. ⚠️ *Still open inside it: paving (§2.6's player half) and whether 6.8% quicker walks / +18% population over fifty years is the balance Joe wants — his to look at.* *(This said "will need iteration in Phase 3" for a year; corrected 2026-08-28; built 2026-09-11.)*
- [x] ⭐⭐ **THE MARKET IS A SHOP, AND THE MARKETER STOPS DELIVERING (Joe, 2026-09-13) — specified in `storage-and-distribution.md §14.9`, ✅ BUILT (D372, 2026-09-15), played since.** Plus his later rule: the household goes to the market first, to a storehouse only if no market is reachable or none holds the good.** *Original entry:* Villagers already shop at the market and the marketer already stocks it and clears buffers (D370); what is new is **no home deliveries** (the dead-larder collection stays; §14.4's market-off survival test is the acceptance test), **per-market per-good limits the player sets** (hashed; the derived `MarketStockWanted` stays the default; the control is a row on the market's card), and **a household fetches at ≤ 50 % of a larder's target** (Joe: *"not as soon as it is below 99%"*), the 20 % emergency restock staying as the floor. ⚠️ Measured before it merges — population on the D370 harness, and household trips per household-year, which should roughly halve. Its own slice after the UI cards' mockup is agreed, or before, at Joe's call.
- [ ] ⭐ **THE SHINING ROCK (Joe, 2026-09-12):** an unlockable gift like the library and the town hall — a tribute to Shining Rock Software, Banished's creator. Found after mining some volume of ore; what it does for the village is undecided. *A thought for later, recorded so it is not lost.* *(Designed: W12, `specs/gifts.md` — a tier-2 gift struck by a master miner once 500 iron is dug and the hall stands; word of it brings the carter and the bands, D1114.)*
- [ ] **⭐⭐ THE TOWN HALL — a gift, earned by the village outgrowing its founders (Joe, 2026-08-28, D251).** ⛔ **Not a knowledge building with extras.** It triggers **nomads**; it **itemises everything** — crops, animals, technologies, techniques, buildings, *"in a collectors' sort of way"*; it carries **charts of population, food produced and consumed**; and §8's knowledge screen is **one tab of it**. ⭐ *The village's administrative self-awareness, which is what a settlement builds when it stops being a household and becomes a place with a past.* ⚠️ **Literacy is not a prerequisite** — a granary is necessary and cheap, and will usually come first anyway. **✅ THE TRIGGER IS SETTLED (D252, 2026-08-29): THE LAST FOUNDER DIES — and the gift is a *tribute/monument to the founding members*, which is what makes it free.** ⛔ Not a threshold: *founders outnumbered by the native-born* was the alternative and was declined, because a ratio crosses in silence and a funeral is an event the village already narrates. ⚠️ **One guard is required: somebody has to be left alive** — the last founder dying in an empty valley is the village ending, not the village outgrowing anybody. ✅ **Slice 1 built (2026-08-29, `town-hall.md`) and fishing and hunting after it (D282–D293); slices 2–4, with §8's knowledge screen as a tab, are Phase 6** (§4). *This said "it is the next build" until D640.*
- [x] **⭐⭐ DOES GATHERING THIN THE COPSE? ✅ RESOLVED 2026-09-05 → NO — ONLY FELLING DOES (Joe, D297).** *"Foraging food should only deplete if the woodland around the hut is felled."* So `gathers_per_thinned_tile` **stays 0 for ever**, kept as a modder dial rather than deleted — it ships off and `CopseThinningTests` already guards both states. ⭐ **The pressure D256 asked for still exists, through the front door instead:** felling a wood costs the village its foraged food AND its game, so the tension is **wood against food**, felt every time the player cuts for a building. *Superseded entry, kept for the reasoning:*
- [◐] **⭐⭐ THE COPSE THINS UNDER USE — BUILT AND SHIPPED OFF; THE RATE IS JOE'S (D257).** `gathers_per_thinned_tile` is in `data/sim.config.json` at **0**. Flip it to **3** to feel it (measured: a worked ring holds 49.8% mature wood against 55.8% unworked, averaged over a regrowth period); **1** swings hard, **12** is barely visible. ⛔ **Turning it on moves five goldens** — one deliberate commit once he picks. ⚠️ **An unattended harness cannot judge the rate**: population there is granary-capped, not food-capped, so the pressure only exists in the regime he plays. *Superseded entry, kept for the reasoning:*
- [x] **⭐⭐ THE COPSE SHOULD DEPLETE, AND SEATS CANNOT MAKE IT (Joe, 2026-08-29, D256).** *"The player cant milk one forager hut for the whole game — the copse of wood isnt infinite."* ⭐ **Measured and confirmed: one hut at seven foragers carries a 44-person village from year 70 to 110.** ⛔ **Capping the seats was built and reverted** — at 5–6 the good valleys are unchanged and the poor one gets worse; at 4 Phase 3's apprenticeship pillar inverts; at 2–3 two valleys in three die out. **The lever is yield against regrowth** (`forests-and-gathering.md`), not how many people fit in the hut. ⚠️ **A gathering yield that falls as a ring is worked is the shape to look at** — it is the farm's per-site memory one building over — and it is **unscheduled and unspecced.** *Joe's call on whether the answer is slower regrowth, thinner yield, or a ring that remembers.*
- [◐] **✅ BUILT (D565–D567) AND PLAYED — SIX NOTES (D568, 2026-10-12) ARE THE NEXT WORK: ⛔ the longhouse comes OUT (his call 3 reversed after play — the roofless build in the paint like everybody, and the game says in a standing warning when the paint is full), nomads not travellers, a Nomads switch, a walk-in from off-screen with a marker (✅ D573, view only; its window fixed in D575 after Joe saw nobody walk — D574; played: *"i saw them walk in"*; the bridge's news folded into the nomads' stop, D576; that stop in two short marked paragraphs, D577), "the pile" in the village's words, and the paths' gridding reviewed (a design call).** `specs/nomads.md`; ✅ **All six notes built and played; merged and pushed (D584).** *Their own clock* (a first knock in a spring around Year 10 — floor 8, hash-spread to 12 — then every 6–10 years, 4–8 once the town hall stands, which also adds a family: **D251's "the hall triggers nomads" is amended to "the hall widens them"**); *one or two families, scaled* (a share of the village, 2–8 people, each family a new surname — the cure D558 waited for); *the longhouse repurposed* as the communal house, learned at the first knock (Joe: *"there's no other need for it"* — D42's one exception, a dwelling placed by a button that is never a family's home); *re-founding automatic*, a few years on. Measured first (D564): an unattended valley at Year 10 is eight people in two housed families, so every share rule sends a couple; Joe's own villages are one surname from Year 50; a band of two or four is housed the same year wherever the player has painted, and the cost is food, never a roof. *The sketch below is kept as the design's source.*
  **⭐⭐ NOMADS — ~~arrivals the player may refuse~~ arrivals the switch allows (D572: *"if nomads are on, that is the permission"* — the per-band yes/no was built as a card with two buttons, sat in a fold Joe never opened, and came out), and the way a dead village comes back (Joe, 2026-08-23).** ⭐ **They bring new surnames — the only cure for a closed village's name drift** (D558: Joe's Year-88 village was all Wright; two founding names, nothing bringing a third, and the older-partner rule favouring the earliest-born family; his call: *wait for nomads*). ⭐ **Now has a home: D251 makes the town hall what triggers them.** ⚠️ **Joe, 2026-09-15: *"should the first nomads arrive around year 10? that could be a way to introduce a new mechanic and give needed growth at a time when it may start to lull."*** — a tension with D251's trigger (the town hall comes at 30–60): either a first arrival on its own clock (a floor of ~10 years, the hall unlocking the *recurring* visits) or the hall moves; decide in Phase 6, on the milestone map. *"They come every X years (random with a floor) with Y nomads looking for homes. User can allow or deny. No harm no foul if denied. If they are allowed, they are immediately unhoused villagers and will freeze without houses of their own."*
  - **~~⭐ Communal housing is the mechanic that makes accepting them a decision rather than a gamble.~~ Built as the longhouse (D566) and removed after play (D571, Joe: the roofless build in the paint like everybody, and the game says when the paint is full).** *The sketch, kept:* Nomads live there while they wait for homes of their own; **they do not partner or have children while in it**, they work any job from laborer up, and **the communal house needs its own food and firewood larder**. So saying yes costs you fuel and food immediately and buys you hands — which is §0.1's *challenging but cozy* in one control: a real cost, a visible remedy, and no way to be blindsided.
  - **⭐⭐ AND THE PART THAT IS THE BEST IDEA IN IT: a dead village can be re-founded.** *"If a village completely dies out, and the player doesn't quit and just waits a few years, a nomad group can come in and revive the village."* They arrive as **a special foursome the game recognises as re-founders**, inheriting the buildings that still stand — **with the library decayed and some buildings crumbled.** This is §0.1's *recoverable by design* taken to its limit: **D143 says an unattended village is supposed to die out, and this makes that an event in a longer story rather than the end of the run.**
  - **⛔ IT HAS A HARD PREREQUISITE THAT DOES NOT EXIST: building decay and maintenance.** Joe: *"we need to eventually add that the building profession also takes care of building maintenance and add a slow decay function to all buildings with visible differences in decay levels."* ⚠️ **This reopens D65**, which resolved *"does maintain mean buildings decay?"* as **repair after damage, no decay on a timer** — so taking it is a deliberate reversal, not a detail. ✅ **The prerequisite exists now (D554–D555, `building-condition.md`): a thing left unmended for 20 years is a closed ruin that stands on the map.** The revival scene is what argues for it: *ruins you inherit* need a decay model to be ruins.
  - ~~**Not scheduled.** Wants the tech tree (for the library) and a decay model first.~~ ✍️ Specced D564; the decay model shipped D554–D556.
- [x] **⭐ HOUSE UPGRADES, AND FIREWOOD IS THE AXIS (Joe, 2026-08-23).** ✅ **The ladder is specified (D206, `TECH-EXAMPLE.md`): Wooden Cabin *(high burn)* → Stone Cottage *(50% less)* → Insulated Manor *(80% less)*, gated on Masonry & Stonecutting then Advanced Joinery.** ⚠️ **The mechanism is settled; the 60–80 target is NOT, and the warning below still stands in full** — it is a 6–8× change to a derived burn, not a dial. *"Want each house to use 60–80 firewood per winter… house upgrades (i.e. the house in-game now is a wood hut, uses lots of firewood; next is a stone house and uses less firewood, etc)."*
  - **⭐ It gives the tech tree something domestic to unlock**, which everything on the board so far is about production. A better house is the first upgrade the player feels *at home* rather than at work.
  - ⚠️ *(The "6–8×" below and in §4 is dated — measured against the burn of 2026-08-23, 8–10 a winter. Today's is **24** (D365), so 60–80 is **2.5–3.3×**; `house-tiers.md §2`, D716. Still measured before typed.)*
  - ⚠️ **The number is a target, and the current burn is derived rather than typed** — D189 found the reachable numbers over a thirty-day winter are **8, 10 and 15** logs at one log a burn, because the cost is `ceil(days_per_season / interval) × firewood_per_winter_day`. **Sixty to eighty is a different order of magnitude**, so this is not a dial: it changes the grid, the woodcutter's quota and the shed's size together. **Measure before typing anything** (METHODOLOGY §3).
  - ⚠️ **And D189 already measured that firewood is not what makes winter dangerous** — +25% burn produced **zero cold deaths** and only a thinner woodpile. A 6–8× burn is a different claim and wants its own measurement; *"winter is a rhythm the player learns, not a recurring crisis"* (§0) is the line it must not cross.
- [ ] **⭐⭐ MORALE — a real per-villager system, and whether it becomes pillar §2.8 (D207, 2026-08-24).** **📝 Re-specced as *contentment* on `slice/morale` (D797): the player's word, health kept a separate system with no cause shared; ⏸️ six calls Joe's (`morale.md §10`) — the pillar is call 1; the sequencing question below is answered (the nomads are built).** **✅ All six as recommended (D798): it is pillar §2.8.** Settled: **held per villager**, and it does **exactly two things — people leave, and households have fewer children.** ⛔ *Work slows* and *sickness/shorter lives* were both offered and **both declined**, which is what keeps it clear of §1.1's invisible multiplier and §0.1's death spiral. **Leaving is a release valve, so the system self-corrects rather than running away.** `specs/morale.md`.
  - **What is open is its status, not its shape.** It is currently a spec plus this entry; **promoting it to a numbered pillar is one line and is Joe's call.**
  - ⚠️ **And one sequencing question:** departure is the one genuinely new mechanism — *nothing in this game removes a living villager today* — and **departures without arrivals is a one-way valve**, so it may want to land with the nomads entry above rather than before it.
- [x] ✅ RESOLVED 2026-08-26 (D223) → the VILLAGE fixture follows the game; Phase 0 keeps its own world. **⛔ THE TESTS AND THE GAME DISAGREE ABOUT FOOD, AND D219 MADE IT VISIBLE.** `Phase0Fixtures.Plenty` — which `VillageFixtures.Village` and therefore most of the suite is built on — runs **`FoodPerMeal = 5`**, while `data/sim.config.json` runs **`4`** (Joe, 2026-08-23: *"lower food consumption -20%"*). **The fixture never followed.**
  - **⭐ The granary was hiding it.** While capacity was *derived*, each config quietly produced its own building — **2,850 units for the tests, 2,310 for the game** — so the two never had to agree and nobody noticed. **A stated size cannot hide it**, which is a point in favour of stating it.
  - ⚠️ **This is METHODOLOGY §3's shipped-versus-fixture warning, exactly**: *"the two drift, and the gap is where bugs live."* It has already produced **D48, D49 and D50**.
  - **What it means today:** every guard in the suite is asserting against a village that eats **25% more per meal than the shipped game does.** Not wrong, but not the game either — and the closer a guard is to the food economy, the less it says about what Joe plays.
  - **Not fixed with D219, deliberately** — bringing the fixture to 4 moves goldens for a *food* reason, and mixing that into a granary change would make both unreadable. **Joe's call whether the fixture follows the game.**
  - **✅ DONE (D223), AND IN A NARROWER PLACE THAN THIS ENTRY NAMED.** `FoodPerMeal = 4` goes in **`VillageFixtures.Village`'s override block, not in `Phase0Fixtures.Plenty`** — the seam the calendar was fixed at (D49/D50), for the same reason. Phase 0's fixture is deliberately *not* the game: fifteen-day seasons, no firewood at all, its own hunger rate and gather yield, with a spec written against them. **The defect was never that Phase 0 differs; it is that the VILLAGE fixture inherited a number it was not supposed to.**
  - **⭐ Four goldens moved and four held, and the four that held are the proof.** `ShippedFiftyYearHash`, `SkillTests`' shipped arm, `GoldenMapHash` and all three `PerSiteYieldTests` arms are byte-identical — every one of them runs the **shipped** config. *A change that claims to be scoped to the fixture is only scoped if the shipped goldens do not move.*
  - **⚠️ AND NOT ONE FOOD-ADJACENT GUARD REDDENED, WHICH WAS NOT THE PREDICTION.** Population bands, granary-fullness and starvation guards were all expected to want triage; **none of them moved at all.** The village genuinely changed — four whole-village state hashes say so — so the honest reading is that **those bands are wide enough to swallow a 25% change in what a meal costs.** Reassuring or loose depending on your taste, and worth knowing before anybody leans on one as evidence.
- [x] **⭐ Foods with different nutritional values, and what that does to hunger (Joe, 2026-08-23).** ✅ **BUILT (D522), played and merged (D527); answered D520 (`food-chain.md §3`):** the floor stays solved at nutrition 1, the least an edible unit can be worth, so it holds for every diet; a better food holds hunger off for longer (`Villager.FullFor`, Joe: *"sates longer"*); every units reader under-counts it — the safe way. ⭐ **It has content now (D206):** `TECH-EXAMPLE.md` names six exotic crops, eleven livestock and ten wild game with distinct outputs — meat, milk, cheese, eggs, honey, fruit, grain. **The catalogue question is answered; the derivation question below is not.** *"When we introduce food types (fish, meat, wheat, corn, apples, chicken — and prepared meals) they will have different 'nutritional' value which will help vary villagers' rhythms depending on what food they eat."* Written up in `food-catalog.md §0`, which is the catalogue that lists the foods and says nothing about what any of them is worth.
  - **⭐ It is a third source of the variation D28 needed, arriving from content instead of from machinery.** Phase 3 had to *manufacture* it — a seeded rhythm drawn at birth (D190) — because two adults of one household ate on the same tick for ever otherwise. **Two people eating different things get hungry again at different times, for a reason the player can watch.** A mechanic that falls out of content beats one that has to be injected.
  - **⚠️ It lands on a derivation.** `VillageEconomy` solves the survival floor against `food_per_meal` — one number for one food. A catalogue of values means the floor is solved against **the worst food a village might be living on**, or the derivation changes shape. Answer that before typing any numbers.
- [x] **✅ Elders eat a dependant's share, like children.** ✅ Resolved 2026-08-23 (Joe) → **D191**. `MealCostFor` had one branch testing for `Child`, so an elder ate a full adult portion while producing at `vigour_min_percent` — not a ruling about ageing, but the other arm of an `if`. `child_food_share_percent` is renamed `dependant_food_share_percent` in the same breath, because a key governing elders while calling itself *child* is the name-that-lies this project keeps catching.
- [x] **✅ RESOLVED — D188 chose the words, D240 finished the job (closed 2026-08-28).** Joe's ruling was ***"forager and marketer win."*** `ProfessionName` is now the one place a trade is named and `TradeOf` lower-cases it; **D240 then found the rename had only ever covered the TRADE** — the building row still said *"gatherer's hut"* a year later, so the roster read *"Hattie, 39 — forager"* two lines above *"Work: gatherer's hut 1"*. ⭐ **Half a rename is how a settled decision comes undone**, and there is a guard for it now (`AHutNamedAfterItsTradeUsesTheTradesWord`). ✅ **The tail is answered (D591): the marketer's plural stays *traders*, and trade's new job is the *merchant*.** *It read:* `SimConfig.cs` gives the marketer `Name = "marketer"` and `Plural = "traders"`, flagged in the code itself as D188 unresolved. *Original note:* ~~`Main.ProfessionName` says **Gatherer** and **Vendor**; `Main.TradeOf` says **forager** and **marketer**.~~ The professions panel and the stock-limit rows use the first; the roster beside every villager's name uses the second. **Two vocabularies for one job is D148's finding in the UI**, and it is now load-bearing rather than cosmetic: the skill line under a villager's name reads *"Sixteen years as a farmer"* and had to pick one, so there are three places that must agree. Joe himself wrote *"vendor"* when asking about the market and *"marketer"* is what his roster showed him.
  - **The fix is one source, and the question is which words win.** *Gatherer/Vendor* match the build menu and the buildings; *forager/marketer* match the roster and the sim's own `JobKind` names. **Cheap to do and not mine to choose**, because it changes words the player reads everywhere.
- [ ] **⭐ Can the player put a *named* villager on a trade, and keep them there? (Joe, 2026-08-22.)** Raised in answer to D182's finding that **careers are discontinuous** — Agnes held foraging for 44% of her adult life against Mabel's 70% on trading, because D46's reshuffle moves people every three years. **Joe's ruling on the discontinuity itself: *"that is just the natural flow of life, which makes it acceptable"*** — so it is not a bug to be fixed. **What he wants beside it is agency:** a job dropdown on the villager inspector, and a *"permanent?"* checkbox that locks that person to that trade.
  - **⚠️ It is a genuine tension with D51/D15, not a straightforward addition**, and that is why it is here rather than scheduled. D15 deletes any public API that assigns *a named villager to a named workplace* — enforced by a reflection test — and D51 narrowed that to *signatures*, on the grounds that the player may set a **count** and a count is not this pattern. **A lock is the pattern D15 exists to forbid**, so taking it means re-opening that decision deliberately rather than by accident.
  - **Joe named the hard parts himself:** what stops overstaffing, and what happens when a locked villager would push a trade past its seats — auto-unstaffing somebody else, refusing the lock, or letting the quota be exceeded. **A lock also has to survive the person dying, the workplace being demolished, and the season standing their work down.**
  - **⭐ It is the natural home for the mastery pillar's payoff**, which is what makes it worth more than a convenience: *"keep Hattie in the fields"* is how a player protects twenty years of proficiency from the allocator, and it is the decision §2.1 wants them to be making. **Consider scheduling it with landing 2**, when skill first makes *who* holds a seat matter mechanically.
- [x] **How villagers stop moving in lockstep.** ✅ Resolved 2026-07-26 → **make time-on-task personal.** ⚠️ *This said "deferred to Phase 4 with the skill pillar" — the skill pillar is **Phase 3**, and D28 was discharged there by D190. Corrected 2026-08-28.* See D28. Kept below for the measurement and the reasoning.
  - Joe watched the village at 4× and saw people travelling as duos and trios rather than as individuals. **Measured, and it is near-total:** two adults of the same household holding the same job are on the same tile **99.9%** of ticks, with identical hunger 100% of the time and doing the same thing 99.9% of the time (30-year run, shipped config).
  - **It will not resolve by itself, and that is the important part.** This is not missing variability, it is *symmetry*: they start from the same home tile, walk to the same site by the same fixed `StepToward` rule, gather for a constant `gather_ticks`, and gain hunger at a uniform rate — so they even stop to eat on the same tick. Two founders in a household run the same deterministic program on the same inputs for their entire lives; the only thing that ever separates them is which one dies first.
  - Nor do the planned systems fix it incidentally. Desire paths (§2.6) share one cost field, so they *increase* synchrony. Vigour scales yield but not time, so a frail elder still walks in step with a young adult. Multiple workplaces (D19) help only when capacity or proximity happens to split a household.
  - **The candidates**, roughly in order of how diegetic they are:
    1. **Time-on-task becomes personal** — let vigour, and later skill (§2.1), scale *how long* a job takes as well as how much it yields. Most diegetic, does double duty for the skill pillar, and deepens D12: an old villager would not just bring back less, they would be out longer. Cost: `VillageEconomy` derives trips-per-year from a fixed round trip, so the derivation has to move to the worst case.
    2. **A seeded personal rhythm** — each villager gets a small offset, drawn once at birth from the seeded stream, before they set off. Cheap, deterministic, and true to life; people do not all get up at the same moment. Treats the symptom rather than the cause.
    3. **View-only stagger** — cheapest, changes nothing real. They would still arrive and leave together.
  - *Recommendation: (1), with (2) as a stopgap if the lockstep grates before the skill pillar lands.*
- [x] **✅ RESOLVED — the fence came down in D120 and per-site yield landed in D178 (closed 2026-08-28).** A home beyond the bound is *"a family the village feeds less well, not one it refuses to house"*, and `GatherYieldAt` has been per-site since D112. ⚠️ **This box stayed unticked while its own last two sub-bullets already read *"✅ the mechanism is settled (D58)"* and *"✅ SCHEDULED (D172) · 🔨 STARTED"*, and §4 queue item 3 said DONE.** *The reasoning below is kept because it is the clearest statement of why one global yield could not survive.* Original note: ~~**The 7-tile home-to-work bound is scaffolding, and the valley is barely used because of it.**~~ Joe, 2026-07-31, looking at a 120×80 map with the village occupying about twelve tiles of it: *"worst walk should be whole map, no? Why are we limiting?"* The answer for now is that `VillageEconomy` derives **one global `gather_yield`** by solving *yield = need ÷ (trips × vigour)* against the worst walk — so the worst case is not a check, it is **a tax on every household**. Widen it to the map diagonal and a round trip (403 ticks) exceeds the gatherable year (165 ticks): trips per year goes to zero and the economy has no solution at all. Make it solvable and the family two tiles from a berry patch gets rich for a stroll.
  - **But the question is right, and the bound has to go eventually.** The fix is not a bigger number: it is to stop having one global yield. Let yield be a property of the *site*, and let a household that settles far from work genuinely eat worse for it — which is what catchment is for, and which D32 already names as the interesting inequality. Until then the village cannot spread into the map D18 spent a slice generating.
  - **Not scheduled**, deliberately: it reopens the whole derivation chain, and D44/D45 were taken first.
  - **✅ The mechanism is settled (D58): per-site yield.** Two docs had described two mechanisms under this one bullet — per-site yield above, and *work-in-place* from an old handoff, where villagers travel to work and **stay**, eating on site, so distance becomes a one-off commute rather than a per-unit tax. They are **not** two halves of the same answer: per-site yield makes distance *mean* something, work-in-place makes it *cheap*. Joe's call is per-site yield; work-in-place stays on the board as a later slice that wants clothing to exist first. See D58. ⭐ **Work-in-place's farm-shaped half — *work from the steading* — is placed in Phase 5 as a look, by Joe (2026-09-11, D355); the 2026-08-22 branch is a record, the feature is a rebuild.**
  - **✅ SCHEDULED (D172, Joe: *"per-site yield behind skills-catalog"*).** The mechanism was chosen in D58 and the slice sat unstarted for a phase; **what moved it is that farming walked into the same wall independently** — a farm ten ticks from its store brings in 46% of what it sows against 93% next door, because `FieldTilesOneFarmerKeeps` is one number for every farm exactly as `gather_yield` is one number for every ring (D171). **It is §4 queue item 3**, behind `skills-catalog.md`. — 🔨 **STARTED, and D178's audit corrects this bullet: it is NOT the re-derivation this entry feared.** The 7-tile bound stopped being a fence in **D120**, and gathering has had per-site yield since **D112** (`GatherYieldAt`). **What was missing is the farm, and D58's second half — *distant sites pay better*, which nothing rewarded.** `gather_yield`, `MaxHomeToWorkTiles` and the fuel budget are **deliberately not reopened**, so D122's chain stays where it is. See `specs/per-site-yield.md`.
- [x] **Does "maintain" mean buildings decay?** ✅ Resolved 2026-08-01 → **repair after damage, no decay** (Joe). Buildings do not rot on a timer; the builder's hut repairs what fire or storm breaks. See D65. ⚠️ **Scheduled to be REVERSED in Phase 5 (D353, 2026-09-11)** — nomads and re-founding need decay; the Phase 5 spec records it as a reversal, with condition derived from built-at and last-repaired ticks rather than a per-tick counter. ✍️ **Specced (D552, `specs/building-condition.md`): wear on a derived clock, four states, the builders repair automatically from the hut — no click, nothing lost that was not seen worn for years.** ✅ **REVERSED — Joe's calls answered (D553) and the sim built (D554–D555): things wear, the builders mend, a ruin is closed and stays on the map.**
- [x] **✅ Fan-out variability on the map (view only) — BUILT, found 2026-08-28.** `VillageMap.FanOffset` varies both radius and angle deterministically from villager id (`FanRadiusTiles = 0.30f`), exactly as described. ⚠️ **No §7 entry records it**, which is why this line sat open over a shipped feature. Original note: Joe's note: people grouped on a tile currently sit on a perfect ring at a fixed radius, which reads as arranged rather than gathered. Vary both the radius and the angle a little — deterministically, from villager id — so a crowded tile looks like a crowd. Small, and purely cosmetic.
- [x] **⭐ GROUND QUALITY IS REMOVED (Joe, 2026-09-19, D395):** *"remove the 'ground' quality functionality from the game entirely — it's going to complicate things too much."* The overlay, the `g` key, the soil term in the crop yield and the derivation's reference soil go; ⚠️ the generator's soil draw stays as dead data until per-stage seeds make removing it free (D344/D392). Queued after the quarry spec. ✅ **BUILT (D470, 2026-10-03, `slice/per-stage-seeds`):** every tile reaps `crop_yield_per_tile`; the overlay, `G`, the Settings button and the inspector's ground sentence are gone; the soil draw went with per-stage seeds (D473).
- [x] **⭐ THE SMITHY IS A VILLAGE GIFT, AND THE VILLAGE STARTS WITH STONE TOOLS (Joe, 2026-09-19, D395):** the building appears in the menu after 50 iron mined (each node ≥ 50, so the first node cleared unlocks it); the smith makes stone tools and iron tools; stone is the weaker starting kind. ✅ **Built on `slice/quarry` (D444 the gift; D446 the two kinds — `tools-and-the-smith.md §9`), the kinds played by Joe (D447):** no iron seam held 50 until the quarry spec grew them; stone tools are today's tool to the unit and iron is the stronger (Joe's call — "the weaker starting kind" is relative, and the founding's floor does not move — measured: a village with only stone tools is D445's baseline to the person); the smithy's card chooses the kind, stone by default.
- [x] **⭐ TOOLS — WEAR PER USE, SLOWER WITHOUT; NEVER A BREAK YEAR.** ✅ Resolved 2026-09-11 (Joe, D353). `Goods.Tools` has existed since Phase 2 and is consumed by nothing (`wood-fuel-and-tools.md §7` deferred it *until there is a workshop to make them at*). The proposed *"starting tools break ~Year 4"* was a **cliff on a tuned survival floor** (D122: one tile moved, nineteen froze). ⭐ **An axe wears a little on every fell; a worker without a tool works at today's baseline and a tool is the bonus** — the novice-floor shape (D174) — so the starting tools are a gift that fades rather than a bomb. Uses-per-tool is **measured on the twelve-seed arm before it is typed**; the chain (iron → workshop → tools) is `TECH-EXAMPLE.md` content. Phase 5. ✅ **BUILT (D391, 2026-09-18)** — 150 uses a tool (about three years of one pair of hands), 25 % on yield, the smithy as the one building. ⚠️ One thing the ruling did not say and the build had to decide: the bonus is on **yield**, not ticks, because a percentage off a three-tick gather rounds to nothing while the same percentage off a fifteen-tick hunt is half again — Joe's *"slower without"* is the card's sentence, and his to overrule. ✅ **He did (D395): ticks at 34 % — and on the measurement, BOTH (D430):** ticks alone left tools worth about half, so a tool is a third quicker and a quarter more.
- [x] **⛔ THREE PROPOSALS REFUSED WITH THE REASON, SO THEY ARE NOT RE-PROPOSED (2026-09-11, D357, from a Gemini feature list Joe brought for review; Joe: *"I completely agree with all of your yays and nays"*).** *(i)* **Yard modules attached per house** — housing is the brush's (D42), the sim sites a house in its plot (D353), and *"passive home-tick benefits"* is the invisible multiplier §1.1/D14/D56 delete; the legible cousin is a kitchen garden tended as fallback work, later. *(ii)* **Path-conforming polygon footprints** — footprints are rotated rectangles with SAT collision (D331); plots are quarter-tile paint and already curve; a second spatial system is what `gridless.md §10.2` forbids. *(iii)* **Households as the unit of labour (or a "hybrid" with passive off-duty ticks)** — labour is per person by design: cost-first allocation (§2.2), no manual assignment (D15, reflection-guarded), proficiency per villager (§2.1, the pillar). Also noted as *already built*: market porters (the Marketer, D171), housing and conservation brushes (D42, D87, D146), the "why" inspector (D147). Accepted and placed: house tiers (Phase 5, D206), drought under the §0.1 sentence (Phase 5), diet → health (Phase 6), overlays as view-only toggles with the wear overlay in 4.5.

---

## 6. Progress Tracker

> **One line an item: its state and its D range (D1069).** The status banners this section held until D1069 — 1,965 lines
> of them — are in `docs/progress-archive.md`, verbatim. Write a new item as one line here, in the same commit as the
> work; the story goes in its §7 entry, not here. §4 is the roadmap; this is where it stands. If they disagree, that is a
> bug in the docs (CLAUDE.md).

**Current phase: 6 — "2D feature complete"** (§4; its exit gate accepted as written, D750–D751; systems complete its
seventh item, D774–D776). Phases 0–4 complete; Phase 5 closed at its gate (D748). Phase 7's content placed (D1031–D1035).

**Phase 6, in the order built** (§4's list, D750, and the workplan W1–W14, `specs/systems-complete.md §5.1`, D789):
- ✅ The school — merged (D752–D769), played and approved (D773); its two wordings fixed (D786–D787).
- ✅ Water as a household need — merged and pushed (D775–D783).
- ✅ The systems-complete review and its workplan — ten calls as recommended, merged and pushed (D788–D790).
- ✅ W1 the batch trade as a row — merged and pushed (D791–D796).
- ✅ W2 contentment — played, merged and pushed (D797–D811).
- ✅ W7 a second crop, barley — merged and pushed (D821–D831).
- ✅ W3 beer and the tavern — merged and pushed (D834–D850).
- ✅ W14 the market stall — merged and pushed (D851–D862).
- ✅ The library's borrowing, letters to kin — merged and pushed (D863–D872).
- ✅ W4 the cemetery and the groundskeeper — merged and pushed (D890–D918).
- ✅ W5 skill for every trade, and their techniques — merged and pushed (D919–D931).
- ✅ W6 health — the diet (D932–D946), fever and the herbalist (D951–D968), the infirmary (D981–D997); merged and pushed.
- ✅ W8 drought, then blight and fire — merged and pushed (D1007–D1024). W8 done.
- ✅ W9 paving — merged and pushed (D1025–D1028); the paved hop fixed (D1029–D1030). ⏸️ His eyes on it with the art.
- ✅ W10 warm clothing, sheep and wool — merged and pushed (D1036–D1053); sheep at the post (D1046–D1052); the boat's
  cargo line (D1054–D1055); his play notes, slice 1 (D1056–D1062); shearing at the fold (D1063–D1068).
  ✅ **The trade window, slice 2 — merged and pushed (D1074–D1082): the hand trade, the ledger window.** Its two
  faults — merged and pushed (D1091–D1093).
- 🔨 W11 the wandering carter and his cart road (was *the caravan*) — claimed (D1102), specced (D1103), re-shaped at his word (D1104, `specs/caravan.md`); ✅ his yes with the historian (D1105); ✅ built and switched on (D1106); his play's two finds fixed in the view (D1107, the track repainted D1108 and made to show D1109) — ⭐ merged into `main` at his word (D1110, `928da10a`); ⬆️ pushed (D1111).
- ✅ W12 the two gifts, the fountain and the Shining Rock — claimed on `slice/w12-gifts` (D1112); measured and specced (D1113, `specs/gifts.md`); ⭐ re-shaped at his word into the second tier of unlocks (D1114); ✅ built (D1115); ⭐ the fountain's square, from his play (D1116), kept off every yard (D1117); ⭐ merged into `main` at his word (D1118, `46f61743`); ⬆️ pushed at his word (D1119). *(Read "⏸️ the push" until D1119.)* *(Read 🔨 and "⏸️ his play and the merge" until D1118.)*
- ✅ W13 the town hall's tabs and the knowledge screen — built (D1120–D1124, `town-hall.md §12`), ✅ merged into `main` and pushed at his word (D1125, *"merge and push"*, `b8e72877`); last, then the gate. ✅ The first house's year on an older save put right, on load too (D1142, on `slice/cousin-bar`) — ⏸️ not merged.
- 🔨 Joe's two answers of 2026-12-10 — no sapling under any building (`gifts.md §14`), who was old on the People chart (`town-hall.md §12.12`) — claimed on `slice/old-and-saplings`, said back, his yes, specced (D1126); ✅ built, two goldens moved and proven (D1127); ⭐ merged at his word (D1128, `b6b692b4`); ⬆️ pushed at his word (D1129).
- ✅ Joe's Thornfield (2026-12-10: the homes before the woodcutter's hut, and the founders froze) — claimed on `slice/builders-and-firewood`, read from his save, his calls said back, measured (D1133, `multi-material-construction.md §3.4`); ✅ built: the woodcutter's hut free of stone, a building worked the day it stands, every cabin after the founders' two 6 stone (D1134, `labour-allocation.md §4d`); ✅ merged into `main` at his word (D1135, *"Merge"*, `4f855cc3`); ⬆️ pushed at his word (D1136, *"Push main"*).
- 🔨 The chronicle (D963's maturity item 2) — claimed (D1130); 📏📝 measured and specced (D1131, `specs/chronicle.md`); ✅ his five calls all as recommended (D1132); ✅ the village tree, a fifth Records tab — calls 6–9 all as recommended, the look mock A (D1137); ✅ piece 1, the sim's facts, built (D1138, `ChronicleTests`), ⭐ merged into `main` at his word (D1139, `172f97bf`), ⬆️ pushed (D1140); ✅ piece 2, the cousin bar, built on `slice/cousin-bar` (D1141, `KinBarTests`; one golden moved, proven by ablation) — ⏸️ not merged.

**Between the W items** (Joe's play notes and fixes, each merged at his word): Oakmont's bounce (D771–D772); the
established line (D784–D785); the Kith rename (D812–D813); play notes (D814–D820); the HUD (D873–D885) and its note 1
(D886–D889); play notes, batch 2 (D893–D904); move, revamped (D945–D950); the build cards (D970–D975); the lore panel
(D976–D980); the HUD play notes (D998–D1001); store limits by trade (D1002–D1006); the docs archive (D1069–D1071); the sim split, `SimWorld` and `BehaviorSystem` by system (D1086–D1088).

**Systems now:** ✅ Joe's play notes of 2026-12-06, merged into `main` at his word (D1094–D1101) — the build card, the
forester's rock, What's here on spoiled fields, the roads under Works, the well's reach 12, barley at 8,000, the band that walks in
and waits to be greeted. 🔨 W11, re-shaped at his word into the wandering carter (D1104, `specs/caravan.md`), on `slice/w11-caravan`; ✅ his yes with the historian (D1105); ✅ built and switched on (D1106); his play's two finds fixed in the view (D1107, the track repainted D1108 and made to show D1109) — ⭐ merged into `main` at his word (D1110, `928da10a`); ⬆️ pushed (D1111).

**Art now:** `art` in `.claude/worktrees/art`, level with `main` after A451 (the Records window redesigned, A450, merged at his word, `5ebf88ee`); not pushed. Its queue is the 🎨 items in HANDOFF's ⏸️ list.

## 7. Decisions Log

> **Where the log lives (D1069).** This section holds only the newest entries — ten a lane. Everything before them, all
> 1,478 entries the log held until D1069 (1,063 D, 415 A), is in **`docs/decisions/`**, moved verbatim: one
> file a hundred numbers a lane (`D0700-D0799.md`, `A0300-A0399.md`), each entry exactly as it was written
> (`tools/docs/prove_archive.py` checks it byte for byte). **"§7" in a spec, a comment or a commit means this section and
> that folder together.** Find any entry by its number: `grep -rn "D737 ·" DESIGN.md docs/decisions` (the number, a space
> and the dot finds the entry itself; the number alone finds every place that cites it).
>
> **The log's rule, unchanged:** append-only — an entry is never deleted or reworded; when a later decision overturns an
> earlier one, the earlier one is annotated in place, so the reasoning that was replaced stays readable (the rule as it
> stood at this section's head is quoted in `docs/decisions/README.md`).
>
> **Writing a new entry** — ✅ **Joe's pick (D1070, *"Ten a lane"*):** each lane writes where it writes today — **systems at the foot of
> its list, art at the head of its list** — and keeps **ten** live. Writing the eleventh moves the lane's oldest live entry,
> verbatim, to its archive file (by number; a new file at a new hundred) in that file's own order — **the foot for
> systems (oldest first), the head for art (newest first)** (D1073) — in the same commit. One lane's
> entries never touch the other's list, so the two never conflict on a merge (D769's trap).

### Systems — the D entries, newest at the foot

- **D1133 · 2026-12-10 · 🔨 THORNFIELD — THE BUILDERS RAISED THE HOMES BEFORE THE WOODCUTTER'S HUT AND THE FOUNDERS FROZE — CLAIMED ON `slice/builders-and-firewood`, CUT FROM `main` AT `19ee6676`; READ FROM HIS SAVE, PUT TO HIM, HIS CALLS SAID BACK AND HIS YES; MEASURED BEFORE BUILDING (`multi-material-construction.md §3.4`).** **Joe, from a fresh valley (`rye-copse-22`, Thornfield):** *"the builders build the homes before they build the woodcutters hut and villagers die from the cold because there isnt firewood in time ... despite the woodcutters hut being #1 in the build queue. that doesnt make sense."* **Read from copies of his save and his game log** (his folder untouched): the queue was not the fault — the hut was served first, its builder carrying all 25 logs to it on Day 8 of summer. It also wanted **9 stone** (`hut_stone`, D439), the founders carry none (D215), and nothing was dug until Day 25 of summer, so D213 sent the builder to what he could advance: the two houses, logs only. He finished the second house first (D453) and the hut on **Day 23 of fall**; it stood empty until the slack pass on Day 1 of winter (`labour_slack_ticks`, D200); the first firewood was split on Day 13 of winter and four of five froze on Days 16–17, two walking home with 43 firewood each, 699 food in store. ⛔ **§3.1's safety sentence — a valley that paints no seam *"builds fewer huts ... rather than a death"* — was false for this one hut: it is the only fire.** **Put to him:** (1) the woodcutter's hut costs logs only; (2) a building that stands is worked the same day; (3) a winter-readiness warning. **His answer, typed:** *"1&2, and make starter homes cost 5-10 stone each."* Said back as the woodcutter's hut free, same-day staffing, the founders' two homes free and every later cabin 6 stone, with the trap named — stone on every home reopens D105's roofless freeze in a valley that has dug none. **His answer:** *"All cabins 6 stone"* — every cabin, the founders' two included; cottages (30) and manors (45) unchanged. **Measured before building** (`tools/harness/ZzBuildersFirewood.cs`, the shipped opening of `ColdStartTests`, seeds 1–16 and 12345, ten years, three ways to paint rock): the hut free and same-day staffing move the median hut from tick 288 to 103 where the rock is painted on Day 20 of summer (his case) and the first firewood from Day 21 of fall to Day 29 of spring, and with no rock ever painted take the villages lost in Year 1 from 13 of 17 to 3; the cabin's 6 stone costs two more valleys of 17 in Year 1 with rock at the founding (5 against 3) and twelve more with none (15 against 3), and over fifty years is level (99 alive against 90). The three valleys lost in every arm are the harness's own (D515). **Ten a lane: D1120 rolled to the foot of `D1100-D1199.md` with this entry.**
- **D1134 · 2026-12-10 · ✅ THORNFIELD BUILT ON `slice/builders-and-firewood` — THE WOODCUTTER'S HUT PAYS NO STONE, A BUILDING IS WORKED THE DAY IT STANDS, EVERY CABIN AFTER THE FOUNDERS' TWO PAYS 6 (`multi-material-construction.md §3.4`, `labour-allocation.md §4d`); SIX GOLDENS MOVED, EACH PROVEN; ⏸️ HIS PLAY, THEN THE MERGE AT HIS WORD.** **Built:** `woodcutter_hut_stone` 0 (split from `hut_stone`, which the tailor's shop keeps at 9); `home_stone` 6; `founders_homes_free` true — `SimWorld.IsAFoundersFirstHome`, read in `MarkHome`: a cabin for a founding household (ids 1 to `starting_households`) that has never had a home drops its stone; `VillageEconomy.PileCapacity` reads both rules. A building that stands is worked the same day: `SimWorld.AWorkplaceJustStoodEmpty` (a workplace raised this tick or the last with nobody in it) runs `TakeUpSlack` off its cadence beside D47's dead and D396's numbers — read from the saved `RaisedAtTick`, the newest raise kept per `StandingGeneration` and never hashed (D335). **⭐ His third call, and why:** built as *"All cabins 6 stone"*, `HousesAreBuiltTests`' granary guard — D105, his own *"they never built the houses"* — went red: four rock tiles are ~48 stone, and a granary marked a month in (30), the forager's hut (9) and two cabins (12) are 51. Nine seeds: founders froze in **4 of the 6 valleys that live in every arm** (three lost all four), none with the cabins free. Put back to him with the measurement; **his answer, typed: *"Founders' two homes free, every later cabin 6."*** **Measured as shipped** (`ZzBuildersFirewood`, 17 valleys, ten years, `final` arm): every line equals the cabins-free arm's — the hut stands at a median tick 103 against 288 where the rock is painted on Day 20 of summer, first firewood on Day 29 of spring against Day 21 of fall, 3 valleys lost in Year 1 with no rock ever painted against 13. **Guards** (`BuildersAndFirewoodTests`, six — five red before the fix, the founders' one written with the rule and red under its mutant): the prices in the data and the defaults; the founders' two sites free and the next couple's at 6; the hut standing in a valley that has dug no stone; Thornfield posed (hut marked first, rock on Day 20 of summer) standing before either house — before, 292 against 145; a hut worked the tick after it stands — before, *"the hut stood at tick 133 and nobody works it at tick 135"*; a village saved as its hut stood loading to the same hash. **Red-checked (D326):** the founders paying → 3 red; the pass on its cadence → 2; the hut at 9 → 3. ⚠️ The save/load guard's hash half scores no mutant of its own (zero, written down). **Re-posed, each said:** `StoneCostsTests` — the woodcutter's hut left *"less than a rock tile"*, the house left *"pays no stone"* (that guard's reasoning kept, annotated as overruled); `VillageFixtures` sets `home_stone` 0 — its unattended village paints no rock, and fourteen long guards measured a village that stopped growing (FeverDays' rule, D955); `ShippedConfigTests`' century the same — with later cabins at 6 the houses took the exact rock painted for its four buildings and seed 12345's second warehouse never stood, which a player answers by painting more (§3.2's warning says so); `FoodConservationTests` seed 2 → 1 (seed 2 died; swept 17: 12 alive with every source); `ContentmentTests`' walk note seed 200 → 215 (200 lives but never walks far; swept 195–218). **Goldens — six moved, each PROVEN BY ABLATION** (the hut at 9, the cabins at 0 and the pass on its cadence give every one back exactly): the cemetery's (same-day alone); health's and Phase Five's two (the hut's price and same-day, each alone); the shipped fifty-year skill and stock-limit rows (the later cabins' stone alone); the grep 466 lines before and after. **Checks:** the suite 2870 / 0 / 5 in 19m50s (23m33s and 23m7s on the two runs before it, with the measurement harness running beside them); the view build 0 warnings, 0 errors; the probe 219 ✅, 0 ⛔, `bar height` ✅ 110, `tile centres` ✅, `new game:` ✅, `done.`; `prove_archive.py` PROVEN. **To play:** `.\run.bat` in `D:\Projects\bclone` (on the slice), Load **Thornfield — Spring, Year 1 · thornfield-woodcutter-first** — his own valley (`rye-copse-22`) at its founding, to play the opening again: the woodcutter's hut asks for logs only, it is staffed the day it stands, the founders' two houses ask for none, a later cabin asks for 6. **Ten a lane: D1121 rolled to the foot of `D1100-D1199.md` with this entry.**
- **D1135 · 2026-12-11 · ⭐ THORNFIELD MERGED INTO `main` AT JOE'S WORD — *"Merge"* (typed in the building session) — `4f855cc3`, `--no-ff`: D1133–D1134, the woodcutter's hut paying no stone, a building worked the day it stands, every cabin after the founders' two at 6; NOT PUSHED; `slice/builders-and-firewood` DELETED.** `main` had moved under the slice (the art lane's school yard and infirmary fix, A445–A447, `1d91d995`): the code merged without a conflict; `HANDOFF.md` conflicted where both had put a line at the head of the ⏸️ list — both kept, the systems line first (as D1118). **Checks on the merged tree:** suite skipped: no sim, data or test file differs from `939aba56` (its suite 2870 / 0 / 5); the view build 0 warnings, 0 errors; the probe 220 ✅ (the art lane's yard line the one more), 0 ⛔, `bar height` ✅ 110, `tile centres` ✅, `new game:` ✅, `done.`; the goldens grep 466, none differs from `939aba56`; `prove_archive.py` PROVEN. **His play folder** (`D:\Projects\bclone-play`) moved to `4f855cc3`, built, imported (nothing failed to load) and probed (220 ✅, 0 ⛔) — it now holds the art lane's A445 as well. **Still parked:** `slice/chronicle` (D1130–D1132, docs only), waiting for this merge; its live §7 list will need re-rolling against this one (D1120–D1122 have moved to the archive here). **Joe's to call next:** the push, at his word. **Ten a lane: D1122 rolled to the foot of `D1100-D1199.md` with this entry.**
- **D1136 · 2026-12-11 · ⬆️ `main` PUSHED AT JOE'S WORD — *"Push main"* (typed in the building session) — D1133–D1135: Thornfield, the woodcutter's hut paying no stone, a building worked the day it stands, every cabin after the founders' two at 6, merged at D1135.** A fast-forward of `origin/main`, `77378a3b..815bbbc1` — fetched first, nothing new there — carrying the art lane's A447 record with it. Nothing re-checked: the push moves no file, and the merged tree's checks are D1135's. This entry's own commit is on `main` and not pushed, as every push note before it. **Open:** `slice/chronicle` (D1130–D1132), parked until this merged, its live §7 list to re-roll against this one. **Ten a lane: D1123 rolled to the foot of `D1100-D1199.md` with this entry.**
- **D1137 · 2026-12-11 · ✅ THE VILLAGE TREE — A FIFTH TAB OF THE RECORDS WINDOW — FOLDED INTO THE CHRONICLE; ITS FOUR CALLS (6–9) JOE'S, ALL AS RECOMMENDED, AND ITS LOOK *"A, THE HOUSE CHART"* (`chronicle.md §3.6`, §9) — ON `slice/chronicle`, BROUGHT LEVEL WITH `main` FIRST.** Joe to the coordinator, 2026-12-10, after hearing of §3.2's tree around one person: *"i want to add in a village family tree - to the town hall as a new tab"*. Said back here as an addition, not a replacement: call 3's Chronicle window from Year 1 and call 4's small tree stay; call 3's *"the Records window stays as it is"* is amended by one tab. **Four calls put, with a recommendation each — Joe: *"All as recommended"*:** (6) founders at the top, a row a generation, a line for each founding couple, band and relative by letter, the living bright and the dead faded, two generations open, a couple's knot folding their children, lines with nobody alive folded to a bud at the foot; (7) a couple drawn once, under the older partner's parents — the surname rule, D467 — the other's name a link; (8) a name opens the person's page, which has *"Find in the village tree"*; (9) on his older saves everyone in their right generation row, the families whose parents were not kept as pieces of their own marked *"parents not recorded"*, never guessed. **Three mocks** (Joe attached five pictures of painted family trees and asked for them; a self-contained page with his fonts, in the coordinator's notes as `village-tree-mocks.html`): A the house chart (his pictures 3 and 5), B a painted tree with the founders at the root (1, 2, 4 — it inverts call 6), C A on a 150-year invented run; every name clicks to its page's sentences, every knot folds. **Joe: *"A, the house chart"*.** Then *"you're going to need to pretty it up with some photoshop art"* — agreed; *"After the tab stands"*, then *"actually, do it now"*: the art lane was busy (the school's yard), so a brief (`family-tree-art-brief.md`) went to a fresh art session after it, at his *"Fresh art session after"* — **done as A448 on `art`** (woodcut, his direction B of three; approved, not merged); `family-tree-art.md` there is the sheet the systems tab is built to. **The tab is slice 5** (`chronicle.md §7`), after the person's page its names open; the sim's part is a reader (lines, each couple's place, the folded lines), tested (§8). **Bringing the slice level:** `main` merged in at `11c36c06` — Thornfield's D1133–D1136 had taken the numbers after this slice's D1130–D1132, which stand in number order; D1123 came from `main`'s archive and D1124–D1126 rolled; `prove_archive.py` PROVEN. Nothing built; docs only. **Ten a lane:** D1127 rolled to the foot of `D1100-D1199.md`.
- **D1138 · 2026-12-11 · ✅ THE CHRONICLE, PIECE 1 — THE SIM'S FACTS — BUILT ON `slice/chronicle` (`chronicle.md §5`, §7.1; Joe's *"All as recommended"*, D1132, said back before building and his *"Yes, when it's done"*; the coordinator handed the checkout back when Thornfield merged). NO GOLDEN MOVES; NOTHING ON SCREEN YET.** **Kept, saved, never hashed** — `Generation`'s footing (D718), W13's records' (D1122): `Villager.ParentIds` (the lower id first, set in `TryBirth` from the couple the birth gate found; (0, 0) for founders, nomads, kin by letter), `Villager.PairedAtTick` (both partners, `MoveInTogether`), `Villager.Epitaph` (the line `Kill` narrates — the log is not saved), `SkillProgress.MasteredAtTick` (with `MasteredHere`, the one place a mastery happens here; an arrived master reads *"a master"*, no age), and the world's `HardYears` (a dry year at its frost, a blight at its blackening, a fire that burnt something — once a year a kind) and `ChronicleKeptSinceTick`, under a new `chronicle` key. All optional keys: **the save format stays 13**. **Derived, never saved**: the children-of index, kept at the birth (`NoteTheChild`), rebuilt on load. **The fill-in on an older save** (§5.2, `ParentsCertainOf`): the one couple on an unpaired villager's household list of their surname, of an age to have them and not gone at their birth — none or two, nothing; ⚠️ whether a save is older is read from the world's `chronicle` key, not from a villager's absent `parents`, which on a founder means *none* — so a save from this build is never re-guessed. **The readers** (`SimWorld.Chronicle.cs`): `LifeHeading`, `LifeOf` (§3.1 — how they came, paired with whom and when, children living, trades longest first with the mastery's age, techniques worked out, and the death in its own sentence, where they lie), `TheValleysHistory` (§3.4 — the cart, the bands, kin, the first of each generation, the hard years, two or more deaths of one cause in a year, W13's first masters, techniques and buildings, the last founder, the empty valley; ⚠️ not what came with the founding at tick 0 — the first try said *"Year 1 — the village raised its first house"* and *"Flintbrook Bramble became the first master forester"* of the cart's own). **`TheStoneSays` gains fever** (it read *"Died in Winter, Year 9."*, no cause). **Tests** — `ChronicleTests`, nine, on one sixty-year three-household village stepped once (a class fixture; each test loads its own copy): every child's parents checked at its birth (25 births, 20 arrivals at (0, 0)); the index after a load and ten years on; saved and **not hashed** (the gap asserted); the small facts where they happen (3 mastered here, 1 arrived master); an older save filled **12 of 12** unpaired born here, every one the truth, the paired not recorded; two couples that could have had them refuse; a life's lines; the stone's fever; the history in order and alike after a load. **Red-checked, 13 of 13 red** (`reds.py`, each mutant restored byte for byte by hash): parents' order, the index at birth, `parents` saved, pairing on both, the mastery tick, the epitaph, the fill-in filling, the ambiguity, the born-to clause, the stone's fever, the hard year kept, never re-guessed, and `ParentIds` mixed into the hash; ⚠️ one first try (removing the fill-in's call) only failed the build (an unused method, IDE0051) and was not counted — redone as a mutant that compiles. `SaveLoadTests.Fields` names every new field. **Checks:** the suite 2,879 / 0 / 5 (2,870 + 9), 20m16s — D1134's ran 9m50s; the 15–20 minutes is this machine's usual, and nothing new here runs per tick but a birth's list add and a death's string (memory: ask before chasing the clock); the view builds, 0 warnings; the probe 220 ✅ / 0 ❌, bar height ✅ 110 everywhere, tile centres ✅, new game ✅, records ✅, `done.`; goldens 466 before and after, none moved. **Ten a lane:** D1128 rolled to the foot of `D1100-D1199.md`.
- **D1139 · 2026-12-11 · ⭐ THE CHRONICLE'S PIECE 1 MERGED INTO `main` AT JOE'S WORD — *"Merge"* (typed in this session, his answer to "Merge piece 1 into main now?") — `172f97bf`, `--no-ff`: D1130–D1138, the claim, the measure and spec, his five calls, the village tree's four and its look, and piece 1, the sim's facts. NOT PUSHED.** `main` had not moved since the slice was brought level (`2b793173`), so **the merged tree is the slice tip's, byte for byte** (`git diff --quiet 4fc6e7ad HEAD` exits 0). **Checks on the merged tree:** suite skipped: no sim, data or test file differs from `4fc6e7ad` (its suite 2,879 / 0 / 5, D1138); the view builds, 0 warnings; the probe 220 ✅ / 0 ❌, bar height ✅ 110 everywhere, `done.`; goldens 466, none moved. `slice/chronicle` deleted. ⚠️ **His play folder not moved** — he may be playing, and the coordinator asked it be left (`4f855cc3`); his save from it opens on this build with the young at home's parents filled in, and families kept from then on. Pieces 2–5 each on a slice of their own. **Ten a lane:** D1129 rolled to the foot of `D1100-D1199.md`.
- **D1140 · 2026-12-11 · ⬆️ `main` PUSHED AT JOE'S WORD — *"Push main"* (typed in this session) — `815bbbc1..e0240845`: Thornfield's docs (D1136), the chronicle's piece 1 and the village tree's calls (D1130–D1139), and the art lane's family tree pieces (A448, merged into `main` by the art session at his word, `8723846e`, between this lane's merge and its docs).** Nothing built; docs only. *(Read D1139's "NOT PUSHED" until here.)* **Ten a lane:** D1130 rolled to the foot of `D1100-D1199.md`.
- **D1141 · 2026-12-11 · ✅ THE CHRONICLE, PIECE 2 — KIN KEPT FROM PAIRING — BUILT ON `slice/cousin-bar` (cut from `main` at `58281b36`; `chronicle.md §6`, §7.2; Joe's call 2, *"All as recommended"*, D1132, and his *"Start piece 2"*). ONE GOLDEN MOVED, PROVEN BY ABLATION.** **The rule** (`SimWorld.AreKin`, from the parents piece 1 keeps): a parent shared, a grandparent shared (first cousins, half or whole), or one's parent the other's grandparent (an aunt or uncle and a niece or nephew); a villager whose parents were not kept is nobody's kin, and kin by letter stay as they are (§6: never a guessed degree). **Where:** `HouseholdSystem.FindPartner`, after the same-roof rule — which is still what keeps siblings apart (§2.4) — and before a candidate is taken: the next unrelated seeker is taken though a cousin stands lower in the list; a seeker passed over stays seeking for next year's look (§0.1: it delays, never strands). **Said, not silent** (§1.1): `SimWorld.PartnerNoteFor` reads the same `FindPartner` (one definition, its new `passedOverKin`) and the villager card's subtitle says *"Waiting for a partner — everyone free to pair is kin."* — ⛔ kept by the view for the tick (`Main.PartnerNoteFor`), since it walks the free and their grandparents and can only change when the sim steps (CLAUDE.md's rule). **No new state** — nothing saved, nothing hashed; `FormNewHouseholds` made internal for the test. **Tests** — `KinBarTests`, four, on a posed family in a fresh valley (founders all paired, so nobody else free): who is kin, either way round, the unrecorded nobody's; kin passed over and the unrelated one taken, the sibling refused by the roof before kin is asked; the card's line only while true and never for a child; the year's pass itself pairs the unrelated and leaves the cousin seeking, told why. ⚠️ A posed family stepped to the year's turn starves on day 11 (posed people carry no food) — the pass is called once instead. **Red-checked, 9 red of 10**: the bar in the pass, cousins, the aunt both ways, the aunt at all, siblings, why kept, the roof first, grown only, the sentence; ⭐ **siblings first scored zero** — whose grandparents are known share those too, so the cousins' clause saw them — and a test was added for siblings with grandparents unrecorded (an older save's young), then red; ⚠️ the tenth, the unrecorded short-cut at the top of `AreKin`, **scores zero and is kept, written down**: `Shares` ignores a 0, so the short-cut only saves the lookups; two first tries failed the build (IDE0051, an overload left unused) and were not counted. **The golden** — `SkillTests.FiftyYearsOfVillageAndOnlyTheCountersMoved(shipped: False)`, 16374086018821565148 → 5137289377555518845: a couple in that village's fifty years was kin; ⭐ with the bar cut from `FindPartner` alone it gives back exactly its value before. Nothing else moved (the shipped arm, every determinism and village golden). **Checks:** the suite 2,883 / 0 / 5 (2,879 + 4), 21m5s (the first run, 22m31s, failed only the moved golden; this machine's usual 15–20 minutes, and Joe was playing); the view builds, 0 warnings; the probe 220 ✅ / 0 ❌, bar height ✅ 110 everywhere, `done.`; goldens 466 lines before and after, one value changed as above. **Ten a lane:** D1131 rolled to the foot of `D1100-D1199.md`.
- **D1142 · 2026-12-11 · ✅ COLLECTIONS' FIRST HOUSE ON AN OLDER SAVE PUT RIGHT, ON LOAD TOO — ON `slice/cousin-bar` AS ITS OWN COMMIT (Joe, typed in this session: *"As recommended"*, to *"Fix the records' house year as recommended?"*; the find passed on by the coordinator).** **The bug:** his Hollowmere, a save from before the records, read *"House, Year 83"* with cottages and manors standing from 74 — `BeginTheRecordsOnAnOlderSave` noted the oldest *standing* cabin, and D1123's *"a home of any tier proves a Home"* was a `TryAdd` that lost to it; and had it won, the next day's look (`NoteRaised`, earliest wins) would have written the cabin's year back over `BeforeTheRecords`, which is `ulong.MaxValue`. **The fix** (`SimWorld.Records.cs`, `town-hall.md §12.11`): `ProveWhatStoodFirst` — a cabin noted later than the first cottage or the first manor, or not at all, stood *"before the records"*; so did a wooden bridge against a stone one (D546; stone is learned from 1,000 crossings of wood). It replaces D1123's two `TryAdd`s on an older save and **runs on every load**, so a save already holding the wrong year is put right; `NoteRaised` now keeps a *"before the records"*. **Left as it is, as recommended:** a cottage later than a manor (*"Stone cottage, Year 79"* with manors from 74) — a cabin can be rebuilt straight into a manor (`HomesBuiltAs`), so the oldest cottage standing may be the first. Never fires where the records began at the founding: the first cabin and the first wooden bridge are noted long before anything proves them. No new state; save format 13; nothing hashed. **Tests** (`HallRecordsTests`, two): an older save's cabin among older cottages reads *"before the records"*, still after a day stepped, and an older cabin keeps its year; a save's wrong rows put right on load — cabin after cottage, cabin after manor, wooden after stone, both missing — while a cottage after a manor, firsts that truly came first and a new game's own records are untouched. **Red-checked, 8 red of 9:** the day's look keeping it, the proof on load, the proof on an older save, cabin–cottage, cabin–manor, the bridges, the missing filled, *later* flipped; ⚠️ the ninth, `noted != BeforeTheRecords` inside `ProveFirst`, **scores zero and is kept, written down**: setting *"before the records"* over itself changes nothing. **Checks:** the suite 2,885 / 0 / 5 (2,883 + 2), 20m27s; the view builds, 0 warnings; the probe 220 ✅ / 0 ❌, bar height ✅ 110 everywhere, tile centres ✅, new game ✅, `done.`; goldens 466 lines before and after, none moved. **Ten a lane:** D1132 rolled to the foot of `D1100-D1199.md`.

### Art — the A entries, newest at the head

- **A451 · 2026-12-11 · ⭐ THE RECORDS WINDOW REDESIGNED MERGED INTO `main` AT JOE'S WORD (*"Merge"*, typed in the art session, his answer to "Merge the Records window redesign into main?"; then *"Merge art now"*, his answer to "Merge the Records window now, ahead of the Chronicle's piece 2?") — `5ebf88ee`; NOT PUSHED; HIS PLAY FOLDER NOT MOVED.** A450: the window rewritten, its drawn pieces and its probe line, `specs/records-window-art.md`. **Systems first, put to him and overridden by him:** the Chronicle's piece 2 (`slice/cousin-bar`, D1141, kin kept from pairing) was built and *"⏸️ NOT MERGED"* in its own notes, so D710's rule put it ahead; asked, not assumed. A trial `git merge-tree` of `art` with `slice/cousin-bar` was clean and neither touches the other's code, so the order changes nothing but whose record lands first; it still merges onto the new `main` cleanly (`git merge-tree main slice/cousin-bar`, no conflict). `main` (`58281b36`) was an ancestor of `art`, and `art` was `main` plus A450 alone. **Merged without touching a checkout** (A420): `git commit-tree art^{tree} -p main -p art`, `git update-ref refs/heads/main <new> <old>`. The main checkout holds `slice/cousin-bar`, so its files did not move. ⚠️ **That checkout has uncommitted edits that are not this lane's** — `SimWorld.Records.cs`, `HallRecordsTests.cs`, `specs/town-hall.md`, `DESIGN.md`, `HANDOFF.md`, seen at this merge and left alone: a systems session at work there (perhaps A450's *House Year 83* ask). Its `town-hall.md` header may meet A450's note when it brings `main` in. **Checks on the merged tree:** `main^{tree}` is `art^{tree}` byte for byte (`84bf8330`), the tree A450's checks ran on — suite skipped: no sim, data or test file differs from `4fc6e7ad` (its suite 2,879 / 0 / 5, D1138); the view built, 0 warnings; the probe green, `records:` ✅, `done.`; goldens 466, none moved. `art` fast-forwarded to `5ebf88ee`, level with `main`. Images: none, so no re-import is owed.
- **A450 · 2026-12-11 · ✅ THE RECORDS WINDOW REDESIGNED ON `art` — JOE'S SIX CALLS, *"All as recommended"* (typed in the art session, his answer to the six numbered calls put with a picture of each tab mocked on a copy of his save); `specs/records-window-art.md`; ⏸️ THE MERGE INTO `main` AT HIS WORD.** Joe, in the coordinator's session: *"I've added \"D:\Projects\bclone\UI-records window mockups\" that has an .md file and nano banana generated images to use as reference. the .md file does not have to be followed prescriptively … you can push back where it makes sense."* **Every claim on the page checked against the sim first**, and pushed back where it was wrong for this game: its fonts were the inverse of `hud.md §12`; *living descendants* cannot be honest (parents known for 33 of Hollowmere's 94, each founder's known children 0, surnames mislead — Potter 42 with in-laws, Sawyer 0); no portraits exist; *who built the first* is not kept; *exposed by age* is not how the sim loses knowledge. **His six calls:** (1) no descendants — founders as cards, the trade's icon in a ring, how it ended, the trade's years, what they worked out (the library's record names the finder, D258), where they lie, the `LifeOf` lines as the card's tooltip, a mark for every soul since; (2) fonts by the game's rule — Metamorphous title, tabs and heads, Grenze body, Cardo figures; (3) figures for counts, sentences for people, a standing as a shape and a word and a colour; (4) Knowledge as a techniques table — craft · technique · held by · written · standing, sorted exposed, lost, secure, not worked out — and a masters table with `KnowledgeAtRiskNote`'s *only X, and old*; Collections keeps Buildings, Fields and beasts and Gifts (folded), a grid of seven, met by year, one silhouette for the unmet; (5) charts with headline figures, round tops, names at the lines' ends, comings and goings under People, food in two charts with the stretch between shaded, the unkept years hatched *"no record before Year N"*, the stores *"lasts N seasons"*; (6) no Family tree tab until the Chronicle builds it. ⭐ **The standing is a count, not a guess** (`StandingOf`): each living carrier (`SimWorld.Carries`) and each open library — what `KnowledgeSystem` asks before a technique goes. **The real find, Ashbourne Year 69:** *Reading the bed* and *The old remedies* held by nobody living, kept by library 2 alone — W13's window gave no warning; this one puts them first. A library Failing or worse reads *"· needs mending"*: a ruin is closed and its records stop counting. A lost row says who held it last and when they died — **the year a technique was lost is not kept** (`LastKnowerIds` is). **Files:** `Main.RecordsWindow.cs` rewritten (**outside HANDOFF's art table** — his *"All as recommended"* answered a list that named it), `RecordsCharts.cs` and `Main.RecordsProbe.cs` new. 900 wide (760), a page up to 500 then scrolling, the window at most 620. No new colour: `UiLook`'s inks. **Seen in a window** (`--screen 1`, 1600×1000, UI 100 %) on copies of Hollowmere Year 93 and Ashbourne Year 69, every tab and its scrolled foot; the pictures went to Joe. **The probe's `records:` line rewritten** (art spec §8): posed at its fullest, each tab measured (widest 924, tallest 613 of 620), and the founders, shelves, standing rule, sort, lost line, masters' warning, charts and *View records* checked. ⚠️ **Its first run found no silhouette and no mark:** `FindChildren("*", nameof(RecordsSilhouette))` matches the engine's class, and a C# class is a `Control` to it — walked by `GetChildren()` and `OfType<>` instead (HANDOFF's digest). **Red-checked, by script, each break built and probed and the file restored byte for byte:** 12 breaks, 12 red — the standing rule loosened to one (*"1 holding and 0 open libraries read Secure, not Exposed"*), the techniques unsorted, a shelf unsorted, the blanks first, the gifts open, the silhouette gone, the old drawn everywhere, the food's stretch before its record gone, a coarser round top (*"100, 10000, 4000"*), the lost line hidden, the masters' warning hidden, the page let stand 700 (*"Collections stands 813 tall, past 620"*); no zero. **Checks:** suite skipped: no sim, data or test file differs from `4fc6e7ad` (its suite 2,879 / 0 / 5, D1138); the view built, 0 warnings, 0 errors; the probe — bar height 110 everywhere, tile centres ✅, new game ✅, `records:` ✅, `done.`; goldens 466 lines before and after, none moved. **For the systems lane, not built here (art spec §9):** ⚠️ *House Year 83* and *Stone cottage Year 79* on Hollowmere are wrong — `NoteWhatStands` notes the oldest standing home, every early one was rebuilt, and the fill-in's `TryAdd` loses; his save stores the wrong years, so the fix must correct them on load; optional, the standing as a sim reader and the year a technique was lost; descendants wait for the family tree. **The Chronicle's slice 5 builds its tab onto this layout** — both touch `Main.RecordsWindow.cs`, so this merges first. `art` holds this alone ahead of `main`.
- **A449 · 2026-12-11 · ⭐ THE FAMILY TREE'S PAINTED PIECES MERGED INTO `main` AT JOE'S WORD (*"Merge"*, typed in the art session, his answer to "Merge the family tree's pieces into main?") — `8723846e`; CHECKS ON THE MERGED TREE GREEN; NOT PUSHED; HIS PLAY FOLDER NOT MOVED.** *(Note, A449's own record: the merge itself was already pushed — D1140, Joe's *"Push main"* in the systems session, `815bbbc1..e0240845`, committed while this entry was written; only this entry's commit is unpushed.)* A448's 13 pieces and `specs/family-tree-art.md`, which `chronicle.md` already names as the sheet the tab is built to. **`main` moved twice under the merge:** Thornfield (D1133–D1136) and then the chronicle's piece 1 (D1137–D1138, merged minutes before), each brought into `art` first — `7cae13cd` (one conflict, at the head of HANDOFF's ⏸️ list, where both lanes had added a line: both kept, A448's first) and `367d9916` (clean) — so `main` was an ancestor of `art` and `art` was `main` plus A448 alone (31 files, no sim, data or test file). The merge made without touching a checkout (A420): `git commit-tree art^{tree} -p main -p art`, `git update-ref refs/heads/main <new> <old>`. **The main checkout had `main` checked out** (it held `slice/chronicle` at the start of A448), so moving the ref left its files one commit behind, A448's paths showing as staged reverts: its tracked files on those paths were confirmed equal to the old `main` (`git diff 172f97bf --stat` empty), then `git checkout HEAD --` on the 31 paths brought it level; nothing of anyone's was in them. D1139 (the chronicle's merge record, the systems lane's) was then committed on top of this merge in that checkout. **Checks on the merged tree:** suite skipped: no sim, data or test file differs from `main`'s tip `172f97bf` (D1138's suite); the view builds, 0 warnings; the main checkout re-imported (`--import`), then the probe 220 ✅ / 0 ⛔, bar height ✅ 110 everywhere, tile centres ✅, new game ✅, `done.`; goldens 466 before and after. `art` fast-forwarded to `main`. His play folder stays at `4f855cc3` (D1135). **Ten a lane:** A439 rolled to the head of `A0400-A0499.md`.
- **A448 · 2026-12-11 · ✅ THE FAMILY TREE'S PAINTED PIECES — 13 FILES IN `textures/ui/tree/`, IN B, WOODCUT, AS THE GAME'S ICONS — APPROVED BY JOE ON A CONTACT SHEET LAID OUT AS MOCK A (*"Yes, commit them"*, typed in the art session, his answer to "Do these look right to commit on art?"). NOTHING WIRED; ⏸️ THE MERGE INTO `main` AT HIS WORD.** The art half of the *Family tree* tab, the Records window's fifth (W13; the systems half is `chronicle.md`, D1130–D1132, `slice/chronicle`, not built): asked of the art lane by the coordinator's session, its brief and Joe's five reference pictures in that session's notes (`family-tree-art-brief.md`, `village-tree-mocks.html` — mock A, *the house chart*, his pick — and `tree-refs/`). `art` was level with `main` (`1d91d995`). **Round one refused:** flat pen-and-wash pieces — a ribbon with rolled ends and a colour strip, a knot medallion, a straight vine tiling across and down, sprigs, a banner, a bud — shown on mock A's page; Joe: *"this looks really really bad"*, then *"it looks like it was drawn with MS paint"*, every element ticked (the ribbons, the vine, washed out overall, knot and banner). **Three directions** on one cut of the Cooper line, lettered in the game's fonts (`D:\Projects\brushes\family-tree\dirs\family-tree-directions.jpg`): A painted (his picture 3), **B woodcut, as the game's icons**, C plaques and cords (his picture 5); **Joe: *"B"*.** **The pieces** (all 2× masters, `ui-assets.md §1.5`; margins in master px; `specs/family-tree-art.md` §2–§3 is the systems lane's sheet): `ribbon-living.png`, `ribbon-ends.png`, `ribbon-dead.png`, `ribbon-ends-dead.png` 248 × 72, **nine-slice L 28 · T 0 · R 28 · B 0**; `banner.png` 320 × 60, **nine-slice L 36 · T 0 · R 36 · B 0**; `knot-open.png`, `knot-folded.png` 40 × 28; `bough.png` 128 × 16, tiles along x; `sprig-1.png`–`sprig-4.png` 28 × 28; `bud.png` 32 × 32. A heavy near-black pen (`#1e140c`), flat fills, the shade hatched; the ribbons' and banner's middle columns hatched periodic so they stretch or tile; no text painted in any. **Three departures from the brief, for the systems lane:** (1) **the line's colour is on the ribbon's swallowtails**, a separate neutral layer (`ribbon-ends`) drawn under the band with `Modulate` = the line's colour — not a strip on the band; **the dead's ends take the line's colour lerped 75 % toward `#b4aa98`**; (2) **the boughs curve** — one `Line2D` from the knot to each child (down 23, then a cubic), **every bough drawn first as an ink line `#1e140c` 1.6 wider, then every bough with `bough.png`** (tile mode, width 5.4 → 3.4 logical by `width_curve`), so boughs branching from one knot join as one tree; a stub partner's line dashed ink, 1.4 at 70 %; (3) so **one bark texture replaces the brief's `vine-h`/`vine-v`**. Sprigs are set along the boughs, stem at (2, 12) of 14 × 14, chosen by a seeded hash of the bough, never per frame. **The contact sheet** (`sheet_b.py`): mock A's own layout dumped from its page (`layout.json`, 30 nodes, the Cooper, Ashford and Weaver lines) and drawn exactly as `family-tree-art.md §3` says — the Records window at 2× with every piece beside it, at 1×, and the whole page at 1× (`sheet_b\b_*`; copies in the coordinator's notes as `family-tree-B-*`). Paint: `D:\Projects\brushes\family-tree\paint_b.py`, numpy at 4× supersample, the hatching analytic. **Files:** `textures/` and a new art spec are the lane's (HANDOFF's 🅿️ ART table) — no row needed; `art-inventory.md §16` gains its row. **Checks:** suite skipped: no sim, data or test file differs from `a8643920` (its suite 2,866 / 0 / 5); the view builds, 0 warnings; the probe 220 ✅ / 0 ⛔, bar height ✅ 110 everywhere, tile centres ✅, new game ✅, `done.`; goldens 466 before and after. A headless `--import` left 210 `.import` files and a `.uid` beside every script and shader behind as changes; all put back (A433), only the 13 pieces and their `.import`s added. **Ten a lane:** A438 rolled to the head of `A0400-A0499.md`.
- **A447 · 2026-12-10 · ⬆️ `main` PUSHED AT JOE'S WORD (*"Push main"*, typed in the art session) — A445–A446: the school's yard and the infirmary fix, merged at A446.** A fast-forward of `origin/main` from `d808199a` to `77378a3b`, 4 commits (D1129's record `19ee6676`, A445, the merge `0c36dd91`, A446's record). This entry's own commit is on `main` and `art` and not yet pushed (as A444's was). His play folder still not moved (A446). **Ten a lane:** A437 rolled to the head of `A0400-A0499.md`.
- **A446 · 2026-12-10 · ⭐ THE SCHOOL'S YARD AND THE INFIRMARY FIX MERGED INTO `main` AT JOE'S WORD (*"Merge"*, typed in the art session, `0c36dd91`) — A445: the playground (S1), a bed at the infirmary a roof (I0), the inventory's infirmary row corrected; NOT PUSHED.** `main` had not moved since D1129 (`19ee6676`, an ancestor of `art`). The main checkout stood on the open systems slice `slice/builders-and-firewood` with its own uncommitted work, so it was not switched (A420): the merge commit was made from `art`'s tree with `git commit-tree refs/heads/art^{tree} -p main -p refs/heads/art` and `main` moved to it with `git update-ref refs/heads/main 0c36dd91 19ee6676`; its tree is `art`'s byte for byte (`git diff --quiet` of the two). `art` fast-forwarded to it, and to this entry's commit, which `main` fast-forwarded to as well — so it is on both. **Checks on the merged tree** (in the art worktree, the tree `main` holds): suite skipped — no sim, data or test file differs from `19ee6676`, `main`'s tip before the merge (its last suite `a8643920`, 2,866 / 0 / 5); view build 0 warnings, 0 errors; probe 220 ✅, 0 ⛔, `bar height` ✅ 110, `tile centres` ✅, `new game` ✅, `school yard and the ward` ✅, `done.`, no Godot left running; goldens 466, none moved. ⚠️ **The main checkout was not re-imported:** it holds the systems slice, not `main`. ⚠️ **His play folder (`D:\Projects\bclone-play`) was not moved:** the coordinator's brief said he may be playing from it and to leave it, so it still stands at `d808199a` and `.\run.bat` there shows the school without its yard until it is moved and re-imported. **Systems merges first** (CLAUDE.md): `slice/builders-and-firewood` was still being built, not waiting, so nothing was jumped. **Ten a lane:** A436 rolled to the head of `A0400-A0499.md`.
- **A445 · 2026-12-10 · ✅ THE SCHOOL'S YARD — THE PLAYGROUND (S1) — AND A BED AT THE INFIRMARY MADE A ROOF (I0), BUILT ON `art`; THE INVENTORY'S INFIRMARY ROW FOUND WRONG — MOCKED IN THE GAME, PICKED BY JOE (*"Yes, S1 and I0"*, typed in the art session, his answer to "Build S1 and the infirmary fix (I0), and OK the view files named?"). ⏸️ THE MERGE INTO `main` AT HIS WORD.** Joe, in the coordinator's session: *"Do school and infirmary in a new session"* — the two he picked from `art-inventory.md §17` (A442). `main` (`19ee6676`, D1129) fast-forwarded into `art`. **Mocked in the game, not on a sheet** (A142), in a scratch `git archive` of `art` at `D:\Projects\brushes\school-sick\game` with a hook file, never committed, on a copy of `ashbourne-larch-heath-28` (schools 57 and 253, infirmary 86), windowed `--screen 1 --fixed-fps 30` with `APPDATA` redirected; `school_sick_sheet.jpg`. **(1) The school** was the one workplace with no yard: a square shingle roof over its whole 2 × 2. Three yards — **S1 ⭐ the playground**, S2 a children's garden, S3 a slate on an easel before benches; his S1. In the library's layout, the roof at the back at 0.6 of the depth (`SchoolRoofDepth`; the library's 0.75, the granary's 0.68) so it is a gable along the door's wall; in front, well-trodden earth, **hopscotch scratched in it** (one, one, two, one, two, one, the round home, a pebble in the third), **a hoop and its stick**, **a ball**, and **the school bell on two posts and a beam** — dressing, always there — and **the stove's firewood stacked by the wall by level**, the stock rule's newest row: the school burns firewood like a house since D764 from its own `Workplace.Store` (`StockRead.Firewood`; none when the pile is empty). `VillageMap.School.cs`; `YardKind.School`, its layout and its read in `VillageMap.Yards.cs`; the teacher's row in `VillageMap.Roofs.cs` (`building-yards.md §3.5`, §2's table, §3's table). **(2) The infirmary's sick were already painted** — §17's row (*"their face drawn over the roof … a stand-in until the art lane's beds through the roof"*) was wrong: A364 and A367 built and hooked up the ward whose roof comes off over its six beds while anyone lies there, and with the buildings painted the face over it is never drawn (`FaceOverTheInfirmary`). A442 copied the row from the comment on `_infirmariesSick` in `VillageMap.SickMark.cs`, which A367 left saying *stand-in*; the comment is corrected (its old words in italics) and the inventory row struck through and annotated. **What looking found, and his I0:** a fevered villager with no home of their own can hold a bed (`AnInfirmaryBedFor` measures from where they stand), but the view asked only whether their household had a home (`ShownOnTheMap`), so such a patient was drawn twice — asleep in a ward's bed and standing at its door with the sick face over their head — and so was the herbalist tending them. Seen on the copy: Soltis (household 40, no home) posed in infirmary 86 with Caeldyl and Cyphelm. **Now a bed at an infirmary is a roof** (`UnderARoof(hasHome, inAnInfirmaryBed)`, `VillageMap.Indoors.cs`), for the patient and for the herbalist at their bedside; seen walking up to its door, as anyone going home is; with no bed, a homeless patient lying where they sleep is still seen with the face over their head (A321). P1 (each sleeper in their own hair and skin, a child smaller, an elder grey) was mocked and not picked: it barely reads at the closest zoom (`infirmary-art.md §7`). **The files outside the lane's table, OK'd by him:** `VillageMap.Yards.cs`, `VillageMap.Roofs.cs`, `VillageMap.Indoors.cs`, `VillageMap.SickMark.cs`, the new `VillageMap.School.cs` and `VillageMap.SchoolProbe.cs` — and one he was not named, said here: `VillageMap.YardsProbe.cs`, one row of `building yards:`'s §2 table (that probe reads every `YardKind` against it, and a new kind with no row is a ⛔). **Probe** `school yard and the ward:` (rides on the painted buildings' line): the school's look and its yard; its read of firewood alone; the roof 0.48 deep at the back and the playground clear in front at four doors; at every level the hopscotch, its home and pebble, the hoop and stick, the ball, the bell on two posts, one flue; the wood none at 0 and longer at each level; everything on its 2 × 2 ground and none of the playground on the roof at four turns; an infirmary's bed a roof (four checks). **Red-checked: 11 mutants, 10 red, each a ⛔ line, none a crash; 1 zero, written down — the live call site (the map asking only for a home in `ShownOnTheMap`) needs a world with a homeless patient in a bed, which the probe has not; its evidence is the render below** (`D:\Projects\brushes\school-sick\redcheck445.log`). **Seen** in a windowed run of this build on the copy (`--screen 1`), the patients posed by an uncommitted hook: before (`art`'s tip with the hook) Soltis lay in a ward's bed and stood at its door under the sick face and the remedy jar; after (this build) he is in his bed only, Caeldyl and Cyphelm in theirs, one jar on a stool; schools 57 and 253 with their playgrounds, the woodpile at level 1 (each holds one firewood, spring), and three steps out (`D:\Projects\brushes\school-sick\built_school_sick.jpg`). **Checks:** suite skipped — no sim, data or test file differs from `a8643920` (its suite 2,866 / 0 / 5); view build 0 warnings, 0 errors; probe 220 ✅, 0 ⛔, `bar height` ✅ 110, `tile centres` ✅, `new game` ✅, `done.`, no Godot left running; goldens 466, none moved. **Ten a lane:** A435 rolled to the head of `A0400-A0499.md`.
- **A444 · 2026-12-10 · ⬆️ `main` PUSHED AT JOE'S WORD (*"Push main"*, typed in the art session) — A442–A443: the four small art fixes, merged at A443.** A fast-forward of `origin/main` from `5d485809` to `bf937c9a`, 3 commits (A442, the merge `36880873`, A443's record). This entry's own commit is on `main` and `art` and not yet pushed (as A441's was). **Ten a lane:** A434 rolled to the head of `A0400-A0499.md`.
- **A443 · 2026-12-10 · ⭐ THE FOUR SMALL ART FIXES MERGED INTO `main` AT JOE'S WORD (*"Merge"*, typed in the art session, `36880873`) — A442: ale's colour kept, the carcass painted (K1), a store's goods as themselves in its yard (S1), the art inventory up to date; NOT PUSHED.** `main` had not moved since D1125 (`5d485809`, an ancestor of `art`). The main checkout stood on the open systems slice `slice/old-and-saplings` (D-lane, the elders on the chart and the saplings under buildings), so it was not switched (A420): the merge commit was made from `art`'s tree with `git commit-tree refs/heads/art^{tree} -p main -p art` and `main` moved to it with `git update-ref refs/heads/main 36880873 5d485809`; its tree is `art`'s byte for byte (`git diff --quiet` of the two). `art` fast-forwarded to it, and to this entry's commit, which `main` fast-forwarded to as well — so it is on both. **Checks on the merged tree** (in the art worktree, the tree `main` holds): suite skipped — no sim, data or test file differs from `a7130d5b` (its suite 2,862 / 0 / 5); view build 0 warnings, 0 errors; probe 219 ✅, 0 ⛔, `bar height` ✅ 110, `tile centres` ✅, `new game` ✅, `done.`, no Godot left running; goldens 466, none moved. ⚠️ **The main checkout was not re-imported:** it holds the systems slice, not `main`. His play folder (`D:\Projects\bclone-play`) moved to this entry's commit and re-imported, so the new look is what `.\run.bat` there shows. **Systems merges first** (CLAUDE.md): the slice was still being built, not waiting, so nothing was jumped. **Ten a lane:** A433 rolled to the head of `A0400-A0499.md`.
- **A442 · 2026-12-10 · ✅ THE FOUR SMALL ART FIXES — ALE'S COLOUR KEPT (ITS STALE NOTE CORRECTED), THE CARCASS PAINTED (K1), A STORE'S GOODS AS THEMSELVES IN ITS YARD (S1), THE ART INVENTORY BROUGHT UP TO DATE — MOCKED IN THE GAME, PICKED BY JOE (*"Yes, K1 and S1"*, typed in the art session, his answer to "Go with K1 and S1, and OK the view files I named?") AND BUILT ON `art`. ⏸️ THE MERGE INTO `main` AT HIS WORD.** Joe, in the coordinator's session: *"do the small art fixes"* — four from the coordinator's audit, each checked in the code first. `main` (`5d485809`, W13) fast-forwarded into `art`. **(1) Ale's colour is not a stand-in:** `#9a5e14` is Joe's own pick with W3's seven icons (A181–A183, D845, *"Yes, merge them"*), the ale icon is painted in it, and it sits 12.6 ΔE from bread, its nearest good (the palette's closest pair is wool and the wool coat, 1.1, knowingly). Only `GoodsPalette.cs`'s *"a stand-in amber until the art lane takes its colour"* was stale; corrected, the colour untouched — a new one would part the map's ale from its icon. **(2) The carcass (D1004), K1:** with the watercolour on, the deer where it fell, in A298's pen and wash — on its side, legs out stiff, the pale belly and white rump, the neck along the ground, a hart's antlers on one in three — on a patch of scuffed ground that reads on snow and grass. It rots by the sim's own numbers (`Carcass.RotsAtTick`, `carcass_rot_days` 10; the view only reads them): the hide dulls and the body sinks, crows peck at it from 0.30 to 0.78 of its time on the people's clock, it is bones (spine, ribs, skull, long bones, inked) from 0.72, and it fades out over its last tenth so it never blinks out. `VillageMap.Carcass.cs`, called first in `DrawCarcasses`; the disc stays the watercolour-off look. K2, the meat on bracken, was the alternative. **(3) The store crates were still the placeholder** (D419's *"placeholder for the art pass"*: a coloured bar per good over the painted roof of the granary, warehouse, market, trading post and barn). **S1:** with the watercolour on, those bars are gone and a store's goods lie in its own yard as themselves — A159's `PileOf`, six sizes by amount — the six biggest, back in catalogue order so a pile never jumps sideways; a market's in the aisle between its stalls; a market stall's four biggest on its counter (A429's baskets kept for the bars-off look); a barn's yard already drew its only goods (the rick and the fleeces), so it only loses its bars. Each store's `YardState.Piles` is `PileSizesOf` of its store, so the yard is laid again only when a size moves. `VillageMap.StoreGoods.cs`; four cases in `VillageMap.Yards.cs` branch on it; the stall's counter in `VillageMap.Roofs.cs`; two lines in `VillageMap.cs`. The card still lists every good. S2, painted crates on the roof, was the alternative (most read as empty in a warehouse). **(4) The inventory** (`specs/art-inventory.md`): §0's *"There is no art in the game"* kept as the D653 reading under today's answer; §13 pointed on; §15's eight *where it stands* cells brought from A222 to now; **§16** every piece painted A223–A441 with its entries and spec; **§17** what is still drawn in code with the watercolour on (the carcass and the crates until this entry; the Records window's stand-in inks, W13; the school with no yard; the sick face over the infirmary; Tobin's track as the packed lane, his T1; fishing boats, not in the sim; the minimap; the overlays) and the stale *"stand-in until the art lane's"* notes left in five files for whoever next touches them. `Main.UiIconsProbe.ArtAwaited` was already empty (A439 took the fountain and the Rock off). **Mocked in the game, not on a sheet** (A142): a scratch `git archive` of `art` at `D:\Projects\brushes\small-fixes\game` with a look hook and mock painters, never committed, on a copy of his newest save (`ashbourne-larch-heath-28` autosave-1, Ashbourne, winter, Year 72), windowed `--screen 1 --fixed-fps 30` with `APPDATA` redirected — five carcasses laid by the hook at 0, 0.2, 0.42, 0.62, 0.8 and 0.94 of their time; `small_fixes_sheet.jpg`. **Probe** `carcass and store goods:` (`VillageMap.StoreGoodsProbe.cs`, chained to `ThePaintedBuildingsHold`): the rot from the sim's numbers at four ticks; whole until 0.9, a fade with no step over 0.11 a hundredth, gone at the end; the stages in order; which five kinds paint their goods, never the stockpile or the cart, and that a barn's yard is its own; a posed shelf of eight shows `0,1,3,4,5,6` in a yard and `1,3,4,6` on a counter; the bays inside a posed warehouse's and post's yard without touching, in a market's aisle and along a stall's counter; every store in the village shows what it holds, up to six. **Red-checked: 7 breaks, 6 red, 1 scored zero and is kept as written:** run one — the order reversed (the shelf), the barn dropped (the rule), the market's bays moved out of the aisle, the yard bays widened past the yard (past it, touching), the rot's sign flipped (three ticks) — red; the fade moved to start at 0.5 — ⚠️ **zero: an equivalent mutant**, since `(1 − rot) / 0.1` is clamped to 1 below 0.9 whatever the threshold says; run two — the fade steepened to its last twentieth — red (*"at 0.96 rotted it shows 0.80 after 1.00"*). Each restored by reverse `sed` and confirmed with `cmp`. **Seen in a window on `art`'s code** (a scratch copy of the working tree, `game2`, with the look hook only): every kind of store on and off — the bars unchanged off — and the carcasses at their stages; the crows filmed at 1× (`D:\Projects\brushes\small-fixes\look_built\`, `built_stores.jpg`, `built_carcass.jpg`, `crows.gif`). ⚠️ No market stall stands in his save: its counter is proved by the probe and not seen in a window. **Checks:** suite skipped: no sim, data or test file differs from `a7130d5b` (its suite 2,862 / 0 / 5, as D1125 records), committed or in the working tree; the view build 0 warnings, 0 errors; the probe 219 ✅, 0 ⛔, `bar height` ✅ 110, `tile centres` ✅, `new game` ✅, `done.`; the goldens grep 466, none differs (no test file touched); `prove_archive.py` PROVEN. **Files outside the lane's table, at his OK:** `GoodsPalette.cs` (the comment), `VillageMap.cs` (two lines and three notes), `VillageMap.Yards.cs`, `VillageMap.Roofs.cs`; new `VillageMap.Carcass.cs`, `VillageMap.StoreGoods.cs`, `VillageMap.StoreGoodsProbe.cs`. **Traps:** an audit's *"stand-in"* may be a note that outlived its call — grep the log for the value before repainting it; a mutant that moves a threshold the function's own clamp already covers is equivalent and scores zero — break the slope, not the guard; the copy loaded paused and the first film stood still (A436's trap, paid again). Joe's second monitor was off: `--screen 1` logged out of bounds and the window opened on screen 0. **Ten a lane:** A432 rolled to the head of `A0400-A0499.md`.

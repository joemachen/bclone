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
- **Faith is in, as contentment's — never a need of its own** (Joe, D1031: *"faith in (it should be a 'content' factor, not a separate thing/pill for each villager."*). A chapel's service is a **comfort**, the tavern's shape: no faith meter, no pill, no piety on the villager. What it eases and when it comes are `specs/phase7-content.md §5` — ✅ his call 1 as recommended (D1033): a chapel whose service eases **grief only**, Phase 7's first content pack (7B). *(⛔ Joe, D1232: any one worry, the tavern's shape; learned with the large cemetery when a small cemetery's worth are buried, the church at 40 burials — `faith-chapel.md §0`.)*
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

#### Phase 6 — education, health, civic gifts, morale, nomads — "2D feature complete" ⛳ CLOSED AT ITS GATE (D1225, 2026-12-15); ⭐ ORDERED (D750) *(read "▶️ CURRENT, AT ITS GATE (D1214)" until D1225; "▶️ NEXT (D748)" until D1220)*

**⭐ The order (D750, 2026-11-14 — recommended from the dependencies this list already states; Joe: *"Yes, write it"*).**
Not a schedule to build in parallel: one at a time, each its own slice, spec first.

1. **The school** — ✅ **built and merged into `main` (D752–D769), unplayed**: seven years at 5–12, fuller loads, a gentler
   old age, reads the year, warm in winter (`school-and-education.md §12`) *(read "specced, blocked by nothing" until
   D769)*; the generational loop's next beat
   (skill passed on by teaching, not only beside a master).
2. **Water as a household need** — ✅ **merged and pushed (D783)** *(read "📝 specced, ⏸️ four calls Joe's; 🔨 on `slice/water-need`" until D1220)*: 📝 **specced, ⏸️ four calls Joe's; 🔨 on `slice/water-need` (D775, `water-need.md`)** —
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
   **W2** morale — ✅ **merged into `main` at his word (D810); the player's word *contentment* (D797), his six calls as recommended (D798)** → **W7** a second crop, **barley** — moved ahead of W3 at his word (D821, *"Yes, barley first"*); ✅ **merged into `main` at his word (D830)**; 📝 specced (D822, `specs/barley.md`), ✅ every call (D823–D824), ✅ built (D825–D827), ✅ played (D828), ⭐ **merged into `main` at his word (D830)** → **W3** beer and the tavern, **brewed from barley** (D821) — 📝 specced (`specs/tavern.md`), ✅ every call (D834; the tavern kept by a keeper, his 3B), 📏 measured (D835), ✅ **built on `slice/w3-tavern` (D836)**, ✅ the gate's golden (D841), 🐞 played (D838–D847), ⭐ **merged into `main` at his word (D849)** → **W14** the market stand, learned by the long walk (D839, *"The long walk"*) — 🔨 claimed on `slice/w14-market-stand`, 📏 measured and 📝 specced (D851, `specs/market-stand.md`), ✅ every call (D852: four as recommended, and *"its own marketer - only 1"*), ✅ built (D853–D856), played, ⭐ **merged into `main` at his word (D859, *"played it, merge"*)** *(read "queued, not specced" until D851, "⏸️ five calls his" until D852, "🔨 building" until D859)* → **the library's borrowing**, Joe's play note taken between W14 and W4 (D863, *"systems: library"*): a villager walks from home to the library and carries paper home, and a letter now and then brings one relative up the valley — 🔨 claimed on `slice/library-borrowing`, 📏📝 measured and specced (D864, `specs/library-borrowing.md`), ✅ every call as recommended with two additions (D865), ✅ **built, played, merged and pushed (D866–D872)** *(read "🔨 building" until D1220)* → **W4** the cemetery and the gravedigger (D395) — 📏📝 measured and specced (D890–D891, `specs/cemetery.md`), merged as docs (D892); his answers (D905): three sizes placed like buildings, the **groundskeeper**; 🔨 re-cut on `slice/w4-cemetery` (D905), every call his answered (D906: the sizes as recommended, the small free; it wears; an old save unlocks on load), steps 1–7 built (D907–D912), 🐞 played (D915: the idle groundskeeper a laborer between), ✅ played again, *"looks good!"*, the golden that buries people (D916), ⭐ **merged into `main` at his word (D917, *"Yes, merge"*, `6d03eab`), ⬆️ pushed at his word (D918, *"Push main"*; it went out with the art lane's A279); `slice/w4-cemetery` deleted** → **W5** skill for the seven
   trades without one, and their techniques, the crop that stands into winter among them — ✅ **merged into `main` at his word (D930)** → **W6** health, diet first — 🔨 **claimed on `slice/w6-health` (D932)**; ✅ **the diet, fever and the herbalist, and the infirmary built, played, merged and pushed (D932–D997)** *(read "claimed" alone until D1220)* →
   **W8** drought, then fire and blight — 🔨 claimed on `slice/w8-drought` (D1007), 📏📝 measured and specced (D1008, `specs/drought.md`), ✅ his ten calls as recommended (D1010), ✅ built and measured (D1011), ✅ drought played and merged (D1012); 🔨 fire and blight claimed on `slice/w8-fire-blight` (D1014), 📏📝 measured and specced (D1015, `specs/fire-and-blight.md`), ✅ his twelve calls as recommended (D1016), ✅ blight built (D1017), ✅ blight merged (D1018); 🔨 fire claimed on `slice/w8-fire` (D1020), ✅ fire built (D1021), played, his two finds done (D1022), ✅ fire merged (D1023), ⬆️ pushed (D1024) — **W8 done** → **W9** paving — 🔨 claimed on `slice/w9-paving` (D1025), ✅ built overnight on assumptions his to overrule (D1026, `specs/paving.md`), played and ⭐ merged at his word (D1027), ⬆️ pushed (D1028), ▶️ the art lane's pictures, then his eyes on it → **W10** warm clothing, sheep and wool — 🔨 claimed on `slice/w10-warm-clothing` (D1036), 📏📝 measured and specced (D1037, `specs/warm-clothing.md`), ✅ his ten calls as recommended (D1038), ✅ **built, played, merged and pushed with sheep at the post, his play notes and shearing at the fold (D1039–D1068)** *(read "🔨 building" until D1220)* →
   **W11** the caravan and the cart road — re-shaped at his word into Tobin, the wandering carter, ✅ **built, merged and pushed (D1102–D1111, `specs/caravan.md`)** → **W12** the fountain and the Shining Rock (a monument, no effect *(read so until D1114: now the first two tier-2 gifts, earned by several things at once, each with a benefit)*) — 🔨 claimed on `slice/w12-gifts` (D1112), 📏📝 measured and specced (D1113, `specs/gifts.md`), ⭐ re-shaped at his word into the second tier of unlocks (D1114), ✅ built at his *"Yes, as recommended"* (D1115), ⭐ the fountain on a paved square at his word from play (D1116), and kept off every yard (D1117), ⭐ merged into `main` at his word (D1118), ⬆️ pushed (D1119) *(read "⏸️ the say-back and three numbers his" until D1115)* →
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

**⭐ THE FINISH — the plan to close Phase 6 at its gate (D1214, 2026-12-13, Joe: *"Yes, as recommended"*).** Every item above
is built, merged and pushed; what is left is the gate below, on Phase 5's pattern (D642–D649, D743–D748). One slice at a time:

1. **The laborers' day, and the sheep on the infirmary's roof** — 🔨 claimed on `slice/laborers-day` (D1214); ✅ built there
   (D1215–D1216, his *"a, b, c and S1"*), ✅ merged and pushed at his *"Merge and push"* (D1217). His Willowdale
   notes' leaks 4–7, measured on his saves and the harness first, shapes his to pick; the sheep a small fix of its own.
2. **The golden audit** (gate item 2) — which pinned goldens reach the school, morale's departures, diet and health, the water
   need and drought; a village posed where they all run, pinned on `phase-5-golden.md`'s pattern. 🔨 claimed on
   `slice/phase-6-golden`; ✅ built there (D1218, `specs/phase-6-golden.md`): `PhaseSixGoldenTests`, 35 years, 17 guards; ✅ merged and pushed at his
   *"Merge and push"* (D1219).
3. **The gate slice** (items 4 and 6, item 3's checklist) — every spec's status line against §7 and the suite,
   `content-inventory.md` off the code, §4 and §6 agreeing, a milestone-map row a Phase 6 milestone; drought, fire, blight and
   fever each with its warning sentence and its answer; his QA checklist in the milestone map's order. 🔨 claimed on
   `slice/phase-6-gate`; ✅ built there (D1220, `specs/phase-6-exit-gate.md`, `specs/phase-6-qa-checklist.md`) — ✅ merged and pushed at his
   *"close it"* (D1225).
4. **His walk** (items 3 and 5, item 6 seen) — the checklist on a new game and his Willowdale, its log read for what it reached
   before any verdict (D747), no `ERROR`; his open look calls answered along the way (W9's overnight assumptions, the zone seams
   and note 7, the herdsman's tending pose, the town hall window, the Chronicle's visuals), or moved out in words. ✅ Run A
   (D1223), Run C in part (D1224); every look call approved, *"all are approved"* (D1225).
5. **His walk's fixes, then the close** — item 7 recorded item by item, the gate merged at his word, Phase 6 closed here and in
   §6, and Phase 7 begun with 7A. ✅ His six built (D1223), item 7 read (D1224), the gate merged and pushed and Phase 6
   closed (D1225); 7A not claimed.

**Moved out at his word (D1214):** deaths and hazards, a building's history piece 3, paving on the lines and a paved square →
Phase 7; the season-turn hitch and a Release build → Phase 8.

#### ⛳ Phase 6's exit gate — ✅ ACCEPTED AS WRITTEN (proposed D750, accepted by Joe D751, 2026-11-14: *"Accept as written"*) — ⛳ ALL SEVEN HELD AT THE MERGE (D1225, 2026-12-15)

*Written at the phase's start this time: Phase 5 ran two months before it had an end (D640). The same five items as
D641, and one this phase owes its pressures. **In force since D751 — Phase 6 ends when all seven hold, and not before.***
*(Read "all six" until D776, when Joe's systems complete became item 7.)*

1. **Every item on the Phase 6 list has a verdict** — built, played and merged, or moved out by Joe in words with a §7
   entry saying where.
2. **A determinism golden that reaches the Phase 6 systems** — the school, morale's departures, diet and health, the
   water need, drought — posed where the unattended harness never reaches them (D642's audit, again).
3. **A QA checklist Joe walks** — in the milestone map's order, plain words; **the walk's log is read for what it
   reached before the verdict is recorded** (D747). **📝 Written (D1220): `specs/phase-6-qa-checklist.md` — ✅ walked: Run A (D1223), Run C in part (D1224), every look call approved (D1225).** *(Read "— ⏸️ his walk" until D1223.)*
4. **The docs true at the gate** — every spec's status line against §7 and the suite, `content-inventory.md` read off
   the code, §4 and §6 agreeing, a milestone-map row for every Phase 6 milestone. **✅ Done at D1220** (`phase-6-exit-gate.md §6`).
5. **The four checks on the merged tree, and a played run with no `ERROR` in its log.** **✅ At the merge (D1225); his walk's logs
   the played run.**
6. **Every pressure telegraphed, legible and answerable** (§0.1) — drought, fire, blight and any sickness: its warning
   sentence in its spec, the warning seen in Joe's walk before the pressure lands, and its answer built. **✅ The sentences and
   the answers traced, spec to code, and each warning seen before its pressure on today's build (D1220, `phase-6-exit-gate.md
   §8`); fever seen in his walk (D1224); its findings fixed at his word (D1222, D1223).** *(Read "— ⏸️ seen in his walk; two findings his (§8.6)" until D1224.)*
7. **Systems complete** (Joe, D774; placed here D776, *"All as recommended"*) — every in-game system, building, profession,
   upgrade tier and tech unlock on the reviewed backlog is built, working and approved by Joe, or moved out by him in words
   with a §7 entry saying where. Item 1 covers the list above; this one covers the review's. **The reviewed list is
   `systems-complete.md §5.1`'s W1–W13 and §4.2's half-built rows (D789, *"All as recommended"*).** **✅ Read row by row (D1224,
   `phase-6-exit-gate.md §9.1`): it holds.**

#### Phases 7 and 8 — mods, and release (the 2D map is the game: no 3D front end, Joe, D725) — ▶️ PHASE 7 CURRENT (D1225): 7A first — ✅ built, merged into `main` and pushed (D1226–D1230, `specs/rows-into-data.md`); 7B faith — ✅ built, merged into `main` and pushed (D1231–D1234, `specs/faith-chapel.md`); 7C orchards and bees — ✅ built, merged into `main` and pushed, his calls *"All as recommended"* (D1235–D1239, `specs/orchards-bees.md`)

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
- **Moved here from Phase 6 at Joe's word (D1214, *"Yes, as recommended"*):** to **Phase 7**, deaths and hazards (*Joe's
  ideas* 8), a building's history piece 3 (names as links, `building-history.md`), and paving on the worn lines with a paved
  square (*Joe's ideas* 7); to **Phase 8**, the season-turn hitch (550–620 ms ticks) and a Release build (D1192–D1195).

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
| after a master miner | **The Shining Rock** — the second tier-2 gift: a master miner's eye finds it; a gift with a benefit *(read "later — after some ore is mined; undecided" until D1220)* | D1112–D1119, `gifts.md` |
| *Phase 6's milestones (D1220, its gate's item 4) — the years measured where a spec measured them, else "not measured":* | | |
| from the founding | **Water at home** — a jar of 120, filled at the nearer of a well or the river bank when it is down to five days; running dry said, never a death | D775–D783, `water-need.md` |
| from the founding | **The chronicle** — the sim's facts, the cousin bar, a person's page; the Chronicle window and the village tree once the hall stands | D1130–D1156, `chronicle.md` |
| ~8 (8–11) | **Barley** — 8,000 forage gathered: barley, the brewery and the tavern learned together; ale, a keeper, an evening within 12 tiles | D821–D849, D1100, `barley.md §11.6`, `tavern.md` |
| at a long walk | **The market stall** — somebody walks ten days for a food; half a market, among the far houses, with a marketer of its own | D851–D859, `market-stand.md` |
| once a library stands (~15–19) | **The school** — teachers, ages 5–12; a graduate carries more, ages more gently and reads the year (a pressure told a season sooner) | D752–D769, `school-and-education.md` |
| once a year from the first | **Contentment** — an unsettled family warned a year ahead, gone after two; the first to leave at Year 36 in the posed golden | D797–D811, D1218, `morale.md` |
| once in a blue moon, or called | **Tobin the carter** — a stranger's cart with wares only he brings; his first visit Year 8 in the posed golden | D1102–D1111, D1218, `caravan.md` |
| at the first illness | **The herbalist's hut** — herbs and a remedy; the moment says a hut can be built | D951–D968, `health.md §6.3` |
| at 15 people (~20–25) | **Fever** — winter only; it can kill nobody until herbalism has been known a full year; told each autumn to a village run down or of 50 where the remedies fall short | D989–D993, `health.md §6.1`, §7.11 |
| herbs known two years, then an outbreak | **The infirmary** — beds stocked from a hut, the sick tended there | D981–D997, `health.md §7` |
| 3 harvests, then 1–3 years | **The first dry year** — foretold at the thaw (a winter sooner with a graduate); a field within 12 tiles of a well ripens whole | D1007–D1013, D1099, `drought.md` |
| a dry summer, a builder at work | **The first fire** — at a hearth: put out with a well within 12 tiles, else burnt and raised again; a one-tile gap a firebreak; stone does not burn | D1020–D1024, `fire-and-blight.md §5.2` |
| barley known, 3 harvests, then 2–4 years | **The first blight** — foretold at Winter's turn (the fall with a graduate); the other crop stands, rotation holds half | D1014–D1018, `fire-and-blight.md §5.1` |
| a quarry standing; *setting cobbles* worked out | **Gravel roads, then cobbled roads** — paving a worn path; cobbles a master builder's technique a library keeps | D1025–D1030, D1210–D1213, `paving.md` |
| after the trading post (~51) | **Sheep** — by chance on a boat, bought at the post; shearing, wool and the wool coat at the tailor's | D1036–D1068, `warm-clothing.md` |
| with the town hall (30–60) | **The Records window** — Founders, Collections, Knowledge, Charts and the Family tree | D1120–D1125, D1154, `town-hall.md §12` |
| every technique known | **The great library** — a free gift, a shelf for every technique (13) | D927, D1211, `skills-for-every-trade.md §7a` |
| hall, market and tavern close, water at every door | **The fountain** — the first tier-2 gift, on a paved square | D1112–D1119, `gifts.md` |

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
7. **Paving follows the lines; a paved square later (A464).** *"the way that gravel and cobblestone should work is the villagers
   paint an existing worn path and that 'cements' the path, few thin lines, the paths you'd draw on a hand-sketched map - that is
   the only part of the map that should be 'upgraded' to gravel or cobblestone"* — and *"maybe parking lot mode is the next upgrade
   after cobblestone - free form area painting by path type?"*, a **separate tool** (his answer, not a toggle on the brush).
   - **(a) The brush follows the lines** (§2.6's *"upgrades an emerged path"*): a tile can be paved only where a drawn lane crosses
     it (`TrailNetwork`'s thinned lines, D581, the view's today — the sim would need its own answer); elsewhere the brush refuses,
     charges nothing, and its brushful shows nothing. Today it takes any worn tile, so a wide worn place can be paved where no line
     runs, and the map shows grass there (his Willowdale tiles at (2, −1)–(3, −1), D1169).
   - **(b) A paved square**, a tool of its own unlocked after cobblestone with the settlement's size (DESIGN §2.7): a free-drawn
     area laid in gravel or cobble — a market square, a yard. The drawing exists: A463's contour of the laid tiles, undone at A464,
     kept in history for it.
   - **To settle before a spec:** how the sim knows a line from a worn tile; what becomes of tiles already laid off the lines (his
     two: lifted with their stone back, or left); the square's unlock and its cost.
   - *(Moved out to Phase 7 at Joe's word, D1214.)*
8. **Accidental and childhood deaths (his Willowdale notes round 2, note 6, 2026-12-12).** *"if not already in the roadmap, we'll
   need to add some random deaths and a random death chance to the game. children deaths from what children typically died of in
   the middle ages, profession deaths ([name] was crushed by a boulder at the quarry) - 3x types of death for each profession to
   keep it dynamic and fresh, but not a very high chance of death - we can tune it."*
   - ⚠️ A plain roll breaks §1.1, §1.6, §0.1 and D91 (*"seams, never a roll"*). The shape that fits is fever's (D951–D962): a
     hazard shown on the card, made likelier by things he can see and change (a worn tool, a first year, the cold), an injury
     first, tended, killing only when nobody tends it. A draft spec is in the coordinator's notes (`deaths-and-hazards-draft.md`,
     outside the repo); his two calls on it (that shape against a pure low roll; whether bad water may be a child's cause) not asked.
   - *(Moved out to Phase 7 at Joe's word, D1214: it adds a pressure, and Phase 6's gate item 6 would have to cover it.)*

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
    `worktree-slice-cart-home`, unplayed, unmerged *(merged since — `9e08a33`, and the branch is gone; D1220, Phase 6's gate)*; ⏸️ the knob's number is his.**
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

**Current phase: 7 — mods and content** (§4, *Phases 7 and 8*): 7A, the rows into the data file, first — ✅ merged into `main` and pushed (D1226–D1230); 7B faith — ✅ merged into `main` and pushed (D1231–D1234); 7C orchards and bees — ✅ merged into `main` and pushed (D1235–D1239).
Phases 0–4 complete; Phase 5 closed at its gate (D748); **Phase 6 closed at its gate (D1225, 2026-12-15).** Phase 7's
content placed (D1031–D1035). *(Read "Current phase: 6 — "2D feature complete" (§4; its exit gate accepted as written,
D750–D751; systems complete its seventh item, D774–D776)." until D1225.)*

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
- ✅ W11 the wandering carter and his cart road — specced, re-shaped at his word, built, merged and pushed (D1102–D1111, `specs/caravan.md`).
- ✅ W12 the two gifts, the fountain and the Shining Rock — the second tier of unlocks; merged and pushed (D1112–D1119, `specs/gifts.md`).
- ✅ W13 the town hall's tabs and the knowledge screen — merged and pushed (D1120–D1125); the first house's year on an older save (D1142–D1143). ⏸️ The window's design his, later.
- ✅ No sapling under any building; who was old on the People chart — merged and pushed (D1126–D1129).
- ✅ Joe's Thornfield — the woodcutter's hut free of stone, a building worked the day it stands — merged and pushed (D1133–D1136).
- ✅ The chronicle — the sim's facts, the cousin bar, the person's page, the Chronicle window, the village tree; merged and pushed (D1130–D1156, `specs/chronicle.md`). ⏸️ The page's and window's visuals his, later.
- 🔨 A building's history (Joe's Willowdale note 14) — pieces 1–2 merged at his word (D1168, D1172–D1181, `specs/building-history.md`); piece 3 not claimed. *(Piece 3 moved out to Phase 7 at Joe's word, D1214.)*
- ✅ Food reaches the table (Joe's Willowdale note) — merged and pushed (D1183–D1191, `specs/food-reaches-the-table.md`).
- ✅ The map's drawing, three fixes — nothing looks different; windowed at 20× on his Willowdale 10.9 → 20.6 fps; played, merged into `main` and pushed at his word (D1192–D1195); the season-turn hitch and a Release build left open, his word. *(Both moved out to Phase 8 at Joe's word, D1214.)*
- ✅ A wooden bridge's *Rebuild in stone*, and the question before it (Joe's Willowdale notes 3–4) — built on `slice/bridge-upgrade`, view only, seen in a window on his Willowdale; played, merged into `main` and pushed at his word (D1196–D1200, `specs/bridges.md §5.3a`).
- ✅ The docs tidy — HANDOFF's ⏸️ list 317 → 86 KB, nothing lost, habit checks, its CLAUDE.md rule; merged and pushed at his word (D1201–D1204); the digest merged down (D1205–D1206); the 18 answered, 16 archived (D1207–D1208).
- ✅ The trap digest merged down (his *okay*, then *"Yes, as proposed"*) — 24 systems lines into 11, the old ones verbatim in `docs/digest-archive.md`; merged and pushed at his word (D1205–D1206).
- ✅ Roads in the Lore tree (Joe's Willowdale note 5) — built, merged and pushed (D1210–D1213, `17a89135`, inside `232fffef`): *setting cobbles* a builder's technique a library keeps; Lore's *Gravel roads* and *Cobbled roads*.
- ⭐ The plan to finish Phase 6 — accepted, *"Yes, as recommended"* (D1214; §4, *The finish*).
- ✅ The laborers' day (Joe's Willowdale notes round 2, leaks 4–7) and the sheep on the infirmary's roof — merged and pushed (D1214–D1217, `laborers-day.md`, `cemetery.md §6.3`).
- ✅ The Phase 6 golden audit (gate item 2) — built, pinned, merged and pushed (D1218–D1219, `phase-6-golden.md`).
- ⛳ The gate slice (items 4 and 6, item 3's checklist), two fever fixes and his walk's six; his look calls approved; merged and pushed at his *"close it"*: Phase 6 closed (D1220–D1225, `phase-6-exit-gate.md`, `phase-6-qa-checklist.md`).

**Phase 7, in the order built** (§4, `specs/phase7-content.md §4`):
- ✅ 7A the rows into the data file — merged and pushed: every list and row in the file, the price keys out, Joe's calls *"Yes to both"* (D1226–D1230, `specs/rows-into-data.md`).
- ✅ 7B faith, the chapel and the priest — merged into `main` and pushed (D1233–D1234): the service eases any one worry; learned with the large cemetery at a small's 20 burials, the church at 40; the medium retired (D1231–D1234, `specs/faith-chapel.md`). ⏸️ The pictures the art lane's.
- ✅ 7C orchards and bees — merged into `main` and pushed (D1238–D1239): the orchard, the apiary and the beekeeper, cider, perry and mead, the bees' 15 %; Joe's calls *"All as recommended"*; stand-ins; two play notes fixed (D1235–D1239, `specs/orchards-bees.md`). ⏸️ The pictures the art lane's.
- ⭐ The word before pulling down an orchard or a field — merged into `main`, not pushed; his three calls as recommended (D1240, D1244, `specs/pull-down-word.md`).
- ⭐ 7D the fields and the kitchen garden — merged into `main`, not pushed (D1244): Joe's seven calls all as recommended (D1241), rye (D1242), the cottage garden (D1243); the garden's yield and who works it put back to him (`specs/fields-garden.md §6`).
- ⭐ 7E the wild split — merged into `main`, not pushed (D1247): nuts and roots, venison, boar, rabbit and wildfowl by their ground, *trapping*, the first poultry; six calls his to overrule (D1245–D1246, `specs/wild-split.md`). ⏸️ The pictures the art lane's.
- ⭐ 7F the farmyard — merged into `main`, not pushed (D1250–D1252): pigs on the woods and killed but a quarter in autumn, hens for eggs and chicken, goats on steep ground, *selective breeding*; eight calls his to overrule (D1248–D1249, `specs/farmyard.md`). ⏸️ The pictures the art lane's.
- ⭐ 7G the kitchen — merged into `main`, not pushed (D1254): creamery and cheese, the smokehouse, the tavern's pot, a better mill and oven; thirteen calls his to overrule (D1253, `specs/kitchen.md`). ⏸️ The pictures the art lane's.
- 🔨 7H building materials — built on `slice/materials`, unmerged (D1255): the sawpit, the mason's yard, the clay pit and the kiln; the church and the manor priced in their goods; a slate or tiled roof never burns; calls his to overrule (`specs/materials.md`). ⏸️ The pictures the art lane's.

**Between the W items** (Joe's play notes and fixes, each merged at his word): Oakmont's bounce (D771–D772); the
established line (D784–D785); the Kith rename (D812–D813); play notes (D814–D820); the HUD (D873–D885) and its note 1
(D886–D889); play notes, batch 2 (D893–D904); move, revamped (D945–D950); the build cards (D970–D975); the lore panel
(D976–D980); the HUD play notes (D998–D1001); store limits by trade (D1002–D1006); the docs archive (D1069–D1071); the sim split, `SimWorld` and `BehaviorSystem` by system (D1086–D1088).

**Systems now:** 🔨 `slice/materials` — 7H, building materials, under Joe's overnight word (cut from `main` at `ffe61ff1`). *(Read "✅ no slice open — 7G, the kitchen, merged into `main` overnight, **not pushed** (D1254); 7H is not started." until this claim.)*

**Art now:** `art` in `.claude/worktrees/art`; its newest entry is the head of §7's Art list, its queue the 🎨 items in HANDOFF's ⏸️ list.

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

- **D1247 · 2026-12-16 · ⭐ 7E, THE WILD SPLIT (D1245–D1246), MERGED INTO `main` UNDER JOE'S OVERNIGHT WORD — `90e8db64`, `--no-ff`; NOT PUSHED; HIS PLAY FOLDER NOT MOVED.** His words, typed in the coordinator's session as he went to bed and relayed: *"im going to bed now, but i want you to power through the rest of the content packs with your best judgment. give me a clear write up when you're done and ill review in the morning and we can pick up again."* — read, as D1244 read it, as: merge locally when green, never push. **`main` had moved** (the art lane's 7D pictures, `c3444885`, A499–A501), so it was merged into the slice first (`4ca51b7d`): two conflicts, both kept whole — the probe's list of pictures owed (7D's six came off at A500, 7E's six go on) and the carried-goods colours (the painted turnips and beans, then 7E's stand-ins). **⭐ A view bug the merged tree's probe caught** (`c56c9bd1`): its `spoilers:` line went ⛔ — under *all learned* the cart, the stock limits and the bar's *more ▾* hid the six wild kinds. A wild kind is known once had (D1246's call 7), and the view redraws those lists only when a building's flag flips, so in play the first nuts would have stayed hidden until something else was learned; the probe's pose sets the view's flags, not the sim's state. Fixed wool's way (W10): the view latches the sim's own `KnowsOf` for the six once a sim day (`_wildHad`), redraws when the set changes, and the pose sets the latch. ⚠️ **The latch's daily asking is not itself guarded** — the probe proves the pose, not the day the first nut comes in; said, not hidden. Three ⛔ besides were the art merge's new textures not yet imported in this checkout: a headless `--import` (ten stray `.cs.uid` deleted after, the `.import` churn left unstaged) and they went ✅. **The four checks on the merged tree** (suite on `4ca51b7d`, the view fix touching no sim, data or test file): **suite 3,112 passed, 0 failed, 5 skipped in 26.3 minutes**; view build 0 warnings, 0 errors; **probe 234 ✅, 0 ⛔**, `bar height` 110, `tile centres` ✅, `new game:` ✅, `done.`; goldens grep 479 lines before and after (D1246's fifteen re-taken, none since). Docs checks green (`check_habits.py` warns D1246 is long), both archive provers PROVEN. `slice/wild-split` deleted. The morning note is `overnight-7E.md` in the coordinator's notes folder. Ten a lane: D1237 rolled to the foot of `D1200-D1299.md`.
- **D1248 · 2026-12-16 · 📝 7F, THE FARMYARD, CLAIMED ON `slice/farmyard` (cut from `main` at `e3e9c83e`; claim `d9c1c03d`) AND SPECCED — `specs/farmyard.md` (new); EIGHT CALLS DECIDED UNDER JOE'S OVERNIGHT WORD, HIS TO OVERRULE IN THE MORNING.** Started by the coordinator after D1247, under his words as he went to bed (typed in the coordinator's session, relayed): *"im going to bed now, but i want you to power through the rest of the content packs with your best judgment. give me a clear write up when you're done and ill review in the morning and we can pick up again."* Each call is this slice's recommendation, decided without him; the option passed over is named. **(1) No new buildings: the barn keeps pigs, hens and goats** — rows 2–4 on W10's shape (`warm-clothing.md §5.1`: *"never a second herd system"*), picked on the barn's card as sheep are; the art lane draws a barn keeping hens as a coop and one keeping pigs as a sty — passed over: a coop and a sty as buildings of their own, each a trade, a card, a build-bar button and a hay chain again. **(2) Pigs are the woods' (pannage):** a pig barn holds pigs on its wooded tiles alone, three a head; they farrow fast (30 head-days, a cow's 240) and in autumn none farrow and all but a quarter of the pasture's head are killed for **pork**, 250 and a hide each; the winter's hay is the stock's — passed over: woods as a bonus on an ordinary pasture (no reason to keep a wood standing), and a slaughter at every barn (cattle and sheep are kept through winter today, and their winter is W10's balance). **(3) Hens:** a tile a head, a hatch every 60 head-days, laying on every second spring and summer day while a herdsman is seated to gather (**eggs**, their own limit row, 1,000), thinned by half in autumn for **chicken** (40 a head, poultry, counted with meat), fed hay in winter as any beast — passed over: grain as their winter feed (a second feed chain), and a coop in each cottage's yard (the garden's yard is 7D's, and no one in it could be a herdsman). **(4) Goats graze steep ground:** a barn keeping goats may paint its pasture on steep ground, which refuses every other field and pasture (D814) — the refusal now says *"Too steep to build on — only goats graze steep ground."*; two tiles a head, 120 head-days, 300 meat and 5 hides a cull; **no milk until 7G**, whose creamery it feeds — passed over: milk now, with nothing to make of it. **(5) Selective breeding** is the herdsman's second technique, worked out at mastery as *good hay* is: while known, every herd's head-days to a birth are a quarter fewer — passed over: learned after 30 years on the task (no herdsman of his has 13), and more meat a cull (the pasture's room is the limit; faster breeding is more culls on the same ground). **(6) Turnips stay a garden food, not fodder** (7D left it here): hay is the one winter feed — passed over: turnips eaten from the barn when the hay runs out (ten hand-written places name hay, for a garden that lifts 12 a bed). **(7) Who sells them** (D61): upriver 8 goats beside its sheep; downriver 6 pigs and 12 hens; on half the boats each, sheep's chance (D1046); a live pig and goat worth 100, a hen 20 — passed over: the carter selling pairs (his wares are W11's row, a later word). The overland town keeps none: it sends no boat (the first draft gave it 6 pigs; the build read the boat rule, D1249). **(8) Pork, chicken and eggs are known once had** (7E's rule, D1246 call 7): no store, market or limit sets room aside for them before a barn has culled or laid one. **Measured first** with `tools/harness/ZzFarmyard.cs` (new, README'd) on copies of his eight newest saves (2026-12-10 to 12-15), read only: ⚠️ **his pastures are already part wood** — Hollowmere 49 of 76 tiles, Willowdale 61 of 97, Elderwood 27 of 67 — so a pig barn there would hold 16, 20 and 9 pigs on the ground it has; Ashbourne's is open grass. ⚠️ **Steep ground lies far from every barn he has placed** (0–11 tiles within 12, though his hilly valleys hold 600–700): goats need a barn placed for them, as 7E's fowl need a lodge by the river. No herdsman of his is a master (12 years the most; mastery is 20). A year of each kind stepped by hand on a 70-tile pasture (`herdmodel.py`, before the build): cattle 4,500 meat, sheep 7,800, pigs about 7,000 pork (winter hay for 5), hens some 2,300 chicken and 1,800 eggs. Spec first; then tests, then code (D1249).
- **D1249 · 2026-12-16 · 🔨 7F, THE FARMYARD, BUILT ON `slice/farmyard` — under Joe's overnight word (D1248's eight calls, his to overrule in the morning); UNMERGED AT THIS ENTRY.** **The rows:** three goods, ids 41–43 — pork (meat, `counted_as` meat, *"the pigs"*), chicken (poultry, `counted_as` meat, *"the hens"*), eggs (poultry, a limit row of its own) — and animals 2–4 with six new columns on `AnimalRow`, every one defaulted so cattle and sheep read as they did: `meat_good` (what a cull gives: pork, chicken, meat), `grazes` (`Wood` for pigs: the wooded tiles alone), `grazes_steep` (goats), `kept_over_winter_percent` (pigs 25, hens 50: below 100 the kind is slaughtered in autumn), `lays` and `days_per_lay` (hens: eggs every second day); technique 14, *selective breeding* (`births_sooner_percent` 25, the herdsman's skill, worked out at mastery); the neighbours' herds (upriver + goats 8, downriver + pigs 6, hens 12); the great library's 15th shelf (D1246's trap, paid in advance); eggs' starting limit 1,000 — in `data/sim.config.json` and the C# copy, held equal by `ShippedRowsTests`. The load refuses a farmyard row that cannot mean anything, and says which (seven cases: a cull's meat nobody eats, a lay with no days, days with no lay, a laid good nobody eats, nothing kept over winter, more than all kept, breeding at 100 %). **The sim:** `SimWorld.Farmyard.cs` (new) — `WoodedPastureOf` keeps each barn's wooded count until the paint (`Zones.Edits`) or the ground (`TerrainGeneration`) moves, the fold's shape (D1064), so `PastureFor` asked every tick never walks the pasture (CLAUDE.md); `GrazedTilesOf`, `WinterStock` (the pasture's head × the kept share, at least a pair), `SlaughterIsOwed` (autumn, a slaughtered kind, more head than the stock — the herdsman's cull, first in his day as every cull is; ⭐ **and on into winter until the stock is reached**, below), `HeadDaysToABirth` (the row's, a known breeding's share fewer), `LayingToday` (head `h` lays on the days where `(day + h) % every == 0` — an even share each day, **no counter saved**), `LayTheDay` (spring and summer, a herdsman seated, into the barn's buffer as far as it has room). The herd's own code reads them: `PastureFor`, `WinterHayWanted`, `CullIsOwed`, `GrazeAndGrow` (no births in autumn for a slaughtered kind), `TendTheHerds` (the day's laying), `CullABeast` (the row's meat good; the log says the slaughter once, when the stock is reached: *"The pigs at Hollin Barn are killed for the winter — 5 kept to breed from in spring."*). **Goats:** the steep refusal (D814) is lifted for a herdsman's barn whose kind grazes steep; every other pasture there is told *"Too steep to build on — only goats graze steep ground."* **Known once had** (call 8): `KnowsOf` holds pork, chicken and eggs back until one is made, 7E's rule. ⭐ **Two changes the spec did not have, both found by the suite:** (a) **the eggs' 1,000 is set the day the first egg is laid, not at the founding** (`FirstOfTheFarmyard`, the orchard's way, D1236) — set at the founding it moved the infirmary's golden and the fifty years of substrate, villages that never keep a hen: a limit is hashed; (b) **a limit row names a farmyard good only once had** (`LimitRowNameOf`) — the meat row was *"meat, game, pork and chicken"* from the first day, naming beasts a village had never seen; it reads *"meat and game"* until the first pork. And the barn's card asks *"choose what the barn keeps (cattle, sheep, pigs, hens or goats)"* — commas since five. ⭐ **Two more from the posed runs on his saves (below):** (c) **a slaughter not finished in autumn goes on into winter** — the card says *"… in for the winter — still being killed down to the 4 kept; the hay is laid in for them."*; (d) **a pig or hen card counts its hay days for the stock kept** — *"hay for 30 winter days of 30 for the 4 kept"* — where it had said *"hay for 14 winter days of 30"* beside *"the winter's hay is in"*. ⚠️ **The spec's overland town kept 6 pigs: taken out** — it sends no boat (D1046), so the row could never reach the valley (spec §0 call 7 says so). **The view:** the person card says *"at the slaughter at …"* and *"gathering the eggs at …"* (`SayTheFarmyardWork`); the barn's card says a pig pasture's wood (*"… in the woods of … tiles (… wooded: room for … — pigs feed in the woods, open ground holds none)"*), the autumn's slaughter owed, under way and done, and whether anybody gathers the eggs; the daily latch that shows a wild kind the day it is first had (`_wildHad`, D1247) shows the farmyard's three too; stand-in colours for the goods, pork and chicken carried on the shoulder and piled as joints, a coloured disc a beast (pig pink, hen white and small, goat brown); the three icons on the probe's list of pictures owed (`ArtAwaited`). **Tests:** `FarmyardTests` (new, 14 facts and two theories, seven cases and six) and 15 test files changed — two goldens files re-taken, the rest a row, a count or a sentence that names every good, animal or technique (the moddeds' pitch and planks from 41 to 44, the edible goods 23 → 26, the slots 42 → 45, five animals, a 15th technique, the barn's kinds sentence, the steep refusal for a barn, three fields the save names and does not save — the wooded count, derived). **Red-checked (D326): 26 mutants, 26 red, 47 red results** — pannage 2, the wooded count walked every ask 1 and never refreshed 2, the winter stock the whole pasture 2, no pair kept 1, the slaughter never owed 2, stopped at winter 1, never said 1, autumn births 1, breeding ignored 1, laying off by one 3 (a theory case, the hens, the sum), laying with nobody seated 1, laying in autumn 1, the cull's meat as meat 2, a farmyard good not one 5, known before had 5, the load taking any farmyard row 6 (its six cases) and breeding at 100 % 1, goats refused steep 1, the game named per kind 1, the kinds joined with *or* 1, the eggs' limit at the founding 2 and never set 1, the row naming the unknown 2, the hay days for today's head 1. ⚠️ **One scored zero first and is written down:** the pair kept to breed from (`Math.Max(2, …)` → 0) — no test had a pig wood small enough; `ASmallPigWoodKeepsAPairToBreedFrom` was written for it and is its one red. Two mutants broke the build instead (`IDE0052` on a field the mutant stopped reading; `CS0162` on `if (false)`) and were rewritten before they counted (D801's trap); and two mutants' replacement text was not unique, so the first runner could not revert one — the file was put back from the copy taken before the run, and the runner now refuses a mutant whose text is not unique. **Goldens: four values moved in two files, every one explained by ablation** — Phase Five's two by the neighbours' new herds alone (a woken region hashes a neighbour's herds where not nought, and the boats ask after each kind: with the new herds out both return to their pins; with selective breeding's row out they do not move); Phase Six's two by those and by its posed herdsman working out *selective breeding* (with the herds and the technique's row both out every value returns; with either one in each moves — the four intermediate values written beside each pin). ⚠️ **The first count was 26 failures, listed whole from the `Failed` lines (D1246's trap, the theory's case `(shipped: True, …)` counted), and two of them were goldens the build should not have moved** — the infirmary's and the fifty years of substrate, moved by the eggs' limit at the founding; holding it back, (a) above, put both back on their pins untouched. The two goldens files each assert a second golden after the first (D1246's trap): they showed once the first were re-taken, and were ablated the same way with the first pin set to its ablated value. **Measured on his saves, posed** (`ZzFarmyard.cs`, `ZZ_POSE` re-picks a standing barn with 4 head; copies only): **Elderwood's** 67-tile pasture, 27 of it wooded, holds 9 pigs — they farrow to 9–10 each summer and are killed down to their pair each autumn, **4,000 pork the first year, 2,500–3,250 after**. ⚠️ **Hollowmere's** 49 wooded tiles hold 16, but its meat row held **5,554 against his 2,500 limit**: the barn's buffer filled at the ninth pig and one herdsman carried it off a load at a time, so autumn ended at 7 of 16 and the pigs above the stock ate the hay laid in for 4 — the next spring's hay ran out. The winter carry-over (c) is the answer the code can give; ⚠️ **in that posed winter his herdsman was seen at the cull with room in the barn and the head did not fall — not traced tonight**, said rather than hidden. *(Traced at D1251: not the meat limit — one carrier at a time, D1184's one claim, at a barn the slaughter fills, while 24 laborers rested; the herdsman "at the cull" was between armfuls of his own and a cold winter's errands.)* Ashbourne's pasture has no wood (room for none: posed pigs are culled off it); Willowdale's barn, posed in winter with no hay, lost all four. **Hens** from 4 head grow slowly at a hatch per 60 head-days — 26 head after two years at Hollowmere and Elderwood, 184 then 493 eggs a year at Hollowmere; a full 64-tile flock would lay some 5,800. **Suite: 3,139 / 0 / 5 in 26 m 31 s on the slice's tree** (3,142 tests at the first run, 26 failing, before the two guards written since); **the view build, the probe and the goldens grep on the tree merged with `main`, recorded in D1250.** Goldens grep 479 lines before and after (four values re-taken in place). Ten a lane: D1238 and D1239 rolled.
- **D1250 · 2026-12-16 · ⭐ 7F, THE FARMYARD (D1248–D1249), MERGED INTO `main` UNDER JOE'S OVERNIGHT WORD — `0211d85f`, `--no-ff`; NOT PUSHED; HIS PLAY FOLDER NOT MOVED.** His words, typed in the coordinator's session as he went to bed and relayed: *"im going to bed now, but i want you to power through the rest of the content packs with your best judgment. give me a clear write up when you're done and ill review in the morning and we can pick up again."* — read, as D1247 read it, as: merge locally when green, never push. **`main` had moved** (the art lane's 7E pictures, `38cf83d3`, A502–A503), so it was merged into the slice first (`e8a5a08b`): four conflicts, both lanes kept whole — the probe's list of pictures owed (7E's six came off at A503, 7F's go on), the carried goods (7E's painted brace for rabbit and fowl; pork and chicken carried as joints, a case of their own), the piles (rabbit and fowl laid out in braces now, pork and chicken with the joints), and HANDOFF's 7F item. **⭐ The merged tree's probe caught a gap of the slice's own:** `ui icons:` went ⛔ — *"no file for beasts/pig, beasts/hen, beasts/goat"*: the trading post's Beasts tab wants a picture for every kind of animal by name (A418), and 7F added three. Until painted the tab shows the barn's picture, as it did for the cow and sheep before T5, so the three went on `ArtAwaited` with the three goods, and into the art lane's ask in HANDOFF and `farmyard.md §8`. The art merge's new textures were imported first with a headless `--import` (13 stray `.cs.uid` it made deleted after; the `.import` churn left unstaged). **The four checks on the merged tree:** suite skipped by D846's rule — no sim, data or test file differs from `c9b5f4dc` (its suite 3,139 / 0 / 5, D1249); view build 0 warnings, 0 errors; **probe 235 ✅, 0 ⛔**, `bar height` 110, `tile centres` ✅, `new game:` ✅, `done.`; goldens grep 479 lines before and after (D1249's four re-taken, none since). Docs checks green (`check_habits.py` warns D1246, D1248 and D1249 are long), both archive provers PROVEN. `slice/farmyard` deleted. The morning note is `overnight-7F.md` in this session's notes folder. Ten a lane: D1240 rolled to the foot of `D1200-D1299.md`.
- **D1251 · 2026-12-16 · ⭐ 7F'S PIG STALL TRACED AND FIXED: ONE CARRIER AT A TIME, NOT THE MEAT LIMIT — A PIG OR HEN BARN NOW TAKES A LABORER FOR EACH QUARTER OF ITS ROOM HELD IN FOOD, ON `slice/pig-stall`, UNDER JOE'S OVERNIGHT WORD.** Asked by the coordinator before 7G (whose smokehouse takes pork): *"trace and fix Hollowmere's winter pig-slaughter stall before 7G starts … A slaughter that stalls with the herdsman present and room in the barn is a bug in a merged pack, not a balance call."* **Traced** on copies of his Hollowmere (pigs posed, `ZzFarmyard.cs`'s new `ZZ_TRACE`: a line at every change in the herdsman's state, the barn's pork and room, and what every laborer was doing): the autumn's kill put 9 pigs' pork into the barn, the barn's room ran out at 7 of 16, and from then **one carrier at a time** — D1184's one claim a hut, held by the herdsman's own armful or by one laborer — emptied a barn whose granary is about 15 tiles off, a round trip of about a week, **while 24 laborers rested**. Through winter the room came back between armfuls, but the herdsman, in a cold village, was carrying, sheltering or at his household's errands, and the head stood at 7 until spring; the pigs above the stock ate the hay laid in for 4. ⚠️ **D1249 had it wrong** — *"its meat row held 5,554 against his 2,500 limit … one herdsman carried it off a load at a time"*: the limit stops no carrying; annotated in place there and in `farmyard.md §5.3`, not reworded. ⚠️ **A false lead on the way:** two runs of one pose disagreed (one killed down to 6 by winter, one stuck at 7), which looked like a derived cache read at different times changing the sim — the wooded count's key was checked against every terrain write (all go through `SetTerrain`, which bumps the counter). It was the copies: the harness loads a village's newest save by file time, and a plain `cp -r` stamps every autosave alike, so the runs started in Y91 and Y93. Two runs of the same copy agree to the tick. Now `cp -rp` (HANDOFF digest, the harness header). **The fix** (`SimWorld.Farmyard.cs`, one row): `CarriersAllowedAt` — at a barn whose kind is slaughtered in autumn, the laborers allowed at once are its food's whole parts of the room, in `slaughter_carriers` (4) parts, or D1184's one claim / D1189's room's worth, whichever is more; and `LaborersMayCarry` — such a barn is carried by laborers from its first quarter, not only once swollen (D1184's half). Cattle and sheep keep the one claim: their cull comes a beast at a time. Food, not the store's whole held: the hay laid in is the barn's own and nobody carries it out. **Decided under Joe's overnight word — *"power through the rest of the content packs with your best judgment"* — his to overrule in the morning.** Passed over: **(a) a slaughter that does not wait on the barn's room** — `Stockpile.Add` clamps to the room, so the store would have to bend for one kind of cull; **(b) slower pig breeding** — less pork in every village for one far granary; **(c) a laborer for each quarter begun** (a ceiling, so 1,100 pork takes two) — posed on Hollowmere it changed nothing that mattered (the third autumn still ended at 9 of 17) and sends laborers for less. **Measured, posed, three years from his Y93 save** (pork a year; head at the third autumn's end → spring): **before**, 500 / 3,250 / **1,000**, 13 → **2** with the hay gone; **after**, 500 / 3,500 / **3,000**, 9 → 5. Elderwood, whose barn was never stalled: 3,500 / 3,000 / 2,500, killed to its pair each autumn as before. ⚠️ **Hollowmere stays carrying-bound, and that is said, not fixed:** sixteen pigs breed about half a pig a day through spring and summer, the year's overflow cull keeps some 1,100 pork in the barn, and a carrier walks about a week a round trip — its autumn's kill still runs into winter. The card says so (*"the cull waits: Ranch Dressing is full, … waiting to be carried to a granary"*); a granary by the barn is the answer in play. **Tests:** `FoodReachesTheTableTests.ASlaughterBarnTakesACarrierPerQuarterOfItsRoom` — a cattle barn full keeps one claim; a pig barn full four (`CarriersAllowedAt`), three quarters three and not a fourth, just over half two and not a third, a quarter one, a pork short of a quarter (with hay beside it) none. ⚠️ **Its first red was not the rule's:** the fixture's village has four hands, and asking for a fifth threw — the test was rewritten to four before the rule was written, and red again on the rule alone (HANDOFF digest). **Red-checked (D326): 6 mutants, 6 red, 9 red results** — the one claim back at the caller 1; the rule on cattle too 4 (`ABufferUnderHalfIsLeftToItsOwnHands`, `OnlyOneLaborerWalksToAHut` and D1189's test with the new one); half the parts 1; the swollen gate only 1; the store's held for its food 1; a ceiling for the floor 1. ⚠️ **One scored zero first and is written down:** the ceiling, while the test asked only exact quarters — the just-over-half case was written for it and is its one red. **Checks:** suite **3,140 passed, 0 failed, 5 skipped in 32 m 22 s** (26.5 at D1249; inside the 25–36 minutes this machine has given, so not chased); view build 0 warnings, 0 errors; probe 235 ✅, 0 ⛔, `bar height` 110, `tile centres` ✅, `new game:` ✅, `done.`; goldens grep 479 lines before and after, **no golden moved** — no golden village keeps pigs or hens. Docs checks green; both archive provers PROVEN. Ten a lane: D1241 rolled to the foot of `D1200-D1299.md`.
- **D1252 · 2026-12-16 · ⭐ 7F'S PIG STALL (D1251) MERGED INTO `main` UNDER JOE'S OVERNIGHT WORD — `839f65bb`, `--no-ff`; NOT PUSHED; HIS PLAY FOLDER NOT MOVED.** At the coordinator's word, as D1250: merge locally when green, never push. **`main` had moved** (the art lane's 7F pictures, `95bdfca7`, A505–A506), so it was merged into the slice first (`57beaba7`): one conflict, HANDOFF's 7F item — the stall's numbers (D1251) kept, with the art lane's note on what it painted in place of the old ask. The art merge touched no sim, data or test file. Its new textures were imported first with a headless `--import` (14 stray `.cs.uid` it made deleted after; the `.import` churn left unstaged). **The four checks on the merged tree:** suite skipped by D846's rule — no sim, data or test file differs from `09d071e2` (its suite 3,140 / 0 / 5, D1251); view build 0 warnings, 0 errors; **probe 236 ✅, 0 ⛔** (the art lane's `farmyard:` line the new one), `bar height` 110, `tile centres` ✅, `new game:` ✅, `done.`; goldens grep 479 lines. Docs checks green; both archive provers PROVEN. `slice/pig-stall` deleted. `overnight-7F.md` says what the stall was and that it is fixed. Ten a lane: D1242 rolled to the foot of `D1200-D1299.md`.
- **D1253 · 2026-12-16 · 🔨 7G, THE KITCHEN, CLAIMED ON `slice/kitchen` (cut from `main` at `629bb77e`; claim `cd39a6ef`), SPECCED AND BUILT — `specs/kitchen.md` (new); EVERY CALL DECIDED UNDER JOE'S OVERNIGHT WORD, HIS TO OVERRULE IN THE MORNING.** Started by the coordinator after D1252, under his words as he went to bed (typed in the coordinator's session, relayed): *"im going to bed now, but i want you to power through the rest of the content packs with your best judgment. give me a clear write up when you're done and ill review in the morning and we can pick up again."* — and, after a status report, *"Yes, keep going"*. **The calls, each decided under Joe's overnight word — his to overrule, the option passed over named:** (1) **milk is the barn's, laid as the hens' eggs are** — cattle and goats, a head a day, spring and summer, while a herdsman is seated, and **only while a standing creamery would take it**; milk is not food (kept in the granary beside it) — *passed over:* milk drunk at home as a food (every cattle village's food moved the day it was learned), sheep's milk. (2) **Cheese is the creamery's one good; butter folds into it** (20 milk → 20 cheese, worth 2) — *passed over:* butter as a second pick on its card: two names for one yield, which `phase7-content.md §2`'s bar refuses — ⚠️ a row he approved in §8 (D1033), folded by the bar he also approved; his to put back. (3) **Cheese and smoked meat count in the meat group, smoked fish in the fish group** — *passed over:* dairy as a sixth group (every plate, save, hash and golden a column longer). (4) **The smokehouse smokes fish or a meat picked on its card** (the brewery's shape: *Smokes: fish · meat · pork …*, only kinds the village has had), 20 in, 20 **smoked fish** or **smoked meat** out, worth 2, **burning 3 firewood a stint** and never the homes' — *passed over:* a smoked good per meat (five names for one yield), smoking poultry, a smokehouse that picks for itself. (5) **Never keeping for winter** (D37, D208): no card, log or line says they keep. (6) **Learned by doing, two Lore nodes** — *the creamery* the first spring a standing barn keeps cattle or goats with a herdsman seated, *the smokehouse* once 20,000 of what it smokes (its meats and fish) has been brought in — and **the pot is no node**: the first cheese or smoked batch puts it on, said as a moment that does not stop the game — *passed over:* the creamery at a count of culled beasts, the smokehouse at a crisis (refused by §8.6 itself), a third node for the pot (Lore's band has twice outgrown the smallest screen, D1232, D1236). (6a) **Both nodes on existing lanes** — the creamery under *Cloth and hide*, the smokehouse under *Fire and materials* — *passed over:* the Herd and Keeping lanes `tech-tree.md §9` names: built first, and the probe's `tech tree:` line failed, 708 high against the 611 the smallest screen holds at the dial's 150 %. (7) **The cook is the tavern keeper**, and **the pot is real food, not a good**: after the cups, the keeper fetches from the nearest store (never a market or a cart) up to 12 of each food group in an armful, up to 20 meals' worth (120 units), and leaves it empty while the village is short of food; a drinker who comes in with hunger 40 or more eats a meal out of it — **a share of every group in it**, the least-had first where it does not come out even, onto the plate by group, worth at least 2 a unit — *passed over:* a `hot meal` good the pot made (built first and taken out the same night: food turned into a non-food good leaves the ledger by a door it cannot see, D397), a cook's own trade (a second seat at every tavern), the hot meal carried home (D935's *"or carried home"*: the pot would have to leave as a dish), a firing for the pot. (8) **The meal rule was already built** (D1185). (9) **A better mill and a better oven are techniques** (15, 16; the miller's and the baker's skills; `yield_bonus_percent` 20): while known, a grind gives 24 flour and a bake 24 bread from 20 — ⚠️ **D522's *"never bigger"* set aside for techniques alone, knowingly**: a tool and mastery still make a batch quicker, never bigger — *passed over:* quicker batches (shows only as idle hands), less firewood. (10) **Two trades, two skills** — the dairy hand (dairying, 24) and the smoker (smoking, 25), hired at every seat with work after the brewer, neither stood down in a famine (milk is no meal; a smoking makes no less food) — *passed over:* techniques for them now. (11) **Neighbours neither sell nor want them** — *passed over:* a neighbour who makes cheese. (12) **Known with their building** (the batch trade's rule, W1): milk and cheese with the creamery, the smoked goods with the smokehouse, their starting limits (milk 500, the rest 1,000) set that day, never at the founding (a limit is hashed) — *passed over:* known once had (7E's and 7F's rule; milk is laid only once a creamery stands, so the two agree). **The rows** (7A's way, `data/sim.config.json` and the C# copy, held equal by `ShippedRowsTests`): goods 44–47 (milk, cheese, smoked meat, smoked fish; a new column `smoked_from`); buildings 48–49 (creamery, smokehouse: 25 logs, 12 stone, two seats, the smokehouse keeping a fire); jobs 24–25; skills 24–25; techniques 15–16 (the great library's shelves 15 → 17); two batch rows; an animal column `laid_work` (*"milking"*); keys `smokehouse_unlock_food` 20000, `hot_meal_share` 12, `tavern_pot_helpings` 20, `tavern_supper_hunger` 40, `hot_meal_nutrition` 2. **The code:** `SimWorld.Kitchen.cs` (new: the three latches, the laying gate, the smokehouse's pick, the pot); `FinishABatch` reads `YieldWithTechnique`; `Batched` records cheese as food produced and never a smoked good; `GoodWorthClearing` answers null for a tavern (or the marketer would clear the pot to a granary); two villager states appended (`FetchingForThePot`, `CarryingToThePot`); the latches mixed as tag bytes 0xCE/0xCF/0xD0 when set, the pick as 0xF7 where set; the laid-good check moved after the batch rows' (`ValidateWhatIsLaid`), so a bad batch row is refused for itself first. **The view:** the build bar's two buttons (Food), the smokehouse's *Smokes* row, the tavern's pot sentence and a third number (*hot meals*), stand-in glyphs, colours, roofs and poses; ⚠️ **a bug the probe caught:** cattle and goats now lay, and `FarmBeastOf`/`FarmWorkOf`/the stand-in disc read any layer as a hen — a hen is now a layer whose good is gathered (`laid_work` empty). The 7G pictures owed are on the probe's `ArtAwaited` (both buildings, both trades, the four goods). (13) ⭐ **The smokehouse's firing from the nearest woodpile** — found by the measure, not the tests: the batch trades' rule is *both in one store* (D522's forge question), and a granary keeps no firewood, so outside a trading post a smokehouse could never light — on copies of Joe's saves, smokehouses beside 2,600 fish read *"no store within reach of smokehouse 1 has the 20 fish and the 3 firewood"* for two years, while every test passed on a fixture that had put firewood in its granary. `StoreForTheBatch` now takes a store of a kind that can never keep firewood when a woodpile holds the firing, `FiringForTheBatch` names it, and the stint's second walk goes unpriced (said in the spec); a store that can keep firewood still holds both, so the oven and the forge are as they were — *passed over:* a granary that keeps firewood (every food store changes), a firewood shelf at the smokehouse carried by laborers (a new carry). The woodpile is asked lazily — only for a store that holds the input and can never keep firewood — after the eager first form cost the posed Phase Six village 3 m 27 s against 2 m 40 s lazy, and the suite 44 m 55 s against 31 m 18 s before it: the oven's and the forge's lookups, asked every tick, paid for a woodpile they could never use. ⭐ **And a bug the measure found in the pot: a leg for the pot, once begun, is now walked.** A keeper's walk is asked again every tick from its state's own case, and the fetching states went back through `KeepTheTavern`, which puts the cups first — so on Elderwood the keeper set out for the pot 14 and 36 ticks a year and was turned back for ale each next tick, never once carrying food back; the pot stood empty two years. `FetchingForThePot` now walks on to the larder it chose while it holds food and the pot still wants it (the grave's and the fountain's shape). **The pinned tests a new id moves** (41 at the first run, each re-pinned with a 7G comment: the modded catalogues' copies, counts and orders, the batch trades' order, the edible goods, the farmyard's defaults, the trade rows, the tech tree's flags, the starting stocks) and four more at the full suite: the build bar's sentences 45 → 47; the barn's card — a cattle barn says nothing of milk until the creamery is known, then *"nobody milks them — no creamery stands to take the milk"*, the hens' words 7F's; `NoFoundingMovesWithTheNewSkillRows` drops techniques 15–16 with the skills they name; the save table names the three latches, `Smokes` and the cached `_smokedFromGoods`. **Red-checks (D326): 18 guards, all 18 red at the last count — two zeros written down and one false start.** M6 (the tavern refused to the marketer's clearing) first scored **0**: the test's pot had fallen under an armful by its assert, so nothing was worth clearing either way — the test now adds 80 fish first, and it is red. M8 (the pick in the hash) scored **0** with the value alone taken out: the `0xF7` tag alone parts the hash — with the whole mix out, red. M4 first failed to build (an empty body, dead code) and was rewritten. ⚠️ **A script bug:** M5's anchor (`)`) was not unique, so its restore did nothing and M6–M8 ran on top of it; the run was stopped, the two files put back by hand and checked byte-identical against a snapshot, and M4–M15 re-run from a saved copy. The woodpile (M17): with `StoreForTheBatch` asking one store for both, `ASmokehouseLightsItsFireFromTheWoodpile` red, 1 of 12. The pot's leg (M18): with its walk's case never taken, `AKeeperOnThePotsRoadIsNotTurnedBackForTheCups` red, 1 of 13. **Goldens moved — four, in two tests; the grep still 479 lines:** the posed Phase Five village keeps cattle with a herdsman, so a spring teaches it the creamery — ⭐ PROVEN BY ABLATION: with the creamery's latch never set both its values pass, and the smokehouse's latch alone moves nothing there; the posed Phase Six village learns both — with both latches never set its two values pass, with either alone set they move. Neither the woodpile nor the pot's leg moved any (the final suite green on the four re-taken values). Suite before the goldens: 3,145 / 6 / 5 in 31 m 18 s (the six: the two goldens and the four pinned tests above). **Measured as built** (`ZZ_POSE=1`, both buildings raised on copies of his eight saves, two years): smoked fish **1,020–3,100 a year** in each village of 50 and more; every tavern's pot filled and eaten, but **a small feed: 48 to 138 food a year**, ten to twenty-three meals, because the cups come first and a busy tavern's are rarely full (the keepers 52–84 % of their ticks on the ale's road, 13–45 % on the pot's); cheese only at Elderwood, the one cattle village — **240, then 660**, against the 840 a year its cattle can give, ⚠️ because the milk waits in the barns: the herdsman carries a barn's buffer after the hay (D1044), a laborer once it holds half the barn's room (D1184), so 350 to 850 milk sat in the barns all year (1,410 at worst on an earlier run) while the stores held under a hundred. Not changed overnight — the herdsman's day is Joe's own (D1044, D1060, D1065); his to call, recommended: the herdsman carries the milk before the hay once the barn holds a creamery's making. Hollowmere ran 87 firewood short in its second winter with the smokehouse lit (0 before) — the pull on the woods §6 foresaw; the homes keep theirs (the oven's guard). **The four checks, on the tree committed:** suite **3,153 / 0 / 5 in 34 m 53 s** (the run before the woodpile went lazy and the pot's leg was kept: 3,152 / 0 / 5 in 44 m 55 s); view build 0 warnings, 0 errors; probe **236 ✅, 0 ⛔** — `tech tree:` 31 chips in 8 lanes, 1178 × 608 at 150 %, `farmyard:` ✅, `bar height` 110, `tile centres` ✅, `new game:` ✅, `done.`; goldens grep 479 before and after. Ten a lane: D1243 rolled to the foot of `D1200-D1299.md`.
- **D1254 · 2026-12-16 · ⭐ 7G, THE KITCHEN (D1253), MERGED INTO `main` UNDER JOE'S OVERNIGHT WORD — `67c822bd`, `--no-ff`; NOT PUSHED; HIS PLAY FOLDER NOT MOVED.** At the coordinator's word, as D1250 and D1252: merge locally when green, never push. **`main` had not moved** since the slice was cut (`629bb77e`), so nothing was merged into the slice first, and the merged tree is byte-identical to the slice's last commit (`bbc355ec`; `git diff --quiet` exits 0 over the whole tree). **The four checks:** suite skipped by D846's rule — no sim, data or test file differs from `bbc355ec` (its suite 3,153 / 0 / 5 in 34 m 53 s, D1253); view build 0 warnings, 0 errors; **probe 236 ✅, 0 ⛔**, `bar height` 110, `tile centres` ✅, `new game:` ✅, `tech tree:` ✅ (608 high at 150 %), `done.` — both on that same tree; goldens grep 479 lines. Docs checks green (6 warnings, long entries, none failing); both archive provers PROVEN. `slice/kitchen` deleted. `overnight-7G.md` says what was built, the thirteen calls, the two bugs the measure found, and what is Joe's: the milk waiting in the barns, the pot's small feed behind the cups. 7H not started. Ten a lane: D1244 rolled to the foot of `D1200-D1299.md`.
- **D1255 · 2026-12-16 · 🔨 7H, BUILDING MATERIALS, CLAIMED ON `slice/materials` (cut from `main` at `ffe61ff1`; claim `993e4f5c`), SPECCED AND BUILT — `specs/materials.md` (new); EVERY CALL DECIDED UNDER JOE'S OVERNIGHT WORD, HIS TO OVERRULE IN THE MORNING; UNMERGED AT THIS ENTRY.** Started by the coordinator after D1254, under his words as he went to bed (typed in the coordinator's session, relayed): *"im going to bed now, but i want you to power through the rest of the content packs with your best judgment. give me a clear write up when you're done and ill review in the morning and we can pick up again."* — and, this morning, *"Yes, keep going"*. **The calls, each decided under Joe's overnight word — his to overrule, the option passed over named:** (1) **six goods — planks, cut stone, clay, bricks, roof tiles, slate** (ids 48–53, materials, kept in a warehouse, a pile or the cart); **thatch is a roof, not a good** (every cabin is already thatched from the reaping's straw, free, and it is the roof that burns) — *passed over:* thatch as a good the cabin is priced in (a growth gate on farming), thatch as a house's repair (strands a village with no fields); ⚠️ a row he approved in §8 (D1033), folded by §2's bar; his to put back. (2) **Four buildings, four trades** — the sawpit (20 logs → 20 planks), the mason's yard (20 stone → 20 cut stone or 20 slate), the clay pit on the bank (20 clay a dig, no input — a *dug* row), the kiln (20 clay → 20 bricks or 20 roof tiles, 3 firewood a stint) — *passed over:* the potter digging his own clay (a trade is seated at one batch), slate dug at the quarry (one face, two goods — D449), planks at the workshop (§8 names a sawpit). (3) **The yard and the kiln choose for themselves: whichever the village holds fewer of**, never one at its limit, the card saying which and why (*"Making slate — the village holds fewer of it than of cut stone"*) — *passed over:* a pick on the card (a dropdown flipped back and forth, §1.2), firing for an open site first (a second reason). (4) **Learned by doing, on existing lanes** — the sawpit (*Woods*) at 3,000 logs felled (`sawpit_unlock_logs`; the workshop is 1,500), the mason's yard (*Fire and materials* — the node fogged since D789 call 2 opens) the first spring a quarry stands, the kiln and the clay pit at 2,000 bread baked (`kiln_unlock_bread`) — *passed over:* the yard at a count of stone quarried (his quarries cut nothing for two years at their limits — Hollowmere's none), the kiln for every village. (5) **Only the church and the manor are re-priced** — the church 20 planks, 40 cut stone, 20 slate (was 20 logs, 60 stone); the manor 30 logs, 15 cut stone, 30 bricks (was 30 logs, 45 stone; `manor_stone` retired) — *passed over:* the gifts (free, D1223), the school, infirmary and chapel (known in all his saves — a price moving under his feet), the cottage (the tier most homes are rebuilt as). (6) **What the village can build follows what it has learned to make**: a building priced in a good nobody knows waits in the bar, saying so (*"The church is built of cut stone, and nobody here makes it yet. Nobody here dresses stone yet — a mason's yard comes the first spring a quarry stands."*), one rule read off the recipe (`WhyNotYet` = `WhyNotYetLearned` then `WhyTheMaterialsAreNotMade`), so a modder's building priced in planks waits on the sawpit with no code; **and nothing the village raises by itself strands** — a home, a house's rebuild, a fire's rebuild and a chapel's church pay each material's raw stand-in (`until_made`: planks → logs, the rest → stone) until it is made (`PricedForTheVillage`) — *passed over:* the stand-in everywhere (a perverse unlock), no stand-in (a burnt church would wait for ever). (7) **⭐ The roof answers fire:** a building that can burn may be re-roofed in slate or roof tiles from its card — a repair-shaped site, 3 a tile (`reroof_per_tile`), 12 ticks (`reroof_work_ticks`), mending its wear too — and **never burns again**: no fire starts there, none leaps to it, no dry summer marks it (`WhatCouldBurn` leaves it out), drawn in its roof; forgotten when it comes down or is rebuilt, carried when it is moved — *passed over:* a roof chosen at marking (a second price on every card), the village re-roofing by itself (a cost the player did not choose). (8) **A better kiln** (technique 17, pottery's, at mastery): 24 from 20, as 7G's better oven; *mortar* folds into the yard (no good, no row) — *passed over:* techniques for the other three now. (9) **Four skills** (sawing 26, masonry 27, digging clay 28, pottery 29); hired at every seat with work after the smoker, **stood down in a famine** — *passed over:* hired in famine (no food in a plank). (10) **Neighbours neither sell nor want them** — *passed over:* a neighbour who sells slate (a fireproof roof bought, not learned). (11) **Known with their building**, their starting limits set that day (300 planks, cut stone and clay; 200 bricks, roof tiles and slate), never at the founding (a limit is hashed) — 7G's rule. **⭐ Six answers the build found, each decided the same way:** (a) **the stand-in is keyed on a standing, open maker, not a learned latch** — the yard is learned by itself the first spring a quarry stands, so keyed on *known* every house rebuild in a village with no yard would have asked cut stone from that day (found writing the pricing test; *passed over:* keyed on known, the spec's first draft); (b) **a house is never gated on its materials** — gated, the manor's *Build homes as* waited on the kiln for a price its homes never pay, and five `HouseTierTests` failed at the first full suite (*passed over:* gating the brush and pricing the choice); (c) **a chapel's *Rebuild as a church* asks only that the church is learned** (its site pays the stand-in; *passed over:* waiting on the sawpit and the yard as a marked church does); (d) **⭐ the kiln fetches its firing from the nearest woodpile** — a new batch column, `firing_from_the_woodpile`, set on the kiln's row alone — found by the measure, not the tests: the clay is carried to the nearest pile and nothing carries firewood after it, so *both in one store* (D522) was met by luck — on copies of his saves **three kilns of five fired nothing for two years beside 300 clay**, while every test passed on a fixture with both in one store (7G's smokehouse trap again); the smokehouse's answer, asked by the row rather than the store's kind — *passed over:* the woodpile for every batch (moves the forge and its goldens — whether the forge idles likewise is put to him, `materials.md §12`), a carrier who brings firewood to the clay (a new carry); (e) **⭐ a roof is offered only while a workshop that makes it stands, and a roofing with nothing brought or done gives way to the repair its building needs** — found by the measure: a roofing is a repair's shape, and `RaiseARepairIfNoneFor` raises none while one stands, so a roofing waiting on slate nobody made (the yard unstaffed in his 8-person Willowdale and 6-person Larkspur) would have let the house wear to a ruin under a card that said it was being roofed; at the season's turn it is called off in words (*"… needs mending before it can be roofed in slate — nobody had brought any, so the roofing is called off and the repair raised"*) — *passed over:* a roofing that waits on (the ruin), a second site on one building (every reader assumes one). (f) **⭐ The clay pit and the kiln are one Lore chip, *the kiln and the clay pit*** — found by the probe: two chips (the clay pit, the kiln behind it) took *Fire and materials* to seven columns and Lore to **1354 wide against the 150 % floor's 1078** (`tech tree:` ⛔); hung under the quarry instead, a second row past its 611 high (608 today) — *passed over:* two chips on a new lane (a lane is a row, D1232), moving the smokehouse (7G's). ⚠️ **A trap paid for:** the fold was made first in `TechTree.DefaultNodes()` alone — the shipped nodes are the data file's `tech_nodes` — so a probe and half a suite ran on a game that had not changed; both stopped, the data row folded, `ShippedRowsTests` green, both re-run. **The rows** (7A's way, `data/sim.config.json` and the C# copy, held equal by `ShippedRowsTests`): goods 48–53 with two new columns, `until_made` and `roof`; buildings 50–53 (sawpit 30 logs 6 stone, yard 25 logs 12 stone, clay pit 15 logs `must_touch` the water, kiln 20 logs 20 cut stone — the kiln waits on the yard); jobs and skills 26–29; technique 17 (the great library's shelves 17 → 18); four batch rows with three new columns, `or_output`, `dug` and `firing_from_the_woodpile`; keys `sawpit_unlock_logs` 3000, `kiln_unlock_bread` 2000, `reroof_per_tile` 3, `reroof_work_ticks` 12; `manor_stone` retired (a comment in the data says so). **The code:** `SimWorld.Materials.cs` (new: the latches, their moments and sentences, the two-good choice and its card line, the gate, `PricedForTheVillage` and `AMakerStands`, the roofs — `RoofsLaid`, `Reroof`, `LayTheRoof`, `ForgetTheRoofAt`, `CarryTheRoof`, `RoofLineAt`); `ChosenBatchAt` → `OtherOutputBatch`; `FinishABatch` takes nothing for a dug row; the hauling's *short of* skips a dug row; `WhatCouldBurn` leaves a roofed building out; the move, the demolition and both rebuilds forget or carry the roof; `ConstructionSite.RoofsIn` saved as an id; the hash: the three latches `0xD1`–`0xD3`, the roofs `0xD4`, a site's roof `0xD5`, each only when set; the quota stands a two-good trade down only when both goods are at their limits. **The view:** the bar's four buttons (sawpit and yard under Resources, clay pit and kiln under Works), the card's *Roof* row (*"Roof in slate (6)"*, then *"Roofed in slate — it will never burn."*) and the two-good line, a re-roofed building drawn in slate or tile (`RoofedAs`), stand-in glyphs, colours, roofs and poses; the 7H pictures owed are on the probe's `ArtAwaited` (four buildings, six goods, four trades). ⚠️ Seven kinds that burn are drawn in slate or tile today (the library, the great library, the smithy, the bakery, the tailor's shop, the trading post, the barn) — the picture says fireproof where the sim says burns; the art lane's and his (`materials.md §12`). **The pinned tests a new id moves** (re-pinned with 7H comments): the modded catalogues' copies, counts and ids (pitch 48 → 54, the boatman 26 → 30, the great library's shelves 17 → 18), the batch trades' order and rules, the bar's sentences 47 → 51 and the clay pit's `must_touch`, the trade rows (7H's six never traded), the tech tree's flags (the six known with their makers), the starting limits (held back), the save table (three latches, `RoofsLaid`, `_materialsAsked`, `RoofsIn`), the workshop's modder's good renamed *boards* at 54, the farmyard's *"a laid good nobody eats"* moved off stone (the mason takes it in now) to iron, the chapel's church (learned, then priced). **Red-checks (D326): 25 guards, all 25 red at the last count, re-run whole on the final code — two zeros written down, one false start, four mutants rewritten.** The runner's first pass scored every mutant **0**: it read `[FAIL]` lines, which `dotnet test` does not print when its output is captured — it now reads `Failed Kith.Sim.Tests.<Class>.<Test>`, and a run with no total is said, never scored. Four mutants failed to build (`IDE0051`, a private method left unused) and were rewritten (the sawpit's and the kiln's thresholds × 1,000, the gate narrowed to the sawpit, the roof laid whatever the site). **Zeros:** `roofs_in hashed` scored **0** — the test's two hashes parted on the new workplace alone; a twin world now roofs the same site in slate against tiles, and it is red; `hauling skips dug` scored **0** — nothing asked the carriers' question; the clay-pit test now asks `AStandingShopIsShortOf(Clay)`, and it is red. **The final run, every guard against the final code:** the sawpit's latch 1, the yard's spring 1, the kiln's latch 1, the two-good choice 2, the dug take 1, a dug row waiting 1, the stand-in price 1, a plank building's repair in logs 1, the fire skipping a roof 1, laying the roof 2, the founding's limits 2, the roofs hashed 1, `roofs_in` hashed 1, the roofs loaded 1, the quota's two goods 1, the roof carried on a move 1, the hauling skipping a dug row 1, a maker standing 2, a dwelling never gated 5 (`HouseTierTests`), the church rebuild asking learned 3 (`ChapelTests`), the kiln's woodpile 1, a roof offered only made 1, the roofing giving way 1, the roof forgotten on a demolition 1 — and the materials gate, whose anchor the house rule had rewritten, so the run printed *anchor count 0 — SKIPPED* for it (said, not hidden): re-aimed at the new text and run alone, 2 red (the kiln waiting on cut stone, and the chapel's large cemetery). **25 guards, 25 red.** No mutant left in the source (grepped). **Goldens moved — six, in three tests; the grep still 479 lines:** the farm golden's village clears a wood past 3,000 logs, so it learns the sawpit — ⭐ PROVEN BY ABLATION: with the sawpit's latch never set both its values pass, and the yard's and the kiln's latches alone move nothing there; the posed Phase Five and Phase Six villages have a quarry standing in spring and their ovens past 2,000 bread, so they learn the yard and the kiln — with both latches never set all four values pass, either alone set moves them, the sawpit's moves nothing; with all three never set, all seven golden tests pass. The companions were read off the run after the firsts were re-pinned (hidden behind them, D537's trap). **Measured as built** (`tools/harness/ZzMaterials.cs`; copies `cp -rp` of his nine newest save folders and a fresh village, two years — `materials.md §6.1`): posed, each chain **fills its limits in the first year and stands down** (sawpit 300, yard 500–540, clay pit 620–760, kiln 340–460 in each village of 50 and more), because only the church and the manor ask for them; three slate roofs laid in Hollowmere; **nothing gated and nothing stranded in any village, posed or not, nor in a fresh one**, and homes kept being raised; unposed, every village of his past Year 30 learns the sawpit and the yard at once and all but Ravenscar the kiln. ⚠️ Firewood held fell 200–500 in the first year with the kiln lit (none went short; lowest 374). ⚠️ **The fixture's losses, not 7H's, proven by control:** a fresh village and *thornfield-woodcutter-first* die of cold in year 1 posed or not (four founders, nobody to build homes); Larkspur (6) dies out when a sawpit, a yard or a kiln is dropped at (1, −5) by `RaiseA` — and identically when a **bakery** is dropped there (the same three gone), while the clay pit at (−11, 8) harms nobody. **The four checks, on the tree committed:** **suite 3,169 passed, 0 failed, 5 skipped in 31 min 55 s** (26.3 at D1247 — the suite has grown by 57 tests since and the measure's harness was out of it); view build 0 warnings, 0 errors; **probe 236 ✅, 0 ⛔**, `bar height` 110 everywhere, `tile centres` ✅, `new game:` ✅, `tech tree:` ✅ 33 chips in 8 lanes, 1178×608 at the floor's 80 %, `done.`; goldens grep 479 lines before and after. Docs checks: `check_habits.py` 0 failing (six long entries warned), `prove_open_archive.py` and `prove_archive.py` PROVEN. Ten a lane: D1245 rolled to the foot of `D1200-D1299.md`.
- **D1256 · 2026-12-16 · 🐛 THE CART THAT COULD NOT BE EMPTIED — JOE'S PLAY BUG, FIXED ON `slice/materials` AS ITS OWN COMMIT (CLAUDE.md: a bug Joe finds while a slice is open goes on it).** His words, relayed by the coordinator: *"playnotes, new save: tried emptying cart so i could demolish it - and it says there are 9 items in it so i cant demolish, but the cart doesn't show any items in it. and its been like this for a few years. please fix."* **Read his save first** (a `cp -rp` copy of `willowdale-copse-rain-61`, Year 6 autumn, 4 adults): the cart held **9 remedies and nothing else** — the founders' chest (D990), stocking *Emptying*. **Why, three ways at once:** (1) no store keeps remedies (a hut's shelf only), so the clearing errand had nowhere to take them and never set out (`AnywhereElseWouldTakeSomethingFrom`), and the emptying, which ended only at `Held` 0, never did; (2) the cart's refusal counted `Held`, so *"Empty it first"* could never be done; (3) the card's goods list asked `CanEverHold` before it asked what was held, so the row for the one good inside was hidden — nine *left to carry out* over a list of dashes, and the chest's own line waits for the first fever (D990), which a 4-adult village with nomads yet to come has not had. **And a fourth the first test found:** the clearing errand's armful took **every** good, the chest with the firewood — the heap D1161 found on the ground in his last Willowdale was this. **The fix — the chest is not cargo:** `StoreBuilding.Cargo`, what a store holds of the goods its kind keeps (asked when told to empty, at an armful, at a demolition — no index: it is never asked per tick); an emptying ends, the store closed, when its cargo is out (`SetStocking`, `CloseTheEmptiedStore`, the errand's planner); the armful takes cargo only; a store a save left emptying with no cargo is closed on load (his cart); the cart's refusal counts cargo; **a cart holding only the chest comes down, and the chest goes with it**, said in the log — *"The cart was pulled down, and the founders' chest went with it — 9 remedies. The herbs will be learned when fever first comes."* (true: nought is under `founders_remedies_low`, so the first fever teaches the hut); the store card lists every good held, one its kind cannot keep with no take toggle, and the cart closed or emptying says *"The founders' chest stays in it — 9 remedies, which only a herbalist's hut keeps. Pull the cart down and the chest goes with it."* — before the first fever too (what is in the cart, not a health sign; D990's gate is the pill, the count and the diet). **Decided under the word to fix it — Joe's to overrule:** the chest lost with the cart — *passed over:* the chest carried to the healer's home (every reader of the chest — her dosing, a housemate's fetch, the hut's moment — asks the cart; a new place for it is a new saved, hashed fact), and a cart that cannot come down until a hut takes the chest (his village may wait years for its first fever, which is the bug). **Tests** (`FoundersChestTests`, five new): the chest is not cargo; a played emptying with a pile standing closes with the chest still in the cart, and an emptying told with only the chest closes at once; the refusal counts 7 firewood not 17, and with the firewood out the cart comes down and says so; a save left emptying is closed on load; the card's sentence, and none while the cart is open. **Red-checked (D326): 9 guards, 8 red, 1 zero:** cargo counting only what it keeps 4, told-to-empty on cargo 1, the last armful on cargo 1, the armful taking cargo only 1, the refusal on cargo 1, the chest narrated 1, closed on load 1, no line while open 1 — **the errand's planner asking cargo scores 0**, kept and written down: `AnywhereElseWouldTakeSomethingFrom` already refuses a store holding only what nowhere keeps, so the planner's own test is belt-and-braces. **Verified on his save's copy** (a throwaway `ZzCart` harness, copied in for one build and deleted): loaded, the cart is **Closed** (was Emptying), held 9, cargo 0; its card says the chest stays; **Remove on it is allowed and the cart is gone.** ⚠️ The view's row for a good a store cannot keep is not on the probe — seen by reading, said, not hidden. **Four checks with 7H, on the tree merged with `main`: recorded in the merge's entry.** Ten a lane: D1246 rolled to the foot of `D1200-D1299.md`.

### Art — the A entries, newest at the head

- **A506 · 2026-12-16 · ✅ 7F'S PICTURES BUILT ON `art` — EVERY PICK A505'S RECOMMENDATION, UNDER JOE'S OVERNIGHT WORD, HIS TO OVERRULE IN THE MORNING.** Built as `farmyard-art.md §2–§4` says: **the beasts** (`VillageMap.Farmyard.cs`, new: `FarmBeastOf` by the row's columns, never its id; the pig, the spotted pig and the goat as `BeastLook`, with four optional parts new to it — `CurlTail`, `Spot`, `Horns`, `Beard`, null for the sheep and the boar; the hen its own painter; `GrownShare` and `Young` for this year's heads; `DrawTheHerds` draws them, the stand-in's discs kept for the plain draw); **the herdsman** (`FigureKey.Farm` → a basket in the crook's place holding grain or salt, the linen apron at the slaughter; `FarmWorkOf` — a laying kind tended in spring and summer, a kind slaughtered in autumn culled in autumn and winter, an adult only — played in the sower's phrase); **the yard** (`YardState.Herd`: the sty, the coop or the hay rack at the strip's far end from the stock; salt barrels or egg baskets in the fleeces' place); **carried** and **piled** as A505; **six icons** off `ArtAwaited`, each `.import` mipmapped. ⭐ **A bug found on the Beasts tab** (`Main.PostWindow.cs`): it asked for a kind's picture by its plural (*"pigs"*) while the files and the probe use its name (*"pig"*) — cattle and sheep are spelled alike in both, so nothing showed it until 7F's kinds; asked by name now, and `post:` checks every tile wears its own kind's picture. ⭐ **Seen** windowed on a copy of his Elderwood (`--screen 1`): pigs, piglets, hens and chicks, goats in three coats on his pasture; the herdsman with the grain basket among the hens and in apron and salt at the barn; the three carried; the stockpile; his cattle unchanged. **The window caught what the probe could not:** the sty and the coop came out a quarter of their size and tucked behind the hay rick — **a barn's yard strip runs its long way across the barn** (`YardShort` is the full run), so a piece placed down the strip's "long" lands beside the rick; moved to the strip's far end, enlarged half again, and seen again. And the first hen-feeding shot stood the hand under the canopy: the hook now picks an open tile. **Probe** `farmyard:` ✅ (new, `VillageMap.FarmyardProbe.cs`, on the people's line after `wild game:`): 978 of 3,000 pigs spotted, the apron 287 light px, the closest carried pair chicken and wildfowl 18% apart, the ham's rind 26 px. ⚠️ **Its first run was ⛔ on clean code:** the apron 4 px and the rind 0 — **the painter shades every colour** (linen comes out near 177,160,147), so an exact colour is never found; it counts light pixels against the same figure without the thing now, and the rind's arc was drawn thicker to read (8 px, then 26). **Red-checks** (D326), **31 mutants in four batches on a scratch copy of the view code** (refreshed from the worktree each batch, the hook taken out — the worktree itself never mutated, nothing to restore), **30 guards, every one seen red**: B1 24 mutants, 23 red — the goat drawn as none, the pig's curl gone, one pig in nine spotted, the goat's horns gone, two plumages, the summer young grown, the hens fed in autumn, a cattle cull the slaughter, the piglet full-size, a child's farm work, the phrase the herdsman's own, the apron gone, eggs on the shoulder, the rind gone, eggs piled in crates, the coop's chicken uncounted, the sty's wattle gone, the coop's ladder gone, the hay rack gone, barrels with an empty buffer, the Beasts tab by plural (`post:` ❌), the goat barn's yard plain, a hay rack in the cattle's yard; B2 3, the winter's stock drawn young with a kind kept whole drawn young, the sheep horned, the basket's reach the toss; B3 1, the basket dropped (three pictures one); B4 3, the hens not fed in summer, the pigs not slaughtered in winter, chicken carried in wildfowl's shape (1% apart). ⚠️ **One zero on the way, written down:** in B1 the winter-stock mutant scored zero — B1's summer mutant in the same function made the summer share 1, so a stock head drawn as summer's young still came out grown; alone in B2 it went red. B3's mutant also reddened the reach-and-toss guard (one picture held either way) — counted once. **The draw calls score zero by design** (no probe draws a frame, D340): the window is their proof. **Checks:** the suite skipped — no sim, data or test file differs from `c9b5f4dc` (its suite 3,139 / 0 / 5, D1249) or from `main`'s tip `3262c33a`; the view build 0 warnings, 0 errors; the probe 236 ✅, 0 ⛔ (235 and the new line), bar height 110, tile centres ✅, new game ✅, `done.`; the goldens grep 479 lines before and after, no test file touched; the import's 210 line-ending-only `.import` rewrites checked out and its 203 stray `.uid`s deleted by list. View files outside the art table, at the overnight word, listed for his review in `farmyard-art.md §4`. A496 rolled.
- **A505 · 2026-12-16 · ✍️ 7F'S PICTURES — PIGS, HENS AND GOATS ON THE PASTURE, THE STY AND THE COOP IN THE BARN'S YARD, THE HERDSMAN FEEDING THE HENS AND AT THE SLAUGHTER, PORK, CHICKEN AND EGGS CARRIED AND PILED, SIX ICONS — MOCKED ON A COPY OF HIS ELDERWOOD AND PICKED UNDER JOE'S OVERNIGHT WORD (relayed by the coordinator: *"power through the rest of the content packs with your best judgment"*), HIS TO OVERRULE IN THE MORNING (`specs/farmyard-art.md`, new).** `main` merged into `art` first (`b9cce3a7`: 7F's systems, D1248–D1250; one conflict, HANDOFF's 7F and 7E items side by side, both kept). **What was there** (`farmyard.md §8`'s stand-ins, read off the code at `3262c33a`): a pig, a hen or a goat a coloured disc at the cows' and sheep's spots; the barn's own picture and yard whatever it kept; the crook's tending and the cull's pose for the herdsman; pork and chicken carried and piled as meat's joint, eggs the grey oval and sacks; six icons owed, the Beasts tab showing the barn. **What the sim gives to draw:** no beasts — a head count on the barn, scattered as the cows and sheep are, and the row's columns (`Grazes: wood`, `Lays`, `GrazesSteep`, `SlaughteredInAutumn`); no ages, but a herd slaughtered in autumn keeps `WinterStock` heads, the cull takes the last, so **every head above the stock is this year's** — the young are drawn by that. **Mocked** windowed (`--screen 1`) on `elderwood-wold-brook-99` autosave-1 (Winter Y51) by a temporary uncommitted hook: his first barn kept as each kind in turn, two hands posed, the season mocked through `GrownShare` and `FarmWorkOf` only, the buffer filled; carriers, a stockpile and his cattle as a control; none of his barns is by steep ground, so the goats stood on his ordinary pasture. **The picks, every one the recommendation** — **pigs** pink, round and low with the snout's disc and a curled tail, one in three dark-spotted (passed over: one colour; spotted pigs a breed); **hens** a painter of their own, russet, white or speckled grey with comb and wattle, pecking (passed over: one colour); **goats** lean and long-legged, horned and bearded, the tail up, tan, white or dark; **the beasts where the sim scatters them**, pigs on open grass too (passed over: pigs only on the wooded tiles that feed them — the view deciding where the sim's beasts are, and under the canopy unseen; put to the systems lane as a seam); **this year's young by the winter stock** — piglets a small pig and chicks a ball of yellow down in spring, growing in summer, grown by autumn (passed over: a fixed share young; no young); **feeding the hens** a basket of grain and the sower's toss (passed over: stooping to gather eggs); **the slaughter** a linen apron and a basket of salt, the same toss — the salting, not the blow (passed over: a knife or axe over a beast, §1's no combat); **the sty and the coop in the barn's yard**, the barn's own picture kept — a muddy pen with a lean-to, trough and wattle hurdles; a thatched coop on legs with its ladder and a run of grain; the goats a hay rack; salt barrels and egg baskets while the buffer holds pork or eggs (passed over: coop and sty as buildings of their own, which the sim has not; the barn redrawn per kind); **carried** pork a ham with rind and hock, chicken a brace of dressed birds from the shoulder, eggs a straw-lined basket in front; **piled** the same (passed over: meat's joint); six woodcut icons (the chicken's wing first read as a hole, the pig's curl was lost — both redrawn). Sheet `D:/Projects/brushes/farmyard/7f_farmyard_looks.jpg`. A495 rolled.
- **A504 · 2026-12-16 · ⭐ 7E'S PICTURES MERGED INTO `main` UNDER JOE'S OVERNIGHT WORD (relayed by the coordinator: *"power through the rest of the content packs with your best judgment"*; its instructions: merge locally once built, seen and green, do not push) — `38cf83d3`, a two-parent merge of `art` (A420's way: the main checkout holds `slice/farmyard`, never switched); NOT PUSHED.** Systems first was checked: `slice/farmyard` (7F) holds one claim commit (`d9c1c03d`) with its work uncommitted in the main checkout — being built, not waiting to merge; no other branch unmerged. `main` at `e3e9c83e` was an ancestor of `art`, so the merged tree is `art`'s at `8fe972ee` exactly, and A503's checks stand for it: the suite skipped (no sim, data or test file differs from `4ca51b7d`, its suite 3,112 / 0 / 5), the view build 0 warnings, the probe 235 ✅ / 0 ⛔ with bar height 110 and `done.`, the goldens 479 lines unmoved; `check_habits.py` 0 failing, both archives proven. `art` then fast-forwarded to it (`git merge main`). ⚠️ **A trial `git merge-tree` of `slice/farmyard` with `art` meets one conflict, in HANDOFF:** 7F's claim line sits directly above the 7E item, whose art note A503 rewrote — keep both. 7F's work in hand also touches `PersonPainter.cs`, `GoodsPalette.cs`, `VillageMap.Piles.cs`, `VillageMap.cs` and `Main.UiIconsProbe.cs`, which this merge touches too. His play folder not moved. This record is on `art` only. A494 rolled.
- **A503 · 2026-12-16 · ✅ 7E'S PICTURES BUILT ON `art` — EVERY PICK A502'S RECOMMENDATION, UNDER JOE'S OVERNIGHT WORD, HIS TO OVERRULE IN THE MORNING.** Built as `wild-art.md §2–§4` says: **the animals** (`VillageMap.Wild.cs`: `BeastOn(WildGroundAt(tile))` in `DrawTheWoods`, the woods' tiles at their old rate and the open grounds' at one in 18 off their own scramble; the boar as `BeastLook` with three new optional parts, crest, snout and tusk, null for the sheep; the fowl pair and the rabbits' hop drawn there; the watercolour-off discs untouched); **the trapper** (`FigureKey.Snare` → `Tool.Snare` in `PersonPainter`, its beats `SnareSet` and `SnarePull` and a stoop; `VillageMap.People.cs`: `TrappingWork` and `TrapsAt` — an adult hunter on the way or at the run of a hunt whose game is `trapped`; `VillageMap.Rhythm.cs`: the snaring phrase, no second part); **carried** and **piled** as A502; **six icons** off `ArtAwaited`, each `.import` mipmapped. ⭐ **Seen** windowed on a copy of his Ashbourne (`--screen 1`, one screen found — the main monitor): the boar in a clearing by the deer hunter, mallard pairs on the river summer and winter, rabbits on ploughed field, grass and snow, the trappers bent at the run and one walking out with the coil, the six carried, stockpiles and the granary's yard with baskets, joints and braces. ⚠️ Most deer stand under the painted canopy, as since A298. **Probe** `wild game:` ✅ (new, `VillageMap.WildProbe.cs`, on the people's line after `animals:`): one open tile in 18.3 measured, a rabbit sitting 82% of its hop. ⚠️ **The carried check took three tries, and the record keeps them:** comparing whole pixels let venison drawn as meat's joint in its own colour pass; comparing the alpha failed on clean code (a basket held in front lies inside the body's outline, so nuts, roots and produce were one); it compares each good's own pixels against the same figure empty-handed now, as a measured overlap — two are one shape under 5% (clean, the closest are nuts and produce, 9% apart) — and tells the boar from meat's joint by its rind (over 20 dark pixels more than meat's: 29 drawn). **Red-checks** (D326), **20 mutants in five batches, 20 red:** B1 and B2 ran while the alpha check already failed clean, so of their 18 only the 16 off that line count — B1 the edge's boar a deer, the open rate one in 4, a rabbit sitting 30%, a boar on long legs, the snare kept coming home, the snare tool the bow (2 faults: set and pulled one picture, the bow carried out), a second part in the snaring phrase, nuts piled in a sack, the joints all meat's red, venison's icon gone (`ui icons:`); B2 the boar's crest gone, a child setting snares, the snare's set and pull one picture, rabbits piled as joints, rabbits off the shoulder, nuts' icon put back on the owed list (`ui icons:`); then, against the mended check, B3 venison carried as meat's joint (0% apart) and the boar's rind taken off (13 px), B4 roots carried in the nuts' shape (2%), B5 nuts carried as produce (0%). ⚠️ **Two zeros on the way, written down:** the first own-pixels check matched exactly and roots-as-nuts passed on its soft edges; and its rind wanted over 4 pixels when the ink alone gives 13 — both mended before B3–B5 were run again. ⚠️ The mutant script met the worktree's CRLF and halted part-way twice; every file was proven by its md5 before a count (HANDOFF's digest). **The draw calls score zero by design** (no probe draws a frame, D340): the window is their proof. **Checks:** the suite skipped — no sim, data or test file differs from `4ca51b7d` (its suite 3,112 / 0 / 5); the view build 0 warnings, 0 errors; the probe 235 ✅, 0 ⛔ (234 and the new line), bar height 110, tile centres ✅, new game ✅, `done.`; the goldens grep 479 lines before and after, no test file touched; the import's line-ending churn left unstaged and its stray `.uid`s deleted. View files outside the art table, at the overnight word, are listed for his review in `wild-art.md §3`. A493 rolled.
- **A502 · 2026-12-16 · ✍️ 7E'S PICTURES — THE GAME BY KIND ON THE MAP, THE HUNTER TRAPPING, THE SIX WILD GOODS CARRIED AND PILED, THEIR ICONS — MOCKED ON A COPY OF HIS ASHBOURNE AND PICKED UNDER JOE'S OVERNIGHT WORD (relayed by the coordinator: *"power through the rest of the content packs with your best judgment"*), HIS TO OVERRULE IN THE MORNING (`specs/wild-art.md`, new).** `main` merged into `art` first (`18d413be`: 7E's systems, D1245–D1247). **What was there** (`wild-split.md §8`'s stand-ins, read off the code): deer only, one a forest tile in 24 (A298), nothing on the river or the fields; the bow and its loose for every hunt, trapping too; venison and boar carried and piled as meat's joint, the other four the grey oval and sacks; six icons owed. **What the sim gives to draw:** no animals — the ground a tile is (`WildGroundAt`), the game a hunt there takes (`GameAt`) and whether that game is `trapped`; so the animals stay a picture of a number, each tile's the one its ground's hunt would take. **Mocked** windowed (`--screen 1`; ⚠️ one screen found, the main monitor — A452) on `ashbourne-larch-heath-28` autosave-1 (Spring Y73) by a temporary uncommitted hook: trapping learned, three hunters posed trapping and one after deer, six carriers, the six offered to every store; summer, autumn and winter, play zoom and close. **The picks, every one the recommendation** — **the animals by the sim's own ground** (deer deep, boar at the edge, fowl on the water by a riverbank tile, rabbits on the fields; felling a wood's heart turns its deer to boar), the open grounds one tile in 18 (passed over: every kind everywhere; near a lodge only; the woods' own one in 24); **rabbits shown before trapping is known** (passed over: only once known); **fowl a mallard pair on the water** (passed over: one bird; on the bank); **the boar low and dark with a crest, a snout and a tusk** on the sheep's frame (passed over: a dark sheep); **the rabbit darker (`#86705e`) and larger than life** — the icon's grey-fawn vanished on ploughed earth in the window, and was drawn again and seen again; **the trapper lays the bow by** — a coil of cord on the way, bent over peg and noose at the run, two beats, no arrow (passed over: kneeling; the bow kept); **carried:** venison a leg with its hoof, boar a joint with rind, rabbits and fowl a brace from the shoulder, nuts and roots in baskets (passed over: the four meats as meat's joint); **piled** the same, joints each in its own colour; six woodcut icons (the venison first read as a frying pan at 20 px and the rabbit too thin — both redrawn; passed over: a plain joint, the whole boar). Sheet `D:/Projects/brushes/wild/7e_wild_looks.jpg`. A492 rolled.
- **A501 · 2026-12-16 · ⭐ 7D'S PICTURES MERGED INTO `main` UNDER JOE'S OVERNIGHT WORD (relayed by the coordinator: *"power through the rest of the content packs with your best judgment"*; its instructions: merge locally once built, seen and green, do not push) — `c3444885`, a two-parent merge of `art` (A420's way: the main checkout holds `slice/wild-split` with 7E's work in hand, never switched); NOT PUSHED.** Systems first was checked: `slice/wild-split` holds one claim commit (`84bb8cfc`) with its work uncommitted in the main checkout — being built, not waiting to merge; no other branch unmerged. `main` at `4d7777e6` was an ancestor of `art`, so the merged tree is `art`'s at `9e9b4201` exactly, and A500's checks stand for it: the suite skipped (no sim, data or test file differs from `81a6a8b9`, its suite 3,093 / 0 / 5), the view build 0 warnings, the probe 234 ✅ / 0 ⛔ with bar height 110 and `done.`, the goldens 479 lines unmoved; `check_habits.py` 0 failing, both archives proven. `art` then fast-forwarded to it (`git merge main`). ⚠️ 7E's work in hand touches `PersonPainter.cs`, `GoodsPalette.cs`, `VillageMap.Piles.cs`, `VillageMap.Yards.cs`, `Main.UiIconsProbe.cs` and `HANDOFF.md` too: its merge of `main` will meet this one there. His play folder not moved. This record is on `art` only. A491 rolled.
- **A500 · 2026-12-16 · ✅ 7D'S PICTURES BUILT ON `art` — EVERY PICK A499'S RECOMMENDATION, UNDER JOE'S OVERNIGHT WORD, HIS TO OVERRULE IN THE MORNING.** Built as `garden-art.md §2–§4` says: **rye's four paintings** (`textures/crops/rye/`, 1024², in the painted-crops list; off `CropPaintingsAwaited`); **the beds** (`VillageMap.Garden.cs`: `GardenBed`, `GardenRow`, `GardenColours`, drawn into the roof cache with the yard, never a frame; the stand-in and its three colours deleted from `VillageMap.Yards.cs`); **the gardener** (`FigureKey.Garden` → the fork in `PersonPainter`; `VillageMap.People.cs`: `InTheGardensWork`, and `GardenWorkOf` playing the farmer's Sowing in spring and Reaping otherwise; the good dropped at the bed); **carried** (`CarriedVegetables`) and **piled** in baskets; rye's colour `#b4a06a` in `GoodsPalette` and the painter; **six icons** off `ArtAwaited`. ⭐ **Seen** windowed on a copy of his Ashbourne (`--screen 1`; ⚠️ Godot found one screen, so it opened on the main monitor — A452's trap): the garden in four seasons at three zooms, the gardeners with forks, rye's four stages beside wheat. **The window caught what the probe could not:** the carrots' orange and the beans barely read at play zoom and were drawn stronger, then seen again; and rye's parched look shows only in a year really dry (`DryYearNow`, the sim's clock, not the season shown) — straw where it is dry, green where a well waters it. **And a trap of the rig:** rye first drew the flat fill in the window because the scratch copy had never imported its paintings — `ResourceLoader.Exists` said no and the fill stood in without a word. **The import's default is not mipmapped**: the six icons and four paintings first went ⛔ on `ui icons:` and `painted crops:` until `mipmaps/generate=true` was set in each `.import` and imported again (A473's trap). **Probe** `kitchen garden and rye:` ✅ (new, `VillageMap.GardenProbe.cs`). **Red-checks** (D326), 15 mutants in two batches, **14 red**: a growing cabbage in its crop colour, a bare bed's wattle gone, a bed of 0.86, turnips the cabbage's colour, a child's fork, the seasons' work swapped, the five piled in sacks (5 faults, one mutant), the carrots' shoulder gone, two seedlings a drill, the lift held at the bed, no fork (2 faults: the smith's hammer and the elder's stick), beans carried as onions in onions' colour, rye off the shoulder, rye's young painting misnamed (`painted crops:`); **the one green was a mis-aimed mutant**, beans in onions' shape but their own colour — a picture that really differs, re-aimed and red. **The draw call and the season's look score zero by design** (no probe draws a frame, D340): the window is their proof. **Checks:** the suite skipped — no sim, data or test file differs from `81a6a8b9` (its suite 3,093 / 0 / 5); the view build 0 warnings, 0 errors; the probe 234 ✅, 0 ⛔ (233 and the new line), bar height 110, tile centres ✅, new game ✅, `done.`; the goldens grep 479 lines, no test file touched; the import's line-ending churn left unstaged and its 199 stray `.uid`s deleted. View files outside the art table, at the overnight word, listed for his review: `GoodsPalette.cs`, `PersonPainter.cs`, `VillageMap.People.cs`, `VillageMap.Piles.cs`, `VillageMap.Yards.cs`, `VillageMap.Watercolour.cs`, `VillageMap.Roofs.cs`, `VillageMap.DryYearProbe.cs`, `Main.UiIconsProbe.cs`; new `VillageMap.Garden.cs`, `VillageMap.GardenProbe.cs`. A490 rolled.
- **A499 · 2026-12-16 · ✍️ 7D'S PICTURES — RYE IN THE FIELD, THE KITCHEN GARDEN'S BEDS, THE GARDENER, THE VEGETABLES CARRIED AND PILED, THEIR ICONS — MOCKED ON A COPY OF HIS ASHBOURNE AND PICKED UNDER JOE'S OVERNIGHT WORD (relayed by the coordinator: *"power through the rest of the content packs with your best judgment"*), HIS TO OVERRULE IN THE MORNING (`specs/garden-art.md`, new); from his *"Start 7C's pictures and 7D, fields and kitchen garden, together."* (typed in the coordinator's session) — the go-ahead to start, not a look.** `main` merged into `art` first (`4d7777e6`, a fast-forward: 7D's systems, D1240–D1244). **What was there** (`fields-garden.md §8`'s stand-ins, read off the code): rye's field the flat fill at every stage, parched too (owed on the dry-year probe); a bed a dug square with three furrows and dots of the vegetable's colour, the same sown, growing and ready; the gardener the plain walking figure of their trade, hugging the lift between beds; the five carried as the default grey oval and piled as sacks; six icons owed. **Mocked** windowed (`--screen 1`) on `ashbourne-larch-heath-28` autosave-1 (Spring Y73) by a temporary uncommitted hook — the gardens woken (30 homes), the five vegetables in turn, stages and seasons set by hand, six adults posed at their beds, his first farm sown in rye, the dry year set by hand. **The picks, every one the recommendation** — rye painted with wheat's own brush and the dry year's (seed 1242): young a thin grey-green, growing a glaucous blue-green, **ripe a warm buff** (passed over: a cold grey, which read dead beside wheat's gold), **parched the least broken of the three crops** (it withers a quarter where wheat loses half); **the beds wattle-edged, 0.72 of a tile, three drills** — bare, sown in seedlings, growing in each vegetable's own leaf, ready with its crop showing (cabbage's pale heart, onion bulbs with tops fallen, carrots' orange shoulders, turnips white with a purple crown, beans' pods on canes), in vector in the yard's style (passed over: the plain dug square; a painted atlas — a bed is a few pixels at play zoom); **the gardener holds the farmer's fork whatever their trade** (an elder's stick laid by, a child none), sowing with the basket and toss in spring, the fork's lift in autumn, the lift set down at the bed (passed over: the plain walking figure; hugging the basket); **the five carried and piled in baskets**, each its own shape and colour; **an all-garden yard keeps its washing line, privy and woodpile over the beds**, as the stand-in did (passed over: dropping the privy or moving it to a corner — ⚠️ a privy on a bed's corner looks crowded, his call); six woodcut icons in the goods' Photoshop script (rye's heads first read as cattails and were lightened and ticked; the cabbage's cross redrawn as arcs; the turnip's crown rebuilt). Sheet `D:/Projects/brushes/garden/garden_looks.jpg`. A489 rolled.
- **A498 · 2026-12-16 · ⭐ 7C'S PICTURES MERGED INTO `main` UNDER JOE'S OVERNIGHT WORD (relayed by the coordinator: *"power through the rest of the content packs with your best judgment"*; its instructions: merge locally once built, seen and green, do not push) — `029f6365`, a two-parent merge of `art` (A420's way: the main checkout holds `slice/fields-garden` with 7D's work in hand, never switched); NOT PUSHED.** Systems first was checked: `slice/fields-garden` was still being built (its session working, its files uncommitted), not waiting to merge; no other branch unmerged. The merged tree is `art`'s at `3ce62d46` exactly, so A497's checks stand for it: the suite skipped (no sim, data or test file differs from `939abef8`, its suite 3,067 / 0 / 5), the view build 0 warnings, the probe 232 ✅ with bar height 110 and `done.`, the goldens 479 lines unmoved; `check_habits.py` 0 failing, both archives proven. `art` then fast-forwarded to it (`git merge main`). ⚠️ 7D's slice touches `PersonPainter.cs` and `Main.UiIconsProbe.cs` too: its merge of `main` will meet this one there. His play folder not moved. A488 rolled.
- **A497 · 2026-12-16 · ✅ 7C'S PICTURES BUILT ON `art` — EVERY CALL AS RECOMMENDED, PICKED UNDER JOE'S OVERNIGHT WORD (relayed by the coordinator: *"power through the rest of the content packs with your best judgment"*), HIS TO OVERRULE IN THE MORNING; he had answered A496's sheet *"All as recommended"* in this session before the night's word came.** Built as `orchard-art.md §2–§4` says: **the fruit trees** (`VillageMap.Orchard.cs`, the painted atlas `textures/trees/fruit_trees.png`, 9 looks × apple, pear, cherry, two trees each, mipmapped) one a planted tile, young, growing or bearing by age against *bears after*, blossom, leaf, fruit, turned and bare, crossfaded — **drawn over the painted ground's tint** (passed over: under it, muted as crops are); **the orchard its own small shingled shed** in olive-grey `#87805e` with a ladder, crates and fruit while held (passed over: today's farmhouse); **the apiary no roof** — a bench, three coiled skeps, a crock of honey a level, worn grey with a skep holed and grass through, ruined with the bench in two and the skeps over; **the bees in the air** at the two closest zoom steps, nine an apiary on loops of their own, only open, tended and standing (passed over: still bees in the picture) — Joe's own idea, mid-mock; **the beekeeper veiled, a smoker at work** (passed over: the veil with empty hands); fruit carried and piled in baskets, honey in crocks, the drinks kept as ale's cask; the bees' reach kept; twelve icons (with the two owed) and two build cards, the nine names off `ArtAwaited`. ⭐ **Seen** windowed on a copy of his Ashbourne (`--screen 1`; ⚠️ Godot found one screen, so it opened on the main monitor — A452's trap) with every season, the three fruits, the three stages and a 50-frame film of the bees at 1×: **the window caught what the probe could not** — bees still flew over a ruined apiary; fixed (`BeesFlyAbout`: open and not a ruin) and seen again. ⭐ **The bug** (call 9) fixed at its root as its own commit `d4f11d13`: the fields' cache skips an orchard, whose ground is never a field stage — **512 `vertex_count == 0` errors in a short window run with the fix taken out, 0 with it** (2,601 in his own log). **Probe** `orchard and its bees:` ✅ (new, `VillageMap.OrchardProbe.cs`). **Red-checks** (D326): 14 mutants, **14 red** — spring's blossom, the young third, the fade into winter, the pear row, the two zooms, the bees' reach, the worn hole, a crock a level, fruit only while held, the shed's shingle, the veil, pears in baskets, no bees about a ruin, the apiary's own form; **the tree index and the two draw calls score zero by design** (no probe draws a frame, D340) — the window is their proof. **Checks:** the suite skipped — no sim, data or test file differs from `939abef8` (its suite 3,067 / 0 / 5); the view build 0 warnings; the probe 232 ✅, 0 ⛔, bar height 110, `done.`; the goldens grep 479 lines, no test file touched. View files outside the art table, at the overnight word, listed for his review: `VillageMap.cs`, `VillageMap.Roofs.cs`, `VillageMap.Yards.cs`, `VillageMap.Infirmary.cs`, `VillageMap.Piles.cs`, `PersonPainter.cs`, `Main.UiIconsProbe.cs`; new `VillageMap.Orchard.cs`, `VillageMap.Apiary.cs`, `VillageMap.OrchardProbe.cs`. A487 rolled.

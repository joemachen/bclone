# Spec: The town hall — the monument the village raises to the people who started it

> Status: **✅ SLICE 1 IS BUILT AND GREEN, 2026-08-29** — the trigger, the gift, the tribute, the
> building, and the view that reaches it. **880 passing, 0 failing, 1 skipped of 881.**
> ✅ **PLAYED AND SIGNED OFF BY JOE (2026-08-29): the moment fired at Year 58, the hall was placed
> and built, and the founders' panel reads right — *"looks good!"* — with a 111-year run standing
> in for the 200-year check.**
> ⏸️ **Slices 2–4 (founders tab, collections, knowledge, charts) are not started.** *(Read so until D1121.)*
> 📏📝 **W13 — slices 2–4 measured and specced (D1121, §12 below), on `slice/w13-hall-tabs`; ✅ his four calls as
> recommended (D1122, *"All as recommended"*); 🔨 building.** *(Read "⏸️ four calls Joe's; nothing built" until D1122.)*
> ✅ **W13 — SLICES 2–4 BUILT (D1123, §12.11): the Records window — Founders · Collections · Knowledge · Charts — on
> `slice/w13-hall-tabs`; suite 2,862 / 0 / 5 in 20m39s, goldens 466, none moved; ✅ merged into `main` and pushed at his word (D1125, *"merge and push"*, `b8e72877`).** *(Read "⏸️ his play and his word to merge" until D1125.)* *(Read "🔨 building" until D1123.)*
> 🎨 **The Records window redesigned by the art lane (A450, `records-window-art.md`; Joe's six calls, *"All as recommended"*): 900 wide, the founders as cards, the shelves as a grid, a standing for each technique and a masters table, headline figures over the charts — on `art`; ⏸️ the merge at his word.** ⭐ **Merged into `main` at his word (A451, `5ebf88ee`).** *(Read "⏸️ the merge" until A451.)* The sim's readers are unchanged; §12.2–§12.6's layout is read from that sheet now.
> ✅ **§12.12 — who was old, kept from now on (his call, D1126): built on `slice/old-and-saplings` (D1127); ⏸️ his play and the merge at his word.** *(Read "specced, not built" until D1127.)* ✅ **§12.12 merged into `main` at his word (D1128) and pushed (D1129).** *(Read "⏸️ his play and the merge at his word" until D1220, Phase 6's gate.)* ✅ **The window's design approved at Phase 6's close — *"all are approved"* (D1225).** *(Read "⏸️ The window's design stays his — *"i dont love the design, but we can visit that later"* (D1125) — to call on his Phase 6 walk (D1214)." until D1225.)*
> Owner: Joe + Claude Code · Pillar: `DESIGN.md §2.1` (people, not a spreadsheet) and **§1's
> generational time as the core loop**. Format per `METHODOLOGY.md §2`.
>
> **⚠️ Check this status line against the suite, not against itself** — five specs in this repo
> claimed "not started" for systems that had shipped (D159).
>
> **⭐ WHAT SLICE 1 ACTUALLY DOES, so nobody re-reads the plan as the state:** the last founder
> dies → a stopping moment naming all four → a Civic button appears with a ★ → the player places
> it → the crew raise it (materials free, work owed) → it stands, is drawn, and clicking it lists
> the founders. **There are no tabs.** `SimWorld.TownHall`, `Villager.Founder`,
> `CivicSystem`, `BuildingKind.TownHall = 11`, `BuildingRow.Civic` / `.Singleton`.
>
> Neighbours: `tech-tree.md §7f` (what it is), **`tech-tree.md §8` (the knowledge screen — one tab
> of this building, and Phase 4's unbuilt slice 3)**, `buildings-plan.md` (the catalogue row),
> `building-placement.md §D38` (**singleton** — this is *the* example of a build-once building),
> `DESIGN.md §5`'s nomads entry (**what this building triggers**), `specs/morale.md §3.1` (the
> distribution view lives here).

---

## 1. Goal

**A building whose entire output is information about yourself** — and the first one the village
raises for a reason that is not production.

It arrives **as a tribute to the founders, on the death of the last of them** (D252, Joe), and what
it becomes afterwards is the village's administrative self-awareness: the collections, the charts,
the knowledge roster — and, since D563, the thing that *widens* the nomads (they knock on their own clock from Year
8–12; once the hall stands they come a little more often and a family larger — `specs/nomads.md §4.1`; D251's *"the hall
triggers nomads"* is amended, not retired).

> **⛔ IT IS NOT A KNOWLEDGE BUILDING WITH EXTRAS** (D251). Knowledge is roughly a fifth of it.
> A session that builds "the knowledge screen, in a building" has built the wrong thing.

---

## 2. Which pillars, and which non-negotiables

- **§1 generational time as the core loop.** This is the only building in the game triggered by a
  *generation ending*. **A funeral is the only generational moment this game has**, and D252 spends
  it here rather than inventing a threshold.
- **§1 legibility / no unlock the player cannot account for.** The player watched all four founders
  die, one line each in the village log. **Nothing about the arrival is a surprise they could not
  have seen coming** — they have been reading the obituaries for forty years.
- **§1 people, not a spreadsheet.** ⚠️ **This is the non-negotiable most at risk here**, because
  charts and itemised collections are *literally* a spreadsheet. **The tribute framing is the
  defence**: the first thing the building says is four names, and every tab under it is a record of
  what people did. *A collections entry is memory, not machinery* (`tech-tree.md §7f.1`).
- **§1 meditative pace.** The gift **stops** the game (`Moment.Stops`), like the library's — the
  player must place it, and at 4× an unpaused panel slides past unread (D232).

---

## 3. The trigger

> **THE LAST FOUNDER DIES, AND SOMEBODY IS STILL ALIVE.**

- **A founder** is one of the villagers the world is founded with — the four who arrive with the
  cart. **Explicitly marked at founding**, `init`-only, never written again. ⛔ *Not derived from
  `BirthYear`*: D195's rule is that derived state is state you cannot pose, and a tribute that
  cannot name who it is for is a stats screen with a plaque on it.
- **The moment fires on the tick the last living founder stops being alive**, checked after
  `MortalitySystem` has run.
- **⛔ The guard: at least one villager is still alive.** The last founder dying in an empty valley
  is *the village ending*, not the village outgrowing anybody — and D143 says an unattended valley
  is supposed to die out. **A monument raised for a village that no longer exists is a message to a
  corpse.**
- **It fires exactly once, ever.** A flag on the world, hashed sparsely.

### 3.1 When this actually happens, and the cost that was accepted

> **✅ MEASURED 2026-08-29, from a run rather than from the arithmetic:**
> **the shipped config is owed its hall in YEAR 58, with 35 souls alive.** The suite's fixture
> village reaches it in **year 30 with 14 alive** — and *that difference is why exactly two goldens
> moved for slice 1 and the shipped pair did not*: at the fifty-year mark the fixture's founders
> are gone and the shipped config's are not. Guarded by
> `TownHallTests.TheShippedVillageIsGivenItsHallLateAndIntoAVillageThatGrew`, **as properties
> rather than as the number** — one seed is not a trend (D200), so the floor is year 25.
> ⚠️ **Since D1101 that floor is on the mean of eight seeds** (12345 and 1–7): when nomads began to
> walk in, one season's difference in a band's arrival took seed 12345 from year 51 to year 24 —
> its founders dead of fever or gone in grief — while the eight-seed mean stood at **37.4 with the
> walk-in off and on**. One seed's year was inside the floor's drift already (seed 6, 24, walk-in off).

`founder_age` is 20 and `lifespan_years_base` is 67 ± 12, so **the ordinary case is year 35–59** —
comfortably after the library (≈ year 15 via literacy) and well into the mid-game gap D161 names.
The measurement lands at the top of that range.

⚠️ **An unlucky founding fires it early.** Four founders lost to one hard winter in year 6 is a
valid trigger. **That was accepted deliberately** (D252): the building is *for the founders*, so it
arriving when they are gone is correct whether the village is thriving or reeling. The forgiving
alternative — *founders outnumbered by the native-born* — protected the pacing at the cost of the
meaning, and crosses in silence on an arbitrary tick besides.

### 3.2 What it is NOT gated on

- **⛔ Not literacy** (D251, Joe). *"A granary is necessary and cheap"* and will usually come first
  anyway. **Expected, not enforced** — the honest way round.
  - **⭐⭐ AND BUILDING IT PROVED THAT RULING RIGHT BY ACCIDENT (2026-08-29).** A guard written to
    assert *"the hall arrives after the library"* went red with `literacy in year 0`: **the
    unattended shipped village never learns to write at all, in fifty-eight years.** A granary is
    player-placed, nobody places one in an unattended run, so `FirstGranaryTick` stays zero and
    literacy never starts counting. **Had literacy been a prerequisite, that village could never
    have been given a hall.** *Found by measurement, not by argument.*
- **⛔ Not a population threshold, a building count, or any resource.** The village does not buy it.

---

## 4. The gift

**Identical in shape to the library's** (D232), and deliberately so — one gift mechanism, not two.

| | Library | Town hall |
|---|---|---|
| What earns it | Fifteen years of a granary's count becoming writing | The last founder dies |
| What is given | The **materials**; the crew still raise it | The same |
| Who chooses the spot | **The player** (Joe, from play) | The same |
| Stops the game | Yes — a gift must be acted on | Yes |
| How many | **Exactly one**; every further library costs | **Exactly one, ever** — it is a singleton (D38) |

- **Materials free, work still owed.** *"A building that appeared finished would be the only one in
  the game nobody built."*
- **Singleton.** ⛔ The button refuses a second one, and says why. This is the first singleton in
  the game, so **the refusal is a new sentence, not an existing one.**
- ⚠️ **If the player demolishes it**, the gift is not re-offered. *The founders only die once.* The
  building can be **moved** (D229) like any other, which is the answer to "I put it in the wrong
  place" without re-opening the gift.

### 4.1 The tribute — what the moment actually says

**This is the half that is not mechanism, and it is why the building is free.** The moment names
**every founder**: their name, their trade, and how long they lived here. Dead villagers stay in
`world.Villagers`, so the names are recoverable at the moment they are needed.

> *"Wendell was the last of the four who came here with a cart and no roof. He is buried beside
> Mabel, Corin and Ysolde. The village they founded has raised a hall in their name — put it
> wherever you like, and it will cost you nothing."*

⛔ **No characters, nobody hands it over** — the half of SimCity's version worth keeping (D232).

---

## 5. What is inside it — the tabs

**Four, and slice 1 builds none of them.** Named here so the scope of each later slice is settled
in advance rather than argued at the time.

| Tab | Content | Source | Slice |
|---|---|---|---|
| **Founders** | The four, permanently. Names, trades, years lived here, cause of death. **The first entry in the collections and the reason the building exists.** | `world.Villagers`, founder-marked | 2 |
| **Collections** | Every crop, tree, fish, animal, technique, building and **first master** the village has ever met — *"in a collectors' sort of way"* (Joe). **Includes what it has since lost** — *we knew this once*. | Catalogues + what has been seen | 2 |
| **Knowledge** | `tech-tree.md §8`'s roster — which techniques the village has, who holds each, who is the best knower, what is written and where, what is at risk. **This is Phase 4's slice 3.** | `KnowledgeSystem`, `SimWorld.KnowledgeAtRiskNote` | 3 |
| **Charts** | Population, food produced, food consumed, with 1/5/10/20-year lookbacks (`DESIGN.md §4`). ⭐ **D250 made this mean something**: 26% of able-adult ticks are rest, so *how much of my village's time is spare* is a readable line. | A new sampled history | 4 |

**⛔ The collections grant nothing** (`tech-tree.md §7f.1`). The day an entry confers a bonus this
becomes the ratchet §11 exists to prevent. Written down in three places on purpose.

---

## 6. Slices

> Each is mergeable on its own, and **each ends with something the player can see** — the rule
> seven features in this repo have broken (*a sim feature is not done until something in the view
> calls it*).

1. **✅ DONE 2026-08-29 — the trigger, the gift, and the building.** A founder marker; a `CivicSystem` that watches
   for the last founder's death; the moment with the tribute in it; `BuildingKind.TownHall` as a
   catalogue row; the singleton refusal; a build button that appears only when the gift is owed or
   the hall stands; a colour on the map; an inspector row. **No tabs.** Standing in the village, it
   says what it is and who it is for. ✅ **A card since D396** (`the-cards.md §2`), and since D397
   it carries **View records** — on the card and on the control bar beside Settings while the hall
   stands — which is slice 2's front door, saying *"not written up yet"* until slice 2 opens it.
2. **Founders + collections.** The first two tabs, and the screen itself.
3. **Knowledge** — Phase 4's slice 3, which now has its front door.
4. **Charts** — needs a sampled history, which does not exist and is the only slice here that adds
   *new* state rather than surfacing existing state. ⚠️ **A per-year history is hashed state**, so
   this one moves goldens.

⏸️ **Explicitly NOT in any of these, named so it is not smuggled in:** nomads (D251 makes the town
hall what triggers them; the arrivals themselves are their own feature and need communal housing),
building decay, a keeper trade, and any effect the building has on the economy. **It produces no
food, no goods and no labour.**

---

## 7. Data model

- `BuildingKind.TownHall = 11` — **appended, never renumbered**, the rule `Goods`, `JobKind` and
  the buildings catalogue all carry.
- A catalogue row: a name, a recipe, work ticks. ⛔ **It has a real price** even though the first
  one is free — a modder or a re-founded village should be able to pay for one, and a row with no
  cost would read as *free and instant* to `Mark` (D108).
- `SimWorld.ATownHallIsOwed` — the gift, hashed sparsely (false mixes nothing), mirroring
  `AFreeLibraryIsOwed` exactly.
- `SimWorld.SaidTheFoundersAreGone` — fires-once, hashed sparsely.
- `Villager.Founder` — `init`-only bool. **⛔ NOT hashed, and that is a deliberate exception worth
  reading twice.** The standing rule is *state the sim reads and the hash cannot see is two runs
  that read identical and are not*. **It does not bite here**, because `Founder` is not evolving
  state: it is set at founding for the same four villagers in every run of a config and is never
  written again. ⭐ **Its only consequence — `SaidTheFoundersAreGone` — IS hashed**, so two runs
  that somehow disagreed about who founded the village would diverge on a hashed latch anyway.
  ⚠️ **Hashing it would mix a byte into every village that has ever existed and move every golden
  for a feature no golden reaches**, which is the mistake the library's hash block records making.

---

## 8. Edge cases & failure modes

| Case | What happens | Why |
|---|---|---|
| Last founder dies, **nobody left alive** | **Nothing.** No moment, no gift. | §3's guard. The village has ended. |
| Last founder dies, only **children** left | The moment fires. | They are the village. It is theirs. |
| All four die in **year 3** | The moment fires. | §3.1 — accepted deliberately. |
| Player never places it | The gift stays owed for ever, the button keeps its ★. | The library does the same. |
| Player demolishes it | Not re-offered; it can be re-built at full price. | The founders only die once. |
| Player tries a **second** one | Refused, with a sentence. | Singleton (D38). |
| A **modded** config with no town-hall row | The gift is never owed and nothing breaks. | Asked of the row, not of the kind — D108's rule. |
| A village founded with **`founding_buildings: true`** | Unchanged — the founders are the four people, not the buildings. | The marker is on the villager. |

**⚠️ The failure mode this spec is most worried about** is the one `DESIGN.md §1` names: **the
building becomes a spreadsheet with a plaque.** The mitigation is ordering — the Founders tab is
built *before* the collections and the charts, so the first thing anybody sees inside is four
people.

---

## 9. How it is tested

- **The trigger fires on the right tick.** A village stepped until the last founder dies; the
  moment exists that tick and not the tick before.
- **⛔ The empty-valley guard, red-checked.** A village where the founders are the last four alive:
  killing them raises **no** moment. *This is the one that will be green for the wrong reason if
  the fixture happens to keep a child alive* — pose it so it cannot.
- **It fires once.** Step a century past it; exactly one moment, one log line.
- **The gift is spent by the first town hall marked**, and the second costs full price.
- **A second town hall is refused** while one stands.
- **The tribute names every founder**, and it still does when they died in different years.
- **Determinism:** same seed, same state hash. **A village that never reaches the trigger is
  byte-identical to before** — the sparse-hash rule (`StateHash`), and the reason five goldens
  should not move for this slice.
- ⚠️ **The red check that matters most:** break the founder marker (mark nobody) and the trigger
  guard must go red. A trigger that fires on an empty predicate is D157's green-and-blind.

---

## 10. Definition of Done (slice 1)

1. ✅ This spec and `tech-tree.md §7f` current and reconciled with what was built.
2. ✅ The row is **data** — a modder can change what a town hall costs (`DESIGN.md §3`), and
   `ModdedBuildingTests` now defines a *"moot hall"* in real JSON with `civic` and `singleton` set,
   at an id listed **sixth of twelve in a descending list** so position cannot pass for id (D218).
3. ◐ **Unit tests passing (880/881, one long-standing skip); determinism green — and TWO GOLDENS
   MOVED, which the original wording of this item forbade.** ⛔ *That wording was wrong, and it is
   corrected here rather than quietly met.* **A village whose founders have all died IS a different
   village**: it is owed a hall, and `Mark` reads that. The honest claim, and the one that was
   checked:
   - **A village that never reaches the trigger is byte-identical.** ⭐ **Measured, not assumed** —
     taking the two new bools back out of `StateHash` returns *both* moved goldens to their old
     values exactly, which is what says the fingerprint's shape moved and the village did not
     (D211's method).
   - **The two that moved are both fixture 50-year arms** (`StockLimitTests.FixtureFiftyYearHash`,
     `SkillTests`' `false` arm). **The shipped pair, the map golden, both farm goldens and all
     three per-site arms held** — because the shipped village's founders are alive at year 50.
     *The goldens that do NOT move are the result, not the leftovers* (D223).
   - Enumerated by **literal** (`grep -rn "[0-9]\{15,\}"`), and each value taken from its **own
     separate run** so no arm got another arm's number.
4. ✅ **Something in the view calls it**, in the same commit: a Civic build button that appears only
   once the founders are gone and carries a ★ while the gift is unspent; a colour and a slightly
   larger footprint on the map; an inspector panel listing the founders by name; and the stopping
   moment. ⛔ *Seven features in this repo have shipped unreachable.*
   - ⚠️ **`SomethingStandsAt` needed the fifth line its own comment asked for in advance** —
     *"a new kind of building is a new line here or it can be built on top of."* Guarded.
   - ⭐ **And the width probe was extended to pose the bar with every category the village will
     ever unlock**, because it was still only ever measuring a young village — D242's blind spot,
     left half-open in the tool built to close it. **Measured: the Civic group costs 83px on a row
     that already wrapped, and the bar's height is unchanged at 189.**
5. ✅ `DESIGN.md` §6 and §7 updated.
6. ✅ **SIGNED OFF AT 111 YEARS BY JOE, 2026-08-29** — *"I just did a 111 year run which is good
   enough. not much will change at year 200 as long as i keep adding granaries and
   foragers/farmers."* ⚠️ **Recorded as his call rather than ticked as 200**, which is what D203
   and D248 did for the QA walks. **The reasoning is his and it is sound**: past the town hall the
   village is in its steady state, and the two hundredth year differs from the hundredth by
   arithmetic rather than by anything new happening.

> **✅✅ AND THE VIEW HAS BEEN LOOKED AT — Joe played it (2026-08-29): the moment fired at Year 58,
> he placed the hall, it was built, and the founders' panel names all four with their years and
> winters.** *"looks good!"* ⭐ **That closes the one thing this spec could not verify** (D160: the
> view has no automated verification of any kind), and it is the second slice in a row whose
> player-facing half was checked by the only test that can check it.

---

## 11. Open, and Joe's to answer

- **What does a town hall cost** once it is not free? A guess is in slice 1 so the row is complete;
  `TECH-EXAMPLE.md` prices it at *80 Stone, 50 Planks, 20 Iron*, which is three goods the village
  cannot make yet. **The shipped number is a placeholder and is marked as one.**
- **Does the hall employ anybody?** Slice 1 says no. A clerk/keeper is the kind of trade that
  arrives with record decay, not before it (the library's keeper is deferred on the same grounds).

---

## 12. W13 — the tabs, specced (D1121, 2026-12-10; `systems-complete.md` W13)

> Slices 2–4 as one W piece, the last of Phase 6's W1–W13 (*"last, by D776: it lists everything"*). **⏸️ Four calls
> Joe's (§12.9); nothing built until he answers.** The order inside the window is §8's defence against the spreadsheet:
> **the founders first**, then what the village has met, then what it knows, then the charts.

### 12.1 Measured first — what exists, and his villages

**In the code (2026-12-10, `main` at `0bf7aa04`):**
- The hall's card names the founders (name, age, winters) and offers **View records**, which today only writes a
  sentence to the log (`Main.Cards.cs`, `OpenTheRecords`). The windows column already has a *Records* word, shown
  while the hall stands. Nothing else of slices 2–4 exists.
- **No "who knows what" anywhere in the view.** Lore (D976–D980) is the map of *what may be unlocked and what it takes*
  — building and crop unlocks (`TechNodeRow`), not the knowledge system's techniques. `TechniquesCarriedBy`,
  `IsOnlyCarrierOf` and `KnowledgeAtRiskNote` have no caller in the view; the at-risk warning reaches the player only
  as a log line.
- **No sampled history of any kind** — no census, no time series. The food ledger keeps this year and last
  (`FoodProducedThisYear`, hashed: it decides births) and lifetime totals (`FoodEverProduced`, `FoodEverEaten`,
  `FoodEverBroughtIn` — *statistics, not state*: saved, not hashed). The village log is not saved.
- **The dead are kept** (`world.Villagers`): birth and arrival ticks, death or leaving tick, cause, age, winters,
  grave, every skill's years. **So a population history can be worked out from the people themselves** — back to the
  founding, for any save, with nothing new kept. Food's history cannot: it has to be sampled from now on.
- **Missing, for the collections:** when each building kind was first raised (a demolished one leaves nothing), who
  was a trade's first master and when (no mastery tick is kept), when a crop or beast was first met.

**On his saves** (`tools/harness/ZzHallRecords.cs`, a copy of all 239 folders; 169 villages open on this build, the
rest older formats): **three villages have a hall — Ashbourne (raised Year 58), Hollowmere *honey-harrow* (Year 49)
and Hollowmere *rook-hare* (Year 53)**; three more lost every founder in Year 1–2 with one survivor, the hall owed and
unplaced (§3.1's unlucky founding, as accepted). Every founder in the three died of old age, at 60–78. At their newest
saves:

| | Ashbourne y72 | Hollowmere y91 | Hollowmere y69 (rook-hare) |
|---|---|---|---|
| Alive / ever lived here / dead / left | 90 / 125 / 26 / 9 | 77 / 93 / 16 / 0 | 56 / 67 / 11 / 0 |
| Techniques: of 12, known / written / lost | 1 / 8 / 0 *(one save at y69: 8 written, **1 lost**)* | 0 / 4 / 0 | 0 / 4 / 0 |
| Masters alive / ever; trades ever mastered | 25 / 40; 16 of 21 | 11 / 20; 9 of 21 | 7 / 15; 7 of 21 |
| Kinds of building standing (+ stores) | 25 + 14 | 20 + 10 | 19 + 11 |
| Food ever brought in / eaten | 477,384 / 451,548 | 359,468 / 335,955 | 261,497 / 241,476 |

**What it says for the design:** the knowledge roster is **twelve rows** today — one screen, no paging. The
collections run to **~25 building kinds, ~20 trades' masters, a dozen techniques, two crops, two herds, four gifts**:
a window of shelves, not a database. A lost technique is rare but real (Ashbourne lost one between saves), so *we
knew this once* will be seen. A hall arrives at Year 49–58 in his play, **so a chart that began at the hall would be
empty for the years that matter** — the records are kept from the founding (§12.6).

### 12.2 The window

One **Records** window, opened by **View records** on the hall's card and by *Records* in the windows column — only
while the hall stands (it gates the screen, never the tree: `tech-tree.md §7f`). Four tabs along its head, in this
order: **Founders · Collections · Knowledge · Charts**. Built as the post's ledger is (toggle buttons in a group, a
page each, `WhollyOnScreen` at its measured width, D1083; its place remembered by title, D815). Fits 1280 × 800 at
the 80 % floor (D978); the probe measures it. ⛔ Nothing in it is clicked to make anything happen — it is read.

### 12.3 Founders (slice 2)

The four, permanently, one block each: **name; the trade they gave most years to** (the skill with the most years,
*"forty-one years a farmer"* — the trade at death is not kept and need not be); **years lived here; age; how they
died and the year** (*"died of old age in Year 46, at 67"*); **where they lie** (the grave, if the cemetery holds
them). Then one line for the village they left: *"Since them: 121 born or come here; 90 alive."* — the people, not a
figure. The card's founders list stays as it is.

### 12.4 Collections (slice 2) — memory, never machinery

Five shelves, each entry with **the year it was first met** and, where the village knows it, **who**:

| Shelf | An entry | First met |
|---|---|---|
| **Buildings** | every kind of building ever raised | the year the first one stood |
| **Fields and beasts** | every crop sown, herd kept, fish caught, game hunted | the first sowing, herd, catch or kill |
| **Techniques** | every technique ever worked out — **one since lost stays, marked *"we knew this once — it went with Mabel"*** | the year it was worked out, and by whom |
| **Masters** | the first master of each trade | *"Hattie Green, the first master forager, Year 31"* |
| **Gifts** | the library, the hall, the fountain, the Shining Rock (and the second tier's later gifts) | the year given, and the finder for the Rock |

⛔ **An entry grants nothing** (§5, `tech-tree.md §7f.1`, `skills-catalog.md §5.4`) — written a fourth time here.
What the village has *not* met yet is call 2 (§12.9).

### 12.5 Knowledge (slice 3 — Phase 4's slice 3)

`tech-tree.md §8`'s roster, one row per technique: **name and trade · state** (*worked out*, *written down*, *lost*)
· **who carries it** (names and ages) · **the best of them** (most years in the trade) · **written?** (which library,
or *"cannot be written down"* for a tacit one) · **at risk** — the warning when one living soul carries an unwritten
technique, or only the old do: *"Mabel, 68, is the only one who knows crop rotation, and it is not written down."*
The at-risk line keeps narrating in the log from day one, hall or no hall (§8's exception, unchanged). How a
technique nobody has worked out yet shows is call 2.

### 12.6 Charts (slice 4)

Two charts, each with **1 · 5 · 10 · 20 years · the whole run** above it (D161's list, Joe's lookbacks):
- **People** — the living, as adults, children and the old, with a mark for each year's births and deaths. **Worked
  out from the villagers** (arrival, birth, death and leaving ticks), so it reaches back to the founding on every save,
  his old ones included, and keeps nothing new. Worked out when the tab opens and when the village changes — never
  per frame (CLAUDE.md's rule).
- **Food** — brought in, eaten, and in the stores. **Sampled**: every 10 days the sim appends what came in and what
  was eaten since the last sample (from the lifetime counters) and what the stores hold. Kept from the founding in a
  new game; **on a save made before this build, from the day it is loaded** — the chart says so: *"Not kept before
  Year 72."*

### 12.7 Data model — nothing the village plays by changes

Every new field is **a statistic, not state** — the shape of `FoodEverProduced` and `LogsEverFelled`: nothing in the
sim reads it, so **it is saved and not hashed, and no golden moves** (*this replaces `systems-complete.md`'s "charts
add a sampled history that is hashed — every golden moves once": measured, the history needs no hash*). Each is named
in `SaveLoadTests.Fields`; each is read with `HasValue`, so **the save format stays 13 and his saves keep loading**.
- `FirstRaisedAtTick` per building kind — set where a building is raised; on loading an older save, filled from what
  stands (its `RaisedAtTick`), and a kind seen only that way reads *"before the records were kept"* if nothing better.
- `FirstMasters` — per skill, the villager and the tick, set where `Mastered` is first set; on an older save, filled
  from the masters alive and dead, with no year.
- `FirstMetAtTick` for crops, herds, fish and game — set at the first sowing, herd, catch or kill; filled likewise.
- `TechniqueFirstKnownAtTick` and its finder — set in `KnowledgeSystem` where a technique is worked out (a lost one is
  `Unknown` with a `LastKnowerIds` entry, which exists already).
- `FoodSamples` — three integers every 10 days (in, eaten, held): about 36 a year, ~7,000 over a 200-year run.
- The hall's gate moves into the sim (`systems-complete.md §4.2`): `WhyNotYet` refuses a town hall until the founders
  are gone, so the sim no longer depends on the view's build bar (`Main.EarnedYet`). No unattended run ever marks
  one early, so no golden moves.
- **Housekeeping, the player reads it:** Settings' *"Not here yet"* list (`Main.BuildGoodsRoadmap`) still says ale,
  medicine and health are missing — all shipped. Made true.

### 12.8 Tests, and done

- **Founders:** the tab's words for a posed village (four founders, two buried, one cause each) — the writer takes
  the world, so the probe and a test can pose it (the region window's shape).
- **Collections:** a building raised sets its kind's first year once and never again; a demolished kind stays on the
  shelf; a lost technique stays, marked; the first master is the first, not the best; an older save fills in.
- **Knowledge:** carriers, best knower, written-where and the at-risk sentence for a posed village; a tacit technique
  says it cannot be written.
- **Charts:** the people series from a posed history (births, deaths, a band arriving, one leaving) matches a
  hand-count; a food sample every 10 days; the samples sum to the lifetime counters' rise.
- **Nothing the village plays by moves:** the goldens grep before and after — none changes; a guard that the new
  fields are absent from the hash (removing them changes no hash).
- **Save:** `EveryFieldIsSavedOrNamed`, `EverySavedFieldComesBackAsItWas`; one of his saves loads and fills in.
- **The window:** a `records:` probe line — the four tabs posed full on a big village, fitted at 1280 × 800.
- **Red-check every new guard, and count the reds** (D326).
- **Done:** the four checks green; labelled saves for his play (his three hall villages); his play; the merge at his
  word.

### 12.9 ✅ His calls — all as recommended (D1122, *"All as recommended"*)

1. **One Records window with four tabs** (Founders · Collections · Knowledge · Charts), opened from the hall's card
   and the windows column. ⭐ *Recommended.* (Or four windows of their own.)
2. **What the village hasn't met yet.** ⭐ *Recommended: shown as faded blanks* — a building never raised as a grey
   *"?"* on its shelf, a technique not worked out as its name, faded, with what it takes (*"needs a master farmer"*) —
   the collector's pull Joe asked for (*"in a collectors' sort of way"*), and Lore's *not yet seen* look. (Or only
   what has been met, with a count of how many there are.)
3. **The charts: People and Food**, as §12.6, with the lookbacks. ⭐ *Recommended*, more charts (firewood, spare
   hands — D250) later if he wants them.
4. **Kept from the founding** — the records start at the founding, before any hall, so the hall opens on the whole
   story; on his older saves the food chart starts at the load. ⭐ *Recommended.* (Or kept only once the hall stands.)

**Built in three pieces on the slice** — Founders and Collections, then Knowledge, then Charts — each committed with
its guards; one play of all three at the end.

### 12.10 The art lane's list (D774)

Asked of the art lane, not drawn here: **the Records window's four tab marks** (founders, collections, knowledge,
charts); **the shelves' look** — an entry as a small plate with its icon (buildings and goods have painted icons
already; techniques, masters and gifts need marks), and **the blank "?" plate** if call 2 is taken; **the charts'
ink** — lines and fills in the map's own inks on the window's paper; **a lost technique's mark**. Until they come,
stand-ins in the window's own idiom (D1108).

> 🎨 **Answered in A450 (`records-window-art.md`):** no tab marks (the tabs are words in the heading face); the shelves as
> plates in a grid of seven with painted icons, one plain silhouette for what is not met (no *?* plate for buildings);
> techniques and masters moved to the Knowledge tab as tables, each standing a drawn mark *and* a word; the charts in the
> window's inks with headline figures, round tops and the unkept years hatched. Still drawn in code, in `UiLook`'s inks.

### 12.11 ✅ Built (D1123) — what it is, and where it differs from §12.2–§12.8

**The sim** (`SimWorld.Records.cs`, `SimWorld.RecordsRead.cs`; `HallRecordsTests`, 11 guards; 12 mutants, 12 reds):
- **The records' memory** — first raised a kind, a trade's first master, a technique's first knowing and its finder, a
  food's first coming, a beast's first keeping, and a food sample every `records_sample_days` (10, in `data/`) — saved
  under one `records` key, **never hashed**, format still 13, **no golden moved** (466 before and after). ⭐ The guard
  that matters most: a village sampling every day and one every ten play to the same hash.
- ⭐ **Noted once a day, not hooked into every door.** A building arrives five ways (finished, free, a store, a bridge, a
  house), mastery is set in three places and a technique in two; one look a day at what stands, who has mastered and
  what is known catches all of them with no sixth door to forget. Food has one door (`RecordFoodProduced`), so it is
  noted there, to the tick. A day's look is ~200 buildings and ~2,000 skills — not a derived index rebuilt per tick.
- **An older save** is filled in from what it holds — buildings at the ticks they stood, masters, techniques (the lost
  ones too), foods and herds *"before the records"* — and the food chart begins at the load. ⭐ **What stands proves what
  stood:** a home of any tier proves a Home (the cottage is learned later, and a house is rebuilt up its tiers), and a
  stone bridge proves a wooden one — both were false blanks in a window on his Ashbourne. ⭐ **And proves its year
  (D1142):** a cabin noted *later* than the first cottage or manor, or a wooden bridge later than a stone one, stood
  *"before the records"* — his Hollowmere read *"House, Year 83"*, its one cabin still standing, with manors from 74. The
  proof (`ProveWhatStoodFirst`) runs on **every load**, so a save already holding the wrong year is put right, and the
  day's look never overwrites a *"before the records"* with a standing building's own tick. A cottage later than a manor
  is **left**: a cabin can be rebuilt straight into a manor. It never fires in a village whose records began at its
  founding.
- **The people chart is worked out from the villagers** (`PeopleHistory`, `PeopleByYear`) and kept nowhere.
  ⚠️ **It shows the living and the children, not "the old"** (§12.6 asked for all three): the old are by vigour, not
  age (`AgeingSystem`), and a villager's vigour in a past year is kept nowhere — so the chart cannot say who was old in
  Year 30 without keeping a fourth thing. Joe's to overrule.
- **The town hall's gate is in `WhyNotYet` now** — *"The town hall is raised for the founders, once the last of them is
  gone — 3 of them still live."* — so `Mark` refuses it as the bar does. ⚠️ A test that poses a hall in a young valley
  sets `SaidTheFoundersAreGone` first (`GiftsTests.Raise`, `TileFindersAgreeTests`).

**The view** (`Main.RecordsWindow.cs`; the probe's `records:`):
- One window, four tabs, the post's ledger's shape; each page scrolls inside 440, so the window stands ≤ 560 (551 at its
  fullest) and 784 wide. Written when it opens and once a game day while open — never a frame at a time.
- **Founders** — a block each: name; *"41 years a woodcutter · 61 years here"*; *"died of old age in Year 62, at 78 · lies
  in the cemetery"*; then *"Since them: …"*.
- **Collections** — five shelves headed *"Buildings — 31 of 35"* (his Ashbourne); a met entry its name, year and who; a blank a grey *?*; a
  technique not worked out its name faded, *"needs a master farmer"*; a lost one *"we knew this once — it went with …"*,
  its name faint (the stand-in for the art lane's mark). The shelves leave out a pile, a fence and the roads (marks on
  the ground, not buildings raised); the gifts — library, hall, fountain, Rock — are on their own shelf. **Fields and
  beasts** is every food the village can bring in (gathered, sown, caught, hunted, baked) and every beast a barn keeps.
- **Knowledge** — a block a technique rather than §8's six columns (six do not fit 760 with the carriers' names):
  *"Crop rotation — farming · worked out"*, then *"Known by Mabel (68), Tom (40) · the best, Mabel · written: the
  library"*, and the warning in the warning ink; a lost one *"We knew this once — it went with Silar Wright."* *"Only the old know …"* reads the living's life stage, which is kept.
- **Charts** — *Looking back:* 1 year · 5 · 10 · 20 · the whole run (10 at first). People: the living and the children,
  each year's comings above the floor and goings below. Food: in the stores; brought in and eaten every 10 days; and on
  an older village *"Food was not kept before Year 73 — this village is older than its records."* The food charts are
  labelled with their own samples' span (*"Fall, Year 69 to Winter, Year 69"*), never the lookback's.
- **The hall's card**: its third number is *"Year N · records from"* (*"none yet"* until now).
  ⛔ **Its *View records* is never hidden by a refresh** (D1124, Joe: *"clicking 'view records' doesnt do anything"*):
  the card's reset forgets the writer's offer and `SettleTheCardsButton` shows it only on a change — a button hidden and
  shown between the press and the release loses the click (D947). The post's *Open the post's window* is the same button.
- **Housekeeping:** Settings' *"Not here yet"* fold is gone — ale, medicine, health and cloth had shipped (W3, W6, W10)
  and coal was ruled out of the valley (D1031): every row was untrue. `specs/art-inventory.md`'s row for its chips is
  the art lane's to strike.
- Built as one piece rather than three (§12.9): the readers and the window came together, and each tab's guards with it.

### 12.12 ⭐ Who was old — kept from now on (D1126) — Joe's call

**His words** (2026-12-10, typed in the coordinator's session, answering §12.11's one difference): *"yes record who was old"*.
Said back in this session and his yes: *"Yes, build both"*.

**Who is old:** the game's own answer, never a second one — a villager whose `LifeStage` is `Elder`, which `AgeingSystem` sets
from **frailty** (vigour at or below `FrailThreshold`), not from age: the card's *Elder*. It is decided each year and kept on
the living only, so a past year's old cannot be worked out — it has to be noted as it happens.

**Kept:** `OldSamples` — `(Tick, Old)`, the count of the living old, **taken with the food sample** (the same tick, every
`records_sample_days`), so the two charts' points fall on the same days. Saved under the `records` key as `old_since`,
`old_count` and `old` (packed); **a statistic, never hashed** — §12.7's rule: nothing in the sim reads it, the save format
stays 13 and no golden moves. `HowOftenTheRecordsAreKeptChangesNothingAboutTheVillage` already plays a village sampling every
day beside one sampling every ten, so it covers these samples too.

**Older saves:** `OldKeptSinceTick` is the tick the count began — the founding in a new game; **the load** in a save made before
this build, whether it has W13's records (no `old_since` in them) or none. So on his W13 saves the food chart runs from the
founding and the old line from today: the two need their own *since*.

**The chart:** `PeopleSample` gains `Old` — the sample on that tick, **today's living old** for the last point, and **−1**
where nothing was kept. The People chart draws a third line, **old**, only over the points it has; its sentence reads
*"52 living, 14 of them children, 6 old."*; and under it, as the food chart's: *"Who was old was not kept before Year 72 —
this village is older than that record."* while `OldKeptSinceTick` is after the founding.

**Tests (red-checked, D326):** in `HallRecordsTests` — the old counted at each sample (an elder posed), the chart's `Old` equal
to the sample on its tick and to the living old today; a W13 save (records with no `old`) and a save from before the records
both begin the count at the load, with −1 before it; the round trip keeps the samples and the *since*; `SaveLoadTests.Fields`
names the two new fields. The probe's `records:` line poses the old and asks for three lines.

**✅ As built (D1127):** `OldSample`, `SimWorld.OldSamples` and `OldKeptSinceTick` (`SimWorld.Records.cs`), taken beside
`TakeTheFoodSample`; `PeopleSample.Old`; `TheOldAreCountedWithEveryFoodSample` and `ASaveWithoutTheOldCountBeginsItAtTheLoad`,
and `HowOftenTheRecordsAreKeptChangesNothingAboutTheVillage` now also asks that the old rode with every food sample. **The view**
(`Main.RecordsWindow.cs`): the third line *old* in the stamp's grey-blue (a stand-in ink, §12.10), a NaN where nobody counted —
`RecordsChart` draws a line in its counted runs only, so a gap, never a zero that never was; the sentence *"… of them children, 6
old."* and, on an older village, *"Who was old was not kept before Year N — this village is older than that record."* under
it. **No golden moved; format 13.** **Red-checks:** seven sim mutants, 11 reds (never counted 2, no sample 3, a W13 save's count
from the founding 1, an older save's 1, an uncounted day read as zero 1, the samples not saved 1, today read from the samples 2),
the field names unnamed (1), and the probe with the old drawn as zero before its count (1; a first view mutant did not compile and
is not counted).

# Spec: A golden that reaches the Phase 6 systems (Phase 6's exit gate, item 2)

**Decision:** D1218 (this document — the audit, the pose and the golden). Neighbours: D751 (Joe accepted the Phase 6 gate
as written; item 2 is *"a determinism golden that reaches the Phase 6 systems — the school, morale's departures, diet and
health, the water need, drought — posed where the unattended harness never reaches them (D642's audit, again)"*), D1214
(the plan to finish Phase 6; this is its step 2), `phase-5-golden.md` (D642–D649, the same question for Phase 5, and the
model followed here), D157 (a green golden can mean *not covered*).
**Status:** ✅ **AUDIT DONE, GOLDEN BUILT AND PINNED (D1218) on `slice/phase-6-golden`; merged into `main` and pushed at Joe's *"Merge and push"* (D1219).** *(Read "⏸️ the merge is Joe's" until D1220, Phase 6's gate.)* ⏸️ **Sheep and wool, the fountain and the Shining Rock stay outside every golden — Joe's *"Yes, merge as is"* (D1221): a Phase 7 open item in HANDOFF.** No pinned
golden reaches the school. Drought, blight, fire and the carter are reached only by Phase 5's golden, which asserts none of
them, and its dry years wither nothing. Departures, the diet, health and fever, and the water need are reached and each
asserted by a golden of its own, but never together with a farm, a school or a dry year. Nothing reaches the one place two
Phase 6 systems meet: a school's graduate reading the year and telling a dry year the winter before. Sheep and wool and the
two gifts are reached by no golden; they are not on item 2's list (§7). `PhaseSixGoldenTests` is built (§6): Phase 5's pose
plus a school, a herbalist's hut, an infirmary and a second field out of every well's reach, 35 years on seed 12345, both
hashes pinned, and a coverage test of 17 guards in the same run, red-checked. Owner: Joe + Claude Code.

---

## 1. Which goldens pin a village over years

A golden is a pinned state hash. As in `phase-5-golden.md §1`, the pinned values that are not village runs stay out:
`MapGenerationTests` (terrain), `NewGameScreenTests` (seed text), `StateHashTests` (the FNV basis), `AngleTests` and
`FixedTests` (the tables). Thirteen hashes in ten test files pin a village; since D642 the Phase 6 slices have added seven
short posed goldens, each for its own system:

| Run | Test | Village | Years |
|---|---|---|---|
| `fixture50` | `StockLimitTests.AVillagePlayedWithoutLimitsIsTheVillageThatCameBefore` | `VillageFixtures.Village` | 50 |
| `shipped50` | the same | `ShippedConfig.EstablishedWithNoLimitsSet()` | 50 |
| `fixture50-noskill` | `SkillTests.FiftyYearsOfVillageAndOnlyTheCountersMoved` | the fixture, mastery off | 50 |
| `shipped50-noskill` | the same | `ShippedConfig.Established()`, mastery off | 50 |
| `farm20` | `FarmGoldenTests.AVillageThatFarmsAndClearsAtOnceRunsTheSameWayEveryTime` | the fixture, a posed farm | 20 |
| `phase5` | `PhaseFiveGoldenTests` | shipped, Phase 5's pose (D648) | 20 |
| `departure` | `ContentmentTests.TheGoldenThatSeesADeparture` (D808; Year 20 since D1264–D1267, 15 until then) | the fixture, seed 9 | 20 |
| `rundown` | `HealthTests.TheGoldenThatSeesAVillageRunDown` (D941) | the fixture, the played opening | 6 |
| `fever` | `HerbalistTests.TheGoldenThatSeesAFeverTended` | the fixture, a hut, everyone posed plain | 2 |
| `fetch` | `HerbalistTests.TheGoldenThatSeesARemedyFetched` (D961) | the fixture, a hut, a fever given | 16 days |
| `beds` | `InfirmaryTests.TheGoldenThatSeesABed` | shipped, an infirmary, three fevers given | 20 days |
| `tavern` | `TavernTests.TheGoldenThatSeesATavernSettleAValley` (D841) | the fixture, a tavern kept in ale | 15 |
| `burying` | `CemeteryTests.TheGoldenThatBuriesPeople` (D916) | the fixture, a cemetery and its keeper | 30 |

`farm20` and `phase5` each pin a second hash with skills ignored, from the same run.

## 2. How it was measured

`tools/harness/ZzPhaseSix.cs` replays each run exactly as its test builds it and asserts that its final hash equals the
golden's own constant, so the run counted is the run pinned. **All thirteen matched.** It counts every tick: pupils sitting,
a teacher seated, villagers unsettled, plain-diet days, fevers and tendings by person and year, the sick in bed and those in
an infirmary's, draws at a well and at the river bank, dry, foretold and blighted days, withered and blighted tiles, fire
marks, the carter's days, herds by kind and the Phase 6 goods held. At the end it reads what is kept: schooling, who left
and why, the moments raised, what each workplace has made (D1173), the chronicle's hard years, the carter's record and the
gifts. It also records the year each of these first turned over. Three runs keep their loop private to the test (`farm20`,
`tavern`, `burying`), so the harness calls the test's own method by reflection and reads only the end state.

All thirteen take 20 s in Release. Copy it into the test project, run `-c Release --filter ZzPhaseSix`, then delete it.

## 3. What the goldens reach

✅ asserted by the golden's own test · ● reached, not asserted · ○ end state only, reached · — not reached

| System | 50y ×4 | farm20 | phase5 | departure | rundown | fever | fetch | beds | tavern | burying |
|---|---|---|---|---|---|---|---|---|---|---|
| **The school** | — | — | — | — | — | — | — | — | — | — |
| **Departures** (W2) | ● 5–9 gone, 4–7 unsettled | — | — | ✅ 3 gone, year 15 | — | — | — | — | — | — |
| Contentment unsettled | ● | — | ● | ✅ | ● | — | — | — | ✅ (thinking) | — |
| **Diet** (plain seasons) | ● | ○ | ● | ● | ✅ *A plain diet* | ● posed | — | — | — | ○ |
| **Health** (run down, in bed) | ● fixture; fever in shipped | — | ● 1 fever | ● | ✅ *Run down*, in bed | ● | ● | ● | — | ○ |
| **Fever** | ● shipped: 70 fevers, 17 dead, none tended | — | ● 1 | — | — | ✅ | ✅ | ✅ | — | — |
| **The herbalist** (herbs, remedies) | — | — | — | — | — | ✅ 21 / 10 | ✅ a fetch | stocked | — | — |
| **The infirmary** (beds) | — | — | — | — | — | — | — | ✅ 3 patients | — | — |
| **Water need: the well** | — | — | ✅ 214 ticks | — | — | — | — | — | — | — |
| **Water need: the river bank** | ● 1,600–1,650 / ~730 | (not counted) | ● 206 | ● 233 | ● 76 | ● 16 | — | — | (not counted) | (not counted) |
| **Drought** | — | — | ● 3 dry years, **0 withered** | — | — | — | — | — | — | — |
| **Told by a graduate** | — | — | — (told at the thaw) | — | — | — | — | — | — | — |
| Blight | — | — | ● 7 tiles | — | — | — | — | — | — | — |
| Fire | — | — | ● 1, put out at a well | — | — | — | — | — | — | — |
| The carter | ● shipped | — | ● | — | — | — | — | — | — | — |
| Sheep and wool | — | — | — (cattle only) | — | — | — | — | — | — | — |
| The fountain, the Shining Rock | — | — | ● the Rock's hall box ticks, nothing raised | — | — | — | — | — | — | — |

*(The tavern and the cemetery have their own goldens, D841 and D916, and are not on item 2's list.)*

**What it means, item by item:**

- **The school: no golden reaches it.** Nothing unattended ever marks one, and no posed golden has one. A change to how
  children are enrolled, taught, kept warm or graduated moves no golden.
- **Departures: reached and asserted** (§4). Every 50-year golden loses 5–9 people to leaving, most of them unsettled, and
  D808's golden asserts at least two gone.
- **Diet and health: reached and asserted**, but in pieces. The diet and run-down chain lives in the forage-only fixture
  villages (D941's golden asserts it). Fever and its herbalist are asserted only in a two-year village and a 16-day one, and
  the infirmary only in a 20-day one with its fevers handed out. The shipped 50-year villages take 70–109 fevers untended,
  because nothing unattended builds a hut.
- **The water need: reached.** Every village with homes walks to the river bank for its jar (D779). Phase 5's golden draws
  at its well and asserts it (`WaterTicks` counts drawing at a well only). Nothing asserts the bank.
- **Drought: reached by one golden, and it never bites there.** Phase 5's village meets three dry years in twenty, but its
  one field lies inside its well's twelve tiles (D1099), so not a tile withers. Its coverage test asserts none of W8. A
  change that broke drought's withering, blight or fire would move the hash and fail nothing that names it.
- **Told by a graduate: nowhere.** A dry year (and a blight year) is told the winter before by a villager *"who learned to
  read the year at school"* (`TheGraduateWhoReadsTheYear`); with no graduate it is told at the thaw. Every dry year in every
  golden is a thaw.

## 4. Departures are not posed, and why

Item 2 asks for departures **"posed where the unattended harness never reaches them"**. The unattended harness *does* reach
them: all four 50-year goldens lose 5–9 people, and D808's golden asserts it on its own village. They need no pose.

They were measured in the pose all the same (§5). In a kept village nobody leaves for 35 years. The first family leaves in
year 36, three people at once, all unsettled. A guard on that would rest on **one event**, four years from wherever the
cutoff fell. That is the coverage test D643 refused to build over one cull in fifty years: it flips whenever an unrelated
change moves the event across the line. And it would cost a 40-year run (a minute in Release) to reach it. So the Phase 6
golden leaves departures to the goldens that already reach and assert them.

## 5. The pose, measured

`ZzPhaseSix`'s `p6` arm runs candidate poses on `ShippedConfig.Established()` with the counts above, and the year each
system first turned over. Arms: `ZZ_YEARS`, `ZZ_SEEDS`, `ZZ_SCHOOL=child|0|none`, `ZZ_HUT=learned|none`,
`ZZ_INF=learned|hut|none`, `ZZ_FAR=1`.

**The base is Phase 5's pose, line for line** (`phase-5-golden.md §11.1`), on its seed, 12345. Seed 2 dies under that pose
(D646 measured it at Phase 5's gate): its pinned herdsman finds no living adult. So the seed is kept and nothing is chased.

| Arm (30–40 years) | What it showed |
|---|---|
| + school marked at the first child of school age; hut and infirmary at their gates | The school stands in year 6 and **no teacher is ever seated**: a teacher is asked for in Professions (`JobLimits`), and nobody asked. The infirmary is never learned; its gate, three fevered at once, is not met in 35 years. |
| + one teacher asked for when the school is marked; the infirmary learned with the hut | Pupils from year 10, 12 schooled by year 35, **two dry years told by a graduate**, the first in the winter of year 19. The infirmary stands from year 20, its herbalist seated, and **nobody lies in it in 35 years**: whose fever falls when, with their arms empty, is the village's own chance. **Not a tile withers:** both fields are in a well's reach. Nobody leaves. |
| + a second field, marked once the first stands, on the nearest ground no well or the river waters | Withered tiles from year 14. Infirmary patients from year 26, five by year 35. At 40 years, 3 gone, all unsettled, the first in year 36. |

**The year each system first turned over** (the final pose, seed 12345): the river bank and the well in year 1, plain diet
year 1, a dry year year 6, the carter year 8, the first pupil year 10, withered year 14, blight year 15, told by a graduate
year 19, fever year 20 (the fifteenth villager, D993), a fire year 20, a remedy year 21, **an infirmary bed and a tending
year 26**. **The infirmary is the last, so the golden runs 35 years**, nine past it. By then there have been five patients
there and five tended, so no guard rests on one event. Nobody dies in the 35 years: 38 alive of 38.

⚠️ **The pose plays like a player** (D648's lesson). Everything Phase 6 adds is *marked*, not raised, and only once it is
learned or wanted: the school once a child is of school age, with one teacher asked for; the hut at the first illness; the
second field once the first stands. **Two unlocks are skipped, as Phase 5 skipped the mill's:** the school's library gate
(`LearnTheSchool` at tick 0) and the infirmary's outbreak gate (learned the tick the hut is marked). The golden pins the
systems, and each unlock keeps its own tests (`SchoolTests.TheSchoolIsLearnedOnceALibraryStands`, the infirmary's gate
tests in `InfirmaryTests`).

## 6. The golden (built, D1218)

`tests/Kith.Sim.Tests/PhaseSixGoldenTests.cs`, on `ShippedConfig.Established()` at seed 12345, **35 years**.

**The pose:** Phase 5's, line for line. *(Since D1314, when dry years went from four to two in these 35 — 6 and 24: one hand kept as the
builder from fifteen people, or neither dry summer has a fire.)* On top of it: the school learned at tick 0. The school marked near the founding the
first tick a living child is of school age (`school_starting_age` to `school_leaving_age`), with a job limit of one teacher.
A second farmhouse marked the tick the first farm stands, on the nearest clear ground whose field (four tiles round) no well
or the river waters; its ground painted (reach 2) when it stands. The herbalist's hut marked the tick it is learned. The
infirmary learned that tick and marked beside it.

**Both hashes are pinned:** `Compute` `12682138425244132639`, `ComputeIgnoringSkills` `16616766376247313760`.

**The coverage test** (`EveryPhaseSixSystemTurnsOver`) reads the same run and asserts each of these is above nought:

| Guard | Over the 35 years |
|---|---|
| ticks a child sat in the school | 28,175 |
| ticks a teacher was seated | 12,301 |
| villagers with any schooling | 12 |
| dry years told the winter before by a graduate | 2 |
| villager-days with a plain diet | 4,440 |
| fevers (person and year) | 15 |
| fevers tended by a herbalist (another's, never her own) | 5 |
| herbs gathered at the hut | 52 |
| remedies made | 16 |
| infirmary patients | 5 |
| villager-ticks drawing at a well | 465 |
| villager-ticks drawing at the river bank | 484 |
| dry days | 358 |
| most tiles withered at once | 3 |
| most tiles blighted at once | 9 |
| fires started | 1 |
| days the carter was in the valley | 3,330 |

Every guard is read before the test fails, and its failure names every system that stopped, not only the first: the
school's pupils and its teacher fall together, and a test that stopped at the first would have hidden the teacher's guard
behind the pupils'. One shared run feeds both tests: 40 s in Release.

**Red-check (D326): 17 guards, 17 mutants, every guard red in its own words — 32 reds** (15 mutants red the coverage test
and the hash, two the coverage test alone). One mutant a guard, each applied to the line the system turns on, run, and put
back by reverse replace; `git diff -- src` empty after each pass. The school: a child never enrolled; no teacher ever seated;
school time never counted; no graduate ever read the year. The diet's plain season never counted. A fever never taken; a
patient never tended by another; no herbs gathered; no remedy made; no infirmary bed ever given. Water never drawn at a well
(the bank always nearer), the river bank's list empty. No dry year ever due; a dry year withering nothing; blight leaving the
field green; no fire ever starting; the carter's visit never set. The downstream guards fell with their causes, as they should
(no school, no graduate; no fever, no herbs; no dry year, no withering and no fire).

- ⚠️ **Two guards are the only witness of what they guard — the hash did not move.** *The graduate's foretelling* is words: a
  winter's warning and the farm card's line; no villager acts on it, and by the run's end `DryYearToldFor` (hashed) holds the
  same year either way. *The plain diet* is hashed (`PlainSeasons`, sparsely), but by year 35 everyone has eaten their way back
  to nought and nobody ever ran down, so the last tick reads the same either way — D642's *"a golden is the last tick's
  snapshot"*. Both are exactly why D157 keeps a coverage test beside the hash.
- ⚠️ **The tended guard first scored no red of its own.** It counted any `TendedBy`, and a herbalist who doses her own fever
  sets it to herself (`SimWorld.Fever`): with tending another knocked out, self-doses kept it green and only the hash went red.
  It now counts tending by another (5 in the clean run, unchanged — every tending there is a herbalist's) and goes red on its
  own.
- ⚠️ **The river mutant first scored a zero that was a build failure:** emptying the call left `Banks()` unused, `IDE0051`
  failed the build, no test ran, and the runner, which looked only for `CS` errors, printed *reds=0* with no error. Re-run as
  `Banks().GetRange(0, 0)`: red in its own words.
- ⚠️ **The first runs stopped at the first failed assert,** so a mutant that stopped the pupils hid the teacher's guard behind
  theirs. The coverage test reads every guard before it fails (above).

## 7. Found in passing

- **Sheep and wool, and the two gifts, are reached by no golden.** Phase 5's barn keeps cattle and orders no sheep. No
  village raises the fountain or finds the Shining Rock; the Rock's hall box ticks in Phase 5's village and nothing more.
  Neither is on item 2's list, so neither is posed here. ⏸️ **Joe's call:** whether the gate wants them in this golden too.
- **The shipped 50-year golden is a village that ends with one person alive of 27.** Fever takes 17, untended, because
  nothing unattended builds a herbalist's hut. That is the unattended harness, not the game: harness losses are not design
  problems (D143). It is noted because a fever change moves that golden more than any other.
- **Phase 5's drought never withers a tile** (§3). Its one field is inside its well's reach since D1099 widened it to twelve
  tiles. Its hash still carries W8's state, so it moves when drought does, but it would not notice withering stopping.
- **`DryYearForetold` is false in every golden but this one.** With no school, every dry year is told at the thaw.

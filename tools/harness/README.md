# The measurement harness (D420)

How a number in `data/sim.config.json` or a new-game row's end gets **measured before it is typed**
(CLAUDE.md, METHODOLOGY §3; the tables in `specs/new-game-screen.md §7` and D480 came from this).

- `ZzBase.cs` — an xUnit theory that founds a village per seed, plays the opening the way
  `ColdStartTests` does, marks a granary and a warehouse at year 3, runs fifty years unattended and
  prints one `ZZB …` line (alive, peak, starved, froze, final hash). Arms are environment variables:
  `ZZ_ROW=id=value` (a new-game row), `ZZ_WIDE=1|2` (seeds 200–299 / 300–399), `ZZ_FIX=1` (50 fixture
  valleys), `ZZ_CARRY` / `ZZ_HUNGER` / `ZZ_MEAL` (`carry_capacity`, `hunger_per_tick`, `food_per_meal`; D535's armful
  and meal arms), and the older `ZZ_SPEED`, `ZZ_YIELD`, `ZZ_USES`, `ZZ_CART`, `ZZ_STONEX`, `ZZ_PAINT`,
  `ZZ_SMITHY`, `ZZ_IRON`, and `ZZ_QUARRY` (`quarry_unlock_stone`, B6). The `ZZB` line ends with
  `dug N learned T at100 T at200 T tpy N fetches N meals N hhyears N` — the stone dug by hand, and the first ticks the quarry was
  learned and 100 / 200 stone had been dug (−1 never); then household food fetches begun, meals eaten and
  household-years (D535: fetches ÷ hhyears is a household's food trips a year).
- `quarry.py` — per arm: how many valleys learned to quarry and when (p10 / median / p90 years), and
  when 100 and 200 stone had been dug. The harness never marks a quarry, so the crossings are the same
  whatever `ZZ_QUARRY` says; only `learned` follows it (D500).
- `arms.sh` — copies `ZzBase.cs` into the test project, runs the arms, deletes it, prints `dead.py`.
- `dead.py` — per arm: runs, alive, **dead valleys**, peak, starved, froze. The survival guard's line
  is 25 % dead.
- `summ2.py` — the older per-group summary (shipped / fixture / every).
- `ZzB5.cs` — B5's measurement (D496): every house's footprint tiles at mark, raise and the end (`ZZB5H`), and
  where cleared wood regrew (`ZZB5S`), over three arms (played / homes over a wood / over a seam); `ZZ_YEARS`.
  `Placed` poses a granary and a woodcutter's hut over trees. Copy in, `--filter ZzB5`, delete.

⛔ **`ZzBase.cs` is never committed under `tests/`** — it is slow and it is not a guard.
⚠️ **A harness is not a player (D447):** it measures that a setting can be lived in, not how it plays.
⚠️ Baselines move whenever the sim does: run `base` in the same sitting as the arm, never compare
against a number from an older commit.
- `ZzW5.cs` — D928's measurement for `specs/skills-for-every-trade.md §9` step 7: ZzLimits' `every` opening (a lodge, a fishery and a
  farm raised free), seeds 1–36, a century; `ZZ_W5=0` takes W5's rows out (skills 12–20, techniques 4–10), the village as `main` had
  it. One ZZW line a run: alive, peak, starved, cold, fish / meat / wheat, masters reached here per new trade and their mean age,
  techniques known and lost, the year every technique was known, carriers of reading the water. Copy in, `-c Release --filter ZzW5`,
  delete; about five minutes an arm.
- `ZzLimits.cs` + `limits.py` — D611's measurement of the starting stock limits: `ZZ_LIMITS=old|new` (both typed in the file,
  so an arm cannot move with `sim.config.json`), `ZZ_OPEN=played|established|every` (⚠️ only `every` — a lodge, a fishery and
  a farm raised free — ever makes fish or meat; it carries D515's first-winter race), `ZZ_ONLY=<good>` (one good's new number
  alone), `ZZ_SEEDS`, `ZZ_TRACE=1` (a ZZY line each spring and winter: people, held goods, trades, deaths). Copy into a
  **worktree**, build **with a check for `0 Error(s)`**, `-c Release --filter ZzLimits`, delete; `limits.py` prints each arm and the
  per-seed spread (D603). ⭐ `ZZ_LABEL=old|new` names the arm, so two builds of the code are measured on the same limits in two
  worktrees (D612's market, D617's tools); the ZZL line carries the marketers' carrying ticks, the counters' stock, tools
  forged and taken, the tool-trade hands' share of ticks without a tool, and site-ticks. ⚠️ No harness village raises a
  smithy: a tools rule measured here is measured on the founders' twenty (D617).
- `ZzDoors.cs` — D619's premise for `specs/doors.md §3`: on a folder of saves (`ZZ_SAVES`, a *copy* of Joe's), for
  every standing building, whether the tile in front of its facing is walkable, empty, unwalled and reached, whether
  another side is open if not, and the walk to it against the walk to the building. Reads, never steps. Copy in,
  `--filter ZzDoors`, delete.
- `ZzDoorWalk.cs` — D623's measurement of what a door costs a walk: on twenty fixture villages ten years on, every walk
  (a passage in from a free tile, a leg between buildings, a farm's haul) priced through the doors and again with
  `SimWorld.DoorsOnEverySide`; one ZZW line a village and walk kind. Copy in, `-c Release --filter ZzDoorWalk`, delete.
- `ZzDoorSaves.cs` — D623's fourth arm: Joe's own saves (`ZZ_SAVES`, a *copy*), stepped `ZZ_YEARS` (20) on, one ZZS line
  a save — alive at load and after, deaths by cause, births. Run in two worktrees with `ZZ_LABEL`, as `ZzLimits`.
- `ZzReplay.cs` — D507's measurement for save/load: what a *replay* save would cost to load — the founding plus
  fifty shipped years, timed, over four arms (unattended / played / every / established), ten seeds each, with
  one `StateHash` timed at the end — and, since D509, the snapshot saved and opened again (hash checked) with its
  size. Copy in, `dotnet test tests/Kith.Sim.Tests -c Release --filter ZzReplay
  --logger "console;verbosity=detailed"`, delete. ⚠️ No harness village passes ~19 people, so its times are a floor.
- `ZzFirstWinter.cs` — D515's measurement of the first-winter firewood race: five arms (`everyfix` = `FoodConservationTests`'
  founding with its free t0 lodge, fishery and farm; `every` the same on the shipped config; `played`; `farm0` / `farm2` a
  farmhouse **marked**, not raised, at t0 / Year 2), seeds 1–16 + 12345, fifty years. One `ZZW` line a run: when the farm
  and the woodcutter's hut stood, the first split, firewood in reach / the burn on each winter's first day (Years 1–5),
  houses standing and logs felled at Winter, Year 1, cold deaths by year, and the woodcutters wanted / given and farmers
  given at each season turn (Years 1–3). `ZZ_ARMS`, `ZZ_SEEDS` narrow it. Copy in, `--filter ZzFirstWinter`, delete.
- `ZzContentment.cs` + `contentment.py` — D799's measurement for `specs/morale.md §13.1`: W2's causes per adult a season on
  100 valleys (fifty years) or Joe's saves (`ZZ_SAVES` a copy, `ZZ_PICK`, `ZZ_YEARS` 10), with three readings of the line —
  a streak of seasons, a rolling year, and the causes *held* as recommended. `ZZ_WALKTILES`, `ZZ_COLDDAYS`, `ZZ_COLDWINTER`,
  `ZZ_DRYDAYS` move the cuts. Copy in, `--filter ZzContentment`, delete; `contentment.py <logs>` sums them.
- `ZzLeaving.cs` — D808's measure for `specs/morale.md §13` step 6: the fixture's seeds 1–12, neglected (no house
  possible), kept (as shipped) and kept with the water answered — who left, who died, who is alive, the first departure,
  each leaver's causes — and Phase 0's village of one, season by season, with leaving on. Copy in, `--filter ZzLeaving`,
  delete.
- `ZzFieldOverlap.cs` — D857's read of Joe's save for *"the field overlapped the quarry"*: on the newest save of each folder
  under `ZZ_SAVES` (a copy), every quarry's, farm's and mine's ground — its tiles, how many on a seam, any under a building — and
  a grid round each quarry (owner, painted quarters of 16, B for a building, s for a seam). Reads, never steps. Copy in,
  `--filter ZzFieldOverlap --logger "console;verbosity=detailed"`, delete.
- `ZzMarketStand.cs` (+ `market_stand_own_counter.py`) — D851's measurement for `specs/market-stand.md §4`: on Joe's saves
  (`ZZ_SAVES` a copy, the newest per folder, `ZZ_YEARS` 5, `ZZ_SHARD=k/n` for parallel processes) every shopping round trip —
  elapsed and planned, its store and good (ZZM / ZZY / ZZP / ZZF / ZZL), and the distinct households past each length with the
  year they reached 3 / 5 / 8 (ZZH); `ZZ_SEEDS` the same on the unattended harness valley (`OnTheHarness`, 50 years). With
  `ZZ_POSE=1` a stall is posed — a finished market raised among the far homes (`ZZ_FARDAYS` 8, `ZZ_FARHOMES` 2), told 4,000 room,
  500 a good, one seat, a cart — and the save stepped again (ZZS / ZZQ / ZZK); `ZZ_LIFT=1` raises a typed marketer number by one,
  `ZZ_SHELF=full` keeps the stall topped up out of the storehouses (the ceiling), `ZZ_OWN=1` needs the patch script applied to the
  sim first (a TEMPORARY rule — back up `BehaviorSystem.cs`, apply, build, run, copy the backup back). ⚠️ `dotnet test` on a
  copied build must run from under the repo (`RepoRoot()` walks up to `DESIGN.md`) — a copy under `tools/harness/bin/` (ignored)
  works, one in the scratchpad does not. Copy in, `-c Release`, delete.
- `ZzCemetery.cs` + `cemetery.py` — D891's measurement for `specs/cemetery.md §4`: on Joe's saves (`ZZ_SAVES` a copy, the newest per folder,
  `ZZ_MIN` 12 people, `ZZ_YEARS` 20, `ZZ_SHARD=k/n`) and the unattended valleys (`ZZ_VALLEYS=1`, seeds 200–299, `ZZ_YEARS` 50): every death —
  year, cause, how far from home they fell, the walk from a posed 4×5 plot to them — people and laborers a year, and what a contentment cause
  for the unburied would do under six rules, read-only. ⚠️ The `base` arm's *gone* is always 0: a real leaver is out of the village by the time
  it reads (`reallyleft` has them). Copy in, `-c Release --filter ZzCemetery`, delete; about a minute in eight processes. `ZZ_PLOT=WxH` poses another size (D905, the three sizes); `ZZ_NOW4=1` takes W4's two contentment causes out of the data, the arm the built rows are measured against (D910).
- `ZzTimberSeeds.cs` — D804's table for `WoodTests.TimberGatesGrowthWithoutStoppingIt`: the fixture's seeds 1–12, alive at
  Year 120, gated (30 logs a house) and free, with contentment's longer wait on (200) and off (100) — alive / born /
  unsettled adult-seasons, in parallel (~3 minutes). Copy in, `--filter ZzTimberSeeds`, delete. Re-run it when that test's
  seed goes dead again, and pick by its rule.
- `ZzWell.cs` + `well.py` — D777's trace of D428's question (`water-need.md §2a`): a well at Year 3 (§9.12f's pose, its stone
  given), `ZZ_WELL=1`, `ZZ_TRIP` = `water_trip_every_days` *(the jar, `water_jar`, since D778; trips and well-ticks count the river's states too since D779 — the arms with no `ZZ_WELL` walk to the bank)*, `ZZ_NOISE=n` (every stock limit +n, the noise arm), `ZZ_STATES=1`
  (the ZZT time budget, `school.py --states`). `well.py <base-arm> <files>` prints each arm and **the paired difference in alive
  against the base arm with its standard error** — the noise of a perturbed run, which one noise arm cannot give. Six arms run
  in parallel as six `dotnet test --no-build` processes after one Release build. Copy in, run, delete.
- `ZzFoodChain.cs` + `foodchain.py` — D521's anchors for the food chain (`specs/food-chain.md §8.1`), measured before
  any of it exists: wheat and forage per seat-year held, when cumulative reaped wheat reaches 1k/2k/5k/10k, wheat held
  in stores, and the lockstep share (two adults of one household carrying the same hunger). Arms: `every` (free farm,
  lodge, fishery), `farm0s` / `farm2sw` (a farmhouse marked at t0 / Year 2, its field painted **once it stands**, staffed
  with `SetJobLimit`), trailing `w` lifts the wheat limit alone, `x2` marks two. `ZZ_WHY=1` prints each farm's card a
  season (that is how the wheat stall was found). Copy in, `--filter ZzFoodChain`, delete; then
  `python tools/harness/foodchain.py <output>`. ⚠️ A field painted on a **site** never reaps — ZzFirstWinter's `farm0`
  did that, so it never measured a harvest. ⚠️ Food production is `SimWorld.FoodEverProducedOf(good)`; summing
  `Stockpile.Produced` over arms and stores double-counts every carried load.
  ⭐ **Since D522, the chain itself:** a trailing `B` marks the mill the tick it is learned and the bakery the tick
  that is (one hand each); `R` raises them free (unattended builders raised the mill in 1 valley of 17 — 24 stone);
  `ZZ_MILL=n` sets `mill_unlock_wheat`. The ZZF line then ends with `mill`/`bakery` years, flour ground, bread baked,
  wheat reaped a year once milling, flour and bread a seat-year. ⛔ **Build with a check** — a harness that did not
  compile ran the previous DLL under `--no-build` and a whole arm was read off the wrong code.
- `ZzSkip.cs` — D525's measurement of the movement skip (`gridless.md` slice 7): per villager per tick, a position move
  over √2 tiles (the view teleports), a walking-speed histogram, a stutter (a walker standing a tick mid-journey, and
  how many were a meal on the road), and the crowd fan's instant jumps by size — the view's own rule restated — plus
  D525's rule modelled (`glides-D525`: re-ranks among the standing, now slides). Arm `played` (shipped config, played
  opening), ZZ_SEEDS / ZZ_YEARS. Copy in, `-c Release --filter ZzSkip`, delete.
- `ZzLockstep.cs` — D528's measurement of the all-at-once skip (`gridless.md` slice 7b): per tick, how many walkers
  **stalled** (moved over half a tile, then nothing, same errand) and how many of the stalls were meals
  (`Villager.JustAte`), so a tick where several stop together is counted. `ZZ_TABLE=n` prints the first n ticks
  (each villager's move and state, `*` a meal) — that table is how the four-way stop was seen. Arms: `played`,
  `unattended`, and `played+ticks` / `played+spread`, which restagger hunger at t0 **in the harness only** (D190's
  rhythm as ticks' worth of hunger; founders evenly over the meal cycle). ZZ_ARMS, ZZ_SEEDS, ZZ_DAYS (120). Copy in,
  `-c Release --filter ZzLockstep`, delete. ⚠️ D525's "10–16 stalls per 1,000" was over all villager-ticks, standing
  ones included, across twenty years — **per walking tick in the founding it is 113–130**, and that is the shape the
  eye sees.
- `ZzClothing.cs` — D533's re-take of `specs/clothing.md §5` (`§5.2`): per run, working-age villagers' winter ticks
  split into work outdoors / work under a roof / walking / seeking shelter / at a fire, cold break-offs (entering
  `SeekingShelter`), and outdoor/roof winter work by trade (`ZZC`); a `ZZD` line per cold death (year, shelter, state,
  job). Cold worlds `ZZ_COLDS` = `bare` (shipped), `coat` (`exposure_days_outdoors` = the roof's days), `off` (0);
  openings `ZZ_ARMS` = `played` (30 shipped seeds) / `every` (13). `ZZ_LIMITX=k` multiplies every limit but the tools'
  at Year 5; `ZZ_HUNT=1` prints a hunter state histogram (`ZZH`). Copy in, `-c Release --filter ZzClothing`, delete.
  ⚠️ `off` is not a coat: the threshold is outdoor ticks × roof ticks, so 0 switches **roof** cold off too, and it
  is an upper bound. ⚠️ `ZZ_LIMITX` applied at t0 kills every every-source founding in Year 1 (D447).
- `ZzBridges.cs` — D547's measurements for bridges (`specs/bridges.md §8`). `Valley` (pure map generation, 100 seeds × the
  four river courses, `ZZV`): the founding's land by flood fill and what lies across the river (land, woods, rock, iron),
  and every straight cardinal run of water with land at both ends and the founding on one side — the spans a one-wide
  deck could cross (`le3`…`le8`, `min`, `max`). `Growth` (`ZZG`, the `shipped` and `every` arms, fifty years): the first
  year a village holds 10 / 12 / 15 / 20 / 25 people. `Crossings` (`ZZX`): a played opening, a wooden bridge raised free at
  Year 5 at the crossing nearest the founding, a forager's hut marked on the far bank and an 8×8 patch painted for homes
  beyond it; crossings per year, Years 5–35. Copy in, `-c Release --filter ZzBridges.<method>`, delete.
- `ZzPathShape.cs` + `pathshape.py` — D579's measurement of the paths' gridding (`specs/path-shapes.md`): opens each save
  in `ZZ_SAVES` (⚠️ a COPY of Joe's folder — `SaveFile.Open` keeps a damaged file as `.bad` beside it), runs it `ZZ_YEARS`
  (10) more under each of `ZZ_ARMS` (`now` = as saved, `base`, `allowN` = `path_shortcut_grass_allowance` N; a code arm
  is the same harness on a tree carrying the change), and prints `ZZP`: the village's path tiles, the share in straight
  axis lanes of five or more, sharp corners, diagonal links, the share beside a building, and the same outside the
  village. `ZZ_OUT` writes each village as a character grid; `python -X utf8 -I tools/harness/pathshape.py OUT.png
  A.grid B.grid …` draws them side by side (PIL). Copy in, `-c Release --filter ZzPathShape`, delete.
- `ZzBridgeKnock.cs` — D576's measurement: the first year each village held 10 / 12 / 15 / 20 people with nomads on, and
  whether that tick was a knock (`K`). Needs `ZzBridges.cs` copied in beside it for the seed list. Copy both in,
  `-c Release --filter ZzBridgeKnock`, delete both.
  ⚠️ Without the hut across, every village crossed **zero** times in thirty years: the unattended chooser never sites a
  home on the far bank while near-side paint is left, so a bridge nothing needs is an idle bridge, not a measurement.
  ⚠️ Joe's own saves are the better number for growth (three played villages first held 10 at Years 11, 12, 11) — they
  are gzipped JSON under `%APPDATA%/Godot/app_userdata/bclone/saves/`; a founder's `birth_tick` is negative, so read it signed.
- `ZzMaintenance.cs` — D552's measurement for building condition (`specs/building-condition.md §8`): one `ZZM` line per
  village per sampled year (5, 10, 20, 30, 40, 50): people alive, every standing building by kind with its age (first
  year the harness saw it — nothing in the sim stamps a raise but bridges and the town hall), the logs and stone those
  recipes cost, logs ever felled / split / in store, stone and firewood in store, and the felling since the last sample.
  Since D555 also `mended` and `fell-in` (counted off the narration), `closed-now`, `repairs-waiting` and the logs already
  on those waiting repairs (`building-condition.md §8.5`).
  Arms `shipped` (30 seeds) and `every` (13); `ZZ_SEEDS`, `ZZ_YEARS`. Copy in, `-c Release --filter ZzMaintenance`,
  delete. ⚠️ **Felling is limit-driven**: logs sit at their 200 limit from Year 5, so *demand ÷ logs felled* reads as
  alarming and means nothing — compare to the ~90 a year one woodcutter fells in the opening when something wants them.
  ⚠️ No unattended valley holds any stone in any year; a cost priced in stone can never be served there.
- `ZzNomads.cs` + `nomads.py` — D564's measurement for the nomads (`specs/nomads.md §8`), the arrivals **posed from the
  test side** before any of it existed: `ZZK` what a knock meets at Spring of Years 8 / 10 / 12 (alive, households, housed,
  empty houses, food a head, residential paint, the band at a fifth and a quarter); arm `settle` (`ZZS`): `ZZ_SETTLE` people
  (default the fifth rule's) arrive roofless at Year 10 in one or two families with 20 food each — housed when, died of
  what; `ZZD` what stands 0 / 2 / 4 / 6 years after a valley dies, by condition state; arm `refound` (`ZZR`): `ZZ_REFOUND`
  years (3) after the last death four adults in two households arrive and the cart is restocked — alive 1 / 5 / 10 / 20
  years on. `ZZ_ARMS`, `ZZ_SEEDS`, `ZZ_YEARS`. Copy in, `-c Release --filter ZzNomads`, delete; `python tools/harness/nomads.py
  <output>`. ⚠️ Since D572 the sim settles bands itself, so `ZzNomads` runs with `nomads_enabled` off and its posed
  arrivals stand alone; `arms.sh base` is the measurement of the sim's own. ⚠️ The first `refound` run posed one family of two adults and two children — the founding's shape is two
  households of two adults, and a measurement of the wrong pose is a number about nothing. ⚠️ An unattended valley at
  Year 10 is eight people in two housed families, so every share rule sends the minimum band; Joe's saves are the number.
- `ZzSeamGround.cs` — D561's measurement for the quarry's and the mine's ground (`specs/seam-reach.md §6`): one `ZZG` line per
  seam in 100 shipped valleys (seeds 200–299) — its kind, its size (what a building standing by it may paint since D561) and
  the most a building could paint under D541's diamond. Copy in, `-c Release --filter ZzSeamGround`, delete.
- `ZzTrade.cs` — D586's measurements for trade (`specs/trade.md §8`). `River` (pure map generation, 100 seeds × the four
  courses, `ZZR`): which map edges the river touches, the bank tiles on the founding's side (grass touching water, the
  fishery's rule) and the walk from the founding site to the nearest. `Village` (seeds 200–299, the played opening,
  unattended, `ZZH` / `ZZB`): the year the last founder died (the town hall owed) and every good held in stores against
  its limit then and 10 and 20 years on. ZZ_SEEDS, ZZ_YEARS (100). Copy in, `-c Release --filter ZzTrade`, delete.
  `Region` (D594, `ZZM`, needs `TradeTests` in the project): every neighbour left as a boat would leave it at its worst,
  stepped 4, 8 and 12 seasons — how far its stocks and rates come back between boats (`trade.md §8.4`).
  ⚠️ An unattended village builds almost nothing, so its surplus is thin; what a played village holds came from copies
  of Joe's saves (`trade.md §8.2a`).
- `ZzTradeMemory.cs` — D1363's measurement for `specs/trade-economy.md §8`: on a folder of *copies* of Joe's saves with a post
  (`ZZ_SAVES`), each save under two arms typed in the file (old: wants forgotten in 8 seasons, offers floored at 50 %; new: 20 and
  25 %), the post holding all the firewood it can spare and every good a town makes bought up to 200, `ZZ_YEARS` (30) on. ZZD a
  boat that docked from a town wanting firewood (its offer as it came in, and after), ZZY each year's count and offer a town, ZZE a
  run's boats, cold and starved, and the lowest offer seen. ⚠️ Its guard-days count is every day by construction (D1363). Copy in,
  `-c Release --filter ZzTradeMemory --logger "console;verbosity=detailed"`, delete; about two minutes a run.
- `ZzHerd.cs` — D589's measurements for the herd (`specs/livestock.md §10.1`, commit 0 of `trade.md §11`). `Cold` (`ZZK`,
  once): the shipped exposure numbers as ticks — break-off, freeze, and the tiles a walk covers between them — plus the
  farm's field anchors. `Seasons` (ZzClothing's `played` valleys, 60 years): working-age villager-ticks per season in three
  twenty-year windows, split work / walking / at home or a fire / other (`ZZS`); and at the year the last founder dies, free
  grass or forest within 10 / 20 / 30 tiles' walk of the founding site and the nearest from a home (`ZZP`). Copy in,
  `-c Release --filter ZzHerd`, delete. ⚠️ Its "walking" bucket is any `Travel*` or `-ing` state not resting — hauling
  counts as walking, so read work + walking as *busy*.
- `ZzGoldens.cs` — D642's audit for Phase 5's gate item 2 (`specs/phase-5-golden.md`): replays the five years-long goldens
  (`fixture50`, `shipped50`, both again without skills, `farm20`) exactly as their tests build them, **asserts each final hash
  against the golden's own constant**, and samples once a game day: workplaces standing by job and days worked, stores by
  kind, every good held, bridges, herd head, boat, bands, repairs, wells, homes and their doors (`ZZG` lines). 18 s in Release
  for all five. Copy in, `-c Release --filter ZzGoldens`, delete. ⚠️ When a golden is re-taken, its constant here moves too.
- `ZzPose.cs` — D643's measurement of `specs/phase-5-golden.md §5`: the posed Phase 5 village on the shipped data. It poses
  the farm, mill, bakery, quarry, mine, smithy, well, post and barn at tick 0, plus a pasture and trade orders; the bridge and a
  well across the river at the tick the village has held 10; and a herdsman pinned when cattle first stand. One `ZZP` line a
  year: what each chain made, and the villager-ticks in each chain's working state. `ZZL` lines group the herd and boat
  narrations. `ZZ_YEARS` (default 50); 45 s in Release. Copy in, `-c Release --filter ZzPose`, delete. Needs the `internal`
  helpers in `MineTests` and `QuarryTests`.
  D644's arms: `ZZ_TRACE=1` (a `ZZH` line every feeding day while beasts stand: head, hay out and in store, `HerdWantsFeeding`,
  where it goes out, and the pinned herdsman's state and tile; and a `ZZW` line of refill response times), `ZZ_AHEAD=n`
  (`hay_feed_ahead_days`), `ZZ_SEED=n`, and `ZZ_HERD=1` (4 head at the 10th villager, whatever the boats bring). ⚠️ `ZZW`'s
  clock does not reset when a herd dies out, so its largest values can be the gap until the next beasts.
  D645's arms: `ZZ_TICK=1` (a `ZZT` line every winter tick the herd wants hay: the herdsman's state, ticks left, cold, tile,
  arms, home and household), `ZZ_PIN=housed` (pin the newest adult *with a house*, not just the newest), and a `ZZC` line
  counting where each of his winter shelter spells began. ⚠️ `ZZ_HERD=1` poses on the tick the village has held 10, whatever
  the season; read one death per seed before trusting a seed's count.
  D646's arms: `ZZ_DEATHS=1` (a ring of the last 48 ticks of the barn and the man seated at it, his household's food and
  firewood against their targets, printed whole as `ZZD` lines at every head lost) and `ZZ_CALL=1` (a harness-only prototype:
  the seated herdsman set idle off rest, chores and the walk home while the herd wants feeding). `zzdeaths.py` turns a run's
  `ZZD` lines into one line a loss — a cull, or a starving with the run of his states while the herd wanted hay:
  `grep -o "ZZD .*" out.txt | awk '!seen[$0]++' > out.d; python -X utf8 -I zzdeaths.py out.d`.
  D647: `ZZX` lines, every death by year and cause and the living at the end; `ZZL` also groups the barn's *"ate from the
  barn"* line. ⚠️ **`people=` is `Villagers.Count`, the dead included**: read `ZZX` before reading a village as alive.
  Seed 42's posed village is dead by year 18, which is why its run takes 5 s.
  D648: the farm is **marked** at tick 0 and its ground painted when it stands (`ZZ_FARM=posed` for D643's finished farm);
  `ZZ_DAY=n` (a `ZZY` line a day for the first n years: each living villager's state, seat, cold, hunger, tile, errand and
  household firewood) and `ZZ_BARE=1` (nothing posed, the control; `ZZY` and `ZZX` only). ⚠️ `stone=` and `iron=` read the
  face stores, which a dig never reaches (it is carried to the nearest store): read `stoneHeld` / `ironHeld` and the
  `Quarrying` / `Mining` ticks, or count at the digger's arms as `PhaseFiveGoldenTests` does.
- `ZzLodge.cs` + `lodge.py` — D683's measurement of the stalled hunter's lodge (`specs/hunting.md §6a`): a lodge raised free at
  t0 on the played opening (`lodge`, 30 seeds) or beside a fishery and a farm (`every`, 13), under the shipped limits (`x1` —
  Joe's state, meat 2,500 against a 2,700 lodge) or ZzClothing's ×10 at Year 5 (`x10`); fifty years. One `ZZL` line a run: alive /
  peak / starved / frozen, the lodges' peak food, ticks and years any lodge was swollen, ticks the meat row was met, **stall**
  ticks (met row, swollen lodge, nobody seated), hunter seat-ticks and those under a met row, hunters' carrying and hunting
  ticks, the marketer's walks to a lodge, meat carried out, hunts. `ZZ_TRACE=1` a `ZZY` line a year; `ZZ_DEATHS=1` a `ZZD` line
  per death (year, cause, state, seat, shelter, homes). `ZZ_ARMS`, `ZZ_LIMX`, `ZZ_SEEDS`, `ZZ_YEARS`. Copy in, `-c Release
  --filter ZzLodge`, delete; `python -X utf8 -I tools/harness/lodge.py base.txt after.txt`. ⚠️ The unattended valley has no
  market, so no marketer ever reaches its lodge: every valley stalls from Year 1 and the arm measures the rule, not the game Joe
  plays. ⚠️ The `every` arm's founders freeze roofless in Winter 1 in every valley (D648's finished-farm trap); what lives is the
  re-founding, so read `ZZD` before a mean — that is how the carriers' rank was found (ranked first they froze the re-founders).
- `ZzLogistics.cs` — D668's measurement for `specs/logistics.md §4`: is real time lost on fetch walks? Two arms: `ZZ_SAVES=<a
  COPY of Joe's saves folder>` (`ZZ_PICK` defaults to `autosave-1.save`, one a village; `ZZ_YEARS` 5), and `ZZ_SEEDS=1,2,3`
  (the shipped config, the played opening, a granary and a warehouse at year 3; `ZZ_YEARS` 50) as the unattended control.
  One `ZZG` line a year per village: every living adult's ticks in nine buckets — work / commute / deliver (the producer's own
  load to a store) / fetch (the household's shopping, a coat, a tool, the well, and the walk home carrying) / market / haul
  (buffers, heaps, materials, hay, the post) / shelter / home / other. `ZZG … end` sums the run; `ZZG … spells <bucket>` gives
  spells, spells an adult-year, median / p90 / max ticks and the share over one, two and four days (a day is 4 ticks);
  `ZZG … long` the five longest fetch-or-haul spells (who, from home, how far out); `ZZG … shops` every lived-in home's walk
  to the nearest store holding food; `ZZG … detour` (D670) the sweep for `market_detour_ticks` — for X in 0, 2, 4, 6, 8,
  12, how many homes would walk to a storehouse because the market is more than X one-way ticks further, and the median /
  p90 / max ticks each would save, read off the end state with no sim change. ⚠️ A spell is a run of ticks in one bucket, so a shopping round trip is one spell only
  while nothing else (a meal does not change state; shelter does) interrupts it. Copy in, `-c Release --filter ZzLogistics`, delete.
- `ZzSchool.cs` + `school.py` — D757's measurement for `specs/school-and-education.md §12.3`: what a school costs and what
  what school gives returns over a century — `ZZ_OLDAGE` (`school_old_age_percent`), `ZZ_CARRY` (`school_carry_percent`, D761)
  and `ZZ_HEED` (`school_heed_percent`; D757's `ZZ_VIGOUR` went with the strong years it set). `ZZ_SCHOOL=1` poses
  the school learned at Year 10 and marks one (its stone given); `ZZ_TEACHERS` (1); seeds 200–299 (`ZZ_SEEDS`), `ZZ_YEARS`
  (100), `ZZ_LABEL`; `ZZ_START` / `ZZ_LEAVE` set `school_starting_age` / `school_leaving_age` (D758's two-year term, 11
  and 13); `ZZ_STATES=1` adds a ZZT line a run — the able adults' ticks by state, the village's time budget, summed by
  `school.py --states <file>`. One ZZS line a run, including strength-weighted work (the able adults' vigour summed) and walk-years (their years walking and carrying, D761). Copy in,
  `-c Release --filter ZzSchool --logger "console;verbosity=detailed"` per arm, delete; `school.py <file>` prints the means.
- `ZzWorkshop.cs` — D678's table for `specs/workshop-and-the-carpenter.md §10`: what a workshop costs a village before any
  cart does anything. The played opening on the shipped config (ZzBase's), seeds 200–299 (`ZZ_SEEDS` narrows; §10 used
  200–254), fifty years; `ZZ_WORKSHOP=1` poses the workshop learned at Year 5, marks one beside the founding and **gives it
  its stone** (no harness village holds any — the quarry is never learned unattended), `ZZ_LOGS=n` sets `logs_per_handcart`,
  `ZZ_MAKES=n` `makes_per_stint`, `ZZ_LABEL` names the arm. One `ZZW` line a run: alive, peak, deaths, the year the workshop
  stood, carts made and held, carpenter seat-years, logs held at 50, logs felled, the house sites' and every site's ticks
  waiting on logs, housed households. Copy in, build **with a check for `0 Error(s)`**, `-c Release --filter ZzWorkshop`,
  delete. ⚠️ Its first arm "ran" against the stale DLL after a build error (a name clash) — D611's trap, again.
- `ZzGenerations.cs` — D719's timing for the house tiers' family-tree gates (`house-tiers.md §4.4`, §10): per valley the first birth of each generation and the first year 15 / 20 / 25 / 30 / 45 are held, over `ZZ_YEARS` (100); `ZZ_FIX=1` for the fixture. ⚠️ Most valleys never reach a 3rd generation (no housing painted). Copy in, `-c Release --filter ZzGenerations`, delete.
- `ZzForesterWinter.cs` — D728's measurement of planting in winter (`forests-and-gathering.md §10`): on a folder of COPIES of Joe's saves (`ZZ_SAVES`), stepped `ZZ_YEARS` (10) one tick at a time, one ZZF line a save: forester's huts with painted ground, saplings planted by season (grass → a *young* sapling, D220; the sweep's seeding counted apart), logs felled, the foresters' ground wooded/young/bare at load and end, forester hand-ticks in winter (at the trees / spare / other), people, starved, cold. ⚠️ Read the season **before** `StepOnce`: a step runs on the clock it starts on. Run the parent's code in a scratch `git worktree add --detach` and the change in the checkout, the same harness file in both (`ZZ_LABEL`). Copy in, `-c Release --filter ZzForesterWinter`, delete.
- `ZzBarley.cs` — D825's measurement for `barley_unlock_forage` (`specs/barley.md §11.2`): forage ever gathered by year —
  one ZZS line a save on a COPY of Joe's saves (`ZZ_SAVES`, read, never stepped: year, alive, forage, wheat reaped, the
  mill known) or one ZZV line a year on seeds 200–219 played from the opening (`ZZ_SEEDS`, `ZZ_YEARS` 30). Copy in,
  `-c Release --filter ZzBarley`, delete.
- `ZzTavern.cs` — D835's measurement for `specs/tavern.md §8.1`: on Joe's saves (`ZZ_SAVES`, a *copy*; the newest
  `.save` of each folder), the adults' walk home → the medoid home (where a tavern would stand), the keeper's walk to the
  nearest warehouse, then `ZZ_YEARS` (4) on: rest spells begun at home a working adult-day (`ZZR`), adult-seasons by
  W2's held weight within and beyond R = 8 / 12 / 16 / 24 (`ZZW`), and each leaver's walk and last eight weights (`ZZL`).
  Copy in, `-c Release --filter ZzTavern`, delete.
- `ZzTavernSave.cs` — D843's diagnosis on one of Joe's saves (`ZZ_SAVE`, a *copy*): each tavern (open, or why shut), each
  villager's walk from home to it and the tavern within reach, then a year stepped — rests begun at home and evenings by
  adult. Copy in, `--filter ZzTavernSave`, delete.
- `ZzLibrary.cs` + `library.py` — D864's measurement for `specs/library-borrowing.md §4`. `Measure`: on Joe's saves (`ZZ_SAVES` a
  copy, the newest per folder, `ZZ_SHARD=k/n`, `ZZ_YEARS` 10) — at load each home's walk to the nearest library and the spare
  beds (ZZA); stepped on, a line a year (ZZY: people, food, nomads, relatives posed, births, deaths by cause), a line a winter of
  firewood on Fall's and Winter's first days (ZZF) and of cold days, goings-in and cold deaths, graduates apart (ZZC), and totals
  (ZZE). `ZZ_ARM=letters` poses a relative (an unmarried adult of 18–30 with `nomads_food_each`) at a spring turn in a home with a
  spare bed, within `ZZ_REACH` tiles of a library (0 = every home), `ZZ_SPREAD` hashed years after it first qualified, once a
  household each `ZZ_GEN` (24) years; `ZZ_FOOD=1` asks the birth gate's food half first; `ZZ_CASCADE=0` bars a home holding a
  relative from writing. `OnTheHarness`: `ZZ_VALLEYS=1`, seeds 200–299 (`ZZ_SEEDS`, `ZZ_ARMS=base,letters`), the nomads
  harness's opening, 50 years, letters from `ZZ_FROM` (15) — one ZZB line a valley. Copy in, build `-c Release` and read `0
  Error(s)`, run with `--no-build --filter "FullyQualifiedName~ZzLibrary.Measure"` (or `.OnTheHarness`), delete.
  `python library.py <logs-folder> base,<arm>,…` prints the saves table; `python library.py <logs-folder> --valleys v1,v2` the
  valleys'. Logs named `<arm>.<shard>.log`.
- `ZzDiet.cs` — D933–D934's measurement for `specs/health.md §4`: what each person ate, read off the meal (arms and larder copied
  before each step; where hunger fell, `FoodToTake` on the copy). `OnSaves` (`ZZ_SAVES` a folder of copies, newest per folder,
  `ZZ_YEARS` 5), `OnEverySave` (`ZZ_ALL`, every save at load: food held and ever made by group), `OnHarness` (`ZZ_HARNESS=1`,
  ZzW5's `every` opening, `ZZ_SEEDS`, `ZZ_YEARS` 50). ZZD/ZZY: groups' shares and per person-year the top group's share; ZZR:
  the spec's rule run (plain at 90 %, +1/−2, told 4, run down 12) — who is told and run down, and which food the plain seasons
  were. ⚠️ Saves from before D933's fix need the knowledge list padded to open. Copy in, `-c Release --filter ZzDiet`, delete.
- `ZzHealth.cs` — D941's measurement for `specs/health.md §4.5`: piece 1 on Joe's saves (`ZZ_SAVES` copies, the newest per folder,
  lived-in only, `ZZ_YEARS` 5) and on the played opening (`ZZ_PLAYED=1`, forage alone, `ZZ_SEEDS`, `ZZ_YEARS` 30), `ZZ_HEALTH=0` the
  off arm. One ZZH line a run: alive, deaths by cause, told, run down ever and at the end, illnesses, who took to bed, bed-days,
  the two notices. `ZzHealthWhy.cs` (`ZZ_WHY=1`) reads each starvation: the state, illness, plain seasons and food at the death.
  Copy in, `-c Release --filter ZzHealth`, delete.
- `ZzFever.cs` — D952's measurement for `specs/health.md §6` (W6 piece 2): a fever laid over the village as `main` plays it (a side
  model, its own seeded generator, never fed back), five shapes at once; a herbalist on visits or vigils, walking the sim's routes from
  the founding site or the best home. `ZZ_SAVES` (copies), `ZZ_PLAYED=1` (forage-only), `ZZ_EVERY=1` (varied); ZZW / ZZH / ZZF lines.
  Copy in, `-c Release --filter ZzFever`, delete.
- `ZzFeverReal.cs` — D958's measurement for `specs/health.md §6.8`: piece 2 with the real code, `ZZ_ARM=off|bare|kept` (fever off;
  on with no hut; on with a hut raised beside the homes' medoid and a hand pinned to it). `ZZ_SAVES` (copies), `ZZ_PLAYED=1`; one ZZR
  line a run — deaths by cause with fever its own, fevers, those tended, remedies made, herbs gathered. Copy in, `-c Release`, delete.
  D959–D960: the hut where a player would put it (among the homes, woods in its ring); `ZZ_PIN=0` hires its keeper as the game does;
  `ZZ_CRISIS=n` moves fever's danger to day n; `ZZ_TRACE=1` adds a ZZT line — the herbalist's state on every tick somebody lies
  fevered and untended. ⚠️ A copy of the repo used for a scratch prototype needs `Kith.sln` in it: `ShippedConfig` finds the
  data by it ("Could not find the repo root").
- `ZzDrought.cs` + `drought.py` — D1008's measurement for `specs/drought.md` (W8 piece 1): on Joe's saves (`ZZ_SAVES` a *copy*,
  the newest per folder or every save with `ZZ_ALL=1`, `ZZ_SHARD=k/n`) a dry year posed from the test side and stepped
  `ZZ_YEARS` on — `ZZ_ARM=base|half|wither|dry`, `ZZ_PCT`, `ZZ_CROP` / `ZZ_FORAGE` / `ZZ_HAY` (the `dry` arm's three swaps),
  `ZZ_RUN` (dry years running), `ZZ_WELL` / `ZZ_BANK` (the reach that waters a tile in `wither`); `ZZ_STATIC=1` reads without
  stepping (ZZS a save, ZZF a field: its size, its cover by one well at its middle at each reach, whether a well fits there);
  `OnEvery` the same on fresh foundings with a farm raised free (`ZZ_EVERY=1`, `ZZ_DRYAT`). Copy in, `-c Release --filter
  ZzDrought --logger "console;verbosity=detailed"`, delete; `drought.py <logs>` sums them against `base`. A whole arm on his 46
  villages runs in about half a minute.
- `ZzFire.cs` + `fire.py` — D1015's measurement for `specs/fire-and-blight.md` (W8 piece 2): on Joe's saves (`ZZ_SAVES` a *copy*,
  the newest of each folder; `ZZ_SHARD=k/n` splits them across processes). `ZZ_STATIC=1` reads without stepping: one ZZT line a
  save (homes, stone homes, buildings that would burn, wells within 4/6/8 of them, food in homes and the fullest store, builders,
  libraries and records, farms by crop, barley learned, crop rotation) and one ZZK line per gap (0 touching, 1, 2): the blocks the
  buildings stand in, what is in the biggest, and what a fire from every hearth would take through its block, with and without a
  well within 6 sparing a building (`ZZ_STONE=1` keeps cottages and manors out). `ZZ_ARM=base|fire|granary|blight|library`,
  stepped `ZZ_YEARS` (3): `fire` at the first day of `ZZ_WHEN` (summer|winter) at a hearth picked by a stable hash of the folder
  name (`ZZ_START=store` the hearth whose block holds the most food), spreading through `ZZ_GAP` (−1 none, 0 touching, 1, 2),
  `ZZ_WELL` sparing, `ZZ_KEEP=1` keeping the contents; `granary` the fullest store alone; `blight` `ZZ_PCT` % of the main crop's
  ripe tiles at the first ripening (`ZZ_RUN`, `ZZ_DRY=1`); `library` the fullest library's records burnt, one day on. A burnt
  building is posed as a ruin: closed, emptied, a repair raised on it (the repair price, no priority). ⚠️ **The hashed pick was
  `string.GetHashCode` at first — randomised per process in .NET, so every run picked a different hearth;** FNV now, and two runs
  are byte-identical. Copy in, `-c Release --filter ZzFire --logger "console;verbosity=detailed"`, delete. An arm on his 44 villages
  in four shards takes about 15 seconds. ⭐ **Arm `real` (D1017, build A built):** the game's own blight, told at the load as the
  real code tells it (`TheCropMostFarmsGrow`; this year's if the crop is still to ripen, else next year's) and left to the sim —
  run it against `base` with `ZZ_NOBLIGHT=1`; one ZZB line a save (crop, barley known, rotation, a dry-year clash, blackened,
  starved, dead, grain, food). ⭐ **Arm `realfire` (D1021, build B built):** the game's own fire — a dry year posed told for the
  coming summer (this year's if its fire day is still to come, else next year's) and left to the sim; pair it with `ZZ_NOFIRE=1`
  (fire off, the same dry year posed). One ZZX line a save (the fire's day, a builder at work then, burnt, scorched, still
  marked, families taken in and still taken in, starved, froze, dead, the dead of a family taken in, food, the moment's words)
  and one ZZS line for each building still marked at the end (what its site still waits for — workers, work, materials owed
  against held). ⚠️ **A copy made with `cp -r` loses the files' times, and the newest of each folder is read by time** — two
  copies of one folder can pick different autosaves, which reads like nondeterminism and is not; `cp -rp`, or copy the times
  across with `touch -r`.
- `ZzFireSave.cs` — D1021's play-save maker: `ZZ_SRC` (a copy of a save in the last days of a winter before a dry year —
  `dry-year-hollowmere`) written as it stands to `ZZ_DST`, and again to `ZZ_DST_WELL` with a well raised the game's own way
  beside the hearth the summer's fire will start at (read off a copy stepped to it); then both proved on the build — the
  warning at the thaw, the hearths at risk, the card's line, the fire, the marks, who was taken in and when all was mended.
  Copy in, run, delete.
- `ZzBlightSave.cs` — D1017's play-save maker: `ZZ_SRC` (a copy of a save) stepped to the last days of an autumn, its first two
  farms set to wheat and barley, a blight due next year and not yet told, written to `ZZ_DST`; then proved on the build — read
  back, the warning at Winter's first day, the cards, and what blackened and stood at the next ripening. Copy in, run, delete.
- `ZzWellReach.cs` — D1094's measurement for Joe's well reach 6 → 12: the newest save of each folder under `ZZ_SAVES` (a copy),
  read at each reach in `ZZ_REACHES` (6,12), never stepped — the field tiles a dry year leaves whole (`IsWatered`) and the
  buildings a fire finds water near (`WhatCouldBurn` / `WaterNear`, by reflection). One ZZR line a save a reach. Copy in,
  `-c Release --filter ZzWellReach`, delete.
- `ZzSeamHolders.cs` — D1094's read of Joe's saves for *"how does a rock seam belong to a forest hut??"*: every save under
  `ZZ_SAVES` (a copy), every workplace but a quarry or a mine holding painted ground on a seam, and how many tiles. Reads, never
  steps. Copy in, `-c Release --filter ZzSeamHolders`, delete.
- `ZzNomadSave.cs` — D1101's labelled save for Joe: opens `ZZ_FROM` (a copy of his save) on today's data, steps it until a band
  knocks (at most 15 years) and writes `ZZ_TO` with his own view section, so he loads a band on the road. Copy in,
  `-c Release --filter ZzNomadSave`, delete.
- `ZzCaravan.cs` — D1103's W11 measurement: on the newest save of each folder under `ZZ_SAVES` (a copy) whose hall stands, the
  cheapest edge to the hall's doorstep, the route's length, cost and days, and what it crosses (trees, fields, paths). Reads, never
  steps; one `ZZC` line a save. Copy in, `-c Release --filter ZzCaravan`, delete.
- `ZzCarterPrice.cs` — D1106's price measurement (`caravan.md §5.5`): every save under `ZZ_SAVES` (a copy) from Year 10 to 40,
  the worth of what the carter would take, in his order. Reads, never steps; one `ZZP` line a save. Copy in,
  `-c Release --filter ZzCarterPrice`, delete.
- `ZzCarterSave.cs` — D1106's labelled save for Joe: opens `ZZ_FROM` (a copy of his save) on today's data, steps it until the
  carter's cart is on the map (at most 25 years) and writes `ZZ_TO` with his own view section; one `ZZT` line with the call, the
  road, the stand and the three wares at their prices. Copy in, `-c Release --filter ZzCarterSave`, delete.
- `ZzKin.cs` — D1131's measurement for `specs/chronicle.md §2.4–§2.5`: the sim keeps no parents, so the harness notes each child's couple from outside as it steps, and reads every new couple against them (`ZZK`: siblings, first cousins, across a generation, unrelated; `ZZKP` each kin couple with the unrelated seekers free that day). `ZZ_SAVES=<a copy>` loads each save and steps `ZZ_YEARS` (60) on, printing what the old-save fill-in would give at the load (`ZZKL`); `ZZ_SEEDS=1,2,…` founds fresh valleys (`ZZ_YEARS` 150). `ZZKI` checks the fill-in against the noted truth. Copy in, `-c Release --filter ZzKin`, delete.
- `ZzSlopes.cs` — D1166's measurement for Joe's Willowdale note 11 (`heights.md §8.3`): `slope_steep_cost_percent` 150 against 250 in
  one build (the key is the arm). `Routes` (shipped and Hilly, `ZZ_SEEDS` 40): 150 seeded routes a valley from the founding plus the
  edge road, one `ZZR` line an arm (steep tiles crossed, tiles walked, walk ticks, the edge road) and the count of routes taking
  another way; `Villages` (`ZZ_YEARS` 50, `ZZ_SEEDS` 30, `Established()`): one `ZZS` line an arm; `OnHisSave` (`ZZ_SAVE`, a COPY):
  the routes from his founding and `ZZ_YEARS` (10) more walked, one `ZZH` line an arm. Copy in, `-c Release --filter ZzSlopes`, delete.
- `ZzLaborersDay.cs` — D1216's measurement for `specs/laborers-day.md §1` (Joe's Willowdale notes round 2, leaks 4–7): `OnSaves`
  (`ZZ_SAVES`, a folder of COPIES, one sub-folder a village; `ZZ_YEARS` 3) and `OnEvery` (the "every" opening, `ZZ_SEEDS`, 30
  years). One `ZZL` line a run — shares of adult time walking, empty, home, clearing, hauling, coats, resting; clearing trips and
  tiles a year, coat trips and how many arrived to none; deaths, the herds, sheep starved, unshorn, the hash — then `ZZH` (the leg
  home by the errand before), `ZZC` (clearing spells' ends, hands on one tile, the limits), `ZZB` (each barn at fall and winter)
  and `ZZW` (the herdsmen's states by season). `ZZ_HERD2=1` gives every barn a second herdsman. The code arms D1216 compared
  were environment variables in a scratch copy of the sim, never committed. Copy in, `-c Release --filter ZzLaborersDay`, delete.
- `ZzPhaseSix.cs` — D1218's audit for Phase 6's exit gate item 2 (`specs/phase-6-golden.md`): every pinned village golden
  replayed exactly as its test builds it (`fixture50`, `shipped50`, both `-noskill`, `farm20`, `phase5`, `departure`, `rundown`,
  `fever`, `beds`, `fetch`, `tavern`, `burying`), its final hash asserted against the test's own constant (read by reflection),
  and what every Phase 6 system did counted along the way — the school, contentment and departures, the diet, fever and the
  herbalist, the infirmary's beds, the well and the river bank, drought, fire, blight, sheep and wool, the carter, the gifts —
  with the year each first turned over. `farm20`, `tavern` and `burying` call the test's private loop by reflection and read the
  end only (`end-only`). `p6` is the pose the golden was measured on: `ZZ_SEEDS` (12345), `ZZ_YEARS` (30),
  `ZZ_SCHOOL=child|0|none`, `ZZ_HUT`, `ZZ_INF=learned|hut|none`, `ZZ_FAR=1` (the second field where no well waters). One `ZZ6`
  line a count. Copy in, `-c Release --filter ZzPhaseSix`, delete.
- `ZzGateWalk.cs` — D1220's walk check for Phase 6's exit gate item 6 (`specs/phase-6-exit-gate.md §8`): every save named in
  `ZZ_SAVES` (a `;`-separated list of COPIES, made with `cp -rp`) opened on this build and stepped `ZZ_YEARS` (2) on, unattended.
  One `ZZG` line an event — the opening (village, day, alive, the next dry and blight years and whether each was told), every
  moment with its marks (the warnings among them), the first fever each winter, `WITHERED` and `BLIGHTED` tile counts at the
  harvest, each `FIRE` (burnt or scorched), and deaths by cause at the end. Used to see each pressure's warning land before
  the pressure on today's build, and to check a labelled save still shows what it was made for before pointing Joe at it
  (D993's fever gate silenced `first-illness`). Copy in, `-c Release --filter ZzGateWalk`, delete.
- `ZzRows.cs` — 7A's generator (D1226–D1228, `specs/rows-into-data.md §4.1`): writes the built-in row lists and numbers named in
  `ZZ_KEYS` (comma-separated, in order) as `data/sim.config.json` text into the file `ZZ_OUT` — one row a line (a column a line
  past 220 characters), every column equal to a fresh row's own default left out but an id and any word — then parses the text
  back with the shipping loader and fails unless every key comes back exactly as built. Nothing is pasted unless it passed.
  `ZZ_FROM=shipped` builds from the shipped file instead of a fresh config — how part 2 wrote goods, buildings and batch
  trades out from the file's own keys before they left it (D1228, §7b).
  Copy in, `--filter ZzRows`, delete.
- `ZzOrchard.cs` — D1235's measurement for `specs/orchards-bees.md §6` (7C): on Joe's saves (`ZZ_SAVES`, a folder of save
  folders, a *copy*; the newest of each), one ZZO0 line a village read without stepping — year, alive, a generation (the mean age
  of a parent at a child's birth), the lifetime food made by good, the drought gate, the years crop rotation and *standing into
  winter* were first known and the first master farmer — then a ZZO line a year for `ZZ_YEARS` (6) stepped on: food made by
  good, eaten, field tiles, whether it was a dry year and the tiles it withered, the ale stored, and the hands by trade (sampled
  daily). Copy in, `-c Release --filter ZzOrchard --logger "console;verbosity=detailed"`, delete; `ZZ_YEARS=0` reads all 85
  saves in about a minute.
- `ZzGarden.cs` — D1241's measurement for `specs/fields-garden.md §6` (7D): on Joe's saves (`ZZ_SAVES`, a folder of save
  folders, a *copy*), the newest save of each read — homes by kind, the fenced yard's tiles per home (since D1243 the yard beyond
  the house, with the whole fence as `fencedMean`: D1241 counted the house in), the forest left, field
  tiles beyond every well's and the river's reach, plain diets — then `ZZ_YEARS` (6) stepped on, a ZZG line a year: food made
  by good, eaten, a dry year and the tiles it withered by crop, and since D1386 its gardens as the autumn ended (homes and beds
  sown, the lift); `ZZ_BEDS` and `ZZ_BED_YIELD` try another garden than the shipped one. Copy in, `-c Release --filter ZzGarden --logger
  "console;verbosity=detailed"`, delete; about four minutes on eight villages.
- `ZzWild.cs` — D1245's measurement for `specs/wild-split.md §6` (7E): on Joe's saves (`ZZ_SAVES`, a *copy*), the newest save of
  each read — the valley's woods split into the deep wood and its edge, the open riverbank and the field margin (ZZW0); each
  lodge's range and hunt's walk by those grounds and its hunt today, with the river and the margins counted in (ZZWL); since
  D1246 the sim's own reading too — `WildGroundAt` within the walk (a wooded tile by the water is the bank), whether trapping is
  known, and the lodge card's sentence (ZZWG) and the forager hut's (ZZWS); each forager's walk (ZZWF); the hunters' years on the
  task and mastery (ZZWH). `ZZ_YEARS` > 0 steps on, a ZZW line a year: food made by good, plain diets. Copy in, `-c Release
  --filter ZzWild --logger "console;verbosity=detailed"`, delete.
- `ZzFarmyard.cs` — D1248's measurement for `specs/farmyard.md §6` (7F): on Joe's saves (`ZZ_SAVES`, a *copy*), the newest save of
  each read — the valley's land by slope and its woods (ZZF0); each barn's kind and head, its pasture by ground (wooded, steep,
  gentle) and what `PastureFor` holds, and within `ZZ_REACH` (12) tiles the wooded and steep land a pasture could take (ZZFB); the
  herdsmen's years on the task and mastery (ZZFH); what the neighbours keep, kind by kind (ZZFN). `ZZ_POSE=<animal id>` (D1249)
  re-picks every standing barn to that kind with 4 head before stepping (ZZFP: what it holds, its winter stock and hay), and
  `ZZ_YEARS` > 0 steps on — a ZZFS line each season's end (each barn's head, hay, who is seated) and a ZZF line a year (food made
  by good). Copy in, `-c Release --filter ZzFarmyard --logger "console;verbosity=detailed"`, delete.
- `ZzKitchen.cs` — D1253's measurement for `specs/kitchen.md §6` (7G): on Joe's saves (`ZZ_SAVES`, a *copy* made with `cp -rp`),
  the newest save of each read — year, alive, the food ever made of each meat, fish and kitchen good, firewood held and short
  (ZZK0); each barn's kind, head and seated (ZZKB); the tavern, mill, bakery and brewery (ZZKW). `ZZ_YEARS` > 0 steps on, a ZZK
  line a year (food made by good, firewood at each season's end). `ZZ_POSE=1` learns the creamery, the smokehouse and the pot and
  raises a creamery and a smokehouse (the test fixture's `RaiseA`), then a ZZKP line a year: cheese and smoked food made, who is
  seated, milk held, the tavern pot's most and what was eaten out of it, the worst firewood shortfall. `ZZ_WHY=1` adds, at each
  season's end, a ZZKD line for each creamery, smokehouse and tavern (seated, wanted, why the batch waits, the milk in the barns
  and the stores), and a ZZKT line a year counting the keepers' ticks by state — how the woodpile (§5.2) and the pot's leg (§5.4)
  were found. Copy in, `-c Release --filter ZzKitchen --logger "console;verbosity=detailed"`, delete.
- `ZzFishF8.cs` — D1304's measurement for `specs/food-in-the-huts.md §5b` (the economy review's F8): one save (`ZZ_SAVE`, a *copy*),
  `ZZ_YEARS` (2) on, `ZZ_NAME` its label; `ZZ_TICKFISH=1` sets every storage building to take fish at load (Joe's own remedy). An
  F8S line at load (fish on the ground, in the stores, in the huts, the limit, why it lies on the ground), F8H per fishing hut, and
  a year: F8Y (caught, the heap start → end and most, the stores, the huts, days at the limit, seats, fisher-ticks with *"The hut is
  full…"* on the card, meat on the ground, food eaten, deaths), F8F (the fishers' ticks by state, `/full` when the next catch would
  not fit) and F8I per smokehouse (idle days and the two commonest reasons). Copy in, `--filter ZzFishF8 --logger
  "console;verbosity=detailed"`, delete.
- `ZzCustoms.cs` — D1324's measurement for `specs/minstrels-and-bonfire.md §6.1`: the villages of `ZZ_PICK` (from a *copy*, `ZZ_SAVES`) stepped
  `ZZ_YEARS` on with the midwinter fire and the minstrel on or off (`ZZ_ON=1|0`), a ZZC line a year (people, masters, deaths, food, wood; the fire's wood,
  who came, who heard; who drew the minstrel, what is hummed; what each trade made) and a ZZS block a song, words and all. `ZZ_HUM=Fisher` hums one trade's tune the
  whole run and `ZZ_FASTER=25` sets how much it helps: a tenth does not show over the wobble between villages. `FullOfSong` (D1326, §6.2): `ZZ_FULL=0,30` makes each full of song that many
  days from the 11th of spring, a ZZF line a village (food held each season's end, meals, deaths). Copy in, `-c Release --filter ZzCustoms --logger
  "console;verbosity=detailed"`, delete.
- `ZzSpring.cs` — D1331's measurement for `specs/minstrels-and-bonfire.md §6.3`: the villages of `ZZ_PICK` (from a *copy*, `ZZ_SAVES`) walked a season
  `ZZ_TIMES` (1,2,3) as fast, every arm full of song, begun on each of `ZZ_STARTS` (days of one spring) and averaged: ZZS a village and arm, ZZT all of them, at
  the season's end and a year on. Copy in, `-c Release --filter ZzSpring --logger "console;verbosity=detailed"`, delete.
- `ZzShort.cs` — D1328's two runs on Joe's Elderwood, from a *copy* (`ZZ_SAVE`, one file; `ZZ_YEARS`). `Arms`: a ZZ line a year (people, builders and farmers
  seated, sites waiting, food, births, tavern) with his trade numbers as they stand (`KEEP`) or a shortage shared, food trades first (`s`), nomads off (`-n`) or on
  (`-N`): `ZZ_ARMS=KEEP-n,s-n,KEEP-N`. (Since D1329 `KEEP` shares it too, in the sim.) `Nights`: who comes to the midwinter fire, night by night, on five nights and on ten. Copy in, `-c Release --filter ZzShort --logger
  "console;verbosity=detailed"`, delete.
- `ZzEggs.cs` — D1323's measurement for `specs/minstrels-and-bonfire.md §3`: how often each trigger thought of for the midwinter fire
  and the minstrel would have happened. Over `ZZ_SAVES` (a *copy*, a folder a save), one valley a seed, the latest year of it. `Read`
  (never stepped) prints ZZE lines a candidate (names that fit, couples, founders' descent, renamed buildings, three of a trade,
  births on winter's middle day, dark houses, the cart, open greens, where a fire could stand, worries held). `Quiet` steps the
  valleys of `ZZ_PICK` (comma-separated) `ZZ_YEARS` on: ZZM a midwinter (firewood, homes short, dark houses' stacks), ZZW a season
  (worries, unsettled), ZZQ the fewest people out at a winter daybreak. `Tell` prints the chronicle and every life, `Draw` the village in
  letters, both of `ZZ_PICK`. ⚠️ The map's corner is `MinX`/`MinY`, not 0: the first run read half of each village and said there
  were no greens. Copy in, `-c Release --filter ZzEggs --logger "console;verbosity=detailed"`, delete.
- `ZzChestGone.cs` — D1384's check, on a *copy* of his saves (`ZZ_SAVES`): a ZZC line a save — whether the load taught the herbalist's hut,
  the buildings gained and lost by it, and two years on, whether it and a save of it are still the same village. Copy in, delete.
- `ZzOrchardYears.cs` — D1381's measurements, on a *copy* of his saves (`ZZ_SAVES`, a folder a save). `Read`: a ZZR line a save, never
  stepped (tick, year, forage ever gathered, foragers, whether the orchard is known). `StepOn`: each save of `ZZ_SAVE_LIST` run on
  unattended to `ZZ_TO_YEAR`, a ZZT line a year. `Keep`: the newest save of each at `ZZ_FORAGE` instead of the shipped number, who keeps the
  orchard and who would wait. `FirstFever`: one save (`ZZ_SAVE`) posed with no hut and no remedy, `ZZ_RUNS` winters, how often a
  first fever comes and kills. Copy in, `-c Release --filter ZzOrchardYears.Read --logger "console;verbosity=detailed"`, delete.
- `ZzBigVillage.cs` + `big_village.sh` — D1399's stress test (`specs/big-village.md §6`): `pose` founds and runs on a village of 50 to 300 people and
  writes a summer and a winter save, `time` times the ticks, saving and loading of any saves by system, `frame` runs the game's own frame sample on one. The
  script copies the harness in and takes it out again. Pose and time are headless; `frame` needs a window, a quiet PC and a private `APPDATA`.
- `ZzYard.cs` — D1398's measurement, on a *copy* of his saves (`ZZ_IN`, a folder of `.save`): eight new families sited one after another in each, a
  line a siting to `ZZ_OUT` (the walk to work and store, tiles of yard, neighbours' tiles reached over, milliseconds, the sentence); `ZZ_MODE` names the
  arm. Four classes to run at once. Copy in, `-c Release --filter ZzYard`, delete.

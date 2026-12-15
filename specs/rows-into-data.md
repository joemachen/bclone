# Spec: 7A — the rows into the data file

**Decision:** D1226 (this document, the claim and Joe's calls). Neighbours: D789 (Phase 7's two steps, Joe's *"All as
recommended"*: **(1) the rows move into the data file**, then the content), `systems-complete.md §4.2` and `§5.2` (the
finding: *"`data/sim.config.json` holds no goods, trades, buildings, skills, techniques, nodes, crops or animals — they are
`SimConfig` defaults; ~60 numbers exist only in code. A modder cannot add a building through the data file today"*),
`phase7-content.md §4` (7A, *"the enabler"*, size L), `buildings-catalog.md`, `jobs-catalog.md`, `goods-catalog.md` (the
rows as rows, D168–D210), `ModdedBuildingTests` (a modder's building at an id the enum has no name for, proven in real JSON).
**Status:** 🔨 **PART 1 BUILT (D1227) on `slice/rows-into-data`, cut from `main` at `bb2e6069`; not merged. ⏸️ JOE'S TWO
CALLS (§7) OPEN — part 2 (§4.2) waits on call 1.** *(Read "WRITTEN (D1226) … Nothing built yet" until D1227.)* Owner: Joe +
Claude Code.

---

## 1. Goal

**Every row the game is made of is written out in `data/sim.config.json`, so a modder reads the catalogue in the file and adds
to it there — and the game plays exactly as it did.** Nothing a player sees changes. What changes is where content lives:
today a modder who wants a twelfth trade or a forty-second building must restate every built-in row from memory of the C#,
because a list given in the file replaces the built-in one whole and the file holds none of them (`ModdedBuildingTests`
types all 22 trades by hand to add one). After 7A they copy a row that is already there.

It is also what makes Phase 7's packs cheap: 7B's chapel, 7C's orchard and every pack after are rows in the file and their
art, not a hand-written chain (`phase7-content.md §4`).

**Serves:** DESIGN §3 (*data-driven from day one; a first-class modding API*) and §1.6 (one place per number, readable).

## 2. What is in code today (read at `bb2e6069`)

| List | Key | Rows | Built from |
|---|---|---|---|
| Goods | `goods` | 22 | literals **and 22 keys** (`tool_uses`, `coat_winters`, `food_per_meal`, …) |
| Buildings | `buildings` | 41 (ids 0–42; 14 retired) | literals **and ~165 keys** (`bakery_logs`, `well_stone`, …), then wear (`building_wears_in_years` ×3, `stone_house_lasts_percent`) and fire (by id) laid over every row |
| Batch trades | `batch_trades` | 5 | literals **and 21 keys** (`grind_ticks`, `wheat_per_grind`, …) |
| Trades | `jobs` | 22 | literals |
| Skills | `skills` | 21 | literals |
| Techniques | `techniques` | 13 | literals |
| Tech map nodes · trunks | `tech_nodes` · `tech_trunks` | 25 · 11 | literals (`TechTree.Default*`) |
| Crops · animals | `crops` · `animals` | 2 · 2 | literals |
| Neighbours · the carter | `neighbours` · `carter_wares`, `carter_takes` | 3 · 4 wares, 12 goods taken | literals |
| Names | `household_names`, `town_names`, `seed_words`, `first_name_prefixes`, `first_name_suffixes` | — | literals |

**Already in the file:** `contentment_causes`, `contentment_comforts`, `founding_trades` — the shape this spec copies.

**The code-only numbers:** 54 scalar keys `SimConfig` declares and the file does not hold (the review counted ~60 by hand).
**26 of them price a building row** (`fishing_hut_logs`, `library_stone`, `town_hall_work_ticks`, `hunting_radius`, …) and go
with the buildings (§4.2); **28 are numbers the sim reads in its own right** (`fish_yield`, `meat_yield`, `literacy_years`,
`mastery_years`, `winter_buffer_percent`, `birth_interval_years`, `seeded_rhythm`, …). **Two of those 28 are read by
nothing** — `sharing_need_percent` and `sharing_keep_percent`, named for the sharing policies D30 deleted; D73 replaced the
one rule that read the first, and their comments still say otherwise. They are deleted, not written (CLAUDE.md: dead code
goes). **The other 26 go into the file in part 1.** `village_name` stays out: it is null on purpose until the new-game screen
names a village (D477).

## 3. What 7A does not do

- **`JobKind` and `BuildingKind` stay, as names for the built-in ids.** DESIGN §4's *"stop being C# enums and become rows"*
  is already true where it matters: every row is keyed by a number, the enum is an alias for the built-in ones, and a
  modder's building at an id the enum cannot name is raised, staffed and stored in by real JSON (`ModdedBuildingTests`,
  `ModdedJobTests`, `ModdedGoodTests`). Turning the hundreds of `BuildingKind.X` behaviours in the sim into data would be
  new *behaviour* for modders, a different and much larger job, and not D789's step (1).
- **A modder's row reuses a built-in behaviour** — a store, a workplace of a trade, a batch trade's shape. That is what it
  does today; 7A puts the rows where they can be read, it does not add behaviours.
- **`new_game_options`** stays in code: it is the new-game screen's own layout, and the file's comment at `river_course`
  already says a list there replaces it whole.
- **No number changes.** A value that looks wrong is written out as it is and noted, never fixed in this slice.

## 4. The design

### 4.1 Part 1 — the lists nothing prices, and the code-only numbers (choice-independent; built first)

1. **The 26 code-only numbers** go into the file at their C# values, grouped by system under a short comment each, at the
   foot of the catalogue section (*"Numbers that lived only in code until 7A"*). *(Planned beside each system's keys; one
   section at the foot reads better for a modder looking for what 7A added, and the comments name the system.)*
2. **The literal lists** — trades, skills, techniques, tech nodes and trunks, crops, animals, neighbours, the carter's wares
   and takes, and the five name lists — are written out in full, one row a line where it fits, each list under a short
   comment naming its spec and the rule a modder must keep (*ids are never renumbered; a retired id is never reissued; a
   list given here is the whole list*).
3. **Written by a generator, never by hand** (`tools/harness/ZzRows.cs`): it serialises each built-in list with the loader's
   own options, leaves out every column equal to a fresh row's own default (so a row reads as what is particular about it),
   and the result is parsed back and compared before it is pasted. A hand-typed catalogue of 150 rows is how D48–D50 happened.

### 4.2 Part 2 — goods, buildings and batch trades (⏸️ waits on call 1)

These three are **priced**: their built-in rows are computed from keys, so writing them out raises the question of where a
number lives once it is in a row (§7, call 1). In the recommended shape:

- Each row in the file carries **every number it has** — a building's logs, stone, build time, seats, store room, wear
  years, whether it burns; a good's uses and nourishment; a batch trade's input, output and time — written out from the
  shipped file's own keys, so the shipped rows are exactly what the game built from them before.
- **The keys that only priced a row leave the file** (about 100: `bakery_logs`, `well_stone`, `grind_ticks`; the 26
  code-only ones that price a building never enter it). In C# they stay, pricing the built-in rows the tests' village uses (§4.3).
- **A key the sim also reads in its own right** (a granary's room, a tool's uses, the market's seats — about 40) is **read
  from the row instead**, everywhere, so the file never holds two numbers for one thing. Where that is not yet possible the
  key stays and a guard (§6) fails the day the row and the key disagree.

### 4.3 Where the built-in rows live (decided here, not a call — Joe may overrule)

**The built-in rows stay in C#**, as the tests' village (`VillageFixtures`) and the fallback for a file that leaves a list
out. That is how the fixture has always worked (METHODOLOGY §3: the fixture derives its numbers, the file is typed), and
deleting them would make every test read the shipped file and move every fixture golden — weeks, for nothing a player sees.
**The cost is two copies of the catalogue**, and a guard keeps them one: the shipped lists have the same ids, names and
order as the built-in ones, and the literal lists are equal outright (§6). A pack adds its row in both, and the guard says
so the day it forgets.

## 5. Edge cases

- **A row type that does not round-trip** (a computed property, a reference-equal array, an enum written as a number): the
  generator's parse-back catches it before anything is pasted; fixed in the generator, never by hand-editing the output.
- **`ShippedConfig.Load() with { SomePriceKey = … }`** in a test or the harness stops steering a shipped row once the row is
  in the file (part 2). Every such use is found by grep before part 2 lands and moved to the row; today there is one
  (`BarnStoreCap`).
- **The new-game screen** serialises the whole config and overrides keys (D477): its rows touch only map keys (river,
  forest, hills, seams, nomads), none a row reads — checked, and a test says so.
- **A save** holds the world, not the config's rows: loading an older save on the new file changes nothing.
- **The file's size:** about 2,500 lines today, perhaps 3,500 after. Comments stay short; the specs hold the reasons.

## 6. How it is tested

- **No golden moves.** The goldens grep (479 lines at `bb2e6069`) is identical before and after. The fixture's goldens read
  C#, which part 1 does not touch; the shipped goldens (`shipped50`, Phase 5's and Phase 6's, health, tavern, contentment,
  the herbalist, the infirmary) read the file, and are the proof that the rows in it are the rows the game built.
- **`ShippedRowsTests` (new)** — the file and the built-ins are one catalogue: every literal list in the file equals the
  built-in list (compared as JSON, since rows hold arrays); every priced list has the built-in ids, names and order; every
  code-only number is in the file. Red-checked (D326): a row edited in the file, a row dropped, a key removed.
- **Part 2 only:** the shipped rows equal the rows the old keys built, proven once at the move by the generator, and a guard
  for any key left beside its row.
- The four checks (CLAUDE.md), `check_habits.py` and `prove_open_archive.py`.

## 7. ⏸️ Joe's calls — in plain words

**Nothing you see in the game changes with either answer.** Both are about what the data file looks like to you and to a
modder.

**Call 1 — once a building is written out in the file, where does its price live?**
- **(a) ⭐ Recommended: in the building's own row.** The file gets one line a building — its logs, stone, build time, seats,
  how long it lasts, whether it burns. To make the bakery cheaper you edit the bakery's line. The hundred or so separate
  price numbers (`bakery_logs`, `well_stone`, …) leave the file, so each number is in one place. Goods and the batch trades
  the same way.
- **(b) Not yet:** move only the lists nothing prices now (trades, skills, techniques, the tech map, crops, animals,
  neighbours, the carter), and leave buildings, goods and batch trades built from their price numbers until 7H re-prices
  every building anyway. Quicker, but a modder still cannot see the buildings in the file — and 7B's chapel is a building.

**Call 2 — how long buildings last.** Today three numbers set how many years every timber building takes to wear, fail and
fall, and a fourth makes stone houses last longer; turning one ages them all.
- **(a) ⭐ Recommended: each building says its own years,** written out from today's numbers. A modder sees how long their
  building lasts in its row; making *everything* wear faster means editing each row.
- **(b) Keep the three numbers** as what a building gets when its row says nothing. One knob stays, but a building's wear is
  then not in its row.

## 7a. Part 1 — as built (D1227)

- **In the file:** a new section at its foot, *THE CATALOGUE*: trades (22, hiring order), skills (21), techniques (13), the Lore
  tree's trunks (11) and nodes (25), crops (2), animals (2), neighbours (3), the carter's wares (4) and takes (12), the five name
  lists (60 households, 12 towns, 100 seed words, 99 + 99 name parts), then the 26 numbers. +494 lines; the old closing comment
  on the name lists (*"Joe's lists are the defaults in SimConfig … an array here replaces one wholesale"*) replaced by the lists.
- **Written by `tools/harness/ZzRows.cs`** and parsed back by the loader, all 41 keys compared whole before pasting. Its one
  correction while written: stripping every column equal to a fresh row's own dropped the forager's `"id": 0`, the first
  neighbour's `"direction": "Upriver"` and foraging's `"grown_by": "Forager"` — true but unreadable; an id and any word (string
  or enum) are kept now.
- **`sharing_need_percent` and `sharing_keep_percent` deleted** with their validation; `LabourQuota.VillageIsShortOfFood`'s doc
  comment (which still said it read the first) and `StorageTests`' remark annotated.
- **`ShippedRowsTests`** (17 cases): every key `SimConfig` reads is in the file but for a named list (two for good, the rest
  part 2's), that list holds only keys the sim reads and the file lacks, and each of the 15 literal lists equals its built-in.
  **Red-checked, 7 of 7:** a skill renamed in the file and a crop dropped (the loader refuses the file — all 15 list cases red);
  a skill's line edited (`skills` red); a town name dropped (`town_names` red); a number dropped from the file (the first
  test red); a key left out that the file holds (the second red); a built-in trade's words edited in C# (`jobs` red).

## 8. Definition of Done

1. This spec current; its status true.
2. Part 1 and (after call 1) part 2 in the file; `ShippedRowsTests` red-checked and green.
3. No golden moved (the grep identical), or each move explained and proven by ablation.
4. The four checks green; the docs checks green.
5. DESIGN §4, §6 and §7, HANDOFF and `systems-complete.md §4.2` say where the rows are.

# Handoff — Kith

> **What this file is (D1069).** Three things, short enough to read whole: **the traps that still bite**, one line each with
> the number of the entry that paid for it; **⏸️ OPEN, AND JOE'S TO CALL** — his list, live; and **🅿️ ART** — the art lane's
> files and where it stands. Where the project is: `DESIGN.md §6`. Why: `DESIGN.md §7` and `docs/decisions/`.
>
> ⭐ **The trap list moved verbatim to `docs/traps-archive.md` at Joe's word** (D1069, 2026-12-05, to *"May the HANDOFF trap
> list move verbatim to an archive, with a short digest left in its place?"*: *"Yes, archive the traps"*) — 12,629 lines:
> every trap a session paid for, with the banners and sections they sat among, in their old order. Nothing in it is reworded or
> dropped (`tools/docs/prove_archive.py`). Before you touch a system, grep the archive for it as you would §7:
> `grep -n "fixture" docs/traps-archive.md`.
>
> ⛔ **Neither the digest nor the archive is a to-do list, and neither is ever "resolved" or rewritten** (CLAUDE.md). A new trap
> is **one line here, under its lane, with its number**; its full account goes in that §7 entry. Lines merged at Joe's
> word are kept word for word in `docs/digest-archive.md` (D1205, proven by `tools/docs/prove_open_archive.py`).
>
> ⭐ **STANDING RULE, BOTH LANES — THE PLAY FOLDER MOVES AFTER EVERY MERGE INTO `main`** (A549, 2026-12-20; Joe, *"Yes, every
> merge"*, to *"Should the play folder move automatically after every future merge?"*). Whoever merges into `main` moves
> `D:\Projects\bclone-play` straight after, without asking him again: detached at `main`'s tip, built, imported headless, its
> probe run, the new stray `.cs.uid` files removed, his saves and `settings.json` checked untouched. ⛔ **A push still needs his
> word each time.** ⛔ **Never while his game is running:** look for a running Godot first and again before the import; never
> close his game — tell him, and move it when he is out.

## ⛔ The traps that still bite — the digest (D1069)

**The four checks and the build**
- `dotnet build Kith.sln` does not compile the game: build `src/Kith.Game` and **read** its output — it warns, it never fails (D11, D160).
- After a failed build the old DLL runs: a harness, a mutant or a probe reports the code before your edit; and putting a mutant's source back does not put its build back: rebuild before the next check — the view before the clean probe, or it runs the last mutant's DLL and reads ❌ (D498, D522, D611, D971; `chronicle`, D1150).
- An art merge's new pictures read ⛔ in the probe until this folder imports them; `run.bat` never imports (D796, D830, D1023, A125).
- No `done.` means a headless Godot is still running; a Godot without `--headless` may be Joe's game — read its command line before killing (D540, D606, A191).
- Every windowed Godot a session opens gets `--screen 1` (A193).
- The suite's clock is the machine's as well as the code's: compare runs back to back before chasing it (D417, D426, D962).
- A commit that runs only its own tests can ship a red: adding a saved field, run `SaveLoadTests` with them (D1059); a commit that changes words runs the classes that read them — the golden classes are not the suite, and a sentence change ran them green and broke two older tests elsewhere that posed the same state (D1167); a rule that reshapes the plate or validates the building rows moves tests no slice filter names — `HealthTests`' plate, `ModdedBuildingTests`' modded rows: run the suite before committing one (D1186).
- `$GODOT` is empty in a fresh bash; set it (D633).
- The probe's exit leaks (36 ObjectDB, text and font RIDs) are `main`'s too: probe an exported copy of `main` before calling a leak yours (D1106).

**Red-checks**
- A mutant that does not compile scores zero, silently: `if (false)` (CS0162) and an unused parameter (IDE0060) fail the build here (D420, D804, D836).
- A runner that cannot read the test names scores every mutant green: `dotnet test -v q`, stdout only, `shell=True` on Windows (D801, D868, D1026, D1064).
- A runner killed by a timeout leaves its mutant in the source: run it in the background; `git diff --stat` after every restore (D793, A246).
- Taking out a private method's only call fails the build on IDE0051, as dead code: break inside the method instead, on a condition the compiler cannot fold (D1344).
- A mutant that rewrites an argument must change its value: `edgesToo: false` replaced with an expression that is always false is no mutant, and scores a zero that says nothing. Read the new text's value before counting the red (D1345).
- Restore by reverse replacement, with anchors unique both ways — never `git checkout`, never the first match: a replacement text not unique in its file makes the restore's count check refuse and leave the mutant in the source — check the count after every runner (D707–D710, D1011, A272, D1180).
- A guard that scores zero is kept and the zero written down; a crashed mutant is not a red (D326, D657, D686).
- A mutant gated on `Seed == 12345UL` is no mutant: the Phase 0 fixtures' seed **is** 12345 — gate on a seed no fixture uses (D1242).
- A mutant with an empty side cannot be put back by reverse replacement or swapped back by counting it: "" matches everywhere — mutate inside a line and give every mutant marker text (D1123, D1198).
- A reverse `sed` reads a mutant's `/*` or `*` as a pattern and puts nothing back, silently: swap the text literally, line-checked, and compare the diff's checksum with the one taken before (D1193).

**Goldens, guards and fixtures**
- A list written in the data file replaces the built-in whole, and C# keeps the built-in copy for the tests' village: a row added, edited or dropped in one and not the other is red in `ShippedRowsTests` — change both; and a key added to `SimConfig` goes in the file too, or on that test's named list with its reason (D1227).
- Since D1228 a good, a building and a batch trade are changed in their row in the data file: `Shipped with { SomePriceKey = … }` steers no shipped row now — pose the row (`SimConfig.WithBuilding`); and a price key must never again be read in its own right by the sim or the view (read `RowOf(kind)`, the good's or the batch's row), which no test can see (D1228).
- A companion golden hides behind its first: the second test fails only once the first is fixed (D537, D736, D825).
- A moved golden is proven by ablation — the change taken out gives the old hash back exactly; two changes in one slice can move one golden in two steps: ablate each on its own commit, not only the switch (D804, D1066, D1106).
- A golden is the last tick's snapshot: it cannot vouch for a field that is 0 there, or for what its run never built (D642, D804).
- Pose the state the rule needs, at the tick it is asked: the systems see the tick before it advances, and a fresh world's first ticks are a rest (D574, D700, D758, D964).
- An id appended to an enum takes the modded tests' id, silently — grep the tests for `"id": <n>` first (D836, D957, D1042: the ninth time).
- A test of one effect switches the others off; a pressure whose answer the player builds kills the fixture, which never builds it (D806, D955).
- A building given in a test is not a building raised (D867); a no-house pose is a death test (D808).
- A test that empties a larder counts the emergency restock, not the errand (D1066).
- A guard needs what it guards in its fixture: a young played valley buries nobody in twenty years, so a guard that counts deaths poses one (D1123); a guard that some kind of villager never does a thing needs one there — the founding has no child, so "never a child" refused nobody (D1115, as D326's library).
- Water is drawn at two places with four states: the river bank is `WalkingToTheRiver` / `DrawingAtTheRiver`, never `DrawingWater` — a counter of the well's states alone read every pinned village's water as nothing (D1218).
- A guard on a field two paths set stays green with one knocked out: `TendedBy` is the herbalist's id for another's fever and the patient's own for a self-dose — count the path you guard (D1218).
- A school marked and raised seats no teacher until the Teacher job has a limit: a pose that wants a teacher sets `SetJobLimit(JobKind.Teacher, …)` as a player would (D1218).
- A red-check runner reads each guard's own words in the output and catches every build error, `IDE` as well as `CS`: a mutant that leaves a private method unused fails the build on `IDE0051`, no test runs, and a runner watching only `CS` prints a zero; a coverage test with one assert a guard hides every guard behind the first that fails — read them all, then fail (D1218).
- `EverySavedFieldComesBackAsItWas` compares types too: a field saved as an empty `List` loads as an empty array and fails — keep empty as `Array.Empty` where it is set (D1223).
- `Household.FencedTiles` is the whole plot, the house's own tiles too: a yard is the fence less `PlotFor(...).House` — D1241 measured yards with the house in (D1243).
- A technique added needs a shelf in the great library: its `shelves` in the data file and the C# copy, and `ModdedBuildingTests`' two JSON copies, or every test that loads the shipped config refuses (D1246).
- A suite's failures are listed from the `Failed` lines whole: a theory's case is named `(shipped: True, …)`, with spaces, and a `\S+` match dropped three theories from the first count; and a file's second golden shows only once its first is re-taken — count again after (D1246).
- A guard that two runs must differ is a hairline when mastery's speed is what differs: a share of ticks rounded down bites only when somebody's share takes a whole tick off a short action — the fifty years' guard first parted in year 20–25, then 50–55 after a content pack, and went green-to-red with nothing broken (D1246).
- A good known from the sim's state rather than a building's flag needs the view's daily latch (wool's way, `_woolKnown`, `_wildHad`): the lists are redrawn only when a flag flips, so the kind stays hidden until something else is learned — and the probe's *all learned* pose sets the view's flags, not the sim's state (D1247).
- A starting limit is hashed state: a new good's limit set at the founding moves every golden whose village never holds it — hold it back to the day the good is first had, as the orchard's, rye's, the garden's and the eggs' are (`FirstOfTheFarmyard`; D1249 moved two goldens with the eggs' 1,000 before it did).
- A barn's buffer holds a few culls (`RoomForTheCull`): a test that kills a herd down in a row empties the store between kills, as the carrier would, or the cull refuses and the loop stops short (D1249).
- A neighbour's `makes_herds` on the overland town is a dead row: it sends no boat, and beasts come only by boat (D1046) — 7F's spec gave it pigs until the build read the rule (D1249).
- An ablation run that is killed leaves its edit in place: the ablating script keeps an on-disk copy of every file before it edits, and a run is never stopped mid-way without putting the copy back and `git diff`ing — D1249 found the data file still ablated, and a test host left running held the DLL (D1249).
- A new `animals` row owes a picture too: the probe's `ui icons:` checks `beasts/<name>` for every kind (A418's trading post Beasts tab) — put it on `ArtAwaited` with the goods, or the merged tree's probe goes ⛔ (D1250).
- A harness picks a village's newest save by the file's time: copy save folders with `cp -rp` — a plain `cp -r` stamps them alike, and two runs of one pose loaded Y91 and Y93 (D1251).
- `FoodReachesTheTableTests.ALaborer` has four hands in its village: asking for a fifth throws, which reads as a red the rule never earned — count the fixture's hands before trusting a first red (D1251).
- A technique posed `Known` in a test is forgotten by the next tick's knowledge pass unless somebody alive holds it: pose it every tick, as `BlightTests` does — 7G's better-mill test read 20 flour, not 24, and looked like a bug in the yield until it did (D1253).
- A red-check script that puts the source back by substituting the mutant's text needs that text unique: D1253's mutant was a bare `)`, 189 in the file, the restore wrote nothing and the next two mutants ran on top of it — restore each file from a copy taken before, and hash the sim's files before and after the run (D1253).
- A guard that reads a wood's NET count is fooled by regrowth: home paint stops trees regrowing, so a hut's ground on the founders' paint kept every felled tile bare, and once work paint cleared that paint three trees felled and three regrown read as none felled — count the trees felled, tick by tick (D1365).
- `FarmFixtures.StepToTheStartOf(season)` returns at once when the world is already in that season: from a spring founding, step to summer first to reach the next spring — 7H's mason's-yard test read no spring at all until it did (D1255).
- A test that poses `ParentIds` by hand must call `World.NoteTheChild(child)`: the children-of index is kept where a birth happens, and `ChildrenOf` (aunts, uncles, grandchildren) never sees a posed parent otherwise (D1372).
- A pairing in a fresh test valley waits, silently, without land: `Pair` throws `NoRoomToBuildException` with no painted ground and no empty house, so the pair you posed stays apart and the next rule takes one of them — give the pair an empty house (D1372).

**Measuring, and Joe's saves**
- A harness is not a player: measure with his saves and his hands, and follow one good to where it stops (D447, D643, D1044).
- A day is four ticks and a tile about a tick; a year is 480 ticks on the shipped config, not the class default's 240 (D427, D594, D851, D952).
- A result on one valley is a coin; a reshuffle is a free sample (D470–D473, D543, D644).
- Read his save before building his fix, a tick at a time — "blinking" on screen can be the sim (D1022, D1066).
- Copy his saves with `cp -rp`: the harness reads the newest of each folder by time (D1021).
- A labelled save made before a gate changed can stop showing what it was made for: `first-illness` sits under D993's 15-person fever gate and shows nothing — step a save with `tools/harness/ZzGateWalk.cs` before pointing Joe at it (D1220).
- A brief's cause, a filed finding or a named mover is a hypothesis: measure the premise (D414, D452–D457, D614, D682).
- "All fine" is a verdict on what was looked at: grep his game log (not `godot.log`) for what the walk reached (D747, D773).
- `string.GetHashCode` is randomised per process (D1015); a counter keyed on "first seen alive" re-counts the dead (D864, D1061).
- Time a player's act against the clock it runs at (D1050).
- His saves are gzip JSON (`gzip.open`, never `json.load` on the file) and a `run_*.log` is UTF-16 (`iconv` before grep); his game log is in the play folder's `src/Kith.Game/logs/` (D1133).
- A checklist line that names an autosave is spent once he walks it: loading one writes the village he leaves into that folder's autosaves and quitting writes again — one Run C rewrote all three of Ashbourne's (D1224). Name labelled saves, or hand him a copy.

**The sim**
- An errand that does not set its state inherits the last one's walk; a claim is dropped when the errand is broken off; a state fix follows the errand past its arrival (D768, D771, D961).
- An arrival that decides again can recurse without a tick passing (D1065); an idle filler that decides again every few ticks wins every errand before the job (D1060).
- A new trade or building touches every hand-typed catalogue — the quota, the allocator, the names (D279, D755).
- A new good is known from the founding unless something says otherwise; a good known from the sim's state needs its own refresh (D825, D1043).
- A rule asked of the anchor tile is a rule about one tile (D496, D701).
- One non-food good in a granary's `StoredBy` halves every granary's food room (D838).
- A shape rebuilt per stroke is rebuilt per frame while the mouse is held (D760; CLAUDE.md's per-tick rule).
- `SimWorld` and `BehaviorSystem` live in 84 partial files by system: find a member by grep, never by the file a spec names; prove a move with `tools/split` (D1086–D1087).
- Painted ground is not a claim: a seam is held only by the building that works it — ask `IsFace`, never the owner alone (D1095).
- A sentence about a tile that the sim's state can change belongs to the sim: the view's terrain arms were blind to blight (D1096).
- `Mark` refuses a town hall while a founder lives (W13's `WhyNotYet`): a test posing a hall in a young valley sets `SaidTheFoundersAreGone` (D1123).
- A guard that steps less time than its event takes cannot fail: pose the timing, then red-check it (D1101).
- A one-seed pacing floor goes red on drift: before moving a floor, measure several seeds with the change off and on (D1101).
- An array sized by an enum and hashed densely moves every golden when the enum grows: the carter's record moved three at W12 with nothing changed — hash by index, sparsely (D1115).
- `StandsOn` is "blocks a walker" and `SomethingStandsAt` is "taken ground": since D1116 a well's ring is the second and not the first — ask the second (regrowth's question) for anything built, grown, planted or worked: painted work ground can lie under a building, and a test's seat was held open for years by grass under its own roof that nobody could reach (D1116, D1127).
- What the sim decides afresh each year (who is old) cannot be worked out for a past year: count it as it happens, with its own *since*, and chart a day nobody counted as a gap, never a zero (D1127).
- A forester plants on his work ground under any building, unseen; refusing it everywhere moved two goldens — only the fountain's square refuses it, the rest is Joe's call (D1116).
- A harness that finishes a building at once skips the builders' clearing: clear its ground in the harness, or trees stand on it (D1116).
- A price on the village's only fire is a death, not a slower build: D213 lets the builders pass a site waiting on what no store holds, so a stone price on the woodcutter's hut froze Thornfield — measure any new price on the opening with no rock painted (D1133–D1134).
- The labour pass fills a seat only on its cadence (15 days) or a cue — a death (D47), the player's numbers (D396), a building that has just stood (D1134): a new kind of empty seat needs its own cue (D1134).
- Placement refuses a building ON a yard and nothing BESIDE one; D604's ring round a well is asked only of a yard marked after it — the fountain's square asks it the other way round since D1117 (D1117).
- Nobody leaves home but by pairing, and a partner is for life: two unpaired siblings always share a roof — read the structure before calling a gap; D865's "siblings can pair" was never possible (D1131).
- A statistic saved only when set cannot tell an older save from "none" by its own absent key: give the world a `since` key and read *older* from that, never from a villager (`chronicle`, D1138).
- A posed villager carries no food: stepped to the year's turn it starves (day 11) — call the pass under test once, don't step to it (D1141).
- `BeforeTheRecords` is `ulong.MaxValue`: the earliest of all, though the largest number — an "earliest wins" compare (`NoteRaised`) must keep it, or the next day's look writes a standing building's year over it (D1142).
- D387's birth gate counts food where it comes into being (the cull, the catch), not where it is eaten: an endless buffer's pile counted as harvest though nobody ate it, so capping a producer can close the gate on an old save while the village eats its hoard (D1187); and draining the hoard faster does not reopen it — counted as made years ago and only as eaten now, births pause until it is gone: read the gate's years on an eight-year run, not only the barn (D1189).
- A household starving in some arms and not others is not chaos, nor "pre-existing", until the before-build has run as long on the same save: Willowdale's starved only on the slice, Ashbourne's on both (D1187 called it old from Ashbourne alone; D1188).
- A food rule can freeze an unplayed village: read the `every` seeds' cold deaths and the alive count, not only plain diets — the evened larder cut 108 alive to 55 and nothing on the saves said so (D1188).
- A household starving beside stocked stores: ask who holds its one-fetcher claim (D372), not only why the fetch fails — a two-year-old on the emergency restock kept two adults home for 66 ticks and the house starved (D1189).
- An errand with a shared target and no claim is a stampede: 36 laborers walked to one painted tile, 48 of 57 coat trips a year found the coats gone; D370's positional claim (state + errand tile, read once a choice) answers any of them (D1216).
- A claim that lets each hand go alone needs the limit to hold their armful too: one hand a tile overshot 800 logs to 1,201, and counting a tile's honest yield (12) still emptied a small village's hearths; one hand a site's tile sent every hand to four marked sites and the stall guard went red — measure on the `every` seeds and `ShippedConfigTests`, not only his saves (D1216).
- Anything a mark does on the player's behalf must be undone where the mark is undone: a site called off left its D100 clearing (a standing order, D127, retired only on completion) felling that patch forever, and spent its gift (D1223).
- A click that only sets a flag the sim reads next tick does nothing while paused and lags up to a tick and a half running: answer it in the call (D1223).
- An orchard is a farmer's workplace raised as one (`RaisedAs`): every `Kind == JobKind.Farmer` reads it too — the plough on painting, the dry year's and blight's card lines, the farm card, demolition's un-ploughing (which grubs every tree): ask `IsOrchard` wherever a field is meant (D1236).
- An orchard's ground is never tilled: `SimWorld.Plough` asks, and every plough goes through it (the brush, a felled tree, a pulled seedling). A new door that tills a farm's ground must call `Plough`, or it tills orchard turf (D1237).
- A view probe cannot raise a building or set a latch: `Complete`, `OrchardLearned`'s setter and `RaisedAs` are the sim's internals, seen by the tests only — pose a `Workplace` into a copy read back from a save (the workplace finders are linear scans, so it is found) and hand the map the copy (D1240).
- A trade's walk must be in a state the tick's switch has a case for — one without falls to `Decide` every tick; the priest walks as `WalkingToTheService`, so a test counting churchgoers leaves the priest out (D1231).
- Only food made from what was not food is recorded as produced (bread from flour, cheese from milk): a smoked kill was counted when it came in, so recording it again shows the ledger food from nothing; and a non-food good made out of food (7G's first-drafted `hot meal`) takes it out by a door the ledger cannot see (D1253).
- A laid good that is not food (7G's milk) changed what `Lays` meant to the view: `FarmBeastOf` read any layer as a hen and drew the cattle as hens — a hen is a layer whose good is gathered (`laid_work` empty); grep every reader of a column whose meaning a pack widens (D1253).
- A fixture's `Store.Add` puts any good in any store, so a test can pass on a granary holding firewood no real granary takes: 7G's smokehouse passed every test and never lit on Joe's saves (fish lives in granaries, firewood never). A batch whose input is in a store that can never keep firewood takes its firing from the nearest woodpile (D1253) — measure a new batch trade on his saves before believing its tests.
- A villager's walk is asked again every tick from its state's own case: a fetching state that sends them back through the whole day's choice is turned back the tick after it sets out whenever a higher choice is open — 7G's keeper set out for the pot and went for ale instead, two years running on Elderwood. A leg once begun keeps its target in its own case (the grave's, the fountain's, the pot's since D1253).
- *Both in one store* is met by luck when the input is carried to the nearest pile and nothing carries the firing after it: 7H's kiln idled in three villages of five beside 300 clay while every test passed on a fixture that put both in one store (7G's trap a second time) — a row may fetch its firing from the woodpile (`firing_from_the_woodpile`, D1255); the forge still asks both.
- A site of a repair's shape that waits blocks the season's own repair on that building (`RaiseARepairIfNoneFor` asks `RepairSiteAt`): a roofing waiting on slate nobody made would have let a house wear to a ruin under a card that said it was being roofed — anything raised in a repair's shape must give way or finish (D1255).
- A good *learned* is not a good *made*: a stand-in price keyed on `KnowsOf` flips the day a latch fires by itself (the mason's yard, the first spring a quarry stands) with no maker standing, and every house rebuild then waited on cut stone — key a price on a standing, open maker (`AMakerStands`, D1255).
- A new gate in `WhyNotYet` reaches every reader of `IsUnlocked`, not only the build bar: the housing brush and the chapel's *Rebuild as a church* read it, so 7H's materials gate on the manor hid *Build homes as* and failed five house-tier tests — a building the village raises by itself is never gated on what it is built of (D1255).
- `LoadMaterials` ends Idle, so a loaded builder meets every errand of the house on the next decision: Evley took a site's logs home on her family's food fetch — a load fetched for a site goes there first, `TryCarryToTheSite` (D1264).
- A site's `NextMaterialWanted` counts what was delivered, never what is in somebody's arms: two builders on one site fetched the same 22 logs — a builder's fetch asks `NextMaterialOwed` / `StillOwed` (D1264).
- A count back-filled at load when its key is absent is written always, nought too: the absent key is how an older save is told, and an omitted nought would back-fill a new save (`stone_ever_laid`, D1266).
- A guard posed on one seed wears away unseen until a fair change tips it: the tavern's seed 9 went 1/12 → 6/13 → 12/15 before anybody looked — when a seed guard fails, measure it across seeds before calling the change wrong (D1264–D1267).
- Python's text mode on Windows writes CRLF into this repo's LF files, and Git Bash's `grep`/`sed` here do not see the CRs: the docs checkers read raw and lost their headings — count and strip `\r\n` on bytes, in Python (D1268).
- A roof laid is no longer a roof that never burns: `RoofAt is not null` says only that one was laid — ask `RoofNeverBurnsAt` for fire and `RoofLastsAt` for wear, as the good's row says (D1274: tiles burn and wear slowly, slate never burns).
- `LogVillager` checks the level only after its message is built: a `$"…"` passed to it is paid with nobody listening — guard it as a `Log` is; `LoggingTests.EveryDebugLineIsGuarded` fails either unguarded (D1282).
- Time a slow sim before indexing a review's guess: the code review named four loops for the 2× slowdown, and a timer on every method found 85 % of behaviour in a fifth (`KnowsOf` under a market's plan) — and a property given a backing field renames its field in `SaveLoadTests.Fields` (D1284).
- A tooltip set at build on a tool-bar strip button is blanked by the bar's relight every frame it is not in hand: keep its words in `_restingTips`, or it reads nothing (D1286).
- A card's title label is a display copy: the rename field must start from `Card.Named`, never `Title.Text` — it commits on focus loss, so a capitalised label would rename the building by a click elsewhere (D1290).
- Test a harness "noise" verdict before writing it: nudge two unrelated numbers and rerun — Ashbourne's barley fell with the mill's counter flag in every run, and an hour went on calling it chance (D1292).
- A save keeps its own stock limits: a `starting_stock_limits` change reaches new games only — measure it on a save by posing the limit, not by loading it (D1292).
- `git mv` stages at once: commit anything else after it — a claim, a record — and the move rides along, however carefully the rest is staged by name. Claim first, then move (D1294).
- A trade's name is its icon's file name (`UiIcons.Find("trades", NameOf(kind))`): renaming a trade means renaming `textures/ui/icons/trades/<name>.png` and re-importing, or the probe reads *"no file for trades/…"* (D1294).
- A red-check mutant that removes a parameter's only use does not build (IDE0060 is an error here), and the test run then reports the old DLL: rerun it as a mutant that builds — ask the same call a wrong question — and count only that (D1296).
- The chapel and village tests run on `VillageFixtures.Village`, which starts from `SimConfig`'s built-in defaults, not `data/sim.config.json`: a change to a shipped number needs a `ShippedConfig.Load()` line of its own, or its red scores zero (D806's trap, paid again at D1298).
- Before a red-check's mutant goes in, count its *new* text too: a mutant whose new text already stands elsewhere in the file is restored there as well, by the reverse edit — D1300's red 3 turned a `};` into its old line and the next three reds ran on a build that failed, the probe reading the old DLL. Make the new text unique, or refuse it.
- A test that a hut "was carried in" passes on anyone's carrying: a hut over half full is swollen, and laborers carry a swollen buffer (D1184). Assert the worker's own state or card, not the stores' total — D1304's red 4 scored zero until the test said the fisher never stood down waiting. And a fixture's day is a few ticks: size a test's loop in fractions of `TicksPerYear`.
- The suite runs in Release (D1309): a `dotnet test --no-build` after it needs `-c Release` too, or it runs the last Debug DLL — and a red-check script that builds one configuration and tests the other scores the old code.
- A rule that a tile is "reached" asked of the cost field knows nothing of a fence not yet raised: a pasture gate's outside tile must be reached with the pasture's tiles closed — and closed tiles, not trial walls round them, or the sweep keeps the walled pasture as the village's piece (D1334).
- A C# default is read by every config that leaves the key out — the modded test configs name no calendar, so a default must fit the built-in fifteen-day season, not the shipped thirty: a default changed with the data runs `ModdedBuildingTests` too (D1335).
- `ShippedConfig.Established()`'s village has no laborer: every hand has a trade. A test of a laborer's errand frees them (each job's limit at 0) or it proves nothing (D1344).
- Cattle are animal 0, and a barn keeping cattle has `HerdKind` null, the same as a barn never picked. A test that a barn is spoken for must use cattle, or it passes on the kind alone and never reaches the check it means to test (D1345).
- A rule that moves where houses stand moves every unattended village: when guards that never mentioned houses go red, ask what the rule took from the village before re-posing one — in the test villages founded with their buildings, the founders' houses, refused the forester's wood, stood at the edge and eleven went red (D1355).
- A golden's premise drawn from the RNG (*a fever comes in two winters*) is lost to any change upstream: pose it, never re-seed until it holds (D1355).
- A row that leaves a column out takes its type's default — cattle had no `trade_worth` and were worth `AnimalRow`'s 300, not the 100 every other beast row names. Read "today's number" from the loaded config, never from the rows you can see (D1360).
- A trade worth is kept in hundredths of `trade_worth` (D1076): anything the player reads goes through `SimWorld.SayWorth`, and the probe's posed trade rows are hundredths too — its *"1,000"* cow was 10 of Joe's (D1369).
- `PartnerId` is the last partner, living or dead, since D1372: the widowed who pair again keep the first in `FormerPartners`, and the dead keep `PartnerId` on the living — a test of "each other's partner" reads `FormerPartners` too. A leaver is not a death: widowed needs the partner's `DiedAtTick` (D1372).
- An unattended century reshuffles under any new rule that pairs or moves people: the shipped four-buildings guard read 3 froze from two remarriages 50 years before — measure with the rule off before calling it the rule's, then pose the guard with it off (D993, D1372).
- The suite-skip diff (CLAUDE.md, D846) takes `'src/Kith.Game/*.cs'` since D1378: four test files read the view's code, and an art commit that skipped under the old list turned CI on `main` red for four pushes — quote the pathspec, git's `*` crosses folders (D1378)
- Merging a slice into `main` while `main` is checked out nowhere: merge in a scratch worktree on `main`, then switch the main checkout back. `prove_open_archive` on the merge before it is committed reads only `main`'s history and faults on the slice's sweep — commit the merge, then prove (D1376)
- Two lanes may sweep the ⏸️ list at the same base REV on their own branches; `prove_open_archive` proves every commit that changed a REV's markers since D1375 — before it, the first sweep alone was read and the merge faulted (D1375)
- A labelled copy of Joe's save autosaves into the village's own folder (`Main.FolderFor`: name and seed), not the copy's — playing it rotates his real autosaves out: back his folder up first, outside `saves/`, and make folders under `%APPDATA%` from his terminal, never this app (D1375)
- A painted icon is found by its name's slug, and the sim's word is not always the painting's: `Season.Fall` slugs to `fall`, the file is `autumn.png`, and the season icon vanished every autumn — map the name in the view, never rename the art lane's file (D1374)
- A child out with a parent stands a third of a tile beside them, off any centre: a guard that every villager at rest stands on a tile centre leaves `TaggingAlong` out (D1373, `AStaircaseIsPulledTaut`)
- A posed child with both `ParentIds` goes out with either parent — the partner works too; read `child.TagAlongWith`, never the parent you posed (D1373)
- Children out with parents move every long unattended village: guards of other systems are posed with `TagAlongAge = int.MaxValue` (D955's rule) — the copse ring and the four buildings went red (D1373)
- D1372's facts break old chronicle assumptions only when a trajectory surfaces them: a founder may have a `PairedAtTick`, a partner's may be the second marriage's, and an older save's fill-in must not guess for a moved orphan or a remarried roof (D1373)

**The view**
- Lore has three pixels of height spare at the dial's 150 % since 7C (1178×608 drawn at 80 % in a 1078×489 room): a third child under one parent stacks a row and fails `tech tree:` — hang a node under a lone child, or rethink a lane (D1236).
- The view's known-goods callback answered every crop by `_barleyKnown`: a crop learned another way needs its own arm, or it is offered with barley — the probe's `spoilers:` line catches it only if its "all learned" pose sets the new flag too (D1236).
- A probe line that throws — a `First` on what a mutant left empty — never reaches `done.`, and the headless Godot runs on until killed: a probe looks things up with `FirstOrDefault` and reports a fault (`chronicle`, D1150).
- The game cannot set `Villager.Generation` (an internal setter): a probe's posed people are all generation 1, so a tree laid by generation alone draws them in one row — the village tree puts a child one row below its parents at least (`chronicle`, D1154).
- By the probe's late lines its valley has emptied (16 villagers, none alive at `village tree:`, and no workplace standing by the card lines): a line that reads the live village must not assume anyone living — pose a workplace card's subject on a copy read back from a save, marking a site when there is no workplace at all (`chronicle`, D1154; D1173).
- A probe click after a re-lay must find its target again: opening a knot widens its line and moves the knot (`chronicle`, D1154).
- A click faked in a windowed capture reached the map by `GetViewport().PushInput(event, true)` with the position in the viewport's own units (`GetGlobalTransformWithCanvas()`); `Input.ParseInputEvent` at the control's global position, and `PushInput` without `true`, both missed it under the window's content scale (`chronicle`, D1146).
- A focused Godot button fires on a key's release, and a clicked button keeps the keyboard: every bar button needs `FocusMode.None` (Space, D706), and a button that opens a question lets go with `ReleaseFocus()` before asking, or the Enter that answers presses it again on its release (D1198).
- A windowed look reads the player's own settings file: blank `_settingsPath` in the hook before touching a fold, or the look rewrites his layout (D1169).
- A feature that adds saved, hashed state to every building is a slice of its own: spec it inside a fix slice, build it outside one — the building history stopped at its spec (D1168).
- A slope's cost moves no golden here: the pinned villages walk only flat and gentle ground round the founding — measure a slope change on seeds and his save, not by watching the hashes (D1166).
- A chip that acts on something on the map is pressed by the player who cannot find it there: it brings the camera first — Tobin and the bands were greeted unseen (D1165).
- "Within reach" is a second question: ask whether the village holds any of it at all first, or the sentence sends him measuring distances to nothing — the bakery before the first mill (D1164).
- The centre rule is not the drawn edge: a keep-off rule against a building asks its rectangle (`ABuildingReachesInto`), not `StandsOn` — the Frosts' fence ran a third of a tile under market 1's off-grid wall (D1163).
- What's here reads one layer a line: a tile with a new layer over it (a laid road over the wear it keeps) needs its own sentence and the old line taken off — gravel said "packed trail" (D1162).
- A good no store building takes is set down by any hauler and never tidied (`HasAShelf` passes it): give it its keeper's own errand — the founders' remedies lay by a warehouse forty years (D1161).
- Two buildings on one view latch go wrong the day the sim unlocks one alone: the barn read the post's latch, and the carter's barn never reached the bar — give each gate its own latch from `IsUnlocked` (D1160).
- A pose turned 0.6/0.8 is too near flat to tell a turned shape from an unturned one: the click's mutant that ignored the turn scored zero until the probe posed a square turn — pose 90° when the turn is what is guarded (D1270).
- The post window's lines are indexed by goods id (`w.Keep[(int)Goods.Firewood]`, `OrderFacts`): lay a list out in another order, keep the lines in id order — the probe's `post:` went ❌ on the groups' order. And the probe's founding has no granary or warehouse, only the cart: pose a card on what is there (D1272).
- A probe line that drives a control by its field passes for a control nobody can see: ask `IsVisibleInTree()` and its place under the bar first — the nomads box was off the screen for five days, its line green (D1158).
- A list capped in pixels cuts a row in half and reads as clipped, not scrolled: cap it in whole rows, measured from the rows' own minimum — a card's name buttons are taller than the people list's `RowSize * 1.45` a row, and the window cut the mill's one name in half in his Year-55 village (D1091, D1174).
- The hall's records are saved and not hashed: a feature that makes the sim read one hashes that part in the same commit — Remove reading where a technique was worked out moved five goldens (D1179).
- A burnt building is the same object reopened, not a new one: anything kept on a workplace that a fire should end is cleared at `BurnDown` by hand (D1178).
- A C#-scripted `Resource` is held, never loaded and dropped; a fresh wrapper per call races the finalizer (D746, A151).
- A window's title is its key in the player's settings file (D815).
- Someone gone from the sim is skipped by every `Alive` loop in the view (D809).
- A villager's state is not what they are doing on screen, and their map point is not their feet (A132, A413).
- A window opened at a fixed spot and not docked is never clamped on screen: place it with `WhollyOnScreen` at its measured width (D1083).
- A card filled every tick is a first frame every frame: refill on a change of words, never the tick, and lay a new flow row out before measuring (D1097).
- A mark the sim lays and the view never draws is invisible to a play: give every new mark a drawing, a stand-in at least, in the slice that lays it (D1107).
- Anything the view moves along `RouteFrom` goes through `SmoothedPath`: the route is four-connected, and tile centre to tile centre is a staircase (D1107).
- A stand-in drawn in its own idiom over the watercolour reads louder than no stand-in: draw it as the map already draws its kin (D1108).
- Before keying a view rebuild on a sim counter, grep who moves it: `Wheel` moved `PathWear.Generation` a tile a tick (D1109).
- A look change goes back to Joe only after this session has seen it in a window on a copy of his save (D1107–D1109: three trips).
- A card's button the reset hides and the writer shows loses every click, the refresh landing between press and release: forget the offer, show on a change — and a probe that calls the opener never clicks; drive a real press in a window (D1124, after D947).
- Anything the zone trace reads from the ground needs its place in `RetraceTheGround` too, or a felling leaves the map lying: the probe's `ground re-trace:` line compares it with a whole trace (D1193).
- The watercolour binds the valley's colour as it stands (`TextureAsBound`), uploaded only when asked: its shader samples it only left of `split_u`, never set in play — a binding that samples it asks `Texture` (D1193).
- At 20× the people's 27 ms was the painting, not the placing: count the paintings a frame before believing a cache keeps up (D1193).
- A box built before the floaters draws under them; Move's question did from D947: `MoveToFront()` when it opens (D1198).
- `BridgeCrossings` is the sim's to set: a probe learns stone on a copy read back from a save and hands the map the copy with `Present` (D1198, D1173).
- Lore lays a lane's chains side by side, so a node's second child branches its lane into a new row — and at the dial's 150 % Lore stands within 3 px of its 80 % floor (608 tall of 611): a node that branches a lane fails `tech tree:`; put it where a lane has width (D1211).
- Lore is at its floor at the dial's 150 %: a node on a new trunk adds a lane and fails the probe's `tech tree:` line (7G's two took it to 708 high against 611) — root a new node on an existing lane, which widens it instead (D1253).
- A rule that turns a click into no change must still answer it: D1256 made Empty with nothing to carry out mean *closed*, and on a store already closed `SetStocking` returned `Fine` with no word — Joe's *"clicking empty doesnt have any effect"*. Return the reason as the verdict's warning; the card and the map tool both say it (D1258).
- A store can hold a good its kind never keeps — the founders' chest (remedies) rides in the cart, a hut's good — so `Store.Held` is not *what can be carried out*: ask `StoreBuilding.Cargo`. Counting `Held` held Joe's cart *being emptied* for years and refused its demolition; the clearing armful took every good, and set the chest on the ground (D1161, D1256). And the store card asked `CanEverHold` before what was held, so it hid the one row inside.
- The shipped Lore nodes are the data file's `tech_nodes`, not `TechTree.DefaultNodes()`: a node changed in the C# copy alone leaves the game and the probe as they were (and `ShippedRowsTests` red) — 7H's fold of the clay pit into the kiln's chip ran a probe and half a suite on the C# copy before it was seen (D1255). And a new root on a lane costs a column: two roots on *Fire and materials* took Lore to 1354 wide against the 150 % floor's 1078.
- A wrapped label (`Caption` wraps) in a window never yet shown has no width and measures a letter a line — 728 tall for one line: a height fitted from `GetCombinedMinimumSize` must not stand on one (D1260).
- An `Auto` ScrollContainer asks its own laid-out size whether to count its bar, and before a layout pass that size is stale: a card would not shrink, folded windows kept their height, a panel grew 4 px. Disabled while it fits, ShowAlways past it (D1262).
- A rule that runs every frame undoes a drag a step at a time, and the clamp it is blamed on is innocent: log where the panel rests after each step (D1312).
- A mutant run in a scratch copy that does not compile probes the last good build and reads all green: stop on the build's own word (D1312).
- One kept slot asked by two owners at one place is no cache: each throws the other out every frame, and the crossfade drew both. Count the layings on a paused redraw: it must be 0 (D1313).
- A diff that compares what a thing IS, not what it is DRAWN AS, repaints the same bytes: sown, ripe and bare fields are all grass to the ground's picture (D1313).
- `StandingGeneration` moves for the site chooser's trial houses; a view that keeps a picture keys on `SettledStandingGeneration` (D1313).
- While a picture is open (`VillageMap.APicture`) draw only with the pen: anything else drawn then lands under it (D1313).
- The last dry year is `DryYearToldFor` until the next is told; the chronicle's `HardYears` is never read by the sim (D1314).
- A dry summer with no builder at work has no fire: a pose that wants one pins a builder (D1314).
- A probe that asks only that pictures DIFFER passes with half of each left off: ask that its own colours are on it (D1318).
- A map's corner is `Map.MinX`/`MinY`, not 0: a scan from 0 reads half the village and reports nothing there (D1323).
- Tests read `data/` from the repo as they run: an edit there mid-suite spoils the run, and it must be begun again (D1324).
- A trade's stroke made faster does not show in what a village makes: limits, seasons and walks set that. Measure it over several villages before promising it (D1324).
- `DrawFireQuad` takes tiles, not pixels: given pixels it covers the village and no probe line sees it (D1324).
- A windowed look on a copy of his save still writes his own `settings.json` (opening Lore does): copy it first and compare after (D1324).
- The player's trade numbers can add up past the able adults: seats then go to the smallest number first, and the biggest trades (farmers, builders) stand empty with nothing said (D1328).
- That shortage is shared in `LabourQuota.WithTheShortageShared` since D1329, food trades first: a new trade needs its place in `GivesUpFirst`, or it never gives up a hand (`EveryTradeHasItsPlace`).
- A tick of walking can be two ticks' worth (D1331, `SimWorld.WalkingPace`) and go round a corner: read `LongestStride` for how far a move may be, and `TurnsOnTheTickJustTaken` for the way, each end and turn put through `AtTheDoor`.
- A barn's drawn beast is homed on the sim's `HerdHomeTile`, where the herdsman tends it: keep a beast off its fence by its wander, never by moving its home (D1351).
- A pasture's teal outline is traced tighter than its painted rail: a beast past the teal line can be inside the fence. Measure against the drawn rail (`SmoothedAround` of the trace) before calling a beast outside (D1351).
- A window's title lives in strings the compiler cannot see — the probe's column order, What's here's raise list, the floaters' list: taking a window out, grep its title as well as its field. Its key stays in the player's `settings.json`, carried and ignored (D1379).

**Git, the two lanes and the docs**
- The other lane can move `main` under an uncommitted merge: read `main`'s tip at the merge (D861, D1027).
- Two lanes' halves can each pass alone and disagree once merged (D1062).
- Compare against a commit with `git diff <sha> HEAD`, never `git checkout <sha>` (D796); never `;` between an edit script and `git add` (D795).
- A deletion in the shared folder may be Joe's own; stage by name (D743).
- An archived §7 entry is never annotated — `prove_archive.py` holds it byte for byte: record the overturn in the new entry and the live docs (D1232).
- An `.import` Godot rewrote with LF: list with `git status --porcelain`, delete, then check out (A233, A385).
- Say Joe's short answer back before building on it (D860).
- `HANDOFF.md` is upper case; a Linux cloud session is case-sensitive (D481).
- A decision number in a comment is a claim about the log — grep it (D653); a status line rots at the merge (D640).
- An archived §7 entry cannot take an inline *(void — …)*: `prove_archive.py` checks it byte for byte — the correction goes in the new entry and on the live line (D1131).
- A finished ⏸️ item often keeps a stale ⏸️ in its own words: "nothing open left" found 13 of 125; the habit check also fails one that opens ✅ and says pushed — something still open opens ⏸️ (D1202).
- `progress-archive.md` must end with the D1069 §6 body: a new archived piece goes before its marker, never after (D1202).
- A digest line is a summary written for the digest and is copied nowhere else: before merging one away, give it a verbatim home — `docs/digest-archive.md` (D1205).
- A "no lesson lost" guard that asks whether any line cites an old line's number scores zero when another line cites it too: ask the line that took its place (D1205).
- A ⏸️ sweep and an in-place edit of the list go in two commits: `prove_open_archive.py` reads HANDOFF at the commit that first wrote the sweep's markers, and an item edited there is neither kept nor archived (D1282).
- An archived ⏸️ piece runs to the next marker: a blank line written before a new marker becomes the end of the piece above, and `prove_open_archive.py` calls that piece changed (D1368).

**Scripts on Windows**
- A heredoc eats `\n` and backslashes: write edit scripts to a file, run `python -X utf8 -I`, count every anchor; Windows paths as raw strings (D538, D577, D632, A267, A277).
- `open('w')` truncates before it rejects; Python's text mode rewrites line endings — `newline=''` (D686, D692).
- A doc script's placeholder is a token no doc contains, filled in the new text only (A163).
- A script that changes tracked files to try something retries its restore and confirms it with `git diff --quiet`: Windows refused one write back of `DESIGN.md` and left the test in the tree (D1075).
- Under `re.I`, `(?<!not )pushed|PUSHED` matches "not pushed": the second branch has no lookbehind — one branch, with the flag (D1202).
- `Path.write_text` on Windows writes `\r\n`: a doc edited with it no longer matches `check_habits.py`'s anchors — read and write bytes (A492).
- Backticks inside a double-quoted bash string run as commands: a Python one-liner writing `slice/...` into a doc ate them — anything with a backtick goes in a script file (D1371).
- A sentence that names a building asks first whether the village can build it (`IsUnlocked`, `KnowsOf`): *known since* for one rule (the fever's grace) is not *can be built* (D1381).
- The engine's own tooltip wraps nothing and ignores the UI size: words longer than a phrase go through `_MakeCustomTooltip` (`GoodsWords.Slip`), and a tooltip is composed in `_GetTooltip`, never per frame (D1383).
- A thing learned when something is *gone* is asked where it can go (a taking, a death, a departure, a pull-down) and once at the load, so old saves catch up and a reloaded village stays the one that ran on (D1384).
- Something kept that must be in no total, nobody's food and safe from fire or a pull-down is a count of the world's with a keeper, never goods in a larder, which a family eats from and a fire empties (D1385).
- A test that empties something with `while (Take())` hangs for ever on the very break it is there to catch: count the takes; and give every mutant a time limit that kills the whole process tree (D1385).
- A number read live against a plan laid out once a year mixes the old plan and the new number for a season: four beds dug at 12 were lifted at 24 each. Test it by saving under the old number and loading under the new (D1386).
- A barn, a market and a trading post are two records on one ground, a store and a workplace: anything done to one is done to both, or a move takes the store and leaves the workplace standing (D1387).
- A tile the player pointed at is any tile of the building: what is filed under a building's own tile (a roof, a scorch) is looked up by `StandingPlaceAt`, never by the tile pointed at (D1388).
- A building of two records is renamed, moved and mended through one method that takes both; a card holds one of them (D1389).
- An article is written by `WithArticle` or `FillIn` and never by hand: *"a {name}"* is right until somebody names a thing *insulated* (D1390).
- A bridge's ground is the tiles under its line, and its deck hangs over the ones beside: what must stay clear of it asks the ring, not the line (D1391).
- What is derived from the ground (a door) moves with it; what is drawn once from it (a roof) must be kept, or it moves too (D1392).
- A new field on a world class goes into `SaveLoadTests.Fields` in the same commit: only `EveryFieldIsSavedOrNamed` says so, and a filtered run does not run it (D1392).
- The river has two banks, its tiles' and its drawn one: what is painted on the ground by the water is cut at `DrawnBank`, never at the edge of a tile (D1394).

**The art lane**
- Shoot anything that moves in Godot's movie mode, a fixed step a frame (A130); the game autosaves into the copy you render from (A139).
- Judge a painting in the game under the watercolour, never on a sheet; two renders at "the same zoom" can differ (A142, A162).
- A mesh handed to `CanvasItemAddMesh` must outlive the draw (A261).
- A new probe line in the art lane rides on an existing line's return; a missing line is a crash, never a pass (A159).
- The band is *waiting* the tick its leader is in; the rest file in for a few ticks more — film or check after (A424).
- A probe line's name may be the other lane's already: grep the probe's output for it before naming yours (A429).
- The main checkout may hold an open slice at an art merge: never switch it — with `main` an ancestor of `art`, `git commit-tree art^{tree} -p main -p art`, then `git update-ref refs/heads/main <new> <old>` (A420).
- A mark on the ground drawn over the map (a line on the canvas) reads as rails and lies over the tree crowns; it belongs in the ground's own field and shader (D1107, A432).
- A windowed film that saves a PNG every other frame runs at a few frames a second while the sim keeps real time: count ticks between shots, not frames (A432).
- A polygon with a point twice fails Godot's triangulation on some frames only, and the probe draws nothing: keep a windowed film's full log and grep it for `ERROR` (A433).
- After a headless `--import` the rewritten `.import` files show `M` with an empty diff, and `git checkout` alone leaves them so: delete them, then `git checkout` (A433).
- A texture drawn inside an open pen picture lands under every pen stroke in it, earlier and later: `PenGivesWay()` first (A550).
- A mock's sizes are not the build's: measure each painting against the drawn one it replaces by the same box at the same zoom — the mock's deer was 1.4 × (A552).
- A mock laid on a finished screenshot skips the game's grade: a painting on the fields' layer shows cooler and greyer (ploughed 168,139,102 → 147,140,109); measure the grade on a painting already there and warm the new one by its inverse (A554).
- Before building an "under the trees" fix, read the draw order: the pasture fence was already drawn with the ground, under the painted canopy — only the mock, laid on a screenshot, needed the crowns put back (A555).
- The fields' layer draws behind the map: the work ground's wash (#4a9ba8 at 0.16) lies over every field and floor — undo it exactly, (painted − wash × 0.16) / 0.84, not by a fitted multiply, which turned grey stone beige (A556).
- In `ground.jsx` a rod thicker than a few pixels is a filled ribbon (`put`), not a pen line: the pen draws far thinner than its width argument (A557).
- A loaded save opens paused: anything on the people's clock stands still in a film until the speed is set (A436).
- Photoshop stalls on a hidden "maximum number of patterns" box after `lib.jsx`'s `loadPatterns()` has run a few times: script calls answer `RPC_E_SERVERCALL_RETRYLATER` while `Documents.Count` answers — dismiss it, run with `loadPatterns()` off (A439).
- A share of ticks (15% of a sail) is never exact in floats: a probe compares its ends with a tolerance, never `== 0` (A439).
- An audit's "stand-in" may be a note that outlived its call: grep the log for the value before repainting it (A442).
- A mutant that moves a threshold the function's own clamp already covers is equivalent and scores zero: break the slope, not the guard (A442).
- In the art worktree `git diff main art` fails *ambiguous argument*: a folder there is named `art` — spell it `refs/heads/art` (A494).
- A roof piece's part name may be another building's already (the school's yard bell is `bell`): grep the parts before a rule keys on one (A493).
- A trade's colour reaches a figure through `Pigment`, its value floored at 0.5: a figure meant to be dark needs its own cloth, set after the trade's (A493).
- Settings has no watercolour tick since D995: the painted look is always on in the game — never send Joe to a setting for it (A441).
- An inventory row can be wrong where its source comment was: read the piece's own art spec's status before mocking it again — the infirmary's beds had been in since A367 (A445).
- A headless `--import` in the art worktree also writes a `.uid` beside every script and shader that lacks one: delete the untracked `.uid`s with the rewritten `.import`s before staging (A448).
- The main checkout may have `main` itself checked out at an art merge: `update-ref` then leaves its files a commit behind, the merge's paths staged as reverts — confirm they equal the old `main`, then `git checkout HEAD --` on those paths (A449).
- `FindChildren("*", nameof(MyControl))` finds nothing for a C# class: its type is the engine's (`Control`) — walk `GetChildren()` and use `OfType<MyControl>()` in a probe (A450).
- `--screen 1` falls back to the main monitor when Godot finds one screen (`Index p_screen = 1 is out of bounds`): say so, never claim the second monitor (A452).
- The probe's world is at tick 0: a band posed waiting there stands at the road's edge, not the camp — measure anything over them against the figures as drawn (A453).
- A zone outline's staircase may not be a shared edge at all: dump the quarter-tiles' owners from the save before fixing the seam (A454).
- `Mathf.Cos(Mathf.Pi / 2)` is −4·10⁻⁸ in float: a facing read at exactly end-on comes out negative, mirrors the figure and makes a false 0.6 width step — snap the dust to nought; and the probe draws no frames, so a pose turned frame by frame is read only after `SettleTobin` (A459).
- The view sees a kept tick one tick late (the sim counts its tick after its systems run): a picture timed off `ReachedAt` or `GreetedAt` starts from the tick after, or it opens part-way and jumps (A457).
- The painted canopy is over everyone, Tobin and every greeting bubble too; his track is cut a tile wide and a grown crown reaches ≈ 1.6 tiles off its tile, so a road through woods is roofed (A462).
- Stills stepped with the game paused freeze whatever runs on frames — Tobin's turn held him side-on: film a moving pose at speed (A462).
- Paving is painted only inside the painted path, and the path is the network's thinned centre lines: anything kept a tile at a time and drawn through the path field must be joined to it, not masked by it — laid tiles off a line were grass (A463).
- A `ShaderMaterial` keeps a value set on a uniform the shader no longer declares: reading it back does not prove the uniform — check `GetShaderUniformList()` too (A463).
- Paving only inside the thinned lanes is Joe's rule, not a fault: a laid tile drawn as grass means the brush let it be laid off a line — ask him before "fixing" a drawing to match the data; A463 did, and was undone (A464).
- A scratch switch that puts back an old draw order must also stop the new call: unguarded, the "before" frame drew the bubble twice and matched the "after" — diff the two shots before believing either (A465).
- No probe draws a frame (D340): a draw-order change is guarded by its rule only — removing the call itself scores zero; the film on a copy of his save is the proof (A465).
- A painted texture with hairline rays shrinks to a speck at a map's size: judge a glint at the size it is drawn, in the game, and paint its rays several pixels wide at the frame's scale (A468).
- A scratch `override.cfg` (`config/custom_user_dir_name`) in `src/Kith.Game` moves every save and autosave of a windowed run off Joe's folder — check `OS.GetUserDataDir()` in the run's log, and delete the file before committing (A468).
- A probe's "not on the unmarked one" half must ask a *standing* building: the probe's running village has only a site, which fails most checks for being a site, so the guard scored zero until it asked a plain posed copy (A468).
- A screenshot is in the window's pixels, not the map's: the UI size scales the canvas (1.8× on his 2560-wide screen) — log `GetViewport().GetFinalTransform() * (GetGlobalTransformWithCanvas() * point)` for where a thing lands in a capture (A473).
- A headless `--import` can segfault before writing a new picture's `.import`: run it again before suspecting the picture; then set `mipmaps/generate=true` in the new `.import` and import once more (A473).
- A road (or anything faded in on the game's clock) changed in the same frame a scratch rig steps the sim is baked after the step and stays at fade 0 while the copy is paused: step again in a later frame before shooting (A481).
- A `YardKit` draws in tiles and the cache's frame has ppt 1: pieces drawn on their own (a picture, not a roof) take their scale from the draw's transform only — scaling them by ppt again fills the screen with one blanket (A484).
- A red-check mutates the worktree's own files: a scratch copy taken from them while it runs may carry a mutant — copy after it ends and `cmp` the copy (A486).
- `prove_open_archive.py` reads the working tree for a sweep not yet in `HEAD`'s history: mid-merge it can fault on an item the other lane archived — commit the merge, then prove (A487).
- A windowed render at `--fixed-fps 30` on a copy of a save is byte-identical run to run: a 0 px before/after diff is a verdict once a mutant has gone red through the same rig (A489).
- Deleting a shader branch moves the night probe's count of `night_of(` uses; and a uniform it alone read stays bound and probed by the map (`WatercolourUniforms`) — grep both before calling a shader edit inert (A489).
- Photoshop's JavaScript (ExtendScript) is ES3: no `Array.map` or `forEach` — a script that uses one fails at that line only when run (*"half(...).map is not a function"*); loop by hand (A496).
- After a headless `--import`, `git diff --name-only` lists none of the rewritten `.import`s (their diff is empty) though `git status` marks them `M`: list them with `git status --porcelain` before deleting and checking out (A497).
- A render rig's film of anything on the people's clock must press the strip's `1×` button: the save opens paused and the pause button only toggles back to paused (A497).
- A crop painting not yet imported draws the flat fill without a word (`ResourceLoader.Exists` is false): a scratch game copy needs its new pictures' `.import`s and their `.godot/imported` files before a field is judged in the window (A500).
- A crop's parched look follows `DryYearNow` — the sim's clock and its dry year — not the season a rig shows: set `NextDryYear` and `DryYearToldFor` to this year to see it (A500).
- A headless `--import` in a scratch copy can segfault on the fonts before it reaches a new picture: import in the worktree and copy the `.import`s and their imported files across (A500).
- Comparing carried pictures: the whole pixels let a good drawn in another's shape in its own colour pass; the alpha is the body's outline for anything held in front (nuts, roots and produce one shape); an exact match of the good's own pixels breaks on soft edges in another colour — diff against the empty-handed figure and measure the overlap with a tolerance (A503).
- The art worktree's `.cs` files are CRLF on disk: a mutant script's `\n` anchors match none of them — write anchors in the file's own line endings, and give a reverse anchor its own uniqueness check, or a restore halts part-way with mutants still in; a deleting mutant has no reverse anchor — put it back by hand and prove every file by its md5 (A503).
- `PersonPainter` shades every colour it is given (linen comes out near 177,160,147): a probe looking for a colour exactly finds none — count light or dark pixels against the same figure without the thing (A506).
- A barn's yard strip runs its long way across the barn (`YardShort` is the full run): a piece placed down the strip's "long" lands beside the hay rick, small and hidden — place it at the strip's far end, `l.P(0, ±0.6)`, and see it in the window (A506).
- The Beasts tab found a kind's picture by its plural while the files are by name: cattle and sheep are spelled alike in both, so it showed only with 7F's kinds — test a lookup by name with a kind whose plural differs (A506).
- Two mutants in one function can cancel: a guard that scores zero in a batch may be masked by its neighbour — run it alone before writing the zero down (A506).
- Red-check in a scratch copy of the view code, refreshed from the worktree each batch with the hook taken out: the worktree is never mutated, so nothing needs restoring and no CRLF reverse anchors (A506).
- A window mock runs paused: smoke and steam fade in by frame time and the fires are noted only on a tick, so a still shows none — the hook calls `NoteTheFires` and the scratch copy sets the level at once (A509).
- A yard's stock reads are named in two probes' tables (`building yards:`, `tavern and brewery:`): widening one (the tavern's pot) reddens both on clean code — change both with the spec (A509).
- A roof's colour is its trade's or kind's and its material only the texture: a home re-roofed in slate drew a slate texture washed thatch gold and read as thatch — a roof whose material changes takes that material's own colour (`RoofPaintOf`, A512).
- A hut's choice between its two goods (`BatchAt(hut).Output`) counts the whole village's holding: asked per frame it is CLAUDE.md's per-frame rebuild — ask it once a sim tick per hut and keep it (`TwoGoodYardOf`, A512).
- A Bash `cd` out of the art worktree moves the session's working folder to the main checkout, and the Write and Edit tools then refuse the art worktree as another session's: never `cd`; if it happens, write to scratch and `cp` in (A512).
- A render rig's pause fallback (a space press, when no Pause button is found) un-pauses a save that opened paused: a frame sequence drifts by real ticks — pin the animals' clock to the snapshot's tick in the hook (A514).
- A motion given as a share of a distance vanishes when the distance is short: the rabbit's tiny hops, 0.3 of a quarter-tile hop, moved a pixel at 48 px a tile — measure a new motion in the window's pixels, not the probe's shares (A514).
- The probe's `dry year art` guard times a mesh cut on the wall clock: with Joe's game running it read 33 ms and ⛔ on clean code, then ✅ at once — run the probe again before chasing it, and say his game was up (A515).
- A screen overlay clamped into the view pins itself to the edge for a thing scrolled out of sight: the heap tag hung over the river for the hut's piles off screen — show it only while what it names is on screen (A516).
- After a Bash `cd` resets the session's cwd to the main checkout, the Write tool refuses the art worktree as *"another session's"*: move back with `change_directory` (it lands at the turn's end) and copy in by absolute path meanwhile (A516).
- A stream function is flat inside the body it flows round: every pixel in a pier's ellipse read the same *across*, so a ripple on that line would have filled the ellipse with ink and its gain gone to 0 — blank the inside into the lee, and floor the gain where the lines spread (A518).
- A heap or cart placed by a fixed corner offset lands in the river on a shore whose water lies south or east, while the sim has it on land: Joe's 3,568 fish and his fisher's cart were drawn on the water for 30 years — ask the terrain under what you place, not only under its tile (A518).
- A cap asked over a view that never fills it scores zero: the skeins' cap of 4 was never reached over the probe's 120-tile valley, so lifting it stayed green — ask a cap where it binds (a strip 600 tiles wide) and require it reached (A520).
- A shader's period must go a whole number of times into its clock's wrap *as a float*: 0.5 + 0.4 s is 0.8999999761 in a float and the probe's whole-number check failed on it — use eighths (0.625 + 0.375) (A520).
- A red-check run refreshes and rebuilds its scratch game copy every batch: windows taken meanwhile need a second copy of their own, or they film a mutant (A520).
- `--screen 1` is out of bounds when Joe's second monitor is off or asleep: Godot logs `Index p_screen = 1 is out of bounds (screen_count = 1)` and opens on his primary — before a windowed run ask `[System.Windows.Forms.Screen]::AllScreens`, and grep every run's log for that line; with one screen, open no window (A520).
- A probe that asks whether an index is kept cannot see it go stale unless the land changes under it: ask at a generation of the probe's own, the same twice and then a new one — the world's counter may already have moved past the one first kept (A520).
- The sim counts a tile from its corner (tile T covers T to T + 1, `Point.cs`) and the view from its centre: a sim `Point` built as the view counts lands half a tile up and left — the first dry-bank mask put the land below and right of every roof. Build sim points with `Point.CentreOf` or T + offset, and prove a tile's points `ToTile` back to it (A524).
- `TerrainGeneration` moves at every sowing, ripening and felling (80 ticks of a played year's 480 on Ravenscar): a view index of the water or the shore keyed on it alone rebuilds all year. Diff a shadow of the part you draw (`ValleyTexture`'s shape), and count the rebuilds over a played year, not on the probe's empty valley, where 26 ms was 0.7 s (A526).
- A probe that measures where a thing lies *from* never asks what it lies *on*: the boat passed at 1.3 tiles off the post while it stood on the grass — sample the drawn footprint on the drawn ground (A528).
- A guard that a drawn line strays nowhere passes when the line is gone: the `trails:` staircase was green with ten of its twelve tiles bare — ask coverage as well as straying (A529).
- The art worktree's `.cs` files are not always CRLF: the six of A528–A529 were LF on disk — read each file's own line endings before an edit script or a write-back, never assume either (A529).
- Count `RoofLayings` over a minute of his town, not only on the probe's: two buildings' looks at one place share one key of the roof cache and throw each other out every frame, silently (A530).
- A scratch "before" copy of the game made from a worktree carries that worktree's imported pictures: with the old PNGs put back and not re-imported, the "before" windows showed the new art in the old code (A533).
- A fine hatch drawn for the large size averages to grey at 20 pixels and the picture loses to a plain one: thin the cuts, stouten the shapes, and judge it beside what it replaces, at the size it is drawn (A533).
- A picture can hide what tells its shield from another: the ploughed field covered nearly all of the Fields' gold, and only the probe's second-colour check said so (A534).
- Counting the screens and looking for a running game must gate the launch in the same command: sent as two calls at once, the window opens whatever the first one finds (A534).
- A probe line that names a choice the drawing makes inline has not tested it (*"plays only at the door"* was green whatever `DrawThePeople` did): pull the choice into a pure function and ask that (A537).
- A timing or film rig that hides the interface cannot press `1×`: the button is not visible, and the run sits paused — set the driver's speed, and check the tick moved (A537).
- "Less often than the other birds" counted over the whole valley passed at two and a half times the rate, the woods being so many: guard how often one pair flies, which is what is seen (A538).
- `main` can move while an art merge is being prepared, and be checked out by the systems session: look at its tip and at `git worktree list` again just before the ref update, and have that session leave `main` first (A539).
- A mutant that does not compile runs the last DLL and shows the last mutant's red: read the build's output before counting it (A541).
- A tool that links one of the game's own files builds the mutant while a red-check runs in the same tree: Elderwood's tones came out wrong by twice. Link a saved copy, or wait (A544).
- Nobody is ever born in the probe's unplayed valley, not in twelve years: a check on families there asks nothing. Let the code take its book of parents, and hand it one (A544).
- To tint a painting, paint it twice from one seed in two greys and colour along the line between them: multiplying one grey by a colour dulls the washes and the pen (A547).
- A mutant that makes every picture differ hides one that makes two the same: "an elder looks older" stayed green beside a painter gone random. Run a mutant that adds difference on its own (A548).
- The view keys a kind by a column the systems lane may drop: `grazes: Wood` left the pig row (D1339) and every pig drew as a cow. Key it by a column only that kind has, and probe every arm that keys it — the watercolour-off disc had no guard (A551).
- Two art sessions can share this worktree: grep the other's uncommitted files for the next A before taking it — A550 was already written there (A551).
- The painted bank is a smooth level set and the tiles are a staircase: on a diagonal shore anything laid on the tiles — an outline, a strip, a palisade — runs over the painted water. Pull it along `BankDistance` (A559); and a floor the fields' margin does not cut must be pulled with its fence, or the fence stands mid-floor (A559).
- A texture's `HasMipmaps()` said False for a painting imported with mipmaps: ask `GetImage().HasMipmaps()`, as the pits' probe does (A560).
- A small painted thing loses its pen at play size: the closest zoom is 48 px a tile, a yard log about 29 px. Paint its pen about seven times a big painting's and see it at that zoom before calling it read (A562).
- A `Facing.Raw` is a 16-bit angle: a quarter turn is 16384, not 1. A probe that turns a footprint by 1 draws the same square twice and proves nothing (A564).
- A site drawn over must be a new building's: every pull-down, repair, re-roofing and rebuild leaves its building standing under the site, and a workplace's site draws on top of it. And `RoofOf(BuildingKind)` gives any kind it does not name a shingle roof, so a fence asked for its look is a house (A565).
- Pale painted parts laid on a figure melt into the grass at play size: grow an ink line round the whole silhouette under the paint, and tint with the person's colours exactly, no wash toward the paper (A569).
- `long` is a reserved word in ExtendScript (ES3): a jsx parameter named so fails the whole script before one line runs, with only a COM error to say so. Joe's three faces have no ▾ ▴ ⠿ ≡ — a mock set in them shows boxes; take those from Segoe UI Symbol (A573).
- A flat Button draws no stylebox, whatever its theme: a look that dresses one needs a seam at its site (`Flat = false` and a variation); a theme alone leaves every flat button as it was (A577).
- A painted frame's rim shadow lies inside its content room: words at the frame's inner edge read on the shadow, not the paper's middle — measure contrast there (3.68:1 at the edge where the middle read 5) (A577).
- A second look's button room widens every window it is in: plaques 4 px roomier than the parchment's widened two windows and stood the bar at 112 — keep the default's room, and run the probe once wearing the other look (`KITH_LOOK=oak`) (A577).
- A strip figure made by `Amount()` trims to nothing once its fixed width is taken away: its `TrimEllipsis` stops its words counting toward its width, so clear the overrun too (`NoTrimming`) — the oak's goods figures vanished (A579).
- The strip's headcounts are shown and hidden through their parent (`_childrenCell.GetParent<Control>().Visible` in `Refresh`): to restyle a cell, move the cell whole and never take its number out of it (A579).
- The oak's boards stand taller than the parchment's strip: whatever is sized against the strip's foot (`more ▾`, the left column) is only measured in a probe run wearing the oak — `groups:` failed there alone, 647 px in 580 at 150 % (A579).
- A probe that checks a picture against the same sum that drew it proves nothing: the dial's hand, checked against `DayOfTheYear`, scored zero against a hand a day on — read today off what the player reads, the plate's date (A579).
- Tobin leaves only once greeted: a window hook that waits to see him drive out must call `GreetTheCarter()`, or he stands for ever (3,000 ticks wasted). The grey-coated figure behind his wagon is a villager; he is the one at the oxen's heads (A570).
- A new picture's `.import` made by a headless `--import` takes Godot's defaults, mipmaps off: copy a sibling part's settings before the probe, or it reads `sign_ribbon.png has no mipmaps` (A581).
- A window moved by its `Position` keeps its height pinned and will not shrink when folded (the probe's `fold:` *PINNED APART*): move it by its offsets, top and bottom alike, as the default arrangement does (A581).
- A windowed run on a copy of Joe's save writes his real `settings.json` on its way out (the windows' places): back it up before and compare after; only the probe and the frame sample write nothing (A581).
- Joe's newest saves may be written by `slice/family`'s build: on `art` one fails to open (*TaggingAlong*, a villager state `art` does not know) — use the newest autosave that opens, and say which (A583).
- A mutant script's reverse replace takes the first match: where the mutant makes its text appear twice it restores the wrong one (the groove's `Part("tray")` beside the tray's) — restore at the offset it changed, and check the hash (A583).
- `prove_open_archive.py` faults on a merge of `main` into `art` while it is uncommitted (*⏸️ item N … in 0 places at the sweep*): it reads the sweep from the working tree until the commit that wrote its markers is in history — commit the merge, then prove (A584).
- A button hidden by `SelfModulate` still lays out its own text and icon: a face drawn over it stood the oak's bar at 114–122, not 110 — set its font size to 1 (`icon_max_width` 1 turned `ui icons:` red) (A583).
- `altui.jsx` (outside git) is CRLF: an edit script's anchor written with `\n` never matches — read it as bytes, edit, write the CRLF back (A585).
- A probe reading a painted part's ground must keep off its ornaments: the alert's foot corners sampled the leaves (4.09 : 1) and the initial's middle the lapis vines (1.71 : 1) — sample where the words stand, and guard that they stand there (A585).
- The probe's founding has no homes: whatever is drawn at the village's heart (the alert's picture) has nothing to show until a home is posed there and put back (A585).
- `VillagerPortraits` keeps 160 faces for the cards and trees: a list of a whole village must keep its own (`ListFaceOf`), or it pushes out the faces a page is showing and repaints at 10–16 ms each (A586).
- In the oak, `SetShown` on the People window leaves Professions up too (two windows stacked): a capture hook presses the People tab, as a player does (A586).
- The probe's founding has no town hall, and the game cannot set one (`SimWorld.TownHall`'s setter is the sim's): a guard on a standing hall scores zero there — type its places by hand and see the wiring on Joe's saves (A587).
- D846's suite skip left out `src/Kith.Game`, yet four tests read view code (`BrushPreviewTests`, `FamilySigilTests`, `LegibilityTests`, `WordsTests`): a probe string's ` %` went to main skipped and CI was red four runs. A view `.cs` change runs the suite (Joe's *"yes"*, A588).
- A Godot `CheckBox` keeps room for the widest of its eight icons, the radio's included: blanking only the four check icons left ~20 px before every chip's word — blank all eight (A590).
- A theme type variation set at run time is not in the theme cache yet: `GetCombinedMinimumSize` read straight after it is stale (the pause read 47) — compute the size from the words (A590).
- `MakeDraggable` follows `GetGlobalMousePosition`, the real cursor: a capture hook's synthetic presses reach the grip but never move the window — a size drag written on the event's own `GlobalPosition` can be driven (A590).
- A new painted part gets Godot's import fresh: a copied `.import` repeats the old part's uid, and Godot's default is no mipmaps where every oak part has them — set `mipmaps/generate=true` and import again (A591).
- A contrast guard samples where the words stand, not the whole room: the paper bar's rim lies in the frame's shadow (2.81:1), under no word (A591).
- A label drawn over by a face of its own (the sign's dotted date) stays in the tree, unseen by `SelfModulate`, and the face redraws on the label's `Draw` signal: every reader of its text, its size and its tooltip keep working (A593).
- A headless `--import` can crash partway (a segmentation fault, the play folder, A594) and print no *Failed loading*: read its exit and run it again — the probe's master-size check is what showed the old pictures still imported.
- A node wrapped in a spacer moves its siblings' indices: the alert's indent as a first child made the initial the row's second and turned the dressed-alert check red — indent with a `MarginContainer` round the row (A596).
- A refresh keyed on *has anything changed* (`RefreshBuildQueue`) skips the fit a probe asks for after it changes a height: call the fit itself (`FillTheBuildQueue`), or the guard scores zero (A596).
- A plaque is the theme's `Button` `normal`/`hover`/`pressed`, never a stylebox named `plaque`: a probe asking for the name finds nothing and calls the painting missing; and a window drawn past its master's height stretches its paper unless its patch `Lengthens` (A598).
- A figure's part laid after another's covers it whole: the head's neck, laid after the coat's collar, put skin on the fur — check a new figure part's order against everything it overlaps, front and back (A600).
- A new picture's `.import` copied from another keeps that one's `uid`, `path` and `dest_files` — delete those three lines and let Godot's `--import` write them, or two pictures share a uid (A602).
- Joe may be playing while a windowed look is taken: backing his saves up and putting them back then would undo his play — look for his Godot first, and run yours with `APPDATA` set to a private folder holding copies of `settings.json`, `look.cfg` and one save (A604).
- Photoshop's script engine reads `a ? b : c ? d : e` from the left: a chained choice quietly gives the wrong value (glass painted as boards) or empties a list and stops the painting — bracket every one, and read the runner's output for `ERROR` (A605).
- A new picture imports without mipmaps (Godot's default): a sheet drawn on the map needs `mipmaps/generate=true` in its `.import`, then `--import` again (A609).
- A house's number is its family's, and an emptied house gets another: anything that must stay with a building for life comes from its ground (A609).
- A tint can only darken a saturated painting, never grey it: a worn green roof needs a wash over it, and anything not green on the same sheet shows a tint's error first (A610).
- A dashed line starts afresh at every corner, so round a curve of short sides it comes out whole: carry the dash round the bend, and look at a ruin of any bowed shape (A611).
- A guard that asks the code under test which cases to check goes quiet when that code drops one: ask the thing itself — where the yard lies, not the list of kinds that turn (A613).
- A guard on where things should lie says nothing of where they are drawn: ask the drawn pieces too, or the drawing can stop asking and nobody hears (A615).
- Two scratch copies of his saves are two villages: count the kinds in the save a picture will open before calling it a picture of them (A616).
- A guard's message is built even when its check passes: a `First` inside it throws for the kind that lacks the part, and the probe stops there (A617).
- A register's mark is a claim about code, and it goes stale both ways: of A563's rows, one drew nothing at all, one said painted of a ladder still drawn, and five windows' marks had paintings nobody had ever loaded. Read each row's code before planning from it (A619).
- Joe playing need not stop a mock: a scratch copy run `--headless` still builds every piece, so it can print each one's corners and the painting is laid on an earlier capture; what lies *over* a thing (a tree, an eave) has to be cropped away or masked (A619).
- A guard that reads a painted sheet at fixed pixels proves the sheet, not the drawing: the privy could show the cart's box and stay green. Sample through the laid piece's own corners, so what is checked is what is seen (A620).
- A probe that hands a function its answer proves only the rest: the site frame's guard gave each building's look and never asked a site for one, so no trade's building ever went up as its frame in play while it stayed green. Raise the real thing as the game raises it, and ask that (A622).
- A building's id is new when its site is finished: anything laid out by the id moves on that day. Lay it out by what both have, or carry it over (A622).
- A work state is not a trade's work: clearing, tidying and the well are done by anyone, so a picture chosen by *at work* and *their trade* is wrong for all but one of them. Ask whose work it is (A622).
- A Photoshop stroke with no brush named takes whatever tip the last script left: pin a round one, and repaint a piece you already have as the control before trusting a new one (A622).
- A thing placed at a fixed offset from a building lands on whatever the yard has there: the parked cart stood on something at half of Joe's homes, and one odd house shape got the blame. Count it over a whole save before fixing the one in the picture (A624).
- A stage that fades off the finished thing shows whatever it drew under its own top: leave out what the deck, the roof or the paving has come over, or it shines through for the length of the fade (A627).
- One of two looks taken out leaves guards that compared them with nothing to compare: write by hand what each answer must be, or the line stays green by asking the theme about itself; and two windows that are one with tabs are never both on screen, so a line that opens one must show the other again (A628).
- A guard that asks *is it off?* after the thing has been cleared away is always green: ask while it stands (A627).
- Things that each take a place by an id never see each other: 54 yards of 57 had one thing on another. Lay them in turn, each round what is already down, and ask the whole yard for overlaps by points, not by the layer's own test (A626).
- Two drawings that keep clear of buildings need not keep clear of each other: a bridge's works knew nothing of yards, and no bridge in play showed it. Try every place the sim would allow, not only the ones that stand (A626).
- A piece painted later goes blank wherever a second loop draws the same pieces: the heaps handed their meshes over with no painting for four days, and nothing headless can see it. One function adds a mesh; look at every place a thing is drawn when it gets its painting (A629).
- One number doing two jobs breaks when either changes: a building's id laid out its yard and also said which mill was working, so laying it out by its site's number left a new mill's sails at their idle turn. Follow a number to every place it is read before swapping it (A630).
- Turning a thing does not turn how a row of them is laid: piles in a bay deeper than wide were turned a quarter and still set out across it, over their neighbours, since A442. Test a layout in a bay of each shape, by where each thing's middle falls (A631).
- A window frame's room at the top is made for the dark head on it: words put in that frame with no head sit against the wood, and past the head's 14 px the corner's bronze cap still reaches in. Give a headless box its own room (A632).
- The probe's own window is 1,280 × 1,280, so a check of "this window" passes what runs off an 800-high screen. Pose the screen's size, let real frames lay it out, and measure what is drawn against the bar as it is drawn, not against the rule that placed it (A633).
- Godot rounds a least height up: a scroll given 577.3 stands 578, a pixel over whatever the sum was made to clear, and only at a dial that is not a whole number. Give it whole pixels, rounded down (A633).
- A probe's village is young, and its top boards narrow: they took two rows where Joe's take three, so the rule for three was never asked and the line was green. Pose what he has before believing it (A636).
- A job that ends in `date` says exit 0 whatever happened before it: twice the suite had not run at all. Read the count of tests run before writing it down (A631).

## ⏸️ OPEN, AND JOE'S TO CALL

*(D1202: a finished item — merged and pushed, nothing left open — moves word for word to `docs/open-archive.md`; a partly
done one is cut to what is still open, with a pointer back. `tools/docs/prove_open_archive.py` proves the archive,
`tools/docs/check_habits.py` fails an item here that says pushed with nothing left open.)*

- ⏸️ 🎨 **YOUR HOLLOWMERE NOTES OF 2026-12-24, THE ART HALF — ✅ 1–8 AND 10 MERGED AND PUSHED (`ee2913b7`), at your *"Merge and push"* (A622, A625); ✅ 9, THE BRIDGES' STAGES, PAINTED AND IN THE GAME ON `art` (A627); ⏸️ THEIR MERGE AT YOUR WORD.** Your words, each with its picture (in `hollowmere-1224/` in the notes folder):
- ⏸️ ⚙️ **TWO OF YOUR MILLBROOK NOTES (2026-12-25) — ✅ BUILT on `slice/millbrook-notes`, each its own commit (D1393, D1394); ⏸️ THEIR MERGE AT YOUR WORD.** **(1)** *"painting homes on riverbanks and the paint doesnt align - it has always been like this, i just havent mentioned it until now."* (your picture: `millbrook-1225/1-riverbank-paint.webp` in the notes folder) Built (D1394): the wash of homes, woods, harvest and pull-down marks and the brush's red end at the river's bank as it is drawn, and the dashes stop there; before and after are pictures 6 to 12 beside yours. **(2)** *"for the alert window, go back to the timer resetting if the mouse is focused on the alert window."* Built (D1393). *(A third, the alert "A pot on at the tavern" when the first smoked food is made and the village has no tavern, waits for your answer to the coordinator.)*
- ⏸️ ⚙️ **YOUR HOLLOWMERE NOTES, THE SYSTEMS LANE'S THREE (2026-12-24) — 🔨 built on `slice/hollowmere-notes`; the wrong hints fixed (D1381), NOT MERGED; the orchard moved to about Year 30 (D1382), the goods' tooltips (D1383), the autumn warning and the herbalist's hut (D1384), the founders' medicine kept when the cart is pulled down (D1385), all NOT MERGED; ✅ your *"merge and push"* is given, the coordinator does it.** Your words: **(1)** *"why does the game tell me about a herbalist when i cant build one yet?"* — **(2)** *"move the orchard trigger back even further in the game"*. **Call 1, the autumn fever warning: ✅ ANSWERED — asked *"Let the herbalist's hut be built once the founders' medicine is gone?"*, *"Yes, do that"*:** the hut can be built from the day the founders' chest is used up or its healer dead, and the autumn warning waits for the hut; your villages whose chest is gone already get it as they load (D1384). **The medicine in a pulled-down cart: ✅ ANSWERED — *"yes, save it - where can it be temp stored?"*:** at the home of the founder who knows herbs, until a hut takes it (D1385, `health.md §7.11e`). **Call 2, the orchard's year: ✅ ANSWERED — *"year 30"*:** 25,000 gathered, not 20,000 (D1382); a village that has it keeps it. **(3)** *"mousing over the food, logs, stone, tools, etc should show a tooltip with more info on that resource."* — ✅ built (D1383, `hud.md §6.3`), pictures in both looks made, not yet seen by you.
  1. *"villagers should only have their tools out when walking to/from/current working a specific job. for example, in the attached screenshot, the fisherman is going to harvest iron, but has their fishing rod out."*
  2. *"on the professions tab, remove the oak style from the + and - buttons. just have the + and - on the parchment."*
  3. *"on the UI's village name, move the name down a bit and move the date up a bit within the banner"*
  4. *"for the time controls, move the button text up a few pixels within the oak buttons"*
  5. *"move the + of the more button up in line with the new time button text positions"*
  6. *"the build bar's middle/top ornamentation. dont like it. make it exactly the same design as in the village name ornament"*
  7. *"for the village log, please move the buttons in a bit so their are aligned with the log feed line"*
  8. *"i like the concept of the blue ribbon to show the active button, but it doesnt always show up cleanly; would moving it to the top layer be more helpful? or is there a better approach we can take?"*
  9. *"bridges need build-state images (wood and stone upgrade)"*
  10. *"the herbalist hut needs build-state art?"*

  ⭐ **Your picks** (2026-12-24): *"1. blue ribbon, go with C. 2. yes to all 3. okay 4. okay. for the build bar crest, it should still be wrought iron color, just the same design as the village name crest. everything else is approved"* — the held button's ribbon beside its icon; all three sets of bridge stages; the building stages shown for every kind the bug hid; the herbalist's garden laid out with the hut.
  ✅ **Decided** (2026-12-24, *"Systems carries it"*): which end of its plot a building with its door in the middle stands at. The finished building will keep its site's number, so it stands where you watched it go up, after a load too, and nothing standing moves. ✅ **Built, both halves:** the sim keeps the number (D1387) and the drawing reads it (A630); pushed (`16f0e643`). A building stands at the same end while it goes up, on its last day and after a load, and a moved one where its move's frame stood; in copies of your Hollowmere, Elderwood and Ashbourne nothing standing moved. 🐞 And a new mill's sails, a chapel's bell, a brewery's steam and a tavern's lamps go by the building's own number again: since A622, one you had watched going up kept its idle look while it was worked, until the next load.
  ⭐ **The bridges** (`painted-bridges.md §10`): all three sets, at every length and turn the game allows; all through a rebuild there is plank or stone across the whole width (a worn-out deck keeps the gaps it already had). Pictures `bridges-1` to `bridges-5` in the notes folder.
  *Still drawn in code:* a finished bridge's piles, piers, rails and walls (its deck is painted; row 20, batch 11), and the herbalist's garden going up, like the finished one (`art-inventory.md §17.5` row 22, batch 13). *Not framed, and would need its own drawing:* a chapel rebuilt into a church keeps the plain box over the standing chapel.
- ⏸️ 🎨 **BADGES OVER BUILDINGS IN PLACE OF THE RINGS — YOUR *"i want to replace the buildings with no room or missing resource markers with above-the-building icons, not unlike villager illness"* (2026-12-25), then *"Yes to all three"*; 🔨 being built on `art`: MOCKED (A638), ⏸️ YOURS: YOUR PICKS.** Sheets 37 to 44 in the coordinator's notes folder, `awaiting-paint/` (start with 37; `NOTE-badges.md` lists what to decide); nothing is in the game. ⚙️ **For the systems lane, before it is built:** `SimWorld.IdleNote` gives a sentence only, and a badge needs the kind of reason and the good that is missing. Found with it and not fixed: at night the sick marks go dark with the map, so a badge stands out more than they do.
- ⏸️ 🎨 **WHAT IS STILL DRAWN IN CODE, PAINTED — YOUR *"Proceed with art: 1. 80 entries of things still drawn in code"* (2026-12-24); 🔨 being built on `art`; 105 rows left, in fifteen batches (`specs/art-inventory.md §17`). ✅ BATCHES 1 AND 2 IN THE GAME, MERGED AND PUSHED (`b11b51a9`), at your *"Yes, A for all"* and *"Yes to all"* (A620, A621): the vegetable beds, handcart, privy, woodshed, bench, sundial, water butt, washing line, the step at every door, and the work yards' ground.** ✅ Merged and pushed (`c4a34e66`) at your *"yes, fix the handcart/washing line overlap"* and *"Merge and push"* (A624): a parked cart stands clear of its yard; where a house has no clear place at all (none of 78 looked at) its cart is left off the map and its card still tells of it. ✅ Merged and pushed (`16f0e643`, at your *"Push it"*): at your *"Yes, move them"* and *"Yes, two beds"* (A626): nothing in a yard stands on a bed or on anything else; in 18 of 124 yards looked at, all of one to four tiles, what has no room is left off; nor do a bridge's loose stones, pegs or timber lie in a yard. ⏸️ **Yours:** a new bridge may still be dragged from the tile right beside a fence, and its end then reaches a little over it (22 of 650 lines tried, none of the nine bridges in six of your villages): leave it, or have the systems lane keep a bridge's end a tile off a yard. *(Answered: you asked for the small faults first, and the systems lane has built the tile between them, D1391.)* ✅ Pushed with it (A629): logs, firewood, sacks and handcarts in a heap on open ground are painted, where they showed as blank blocks since 2026-12-21. ✅ **BATCH 3, THE GOODS LYING IN THE OPEN, PAINTED, MERGED (`1b518d4f`) AND PUSHED (in `ada6b66c`)** at your *"A for all"* (A631) and *"Yes, merge"* (A634): every good as itself in heaps, stockpiles, the stores' yards, the stalls and the founders' cart; before and after on sheets 17 and 18, in the coordinator's notes folder, `awaiting-paint/`. ⏸️ **BATCH 4, THE WINDOWS' SMALL PARTS, MOCKED AT YOUR *"mock up the next painting set"* (A637) — yours: your picks,** on sheets 19 to 30 in the coordinator's notes folder, `awaiting-paint/` (start with 19; `NOTE-window-parts.md` lists what to decide); nothing is in the game. ⏸️ Found with it and not fixed: wooden roofs are bleached white in the picture on a building's card, and coloured on the map. ⏸️ **THE BIRDS STILL DRAWN IN CODE, MOCKED (A638), after your *"are ALL of the birds in the game painted?"* — yours: your picks,** on sheets 31 to 36 in the same folder (start with 31; `NOTE-birds.md`): geese, small flocks, crows, ducks in flight, chicks. Once you pick they are painted before the windows' small parts. Two batches further on start with a yes of yours: the land itself (river, paths, roads, snow, already looks you approved) and the soft shadows (the advice is to leave them drawn). The villagers with tools and loads are your item 2, a session of their own.
- ⏸️ 🎨 **THREE VERSIONS OF EVERY BUILDING BUILT MORE THAN ONCE — YOUR *"occasional buildings: 3x versions"* (A602) AND *"start building the building variant mocks too"*; 🔨 being built on `art`; the first five kinds mocked (A605) — ✅ PICKED: your *"i love them all. yes, use all three versions. yes the otehr repeated buildings should be mocked the same way"* (A607): ✅ the first five MERGED AND PUSHED (`cc5c9d7d`, A609); ✅ six more — the builder, the granary, the warehouse, the forager, the forester, the farmhouse — MERGED AND PUSHED (`2f1b1a90`, A610); ✅ six more — the fisher, the hunter, the school, the smithy, the tailor, the carpenter's workshop — MERGED AND PUSHED (`efc2914d`, A611); ✅ six more — the herbalist, the bakery, the trading post, the barn, the brewery, the tavern — MERGED AND PUSHED (`202f3a13`, A613); ✅ four more — the market, the market stall, the well, the windmill — MERGED AND PUSHED (`42d0f5b5`, A615); ✅ six more — the sawpit, the mason's yard, the clay pit, the kiln, the creamery, the orchard's shed — MERGED AND PUSHED (`42d0f5b5`, A616); ✅ the last five — the smokehouse, the infirmary, the chapel, the church, the apiary — MERGED AND PUSHED (`42d0f5b5`, A617): that is every kind on the list, without waiting for your pick — your *"i trust the artwork, so push it all through and ill review when i wake up"* (A608), a sheet a kind for your morning.** Sheets and a note in `variants/` in the notes folder (`local_9fef7d76…`): the cabin, the cottage and the manor, a street of cabins, the three homes mixed, and as samples the woodcutter's hut and the library — each today, A, B and C. ⏸️ **Yours, in the morning:** look at the thirty-eight in the game (`IN-THE-GAME-for-joe.md`, `variants/in-the-game/`, the later ones in its `batch-3/` to `batch-8/`), and say which, if any, to redraw.
- ⏸️ 🎨 **AN ALTERNATE UI, SWITCHABLE FROM THE OLD ONE — YOUR IDEA (2026-12-20), QUEUED; 🔨 being built on `art` (an inventory and mock sheets first, nothing in the game until you pick); ✅ PICKED — "All as recommended" (A576); the build next.** Your words, verbatim: *"i also want to queue up an alternate UI, based on the attached inspiration - elements should be created in photoshop - and i dont want to abandon the old look immediately, i want to be able to switch between them, maybe in the dev control panel? and the attached inspo isn't prescriptive - it was created with nano banana, so we may have to make some changes based on our tastes and design decisions."* The reference is `joe-ref-alternate-ui-fernhollow.jpg` in the notes folder (`local_ad07a17e…`): wooden-framed parchment panels, a seasonal dial, an icon top bar, an illustrated alert, a tabbed Population & Labour panel with portraits, a coloured filter row in the log, an icon build bar. Your go, 2026-12-22, relayed by the coordinator: *"proceed with both systems and art as planned"* — the alternate UI ahead of the awaiting-paint register (`art-inventory.md §17`). Today's parchment stays the default; the new look sits behind the look seam (`ui-art.md §4`, `UiLook.cs`), switched in the Dev panel; the probe's bar height of 110 is the default look's. **✍️ Inventoried and mocked (A573, `specs/alternate-ui.md`, proposed):** sheets 0–4 and `alternate-ui/NOTE-for-joe.md` in the coordinator's notes folder — the oak look over your Ravenscar, the alert three ways, the painted parts, the top bar two ways; eleven places it departs from your picture, each with its reason. ⏸️ **Yours:** nine calls, recommendations first — the look as mocked; the top bar (A four boards); People and Professions (A two windows); small portraits in the People list (A yes); the alert's picture (A the place itself); the seal's colour (A by the answer); the build bar's icons (A today's, in tiles); the switch (A the Dev panel); its name ("Oak" a working name). Nothing in the game changes until you pick. **✍️ Repainted closer to your picture (A574):** compared side by side, the first pass read as today's parchment in oak picture frames; at your *"Yes, repaint them"* it is now dark walnut, a dark band with a cream title on every window, a dark tray for the build bar, carved corners, a signboard for the name, ruled tables, shadows, a quarter smaller. The sheets and the note are remade in place; the calls are the same nine. **✍️ Corners and flourishes after your crops (A575):** bronze caps wrapping every frame's corners, a pointed carved signboard for the name, the build bar's tray pointed with iron on its ends, the speeds on dark wood, leaves inked in the alert's corners. **✅ Your calls (A576):** *"All as recommended"* — the look as mocked; four boards on top; People and Professions as two windows; small portraits in both looks; the alert's picture the place itself; the seal by the answer; today's icons in the build bar; the switch in the Dev panel; "Oak" the name. **Next: the build, `alternate-ui.md` §7, five steps on `art`** — the theme and the switch first, seen on a copy of your save in both looks. **🔨 Step 1 built on `art`, NOT MERGED (A577):** the oak look — walnut frames with bronze caps, dark head bands with cream titles, plaque buttons, painted tabs, dark squares, wax badges, tinted log chips. **To switch:** the Dev panel's *Look: Parchment · Oak*; the screen comes back in the other look with the village, the clock and the camera as they were (the open windows close, and the village log starts afresh). The parchment stays the default, unchanged. Until steps 2–5 the top strip and the build bar keep the parchment's band. ✅ **Merged into `main` at your *"merge step 1, keep the town hall tabs"*** (A578, `5678475d`), not pushed; the play folder moved to it. ✅ **The seams in the systems lane's files:** your *"Yes, add the calls"* and *"Yes, both"* (the camera's zoom, the probe's line). ⏸️ **Left open:** the trade window's tabs (`Main.PostWindow.cs`, `Main.Trade.cs`) keep today's dress until `slice/family` merges. **✅ Step 2 MERGED into `main` at your *"Yes to both"* (`360af99e`, A580), not pushed: the top boards and the year's dial.** In the oak the strip is four boards capped in bronze — the village's name carved on a signboard with the date on a plate, the year's dial (its hand turned to the day, the seasons' icons in its quarters) and the speeds on dark wood, the goods each its icon and number over its word, the people with the nomads' switch beside them. The parchment is unchanged. ✅ The two one-line changes in `Main.cs` (the boards' call; four columns for *more ▾* in the oak, so it fits under the taller boards at 150 %) went in with it, at the same answer. ⏸️ **Yours:** the push; steps 3–5 when you want them. ⚠️ In a busy village the boards take two lines, as today's strip does, and the second is taller, so a window you placed just under today's strip sits over it until moved. ✅ `Main.RecordsWindow.cs`'s one tab line (the town hall's records tabs), in the commit but not in the list put to you — kept at your word (A578). **✅ Your next pass on the oak — MERGED into `main` at your *"yes, add it and merge"* (`b1f31e73`, A582) and ⭐ PUSHED at your *"push it"* (`41f0e503..b1f31e73`, steps 1–2 with it); the play folder moved to it (A581):** your *"People and Professions: put this into one window with tabs"*, *"do 1-4 (top bar)"*, the Grenze Gotisch words and the log's chips at the bottom kept. In the oak the top bar is one row on your Ashbourne and Ravenscar (a busy village held to it by the probe): each good a big icon and its number, no word, the red badge on the icon, a **+** for *more ▾*; the dial a larger medallion in a bronze ring that stands proud, its seasons washed softer; the name larger in capitals, the date on a ribbon tucked behind the sign. The sun after 10× is the day-and-night switch, not weather — kept. People and Professions are one window, *Population & labour*, with a People tab and a Professions tab; it opens on Professions; the parchment keeps two windows. ✅ The one line in `Main.cs` that turns the tabs on went in with it. ⏸️ **Yours:** steps 3–5 when you want them. **✅ Step 3 MERGED into `main` at your *"Merge it"* (`862b66f8`, A584) and ⭐ PUSHED at your *"Push it"* (`a5c7492f..862b66f8`); the play folder moved to it (A583): the build bar's tray and tiles,** at your *"looks good, start step 3"*. In the oak the build bar's parchment band is a dark walnut tray, pointed at its ends with iron straps and curls and a carved crest over its middle; each category and tool is a cream tile with today's painted icon on it and its word under it in cream on the wood, a carved groove between the three groups. Held (its flyout open, or the tool in your hand): a lapis bead and the word in pale lapis; new: the word in a lit red with its underline. The bar stays 110 tall, the flyouts open just above the tray, and the parchment is unchanged. ✅ The one line in `Main.cs` that turns the tray on went in with it, at your *"Add it, looks right"*. ⏸️ **Yours:** steps 4–5 when you want them. **🔨 Step 4 BUILT on `art`, NOT MERGED (A585): the alert and the log,** at your *"start step 4"*. In the oak an alert is a broader walnut frame with bronze caps and leaves in its corners; a wax seal at its head by the answer (green for tidings, ochre for a warning, red for a misfortune); the title's first letter a gilt initial; a framed picture of the village; a carved divider; the answer on a plaque, centred. The log's lines stand on a thin rule with a bead at each entry. The parchment is unchanged, its bar 110. ⏸️ **Yours:** the three lines in `Main.cs` that turn it on; whether it looks right; and which place the picture shows — the game does not record where an alert happened, so for now it shows the village's heart (**A**, recommended: a systems job later gives each alert its own spot, and the picture follows; **B** no picture until then; **C** that job now). Sheets and a note: `oak-step4/` in the notes folder (`local_9fef7d76…`). ✅ **The place: your *"A: the village's heart"*** (relayed, A586) — as worded to you, **the town hall, or the founding site before the hall stands** (A587), until moments have places (the item below). **🔨 Step 5 BUILT on `art`, NOT MERGED (A586): your villagers' faces in the People list,** at your *"power through steps 4 and 5"*: each villager's painted face, in its little ring, before their name, in both looks, the row no taller; the faces come in one a frame when the list opens. ✅ **Answered (A588):** the five lines — your *"proceed with your recommended course"*, read as yes to all five (`c199df02`, `dda8542e` kept); whether 4 and 5 look right — *"yes for now"*. ✅ **Merged into `main` at your *"Yes, merge"*** (`bb6b665f`, A589). ⏸️ **Yours:** the push. Sheets: `oak-step5/` beside `oak-step4/`, and `NOTE-for-joe-morning.md`. **🔨 Your sixth pass BUILT on `art`, NOT MERGED (A590):** the log's buttons fit their words from the left; the alert's letter closed up and the alert dragged by its title; the build queue as wide as the log; People and Professions one height, a bottom corner dragging both; the clock clear of the pause, the speeds one width. ⏸️ **Yours:** the letter, A or B; the build bar on paper with square filigree ends (a mock, your eighth note; the plates and spear gone at your word); the town's sign as your Fernhollow (a mock); yes or no to the three systems-file lines (`Main.BuildQueue.cs`, two in `Main.cs`); whether the windows' height is remembered between games; whether the alert drag and the narrow queue go into the parchment too. Sheets and a note: `oak-pass6/`. ✅ **Answered (A591):** the letter *"B"*, its foot level with the words; the paper bar *"looks good! proceed"*; the three systems lines *"yes"*; the height remembered *"yes"*; the parchment — *"we're going to abandon the parchment look eventually, so dont worry about doing #6"*. **🔨 Built (A591), ✅ merged into `main` at your *"merge it and build the sign with the dot"*** (`2db260c9`, A592): the bar on paper, the letter B on its words' line, the height kept between games. **🔨 The town's sign BUILT (A593), ✅ MERGED into `main` at your *"Merge the sign"* (`e825cea6`, A594)** at the same words, its date with the concept's dot (`pass6-7-town-sign-built.png`); the name at 26 and a little closer to the points than the mock, so a busy village's top row still fits your window. ✅ **The date's face: your *"Keep Grenze"*** — as built. ✅ **Pushed at your *"Push"*** (`e825cea6`, A595). **🔨 Your seventh pass BUILT on `art`, NOT MERGED (A596):** the time bar on paper (the town's name the only thing left on wood); the pause menu in the windows' oak frame; a window's title under the pointer a pale lapis, not dark; the alert's letter moved in clear of the corner's vine; the village log, build queue, stores and buildings each taller or shorter by a bottom corner, remembered next game. ⏸️ **Yours:** the two systems-file lines (`Main.BuildQueue.cs`, `Main.cs`: the queue's and the stores' own fits ask the held height first — their own commit, *pending your yes*); four mocks (A561) — the bar's centrepiece in the smith's iron (**A** iron alone, **B** the walnut arch dressed in iron), a held build button without the pressed-in look (**1** a shade darker, **2** a lapis wash, **3** a light blue ink outline, **4** a lapis bookmark), thinner strokes on buttons and cards (thinner walnut, or the ink line alone), the alert's line as a countdown with a *Alerts close by themselves* tick, on by default. Every alert stays in the village log either way. ✅ **The countdown's answers:** *"no it does not run while the game is paused. yes it does reset when the mouse is over the alert."* and *"No. as faster game speed does not affect the timer speed."* — **🔨 BUILT (A597):** 14 seconds (the banner's own; yours to change), held while paused, full under the pointer, at every speed; the window that waits goes by itself too. ⏸️ **Yours:** its two systems lines (the tick's row in `Main.Settings.cs`, its place in Settings in `Main.cs`; own commit, *pending your yes*); and a look at it in the game — not seen windowed here. Sheets and a note: `oak-pass7/` (`local_9fef7d76…`). ✅ **Pass 8, your answers (A598):** both pending commits yours; the windows' paper lengthened, never stretched; the countdown runs under the pointer; your picks painted — the iron centrepiece, the bookmark, ink buttons, thinner walnut cards. ✅ Merged (`6550d325`, A599), the push the coordinator's. ✅ **The villagers' heads (A600):** a coated figure's neck was drawn over its fur collar — fixed, merged and pushed (`7ae2491c`, A601). **Next, in order:** ✅ solid stockpiles — your *"stockpile A"*, merged (`9fb62a51`, A603); ✅ your *"occasional buildings: 3x versions"* — three versions of every kind built more than once (A602); next the mocks: three each for cabin, cottage and manor, and the sample sheet (woodcutter's hut, library). Not ours: removing *the valley* minimap (systems). **🔨 The loading words name the village, *Painting Ravenscar…* (A608) — your *'should be changed to "Painting <village name>..."'*: ✅ MERGED AND PUSHED at your *"push it all through"* (`af910b7c`, A609).** Pictures: `loading-words/`. **🔨 A text box's hint readable in the oak (A606) — your *"fix the find a name hint"*: ✅ MERGED AND PUSHED with A608 (`af910b7c`).** Pictures: `oak-hint/` (`local_9fef7d76…`). **🔨 The parchment's hint, and the ✕ that clears a box in both looks (A612) — your *"Fix both"*: MERGED AND PUSHED (`efc2914d`).** Pictures: `text-boxes/`. **✅ Selected text in a box, dark in both looks (A614) — your *"Make it dark"*: MERGED AND PUSHED (`42d0f5b5`).** **✅ The tabs and the held squares in the thinner walnut (A604), merged and pushed at your *"merge and push oak tabs"* (`77c243d0`, A607); the squares that are not held stay solid walnut, your *"leave solid squares for now"* — no mock.** Pictures: `oak-thin-tabs/` (`local_9fef7d76…`). ⭐ **THE OAK IS THE ONLY LOOK (A628) — your "let's remove the parchment UI option from the game and we'll use the oak UI as the only UI.": ✅ MERGED AND PUSHED (`16f0e643`, at your *"Push it"*).** The Dev panel's *Look* buttons are gone and the game always opens in the oak, whatever `look.cfg` says; the heights you dragged are kept. The Chronicle, the records, a person's page, the trading post, the region, Tobin's and Perrin's windows wear the walnut frame and dark head the others have. Tooltips and pop-up lists stay on the paper slip, as you picked. 🔨 **The build bar's flyouts, a tool's box, the loading words and the new valley's strip in the oak card frame (A632) — your *"Oak card frame"*: ✅ MERGED AND PUSHED at your *"merge and push"* (`0a2f3f74`, A635).** With it the building card's name no longer sits against the frame, and the trading post's title is in the heading lettering. Before and after: `boxes-and-windows/` in the notes folder (`local_9fef7d76…`). 🔨 **Every window clear of the build bar and on the screen, at every text size (A633) — your *"Yes, fix those too"*: ✅ MERGED AND PUSHED with it (`0a2f3f74`)**, on its own commit, so either can be taken back alone. Its pictures and a note are in the same folder. 🔨 **Tall windows under the boards at the top (A636) — your *"Keep tall windows off the top boards"*: ✅ MERGED AND PUSHED at your *"Merge and push"* (`b9b0fbaf`).** Your food and the speed buttons stay in sight; the windows are a little shorter and scroll sooner. At the largest text on a small screen a tall window may cover the people's board, and Lore covers them all. Before and after: the same folder, `d` and `e`.
- ⏸️ ⚙️ **FOR THE SYSTEMS LANE: A MOMENT'S OWN PLACE — OPEN, NOT BUILT (A586).** Your call 5 was *"the place itself"* and, for now, *"A: the village's heart"*: a `Moment` (Kith.Sim) carries no tile — none of the 35 places that raise one says where — so the oak's alert pictures the village's heart: the town hall, or the founding site before it stands (A587). A systems slice would give a moment the tile it happened at (the burnt cottage, the trading post, the grave), saved and hashed as the sim's own; the art lane's `PlaceOfTheAlert` (`Main.OakAlert.cs`) then reads it, the heart left for a moment with no place. Not started; yours to queue.
- ⏸️ *(Cut at D1377 — your three family ideas: widows and orphans and childhood merged and pushed (D1368–D1377): the whole item is in `docs/open-archive.md`, ⏸️ item 3 as at `9ea3c61f`. What is left open, word for word:)* ⏸️ **Not built: the village tree's second knot** (the tree's view, for the art lane). … *"family work merge first, with weddings planned for later. i dont have a strong vision for how it should play out"* … ⏸️ **Open, in your words — courtship and weddings, planned for later:** you have no strong vision for how it should play out, so your earlier 3A and 4A are a starting point, not a go-ahead. When it comes up it starts as a proposal: a few concrete options, each in plain words, with what you would see in the village. Nothing is built before your picks. ⏸️ **Chores** (`family.md §5.3`), their own slice, later.
- ⏸️ *(Cut at A572 — your Larkspur notes, the art (A559–A571), merged and pushed (`41f0e503`): the whole item is in `docs/open-archive.md`, ⏸️ item 3 as at `41f0e503`. What is left open, word for word:)* 🎨 **YOUR LARKSPUR NOTES (THE ART) … the villagers' parts kit — your *"yes to the parts kit, go on"* — stage 1, everyone walking empty-handed painted (A569, sheet 12, `villagers-painted.md`), merged (A571): ⏸️ yours, the go for stage 2 (walking with tools and loads).** … Read `larkspur-1221-art/NOTE-for-joe.md` in the notes folder with its sheets (6–13).
- ⏸️ 🎨 **YOUR STONEBRIDGE NOTES, PAINTED — ✅ MERGED INTO `main` AT YOUR WORD (*"Merge all the art"*, `6d1137f7`) AND PUSHED WITH IT (`68a55036`), IN YOUR PLAY FOLDER — ⏸️ yours: the two calls left (A550–A558, `beasts-painted.md`).** *"All but the cemetery"*, your pick of the mocks (`stonebridge-picks.md` in the notes folder): every animal in watercolour (✅ built, A550, A552 — but Tobin's two oxen, drawn with his drawn wagon: ⏸️ yours whether to paint the wagon and team together), notes rising from Perrin while they play (✅ A553, beside the song bubble while it is up), a ploughed headland round the fields (✅ A554), post and rail round the barn smoothed through the tile steps under the trees (✅ A555), the quarry and mine painted (✅ A556). Household fences: ✅ every one in woven wattle after your reference (A557; for every tier — ✅ your *"Every house"*, 2026-12-21). ⏸️ **Yours, not mocked:** whether the square stubble patches take the field's soft edge.
- ⏸️ **THE THREE REVIEWS' FIXES, IN YOUR ORDER — *"Yes, that order"*: A quick fixes, then D speed, then B the screen says two
  things, then C the economy; family sigils after them (the reviews of 2026-12-17, in the notes folder: `review-combined.md` and the
  three reports).** ⭐ **ALL SIX PUSHED, 2026-12-18 (`9d170821..5d91bd93`, at your *"ok"*)** — read each *"NOT PUSHED"* below as pushed. ⭐ **And pushed again, 2026-12-18 (`4d1209f6..5195c89b`, your *"push"*, D1308):** the clay pit and F5 (D1303), the fish heap (D1305) and iron tools on the smithy's list (D1307) — read their *"NOT PUSHED"* as pushed too. **Your answers (D1294):** the mill's switch *"leave it off"*; *Jesus* *"sure, leave it blocked"*; B1's open word, *"herder instead of heardsman"* — ⭐ merged into `main` at your word (`2e1c3296`, D1295), NOT PUSHED; your play folder wants a re-import for the herder's icon *(read "🔨 being built on `slice/herder`" until D1295)*; the Release suite and Phase 7's close *"will wait for updates"*. ⭐ **A merged into `main` under your overnight word (`e7a85c83`, D1283), NOT PUSHED — ⏸️ yours: pushing, and its calls** — the bakery
  fired from the woodpile, a blocklist of joined names, the docs' drift, and the dead code; its calls stand unless you say:
  *Jesus* blocked with the four *Pen-*/*Pin-* names, matched whole (not as a substring, which would rename the Ranalds). ⭐ **D merged into `main` under your overnight word (`3b445231`, D1285), NOT PUSHED** — the suite 37½ → 15¼ minutes
  (`sim-speed.md`); its calls stand unless you say. ⭐ **B1, the screen's words, merged under your overnight word (`d504bb1d`, D1287), NOT PUSHED** — its calls stand
  unless you say (`screen-words.md`); ⭐ **B2, the windows, merged too (`8bb70b65`, D1289), NOT PUSHED** — its calls stand unless you say; ⭐ **B3, the style rules, merged too (`477358a8`, D1291), NOT PUSHED** — its calls stand unless you say, and three of its findings are yours (`screen-words.md` B3: the categories, the *"1"*, one header builder) — two answered 2026-12-18: the categories *"use the rule for the sawpit and mason's yard, but leave the tailor where i put it"*, the *"1"* *"drop the "1" only for buildings a village can have just one of, like the town hall"* — ⭐ merged into `main` at your word (`c806a3b2`, D1297), NOT PUSHED; ⏸️ yours from it: the clay pit, a raw source, still under Works — your *"move it"*, 2026-12-18: built (D1302) and ⭐ merged into `main` at your word (`ffebf656`, D1303), NOT PUSHED: the clay pit under Resources, the kiln still in Works *(read "🔨 being built on `slice/claypit-resources`" until D1303)* *(read "🔨 being built on `slice/bar-and-names`" until D1297)*; ⭐ **C, the economy, merged too (`d82cd0a0`, D1293), NOT PUSHED** — its calls stand unless you say; ⏸️ **yours from C** (`economy-review.md`): the mill's counter switch, built and shipped off (F2); one village-wide order for hearths and roofs (F5) — ✅ **parked at your *"yes"*** (D1302, 2026-12-18) after a read-only check: no home burned in 90 village-years, firewood never ran out; reopen it if a played village loses a home to fire, or runs out of firewood while its woodcutters work; and F7, F11, F13 and F8 — F8, the fish heap, your *"yes"* 2026-12-18: built (D1304) and ⭐ merged into `main` at your word (`f1791aea`, D1305), NOT PUSHED — a fisher casts only what the hut can take; the heap already on the ground is carried in as before, while a store set to take fish has room (Ravenscar's one granary for fish is full: tick fish on a second to clear it) *(read "🔨 being built on `slice/fish-heap`" until D1305)*; F13 answered 2026-12-18, *"church only, at 30"*, built (D1298) and merged, not pushed (D1299); and a "new" mark on a card's dropdown, your *"your reading of the drop down is right"*, built (D1300) and merged, not pushed (D1301); and iron tools marked on the smithy's list, your *"From the first smithy"* (2026-12-18): built (D1306) and ⭐ merged into `main` at your word (`e9f3946c`, D1307), NOT PUSHED — iron tools marked until a smithy's list is opened; a save whose smithy already forges iron has seen it (77 of your 78 do) *(read "🔨 being built on `slice/forge-new`" until D1307)*. *(Read "C being built on `slice/review-economy`" until D1293; read "C not claimed" until C's claim; read "B3 being built on `slice/review-style`" until D1291; read "B3 the style rules to come" until B3's claim; read "B2 being built on `slice/review-windows`" until D1289; read "B2 the windows… to come" until B2's claim; read "B1 being built on `slice/review-words`" until D1287; read "B and C not claimed" until B1's claim; read "D, B and C not claimed" until D1284's claim, and "D being built" until D1285; read "A being built" until D1282's checks, and "NOT MERGED — whether to merge it" until D1283.)* ⏸️ **Yours, not touched by A:** whether Phase 7 is closed and
  what its gate is; whether the local suite runs in Release (CLAUDE.md's first check).
- ⏸️ **FIRE, WEAR, WARMTH — the materials made different from each other (your Ravenscar queue, item 3): slate a roof that never
  burns, roof tiles a roof that wears much more slowly, bricks a brick hearth that cuts winter firewood (the manor keeps its bricks,
  cut stone stays for the church, manor and kiln); and your answer to `materials.md §12` call 1, *"yes, forge does burn firewood"* —
  ⭐ merged into `main` at your word (`6e2a2d23`, D1275), PUSHED — ⏸️ yours: the numbers if you want them
  otherwise** — tiles wear a third as fast and still burn; a hearth is 10 bricks and burns a third less (`materials.md §13.6`, each
  with the option passed over); they stand unless you say. *(Read "NOT PUSHED", and pushing as yours, until D1282: `origin/main` at `9d170821`, 2026-12-17.)*
- ⏸️ **GROUPED STORE TOGGLES — your Ravenscar note, round two (`joe-r2-5-granary7-list.png`): *"the granary window needs an all on/off
  toggle and logical category grouping with its own on/off toggle for each category. same with market and warehouse and stores (the
  same category grouping, that is), trading post, etc, and the 'more' dropdown menu"* — ⭐ merged into `main` at your word (`a476c11d`,
  D1273), PUSHED.** Every store's card now opens with **All** and lists its goods under
  fourteen headings, each with its own toggle (✓ all taken, ✕ none, – some; a click takes the lot, or refuses it when all are taken).
  The same headings on the Stores list, the trading post's Keep and Buy in, and *more ▾*. The groups live in the data file
  (`goods_groups` and each good's `group`), so a modded good gets a heading without code. **Your calls, as I set them (D1272) — they stand unless you say otherwise:** the
  fourteen groups and their names (Grain and bread · Meat · Poultry and eggs · Fish · Dairy · Garden · Fruit and honey · Gathered ·
  Drink · Fuel · Building · For the trades · Tools and clothing · Healing); headings that **don't fold away** (folding passed over);
  the groups **replace** FOOD / MATERIALS / FUEL & GOODS on the Stores list, its food ⚠ moving to the head row. Spec: `hud.md §9.8`. *(Read "NOT PUSHED", and pushing as yours, until D1282: `origin/main` at `9d170821`, 2026-12-17.)*
- ⏸️ **A WRAPPED BODY SAYS WHO IT IS — your Ravenscar note, round two (`joe-r2-2-wrapped-body.webp`, the notes folder): *"when the
  player clicks on a wrapped up body, it should say what/who they are clicking"* — ⭐ merged into `main` at your word (`87bf4357`, D1271),
  PUSHED.** A click on the cloth now opens that person's page, as a grave's stone does, and the page ends with where they lie
  and why nobody has come for them: *"Lies where they fell, waiting for a grave — the village has no cemetery yet."* (or *"the number of
  groundskeepers is set to none"*, *"every grave is taken"*, *"nobody keeps the cemetery"*; nothing more while a keeper is on the way).
  ⏸️ **Yours to overrule:** the page rather than a line in the ground's *What's here* naming them. *(Read "NOT PUSHED", and pushing as yours, until D1282: `origin/main` at `9d170821`, 2026-12-17.)*
- ⏸️ **RAVENSCAR'S BUILDERS, THE GOODS ON THE GROUND, AND THE MASON'S YARD — ⭐ merged into `main` at your word (`a1417a82`, D1268), PUSHED.**
  Your words on the write-up (`ravenscar-builders-mason.md` in the notes folder): *"All five, as recommended"* — A, a builder
  carrying a site's goods is never sent on a family errand; B, a second builder fetches what the site still owes, never a
  duplicate; C, the ground message says why the goods lie there; D, the mason's yard learned at 1,000 stone laid in buildings;
  E, the yard stops filling cut stone and slate nothing needs. **Built (D1264–D1267).** ⏸️ **Yours:** the ground's words (C,
  D1265); the numbers 40 cut stone and 20 slate (E, D1267) — a save that already holds 300 and 200 keeps them, yours to lower in
  Stores; and the three guards A moved, re-set at your *"Re-set and merge"* (D1267's checks): the neglected-valley departure
  guard at 25 years (was 15), its golden at 20 (was 15), the tavern's guard on seeds 1–12 summed (was seed 9 alone). *(Read "NOT PUSHED", and pushing as yours, until D1282: `origin/main` at `9d170821`, 2026-12-17.)*
- ⏸️ **RAVENSCAR'S FISH HEAP AND THE HALF-DROWNED HUT — your Ravenscar queue item 5; measured (D1279).** ⭐ **Built on `slice/hut-cart-room` (D1280)**, your *"Build (A)"*: a hut is emptied only as far as the
  stores have room, and a fisher's or hunter's food that finds the room gone goes back into the hut, not onto the ground —
  Year 70 replayed, 123 fish onto the heap (one fresh catch with the hut full) against 662. ⭐ **Merged into `main` at your
  word (`28149a61`, D1281), PUSHED.** ⏸️ **Yours:** the heap already on the ground waits for the granary's
  room — tick fish on a second granary to clear it at once. **Was: nothing built, yours to
  call.** Your note: a fish heap at (−9, 11) grew from 2,453 to 3,568 by Year 70 with nobody carrying it, and the fishing hut is
  drawn half over the water. Read from copies of `ravenscar-pine-timber-15` (`tools/harness/ZzFishHeap.cs`, and the save opened
  in a window). **The heap lies on the tile of granary 6, the one granary by the river — the only store of seven set to take
  fish** (the other six are set not to; the village's *"why"* says so). **Every fish added to it came off a hut's store:** a
  fisher empties the hut with its cart, **three armfuls (240) whatever room the granary has** — it is nearly always full of
  other food, takes the 20 or so it has room for, and the rest is set down at its door (D370's rule for a load with nowhere
  to go). Year 70 replayed: six such trips put 662 on the heap (759 went in off it); every fish taken off it went in an armful at a time, when the
  granary had room. **And the heap stops the fishing:** it counts against your fish limit of 2,500 (D407), so the fishers
  stand down while the village eats from 20–200 fish in its stores — the catch is on the ground, under the granary's roof,
  where nobody sees it. **The hut:** it stands on a grass tile, as placed; the river's drawn edge curves through that tile,
  so half its roof is painted over water (the granary beside it too) — 🎨 **the art lane's: the shore drawn under a
  building's own tile.** ⏸️ **Yours, my recommendation first:** (A) ⭐ a hut's store is carried out only as far as a store has
  room — the cart takes what the granary will hold and the rest waits in the hut, counted and fetchable by a marketer, never
  set on the ground; (B) also let the heap be carried to a market with room (undoes D199's *"never the market"* for a heap);
  (C) change nothing in the sim — tick fish on another granary in Stores, which fixes this village today either way. *(Read "NOT PUSHED", and pushing as yours, until D1282: `origin/main` at `9d170821`, 2026-12-17.)*
- ⏸️ **NO WINDOW TALLER THAN THE GAME'S WINDOW (D1262) — ⭐ merged into `main` at your word (`dc9e1b2c`, D1263), PUSHED.** Your note: *"same fix needs to happen for the granary window. all windows should never be taller than the game's window."* Every window and card now stops at the screen's height and scrolls below its title bar — one mechanism, so a new window gets it too; a card that would run off the bottom moves up onto the screen. ⏸️ **Yours:** the options passed over — capping every window above the tool bar (as Stores and Lore are), stopping a dragged window from hanging off the bottom (today only cards are put back), or the scroll bar shown only when needed with the window widening for it. *(Read "NOT PUSHED", and pushing as yours, until D1282: `origin/main` at `9d170821`, 2026-12-17.)*
- ⏸️ **THE STORES WINDOW SCROLLS (D1260) — ⭐ merged into `main` at your word (`4ed7e29f`, D1261), PUSHED.** Your note: *"the stores list is too tall for the window - needs a scroll bar and/or a redesign"*. The list is now as tall as your screen allows above the tool bar, then it scrolls; every row is reachable at any window size and at the largest text size. ⏸️ **Yours:** the options passed over — collapsible headings (Food, Materials…), two columns, or hiding goods the village has never had (not taken: a good you can make must be settable before you have any). Say if you want one of them instead. *(Read "NOT PUSHED", and pushing as yours, until D1282: `origin/main` at `9d170821`, 2026-12-17.)*
- ⏸️ **EMPTY ON THE CART NOW SAYS WHY (D1258) — ⭐ merged into `main` at your word (`a1840d46`, D1259), PUSHED.** Your note: *"Willowdale cart, clicking "empty" doesnt have any effect."* The cart was already closed (the chest isn't cargo, D1256), so the click changed nothing and said nothing. Now Empty on it says, in the village log: *"Nothing in the cart goes to a store: what is left is the founders' chest — 9 remedies, which only a herbalist's hut keeps. Pull the cart down and the chest goes with it."* An empty store says it's already empty. The Removal tab's Empty tool says the same (it had said *"back in use"*). ⏸️ **Yours:** whether a line in the log is the right answer (the other option was greying the button out with the reason on hover). *(Read "NOT PUSHED", and pushing as yours, until D1282: `origin/main` at `9d170821`, 2026-12-17.)*
- ⏸️ **7H, BUILDING MATERIALS (`phase7-content.md §4`) — ⭐ merged into `main` (`6ed79bb3`, D1257), PUSHED (D1255, `specs/materials.md`)**,
  under your overnight word, *"power through the rest of the content packs with your best judgment"* (relayed by the coordinator,
  2026-12-16), and *"Yes, keep going"*. **Four new buildings, learned by doing** (Lore, on existing lanes): the **sawpit** once
  3,000 logs have been felled (a sawyer saws 20 logs into 20 **planks**); the **mason's yard** the first spring a quarry stands (the
  node fogged since D789 opens — a mason dresses 20 stone into **cut stone** or splits it into **slate**, whichever the village
  holds fewer of, and the card says why); the **clay pit** and the **kiln** once the ovens have baked 2,000 bread (a clay digger
  digs **clay** from the bank, a potter fires it into **bricks** or **roof tiles**, burning 3 firewood a firing from the nearest
  woodpile). **Thatch is a roof, not a good** (your §8 row, folded; yours to put back). **The church** is now 20 planks, 40 cut
  stone, 20 slate and **the manor** 30 logs, 15 cut stone, 30 bricks; the church waits in the bar until the sawpit and the mason's
  yard are learned, saying why (marked then, its site waits for planks until you build a sawpit); **anything the village raises by itself** (homes, rebuilds, a fire's rebuild, a chapel's church) pays the
  old logs and stone until a workshop that makes the good stands, so nothing strands. **⭐ The roof answers fire:** once a
  mason's yard or a kiln stands, a building that can burn shows **Roof in slate (6) · Roof in roof tiles (6)** on its card (3 a
  tile); the builders lay it, and it **never burns again** — drawn in its new roof. A *better kiln* (the potter's technique) fires
  24 from 20. ⏸️ **Yours:** every call is the slice's recommendation (spec §0, eleven calls, the option passed over named in each),
  and six answers the build found (spec status line). ⚠️ **Numbers to look at** (copies of your saves, the four raised, two years):
  each chain **fills its limits in a year and stands down** — only the church and the manor ask for them (spec §12 item 2); firewood
  held fell 200–500 the first year with the kiln lit (none went short). ⚠️ **Left open (spec §12):** the forge may idle as the kiln
  did (*both in one store*) — not measured; the seven kinds drawn in slate or tile that burn. 🎨 **For the art lane — ✅ BUILT ON `art` (A512, `specs/materials-art.md`) AND MERGED INTO `main` (A513, `04578d81`), PUSHED; every
  pick mine under your overnight word (A511) —
  yours to overrule** (`materials.md §8`): the sawpit a shingled saw shed over the pit, the long saw through the log while it saws;
  the mason's yard a slated lean-to over the banker, a tooled block or a slab split into slates by what it makes; the clay pit a
  turf shelter on the bank over the wet cut, the spade and cut clay while it digs; the kiln a boards-brown shed and a brick dome
  smoking from its crown while it fires, bricks or tiles stacked by what it makes; a re-roofed building in its roof's own colour
  (slate a dark grey, tiles terracotta); the six goods carried, piled and painted, the four trades' tools and icons, four cards.
  ⏸️ **Still yours:** the seven kinds drawn in slate or tile that burn — not touched. *(Read "NOT PUSHED", and pushing as yours, until D1282: `origin/main` at `9d170821`, 2026-12-17.)*
- ⏸️ **7G, THE KITCHEN (`phase7-content.md §4`) — ⭐ merged into `main` (`67c822bd`, D1254), PUSHED (D1253, `specs/kitchen.md`)**,
  under your overnight word, *"power through the rest of the content packs with your best judgment"* (relayed by the coordinator,
  2026-12-16). **Milk:** a barn of cattle or goats with a herdsman teaches **the creamery** the next spring (a Lore node under
  *Cloth and hide*); while a creamery stands, the herdsman milks in spring and summer, a head a day, and the barn's card says so —
  with none standing, *"nobody milks them"*. Milk is not food. A **dairy hand** makes 20 milk into 20 **cheese**, worth 2 a unit as
  bread is (butter folded into it — a row you approved in §8, folded by the *"no two names for one yield"* bar; yours to put back).
  **The smokehouse** (a Lore node under *Fire and materials*) is learned once the village has brought in 20,000 meat and fish all
  told; its **smoker** turns 20 fish (or a meat picked on its card: *Smokes: fish · meat · pork …*) into 20 **smoked fish** or
  **smoked meat**, worth 2, burning **3 firewood a stint** and never the homes'. Nothing is sold as keeping (nothing rots). **The
  pot:** the first cheese or smoked batch puts a pot on at the tavern (a moment, no pause); the keeper carries food from the
  nearest store, a share of every food group, up to 20 meals' worth, and anyone who comes in of an evening hungry enough eats a
  meal from it — a share of every group in the pot, worth 2 a unit. The tavern's card says *"A pot on — 9 hot meals, of 3 food
  groups …"*. **Techniques:** a master miller works out *a better mill* and a master baker *a better oven* — a fifth more flour or
  bread from the same while known (D522's *"never bigger"* set aside for techniques alone). ⏸️ **Yours:** every call is the slice's
  recommendation, yours to overrule (spec §0, thirteen calls, the option passed over named in each).
  ⚠️ **Numbers to look at** (measured on copies of your saves, both buildings raised, two years): smoked fish 1,020–3,100 a
  year in each village of 50 and more; **the pot is a small feed**, 48 to 138 food a year (the cups come first, and a busy
  tavern's are rarely full); **cheese only 240, then 660 at Elderwood** against the 840 its cattle can give, because **the milk
  waits in the barns** (350–850 held): the herdsman carries it after the hay, a laborer once the barn is half full. **Yours:**
  recommended, the herdsman carries the milk before the hay once the barn holds a creamery's making (`kitchen.md §5.2`).
  Hollowmere ran 87 firewood short in a winter with the smokehouse lit (the homes keep theirs). ⚠️ **Left open:** the mill's and the oven's own cards don't yet say *"24, not 20"* (the
  technique shows where every technique does). 🎨 **For the art lane — ✅ BUILT ON `art` (A509, `specs/kitchen-art.md`) AND MERGED INTO `main` (A510,
  `22fefce6`), PUSHED; every pick the recommendation under your overnight word (A508) — yours to overrule** (`kitchen.md §8`): the creamery a
  cool stone-slab dairy with no chimney, its cheese press and board, and while it works the plunger churn, churns of milk and new
  wheels; the smokehouse a board shed with a louvre along its ridge, smoke seeping from both vents while it is lit, its drying rack
  hung with kippers or dark flitches by what its card smokes, its wood stacked by it; the tavern's pot on a tripod over embers in
  its yard while it holds food, steaming; churning, smoking and cooking drawn as the buildings' own looks, since the dairy hand,
  the smoker and the keeper work indoors; the herdsman crouched milking with a pail in spring and summer while a creamery stands;
  milk carried on a yoke, cheese as a wheel in the arms, smoked meat a flitch on a cord, smoked fish a string of kippers, piled as
  churns, wheels, flitches and kipper bundles; eight icons and two build cards. ⏸️ **Yours to look at:** the milker stands where
  tending puts him, not always by a cow; and the creamery's roof wears the kind's own pale colour, so its slabs read cream. *(Read "NOT PUSHED", and pushing as yours, until D1282: `origin/main` at `9d170821`, 2026-12-17.)*
- ⏸️ **7F, THE FARMYARD (`phase7-content.md §4`) — ⭐ merged into `main` (`0211d85f`, D1250), PUSHED (D1248–D1249, `specs/farmyard.md`)**,
  under your overnight word, *"power through the rest of the content packs with your best judgment"* (relayed by the coordinator,
  2026-12-16). A barn's card now offers **Keep: cattle · sheep · pigs · hens · goats**. **Pigs** live on the barn's *wooded*
  pasture only (three wooded tiles a head — open grass holds none), breed fast, and each autumn the herdsman kills all but a
  quarter for **pork** (250 a pig, and a hide); the winter's hay is for the quarter kept. **Hens** take a tile a head, lay **eggs**
  every second day of spring and summer while a herdsman is there to gather them, and are thinned by half in autumn for
  **chicken** (poultry, beside 7E's wildfowl). **Goats** are the one kind whose pasture may be painted on **steep ground**, where
  everything else is refused (*"Too steep to build on — only goats graze steep ground."*); meat and hides, milk is 7G's. A master
  herdsman works out ***selective breeding***: every herd breeds a quarter faster. Turnips stay a garden food, not fodder. Pigs and
  hens come on the boats from downriver, goats from upriver, half the boats each, ordered at the post as sheep are. Pork, chicken
  and eggs appear in your lists the day the village first has one. ⏸️ **Yours:** every call is the slice's recommendation, yours to
  overrule (spec §0, eight calls, the option passed over named in each). ⚠️ **Numbers to look at** (posed on copies of your saves, D1249):
  Elderwood's barn kept as pigs would give some 2,500–3,500 pork a year on the 27 wooded tiles it already has. ⭐ **Hollowmere's
  stall is traced and fixed (D1251):** it was not your meat limit — one carrier at a time emptied the barn (the herdsman, or one
  laborer while 24 rested), so the kill waited on room and stood at 7 of 16 all winter. A pig or hen barn now takes a laborer for
  each quarter of its room filled with food (four when full). Its third year's pork went from 1,000 to 3,000 and the herd no longer
  falls to 2. ⚠️ Hollowmere's granary is about 15 tiles from that barn, though, so its kill still runs into winter (9 of 17 left
  at one autumn's end, the 4 kept reached by spring): a granary by the barn is the answer in play. Hens start slow: 4 hens are 26 after two years. Goats need a barn placed by steep ground — none of yours is.
  🎨 **For the art lane — ✅ BUILT ON `art` (A506, `specs/farmyard-art.md`) AND MERGED INTO `main` (A507, `95bdfca7`), PUSHED; every pick the recommendation under
  your overnight word (A505) — yours to overrule** (`farmyard.md §8`): pigs pink and low, one in three spotted; hens russet, white
  or grey, pecking; goats lean and long-legged, horned and bearded, in three coats; this year's piglets and chicks drawn young in
  spring and summer (the heads above the winter stock); a sty (a muddy pen, lean-to and hurdles) or a coop (thatched, on legs,
  with its ladder) or the goats' hay rack in the barn's yard, salt barrels or egg baskets while pork or eggs wait; the herdsman
  feeding the hens from a basket of grain, and at the slaughter in a linen apron with a basket of salt — the salting, not the
  blow; pork carried as a ham, chicken as a brace of dressed birds, eggs in a basket, and piled the same; six icons. ⏸️ **Yours to
  look at:** pigs stand on the open grass of the pasture too, though only its wooded tiles feed them (where the sim scatters the
  herd) — say if they should keep to the trees, which is a systems change; and the herdsman salting at the slaughter stands on
  the barn's tile, so over its roof. The stand-ins it replaced: the barn drawn as a **coop** when it keeps hens and a
  **sty** when it keeps pigs (today the barn as it is); **pigs, hens and goats** on the pasture, side-on as the cows and sheep (today
  a coloured disc a beast — pink, white, brown); icons for **pork, chicken and eggs** (today flat colours) and the trading post's
  Beasts-tab pictures of **a pig, a hen and a goat** (today the barn's picture) — all six on the probe's list of pictures owed; the herdsman **gathering the eggs** and **at the slaughter** (today the tending and culling poses, the card's
  words saying which). *(Read "NOT PUSHED", and pushing as yours, until D1282: `origin/main` at `9d170821`, 2026-12-17.)*
- ⏸️ **7E, THE WILD SPLIT (`phase7-content.md §4`) — ⭐ merged into `main` (`90e8db64`, D1247), PUSHED (D1245–D1246, `specs/wild-split.md`)**, under your overnight word, *"power through the rest of the content packs with your best judgment"* (relayed by the coordinator, 2026-12-16). Your foragers bring **nuts** (the deep wood) and **roots** (its edge) in the autumn, berries and greens the rest of the year; your hunters bring **venison** from the deep wood, **boar** from its edge, **wildfowl** from the riverbank (the poultry group's first food) and, once a master hunter works out ***trapping***, **rabbits** by the fields. Nuts and roots count against the forage limit, the game against the meat limit. ⏸️ **Yours:** the six calls (spec §0), each decided on the slice's own recommendation with the option passed over named — overrule any. ⚠️ **In your villages as they stand every lodge is deep in the woods**, so you will see venison and boar, not fowl or rabbits, until a lodge is placed by the river or the fields (spec §6). 🎨 **For the art lane — ✅ BUILT ON `art` (A503, `specs/wild-art.md`) AND MERGED INTO `main` (A504, `38cf83d3`), PUSHED; every pick the recommendation under your overnight word (A502) — yours to overrule** (`wild-split.md §8`): the game drawn by the sim's own ground — deer in the deep wood, a low dark boar with crest and tusk at its edge, a mallard pair on the water by the riverbank, rabbits sitting and hopping on the fields (one open tile in 18; rabbits shown before trapping is known); the hunter trapping lays the bow by — a coil of cord on the way, bent over peg and noose at the run, no arrow; venison carried as a leg with its hoof, boar as a joint with rind, rabbits and fowl as a brace from the shoulder, nuts and roots in baskets, and piled the same; six icons. ⏸️ **Yours to look at:** the rabbits are drawn darker and larger than life so they read on ploughed earth and snow — say if they should be smaller. The stand-ins it replaced: the stores' colours, deer only, the bow for every hunt. ⭐ **Your Ravenscar notes (A514, `wild-art.md §5`) — ⭐ MERGED INTO `main` AT YOUR WORD (*"merge ducks"*, `58a637fc`, A515), PUSHED:** the ducks swim up and down a straight reach of the river by their bank, gliding and resting by turns (they had crept 0.003 tiles a second and jumped where their drift met the bank), the duck trailing the drake round each turn; about one rabbit hop in three is led by a run of four tiny hops. *(Read "NOT PUSHED", and pushing as yours, until D1282: `origin/main` at `9d170821`, 2026-12-17.)*
- ⏸️ 🎨 **GOODS ON THE GROUND UNDER THE TREES (A514) — your Ravenscar note; ⭐ YOU PICKED B, BUILT ON `art` (A516, `specs/heap-tags.md`) AND MERGED INTO `main` AT YOUR WORD (*"Merge B"*, `69492802`, A517), NOT PUSHED — ⏸️ yours: pushing.** Your words: *"the forage on the ground should be below the canopies of trees - is there a better, different, novel, or innovative way we can tell the player that those goods are on the ground?"* Today the heaps are drawn over the leaves on purpose (your call 4, A159). Three options, each with the heaps under the leaves, mocked on a copy of your Ravenscar (`ravenscar-goods-*.jpg` in the notes folder): **A** the piles glimpsed faintly through the leaves; **⭐ B** a small parchment tag over the leaves on a string to the piles, each good's icon and how much, only where the leaves hide them; **C** a dashed outline, as a building site shows through. ⏸️ **Yours:** the pick. *(✅ B — *"B, and merge ducks"*; built A516, merged A517.)* ⚠️ For the systems lane, reported not chased: 741 roots, 137 nuts and 216 forage lay at your forager's hut and 2,453 fish at (−9, 11) on the copy (Fall Y36), *"still to be carried in"*, with one laborer.
- ⏸️ 🎨 **THE DRY BANKS REBUILT ONLY WHEN SOMETHING THEY DRAW CHANGES (A526) — the code review's finding on A524, your *"Yes, that order"* to the triage's bundle A; BUILT ON `art` AND MERGED INTO `main` UNDER YOUR OVERNIGHT WORD (*"power through and ill review in the morning"*, 2026-12-17 23:35; `4a26261c`, A527), NOT PUSHED — ⏸️ yours: your morning review, then pushing.** A524's ground under the buildings was made again at every crop and tree change, 89 times in a played year of Ravenscar at up to 0.7 s apiece; now only when a building or the water changes — 11 that year, the dearest 87 ms — and the pictures are the same to the byte (`river-drawn.md §12.2`). Note `ravenscar-art-4.md` in the notes folder.
- ⏸️ 🎨 **RAVENSCAR, ROUND TWO — THE ART LANE'S FIVE (A518), BUILT ON `art` AND MERGED INTO `main` AT YOUR WORD (*"keep the tick on, merge into main, ill pain over it"*, `a60af082`, A519), NOT PUSHED — ⏸️ yours: pushing.** Your notes, answered in `ravenscar-art-2.md` in the notes folder with pictures (`art2-*.jpg`): **(1)** a Settings tick, *"tag goods on the ground under the trees"*, turns every heap tag off at once (`heap-tags.md §6`) — ⏸️ **it starts on** (A159: overflow under the trees stays findable), **yours to flip**; **(2)** the brown lines on the path at (7, 4) are your housing zone's dashed edge round a two-quarter-tile hole in its paint — ⏸️ **yours:** paint over it, or have the map skip outlining holes smaller than a tile (not built); **(3)** the fish and the cart were on land in the sim and drawn on the water — fixed, a heap or cart is drawn on its first dry side (`heap-tags.md §7`); **(4)** the water parts round a bridge's piers, eddies peel off below them, the long straight wake lines cut short (`river-drawn.md §11`); **(5)** the animal is a wild boar in your winter woods, not on water or ice — no change. ⚠️ For the systems lane, reported not chased: 3,568 fish lying out at (−9, 11) by Y70 (2,453 at Y36), and the fishing hut drawn half over the water. *(✅ Your answers (A519): the tick stays on; you paint over the hole at (7, 4) — the map's skip not built; merged.)*
- ⏸️ 🎨 **THE SKIES — BIRDS BY THE SEASON, FISH JUMPING, RAIN, A CLOUD FRAME AT THE FARTHEST ZOOM (A520), BUILT ON `art`, NOT MERGED — ⏸️ yours: a look, then merge or not.** Your words: *"Birds flying, taking off, landing (seasonally) - fish jumping in water, cloud vignette around the edges when fully zoomed out (with medieval water paint style)"* and *"rain effect"*. What you'll see (`specs/skies.md`; pictures and GIFs `skies-*` in the notes folder): **geese** in a V crossing north in spring and south in autumn; **small birds** taking off from the trees and landing a few trees on, busiest in spring, few in winter; **crows** gleaning the fields from autumn into early winter; **fish** leaping side-on and leaving rings, most in summer; **rain** — light streaks and rings, a few showers a season, none in winter and **none in a dry year**; and at the farthest zoom **painted clouds round the view's edges**, half gone one step in and gone two steps in. ⚠️ **Two things the sim does not have, said rather than invented:** no *"raining now"* fact (the showers are drawn from the calendar and the seed, as the snowfalls are; nothing waters a field), and no fish in the water (the jumps are the same everywhere). ⏸️ **Every look call yours to overrule** — eight picks with what was passed over, `skies.md §9`. ⚠️ `Main.cs` (four probe prints), `VillageMap.cs` (three draw calls) and `VillageMap.Watercolour.cs` are view files outside the art table; a test merge with `main` is clean. fps: nothing at play zoom, about 7 ms at the farthest zoom (the frame's). *(✅ Your look (A521): *"birds & fish = yes"* — kept, and merged into `main` at your *"Yes, do both"*; *"clouds & rain - put on hold for now. not sure if i want to pursue."* — ⏸️ **taken out of the code, whole at `32780d8c`**, `skies.md` §4–§5 kept as the record. ⏸️ **Yours:** whether the rain or the cloud frame ever come back.)* *(⭐ Birds and fish merged into `main`, `d3ccf902` (A522), and PUSHED at your *"push"* (A523); your play folder moved to it.)*
- ⏸️ **7D, THE FIELDS AND THE KITCHEN GARDEN (`phase7-content.md §4`) — ⭐ merged into `main` (`e9267b24`, D1244), PUSHED (D1241–D1243,
  `specs/fields-garden.md`)**, at your *"Start 7C's pictures and 7D, fields and kitchen garden, together."* (2026-12-15, typed in
  the coordinator's session), and your seven calls all as recommended (D1241). **Rye** (D1242): crop 6, learned when the first dry
  year is told, a quarter of it withering beyond water where wheat loses half. **The kitchen garden** (D1243): a cottage's or a
  manor's yard beyond the walls dug into up to four beds, one vegetable a year in turn (cabbage, onions, carrots, turnips, beans),
  sown and lifted by someone in the house with nothing else to do, carried to a store, lost if not lifted by the frost. Turnips
  are not fodder, and the lane in front of a gate is not in 7D (calls 7 and 8). Merged under your overnight word, *"power through the rest of the content packs with your best judgment"* (relayed by the coordinator, D1244). ⚠️ **And a
  number to look at again:** the yards were measured with the house's own tiles counted in (D1243's correction, spec §6) — beyond
  the walls a garden home averages about three beds, one in five has none, and a village's gardens lift some 7–10% of what it
  eats at 12 a bed. **And played on a copy of your Ravenscar, most gardens go unsown:** 3 of 12 garden homes had anyone free
  (your call 4 gives it only to someone with no job), a bed lifts 8–9 after vigour, and the year's gardens made 68 food against
  about 7,000 eaten (spec §6, D1243). Say whether that is right, or a garden should pull someone off work for a few days, or
  lift more. *(Two beds of 24, not four of 12, since D1386, at your "Yes, two beds": about the same food, from the same homes; who works them is still yours.)*
  🎨 **For the art lane — ✅ BUILT ON `art` (A500, `specs/garden-art.md`) AND MERGED INTO `main` (A501, `c3444885`), PUSHED; every pick the recommendation under your overnight word
  (A499) — yours to overrule** (`fields-garden.md §8`): rye painted in four stages and parched; the beds wattle-edged with three
  drills, bare, sown, growing and ready in each vegetable's own look; the gardener with the farmer's fork whatever the trade,
  sowing in spring, lifting in autumn; the five carried and piled in baskets; six icons. ✅ **Settled (A626):** where the yard
  is all garden, the washing line, privy and woodpile stood over the beds; at your *"Yes, move them"* they stand clear of them now,
  or are left off where there is no room. The stand-ins it replaced: rye's icon and its field in four
  stages (barley's look tinted grey until then); the garden beds — bare, sown, growing, ready, and the ready look per vegetable
  (today a dug square with three rows and dots of the vegetable's colour), and where the washing line and the privy go when the
  beds take the back of the yard (today they move to the tiles the beds leave, or over the beds where the yard is all garden);
  the five vegetables' icons (today flat colours); someone at work in a bed (today the plain walking figure). *(Read "NOT PUSHED", and pushing as yours, until D1282: `origin/main` at `9d170821`, 2026-12-17.)*
- ⏸️ *(Cut at D1239 — 7C orchards and bees (D1235–D1239), merged and pushed: the whole item is in `docs/open-archive.md`, ⏸️ item 1 as at `24fd60e9`. What is left open, word for word:)* ⭐ **The word before — merged into `main` (`e9267b24`, D1244), PUSHED (D1240, `pull-down-word.md`)**, at your *"pulling down an orchard: needs a warning - so do fields."* (2026-12-15, typed in the coordinator's session), and your three calls as recommended: Demolish on a farm or an orchard whose ground would lose trees, a standing crop or ploughed ground asks first — *"Pull down Orchard 1?"*, what is lost, *Pull it down* / *Keep it* — in the bridge's box; a bare one comes down unasked; the brush is unchanged and says after each stroke. **pulling an orchard down grubs up every tree with it, in one click,
  with no word before** — a farm's field does the same (D350); say whether a twenty-year loss should ask first (a confirmation) or
  only say it after (a log line), or stay as the field's rule. … 🎨 **For the art lane — ✅ BUILT ON `art` (A497, `specs/orchard-art.md`) AND MERGED INTO `main` (A498, `029f6365`), PUSHED; every call as recommended under your overnight word — yours to overrule** (`orchards-bees.md §8`) — the stand-ins it replaced: the fruit trees (apple, pear, cherry:
  young, growing, bearing with blossom, in fruit, bare in winter — today a flat green, russet in fruit, no tree drawn); the orchard
  (a small packing shed, worn and ruined) and the apiary (straw skeps on a bench, worn and ruined) — today glyph colours under thatch;
  the beekeeper (a veiled hat; *tending the hives* at the skeps — today a pale smock `#d8cfae` and a chaperon, the trade's colour honey
  amber `#c8901e`); the seven goods' icons and carried looks (apples, pears, cherries, honey, cider, perry, mead — today
  `GoodsPalette` stand-ins and ale's cask); the bees' reach ring (today the well's dots in honey's colour); the build-bar, Professions
  and Lore faces for the orchard, the apiary and the beekeeper. All nine names are on the probe's `ArtAwaited`. *(Read "NOT PUSHED", and pushing as yours, until D1282: `origin/main` at `9d170821`, 2026-12-17.)*
- ⏸️ **NO GOLDEN REACHES SHEEP AND WOOL, THE FOUNTAIN OR THE SHINING ROCK — FOR PHASE 7 (your *"Yes, merge as is"*, D1221, asked *"Merge it as is, and cover sheep and the gifts later?"*).** The Phase 6 golden (D1218–D1219, `specs/phase-6-golden.md`) pins the school, diet, fever and its herbalist, the infirmary, the well and the river bank, drought, blight, fire and the carter; W10's flock and W12's two gifts are guarded by their own tests only. A posed golden that reaches them is Phase 7's; not claimed.
- ⏸️ **FOR PHASE 7, FROM YOUR WALK (D1223) — not claimed:** (a) Tobin's beasts seen in tow behind his cart; (b) where bought beasts wait when no barn stands — a holding pen; (c) beasts walking from the cart or the trading post to the barn's pasture, and whether the trading post wants a bigger yard or a receiving pen for goods and beasts; (d) a pop-up for the unhoused — the top bar already says *N unhoused*, inked with a tooltip when the residential paint is full, and the log says once when a household has nowhere to build; first ask whether a louder count is enough.
- ⏸️ *(Cut at D1202 — the map's drawing, three fixes (D1192–D1195): the whole item is in `docs/open-archive.md`, ⏸️ item 3 as at `b4cf2610`. What is left open, word for word:)* Left for later: the herds (6.6 ms), the stores and carts (~5 ms) and the HUD (5.2 ms) are now the largest of the frame. ⏸️ **Not in it, your word:** the season-turn hitch (550–620 ms ticks) and a Release build. *(Moved out to Phase 8 at Joe's word, D1214.)*
- ⏸️ ⚙️ **PAVING FOLLOWS THE LINES; A PAVED SQUARE LATER (your *"1. yes 2. separate tool"*, A464; DESIGN §4 *Joe's ideas* 7) — FOR THE SYSTEMS LANE, NOT STARTED:** (a) the paving brush paves only tiles a worn line crosses and refuses, free, elsewhere — today it takes any worn tile, which is how your two Willowdale tiles at (2, −1)–(3, −1) were laid where the map shows grass; (b) a *paved square* tool of its own, unlocked after cobblestone, for a free-drawn gravel or cobble area. The art lane's A463 join, which drew any laid tile, is undone (A464) and kept in history for (b). *(Moved out to Phase 7 at Joe's word, D1214.)*
- ⏸️ *(Cut at D1213 — a building's history, pieces 1 and 2 (D1168–D1182): the whole item is in `docs/open-archive.md`, ⏸️ item 5 as at `50516529`. What is left open, word for word:)* piece 3 (names as links) a slice after it, at your word. *(Moved out to Phase 7 at Joe's word, D1214.)*
- ⏸️ *(Cut at D1202 — 🎨 the fountain painted, its water moving (A437–A438): the whole item is in `docs/open-archive.md`, ⏸️ item 21 as at `b4cf2610`. What is left open, word for word:)* Open, his if he wants it: the water on the people's clock (capped 1.5×) where the river keeps the game's speed (A46).
- ⏸️ *(Cut at D1202 — the trade window that ran off his screen (D1083–D1085): the whole item is in `docs/open-archive.md`, ⏸️ item 28 as at `b4cf2610`. What is left open, word for word:)* The region's window, whole on his screen, can still run off a game under about 1,270 wide.
- ⏸️ *(Cut at A489 — W6, health, its art-lane half done (`split_u` deleted from both shaders): the whole line is in `docs/open-archive.md`, ⏸️ item 8 as at `93f47f19`. What is left open, word for word:)* ⏸️ His play of piece 2's fever saves (*first-illness*, *autumn-warning*) asked too. *(D1220: those two no longer show it on today's build — `first-illness` is under D993's 15-person gate, `autumn-warning` warns a year late; the Phase 6 checklist uses Ashbourne and Ravenscar instead.)*
- ⏸️ ⚙️ **FOR THE SYSTEMS LANE, FROM THE ART LANE'S TIDY-UP (A489)** — ✅ the systems half built and merged (D1313, D1315): the binding, the list's line, the probe's question and `TextureAsBound` are gone, and the colour is painted only when asked for. ⏸️ 🎨 Left, the art lane's: the `valley_colour` uniform in `valley_terrain.gdshader:30`, and `terrain-shader.md`'s line that says it is bound. *As asked:* `split_u` is gone from both valley shaders, so `valley_colour` is sampled nowhere: the map still binds it (`VillageMap.Watercolour.cs:1199`), lists it in `WatercolourUniforms`, and the probe's `watercolour:` line asks its width; `ValleyTexture.TextureAsBound`'s summary (`ValleyTexture.cs:299`) and the comment at `VillageMap.Watercolour.cs:1198` still name `split_u`. Theirs to drop together — the uniform then leaves `valley_terrain.gdshader` with them — or to keep as it stands; nothing on screen either way.
- ⏸️ *(Cut at D1225 — 🎨 W10's pictures, the herdsman's pose approved (A397–A415, D1225): the whole item is in `docs/open-archive.md`, ⏸️ item 16 as at `a5c9f59c`. What is left open, word for word:)* A398's *a fleece on the grass for a day* waits on a per-head shorn time
- ⏸️ *(Cut at D1202 — 🎨 animations, the art queue's piece 3 (A275–A303): the whole item is in `docs/open-archive.md`, ⏸️ item 51 as at `b4cf2610`. What is left open, word for word:)* a true crossfade needs an offscreen layer, his call
- ⏸️ **A SOUND PASS — NEW, UNSCHEDULED (D963, §4 5).** The repo has no audio files; a third kind of work beside systems and art. Proposed alongside the chronicle. Phase 8's *audio bridge* is the plumbing, not this. Joe's to schedule.
- ⏸️ **A FIRST HOUR THAT TEACHES ITSELF — NEW, UNSCHEDULED (D963, §4 5).** No onboarding plan exists (one mention: `building-placement.md`'s *"gentle tutorial"*). Joe's to schedule.
- ⏸️ **GRADUATES HOLD THE COLD-WINTER WORRY FOUR TIMES AS OFTEN (found by D864's measurement, 2026-11-23; not built, not a slice yet).** On his 15 lived-in saves over ten years, 79 of 401 graduate adult-winters reached six days at the get-warm line against 132 of 2,733 for everybody else. The school's B(i) (D753) lets a graduate stay out toward `school_heed_percent` 80 beside the village, and W2 counts every day past `seek_shelter_percent` 50 as a cold day. Two of his rules pulling against each other: his to say whether a graduate's cold day should be counted at her own line.

- ⏸️ **THE PAUSE SCREEN'S HITCH — BUILT ON `slice/morale` (D805, 2026-11-20), ✅ MERGED WITH THE SLICE (D810), UNPLAYED;
  HIS EYES STILL OWED.** What to look for, in his own village from the main checkout (`.\run.bat`): **Esc pauses at once,
  no freeze and no villagers popping in**; *Load…* opens its list (it reads his saves as it opens — a blink, not
  seconds) and lists the save he just made; old-format saves still greyed. A save cut short now lists and is refused
  in words when picked (`title-and-pause.md §5.2`).
- ⏸️ *(Cut at D1202 — Joe's play notes of 2026-11-20, sorted by lane (A136–): the whole item is in `docs/open-archive.md`, ⏸️ item 84 as at `b4cf2610`. What is left open, word for word:)* Worth a look when a mill first grinds. … The two that still switch at once stay his to call; he has asked for neither.
- ⏸️ *(Cut at D1202 — 🎨 the villagers (A90–A95): the whole item is in `docs/open-archive.md`, ⏸️ item 92 as at `b4cf2610`. What is left open, word for word:)* The teacher's colour in `TradeGlyph.cs` is the systems lane's one line.
- ⏸️ **THE MAP TOWARD JOE'S CONCEPT — ⏸️ NOT BEING BUILT NOW (A489): his look ideas, never called, kept at his *"Go with your picks"* (D1207–D1208) (A65, 2026-11-13; `D:\Projects\brushes\concept\`, outside git). Straight down still wins (his call), and the interface comes after the map (his call). First piece: the hills' drawn edge (A66, `specs/hill-edges.md`), ⛔ REFUSED as a look (A67: *"cloud shadows"*). BUILT: **THE GREEN GROUND (A68, `specs/green-ground.md`, Joe's *"C"* on a mock)**: the grass's own ground a green by height, crests yellow and hollows deep, hachures down the steep banks from A66's lip, the brush and the tuft marks along the contours, the crowns a fifth deeper. Committed on `art` at his word (*"Run it, commit"*, `ecd91b8`), the four checks green. ⭐ **APPROVED in his own game (A69, 2026-11-14: *"Looks good"*).** ⭐ **MERGED INTO `main` AT HIS WORD (A70: *"Merge"*, `917f505`), PUSHED AT HIS WORD (A71: *"Push main"*, `origin/main` 2ded209..637ad86).** Next, his to call: the minimap, the new-game preview and the title backdrop on the green; the autumn and winter tints; paths, fields and zone washes on the green. ⚠️ Lighter than the mock he picked (the dots' floor, `green-ground.md §7`); the minimap, the new-game preview and the title backdrop are still parchment; autumn and winter unseen.** **Scope (Joe, 2026-11-13, via the main session):** *"exact style"* means the watercolour grass and ground; trees and buildings stay top-down; the panels come later. Next: the grass and ground matched to the concept. ⏸️ **Where it stands (A489):** the green ground merged and pushed (A70, A71); onto the green since — the paths (A72), the new-valley preview (A150), the title (A178–A191); the minimap still parchment (`Minimap.cs`, the systems lane's). Whether the autumn and winter tints and the zone washes on the green are still open, the log does not say plainly — left as it stands, not guessed. *(Read "🎯 being specced on `art` — " at its head and "🔨 being built on `art`, and BUILT" until A489.)*
- ⏸️ *(Cut at D1202 — a free building marked on wooded ground (D726–D727): the whole item is in `docs/open-archive.md`, ⏸️ item 110 as at `b4cf2610`. What is left open, word for word:)* ⚠️ Noticed, not built: a waiting free building cannot be taken back.
- ⏸️ *(Cut at D1202 — house tiers, *Rebuild older homes* and *Keep this house as it is* (D716–D724): the whole item is in `docs/open-archive.md`, ⏸️ item 112 as at `b4cf2610`. What is left open, word for word:)* the switches unplayed, his call
- ⏸️ *(Cut at D1202 — the four bridge fixes (D702–D710): the whole item is in `docs/open-archive.md`, ⏸️ item 117 as at `b4cf2610`. What is left open, word for word:)* ⚠️ Not posed in any guard: a villager who stands
  in a bridge's end tile but off its end point (a teleport, or a job whose standing place is the tile's centre) still re-plans as before.
- ⏸️ **THE MARKETER'S FIRST LEG AND THE LIMITS (D696–D697) — MERGED INTO `main` AT HIS WORD (D698, 2026-11-06), PUSHED, UNPLAYED; JOE PLAYS FROM
  `main`.** What to look for (a new game, format 12): the stock-limits panel's clothing and handcarts rows read 50 before he touches them; a
  marketer at home after a rest, with the market's cart parked, walks to the market first (*"walking to the market for its handcart"*) and
  leaves it pushing the cart, not on foot; a second marketer while the first has the cart still goes on foot (one pusher a building).
- ⏸️ **THE TRADES' CARTS (D692–D694) — MERGED INTO `main` AT HIS WORD (D695, 2026-11-06), UNPLAYED; JOE PLAYS IT FROM `main`.**
  What to look for (`.\run.bat` from the main checkout; **format 12** — a new game, or a save made on this build; a village with a workshop
  and carts racked): the marketer walking to the warehouse, pushing a cart to the market and leaving it there — a slate-blue chip beside
  the market (and the post, once one stands with a merchant); the market's card reading *"a handcart, 150 trips left"* and *"— out with
  Alys"* while a marketer has it; a marketer leaving the market with the rectangle behind the dot, putting three armfuls on the counter
  at once and parking it; a marketer who hauled a lodge's meat to the granary pushing the empty cart back (*"pushing the market's
  handcart back"*); the top bar's handcarts chip amber until the market has one too. **Two things ride in it and are his:**
  (1) ✅ ~~⚠️ **Half the counter trips are still on foot**~~ **his call (2026-11-06): the first leg, built — D696, `handcart.md §13.2a`,
  merged into `main` D698.** The cart is under 58–74 % of counter trips now (was 29–51 %); what is left on foot is the second
  marketer and the spells between a worn-out cart and the next. ⏸️ **AND THE CALL IT OPENED, HIS:** the trips a marketer-year and the
  Market bucket did not fall, because `CounterShortOf` fires the restock when the counter is **one armful** short and so a carted trip
  carries 86–106 of 240 — under a parked cart, let the counter run down to a cart's load short before the restock (a threshold by the
  owner's cart, measured first), or leave it (§13.6's second table). (2) The merchant's numbers rest on a posed post with a keep order (no save of his has a post this
  build can read); the runs down fell 46 → 29 and 17 → 13–14 a merchant-year where the post had steady work — his villages are the
  real measurement, after the hall.
- ⏸️ **THE STALLED LODGE (D683) — MERGED INTO `main` AT HIS WORD (D685, 2026-11-04), UNPLAYED; JOE PLAYS IT FROM `main`.** What to look for in a village with a lodge past half and the meat row met (his Hollowmere): the lodge's card reading
  *"The village has its 2,500 meat (N stored), so the hunters are carrying it in rather than hunting — N waiting"*, the three
  hunters walking meat to the granary together rather than one at a time, the lodge below half within a season or two, and the
  hunters stood down after with the card reading *"Nobody is posted here — the meat limit of 2,500 is met. The marketer carries
  in what is left — N waiting."* Two of his calls ride in it unasked and are his to overrule: the carriers are asked at the
  **marketer's rank** (a busy village builds and splits firewood before it carries meat it already has — measured, the other
  rank froze the harness's re-founders), and **every seat** of a swollen lodge is kept rather than one per hunt waiting. ⚠️ His
  Hollowmere save (format 10, made on the Slice W build) opens on `main` now that W is merged (D684); anything older is refused in words.
- ⏸️ **`slice/lane-bridge` (D680) — MERGED AND PUSHED (D681); ON `main` WITH EVERYTHING ELSE SINCE D684; JOE HAS NOT YET SAID WHAT HE SAW IN FERNHOLLOW.** What to look for: the two lanes
  either side of the untrodden column between the horizontal lane and the market both drawn, nothing down the middle; the
  ladders of October still one lane. His Fernhollow save is format 10 and opens from `main`'s `.\run.bat` now.
- ⏸️ **`market_detour_ticks` 4 (D670–D671) IS A MEASURED DEFAULT, NOT A PLAYED ONE.** The sweep says 4 keeps a market beside
  the granary winning and sends 18 of 148 homes to a nearer granary; 2 would be nearest-first for that layout (and costs the
  unattended unmarked valleys eight people over ten). His to move after play (`data/sim.config.json`); 0 is nearest-first, a
  large number is D372 as built.
- ⏸️ **THE FIVE-VALLEY LEDGER'S BAR MOVED FROM ONE PERSON TO THREE FOR D671 — ON MY READING OF NOISE, HIS TO DISAGREE.**
  `TheShippedVillageSurvivesBeingAskedToBuild` read 103 marked against 106 unmarked with the margin (bar: within one, D625).
  Swept over X: 105 / 105 / 100 / 103 / 102 at 1000 / 0 / 2 / 4 / 8; ten valleys at 4: marked 222 → 219 (one −4, one +2, one −1,
  seven unchanged), unmarked 222 → 222. Two valleys moving opposite ways with eight still is reshuffling, so the bar is held at
  the measured price with D671 named (`logistics.md §5.7`). If he reads it as a real cost of the margin, the knob is the lever
  and the bar goes back to one.
- ⏸️ **THE TAILOR IS HIRED ABOUT 7 % OF THE TIME (D663, `clothing.md §5.4`).** Demand is continuous (~8 coats a year) but at ×10
  limits every trade wants hands and tailors are taken after smiths, before quarriers; ~3 coats a year get sewn and half the adults
  are coated. Whether coats outrank stone and iron is his call; and `coat_winters` 3 / `leather_per_coat` 5 after he plays.
- ⏸️ **CLOTHING'S TYPED NUMBERS (D659, `clothing.md §3.7`):** `coat_winters` 3, ~~`leather_per_coat` 5~~ **2 (Joe, D666)**, `sew_ticks` 10,
  `sews_per_stint` 2. The rest stay his to move.
- ⏸️ **THE WINTER HERD — HE PICKED "BARN FEEDS THEM", BUILT (D647, `specs/livestock.md §0.3`).** A kept herd eats from the
  barn's own hay when nothing is out; with nobody seated it still starves (tying it to the seat is Claude's, his to
  overrule). Never played. Still his: whether the narration is too chatty (261 lines in 50 years on posed seed 2; fallback
  once a winter).
- ⏸️ **A FARM CAN TAKE A SMALL VILLAGE'S WOOD (found D648, `specs/phase-5-golden.md §11`).** `LabourQuota` asks for the farm
  ahead of firewood with no floor for wood beneath it (D161); four founders with a sown farm cut none and froze. No played
  village has met it — a played farm costs 25 logs and stands after the first wood. His call whether that is enough.
- ⏸️ **THE GOLDENS GREP MISSES DIGIT-SEPARATED GOLDENS (found D642).** CLAUDE.md's fourth verification line,
  `grep -rn "[0-9]\{15,\}"`, cannot see `AngleTests.cs:336` or `FixedTests.cs:440` (`14_897_…UL`, the math tables).
  `grep -rnE "[0-9](_?[0-9]){14,}" tests/Kith.Sim.Tests/*.cs` sees both; its count is a new baseline. His file, his call.
- ⏸️ **DOORS (D622–D625), HIS TO CALL — each settled or measured, none blocking:**
  - ✅ ~~Merge, or commit 5 first~~ — **merged and pushed (D626).** ✅ ~~Commit 5 (the view) is his to start. The view
    still guesses the spur's side~~ — **built, played and merged (D657–D658)**: doors drawn, spurs land on doors.
  - **The farm warning now fires on every farm** (D624): the nearest a farm can stand to a fresh granary is 6 ticks, so
    every farm is warned and capped at 8 tiles of 13. D42's nag; his call whether it says less, or less often.
  - **D388 kept, and it is the cost's main road:** a house faces its lane with its back to its work (a herdsman five tiles
    from his barn walks seventeen). A house facing its work instead is a different trade, measured nowhere yet.
  - **Recorded costs (`doors.md §11.6`):** the herd 2 of 6; the fuel chain's old-age share 43 %; Phase 0 at pace 3, the
    founder starves before the first gather (pace 1: 39 → 65); his saves 330 → 280, millbrook 48 → 25.
  - **Settled without asking:** a building that is not square turns only a half (every founding and marked building
    covers the tiles it always did); an unmarked building faces the nearest store, in the sim, for the ghost to ask.

- 🅿️ **WORLD LEGIBILITY ON PARCHMENT (D636–D639) — PARKED** with the rest of the art (see 🅿️ ART: PARKED). Played: painting
  homes works (D638's fix). The trees and D68 wait there.
- ⏸️ **SEASONAL GRASS (D627–D634), HIS TO CALL.** ✅ **Parchment: yes (D635).** ✅ ~~The lab's version, jitter, tiles a repeat, season blends~~ —
  **the look approved (D632) and its open items kept (D633); merged (D634).** ✅ **Answered (D635): the ground
  moved to parchment (built D637, merged 9bdd358).** Drawing the grass in the valley is the terrain shader, 🅿️ parked
  with the art (D639). ~~Now his: does the game's ground move from slate to parchment (`seasonal-grass.md §6.0`)?~~ Still open in `grass-look.md §7`: re-measure the cost once the terrain shader exists;
  later, macro variation from sim data.

- ⏸️ **D617'S CALLS, SETTLED WITHOUT ASKING — HIS TO OVERRULE (`tools-and-the-smith.md §10`):** a builder's tool wears a
  use each time they set off to build (a stint), not once a building day as first specced; and before a smithy stands a
  tool a builder or herdsman kept from another trade is neither used nor worn at that work (it keeps for the trades) —
  measured: with that, a village without a smithy plays byte for byte as before.

- ⏸️ **D613'S CALLS, SETTLED WITHOUT ASKING — HIS TO OVERRULE (`seam-reach.md §8.7`):** a seam is claimed when the quarry
  is finished (shown from placing); a seam is never shared (a second quarry by it is refused); the palisade is drawn, not
  walls; the brush buttons go for both trades; existing quarries keep their painted ground.

- ✅ **ANSWERED (D615), BUILT (D617), PLAYED AND MERGED (D618): builders, herdsmen and laborers (trades first) carry tools
  once a smithy stands; carriers do not.** ⏸️ Still his if he wants them: a worker holding stone trading it in for iron
  (D446 says no); D391's and D430's wear measurements never reconciled.
  ~~TOOLS — HIS QUESTION ANSWERED (D608), CHANGES HIS CALL:~~ builders carry no tools (on purpose, `tools-and-the-smith.md
  §3.2`); a worker holding stone never trades it in for iron (D446); D391's ~3 years a hand and D430's ~5× slower never
  reconciled. Say if any of the three should change.

- ⏸️ **THE MARKET'S VOLUME IS ITS MARKETERS' (D601).** The emptiest-shelf rule spreads two marketers' loads across the
  goods; it cannot make the shelf fuller. More market seats is Joe's lever — said to him, not yet tried in play.

- ⏸️ **A RING THAT THINS INTO A PLAZA IS NOT OPENED (D607).** Round a 2 × 2 building the worn ring becomes one junction
  clump wider than 3 × 3 — a plaza — drawn as its tree plus a lane round the building. `KeepTheBusierSides` sees only
  lanes; the three rings opened on Joe's villages were all lane rings. Raise only if he sees one.

- ⏸️ **PATHS, OPTION C — STAGGERED HOUSE SITING, PARKED (D581, `path-shapes.md §4`).** Homes the sim sites set at varied
  offsets and small angles on their plots, so the gaps between them do not line up. Not built: Joe's grid was the per-tile
  drawing, not the houses (his village had 2 homes in 14 buildings), and E (D581–D583) answered it. Raise only if a
  homes-heavy village still reads as a grid. Medium–large; its own spec, measured with `ZzPathShape` first.

- ⏸️ *(Cut at D1202 — Joe's six notes on the nomads (D569–D584): the whole item is in `docs/open-archive.md`, ⏸️ item 158 as at `b4cf2610`. What is left open, word for word:)* ⏸️ **Still his from before, unchanged:** a quarter of the village at 2–8; 20 food a head.

- ✅ **ANSWERED (D563, 2026-10-11) — Joe, in plan mode: own clock / one or two families scaled / *"learned at first knock,
  but just repurpose the long house thats already in game. there's no other need for it."* / automatic.** ~~NOMADS — FOUR
  CALLS (asked 2026-10-11, `nomads.md §3`).~~ **(1)** the trigger: their own clock, the town hall widens them (D251 amended);
  **(2)** the band: one or two families, a share of the village, 2–8, new surnames; **(3)** the communal house: learned at
  the first knock — **the longhouse, repurposed** (his addition); **(4)** re-founding: automatic, a few years on.
  ⚠️ **Since D571–D572 several of these are gone:** the longhouse (removed, D571), the waiting band, its card, the huddle,
  the bar button and the autumn move-on (a band settles the tick it knocks, D572).
  ⏸️ **Mine, to overrule in play** (`nomads.md §3`, *settled without asking*): the knock on the spring turn only; a band
  waits spring and summer and leaves at the autumn turn; the band is a huddle at the pile with a card, two buttons and a
  bar button — the moment stays verb-free; a quarter of the village (`nomads_share_divisor` 4) rather than a fifth, 2–8;
  20 food a head carried; nomads bring no techniques; the longhouse holds 8 and is priced as two houses; re-founders are
  a second generation of founders and the hall, if never given, is owed on the last of them.

- ⏸️ **BRIDGES — WHAT WAS DECIDED FOR JOE, TO OVERRULE IN PLAY (D546, `bridges.md §2`).** Every one is one line to change:
  **(a)** one tile wide (D40's funnel); ~~**(b)** quarter turns only~~ ~~**(c)** clicked on the water and stretched by
  the sim~~ — ✅ **ANSWERED IN PLAY (D549): *"i hate it"* — dragged bank to bank at any angle, 12 tiles at most (8 until D550), priced
  by length, a click rebuilds in stone**; **(d)** priced per tile ~~of water~~ **of length** — wood
  8 logs and 10 ticks a tile, stone 12 stone + 4 logs and 15 ticks; **(e)** a stone deck costs 8 to walk against wood's 10;
  **(f)** the planks `#8a6a48` and the stone `#a8a49b`. ⏸️ **And his, unscheduled:** wood's wear — *"slows, then closes"* —
  waits for the maintenance slice (D546 call 5); the founding rule *"enough work, not most"* that would put the good land
  across the river on purpose (`pathfinding-and-water.md §12.3`) is not touched.

- ⏸️ **A NAME FOR "IRONMAN MODE" (Joe, D507: *"we'll have to come up with a better theme name than that"*).** One save
  per village, overwritten, no going back — a mode over save/load's file (`save-load.md §10`), built after save/load
  and the title screen. Not scheduled; the name is his.

- ✅ **DECIDED (D474) — Joe: *"i think its fine because hunting also produces leather whereas fishing only produces food."* The guard is re-posed to hunting above FORAGING (700 against 401 over six valleys, 2 of 2 reds). Kept for the numbers:**
- ~~⭐⭐ **HUNTING DOES NOT OUT-EARN FISHING PER TICK WORKED — FALSE ON `main` TOO (found D473).**~~
  Your ladder is hunting above fishing above foraging. `HuntingTests.AHunterOutEarnsAFisherPerTickWorked`
  had only ever asked one valley (the fixture's, 805 against 772 — thin). Asked of six valleys: **on
  the old generator hunters make 886 per 100 ticks worked against fishers' 1,299 (the fisher ahead
  in 5 of 6); under per-stage seeds 700 against 1,069.** A hunter walks to game in the woods round
  the lodge (D384) while a fisher casts beside the hut, so the walk eats the hunt. The guard is
  skipped with those numbers. **Your call:** raise the hunt's yield (`hunt_yield` / ticks) until the
  ladder holds over valleys, accept fishing above hunting, or something else. Measured either way.
- ✅ **DECIDED (D474) — Joe: *"armful 80, eat every four days sounds good."* NOT BUILT: the first of the D395 threads, after the shell (his order). A D16 re-derivation — measure on the arms. Kept:**
- ~~⭐ **A HOUSEHOLD TEN TILES FROM ITS STORE FETCHES ABOUT AS FAST AS IT EATS (found D473).**~~ Traced in
  the fixture's per-stage valley: an armful of 40, twenty ticks each way, and the family eats ~16 of
  it on the walk home — the larder climbs ~8 a trip, and one adult spent 89 of a season's 120 ticks
  fetching food (28 building). It is the armful, not a bug: **D395's approved, unbuilt "armful 40 → 80,
  eat once every four days"** is the answer, and it is a D16 re-derivation. Two guards stock the
  larders now so this does not stand in front of what they test.
- ⚠️ **THE OPENING-ONLY FIXTURE VILLAGE IS FRAGILE ON EITHER GENERATOR (D473), named, not chased.**
  Played opening, nothing marked, fifty years, 25 seeds: 134 alive (6 dead) on the old generator,
  100 (9 dead) on the new; per-seed 0–15, so a gap of about one standard deviation. With a granary
  marked at year three it is level over fifty fresh valleys (475 → 490). Harness, not player (D447).

- ✅ **DECIDED AND BUILT (D469) — Joe: *"spread births through the year - each household has its own day."* Kept for the reasoning.** ~~EVERY CHILD IS BORN ON DAY 1 OF SPRING (D468) — JOE'S CALL.~~ Birthdays are real since D468 (a year older on
  one's own day; the founders' spread by hash), but `HouseholdSystem` decides births once a year at its turn, so every
  villager born in the valley shares New Year's Day as a birthday and comes of age and dies of old age on it. The fix
  that suggests itself — **each household tries for a child on a day of its own** (a hash of the seed and the household,
  the birth gates read as they are) — changes *when* the village has children (a midwinter birth, a harvest read later
  in the year), so it is a mechanic, measured before it ships. Options: (a) that; (b) leave births at the year's turn;
  (c) something else he prefers.

- ✅ **DECIDED (D464) — JOE ACCEPTED THE COST: *"accept the cost. merge and push."* Kept for the doorstep note at its end.** ~~THE STEADY PACE'S PRICE (D463) — JOE'S CALL.~~ The stutter is gone on `slice/the-stutter` (no stride over
  1.25 tiles; 17–23 % of walking ticks were teleports). But the half-tile onto a door and the step off it, free since
  D354/D361, are walked now: walks are a tick or two longer; D420's 55 villages 469 → 390 alive at fifty, 100 more
  shipped seeds 528 → 488 (villages alive 76 and 76); unattended-harness numbers, to be read beside his play. **Accept
  the honest clock**, or ask for it to be bought back elsewhere (a pace dial, re-derived budgets) — never by jumping
  the door again, which is the stutter. **Also left, view-only and unmeasured on screen:** a crowded tile re-fans its
  occupants (`FanOffset`, 0.3 tiles) the moment anyone joins or leaves it — ~4,000–6,000 such pops in twenty years of
  a village. If Joe still sees a small hop at a doorstep, that is the next suspect, and its fix is the view's.
- ✅ **D446'S FOUR — ANSWERED BY JOE (D447): (1) *"ok"*; (2) *"thats fine for now"*; (3) *"sounds like your tests suck at the game. i didnt lose any people"*; (4) both tool limits 25. Kept for the numbers:** *(1)* the suite's opening (`ColdStartTests.PaintTheNearestSeam`)
  was left at four tiles — it already pays for what it marks (18 of 48 stone), so D445's rule would
  paint fewer; *(2)* iron barely helps a forager (+3 % against +10 % / +15 %), because a three-tick
  gather rounds to 3 → 2 at 34 % and 50 % alike; *(3)* clearing 16 far iron tiles costs the unattended
  villages ~52 people (473 → 421) and the shipped cold starts never staff a smithy unprompted;
  *(4)* the shipped fifty-year golden moved only for the `"iron tools": 200` starting limit — drop the
  limit and it goes back. `tools-and-the-smith.md §9.4` has the table.

- ⭐ **THE WELL TRIP'S SURVIVAL COST HAS NO PROVEN MECHANISM (D427, `organic-housing.md §9.12f`).**
  Picked around, not explained: every 20 days (Joe's placeholder) is within the noise, every 10 cost
  21 shipped alive. The `Decide`-only ablation read the same; the hypothesis is an adult away on a
  twenty-tick walk when work comes back. **Trace it before Phase 6 makes water a need** — a
  need-driven trip in a dry spell will fire more often than every 20 days.

- ⭐ **THE EVERY-SOURCE FOUNDING UNDER D422: 154 → 97 ALIVE OVER 13 SEEDS — ACCEPTED BY HIS CALL (*"ship
  all three parts"*), RECORDED HERE SO IT IS NOT REDISCOVERED AS A REGRESSION.** Real, not drift (a ±1
  limit arm on main flips nothing). The double fetch had over-filled small larders (340 for a family
  wanting 190), which carried foundings with every hand employed through their first fall; with the
  count, a job-holder spends that fall fetching and the logs are not split before winter. Same pose
  that already killed half its villages on main (below). Fixing it would be about spare hands in a
  founding, not about larders.
- ⭐ **D361's "A FAILED PROBE IS NOT TRIED AGAIN AT THE SAME WALK" IS FALSE ON MAIN TOO (found D422).**
  Its guard stepped `StepToTheStartOf(Winter)` from inside winter, so it never left the first winter.
  Walked through real years the farm climbs back past a failed probe: 6 a hand on main, 7 with D422,
  ceiling 5. `AFailedProbeIsNotTriedAgainAtTheSameWalk` is skipped with the numbers. The farm
  memory's own slice; his order.

- ✅ **DOES A STOCK LIMIT EXCLUDE THE LARDERS? — ANSWERED AND BUILT (D420).** Joe: *"loads in transit
  should count and the market's shelf should count toward the limit too"*; (b) for the hide. Kept
  open for him only: the survival read in D420 (drift, diagnosed), and whether "stored" is the word
  he wants — ✅ **it is (D448).** *(The original entry, kept:)* **(Joe, 2026-09-27 — thoughts given, TWO CALLS ASKED.)** *"A limit of 2000 forage means 2000 stored (or in transit to storage) in addition
  to whatever is in home larders. a limit of 400 logs means 400 logs in storage in addition to
  whatever is in home larders. Same for everything else."* ⭐ **It already excludes them** —
  `SimWorld.HeldAgainstItsLimit` (D409) counts every store that accepts the good (the market, cart
  and pile included), the heaps on the ground, and for anything edible the huts' buffers; never a
  larder. Firewood reads the same number (`TheVillageWantsMoreFirewood` → `LimitIsMet`). The gaps
  against his wording, and what he was told:
  1. **A load in someone's arms is not counted** → a limit overshoots by an armful per producer on
     the road. *Recommended:* count loads headed TO storage; never a household fetch (storage →
     larder) or a marketer's restock (store → store). **Asked: yes/no.**
  2. **The market's shelf counts** — at 100 a household (D417) up to ~500 of a good. By D199 the
     market distributes rather than stores, so it is more like a larder. *Recommended:* outside the
     limit. **Asked: in or out.**
  3. **A hut's buffer counts for food only** (D161). Fits "in transit to storage"; check whether any
     hut buffers a non-food good and, if so, count it too (no call needed — consistency).
  4. **The risk under his rule, named to him:** the limit is no longer the village's total — ten
     homes' larders hold up to 4,000 more (walls at 400, D399). Whatever ships, the bar and the
     stock-limits panel must say **"in storage"**.
- ✅ **RE-POSED ON `slice/small-fixes` (D457): every dry spell within twice its own round trip; the rate is reported only.**
- ✅ **D448 — JOE HANDED THE GUARD BELOW TO ME (*"you'd know better than me"*):** re-pose it as the
  longest dry spell while the stores hold food, bounded by a marketer's round trip (a bank run is a
  duration, not a rate). In the small-fixes pass, red-checked.
- ✅ **D417'S FOUR HELD GUARDS — ANSWERED, *"accept"* (D418), re-posed.** Still open: `TheMarketKeepsLardersFromRunningDry`'s bar has
  been nudged five times since D363 (0 → 1 → 2 → a comparison → 2); it may be the wrong shape of guard
  for a number this small, not the wrong number.
- ⭐ **THE WEAR CEILING'S NUMBER (D414; Joe, D416: *"keep it at 130 for now"*; again D448: *"keep it for now. revisit later."*).** 130 is level over
  42 fifty-year villages (330 alive vs 337, starved 100 vs 108) and an abandoned hub path is grass in
  eight years. 104 — the nearest to the spec's "six seasons" — cost 26 people. His to revisit.
- ✅ **FIXED ON `slice/small-fixes` (D453) — and the cause below was wrong when measured:** the guard's village is never short of food; its drained timber holds the fuel chain. The real case (one spare hand rounded to nobody) is fixed: a begun, paid-for site keeps one hand and is finished before fetching. *(The entry, kept:)*
- ⭐ **A BUILDER MOVED OFF A STOCKED SITE (found in D414, not fixed; on main too).** In
  `AStarvedHeadOfQueueDoesNotStopTheBuildersBehindIt`'s pose, the one builder put 37 work into a
  fully stocked warehouse, then the labour allocator moved her to foraging and nobody touched the
  site for all of year two. Worth a look when builders next come up. ⚠️ **D430: under tools on
  ticks alone NOBODY took the builder's seat for the whole year** (the labour quota keeps every hand
  on food while the village is short, and the builder's hut staffed to 1 did not change it); with
  the yield kept it passes again. The guard is one balance nudge from red.

- ✅ **BUILT (D463), PLAYED AND MERGED (D464) — steady pace; the remainder below was measured and was mostly NOT `Arrive` (see D463).** D448 — JOE: *"YES. Worth a slice. i hate it."*
- ⭐ **THE SKIP'S REMAINDER, WITH THE DRIVER RULED OUT (D403).** Joe, on the instrumented build:
  *"I think it looks okay? there are some skips now and then."* The numbers from his play:
  **catch-up 3 frames of 12,059 (0.0 %), worst 2 ticks, slowest step 51.2 ms** — so the frame
  driver and `AdvanceInterpolation` are **not** the cause and must not be "fixed". What is left is
  sim-side: `BehaviorSystem.Arrive` snapping a villager onto a building's standing place at the end
  of every walk (up to about a tile), and a leg whose step count is small for its straight length.
  ⚠️ **Measure the per-tick distance distribution first** — if arrivals are the whole of it, the
  fix is to walk the last fraction of a tile rather than snap, which is `gridless.md §8`'s
  deferred waypoint arriving at last. Not scheduled; his call whether it is worth a slice.
- ⭐ **THE SLOWEST TICK IS 51 ms, AND NOBODY HAS ASKED WHY (D403).** The same instrument reports
  it. A tick is 67 ms of real time at 20×, so one tick in the year nearly fills the budget —
  almost certainly the yearly re-price (D358: every cost change clears every flow field). Harmless
  today at 0.0 % catch-up; **the number to watch if the valley ever grows** — and the debug line
  already carries it.

- ⭐ **THE SECOND CHAIN (after D391's tools).** Bread — mill and bakery, `food-catalog.md §6`,
  waiting on *deriving a diet* (the survival floor is solved against ONE food); the quarry — the
  OPEN item below about stone nobody quarries, and the mason's yard that gates the stone cottage;
  the workshop — condition and maintenance, the D65 reversal, and the builder's hammer (D391 left
  the builder without a tool because a builder's bonus would fall on a site's ticks, a second
  seam). The order is his; a spec that poses them is the first move, as D391's was.
- ⭐ **THE TOOL'S BONUS: YIELD OR TICKS (D391).** ✅ **BUILT AS BOTH, PLAYED, MERGED (D430, D433): ticks at 34 % multiplied with mastery, AND yield at 25 % — Joe's call on the measurement (ticks alone 380 alive of 55 villages against 440).** *Kept for the reasoning:* ✅ **CALLED BY JOE, 2026-09-19: ticks at 34 % — queue step 3 (D395).** Built on yield — a percentage off a three-tick
  gather rounds to nothing while the same off a fifteen-tick hunt is half again, and a tool that
  helps one trade by an accident of duration is the illegible outcome. His words were *"slower
  without"*. If he wants ticks, it is one seam (`WorkTicksFor` beside the mastery bonus) and the
  number would have to be re-measured per trade; the card's sentence can say *slower* either way.
- ⚠️ **THE FISHER, THE HUNTER AND THE SMITH HAVE NO SKILL ROW (found D391; the reshuffle it
  caused is closed by D392).** Nobody masters fishing, hunting or smithing today. ✅ Adding a row
  no longer touches the founding — `founding_trades` (D392) is what the draw reads. What remains
  is the rows themselves, **and they are not free:** mastery halves a ten-tick cast and a
  fifteen-tick hunt, so the rigs (forager / fisher / hunter per hundred ticks worked, trap 30) and
  the ladder's rungs are re-read before the rows are typed. Joe's order: after he plays D391.
  When the rows land, whether a founder may arrive a master of them is a second call — put the
  name on `founding_trades` or not.
- ⚠️ **A TOOL'S QUARTER MAKES A TEN-TICK FARM HAULING-BOUND (found D391).** With a quarter more
  crop a tile, the shipped farm ten ticks out at the derived thirteen a hand brings everything in
  with no autumn to spare and never probes a fourteenth; `AFarmWithAutumnToSpare…` is posed
  without tools for it. The cap is honest — the walk is the cost — but it means tools do not
  raise a far farm's harvest, only a near one's. Sits beside the over-painted-farm item below.
- ⚠️ **THE SUITE'S CLOCK 3m12 → 3m45 (D391).** The fixture carries 8 % more people and every
  hand walks for a tool once in three years; the per-test top ten is in trap 106. Not chased —
  named so the next session does not attribute it to its own change.

- ⭐⭐ **PAINTING THE VALLEY FOR CLEARING NEARLY WIPES AN UNATTENDED VILLAGE OUT (D406) — ON MAIN
  TOO.** Three seeds × thirty years: 5 alive with the valley painted against 35 left alone (0
  against 35 with fences). `AVillageThatClearsItsValleyStillLives` had passed on 2 survivors of one
  seed. Pre-existing; skipped with the numbers; its own slice, and the order is his.
- ✅ **D448 — JOE: *"yes, the yards read as yards."*** The three numbers stand.
- ⭐ **THE PLOT'S THREE NUMBERS, ONCE HE HAS SEEN THE ROWS (D386, 2026-09-17).** `plot_width` 3,
  `plot_depth` 2, `plot_apart_tiles` 2 are stated, measured and shipped, and the *apart* term
  barely bites at 2 (18 → 22 of ~68 houses beside a neighbour over twelve seeds). Whether the
  yards read as yards, the lanes as lanes and the rows as rows is the picture, and the picture is
  the spec (D352). The well as the lane's focal point and the kitchen garden in the yard are the
  two things the plot was sized for and are not built.
- ✅ **NO LONGER TRUE (D454): the guard reads 91 % today; its bar is back at three quarters.** *(The entry, kept:)*
- ⚠️ **THE FARM'S LEARNED CAP SITS AT THE DERIVED THIRTEEN WHILE AN OVER-PAINTED FARM REAPS TWO
  THIRDS OF WHAT IT SOWS (found D386).** `AFarmBringsInMostOfWhatItSows` read 76 % before and 68 %
  after the lane tile; the probe (D361) climbs to the cap and does not step back though a third
  rots. The guard's bar is two thirds now with the reason written; the accounting is a farm
  slice's, not this one's.

- ✅ **ANSWERED BY JOE, 2026-10-01 (D445): *"those test villages should paint more stone"*** — the
  unattended arm paints what its buildings cost; builders do NOT stand down on unfunded sites (closed
  for now). Kept below for the numbers.
- ⭐⭐ **D439 MADE THE ITEM BELOW UNIVERSAL IN THE UNATTENDED ARM.** With stone ×3, D420's 55 villages
  (the opening paints four rock tiles) leave **every one** with a site unfinished at year 50 (was 8
  of 55): the granary and warehouse the harness marks at year 3 cost 54 stone against the ~30 left.
  They starve LESS (122 → 28) because they grow smaller (peak 628 → 582). With twelve more rock
  tiles painted it is noise (448 / 636 / 110). His calls: whether the builders' hut should stand its
  hands down on a site whose stone nobody is cutting (option (a) below), and whether the unattended
  arm should paint enough stone to stay a measure of the economy rather than of this stall.
- ⭐ **THREE OF TWELVE HANDS WAIT A CENTURY ON STONE NOBODY QUARRIES (found D384, 2026-09-16).**
  The shipped established village, asked to build a granary, a warehouse, a market and a
  woodcutter's hut with no seam painted, keeps three builders in the hut from year 15 to year
  115 — every site at *"0 work, missing 10 stone"* — and dwindles 13 → 4 (on D383's code as
  well; the guard had been passing at exactly its bar). `BuildersWanted` is *"every seat when
  anything is marked"* (D322, the player's intent counted). Two ways to call it: *(a)* a site
  whose next material is nowhere in the valley and not being quarried does not count as work,
  so the hands go back to the pool and the panel says *"waiting on stone nobody is cutting"*;
  *(b)* it is the player's mark and the player's cost — leave it, and make the Professions panel
  say why the builders idle. The guard poses a seam for now.
- ~~⭐⭐ **THE HALF-A-LARDER RULE AND A VILLAGE ON THE EDGE (D372, 2026-09-15).**~~ ✅ **CLOSED BY JOE, 2026-09-15: *"leave it"* — option (a), it is D32's inequality and the game. Do not re-open.** The market is a
  shop as Joe asked, and a fed village likes it (the fixture's control grew 29 → 43 over six seeds;
  80 % of loads taken at the counter). But a village that cannot build a hut — two foragers for ten
  mouths — reads worse: the no-seam founding 38 → 24 over six seeds, eighteen played openings
  161 → 145 people and 55 → 72 starved. **Why:** with the marketer no longer topping every larder
  from the granary, the safety buffer sits in the granary and the household that fetches first
  eats it — one family at 330 of 385 while the next starved at 1 of 308. Ablated one rule at a
  time and nothing restores it (the trigger at 80 reads 145 too); the *starved* count follows the
  trigger (56 at 80, 72 at 50). **Three ways to call it:** *(a)* it is D32's inequality and the
  game — leave it; *(b)* a household topping up above the trigger yields the granary's last armful
  to one at the emergency line (tried once, changed nothing on three seeds — the villages were
  simply short); *(c)* the trigger sits higher than 50 in scarcity. His number; measured either way.
- ⏸️ **D448 — STILL HIS, AND HE IS THINKING:** *"i want the paths to look 'more organic' — maybe i
  have to wait until we get to art direction for that."* Do not re-ask until art direction.
- ⛔⛔ **THE GENERATOR PASSES ITS STREAM BY VALUE, SO EVERY STAGE DRAWS FROM A COPY (found D435, 2026-09-29, filed by Joe's call).** `DeterministicRandom` is a `struct`, and `MapGenerator` hands it to `CarveRiver`, `DrawJitter`, `DrawRingPosition`, `PaintSeams` and `PaintWoodland` **by value**, so a helper's draws never advance the caller's stream. Only the soil loop draws on `Generate`'s own copy. Measured on twelve seeds: **every seam in a valley sits at the same offset from its slot, and the iron offsets are always on the diagonal** ((1,1), (0,0), (−1,−1)); the founding jitter's x and y come from one draw; the river's wander and the soil start from the same numbers; the seams' jitter is the woodland's first draw. Still deterministic — not a P0 — but *"draw order is the seed contract"* is not what the code does: **no stage's draws can shift another's today.** ⭐ **Fixed by the per-stage seeds slice** (each stage its own splitmix64-seeded stream, passed by `ref` or held as a local), which reshuffles every valley once anyway — two reshuffles become one. Until then: never add a draw expecting it to advance anything past the helper that makes it.
- ⭐⭐ **PER-STAGE RNG STREAMS, DEFERRED TO THE NEW-GAME SCREEN (D344, Joe's call).** Worldgen threads **one** generator through river → founding → soil → seams → woodland, so **draw order is the seed contract** and *every future map option that generates something — a lake, an island, a cliff — reshuffles every seed and re-takes every golden, once per option.* ⭐ One stream per stage fixes that for good. ⛔ **Build it with splitmix64 per-stage SEEDS, not `DeterministicRandom`'s `stream` parameter** — small adjacent ids correlate badly (measured: 6 dead valleys of 24 against 1). ⚠️ **And expect to re-pick the shipped seed**: the reshuffle put 12345 on a valley that starves.
- ⚠️ **The stone and iron seams are still Manhattan diamonds, and D347 left them so on purpose** — the boulders hide the shape, and changing it changes ore. *Revisit only with the economy in view.* (Originally: left because they were the subject of the next slice (*"give the stone and iron deposits the same treatment we just gave forests and trees"*) and changing their shape changes how much ore a valley holds. *`InsideTheClump` is sitting there ready for them.*
- ⏸ **`gridless.md §8` slice 3 — villagers hold a `Point`** — is still unscheduled. Buildings are continuous; people still step tile to tile.
- ⚠️ **`PaintForest` drops Manhattan DIAMONDS of tiles**, so a wood's outline is chunky *and* faintly diagonal, and **no amount of smoothing the render hides it** (D337). That is a generator question and it is his.
- **The food limit gates the HARVEST, not the sowing** (D300, his call). ⚠️ It reverses a recorded
  decision: `crops-and-orchards.md §5.1` wanted use-it-or-lose-it to *"punish inattention rather
  than obedience"*, and unreaped crop now rots at winter. **He accepted the rot** and floated a
  future tech unlock letting crops stand into winter.
  - ✅ **CLOSED BY JOE, D448:** *"if the farm's crop's limit is reached during harvest time, the
    farmer does not continue harvesting that crop. just like all resources that have hit their set
    limit."* That is what ships (`SimWorld.MayReap`). Gate neither is not built. *(Kept:)*
  - **⏸️ THE THIRD OPTION, RESTATED FOR HIM ON 2026-09-06 AND STILL HIS: GATE NEITHER.** Farmers
    sow in spring *and* reap in autumn regardless of the cap. ⭐ **For it:** the limit already stops
    foragers, fishers and hunters through `foodIsEnough`, so a farm finishing what it *started* is
    not the village ignoring him — and it deletes rot-by-obedience entirely, which is the one
    failure `crops-and-orchards.md §5.1` explicitly does not want. ⛔ **Against it:** a harvest
    lands in a lump, so the cap stops meaning *"stop at N"* for the one trade that can overshoot by
    a whole field. **He has not answered.** If he takes it, it is the harvest arm plus
    `FarmerSeatsWithGroundToWork`, and it wants its own §7 entry.
- **`gathers_per_thinned_tile` stays 0 for ever** (D297) but is kept as a modder dial.
- **`ApprenticeshipTests` stays skipped** (D287, his explicit call). *Do not "fix" it* — restoring
  it means reversing D227.
- ⚠️ **`specs/gridless.md §10` carries four more open items**, including the locale guard that
  scores zero on its red check and is kept knowingly as a ratchet, and the fact that **there is no
  error boundary in `SimLoop`** — `Fixed` overflow joins three existing in-tick throw sites and
  nothing catches any of them. **What the game should DO when a tick throws is unanswered.**

---

## 🅿️ ART: PARKED (D639, 2026-10-26) → ▶️ UNPARKED FOR A SECOND LANE (D699, 2026-11-06) — SYSTEMS FIRST, ITS OWN WORKTREE, THESE FILES ONLY

**⭐⭐ EVERYTHING YOU SEE IS PAINTED (A561, 2026-12-21) — Joe: *"yeah dawg, we gotta paint everything ... it should go into the process to always paint a new element once mocks are approved"*; this wording approved with *"Yes, that rule"*. It binds both lanes.**
> **Everything you see is painted.** Any new thing on the map or in the windows (a building, an animal, an object, an icon) isn't finished
> until it's painted as watercolour in Photoshop. The order is always: the art lane mocks it, you approve the mock, then it's painted.
> Systems may put in a plain stand-in so a feature can work and be played before its painting is ready. But that thing stays on the open
> list, marked "awaiting paint", until the painting is in the game. Nothing is ever called done while it's still drawn in code.

What stays drawn (tools, not the world): selection outlines, range rings, the brush preview, text. The same words are in `CLAUDE.md`, by
the two tracks; what is still drawn in code is `specs/art-inventory.md`.

**⭐ THE TWO TRACKS (D710, 2026-11-07) — this replaces "each art slice in its own worktree".** Joe: *"ultimately i want 1 systems track
and 1 art track and im not sure how to manage those without getting into this mess."* The mess was six branches in flight at once, two
of them answering the same call, and three decisions numbered D700. **Systems:** the main checkout, one `slice/<thing>` branch at a time.
**Art:** the standing worktree `.claude/worktrees/art`, branch `art`, forever — merged into `main` `--no-ff` when Joe approves a piece,
and `git merge main` into it straight after, so it never drifts. **Art decisions take the A-series** (A1–A11 so far) and systems keep the
D-series, so the two can never collide. The rest is in `CLAUDE.md`'s *Two tracks*.

**The lane rule (D699).** Joe works art in parallel, in the gaps while a systems session runs, and the two never share a working folder or a file. Each art slice is a `slice/art-<thing>` branch in its own `git worktree`, merged `--no-ff` at his word like every other slice. **Systems stay the priority: a verdict wanted from Joe stops the art.** What the lane may touch, until house tiers (D206) merge:

| ✅ The art lane's files | ⛔ Stay out — the systems lane's this month |
|---|---|
| `GrassLab.cs`, `GrassLab.tscn`, `GrassLabVillage.cs`, `GrassLook.cs`, `looks/`, `shaders/`, `textures/` | `VillageMap.cs` (the palette and `ColourOf`, the building draw) and `VillageMap.*.cs` |
| `project.godot` (`[gui]`, `boot_splash`, the icon), `icon.svg`, `export_presets.cfg`, a theme `.tres` and a font | `BuildingGlyph.cs`, `TradeGlyph.cs`, `GoodsPalette.cs` (`Minimap.cs` deleted, D1379) |
| `specs/terrain-shader.md`, `specs/art-inventory.md`, a new art spec; §7 lines appended | `Main.cs`, `Main.Cards.cs`, `Main.Settings.cs` (one exception: the debug readout's dark backing at `Main.cs:8275`, in a quiet week) |
| `ValleyTexture.cs` **only** to add the coverage channel (D628 option A), and only after house tiers merge | `tools/legibility/check.py`, `ground.json`; `data/`, `src/Kith.Sim/**`, `tests/**`; `DESIGN.md §6`'s head and this file's banner (the systems lane rewrites them every merge) |

**What fits the lane now:** the terrain shader built and tuned in the lab against a fake coverage map (world-anchored paper grain, snow's non-Multiply blend, splat blending, edge bleed — `terrain-shader.md §1–§3`), **not wired into the valley yet**; a theme and font (slate chrome, D637 — its own small merge with a probe run, since a new font moves every measured row); the app icon, splash and window icon; outside the repo, the terrain textures and the mockups toward the open style calls B4 (projection vs free turning), B5 (the tree look) and B7 (chrome). **What waits for house tiers:** per-kind building art and glyphs, the goods icons, the tree look in the valley, wiring the shader in. **What waits for a design call, not for systems:** anything on B2/B3 — a 2D drawn map or the Phase 7 3D front end; terrain, theme, icons and the wordmark are spent either way, villager, animal and building sprites might not be.

**▶️ The terrain shader, in the lab (`specs/terrain-shader.md`; ✅ MERGED INTO `main` (D710, 2026-11-07) from `claude/nostalgic-panini-a63043`, whose worktree is removed — the art's standing worktree is `.claude/worktrees/art`, branch `art`).** Specced A1. **Built: piece 1 of 4, the fake coverage map (A2); piece 2, world-anchored grain and drag to pan (A3, at Joe's "build the grain next"); piece 3, snow (A4, at his "build snow next"); piece 4, splat blending and edge bleed (A5, at his "build piece 4"). All four are built. ⭐ He approved splat and bleed at 5.5, 0.33 and 0.30 tiles (A7, after tuning them, A6); ⭐ he approved the grain and snow at his tuning too (A8–A9: grain 0.065 tiles, under the village; snow Lerp, `#f8f6f1`, patchiness 0.03, patch 3 tiles); the coverage map is the lab's fake. ⭐ The approved look's *Paper grain* is 0.12 at his word (A10; was 0.15). ⚠️ **Debt:** `art/grass/`'s nine reference JPEGs were rendered at 0.15 — `tools/grass/lab_render.gd` then `lab_check.py shots` remakes them, but `art/` and `tools/` are not the art lane's to commit without his word.** `.\run.bat grass` from the worktree; on the *Terrain* panel tick *Coverage map* and move *Coverage fade*; tick *World-anchored grain*, drag the land, move *Grain scale* and the zoom; *Grain under the village* compares the grain's place; put the left panel's *Season* on winter (3), tick *Snow*, move *Snow amount* and try the three *Snow blend*s (Lerp is the recommendation; Lighten fringes purple round bare patches), *Snow patchiness* and *Snow patch size*; with *Coverage map* on, the river stays clear. With *Coverage map* on, tick *Splat blending* and move *Splat sharpness* (48 hard, 2 a wash), tick *Edge bleed* and move *Bleed reach* and *Bleed scale* — they open at Joe's approved values, 5.5, 0.33 and 0.30 tiles (A6–A7), switches still off; his look was coverage map, world grain, splat and bleed on, snow off; the river's edge stays hard under both, by construction (A5 changed the spec: the splat no longer softens the water). **The GPU bar is 1 ms a frame at 4K for the whole stack** (A11, `terrain-shader.md §3.3`): everything on is +0.64–0.80 ms, inside it; measure again in the wired valley and bake the snow's threshold and the bleed's warp (§5) only if it goes over. ⚠️ **Merge: D700 was taken twice** — `worktree-slice-cart-home` (systems) has its own D700; whichever lands second renumbers its entries, and every `Dnnn` in its specs, HANDOFF and code comments with them. **Joe, 2026-11-07: "Systems first."** This branch waits for `worktree-slice-cart-home` to reach main, then renumbers D700–D710 (✅ done at the merge, D710: the art takes its own A-series, A1–A11) (commit messages keep the old ones), re-runs the four checks, and goes to Joe for his `--no-ff`. The session stops after each piece for his eyes. `grass_approved.tres` and `GrassLook.cs` are unchanged; the options start from `looks/terrain_lab.tres`, all switches off, and with every switch off the lab's renders are byte-identical to before the slice. **Waits for house tiers:** everything in `terrain-shader.md §5`: the bake's coverage channel, `VillageMap` drawing through the shader, the grain's overlay in the game, what happens to `Dressed`'s noise. ✍️ **House tiers merged (D724); the wiring is specced (A22, 2026-11-09): `terrain-shader.md §5` — what the valley does today (§5.1), six calls for Joe (§5.2, also the first ⏸️ line), what is settled without asking (§5.3), three pieces after his answers (§5.4). Nothing built.** The lane table's left column now also holds `VillageMap.cs` and `ValleyTexture.cs` for this slice (the banner, D724); `Main.cs` is still the systems', and call 5 asks Joe for the six lines of the switch. ✅ **Answered (A23), all as recommended — the tick in `Main.cs` at his OK, a before/after slider beside it.** 🔨 **Piece 1 built (A24):** `ValleyTexture(withWeights: true)` keeps the mix (RGBA8 grass/wood/seam/water + RG8 young/iron shares, 8 px a tile, 3.7 MB); the default bake keeps none, so the game is unchanged until piece 2's tick; the colour bake byte-identical; the probe's `valley mix:` line — 99.85 % of boundary pixels agree with the colour, water within 1 px of the bake's bank — and `logs/valley-mix.png` to look at. ⚠️ Several seams in the founding valley are one tile thin: where piece 2 checks A7's bleed first. 🔨 **Piece 2 built (A25):** `shaders/valley_terrain.gdshader` + `VillageMap.Watercolour.cs` (a layer behind the map; `_Draw` skips the Beyond, parchment and bake with the tick on) + two ticks in `Main.cs`; probe `watercolour:`; tick off byte-identical to the pre-piece-2 build in windowed renders at two zooms; 4K +1.35 / +1.73 ms. Scratch tools (not committed — `tools/` is not the lane's): `render.gd` (frame-sample door, tree paused at founding, shots), `measure4k.gd` (the game in a 4K SubViewport, alternating rounds). ⏸️ **Joe's eyes next.** ✅ **He played it (2026-11-10) and set an art direction toward the concept (A26, `terrain-shader.md §7`): five pieces — ink and pooling, calmer ground, the river drawn and flowing, winter with structure, decorative relief.** 🔨 **Ink and pooling built (A27):** a pen line where each kind's share crosses a half, constant on screen, drawn on the *unbled* edge so the wash bleeds past it (on the bled edge it came out ragged — A7's fray); pooling inside each wash; values in `looks/valley_watercolour.tres` (`ValleyWatercolourLook.cs`), none approved yet.


Joe: *"I'm parking the art work and going back to finishing the game systems … Nothing in this list gets worked on
until I reopen it."* ⛔ **Not a to-do list for a session to pick up.** Where it stands: the grass look is approved and
recorded (`specs/grass-look.md`, D632–D633); the game's ground is flat parchment and the world palette passes
`tools/legibility/check.py` (`specs/world-legibility.md`, D635–D639); the grass is in the lab only, never in the valley.
📋 **The full inventory — every item that needs real art, what stands in, its variants and the call blocking its style — is
`specs/art-inventory.md` (D653).** The list below is what Joe *parked*; the inventory is everything. Neither is a to-do list.

- **Terrain shader** — the grass integrated into the valley (D628's coverage map, option A), splat blending between
  ground kinds, edge bleed, and real paper grain (world-anchored; the lab's is a screen-anchored placeholder).
  `specs/terrain-shader.md` (specced A1, all four pieces built in the lab A2–A5) holds what is settled.
- **Snow needs a non-Multiply blend** — it is lighter than parchment, which Multiply cannot reach
  (`terrain-shader.md §2`). Built in the lab as its own layer, three blends behind a switch (A4); ⭐ Lerp at `#f8f6f1` approved (A9).
- **Falling snow — ✅ MERGED INTO `main` AT HIS WORD (A78, *"Yes, merge it"*, merge `77a9ee5`; PUSHED at his word, A79: *"Push main"*, `origin/main` b88e37a..332a115). Built on `art` (A76), reworked at his first look (A77: the flakes fall INTO the valley — larger and softer high up, their shadow closing in from the lower right — as six designs of ink-and-wash crystal plus fine specks; the snow lies by the land's shape, the heights first, its painted edge pooled along the contours, the banks shedding it, the slopes' relief cool on it; renders `D:\Projects\brushes\snow\snow_settles.jpg`, `crystals_close.jpg`, `crystals_falling.gif`; played by him: *"everything else looks good"*: `.\run.bat` in the art folder, a grown village run from mid-autumn into winter at 1× and at 10×, `specs/snowfall.md`, Joe: *"i hate the way it 'shows up'"*, then *"Snowfalls"* and *"Build it"* on a mock, then *"its snowing for the player, not the village"*; ⏸️ his eyes, then his word to merge).** *Was:* an idea, not a to-do (Joe asked, A23: *"will you show the falling snow?"*). The terrain slice draws snow lying
  on the ground only. Snow in the air is weather over the whole map: its own layer and cost, following the season (the sim has no
  weather). A later piece if he asks for it (`terrain-shader.md §5.3`).
- **The tree look — undecided** (`world-legibility.md §7`, call 4). Canopies sit in the ground's band as an interim.
- **D68's *Foundation* look — retire or keep, undecided** (`world-legibility.md §7`, call 5).
- **The debug readout text is illegible on parchment** — the frame/draw readout lines over the map need a dark backing.
- **Eye-check every building, heap and fence for a missing ink edge.** `check.py` reads colours and its table *says*
  which fills are outlined; a draw site that drops its outline still passes, and no probe line looks.
- **Watercolour textures for stone, clay, dirt and the other terrains** — today they are flat fills in the band. **⏸️ not being built now (A489): the four kinds painted, approved, merged and pushed (A13–A21) and drawn in the valley by the watercolour since; still flat fills, never claimed: the quarry and mine floors (`VillageMap.Meshes.cs`, the systems lane's)** *(Read "🔨 being built on `art`" until A489.)* (A12, 2026-11-07): `specs/ground-textures.md` is the format Joe paints to, full colour, one seamless 2048² tile per kind at 32 px a tile; **woods first**, then stone and water, then iron. 🎨 **`ground_woods.png` is painted and measured (A13, 2026-11-07):** `textures/ground/ground_woods.png` with its `.import`, mean `#9ba57b` (L\* 65.84 vs the palette's 65.61), L\* min 54.0 and p1 60.1, seamless; the PSD is `C:\Users\joema\Desktop\Art\Kith\ground_woods.psd`. ⭐ **Joe approved the tile (A14).** 🔨 **Piece 1 built (A14):** the *Terrain* panel's *Ground textures* switch (off at opening), *Texture tiles per repeat* (64), *Texture anti-tiling* (Off, Hex) and *Young wood preview*; `.\run.bat grass`, tick *Coverage map* then *Ground textures* (⚠️ in that order: the textures draw on the map's woods, and with the map off nothing changes — a hint under the switch says so now), and the woods are the painting. The *Terrain* panel scrolls since Joe's 1080-tall window cut its foot off (`ScrollContainer`, capped to the window). Cost: the plain texture +0.04–0.13 ms at 4K (inside A11's bar), **hex +0.67 ms (would take the stack over it)**. ⭐ **Merged into `main` at his word (A15, 2026-11-08: *"Looked, merge it"*), `main` merged back into `art`.** 🎨 **Stone and water painted and measured (A16, 2026-11-08):** `ground_stone.png` (mean `#b5ac9a`, L\* 70.67 vs 70.27, p1 65.4, granulated warm/cool grey) and `ground_water.png` (mean `#6e97ae`, L\* 60.43 vs 60.36, p1 58.6, a green-to-blue wash at one lightness); PSDs beside the woods'. ⛔ The water is held to ±2 L\* because the dots' 3 : 1 bites at L\* 58.2, above §3's floor — the first build met §3 and failed 21 of 26 marks. 🔨 **Piece 2 built in the lab (A17, 2026-11-08); ⭐ Joe approved it (A18: *"approved"*), ⭐ merged into `main` at his word (A19: *"Merge art now"*), `main` merged back into `art`; pushed to `origin` at his word (*"Push main"*):** the one *Ground textures* switch now draws the stone and water tiles too, the shallows derived (water tile × `#9cbccb ÷ #6f97ad`, same depth ramp); `.\run.bat grass`, tick *Coverage map* then *Ground textures*. Off, every reference render is byte-identical. Cost at 4K: textures +0.04 ms, hex +0.20 ms (a kind is sampled only where it is drawn; an all-woods screen would pay piece 1's +0.67 for hex). 🎨🔨 **Iron painted and built in the lab (A20, 2026-11-09); ⭐ approved and merged into `main` at Joe's word (A21: *"approve and merge now"*), `main` merged back into `art`; pushed to `origin` at his word (*"Push main"*):** `ground_iron.png` (mean `#ba9070`, L\* 63.04 vs 62.85, p1 59.1, a rust wash drifting ochre to red-brown at one lightness; dots 3.12 : 1 at its p1, 0 of 26 marks fail) and the fake map's fifth kind — the seam's weight with a second map saying stone or iron, so splat, bleed and the water stay four-way. The one switch draws all four; the iron is the rust patch up and left of the village. Off, the 32 references are byte-identical; the map renders moved only within a tile of the iron. PSD beside the others. Fields, quarry and mine floors wait (they are `VillageMap`'s).
- **Buildings painted — ✅ MERGED INTO `main` AND PUSHED (A88, 2026-11-15; built A85).** `specs/building-roofs.md`. Joe chose *"A, roofs"* of three mocks (`D:\Projects\brushes\buildings\buildings_options.jpg`). With the watercolour on, every finished building is its roof seen from above, painted by material and lit by the way each face turns, with a shadow and a door step; the market, stockpile, mill and well by shape. `.\run.bat` in the art folder, Settings → *paint the valley in watercolour*, and look over a grown village and a young one; renders `buildings_built.jpg`. Open, his: roofs in snow; the three kinds that share the market's orange.
- **The villagers — ✅ MERGED INTO `main` (A94, c269441; built A93, mock E), PLAYED AND PUSHED (A95). Next: the UI (Joe's order).**
- **The villagers' animations — ✅ MERGED INTO `main` (A134, *"They show, merge"*, `cc8feb9`) AND PUSHED (A135, *"Push main"*) (2026-11-20, Joe: *"Can we work on villager animations next?"*;
  `specs/villager-animation.md`).** ✍️ Mocked (A129); ✅ B at his word and 🔨 built (A130); after-play fixes A131, A132, A133; played and merged at his word.
- **The UI — ⏸️ not being built now (A489): the art painted and approved (A101–A106); the hook-in's seam, icons and parchment look and his fonts built, merged and pushed (A110–A125, `ui-art.md §9`); the card's pin (A217), the new-valley screen (A147–A156) and the title (A178–A191) since. Painted and never wired, unclaimed since A122 named them: the grip, close, find and fold buttons, the steppers and the card's light (`textures/ui/controls/`, no code loads them); `boot_splash`; the app icon (waits on the name).** *(Read "🔨 being specced on `art` (A96, `specs/ui-art.md`): three looks mocked on his saves, four calls his (the ⏸️ list's first line). Nothing built." until A489.)* **A97: answered — manuscript scrolls with watercolour, rolled up to close, his fonts, the seam after water; remocked (§8), three calls his.** **A98: every image it needs, one spec sheet — `specs/ui-assets.md` (≈ 160 files; two small calls in it for the build: drop the parchment chip, building icons as a front elevation).**
- **Yards, homes' yards and fences, pen and wash — ✅ MERGED INTO `main` AND PUSHED (A88, 2026-11-15; built A86, the founders' cart A87), PLAYED (A89).** `specs/building-yards.md`. Every building has a yard of its own things; stock only while held (his rule); homes dressed on their own plots, fences by tier, parked carts as carts; the pen draws the roofs' material and hatches the shade. `.\run.bat` in the art folder, Settings → *paint the valley in watercolour*; renders `D:\Projects\brushes\buildings\yards_built.jpg`. ⭐ And the founders' cart drawn as a wagon, its load by its store (A87, `building-yards.md §3.4`).


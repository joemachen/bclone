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
- Restore by reverse replacement, with anchors unique both ways — never `git checkout`, never the first match: a replacement text not unique in its file makes the restore's count check refuse and leave the mutant in the source — check the count after every runner (D707–D710, D1011, A272, D1180).
- A guard that scores zero is kept and the zero written down; a crashed mutant is not a red (D326, D657, D686).
- A mutant with an empty side cannot be put back by reverse replacement or swapped back by counting it: "" matches everywhere — mutate inside a line and give every mutant marker text (D1123, D1198).
- A reverse `sed` reads a mutant's `/*` or `*` as a pattern and puts nothing back, silently: swap the text literally, line-checked, and compare the diff's checksum with the one taken before (D1193).

**Goldens, guards and fixtures**
- A companion golden hides behind its first: the second test fails only once the first is fixed (D537, D736, D825).
- A moved golden is proven by ablation — the change taken out gives the old hash back exactly; two changes in one slice can move one golden in two steps: ablate each on its own commit, not only the switch (D804, D1066, D1106).
- A golden is the last tick's snapshot: it cannot vouch for a field that is 0 there, or for what its run never built (D642, D804).
- Pose the state the rule needs, at the tick it is asked: the systems see the tick before it advances, and a fresh world's first ticks are a rest (D574, D700, D758, D964).
- An id appended to an enum takes the modded tests' id, silently — grep the tests for `"id": <n>` first (D836, D957, D1042: the ninth time).
- A test of one effect switches the others off; a pressure whose answer the player builds kills the fixture, which never builds it (D806, D955).
- A building given in a test is not a building raised (D867); a no-house pose is a death test (D808).
- A test that empties a larder counts the emergency restock, not the errand (D1066).
- A guard needs what it guards in its fixture: a young played valley buries nobody in twenty years, so a guard that counts deaths poses one (D1123); a guard that some kind of villager never does a thing needs one there — the founding has no child, so "never a child" refused nobody (D1115, as D326's library).

**Measuring, and Joe's saves**
- A harness is not a player: measure with his saves and his hands, and follow one good to where it stops (D447, D643, D1044).
- A day is four ticks and a tile about a tick; a year is 480 ticks on the shipped config, not the class default's 240 (D427, D594, D851, D952).
- A result on one valley is a coin; a reshuffle is a free sample (D470–D473, D543, D644).
- Read his save before building his fix, a tick at a time — "blinking" on screen can be the sim (D1022, D1066).
- Copy his saves with `cp -rp`: the harness reads the newest of each folder by time (D1021).
- A brief's cause, a filed finding or a named mover is a hypothesis: measure the premise (D414, D452–D457, D614, D682).
- "All fine" is a verdict on what was looked at: grep his game log (not `godot.log`) for what the walk reached (D747, D773).
- `string.GetHashCode` is randomised per process (D1015); a counter keyed on "first seen alive" re-counts the dead (D864, D1061).
- Time a player's act against the clock it runs at (D1050).
- His saves are gzip JSON (`gzip.open`, never `json.load` on the file) and a `run_*.log` is UTF-16 (`iconv` before grep); his game log is in the play folder's `src/Kith.Game/logs/` (D1133).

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

**The view**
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

**Git, the two lanes and the docs**
- The other lane can move `main` under an uncommitted merge: read `main`'s tip at the merge (D861, D1027).
- Two lanes' halves can each pass alone and disagree once merged (D1062).
- Compare against a commit with `git diff <sha> HEAD`, never `git checkout <sha>` (D796); never `;` between an edit script and `git add` (D795).
- A deletion in the shared folder may be Joe's own; stage by name (D743).
- An `.import` Godot rewrote with LF: list with `git status --porcelain`, delete, then check out (A233, A385).
- Say Joe's short answer back before building on it (D860).
- `HANDOFF.md` is upper case; a Linux cloud session is case-sensitive (D481).
- A decision number in a comment is a claim about the log — grep it (D653); a status line rots at the merge (D640).
- An archived §7 entry cannot take an inline *(void — …)*: `prove_archive.py` checks it byte for byte — the correction goes in the new entry and on the live line (D1131).
- A finished ⏸️ item often keeps a stale ⏸️ in its own words: "nothing open left" found 13 of 125; the habit check also fails one that opens ✅ and says pushed — something still open opens ⏸️ (D1202).
- `progress-archive.md` must end with the D1069 §6 body: a new archived piece goes before its marker, never after (D1202).
- A digest line is a summary written for the digest and is copied nowhere else: before merging one away, give it a verbatim home — `docs/digest-archive.md` (D1205).
- A "no lesson lost" guard that asks whether any line cites an old line's number scores zero when another line cites it too: ask the line that took its place (D1205).

**Scripts on Windows**
- A heredoc eats `\n` and backslashes: write edit scripts to a file, run `python -X utf8 -I`, count every anchor; Windows paths as raw strings (D538, D577, D632, A267, A277).
- `open('w')` truncates before it rejects; Python's text mode rewrites line endings — `newline=''` (D686, D692).
- A doc script's placeholder is a token no doc contains, filled in the new text only (A163).
- A script that changes tracked files to try something retries its restore and confirms it with `git diff --quiet`: Windows refused one write back of `DESIGN.md` and left the test in the tree (D1075).
- Under `re.I`, `(?<!not )pushed|PUSHED` matches "not pushed": the second branch has no lookbehind — one branch, with the flag (D1202).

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
- A loaded save opens paused: anything on the people's clock stands still in a film until the speed is set (A436).
- Photoshop stalls on a hidden "maximum number of patterns" box after `lib.jsx`'s `loadPatterns()` has run a few times: script calls answer `RPC_E_SERVERCALL_RETRYLATER` while `Documents.Count` answers — dismiss it, run with `loadPatterns()` off (A439).
- A share of ticks (15% of a sail) is never exact in floats: a probe compares its ends with a tolerance, never `== 0` (A439).
- An audit's "stand-in" may be a note that outlived its call: grep the log for the value before repainting it (A442).
- A mutant that moves a threshold the function's own clamp already covers is equivalent and scores zero: break the slope, not the guard (A442).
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

## ⏸️ OPEN, AND JOE'S TO CALL

*(D1202: a finished item — merged and pushed, nothing left open — moves word for word to `docs/open-archive.md`; a partly
done one is cut to what is still open, with a pointer back. `tools/docs/prove_open_archive.py` proves the archive,
`tools/docs/check_habits.py` fails an item here that says pushed with nothing left open.)*

- ⏸️ 🎨 **THE WATER PAIL PAINTED, IN THE HAND (`specs/pail-art.md`; your *"art should take on a stand in"*, then *"Yes, paint the pail"* and, of three mocks on your Ravenscar save, *"B, in the hand"*) — ✅ BUILT ON `art` (A473). ⏸️ YOUR LOOK AND THE MERGE AT YOUR WORD.** An oak pail with two iron hoops and an iron handle, painted, hung from the free hand at arm's length — empty on the way to the well or the river, water in it coming home — the hand closed on the handle and the arm held still, the pail swinging a little with the step (more empty than full). With that hand busy (a load, a tool, the cold, paper) it hangs at the hip, still painted. It goes under the leaves with the person and dims with them at night. **To look:** `.\run.bat` in `D:\Projects\bclone\.claude\worktrees\art` (the paintings are imported there) and watch someone fetch water; or the film, `D:\Projects\brushes\pail\pail_built.gif`, beside `pail_now.gif` (the old one). ⏸️ **Also yours, small and optional:** the market stall's bar mark, W8's three moment faces and the cemetery's waiting dead still say *stand-in* in their code comments though all are painted (A287, A373, A380, A385) — the art lane will correct the comments if you say so.
- ⏸️ **THE DOCS TIDY — MERGED INTO `main` AND PUSHED AT YOUR WORD (D1204, *"im ready, go ahead"*); its rule in CLAUDE.md (D1203). TWO THINGS LEFT, BOTH YOURS.** The slice's history: D1201–D1204, and its items in `docs/open-archive.md`. **✅ (1) The trap digest merged down — your *"okay"* (D1204), then *"Yes, as proposed"* to the eleven merges put to you (D1205) — built on `slice/digest-merge` (cut from `main` at `774d9361`): 24 systems lines merged into 11, the art lane's untouched, every old line word for word in `docs/digest-archive.md`, proven; ⭐ merged into `main` and pushed at your word (D1206, *"Merge and push"*).** *(Read "🔨 being built on `slice/digest-merge`" until D1205, "⏸️ The merge into `main` and the push at your word" until D1206.)* **⏸️ (2) The 18 items D1202 kept because it could not tell they were finished** — say *archive* or *keep* for each, or *go with your picks*. Picks, archive (16): the records window redesign (merged, pushed; its House-year ask fixed, D1142); W6's pictures (the sick in bed drawn, A321); W9's pictures, paving (built, merged, pushed); the cemetery's pictures (all built, merged, pushed); the title's background (merged, pushed, A238); the professions panel's height limit (built with W3); barley's paintings (the paintings and icon are in); the watercolour's look (always on since D995); slice H, the handcart, and slice W, the workshop (merged); §3 says ECS (D1089 reworded §3); doors (the view built, D657); the forest answers of 2026-10-04 (the destroy brush built, D493); you play desire paths (D358); the roadmap is written (D353); the next slice chosen 2026-09-10 (wheat for produce, long in). Keep (2): the pointer to the hay item — the stock-limit row still shows *no limit* as 0 (`Main.cs`), a small call of yours; the map toward your concept (A65) — look ideas you never called (the minimap and the new-game preview in the green style, autumn and winter tints).
- ⏸️ *(Cut at D1202 — the map's drawing, three fixes (D1192–D1195): the whole item is in `docs/open-archive.md`, ⏸️ item 3 as at `b4cf2610`. What is left open, word for word:)* Left for later: the herds (6.6 ms), the stores and carts (~5 ms) and the HUD (5.2 ms) are now the largest of the frame. ⏸️ **Not in it, your word:** the season-turn hitch (550–620 ms ticks) and a Release build.
- ⏸️ ⚙️ **PAVING FOLLOWS THE LINES; A PAVED SQUARE LATER (your *"1. yes 2. separate tool"*, A464; DESIGN §4 *Joe's ideas* 7) — FOR THE SYSTEMS LANE, NOT STARTED:** (a) the paving brush paves only tiles a worn line crosses and refuses, free, elsewhere — today it takes any worn tile, which is how your two Willowdale tiles at (2, −1)–(3, −1) were laid where the map shows grass; (b) a *paved square* tool of its own, unlocked after cobblestone, for a free-drawn gravel or cobble area. The art lane's A463 join, which drew any laid tile, is undone (A464) and kept in history for (b).
- ⏸️ **A BUILDING'S HISTORY (`specs/building-history.md`, D1168; Joe, 2026-12-12: *"building history and tobin's oxen"*) — ✅ PIECE 1, WHAT IT MADE AND WHO WORKED IT, built, checked and looked at on `slice/building-history-1` (D1172–D1174, cut from `main` at `77e3e63d`) AND ⭐ MERGED INTO `main` AT YOUR WORD (D1175, *"Merge it"*, `bc09c337`); not pushed; your play folder not moved.** Piece 2 (the "first worked out here" mark) ✅ **built, checked and looked at on `slice/building-history-2`** (D1177–D1180, cut from `main` at `9fe7c0cb`; your *"Start part 2"*) **AND ⭐ MERGED INTO `main` AT YOUR WORD** (D1181, *"Merge it"*, `f1895e25`) and ⬆️ pushed at your word (D1182, *"Push main"*); your play folder not moved; 🎨 **for the art lane, at your word:** a small plaque on the map at a building that carries the mark (`building-history.md §8.4` — the sim's `TechniquesFirstWorkedOutAt(workplace)` says which); piece 3 (names as links) a slice after it, at your word.
- ⏸️ 🎨 **JOE'S WILLOWDALE NOTES, THE ART HALF (relayed by the coordinator; Joe: *"i want you to power through, ill review in the morning"*) — ✅ ALL FOUR DONE ON `art` (A452–A455) AND MERGED INTO `main` AT YOUR WORD (A456, *"b1, turn looks right, merge art"*, `3ef8e8e7`); NOT PUSHED. B1 and the turn yours as built; ⏸️ STILL YOURS: the seams' look on your fields, and whether note 7 was what you saw.** *(Read "⏸️ YOUR LOOK, YOUR CALLS BELOW AND THE MERGE AT YOUR WORD" until A456; "🔨 being built on `art`" until A455.)* Four pieces, one commit each. **To look:** `.\run.bat` in `D:\Projects\bclone\.claude\worktrees\art` (it imports nothing — new code only, no new images), then Load *w11-tobin-coming* (Tobin on the west road; the turn at his stand when he leaves) or your own Willowdale autosave (the field and the forester's ring). (1) **Tobin's feet and turn — ✅ BUILT (A452, `caravan-art.md §7`):** he steps as the wagon rolls; left and right only, with a turn of about half a second instead of the flip. GIFs: `D:\Projects\brushes\willowdale-notes\tobin_turn_close.gif`, `tobin_stride_close.gif`, `tobin_turn_play.gif`. ⏸️ **Yours:** the turn's look; OK for the files outside the lane's table — `VillageMap.Wagon.cs`, `VillageMap.cs`, `Main.CarterProbe.cs`; the merge at your word. (2) **The greeting bubble over Tobin and a waiting band — ✅ BUILT (A453, `specs/greeting-bubble-art.md`):** a fixed-size bubble a click on which greets; three looks built, B1 the speech bubble drawn. Sheet: `D:\Projects\brushes\willowdale-notes\bubble_looks.png`. ⏸️ **Yours:** B1, B2 or B3; OK for `VillageMap.Greeting.cs` (new), `VillageMap.Carter.cs`, `VillageMap.BandComing.cs`, `VillageMap.People.cs`, `Main.BandProbe.cs`. (3) **Shared zone edges without the staircase — ✅ BUILT (A454, `specs/zone-seams-art.md`):** each corner pinned only where its own rounding could reach a neighbour, and one seam where two grounds touch. Before and after on a copy of Willowdale: `D:\Projects\brushes\willowdale-notes\seam_before_after.png`. ⏸️ **Yours:** the look; OK for `ZoneOutline.cs`. (4) **Note 7 — reproduced and read (A455, `zone-seams-art.md §4`):** while painting, the brush's red is whole tiles (one owner a tile) and the outlines under it drew the staircase; released, the red went. The staircase is A454's fix; the red's whole tiles are the sim's truth. Sheet: `D:\Projects\brushes\willowdale-notes\note7_stroke_before_after.png`. ⏸️ **Yours:** whether that was what you saw.
- ✅ 🎨 **⭐ MERGED INTO `main` AT HIS WORD (A451, *"Merge"*, then *"Merge art now"* ahead of the Chronicle's piece 2, `5ebf88ee`); not pushed; his play folder not moved.** *(Read the heading's ⏸️ until A451.)* **THE RECORDS WINDOW REDESIGNED — ✅ BUILT ON `art` (A450, `specs/records-window-art.md`), ⏸️ THE MERGE INTO `main` AT HIS WORD** (Joe, in the coordinator's session: his mockups folder *"to use as reference … you can push back where it makes sense"*; his six calls, *"All as recommended"*). 900 wide; founders as cards (trade icon in a ring, how it ended, what they worked out, where they lie; no descendants), the shelves as a folding grid of seven with one silhouette, a standing for every technique (secure · exposed · lost · not worked out — a mark and a word, a count of carriers and open libraries) and a masters table with the sim's *only X, and old*, headline figures over the charts, food in two charts, the unkept years hatched. View only — no sim, data or test file. **Systems asks it found (§9 there):** ⚠️ *House Year 83* and *Stone cottage Year 79* wrong on older saves (`NoteWhatStands` + a losing `TryAdd`; the stored years need correcting on load); optional: the standing as a sim reader; the year a technique was lost. **The Chronicle's slice 5 builds its Family tree tab onto this layout** — both touch `Main.RecordsWindow.cs`, so this merges first.
- ⏸️ *(Cut at D1202 — W13, the town hall's tabs (D1120–D1125): the whole item is in `docs/open-archive.md`, ⏸️ item 16 as at `b4cf2610`. What is left open, word for word:)* ⏸️ **Left yours: the window's design** — *"it works. i dont love the design, but we can visit that later"* (D1125); say what you'd change when you take it up, perhaps with your HUD proposal.
- ⏸️ *(Cut at D1202 — 🎨 the fountain painted, its water moving (A437–A438): the whole item is in `docs/open-archive.md`, ⏸️ item 21 as at `b4cf2610`. What is left open, word for word:)* Open, his if he wants it: the water on the people's clock (capped 1.5×) where the river keeps the game's speed (A46).
- ⏸️ *(Cut at D1202 — the trade window that ran off his screen (D1083–D1085): the whole item is in `docs/open-archive.md`, ⏸️ item 28 as at `b4cf2610`. What is left open, word for word:)* The region's window, whole on his screen, can still run off a game under about 1,270 wide.
- ⏸️ **W9, PAVING — DIRT → GRAVEL → COBBLE, THE PLAYER'S HALF OF DESIRE PATHS (`DESIGN.md §2.6`) — 🔨 being built on `slice/w9-paving` (D1025, 2026-12-02, cut from `main` at `1fadfdca`; Joe, typed after W8 was pushed: *"proceed as planned. im going to sleep, so make some assumptions to power through and ill test in the morning"*); ✅ BUILT (D1026), PLAYED — *"merge for now, it looks okay. ill need to see it with art."* — ⭐ MERGED INTO `main` AT HIS WORD (D1027, `e523364d`), ⬆️ PUSHED AT HIS WORD (D1028); THE BRANCH DELETED. ▶️ THE ART LANE'S W9 PICTURES NEXT (🎨 below, A334; their build waited for this code), THEN HIS EYES ON PAVING WITH ART. The assumptions below stand until he overrules one.** 🐞 **His find with the pictures in (A392): *"all kinds of villagers jumping around on the hollowmere save"* — the view snapped any move past √2 and cobbles stride 1.67; ✅ fixed (D1029): the snap line follows `SimWorld.LongestStride`; ⭐ merged into `main` at his word (D1030, *"merge the hop fix"*, `9799b77a`), not pushed; the branch deleted. 🎨 His two finds in the road pictures — the stone heap drawn as a flat disc, the stakes' dashed string striping across the path at a fork — are with the art lane (*"Yes, send them"*).** His already: the look and the unlocks (A336–A337). **For his play:** load **`paving-hollowmere`** (*Hollowmere — Fall, Year 85*): beside the market, eight tiles of cobbles laid (stand-in grey with darker setts) and eight of gravel beside them half laid, half pegged with string — the village's builders finish it in about three days. Then open *Works* on the build bar: **gravel road** and **cobbled road** pick up the paving brush — drag along a worn path to stake it (right-drag pulls stakes up); the next morning the stakes become a site in the build queue, behind everything else (move it up to hurry it); each tile turns to stone as it is worked; the village says when a stretch is laid. *Take up road* is on Removal. **Every other call is *assumed overnight, his to overrule*** (`specs/paving.md` §6, A1–A13), in plain words: (1) a road is stored beside the wear, so the wear goes on fading under it; (2) **a quarry pulled down stops new gravel** (laid gravel stays); (3) **gravel costs 7 and cobbles 6 to walk** (packed earth 8, grass 10); (4) **any worn path can be staked, not only packed ones**; never fields or bare grass; (5) the stakes are gathered **once a day into stretches of up to 8 tiles**, one builders' site each; (6) **a stretch waits behind every building in the queue** until he moves it up; (7) erasing a stake that a stretch has taken **calls that whole stretch off** — laid tiles stay, the rest of its stone comes back; (8) **Take up road is instant and gives half the stone back**; (9) **nothing can be built on a road or its stakes** until it is taken up; (10) a road opens to the walkers **the day it is finished**; (11) **2 stone a tile for gravel, 5 for cobbles** (4 and 8 ticks of work); (12) the cards sit on *Works* beside the bridges; (13) staking with no builder's hut is allowed, and the village says it will never be laid. **Measured** (51 of his villages, five years): nobody dies of it; walking falls 36.7 % → 36.0 % with the real code (35.3 % gravel everywhere, 33.7 % cobble). ⏸️ 🎨 **The art lane:** the two road cards' and *Take up road*'s icons (the probe's `ui icons:` ⛔ until then) and `paving-art.md` §5 over the stand-ins — its seams S1–S8 are answered in `paving.md` §10. The art lane's pictures wait on this (the 🎨 W9 line below).

- ⏸️ *(Cut at D1202 — W6, health (D932–D997): the whole item is in `docs/open-archive.md`, ⏸️ item 37 as at `b4cf2610`. What is left open, word for word:)* 🎨 For the art lane: `split_u` in `valley_terrain.gdshader` and `valley_fields.gdshader` is never set now (−1, no split) — theirs to delete. … ⏸️ His play of piece 2's fever saves (*first-illness*, *autumn-warning*) asked too.
- ⏸️ 🎨 **W6'S PICTURES — ASKED OF THE ART LANE, NOT CLAIMED** (`health.md §11`). Piece 1: **someone ill in bed** (today they
  are drawn indoors like a rest — a stand-in), and the card's health pill's four words if they want a look of their own. Piece 2,
  later: the herbalist's hut, herbs and remedy, *gathering herbs* and *tending* (the hut and the icons 🔨 claimed on `art`, A324). Piece 3: the infirmary (🔨 claimed on `art`, A362).
- ⏸️ 🎨 **W10'S PICTURES — SHEEP, SHEARING, WOOL AND THE WOOL COAT (`systems-complete.md` W10) — ✅ MERGED INTO `main` AT HIS WORD (A405, *"Merge art into main"*, typed in the art session; PUSHED at his *"Push main"*, A406): A401's pictures and A404's play notes (the shearing a sheep at a time, the fleece onto the grass, the wool coat oatmeal) — ⏸️ **PAUSED AT THE SYSTEMS MERGE (D1062, Joe: *"Merge, pause the slimming"*): A404's slimming under the shears and the fleece on the grass took heads in the old order (the first `ShornThisYear`); since D1059 the sim shears across the pasture in strips. Re-key on `SimWorld.IsShorn(barn, head)` and the shearer's `WhereToShear` and bring them back from `git show 048f3c42:src/Kith.Game/VillageMap.Beasts.cs` (`UnderTheShears`, `DrawAFleeceOnTheGrass`, `FleeceLaidOut`; the call site in `DrawTheHerds` at the same commit). The walk-out the poses waited on is in `main` (D1059 shearing on the pasture, D1060 `TendingTheHerd`).** — ⏸️ the herdsman's poses (H2 shearing, H1 tending) picked (A403), MOCKED (A407, Joe via the coordinator: *"start the herdsman pose in the art lane"*; sheet `D:\Projects\brushes\w10-herd\w10_a407_herdsman_poses.jpg`), ✅ Joe: *"Yes, as shown"* (A408) — ✅ BUILT ON `art`, UNMERGED, with A404's slimming back and re-keyed on the strips (A409; sheet `D:\Projects\brushes\w10-herd\w10_a409_built.jpg`); his teleporting fixed (A410: he slows to a stop on his own path, stands, walks on; the sheep comes to him) — ⏸️ **REWORKED AT HIS WORD: SHEARING AT THE FOLD** (A411, *"Yes, the fold"*; the sheep sucked to him *"like a magnet"*; `warm-clothing.md §13`) — ✅ HIS CALLS F1 A, F2 A (A412: hurdles each shearing summer, nothing to build; the whole unshorn flock waits in the fold) — ✅ THE SYSTEMS HALF MERGED (D1063–D1067) AND MERGED INTO `art` — ✅ **THE FOLD'S PICTURES BUILT ON `art` (A413, §13.4: the hurdles, the flock gathered and queued, each sheep out to his hand and back to its grazing, legs going; A410's pull gone)** — ✅ PLAYED (*"oh yeah, thats awesome. i love it :D"*, *"i played it"*) AND ⭐ MERGED INTO `main` AT HIS WORD WITH A409 AND A410 (A414, *"merge"*, typed in the art session, `2934467d`); ⬆️ PUSHED AT HIS *"Push main"* (A415); H1 is seldom seen until tending fires in play (the systems lane's open call), and A398's *a fleece on the grass for a day* waits on a per-head shorn time — mocked A402, 2026-12-05: *"i havent seen any workers in the sheep field … that shearing needs a transition too - it is too abrupt"*; brief `D:\Projects\brushes\w10-play-notes\art-brief.md`) — (A400, 2026-12-04, W10 in `main` at `7068116a`; mocked A397, picked A398; the coordinator's brief `D:\Projects\brushes\w10\art-sheep-coats-brief.md`, ahead of the systems lane's W10 spec).** Mocked on posed COPIES of his saves in a scratch copy of the game, nothing in the tree: sheep beside today's cattle on one pasture (summer, snow, night; two strengths), a shorn sheep against a fleeced one, the herd's painter taking 7F's pig and goat as rows, wool's pile, icon and colour, and three wool coats against today's leather and a coatless villager. Sheets `D:\Projects\brushes\w10\w10_1_herd.jpg` … `w10_4b_wool_icons_colour.jpg`. ⭐ **Recommended, his to pick:** sheep A (white fleece, black face and legs) at strength 1; shearing as the shorn look plus a fleece on the grass for a day, no pose; coat B (undyed oatmeal to the knee, a knitted cap in the household's dye); wool's pile A (rolled fleeces); wool's colour raw grey `#b5ab98` (cream sits 2.8 ΔE from flour); the fleece icon. **Nothing built until W10's spec names the seams, he picks, and W10 is in `main`.** For the slice, as calls: how a sheep is told from a cow on one barn (a species per barn or per head), a shorn day per herd, `Goods.Wool` and its palette row, the wool coat its own good or clothing's second kind, and a villager's coat kind on what the view reads. ✅ **Joe: *"All as recommended"* (A398)** — sheep A (white fleece, black face and legs) at strength 1; shearing shown as the shorn look plus a fleece on the grass for a day, no pose; coat B (undyed oatmeal to the knee, a knitted cap in the household's dye); wool's pile A (rolled fleeces); wool's colour raw grey `#b5ab98`; the fleece icon. Still nothing built until W10's spec names the seams and W10 is in `main`.
- ⏸️ 🎨 **W9'S PICTURES — PAVING: GRAVEL AND COBBLE (`DESIGN.md §2.6`, `systems-complete.md` W9) — 🔨 being built on `art` (A334, 2026-11-28; Joe to the coordinator, asked what the art lane should mock ahead while the herbalist's poses wait: *"W9 paving"*).** Mocked ahead of the systems lane, nothing specced there yet: gravel and cobble beside today's worn tracks, summer and winter, how one grade meets the next at a junction, and a half-paved stretch while the work is under way — on his saves, for him to pick by eye. **Nothing built until he picks;** the seams the systems lane will need (the grade names, where the view reads them) go to the slice as calls, not decisions. Spec: `specs/paving-art.md`. ✍️ **Mocked (A335; sheet `D:\Projects\brushes\paving\paving_pick.jpg`, rendered in a scratch copy of the game on his Hollowmere): five calls his** — gravel (⭐ A fine pale grit / B pebbles), cobble (⭐ A to the edge / B kerbed; winter snow in the joints), where grades meet (⭐ A clean / B feathered), being paved (⭐ A staked out with string, pegs and a heap of stone / B unmarked), his OK for the files at build time (`VillageMap.cs`'s trail grade read is the systems lane's column). ⭐ **For W9's slice (§3, its calls): S1 how a paved tile is stored (the grade table extended to 3 gravel, 4 cobble, or a layer of its own) — a paved tile reads at least packed; S2 a per-tile *planned* mark; S3 where the stone waits; S4 packed tiles only or any worn; S5 paving moves `PathWear.Generation`.** 📝 **A336 (Joe's questions):** an unused paved road **ages** (mocked, `paving_ageing.jpg`; call 6 his) and S6–S8 asked of the slice (wear still counted under the stone, taking paving up, building over it). ✅ **Joe: *"gravel unlocked once a quarry exists and cobble once the village has a master builder." approved*** — for W9's slice (`paving-art.md §3.1`). ✅ **Joe: *"All as recommended"* (A337)** — fine pale grit, cobbles to the edge, a clean join, staked out with a heap of stone, the unused road ageing, his OK for the files (`VillageMap.cs`'s grade read among them), the builders laying it as a site. ⭐ **Its docs merged into `main` at his word (A338, *"merge"*, `f86ab73f`); ⬆️ pushed at his word (A339, *"Push main"*, `origin/main` `7063dec1..f86ab73f`).** ✅ **BUILT (A391, 2026-12-03) AND ⭐ MERGED INTO `main` AT HIS WORD (A392, *"Merge"*); ⬆️ PUSHED AT HIS WORD (A393)** (W9's code in `main`, D1027). 🎨 **His two finds redrawn on `art` (A394; ⭐ merged into `main` at his word, A395, *"Merge"*; ⬆️ pushed at his word, A396):** the string one unbroken line a side with a peg a tile (*"zebra"*), the heap a lit and shaded pile (*"circle"*) — `paving-art.md §6.1`, sheet `roads_redrawn.jpg`. ⚠️ **His *"villagers jumping around on the hollowmere save"*** is not the pictures (roads off and on timed the same) but W9's strides — gravel 1.43 and cobble 1.67 tiles a tick, past the view's √2 snap line (`VillageMap.cs` `DrawnTile`) — handed to the systems lane at his word (*"Systems session does it"*): the roads painted (`VillageMap.PaintedRoads.cs`, `paving-art.md §6`) and the five icons (`ui icons:` ✅). **For him:** load `paving-hollowmere` (the cobbles, the gravel half laid, the rest staked with string and pegs and a heap of grit beside its site) and `paving-ageing` (a labelled copy, the wear under that road set low by hand: the unused road's moss and greening). Sheet `D:\Projects\brushes\paving-build\paving_built.jpg`.
- ⏸️ *(Cut at D1202 — 🎨 animations, the art queue's piece 3 (A275–A303): the whole item is in `docs/open-archive.md`, ⏸️ item 51 as at `b4cf2610`. What is left open, word for word:)* a true crossfade needs an offscreen layer, his call
- ⏸️ 🎨 **THE CEMETERY'S PICTURES (W4, D908) — ASKED OF THE ART LANE; 🔨 being built on `art` (A285, Joe: *"Cemetery art first"*): the ground and its fence, the lychgate, the graves (a fresh mound, a grassed one, stones in a few shapes) and the dead under a cloth. The icons, the figures and the Lore picture stay asked, for later pieces. Mocked first, his pick; `VillageMap.Cemetery.cs` is the systems lane's (D912) — his OK before it is touched. Joe's eyes on the dead under a cloth before it ships.** ✍️ **Mocked (A286), `specs/cemetery-art.md`;** ⏸️ **his four calls:** the edge (⭐ A a low hedge; B a paling fence; C a dry-stone wall), the stones (⭐ three shapes by the grave's number; a founder's the same), the cloth (⭐ plain linen; or with wildflowers), and his OK for `VillageMap.Cemetery.cs`. ✅ **His calls (A287): all as recommended — built; played and merged into `main` at his word (A288, *"Played it, merge"*, `df48106`); pushed at his word (A289, *"Push main"*).** ⚠️ The cloth is unseen in the game until someone waits for a grave — his eyes on it then. Still asked of the lane, for later pieces: the seasons and snow, the icons, the groundskeeper's figures and the mourners, the Lore picture. 🔨 **The leftovers being built on `art` (A351, 2026-11-29; Joe, typed in the coordinator's session: *"cemetery leftovers for art, infirmary for systems"*)** — mocked first on a copy of his newest save, his pick by eye before any code; the Lore picture put to him (the new Lore panel's chips carry no pictures). ✍️ **Mocked (A352), `specs/cemetery-leftovers-art.md`;** ⏸️ **his twelve calls (§3)**, each with a recommendation: the building icons (⭐ three pictures as the cards), the colour (⭐ yew `#3d584a`), the seasons, snow (⭐ as the land has it, the lychgate roof bare), the wear (⭐ wild as a meadow), the look (⭐ gown and felt hat), carrying (⭐ a hand-bier), burying (⭐ dig then fill at the grave), tending (⭐ the rake), the mourners (⭐ a posy), the Lore picture (⭐ drop it), and his OK for seven files outside the lane's table. ✅ **His calls (A353): *"All as recommended"*, typed in the art session** — 🔨 being built on `art` in three commits (the icons and colour, the yard, the figures); icons built (A354: three pictures as the cards with owed, the spade in yew, `TradeGlyph` yew, the four names off `ArtAwaited`); **the yard built (A355)** — the four seasons, snow as the land has it (laid once beside the roof, drawn at the land's own whiteness at the yard's height; the lychgate's roof bare), four wears told apart and wild a meadow, every stone kept (`yard_built.jpg`); **the figures built (A356) — ✅ played and merged into `main` at his word (A357, *"Played it, merge"*, `17ac455c`); ⬆️ pushed at his word (A358, *"Push main"*)** ✅ **The lychgate and the door:** the keeper took the dead in round the back (the sim's door on the front, A287's lychgate on the back wall); his call, *"Move the lychgate"* — 🔨 **built on `art` (A359); ✅ played and approved by Joe (relayed from the coordinator's session: *"both are approved"*, 2026-11-29); 🔀 merged into `main` at his word, *"Merge"* (A360, `b27a4be8`), pushed at his word, *"Push main"* (A361)**: the whole cemetery drawing turned to the door's wall (`CemeteryTurns`, `GateFrame`), the sim untouched. Also seen: a click finds the digger and the family at the yard's centre (`VillageMap.cs`), and they appear at the grave rather than walk the last steps (the yew gown and felt hat, the hand-bier out empty and back laden, dig then fill at the grave the sim will give with its heap and the dead by the gate, the rake, the family clasped round a posy and turned to the stone, a posy at the stone 30 days; `figures_built.jpg`; ⚠️ a click still finds the digger and the family at the cemetery's centre — `DrawnCentre` is `VillageMap.cs`; ⚠️ the sim's door for a cemetery is at the far end from the drawn lychgate, so the keeper carries the dead round to it — the yard's question, not touched); His OK for `VillageMap.Roofs.cs`, the yard's snow layer (A355), given after: *"Ok"*. The Lore picture dropped. Sheets: `D:\Projects\brushes\cemetery-leftovers\` (`icons_pick.jpg`, `seasons_pick.jpg`, `wear_pick.jpg`, `figures_pick.jpg`). Nothing built. `specs/cemetery.md §11`: the ground at three sizes (4×5, 6×7, 8×10) with its fence or hedge and a lychgate on a short end, the seasons and snow, and worn, overgrown and wild (call 9); the three building icons and their owed versions; the groundskeeper's trade icon and colour; graves — a fresh mound, an older grassed one, stones in a few shapes; the dead waiting, a small plain shape under a cloth (⚠️ cozy, never grim); figures — the groundskeeper with a spade digging, carrying (a bier), burying, tending, and mourners standing; the Lore node's picture. **Until each lands they keep their glyphs, and the probe's `ui icons:` line names them (`Main.UiIconsProbe.ArtAwaited`)** — take a name off that list the day its file lands, or the probe fails.

- ⏸️ 🎨 **THE TITLE'S BACKGROUND AS THE NEWEST SAVE'S VILLAGE, AGED LIKE A PAINTING (A228) — ✅ DONE AND MERGED (A238); ✍️ SPECCED AND MOCKED (A229, `specs/title-snapshot.md`); round 1's oil and parchment turned down (*"the parchment looks like a quilt"*), round 2's manuscript and deeper watercolour turned down too (A230, *"no, i hate them both"*); ROUND 3 MOCKED (A231, §5b): (e) full-bleed watercolour, the map to every edge and painted more intensely, at two strengths (⭐ the first); *Continue* lifting the paint into the live map on the same frame, specced (A232, §6a, call 5, after the HUD's merge); ✅ **HE CHOSE (e) AND THE LIFT (A233)**, and the look is BUILT as two shaders and three baked textures (A233), proved through the real title; ✅ *"Yes to all three"* (calls 2–4): the title WIRED and `TitleSnapshot` BUILT AND MEASURED (A234), unplayed; ✅ call 6 *"Yes, every save"*, the year's turn too (A235). 🔨 **The save-time hook and the lift BUILT (A236), played: *"looks super cool"*; his three changes BUILT (A237): the view stays the snapshot's, the transition twice as long, *"Painting the village…"* while it loads. ✅ **MERGED INTO `main` AND PUSHED at his word, *"merge art and push"* (A238, `cb7e8d6`).** He has not said what he thought of A237's three. 🔨 The words on a pause-screen *Load…* and F7 too (A239, *"yes do"*), MERGED AND PUSHED at his word (A240, `54357ab`).** All calls answered; as they were asked (§9): which village (⭐ the newest with a home), one picture a village folder (⭐), his OK for the files and the save-time hook after `slice/hud` (⭐ the art lane, after the HUD's merge). Sheets: `D:\Projects\brushes\title-snapshot\title_snapshot_*.jpg`. Nothing in `src/` yet.** (Joe, 2026-11-23, to the coordinator: *"this should be art's next piece once the seal is done, with both looks mocked"*). The four-seasons picture behind the title (A189–A191) gives way to a snapshot of the newest save's village with a craquelure surface; the parchment panel and the seal stay. Brief: `D:\Projects\brushes\title-snapshot\brief.md`. **Not to be started from the seal's session:** the coordinator starts a fresh session for it once the seal is merged at Joe's word, and that session claims it with the next free A. ▶️ **The seal merged (A226)** — it can be started.

- ⏸️ *(Cut at D1202 — the build cards' wiring (D970–D975): the whole item is in `docs/open-archive.md`, ⏸️ item 65 as at `b4cf2610`. What is left open, word for word:)* ⚠️ `build-cards-art.md`'s status still says *"Nothing wired"* — the art lane's file, theirs to correct at the merge.
- ⏸️ *(Cut at D1202 — the chronicle (D1130–D1156): the whole item is in `docs/open-archive.md`, ⏸️ item 67 as at `b4cf2610`. What is left open, word for word:)* ⏸️ YOURS, LATER: the visuals of the person's page and the Chronicle window.
- ⏸️ **A SOUND PASS — NEW, UNSCHEDULED (D963, §4 5).** The repo has no audio files; a third kind of work beside systems and art. Proposed alongside the chronicle. Phase 8's *audio bridge* is the plumbing, not this. Joe's to schedule.
- ⏸️ **A FIRST HOUR THAT TEACHES ITSELF — NEW, UNSCHEDULED (D963, §4 5).** No onboarding plan exists (one mention: `building-placement.md`'s *"gentle tutorial"*). Joe's to schedule.
- ⏸️ **GRADUATES HOLD THE COLD-WINTER WORRY FOUR TIMES AS OFTEN (found by D864's measurement, 2026-11-23; not built, not a slice yet).** On his 15 lived-in saves over ten years, 79 of 401 graduate adult-winters reached six days at the get-warm line against 132 of 2,733 for everybody else. The school's B(i) (D753) lets a graduate stay out toward `school_heed_percent` 80 beside the village, and W2 counts every day past `seek_shelter_percent` 50 as a cold day. Two of his rules pulling against each other: his to say whether a graduate's cold day should be counted at her own line.

- ⏸️ **THE PROFESSIONS PANEL — A HEIGHT LIMIT AND A SCROLL BAR (Joe, 2026-11-22, playing W3).** Moved here from the art lane's list (D842): the panel is drawn in `Main.cs`, the systems lane's, so the coordinating session gave it to the open slice. **🔨 Built on `slice/w3-tavern` (D842):** the table in a scroll, as tall as its rows up to 360 logical px, then it scrolls; the probe's `professions height:` line poses every trade learned.

- ⏸️ 🎨 **ART LANE — BARLEY'S PAINTINGS (W7, D822; `barley.md §7`, the art lane's list, D774).** A folder
  `textures/crops/barley/` with **young, growing and ripe** (ploughed and stubble are `_ground/`'s, shared), in
  `painted-crops.md §4`'s shape: 1024² at 128 px a tile, seamless, rows east–west, the hue families measured as wheat's.
  Barley reads apart from wheat by its **long bristled awns, nodding heads and a paler, silvery straw** when ripe.
  ⛔ **And its UI icon, `textures/ui/icons/goods/barley.png`** (the goods set's shape, as `wheat.png`) — the probe's
  `ui icons:` line is ⛔ *"no file for goods/barley"* until it lands; the game shows barley's glyph meanwhile (D825). And a
  colour for the carried sheaf (`PersonPainter`). ~~⚠️ The watercolour's bake names wheat's paintings by crop id
  (`VillageMap.Watercolour.cs`, the `(1, "young", …)` rows) — barley's need rows of their own (id 2) when they land, or the
  folder is never read there.~~ *(Wrong, D825: `TheCropPainting` reads the folder by the crop row's name, so
  `textures/crops/barley/` is picked up with no code; the `(1, "young", …)` rows are only `ThePaintedCropsHold`'s probe list,
  which should gain barley's rows when they land.)* Until then a barley field draws its flat fill and stalks in
  `GoodsPalette`'s barley (a paler straw, `#cfcc9e`-ish) and the carried sheaf `#d2cc9c` — **both placeholders for the
  art lane to judge**. Not claimed; the art lane's to take when Joe says. ✅ **Asked of the art lane at his word (2026-11-21, *"ask the art lane for
  the barley art you need"*), sent to the art lane's running session; theirs to claim here.**

- ⏸️ **THE PAUSE SCREEN'S HITCH — BUILT ON `slice/morale` (D805, 2026-11-20), ✅ MERGED WITH THE SLICE (D810), UNPLAYED;
  HIS EYES STILL OWED.** What to look for, in his own village from the main checkout (`.\run.bat`): **Esc pauses at once,
  no freeze and no villagers popping in**; *Load…* opens its list (it reads his saves as it opens — a blink, not
  seconds) and lists the save he just made; old-format saves still greyed. A save cut short now lists and is refused
  in words when picked (`title-and-pause.md §5.2`).
- ⏸️ *(Cut at D1202 — Joe's play notes of 2026-11-20, sorted by lane (A136–): the whole item is in `docs/open-archive.md`, ⏸️ item 84 as at `b4cf2610`. What is left open, word for word:)* Worth a look when a mill first grinds. … The two that still switch at once stay his to call; he has asked for neither.
- ⏸️ *(Cut at D1202 — 🎨 the villagers (A90–A95): the whole item is in `docs/open-archive.md`, ⏸️ item 92 as at `b4cf2610`. What is left open, word for word:)* The teacher's colour in `TradeGlyph.cs` is the systems lane's one line.
- ⏸️ *(Cut at D1202 — 🎨 the art lane's A45–A49 piece: the whole item is in `docs/open-archive.md`, ⏸️ item 99 as at `b4cf2610`. What is left open, word for word:)* ⚠️ `GrassLab.cs:699` (the art lane's) still leaves one to the finalizer — theirs to release.
- ⏸️ **🎯 being specced on `art` — THE MAP TOWARD JOE'S CONCEPT (A65, 2026-11-13; `D:\Projects\brushes\concept\`, outside git). Straight down still wins (his call), and the interface comes after the map (his call). First piece: the hills' drawn edge (A66, `specs/hill-edges.md`), ⛔ REFUSED as a look (A67: *"cloud shadows"*). 🔨 being built on `art`, and BUILT: **THE GREEN GROUND (A68, `specs/green-ground.md`, Joe's *"C"* on a mock)**: the grass's own ground a green by height, crests yellow and hollows deep, hachures down the steep banks from A66's lip, the brush and the tuft marks along the contours, the crowns a fifth deeper. Committed on `art` at his word (*"Run it, commit"*, `ecd91b8`), the four checks green. ⭐ **APPROVED in his own game (A69, 2026-11-14: *"Looks good"*).** ⭐ **MERGED INTO `main` AT HIS WORD (A70: *"Merge"*, `917f505`), PUSHED AT HIS WORD (A71: *"Push main"*, `origin/main` 2ded209..637ad86).** Next, his to call: the minimap, the new-game preview and the title backdrop on the green; the autumn and winter tints; paths, fields and zone washes on the green. ⚠️ Lighter than the mock he picked (the dots' floor, `green-ground.md §7`); the minimap, the new-game preview and the title backdrop are still parchment; autumn and winter unseen.** **Scope (Joe, 2026-11-13, via the main session):** *"exact style"* means the watercolour grass and ground; trees and buildings stay top-down; the panels come later. Next: the grass and ground matched to the concept.
- ⏸️ *(Cut at D1202 — a free building marked on wooded ground (D726–D727): the whole item is in `docs/open-archive.md`, ⏸️ item 110 as at `b4cf2610`. What is left open, word for word:)* ⚠️ Noticed, not built: a waiting free building cannot be taken back.
- ⏸️ ⭐ **MERGED INTO `main` AT JOE'S WORD (A38, `f48cfab`) — the valley in watercolour, its before/after slider, ink and pooling, all behind the tick (off by default); §7's values not yet approved as a look, the next §7 pieces still `art`'s.** **🔨 being built on `art` — THE TERRAIN SHADER IN THE VALLEY: SPECCED (A22, 2026-11-09); ✅ ALL SIX ANSWERED BY JOE AS
  RECOMMENDED (A23): *"1. yes 2. yes 3. ground only 4. OK … keep them as lean as possible … 5. Yes add a tick box … 6. yes."*
  Leanness is a standing ask (every piece reports its cost); a before/after slider joins piece 2; falling snow is a later piece,
  his to ask for. 🔨 PIECE 1 BUILT (A24): the mix in the bake — nothing draws it yet, the game's bake does not keep it, the
  colour byte-identical; nothing for Joe to look at. 🔨 PIECE 2 BUILT (A25): THE VALLEY IN WATERCOLOUR BEHIND HIS TICK, WITH
  THE BEFORE/AFTER LINE; tick off byte-identical to before; +1.35–1.73 ms a frame at 4K (inside his 3.5). ⏸️ JOE'S EYES: `.\run.bat`
  from `.claude\worktrees\art`, Settings → tick *paint the valley in watercolour* (the first switching on bakes for a second), then
  *before/after slider over the watercolour* and drag the line. Play into autumn and winter for the snow (10x or Skip 1y). Look
  for: the grass, the woods/stone/iron/water paintings, the edges, paths and fields over the grass, the thin seams. Then piece 3
  (the cost split out) and the merge, at his word.** (`specs/terrain-shader.md §5.2`, §5.4.) ✅ **PLAYED (2026-11-10): *"quite a ways
  away from the concept art"*, and no height lines, no inked flowing river, a white-blanket winter. His art direction and four calls
  (A26, `terrain-shader.md §7`): relief decorative now, the water flowing only while time runs, winter patchy with shadows, ink first.
  🔨 PIECE 1 OF §7 BUILT (A27): INK AND POOLING, values in `looks/valley_watercolour.tres`, +1.87 ms at 4K. ⏸️ JOE'S EYES ON THE INK
  (same tick, same steps); then calmer ground (his grass values), the river, winter, relief.** ✅ **He looked (2026-11-10): no ink on woods or seams — the trees are outlined, not the ground — and a stroke that looks
  like real ink. 🔨 REVISED (A28): the bank alone, as a pen stroke (pressure, lifts, feathered edge); the tree crowns inked, cloud-shaped,
  lit on one side (a stand-in: real trees are a painted sprite set, B4/B5, his call). ⏸️ JOE'S EYES AGAIN. ⚠️ Today's 4K reading is near the
  3.5 ms bar (the card read twice its earlier speed for both builds), so the cost split comes before the river and winter.** As they were put, each with a recommendation: (1) the ground's mix in a second, smaller image beside the bake,
  not its alpha; (2) the bake's own mottle (canopy, stone grain, bloom) stays in the bake and the shader draws his paintings
  instead; (3) the paper grain inside the ground shader — land and snow have tooth, paths, fields and everything standing do not;
  (4) A11's 1 ms for the terrain layers plus 3.5 ms at 4K for the whole switch, because the grass itself is new to the game;
  (5) the switch a tick beside *draw the tile grid*, which needs ~6 lines in `Main.cs` (the systems' file) at his OK;
  (6) snow arriving and leaving with the winter grass, the valley fully white at mid-winter (or 0.56 all winter). **His answers,
  then piece 1** (the weights in the bake).
- ⏸️ *(Cut at D1202 — house tiers, *Rebuild older homes* and *Keep this house as it is* (D716–D724): the whole item is in `docs/open-archive.md`, ⏸️ item 112 as at `b4cf2610`. What is left open, word for word:)* the switches unplayed, his call
- ⏸️ *(Cut at D1202 — the four bridge fixes (D702–D710): the whole item is in `docs/open-archive.md`, ⏸️ item 117 as at `b4cf2610`. What is left open, word for word:)* ⚠️ Not posed in any guard: a villager who stands
  in a bridge's end tile but off its end point (a teleport, or a job whose standing place is the tile's centre) still re-plans as before.
- ⏸️ **→ THE HAY ITEM AT THE TOP OF THIS LIST (D709).** ~~**HAY'S ROW READS 0 ON THE STOCK-LIMITS PANEL WITH NO LIMIT SET (D697's trap).**~~ Clothing and handcarts start at 50 now at his word;
  hay has no limit (D590) and the panel shows *no limit* as 0 (`AddStockLimitRow`, `starts ?? 0`). A row that says *none* in words is the
  legibility fix; a typed number for hay is the other answer. His.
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
- ✅ ~~⏸️ **SLICE H — THE HANDCART (D686–D689, `claude/slice-handcart-b0230a`) — BUILT, MEASURED, UNPLAYED; HIS TO PLAY, THEN MERGE AT HIS
  WORD.**~~ **PLAYED (Joe, 2026-11-05: *"the cart stuff seems pretty good"*) AND MERGED INTO `main` (D690).** What to look for (`.\run.bat` from the worktree; a new game or a format-11 save — his format-10 saves are refused): once a
  workshop has racked carts, a member of each housed household walks to the warehouse, pushes a slate-blue cart home and parks it —
  a chip beside the house; the household card reads *"a handcart, 150 trips left"* (and *"— out with Alys"* while it is out); a shopper
  leaving home pushes it to the shop and back (*"pushing the cart to the shops"*, *"pushing a load home"*, the rectangle behind the
  dot) and brings three armfuls, so a big household shops once where it shopped two or three times; the cart's line is a path the
  season after its first trip; the founders' cart is slate blue now, not the market's amber. **Two calls ride in it and are his:**
  (1) **`handcart_uses` 150** — his *"say 150: a few years of shopping"*; measured, a carted household pushes ~3.2 trips a year, so 150
  is ~46 years and a cart is never replaced in practice (the carpenter a one-burst trade, ~2 logs a valley-year); *a few years* is
  **20–40** (6 / 12 years; 10 / 5 logs a valley-year; the households stay carted at every number). Kept at 150 because it is his
  number; the table is `handcart.md §6`. (2) **The cart's track** — D587 call 8 as written; measured, it adds a tile or two of path a
  village (the shoppers' lines were paths already), so nothing was softened; *worn not packed* and *a loaded pass only* are the two
  levers if his village looks webbed. ⚠️ **The slow on grass is invisible in the numbers** (a cart's line is a path after its first
  pass) and visible only on a fresh route — if he cannot see it in play, that is the measurement, not a bug.
- ⏸️ **THE STALLED LODGE (D683) — MERGED INTO `main` AT HIS WORD (D685, 2026-11-04), UNPLAYED; JOE PLAYS IT FROM `main`.** What to look for in a village with a lodge past half and the meat row met (his Hollowmere): the lodge's card reading
  *"The village has its 2,500 meat (N stored), so the hunters are carrying it in rather than hunting — N waiting"*, the three
  hunters walking meat to the granary together rather than one at a time, the lodge below half within a season or two, and the
  hunters stood down after with the card reading *"Nobody is posted here — the meat limit of 2,500 is met. The marketer carries
  in what is left — N waiting."* Two of his calls ride in it unasked and are his to overrule: the carriers are asked at the
  **marketer's rank** (a busy village builds and splits firewood before it carries meat it already has — measured, the other
  rank froze the harness's re-founders), and **every seat** of a swollen lodge is kept rather than one per hunt waiting. ⚠️ His
  Hollowmere save (format 10, made on the Slice W build) opens on `main` now that W is merged (D684); anything older is refused in words.
- ✅ ~~⏸️ **SLICE W IS BUILT AND PLAYED ONCE (D678, `claude/slice-workshop-2083f6`; Fernhollow: learned at 3,080 logs, 10 carts made, all working) — HIS TO PLAY ON, THEN MERGE.**~~ **MERGED INTO `main` AT HIS WORD (D684, 2026-11-04).** ✅ **Played again 2026-11-04 (Hollowmere): *"everything else works properly for the workshop"*; his one change, the unlock to 1,500 (D682), is in.** `.\run.bat`: fell
  1,500 logs (2,500 until D682; his Hollowmere lit it at 2,511 in Year 34, and at 1,500 it lands around Year 20) and the village stops once — *"The village learned the wheelwright's
  trade"* — with the tree shown; a *Workshop* button lights under *Works*; mark it (25 logs, 12 stone), seat a carpenter from
  the Professions panel, watch logs become handcarts in the warehouse (the card's *Makes: Handcarts*, the warehouse's
  *handcarts* row, the top bar's handcarts chip amber until every household has one and a spare), and read the idle
  sentence once the village is carted. **The numbers are measured defaults, not played ones** (`logs_per_handcart` 10,
  `make_ticks` 20, `makes_per_stint` 1, the spare 1): his to move in `data/sim.config.json` after play; D666's bar says a
  season too slow moves `makes_per_stint` to 2. ⚠️ His format-9 saves are refused by this build (his call, D675). **Then
  Slice H (`handcart.md`)**, measured on `ZzLogistics`.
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
- ⏸️ **`DESIGN.md §3` SAYS ECS; THE SIM IS NOT (found D640).** *"ECS, data-oriented … This is not negotiable given the
  agent counts."* The sim is `sealed class Villager` objects in lists with `SimWorld` partials, and no §7 entry records
  the choice. Either §3 is rewritten to what is built (and why it is enough at the agent counts the game reaches), or it
  is a debt with a phase. His call; nothing changed.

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

- ⏸️ **DOORS — HIS CALL WAS "SPURS NOW, DOORS LATER" (D607).** The spurs are built (view only). Doors in the sim — every
  building a door on its front, walkers in and out through it — need a spec first (`specs/doors.md`, proposed as its own
  session): they move every golden, the Phase 0 pins and catchment, so survival is measured before anything is typed.
  ✅ **SPECCED (D619), `specs/doors.md`** — written at Joe's pick in the session after D618 (the card `task_a4066d55` was not
  used). ✅ **His five calls answered as recommended (D620).** 🔨 Commit 1 of 5 built on `slice/doors` (D621); 🔨 commits 2–4 folded into one behaviour commit (D622–D625), goldens
  re-taken once (6c5eaff), played: *"it looks good"*. ✅ Merged to `main` and pushed (D626). ▶️ His call: commit 5 (the view). His new items: the top
  of this list.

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

- ✅ **ANSWERED (2026-10-04) — Joe: replant by a forester only; stone and iron destroyed and the goods LOST; animals
  live in woods (a pen keeps its trees); laborers clear a farm's trees. Not built — B4's spec carries them.**
  ~~THE DESTROY-RESOURCES BRUSH — HIS DESIGN QUESTIONS, FOR ITS SPEC.~~ Can destroyed ground ever grow trees again
  (a forester replanting it, or never)? Does it destroy stone and iron too, and does the village get the goods or lose
  them? Herdsmen's pens: clear the trees first, or let animals live in woods? Does a farm painted over trees show the
  field at once and its unsown tiles as "trees to clear", and who clears them (laborers, like a building site)?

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
- ⭐⭐ **JOE PLAYS DESIRE PATHS (D358).** Three things only he can call: *(1)* **the look** — are the trails the right width and colour, should packed read darker or lighter, do they still read at the zoomed-out view; *(2)* **the balance** — six shipped seeds over fifty years carry 139 people against 118 and walk 6.8% less; is a quicker village what he wants, or should the discount (9/8 against 10) be gentler; *(3)* **paving** — §2.6's player half (dirt → gravel → cobble) is unspecified and is the natural next slice on top of this table, or it waits for the shell.
- ⭐⭐ **THE ROADMAP IS WRITTEN — `DESIGN.md §4` "Master Roadmap", D353 (2026-09-11). PHASE 4.5 IS CURRENT; SLICES 3 AND 4 AND DESIRE PATHS ARE BUILT (D354, D356, D358); CLOCK B AND THE SHELL ARE NEXT.** Slice 4 = string-pulled paths **with the waypoint** — the state a fractional walk needs, which slice 3 deliberately did not add (`gridless.md §8` says why: the tile a villager is on cannot say whether they are leaving it or arriving at it); then desire paths, then the shell in §4's order. ⛔ Not spatial hashing — §4 says why. ⚠️ Slice 4 is where movement genuinely changes for the first time; read `gridless.md §8` and §10 and the `VillagerPointTests` timing pins (20 and 41) before starting it — those pins are the economy's, and slice 4 must either keep them or move them deliberately with a stated reason.

- ⛔⛔ **THE GENERATOR PASSES ITS STREAM BY VALUE, SO EVERY STAGE DRAWS FROM A COPY (found D435, 2026-09-29, filed by Joe's call).** `DeterministicRandom` is a `struct`, and `MapGenerator` hands it to `CarveRiver`, `DrawJitter`, `DrawRingPosition`, `PaintSeams` and `PaintWoodland` **by value**, so a helper's draws never advance the caller's stream. Only the soil loop draws on `Generate`'s own copy. Measured on twelve seeds: **every seam in a valley sits at the same offset from its slot, and the iron offsets are always on the diagonal** ((1,1), (0,0), (−1,−1)); the founding jitter's x and y come from one draw; the river's wander and the soil start from the same numbers; the seams' jitter is the woodland's first draw. Still deterministic — not a P0 — but *"draw order is the seed contract"* is not what the code does: **no stage's draws can shift another's today.** ⭐ **Fixed by the per-stage seeds slice** (each stage its own splitmix64-seeded stream, passed by `ref` or held as a local), which reshuffles every valley once anyway — two reshuffles become one. Until then: never add a draw expecting it to advance anything past the helper that makes it.
- ⭐⭐ **PER-STAGE RNG STREAMS, DEFERRED TO THE NEW-GAME SCREEN (D344, Joe's call).** Worldgen threads **one** generator through river → founding → soil → seams → woodland, so **draw order is the seed contract** and *every future map option that generates something — a lake, an island, a cliff — reshuffles every seed and re-takes every golden, once per option.* ⭐ One stream per stage fixes that for good. ⛔ **Build it with splitmix64 per-stage SEEDS, not `DeterministicRandom`'s `stream` parameter** — small adjacent ids correlate badly (measured: 6 dead valleys of 24 against 1). ⚠️ **And expect to re-pick the shipped seed**: the reshuffle put 12345 on a valley that starves.
- ⚠️ **The stone and iron seams are still Manhattan diamonds, and D347 left them so on purpose** — the boulders hide the shape, and changing it changes ore. *Revisit only with the economy in view.* (Originally: left because they were the subject of the next slice (*"give the stone and iron deposits the same treatment we just gave forests and trees"*) and changing their shape changes how much ore a valley holds. *`InsideTheClump` is sitting there ready for them.*
- ⭐⭐ **NEXT SLICE, ALREADY CHOSEN BY HIM (2026-09-10):** *"we should give the stone and iron deposits the same treatment we just gave forests and trees. including showing depletion over time. same with farming (and this default crop we're using now 'produce' — which we should change to wheat when we work on this)."* He deferred it explicitly in favour of the fixes and UI that became D338–D340. **Three parts: deposits get marks and visible depletion, farming gets the same, and `produce` → `wheat`.** ⚠️ *The rename touches `data/`, the specs and every sentence the village says — it is not a string swap.*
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
| `project.godot` (`[gui]`, `boot_splash`, the icon), `icon.svg`, `export_presets.cfg`, a theme `.tres` and a font | `BuildingGlyph.cs`, `TradeGlyph.cs`, `GoodsPalette.cs`, `Minimap.cs` |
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
- **Watercolour textures for stone, clay, dirt and the other terrains** — today they are flat fills in the band. **🔨 being built on `art`** (A12, 2026-11-07): `specs/ground-textures.md` is the format Joe paints to, full colour, one seamless 2048² tile per kind at 32 px a tile; **woods first**, then stone and water, then iron. 🎨 **`ground_woods.png` is painted and measured (A13, 2026-11-07):** `textures/ground/ground_woods.png` with its `.import`, mean `#9ba57b` (L\* 65.84 vs the palette's 65.61), L\* min 54.0 and p1 60.1, seamless; the PSD is `C:\Users\joema\Desktop\Art\Kith\ground_woods.psd`. ⭐ **Joe approved the tile (A14).** 🔨 **Piece 1 built (A14):** the *Terrain* panel's *Ground textures* switch (off at opening), *Texture tiles per repeat* (64), *Texture anti-tiling* (Off, Hex) and *Young wood preview*; `.\run.bat grass`, tick *Coverage map* then *Ground textures* (⚠️ in that order: the textures draw on the map's woods, and with the map off nothing changes — a hint under the switch says so now), and the woods are the painting. The *Terrain* panel scrolls since Joe's 1080-tall window cut its foot off (`ScrollContainer`, capped to the window). Cost: the plain texture +0.04–0.13 ms at 4K (inside A11's bar), **hex +0.67 ms (would take the stack over it)**. ⭐ **Merged into `main` at his word (A15, 2026-11-08: *"Looked, merge it"*), `main` merged back into `art`.** 🎨 **Stone and water painted and measured (A16, 2026-11-08):** `ground_stone.png` (mean `#b5ac9a`, L\* 70.67 vs 70.27, p1 65.4, granulated warm/cool grey) and `ground_water.png` (mean `#6e97ae`, L\* 60.43 vs 60.36, p1 58.6, a green-to-blue wash at one lightness); PSDs beside the woods'. ⛔ The water is held to ±2 L\* because the dots' 3 : 1 bites at L\* 58.2, above §3's floor — the first build met §3 and failed 21 of 26 marks. 🔨 **Piece 2 built in the lab (A17, 2026-11-08); ⭐ Joe approved it (A18: *"approved"*), ⭐ merged into `main` at his word (A19: *"Merge art now"*), `main` merged back into `art`; pushed to `origin` at his word (*"Push main"*):** the one *Ground textures* switch now draws the stone and water tiles too, the shallows derived (water tile × `#9cbccb ÷ #6f97ad`, same depth ramp); `.\run.bat grass`, tick *Coverage map* then *Ground textures*. Off, every reference render is byte-identical. Cost at 4K: textures +0.04 ms, hex +0.20 ms (a kind is sampled only where it is drawn; an all-woods screen would pay piece 1's +0.67 for hex). 🎨🔨 **Iron painted and built in the lab (A20, 2026-11-09); ⭐ approved and merged into `main` at Joe's word (A21: *"approve and merge now"*), `main` merged back into `art`; pushed to `origin` at his word (*"Push main"*):** `ground_iron.png` (mean `#ba9070`, L\* 63.04 vs 62.85, p1 59.1, a rust wash drifting ochre to red-brown at one lightness; dots 3.12 : 1 at its p1, 0 of 26 marks fail) and the fake map's fifth kind — the seam's weight with a second map saying stone or iron, so splat, bleed and the water stay four-way. The one switch draws all four; the iron is the rust patch up and left of the village. Off, the 32 references are byte-identical; the map renders moved only within a tile of the iron. PSD beside the others. Fields, quarry and mine floors wait (they are `VillageMap`'s).
- **Buildings painted — ✅ MERGED INTO `main` AND PUSHED (A88, 2026-11-15; built A85).** `specs/building-roofs.md`. Joe chose *"A, roofs"* of three mocks (`D:\Projects\brushes\buildings\buildings_options.jpg`). With the watercolour on, every finished building is its roof seen from above, painted by material and lit by the way each face turns, with a shadow and a door step; the market, stockpile, mill and well by shape. `.\run.bat` in the art folder, Settings → *paint the valley in watercolour*, and look over a grown village and a young one; renders `buildings_built.jpg`. Open, his: roofs in snow; the three kinds that share the market's orange.
- **The villagers — ✅ MERGED INTO `main` (A94, c269441; built A93, mock E), PLAYED AND PUSHED (A95). Next: the UI (Joe's order).**
- **The villagers' animations — ✅ MERGED INTO `main` (A134, *"They show, merge"*, `cc8feb9`) AND PUSHED (A135, *"Push main"*) (2026-11-20, Joe: *"Can we work on villager animations next?"*;
  `specs/villager-animation.md`).** ✍️ Mocked (A129); ✅ B at his word and 🔨 built (A130); after-play fixes A131, A132, A133; played and merged at his word.
- **The UI — 🔨 being specced on `art` (A96, `specs/ui-art.md`): three looks mocked on his saves, four calls his (the ⏸️ list's first line). Nothing built.** **A97: answered — manuscript scrolls with watercolour, rolled up to close, his fonts, the seam after water; remocked (§8), three calls his.** **A98: every image it needs, one spec sheet — `specs/ui-assets.md` (≈ 160 files; two small calls in it for the build: drop the parchment chip, building icons as a front elevation).**
- **Yards, homes' yards and fences, pen and wash — ✅ MERGED INTO `main` AND PUSHED (A88, 2026-11-15; built A86, the founders' cart A87), PLAYED (A89).** `specs/building-yards.md`. Every building has a yard of its own things; stock only while held (his rule); homes dressed on their own plots, fences by tier, parked carts as carts; the pen draws the roofs' material and hatches the shade. `.\run.bat` in the art folder, Settings → *paint the valley in watercolour*; renders `D:\Projects\brushes\buildings\yards_built.jpg`. ⭐ And the founders' cart drawn as a wagon, its load by its store (A87, `building-yards.md §3.4`).


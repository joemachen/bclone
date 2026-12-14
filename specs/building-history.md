# Spec: A building's history — what it made, who worked it, what was first worked out there

> **Status: 📝 SPECCED (D1168); ✅ PIECE 1 (what it made, who worked it) BUILT, CHECKED AND LOOKED AT ON
> `slice/building-history-1` (D1172–D1174, §7 as built) AND ⭐ MERGED INTO `main` AT JOE'S WORD (D1175, *"Merge it"*); ✅ PIECE 2 (the "first worked out
> here" mark) BUILT, CHECKED AND LOOKED AT ON `slice/building-history-2` (D1177–D1180, §8 as built) AND ⭐ MERGED INTO `main` AT JOE'S WORD (D1181, *"Merge it"*); ✅ THE PLAQUE ON THE CARD AND THE GLINT ON THE MAP BUILT (A468, §9 as built; Joe's picks) AND MERGED INTO `main` AT HIS WORD (A469);
> piece 3 not claimed.** ➡️ **Piece 3 (names as links) moved out to Phase 7 at Joe's word (D1214, *"Yes, as recommended"*).** *(Read "not claimed" alone until D1220, Phase 6's gate.)* Joe's Willowdale note 14, his word *"yes to The feature idea"*, read as
> all three parts as recommended (the coordinator's notes, 2026-12-12); piece 1 chosen on 2026-12-12 (*"building history and
> tobin's oxen"*). Spec first (`METHODOLOGY.md §2`).
>
> Neighbours: `chronicle.md §3.7` (the person's page, D1146 — every link here opens it) and `§3.8` (the Chronicle window, D1150),
> `town-hall.md §12` (the Records window and its `records.known`), `knowledge.md` (techniques, `KnowledgeStates`, `LastKnowerIds`),
> `destroy-brush.md` (Remove), `building-condition.md` (age), `fire-and-blight.md` (fire), `move-building` (D-range in §7: a
> building moved keeps its id).

## 0. Joe's words

- Note 14, in his Willowdale play (2026-12-12): lifetime stats on a building, buildings that become historic, and names everywhere
  opening the person.
- Asked C3 (a) lifetime stats, (b) historic status, (c) names everywhere, he answered *"yes to The feature idea"*: (a) things made,
  every worker with their years, the longest-serving; (b) **"first worked out here" only** — a painted mark, Remove refuses it and says
  why, it can still be moved, fire and age still touch it; (c) names in log lines, moment banners and building windows open the
  person's page, as one piece after the Chronicle merged (it has: D1151, D1154).

## 1. What exists, and what does not

- The **village** keeps lifetime totals (`bread_ever_baked`, `flour_ever_ground`, `handcarts_ever_made` … in `SimWorld.Tallies.cs`);
  in Willowdale at Year 47: 1,080 bread, 1,080 flour, 74 handcarts. **No building** keeps a count of what it made.
- A villager has `WorkplaceId` and `LastWorkplaceId`; **no building** keeps a list of who worked it.
- `records.known` (`SimWorld.Records.cs`, `_firstKnown`) says **who** first knew each technique and **when** — `FinderId`, a tick —
  but not **where**. 4 techniques were known in Willowdale by Year 47; a game makes a handful.
- The person's page (`Main.PersonPage.cs`, `OpenThePersonPage(id)`) opens from the villager card, the cemetery card, a grave, the
  page itself, the Chronicle's People tab and Records' founders. **Not** from a log line, a moment banner, a building window's
  worker names, Tobin's window or the People and Professions panels.

## 2. The facts, in the sim (saved and hashed — they are facts about the village)

### 2.1 What a workplace made — `Workplace.MadeEver`
- One `int` a good, sparse (a workplace makes one to three goods): incremented **where the village tally is**, by the same amount,
  in the same call — so the sum over workplaces of a good equals the village's tally from the tick the field exists. A good made
  with no workplace (a gatherer's armful off the ground) counts for the village only.
- Saved as `made_ever: [[goodId, n], …]` on the workplace; an older save loads with none (the building's history starts at the load,
  and its window says so: *"kept since Year N"*).

### 2.2 Who worked it — `Workplace.Roll`
- One row a villager who has held a job there: `(villagerId, firstTick, ticksWorked)`. A row is added the tick `WorkplaceId` is set
  to the workplace; `ticksWorked` grows by one each tick the villager holds the job (the count is kept where the job is held, never
  rebuilt from a scan — CLAUDE.md's rule).
- **The longest-serving** is the row with the most `ticksWorked` — read, not stored.
- Saved as `roll: [[id, first, ticks], …]`; an older save seeds one row a current worker, from the load.
- A villager who dies stays on the roll (the roll is history); a building that burns and is rebuilt is a new building and a new roll.

### 2.3 Where a technique was first worked out — `FirstKnown.WorkplaceId`
- `FirstKnown` gains `WorkplaceId`: the finder's `WorkplaceId` **at the tick the technique becomes known** — noted then, where
  `_firstKnown.TryAdd` runs, never worked out later (a villager changes jobs). 0 when the finder held no job, or the technique was
  known before the records (`BeforeTheRecords`, the founders' own).
- A workplace is **historic** when some `FirstKnown.WorkplaceId` names it. Derived, never stored twice; an index
  `_historicWorkplaces` (id → technique ids) is kept where `_firstKnown` changes, and never hashed (D335).
- `records.known` rows grow a fourth number; a three-number row loads as `WorkplaceId` 0 (no mark — the history was not kept).

## 3. The rules

- **Remove refuses a historic building** and says why: *"The {kind} is where {finder} first worked out {technique}, in Year {N} —
  the village keeps it."* (The destroy brush's refusal line, as a road under a building is refused.)
- **It can be moved** (D-range of the move tool): the id goes with it, and so does the mark.
- **Fire and age still touch it**: a historic building can burn and fall to ruin. A building that burns down loses its mark with it
  (the place is gone); `records.known` keeps the row, and the person's page and the Records window still say who and when.
- Nothing about a historic building changes its work. It is a record, not a bonus (Non-Negotiable 6, traceable over clever).

## 4. The view

- **A building's window** gains a *History* fold: *"Made since it was raised: 1,080 bread."* (since Year N when loaded from an older
  save), *"Worked by: Amlis (11 years), Oaklan (3 years) …"* with the longest-serving first, and, on a historic building, *"Here
  {finder} first worked out {technique}, Year {N}."* Each name is a link (§4.2).
- **The mark** — a small painted plaque on the building, an art piece of its own (A-lane), and a line in What's here. *(As built, A468, §9: no plaque on the map at Joe's word — the painted plaque is on the building's card beside its line, and the building on the map catches the light now and then, a painted glint.)*
- **Names as links** (§1's gaps): a log line carries the ids of the villagers it names (`LogEntry.People`, saved with the line); the
  view draws those names as links that open the person's page. Banners the same (`MomentBanner.People`). A building window's worker
  names, Tobin's window's buyer, and the People and Professions panels' rows open the page, not only the card.
  ⚠️ A link is drawn only for a name whose id is carried — a name in free text is never matched by spelling (two villagers share a
  first name in most villages by Year 30).

## 5. The pieces, in order

1. **The history** (§2.1, §2.2, §4's fold without the mark): `MadeEver`, `Roll`, the save rows, the fold. Goldens move (both are hashed);
   each proven by ablation (the field's increment out).
2. **The mark** (§2.3, §3, §4's mark): `FirstKnown.WorkplaceId`, the index, Remove's refusal, What's here's line; the plaque is an
   art-lane piece afterwards. Goldens move where a technique is learned in a pinned run (`records.known` is hashed).
3. **Names as links** (§4's last item): `LogEntry.People`, `MomentBanner.People`, the windows and panels. View, plus the log's saved
   ids; no golden moves (the log is not hashed — to be confirmed against `StateHash` before building).

## 6. Tests (written before each piece)

- Piece 1: a bakery's `MadeEver[bread]` equals `BreadEverBaked` after a year of a posed village; the sum over two bakeries equals it;
  a worker reassigned keeps her row and her years; the roll survives a save and load; an older save loads with an empty history.
- Piece 2: a technique first learned by a villager at the mill names the mill; a jobless finder names no building; Remove on it is
  refused with the line; the mark survives a move and a save; a burnt historic building loses its mark and keeps the record.
- Piece 3: a log line naming two villagers carries both ids through a save; a probe line clicks a named log line and finds the page
  open on that villager.

## 7. Piece 1, as built (D1172–D1173, `slice/building-history-1`)

The decisions §2.1, §2.2 and §4 left to the build, each settled here before the code.

### 7.1 What is counted, and where (`SimWorld.MadeAt`)
- One door, `SimWorld.MadeAt(workplace, good, amount)`, called on the line beside the village's own tally with the same amount —
  inside `Batched` (mill, bakery, brewery, tailor, workshop, herbalist's remedies) and `Forged` (smithy), which now take the
  workplace, and beside: the catch (fishing hut), the hunt's meat and hide (lodge — the meat only when it is counted, not a
  carcass left for the hide, D1004), the forage (gatherer's hut), the felling (forester: the whole tile's timber, as
  `LogsEverFelled`), the reap (farm), the split (woodcutter's firewood — no village tally, the per-store count only), the dig
  (quarry, mine), the herbs gathered (herbalist), the hay cut, the shearing and the cull's meat, hide and wool (barn).
- Not counted at a workplace: a laborer's clearing (stone, iron or timber off painted ground), a boat's cargo, the founders' cart —
  the village's tallies only, as §2.1 says. So the sum over workplaces equals the village's tally for every good that has no
  such second source (bread, flour, coats, handcarts, tools, fish), and is at most it for the rest.
- ⚠️ A building pulled down or burnt takes its counts with it (a new building, a new history, §2.2), so the sum is over the
  workplaces standing. ⛔ **Burnt, only since D1178:** `BurnDown` closes the workplace and `Mend` reopens *the same object*, so until
  then a burnt building's counts and roll outlived the fire; `Workplace.ForgetTheHistory` is called where it burns now. A building
  fallen in with age keeps its history — it was not lost, only let go.

### 7.2 The roll (`SimWorld.KeepTheRolls`)
- Run as the labour system's last step, every tick: each id in a workplace's `WorkerIds` gets a row the first tick it is seen
  (its `FirstTick` that tick) and one tick on it. After the share-out, so a job taken this tick counts this tick; after the pass
  that lets the dead go (D47's "detected, not signalled" — the dead are released at the next tick's labour step, before the roll),
  so a dead hand adds nothing after the tick they died in.
- The index from villager to row is the workplace's own cache, built on the first ask after a load — never saved or hashed (D335).
- ⛔ **A site keeps no roll and counts nothing**: its builders are not the building's, and the building raised is a new workplace
  with an empty history. A building moved keeps its id, and with it its history.
- In words (`SimWorld.TheHistoryOf`): the made sentence (*"Made since it was raised: 1,080 bread."*, *"Nothing made here since it
  was raised."*); each row's full name, how long in the largest whole unit (*11 years*, *3 seasons*, *5 days*, *a day*), *first
  here in Spring, Year 36*, here now, alive; sorted most ticks first, then the earlier row, then the lower id; and a one-line
  summary for the fold's toggle (*"1,080 bread · 6 have worked here"* — the most-made good only).

### 7.3 The save, the hash, an older save
- Saved on the workplace: `made_ever: [[good, n], …]` (good by id, as every good is saved), `roll: [[id, first, ticks], …]` (ints:
  a tick never passes an int in any game), `kept_since` (hex, only when set). `roll` is written for every workplace, empty or not:
  its presence is what says the history was kept.
- **An older save** (no `roll`): `KeptSince` is the load's tick, nothing made, and a row for each hand holding a job there, from
  the load (ticks 0). The window then says *"Made since Year N, when its history began to be kept: …"* / *"Nothing made here since
  Year N, when its history began to be kept."* A site in an older save gets nothing (above).
- Hashed sparsely under their own tags — `0xB8` the counts (in good order), `0xB9` the roll (id, first tick, ticks), `0xBA`
  `KeptSince` — so a workplace with no history mixes nothing. The village goldens move: their workplaces have rolls from the first
  tick (D1173 names each and its ablation).

### 7.4 The window — the *History* fold
- On every standing workplace's card, after its picture: a flat toggle that carries the summary folded (*"History — 1,080 bread ·
  6 have worked here ▸"*, clipped with an ellipsis so it never widens the card), and opened (*"History ▾"*): the made sentence and
  *"Worked by, longest first:"*, then a row a name — the name a link to the person's page (from the roll's id, never the spelling,
  §4), and *11 years · now* / *11 years · died* / *11 years*; four whole rows shown, the rest scroll — the window measured off a row, never a line of text: a name is a button, taller than a line, and the people list's height cut the mill's one row in half in Joe's Year-55 village (D1174; the probe line asks for whole rows).
- Folded unless the player opens it; a new card opens it as the last one was left. The rows are rebuilt only when the roll's
  words change, and the fold's visibility is set only when it changes (D947: a button hidden and shown again loses its click).
- Probe line `[widths] history:` — the workplace with the longest roll twelve years in: the folded gist, the opened sentence and
  rows, the width, and a name opening the page. ⚠️ **The probe's unattended village has no workplace standing by then, and nobody
  alive** (D110/D143: it dies out), so the line poses its subject the barley line's way — on a copy of the village read back from
  a save, never the running one: its first workplace (a builder's hut site marked for it when there is none, then cancelled)
  stood up, 1,080 bread made and two of its people, dead as they are, on the roll — and says *"posed on a copy"* when it does.

## 8. Piece 2, as built (D1177–D1180, `slice/building-history-2`) — the "first worked out here" mark

The decisions §2.3, §3 and §4 left to the build, each settled here before the code.

### 8.1 Where a technique was first worked out — `FirstKnown.WorkplaceId`
- Noted where the records note the technique (`NoteWhatIsKnown`, the records' day, D1122's shape): the finder is
  `LastKnowerIds` that day, as it always was, and the building is the finder's `WorkplaceId` then — **if** they are alive and hold a
  job at a standing workplace (not a site). Otherwise 0: no building.
- ⛔ **A technique the carter taught was not worked out here** (W11, `caravan.md §5.5`): its row names no building, though his pupil
  holds a job. The mark is Joe's *"first worked out here"*, and a lesson bought from a cart is not that.
- 0 on every row from before this piece: the founders' own (`BeforeTheRecords`) and an older save's three-number rows — no mark,
  the place was not kept. ⚠️ So a village loaded from an older save shows no mark until it works a new technique out.
- **The index** `_historicWorkplaces` (workplace id → its technique ids, in technique order): kept where `_firstKnown` changes —
  the day's note, the load, the fire — and never saved or hashed (D335).

### 8.2 The rules
- **Remove refuses it**, in `MarkDemolition` beside the cemetery's refusal (W4), with one sentence a technique:
  *"Mill 1 is where Kaelridge Ridge first worked out the windmill's sails, in Year 31 — the village keeps it."* (two: *"… where A
  first worked out X, in Year 31, and B first worked out Y, in Year 40 — …"*). The refusal is asked at the mark: a demolition
  marked before a technique was worked out there goes ahead.
- **A move keeps it**: the building keeps its id (`move-building`), and the mark is the id.
- **A fire takes it**: `BurnDown` sets the burnt workplace's rows to no building (and forgets its history, §7.1); `records.known`
  keeps the who and the when, so the Records window and the person's page still say them. **Age does not**: a building fallen in
  is still the building, and keeps its mark.
- Nothing about its work changes. A record, not a bonus (Non-Negotiable 6).

### 8.3 The save and the hash
- `records.known` rows are four numbers, `[technique, finder, tick, workplace]`; a three-number row loads as workplace 0.
- ⭐ **The first of the hall's records the sim reads** — Remove asks it — so, by the records' own rule (*"the day the sim reads
  one of these, it must be hashed in the same commit"*, `SimWorld.Records.cs`), the workplace a technique names is hashed:
  sparsely, tag `0xBB`, one `(technique, workplace)` pair for each row naming a building, in technique order. The rest of the
  records stay unhashed. The goldens move where a pinned run works a technique out at a workplace (D1179 names each).

### 8.4 The view
- **The card**, under its *Established …* line, on a building that carries the mark: one line a technique — *"Here Kaelridge
  Ridge first worked out the windmill's sails, in Year 31."* What's here describes no building since D396 (a building's tile
  opens its card), so the card is where §4's What's-here line lives.
- **The plaque** on the map is the art lane's, asked once this merges (§4). *(Built as §9: on the card, not the map; the map has the glint.)*
- Probe line `[widths] historic:` — the card's line posed on a copy (as `history:` poses), inside the card's width.

## 9. The plaque and the glint, as built (A468, art lane, on `art`)

Joe's words, in the art session: the plaque on the map was dropped — *"the plaque should just show on the building's card"* — then
*"show on the card: A small painted plaque beside that line"* (his OK for `Main.Cards.cs`), and for the map *"maybe give the
building a little glimmer/shine/golden glow or something to set it apart? subtle, but a nice touch/detail?"*. Of three mocked
touches (A the glint, B gilded eaves, C golden motes; `D:\Projects\brushes\plaque\plaque_options.png`) he picked *"the glint, but
paint actual artwork please"* — read back as both pictures painted, not drawn in code.

### 9.1 The card
- A small cast bronze tablet — a pen edge, a raised rim, a rivet at each corner, three lines of lettering too small to read, the
  shade side hatched — in front of §8.4's line, top-aligned with it: `textures/ui/icons/marks/historic-plaque.png`, 104 px (a
  moment's master, drawn at `UiIcons.MomentSide`, 26), drawn in Photoshop on the icons' woodcut library (`ui/ps/lib.jsx`,
  `D:\Projects\brushes\plaque\plaque_icon.jsx`), so it sits with the jar, the bread and the sick face. A round blue enamel one was
  tried and dropped: at 26 it read as a menu button.
- Shown with the line, hidden with it (the refresh's reset and `WriteTheMark`); a missing painting hides the slot, never the line.

### 9.2 The glint on the map (`VillageMap.Plaque.cs`)
- About every nine seconds of the people's clock (`GlintPeriod` 9, A130's clock: still while paused), for 1.6 s (`GlintLasts`), the
  sun catches the building's corner toward the valley's light (the upper left on screen, `CornerTowardTheLight`), drawn a sixth of
  the way in: a painted glint blooms there and fades — `textures/buildings/historic/historic_glint.png`, six frames of 96 px side by
  side (the light catching, opening, full, its rays breaking to petals, going, gone), crossfaded frame to frame (`GlintAt`) — and a
  gleam runs along the eave from that corner toward its neighbour nearer the top (`historic_gleam.png`, 128 × 32). Both painted in
  the house watercolour, numpy and PIL (`D:\Projects\brushes\plaque\paint_glint.py`), mipmapped.
- 1.5 tiles across (`GlintTiles` — its rays' reach; the first film at 0.95 shrank the painted star to a speck), never under 18 px.
  The gleam's tail is cut at the corner, never past it, off the roof. A mill's corner is on its round tower's inked rim (on the pale top it vanished), and it has no gleam.
- Each building keeps its own beat (its id hashed into the round), so two historic buildings never flash together. By night it
  dims to 45 % (the moon's catch), never gone.
- **Drawn with the building**, from `DrawWorkplaces` right after it (one line in `VillageMap.cs`), so it is under the leaves as the
  roof is (A36) and under the people. Asked of the sim's kept index (`TechniquesFirstWorkedOutAt`, a dictionary): one lookup a
  standing workplace a frame (`HasTheHistoricTouch`; a site is never asked). Nothing kept, saved or hashed.

### 9.3 The probe
- `[widths] historic:` carries both: the plaque shown beside the line on the posed card, the painting itself at 104, hidden again
  on a building with no mark; the glint's two paintings there at their sizes and mipmapped, no glint between glints, its frames in
  order to the last crossfade, the light's corner the upper left of an upright building, the touch on the posed building and not on
  the same building stood up plain on a second copy (standing: a site never has the touch, so asking the running village's site
  scored zero when red-checked). ⚠️ No probe draws a frame (D340): the films on a copy of Joe's save are the proof
  that it is drawn (`D:\Projects\brushes\plaque\`).

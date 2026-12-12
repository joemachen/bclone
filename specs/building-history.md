# Spec: A building's history — what it made, who worked it, what was first worked out there

> **Status: 📝 SPECCED (D1168); 🔨 PIECE 1 (what it made, who worked it) BEING BUILT ON `slice/building-history-1` (D1172) —
> nothing of it built yet; pieces 2 and 3 not claimed.** Joe's Willowdale note 14, his word *"yes to The feature idea"*, read as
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
- **The mark** — a small painted plaque on the building, an art piece of its own (A-lane), and a line in What's here.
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
